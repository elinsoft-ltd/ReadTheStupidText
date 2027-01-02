// Run: node --test worker/api-timing.test.mjs (Slice 786 part C: one Ninjalog row per answered Dino API request and per book update).
// index.ts uses extensionless imports, so node cannot load it; its wiring is pinned by reading its source, and the real Worker is run in workerd by the C3 probe.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import {
  API_REQUESTS_INDEX, ApiRoute, BOOK_SYNC_INDEX, BuildKind, CLIENT_GONE_STATUS, ClientKind, COVER_SAMPLE_EVERY, ListSource, Outcome, SyncResultName,
  buildOf, parseLabel, planRow, routeOf, rowFields, shouldSend, syncFields, timeRequest, timerFor,
} from "./api-timing.ts";
import { fakeBucket, filledTables, quietly, sqliteD1 } from "./book-list-support.mjs";
import { SyncOutcome, syncResultOf, timedBookSync } from "./book-sync.ts";
import { serveObject } from "./downloads.ts";
import { handleSonos } from "./sonos.ts";
import { handleStories } from "./stories.ts";

const ENV_ON = { NINJALOG_ENABLED: "true", NINJALOG_TOKEN: "tok" };
const ID = "0".repeat(31) + "1";
const HOST = "dino.elinsoft.co.uk";

function recorder() {
  const posts = [];
  const send = async (_url, init) => {
    posts.push(...init.body.split("\n").map((line) => JSON.parse(line)));
    return new Response(null, { status: 200 });
  };
  return { posts, send };
}

function requestOf(path, { label, agent = "Dino/1", host = HOST, signal } = {}) {
  const headers = { "user-agent": agent };
  if (label !== undefined) headers["X-Dino-Client"] = label;
  const request = new Request(`https://${host}${path}`, { headers, ...(signal === undefined ? {} : { signal }) });
  Object.defineProperty(request, "cf", { value: { country: "GB", colo: "LHR" } });
  return request;
}

async function timed({ path = "/api/stories", label = "android/1.2.3/release", serve, timing = {}, signal, draw, host } = {}) {
  const { posts, send } = recorder();
  const request = requestOf(path, { label, signal, host });
  const plan = planRow(request, path, host ?? HOST);
  const deferred = [];
  const options = { ...timerFor(ENV_ON, send), draw };
  let thrown = null;
  let response = null;
  try {
    response = await timeRequest(request, plan, timing, options, (work) => deferred.push(work), serve ?? (async () => new Response("[]", { status: 200 })));
  } catch (error) {
    thrown = error;
  }
  await Promise.all(deferred);
  return { posts, response, thrown, deferred };
}

test("every route of the closed list is told apart, and a page or asset gets none", () => {
  const cases = {
    "/api/stories": ApiRoute.Stories, [`/api/stories/${ID}/cover`]: ApiRoute.Cover, [`/api/stories/${ID}/inside-2`]: ApiRoute.Inside,
    [`/api/stories/${ID}/download`]: ApiRoute.Download, [`/api/stories/${ID}/audio/en`]: ApiRoute.Audio, [`/api/stories/${ID}/listen/en`]: ApiRoute.Listen,
    [`/api/stories/${ID}/preview`]: ApiRoute.Preview, [`/api/stories/${ID}/preview-audio/en`]: ApiRoute.PreviewAudio,
    [`/api/stories/${ID}/print-access`]: ApiRoute.PrintAccess, "/api/stories/subscription": ApiRoute.Subscription,
    "/api/stories/windows-ticket": ApiRoute.WindowsTicket, "/api/stories/purchase-test": ApiRoute.PurchaseTest, "/api/stories/sync": ApiRoute.Sync,
    "/api/app-config": ApiRoute.AppConfig, "/sonos": ApiRoute.Sonos, "/sonos/v2/timePlayed": ApiRoute.Sonos, "/alexa": ApiRoute.Alexa,
    "/api/events": ApiRoute.Other, "/api/stories/prices": ApiRoute.Other, [`/api/stories/${ID}/nothing`]: ApiRoute.Other,
    // Slice 789 B6: the books API, each address its own name
    "/api/books": ApiRoute.Books, [`/api/books/${ID}/cover`]: ApiRoute.BooksCover, [`/api/books/${ID}/file`]: ApiRoute.BooksFile, [`/api/books/${ID}/sound`]: ApiRoute.BooksSound,
    [`/api/books/${ID}/preview`]: ApiRoute.BooksPreview, [`/api/books/${ID}/preview-sound`]: ApiRoute.BooksPreviewSound, [`/api/books/${ID}/inside-3`]: ApiRoute.BooksInside, [`/api/books/${ID}`]: ApiRoute.Other,
    [`/api/books/${ID}/listen`]: ApiRoute.Other,
  };
  for (const [path, route] of Object.entries(cases)) assert.equal(routeOf(path), route, path);
  for (const path of ["/", "/privacy", "/books", "/stats", "/dino-icon.png", "/book/abc", "/apiary"]) assert.equal(routeOf(path), null, path);
});

