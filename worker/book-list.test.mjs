// Run: node --test worker/book-list.test.mjs (Slice 786 part B: the list read from the tables, the kept list file, the tags, the sale notices).
// The database is a real SQLite running worker/schema/*.sql, filled through the real book update from a fake bucket; made-up books only.
import test from "node:test";
import assert from "node:assert/strict";

import { LIST_FILE_KEY, SHARED_SCHEMA_VERSION, readListFile, writeListFile } from "./book-list.ts";
import { fakeBucket, filledTables, quietly, sqliteD1 } from "./book-list-support.mjs";
import { runBookSync } from "./book-sync.ts";
import { STORIES_PREFIX } from "./download-keys.mjs";
import { serveObject } from "./downloads.ts";
import { loadTracks } from "./sonos/catalogue.ts";
import { bookResolverOverTables } from "./store-notifications/books.ts";
import { groupFolders, handleStories, parseStoryKey, refreshStoreTags } from "./stories.ts";

const idOf = (n) => n.toString(16).padStart(32, "0");
const [A, B, C, D] = [1, 2, 3, 4].map(idOf);
const T1 = new Date("2026-12-31T10:00:00.000Z");
const T2 = new Date("2026-12-31T11:00:00.000Z");

const metaOf = (title, day, extra = {}) => ({
  schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: `2020-01-${day}`, addedAt: `2020-01-${day}T10:00:00.000Z`, credits: `${title} credit`,
  ageMin: 3, ageMax: 7, author: "Ann Writer", titles: { fa: `${title} fa`, de: `${title} de` }, creditsByLanguage: { fa: `${title} credit fa` }, blurbs: { en: `${title} blurb`, fa: `${title} blurb fa` },
  themes: ["bedtime", "funny"], audio: { en: { version: 1, bytes: 100, listenSeconds: 90, "Schema-version": 2, "Compatibility-Schema-Versions": [1] }, fa: { version: 1, bytes: 120 } },
  bytes: 1000, hdBytes: 3000, quickBytes: 500, access: "free", ...extra,
});

const BOOKS = {
  [A]: metaOf("Moon Fox", "10", { authors: ["Ann Writer", "Bo Writer"] }),
  [B]: metaOf("Sun Hare", "09", { access: "paid", productId: "uk.sirous.dinoreader.book.sun_hare", author: "Traditional", ageMin: null, ageMax: null }),
  [C]: metaOf("Star Owl", "08", { hdBytes: undefined, quickBytes: undefined, titles: undefined, creditsByLanguage: undefined, blurbs: undefined, themes: [], audio: undefined, credits: undefined }),
  // hd listed but never uploaded; a free book still carries its own product id, as every shipped meta does
  [D]: metaOf("Cloud Bear", "07", { hdBytes: 9000, version: 2, audio: { en: { version: 1, bytes: 100 } }, productId: "uk.sirous.dinoreader.book.cloud_bear" }),
};
const FILES = {
  [A]: ["story-v1.hd.dino", "story-v1.quick.dino", "audio-fa-v1.zip", "listen-en-v1.m4a", "inside-1.jpg", "inside-2.jpg"],
  [B]: ["preview-v1.dino", "preview-audio-en-v1.zip", "story-v1.hd.dino", "story-v1.quick.dino"],
  [C]: [],
  [D]: ["story-v2.dino"],
};
const bucketOf = (books = BOOKS) => fakeBucket(new Map(Object.entries(books)), (id) => FILES[id] ?? []);

const request = (path = "/api/stories") => new Request(`https://x.test${path}`);
async function list(env, runtime) {
  const response = await handleStories(request(), env, "", serveObject, undefined, undefined, undefined, runtime);
  return { status: response.status, stories: response.status === 200 ? (await response.json()).stories : null };
}
const withoutAuthors = (stories) => stories.map(({ authors: _authors, ...rest }) => rest);

function fakeShared() {
  const held = new Map();
  return { held, match: async (key) => held.get(key.url)?.clone(), put: async (key, response) => void held.set(key.url, response) };
}
const runtimeOf = (work = []) => ({ defer: (promise) => void work.push(promise), shared: fakeShared(), oldOnlyOnFailure: true });

