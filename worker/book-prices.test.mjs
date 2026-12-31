// Run: node --test worker/book-prices.test.mjs (Slice 786 E2: the price route). D1 is a real SQLite (node:sqlite) with foreign keys on, running the schema files.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { handleBookPrices, parsePricePost } from "./book-prices.ts";

const schema = (name) => readFileSync(new URL(`./schema/${name}`, import.meta.url), "utf8");
const KEY = "right-key";
const BOOK = "uk.sirous.dinoreader.book.moon_fox";
const BUNDLE = "uk.sirous.dinoreader.bundle.all";
const URL_BASE = "https://x.test/api/stories/prices";

function fakeD1() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec("PRAGMA foreign_keys = ON");
  sqlite.exec(schema("stats.sql"));
  sqlite.exec(schema("books.sql"));
  sqlite.exec(`INSERT INTO products (product_id, kind) VALUES ('${BOOK}', 'book'), ('${BUNDLE}', 'bundle')`);
  const state = { failBatch: false };
  const statement = (sql, args = []) => ({
    bind: (...values) => statement(sql, values),
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    first: async () => sqlite.prepare(sql).all(...args)[0] ?? null,
  });
  return {
    sqlite, state,
    prepare: (sql) => statement(sql),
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

const env = () => ({ STATS: fakeD1(), BOOK_SYNC_TOKEN: KEY });
const post = (e, body, headers = { "X-Book-Sync-Key": KEY }) => handleBookPrices(new Request(URL_BASE, { method: "POST", headers, body: typeof body === "string" ? body : JSON.stringify(body) }), e);
const get = (e, query = "?store=apple", headers = { "X-Book-Sync-Key": KEY }) => handleBookPrices(new Request(URL_BASE + query, { headers }), e);
const rows = (e, sql) => e.STATS.sqlite.prepare(sql).all();
const normal = (from, micros, to = null, country = "GB") => ({ country_code: country, price_type: "normal", valid_from: from, valid_to: to, amount_micros: micros });
const goodPost = (extra = {}) => ({ store: "apple", product_id: BOOK, countries: [{ country_code: "GB", currency_code: "GBP" }], prices: [normal("2026-12-31", 990000)], ...extra });

test("without the right key, or without a key on the Worker, every method is refused and nothing is written", async () => {
  const e = env();
  assert.equal((await post(e, goodPost(), {})).status, 401);
  assert.equal((await post(e, goodPost(), { "X-Book-Sync-Key": "wrong" })).status, 401);
  assert.equal((await post({ ...e, BOOK_SYNC_TOKEN: undefined }, goodPost())).status, 401);
  assert.equal((await get(e, "?store=apple", {})).status, 401);
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM product_prices")[0].n, 0);
});

test("another method is 405 and a missing database is 503", async () => {
  const e = env();
  assert.equal((await handleBookPrices(new Request(URL_BASE, { method: "DELETE", headers: { "X-Book-Sync-Key": KEY } }), e)).status, 405);
  assert.equal((await get({ BOOK_SYNC_TOKEN: KEY })).status, 503);
});

test("GET answers the book products only and that store's stored rows", async () => {
  const e = env();
  await post(e, goodPost());
  await post(e, goodPost({ store: "google", prices: [normal("2026-12-31", 890000)] }));
  const answer = await (await get(e, "?store=apple")).json();
  assert.deepEqual(answer.products, [BOOK], "the bundle is not a book");
  assert.equal(answer.prices.length, 1);
  assert.deepEqual(answer.countries, [{ country_code: "GB", currency_code: "GBP" }]);
  assert.equal((await get(e, "?store=nokia")).status, 400);
});

test("a post writes the country and the rows; the same post again changes nothing; a closed row is updated in place", async () => {
  const e = env();
  assert.equal((await post(e, goodPost())).status, 200);
  assert.equal((await post(e, goodPost())).status, 200);
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM product_prices")[0].n, 1);
  await post(e, goodPost({ prices: [normal("2026-12-31", 990000, "2027-01-05"), normal("2027-01-05", 1190000)] }));
  const stored = rows(e, "SELECT valid_from, valid_to, amount_micros FROM product_prices ORDER BY valid_from");
  assert.deepEqual(stored.map((r) => [r.valid_from, r.valid_to, r.amount_micros]), [["2026-12-31", "2027-01-05", 990000], ["2027-01-05", null, 1190000]]);
});

test("one wrong field answers 400 and writes nothing, not even the good rows", async () => {
  const e = env();
  const wrong = [
    goodPost({ store: "nokia" }),
    goodPost({ product_id: "" }),
    goodPost({ countries: [{ country_code: "gb", currency_code: "GBP" }] }),
    goodPost({ countries: [{ country_code: "GB", currency_code: "pound" }] }),
    goodPost({ prices: [normal("2026-12-31", 990000), normal("2026-12-31", -1, null, "GB")] }),
    goodPost({ prices: [normal("2026-12-31", 99.5)] }),
    goodPost({ prices: [normal("yesterday", 1)] }),
    goodPost({ prices: [normal("2026-12-31", 1, "2026-12-30")] }),
    goodPost({ prices: [{ ...normal("2026-12-31", 1), price_type: "sale" }] }),
    goodPost({ prices: [normal("2026-12-31", 1, null, "DE")] }),
    goodPost({ countries: [{ country_code: "GB", currency_code: "GBP" }, { country_code: "GB", currency_code: "EUR" }] }),
    goodPost({ product_id: BUNDLE }),
    goodPost({ product_id: "uk.sirous.dinoreader.book.unknown" }),
    "not json",
    [],
  ];
  for (const body of wrong) assert.equal((await post(e, body)).status, 400, JSON.stringify(body).slice(0, 80));
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM product_prices")[0].n, 0);
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM store_countries")[0].n, 0);
});

test("two currencies never mix: a country stored in one currency refuses another with 409", async () => {
  const e = env();
  await post(e, goodPost());
  const answer = await post(e, goodPost({ countries: [{ country_code: "GB", currency_code: "EUR" }] }));
  assert.equal(answer.status, 409);
  assert.equal(rows(e, "SELECT currency_code FROM store_countries")[0].currency_code, "GBP");
});

test("the same country in two stores keeps its own currency per store", async () => {
  const e = env();
  await post(e, goodPost());
  assert.equal((await post(e, goodPost({ store: "google", countries: [{ country_code: "GB", currency_code: "GBP" }] }))).status, 200);
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM store_countries")[0].n, 2);
});

test("a database failure is 500 and leaves the old rows; no row is ever deleted by a post", async () => {
  const e = env();
  await post(e, goodPost());
  e.STATS.state.failBatch = true;
  const warn = console.warn;
  console.warn = () => {};
  try {
    assert.equal((await post(e, goodPost({ prices: [normal("2027-02-01", 1)] }))).status, 500);
  } finally {
    console.warn = warn;
  }
  e.STATS.state.failBatch = false;
  await post(e, goodPost({ prices: [normal("2027-02-01", 1)] }));
  assert.equal(rows(e, "SELECT COUNT(*) AS n FROM product_prices")[0].n, 2, "the first row is still there");
});

test("a body over the size limit is 413", async () => {
  const e = env();
  assert.equal((await post(e, "x".repeat(1_000_001))).status, 413);
});

test("parsePricePost lists a country once and keeps the rows as given", () => {
  const parsed = parsePricePost(goodPost({ countries: [{ country_code: "GB", currency_code: "GBP" }, { country_code: "GB", currency_code: "GBP" }] }));
  assert.equal(typeof parsed, "object");
  assert.equal(parsed.countries.length, 1);
});
