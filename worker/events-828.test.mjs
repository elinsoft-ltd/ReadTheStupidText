// Slice 828: changes_message, the one-time message for people who already have the app. (Its own file: worker/events.test.mjs is held by other open pull requests.)
import test from "node:test";
import assert from "node:assert/strict";
import { handleEvents, parseEvent } from "./events.ts";

const event = {
  name: "changes_message",
  book: "none",
  language: "und",
  source: "none",
  hasRecording: false,
  version: "1.42.0",
  platform: "android",
  day: "2027-01-02",
  sampleRate: 1,
};
const BOOK = "0123456789abcdef0123456789abcdef";
const on = async () => true;
const post = (body) => new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: JSON.stringify(body) });
const recorder = () => {
  const points = [];
  return { points, DINO_USAGE: { writeDataPoint: (point) => points.push(point) } };
};

test("Slice 828: every end and version is written, with 1 to 3 covers and the price shown or left out", async () => {
  const details = ["shown", "ok", "backup", "left"].flatMap((end) => ["free_books", "other_books", "plus"].map((version) => `${end}:${version}:3:no_price`));
  details.push("shown:free_books:1:price", "ok:other_books:2:price");
  const env = recorder();
  assert.equal((await handleEvents(post({ events: details.map((detail) => ({ ...event, detail })) }), env, on)).status, 204);
  assert.equal(env.points.length, details.length);
  assert.deepEqual(env.points.map((point) => point.blobs.find((blob) => details.includes(blob))), details);
});

test("Slice 828: any other word, a price amount, a missing part or a book is refused", () => {
  for (const bad of ["", "shown", "shown:free_books:3", "shown:free_books:0:price", "shown:free_books:4:price", "shown:free_books:3:£1.99", "shown:new:3:price", "closed:plus:3:no_price", "shown:plus:3:no_price:x"]) {
    assert.equal(parseEvent({ ...event, detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...event, detail: "shown:plus:3:no_price", book: BOOK, source: "shelf" }), null, "the message names no book");
});
