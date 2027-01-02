// Run: node --test tools/dino/paperbacks/paperbacks.test.mjs (Slice 775 part E). Network and database are fakes; no live data, no internet.
import test from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

import { Page, deleteSql, judgePage, planWrite, readStories, run, shortenLink, showLines, upsertSql, writeSql } from "./paperbacks.mjs";

const ID = "a".repeat(32);
const stories = [{ id: ID, title: "Moon Fox", language: "en", titles: { de: "Mondfuchs" }, paperbacks: { en: "https://amazon.co.uk/dp/B0TEST0001" } }, { id: "b".repeat(32), title: "Sun Hare", language: "en" }];
const OPEN = [200, '<span id="productTitle">x</span>'];

function deps({ page = OPEN, list = () => stories } = {}) {
  const log = { sql: [], said: [] };
  return { log, readList: async () => list(log), fetchPage: async () => page, runSql: async (sql) => void log.sql.push(sql), sleep: async () => {}, now: () => "2026-12-31T10:00:00.000Z", say: (line) => log.said.push(line) };
}

test("a link is shortened to its product number and loses its tracking parts", () => {
  assert.equal(shortenLink("https://www.amazon.co.uk/Some-Title/dp/b0test0001/ref=sr_1_1?tag=x&utm=y#top"), "https://www.amazon.co.uk/dp/B0TEST0001");
  assert.equal(shortenLink("https://amazon.de/gp/product/B0TEST0001?th=1"), "https://amazon.de/dp/B0TEST0001");
});

test("only an https Amazon product page is accepted", () => {
  for (const bad of ["http://amazon.com/dp/B0TEST0001", "https://amazon.com.evil.io/dp/B0TEST0001", "https://amazon.com/s?k=dino", "https://amazon.com/dp/short", "nonsense", "https://u:p@amazon.com/dp/B0TEST0001"]) assert.equal(shortenLink(bad), null, bad);
});

test("a robot check is never called dead or good", () => {
  assert.equal(judgePage(200, "<title>Robot Check</title> Enter the characters you see below"), Page.Unconfirmed);
  assert.equal(judgePage(404, "<title>Robot Check</title>"), Page.Unconfirmed);
  assert.equal(judgePage(503, ""), Page.Unconfirmed);
  assert.equal(judgePage(200, "<html>something else</html>"), Page.Unconfirmed);
  assert.equal(judgePage(404, "Page not found"), Page.Dead);
  assert.equal(judgePage(...OPEN), Page.Open);
});

test("add checks the book, the language and the page, writes one row and reads the list until it shows", async () => {
  let reads = 0;
  const fake = deps({ list: () => (reads++ < 2 ? stories : [{ ...stories[0], paperbacks: { en: "https://amazon.co.uk/dp/B0TEST0001", de: "https://www.amazon.de/dp/B0TEST0002" } }]) });
  assert.equal(await run(["add", "mondfuchs", "de", "https://www.amazon.de/x/dp/B0TEST0002?tag=1"], fake), 0);
  assert.equal(fake.log.sql.length, 1);
  assert.match(fake.log.sql[0], /^INSERT INTO paperbacks .*'https:\/\/www\.amazon\.de\/dp\/B0TEST0002'/);
  assert.match(fake.log.said.at(-1), /^done:/);
});

test("a language the book does not have, a dead page and an unknown book write nothing", async () => {
  for (const [args, page] of [[["add", "Moon Fox", "fa", "https://amazon.de/dp/B0TEST0002"], OPEN], [["add", "Moon Fox", "de", "https://amazon.de/dp/B0TEST0002"], [404, "gone"]], [["add", "Nobody", "en", "https://amazon.de/dp/B0TEST0002"], OPEN]]) {
    const fake = deps({ page });
    await assert.rejects(run(args, fake));
    assert.equal(fake.log.sql.length, 0);
  }
});

test("an unconfirmed page says so and writes nothing until --unchecked", async () => {
  const fake = deps({ page: [200, "Robot Check"] });
  await assert.rejects(run(["add", "Moon Fox", "de", "https://amazon.de/dp/B0TEST0002"], fake), /could not confirm/);
  assert.equal(fake.log.sql.length, 0);
  const plan = await planWrite({ stories, fetchPage: async () => [200, "Robot Check"], name: "Moon Fox", language: "de", link: "https://amazon.de/dp/B0TEST0002", unchecked: true });
  assert.equal(plan.page, Page.Unconfirmed);
});

test("dry run, remove and show", async () => {
  const dry = deps();
  assert.equal(await run(["change", "Moon Fox", "en", "https://amazon.co.uk/dp/B0TEST0009", "--dry-run"], dry), 0);
  assert.equal(dry.log.sql.length, 0);
  const gone = deps({ list: () => [{ ...stories[0], paperbacks: undefined }] });
  assert.equal(await run(["remove", "Moon Fox", "en"], gone), 0);
  assert.ok(gone.log.sql[0].startsWith(`DELETE FROM paperbacks WHERE book_id = '${ID}' AND language_code = 'en'; INSERT INTO book_changes`));
  const shown = deps();
  await run(["show"], shown);
  assert.deepEqual(shown.log.said, showLines(stories));
  assert.deepEqual(shown.log.said, [`${ID}\tMoon Fox\ten\thttps://amazon.co.uk/dp/B0TEST0001`]);
});

