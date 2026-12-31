// Run: node --test worker/store-tags.test.mjs (Slice 643: the store tags worked out from the added date and the play counts).
// The D1 database is a real SQLite (node:sqlite) running worker/schema/stats.sql, so the SQL the Worker sends is the SQL that is tested.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { MIN_FAMILIES, NEWEST_COUNT, NEW_FOR_DAYS, TOP_COUNT, computeStoreTags, readPlayCounts, readStoreTags, saveStoreTags, storeTagsOf } from "./store-tags.ts";

const NOW = Date.parse("2026-12-15T12:00:00Z");
const DAY_MS = 86_400_000;
const daysAgo = (days) => new Date(NOW - days * DAY_MS).toISOString();
const book = (id, added) => ({ id, added });
const tagged = (books) => [...storeTagsOf(books, NOW).keys()].sort();

test("the three newest books are New however old they are", () => {
  const books = [book("a", daysAgo(100)), book("b", daysAgo(200)), book("c", daysAgo(300)), book("d", daysAgo(400))];
  assert.equal(NEWEST_COUNT, 3);
  assert.deepEqual(tagged(books), ["a", "b", "c"]);
  assert.equal(storeTagsOf(books, NOW).get("a"), "New");
});

test("a book added 10 days ago is New even as the fifth newest", () => {
  const books = [book("a", daysAgo(1)), book("b", daysAgo(2)), book("c", daysAgo(3)), book("d", daysAgo(4)), book("fifth", daysAgo(10))];
  assert.ok(tagged(books).includes("fifth"));
});

test("an old book outside the three newest has no tag", () => {
  const books = [book("a", daysAgo(1)), book("b", daysAgo(2)), book("c", daysAgo(3)), book("lion-and-mouse", "2026-06-01")];
  assert.equal(storeTagsOf(books, NOW).get("lion-and-mouse"), undefined);
});

test("the thirtieth day is still New, a moment later is not", () => {
  const newer = [book("a", daysAgo(1)), book("b", daysAgo(2)), book("c", daysAgo(3))];
  assert.equal(NEW_FOR_DAYS, 30);
  assert.ok(tagged([...newer, book("d", daysAgo(30))]).includes("d"));
  assert.ok(!tagged([...newer, book("d", new Date(NOW - 30 * DAY_MS - 1).toISOString())]).includes("d"));
});

test("a date-only added counts, and a book with no readable date is never New", () => {
  assert.deepEqual(tagged([book("dated", "2026-12-01"), book("none", null), book("bad", "yesterday")]), ["dated"]);
});

// Three recent books keep the New places, so the older ones below can only earn a tag from their counts.
const NEWEST = [book("n1", daysAgo(1)), book("n2", daysAgo(2)), book("n3", daysAgo(3))];
const older = (id, days = 100) => book(id, daysAgo(days));
const plays = (finished, replayed, started = 0) => ({ finished, replayed, started });
const tagsWith = (books, counts) => storeTagsOf([...NEWEST, ...books], NOW, new Map(Object.entries(counts)));
const holders = (tags, tag) => [...tags].filter(([, value]) => value === tag).map(([id]) => id).sort();

test("a book with 4 finishing or starting families never ranks, one with 5 does", () => {
  assert.equal(MIN_FAMILIES, 5);
  const tags = tagsWith([older("four"), older("five"), older("f4"), older("s5")], { four: plays(4, 4), five: plays(5, 1), f4: plays(0, 0, 4), s5: plays(0, 0, 5) });
  assert.deepEqual(holders(tags, "KidsFavourite"), ["five"]);
  assert.deepEqual(holders(tags, "Popular"), ["s5"]);
  assert.equal(tags.get("four"), undefined);
  assert.equal(tags.get("f4"), undefined);
});

test("Kids' favourite is the top 3 by replay rate, not by replays", () => {
  assert.equal(TOP_COUNT, 3);
  const tags = tagsWith([older("half"), older("most"), older("all"), older("big")], { half: plays(10, 5), most: plays(10, 8), all: plays(5, 5), big: plays(100, 40) });
  assert.deepEqual(holders(tags, "KidsFavourite"), ["all", "half", "most"]);
});

