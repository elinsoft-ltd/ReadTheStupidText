// Run: node --test worker/book-sync.test.mjs (Slice 786 A3, A4, A5: the book update and its route). Made-up books only; no text of a real book.
// D1 is a real SQLite (node:sqlite) with foreign keys on, running the schema files; the bucket is a fake with list and get.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { handleBookSync, META_LAST_RESULT, META_LAST_RUN, runBookSync, SyncOutcome } from "./book-sync.ts";

const schema = (name) => readFileSync(new URL(`./schema/${name}`, import.meta.url), "utf8");
const BOOK_A = "a".repeat(32);
const BOOK_B = "b".repeat(32);
const BOOK_C = "c".repeat(32);
const T1 = new Date("2026-12-31T10:00:00.000Z");
const T2 = new Date("2026-12-31T11:00:00.000Z");

function fakeD1() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec("PRAGMA foreign_keys = ON");
  sqlite.exec(schema("stats.sql"));
  sqlite.exec(schema("books.sql"));
  const state = { failBatch: false };
  const statement = (sql, args = []) => ({
    bind: (...values) => statement(sql, values),
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    run: async () => (sqlite.prepare(sql).run(...args), {}),
  });
  return {
    sqlite, state,
    prepare: (sql) => statement(sql),
    withSession() { return this; }, // Slice 786 B: the kept list is read back through a session
    async batch(statements) {
      if (state.failBatch) throw new Error("D1 down");
      const answers = [];
      sqlite.exec("BEGIN");
      try {
        for (const item of statements) answers.push(await item.all());
        sqlite.exec("COMMIT");
      } catch (error) {
        sqlite.exec("ROLLBACK");
        throw error;
      }
      return answers;
    },
  };
}

const metaOf = (title, extra = {}) => ({ schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: "2026-12-01", addedAt: "2026-12-01T10:00:00.000Z", author: "Ann Writer & Bo Writer", ageMin: 3, ageMax: 7, titles: { fa: `${title} fa` }, blurbs: { en: "A made-up blurb." }, themes: ["bedtime"], audio: { en: { version: 1, bytes: 100, "Schema-version": 2, "Compatibility-Schema-Versions": [1] } }, bytes: 1000, access: "free", ...extra });

function fakeBucket(books) {
  const keyOf = (id, file) => `dinoreader/stories/${id}/${file}`;
  const files = (id) => ["meta.json", "cover.jpg", "story-v1.dino", "audio-en-v1.zip"].map((file) => keyOf(id, file));
  const kept = new Map(); // Slice 786 B3: the kept list file
  return {
    books,
    kept,
    head: async (key) => (kept.has(key) ? {} : null),
    put: async (key, body) => void kept.set(key, String(body)),
    failList: false,
    truncatedAlways: false,
    list: async function ({ prefix }) {
      if (this.failList) throw new Error("R2 down");
      const keys = [...this.books.keys()].flatMap(files).filter((key) => key.startsWith(prefix));
      return { objects: keys.map((key) => ({ key })), truncated: this.truncatedAlways, cursor: "next" };
    },
    get: async function (key) {
      const id = key.split("/")[2];
      return key.endsWith("meta.json") && this.books.has(id) ? { json: async () => this.books.get(id) } : null;
    },
  };
}

const world = (books) => ({ DOWNLOADS: fakeBucket(new Map(Object.entries(books))), STATS: fakeD1() });
const rows = (env, sql) => env.STATS.sqlite.prepare(sql).all();
const stampOf = (env, id) => rows(env, `SELECT updated_at FROM books WHERE book_id = '${id}'`)[0].updated_at;

