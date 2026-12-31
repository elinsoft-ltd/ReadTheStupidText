// Run: node --test worker/events/public-version.test.mjs (Slice 790). Nothing here touches the network: the fetch, the clock and the KV store are fakes.
import test from "node:test";
import assert from "node:assert/strict";

import { handleEvents } from "../events.ts";
import { CACHE_KEY, CACHE_TTL_S, LOOKUP_URL, compareVersions, isAbovePublic, publicVersionLookup, versionOfAnswer } from "./public-version.ts";

const BOOK = "0123456789abcdef0123456789abcdef";
const count = (platform, version) => ({ name: "book_opened", book: BOOK, language: "en", source: "shelf", hasRecording: false, version, platform, day: "2026-12-31", sampleRate: 1 });
const answer = (version) => ({ resultCount: 1, results: [{ version }] });
const device = { osMajor: "27", formFactor: "phone", arch: "arm64", cores: "6-8", ram: "4-8" };

function kv() {
  const keys = new Map();
  return { keys, get: async (k) => keys.get(k)?.value ?? null, put: async (k, value, options) => void keys.set(k, { value, ttl: options.expirationTtl }) };
}

function fakeFetch(respond) {
  const calls = [];
  const fetch = async (url, init) => {
    calls.push({ url, signal: init.signal });
    return respond();
  };
  return { fetch, calls };
}
const json = (body, status = 200) => () => new Response(JSON.stringify(body), { status });

function datasets() {
  const prod = [];
  const beta = [];
  return { prod, beta, DINO_USAGE: { writeDataPoint: (p) => prod.push(p) }, DINO_USAGE_BETA: { writeDataPoint: (p) => beta.push(p) } };
}
const on = async () => true;
const post = (events) => new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device, events }) });
let clock = 1_000_000;
const now = () => clock;

async function run(events, env, lookup) {
  return handleEvents(post(events), env, on, undefined, lookup);
}

test("versions compare number by number", () => {
  assert.equal(compareVersions("1.150.10", "1.150.9"), 1);
  assert.equal(compareVersions("1.150.9", "1.150.10"), -1);
  assert.equal(compareVersions("1.150.6", "1.150.6"), 0);
  assert.equal(compareVersions("1.150", "1.150.0"), 0);
  assert.equal(isAbovePublic("1.150.10", "1.150.9"), true);
  assert.equal(isAbovePublic("1.150.6", "1.150.6"), false);
  assert.equal(isAbovePublic("1.150.5", "1.150.6"), false);
  assert.equal(isAbovePublic("1.150.x", "1.150.6"), false);
});

test("only a resultCount of 1 with a well-formed version is an answer", () => {
  assert.equal(versionOfAnswer(answer("1.150.6")), "1.150.6");
  for (const bad of [null, 5, "x", {}, { resultCount: 0, results: [] }, { resultCount: 2, results: [{ version: "1.2.3" }] }, { resultCount: 1, results: [] }, { resultCount: 1, results: [{ version: "latest" }] }, { resultCount: 1, results: [{ version: 3 }] }, { resultCount: 1, results: "x" }]) {
    assert.equal(versionOfAnswer(bad), null, JSON.stringify(bad));
  }
});

test("an iOS count above the public version goes to beta only, one above or equal to production", async () => {
  const env = { ...datasets(), STORE_DEDUP: kv() };
  const { fetch, calls } = fakeFetch(json(answer("1.150.6")));
  const response = await run([count("ios", "1.150.11"), count("ios", "1.150.6"), count("ios", "1.150.5")], env, { fetch, now });
  assert.equal(response.status, 204);
  assert.equal(env.beta.length, 1);
  assert.equal(env.beta[0].blobs[5], "1.150.11");
  assert.deepEqual(env.prod.map((p) => p.blobs[5]), ["1.150.6", "1.150.5"]);
  assert.equal(calls.length, 1, "several counts in one batch ask once");
  assert.equal(calls[0].url, LOOKUP_URL);
});

test("1.150.10 is above a public 1.150.9", async () => {
  const env = { ...datasets(), STORE_DEDUP: kv() };
  await run([count("ios", "1.150.10")], env, { fetch: fakeFetch(json(answer("1.150.9"))).fetch, now });
  assert.equal(env.beta.length, 1);
  assert.equal(env.prod.length, 0);
});

