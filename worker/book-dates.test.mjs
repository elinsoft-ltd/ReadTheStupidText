// Run: node --test worker/book-dates.test.mjs (Slice 789 part B2: the dates of a book and of each of its files, per reader schema, and one test per writer of the book tables).
// The database is a real SQLite running worker/schema/*.sql; the bucket is a fake; made-up books only.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

import { FileKind, diffDates, fileRowsOf } from "./book-dates.ts";
import { RECONCILE_SQL, reconcileChanges, stampBooks } from "./book-changes.ts";
import { runBookSync } from "./book-sync.ts";
import { saveStoreTags } from "./store-tags.ts";
import { fakeBucket, quietly, sqliteD1 } from "./book-list-support.mjs";

const idOf = (n) => n.toString(16).padStart(32, "0");
const [A, B] = [1, 2].map(idOf);
const T1 = new Date("2026-12-31T10:00:00.000Z");
const T2 = new Date("2026-12-31T11:00:00.000Z");
const T3 = new Date("2026-12-31T12:00:00.000Z");
const folder = (id) => `dinoreader/stories/${id}/`;

const metaOf = (title, extra = {}) => ({
  schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: "2020-01-01", addedAt: "2020-01-01T10:00:00.000Z", author: "Ann Writer",
  themes: ["bedtime"], audio: { en: { version: 1, bytes: 100 }, fa: { version: 1, bytes: 120 } }, bytes: 1000, access: "free", ...extra,
});
const world = (books = { [A]: metaOf("Moon Fox"), [B]: metaOf("Sun Hare") }, extra = () => ["audio-fa-v1.zip"]) => ({ bucket: fakeBucket(new Map(Object.entries(books)), extra), db: sqliteD1() });
const sync = (w, at) => quietly(() => runBookSync({ DOWNLOADS: w.bucket, STATS: w.db }, () => at));
const rows = (w, sql) => w.db.sqlite.prepare(sql).all().map((row) => ({ ...row }));
const fileRows = (w, id, schema) => rows(w, `SELECT kind, language_code AS l, signature AS sig, changed_at AS at FROM book_file_dates WHERE book_id = '${id}' AND reader_schema = ${schema} ORDER BY kind, language_code`);
const at = (list, kind, language = "") => list.find((row) => row.kind === kind && row.l === language)?.at;

test("the files of a book as one schema gets them: cover, the book file, the sounds, and nothing for a book that needs a newer app", () => {
  const entry = { id: A, version: 3, hasCover: true, meta: metaOf("Moon Fox", { version: 3, hdBytes: 3000 }), audio: { en: { version: 2, bytes: 100, "Schema-version": 2 } }, heldHd: [3], heldInside: [1, 2], heldPreview: [3], heldPreviewAudio: { en: [2] } };
  const paid = { ...entry, meta: { ...entry.meta, access: "paid" } };
  const kinds = fileRowsOf(paid, "cabc").map((row) => `${row.kind}:${row.language}:${row.signature}`);
  assert.deepEqual(kinds, ["cover::cabc", "book::v3", "book_hd::v3", "preview::v3", "inside_1::v3", "inside_2::v3", "sound:en:v2", "preview_sound:en:v2"]);
  assert.equal(fileRowsOf(paid, "c").find((row) => row.kind === FileKind.Sound).format, 2, "the reader format of a sound");
  assert.deepEqual(fileRowsOf({ ...entry, needsNewerApp: true }, "c"), []);
});

test("diffDates writes only a row that is new or differs, removes a row that is gone, and leaves a book that was not read alone", () => {
  const rowOf = (kind, sig) => ({ kind, language: "", signature: sig, bytes: null, format: null });
  const stored = new Map([
    [`${A}|1|book|`, { book: A, schema: 1, ...rowOf("book", "v1") }],
    [`${A}|1|preview|`, { book: A, schema: 1, ...rowOf("preview", "v1") }],
    [`${B}|1|book|`, { book: B, schema: 1, ...rowOf("book", "v1") }],
    [`${A}|2|book|`, { book: A, schema: 2, ...rowOf("book", "v1") }],
  ]);
  const changes = diffDates(1, new Map([[A, [rowOf("book", "v2"), rowOf("cover", "c1")]]]), stored);
  assert.deepEqual(changes.upserts.map((row) => `${row.k}:${row.sig}`), ["book:v2", "cover:c1"]);
  assert.deepEqual(changes.deletes.map((row) => row.k), ["preview"], "B was not read, schema 2 is not this schema's");
  assert.deepEqual(changes.touched, [{ b: A, s: 1 }]);
  assert.deepEqual(diffDates(1, new Map([[A, [rowOf("book", "v1"), rowOf("preview", "v1")]]]), stored).touched, []);
});

