// Slice 570: a free book's package and audio packs are read through the CDN; a paid book never is.
// Run: node --test worker/stories-cdn.test.mjs (node 22.18+/24 strip the types of stories.ts).
import test from "node:test";
import assert from "node:assert/strict";

import { GateAnswer } from "./entitlements/gate.ts";
import { serveObject } from "./downloads.ts";
import { FREE_FILES_ORIGIN, FREE_FILES_TIMEOUT_MS, fetchUntilHeaders,FREE_FILES_TTL_BY_STATUS, FREE_FILES_TTL_SECONDS, handleStories } from "./stories.ts";

const ID = "7d0e5a4e000040008000000000000002";
const FOLDER = `dinoreader/stories/${ID}/`;

function bucketOf(metaFields) {
  const meta = { schemaVersion: 1, title: "Pigs", language: "en", version: 2, ...metaFields };
  const objects = new Map([
    [`${FOLDER}meta.json`, Buffer.from(JSON.stringify(meta))],
    [`${FOLDER}story-v2.dino`, Buffer.from("package-bytes")],
    [`${FOLDER}audio-en-v1.zip`, Buffer.from("audio-bytes")],
  ]);
  return {
    gets: [],
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"r2"' } : null; },
    async get(key) {
      this.gets.push(key);
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"r2"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}
const FREE = { access: "free", audio: { en: { version: 1 } } };
const PAID = { access: "paid", productId: "uk.sirous.dinoreader.book.pigs", audio: { en: { version: 1 } } };

function recorder(answer) {
  const calls = [];
  const fetcher = async (url, init) => {
    calls.push({ url, init });
    return typeof answer === "function" ? answer(url, init) : answer;
  };
  return { calls, fetcher };
}
const cdnAnswer = (status = 200, body = "cdn-bytes", headers = {}) => () => new Response(status === 304 || status === 404 ? null : body, { status, headers: { ETag: '"cdn"', ...headers } });

const call = (path, bucket, fetcher, { gate, headers = {}, method = "GET" } = {}) =>
  handleStories(new Request(`https://x.test${path}`, { method, headers }), { DOWNLOADS: bucket }, "", serveObject, gate, undefined, undefined, undefined, undefined, fetcher);

test("a free book's package is fetched through the CDN with the exact key and the cache options", async () => {
  const bucket = bucketOf(FREE);
  const { calls, fetcher } = recorder(cdnAnswer());
  const response = await call(`/api/stories/${ID}/download?v=2`, bucket, fetcher);
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "cdn-bytes");
  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, `${FREE_FILES_ORIGIN}${FOLDER}story-v2.dino`);
  assert.deepEqual(calls[0].init.cf, { cacheEverything: true, cacheTtlByStatus: FREE_FILES_TTL_BY_STATUS });
  assert.deepEqual(calls[0].init.cf.cacheTtlByStatus, { "200-299": 2592000, "300-599": -1 }, "only a 2xx is cached; an error answer is never stored");
  assert.equal(FREE_FILES_TTL_SECONDS, 2592000);
  assert.ok(calls[0].init.signal instanceof AbortSignal, "the CDN read has a timeout");
  assert.deepEqual(bucket.gets.filter((key) => !key.endsWith("meta.json")), [], "R2 was not read for the file");
  assert.match(response.headers.get("Content-Disposition"), /attachment; filename="story-v2.dino"/);
  assert.equal(response.headers.get("Cache-Control"), "public, max-age=86400");
});

test("a free book's audio pack goes through the CDN too", async () => {
  const { calls, fetcher } = recorder(cdnAnswer());
  const response = await call(`/api/stories/${ID}/audio/en?v=1`, bucketOf(FREE), fetcher);
  assert.equal(response.status, 200);
  assert.equal(calls[0].url, `${FREE_FILES_ORIGIN}${FOLDER}audio-en-v1.zip`);
});

test("Range, If-Range and If-None-Match are forwarded; HEAD is a HEAD with no body; a 206 and a 304 pass through", async () => {
  const { calls, fetcher } = recorder((url, init) => (init.method === "HEAD" ? new Response(null, { status: 200, headers: { "Content-Length": "13" } }) : new Response("cd", { status: 206, headers: { "Content-Range": "bytes 0-1/13" } })));
  const ranged = await call(`/api/stories/${ID}/download?v=2`, bucketOf(FREE), fetcher, { headers: { Range: "bytes=0-1", "If-Range": '"cdn"' } });
  assert.equal(ranged.status, 206);
  assert.equal(ranged.headers.get("Content-Range"), "bytes 0-1/13");
  assert.equal(calls[0].init.headers.get("Range"), "bytes=0-1");
  assert.equal(calls[0].init.headers.get("If-Range"), '"cdn"');
  const head = await call(`/api/stories/${ID}/download?v=2`, bucketOf(FREE), fetcher, { method: "HEAD" });
  assert.equal(calls[1].init.method, "HEAD");
  assert.equal(head.status, 200);
  assert.equal(head.headers.get("Content-Length"), "13");
  assert.equal(await head.text(), "");
  const same = recorder(cdnAnswer(304));
  const notModified = await call(`/api/stories/${ID}/download?v=2`, bucketOf(FREE), same.fetcher, { headers: { "If-None-Match": '"cdn"' } });
  assert.equal(notModified.status, 304);
  assert.equal(same.calls[0].init.headers.get("If-None-Match"), '"cdn"');
});

