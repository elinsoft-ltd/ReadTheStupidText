// Run: node --test worker/stories-contract.test.mjs (Slice 553: the store listing contract).
// The Worker's /api/stories answer for the fixture meta.json files equals the fixture listing; the builder test and the app test
// (tests/Dino/DinoReader.Tests/StoreContractTests.cs) read the same two files. A change to the listing shape changes the fixtures first.
import test from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";

import { handleStories } from "./stories.ts";
import { KIDS_FAVOURITE, STORE_TAGS } from "./store-tags.ts";

const FIXTURES = new URL("../tests/contracts/store/", import.meta.url);
const readFixture = (name) => JSON.parse(fs.readFileSync(new URL(name, FIXTURES), "utf8"));
const PREFIX = "dinoreader/stories/";
const INSIDE_FILES = ["inside-1.jpg", "inside-2.jpg", "inside-3.jpg"]; // Slice 648 A3: the first page pictures, small, beside the cover

/** The files a folder holds when everything its meta lists was uploaded (cover, package, high-res, quick, audio, listen tracks). */
function heldKeys(id, meta) {
  const folder = `${PREFIX}${id}/`;
  const keys = [`${folder}meta.json`, `${folder}cover.jpg`, `${folder}story-v${meta.version}.dino`];
  if (meta.hdBytes) keys.push(`${folder}story-v${meta.version}.hd.dino`);
  if (meta.quickBytes) keys.push(`${folder}story-v${meta.version}.quick.dino`);
  if (!meta.noInside) keys.push(...INSIDE_FILES.map((file) => `${folder}${file}`));
  for (const [language, pack] of Object.entries(meta.audio ?? {})) {
    keys.push(`${folder}audio-${language}-v${pack.version}.zip`);
    if (pack.listenSeconds) keys.push(`${folder}listen-${language}-v${pack.version}${pack.listenTake ? `-t${pack.listenTake}` : ""}.m4a`); // Slice 771 E3
  }
  return keys;
}

function fakeBucket(metas) {
  const keys = Object.entries(metas).flatMap(([id, meta]) => heldKeys(id, meta));
  return {
    list: async ({ prefix }) => ({ objects: keys.filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }),
    get: async (key) => {
      const id = key.slice(PREFIX.length).split("/")[0];
      return key.endsWith("/meta.json") ? { json: async () => metas[id] } : null;
    },
  };
}

// StoreContractTests.cs reads the KIDS_FAVOURITE line of store-tags.ts, so the spelling is written once.
test("the Kids' favourite wire name is in the closed tag set", () => {
  assert.equal(KIDS_FAVOURITE, "KidsFavourite");
  assert.ok(STORE_TAGS.includes(KIDS_FAVOURITE));
});

test("the Worker lists the fixture meta files exactly as the fixture listing says", async () => {
  const metas = readFixture("meta.json");
  const serve = async () => new Response("x");
  const response = await handleStories(new Request("https://x.test/api/stories"), { DOWNLOADS: fakeBucket(metas) }, "", serve);
  assert.equal(response.status, 200);
  assert.deepEqual(await response.json(), readFixture("listing.json"));
});

// Slice 648 A3: the small page pictures are public like the cover; the package of a paid book stays behind its gate.
test("a paid book's inside pictures are served with no proof while its package is still refused", async () => {
  const id = "7d0e5a4e000040008000000000000a02";
  const metas = readFixture("meta.json");
  const asked = [];
  const gate = async () => { asked.push("asked"); return "no-proof"; };
  const served = [];
  const serve = async (_request, _bucket, file) => { served.push(file.key); return new Response("x"); };
  const ask = (path) => handleStories(new Request(`https://x.test/api/stories/${id}/${path}`), { DOWNLOADS: fakeBucket(metas) }, "", serve, gate);

  for (const n of [1, 2, 3]) assert.equal((await ask(`inside-${n}`)).status, 200, `inside-${n}`);
  assert.deepEqual(served, INSIDE_FILES.map((file) => `${PREFIX}${id}/${file}`));
  assert.deepEqual(asked, [], "the gate is never asked for a picture");
  assert.equal((await ask(`download?v=${metas[id].version}`)).status, 402);
  assert.equal(asked.length, 1);
});

test("an inside picture the folder does not hold, or one past the third, is a 404", async () => {
  const id = "7d0e5a4e000040008000000000000a01";
  const metas = { [id]: { ...readFixture("meta.json")[id], noInside: true } };
  const serve = async () => new Response("x");
  const ask = (path) => handleStories(new Request(`https://x.test/api/stories/${id}/${path}`), { DOWNLOADS: fakeBucket(metas) }, "", serve);
  assert.equal((await ask("inside-1")).status, 404);
  assert.equal((await ask("inside-4")).status, 404);
  assert.equal((await ask("inside-0")).status, 404);
});
