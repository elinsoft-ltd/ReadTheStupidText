// Run: node --test worker/files-gate.test.mjs (Slice 806 B1: files.elinsoft.co.uk answers only for a listed free book; anything else is a 404 at once, a failed lookup a 503).
import test from "node:test";
import assert from "node:assert/strict";

import { FILES_HOST, cacheOptionsFor, handleFilesGate, publicTarget } from "./files-gate.ts";
import { FREE_FILES_TTL_BY_STATUS } from "./stories.ts";
import { withAccess, withdrawnMetaText } from "../.github/scripts/publish-store-books.mjs";

const ID = "bee62232085d4c1ab50cdf574530f473";
const OTHER = "0123456789abcdef0123456789abcdef";
const BASE = `https://${FILES_HOST}/dinoreader/stories`;
const goodMeta = (extra = {}) => ({ schemaVersion: 1, title: "A book", language: "en", version: 3, ...extra });

/** The private bucket with the given metas by id; `failing` makes every read throw. */
function bucketOf(metas, { failing = false, text = {} } = {}) {
  const reads = [];
  return {
    reads,
    get: async (key) => {
      reads.push(key);
      if (failing) throw new Error("R2 down");
      const id = /stories\/([0-9a-f]{32})\/meta\.json$/.exec(key)?.[1];
      if (id !== undefined && text[id] !== undefined) return { json: async () => JSON.parse(text[id]) };
      return id !== undefined && metas[id] !== undefined ? { json: async () => metas[id] } : null;
    },
  };
}

async function run(path, { metas = { [ID]: goodMeta() }, method = "GET", headers = {}, answer = () => new Response("file", { status: 200 }), failing = false, text = {} } = {}) {
  const calls = [];
  const lines = [];
  const bucket = bucketOf(metas, { failing, text });
  const fetcher = async (request, init) => {
    calls.push({ request, init });
    return answer(request);
  };
  const response = await handleFilesGate(new Request(`${BASE}${path}`, { method, headers }), { DOWNLOADS: bucket }, fetcher, (line) => lines.push(line));
  return { response, calls, lines, bucket };
}

test("a free listed book's package is read from the bucket with the free-files cache rule", async () => {
  const { response, calls } = await run(`/${ID}/story-v3.dino`, { answer: () => new Response("book", { status: 200, headers: { ETag: '"e1"' } }) });
  assert.equal(response.status, 200);
  assert.equal(await response.text(), "book");
  assert.equal(response.headers.get("etag"), '"e1"');
  assert.equal(calls.length, 1);
  assert.equal(calls[0].request.url, `${BASE}/${ID}/story-v3.dino`);
  assert.deepEqual(calls[0].init.cf, { cacheEverything: true, cacheTtlByStatus: FREE_FILES_TTL_BY_STATUS });
});

test("every kind of file the publisher copies to the public bucket stays served for a free book", async () => {
  for (const name of ["story-v3.dino", "story-v3.hd.dino", "story-v3.quick.dino", "audio-fa-v2.zip", "audio-zh-hans-v1.zip", "cover.jpg", "inside-1.jpg", "inside-3.jpg"]) {
    const { response, calls } = await run(`/${ID}/${name}`);
    assert.equal(response.status, 200, name);
    assert.equal(calls.length, 1, name);
  }
});

test("the cover and the inside pictures never get the 30-day rule", () => {
  assert.deepEqual(cacheOptionsFor("cover.jpg"), {});
  assert.deepEqual(cacheOptionsFor("inside-2.jpg"), {});
  assert.ok(cacheOptionsFor("story-v1.dino").cf);
});

test("a meta.json with no access field is free, as the Worker reads it", async () => {
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ access: undefined }) } })).response.status, 200);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ access: null }) } })).response.status, 200);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ access: "free" }) } })).response.status, 200);
});

test("a paid book is a 404 at once, with no read of the bucket's file", async () => {
  const { response, calls } = await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ access: "paid" }) } });
  assert.equal(response.status, 404);
  assert.equal(response.headers.get("cache-control"), "no-store");
  assert.equal(calls.length, 0);
});

test("any access value but free is paid: a wrong spelling, a number, an empty text", async () => {
  for (const access of ["Free", "PAID", "", 1, true, {}, []]) {
    const { response, calls } = await run(`/${ID}/audio-en-v1.zip`, { metas: { [ID]: goodMeta({ access }) } });
    assert.equal(response.status, 404, JSON.stringify(access));
    assert.equal(calls.length, 0);
  }
});

test("a withdrawn book is a 404, whatever the value of the mark, even when free", async () => {
  for (const withdrawn of [true, "yes", 1, "false", "2027-01-02T00:00:00Z"]) {
    const { response, calls } = await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ withdrawn }) } });
    assert.equal(response.status, 404, JSON.stringify(withdrawn));
    assert.equal(calls.length, 0);
  }
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ withdrawn: false }) } })).response.status, 200);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: goodMeta({ withdrawn: null }) } })).response.status, 200);
});