test("a paid book never calls the CDN, with no proof, a refused proof or a valid one", async () => {
  for (const [name, gate] of [["no gate", undefined], ["no proof", async () => GateAnswer.NoProof], ["valid proof", async () => GateAnswer.Allowed], ["switch off", async () => GateAnswer.Off]]) {
    const bucket = bucketOf(PAID);
    const { calls, fetcher } = recorder(cdnAnswer());
    for (const path of [`/api/stories/${ID}/download?v=2`, `/api/stories/${ID}/audio/en?v=1`]) await call(path, bucket, fetcher, { gate });
    assert.equal(calls.length, 0, name);
  }
  const bucket = bucketOf(PAID);
  const { fetcher } = recorder(cdnAnswer());
  const allowed = await call(`/api/stories/${ID}/download?v=2`, bucket, fetcher, { gate: async () => GateAnswer.Allowed });
  assert.equal(allowed.status, 200);
  assert.equal(await allowed.text(), "package-bytes", "a paid file still comes from R2");
  assert.equal(allowed.headers.get("Cache-Control"), "private, no-store");
});

test("a CDN failure falls back to R2 and is reported", async (t) => {
  const warnings = [];
  t.mock.method(console, "warn", (line) => warnings.push(String(line)));
  for (const answer of [cdnAnswer(404), cdnAnswer(500), () => { throw new TypeError("network"); }]) {
    const bucket = bucketOf(FREE);
    const { calls, fetcher } = recorder(answer);
    const response = await call(`/api/stories/${ID}/download?v=2`, bucket, fetcher);
    assert.equal(response.status, 200);
    assert.equal(await response.text(), "package-bytes");
    assert.equal(calls.length, 1);
    assert.deepEqual(bucket.gets.filter((key) => !key.endsWith("meta.json")), [`${FOLDER}story-v2.dino`]);
  }
  assert.equal(warnings.filter((line) => line.startsWith("free_files fallback:")).length, 3);
  assert.match(warnings[0], /status 404/);
  assert.match(warnings[2], /threw TypeError/);
});

test("a CDN read that hangs is aborted by its timeout signal and the private bucket answers", async (t) => {
  t.mock.method(console, "warn", () => {});
  const hang = (url, init) => new Promise((resolve, reject) => init.signal.addEventListener("abort", () => reject(init.signal.reason)));
  const { fetcher } = recorder(hang);
  t.mock.timers.enable({ apis: ["setTimeout"] });
  const pending = call(`/api/stories/${ID}/download?v=2`, bucketOf(FREE), fetcher);
  await new Promise((resolve) => setImmediate(resolve));
  t.mock.timers.tick(FREE_FILES_TIMEOUT_MS);
  const response = await pending;
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "package-bytes");
});

test("the timeout covers only the wait for headers: once they arrive the signal never fires, so the body streams on", async (t) => {
  t.mock.timers.enable({ apis: ["setTimeout"] });
  let signal;
  const answer = await fetchUntilHeaders((url, init) => { signal = init.signal; return Promise.resolve(new Response("body")); }, "https://x.test/f", {}, FREE_FILES_TIMEOUT_MS);
  t.mock.timers.tick(FREE_FILES_TIMEOUT_MS * 10);
  assert.equal(signal.aborted, false, "the timer was cleared when the headers arrived");
  assert.equal(await answer.text(), "body");
});

test("an unlisted version, language or size is still a 404 or 400 before any fetch", async () => {
  const { calls, fetcher } = recorder(cdnAnswer());
  const bucket = bucketOf(FREE);
  const cases = [[`/api/stories/${ID}/audio/en?v=9`, 404], [`/api/stories/${ID}/audio/de?v=1`, 404], [`/api/stories/${ID}/download?v=2&size=hd`, 404], [`/api/stories/${ID}/download?v=2&size=quick`, 404], [`/api/stories/${ID}/download?v=abc`, 404], [`/api/stories/${"0".repeat(32)}/download?v=2`, 404]];
  for (const [path, status] of cases) assert.equal((await call(path, bucket, fetcher)).status, status, path);
  assert.equal(calls.length, 0);
});

test("the cover and the list never use the CDN", async () => {
  const { calls, fetcher } = recorder(cdnAnswer());
  const bucket = bucketOf({ ...FREE });
  await call("/api/stories", bucket, fetcher);
  await call(`/api/stories/${ID}/cover`, bucket, fetcher);
  assert.equal(calls.length, 0);
});
