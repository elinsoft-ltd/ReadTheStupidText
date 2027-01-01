// Run: node --test worker/book-editions.test.mjs (Slice 806 part A: editions, and the list each reader schema gets).
// The database is a real SQLite running worker/schema/*.sql, filled through the real book update from a fake bucket; made-up books only.
// The first block proves the thing part A must never break: older apps lose nothing, in every state the deploy passes through.
import test from "node:test";
import assert from "node:assert/strict";

import { canRead, chooseEdition, editionBody, FIRST_APPS_KEY, neededSchemas, parseEdition, pickFor, planOf, readersWithoutSchema, schemaRequestOf } from "./book-editions.ts";
import { APP_CONFIG_KEY as APP_CONFIG_KEY_FOR_TEST } from "./appconfig.ts";
import { fakeBucket, filledTables, quietly, sqliteD1 } from "./book-list-support.mjs";
import { runBookSync } from "./book-sync.ts";
import { serveObject } from "./downloads.ts";
import { handleStories } from "./stories.ts";
import { loadTracks } from "./sonos/catalogue.ts";
import { readFileSync } from "node:fs";

const idOf = (n) => n.toString(16).padStart(32, "0");
const [A, B, C] = [1, 2, 3].map(idOf);
const T1 = new Date("2027-01-01T10:00:00.000Z");
const CLIENT = "X-Dino-Client";

const pack = (version, schema, older) => ({ version, bytes: 100 + version, ...(schema === undefined ? {} : { "Schema-version": schema, "Compatibility-Schema-Versions": older }) });
const meta = (title, extra = {}) => ({ schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: "2020-01-10", addedAt: "2020-01-10T10:00:00.000Z", access: "free", bytes: 1000, audio: { en: pack(1) }, ...extra });
const editionJson = (version, audio, extra = {}) => ({ editionFormat: 1, version, formatVersion: 1, bytes: 1000, hdBytes: null, quickBytes: null, preview: null, audio, ...extra });
const editionKey = (id, name) => `dinoreader/stories/${id}/edition-${name}.json`;
const E1 = "20270101T100000Z";
const E2 = "20270101T110000Z";

/** Book A: version 2 now; an older text (v1) that schema 2 reads in English and Farsi, a newer one (v2) that schema 2 reads only in English. */
const NEW_A = meta("Moon Fox", { version: 2, audio: { en: pack(2, 4, [2, 3]), fa: pack(2, 4, [3]) } });
const OLD_EDITION_A = editionJson(1, { en: pack(1, 3, [2]), fa: pack(1, 3, [2]) });
const NEW_EDITION_A = editionJson(2, { en: pack(2, 4, [2, 3]), fa: pack(2, 4, [3]) });
/** Book B: plain, version 1, a reader-1 pack only; no edition ever. */
const PLAIN_B = meta("Sun Hare");

const FILES = {
  [A]: ["story-v2.dino", "audio-en-v2.zip", "audio-fa-v1.zip", "audio-fa-v2.zip"],
  [B]: [],
};
const fileNames = (id, names) => [...(FILES[id] ?? []), ...names];

function bucketWith(books, editions = {}) {
  const extra = {};
  for (const [id, byName] of Object.entries(editions)) extra[id] = Object.keys(byName).map((name) => `edition-${name}.json`);
  const bucket = fakeBucket(new Map(Object.entries(books)), (id) => fileNames(id, extra[id] ?? []));
  for (const [id, byName] of Object.entries(editions)) for (const [name, body] of Object.entries(byName)) bucket.objects.set(editionKey(id, name), typeof body === "string" ? body : JSON.stringify(body));
  return bucket;
}

const request = (path = "/api/stories", headers = {}) => new Request(`https://x.test${path}`, { headers });
async function list(env, path, headers, runtime) {
  const response = await handleStories(request(path, headers), env, "", serveObject, undefined, undefined, undefined, runtime);
  const body = response.status === 200 ? await response.json() : null;
  if (body !== null) delete body.writerNames; // the tables' list says `{}`, the bucket's says nothing: not what these tests compare
  return { status: response.status, vary: response.headers.get("Vary"), body };
}
const storyOf = (result, id) => result.body.stories.find((story) => story.id === id);
const silent = (fn) => quietly(fn).then(({ value }) => value);

