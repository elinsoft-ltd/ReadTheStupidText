// Run: node --test worker/stories-catalogue.test.mjs (node 22.18+/24 strip the types of stories.ts).
// Slice 283 F1-F4: the built catalogue survives a failed or slow rebuild, is kept in the Cache API, reads every meta.json at once and logs why a rebuild failed.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";

import { SHARED_SCHEMA_VERSION } from "./book-list.ts";
import { serveObject } from "./downloads.ts";
import { groupFolders, handleStories, insidePictureOf, parseBlurbs, parseMeta, parseThemes, toListItem } from "./stories.ts";
import { storyMetaKey, storyPackageKey } from "./download-keys.mjs";

const MINUTE = 60_000;
const idOf = (n) => n.toString(16).padStart(32, "0");

function metaFor(n) {
  return Buffer.from(JSON.stringify({ schemaVersion: 1, title: `Book ${n}`, language: "en" }));
}

// A just-enough R2 bucket whose list and get can be made to fail or wait, and which counts what it served.
function catalogueBucket(count, { delayMs = 0 } = {}) {
  const objects = new Map();
  for (let n = 1; n <= count; n += 1) {
    objects.set(storyMetaKey(idOf(n)), metaFor(n));
    objects.set(storyPackageKey(idOf(n), 1), Buffer.from("pkg"));
  }
  const state = { fail: false, delayMs, lists: 0, active: 0, maxActive: 0 };
  const bucket = {
    state,
    async list({ prefix }) {
      state.lists += 1;
      if (state.delayMs > 0) await new Promise((resolve) => setTimeout(resolve, state.delayMs));
      if (state.fail) throw new Error("r2 down");
      return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false };
    },
    async get(key) {
      state.active += 1;
      state.maxActive = Math.max(state.maxActive, state.active);
      await new Promise((resolve) => setTimeout(resolve, 5));
      state.active -= 1;
      const body = objects.get(key);
      return body ? { json: async () => JSON.parse(body.toString()) } : null;
    },
  };
  return bucket;
}

function fakeShared() {
  const held = new Map();
  return {
    held,
    async match(request) {
      const hit = held.get(request.url);
      return hit === undefined ? undefined : hit.clone();
    },
    async put(request, response) {
      held.set(request.url, response);
    },
  };
}

function deferred() {
  const work = [];
  return { work, defer: (promise) => work.push(promise) };
}

const list = (bucket, runtime) => handleStories(new Request("https://example.test/api/stories"), { DOWNLOADS: bucket }, "", serveObject, undefined, undefined, undefined, runtime);

function captureWarnings(t) {
  const lines = [];
  t.mock.method(console, "warn", (line) => lines.push(String(line)));
  return lines;
}

function moveClock(t, startAt) {
  let now = startAt;
  t.mock.method(Date, "now", () => now);
  return (ms) => { now += ms; };
}

test("F3: meta.json reads run at a fixed concurrency of 24, not all at once", async () => {
  const bucket = catalogueBucket(60);
  const body = await (await list(bucket)).json();
  assert.equal(body.stories.length, 60);
  assert.equal(bucket.state.maxActive, 24);
});

test("review 1: a caller with a runtime never writes the isolate cache of the callers without one (Alexa)", async () => {
  const bucket = catalogueBucket(2);
  await list(bucket, { defer: deferred().defer, shared: fakeShared() });
  const afterSonos = bucket.state.lists;
  await list(bucket);
  assert.equal(bucket.state.lists, afterSonos + 1, "the first list without a runtime still builds its own");
  await list(bucket);
  assert.equal(bucket.state.lists, afterSonos + 1, "and then caches it for a minute");
});

test("Slice 754 A4: with no shared copy the isolate's own list stands in for a failed rebuild for 30 min, then 503", async (t) => {
  const warnings = captureWarnings(t);
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  const runtime = { defer: deferred().defer };
  await list(bucket, runtime);
  advance(6 * MINUTE);
  bucket.state.fail = true;
  const kept = await list(bucket, runtime);
  assert.equal(kept.status, 200, "the last good list, not a 503");
  assert.equal((await kept.json()).stories.length, 2);
  assert.equal(warnings.filter((line) => line.includes("catalogue rebuild failed")).length, 1, "the failure is logged");
  advance(25 * MINUTE);
  assert.equal((await list(bucket, runtime)).status, 503, "a list older than 30 min is not served");
});

