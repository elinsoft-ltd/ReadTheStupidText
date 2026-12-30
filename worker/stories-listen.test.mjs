// Run: node --test worker/stories-listen.test.mjs (Slice 281: the listening track of a store book, served with the real serveObject so Range is tested end to end).
import test from "node:test";
import assert from "node:assert/strict";

import { parseRange, serveObject } from "./downloads.ts";
import { groupFolders, handleStories, listenTrackOf, offeredAudio, parseAudio, parseMeta } from "./stories.ts";

const ID = "7d0e5a4e000040008000000000000001";
const FOLDER = `dinoreader/stories/${ID}/`;
const TRACK = Buffer.from("0123456789");
const baseMeta = { schemaVersion: 1, title: "Goldilocks", language: "en", version: 2 };
const withListen = { ...baseMeta, audio: { en: { version: 3, bytes: 2500000, listenSeconds: 600 }, fa: { version: 1, bytes: 10 } } };
const FILES = new Map([
  [`${FOLDER}story-v2.dino`, Buffer.from("pkg")],
  [`${FOLDER}audio-en-v3.zip`, Buffer.from("zip")],
  [`${FOLDER}audio-fa-v1.zip`, Buffer.from("zip")],
  [`${FOLDER}listen-en-v3.m4a`, TRACK],
]);

// An R2 stand-in like R2's: a range outside the object makes get() throw, which serveObject turns into a 416.
function bucketOf(meta, files = FILES) {
  const objects = new Map(files);
  objects.set(`${FOLDER}meta.json`, Buffer.from(JSON.stringify(meta)));
  return {
    async list({ prefix }) {
      return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false };
    },
    async head(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"etag"' } : null;
    },
    async get(key, options) {
      const body = objects.get(key);
      if (!body) return null;
      const range = options?.range ? parseRange(options.range.get("Range"), body.length) : null;
      if (range === "unsatisfiable") throw new Error("range not satisfiable");
      const slice = range ? body.subarray(range.offset, range.offset + range.length) : body;
      return {
        size: body.length,
        httpEtag: '"etag"',
        range: range ? { offset: range.offset, length: range.length } : undefined,
        body: new Response(slice).body,
        json: async () => JSON.parse(body.toString()),
      };
    },
  };
}

const call = (path, init, meta = withListen, files = FILES) =>
  handleStories(new Request(`https://x.test${path}`, init), { DOWNLOADS: bucketOf(meta, files) }, "", serveObject);
const LISTEN = `/api/stories/${ID}/listen/en?v=3`;

const settle = () => new Promise((resolve) => setImmediate(resolve)); // not one of the mocked timers

// A bucket whose list was built, then went 10 minutes old, and whose rebuild now hangs; returns the call that meets it.
async function hangingRebuild(t, runtime) {
  t.mock.timers.enable({ apis: ["setTimeout", "Date"], now: Date.now() });
  const bucket = bucketOf(withListen);
  const ask = () => handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: bucket }, "", serveObject, undefined, undefined, undefined, runtime);
  assert.equal((await ask()).status, 200);
  t.mock.timers.tick(10 * 60_000);
  const real = bucket.list;
  let release;
  bucket.list = (query) => new Promise((resolve) => { release = () => { bucket.list = real; resolve(real(query)); }; });
  const seen = { response: null };
  const answered = ask().then((response) => { seen.response = response; });
  await settle();
  return { seen, answered, release: () => release() };
}

test("Slice 771 F2: Sonos gets the older list 1 s into a slow rebuild, which goes on behind the answer", async (t) => {
  const later = [];
  const { seen, answered, release } = await hangingRebuild(t, { defer: (work) => later.push(work) });
  t.mock.timers.tick(999);
  await settle();
  assert.equal(seen.response, null, "the rebuild still has its second");
  t.mock.timers.tick(1);
  await answered;
  assert.equal((await seen.response.json()).stories.length, 1);
  release();
  assert.equal((await later.at(-1)).length, 1, "the rebuild ended after the answer");
});

test("Slice 771 F2: the apps still wait for the new list, however slow", async (t) => {
  const { seen, answered, release } = await hangingRebuild(t, { defer: () => {}, oldOnlyOnFailure: true });
  t.mock.timers.tick(5000);
  await settle();
  assert.equal(seen.response, null);
  release();
  await answered;
  assert.equal(seen.response.status, 200);
});