test("a label is read whole: no label or an unreadable one is `unknown`, never `release`", () => {
  assert.deepEqual(parseLabel("ios/1.4.2/release"), { platform: ClientKind.Ios, build: BuildKind.Release });
  assert.deepEqual(parseLabel("windows/1.0.0/test"), { platform: ClientKind.Windows, build: BuildKind.Test });
  for (const bad of [null, "", "release", "android/1.0", "android/1.0/release/x", "android/1.0/Release", "android/1.0/prod", "toaster/1.0/release"]) {
    assert.notEqual(parseLabel(bad).build, BuildKind.Release, String(bad));
  }
  assert.equal(parseLabel(null).build, BuildKind.Unknown);
  assert.equal(parseLabel("android/1.0/prod").build, BuildKind.Unknown);
  assert.equal(parseLabel("toaster/1.0/test").platform, null);
});

test("tools, the publish job and any host but production are `test`, also when the label says `release`", () => {
  const label = "android/1.2.3/release";
  assert.equal(buildOf(requestOf("/api/stories", { label }), HOST), BuildKind.Release);
  assert.equal(buildOf(requestOf("/api/stories", { label: undefined }), HOST), BuildKind.Unknown);
  assert.equal(buildOf(requestOf("/api/stories", { label: "android/1.2.3/test" }), HOST), BuildKind.Test);
  for (const agent of ["curl/8.5.0", "node", "undici", "Wget/1.21", "python-requests/2.31"]) {
    assert.equal(buildOf(requestOf("/api/stories", { label, agent }), HOST), BuildKind.Test, agent);
  }
  assert.equal(buildOf(requestOf("/api/stories", { label, host: "readthestupidtext.x.workers.dev" }), "readthestupidtext.x.workers.dev"), BuildKind.Test);
  assert.equal(buildOf(requestOf("/api/stories", { label }), "dinoreader.sirous.uk"), BuildKind.Release);
});

test("a row holds only the closed fields: nothing about the person or the agent (Slice 806 A adds the schema, the book, the language and the copy of a book file)", async () => {
  const result = await timed({ path: `/api/stories/${ID}/download`, serve: async () => new Response("x", { status: 200 }) });
  assert.equal(result.posts.length, 1);
  const doc = result.posts[0];
  assert.equal(doc["#index"], API_REQUESTS_INDEX);
  const allowed = new Set(["#index", "timestamp", "route", "status", "ms", "outcome", "country", "colo", "client", "build", "schema", "book", "language", "copy"]);
  assert.deepEqual(Object.keys(doc).filter((key) => !allowed.has(key)), []);
  assert.deepEqual({ schema: doc.schema, book: doc.book }, { schema: "none", book: ID }, "a book file's row names its book and the schema it was asked with");
  assert.deepEqual({ route: doc.route, status: doc.status, outcome: doc.outcome, country: doc.country, colo: doc.colo, client: doc.client, build: doc.build },
    { route: "download", status: 200, outcome: "answered", country: "GB", colo: "LHR", client: "android", build: "release" });
  assert.equal(typeof doc.ms, "number");
  assert.equal(JSON.stringify(doc).includes("Dino/1"), false, "no user agent");
});