test("the SQL reaches wrangler as one argument in a real child process", () => {
  const folder = mkdtempSync(join(tmpdir(), "paperbacks-"));
  try {
    const echo = join(folder, "wrangler.mjs"); // stands in for wrangler: it writes down the arguments it got
    const got = join(folder, "args.json");
    writeFileSync(echo, `import { writeFileSync } from "node:fs"; writeFileSync(${JSON.stringify(got)}, JSON.stringify(process.argv.slice(2)));`);
    const sql = upsertSql(ID, "de", "https://www.amazon.de/dp/B0TEST0002", "2026-12-31T10:00:00.000Z");
    writeSql(sql, echo);
    assert.deepEqual(JSON.parse(readFileSync(got, "utf8")), ["d1", "execute", "dino-stats", "--remote", "--command", sql]);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test("a bad answer of the live list is an error in words", async () => {
  const answers = [async () => { throw new TypeError("fetch failed"); }, async () => ({ ok: false, status: 503, json: async () => ({ stories: [] }) }), async () => ({ ok: true, status: 200, json: async () => ({ error: "x" }) }), async () => ({ ok: true, status: 200, json: async () => JSON.parse("<html>") })];
  for (const answer of answers) await assert.rejects(readStories(answer), /could not read the live list .*: try again/);
  assert.deepEqual(await readStories(async () => ({ ok: true, status: 200, json: async () => ({ stories }) })), stories);
});

test("a bad answer while waiting after a write means not shown yet, never a failed write", async () => {
  let reads = 0;
  const fake = deps({ list: () => { if (reads++ > 0) throw new Error("could not read the live list"); return stories; } });
  assert.equal(await run(["add", "Moon Fox", "de", "https://amazon.de/dp/B0TEST0002"], fake), 2);
  assert.equal(fake.log.sql.length, 1);
  assert.match(fake.log.said.at(-1), /^written, but/);
});

// The script itself, with a fake fetch loaded before it and a process.exit that says it was called (it crashes Node on Windows after a real fetch).
test("the script ends on its own with its exit code, never through process.exit", () => {
  const script = fileURLToPath(new URL("./paperbacks.mjs", import.meta.url));
  for (const [answer, code, words] of [["{ ok: true, status: 200, json: async () => ({ stories: [] }) }", 0, /^$/], ["{ ok: false, status: 500 }", 1, /could not read the live list .*500/]]) {
    const preload = `data:text/javascript,process.exit = () => process.reallyExit(99); globalThis.fetch = async () => (${answer});`;
    const done = spawnSync(process.execPath, ["--import", preload, script, "show"], { encoding: "utf8" });
    assert.equal(done.status, code, done.stderr);
    assert.match(done.stderr.trim(), words);
  }
});

// Slice 789 part B2: a paperback change dates its book in real SQLite, and the stamp is the Worker's own statement.
test("a paperback write and a removal date the book for every reader", async () => {
  const { DatabaseSync } = await import("node:sqlite");
  const { STAMP_BOOK_SQL } = await import("../../../worker/book-changes.ts");
  const { stampSql } = await import("./paperbacks.mjs");
  assert.equal(stampSql(ID), STAMP_BOOK_SQL.replace("?", `'${ID}'`));
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("../../../worker/schema/books.sql", import.meta.url), "utf8"));
  db.exec(`INSERT INTO books (book_id, original_language, access, version, format_version, source_hash, updated_at) VALUES ('${ID}', 'en', 'free', 1, 1, 'h', '2020-01-01T00:00:00.000Z')`);
  db.exec(upsertSql(ID, "en", "https://www.amazon.co.uk/dp/B0TEST0001", "2027-01-02T00:00:00.000Z"));
  const first = db.prepare("SELECT changed_at AS t FROM book_changes WHERE book_id = ? AND reader_schema = 0").get(ID).t;
  assert.match(first, /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$/);
  assert.ok(first > "2020-01-01T00:00:00.000Z");
  db.exec("UPDATE book_changes SET changed_at = '2021-01-01T00:00:00.000Z'");
  db.exec(deleteSql(ID, "en"));
  assert.ok(db.prepare("SELECT changed_at AS t FROM book_changes WHERE book_id = ?").get(ID).t > "2021-01-01T00:00:00.000Z");
});

test("rows are built only from checked parts", () => {
  assert.throws(() => upsertSql("x", "en", "https://amazon.com/dp/B0TEST0001", "t"));
  assert.throws(() => upsertSql(ID, "en", "https://amazon.com/dp/B0TEST0001?tag=1", "t"));
  assert.throws(() => deleteSql(ID, "en'; --"));
});
