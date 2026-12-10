// Run: node --test "tools/dino/store-notifications/*.test.mjs" (Slice 574: fetch is mocked, nothing leaves the machine.)
import test from "node:test";
import assert from "node:assert/strict";
import { dayRange, loadKeys, main, readSubscriptionRows, rowToCounts, sourceOf, subscriptionsUrl } from "./windows-subscriptions.mjs";

const json = (body, status = 200) => ({ ok: status < 300, status, json: async () => body, text: async () => JSON.stringify(body) });
const row = { date: "2026-12-08", subscriptionProductName: "uk.sirous.dinoreader.sub.yearly", market: "GB", newCount: 3, renewCount: 0, nonRenewalChurnCount: 1, refundChurnCount: 1, chargebackChurnCount: 1, earlyChurnCount: 2, billingChurnCount: 0, otherChurnCount: 0, graceActiveCount: 0 };

test("the URL asks for one range grouped by day, add-on and market", () => {
  const url = new URL(subscriptionsUrl("2026-12-01", "2026-12-08"));
  assert.equal(url.searchParams.get("applicationId"), "9N9VHRLCZXN5");
  assert.equal(url.searchParams.get("groupby"), "date,subscriptionProductName,market");
  assert.equal(url.searchParams.get("aggregationLevel"), "day");
});

test("the range ends yesterday", () => {
  assert.deepEqual(dayRange(7, new Date("2026-12-10T05:00:00Z")), { start: "2026-12-03", end: "2026-12-09" });
});

test("a row becomes one count per non-zero kind, folding refund and chargeback", () => {
  const counts = rowToCounts(row);
  assert.deepEqual(counts.map((c) => [c.kind, c.count]), [["subscribed", 3], ["cancelled", 1], ["refunded", 2], ["expired", 2]]);
  assert.ok(counts.every((c) => c.platform === "windows" && c.source === "sub_yearly" && c.country === "GB" && c.day === "2026-12-08" && c.test === false));
});

test("grace is a stock, not an event, so it is never a count", () => {
  assert.deepEqual(rowToCounts({ date: "2026-12-08", market: "GB", graceActiveCount: 4 }), []);
});

test("an unknown add-on or market falls to none, an empty row to no counts", () => {
  assert.equal(sourceOf({ subscriptionProductName: "something" }), "none");
  assert.equal(rowToCounts({ date: "2026-12-08", market: "" })[0], undefined);
  assert.equal(rowToCounts({ date: "2026-12-08", market: "", newCount: 1 })[0].country, "none");
});

test("every page is read, and a failed read throws", async () => {
  const urls = [];
  const pages = [json({ Value: [row], "@nextLink": "https://next/page" }), json({ Value: [row], "@nextLink": null })];
  const rows = await readSubscriptionRows(async (url) => { urls.push(url); return pages.shift(); }, "t", { start: "a", end: "b" });
  assert.equal(rows.length, 2);
  assert.equal(urls[1], "https://next/page");
  await assert.rejects(readSubscriptionRows(async () => json({}, 403), "t", { start: "a", end: "b" }), /HTTP 403/);
});

test("missing key names are named, never values", () => {
  const { missing } = loadKeys({ MS_STORE_TENANT_ID: "x" }, "Z:/no-such-root");
  assert.deepEqual(missing, ["MS_STORE_CLIENT_ID", "MS_STORE_CLIENT_SECRET"]);
});

test("main prints the counts from a mocked token and API", async () => {
  const lines = [];
  const env = { MS_STORE_TENANT_ID: "t", MS_STORE_CLIENT_ID: "c", MS_STORE_CLIENT_SECRET: "s" };
  const fetchImpl = async (url) => (String(url).includes("login.microsoftonline.com") ? json({ access_token: "tok" }) : json({ Value: [row] }));
  const code = await main(["7"], { fetchImpl, env, root: "Z:/no-such-root", now: new Date("2026-12-10T05:00:00Z") }, (l) => lines.push(l));
  assert.equal(code, 0);
  assert.ok(lines[0].includes("1 rows, 4 counts"));
  assert.ok(lines.some((l) => l.includes("windows.subscribed.paid x3")));
});
