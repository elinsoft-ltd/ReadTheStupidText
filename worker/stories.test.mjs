// Run: node --test worker/stories.test.mjs (node 22.18+/24 strip the types of stories.ts).
import test from "node:test";
import assert from "node:assert/strict";

import { filledTables } from "./book-list-support.mjs";
import { GateAnswer, createPaidGate } from "./entitlements/gate.ts";
import { serveObject } from "./downloads.ts";
import { badRequest, compareEntries, handleStories, parseAuthors, parseCreditsByLanguage, parseMeta, parseTitles, refreshStoreTags, toListItem } from "./stories.ts";

const baseMeta = { schemaVersion: 1, title: "The Town Mouse", language: "en" };

test("titles pass through trimmed, with codes lower-cased", () => {
  const titles = parseTitles({ fa: "  موش شهری ", "PT-br": "O Rato", de: "Die Stadtmaus" });
  assert.deepEqual(titles, { fa: "موش شهری", "pt-br": "O Rato", de: "Die Stadtmaus" });
});

test("authors are listed one by one: trimmed, blank and repeated names dropped, at most four", () => {
  assert.deepEqual(parseAuthors(["  Ashkan Sirous ", "Anne Holm", "ashkan sirous", "", "   ", 7, "a".repeat(101)]), ["Ashkan Sirous", "Anne Holm"]);
  assert.deepEqual(parseAuthors(["A", "B", "C", "D", "E"]), ["A", "B", "C", "D"]);
  assert.equal(parseAuthors([]), null);
  assert.equal(parseAuthors("Anne Holm"), null);
  assert.equal(parseAuthors(undefined), null);
});

test("a book's authors reach the listing next to the one combined author line", () => {
  const meta = parseMeta({ ...baseMeta, author: "Ashkan Sirous & Anne Holm", authors: ["Ashkan Sirous", "Anne Holm"] });
  assert.deepEqual(meta.authors, ["Ashkan Sirous", "Anne Holm"]);
  assert.equal(meta.author, "Ashkan Sirous & Anne Holm");
  assert.equal(parseMeta({ ...baseMeta, author: "Aesop" }).authors, null);
});

test("bad codes, empty and over-long titles are dropped", () => {
  const titles = parseTitles({ fa: "x", "": "y", "not a code": "z", de: "   ", fr: "a".repeat(201) });
  assert.deepEqual(titles, { fa: "x" });
});

test("nothing valid, or not an object, is null", () => {
  assert.equal(parseTitles({ de: "" }), null);
  assert.equal(parseTitles(["a"]), null);
  assert.equal(parseTitles("fa"), null);
  assert.equal(parseTitles(undefined), null);
});

const languageKeys = (count) => Array.from({ length: count }, (_, i) => `${String.fromCharCode(97 + Math.floor(i / 26))}${String.fromCharCode(97 + (i % 26))}`);

test("the count is capped", () => {
  const many = Object.fromEntries(languageKeys(50).map((key, i) => [key, `t${i}`]));
  assert.equal(Object.keys(parseTitles(many)).length, 50);
});

test("22 languages are all kept (Slice 686 item 1)", () => {
  const twentyTwo = Object.fromEntries(languageKeys(22).map((key, i) => [key, `t${i}`]));
  assert.equal(Object.keys(parseTitles(twentyTwo)).length, 22);
});

test("a meta without titles still parses and lists titles as null", () => {
  const meta = parseMeta(baseMeta);
  assert.equal(meta.titles, null);
  const item = toListItem({ id: "7d0e5a4e-0000-4000-8000-000000000001", meta, version: 1, hasCover: false }, "");
  assert.equal(item.titles, null);
});

test("titles reach the list item", () => {
  const meta = parseMeta({ ...baseMeta, titles: { fa: "موش شهری" } });
  const item = toListItem({ id: "7d0e5a4e-0000-4000-8000-000000000001", meta, version: 2, hasCover: true }, "/dino");
  assert.deepEqual(item.titles, { fa: "موش شهری" });
});

test("credit lines pass through trimmed, with bad codes, blanks and over-200 lines dropped", () => {
  const credits = parseCreditsByLanguage({ DE: "  Nacherzählt · frei zum Teilen ", "": "y", fr: "   ", ja: "a".repeat(201), fa: "a".repeat(200) });
  assert.deepEqual(credits, { de: "Nacherzählt · frei zum Teilen", fa: "a".repeat(200) });
  assert.equal(parseCreditsByLanguage({ de: "" }), null);
  assert.equal(parseCreditsByLanguage(["a"]), null);
  assert.equal(parseCreditsByLanguage(undefined), null);
});

