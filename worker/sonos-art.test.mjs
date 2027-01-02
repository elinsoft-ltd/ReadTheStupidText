// Run: node --test worker/sonos-art.test.mjs (Slice 437: folder art URLs, the 128-character limit; Slice 839 C: the stored square cover).
import test from "node:test";
import assert from "node:assert/strict";

import { MAX_ART_URI, TILE_LANGUAGES, fitArt, folderArtUrl, languageTileUrl, keptSquareCover, squareCoverPath, squareCoverResponse } from "./sonos-art.ts";
import { storySquareCoverKey, storyCoverKey } from "./download-keys.mjs";
import { Shelf } from "./sonos-labels.ts";
import { trackOf } from "./sonos.ts";

const DINO = "https://dinoreader.sirous.uk";
const WORKERS_DEV = "https://readthestupidtext.example-account.workers.dev";
const ID = "7d0e5a4e000040008000000000000001";

test("every shelf has a folder picture and every app language a tile, each within 128 characters", () => {
  for (const origin of [DINO, WORKERS_DEV]) {
    for (const shelf of Object.values(Shelf)) {
      const url = folderArtUrl(origin, shelf);
      assert.ok(url !== null && url.length <= MAX_ART_URI && url.startsWith(`${origin}/dino/sonos-art/`) && url.endsWith(".png"), url);
    }
    for (const code of TILE_LANGUAGES) assert.ok(languageTileUrl(origin, code).length <= MAX_ART_URI);
  }
  assert.equal(languageTileUrl(DINO, "xx"), null);
});

test("an art link over 128 characters is dropped, never cut", () => {
  assert.equal(fitArt("x".repeat(128)).length, 128);
  assert.equal(fitArt("x".repeat(129)), null);
  assert.equal(folderArtUrl(`https://${"a".repeat(120)}.test`, Shelf.Free), null);
  assert.equal(fitArt(null), null);
});

test("a book's square cover link keeps the version and asks for the square copy, and is dropped when too long", () => {
  assert.equal(squareCoverPath("/api/stories/x/cover?v=2"), "/api/stories/x/cover?v=2&sq=1");
  assert.equal(squareCoverPath("/api/stories/x/cover"), "/api/stories/x/cover?sq=1");
  const item = { id: ID, title: "T", author: null, coverUrl: `/api/stories/${ID}/cover?v=2`, audio: { en: { version: 3, listenSeconds: 60, listenUrl: "/x.m4a" } } };
  const dino = trackOf(item, "en", DINO);
  assert.equal(dino.squareCoverUrl, `${DINO}/api/stories/${ID}/cover?v=2&sq=1`);
  assert.equal(dino.coverUrl, `${DINO}/api/stories/${ID}/cover?v=2`, "Alexa still gets the cover as it is");
  assert.ok(dino.squareCoverUrl.length <= MAX_ART_URI);
  const long = trackOf(item, "en", `https://${"a".repeat(60)}.workers.dev`);
  assert.equal(long.squareCoverUrl, null);
});

test("a square link over the limit leaves the plain cover link that still fits", () => {
  const path = `/api/stories/${ID}/cover?v=2`;
  const origin = `https://${"a".repeat(MAX_ART_URI - path.length - "https://".length - 2)}`;
  const track = trackOf({ id: ID, title: "T", author: null, coverUrl: path, audio: { en: { version: 3, listenSeconds: 60, listenUrl: "/x.m4a" } } }, "en", origin);
  assert.equal(track.squareCoverUrl, null);
  assert.equal(track.coverUrl, `${origin}${path}`, "sonos.ts then offers this link instead (trackFields)");
});

function coverRequest(query = "?v=2&sq=1", method = "GET", prefix = "") {
  return new Request(`${DINO}${prefix}/api/stories/${ID}/cover${query}`, { method });
}

function original(status = 200, cacheControl = "public, max-age=3600") {
  return new Response(new Uint8Array([1, 2, 3, 4]), { status, headers: { "Content-Type": "image/jpeg", "Content-Length": "4", ETag: '"e"', "Cache-Control": cacheControl } });
}

/** A bucket that holds the given keys; `reads` records every key asked for. */
function fakeBucket(held, reads = [], { fail = false } = {}) {
  return {
    async get(key) {
      reads.push(key);
      if (fail) throw new Error("r2 down");
      const bytes = held[key];
      return bytes === undefined ? null : { body: new Response(new Uint8Array(bytes)).body, size: bytes.length, httpEtag: '"sq"' };
    },
  };
}

const SQUARE = [9, 9, 9];
const held = { [storySquareCoverKey(ID)]: SQUARE };

test("the square key sits beside the cover, in the story's own folder", () => {
  assert.equal(storySquareCoverKey(ID), `dinoreader/stories/${ID}/cover-square.jpg`);
  assert.equal(storyCoverKey(ID), `dinoreader/stories/${ID}/cover.jpg`);
});

test("?sq=1 on a cover that answered 200 becomes the stored square, with its own type, length and ETag and the cover's short cache rule", async () => {
  const reads = [];
  for (const prefix of ["", "/dino"]) {
    const out = await squareCoverResponse(coverRequest("?v=2&sq=1", "GET", prefix), { DOWNLOADS: fakeBucket(held, reads) }, original());
    assert.equal(out.status, 200);
    assert.deepEqual([...new Uint8Array(await out.arrayBuffer())], SQUARE);
    assert.equal(out.headers.get("Content-Type"), "image/jpeg");
    assert.equal(out.headers.get("Content-Length"), "3");
    assert.equal(out.headers.get("ETag"), '"sq"');
    assert.equal(out.headers.get("Cache-Control"), "public, max-age=3600");
  }
  assert.deepEqual(reads, [storySquareCoverKey(ID), storySquareCoverKey(ID)]);
});