test("a lookup that fails, times out or answers nonsense counts as production and is never cached", async () => {
  const failures = [
    json({}, 500),
    json({ resultCount: 0, results: [] }),
    json("not an object"),
    () => new Response("<html>", { status: 200 }),
    () => { throw new DOMException("timed out", "TimeoutError"); },
  ];
  for (const failure of failures) {
    const store = kv();
    const env = { ...datasets(), STORE_DEDUP: store };
    const { fetch } = fakeFetch(failure);
    const response = await run([count("ios", "1.150.11"), count("ios", "1.150.12")], env, { fetch, now });
    assert.equal(response.status, 204);
    assert.equal(env.prod.length, 2);
    assert.equal(env.beta.length, 0);
    assert.equal(store.keys.has(CACHE_KEY), false, "a failure is not a version");
  }
});

test("a fetch that never answers in time is cut by the timeout signal", async () => {
  const lookup = publicVersionLookup({ fetch: (_url, init) => new Promise((_, reject) => init.signal.addEventListener("abort", () => reject(init.signal.reason))), now, store: kv() });
  const keepAlive = setInterval(() => {}, 100); // AbortSignal.timeout's timer is unref'd: without this the loop would end first
  try {
    assert.equal(await lookup(), null);
  } finally {
    clearInterval(keepAlive);
  }
});

test("a read version is cached with a TTL above KV's minimum and used without asking again", async () => {
  const store = kv();
  const first = fakeFetch(json(answer("1.150.6")));
  await run([count("ios", "1.150.11")], { ...datasets(), STORE_DEDUP: store }, { fetch: first.fetch, now });
  assert.equal(first.calls.length, 1);
  assert.equal(store.keys.get(CACHE_KEY).ttl, CACHE_TTL_S);
  assert.ok(CACHE_TTL_S >= 60 && CACHE_TTL_S <= 900);
  const second = fakeFetch(json(answer("9.9.9")));
  const env = { ...datasets(), STORE_DEDUP: store };
  clock += 60_000;
  await run([count("ios", "1.150.11")], env, { fetch: second.fetch, now });
  assert.equal(second.calls.length, 0, "the cached version is used");
  assert.equal(env.beta.length, 1);
});

test("an expired cached version is asked for again", async () => {
  const store = kv();
  await run([count("ios", "1.150.11")], { ...datasets(), STORE_DEDUP: store }, { fetch: fakeFetch(json(answer("1.150.6"))).fetch, now });
  clock += CACHE_TTL_S * 1000 + 1;
  const again = fakeFetch(json(answer("1.150.11")));
  const env = { ...datasets(), STORE_DEDUP: store };
  await run([count("ios", "1.150.11")], env, { fetch: again.fetch, now });
  assert.equal(again.calls.length, 1);
  assert.equal(env.prod.length, 1, "the new release is public now");
});

test("android, windows, beta-route and test counts never ask Apple, and neither does a batch with no iOS count", async () => {
  const { fetch, calls } = fakeFetch(json(answer("1.0.1")));
  const env = { ...datasets(), STORE_DEDUP: kv() };
  await run([count("android", "1.200.0"), count("windows", "1.200.0")], env, { fetch, now });
  assert.equal(env.prod.length, 2);
  const betaRoute = new Request("https://dinoreader.sirous.uk/api/events/beta", { method: "POST", body: JSON.stringify({ device, events: [count("ios", "1.200.0")] }) });
  await handleEvents(betaRoute, env, on, undefined, { fetch, now });
  assert.equal(env.beta.length, 1);
  const tester = new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device, tester: true, events: [count("ios", "1.0.0.5")] }) });
  await handleEvents(tester, env, on, undefined, { fetch, now });
  assert.equal(calls.length, 0);
});

test("without a KV store the lookup is never made and the count stays in production", async () => {
  const { fetch, calls } = fakeFetch(json(answer("1.0.1")));
  const env = datasets();
  await run([count("ios", "1.150.11")], env, { fetch, now });
  assert.equal(calls.length, 0);
  assert.equal(env.prod.length, 1);
});

test("a KV store that throws never fails the endpoint", async () => {
  const broken = { get: async () => { throw new Error("kv down"); }, put: async () => { throw new Error("kv down"); } };
  const env = { ...datasets(), STORE_DEDUP: broken };
  const response = await run([count("ios", "1.150.11")], env, { fetch: fakeFetch(json(answer("1.150.6"))).fetch, now });
  assert.equal(response.status, 204);
  assert.equal(env.beta.length, 1, "the lookup still worked without the cache");
});

test("the request carries only the app id", () => {
  const url = new URL(LOOKUP_URL);
  assert.equal(url.host, "itunes.apple.com");
  assert.deepEqual([...url.searchParams.keys()], ["id"]);
  assert.equal(url.searchParams.get("id"), "6825053435");
});
