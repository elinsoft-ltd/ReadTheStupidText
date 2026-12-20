// Run: node --test worker/stories-preview.test.mjs (Slice 648 E2: the free 2-page preview of a paid book, served with no proof).
import test from "node:test";
import assert from "node:assert/strict";

import { groupFolders, handleStories, offersPreview, previewAudioOf, previewVersionOf } from "./stories.ts";

const PAID = "7d0e5a4e000040008000000000000a02";
const FREE = "7d0e5a4e000040008000000000000a01";
const PREFIX = "dinoreader/stories/";
const paidMeta = { schemaVersion: 1, title: "Paid", language: "en", version: 3, bytes: 1000, access: "paid", productId: "dino.book.paid", audio: { fa: { version: 2, bytes: 5 }, de: { version: 1, bytes: 5 } } };
const freeMeta = { schemaVersion: 1, title: "Free", language: "en", version: 2, bytes: 1000, access: "free", audio: { fa: { version: 2, bytes: 5 } } };

function fakeBucket(folders) {
  const keys = Object.entries(folders).flatMap(([id, { meta, files }]) => [`${PREFIX}${id}/meta.json`, ...files.map((f) => `${PREFIX}${id}/${f}`)]);
  return {
    list: async ({ prefix }) => ({ objects: keys.filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }),
    get: async (key) => {
      const id = key.slice(PREFIX.length).split("/")[0];
      return key.endsWith("/meta.json") ? { json: async () => folders[id].meta } : null;
    },
  };
}

const PAID_FILES = ["story-v3.dino", "audio-fa-v2.zip", "audio-de-v1.zip", "preview-v3.dino", "preview-audio-fa-v2.zip", "preview-audio-de-v1.zip"];
const folders = (paidFiles = PAID_FILES) => ({ [PAID]: { meta: paidMeta, files: paidFiles }, [FREE]: { meta: freeMeta, files: ["story-v2.dino", "audio-fa-v2.zip", "preview-v2.dino", "preview-audio-fa-v2.zip"] } });

async function call(path, paidFiles, gate) {
  const served = [];
  const serve = async (_request, _bucket, file, cacheControl) => { served.push({ key: file.key, cacheControl }); return new Response("x"); };
  const response = await handleStories(new Request(`https://x.test${path}`), { DOWNLOADS: fakeBucket(folders(paidFiles)) }, "", serve, gate);
  return { response, served };
}

const listed = async (paidFiles) => (await (await call("/api/stories", paidFiles)).response.json()).stories;

test("preview file names carry a version or a language and a version, and are neither a package nor an audio pack", () => {
  assert.equal(previewVersionOf("preview-v3.dino"), 3);
  for (const bad of ["story-v3.dino", "preview-v0.dino", "preview-v03.dino", "preview-v3.quick.dino", "preview-audio-fa-v2.zip"]) assert.equal(previewVersionOf(bad), null, bad);
  assert.deepEqual(previewAudioOf("preview-audio-fa-v2.zip"), { language: "fa", version: 2 });
  for (const bad of ["audio-fa-v2.zip", "preview-audio-FA-v2.zip", "preview-audio-fa-v0.zip", "preview-fa-v2.zip"]) assert.equal(previewAudioOf(bad), null, bad);
  const folder = groupFolders(["preview-v3.dino", "preview-audio-fa-v2.zip", "audio-fa-v2.zip", "story-v3.dino"].map((f) => `${PREFIX}${PAID}/${f}`)).get(PAID);
  assert.deepEqual(folder.versions, [3]);
  assert.deepEqual(folder.preview, [3]);
  assert.deepEqual(folder.previewAudio, { fa: [2] });
  assert.deepEqual(folder.audio, { fa: [2] });
});

test("the list offers previewUrl and previewAudio for a paid book from the files in its folder", async () => {
  const item = (await listed()).find((s) => s.id === PAID);
  assert.equal(item.previewUrl, `/api/stories/${PAID}/preview?v=3`);
  assert.deepEqual(item.previewAudio, {
    de: { version: 1, url: `/api/stories/${PAID}/preview-audio/de?v=1` },
    fa: { version: 2, url: `/api/stories/${PAID}/preview-audio/fa?v=2` },
  });
});

test("nothing is offered when the file is missing or is not at the listed version, and a free book never offers a preview", async () => {
  const stale = (await listed(["story-v3.dino", "audio-fa-v2.zip", "audio-de-v1.zip", "preview-v2.dino", "preview-audio-fa-v1.zip"])).find((s) => s.id === PAID);
  assert.equal("previewUrl" in stale, false, "a preview of another version is not offered");
  assert.equal("previewAudio" in stale, false, "a preview sound of another pack version is not offered");
  const partial = (await listed(["story-v3.dino", "audio-fa-v2.zip", "audio-de-v1.zip", "preview-v3.dino", "preview-audio-de-v1.zip"])).find((s) => s.id === PAID);
  assert.deepEqual(Object.keys(partial.previewAudio), ["de"]);
  const free = (await listed()).find((s) => s.id === FREE);
  assert.equal("previewUrl" in free || "previewAudio" in free, false);
  assert.equal(offersPreview({ id: FREE, meta: { access: "free" }, version: 2, heldPreview: [2] }), false);
});

test("the preview routes answer 200 with no proof and the short public cache, while the full files of a paid book still need one", async () => {
  const asked = [];
  const gate = async () => { asked.push("asked"); return "no-proof"; };
  const pkg = await call(`/api/stories/${PAID}/preview?v=3`, PAID_FILES, gate);
  assert.equal(pkg.response.status, 200);
  assert.deepEqual(pkg.served, [{ key: `${PREFIX}${PAID}/preview-v3.dino`, cacheControl: "public, max-age=3600" }]);
  const sound = await call(`/api/stories/${PAID}/preview-audio/fa?v=2`, PAID_FILES, gate);
  assert.equal(sound.response.status, 200);
  assert.deepEqual(sound.served, [{ key: `${PREFIX}${PAID}/preview-audio-fa-v2.zip`, cacheControl: "public, max-age=3600" }]);
  assert.deepEqual(asked, [], "the gate is never asked for a preview");
  for (const path of ["download?v=3", "audio/fa?v=2", "listen/fa?v=2"]) assert.equal((await call(`/api/stories/${PAID}/${path}`, PAID_FILES, gate)).response.status, 402, path);
});

test("a free book has no preview, and a missing file, other version or bad language is a 404", async () => {
  const gate = async () => "no-proof";
  const status = async (path, files = PAID_FILES) => (await call(path, files, gate)).response.status;
  assert.equal(await status(`/api/stories/${FREE}/preview?v=2`), 404);
  assert.equal(await status(`/api/stories/${FREE}/preview-audio/fa?v=2`), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview?v=9`), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview`, ["story-v3.dino"]), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview-audio/fa`), 404, "no ?v=");
  assert.equal(await status(`/api/stories/${PAID}/preview-audio/fa?v=7`), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview-audio/xx?v=1`), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview-audio/fa/extra?v=2`), 404);
  assert.equal(await status(`/api/stories/${PAID}/preview?v=abc`), 404);
});
