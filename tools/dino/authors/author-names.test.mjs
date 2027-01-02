// Run: node --test tools/dino/authors/author-names.test.mjs (Slice 776 part A1). Network and database are fakes; made-up writers only.
import test from "node:test";
import assert from "node:assert/strict";
import { DatabaseSync } from "node:sqlite";
import { readFileSync } from "node:fs";

import { LANGUAGES, checkNames, findWriter, namesInList, newWriter, newWriterSql, readInput, run, showLines, upsertSql, writersOfList } from "./author-names.mjs";

const all = (prefix) => Object.fromEntries(LANGUAGES.map((language) => [language, `${prefix} ${language}`]));
const stories = [
  { id: "a", author: "Ann Writer & Bo Writer", authors: ["Ann Writer", "Bo Writer"], authorNames: { "Ann Writer": all("Ann") } },
  { id: "b", author: "Traditional", authors: null },
  { id: "c", author: "Cy Writer", authors: null },
];

function deps({ list = () => stories, writerNames = () => ({}), input = all("New") } = {}) {
  const log = { sql: [], said: [] };
  return { log, readList: async () => ({ stories: list(log), writerNames: writerNames(log) }), readInput: async () => input, runSql: async (sql) => void log.sql.push(sql), sleep: async () => {}, say: (line) => log.said.push(line) };
}

test("the writers are read once, Traditional is nobody", () => assert.deepEqual(writersOfList(stories), ["Ann Writer", "Bo Writer", "Cy Writer"]));

test("a writer is found by the list's own spelling, letter case ignored; a near spelling, Traditional and a stranger are refused", () => {
  assert.equal(findWriter(stories, "ann writer"), "Ann Writer");
  for (const bad of ["Anne Writer", "Traditional", "", undefined, "Nobody"]) assert.throws(() => findWriter(stories, bad), /not a writer/);
});

test("names are checked: known languages, no empty name, all of them for add", () => {
  assert.throws(() => checkNames({ xx: "a" }, { all: false }), /not an app language/);
  assert.throws(() => checkNames({ en: "  " }, { all: false }), /empty/);
  assert.throws(() => checkNames({}, { all: false }), /no names/);
  assert.throws(() => checkNames([], { all: false }), /JSON object/);
  assert.throws(() => checkNames({ en: "a" }, { all: true }), /missing: ar/);
  assert.deepEqual(checkNames({ fa: " x " }, { all: false }), { fa: "x" });
  assert.equal(Object.keys(checkNames(all("A"), { all: true })).length, 22);
});

test("the statement writes real rows in real SQLite, replaces a language and never makes a writer", () => {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("../../../worker/schema/books.sql", import.meta.url), "utf8"));
  db.exec("INSERT INTO authors (name) VALUES ('Ann Writer')");
  db.exec(upsertSql("Ann Writer", { en: "Ann O'Writer", fa: "آن" }));
  db.exec(upsertSql("ann writer", { fa: "آنا" }));
  db.exec(upsertSql("Nobody", { en: "x" }));
  assert.deepEqual(db.prepare("SELECT language_code AS l, name AS n FROM author_names ORDER BY l").all().map((row) => ({ ...row })), [{ l: "en", n: "Ann O'Writer" }, { l: "fa", n: "آنا" }]);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM authors").get().n, 1);
});

test("add writes one statement and reads the list until the names show", async () => {
  let reads = 0;
  const d = deps({ list: () => (reads += 1) < 3 ? stories : stories.map((story) => story.id === "c" ? { ...story, authorNames: { "Cy Writer": all("New") } } : story) });
  assert.equal(await run(["add", "cy writer", "--file", "x.json"], d), 0);
  assert.equal(d.log.sql.length, 1);
  assert.match(d.log.said.at(-1), /^done/);
});

test("add refuses a writer that has names; change replaces some; dry run writes nothing; an unseen change exits 2", async () => {
  await assert.rejects(() => run(["add", "Ann Writer", "--stdin"], deps()), /already has names/);
  const changing = deps({ input: { fa: "نام" } });
  assert.equal(await run(["change", "Ann Writer", "--stdin", "--dry-run"], changing), 0);
  assert.equal(changing.log.sql.length, 0);
  assert.equal(await run(["change", "Ann Writer", "--stdin"], changing), 2);
  assert.equal(changing.log.sql.length, 1);
});

