// Run: node --test worker/apple-ads-source.test.mjs (Slice 756 part B: the Worker asks Apple's AdServices whether an iPhone install came from an Apple ad)
import test from "node:test";
import assert from "node:assert/strict";

import { APPLE_ADS_PATH, APPLE_ADS_URL, MAX_ATTEMPTS, MAX_TOKEN_BYTES, RETRY_MILLISECONDS, handleAppleAdsSource, isAppleAdsPath } from "./apple-ads-source.ts";

const TOKEN = "AbCd1234+/==";

function post(body, method = "POST") {
  return new Request(`https://dinoreader.sirous.uk${APPLE_ADS_PATH}`, { method, body: method === "POST" ? body : undefined });
}

function apple(...answers) {
  const calls = [];
  const sleeps = [];
  const fetcher = async (input, init) => {
    calls.push({ input, init });
    const next = answers[Math.min(calls.length - 1, answers.length - 1)];
    if (next instanceof Error) throw next;
    return next;
  };
  return { calls, sleeps, deps: { fetcher, sleep: async (ms) => { sleeps.push(ms); }, limiter: { limit: async () => ({ success: true }) } } };
}

test("a client over the rate limit, or a Worker with no limiter binding, gets 429 and Apple is never asked", async () => {
  const keys = [];
  const over = apple(json(200, { attribution: true }));
  over.deps.limiter = { limit: async ({ key }) => (keys.push(key), { success: false }) };
  assert.equal((await handleAppleAdsSource(post(TOKEN), over.deps)).status, 429);
  const none = apple(json(200, { attribution: true }));
  delete none.deps.limiter;
  assert.equal((await handleAppleAdsSource(post(TOKEN), none.deps)).status, 429);
  assert.equal(over.calls.length + none.calls.length, 0);
  assert.deepEqual(keys, ["unknown"]);
});

const json = (status, body) => new Response(JSON.stringify(body), { status });

test("the path is the one route", () => {
  assert.equal(isAppleAdsPath(APPLE_ADS_PATH), true);
  assert.equal(isAppleAdsPath("/api/apple-ads-source/x"), false);
});

test("attribution true is apple-ads, false is organic, and the token goes to Apple as text/plain", async () => {
  for (const [attribution, source] of [[true, "apple-ads"], [false, "organic"]]) {
    const { calls, deps } = apple(json(200, { attribution, orgId: 1, campaignId: 2 }));
    const answer = await handleAppleAdsSource(post(TOKEN), deps);
    assert.equal(answer.status, 200);
    assert.deepEqual(await answer.json(), { source });
    assert.equal(calls[0].input, APPLE_ADS_URL);
    assert.equal(calls[0].init.body, TOKEN);
    assert.equal(calls[0].init.headers["Content-Type"], "text/plain");
  }
});

test("the answer holds nothing of Apple's reply but the one word", async () => {
  const { deps } = apple(json(200, { attribution: true, orgId: 40669820, campaignId: 542370539, clickDate: "2026-12-01" }));
  const text = await (await handleAppleAdsSource(post(TOKEN), deps)).text();
  assert.equal(text, '{"source":"apple-ads"}');
});

test("a 404 is retried every 5 seconds, three attempts at most", async () => {
  const { calls, sleeps, deps } = apple(new Response(null, { status: 404 }), new Response(null, { status: 404 }), json(200, { attribution: false }));
  const answer = await handleAppleAdsSource(post(TOKEN), deps);
  assert.equal(answer.status, 200);
  assert.equal(calls.length, 3);
  assert.deepEqual(sleeps, [RETRY_MILLISECONDS, RETRY_MILLISECONDS]);
  assert.equal(MAX_ATTEMPTS, 3);
});

test("a 404 three times is answered 404 with no body (Apple's answer, not a server fault)", async () => {
  const { calls, deps } = apple(new Response(null, { status: 404 }));
  const answer = await handleAppleAdsSource(post(TOKEN), deps);
  assert.equal(answer.status, 404);
  assert.equal(calls.length, 3);
  assert.equal(await answer.text(), "");
});

test("a refusal (400, 500) is an error status after one call", async () => {
  for (const status of [400, 500, 403]) {
    const { calls, deps } = apple(new Response(null, { status }));
    assert.equal((await handleAppleAdsSource(post(TOKEN), deps)).status, 502);
    assert.equal(calls.length, 1);
  }
});

test("a slow or failing Apple is an error status, and the call carries a time limit", async () => {
  const { calls, deps } = apple(new DOMException("timed out", "TimeoutError"));
  assert.equal((await handleAppleAdsSource(post(TOKEN), deps)).status, 502);
  assert.ok(calls[0].init.signal instanceof AbortSignal);
});

test("an answer that is not attribution true or false is an error status", async () => {
  for (const body of [{}, { attribution: "yes" }, null, []]) {
    const { deps } = apple(json(200, body));
    assert.equal((await handleAppleAdsSource(post(TOKEN), deps)).status, 502);
  }
  const { deps } = apple(new Response("not json", { status: 200 }));
  assert.equal((await handleAppleAdsSource(post(TOKEN), deps)).status, 502);
});

test("only POST, and a body that is empty, oversized or not token-shaped never reaches Apple", async () => {
  const none = apple(json(200, { attribution: true }));
  assert.equal((await handleAppleAdsSource(post("", "GET"), none.deps)).status, 405);
  assert.equal((await handleAppleAdsSource(post(""), none.deps)).status, 400);
  assert.equal((await handleAppleAdsSource(post("not a token!"), none.deps)).status, 400);
  assert.equal((await handleAppleAdsSource(post("a".repeat(MAX_TOKEN_BYTES + 1)), none.deps)).status, 413);
  assert.equal(none.calls.length, 0);
});

test("nothing of the token or Apple's reply is logged", async () => {
  const seen = [];
  const originals = {};
  for (const name of ["log", "warn", "error", "info", "debug"]) {
    originals[name] = console[name];
    console[name] = (...args) => seen.push(args.join(" "));
  }
  try {
    const { deps } = apple(json(200, { attribution: true, campaignId: 4242 }), new Error("boom"));
    await handleAppleAdsSource(post(TOKEN), deps);
    await handleAppleAdsSource(post(TOKEN), apple(new Error(`failed for ${TOKEN}`)).deps);
  } finally {
    Object.assign(console, originals);
  }
  assert.deepEqual(seen, []);
});

test("a 404 then a thrown fetch stays 502", async () => {
  const { deps } = apple(new Response(null, { status: 404 }), new Error("network"));
  assert.equal((await handleAppleAdsSource(post(TOKEN), deps)).status, 502);
});