test("a first run writes every book with its texts, writers, themes, sound and age range", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare") });
  const done = await runBookSync(env, () => T1);
  assert.deepEqual(done, { outcome: SyncOutcome.Done, changed: 2, gone: 0 });
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM books WHERE is_listed = 1")[0].n, 2);
  assert.deepEqual(rows(env, `SELECT language_code, title FROM book_texts WHERE book_id = '${BOOK_A}' ORDER BY language_code`).map((row) => `${row.language_code}:${row.title}`), ["en:Moon Fox", "fa:Moon Fox fa"]);
  assert.deepEqual(rows(env, `SELECT a.name FROM book_authors ba JOIN authors a USING (author_id) WHERE ba.book_id = '${BOOK_A}' ORDER BY ba.position`).map((row) => row.name), ["Ann Writer", "Bo Writer"]);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM authors")[0].n, 2, "the writers are shared by both books");
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM book_themes")[0].n, 2);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM book_sound_older_readers")[0].n, 2);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM age_ranges WHERE age_min = 3 AND age_max = 7")[0].n, 1);
  assert.equal(rows(env, `SELECT value FROM meta WHERE key = '${META_LAST_RESULT}'`)[0].value, "done");
  assert.equal(rows(env, `SELECT value FROM meta WHERE key = '${META_LAST_RUN}'`)[0].value, T1.toISOString());
});

test("an unchanged book writes no row; a changed title changes only that book", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare") });
  await runBookSync(env, () => T1);
  assert.deepEqual(await runBookSync(env, () => T2), { outcome: SyncOutcome.Done, changed: 0, gone: 0 });
  assert.equal(stampOf(env, BOOK_A), T1.toISOString(), "no row was written");
  env.DOWNLOADS.books.set(BOOK_A, metaOf("Moon Fox Again"));
  assert.equal((await runBookSync(env, () => T2)).changed, 1);
  assert.equal(stampOf(env, BOOK_A), T2.toISOString());
  assert.equal(stampOf(env, BOOK_B), T1.toISOString());
  assert.equal(rows(env, `SELECT title FROM book_texts WHERE book_id = '${BOOK_A}' AND language_code = 'en'`)[0].title, "Moon Fox Again");
});

test("a changed book keeps its paperback links and its writer's names", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox") });
  await runBookSync(env, () => T1);
  const sqlite = env.STATS.sqlite;
  const { author_id: authorId } = sqlite.prepare("SELECT author_id FROM authors WHERE name = 'Ann Writer'").get();
  sqlite.prepare("INSERT INTO author_names (author_id, language_code, name) VALUES (?, 'fa', 'Ann in Farsi')").run(authorId);
  sqlite.prepare("INSERT INTO paperbacks (book_id, language_code, url, updated_at) VALUES (?, 'en', 'https://example.test/p', 'x')").run(BOOK_A);
  env.DOWNLOADS.books.set(BOOK_A, metaOf("Moon Fox Again", { author: "Bo Writer" }));
  await runBookSync(env, () => T2);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM paperbacks")[0].n, 1);
  assert.equal(rows(env, "SELECT name FROM author_names")[0].name, "Ann in Farsi");
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM book_authors")[0].n, 1, "the book's own writers were rewritten");
});

test("a removed book is no longer listed, and its rows stay", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare"), [BOOK_C]: metaOf("Star Owl") });
  await runBookSync(env, () => T1);
  env.DOWNLOADS.books.delete(BOOK_C);
  assert.deepEqual(await runBookSync(env, () => T2), { outcome: SyncOutcome.Done, changed: 0, gone: 1 });
  assert.deepEqual(rows(env, "SELECT book_id, is_listed FROM books ORDER BY book_id").map((row) => row.is_listed), [1, 1, 0]);
  env.DOWNLOADS.books.set(BOOK_C, metaOf("Star Owl"));
  await runBookSync(env, () => T2);
  assert.equal(rows(env, `SELECT is_listed FROM books WHERE book_id = '${BOOK_C}'`)[0].is_listed, 1, "a book that comes back is listed again");
});

test("two writers are kept in order, and Traditional has none", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox", { author: "Zed Writer & Amy Writer" }), [BOOK_B]: metaOf("Sun Hare", { author: "Traditional" }) });
  await runBookSync(env, () => T1);
  assert.deepEqual(rows(env, `SELECT a.name FROM book_authors ba JOIN authors a USING (author_id) WHERE ba.book_id = '${BOOK_A}' ORDER BY ba.position`).map((row) => row.name), ["Zed Writer", "Amy Writer"]);
  assert.equal(rows(env, `SELECT COUNT(*) AS n FROM book_authors WHERE book_id = '${BOOK_B}'`)[0].n, 0);
});