test("a listen track file name carries its language and version", () => {
  assert.deepEqual(listenTrackOf("listen-en-v3.m4a"), { language: "en", version: 3 });
  assert.deepEqual(listenTrackOf("listen-pt-br-v12.m4a"), { language: "pt-br", version: 12 });
  for (const bad of ["listen-en-v0.m4a", "listen-EN-v1.m4a", "listen-en-v1.zip", "audio-en-v1.zip", "listen--v1.m4a", "listen-en-v01.m4a"]) assert.equal(listenTrackOf(bad), null, bad);
});

test("the audio map keeps a track length only when it is a sane whole number", () => {
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 90 } }), { en: { version: 1, bytes: null, listenSeconds: 90 } });
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 0 } }), { en: { version: 1, bytes: null } });
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 90.5 } }), { en: { version: 1, bytes: null } });
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 999999 } }), { en: { version: 1, bytes: null } });
});

test("a listed track whose .m4a was never uploaded is not offered, the pack still is", () => {
  const meta = parseMeta(withListen);
  const folder = groupFolders([`${FOLDER}audio-en-v3.zip`]).get(ID);
  assert.deepEqual(offeredAudio(meta, folder), { en: { version: 3, bytes: 2500000 } });
});

test("the list item links the track only for a language that has one", async () => {
  const response = await call("/api/stories");
  const [story] = (await response.json()).stories;
  assert.equal(story.audio.en.listenUrl, `/api/stories/${ID}/listen/en?v=3`);
  assert.equal(story.audio.en.listenSeconds, 600);
  assert.equal(story.audio.fa.listenUrl, undefined);
  assert.equal(story.audio.fa.listenSeconds, undefined);
});

test("200: the whole track, audio/mp4, inline, immutable, ranges accepted", async () => {
  const response = await call(LISTEN);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Content-Type"), "audio/mp4");
  assert.match(response.headers.get("Content-Disposition"), /^inline; filename="listen-en-v3\.m4a"$/);
  assert.equal(response.headers.get("Cache-Control"), "public, max-age=86400");
  assert.equal(response.headers.get("Accept-Ranges"), "bytes");
  assert.equal(Buffer.from(await response.arrayBuffer()).toString(), "0123456789");
});

test("206: a byte range answers the slice with Content-Range, and an open range runs to the end", async () => {
  const ranged = await call(LISTEN, { headers: { Range: "bytes=2-4" } });
  assert.equal(ranged.status, 206);
  assert.equal(ranged.headers.get("Content-Range"), "bytes 2-4/10");
  assert.equal(ranged.headers.get("Content-Length"), "3");
  assert.equal(Buffer.from(await ranged.arrayBuffer()).toString(), "234");
  const open = await call(LISTEN, { headers: { Range: "bytes=8-" } });
  assert.equal(open.status, 206);
  assert.equal(open.headers.get("Content-Range"), "bytes 8-9/10");
});

test("416: a range past the end of the track", async () => {
  const response = await call(LISTEN, { headers: { Range: "bytes=50-60" } });
  assert.equal(response.status, 416);
  assert.equal(response.headers.get("Content-Range"), "bytes */10");
});

test("HEAD: headers and length, no body", async () => {
  const response = await call(LISTEN, { method: "HEAD" });
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Content-Type"), "audio/mp4");
  assert.equal(response.headers.get("Content-Length"), "10");
  assert.equal(response.headers.get("Accept-Ranges"), "bytes");
  assert.equal((await response.arrayBuffer()).byteLength, 0);
});

test("404: a wrong or missing version, another language, a language without a track, a bad path", async () => {
  const paths = [
    `/api/stories/${ID}/listen/en?v=2`,
    `/api/stories/${ID}/listen/en`,
    `/api/stories/${ID}/listen/en?v=x`,
    `/api/stories/${ID}/listen/de?v=3`,
    `/api/stories/${ID}/listen/fa?v=1`,
    `/api/stories/${ID}/listen/..?v=3`,
    `/api/stories/${ID}/listen?v=3`,
    `/api/stories/${ID}/listen/en/extra?v=3`,
  ];
  for (const path of paths) {
    const response = await call(path);
    assert.equal(response.status, 404, path);
    assert.equal(response.headers.get("Cache-Control"), "no-cache", `${path}: a 404 is never cached as immutable`);
  }
  const unuploaded = await call(LISTEN, { method: "HEAD" }, withListen, new Map([...FILES].filter(([key]) => !key.endsWith(".m4a"))));
  assert.equal(unuploaded.status, 404, "listed but never uploaded");
  assert.equal(unuploaded.headers.get("Cache-Control"), "no-cache", "a listed-but-missing track is not cached as immutable");
  assert.equal((await call(LISTEN, undefined, baseMeta)).status, 404, "a book without audio");
});