test("credit lines reach the list item, and a meta without them lists null", () => {
  const entry = (meta) => ({ id: "7d0e5a4e-0000-4000-8000-000000000001", meta, version: 2, hasCover: false });
  const withCredits = parseMeta({ ...baseMeta, credits: "Retold", creditsByLanguage: { fa: "بازگویی" } });
  assert.deepEqual(toListItem(entry(withCredits), "").creditsByLanguage, { fa: "بازگویی" });
  assert.equal(toListItem(entry(parseMeta(baseMeta)), "").creditsByLanguage, null);
});

// Slice 260: store tags and package size.
const storyEntry = (extra, tags) => ({ id: "7d0e5a4e-0000-4000-8000-000000000001", meta: parseMeta({ ...baseMeta, ...extra }), version: 2, hasCover: false, tags });

// Slice 643: the tags are worked out from the books, so a hand-set meta.json list never reaches the list.
test("the entry's tags and meta bytes reach the list item; a hand-set meta tags list is ignored", () => {
  const item = toListItem(storyEntry({ bytes: 9_000_000 }, ["New"]), "");
  assert.deepEqual(item.tags, ["New"]);
  assert.equal(item.bytes, 9_000_000);
  const plain = toListItem(storyEntry({ tags: ["New", "Hot"] }), "");
  assert.deepEqual(plain.tags, []);
  assert.equal(plain.bytes, null);
});

test("the store list tags the three newest books, whatever their meta says", async () => {
  const ids = [1, 2, 3, 4].map((n) => `7d0e5a4e00004000800000000000000${n}`);
  const metas = new Map(ids.map((id, i) => [id, { schemaVersion: 1, title: `Book ${i}`, language: "en", version: 1, added: `2020-0${i + 1}-01`, tags: ["Hot"] }]));
  const keys = ids.flatMap((id) => [`dinoreader/stories/${id}/meta.json`, `dinoreader/stories/${id}/story-v1.dino`]);
  const bucket = {
    list: async ({ prefix }) => ({ objects: keys.filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }),
    get: async (key) => ({ json: async () => metas.get(key.split("/")[2]) }),
  };
  const response = await callStore("/api/stories", undefined, bucket);
  const listed = (await response.json()).stories.map((story) => [story.title, story.tags]);
  assert.deepEqual(listed, [["Book 3", ["New"]], ["Book 2", ["New"]], ["Book 1", ["New"]], ["Book 0", []]]);
});

// Slice 643: the list serves the tags the daily cron saved; `rows` are what `store_tags` holds, or an Error when it can't be read.
const SHELF_IDS = [1, 2, 3, 4, 5].map((n) => `7d0e5a4e00004000800000000000001${n}`);
function shelfBucket() {
  const metas = new Map(SHELF_IDS.map((id, i) => [id, { schemaVersion: 1, title: `Book ${i}`, language: "en", version: 1, added: `2020-0${i + 1}-01` }]));
  const keys = SHELF_IDS.flatMap((id) => [`dinoreader/stories/${id}/meta.json`, `dinoreader/stories/${id}/story-v1.dino`]);
  return {
    list: async ({ prefix }) => ({ objects: keys.filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }),
    get: async (key) => ({ json: async () => metas.get(key.split("/")[2]) }),
  };
}
// Slice 786 B2: `rows` are the saved `store_tags` day (the first deploy, before the daily job wrote `book_tags`), in a real SQLite filled by the book update.
const statsWith = async (rows) => {
  const db = await filledTables(shelfBucket());
  for (const { book, tag } of rows) db.sqlite.prepare("INSERT INTO store_tags (book, tag, day) VALUES (?, ?, '2026-12-14')").run(book, tag);
  return db;
};
const shelfList = async (env) => {
  const response = await handleStories(new Request("https://x.test/api/stories"), env, "", serveObject);
  assert.equal(response.status, 200);
  return (await response.json()).stories.map((story) => [story.title, ...story.tags]);
};
const NEW_ONLY = [["Book 4", "New"], ["Book 3", "New"], ["Book 2", "New"], ["Book 1"], ["Book 0"]];

