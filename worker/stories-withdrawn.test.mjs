// Slice 806 B2: a meta.json marked `withdrawn` is a book taken out of the store: a 404 on every route, not offered in the list, and not "unreadable" for the book update.
// Run: node --test worker/stories-withdrawn.test.mjs
import test from "node:test";
import assert from "node:assert/strict";

import { serveObject } from "./downloads.ts";
import { handleStories, isWithdrawnMeta, parseMeta, readEntries } from "./stories.ts";

const ID = "7d0e5a4e000040008000000000000002";
const OTHER = "7d0e5a4e000040008000000000000003";
const base = { schemaVersion: 1, title: "Pigs", language: "en", version: 2 };

function bucketOf(metas) {
  const objects = new Map();
  for (const [id, meta] of Object.entries(metas)) {
    objects.set(`dinoreader/stories/${id}/meta.json`, Buffer.from(JSON.stringify(meta)));
    objects.set(`dinoreader/stories/${id}/story-v2.dino`, Buffer.from("package-bytes"));
    objects.set(`dinoreader/stories/${id}/cover.jpg`, Buffer.from("cover"));
  }
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"r2"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"r2"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}

const ask = (path, bucket) => handleStories(new Request(`https://x.test${path}`), { DOWNLOADS: bucket }, "", serveObject);

test("the withdrawn mark is any value but absent, null or false", () => {
  assert.equal(isWithdrawnMeta({ ...base }), false);
  assert.equal(isWithdrawnMeta({ ...base, withdrawn: false }), false);
  assert.equal(isWithdrawnMeta({ ...base, withdrawn: null }), false);
  for (const value of [true, "true", "false", 1, 0, {}, "2027-01-02T00:00:00Z"]) assert.equal(isWithdrawnMeta({ ...base, withdrawn: value }), true, JSON.stringify(value));
  assert.equal(isWithdrawnMeta(null), false);
  assert.equal(isWithdrawnMeta("x"), false);
});

test("parseMeta offers nothing for a withdrawn book, free or paid", () => {
  assert.notEqual(parseMeta({ ...base }), null);
  assert.equal(parseMeta({ ...base, withdrawn: true }), null);
  assert.equal(parseMeta({ ...base, access: "paid", withdrawn: true }), null);
});

test("the download and the cover of a withdrawn book are a 404, the files still held", async () => {
  const bucket = bucketOf({ [ID]: { ...base, withdrawn: true }, [OTHER]: { ...base } });
  assert.equal((await ask(`/api/stories/${ID}/download?v=2`, bucket)).status, 404);
  assert.equal((await ask(`/api/stories/${ID}/cover`, bucket)).status, 404);
  assert.equal((await ask(`/api/stories/${OTHER}/cover`, bucket)).status, 200, "another book is not touched");
});

test("the list leaves a withdrawn book out", async () => {
  const bucket = bucketOf({ [ID]: { ...base, withdrawn: true }, [OTHER]: { ...base } });
  const entries = await readEntries(bucket);
  assert.deepEqual(entries.map((entry) => entry.id), [OTHER]);
});

test("a withdrawn book is not reported as unreadable (the book update would keep it listed); a broken meta.json still is", async () => {
  const bucket = bucketOf({ [ID]: { ...base, withdrawn: true }, [OTHER]: { title: "broken" } });
  const unreadable = [];
  const entries = await readEntries(bucket, false, unreadable);
  assert.deepEqual(entries, []);
  assert.deepEqual(unreadable, [OTHER]);
});

test("a book that comes back (its meta.json rewritten without the mark) is listed again", async () => {
  const metas = { [ID]: { ...base, withdrawn: true } };
  const bucket = bucketOf(metas);
  assert.equal((await readEntries(bucket)).length, 0);
  assert.equal((await readEntries(bucketOf({ [ID]: { ...base } }))).length, 1);
});
