// Run: node --test worker/store-tags.test.mjs (Slice 643: the store tags worked out from the added date).
import test from "node:test";
import assert from "node:assert/strict";

import { NEWEST_COUNT, NEW_FOR_DAYS, storeTagsOf } from "./store-tags.ts";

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