test("the list serves the saved tags, tagged books first", async () => {
  const rows = [{ book: SHELF_IDS[0], tag: "KidsFavourite" }, { book: SHELF_IDS[1], tag: "Popular" }];
  const listed = await shelfList({ DOWNLOADS: shelfBucket(), STATS: await statsWith(rows) });
  assert.deepEqual(listed, [["Book 4", "New"], ["Book 3", "New"], ["Book 2", "New"], ["Book 1", "Popular"], ["Book 0", "KidsFavourite"]]);
});

test("a book added after the saved day is New at once, and a saved New row is not served", async () => {
  const rows = [{ book: SHELF_IDS[0], tag: "New" }, { book: SHELF_IDS[1], tag: "New" }, { book: SHELF_IDS[2], tag: "New" }];
  assert.deepEqual(await shelfList({ DOWNLOADS: shelfBucket(), STATS: await statsWith(rows) }), NEW_ONLY);
});

test("with no saved day the list shows New only", async () => {
  assert.deepEqual(await shelfList({ DOWNLOADS: shelfBucket(), STATS: await statsWith([]) }), NEW_ONLY);
});

test("the daily run ranks the listed books from the tables and saves their tags in book_tags too", async () => {
  const db = await statsWith([]);
  const add = db.sqlite.prepare("INSERT INTO daily_stats (day, book, platform, metric, value) VALUES ('2026-12-10', ?, 'android', ?, ?)");
  add.run(SHELF_IDS[0], "first_finish", 5);
  add.run(SHELF_IDS[0], "replayed", 5);
  add.run("not-offered", "first_finish", 50);
  add.run("not-offered", "replayed", 50);
  const bucket = shelfBucket();
  await refreshStoreTags({ DOWNLOADS: bucket, STATS: db }, Date.parse("2026-12-15T04:17:00Z"));
  const saved = db.sqlite.prepare("SELECT book, tag, day FROM store_tags WHERE day = '2026-12-15' ORDER BY tag, book").all();
  assert.deepEqual(saved.map((row) => `${row.tag} ${row.book.at(-1)}`), ["KidsFavourite 1", "New 3", "New 4", "New 5"]);
  assert.deepEqual(db.sqlite.prepare("SELECT book_id, tag_code FROM book_tags").all().map((row) => `${row.tag_code} ${row.book_id.at(-1)}`), ["KidsFavourite 1"]);
  assert.equal(db.sqlite.prepare("SELECT value FROM meta WHERE key = 'book_tags_day'").get().value, "2026-12-15");
});

test("bytes that are not a positive whole number are dropped", () => {
  for (const bad of [0, -5, 1.5, "9", null, true]) assert.equal(toListItem(storyEntry({ bytes: bad }), "").bytes, null);
});

// Slice 647a: the list says which price group a paid book is in and which one product is asked for it.
test("a paid book carries its price group and the group's one product; a free book carries neither", () => {
  const listed = (over) => toListItem(storyEntry({ access: "paid", productId: "uk.sirous.dinoreader.book.lion", priceGroup: null, ...over }), "");
  const price = ({ priceGroup, priceProductId }) => ({ priceGroup, priceProductId });
  assert.deepEqual(price(listed({})), { priceGroup: "standard", priceProductId: "uk.sirous.dinoreader.book.goldilocks" });
  assert.deepEqual(price(listed({ priceGroup: "luxury" })), { priceGroup: "luxury", priceProductId: "uk.sirous.dinoreader.book.lion" });
  assert.deepEqual(price(listed({ priceGroup: "constructor" })), { priceGroup: "constructor", priceProductId: "uk.sirous.dinoreader.book.lion" });
  assert.deepEqual(price(listed({ access: "free" })), { priceGroup: null, priceProductId: null });
  assert.deepEqual(price(listed({ productId: null })), { priceGroup: null, priceProductId: null });
});