// Slice 771 E3: a rebuilt track has a take; its file is listen-<lang>-v<n>-t<k>.m4a and its address ends in &t=<k>.
const takenMeta = { ...baseMeta, audio: { en: { version: 3, bytes: 2500000, listenSeconds: 640, listenTake: 2 } } };
const takenFiles = new Map([
  [`${FOLDER}story-v2.dino`, Buffer.from("pkg")],
  [`${FOLDER}audio-en-v3.zip`, Buffer.from("zip")],
  [`${FOLDER}listen-en-v3.m4a`, TRACK],
  [`${FOLDER}listen-en-v3-t2.m4a`, Buffer.from("taken-track")],
]);

test("a listen track file name may carry a take, and the name without one is unchanged", () => {
  assert.deepEqual(listenTrackOf("listen-en-v3-t2.m4a"), { language: "en", version: 3, take: 2 });
  assert.deepEqual(listenTrackOf("listen-en-v3.m4a"), { language: "en", version: 3 });
  for (const bad of ["listen-en-v3-t0.m4a", "listen-en-v3-t.m4a", "listen-en-v3-t01.m4a", "listen-en-v3-t2-t3.m4a"]) assert.equal(listenTrackOf(bad), null, bad);
});

test("the audio map keeps a take only beside a track length", () => {
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 90, listenTake: 3 } }), { en: { version: 1, bytes: null, listenSeconds: 90, listenTake: 3 } });
  assert.deepEqual(parseAudio({ en: { version: 1, listenTake: 3 } }), { en: { version: 1, bytes: null } });
  assert.deepEqual(parseAudio({ en: { version: 1, listenSeconds: 90, listenTake: 0 } }), { en: { version: 1, bytes: null, listenSeconds: 90 } });
});

test("an entry with a take lists its address with &t= and never shows the take as a pack field", async () => {
  const [story] = (await (await call("/api/stories", undefined, takenMeta, takenFiles)).json()).stories;
  assert.equal(story.audio.en.listenUrl, `/api/stories/${ID}/listen/en?v=3&t=2`);
  assert.equal(story.audio.en.listenSeconds, 640);
  assert.equal(story.audio.en.listenTake, undefined);
  assert.equal(story.audio.en.url, `/api/stories/${ID}/audio/en?v=3`, "the pack address does not change with a take");
});

test("the take's file is served at v and t; an old app with v only gets the entry's current track", async () => {
  const withTake = await call(`/api/stories/${ID}/listen/en?v=3&t=2`, undefined, takenMeta, takenFiles);
  assert.equal(withTake.status, 200);
  assert.match(withTake.headers.get("Content-Disposition"), /filename="listen-en-v3-t2\.m4a"/);
  assert.equal(Buffer.from(await withTake.arrayBuffer()).toString(), "taken-track");
  const onlyV = await call(`/api/stories/${ID}/listen/en?v=3`, undefined, takenMeta, takenFiles);
  assert.equal(onlyV.status, 200);
  assert.equal(Buffer.from(await onlyV.arrayBuffer()).toString(), "taken-track");
});

test("a take that is not the entry's, or a bad one, is a 404", async () => {
  for (const query of ["v=3&t=1", "v=3&t=3", "v=3&t=x", "v=3&t=0"]) {
    assert.equal((await call(`/api/stories/${ID}/listen/en?${query}`, undefined, takenMeta, takenFiles)).status, 404, query);
  }
  assert.equal((await call(`/api/stories/${ID}/listen/en?v=3&t=1`)).status, 404, "an entry with no take has no take to ask for");
});

test("an entry with a take whose take file was never uploaded is not offered, even when the old track is there", async () => {
  const onlyOld = new Map([...takenFiles].filter(([key]) => !key.endsWith("-t2.m4a")));
  const [story] = (await (await call("/api/stories", undefined, takenMeta, onlyOld)).json()).stories;
  assert.equal(story.audio.en.listenUrl, undefined);
  assert.equal((await call(`/api/stories/${ID}/listen/en?v=3`, undefined, takenMeta, onlyOld)).status, 404);
});

test("an entry with no take still serves the take-less file, byte for byte as before, even when a take file sits beside it", async () => {
  const response = await call(LISTEN, undefined, withListen, takenFiles);
  assert.equal(response.status, 200);
  assert.equal(Buffer.from(await response.arrayBuffer()).toString(), "0123456789");
  const [story] = (await (await call("/api/stories")).json()).stories;
  assert.equal(story.audio.en.listenUrl, `/api/stories/${ID}/listen/en?v=3`);
});