test("Slice 789 B6: the books API's rows carry the schema, and a file's row its book and language from the query; a list's row has no source", async () => {
  const list = await timed({ path: "/api/books?schema=4&language=en,fa", serve: async () => new Response("{}", { status: 200 }) });
  assert.deepEqual([list.posts[0].route, list.posts[0].schema, "source" in list.posts[0], "book" in list.posts[0]], ["books", "4", false, false]);
  const file = await timed({ path: `/api/books/${ID}/sound?schema=2&language=fa`, serve: async () => new Response(null, { status: 307, headers: { "X-Dino-Copy": "older" } }) });
  assert.deepEqual({ route: file.posts[0].route, schema: file.posts[0].schema, book: file.posts[0].book, language: file.posts[0].language, copy: file.posts[0].copy, status: file.posts[0].status }, { route: "books_sound", schema: "2", book: ID, language: "fa", copy: "older", status: 307 });
  const odd = await timed({ path: `/api/books/${ID}/sound?schema=x&language=<b>`, serve: async () => new Response(null, { status: 400 }) });
  assert.deepEqual({ schema: odd.posts[0].schema, language: "language" in odd.posts[0] }, { schema: "none", language: false });
});

test("Slice 806 A: a book file's row carries schema, book, language and whether an older copy was sent; the list's row only the schema", async () => {
  const older = await timed({ path: `/api/stories/${ID}/audio/fa?schema=2&v=1`, serve: async () => new Response("x", { status: 200, headers: { "X-Dino-Copy": "older" } }) });
  assert.deepEqual({ schema: older.posts[0].schema, book: older.posts[0].book, language: older.posts[0].language, copy: older.posts[0].copy }, { schema: "2", book: ID, language: "fa", copy: "older" });
  const odd = await timed({ path: `/api/stories/${ID}/audio/en?schema=<script>`, serve: async () => new Response("x", { status: 200, headers: { "X-Dino-Copy": "whatever" } }) });
  assert.equal(odd.posts[0].schema, "none", "a value of another shape is none");
  assert.equal("copy" in odd.posts[0], false);
  const list = await timed({ path: "/api/stories?schema=latest", serve: async () => new Response("[]", { status: 200 }) });
  assert.equal(list.posts[0].schema, "latest");
  assert.equal("book" in list.posts[0] || "copy" in list.posts[0], false);
});

test("a 503 answer is a row, with the list's source on the stories route only", async () => {
  const timing = { source: ListSource.None };
  const stories = await timed({ serve: async () => new Response(null, { status: 503 }), timing });
  assert.equal(stories.posts[0].status, 503);
  assert.equal(stories.posts[0].source, "none");
  const cover = await timed({ path: `/api/stories/${ID}/cover`, serve: async () => new Response(null, { status: 404 }) });
  assert.equal("source" in cover.posts[0], false);
});

test("a thrown error is a row with status 500 and is thrown on", async () => {
  const boom = new Error("boom");
  const result = await timed({ serve: async () => { throw boom; } });
  assert.equal(result.thrown, boom);
  assert.equal(result.posts.length, 1);
  assert.equal(result.posts[0].status, 500);
});

test("the answer's time is taken at the headers: the clock is read at the start and at the answer, not after", async () => {
  const ticks = [1000, 1250, 9999];
  const { posts, send } = recorder();
  const request = requestOf("/api/app-config");
  const deferred = [];
  await timeRequest(request, planRow(request, "/api/app-config", HOST), {}, { ...timerFor(ENV_ON, send), now: () => ticks.shift() }, (work) => deferred.push(work), async () => new Response("{}"));
  await Promise.all(deferred);
  assert.equal(posts[0].ms, 250);
});