test("the book update dates every file for every allowed schema, and a run with nothing new moves no date", async () => {
  const w = world();
  await sync(w, T1);
  for (const schema of [1, 2, 3, 4]) {
    const list = fileRows(w, A, schema);
    assert.deepEqual(list.map((row) => `${row.kind}:${row.l}`), ["book:", "cover:", "sound:en", "sound:fa"]);
    assert.ok(list.every((row) => row.at === T1.toISOString()));
  }
  assert.equal(rows(w, "SELECT COUNT(*) AS n FROM book_changes WHERE reader_schema = 0")[0].n, 2, "and the book update dated both books for every reader");
  await sync(w, T2);
  assert.ok(fileRows(w, A, 4).every((row) => row.at === T1.toISOString()), "nothing changed, no date moved");
});

test("a changed sound moves that one file's date and its book's, and nothing else (the book update)", async () => {
  const w = world(undefined, () => ["audio-fa-v1.zip", "audio-fa-v2.zip"]);
  await sync(w, T1);
  w.bucket.books.set(A, metaOf("Moon Fox", { audio: { en: { version: 1, bytes: 100 }, fa: { version: 2, bytes: 130 } } }));
  await sync(w, T2);
  const list = fileRows(w, A, 3);
  assert.equal(at(list, "sound", "fa"), T2.toISOString());
  assert.equal(at(list, "sound", "en"), T1.toISOString());
  assert.equal(at(list, "book"), T1.toISOString());
  assert.equal(rows(w, `SELECT changed_at AS t FROM book_changes WHERE book_id = '${A}' AND reader_schema = 3`)[0].t, T2.toISOString());
  assert.ok(fileRows(w, B, 3).every((row) => row.at === T1.toISOString()), "the other book is as it was");
});

test("a cover that is replaced changes the cover's date alone", async () => {
  const w = world();
  w.bucket.objects.set(`${folder(A)}cover.jpg`, "first cover");
  await sync(w, T1);
  w.bucket.objects.set(`${folder(A)}cover.jpg`, "a second, longer cover");
  await sync(w, T2);
  const list = fileRows(w, A, 4);
  assert.equal(at(list, "cover"), T2.toISOString());
  assert.equal(at(list, "book"), T1.toISOString());
});

test("the dates are per schema: a new publish an older app cannot read moves only the schemas that get it", async () => {
  const edition = { editionFormat: 1, version: 1, formatVersion: 1, bytes: 1000, audio: { en: { version: 1, bytes: 100 } } };
  const current = (version) => metaOf("Moon Fox", { version, audio: { en: { version, bytes: 100, "Schema-version": 4, "Compatibility-Schema-Versions": [] } } });
  const w = world({ [A]: current(2) }, () => ["story-v2.dino", "audio-en-v2.zip", "edition-20270101T000000Z.json"]);
  w.bucket.objects.set(`${folder(A)}edition-20270101T000000Z.json`, JSON.stringify(edition));
  await sync(w, T1);
  assert.deepEqual(fileRows(w, A, 1).filter((row) => row.kind === "book").map((row) => row.sig), ["v1"], "schema 1 gets the older edition");
  assert.deepEqual(fileRows(w, A, 4).filter((row) => row.kind === "book").map((row) => row.sig), ["v2"]);
  assert.deepEqual([fileRows(w, A, 2).length, fileRows(w, A, 3).length], [0, 0], "no edition is readable by 2 or 3: no files");
  w.bucket.books.set(A, current(3));
  w.bucket.objects.set(`${folder(A)}edition-20270101T000000Z.json`, JSON.stringify(edition));
  const bigger = w.bucket;
  const extra = ["story-v2.dino", "audio-en-v2.zip", "story-v3.dino", "audio-en-v3.zip", "edition-20270101T000000Z.json"];
  Object.assign(bigger, { list: async ({ prefix }) => ({ objects: [...bigger.books.keys()].flatMap((id) => ["meta.json", "cover.jpg", "story-v1.dino", "audio-en-v1.zip", ...extra].map((file) => ({ key: `${folder(id)}${file}` }))).filter((object) => object.key.startsWith(prefix)), truncated: false }) });
  await sync(w, T2);
  assert.ok(fileRows(w, A, 4).filter((row) => row.kind === "book").every((row) => row.sig === "v3" && row.at === T2.toISOString()));
  assert.ok(fileRows(w, A, 1).every((row) => row.at === T1.toISOString()), "schema 1 still gets its edition and its dates stayed");
});