test("Kids' favourite ties go to more finishing families, then the newer book", () => {
  const counts = { a: plays(20, 10), b: plays(20, 10), more: plays(30, 15), newer: plays(10, 5), oldest: plays(10, 5) };
  const books = [older("a"), older("b"), older("newer", 50), older("oldest", 300)];
  assert.deepEqual(holders(tagsWith([...books, older("more")], counts), "KidsFavourite"), ["a", "b", "more"]);
  assert.deepEqual(holders(tagsWith(books, counts), "KidsFavourite"), ["a", "b", "newer"]);
});

test("Popular ties go to more finishing families, then the newer book", () => {
  const books = [older("finished"), older("newest", 40), older("newer", 50), older("oldest", 300)];
  const tags = tagsWith(books, { finished: plays(3, 0, 8), newest: plays(0, 0, 8), newer: plays(0, 0, 8), oldest: plays(0, 0, 8) });
  assert.deepEqual(holders(tags, "Popular"), ["finished", "newer", "newest"]);
});

test("a New book in the Popular top 3 shows New and no other book takes its place", () => {
  const tags = tagsWith([older("second"), older("third"), older("fourth")], { n1: plays(0, 0, 50), second: plays(0, 0, 40), third: plays(0, 0, 30), fourth: plays(0, 0, 20) });
  assert.equal(tags.get("n1"), "New");
  assert.deepEqual(holders(tags, "Popular"), ["second", "third"]);
  assert.equal(tags.get("fourth"), undefined);
});

test("a book in both top lists shows Kids' favourite and no other book takes its Popular place", () => {
  const counts = { both: plays(10, 10, 50), b: plays(0, 0, 40), c: plays(0, 0, 30), d: plays(0, 0, 20) };
  const tags = tagsWith([older("both"), older("b"), older("c"), older("d")], counts);
  assert.equal(tags.get("both"), "KidsFavourite");
  assert.deepEqual(holders(tags, "Popular"), ["b", "c"]);
});

test("a day with no counts leaves only New", () => {
  assert.deepEqual([...tagsWith([older("a"), older("b")], {}).values()], ["New", "New", "New"]);
});

// A D1Database over node:sqlite: prepare().bind() with all/run, and batch() as one transaction.
function fakeD1() {
  const sqlite = new DatabaseSync(":memory:");
  const schema = readFileSync(new URL("./schema/stats.sql", import.meta.url), "utf8");
  sqlite.exec(schema);
  sqlite.exec(schema); // apply-d1-schema.mjs runs it on every deploy
  sqlite.exec("PRAGMA foreign_keys = ON");
  sqlite.exec(readFileSync(new URL("./schema/books.sql", import.meta.url), "utf8")); // Slice 786 B2: the daily job also writes book_tags
  const statement = (sql, args = []) => ({
    bind: (...values) => statement(sql, values),
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    run: async () => ({ meta: { changes: Number(sqlite.prepare(sql).run(...args).changes) } }),
  });
  return {
    sqlite,
    prepare: (sql) => statement(sql),
    async batch(statements) {
      sqlite.exec("BEGIN");
      try {
        for (const item of statements) await item.run();
        sqlite.exec("COMMIT");
      } catch (error) {
        sqlite.exec("ROLLBACK");
        throw error;
      }
    },
  };
}
const addStat = (db, day, id, metric, value, platform = "android") =>
  db.sqlite.prepare("INSERT INTO daily_stats (day, book, platform, metric, value) VALUES (?, ?, ?, ?, ?)").run(day, id, platform, metric, value);

test("finishes and replays add up over all days, starts over the last 30 days, all platforms together", async () => {
  const db = fakeD1();
  addStat(db, "2025-01-01", "a", "first_finish", 3);
  addStat(db, "2026-12-15", "a", "first_finish", 2, "iphone");
  addStat(db, "2025-01-01", "a", "replayed", 1);
  addStat(db, "2026-11-16", "a", "started_month", 4); // the 30th day, counting the day of the run
  addStat(db, "2026-11-15", "a", "started_month", 100);
  addStat(db, "2026-12-15", "a", "started_month", 1, "ipad");
  addStat(db, "2026-12-15", "a", "downloads", 900);
  assert.deepEqual([...(await readPlayCounts(db, "2026-12-15"))], [["a", { finished: 5, replayed: 1, started: 5 }]]);
});