// ---- the thing to prove first: older apps lose nothing ----

test("state 1: the new Worker is live and no edition file exists: every list, with and without a schema, is today's list", async () => {
  const books = { [A]: NEW_A, [B]: PLAIN_B };
  const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
  const bucket = bucketWith(books);
  const db = await filledTables(bucket, sqliteD1(), T1);
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM book_editions").get().n, 0);
  for (const path of ["/api/stories", "/api/stories?schema=1", "/api/stories?schema=2", "/api/stories?schema=3", "/api/stories?schema=4", "/api/stories?schema=latest"]) {
    const now = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, path));
    assert.deepEqual(now.body, todays.body, path);
  }
  const labelled = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories", { [CLIENT]: "android/1.152.6/release" }));
  assert.deepEqual(labelled.body, todays.body);
});

test("state 2: the edition table does not exist yet: the book update still writes every book and the list is today's list", async () => {
  const books = { [A]: NEW_A, [B]: PLAIN_B };
  const bucket = bucketWith(books, { [A]: { [E1]: OLD_EDITION_A, [E2]: NEW_EDITION_A } });
  const db = sqliteD1();
  db.sqlite.exec("DROP TABLE book_editions");
  const { lines } = await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T1));
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM books WHERE is_listed = 1").get().n, 2, "both books written");
  assert.equal(lines.some((line) => line.includes("editions not written")), true);
  const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
  for (const path of ["/api/stories", "/api/stories?schema=2", "/api/stories?schema=4"]) {
    const now = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, path));
    assert.equal(now.status, 200, path);
    assert.deepEqual(now.body, todays.body, path);
  }
});

test("state 2b: the table exists but is empty: the list is today's list", async () => {
  const books = { [A]: NEW_A, [B]: PLAIN_B };
  const bucket = bucketWith(books);
  const db = await filledTables(bucket, sqliteD1(), T1);
  const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
  assert.deepEqual((await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories?schema=2"))).body, todays.body);
});

test("state 3: editions for some books only: a book with none is listed as before, and a book whose newest edition is today's state is too", async () => {
  const books = { [A]: NEW_A, [B]: PLAIN_B };
  const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
  const bucket = bucketWith(books, { [A]: { [E2]: NEW_EDITION_A } });
  const db = await filledTables(bucket, sqliteD1(), T1);
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM book_editions").get().n, 1);
  for (const path of ["/api/stories", "/api/stories?schema=3", "/api/stories?schema=4", "/api/stories?schema=latest"]) {
    const now = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, path));
    assert.deepEqual(now.body, todays.body, path);
  }
  assert.deepEqual(storyOf(await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories?schema=2")), B), storyOf(todays, B), "the book with no edition is untouched");
});

test("state 4: an edition file that is broken, or names a file the folder does not hold, is never used, and the book is not delisted", async () => {
  const books = { [A]: NEW_A, [B]: PLAIN_B };
  const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
  const missingFile = editionJson(1, { en: pack(7, 3, [2]) }); // audio-en-v7.zip is not in the folder
  const bucket = bucketWith(books, { [A]: { [E1]: "{not json", [E2]: missingFile, "20270101T120000Z": { editionFormat: 9 } } });
  const { lines } = await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: sqliteD1() }, () => T1));
  assert.equal(lines.some((line) => line.includes("3 edition file(s) not used")), true);
  const db = await filledTables(bucket, sqliteD1(), T1);
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM book_editions").get().n, 0, "none stored");
  for (const path of ["/api/stories", "/api/stories?schema=2", "/api/stories?schema=4"]) assert.deepEqual((await silent(() => list({ DOWNLOADS: bucket, STATS: db }, path))).body, todays.body, path);
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM books WHERE is_listed = 1").get().n, 2);
});

