// Run: node --test worker/store-notifications-windows.test.mjs (Slice 574: the daily Microsoft Store subscription poll; fetch, KV and the dataset are fakes)
import test from "node:test";
import assert from "node:assert/strict";

import { isStoreCount } from "./events.ts";
import { MAX_POINTS_PER_RUN, MAX_RETRY_WAIT_MS, MAX_ROWS_PER_KEY, MAX_WEIGHT_PER_ROW, WINDOWS_CRON, dedupKeyOf, mergeByKey, pollDay, pollDays, rowToCounts, runWindowsPoll, sourceOf, weightsOf } from "./store-notifications/windows.ts";

const NOW = new Date("2026-12-10T04:17:00Z");
const DAY = "2026-12-07";
const MONTHLY = "uk.sirous.dinoreader.sub.monthly";
const YEARLY = "uk.sirous.dinoreader.sub.yearly";

function kv() {
  const map = new Map();
  return { map, get: async (k) => map.get(k) ?? null, put: async (k, v) => void map.set(k, v) };
}

function envWith(extra = {}) {
  const points = [];
  return { points, MS_STORE_TENANT_ID: "tenant", MS_STORE_CLIENT_ID: "client", MS_STORE_CLIENT_SECRET: "secret", DINO_USAGE: { writeDataPoint: (p) => points.push(p) }, STORE_DEDUP: kv(), ...extra };
}

function api(pages) {
  const calls = [];
  const fetchFn = async (url, init) => {
    calls.push({ url: String(url), method: init?.method });
    if (String(url).includes("oauth2/token")) return Response.json({ access_token: "tok" });
    const index = Number(new URL(url).searchParams.get("page") ?? 0);
    return Response.json({ Value: pages[index], "@nextLink": index + 1 < pages.length ? `${String(url).split("&page=")[0]}&page=${index + 1}` : null });
  };
  return { calls, fetchFn };
}

const row = (extra) => ({ date: `${DAY}T00:00:00`, subscriptionProductName: MONTHLY, market: "GB", newCount: 0, renewCount: 0, ...extra });

test("the poll day is three days before today and the cron is the daily one", () => {
  assert.equal(pollDay(NOW), DAY);
  assert.equal(WINDOWS_CRON, "17 4 * * *");
});

test("a day row maps to paid subscription counts with plan and country", () => {
  const counts = rowToCounts(row({ newCount: 2, renewCount: 1, refundChurnCount: 1, chargebackChurnCount: 1, billingChurnCount: 3 }));
  assert.deepEqual(counts.map((c) => `${c.kind}:${c.count}`), ["subscribed:2", "renewed:1", "refunded:2", "expired:3"]);
  assert.ok(counts.every((c) => c.platform === "windows" && c.offer === "paid" && c.source === "sub_monthly" && c.country === "GB" && c.test === false && c.day === DAY));
  assert.equal(sourceOf({ subscriptionProductName: YEARLY }), "sub_yearly");
  assert.equal(sourceOf({ subscriptionProductName: "other" }), "none");
  assert.equal(rowToCounts(row({ market: "xx", newCount: 1 }))[0].country, "none");
});

test("every count of a Windows row passes the store rule", () => {
  for (const c of rowToCounts(row({ newCount: 1, renewCount: 1, nonRenewalChurnCount: 1, refundChurnCount: 1, otherChurnCount: 1, graceActiveCount: 1 }))) {
    assert.equal(isStoreCount({ name: "store", detail: `${c.platform}.${c.kind}.${c.offer}`, source: c.source, book: c.book }), true, c.kind);
  }
});

test("grace is a stock, never a count", () => {
  assert.deepEqual(rowToCounts(row({ graceActiveCount: 5 })), []);
});

test("a run polls a window of three finished days ending three days ago", () => {
  assert.deepEqual(pollDays(NOW), ["2026-12-07", "2026-12-06", "2026-12-05"]);
});

test("a day whose call failed is picked up by the next run's window", async () => {
  const env = envWith();
  const day1 = row({ newCount: 2 });
  const failing = async (url) => (String(url).includes("oauth2") ? Response.json({ access_token: "t" }) : new Response("", { status: 500 }));
  assert.equal(await runWindowsPoll(env, { fetchFn: failing, now: NOW }), 0);
  const { fetchFn } = api([[day1]]);
  assert.equal(await runWindowsPoll(env, { fetchFn, now: new Date(NOW.getTime() + 86_400_000) }), 2);
});