test("the list built from the tables is the list built from the bucket, field for field (writers aside)", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const fromBucket = await list({ DOWNLOADS: bucketOf() });
  const fromTables = await list({ DOWNLOADS: bucket, STATS: db });
  assert.equal(fromTables.status, 200);
  assert.equal(fromTables.stories.length, 4);
  assert.deepEqual(fromTables.stories.map((story) => story.title), fromBucket.stories.map((story) => story.title), "same books in the same order");
  assert.deepEqual(withoutAuthors(fromTables.stories), withoutAuthors(fromBucket.stories));
  const [moon] = fromTables.stories.filter((story) => story.id === A);
  assert.deepEqual(moon.authors, ["Ann Writer", "Bo Writer"], "the writers come from book_authors, in order");
  assert.equal(moon.hdDownloadUrl !== undefined && moon.quickDownloadUrl !== undefined, true);
  const [cloud] = fromTables.stories.filter((story) => story.id === D);
  assert.equal("hdDownloadUrl" in cloud, false, "a listed pack nobody uploaded is not offered, on either side");
  assert.equal(cloud.productId, "uk.sirous.dinoreader.book.cloud_bear", "a free book keeps its own product id (review finding 1)");
  assert.equal(cloud.productId, fromBucket.stories.find((story) => story.id === D).productId);
  assert.equal(await bookResolverOverTables(db)("uk.sirous.dinoreader.book.cloud_bear"), D, "and its sale is counted");
});

test("the Sonos tracks built from the tables are the tracks built from the bucket", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const tracksOf = async (env) => (await loadTracks(request(), env, "", serveObject)).map(({ ...track }) => track);
  assert.deepEqual(await tracksOf({ DOWNLOADS: bucket, STATS: db }), await tracksOf({ DOWNLOADS: bucketOf() }));
});

test("no customer request lists the bucket when there is a database: the app, Sonos, the daily tags and the sale notices", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  bucket.lists = 0;
  assert.equal((await list({ DOWNLOADS: bucket, STATS: db })).status, 200);
  assert.equal((await list({ DOWNLOADS: bucket, STATS: db }, runtimeOf())).status, 200);
  await loadTracks(request(), { DOWNLOADS: bucket, STATS: db }, "", serveObject, runtimeOf());
  await bookResolverOverTables(db)("uk.sirous.dinoreader.book.sun_hare");
  await refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-31T04:17:00Z"));
  assert.equal(bucket.lists, 0, "not one bucket.list call");
});

test("when the database throws, the list is served from the kept file, whatever its age, with one log line", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const before = await list({ DOWNLOADS: bucket, STATS: db });
  db.state.failRead = true;
  for (const runtime of [undefined, runtimeOf()]) {
    const cold = Object.assign(bucketOf(), { objects: bucket.objects }); // a new isolate: nothing held, only the kept file
    const { value, lines } = await quietly(() => list({ DOWNLOADS: cold, STATS: db }, runtime));
    assert.equal(value.status, 200);
    assert.deepEqual(value.stories, before.stories, "the same list the tables gave");
    assert.equal(lines.filter((line) => /served from the kept file/.test(line)).length, 1);
    assert.equal(cold.lists, 0, "the bucket is not listed");
  }
});

test("a kept file of any age is served", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const file = JSON.parse(bucket.objects.get(LIST_FILE_KEY));
  bucket.objects.set(LIST_FILE_KEY, JSON.stringify({ ...file, at: Date.parse("2026-01-01T00:00:00Z") }));
  db.state.failRead = true;
  const { value, lines } = await quietly(() => list({ DOWNLOADS: bucket, STATS: db }));
  assert.equal(value.stories.length, 4);
  assert.match(lines.find((line) => /kept file/.test(line)), /minutes ago/);
});

test("an empty table is never served as an empty store: the kept file answers, and with none the answer is 503", async () => {
  const bucket = bucketOf();
  await filledTables(bucket);
  const empty = sqliteD1();
  const { value: served } = await quietly(() => list({ DOWNLOADS: bucket, STATS: empty }));
  assert.equal(served.status, 200);
  assert.equal(served.stories.length, 4);
  const { value: none } = await quietly(() => list({ DOWNLOADS: bucketOf(), STATS: sqliteD1() }));
  assert.equal(none.status, 503, "no tables rows and no file: unavailable, not an empty list");
});

test("the database throws and there is no kept file: 503, and the bucket is never listed", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  bucket.objects.delete(LIST_FILE_KEY);
  bucket.lists = 0;
  db.state.failRead = true;
  for (const runtime of [undefined, runtimeOf()]) {
    const { value } = await quietly(() => list({ DOWNLOADS: bucket, STATS: db }, runtime));
    assert.equal(value.status, 503);
  }
  assert.equal(bucket.lists, 0);
});

test("a kept file of another schema version, or an empty or broken one, is no file", async () => {
  const bucket = bucketOf();
  await filledTables(bucket);
  const file = JSON.parse(bucket.objects.get(LIST_FILE_KEY));
  for (const body of [{ ...file, v: SHARED_SCHEMA_VERSION - 2 }, { ...file, entries: [] }, { ...file, entries: [{}] }, "not json"]) {
    bucket.objects.set(LIST_FILE_KEY, typeof body === "string" ? body : JSON.stringify(body));
    assert.equal(await readListFile(bucket), null);
  }
  bucket.failGet = true;
  assert.equal(await readListFile(bucket), null, "a throwing bucket is no file either");
});