// Slice 357: an error answer is its status alone; only a 400 speaks.
const PAID_ID = "7d0e5a4e000040008000000000000001";
const PAID_PRODUCT = "uk.sirous.dinoreader.book.goldilocks";
function oneBookBucket() {
  const folder = `dinoreader/stories/${PAID_ID}/`;
  const meta = { schemaVersion: 1, title: "Goldilocks", language: "en", version: 1, access: "paid", productId: PAID_PRODUCT };
  const objects = new Map([[`${folder}meta.json`, Buffer.from(JSON.stringify(meta))], [`${folder}story-v1.dino`, Buffer.from("pkg")]]);
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"e"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}
const callStore = (path, gate, bucket = oneBookBucket(), headers = {}) => handleStories(new Request(`https://x.test${path}`, { headers }), { DOWNLOADS: bucket }, "", serveObject, gate);
const DOWNLOAD = `/api/stories/${PAID_ID}/download?v=1`;

test("a refused paid file is 402, 403 or 429 with no body; a store that cannot be asked is 503, not 403", async () => {
  const expected = [[GateAnswer.NoProof, 402], [GateAnswer.BadProof, 403], [GateAnswer.RateLimited, 429], [GateAnswer.CannotVerify, 503]];
  for (const [answer, status] of expected) {
    const response = await callStore(DOWNLOAD, async () => answer);
    assert.equal(response.status, status, answer);
    assert.equal(await response.text(), "", `${answer} has no body`);
  }
});

test("a missing store secret is 503 with no body, never owned", async () => {
  const gate = createPaidGate({ enabled: async () => true, env: {}, fetcher: async () => new Response("{}") });
  const noProof = await callStore(DOWNLOAD, gate);
  const proofed = await callStore(DOWNLOAD, gate, oneBookBucket(), { "X-Purchase-Proof": `android:${PAID_PRODUCT}:t` });
  assert.equal(noProof.status, 402);
  assert.equal(proofed.status, 503);
  assert.equal(await proofed.text(), "");
});

// Slice 773 B1/B2: X-Kept-Free: 1 opens the files of the 4 kept books while they are paid; nothing else.
const KEPT_IDS = ["bee62232085d4c1ab50cdf574530f473", "966400017c494fb5b045786f53852c9e", "1ca50c6936cc44788b992726784e8132", "a02c0731b7ac475a896e9184f3575e7b"];
function paidBucketOf(id) {
  const folder = `dinoreader/stories/${id}/`;
  const meta = { schemaVersion: 1, title: "Kept", language: "en", version: 1, access: "paid", productId: PAID_PRODUCT, audio: { en: { version: 1, bytes: 3, listenSeconds: 5 } } };
  const objects = new Map([[`${folder}meta.json`, Buffer.from(JSON.stringify(meta))], [`${folder}story-v1.dino`, Buffer.from("pkg")], [`${folder}audio-en-v1.zip`, Buffer.from("zip")], [`${folder}listen-en-v1.m4a`, Buffer.from("m4a")]]);
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"e"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}
const KEPT = { "X-Kept-Free": "1" };

test("the kept header opens each of the 4 books while paid, with no proof or a refused one, and never in a shared cache", async () => {
  for (const id of KEPT_IDS) {
    for (const answer of [GateAnswer.NoProof, GateAnswer.BadProof]) {
      const download = await callStore(`/api/stories/${id}/download?v=1`, async () => answer, paidBucketOf(id), KEPT);
      assert.equal(download.status, 200, `${id} ${answer}`);
      assert.equal(await download.text(), "pkg");
      assert.equal(download.headers.get("Cache-Control"), "private, no-store");
    }
    for (const route of ["audio", "listen"]) {
      for (const answer of [GateAnswer.NoProof, GateAnswer.BadProof]) {
        assert.equal((await callStore(`/api/stories/${id}/${route}/en?v=1`, async () => answer, paidBucketOf(id), KEPT)).status, 200, `${id} ${route} ${answer}`);
      }
    }
  }
});

test("the kept header opens no other paid book, only the exact value counts, and print-access never opens", async () => {
  assert.equal((await callStore(DOWNLOAD, async () => GateAnswer.NoProof, oneBookBucket(), KEPT)).status, 402);
  const kept = KEPT_IDS[0];
  for (const value of ["0", "true", "11", "1,1", ""]) {
    const response = await callStore(`/api/stories/${kept}/download?v=1`, async () => GateAnswer.NoProof, paidBucketOf(kept), { "X-Kept-Free": value });
    assert.equal(response.status, 402, `value "${value}"`);
  }
  assert.equal((await callStore(`/api/stories/${kept}/download?v=1`, async () => GateAnswer.NoProof, paidBucketOf(kept))).status, 402, "without the header");
  assert.equal((await callStore(`/api/stories/${kept}/print-access`, async () => GateAnswer.NoProof, paidBucketOf(kept), KEPT)).status, 402, "print-access");
  assert.equal((await callStore(`/api/stories/${kept}/print-access`, async () => GateAnswer.BadProof, paidBucketOf(kept), KEPT)).status, 403, "print-access, refused proof");
});

