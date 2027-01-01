// Slice 776 part C: store_row_opened and the new filter_applied values. (The part's tests are in their own file: worker/events.test.mjs is held by another open pull request.)
import test from "node:test";
import assert from "node:assert/strict";
import { handleEvents, parseEvent } from "./events.ts";

const noBook = {
  name: "filter_applied",
  book: "none",
  language: "und",
  source: "none",
  hasRecording: false,
  version: "1.42.0",
  platform: "android",
  day: "2026-10-25",
  sampleRate: 1,
};
const BOOK = "0123456789abcdef0123456789abcdef";
const on = async () => true;
const post = (body) => new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: JSON.stringify(body) });
const recorder = () => {
  const points = [];
  return { points, DINO_USAGE: { writeDataPoint: (point) => points.push(point) } };
};

test("Slice 776 C3: store_row_opened takes free, on_offer or paperbacks, about no book, and is written", async () => {
  const good = ["free", "on_offer", "paperbacks"].map((detail) => ({ ...noBook, name: "store_row_opened", detail }));
  const env = recorder();
  assert.equal((await handleEvents(post({ events: good }), env, on)).status, 204);
  assert.equal(env.points.length, good.length);
  for (const bad of ["", "Free", "freebies", "paperback", "on-offer", "popular", "Aesop"]) {
    assert.equal(parseEvent({ ...noBook, name: "store_row_opened", detail: bad }), null, `store_row_opened ${bad}`);
  }
  assert.equal(parseEvent({ ...noBook, name: "store_row_opened", detail: "free", book: BOOK, source: "shelf" }), null, "a row names no book");
});

test("Slice 776 C3: filter_applied takes on_offer, paperback, author and the ages 1-5 and 6-9, and still the old age ranges", () => {
  for (const detail of ["on_offer", "paperback", "author", "age_1_5", "age_6_9", "age_3_5", "age_6_8", "age_8_10", "age_2_5", "free", "not_on_shelf"]) {
    assert.equal(parseEvent({ ...noBook, detail })?.detail, detail, detail);
  }
}); 

test("Slice 776 C3: filter_applied never takes an author's name or typed text", () => {
  for (const bad of ["Ashkan Sirous", "ashkan_sirous", "author:aesop", "Aesop", "author_aesop", "paperback:en", "on offer", "age_1_19", "1-5", "6-9"]) {
    assert.equal(parseEvent({ ...noBook, detail: bad }), null, bad);
  }
});

test("Slice 776 C: store_row_shown, author_pick_shown and author_pick_left take their own values, about no book, and are written", async () => {
  const good = [
    ...["free", "on_offer", "paperbacks"].map((detail) => ({ name: "store_row_shown", detail })),
    ...["sheet", "panel"].map((detail) => ({ name: "author_pick_shown", detail })),
    ...["button", "back", "closed"].map((detail) => ({ name: "author_pick_left", detail })),
    { name: "shop_language_pick", detail: "author_pick:saved", language: "nb" },
  ].map((event) => ({ ...noBook, ...event }));
  const env = recorder();
  assert.equal((await handleEvents(post({ events: good }), env, on)).status, 204);
  assert.equal(env.points.length, good.length);
  for (const name of ["store_row_shown", "author_pick_shown", "author_pick_left"]) {
    for (const bad of ["", "Aesop", "home", "sheet:aesop"]) {
      assert.equal(parseEvent({ ...noBook, name, detail: bad }), null, `${name} ${bad}`);
    }
  }
  assert.equal(parseEvent({ ...noBook, name: "author_pick_shown", detail: "sheet", book: BOOK, source: "shelf" }), null, "the list names no book");
});