test("with the switch off nothing is sent and no work is deferred", () => {
  assert.equal(timerFor({ NINJALOG_ENABLED: "false", NINJALOG_TOKEN: "tok" }), null);
  assert.equal(timerFor({ NINJALOG_ENABLED: "true" }), null);
  const source = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  assert.match(source, /options === null \|\| plan === null\) return serve\(\)/, "no options, no timer: the request is just served");
});

test("a phone that hangs up is one row `client_gone`; an abort after the answer adds none; the Worker is kept alive from the start", async () => {
  const gone = new AbortController();
  let release;
  const slow = new Promise((resolve) => { release = resolve; });
  const { posts, send } = recorder();
  const request = requestOf("/api/stories", { signal: gone.signal });
  const deferred = [];
  const running = timeRequest(request, planRow(request, "/api/stories", HOST), {}, timerFor(ENV_ON, send), (work) => deferred.push(work), async () => { await slow; return new Response("[]"); });
  assert.equal(deferred.length, 1, "waitUntil has its promise before the answer");
  gone.abort();
  release();
  await running;
  await Promise.all(deferred);
  assert.equal(posts.length, 1, "the late answer is not a second row");
  assert.equal(posts[0].outcome, Outcome.ClientGone);
  assert.equal(posts[0].status, CLIENT_GONE_STATUS);

  const later = new AbortController();
  const after = await timed({ signal: later.signal, serve: async () => new Response("[]") });
  later.abort();
  assert.equal(after.posts.length, 1);
  assert.equal(after.posts[0].outcome, Outcome.Answered);
});

test("a failing Ninjalog never changes the answer", async () => {
  const request = requestOf("/api/stories");
  const deferred = [];
  const send = async () => { throw new Error("down"); };
  const response = await timeRequest(request, planRow(request, "/api/stories", HOST), {}, timerFor(ENV_ON, send), (work) => deferred.push(work), async () => new Response("ok", { status: 200 }));
  assert.equal(await response.text(), "ok");
  await quietly(() => Promise.all(deferred));
});

test("a good cover is sent one time in ten with its rate; a failed or hung-up cover is always sent", () => {
  const plan = planRow(requestOf("/x"), `/api/stories/${ID}/cover`, HOST);
  const good = { status: 200, ms: 5, outcome: Outcome.Answered, source: undefined };
  assert.equal(rowFields(plan, good).sampleRate, COVER_SAMPLE_EVERY);
  assert.equal(shouldSend(plan, good, () => 0.05), true);
  assert.equal(shouldSend(plan, good, () => 0.5), false);
  assert.equal(shouldSend(plan, { ...good, status: 404 }, () => 0.99), true);
  assert.equal(shouldSend(plan, { ...good, outcome: Outcome.ClientGone, status: CLIENT_GONE_STATUS }, () => 0.99), true);
  const list = planRow(requestOf("/x"), "/api/stories", HOST);
  assert.equal(shouldSend(list, good, () => 0.99), true);
  assert.equal("sampleRate" in rowFields(list, good), false);
});

test("the speaker routes are the `speaker` client, and an app's platform comes from its label", () => {
  assert.equal(planRow(requestOf("/sonos"), "/sonos", HOST).client, ClientKind.Speaker);
  assert.equal(planRow(requestOf("/alexa"), "/alexa", HOST).client, ClientKind.Speaker);
  assert.equal(planRow(requestOf("/api/stories", { label: "ios/2.0.0/release" }), "/api/stories", HOST).client, ClientKind.Ios);
  assert.equal(planRow(requestOf("/api/stories"), "/api/stories", HOST).client, ClientKind.Other);
});

test("index.ts times only Dino-site API requests, never the campaign host or the other site", () => {
  const source = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  assert.match(source, /if \(url\.hostname === CAMPAIGN_HOST\) return null;/);
  assert.match(source, /site\.product === Product\.DinoReader \? planRow\(request, site\.path, url\.hostname\) : null/);
  assert.match(source, /compatibility|timeRequest\(request, plan, timing, options, \(work\) => ctx\.waitUntil\(work\), serve\)/);
  for (const file of ["../wrangler.jsonc", "../wrangler.workers-dev.jsonc"]) {
    assert.match(readFileSync(new URL(file, import.meta.url), "utf8"), /"compatibility_flags": \["enable_request_signal"\]/, file);
  }
});

