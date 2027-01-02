// Run: node --test worker/books-api.test.mjs (Slice 789 part B: GET /api/books and the file addresses under it).
// The database is a real SQLite running worker/schema/*.sql, filled by the real book update from a fake bucket; made-up books only.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

import { handleBooks, isBooksPath, parseBooksQuery } from "./books-api.ts";
import { runBookSync } from "./book-sync.ts";
import { serveObject } from "./downloads.ts";
import { GateAnswer } from "./entitlements/gate.ts";
import { handleStories } from "./stories.ts";
import { fakeBucket, quietly, sqliteD1 } from "./book-list-support.mjs";

const idOf = (n) => n.toString(16).padStart(32, "0");
const [A, B, C] = [1, 2, 3].map(idOf);
const T1 = new Date("2026-12-31T10:00:00.000Z");
const T2 = new Date("2026-12-31T11:00:00.000Z");
const folder = (id) => `dinoreader/stories/${id}/`;

const metaOf = (title, day, extra = {}) => ({
  schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: `2020-01-${day}`, addedAt: `2020-01-${day}T10:00:00.000Z`, credits: `${title} credit`,
  ageMin: 3, ageMax: 7, author: "Ann Writer", authors: ["Ann Writer"], titles: { fa: `${title} fa`, de: `${title} de`, ko: `${title} ko` }, creditsByLanguage: { fa: `${title} credit fa`, de: `${title} credit de` },
  blurbs: { en: `${title} blurb`, fa: `${title} blurb fa`, de: `${title} blurb de` }, themes: ["bedtime"],
  audio: { en: { version: 1, bytes: 100 }, fa: { version: 1, bytes: 120 }, de: { version: 1, bytes: 130 } }, bytes: 1000, access: "free", ...extra,
});
const BOOKS = () => ({
  [A]: metaOf("Moon Fox", "10"),
  [B]: metaOf("Sun Hare", "09", { access: "paid", productId: "uk.sirous.dinoreader.book.sun_hare", hdBytes: 3000 }),
  [C]: metaOf("Star Owl", "09"), // the same day as B: the id orders them
});
const FILES = ["audio-fa-v1.zip", "audio-de-v1.zip", "story-v1.hd.dino", "preview-v1.dino", "preview-audio-en-v1.zip", "inside-1.jpg"];

function world(books = BOOKS(), extra = () => FILES) {
  const bucket = fakeBucket(new Map(Object.entries(books)), extra);
  return { bucket, db: sqliteD1(), env: null };
}
async function filled(w, at = T1) {
  await quietly(() => runBookSync({ DOWNLOADS: w.bucket, STATS: w.db }, () => at));
  w.env = { DOWNLOADS: w.bucket, STATS: w.db };
  return w;
}
const get = (w, path, { at = T2, headers = {}, method = "GET" } = {}) => handleBooks(new Request(`https://x.test${path}`, { method, headers }), w.env, "", () => at.getTime());
const json = async (response) => ({ status: response.status, body: await response.json() });
const list = (w, query, options) => get(w, `/api/books?schema=4&language=en,fa&${query}`, options).then(json);

test("the address: /api/books and what is under it belong to this module, /api/stories does not", () => {
  assert.equal(isBooksPath("/api/books"), true);
  assert.equal(isBooksPath(`/api/books/${A}/cover`), true);
  assert.equal(isBooksPath("/api/booksx"), false);
  assert.equal(isBooksPath("/api/stories"), false);
});