test("an unknown book (no meta.json) and an unreadable meta.json are a 404", async () => {
  assert.equal((await run(`/${OTHER}/story-v3.dino`)).response.status, 404);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: {}, text: { [ID]: "not json" } })).response.status, 404);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: { title: "no schema" } } })).response.status, 404);
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: [] } })).response.status, 404);
});

test("a book that changed from free to paid is blocked on the very next request", async () => {
  const metas = { [ID]: goodMeta() };
  const bucket = bucketOf(metas);
  const fetcher = async () => new Response("file");
  const ask = () => handleFilesGate(new Request(`${BASE}/${ID}/story-v3.dino`), { DOWNLOADS: bucket }, fetcher, () => {});
  assert.equal((await ask()).status, 200);
  metas[ID] = goodMeta({ access: "paid" });
  assert.equal((await ask()).status, 404);
  metas[ID] = goodMeta({ withdrawn: true });
  assert.equal((await ask()).status, 404);
  metas[ID] = goodMeta();
  assert.equal((await ask()).status, 200, "a book that comes back is served again");
});

test("Slice 806 B3: the public copy the publisher leaves behind stays closed: the meta.json it writes for a withdrawn book and for a free book that turned paid both give a 404", async () => {
  const free = JSON.stringify(goodMeta({ access: "free" }));
  const leftover = () => new Response("the old public file", { status: 200 });
  assert.equal((await run(`/${ID}/story-v3.dino`, { metas: { [ID]: JSON.parse(free) }, answer: leftover })).response.status, 200, "open while it is free");
  for (const text of [withdrawnMetaText(free), withAccess(free, { access: "paid" })]) {
    for (const name of ["story-v3.dino", "story-v2.dino", "audio-en-v1.zip", "cover.jpg"]) {
      const { response, calls } = await run(`/${ID}/${name}`, { metas: { [ID]: JSON.parse(text) }, answer: leftover });
      assert.equal(response.status, 404, name);
      assert.equal(calls.length, 0, name);
    }
  }
});

test("a resumed download: Range is forwarded, 206 and Content-Range come back", async () => {
  const { response, calls } = await run(`/${ID}/story-v3.dino`, {
    headers: { Range: "bytes=100-199", "If-Range": '"e1"' },
    answer: () => new Response("ab", { status: 206, headers: { "Content-Range": "bytes 100-199/3627047" } }),
  });
  assert.equal(calls[0].request.headers.get("range"), "bytes=100-199");
  assert.equal(calls[0].request.headers.get("if-range"), '"e1"');
  assert.equal(response.status, 206);
  assert.equal(response.headers.get("content-range"), "bytes 100-199/3627047");
});

test("a resumed download of a paid or withdrawn book is a 404, not a 206", async () => {
  const headers = { Range: "bytes=100-199" };
  assert.equal((await run(`/${ID}/story-v3.dino`, { headers, metas: { [ID]: goodMeta({ access: "paid" }) } })).response.status, 404);
  assert.equal((await run(`/${ID}/story-v3.dino`, { headers, metas: { [ID]: goodMeta({ withdrawn: true }) } })).response.status, 404);
});

test("HEAD is gated like GET and passed on as HEAD", async () => {
  const open = await run(`/${ID}/story-v3.dino`, { method: "HEAD", answer: () => new Response(null, { status: 200, headers: { "Content-Length": "9" } }) });
  assert.equal(open.calls[0].request.method, "HEAD");
  assert.equal(open.response.status, 200);
  const closed = await run(`/${ID}/story-v3.dino`, { method: "HEAD", metas: { [ID]: goodMeta({ access: "paid" }) } });
  assert.equal(closed.response.status, 404);
  assert.equal(closed.calls.length, 0);
});

test("304 and the bucket's own 404 arrive unchanged", async () => {
  assert.equal((await run(`/${ID}/story-v3.dino`, { answer: () => new Response(null, { status: 304 }) })).response.status, 304);
  assert.equal((await run(`/${ID}/story-v9.dino`, { answer: () => new Response("no", { status: 404 }) })).response.status, 404);
});

test("a failed lookup fails closed: 503, no file, for a free book too", async () => {
  const { response, calls, lines } = await run(`/${ID}/story-v3.dino`, { failing: true });
  assert.equal(response.status, 503);
  assert.equal(response.headers.get("cache-control"), "no-store");
  assert.equal(calls.length, 0);
  assert.match(lines[0], /verdict=lookup-failed status=503/);
});

