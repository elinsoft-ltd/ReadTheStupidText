// Run: node --test worker/paperbacks.test.mjs (Slice 775 part E: paperback links in the list; real SQLite, made-up books only).
import test from "node:test";
import assert from "node:assert/strict";

import { isAmazonLink, paperbacksOf } from "./paperbacks.ts";
import { fakeBucket, filledTables } from "./book-list-support.mjs";
import { SHARED_SCHEMA_VERSION } from "./book-list.ts";
import { serveObject } from "./downloads.ts";
import { handleStories } from "./stories.ts";

const [A, B] = [1, 2].map((n) => n.toString(16).padStart(32, "0"));
const meta = (title) => ({ schemaVersion: 1, title, language: "en", version: 1, pageCount: 8, minutes: 4, added: "2020-01-01", addedAt: "2020-01-01T10:00:00.000Z", access: "free", bytes: 1000, audio: { en: { version: 1, bytes: 100 }, fa: { version: 1, bytes: 100 } } });
const bucket = () => fakeBucket(new Map([[A, meta("Moon Fox")], [B, meta("Sun Hare")]]), () => []);
const GOOD = "https://www.amazon.co.uk/dp/B0TEST0001";

async function listWith(rows) {
  const db = await filledTables(bucket());
  const add = db.sqlite.prepare("INSERT INTO paperbacks (book_id, language_code, url, updated_at) VALUES (?, ?, ?, '2026-12-31T10:00:00.000Z')");
  for (const row of rows) add.run(...row);
  const response = await handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket(), STATS: db }, "", serveObject);
  assert.equal(response.status, 200);
  return (await response.json()).stories;
}

test("the shared list's version went up for the new field", () => assert.ok(SHARED_SCHEMA_VERSION >= 7));

test("a book with links carries them per language, a book without has no field", async () => {
  const stories = await listWith([[A, "fa", "https://amazon.de/dp/B0TEST0002"], [A, "en", GOOD]]);
  const moon = stories.find((story) => story.id === A);
  assert.deepEqual(moon.paperbacks, { en: GOOD, fa: "https://amazon.de/dp/B0TEST0002" });
  assert.deepEqual(Object.keys(moon.paperbacks), ["en", "fa"], "older apps' language order");
  assert.equal("paperbacks" in stories.find((story) => story.id === B), false);
});

test("a bad row is dropped alone and never removes the book or breaks the list", async () => {
  const stories = await listWith([[A, "en", GOOD], [A, "fa", "http://amazon.de/dp/B0TEST0002"], [B, "en", "https://evil.example/dp/B0TEST0003"]]);
  assert.equal(stories.length, 2);
  assert.deepEqual(stories.find((story) => story.id === A).paperbacks, { en: GOOD });
  assert.equal("paperbacks" in stories.find((story) => story.id === B), false);
});

test("links are https on an Amazon shop only", () => {
  for (const good of [GOOD, "https://amazon.com/dp/B0TEST0001", "https://www.amazon.de/dp/B0TEST0001"]) assert.equal(isAmazonLink(good), true, good);
  for (const bad of ["http://amazon.com/dp/B", "https://amazon.com.evil.com/dp/B", "https://evilamazon.com/dp/B", "https://user:pw@amazon.com/dp/B", "https://amazon.com:8443/dp/B", "javascript:alert(1)", "", "not a link", null, 5]) assert.equal(isAmazonLink(bad), false, String(bad));
});

test("rows with an unknown language shape are dropped, the rest kept", () => {
  assert.deepEqual(paperbacksOf([{ b: A, l: "EN", u: GOOD }, { b: A, l: "xx-yy", u: GOOD }, { b: A, l: "de", u: GOOD }]), { de: GOOD });
  assert.equal(paperbacksOf([]), null);
});