// Slice 754 A1. In the Worker an ended request's R2 reads never settle, and the runtime kills whoever waits on them. Node has no such
// runtime, so here the ended request's `list` never settles and "never answered" stands for the 500.
function endFirstRequest(bucket) {
  const real = bucket.list;
  let ended = false;
  bucket.list = (options) => {
    if (ended) return real(options);
    ended = true;
    bucket.state.lists += 1;
    return new Promise(() => {});
  };
}

async function answered(response) {
  let timer = null;
  const never = new Promise((_, reject) => { timer = setTimeout(() => reject(new Error("never answered: waits on the ended request")), 2000); });
  try {
    return await Promise.race([response, never]);
  } finally {
    clearTimeout(timer);
  }
}

for (const [who, runtimeOf] of [["the apps and Sonos", () => ({ defer: deferred().defer, shared: fakeShared() })], ["Alexa (no runtime)", () => undefined]]) {
  test(`Slice 754 A1/A2: a first request that ends early never breaks the next: ${who}`, async () => {
    const bucket = catalogueBucket(2);
    endFirstRequest(bucket);
    const runtime = runtimeOf();
    void list(bucket, runtime);
    for (let n = 0; n < 3; n += 1) {
      const next = await answered(list(bucket, runtime));
      assert.equal(next.status, 200);
      assert.equal((await next.json()).stories.length, 2);
    }
    assert.equal(bucket.state.lists, 2, "the ended one and one rebuild, then the kept list");
  });
}

test("Slice 754 A2: a refresh that ends early is replaced once its note is 10 s old", async (t) => {
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  const runtime = { defer: deferred().defer, shared: fakeShared() };
  await list(bucket, runtime);
  endFirstRequest(bucket);
  advance(2 * MINUTE);
  assert.equal((await answered(list(bucket, runtime))).status, 200, "served from the copy; its refresh never ends");
  await answered(list(bucket, runtime));
  assert.equal(bucket.state.lists, 2, "no second refresh while the first may still run");
  advance(11_000);
  await answered(list(bucket, runtime));
  assert.equal(bucket.state.lists, 3, "the dead refresh is given up");
});

test("Slice 754 A2: many requests at once with a held list start one rebuild and each gets the list", async (t) => {
  const advance = moveClock(t, Date.now());
  for (const age of [2 * MINUTE, 10 * MINUTE]) {
    const bucket = catalogueBucket(2);
    const later = deferred();
    const runtime = { defer: later.defer, shared: fakeShared() };
    await list(bucket, runtime);
    await Promise.all(later.work);
    advance(age);
    const answers = await Promise.all(Array.from({ length: 30 }, () => list(bucket, runtime)));
    assert.ok(answers.every((answer) => answer.status === 200));
    assert.equal(bucket.state.lists, 2, "the first list and one rebuild");
    await Promise.all(later.work);
  }
});

test("Slice 754 A2: an older build that ends last never replaces the isolate's newer list", async (t) => {
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  const runtime = { defer: deferred().defer };
  const real = bucket.list;
  let release = null;
  bucket.list = async (options) => {
    bucket.list = real;
    const before = await real(options);
    await new Promise((resolve) => { release = resolve; });
    return { ...before, objects: before.objects.filter(({ key }) => key.includes(idOf(1))) };
  };
  const slow = list(bucket, runtime);
  while (release === null) await new Promise((resolve) => setTimeout(resolve, 1));
  advance(1000);
  await answered(list(bucket, runtime));
  release();
  assert.equal((await (await slow).json()).stories.length, 1, "the slow request gets what it read");
  assert.equal((await (await list(bucket, runtime)).json()).stories.length, 2, "the newer list is kept");
});

test("Slice 754 A3: a new or removed book shows within 5 minutes, and the refresh runs after the answer", async (t) => {
  const advance = moveClock(t, Date.now());
  const shared = fakeShared();
  const later = deferred();
  const titles = async (bucket) => (await (await list(bucket, { defer: later.defer, shared })).json()).stories.length;
  assert.equal(await titles(catalogueBucket(3)), 3);
  await Promise.all(later.work);
  advance(4 * MINUTE);
  const removed = catalogueBucket(2);
  assert.equal(await titles(removed), 3, "the 4-minute copy, at once");
  await Promise.all(later.work);
  assert.equal(await titles(removed), 2, "refreshed after that answer");
  advance(5 * MINUTE);
  assert.equal(await titles(catalogueBucket(4)), 4, "a 5-minute copy is never the first answer");
});