test("a rate limit, a store that cannot be asked and a switch that is off answer as before with the kept header", async () => {
  const kept = KEPT_IDS[1];
  const path = `/api/stories/${kept}/download?v=1`;
  assert.equal((await callStore(path, async () => GateAnswer.RateLimited, paidBucketOf(kept), KEPT)).status, 429);
  assert.equal((await callStore(path, async () => GateAnswer.CannotVerify, paidBucketOf(kept), KEPT)).status, 503);
  const off = await callStore(path, async () => GateAnswer.Off, paidBucketOf(kept), KEPT);
  assert.equal(off.status, 200);
  assert.notEqual(off.headers.get("Cache-Control"), "private, no-store", "off keeps origin/main's cache rule");
});

test("an unknown book, a bad id and an unreadable bucket answer 404 or 503 with no body", async () => {
  const missing = await callStore(`/api/stories/${"0".repeat(32)}/download?v=1`, undefined);
  assert.equal(missing.status, 404);
  assert.equal(await missing.text(), "");
  const badId = await callStore("/api/stories/not-an-id/download", undefined);
  assert.equal(badId.status, 404);
  assert.equal(await badId.text(), "");
  const broken = { async list() { throw new Error("r2 down"); }, async head() { return null; }, async get() { return null; } };
  const down = await callStore("/api/stories", undefined, broken);
  assert.equal(down.status, 503);
  assert.equal(await down.text(), "");
});

test("a 429 for the Windows ticket and a 404 for none have no body", async () => {
  const call = (ticket) => handleStories(new Request("https://x.test/api/stories/windows-ticket"), { DOWNLOADS: oneBookBucket() }, "", serveObject, undefined, ticket);
  const limited = await call(async () => ({ limited: true }));
  assert.equal(limited.status, 429);
  assert.equal(await limited.text(), "");
  const none = await call(async () => ({ none: true }));
  assert.equal(none.status, 404);
  assert.equal(await none.text(), "");
});

test("a 400 carries the one message, in English, as JSON", async () => {
  const response = badRequest("The book id is not valid.");
  assert.equal(response.status, 400);
  assert.deepEqual(await response.json(), { message: "The book id is not valid." });
});

test("tagged books list first, then newest first by added, then by title", () => {
  const a = { ...storyEntry({ title: "A", added: "2026-01-01" }) };
  const b = { ...storyEntry({ title: "B", added: "2026-03-01" }) };
  const c = { ...storyEntry({ title: "C", added: "2026-02-01" }, ["KidsFavourite"]) };
  const d = { ...storyEntry({ title: "D", added: "2025-12-01" }, ["New"]) };
  assert.deepEqual([a, b, c, d].sort(compareEntries).map((e) => e.meta.title), ["C", "D", "B", "A"]);
});

// Slice 470: the exact time a book went live.
test("addedAt is normalised to UTC and reaches the list item; a wrong or missing one lists null", () => {
  assert.equal(toListItem(storyEntry({ addedAt: "2026-12-01T10:30:00+01:00" }), "").addedAt, "2026-12-01T09:30:00.000Z");
  assert.equal(toListItem(storyEntry({}), "").addedAt, null);
  for (const bad of ["yesterday", 7, null, "", true, "12", "Dec 1", "Dec 1 2026", "2026-12-01", "12/01/2026 10:00"]) assert.equal(toListItem(storyEntry({ addedAt: bad }), "").addedAt, null);
});

test("within one tag group, books sort newest first by addedAt, ahead of the date-only added", () => {
  const early = storyEntry({ title: "Early", added: "2026-12-01", addedAt: "2026-12-01T08:00:00.000Z" });
  const late = storyEntry({ title: "Late", added: "2026-12-01", addedAt: "2026-12-01T20:00:00.000Z" });
  const dated = storyEntry({ title: "Dated", added: "2026-11-30" });
  assert.deepEqual([dated, early, late].sort(compareEntries).map((e) => e.meta.title), ["Late", "Early", "Dated"]);
});