test("after the deploy, before the first book update, the kept file written before editions (version 8) answers an outage; the next update rewrites it", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const before = await list({ DOWNLOADS: bucket, STATS: db });
  bucket.objects.set(LIST_FILE_KEY, JSON.stringify({ ...JSON.parse(bucket.objects.get(LIST_FILE_KEY)), v: 8 }));
  db.state.failRead = true;
  const cold = Object.assign(bucketOf(), { objects: bucket.objects });
  const { value } = await quietly(() => list({ DOWNLOADS: cold, STATS: db }));
  assert.equal(value.status, 200);
  assert.deepEqual(value.stories, before.stories);
  db.state.failRead = false;
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T2));
  assert.equal(JSON.parse(bucket.objects.get(LIST_FILE_KEY)).v, SHARED_SCHEMA_VERSION);
});

test("the kept file is written after a change, when it is missing, and after the daily tags; never from an empty list", async () => {
  const bucket = bucketOf();
  const db = sqliteD1();
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T1));
  assert.equal(bucket.puts, 1, "the first run changed every book");
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T2));
  assert.equal(bucket.puts, 1, "nothing changed and the file is there: not written again");
  bucket.objects.delete(LIST_FILE_KEY);
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T2));
  assert.equal(bucket.puts, 2, "nothing changed but the file does not exist yet: written");
  bucket.books.set(A, { ...BOOKS[A], title: "Moon Fox Again" });
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T2));
  assert.equal(bucket.puts, 3, "a changed book: written");
  await quietly(() => refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-31T04:17:00Z")));
  assert.equal(bucket.puts, 4, "after the daily tags");
  const file = await readListFile(bucket);
  assert.equal(file.entries.some((entry) => entry.meta.title === "Moon Fox Again"), true);
  assert.equal(await writeListFile(bucket, []), false);
  assert.equal(bucket.puts, 4, "an empty list is never written");
});

test("the kept file is read from the primary after a write, a customer's list from any read copy (review finding 3)", async () => {
  const bucket = bucketOf();
  const db = sqliteD1();
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T1));
  assert.deepEqual(db.state.constraints, ["first-primary", "first-primary"], "the update's own read for the file (the books, then their editions, Slice 806)");
  db.state.constraints.length = 0;
  await list({ DOWNLOADS: bucket, STATS: db });
  assert.deepEqual(db.state.constraints, ["first-unconstrained", "first-unconstrained"]);
  db.state.constraints.length = 0;
  await quietly(() => refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-31T04:17:00Z")));
  assert.deepEqual(db.state.constraints, ["first-primary", "first-primary"], "and after the daily tags");
});

test("the kept file sits outside the stories folder: no listing, verify or delisting reads it as a book", async () => {
  const bucket = bucketOf();
  await filledTables(bucket);
  assert.equal(LIST_FILE_KEY.startsWith(STORIES_PREFIX), false);
  assert.equal(parseStoryKey(LIST_FILE_KEY), null);
  assert.equal(groupFolders([LIST_FILE_KEY]).size, 0);
  const { objects } = await bucket.list({ prefix: STORIES_PREFIX });
  assert.equal(objects.some((object) => object.key === LIST_FILE_KEY), false);
  assert.equal((await bucket.head(LIST_FILE_KEY)) !== null, true, "it exists, and only outside that folder");
  const stories = await handleStories(request(`/api/stories/${LIST_FILE_KEY}`), { DOWNLOADS: bucket, STATS: sqliteD1() }, "", serveObject);
  assert.equal(stories.status, 404, "no story route serves it");
});

test("a published book is in the list within 5 minutes, while a location keeps its list", async (t) => {
  let clock = Date.parse("2026-12-31T10:00:00Z");
  t.mock.method(Date, "now", () => clock);
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const work = [];
  const runtime = runtimeOf(work);
  const env = { DOWNLOADS: bucket, STATS: db };
  assert.equal((await list(env, runtime)).stories.length, 4);
  bucket.books.set(idOf(5), metaOf("Rain Deer", "11"));
  await quietly(() => runBookSync(env, () => new Date(clock)));
  clock += 5 * 60_000 + 1000;
  const later = await list(env, runtime);
  await Promise.all(work);
  assert.equal(later.stories.length, 5, "the new book shows after the 5 minutes a location holds its list");
  assert.equal(later.stories[0].title, "Rain Deer");
});