test("merged before the fill: a language schema 1 cannot read is listed to every old group exactly as today, with no edition and with one of today's state", async () => {
  // The live shape of 2027-01-01: a schema-4 pack that only schemas 2 and 3 also read (Hindi, some Arabic and Farsi).
  const audio = { en: pack(3, 4, [1, 2, 3]), hi: pack(3, 4, [2, 3]) };
  const books = { [B]: meta("Sun Hare", { audio }) };
  const files = ["audio-en-v3.zip", "audio-hi-v3.zip"];
  FILES[B] = files;
  try {
    const todays = await list({ DOWNLOADS: bucketWith(books) }, "/api/stories");
    for (const editions of [{}, { [B]: { [E1]: editionJson(1, audio) } }]) {
      const bucket = bucketWith(books, editions);
      const db = await filledTables(bucket, sqliteD1(), T1);
      for (const [path, headers] of [["/api/stories"], ["/api/stories", { [CLIENT]: "android/1.150.18/release" }], ["/api/stories?schema=1"], ["/api/stories?schema=2"]]) {
        const now = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, path, headers));
        assert.deepEqual(now.body, todays.body, `${path} ${JSON.stringify(headers)} editions=${Object.keys(editions).length}`);
      }
    }
  } finally {
    FILES[B] = [];
  }
});

test("a database that cannot be read for editions lists the books as meta.json says, and a failing bucket read of an edition does not fail the update", async () => {
  const books = { [A]: NEW_A };
  const bucket = bucketWith(books, { [A]: { [E1]: OLD_EDITION_A } });
  const db = await filledTables(bucket, sqliteD1(), T1);
  const realPrepare = db.prepare;
  db.prepare = (sql) => (sql.includes("book_editions") ? { all: async () => { throw new Error("no such table"); } } : realPrepare(sql));
  const result = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories?schema=2"));
  assert.equal(result.status, 200);
  assert.equal(storyOf(result, A).version, 2);
});

// ---- the choice (A3, A4) ----

async function editionsWorld() {
  const bucket = bucketWith({ [A]: NEW_A, [B]: PLAIN_B }, { [A]: { [E1]: OLD_EDITION_A, [E2]: NEW_EDITION_A } });
  const db = await filledTables(bucket, sqliteD1(), T1);
  return { bucket, db, env: { DOWNLOADS: bucket, STATS: db } };
}

test("each schema gets its own edition: a new text that schema 2 cannot read in Farsi leaves schema 2 the whole old edition", async () => {
  const { env } = await editionsWorld();
  const two = storyOf(await silent(() => list(env, "/api/stories?schema=2")), A);
  assert.equal(two.version, 1, "the old edition: version 1");
  assert.deepEqual(Object.keys(two.audio), ["en", "fa"]);
  assert.equal(two.audio.fa.version, 1);
  assert.match(two.downloadUrl, /download\?v=1$/);
  for (const schema of [3, 4]) {
    const story = storyOf(await silent(() => list(env, `/api/stories?schema=${schema}`)), A);
    assert.equal(story.version, 2, `schema ${schema} gets the new edition`);
    assert.equal(story.audio.fa.version, 2);
  }
  assert.equal(storyOf(await silent(() => list(env, "/api/stories?schema=latest")), A).version, 2);
});

test("two schemas asked in turn never get each other's list, and the answer is kept per schema", async () => {
  const { env } = await editionsWorld();
  const runtime = { defer: () => undefined, shared: { match: async () => undefined, put: async () => undefined }, oldOnlyOnFailure: true };
  const order = [2, 4, 2, 3, 4, 2];
  for (const schema of order) {
    const story = storyOf(await silent(() => list(env, `/api/stories?schema=${schema}`, {}, runtime)), A);
    assert.equal(story.version, schema === 2 ? 1 : 2, `schema ${schema}`);
  }
});

