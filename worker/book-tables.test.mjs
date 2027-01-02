// Run: node --test worker/book-tables.test.mjs (Slice 786 A2: worker/schema/books.sql and the rows of one book). Made-up books only.
// The D1 database is a real SQLite (node:sqlite) running the schema files, so the SQL the Worker sends is the SQL that is tested.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { authorsOf, bookRowsOf, sourceHashOf } from "./book-tables.ts";
import { NEWER_APP_LANGUAGES, OLDER_APP_LANGUAGES, STORE_THEMES } from "./stories.ts";
import { STORE_TAGS } from "./store-tags.ts";

const SCHEMA = readFileSync(new URL("./schema/books.sql", import.meta.url), "utf8");
const TABLES = ["languages", "age_ranges", "books", "book_texts", "authors", "author_names", "book_authors", "themes", "book_themes", "tags", "book_tags", "book_sound_versions", "book_sound_older_readers", "products", "product_books", "store_countries", "product_prices", "paperbacks", "book_editions", "book_changes", "book_file_dates"];

function schemaTwice() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec(SCHEMA);
  sqlite.exec(SCHEMA); // the deploy applies every file on every run
  return sqlite;
}

const column = (sqlite, sql) => sqlite.prepare(sql).all().map((row) => Object.values(row)[0]);

test("the script runs twice and holds the 22 tables of the approved design and the date tables", () => {
  const sqlite = schemaTwice();
  const names = column(sqlite, "SELECT name FROM sqlite_master WHERE type = 'table'");
  assert.deepEqual([...names].sort(), [...TABLES].sort());
});

test("languages, themes and tags hold exactly the code's lists, in the code's order, after two runs", () => {
  const sqlite = schemaTwice();
  assert.deepEqual(column(sqlite, "SELECT language_code FROM languages ORDER BY list_order"), [...OLDER_APP_LANGUAGES, ...NEWER_APP_LANGUAGES]);
  assert.deepEqual(column(sqlite, "SELECT theme_code FROM themes ORDER BY theme_code"), [...STORE_THEMES].sort());
  assert.deepEqual(column(sqlite, "SELECT tag_code FROM tags ORDER BY priority"), [...STORE_TAGS]);
});

const entry = (meta = {}) => ({ id: "a".repeat(32), version: 1, hasCover: true, meta: { schemaVersion: 1, title: "Moon Fox", language: "en", themes: [], authors: null, author: null, titles: null, blurbs: null, creditsByLanguage: null, credits: null, access: "free", ...meta } });
const known = { languages: new Set(["en", "fa"]), themes: new Set(["bedtime"]) };

test("one writer, two writers in order, and Traditional is nobody", () => {
  assert.deepEqual(authorsOf(entry({ author: "Ann Writer" })), ["Ann Writer"]);
  assert.deepEqual(authorsOf(entry({ author: "Ann Writer & Bo Writer" })), ["Ann Writer", "Bo Writer"]);
  assert.deepEqual(authorsOf(entry({ author: "Traditional" })), []);
  assert.deepEqual(authorsOf(entry({ authors: ["Bo Writer", "bo writer", "Ann Writer"], author: "ignored" })), ["Bo Writer", "Ann Writer"]);
});

test("a theme or language the tables do not know is skipped, not a failed book", () => {
  const rows = bookRowsOf(entry({ themes: ["bedtime", "space"], titles: { fa: "x", xx: "y" } }), known);
  assert.deepEqual(rows.themes, ["bedtime"]);
  assert.deepEqual(rows.texts.map((text) => text.l).sort(), ["en", "fa"]);
  assert.equal(bookRowsOf(entry({ language: "xx" }), known), null);
});

test("the hash follows the rows: same book, same hash; a changed title, another", async () => {
  const first = await sourceHashOf(bookRowsOf(entry(), known));
  assert.equal(first, await sourceHashOf(bookRowsOf(entry(), known)));
  assert.notEqual(first, await sourceHashOf(bookRowsOf(entry({ title: "Moon Fox 2" }), known)));
  assert.match(first, /^[0-9a-f]{64}$/);
});
