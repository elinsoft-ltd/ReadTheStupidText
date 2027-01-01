// Run: node --test worker/author-names.test.mjs (Slice 776 part A1: each writer's name per language in the list; real SQLite, made-up books only).
import test from "node:test";
import assert from "node:assert/strict";

import { authorNamesOf } from "./author-names.ts";
import { fakeBucket, filledTables, quietly } from "./book-list-support.mjs";
import { SHARED_SCHEMA_VERSION, readListFile, writerNamesOf } from "./book-list.ts";
import { runBookSync } from "./book-sync.ts";
import { serveObject } from "./downloads.ts";
import { handleStories, writeKeptList } from "./stories.ts";

const [A, B] = [1, 2].map((n) => n.toString(16).padStart(32, "0"));
const meta = (title, author) => ({ schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: "2020-01-01", addedAt: "2020-01-01T10:00:00.000Z", access: "free", bytes: 1000, author, audio: { en: { version: 1, bytes: 100 } } });
const bucket = () => fakeBucket(new Map([[A, meta("Moon Fox", "Ann Writer & Bo Writer")], [B, meta("Sun Hare", "Traditional")]]), () => []);

async function listWith(rows, db) {
  db ??= await filledTables(bucket());
  const add = db.sqlite.prepare("INSERT INTO author_names (author_id, language_code, name) VALUES ((SELECT author_id FROM authors WHERE name = ?), ?, ?)");
  for (const row of rows) add.run(...row);
  const response = await handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket(), STATS: db }, "", serveObject);
  assert.equal(response.status, 200);
  const body = await response.json();
  return { stories: body.stories, writerNames: body.writerNames, db };
}

test("the shared list's version went up for the new field", () => assert.ok(SHARED_SCHEMA_VERSION >= 8));

test("a book carries each of its writers' names per language; a book with none has no field", async () => {
  await assert.rejects(() => listWith([["Nobody", "fa", "x"]]), /NOT NULL/, "a name for a writer that is not in authors cannot be stored");
  const { stories } = await listWith([["Ann Writer", "en", "Ann Writer"], ["Ann Writer", "fa", "آن رایتر"]]);
  const moon = stories.find((story) => story.id === A);
  assert.deepEqual(moon.authorNames, { "Ann Writer": { en: "Ann Writer", fa: "آن رایتر" } });
  assert.equal("authorNames" in stories.find((story) => story.id === B), false);
});

test("a change to author_names alone reaches the list, and a book update never rebuilds it", async () => {
  const { db } = await listWith([["Bo Writer", "fa", "بو"]]);
  db.sqlite.prepare("UPDATE author_names SET name = ? WHERE language_code = 'fa'").run("بُو");
  await quietly(() => runBookSync({ DOWNLOADS: bucket(), STATS: db }, () => new Date("2027-01-01T10:00:00.000Z")));
  const response = await handleStories(new Request("https://x.test/api/stories?t=1"), { DOWNLOADS: bucket(), STATS: db }, "", serveObject);
  const moon = (await response.json()).stories.find((story) => story.id === A);
  assert.deepEqual(moon.authorNames, { "Bo Writer": { fa: "بُو" } });
});

test("writers with names and no listed book are in the top-level writerNames, which is there and empty when there are none", async () => {
  const empty = await handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket(), STATS: await filledTables(bucket()) }, "", serveObject);
  assert.deepEqual((await empty.json()).writerNames, {});
  const db = await filledTables(bucket());
  db.sqlite.prepare("INSERT INTO authors (name) VALUES ('Cy Writer')").run();
  const response = await listWith([["Cy Writer", "fa", "سای"], ["Ann Writer", "en", "Ann"]], db);
  assert.deepEqual(response.writerNames, { "Cy Writer": { fa: "سای" } }, "a writer of a listed book is in that book's authorNames only");
});

test("writerNames survives the shared copy and the kept file", async () => {
  const db = await filledTables(bucket());
  db.sqlite.prepare("INSERT INTO authors (name) VALUES ('Cy Writer')").run();
  db.sqlite.prepare("INSERT INTO author_names (author_id, language_code, name) VALUES ((SELECT author_id FROM authors WHERE name = 'Cy Writer'), 'fa', 'سای')").run();
  const files = bucket();
  assert.equal(await writeKeptList(files, db), true);
  assert.deepEqual(writerNamesOf((await readListFile(files)).entries), { "Cy Writer": { fa: "سای" } });
  const held = [];
  const shared = { match: async () => held.at(-1)?.clone(), put: async (_request, response) => void held.push(response) };
  const first = await handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket(), STATS: db }, "", serveObject, undefined, undefined, undefined, { shared });
  assert.deepEqual((await first.json()).writerNames, { "Cy Writer": { fa: "سای" } });
  assert.deepEqual((await held.at(-1).clone().json()).writers, { "Cy Writer": { fa: "سای" } });
});

test("a bad row is dropped alone", () => {
  assert.deepEqual(authorNamesOf([{ n: "Ann", l: "fa", t: "آن" }, { n: "Ann", l: "XX1", t: "no" }, { n: "Ann", l: "de", t: "  " }, { n: "", l: "de", t: "x" }]), { Ann: { fa: "آن" } });
  assert.equal(authorNamesOf([]), null);
});