test("writer: a removal is dated, and a book that comes back is dated again", async () => {
  const w = world();
  await sync(w, T1);
  w.bucket.books.delete(B);
  await sync(w, T2);
  assert.deepEqual(rows(w, "SELECT book_id AS b, is_listed AS l, updated_at AS t FROM books ORDER BY b").map((row) => `${row.l}:${row.t}`), [`1:${T1.toISOString()}`, `0:${T2.toISOString()}`]);
  assert.equal(rows(w, `SELECT changed_at AS t FROM book_changes WHERE book_id = '${B}' AND reader_schema = 0`)[0].t, T2.toISOString());
  w.bucket.books.set(B, metaOf("Sun Hare"));
  await sync(w, T3);
  assert.equal(rows(w, `SELECT changed_at AS t FROM book_changes WHERE book_id = '${B}' AND reader_schema = 0`)[0].t, T3.toISOString());
});

test("writer: the daily tags date the books whose saved tag changed, and only those", async () => {
  const w = world();
  await sync(w, T1);
  const stamp = (at) => () => new Date(at);
  await saveStoreTags(w.db, new Map([[A, "Popular"]]), "2026-12-31", stamp("2026-12-31T20:00:00.000Z"));
  const dated = () => rows(w, "SELECT book_id AS b, changed_at AS t FROM book_changes WHERE reader_schema = 0 ORDER BY b").map((row) => `${row.b === A ? "A" : "B"}:${row.t}`);
  assert.deepEqual(dated(), ["A:2026-12-31T20:00:00.000Z", `B:${T1.toISOString()}`]);
  await saveStoreTags(w.db, new Map([[A, "Popular"], [B, "KidsFavourite"]]), "2026-12-31", stamp("2026-12-31T21:00:00.000Z"));
  assert.deepEqual(dated(), ["A:2026-12-31T20:00:00.000Z", "B:2026-12-31T21:00:00.000Z"], "A's tag did not change");
  await saveStoreTags(w.db, new Map([[B, "KidsFavourite"]]), "2026-12-31", stamp("2026-12-31T22:00:00.000Z"));
  assert.deepEqual(dated(), ["A:2026-12-31T22:00:00.000Z", "B:2026-12-31T21:00:00.000Z"], "a tag that went away is a change too");
});

test("writer: stampBooks dates the books it is given, for every reader, and never throws", async () => {
  const w = world();
  await sync(w, T1);
  await stampBooks(w.db, [A], "2026-12-31T23:00:00.000Z");
  assert.equal(rows(w, `SELECT changed_at AS t FROM book_changes WHERE book_id = '${A}' AND reader_schema = 0`)[0].t, "2026-12-31T23:00:00.000Z");
  await stampBooks(w.db, [A], "2026-12-31T22:00:00.000Z");
  assert.equal(rows(w, `SELECT changed_at AS t FROM book_changes WHERE book_id = '${A}' AND reader_schema = 0`)[0].t, "2026-12-31T23:00:00.000Z", "an older time never replaces a newer one");
  const { lines } = await quietly(() => stampBooks({ prepare: () => { throw new Error("D1 down"); } }, [A], "x"));
  assert.match(lines[0], /not dated/);
});

test("books that are in the database before the date tables exist are still dated, and get their rows on the next update", async () => {
  const w = world();
  await sync(w, T1);
  w.db.sqlite.exec("DROP TABLE book_changes; DROP TABLE book_file_dates");
  const { lines } = await sync(w, T2);
  assert.ok(lines.some((line) => /book_changes|book dates/.test(line)), "a missing table is a log line");
  assert.equal(rows(w, "SELECT COUNT(*) AS n FROM books WHERE is_listed = 1")[0].n, 2, "the books are untouched");
  w.db.sqlite.exec(readSchemaDateTables());
  await reconcileChanges(w.db);
  assert.deepEqual(rows(w, "SELECT changed_at AS t FROM book_changes ORDER BY book_id").map((row) => row.t), [T1.toISOString(), T1.toISOString()], "each from the row in books");
  assert.match(RECONCILE_SQL, /updated_at FROM books/);
});

function readSchemaDateTables() {
  const sql = readFileSync(new URL("./schema/books.sql", import.meta.url), "utf8");
  return sql.slice(sql.indexOf("CREATE TABLE IF NOT EXISTS book_changes"), sql.indexOf("-- The closed lists"));
}
