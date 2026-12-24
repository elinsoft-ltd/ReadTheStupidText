// Run: node --test worker/stories-language-order.test.mjs (Slice 717 A: older apps read only the first 20 entries of a per-language map).
import test from "node:test";
import assert from "node:assert/strict";

import { MAX_LANGUAGES_PER_MAP, NEWER_APP_LANGUAGES, OLDER_APP_LANGUAGES, inOlderAppsOrder, parseAudio, parseBlurbs, parseTitles, toListItem } from "./stories.ts";

const ALPHABETICAL_21 = "ar da de en es fa fi fr it ja ko nb nl pl pt ro ru sv tr uk zh".split(" ");
const OLDER = "en ar da de es fa fi fr it ja nb nl pl pt ro ru sv tr uk zh".split(" ");
const ID = "7d0e5a4e000040008000000000000a02";

const mapOf = (languages, make) => Object.fromEntries(languages.map((language) => [language, make(language)]));

function entryOf(languages) {
  const text = mapOf(languages, (l) => `text ${l}`);
  const meta = { schemaVersion: 1, title: "T", language: "en", version: 1, bytes: 1, access: "paid", productId: "dino.book.paid", themes: [], titles: text, creditsByLanguage: text, blurbs: text };
  const audio = mapOf(languages, () => ({ version: 1, bytes: 5 }));
  const heldPreviewAudio = mapOf(languages, () => [1]);
  return { id: ID, meta, version: 1, hasCover: false, audio, heldPreview: [1], heldPreviewAudio };
}

function answerKeys(languages) {
  const item = JSON.parse(JSON.stringify(toListItem(entryOf(languages), "")));
  return { audio: Object.keys(item.audio), previewAudio: Object.keys(item.previewAudio), titles: Object.keys(item.titles), creditsByLanguage: Object.keys(item.creditsByLanguage), blurbs: Object.keys(item.blurbs) };
}

for (const [name, languages] of [["21 languages", ALPHABETICAL_21], ["22 languages with hi", [...ALPHABETICAL_21, "hi"].sort()]]) {
  test(`${name}: the first 20 keys of every map hold every language older apps support`, () => {
    for (const [map, keys] of Object.entries(answerKeys(languages))) {
      assert.deepEqual([...keys.slice(0, 20)].sort(), [...OLDER].sort(), map);
      assert.deepEqual(keys.slice(20), languages.includes("hi") ? ["ko", "hi"] : ["ko"], map);
      assert.equal(keys.length, languages.length, map);
    }
  });
}

test("an unknown new language goes after ko and hi, and nothing is dropped", () => {
  const keys = Object.keys(inOlderAppsOrder({ xx: 1, hi: 1, zh: 1, ko: 1, en: 1 }));
  assert.deepEqual(keys, ["en", "zh", "ko", "hi", "xx"]);
});

test("a null map stays null and the lists have no overlap", () => {
  assert.equal(inOlderAppsOrder(null), null);
  assert.equal(new Set([...OLDER_APP_LANGUAGES, ...NEWER_APP_LANGUAGES]).size, OLDER_APP_LANGUAGES.length + NEWER_APP_LANGUAGES.length);
});

test("50 languages pass through the text maps and audio, the 51st does not", () => {
  const fifty = Array.from({ length: 51 }, (_, i) => `l${String.fromCharCode(97 + Math.floor(i / 26))}${String.fromCharCode(97 + (i % 26))}`);
  assert.equal(MAX_LANGUAGES_PER_MAP, 50);
  assert.equal(Object.keys(parseTitles(mapOf(fifty, (l) => `t ${l}`))).length, 50);
  assert.equal(Object.keys(parseBlurbs(mapOf(fifty, (l) => `t ${l}`))).length, 50);
  assert.equal(Object.keys(parseAudio(mapOf(fifty, () => ({ version: 1, bytes: 5 })))).length, 50);
});
