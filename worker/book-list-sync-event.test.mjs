// Slice 789 part D: the book_list_sync count. Run: node --test worker/book-list-sync-event.test.mjs
import test from "node:test";
import assert from "node:assert/strict";

import { parseEvent } from "./events.ts";

const BOOK = "0123456789abcdef0123456789abcdef";
const base = {
  name: "book_list_sync",
  book: "none",
  source: "none",
  language: "und",
  hasRecording: false,
  version: "1.42.0",
  platform: "android",
  day: "2027-01-02",
  sampleRate: 1,
};

test("book_list_sync is about no book: <first|changes>:<ok|failed|count_differs>, the books in count, the whole seconds in seconds", () => {
  for (const how of ["first", "changes"]) {
    for (const result of ["ok", "failed", "count_differs"]) {
      const parsed = parseEvent({ ...base, detail: `${how}:${result}`, count: 23, seconds: 2 });
      assert.notEqual(parsed, null, `${how}:${result}`);
      assert.equal(parsed.count, 23);
      assert.equal(parsed.seconds, 2);
    }
  }
});

test("book_list_sync refuses a detail outside the closed lists and any book", () => {
  for (const detail of ["", "first", "all:ok", "first:done", "first:ok:x", "ok:first", "First:ok"]) {
    assert.equal(parseEvent({ ...base, detail, count: 1, seconds: 1 }), null, detail);
  }
  assert.equal(parseEvent({ ...base, detail: "first:ok", book: BOOK, source: "shelf" }), null);
});