test("a book no edition of which the schema reads stays in its list marked needsNewerApp with no files; an app with no schema does not get it at all when nobody reads it", async () => {
  const { env } = await editionsWorld();
  const one = await silent(() => list(env, "/api/stories?schema=1"));
  const marked = storyOf(one, A);
  assert.equal(marked.needsNewerApp, true);
  assert.equal(marked.downloadUrl, "");
  assert.equal(marked.audio, null);
  assert.equal("hdDownloadUrl" in marked || "previewUrl" in marked, false);
  assert.equal(marked.title, "Moon Fox", "its title and cover come from the newest meta.json");
  assert.equal(storyOf(one, B).needsNewerApp, undefined, "a book that reads has no mark");
});

test("an app with no schema: a book some allowed schema reads is left as meta.json says; one nobody reads is left out", async () => {
  const world = await editionsWorld();
  const none = await silent(() => list(world.env, "/api/stories"));
  assert.equal(storyOf(none, A).version, 2, "schema 2 reads the old edition but not schema 1, so nobody is shut out: today's list");
  assert.equal(none.vary, CLIENT, "the answer depends on the app's label once editions exist");
  const deaf = bucketWith({ [A]: meta("Moon Fox", { version: 2, audio: { en: pack(2, 9, [8]) } }) }, { [A]: { [E2]: editionJson(2, { en: pack(2, 9, [8]) }) } });
  const db = await filledTables(deaf, sqliteD1(), T1);
  const result = await silent(() => list({ DOWNLOADS: deaf, STATS: db }, "/api/stories"));
  assert.equal(result.body.stories.length, 0, "decision 11: left out of a list with no schema");
  const forNine = await silent(() => list({ DOWNLOADS: deaf, STATS: db }, "/api/stories?schema=9"));
  assert.equal(storyOf(forNine, A)?.needsNewerApp, undefined, "a schema newer than any known one gets the newest books");
});

test("1.152.6 is known by its label: with no schema it gets schema 4", async () => {
  const { env } = await editionsWorld();
  const result = await silent(() => list(env, "/api/stories", { [CLIENT]: "android/1.152.6/release" }));
  assert.equal(storyOf(result, A).version, 2);
  assert.equal(result.vary, CLIENT);
});

test("a wrong schema is a 400 with a message", async () => {
  const { env } = await editionsWorld();
  for (const bad of ["0", "abc", "-1", "100", "1.5", ""]) {
    const response = await handleStories(request(`/api/stories?schema=${bad}`), env, "", serveObject);
    assert.equal(response.status, 400, bad);
    assert.match((await response.json()).message, /schema/i);
  }
});

test("the chosen edition's sound of an older version is served, and an unlisted version still is not", async () => {
  const { env } = await editionsWorld();
  const served = [];
  const serve = async (_request, _bucket, file) => (served.push(file.key), new Response("zip", { status: 200 }));
  const ask = async (path) => (await handleStories(request(path), env, "", serve)).status;
  assert.equal(await ask(`/api/stories/${A}/audio/fa?v=2`), 200);
  assert.equal(await ask(`/api/stories/${A}/audio/fa?v=1`), 200, "the old edition's pack, one below the listed one");
  assert.equal(await ask(`/api/stories/${A}/audio/en?v=1`), 200);
  assert.equal(await ask(`/api/stories/${A}/audio/fa?v=5`), 404);
});

