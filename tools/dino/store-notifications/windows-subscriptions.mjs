// Slice 574 items 1-2 (read side): Dino's Microsoft Store subscription add-on counts from the Partner Center analytics API
// ("Get subscription add-on acquisitions", GET .../v1.0/my/analytics/subscriptions). GET only; the one POST is the Azure AD token request.
//   node tools/dino/store-notifications/windows-subscriptions.mjs [days=7]      (prints one line per day/add-on, never a secret)
// Keys (names only): MS_STORE_TENANT_ID, MS_STORE_CLIENT_ID, MS_STORE_CLIENT_SECRET, read from the environment first, else D:/secrets/dinoreader/secrets.env.
// Daily aggregates only (never per user); the API has no trial-only count, so `newCount` (trials included) is the trial/new figure.
// This file stops at the counts: writing them as `windows.*` `store` rows needs the Worker (Slice 574 resume note).
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";
import { fetchToken } from "../partner-center-read.mjs";

export const DINO_STORE_ID = "9N9VHRLCZXN5";
export const SUBSCRIPTIONS_URL = "https://manage.devcenter.microsoft.com/v1.0/my/analytics/subscriptions";
export const WINDOWS_PLATFORM = "windows";
const DEFAULT_DAYS = 7;
const MS_PER_DAY = 86_400_000;
const ISO_DAY_LENGTH = 10;
const SOURCE_BY_PRODUCT_WORD = { monthly: "sub_monthly", yearly: "sub_yearly" };
const NO_PLAN = "none";
const NO_COUNTRY = "none";

/** The request URL for the day range `[start, end]` (ISO dates), grouped by day, add-on and market. */
export function subscriptionsUrl(start, end, appId = DINO_STORE_ID) {
  // No `skip` and no `top`: the live API answers HTTP 400 "Query option 'Skip' / 'Top' is not allowed" (2026-12-10), so the page size is its default
  // (100) and paging follows `@nextLink` only.
  const query = new URLSearchParams({ applicationId: appId, startDate: start, endDate: end, aggregationLevel: "day", groupby: "date,subscriptionProductName,market" });
  return `${SUBSCRIPTIONS_URL}?${query}`;
}

/** The ISO day range of the last `days` finished days (yesterday back), today excluded because a day is only complete after it ends. */
export function dayRange(days = DEFAULT_DAYS, now = new Date()) {
  const iso = (offset) => new Date(now.getTime() - offset * MS_PER_DAY).toISOString().slice(0, ISO_DAY_LENGTH);
  return { start: iso(days), end: iso(1) };
}

/** Every page of rows for the range (GET only; `@nextLink` is followed). */
export async function readSubscriptionRows(fetchImpl, token, range, appId = DINO_STORE_ID) {
  const rows = [];
  let url = subscriptionsUrl(range.start, range.end, appId);
  while (url) {
    const response = await fetchImpl(url, { method: "GET", headers: { Authorization: `Bearer ${token}` } });
    if (!response.ok) throw new Error(`GET subscriptions failed: HTTP ${response.status} ${String(await response.text()).replace(/\s+/g, " ").slice(0, 300)}`);
    const body = await response.json();
    rows.push(...(body.Value ?? []));
    url = body["@nextLink"] || undefined;
  }
  return rows;
}

// Same rule as numberOf in worker/store-notifications/windows.ts (finite, above 0, floored): keep the two in sync.
const numberOf = (value) => (typeof value === "number" && Number.isFinite(value) && value > 0 ? Math.floor(value) : 0);

/** The plan source of a row: the add-on name ends in monthly or yearly (`uk.sirous.dinoreader.sub.monthly`), else `none`. */
export function sourceOf(row) {
  const word = String(row.subscriptionProductName ?? "").toLowerCase().split(/[.\s_-]+/).find((part) => part in SOURCE_BY_PRODUCT_WORD);
  return word ? SOURCE_BY_PRODUCT_WORD[word] : NO_PLAN;
}

/** Pure: one API row to the counts it holds, in the shape of the Apple/Google `store` rows (`kind` from STORE_SUBSCRIPTION_KINDS, daily `count` each). */
export function rowToCounts(row) {
  const base = { platform: WINDOWS_PLATFORM, day: String(row.date ?? "").slice(0, ISO_DAY_LENGTH), source: sourceOf(row), country: /^[A-Z]{2}$/.test(row.market ?? "") ? row.market : NO_COUNTRY, test: false };
  const kinds = [
    ["subscribed", "paid", numberOf(row.newCount)], // trials included: the API does not split them out
    ["renewed", "paid", numberOf(row.renewCount)],
    ["cancelled", "paid", numberOf(row.nonRenewalChurnCount)],
    ["refunded", "paid", numberOf(row.refundChurnCount) + numberOf(row.chargebackChurnCount)],
    ["expired", "paid", numberOf(row.billingChurnCount) + numberOf(row.earlyChurnCount) + numberOf(row.otherChurnCount)],
    // no `grace`: graceActiveCount is a stock (subscriptions in grace today), not a daily event
  ];
  return kinds.filter(([, , count]) => count > 0).map(([kind, offer, count]) => ({ ...base, kind, offer, count }));
}

export const rowsToCounts = (rows) => rows.flatMap(rowToCounts);

const unquote = (value) => value.trim().replace(/^["']|["']$/g, "");

function readEnvFile(path) {
  if (!existsSync(path)) return {};
  const pairs = readFileSync(path, "utf8").split(/\r?\n/).filter((line) => /^[A-Z0-9_]+=/.test(line));
  return Object.fromEntries(pairs.map((line) => [line.slice(0, line.indexOf("=")), unquote(line.slice(line.indexOf("=") + 1))]));
}

/** Key names from the environment first, then the secrets store; returns the token request's variables, and `missing` names (never values). */
export function loadKeys(env = process.env, root = env.SECRETS_ROOT ?? "D:/secrets") {
  const file = readEnvFile(join(root, "dinoreader/secrets.env"));
  const pick = (name) => env[name] || file[name];
  const keys = { AZURE_AD_TENANT_ID: pick("MS_STORE_TENANT_ID"), AZURE_AD_APPLICATION_CLIENT_ID: pick("MS_STORE_CLIENT_ID"), AZURE_AD_APPLICATION_SECRET: pick("MS_STORE_CLIENT_SECRET") };
  const missing = ["MS_STORE_TENANT_ID", "MS_STORE_CLIENT_ID", "MS_STORE_CLIENT_SECRET"].filter((name) => !pick(name));
  return { keys, missing };
}

export async function main(argv, deps = {}, out = console.log) {
  const fetchImpl = deps.fetchImpl ?? fetch;
  const { keys, missing } = loadKeys(deps.env, deps.root);
  if (missing.length > 0) { out(`missing key names: ${missing.join(", ")}`); return 1; }
  const days = Number(argv[0]) > 0 ? Number(argv[0]) : DEFAULT_DAYS;
  const range = dayRange(days, deps.now);
  const rows = await readSubscriptionRows(fetchImpl, await fetchToken(fetchImpl, keys), range);
  const counts = rowsToCounts(rows);
  out(`windows subscriptions ${range.start}..${range.end}: ${rows.length} rows, ${counts.length} counts`);
  for (const c of counts) out(`${c.day} ${c.source} ${c.country} ${c.platform}.${c.kind}.${c.offer} x${c.count}`);
  return 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main(process.argv.slice(2)).then((code) => process.exit(code), (error) => { console.error(error.message); process.exit(1); });
}