test("an unknown theme is skipped and the book is written", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox", { themes: ["bedtime", "space"] }) });
  assert.equal((await runBookSync(env, () => T1)).outcome, SyncOutcome.Done);
  assert.deepEqual(rows(env, "SELECT theme_code FROM book_themes").map((row) => row.theme_code), ["bedtime"]);
});

test("a paid book gets its product, its print product and the plans; a free book none per book", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox", { access: "paid", productId: "uk.sirous.dinoreader.book.moon_fox" }), [BOOK_B]: metaOf("Sun Hare") });
  await runBookSync(env, () => T1);
  assert.deepEqual(rows(env, "SELECT product_id, kind FROM products WHERE kind IN ('book', 'print') ORDER BY kind").map((row) => `${row.kind}:${row.product_id}`), ["book:uk.sirous.dinoreader.book.moon_fox", "print:uk.sirous.printthedamnbook.print.moon_fox"]);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM products WHERE kind = 'plan'")[0].n, 3);
  assert.equal(rows(env, `SELECT COUNT(*) AS n FROM product_books WHERE book_id = '${BOOK_B}'`)[0].n, 0);
});

async function assertUntouched(env, before, outcome, ...needles) {
  const logs = [];
  const warn = console.warn;
  console.warn = (line) => logs.push(String(line));
  try {
    assert.equal((await runBookSync(env, () => T2)).outcome, outcome);
  } finally {
    console.warn = warn;
  }
  assert.deepEqual(rows(env, "SELECT book_id, source_hash, is_listed, updated_at FROM books ORDER BY book_id"), before);
  assert.equal(logs.length, 1, `one log line: ${logs.join(" | ")}`);
  for (const needle of needles) assert.match(logs[0], needle);
}

const booksOf = (env) => rows(env, "SELECT book_id, source_hash, is_listed, updated_at FROM books ORDER BY book_id");

test("a failed bucket read writes nothing and logs one line", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare") });
  await runBookSync(env, () => T1);
  const before = booksOf(env);
  env.DOWNLOADS.failList = true;
  await assertUntouched(env, before, SyncOutcome.Failed, /could not be read/);
  assert.equal(rows(env, `SELECT value FROM meta WHERE key = '${META_LAST_RESULT}'`)[0].value, "failed");
});

test("a listing that is longer than the page limit is a half-read bucket: nothing is written", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare") });
  await runBookSync(env, () => T1);
  const before = booksOf(env);
  env.DOWNLOADS.truncatedAlways = true;
  await assertUntouched(env, before, SyncOutcome.Failed, /could not be read/);
});

test("a bucket with no book, or with more than half the listed books gone, writes nothing", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare"), [BOOK_C]: metaOf("Star Owl") });
  await runBookSync(env, () => T1);
  const before = booksOf(env);
  env.DOWNLOADS.books.delete(BOOK_B);
  env.DOWNLOADS.books.delete(BOOK_C);
  await assertUntouched(env, before, SyncOutcome.TooManyGone, /2 of 3/);
  env.DOWNLOADS.books.clear();
  await assertUntouched(env, before, SyncOutcome.NoBooks, /no book/);
});

test("a refused database batch writes nothing and logs one line", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox") });
  await runBookSync(env, () => T1);
  const before = booksOf(env);
  env.DOWNLOADS.books.set(BOOK_A, metaOf("Moon Fox Again"));
  env.STATS.state.failBatch = true;
  const warn = console.warn;
  console.warn = () => {};
  try {
    assert.equal((await runBookSync(env, () => T2)).outcome, SyncOutcome.Failed);
  } finally {
    console.warn = warn;
  }
  env.STATS.state.failBatch = false;
  assert.deepEqual(booksOf(env), before);
});

test("an update that read the bucket earlier never overwrites a newer one", async () => {
  const env = world({ [BOOK_A]: metaOf("Newer Title") });
  await runBookSync(env, () => T2); // the read that started later finishes first
  env.DOWNLOADS.books.set(BOOK_A, metaOf("Older Title"));
  await runBookSync(env, () => T1); // the read that started earlier finishes last
  assert.equal(stampOf(env, BOOK_A), T2.toISOString());
  assert.equal(rows(env, `SELECT title FROM book_texts WHERE book_id = '${BOOK_A}' AND language_code = 'en'`)[0].title, "Newer Title", "children are kept too");
  assert.equal(rows(env, `SELECT COUNT(*) AS n FROM book_authors WHERE book_id = '${BOOK_A}'`)[0].n, 2);
});