test("a new writer needs --new-writer: a typo is still refused, and with the flag the writer and the names are written and read back from writerNames", async () => {
  const typo = deps();
  await assert.rejects(() => run(["add", "Ann Writr", "--stdin"], typo), /not a writer.*--new-writer/);
  assert.equal(typo.log.sql.length, 0);
  const d = deps({ writerNames: (log) => log.sql.length === 0 ? {} : { "Di Writer": all("New") } });
  assert.equal(await run(["add", "Di Writer", "--new-writer", "--stdin"], d), 0);
  assert.deepEqual(d.log.sql, [newWriterSql("Di Writer"), upsertSql("Di Writer", all("New"))]);
  await assert.rejects(() => run(["add", "Di Writer", "--new-writer", "--stdin"], deps({ writerNames: () => ({ "Di Writer": all("Di") }) })), /already has names/);
  await assert.rejects(() => run(["change", "Di Writer", "--new-writer", "--stdin"], deps()), /goes with add only/);
  await assert.rejects(() => run(["add", "Di", "Writer", "--new-writer", "--stdin"], deps()), /in quotes/);
  assert.throws(() => newWriter(stories, "Di & Ed"), /one writer at a time/);
  assert.equal(newWriter(stories, "ann WRITER"), "Ann Writer");
});

test("a writer with names and no live book can be changed and is shown as such", async () => {
  const held = { "Di Writer": { en: "Di" } };
  assert.equal(await run(["change", "di writer", "--stdin", "--dry-run"], deps({ writerNames: () => held, input: { fa: "دی" } })), 0);
  assert.ok(showLines(stories, held).some((line) => /^Di Writer\t1 of 22 languages, missing ar .*\(no live book\)$/.test(line)));
});

// Slice 789 part B2: a writer's names date every book of the writer (every reader), in real SQLite; the stamp is the Worker's own statement.
test("writing a writer's names dates the writer's books and nobody else's", async () => {
  const { STAMP_WRITER_BOOKS_SQL } = await import("../../../worker/book-changes.ts");
  const { stampSql } = await import("./author-names.mjs");
  assert.equal(stampSql("Ann Writer"), STAMP_WRITER_BOOKS_SQL.replace("?", "'Ann Writer'"));
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("../../../worker/schema/books.sql", import.meta.url), "utf8"));
  for (const id of ["b1", "b2"]) db.exec(`INSERT INTO books (book_id, original_language, access, version, format_version, source_hash, updated_at) VALUES ('${id}', 'en', 'free', 1, 1, 'h', '2020-01-01T00:00:00.000Z')`);
  db.exec("INSERT INTO authors (name) VALUES ('Ann Writer'), ('Bo Writer')");
  db.exec("INSERT INTO book_authors (book_id, author_id, position) VALUES ('b1', 1, 0), ('b2', 2, 0)");
  db.exec(upsertSql("ann writer", { en: "Ann" }));
  assert.deepEqual(db.prepare("SELECT book_id AS b, reader_schema AS s FROM book_changes ORDER BY b").all().map((row) => ({ ...row })), [{ b: "b1", s: 0 }]);
});

test("a new writer is one row in real SQLite whatever the letter case", () => {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("../../../worker/schema/books.sql", import.meta.url), "utf8"));
  db.exec(newWriterSql("Di O'Writer"));
  db.exec(newWriterSql("di o'writer"));
  db.exec(upsertSql("Di O'Writer", { fa: "دی" }));
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM authors").get().n, 1);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM author_names").get().n, 1);
});

test("show lists the writers with no names and the languages missing", () => {
  const lines = showLines([...stories.slice(0, 1), { id: "d", authors: ["Di Writer"], authorNames: { "Di Writer": { en: "Di" } } }, stories[2]]);
  assert.ok(lines.includes("Bo Writer\t(no names)"));
  assert.ok(lines.some((line) => /^Di Writer\t1 of 22 languages, missing ar/.test(line)));
  assert.deepEqual(namesInList(stories, "ann writer").en, "Ann en");
});

test("the names come from a file or standard input, and an unreadable input is said in words", async () => {
  assert.deepEqual(await readInput(["add", "x", "--file", "f.json"], () => '{"en":"A"}'), { en: "A" });
  assert.deepEqual(await readInput(["add", "x", "--stdin"], undefined, async () => '{"en":"B"}'), { en: "B" });
  await assert.rejects(() => readInput(["add", "x"]), /--file/);
  await assert.rejects(() => readInput(["add", "x", "--file", "f"], () => "nope"), /not valid JSON/);
});
