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

/** The files a folder holds when everything its meta lists was uploaded (cover, package, high-res, quick, audio, listen tracks). */
function heldKeys(id, meta) {
  const folder = `${PREFIX}${id}/`;
  const keys = [`${folder}meta.json`, `${folder}cover.jpg`, `${folder}story-v${meta.version}.dino`];
  if (meta.hdBytes) keys.push(`${folder}story-v${meta.version}.hd.dino`);
  if (meta.quickBytes) keys.push(`${folder}story-v${meta.version}.quick.dino`);
  for (const [language, pack] of Object.entries(meta.audio ?? {})) {
    keys.push(`${folder}audio-${language}-v${pack.version}.zip`);
    if (pack.listenSeconds) keys.push(`${folder}listen-${language}-v${pack.version}.m4a`);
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