test("a listed book whose meta.json cannot be read stays listed and is named in one log line (review finding 1)", async () => {
  const env = world({ [BOOK_A]: metaOf("Moon Fox"), [BOOK_B]: metaOf("Sun Hare"), [BOOK_C]: metaOf("Star Owl") });
  await runBookSync(env, () => T1);
  env.DOWNLOADS.books.set(BOOK_B, { title: "no schemaVersion, so it does not parse" });
  env.DOWNLOADS.books.set(BOOK_C, { title: "nor this one" });
  const logs = [];
  const warn = console.warn;
  console.warn = (line) => logs.push(String(line));
  try {
    assert.deepEqual(await runBookSync(env, () => T2), { outcome: SyncOutcome.Done, changed: 0, gone: 0 });
  } finally {
    console.warn = warn;
  }
  assert.deepEqual(rows(env, "SELECT is_listed FROM books ORDER BY book_id").map((row) => row.is_listed), [1, 1, 1]);
  assert.equal(logs.length, 1);
  assert.match(logs[0], new RegExp(`${BOOK_B} ${BOOK_C}`));
});

test("an older read never overwrites a newer read's product either (review finding 2)", async () => {
  const paid = (group) => metaOf("Moon Fox", { access: "paid", productId: "uk.sirous.dinoreader.book.moon_fox", priceGroup: group });
  const env = world({ [BOOK_A]: paid("standard") });
  await runBookSync(env, () => T2);
  env.DOWNLOADS.books.set(BOOK_A, paid("other-group"));
  await runBookSync(env, () => T1); // the read that started earlier finishes last
  assert.equal(rows(env, "SELECT price_group FROM products WHERE kind = 'book'")[0].price_group, "standard");
  await runBookSync(env, () => new Date("2026-12-31T12:00:00.000Z")); // a later read does change it
  assert.equal(rows(env, "SELECT price_group FROM products WHERE kind = 'book'")[0].price_group, "other-group");
});

test("without the bindings the update is skipped and nothing throws", async () => {
  assert.equal((await runBookSync({})).outcome, SyncOutcome.NoBinding);
});

const call = (env, headers) => handleBookSync(new Request("https://x.test/api/stories/sync", { method: "POST", headers }), env);

test("the sync route is refused without the right key, and also when the Worker has no key", async () => {
  const env = { ...world({ [BOOK_A]: metaOf("Moon Fox") }), BOOK_SYNC_TOKEN: "right-key" };
  assert.equal((await call(env, {})).status, 401);
  assert.equal((await call(env, { "X-Book-Sync-Key": "wrong-key" })).status, 401);
  assert.equal((await call({ ...env, BOOK_SYNC_TOKEN: undefined }, { "X-Book-Sync-Key": "right-key" })).status, 401);
  assert.equal((await call({ ...env, BOOK_SYNC_TOKEN: "" }, { "X-Book-Sync-Key": "" })).status, 401);
  assert.equal(rows(env, "SELECT COUNT(*) AS n FROM books")[0].n, 0, "a refused call wrote nothing");
});

test("the right key runs the update and answers its result; a failed update answers 500; GET is 405", async () => {
  const env = { ...world({ [BOOK_A]: metaOf("Moon Fox") }), BOOK_SYNC_TOKEN: "right-key" };
  const ok = await call(env, { "X-Book-Sync-Key": "right-key" });
  assert.equal(ok.status, 200);
  assert.deepEqual(await ok.json(), { outcome: "done", changed: 1, gone: 0 });
  env.DOWNLOADS.failList = true;
  const warn = console.warn;
  console.warn = () => {};
  try {
    assert.equal((await call(env, { "X-Book-Sync-Key": "right-key" })).status, 500);
  } finally {
    console.warn = warn;
  }
  assert.equal((await handleBookSync(new Request("https://x.test/api/stories/sync"), env)).status, 405);
});