// ---- where the list came from (C1 `source`), through the real list code and a real SQLite ----

const idOf = (n) => n.toString(16).padStart(32, "0");
const META = { schemaVersion: 1, title: "Moon Fox", language: "en", version: 1, pageCount: 8, minutes: 4, added: "2020-01-10", addedAt: "2020-01-10T10:00:00.000Z", credits: "c", ageMin: 3, ageMax: 7, author: "Ann", themes: ["bedtime"], bytes: 1000, access: "free" };
const freshBucket = () => fakeBucket(new Map([[idOf(1), META]]), () => []);
const sharedOf = () => {
  const held = new Map();
  return { match: async (key) => held.get(key.url)?.clone(), put: async (key, response) => void held.set(key.url, response) };
};
async function sourceOf(bucket, db, shared) {
  const seen = [];
  const work = [];
  const runtime = { defer: (promise) => void work.push(promise), shared, oldOnlyOnFailure: true, reportSource: (source) => void seen.push(source) };
  const { value } = await quietly(() => handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket, STATS: db }, "", serveObject, undefined, undefined, undefined, runtime));
  await Promise.all(work);
  return { status: value.status, seen };
}

test("source: the first read is the database, the next the isolate's copy, a cold isolate the location's copy", async () => {
  const bucket = freshBucket();
  const db = await filledTables(bucket);
  const shared = sharedOf();
  assert.deepEqual(await sourceOf(bucket, db, shared), { status: 200, seen: [ListSource.Database] });
  assert.deepEqual(await sourceOf(bucket, db, shared), { status: 200, seen: [ListSource.Isolate] });
  const coldBucket = freshBucket();
  await filledTables(coldBucket, db);
  assert.deepEqual(await sourceOf(coldBucket, db, shared), { status: 200, seen: [ListSource.Location] });
});

test("source: tables that cannot be read give the kept file, and with no file a 503 and `none`; each request reports once, on its own", async () => {
  const bucket = freshBucket();
  await filledTables(bucket);
  const broken = { withSession: () => { throw new Error("db down"); }, prepare: () => { throw new Error("db down"); }, batch: async () => { throw new Error("db down"); } };
  const keptBucket = freshBucket();
  await filledTables(keptBucket);
  assert.deepEqual(await sourceOf(keptBucket, broken, sharedOf()), { status: 200, seen: [ListSource.File] });
  const emptyBucket = freshBucket();
  assert.deepEqual(await sourceOf(emptyBucket, broken, sharedOf()), { status: 503, seen: [ListSource.None] });
  const [first, second] = await Promise.all([sourceOf(freshBucket(), await filledTables(freshBucket()), sharedOf()), sourceOf(emptyBucket, broken, sharedOf())]);
  assert.deepEqual([first.seen.length, second.seen.length], [1, 1], "two requests at once never write the same note");
});

// ---- the book update's row (C4) ----

test("each outcome of the update maps to one of four words", () => {
  const run = (outcome, changed = 0, gone = 0) => syncResultOf({ outcome, changed, gone });
  assert.equal(run(SyncOutcome.Done, 2), SyncResultName.Ok);
  assert.equal(run(SyncOutcome.Done, 0, 1), SyncResultName.Ok);
  assert.equal(run(SyncOutcome.Done), SyncResultName.Unchanged);
  assert.equal(run(SyncOutcome.NoBooks), SyncResultName.Refused);
  assert.equal(run(SyncOutcome.TooManyGone), SyncResultName.Refused);
  assert.equal(run(SyncOutcome.Failed), SyncResultName.Failed);
  assert.equal(run(SyncOutcome.NoBinding), SyncResultName.Failed);
});