test("a wrong value is a 400 with a sentence, a missing one too; limit is 100 at most; other parameters are ignored (no filters)", async () => {
  const w = await filled(world());
  const bad = ["", "schema=0&language=en", "schema=abc&language=en", "schema=100&language=en", "schema=4", "schema=4&language=", "schema=4&language=EN!", "schema=4&language=en,E!", "schema=4&language=en&limit=0",
    "schema=4&language=en&limit=101", "schema=4&language=en&limit=abc", "schema=4&language=en&skip=-1", "schema=4&language=en&modified-after=yesterday", "schema=4&language=en&modified-after=2027-13-45T00:00:00Z"];
  for (const query of bad) {
    const { status, body } = await json(await get(w, `/api/books?${query}`));
    assert.equal(status, 400, query);
    assert.equal(typeof body.message, "string", query);
  }
  assert.equal(parseBooksQuery(new URL("https://x.test/api/books?schema=latest&language=en&limit=100&skip=5&modified-after=2027-01-01T00:00:00Z")).ok, true);
  const filtered = await list(w, "author=nobody&free=1&q=zzz");
  assert.equal(filtered.status, 200);
  assert.equal(filtered.body.books.length, 3, "a filter is not a thing here");
});

test("a page holds asOf, total and the books in the order date added, then id; every time ends in Z", async () => {
  const w = await filled(world());
  const { status, body } = await list(w, "");
  assert.equal(status, 200);
  assert.equal(body.asOf, T2.toISOString(), "the server's time when the read began");
  assert.equal(body.total, 3);
  assert.deepEqual(body.books.map((book) => book.id), [B, C, A], "2020-01-09 (B before C by id), then 2020-01-10");
  const times = JSON.stringify(body).match(/"(?:date|asOf|addedAt)":"[^"]*"/g);
  assert.ok(times.length > 3 && times.every((time) => /Z"$/.test(time)), times.join(" "));
});

test("a book carries what the app reads, in the asked languages only, with the original and English as the fallback", async () => {
  const w = await filled(world());
  const { body } = await list(w, "");
  const moon = body.books.find((book) => book.id === A);
  assert.deepEqual(Object.keys(moon.titles).sort(), ["en", "fa"], "not de, not ko");
  assert.equal(moon.titles.en, "Moon Fox");
  assert.deepEqual(Object.keys(moon.descriptions).sort(), ["en", "fa"]);
  assert.deepEqual(Object.keys(moon.credits).sort(), ["en", "fa"]);
  assert.deepEqual(moon.authors, [{ name: "Ann Writer" }]);
  assert.deepEqual([moon.originalLanguage, moon.authorLine, moon.ageMin, moon.ageMax, moon.pages, moon.minutes, moon.themes, moon.access, moon.format], ["en", "Ann Writer", 3, 7, 8, 4, ["bedtime"], "free", 1]);
  assert.equal(moon.addedAt, "2020-01-10T10:00:00.000Z");
  assert.deepEqual(moon.soundLanguages.sort(), ["de", "en", "fa"], "which languages have sound is said; the details only for the asked ones");
  assert.deepEqual(Object.keys(moon.files.sound).sort(), ["en", "fa"]);
  assert.deepEqual(Object.keys(moon.files), ["sound", "previewSound", "inside", "cover", "book"].filter((key) => key in moon.files), "no preview and no high-res for a free book without them");
  assert.equal(moon.files.book.size, 1000);
  assert.equal(moon.files.book.format, 1);
  assert.equal(moon.files.sound.fa.size, 120);
  assert.equal(moon.files.inside.length, 1);
  const paid = body.books.find((book) => book.id === B);
  assert.deepEqual([paid.access, paid.productId, paid.unlockedBy.includes("uk.sirous.dinoreader.book.sun_hare"), paid.priceGroup === null || typeof paid.priceGroup === "string"], ["paid", "uk.sirous.dinoreader.book.sun_hare", true, true]);
  assert.ok(paid.files.bookHd && paid.files.preview, "a paid book with the files has them");
  assert.deepEqual(Object.keys(paid.files.previewSound), ["en"]);
  assert.ok(!JSON.stringify(body).includes('"version"'), "the phone never knows a file's version");
  assert.ok(!moon.tags.includes("New"), "New is worked out on the phone");
});

test("pages asked for at once give every book exactly once, and total says how many", async () => {
  const books = Object.fromEntries(Array.from({ length: 7 }, (_unused, n) => [idOf(n + 10), metaOf(`Book ${n}`, String(10 + n))]));
  const w = await filled(world(books));
  const pages = await Promise.all([0, 3, 6].map((skip) => list(w, `limit=3&skip=${skip}`)));
  assert.deepEqual(pages.map((page) => page.body.total), [7, 7, 7]);
  const ids = pages.flatMap((page) => page.body.books.map((book) => book.id));
  assert.deepEqual([...ids].sort(), Object.keys(books).sort());
  assert.equal(new Set(ids).size, 7);
  assert.equal((await list(w, "limit=3&skip=9")).body.books.length, 0);
});

test("the changes: a changed book alone comes after the time, a removed book comes as { id, removed: true } and a book that comes back is a book again", async () => {
  const w = await filled(world());
  const asOf = (await list(w, "")).body.asOf;
  w.bucket.books.set(A, metaOf("Moon Fox Again", "10"));
  await quietly(() => runBookSync(w.env, () => new Date("2026-12-31T12:00:00.000Z")));
  const changes = await list(w, `modified-after=${asOf}`, { at: new Date("2026-12-31T12:30:00.000Z") });
  assert.deepEqual(changes.body.books.map((book) => book.id), [A]);
  assert.equal(changes.body.books[0].titles.en, "Moon Fox Again");
  assert.equal(changes.body.total, 1);
  w.bucket.books.delete(C);
  await quietly(() => runBookSync(w.env, () => new Date("2026-12-31T13:00:00.000Z")));
  const removed = await list(w, "modified-after=2026-12-31T12:30:00.000Z");
  assert.deepEqual(removed.body.books, [{ id: C, removed: true }]);
  assert.equal((await list(w, "")).body.books.find((book) => book.id === C), undefined, "a first read never lists it");
  w.bucket.books.set(C, metaOf("Star Owl", "09"));
  await quietly(() => runBookSync(w.env, () => new Date("2026-12-31T14:00:00.000Z")));
  const back = await list(w, "modified-after=2026-12-31T13:30:00.000Z");
  assert.deepEqual(back.body.books.map((book) => [book.id, book.removed]), [[C, undefined]]);
});

test("the 5 minutes: a book saved by an update that began before asOf is found with the grace and missed without it", async () => {
  const w = await filled(world());
  const firstRead = await list(w, "", { at: new Date("2026-12-31T10:10:00.000Z") });
  const asOf = firstRead.body.asOf;
  // An update that BEGAN at 10:09 (its stamp) and saved after the read above: the book's time is its start, before asOf.
  w.bucket.books.set(A, metaOf("Moon Fox Late", "10"));
  await quietly(() => runBookSync(w.env, () => new Date("2026-12-31T10:09:00.000Z")));
  const without = await list(w, `modified-after=${asOf}`, { at: new Date("2026-12-31T10:20:00.000Z") });
  assert.equal(without.body.books.length, 0, "without the grace the phone would miss it for good");
  const graceAgo = new Date(Date.parse(asOf) - 5 * 60_000).toISOString();
  const withGrace = await list(w, `modified-after=${graceAgo}`, { at: new Date("2026-12-31T10:20:00.000Z") });
  assert.deepEqual(withGrace.body.books.map((book) => book.id), [A]);
});

test("books that were in the database before the date tables have dates and are listed; a missing date table changes nothing else", async () => {
  const w = await filled(world());
  const before = await list(w, "");
  w.db.sqlite.exec("DROP TABLE book_changes; DROP TABLE book_file_dates");
  const { value: after } = await quietly(() => list(w, ""));
  assert.equal(after.status, 200);
  assert.deepEqual(after.body.books.map((book) => book.id), before.body.books.map((book) => book.id));
  assert.ok(after.body.books.every((book) => book.files.book.date === T1.toISOString()), "each dated by its own row in books");
  const changed = await quietly(() => list(w, "modified-after=2026-12-31T09:00:00.000Z"));
  assert.equal(changed.value.body.books.length, 3);
});

test("the tables cannot be read: 503, never an empty list; no binding: 503; a POST is 405; HEAD has no body", async () => {
  const w = await filled(world());
  w.db.state.failRead = true;
  const { value } = await quietly(() => get(w, "/api/books?schema=4&language=en"));
  assert.equal(value.status, 503);
  w.db.state.failRead = false;
  assert.equal((await handleBooks(new Request("https://x.test/api/books?schema=4&language=en"), {}, "")).status, 503);
  assert.equal((await handleBooks(new Request("https://x.test/api/books", { method: "POST" }), w.env, "")).status, 405);
  const head = await get(w, "/api/books?schema=4&language=en", { method: "HEAD" });
  assert.deepEqual([head.status, await head.text()], [200, ""]);
  assert.equal(head.headers.get("Cache-Control"), "no-store");
});

// ---- a book a schema cannot read ----

const only4 = (version) => ({ audio: { en: { version, bytes: 100, "Schema-version": 4, "Compatibility-Schema-Versions": [] } } });
function editionWorld() {
  const w = world({ [A]: metaOf("Moon Fox", "10", { version: 2, ...only4(2) }) }, () => ["story-v2.dino", "audio-en-v2.zip", "edition-20270101T000000Z.json"]);
  w.bucket.objects.set(`${folder(A)}edition-20270101T000000Z.json`, JSON.stringify({ editionFormat: 1, version: 1, formatVersion: 1, bytes: 900, audio: { en: { version: 1, bytes: 90 } } }));
  return w;
}

test("a book no edition of which the schema reads is listed with needsNewerApp and no files; a schema that reads it gets its files", async () => {
  const w = await filled(editionWorld());
  const two = (await get(w, "/api/books?schema=2&language=en").then(json)).body.books[0];
  assert.equal(two.needsNewerApp, true);
  assert.equal("files" in two, false);
  assert.equal(two.titles.en, "Moon Fox", "the texts and facts are still there");
  const four = (await get(w, "/api/books?schema=4&language=en").then(json)).body.books[0];
  assert.equal("needsNewerApp" in four, false);
  assert.equal(four.files.sound.en.format, 4);
  const one = (await get(w, "/api/books?schema=1&language=en").then(json)).body.books[0];
  assert.equal(one.files.book.size, 900, "schema 1 gets the older edition's file");
  assert.equal(one.files.sound.en.size, 90);
});

test("Slice 806 D2: only the sound of a language made for a later reader carries needsNewerApp; every other field and answer is as it was", async () => {
  const later = { version: 2, bytes: 100, "Schema-version": 5, "Compatibility-Schema-Versions": [] };
  const both = { version: 2, bytes: 100, "Schema-version": 5, "Compatibility-Schema-Versions": [4] };
  const audio = { en: later, fa: { version: 1, bytes: 90, "Schema-version": 4, "Compatibility-Schema-Versions": [] }, de: both, sv: { version: 1, bytes: 80 } };
  const held = ["audio-en-v2.zip", "audio-fa-v1.zip", "audio-de-v2.zip", "audio-sv-v1.zip"];
  const w = await filled(world({ [A]: metaOf("Moon Fox", "10", { audio }) }, () => [...held]));
  const filesFor = async (schema) => (await get(w, `/api/books?schema=${schema}&language=en,fa,de,sv`).then(json)).body.books[0].files;
  const four = await filesFor("4");
  const five = await filesFor("5");
  const newest = await filesFor("latest");
  assert.equal(four.sound.en.needsNewerApp, true);
  for (const language of ["fa", "de", "sv"]) assert.equal("needsNewerApp" in four.sound[language], false, language);
  for (const files of [five, newest]) for (const sound of Object.values(files.sound)) assert.equal("needsNewerApp" in sound, false);
  const { needsNewerApp, ...rest } = four.sound.en;
  assert.equal(needsNewerApp, true);
  assert.deepEqual(rest, newest.sound.en, "the mark is added; the date, the size and the format stay");
  assert.deepEqual({ ...four, sound: null }, { ...newest, sound: null });
});

// ---- the files ----

const target = async (w, path, options) => {
  const response = await get(w, path, options);
  return { status: response.status, location: response.headers.get("Location"), cache: response.headers.get("Cache-Control"), copy: response.headers.get("X-Dino-Copy") };
};

test("each file address sends the phone on to today's versioned address of the file, never cached, with no version in the address asked", async () => {
  const w = await filled(world());
  const cases = [
    [`/api/books/${A}/cover?schema=4`, `/api/stories/${A}/cover?v=1`],
    [`/api/books/${A}/file?schema=4`, `/api/stories/${A}/download?v=1`],
    [`/api/books/${B}/file?schema=4&size=hd`, `/api/stories/${B}/download?v=1&size=hd`],
    [`/api/books/${A}/sound?schema=4&language=fa`, `/api/stories/${A}/audio/fa?v=1`],
    [`/api/books/${B}/preview?schema=4`, `/api/stories/${B}/preview?v=1`],
    [`/api/books/${B}/preview-sound?schema=4&language=en`, `/api/stories/${B}/preview-audio/en?v=1`],
    [`/api/books/${A}/inside-1?schema=latest`, `/api/stories/${A}/inside-1?v=1`],
  ];
  for (const [path, location] of cases) {
    const answer = await target(w, path);
    assert.deepEqual([answer.status, answer.location, answer.cache, answer.copy], [307, location, "no-store", "newest"], path);
  }
});

test("a file the schema's copy does not have is a 404; a wrong value is a 400; /api/books/<id> alone and any other file are 404", async () => {
  const w = await filled(world());
  const missing = [`/api/books/${A}/preview?schema=4`, `/api/books/${A}/file?schema=4&size=hd`, `/api/books/${A}/sound?schema=4&language=ko`, `/api/books/${A}/inside-2?schema=4`, `/api/books/${idOf(99)}/cover?schema=4`,
    `/api/books/${A}?schema=4`, `/api/books/${A}/listen?schema=4`, `/api/books/nothing/cover?schema=4`, `/api/books/${A}/cover/extra?schema=4`];
  for (const path of missing) assert.equal((await get(w, path)).status, 404, path);
  const bad = [`/api/books/${A}/cover`, `/api/books/${A}/cover?schema=0`, `/api/books/${A}/sound?schema=4`, `/api/books/${A}/sound?schema=4&language=E!`, `/api/books/${A}/file?schema=4&size=giant`, `/api/books/${A}/cover?schema=4&size=hd`];
  for (const path of bad) assert.equal((await get(w, path)).status, 400, path);
  assert.equal((await get(w, `/api/books/${A}/cover?schema=4`, { method: "POST" })).status, 405);
  const none = await filled(editionWorld());
  assert.equal((await get(none, `/api/books/${A}/file?schema=2`)).status, 404, "a book the schema cannot read has no files");
});

test("B4: after a file changes, the same address sends the phone to the new file; two schemas in turn each get their own copy; nothing is cacheable", async () => {
  const w = await filled(editionWorld());
  const one = () => target(w, `/api/books/${A}/file?schema=1`);
  const four = () => target(w, `/api/books/${A}/file?schema=4`);
  const first = [await one(), await four(), await one(), await four()];
  assert.deepEqual(first.map((answer) => answer.location), [`/api/stories/${A}/download?v=1`, `/api/stories/${A}/download?v=2`, `/api/stories/${A}/download?v=1`, `/api/stories/${A}/download?v=2`], "in turn, never the other's file");
  assert.deepEqual(first.map((answer) => answer.copy), ["older", "newest", "older", "newest"]);
  assert.ok(first.every((answer) => answer.cache === "no-store"));
  w.bucket.books.set(A, metaOf("Moon Fox", "10", { version: 3, ...only4(3) }));
  Object.assign(w.bucket, { list: async ({ prefix }) => ({ objects: ["meta.json", "cover.jpg", "story-v1.dino", "story-v2.dino", "story-v3.dino", "audio-en-v1.zip", "audio-en-v2.zip", "audio-en-v3.zip", "edition-20270101T000000Z.json"].map((file) => ({ key: `${folder(A)}${file}` })).filter((object) => object.key.startsWith(prefix)), truncated: false }) });
  assert.equal((await four()).location, `/api/stories/${A}/download?v=3`, "the changed file is sent at once");
  assert.equal((await one()).location, `/api/stories/${A}/download?v=1`, "the older schema keeps its own");
  assert.equal((await target(w, `/api/books/${A}/sound?schema=4&language=en`)).location, `/api/stories/${A}/audio/en?v=3`);
});

test("review finding 1: a cover replaced at the same version is another address, so no cache gives the old bytes under the new date", async () => {
  const w = await filled(world());
  const key = `${folder(A)}cover.jpg`;
  w.bucket.objects.set(key, "first cover");
  const first = (await target(w, `/api/books/${A}/cover?schema=4`)).location;
  w.bucket.objects.set(key, "a second, longer cover");
  const second = (await target(w, `/api/books/${A}/cover?schema=4`)).location;
  assert.match(first, new RegExp(`^/api/stories/${A}/cover\\?v=1&m=\\w+$`));
  assert.notEqual(first, second);
  w.bucket.objects.set(`${folder(A)}inside-1.jpg`, "x");
  assert.match((await target(w, `/api/books/${A}/inside-1?schema=4`)).location, /&m=\w+$/);
  assert.equal((await target(w, `/api/books/${A}/sound?schema=4&language=fa`)).location.includes("&m="), false, "a versioned file needs none");
});

test("B3: a paid book needs the same proof as today, and a free book's file comes through the CDN as today", async () => {
  const w = await filled(world());
  const follow = async (path, options, ...rest) => {
    const { location } = await target(w, path);
    return handleStories(new Request(`https://x.test${location}`, options), w.env, "", serveObject, ...rest);
  };
  const deny = async () => GateAnswer.NoProof;
  const refuse = await follow(`/api/books/${B}/file?schema=4`, {}, deny);
  assert.equal(refuse.status, 402, "no proof: the story route's own answer");
  const wrong = await follow(`/api/books/${B}/sound?schema=4&language=en`, { headers: { "X-Purchase-Proof": "x" } }, async () => GateAnswer.BadProof);
  assert.equal(wrong.status, 403);
  const asked = [];
  const cdn = async (url, init) => (asked.push([url, init.method]), new Response("bytes", { status: 200, headers: { "Content-Length": "5" } }));
  const free = await follow(`/api/books/${A}/file?schema=4`, { headers: { Range: "bytes=0-1" } }, undefined, undefined, undefined, undefined, undefined, cdn);
  assert.equal(free.status, 200);
  assert.deepEqual(asked, [[`https://files.elinsoft.co.uk/${folder(A)}story-v1.dino`, "GET"]], "the free file is read through the CDN");
});

test("the Worker answers the books API on the Dino host only, before the story routes", () => {
  const index = readFileSync(new URL("./index.ts", import.meta.url), "utf8");
  const books = index.indexOf("if (isBooksPath(site.path))");
  assert.ok(books > 0 && books < index.indexOf("if (isStoryPath(site.path))"));
  assert.match(index.slice(books, books + 400), /Product\.DinoReader/);
});

test("B5: /api/stories gives the same answer with and without the date tables, and never the books API's shape", async () => {
  const w = await filled(world());
  const read = async () => handleStories(new Request("https://x.test/api/stories"), w.env, "", serveObject).then((response) => response.text());
  const withTables = await read();
  w.db.sqlite.exec("DROP TABLE book_changes; DROP TABLE book_file_dates");
  assert.equal(await read(), withTables);
  assert.ok(withTables.includes('"downloadUrl"') && !withTables.includes("asOf"));
});