test("a 429 is retried once after the wait it names, capped", async () => {
  const env = envWith();
  const waits = [];
  let hits = 0;
  const fetchFn = async (url) => {
    if (String(url).includes("oauth2")) return Response.json({ access_token: "t" });
    hits += 1;
    return hits === 1 ? new Response("", { status: 429, headers: { "Retry-After": "60" } }) : Response.json({ Value: [row({ newCount: 1 })], "@nextLink": null });
  };
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW, sleep: async (ms) => void waits.push(ms) }), 1);
  assert.deepEqual(waits, [MAX_RETRY_WAIT_MS]);
});

test("a throwing KV read counts as unseen and a throwing write does not end the run", async () => {
  const env = envWith();
  env.STORE_DEDUP = { get: async () => { throw new Error("kv"); }, put: async () => { throw new Error("kv"); } };
  const { fetchFn } = api([[row({ newCount: 1 }), row({ market: "DE", newCount: 1 })]]);
  const warn = console.warn;
  console.warn = () => {};
  try {
    assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 6); // 2 keys, none remembered, so each of the 3 days writes both
    assert.equal(env.points.length, 6);
  } finally {
    console.warn = warn;
  }
});

test("a run stops at the data point budget and leaves the rest unremembered", async () => {
  const env = envWith();
  const many = Array.from({ length: MAX_POINTS_PER_RUN + 5 }, (_, i) => row({ market: `${String.fromCharCode(65 + (i % 26))}${String.fromCharCode(65 + Math.floor(i / 26))}`, newCount: 1 }));
  const { fetchFn } = api([many]);
  await runWindowsPoll(env, { fetchFn, now: NOW });
  assert.equal(env.points.length, MAX_POINTS_PER_RUN);
  assert.equal(env.STORE_DEDUP.map.size, MAX_POINTS_PER_RUN);
});

test("hitting the page cap is a failed read: nothing of the partial day is remembered", async () => {
  const env = envWith();
  const endless = async (url) => (String(url).includes("oauth2") ? Response.json({ access_token: "t" }) : Response.json({ Value: [row({ newCount: 1 })], "@nextLink": `${String(url).split("&x=")[0]}&x=${Math.random()}` }));
  const warn = console.warn;
  console.warn = () => {};
  try {
    assert.equal(await runWindowsPoll(env, { fetchFn: endless, now: NOW }), 0);
  } finally {
    console.warn = warn;
  }
  assert.equal(env.points.length, 0);
  assert.equal(env.STORE_DEDUP.map.size, 0);
});

test("weights split a count into rows of at most 1000 and cap one key", () => {
  assert.deepEqual(weightsOf(1), [1]);
  assert.deepEqual(weightsOf(2500), [1000, 1000, 500]);
  const capped = weightsOf(10_000_000);
  assert.equal(capped.length, MAX_ROWS_PER_KEY);
  assert.equal(capped.reduce((a, b) => a + b, 0), MAX_ROWS_PER_KEY * MAX_WEIGHT_PER_ROW);
});

test("rows that share a key are summed", () => {
  const merged = mergeByKey([...rowToCounts(row({ market: "", newCount: 1 })), ...rowToCounts(row({ market: "zz", newCount: 2 }))]);
  assert.equal(merged.length, 1);
  assert.equal(merged[0].count, 3);
  assert.equal(dedupKeyOf(merged[0]), `windows:${DAY}:sub_monthly:none:subscribed`);
});

test("the poll writes one weighted row per key, with country and detail, and never a test row", async () => {
  const env = envWith();
  const { calls, fetchFn } = api([[row({ newCount: 3 }), row({ subscriptionProductName: YEARLY, market: "US", renewCount: 1 })]]);
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 4);
  assert.equal(env.points.length, 2);
  assert.ok(env.points.every((p) => p.indexes[0] !== undefined));
  assert.deepEqual(env.points.map((p) => p.blobs.find((b) => b.startsWith("windows."))), ["windows.subscribed.paid", "windows.renewed.paid"]);
  assert.deepEqual(env.points.map((p) => p.doubles[0]), [3, 1]);
  assert.ok(calls.some((c) => c.url.includes(`startDate=${DAY}`) && c.url.includes(`endDate=${DAY}`) && c.method === "GET"));
  assert.deepEqual([...env.STORE_DEDUP.map.keys()].sort(), [`windows:${DAY}:sub_monthly:GB:subscribed`, `windows:${DAY}:sub_yearly:US:renewed`]);
});