test("the latest saved day is read, a second run of a day replaces it, and no saved day is null", async () => {
  const db = fakeD1();
  assert.equal(await readStoreTags(db), null);
  await saveStoreTags(db, new Map([["a", "Popular"]]), "2026-12-13");
  await saveStoreTags(db, new Map([["a", "New"], ["b", "KidsFavourite"]]), "2026-12-14");
  await saveStoreTags(db, new Map([["b", "Popular"]]), "2026-12-14");
  assert.deepEqual([...(await readStoreTags(db))], [["b", "Popular"]]);
  db.sqlite.exec("INSERT INTO store_tags (book, tag, day) VALUES ('c', 'Hot', '2026-12-14')");
  assert.deepEqual([...(await readStoreTags(db))], [["b", "Popular"]]);
});

test("one run ranks the counts and saves the day's tags", async () => {
  const db = fakeD1();
  addStat(db, "2026-12-10", "old", "first_finish", 6);
  assert.equal(await computeStoreTags(db, [...NEWEST, older("old")], NOW), 4);
  const rows = db.sqlite.prepare("SELECT book, tag, day FROM store_tags ORDER BY book").all().map((row) => `${row.book} ${row.tag} ${row.day}`);
  assert.deepEqual(rows, ["n1 New 2026-12-15", "n2 New 2026-12-15", "n3 New 2026-12-15", "old KidsFavourite 2026-12-15"]);
});

// Slice 786 B2: the daily job also replaces `book_tags` (Kids' favourite and Popular only, only for books that exist) in the same transaction.
function addBook(db, id) {
  db.sqlite.prepare("INSERT INTO languages (language_code, list_order) VALUES ('en', 1) ON CONFLICT DO NOTHING").run();
  db.sqlite.prepare("INSERT INTO books (book_id, original_language, access, version, format_version, source_hash, updated_at) VALUES (?, 'en', 'free', 1, 1, 'h', 'x')").run(id);
}
const bookTags = (db) => db.sqlite.prepare("SELECT book_id, tag_code FROM book_tags ORDER BY book_id").all().map((row) => `${row.book_id} ${row.tag_code}`);
const markedDay = (db) => db.sqlite.prepare("SELECT value FROM meta WHERE key = 'book_tags_day'").get()?.value;

test("book_tags holds Kids' favourite and Popular of listed books, never New, and the day is marked", async () => {
  const db = fakeD1();
  for (const id of ["a", "b", "c"]) addBook(db, id);
  await saveStoreTags(db, new Map([["a", "New"], ["b", "KidsFavourite"], ["c", "Popular"]]), "2026-12-15");
  assert.deepEqual(bookTags(db), ["b KidsFavourite", "c Popular"]);
  assert.equal(markedDay(db), "2026-12-15");
});

test("a tag of a book that is not in books is left out of book_tags and nothing fails (foreign key)", async () => {
  const db = fakeD1();
  addBook(db, "a");
  await saveStoreTags(db, new Map([["a", "Popular"], ["ghost", "KidsFavourite"]]), "2026-12-15");
  assert.deepEqual(bookTags(db), ["a Popular"]);
  assert.equal(db.sqlite.prepare("SELECT COUNT(*) AS n FROM store_tags").get().n, 2, "store_tags keeps the day as before");
});

test("a day on which no book earns a tag empties book_tags: the old ones do not come back", async () => {
  const db = fakeD1();
  addBook(db, "a");
  await saveStoreTags(db, new Map([["a", "Popular"]]), "2026-12-14");
  await saveStoreTags(db, new Map(), "2026-12-15");
  assert.deepEqual(bookTags(db), []);
  assert.equal(markedDay(db), "2026-12-15");
});