test("an immutable cache rule on the cover is never passed on to the square", async () => {
  const out = await squareCoverResponse(coverRequest(), { DOWNLOADS: fakeBucket(held) }, original(200, "public, max-age=31536000, immutable"));
  assert.equal(out.headers.get("Cache-Control"), "public, max-age=3600");
});

test("no stored square, no binding or a read error gives the uncut cover as it is", async () => {
  const plain = original();
  assert.equal(await squareCoverResponse(coverRequest(), { DOWNLOADS: fakeBucket({}) }, plain), plain);
  assert.equal(await squareCoverResponse(coverRequest(), {}, plain), plain);
  assert.equal(await squareCoverResponse(coverRequest(), { DOWNLOADS: fakeBucket(held, [], { fail: true }) }, plain), plain);
  assert.deepEqual([...new Uint8Array(await plain.arrayBuffer())], [1, 2, 3, 4]);
});

test("a cover the route refused, delisted or answered in part never serves a square, and the bucket is not even read", async () => {
  const reads = [];
  const env = { DOWNLOADS: fakeBucket(held, reads) };
  for (const status of [301, 402, 403, 404, 416, 503]) {
    const answer = new Response(null, { status });
    assert.equal(await squareCoverResponse(coverRequest(), env, answer), answer, String(status));
  }
  assert.equal(reads.length, 0);
});

test("a 304 or 206 of the cover route also gets the square (review 1 #1): a held uncut cover is replaced, the square's own ETag is honoured", async () => {
  const env = { DOWNLOADS: fakeBucket(held) };
  const stale = new Request(coverRequest().url, { headers: { "If-None-Match": '"e"' } });
  const replaced = await squareCoverResponse(stale, env, new Response(null, { status: 304, headers: { ETag: '"e"' } }));
  assert.equal(replaced.status, 200, "the cover's ETag is not the square's");
  assert.deepEqual([...new Uint8Array(await replaced.arrayBuffer())], SQUARE);
  const held304 = new Request(coverRequest().url, { headers: { "If-None-Match": '"sq"' } });
  const same = await squareCoverResponse(held304, env, new Response(null, { status: 304 }));
  assert.equal(same.status, 304);
  assert.equal(same.headers.get("ETag"), '"sq"');
  const ranged = await squareCoverResponse(new Request(coverRequest().url, { headers: { Range: "bytes=0-1" } }), env, new Response("xx", { status: 206, headers: { "Content-Range": "bytes 0-1/4" } }));
  assert.equal(ranged.status, 200);
  assert.equal(ranged.headers.get("Content-Range"), null);
  assert.equal(ranged.headers.get("Content-Length"), "3");
});

test("without sq, on a HEAD, on another path or with an id of the wrong shape the answer is untouched", async () => {
  const reads = [];
  const env = { DOWNLOADS: fakeBucket(held, reads) };
  const plain = original();
  assert.equal(await squareCoverResponse(coverRequest("?v=2"), env, plain), plain);
  assert.equal(await squareCoverResponse(coverRequest("?sq=1", "HEAD"), env, plain), plain);
  assert.equal(await squareCoverResponse(coverRequest("?sq=2"), env, plain), plain);
  assert.equal(await squareCoverResponse(new Request(`${DINO}/api/stories/${ID}/download?sq=1`), env, plain), plain);
  assert.equal(await squareCoverResponse(new Request(`${DINO}/api/stories/..%2Fmeta/cover?sq=1`), env, plain), plain);
  assert.equal(await squareCoverResponse(new Request(`${DINO}/api/stories/${ID.toUpperCase()}/cover?sq=1`), env, plain), plain);
  assert.equal(reads.length, 0);
});

test("there is no kept crop any more: keptSquareCover never answers", async () => {
  assert.equal(await keptSquareCover(coverRequest(), {}), undefined);
});

test("the story list does not mistake a stored cover-square.jpg for a package or a second cover", async () => {
  const { groupFolders, completeIds } = await import("./stories.ts");
  const keys = [`dinoreader/stories/${ID}/meta.json`, storyCoverKey(ID), storySquareCoverKey(ID), `dinoreader/stories/${ID}/story-v2.dino`];
  const folders = groupFolders(keys);
  const folder = folders.get(ID);
  assert.deepEqual(folder.versions, [2]);
  assert.equal(folder.hasCover, true);
  assert.deepEqual(completeIds(folders), [ID]);
  const only = groupFolders([storySquareCoverKey(ID)]).get(ID);
  assert.equal(only.hasCover, false, "a square alone is not a cover");
  assert.deepEqual(completeIds(groupFolders([storySquareCoverKey(ID)])), []);
});

test("the tile languages, the Worker's label sets and the tiles on disk are one list (review 1 #6)", async () => {
  const { LABEL_LANGUAGES } = await import("./sonos-labels.ts");
  const { readdirSync } = await import("node:fs");
  assert.deepEqual([...TILE_LANGUAGES].sort(), [...LABEL_LANGUAGES]);
  const tiles = readdirSync(new URL("../site/dino/sonos-art/", import.meta.url)).filter((name) => name.startsWith("lang-")).map((name) => name.slice(5, -4));
  assert.deepEqual(tiles.sort(), [...TILE_LANGUAGES].sort());
});