test("a shared copy another Worker version left is never read", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const runtime = runtimeOf();
  const stale = JSON.stringify({ v: SHARED_SCHEMA_VERSION - 1, at: Date.now(), entries: [{ id: "x", version: 1, hasCover: false, meta: { title: "Old Copy", language: "en" } }] });
  runtime.shared.held.set(`https://catalogue.internal/dino/stories-entries/v${SHARED_SCHEMA_VERSION - 1}`, new Response(stale));
  const { stories } = await list({ DOWNLOADS: bucket, STATS: db }, runtime);
  assert.equal(stories.some((story) => story.title === "Old Copy"), false);
  assert.equal(stories.length, 4);
});

test("a delisted book leaves the list, but its sale is still counted", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  bucket.books.delete(B);
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => T2));
  const { stories } = await list({ DOWNLOADS: bucket, STATS: db });
  assert.equal(stories.some((story) => story.id === B), false);
  assert.equal(await bookResolverOverTables(db)("uk.sirous.dinoreader.book.sun_hare"), B);
});

test("a product not found is read once more, then not counted; a failed read rejects so the store sends again", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  let reads = 0;
  const counting = { ...db, prepare: (sql) => { if (/product_books/.test(sql)) reads += 1; return db.prepare(sql); } };
  const resolve = bookResolverOverTables(counting);
  assert.equal(await resolve("uk.sirous.dinoreader.book.sun_hare"), B);
  assert.equal(await resolve("uk.sirous.dinoreader.book.sun_hare"), B);
  assert.equal(reads, 1, "known: held for 10 minutes");
  assert.equal(await resolve("uk.sirous.dinoreader.book.unknown"), null);
  assert.equal(reads, 2, "unknown: one more read, then null");
  const broken = bookResolverOverTables({ prepare: () => ({ all: async () => { throw new Error("D1 down"); } }) });
  await assert.rejects(() => broken("uk.sirous.dinoreader.book.sun_hare"));
});

// ---- tags: the first deploy, the daily job, and a day on which no book earns one ----

const tagsOf = async (env) => Object.fromEntries((await list(env)).stories.map((story) => [story.id, story.tags]));
const saveDay = (db, book, tag, day = "2026-12-14") => db.sqlite.prepare("INSERT INTO store_tags (book, tag, day) VALUES (?, ?, ?)").run(book, tag, day);

// Five books: A, B and C are the three newest (New), so D and E are the ones that can hold a saved tag.
const E = idOf(5);
const fiveBooks = () => bucketOf({ ...BOOKS, [E]: metaOf("Rain Deer", "06") });

test("on the first deploy book_tags is empty: the list keeps the two tags the latest store_tags day holds", async () => {
  const bucket = fiveBooks();
  const db = await filledTables(bucket);
  saveDay(db, D, "KidsFavourite");
  saveDay(db, E, "Popular");
  const tags = await tagsOf({ DOWNLOADS: bucket, STATS: db });
  assert.deepEqual([tags[D], tags[E]], [["KidsFavourite"], ["Popular"]]);
});

test("once the daily job has written book_tags, they replace store_tags; a day with no tag does not bring the old ones back", async (t) => {
  let clock = Date.parse("2026-12-31T05:00:00Z");
  t.mock.method(Date, "now", () => clock); // the isolate keeps a list for 60 s
  const bucket = fiveBooks();
  const db = await filledTables(bucket);
  saveDay(db, D, "KidsFavourite");
  const addPlays = (metric, value) => db.sqlite.prepare("INSERT INTO daily_stats (day, book, platform, metric, value) VALUES ('2026-12-10', ?, 'android', ?, ?)").run(E, metric, value);
  addPlays("first_finish", 5);
  addPlays("replayed", 4);
  await quietly(() => refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-31T04:17:00Z")));
  let tags = await tagsOf({ DOWNLOADS: bucket, STATS: db });
  assert.deepEqual([tags[E], tags[D]], [["KidsFavourite"], []], "the new day's tags; the older store_tags day is not read any more");
  db.sqlite.prepare("DELETE FROM daily_stats").run();
  clock += 2 * 60_000;
  await quietly(() => refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-31T04:17:00Z")));
  tags = await tagsOf({ DOWNLOADS: bucket, STATS: db });
  assert.deepEqual([tags[E], tags[D]], [[], []], "no book earned a tag: none is served");
});

test("New is worked out when the list is built, from the tables", async () => {
  const bucket = bucketOf();
  const db = await filledTables(bucket);
  const tags = await tagsOf({ DOWNLOADS: bucket, STATS: db });
  assert.deepEqual([tags[A], tags[B], tags[C], tags[D]], [["New"], ["New"], ["New"], []], "the three newest");
});

test("a database that is not there at all still lists the bucket (a bare test or dev run); a binding present never does", async () => {
  const bucket = bucketOf();
  assert.equal((await list({ DOWNLOADS: bucket })).stories.length, 4);
  assert.equal(bucket.lists > 0, true);
});
