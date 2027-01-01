// Run: node --test worker/apple-prices.test.mjs (Slice 775 B3: the iPhone's offers for one store country). D1 is a real SQLite (node:sqlite) running the schema files.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { countryOf, handleApplePrices, offersOf, whenMs } from "./apple-prices.ts";

const schema = (name) => readFileSync(new URL(`./schema/${name}`, import.meta.url), "utf8");
const BOOK = "uk.sirous.dinoreader.book.moon_fox";
const URL_BASE = "https://x.test/api/stories/apple-prices";
const NOW = Date.parse("2026-12-31T12:00:00Z");

function fakeD1() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec("PRAGMA foreign_keys = ON");
  sqlite.exec(schema("stats.sql"));
  sqlite.exec(schema("books.sql"));
  sqlite.exec(`INSERT INTO products (product_id, kind) VALUES ('${BOOK}', 'book')`);
  sqlite.exec("INSERT INTO store_countries (store_code, country_code, currency_code) VALUES ('apple', 'GB', 'GBP'), ('apple', 'US', 'USD'), ('google', 'GB', 'GBP')");
  const state = { fail: false, sql: [] };
  const statement = (sql, args = []) => ({ bind: (...values) => statement(sql, values), all: async () => ({ results: sqlite.prepare(sql).all(...args) }) });
  return {
    sqlite, state,
    prepare: (sql) => { state.sql.push(sql); return statement(sql); },
    async batch(statements) {
      if (state.fail) throw new Error("D1 down");
      return Promise.all(statements.map((item) => item.all()));
    },
  };
}
const price = (db, country, type, from, to, micros, store = "apple") =>
  db.sqlite.prepare("INSERT INTO product_prices VALUES (?, ?, ?, ?, ?, ?, ?)").run(BOOK, store, country, type, from, to, micros);
const ask = (db, query, method = "GET") => handleApplePrices(new Request(URL_BASE + query, { method }), { STATS: db }, NOW);
const offers = async (db, query) => (await (await ask(db, query)).json()).offers;

test("a running offer comes with its currency, dates and the normal price in force", async () => {
  const db = fakeD1();
  price(db, "GB", "normal", "2026-01-01", null, 990000);
  price(db, "GB", "offer", "2026-12-30", "2027-01-05", 490000);
  const [offer] = await offers(db, "?country=GBR");
  assert.deepEqual(offer, { productId: BOOK, currency: "GBP", offerMicros: 490000, validFrom: "2026-12-30T00:00:00.000Z", validTo: "2027-01-05T00:00:00.000Z", normalMicros: 990000 });
});

test("a bare date and a full UTC time compare the same way, from inclusive and to exclusive", () => {
  assert.equal(whenMs("2026-12-31"), Date.parse("2026-12-31T00:00:00Z"));
  const rows = [
    { product_id: BOOK, price_type: "normal", valid_from: "2026-01-01", valid_to: null, amount_micros: 990000 },
    { product_id: BOOK, price_type: "offer", valid_from: "2026-12-31T12:00:00Z", valid_to: "2027-01-01", amount_micros: 490000 },
  ];
  assert.equal(offersOf(rows, "GBP", NOW).length, 1, "starts exactly now: running");
  assert.equal(offersOf(rows, "GBP", Date.parse("2027-01-01T00:00:00Z")).length, 0, "ended exactly at valid_to");
});

test("an offer that ended is left out, one that has not begun is listed with its start so the app can wait", async () => {
  const db = fakeD1();
  price(db, "GB", "normal", "2026-01-01", null, 990000);
  price(db, "GB", "offer", "2026-11-01", "2026-12-01", 490000);
  assert.deepEqual(await offers(db, "?country=GBR"), []);
  price(db, "GB", "offer", "2027-02-01", null, 390000);
  const [future] = await offers(db, "?country=GBR");
  assert.equal(future.validFrom, "2027-02-01T00:00:00.000Z");
});

test("an offer with no normal row, or a normal price that is not higher, is not an offer", async () => {
  const db = fakeD1();
  price(db, "GB", "offer", "2026-12-01", null, 490000);
  assert.deepEqual(await offers(db, "?country=GBR"), []);
  price(db, "GB", "normal", "2026-01-01", null, 490000);
  assert.deepEqual(await offers(db, "?country=GBR"), []);
});

test("another country's rows, another store's rows and other countries never appear", async () => {
  const db = fakeD1();
  price(db, "US", "normal", "2026-01-01", null, 990000);
  price(db, "US", "offer", "2026-12-01", null, 490000);
  price(db, "GB", "normal", "2026-01-01", null, 990000, "google");
  price(db, "GB", "offer", "2026-12-01", null, 490000, "google");
  assert.deepEqual(await offers(db, "?country=GBR"), []);
  assert.equal((await offers(db, "?country=USA")).length, 1);
  assert.ok(db.state.sql.every((sql) => sql.includes("country_code = ?")), "every query is limited to one country");
});

test("an unknown, missing or badly formed country is an empty list, not an error", async () => {
  const db = fakeD1();
  for (const query of ["", "?country=", "?country=ZZZ", "?country=GB", "?country=GBRX", "?country=12%27"]) {
    const answer = await ask(db, query);
    assert.equal(answer.status, 200, query);
    assert.deepEqual((await answer.json()).offers, [], query);
  }
  assert.equal(countryOf("gbr"), "GB");
  assert.equal(countryOf(null), null);
});

test("a good answer is cached for minutes, a failed database read is a 500 that is never cached", async () => {
  const db = fakeD1();
  assert.match((await ask(db, "?country=GBR")).headers.get("Cache-Control"), /max-age=\d+/);
  db.state.fail = true;
  const failed = await ask(db, "?country=GBR");
  assert.equal(failed.status, 500);
  assert.equal(failed.headers.get("Cache-Control"), "no-store");
});

test("only GET, and no database is 503", async () => {
  const db = fakeD1();
  assert.equal((await ask(db, "?country=GBR", "POST")).status, 405);
  assert.equal((await handleApplePrices(new Request(URL_BASE + "?country=GBR"), {}, NOW)).status, 503);
});

test("a stored date that is no calendar date gives no offer instead of a thrown error, and both Kosovo codes map", () => {
  const rows = [
    { product_id: BOOK, price_type: "normal", valid_from: "2026-01-01", valid_to: null, amount_micros: 990000 },
    { product_id: BOOK, price_type: "offer", valid_from: "2026-12-30", valid_to: "2026-13-45", amount_micros: 490000 },
  ];
  assert.deepEqual(offersOf(rows, "GBP", NOW), []);
  assert.equal(countryOf("XKS"), "XK");
  assert.equal(countryOf("XKX"), "XK");
});