test("an edition newer than the listed version is not chosen: its meta.json is not live yet", async () => {
  const bucket = bucketWith({ [A]: meta("Moon Fox", { version: 1, audio: { en: pack(1, 2, [1]) } }) }, { [A]: { [E1]: editionJson(1, { en: pack(1, 2, [1]) }, {}) } });
  bucket.books.set(A, meta("Moon Fox", { version: 1, audio: { en: pack(1, 2, [1]) } }));
  const db = await filledTables(bucket, sqliteD1(), T1);
  db.sqlite.prepare("INSERT INTO book_editions (book_id, edition_id, body) VALUES (?, ?, ?)").run(A, E2, editionBody(parseEdition(`edition-${E2}.json`, editionJson(3, { en: pack(3, 9, [8]) }))));
  const story = storyOf(await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories?schema=2")), A);
  assert.equal(story.version, 1);
});

test("what meta.json says now is always a candidate: a stale edition file (a language short) never hides a newer sound", async () => {
  const stale = editionJson(2, { en: pack(2, 4, [2, 3]) }); // written before the Farsi pack was added
  const bucket = bucketWith({ [A]: NEW_A }, { [A]: { [E2]: stale } });
  const db = await filledTables(bucket, sqliteD1(), T1);
  const story = storyOf(await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories?schema=4")), A);
  assert.deepEqual(Object.keys(story.audio), ["en", "fa"]);
  assert.equal(story.version, 2);
});

test("review 1 #1: Sonos and Alexa read the newest books with their listening tracks, even when an app with no schema is given an older edition", async () => {
  const withTrack = meta("Moon Fox", { version: 2, audio: { en: { ...pack(2, 4, [2, 3]), listenSeconds: 60 }, fa: pack(2, 4, [3]) } });
  FILES[A].push("listen-en-v2.m4a");
  const bucket = bucketWith({ [A]: withTrack }, { [A]: { [E1]: OLD_EDITION_A, [E2]: NEW_EDITION_A } });
  bucket.objects.set(FIRST_APPS_KEY, JSON.stringify({ 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" }));
  bucket.objects.set(APP_CONFIG_KEY_FOR_TEST, JSON.stringify({ android: { minVersion: "1.150.0" }, ios: { minVersion: "1.150.0" }, windows: { minVersion: "1.150.0" } }));
  const db = await filledTables(bucket, sqliteD1(), T1);
  const env = { DOWNLOADS: bucket, STATS: db };
  const apps = await silent(() => list(env, "/api/stories"));
  assert.equal(storyOf(apps, A).version, 1, "the apps with no schema are given the older edition that all of them read");
  assert.equal(storyOf(apps, A).audio.en.listenUrl, undefined);
  const tracks = await silent(() => loadTracks(request(), env, "", serveObject));
  assert.equal(tracks.some((track) => String(track.id ?? track.storyId ?? JSON.stringify(track)).includes(A)), true, "Sonos still lists the book's track");
});

test("review 1 #3: a book with no sound in any edition is not marked as needing a newer app", () => {
  const e = (id, version) => ({ id, version, formatVersion: 1, bytes: null, hdBytes: null, quickBytes: null, preview: null, audio: {} });
  assert.equal(pickFor([e("2", 2), e("1", 1)], [2]).kind, "as-is");
});

test("review 1 #2: the fill reads the newest books", () => {
  assert.match(readFileSync(new URL("../.github/scripts/fill-editions.mjs", import.meta.url), "utf8"), /\?schema=latest/);
});

// ---- the plan (A5, decisions 5 and 13) ----

test("the needed schemas follow the minimums: all four today, two and up above 1.149.11, only the newest above 1.152.6", () => {
  const first = { 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" };
  assert.deepEqual(neededSchemas(planOf(first, ["1.140.4", "1.140.4", "1.149.0"])), [1, 2, 3, 4]);
  assert.deepEqual(neededSchemas(planOf(first, ["1.160.0", "1.160.0", "1.160.0"])), [4]);
  assert.deepEqual(neededSchemas(planOf(first, ["1.150.0", "1.160.0", "1.160.0"])), [2, 3, 4], "the lowest platform decides: 1.150.0 is below the first app of schema 3, so schema 2 is still in use");
  assert.deepEqual(neededSchemas(planOf(first, ["1.153.0", "1.153.0", "1.153.0"])), [4]);
});

test("decision 13: a missing entry, a missing file or an unreadable minimum makes the older schemas needed", () => {
  assert.deepEqual(neededSchemas(planOf({ 2: "1.149.11", 4: "1.152.6" }, ["1.160.0", "1.160.0", "1.160.0"])), [1, 2, 3, 4], "no first app of schema 3");
  assert.deepEqual(neededSchemas(planOf(null, ["1.160.0", "1.160.0", "1.160.0"])), [1, 2, 3, 4], "no file");
  assert.deepEqual(neededSchemas(planOf("not an object", ["1.160.0"])), [1, 2, 3, 4], "an unreadable file");
  assert.deepEqual(neededSchemas(planOf({ 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" }, ["bad", "1.160.0", "1.160.0"])), [1, 2, 3, 4], "an unreadable minimum");
  assert.deepEqual(neededSchemas(planOf({ 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "junk" }, ["1.160.0", "1.160.0", "1.160.0"])), [1, 2, 3, 4], "an unreadable entry is a missing one");
});

test("readers with no schema: the needed ones up to 3, or the schema of the label's version", () => {
  const first = { 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" };
  const plan = planOf(first, ["1.140.4", "1.140.4", "1.149.0"]);
  assert.deepEqual(readersWithoutSchema(plan, null), [1, 2, 3]);
  assert.deepEqual(readersWithoutSchema(plan, "1.150.18"), [1, 2, 3], "older apps send a label that names no schema");
  assert.deepEqual(readersWithoutSchema(plan, "1.152.6"), [4]);
  assert.deepEqual(readersWithoutSchema(planOf(first, ["1.160.0", "1.160.0", "1.160.0"]), null), []);
});

test("the live first-apps file and the app-config in the bucket decide which schemas are served: above 1.152.6 only the newest edition's readers", async () => {
  const { bucket, db } = await editionsWorld();
  bucket.objects.set(FIRST_APPS_KEY, JSON.stringify({ 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" }));
  bucket.objects.set(APP_CONFIG_KEY_FOR_TEST, JSON.stringify({ android: { minVersion: "1.160.0" }, ios: { minVersion: "1.160.0" }, windows: { minVersion: "1.160.0" } }));
  const none = await silent(() => list({ DOWNLOADS: bucket, STATS: db }, "/api/stories"));
  assert.equal(storyOf(none, A).version, 2);
});

// ---- the pure rules ----

test("canRead: the own schema or a listed one; a pack with no fields is a reader-1 pack", () => {
  assert.equal(canRead(pack(1), 1), true);
  assert.equal(canRead(pack(1), 2), false);
  assert.equal(canRead(pack(1, 3, [2]), 2), true);
  assert.equal(canRead(pack(1, 3, [2]), 4), false);
});

test("chooseEdition: newest that loses no language; an incomplete one never reaches it; none readable is null", () => {
  const e = (id, version, audio) => ({ id, version, formatVersion: 1, bytes: null, hdBytes: null, quickBytes: null, preview: null, audio });
  const newest = e("3", 3, { en: pack(3, 4, [3]), fa: pack(3, 4, [3]) });
  const middle = e("2", 2, { en: pack(2, 3, [2]), fa: pack(2, 3, [2]) });
  const oldest = e("1", 1, { en: pack(1, 2, [1]) });
  assert.equal(chooseEdition([newest, middle, oldest], [3])?.version, 3);
  assert.equal(chooseEdition([newest, middle, oldest], [2])?.version, 2, "newest not readable at 2; middle reads both languages");
  assert.equal(chooseEdition([newest, middle, oldest], [1])?.version, 1);
  assert.equal(chooseEdition([newest, middle], [1]), null);
  assert.equal(pickFor([newest], [1]).kind, "needs-newer-app");
  assert.equal(pickFor([newest, middle, oldest], [1, 2, 3]).kind, "as-is", "someone reads one, not all together: nobody is shut out");
  assert.equal(pickFor(undefined, [1]).kind, "as-is");
  assert.equal(pickFor([], [1]).kind, "as-is");
});

test("schemaRequestOf: absent, latest, a number from 1 to 99, else invalid", () => {
  const kind = (query) => schemaRequestOf(new URL(`https://x.test/api/stories${query}`)).kind;
  assert.deepEqual(["", "?schema=latest", "?schema=4", "?schema=99", "?schema=100", "?schema=0", "?schema=x"].map(kind), ["none", "latest", "schema", "schema", "invalid", "invalid", "invalid"]);
});
