// Run: node --test worker/compare-book-lists.test.mjs (Slice 786 B4: the read-only comparison of the bucket's list and the tables' list).
// Real SQLite filled by the real book update from a fake bucket; made-up books only; the live bucket and database are never read here.
import test from "node:test";
import assert from "node:assert/strict";

import { readTableList } from "./book-list.ts";
import { fakeBucket, filledTables } from "./book-list-support.mjs";
import { differencesOf, outputsOf, readOnlyBucket, readOnlyDatabase, reportOf, shownOf, verdictOf } from "./compare-book-lists.mjs";
import { listedFrom, readEntries } from "./stories.ts";

const idOf = (n) => n.toString(16).padStart(32, "0");
const [A, B] = [idOf(1), idOf(2)];
const metaOf = (title, day, extra = {}) => ({
  schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: `2020-01-${day}`, addedAt: `2020-01-${day}T10:00:00.000Z`, credits: `${title} credit`, ageMin: 3, ageMax: 7,
  author: "Ann Writer", titles: { fa: `${title} fa` }, blurbs: { en: `${title} blurb` }, themes: ["bedtime"], audio: { en: { version: 1, bytes: 100, listenSeconds: 90 } }, bytes: 1000, access: "free", ...extra,
});
const BOOKS = { [A]: metaOf("Moon Fox", "10"), [B]: metaOf("Sun Hare", "09", { access: "paid", productId: "uk.sirous.dinoreader.book.sun_hare" }) };
const files = (id) => (id === A ? ["listen-en-v1.m4a"] : []);

async function sides() {
  const bucket = fakeBucket(new Map(Object.entries(BOOKS)), files);
  const db = await filledTables(bucket);
  const tables = await readTableList(db);
  return { bucketEntries: listedFrom(await readEntries(bucket), tables.saved), tableEntries: listedFrom(tables.entries, tables.saved), db };
}

test("the same books, order and fields: exit 0, and only the writers differ (allowed)", async () => {
  const { bucketEntries, tableEntries } = await sides();
  const report = reportOf(bucketEntries, tableEntries);
  assert.equal(report.exitCode, 0, report.lines.join("\n"));
  assert.match(report.lines.at(-1), /^SAME/);
  assert.equal(report.lines.some((line) => /^allowed .* app\.authors/.test(line)), true, "the bucket's meta lists no writers, the tables hold them");
});

test("any other difference stops: the book id and the field are printed, never a value that is text", async () => {
  const { bucketEntries, tableEntries } = await sides();
  const changed = tableEntries.map((entry) => (entry.id === A ? { ...entry, meta: { ...entry.meta, title: "Moon Fox changed", bytes: 999 } } : entry));
  const report = reportOf(bucketEntries, changed);
  assert.equal(report.exitCode, 1);
  const different = report.lines.filter((line) => line.startsWith("DIFFERENT"));
  const where = different.map((line) => line.split(" ").slice(1, 3).join(" "));
  for (const expected of [`${A} app.bytes`, `${A} app.title`, `${A} sonos.en.title`, `${A} alexa.title`]) assert.equal(where.includes(expected), true, expected);
  assert.equal(where.every((place) => place.startsWith(A)), true, "only the changed book");
  assert.equal(different.some((line) => line.includes(`${A} app.title bucket=string(8) tables=string(16)`)), true);
  assert.equal(report.lines.join("\n").includes("Moon Fox"), false, "no book text is printed");
  assert.equal(different.some((line) => line.includes("app.bytes bucket=1000 tables=999")), true, "a number is shown as it is");
});

test("a book on one side only, and a different order, are differences", async () => {
  const { bucketEntries, tableEntries } = await sides();
  const missing = verdictOf(differencesOf(outputsOf(bucketEntries), outputsOf(tableEntries.filter((entry) => entry.id !== B))));
  assert.deepEqual(missing.blocking.map((item) => `${item.book} ${item.field} ${item.left}/${item.right}`), [`${B} (book) listed/missing`]);
  const reversed = verdictOf(differencesOf(outputsOf(bucketEntries), outputsOf([...tableEntries].reverse())));
  assert.deepEqual(reversed.blocking.map((item) => item.field), ["(order)"]);
});

test("a value is shown without text: a string by its length, a flag or number as it is", () => {
  assert.deepEqual([shownOf("abc"), shownOf(7), shownOf(null), shownOf(true), shownOf(undefined), shownOf([1, 2]), shownOf({})], ["string(3)", "7", "null", "true", "(absent)", "list(2)", "object"]);
});

test("the bucket adapter only lists and gets, by GET, and never prints the token", async () => {
  const calls = [];
  const fetchFn = async (url, init) => {
    calls.push({ url: String(url), method: init.method });
    if (String(url).includes("/objects?")) return Response.json({ result: [{ key: "dinoreader/stories/x/meta.json" }], result_info: { is_truncated: true, cursor: "c1" } });
    return String(url).endsWith("missing") ? new Response("", { status: 404 }) : new Response(JSON.stringify({ a: 1 }));
  };
  const bucket = readOnlyBucket({ CLOUDFLARE_API_TOKEN: "secret-token", CLOUDFLARE_ACCOUNT_ID: "acct" }, fetchFn);
  assert.deepEqual(await bucket.list({ prefix: "dinoreader/stories/" }), { objects: [{ key: "dinoreader/stories/x/meta.json" }], truncated: true, cursor: "c1" });
  assert.deepEqual(await (await bucket.get("dinoreader/stories/x/meta.json")).json(), { a: 1 });
  assert.equal(await bucket.get("missing"), null);
  assert.deepEqual([...new Set(calls.map((call) => call.method))], ["GET"]);
  assert.equal(Object.keys(bucket).sort().join(), "get,list", "no put and no delete exist");
  assert.throws(() => readOnlyBucket({}, fetchFn), (error) => !/secret/.test(error.message));
});

test("the database adapter runs plain SELECTs only", async () => {
  const ran = [];
  const session = readOnlyDatabase((sql) => (ran.push(sql), [])).withSession();
  for (const sql of ["UPDATE books SET is_listed = 0", "DELETE FROM books", "INSERT INTO meta VALUES (1, 2)", "SELECT 1; DROP TABLE books", "SELECT * FROM books WHERE book_id = ?"]) {
    assert.throws(() => session.prepare(sql), /plain SELECT/, sql);
  }
  assert.throws(() => session.prepare("SELECT 1").bind("x"), /binds no value/);
  await session.batch([session.prepare("SELECT 1")]);
  assert.deepEqual(ran, ["SELECT 1"]);
});

test("the list's own queries pass the adapter and give the tables' list", async () => {
  const { db, tableEntries } = await sides();
  const asWrangler = readOnlyDatabase((sql) => db.sqlite.prepare(sql).all());
  const list = await readTableList(asWrangler);
  assert.deepEqual(listedFrom(list.entries, list.saved).map((entry) => entry.id), tableEntries.map((entry) => entry.id));
});