test("Slice 754 A3: index.ts gives the apps' list the shared copy", () => {
  // worker/index.ts uses extensionless imports, so node cannot load it here: its wiring is pinned by reading the source (as book-links.test.mjs does).
  const source = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  assert.match(source, /return handleStories\(.*paid\.subscription, appsCatalogueFor\(ctx, timing\), paid\.purchaseTest\);/);
  assert.match(source, /defer: \(work\) => ctx\.waitUntil\(work\), shared: caches\.default/);
  assert.match(source, /return \{ \.\.\.catalogueFor\(ctx\), oldOnlyOnFailure: true, reportSource: /, "the apps' list (Slice 786 C1 adds this request's own source note)");
  assert.match(source, /const catalogue = catalogueFor\(ctx\);/, "Sonos keeps the 3 s budget");
});

// A colo whose shared copy holds 2 books and is 6 minutes old.
async function sixMinuteCopy(t) {
  const advance = moveClock(t, Date.now());
  const shared = fakeShared();
  const first = deferred();
  await list(catalogueBucket(2), { defer: first.defer, shared });
  await Promise.all(first.work);
  advance(6 * MINUTE);
  return shared;
}

// Two requests at once: the second one arrives while the first one's rebuild runs.
async function twoAtOnce(bucket, runtime) {
  const answers = await Promise.all([list(bucket, runtime), list(bucket, runtime)]);
  assert.deepEqual(answers.map((answer) => answer.status), [200, 200]);
  return Promise.all(answers.map(async (answer) => (await answer.json()).stories.length));
}

for (const [who, oldOnlyOnFailure, books, rebuilds] of [["the apps wait for the new list", true, 3, 2], ["Sonos answers from the copy", false, 2, 1]]) {
  test(`Slice 754 A4/A5: a 6-minute copy and a slow rebuild: ${who}`, async (t) => {
    const later = deferred();
    const runtime = { defer: later.defer, shared: await sixMinuteCopy(t), rebuildBudgetMs: 20, oldOnlyOnFailure };
    const slow = catalogueBucket(3, { delayMs: 300 });
    assert.deepEqual(await twoAtOnce(slow, runtime), [books, books]);
    assert.equal(slow.state.lists, rebuilds);
    await Promise.all(later.work);
  });
}

test("Slice 754 A4: the apps get the old copy when their slow rebuild fails", async (t) => {
  captureWarnings(t);
  const later = deferred();
  const runtime = { defer: later.defer, shared: await sixMinuteCopy(t), rebuildBudgetMs: 20, oldOnlyOnFailure: true };
  const failing = catalogueBucket(3, { delayMs: 100 });
  failing.state.fail = true;
  assert.deepEqual(await twoAtOnce(failing, runtime), [2, 2]);
  assert.equal(failing.state.lists, 2, "each tried its own rebuild first");
  await Promise.all(later.work);
});

// The next `list` of the bucket fails when the returned function is called.
function holdNextList(bucket) {
  const real = bucket.list;
  let fail = null;
  bucket.list = () => {
    bucket.list = real;
    return new Promise((_, reject) => { fail = reject; });
  };
  return async () => {
    while (fail === null) await new Promise((resolve) => setTimeout(resolve, 1));
    return () => fail(new Error("r2 hiccup"));
  };
}

for (const [from, sharedOf, otherOf] of [["the isolate's list", () => undefined, (bucket) => bucket], ["the shared copy", fakeShared, () => catalogueBucket(2)]]) {
  test(`Slice 754 A4: a failed build with no list held takes one stored meanwhile: ${from}`, async (t) => {
    captureWarnings(t);
    const later = deferred();
    const runtime = { defer: later.defer, shared: sharedOf() };
    const bucket = catalogueBucket(2);
    const held = holdNextList(bucket);
    const first = list(bucket, runtime);
    const fail = await held();
    assert.equal((await list(otherOf(bucket), runtime)).status, 200);
    await Promise.all(later.work.slice(1)); // the first one's rebuild is still running
    fail();
    const response = await first;
    assert.equal(response.status, 200);
    assert.equal((await response.json()).stories.length, 2);
  });
}

// The module-level variables of a file whose type, or an interface of the same file it names, holds a promise. Functions are not variables.
// Limits: it reads declared types in .ts files only; it misses an inferred type, `ReturnType<typeof x>`, a `;` or `=>` inside the type, an imported or one-line holder type, a static field and any .mjs module.
function keptPromises(source) {
  const code = source.replace(/\/\*[\s\S]*?\*\//g, "").replace(/(?<!:)\/\/.*$/gm, ""); // a "https://" stays
  const holders = [...code.matchAll(/^(?:export )?(?:interface|type) (\w+)[^{\n]*\{([\s\S]*?)^\}/gm)].filter(([, , body]) => /^\s+(?:readonly )?\w+\??:(?!.*=>).*Promise</m.test(body)).map(([, name]) => name);
  const promised = new RegExp(`\\b(?:${["Promise", ...holders].join("|")})\\b`);
  return [...code.matchAll(/^(?:export )?(?:const|let|var) (\w+)([^;]*);/gm)].filter(([, , rest]) => !rest.includes("=>") && promised.test(rest)).map(([, name]) => name);
}

test("Slice 754 A5: no module-level variable or map in worker/ holds a promise", () => {
  assert.deepEqual(keptPromises("const pending = new WeakMap<R2Bucket, Promise<X | null>>();\nlet last: Promise<X> | null = null;\nconst sleep = (ms: number): Promise<void> => new Promise((r) => r());\nconst ok = new Map<string, number>();"), ["pending", "last"]);
  assert.deepEqual(keptPromises("interface Held {\n  readonly at: number;\n  readonly work: Promise<X>;\n}\ninterface Port {\n  ask(): Promise<X>;\n  readonly go: () => Promise<X>;\n}\nconst held = new Map<string, Held>();\nconst ports = new Map<string, Port>();"), ["held"]);
  const folder = new URL("./", import.meta.url);
  const files = readdirSync(folder, { recursive: true }).filter((file) => file.endsWith(".ts"));
  assert.ok(files.length > 30, "the worker's files were found");
  const kept = files.flatMap((file) => keptPromises(readFileSync(new URL(file.replaceAll("\\", "/"), folder), "utf8")).map((name) => `${file}: ${name}`));
  assert.deepEqual(kept, [], "a promise dies with the request that made it; keep the finished data instead");
});

test("F1: a failed rebuild serves the last good list and says why (F4)", async (t) => {
  const warnings = captureWarnings(t);
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(3);
  const runtime = { defer: deferred().defer, shared: fakeShared() };
  const first = await (await list(bucket, runtime)).json();
  advance(10 * MINUTE);
  bucket.state.fail = true;
  const response = await list(bucket, runtime);
  assert.equal(response.status, 200);
  assert.deepEqual(await response.json(), first);
  assert.equal(warnings.filter((line) => line.includes("catalogue rebuild failed: Error")).length, 1, "one line per failure");
});

test("F5: after a failed rebuild R2 is left alone for 30 s, then tried again", async (t) => {
  captureWarnings(t);
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  const runtime = { defer: deferred().defer, shared: fakeShared() };
  await list(bucket, runtime);
  advance(10 * MINUTE);
  bucket.state.fail = true;
  await list(bucket, runtime);
  const afterFailure = bucket.state.lists;
  advance(20_000);
  await list(bucket, runtime);
  assert.equal(bucket.state.lists, afterFailure, "no new R2 list inside the back-off");
  advance(11_000);
  bucket.state.fail = false;
  await list(bucket, runtime);
  assert.equal(bucket.state.lists, afterFailure + 1, "tried again after the back-off");
});

test("F1: with no runtime a failed rebuild is a 503 and the next call rebuilds, exactly as on main", async (t) => {
  const warnings = captureWarnings(t);
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  assert.equal((await list(bucket)).status, 200);
  advance(2 * MINUTE);
  bucket.state.fail = true;
  assert.equal((await list(bucket)).status, 503, "no stale list without a runtime");
  assert.equal((await list(bucket)).status, 503, "no back-off without a runtime");
  bucket.state.fail = false;
  const recovered = await list(bucket);
  assert.equal(recovered.status, 200, "no stuck pending rebuild");
  assert.equal((await recovered.json()).stories.length, 2);
  assert.deepEqual(warnings, [], "this path logs nothing");
});

test("F2: a shared copy from another schema version or with a broken entry is ignored", async () => {
  const shared = fakeShared();
  const key = `https://catalogue.internal/dino/stories-entries/v${SHARED_SCHEMA_VERSION}`;
  const body = (extra) => new Response(JSON.stringify({ at: Date.now(), entries: [{}], ...extra }));
  // Slice 786 B: a copy another Worker version left (v5 held a list built from the bucket) is never read.
  for (const copy of [body({ v: 0 }), body({ v: 1 }), body({ v: 5 }), body({ v: SHARED_SCHEMA_VERSION, entries: "x" })]) {
    shared.held.set(key, copy);
    const bucket = catalogueBucket(2);
    const response = await list(bucket, { defer: deferred().defer, shared });
    assert.equal((await response.json()).stories.length, 2, "rebuilt from R2, not served from the broken copy");
  }
});

test("F3: a slower, older build never replaces a newer shared copy", async (t) => {
  const advance = moveClock(t, Date.now());
  const shared = fakeShared();
  const url = new Request(`https://catalogue.internal/dino/stories-entries/v${SHARED_SCHEMA_VERSION}`);
  const newer = deferred();
  await list(catalogueBucket(3), { defer: newer.defer, shared });
  await Promise.all(newer.work);
  const stored = await (await shared.match(url)).json();
  advance(-5000);
  const older = deferred();
  await list(catalogueBucket(1), { defer: older.defer, shared });
  await Promise.all(older.work);
  const after = await (await shared.match(url)).json();
  assert.equal(after.at, stored.at);
  assert.equal(after.entries.length, 3);
});

test("F9: a shared copy older than the hold is not used (Slice 436 C1)", async (t) => {
  const advance = moveClock(t, Date.now());
  const shared = fakeShared();
  const first = deferred();
  await list(catalogueBucket(2), { defer: first.defer, shared });
  await Promise.all(first.work);
  advance(31 * MINUTE);
  const body = await (await list(catalogueBucket(3), { defer: deferred().defer, shared })).json();
  assert.equal(body.stories.length, 3, "rebuilt from R2, not the 31-minute-old copy");
});

test("Slice 436 C1: a copy 6 minutes old is rebuilt before the answer, and is still the fallback when that rebuild fails", async (t) => {
  const advance = moveClock(t, Date.now());
  const shared = fakeShared();
  const first = deferred();
  await list(catalogueBucket(2), { defer: first.defer, shared });
  await Promise.all(first.work);
  advance(6 * MINUTE);
  const fresh = await (await list(catalogueBucket(3), { defer: deferred().defer, shared })).json();
  assert.equal(fresh.stories.length, 3, "past the fresh window a new book shows at once");
  const failing = catalogueBucket(4);
  failing.state.fail = true;
  advance(6 * MINUTE);
  const fallback = await list(failing, { defer: deferred().defer, shared });
  assert.equal(fallback.status, 200, "the last good list, not a 503");
  assert.equal((await fallback.json()).stories.length, 3);
});

test("F4: with no list ever read a failed rebuild is a 503 that names its cause in the log", async (t) => {
  const warnings = captureWarnings(t);
  const bucket = catalogueBucket(2);
  bucket.state.fail = true;
  assert.equal((await list(bucket, { defer: deferred().defer })).status, 503);
  assert.ok(warnings.some((line) => line.includes("catalogue rebuild failed: Error")));
  assert.ok(warnings.every((line) => !line.includes("r2 down")), "only the error's name is logged");
});

test("F1: a rebuild past the budget answers with the last good list while it finishes", async (t) => {
  const warnings = captureWarnings(t);
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(3);
  const later = deferred();
  const runtime = { defer: later.defer, rebuildBudgetMs: 20, shared: fakeShared() };
  const first = await (await list(bucket, runtime)).json();
  advance(10 * MINUTE);
  bucket.state.delayMs = 300;
  const started = performance.now();
  const body = await (await list(bucket, runtime)).json();
  assert.ok(performance.now() - started < 250, "answered before the slow rebuild finished");
  assert.deepEqual(body, first);
  await Promise.all(later.work);
});

test("F2: a new isolate answers from the shared Cache API copy without waiting for R2", async () => {
  const shared = fakeShared();
  const first = deferred();
  const warm = catalogueBucket(4);
  const built = await (await list(warm, { defer: first.defer, shared })).json();
  await Promise.all(first.work);
  assert.equal(shared.held.size, 1, "the built list was put into the shared cache");

  const second = deferred();
  const cold = catalogueBucket(4, { delayMs: 300 });
  const started = performance.now();
  const body = await (await list(cold, { defer: second.defer, shared })).json();
  assert.ok(performance.now() - started < 250, "no rebuild on the request path");
  assert.deepEqual(body, built);
  await Promise.all(second.work);
  assert.equal(cold.state.lists, 1, "the refresh ran after the answer");
});

test("F2: a broken Cache API never fails the list", async (t) => {
  const warnings = captureWarnings(t);
  const shared = { async match() { throw new Error("cache down"); }, async put() { throw new Error("cache down"); } };
  const body = await (await list(catalogueBucket(2), { shared })).json();
  assert.equal(body.stories.length, 2);
  assert.ok(warnings.some((line) => line.includes("shared read failed")));
  assert.ok(warnings.some((line) => line.includes("shared write failed")));
});

test("without a runtime the list is cached for a minute and rebuilt after it, as before", async (t) => {
  const advance = moveClock(t, Date.now());
  const bucket = catalogueBucket(2);
  await list(bucket);
  await list(bucket);
  assert.equal(bucket.state.lists, 1);
  advance(2 * MINUTE);
  await list(bucket);
  assert.equal(bucket.state.lists, 2);
});

// Slice 648 A1: blurbs and themes pass through from meta.json to the list line.
const BASE_META = { schemaVersion: 1, title: "Bear", language: "en" };

test("blurbs keep only text values within the limit, and none at all reads as null", () => {
  assert.deepEqual(parseBlurbs({ en: " A small dino. ", fa: "x", de: "", fr: 5 }), { en: "A small dino.", fa: "x" });
  assert.equal(parseBlurbs({ en: "x".repeat(301) }), null, "over the 300 limit");
  for (const bad of [undefined, null, "text", ["a"], {}]) assert.equal(parseBlurbs(bad), null, String(bad));
});

test("themes keep only the closed set, once each, at most two", () => {
  assert.deepEqual(parseThemes(["bedtime", "scary", "bedtime", "funny", "animals"]), ["bedtime", "funny"]);
  assert.deepEqual(parseThemes(["fairy-tales"]), ["fairy-tales"]);
  assert.deepEqual(parseThemes(["Bedtime", 7, null]), [], "case matters on the wire; builder writes the ids");
  for (const bad of [undefined, null, "bedtime", {}]) assert.deepEqual(parseThemes(bad), [], String(bad));
});

test("the list line carries blurbs and themes, or null and an empty list for an older meta", () => {
  const withBoth = toListItem({ id: idOf(1), meta: parseMeta({ ...BASE_META, blurbs: { en: "A small dino." }, themes: ["funny"] }), version: 1, hasCover: false }, "");
  assert.deepEqual(withBoth.blurbs, { en: "A small dino." });
  assert.deepEqual(withBoth.themes, ["funny"]);
  const older = toListItem({ id: idOf(1), meta: parseMeta(BASE_META), version: 1, hasCover: false }, "");
  assert.equal(older.blurbs, null);
  assert.deepEqual(older.themes, []);
});

test("an inside file name is read only for 1 to 3, and the folder remembers which it holds", () => {
  assert.equal(insidePictureOf("inside-2.jpg"), 2);
  for (const bad of ["inside-0.jpg", "inside-4.jpg", "inside-2.png", "inside-12.jpg", "cover.jpg"]) assert.equal(insidePictureOf(bad), null, bad);
  const keys = ["inside-3.jpg", "inside-1.jpg", "cover.jpg", "story-v1.dino", "meta.json"].map((file) => `dinoreader/stories/${idOf(1)}/${file}`);
  assert.deepEqual(groupFolders(keys).get(idOf(1)).inside.toSorted(), [1, 3]);
});