test("a real update posts one `book_sync` row with its trigger, result, changes, listed count and time", async () => {
  const bucket = freshBucket();
  const db = sqliteD1();
  const { posts, send } = recorder();
  const ticks = [100, 140];
  const first = await quietly(() => timedBookSync({ DOWNLOADS: bucket, STATS: db, ...ENV_ON }, "publish", undefined, send, () => ticks.shift()));
  assert.equal(first.value.outcome, SyncOutcome.Done);
  assert.deepEqual(posts.map(({ timestamp: _at, ...fields }) => fields), [{ "#index": BOOK_SYNC_INDEX, trigger: "publish", result: "ok", changed: 1, listed: 1, ms: 40 }]);
  posts.length = 0;
  await quietly(() => timedBookSync({ DOWNLOADS: bucket, STATS: db, ...ENV_ON }, "hourly", undefined, send));
  assert.deepEqual([posts[0].trigger, posts[0].result, posts[0].changed, posts[0].listed], ["hourly", "unchanged", 0, 1]);
});

test("a refused or failed update is a row too; the switch off sends nothing; the publish call defers its post", async () => {
  const { posts, send } = recorder();
  const noBooks = fakeBucket(new Map(), () => []);
  await quietly(() => timedBookSync({ DOWNLOADS: noBooks, STATS: sqliteD1(), ...ENV_ON }, "hourly", undefined, send));
  assert.equal(posts[0].result, "refused");
  assert.equal(posts[0].listed, 0, "the tables hold no listed book");
  posts.length = 0;
  await quietly(() => timedBookSync({ DOWNLOADS: freshBucket(), ...ENV_ON }, "hourly", undefined, send));
  assert.equal(posts[0].result, "failed");
  assert.equal("listed" in posts[0], false, "no database, no listed count");
  posts.length = 0;
  await quietly(() => timedBookSync({ DOWNLOADS: freshBucket(), STATS: sqliteD1() }, "hourly", undefined, send));
  assert.equal(posts.length, 0, "the switch is off");
  const deferred = [];
  await quietly(() => timedBookSync({ DOWNLOADS: freshBucket(), STATS: sqliteD1(), ...ENV_ON }, "publish", (work) => deferred.push(work), send));
  assert.equal(deferred.length, 1, "the post is handed to waitUntil, so the publish answer never waits for it");
  await Promise.all(deferred);
  assert.equal(posts.length, 1);
  assert.deepEqual(Object.keys(syncFields({ trigger: "hourly", result: "ok", changed: 0, listed: 1, ms: 1 })).sort(), ["changed", "listed", "ms", "result", "trigger"]);
});

test("a call refused for a wrong key is no update and gets no row", async () => {
  const { handleBookSync } = await import("./book-sync.ts");
  const { posts, send } = recorder();
  const real = globalThis.fetch;
  globalThis.fetch = send;
  try {
    const deferred = [];
    const request = new Request("https://x.test/api/stories/sync", { method: "POST", headers: { "X-Book-Sync-Key": "wrong" } });
    const response = await handleBookSync(request, { DOWNLOADS: freshBucket(), STATS: sqliteD1(), BOOK_SYNC_TOKEN: "right", ...ENV_ON }, (work) => deferred.push(work));
    await Promise.all(deferred);
    assert.equal(response.status, 401);
    assert.equal(posts.length, 0);
  } finally {
    globalThis.fetch = real;
  }
});

// ---- Slice 816: the fault code of a Sonos answer reaches the request row (handleSonos and timeRequest together) ----
const SONOS_NS = "http://www.sonos.com/Services/1.1";
const SONOS_HOME = "Sonos_HOME_ONE_abc123";
const SONOS_CALLBACK = "sonos://sonos.com/applink?state=STATE42";

function sonosBody(action, inner = "") {
  return `<?xml version="1.0"?><s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/"><s:Header><credentials xmlns="${SONOS_NS}"><deviceId>XX</deviceId></credentials></s:Header><s:Body><ns:${action} xmlns:ns="${SONOS_NS}">${inner}</ns:${action}></s:Body></s:Envelope>`;
}

