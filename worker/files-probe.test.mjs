// Run: node --test worker/files-probe.test.mjs (Slice 806a: the files.elinsoft.co.uk route probe answers its own path and passes everything else through unchanged).
import test from "node:test";
import assert from "node:assert/strict";

import { FILES_HOST, PROBE_BODY, cacheOptionsFor, handleFilesProbe } from "./files-probe.ts";
import { FREE_FILES_TTL_BY_STATUS } from "./stories.ts";

const BASE = `https://${FILES_HOST}/dinoreader/stories/bee62232085d4c1ab50cdf574530f473`;

async function run(path, { method = "GET", headers = {}, answer = () => new Response("x") } = {}) {
  const calls = [];
  const lines = [];
  const fetcher = async (request, init) => {
    calls.push({ request, init });
    return answer();
  };
  const response = await handleFilesProbe(new Request(`${BASE}${path}`, { method, headers }), fetcher, (line) => lines.push(line));
  return { response, calls, lines };
}

test("the probe path answers 200 no-store without any read", async () => {
  const { response, calls } = await run("/probe-806");
  assert.equal(response.status, 200);
  assert.equal(await response.text(), PROBE_BODY);
  assert.equal(response.headers.get("cache-control"), "no-store");
  assert.equal(response.headers.get("x-dino-probe"), "route");
  assert.equal(calls.length, 0);
});

test("HEAD of the probe path has no body", async () => {
  const { response } = await run("/probe-806", { method: "HEAD" });
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "");
});

test("other paths are read with the free-files cache rule and get the marker header", async () => {
  const { response, calls } = await run("/story-v36.dino", { answer: () => new Response("book", { status: 200, headers: { ETag: '"e1"', "Content-Length": "4" } }) });
  assert.equal(calls.length, 1);
  assert.deepEqual(calls[0].init.cf, { cacheEverything: true, cacheTtlByStatus: FREE_FILES_TTL_BY_STATUS });
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "book");
  assert.equal(response.headers.get("etag"), '"e1"');
  assert.equal(response.headers.get("x-dino-probe"), "route");
});

test("206 keeps Content-Range and the forwarded Range header", async () => {
  const { response, calls } = await run("/story-v36.dino", { headers: { Range: "bytes=100-199" }, answer: () => new Response("ab", { status: 206, headers: { "Content-Range": "bytes 100-199/3627047" } }) });
  assert.equal(calls[0].request.headers.get("range"), "bytes=100-199");
  assert.equal(response.status, 206);
  assert.equal(response.headers.get("content-range"), "bytes 100-199/3627047");
});

test("304 and 404 arrive unchanged", async () => {
  assert.equal((await run("/a", { answer: () => new Response(null, { status: 304 }) })).response.status, 304);
  assert.equal((await run("/a", { answer: () => new Response("no", { status: 404 }) })).response.status, 404);
});

test("HEAD is passed through as HEAD", async () => {
  const { response, calls } = await run("/a", { method: "HEAD", answer: () => new Response(null, { status: 200, headers: { "Content-Length": "9" } }) });
  assert.equal(calls[0].request.method, "HEAD");
  assert.equal(response.headers.get("content-length"), "9");
});

test("a thrown read is a 502, never a 200", async () => {
  const lines = [];
  const response = await handleFilesProbe(new Request(`${BASE}/a`), async () => { throw new Error("boom"); }, (line) => lines.push(line));
  assert.equal(response.status, 502);
  assert.match(lines[0], /status=502/);
});

test("other methods are refused without a read", async () => {
  const { response, calls } = await run("/a", { method: "POST" });
  assert.equal(response.status, 405);
  assert.equal(calls.length, 0);
});

test("the log line has method, range, cf-worker, status and cache status, and nothing personal", async () => {
  const { lines } = await run("/a", { headers: { Range: "bytes=0-1", "CF-Worker": "elinsoft.co.uk", "User-Agent": "secret-agent", "CF-Connecting-IP": "1.2.3.4" }, answer: () => new Response("z", { status: 206, headers: { "cf-cache-status": "HIT" } }) });
  assert.equal(lines.length, 1);
  assert.equal(lines[0], "files_probe method=GET range=yes cf-worker=elinsoft.co.uk status=206 cf-cache-status=HIT");
  assert.doesNotMatch(lines[0], /secret-agent|1\.2\.3\.4/);
});

test("a replaceable file (cover, page picture, meta.json) never gets the 30-day rule", async () => {
  for (const name of ["/cover.jpg", "/inside-2.jpg", "/meta.json"]) {
    const { calls } = await run(name);
    assert.equal(calls[0].init.cf, undefined, name);
  }
  assert.ok(cacheOptionsFor("/x/story-v36.dino").cf);
});