test("no DOWNLOADS binding is a 503, never a file", async () => {
  const calls = [];
  const response = await handleFilesGate(new Request(`${BASE}/${ID}/story-v3.dino`), {}, async (request) => (calls.push(request), new Response("file")), () => {});
  assert.equal(response.status, 503);
  assert.equal(calls.length, 0);
});

test("a failed read from the bucket is a 502, not another copy", async () => {
  const { response } = await run(`/${ID}/story-v3.dino`, { answer: () => { throw new Error("boom"); } });
  assert.equal(response.status, 502);
});

test("names the public bucket must never serve are a 404 with no lookup", async () => {
  for (const name of ["meta.json", "edition-20270101T000000Z.json", "listen-en-v1.m4a", "preview-v3.dino", "preview-audio-en-v1.zip", "story-v3.dino.bak", "story-v.dino", "audio-en-v1.zip.txt", "inside-0.jpg", "inside-10.jpg", "cover.png", "book.json", ".env"]) {
    const { response, calls, bucket } = await run(`/${ID}/${name}`);
    assert.equal(response.status, 404, name);
    assert.equal(calls.length, 0, name);
    assert.equal(bucket.reads.length, 0, name);
  }
});

test("odd and encoded paths are a 404 and never reach another book's key", async () => {
  const metas = { [ID]: goodMeta(), [OTHER]: goodMeta({ access: "paid" }) };
  const paths = [
    `/${ID}/%2e%2e/${OTHER}/story-v3.dino`,
    `/${ID}/..%2f${OTHER}%2fstory-v3.dino`,
    `/${ID}%2f..%2f${OTHER}/story-v3.dino`,
    `/${ID}/story-v3%2edino`,
    `/${ID}/story%2dv3.dino`,
    `/${ID}//story-v3.dino`,
    `//${ID}/story-v3.dino`,
    `/${ID}/story-v3.dino/`,
    `/${ID}/story-v3.dino%00`,
    `/${ID}/story-v3.dino%0a`,
    `/${ID.toUpperCase()}/story-v3.dino`,
    `/${ID.slice(1)}/story-v3.dino`,
    `/${ID}0/story-v3.dino`,
    `/${ID}/`,
    `/${ID}`,
    `/`,
    `/..`,
  ];
  for (const path of paths) {
    const { response, calls } = await run(path, { metas });
    assert.ok(response.status === 404, `${path} gave ${response.status}`);
    assert.equal(calls.length, 0, path);
  }
});

test("dot segments that the URL parser resolves end on the asked book's own check", async () => {
  // `/<free>/../<paid>/story-v3.dino` is normalised to the paid book's path before the Worker sees it, and the paid book is refused
  const metas = { [ID]: goodMeta(), [OTHER]: goodMeta({ access: "paid" }) };
  const { response, calls } = await run(`/${ID}/../${OTHER}/story-v3.dino`, { metas });
  assert.equal(response.status, 404);
  assert.equal(calls.length, 0);
});

test("the request sent on has no query and the checked key only", async () => {
  const { calls } = await run(`/${ID}/story-v3.dino?x=1&y=%00#frag`);
  assert.equal(calls[0].request.url, `${BASE}/${ID}/story-v3.dino`);
});

test("another host's path shape is not special: a path outside the stories folder is a 404", async () => {
  for (const path of ["/robots.txt", "/dinoreader/config.json", "/dinoreader/crashes/x.json", "/dinoreader/book-list/list-v1.json", "/readthestupidtext/config.json"]) {
    const response = await handleFilesGate(new Request(`https://${FILES_HOST}${path}`), { DOWNLOADS: bucketOf({}) }, async () => new Response("file"), () => {});
    assert.equal(response.status, 404, path);
  }
});

test("other methods are 405 with Allow, and read nothing", async () => {
  for (const method of ["POST", "PUT", "DELETE", "PATCH"]) {
    const { response, calls, bucket } = await run(`/${ID}/story-v3.dino`, { method, headers: { "Content-Type": "text/plain" } });
    assert.equal(response.status, 405, method);
    assert.equal(response.headers.get("allow"), "GET, HEAD");
    assert.equal(calls.length + bucket.reads.length, 0);
  }
});

test("one log line per request with no id, address or agent", async () => {
  const { lines } = await run(`/${ID}/story-v3.dino`, { headers: { "User-Agent": "secret-agent" } });
  assert.equal(lines.length, 1);
  assert.equal(lines[0], "files_gate method=GET verdict=open status=200 range=no");
  assert.doesNotMatch(lines[0], new RegExp(ID));
});

test("publicTarget reads only the exact shape", () => {
  assert.deepEqual(publicTarget(`/dinoreader/stories/${ID}/cover.jpg`), { id: ID, file: "cover.jpg" });
  assert.equal(publicTarget(`/dinoreader/stories/${ID}/sub/cover.jpg`), null);
  assert.equal(publicTarget(`/x/dinoreader/stories/${ID}/cover.jpg`), null);
});