function linksDb() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec(readFileSync(new URL("./schema/sonos-homes.sql", import.meta.url), "utf8"));
  const statement = (sql, args = []) => ({
    bind: (...values) => statement(sql, values),
    first: async () => sqlite.prepare(sql).get(...args) ?? null,
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    run: async () => ({ meta: { changes: Number(sqlite.prepare(sql).run(...args).changes) } }),
  });
  return { prepare: (sql) => statement(sql), batch: async (items) => Promise.all(items.map((item) => item.run())) };
}

/** One Sonos POST served the way index.ts does: the callback hands the fault code to the request's own `timing`, and `timeRequest` posts the row. */
async function sonosRow(body, { env = { DOWNLOADS: fakeBucket([]) }, links } = {}) {
  const timing = {};
  const request = new Request(`https://${HOST}/sonos`, { method: "POST", body, headers: { "user-agent": "Sonos/1" } });
  const serve = () => handleSonos(request, env, "", serveObject, undefined, undefined, links, (code) => { timing.fault = code; });
  const result = await timed({ path: "/sonos", timing, serve });
  return { post: result.posts[0], status: result.response.status };
}

test("a Sonos retry answer is a 500 row with fault Client.NOT_LINKED_RETRY", async () => {
  const links = { db: linksDb(), now: () => 1_700_000_000_000, subscription: async () => ({ kind: "no-proof" }) };
  const env = { DOWNLOADS: fakeBucket([]) };
  const link = `<ns:householdId>${SONOS_HOME}</ns:householdId><ns:hardware>x</ns:hardware><ns:callbackPath>${SONOS_CALLBACK}</ns:callbackPath>`;
  const started = await handleSonos(new Request(`https://${HOST}/sonos`, { method: "POST", body: sonosBody("getAppLink", link) }), env, "", serveObject, undefined, undefined, links);
  const code = /<linkCode>([^<]*)<\/linkCode>/.exec(await started.text())[1];
  const token = `<ns:householdId>${SONOS_HOME}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`;
  const { post, status } = await sonosRow(sonosBody("getDeviceAuthToken", token), { env, links });
  assert.equal(status, 500);
  assert.deepEqual({ route: post.route, status: post.status, fault: post.fault }, { route: "sonos", status: 500, fault: "Client.NOT_LINKED_RETRY" });
});

test("an unexpected error in the Sonos call is a row with fault Server.ServiceUnavailable", async () => {
  const down = async () => { throw new Error("bucket down"); };
  const { post, status } = await sonosRow(sonosBody("getLastUpdate"), { env: { DOWNLOADS: { list: down, head: down, get: down } } });
  assert.equal(status, 500);
  assert.equal(post.fault, "Server.ServiceUnavailable");
});

test("a good Sonos answer and another route have no fault field, and a throw outside Sonos is a 500 row with none", async () => {
  const good = await sonosRow(sonosBody("getLastUpdate"));
  assert.equal(good.status, 200);
  assert.equal("fault" in good.post, false);
  const other = await timed({ path: "/api/app-config" });
  assert.equal("fault" in other.posts[0], false);
  const thrown = await timed({ path: "/sonos", serve: async () => { throw new Error("boom"); } });
  assert.equal(thrown.posts[0].status, 500);
  assert.equal("fault" in thrown.posts[0], false);
});

test("rowFields adds fault only when the answer has one; index.ts hands the code to the request's own timing", () => {
  const plan = { route: ApiRoute.Sonos, client: ClientKind.Speaker, build: BuildKind.Unknown, country: "GB", colo: "LHR" };
  const base = { status: 500, ms: 3, outcome: Outcome.Answered, source: undefined };
  assert.equal(rowFields(plan, { ...base, fault: "Client.AuthTokenExpired" }).fault, "Client.AuthTokenExpired");
  assert.equal("fault" in rowFields(plan, base), false);
  const source = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  assert.match(source, /\(code\) => \{ timing\.fault = code; \}\)/);
  assert.match(source, /return serveSonos\(request, url, env, site, ctx, timing\)/);
});