test("a re-poll never double counts", async () => {
  const env = envWith();
  const { fetchFn } = api([[row({ newCount: 3 })]]);
  await runWindowsPoll(env, { fetchFn, now: NOW });
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 0);
  assert.equal(env.points.length, 1);
});

test("a re-poll with a larger count writes only the difference, an equal or lower one nothing", async () => {
  const env = envWith();
  const key = `windows:${DAY}:sub_monthly:GB:renewed`;
  await runWindowsPoll(env, { fetchFn: api([[row({ renewCount: 2 })]]).fetchFn, now: NOW });
  assert.equal(env.STORE_DEDUP.map.get(key), "2");
  assert.equal(await runWindowsPoll(env, { fetchFn: api([[row({ renewCount: 5 })]]).fetchFn, now: NOW }), 3);
  assert.deepEqual(env.points.map((p) => p.doubles[0]), [2, 3]);
  assert.equal(env.STORE_DEDUP.map.get(key), "5");
  assert.equal(await runWindowsPoll(env, { fetchFn: api([[row({ renewCount: 5 })]]).fetchFn, now: NOW }), 0);
  assert.equal(await runWindowsPoll(env, { fetchFn: api([[row({ renewCount: 4 })]]).fetchFn, now: NOW }), 0);
  assert.equal(env.points.length, 2);
  assert.equal(env.STORE_DEDUP.map.get(key), "5");
});

test("a row carries the Store day, not the poll date", async () => {
  const env = envWith();
  await runWindowsPoll(env, { fetchFn: api([[row({ newCount: 1 })]]).fetchFn, now: NOW });
  assert.equal(env.points.length, 1);
  assert.ok(env.points[0].blobs.includes(DAY), JSON.stringify(env.points[0].blobs));
  assert.ok(!env.points[0].blobs.includes("2026-12-10"));
});

test("one day that throws does not end the other days", async () => {
  const env = envWith();
  const good = api([[row({ newCount: 1 })]]).fetchFn;
  let dayCalls = 0;
  const fetchFn = async (url, init) => {
    if (!String(url).includes("oauth2/token") && dayCalls++ === 0) throw new Error("network");
    return good(url, init);
  };
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 1);
});

test("paging follows the next link", async () => {
  const env = envWith();
  const { fetchFn } = api([[row({ newCount: 1 })], [row({ market: "DE", newCount: 1 })]]);
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 2);
  assert.equal(env.points.length, 2);
});

test("an unwritable row leaves the key unremembered so it can be retried", async () => {
  const env = envWith({ DINO_USAGE: undefined, DINO_USAGE_BETA: { writeDataPoint() {} } });
  const { fetchFn } = api([[row({ newCount: 1 })]]);
  assert.equal(await runWindowsPoll(env, { fetchFn, now: NOW }), 0);
  assert.equal(env.STORE_DEDUP.map.size, 0);
});

test("missing secrets or bindings, and failing calls, log and return without throwing or leaking", async () => {
  const logs = [];
  const warn = console.warn;
  console.warn = (...args) => logs.push(args.join(" "));
  try {
    const { fetchFn } = api([[row({ newCount: 1 })]]);
    for (const missing of ["MS_STORE_TENANT_ID", "MS_STORE_CLIENT_ID", "MS_STORE_CLIENT_SECRET", "STORE_DEDUP", "DINO_USAGE"]) {
      assert.equal(await runWindowsPoll(envWith({ [missing]: undefined }), { fetchFn, now: NOW }), 0, missing);
    }
    assert.equal(await runWindowsPoll(envWith(), { fetchFn: async () => new Response("secret body", { status: 429 }), now: NOW }), 0);
    assert.equal(await runWindowsPoll(envWith(), { fetchFn: async () => { throw new Error("boom secret"); }, now: NOW }), 0);
    assert.equal(logs.length, 7);
    assert.ok(logs.every((line) => !/secret body|tenant|client|boom/.test(line)));
  } finally {
    console.warn = warn;
  }
});
