// Slice 574 item 2: Dino's Windows (Microsoft Store) subscription counts. The Store has no push notification, only daily aggregates from the Partner Center
// analytics API, so a daily cron (`WINDOWS_CRON`, dispatched from worker/index.ts `scheduled`) reads ONE finished day and writes the same `store` rows the Apple and
// Google notifications write, with platform `windows` and offer `paid` only (no trial or code: the API has no trial-only count; `newCount` includes trials).
// GET only (the one POST is the Azure AD token request). The port of tools/dino/store-notifications/windows-subscriptions.mjs, which stays for manual reads.
// Never throws and logs no secret or id: missing secrets or bindings, a failed call or a dropped row is a logged line and the run ends (fail open).
import type { StoreNotificationsEnv } from "./handler.ts";
import { writeWeightedCount } from "./handler.ts";
import { markCount, rememberedCount } from "./dedup.ts";
import type { StoreCount } from "./types.ts";

/** The daily trigger (wrangler `triggers.crons`, both configs); `scheduled` compares `controller.cron` with it character for character. */
export const WINDOWS_CRON = "17 4 * * *";
export const DINO_STORE_ID = "9N9VHRLCZXN5";
export const SUBSCRIPTIONS_URL = "https://manage.devcenter.microsoft.com/v1.0/my/analytics/subscriptions";
const TOKEN_HOST = "https://login.microsoftonline.com/";
const TOKEN_RESOURCE = "https://manage.devcenter.microsoft.com";
export const WINDOWS_PLATFORM = "windows";
const PAID = "paid";
const NO_PLAN = "none";
const NO_COUNTRY = "none";
const MS_PER_DAY = 86_400_000;
const ISO_DAY_LENGTH = 10;
/** The delay is unmeasured (the live API held no rows on 2026-12-10), so the polled day is this many days before today (a lag margin). */
export const POLL_LAG_DAYS = 3;
/** Each run polls this many finished days, the newest `POLL_LAG_DAYS` ago: a failed call or a late Store day is picked up by the next runs (dedup keys skip what was written). */
export const POLL_WINDOW_DAYS = 3;
/** Analytics Engine takes at most 250 writeDataPoint calls per invocation; a run stops at this many and leaves the rest unremembered for the next run. */
export const MAX_POINTS_PER_RUN = 200;
/** A 429 is retried once after the wait the API names (Retry-After seconds), capped. */
export const MAX_RETRY_WAIT_MS = 4000;
const DEFAULT_RETRY_WAIT_MS = 1000;
const TOO_MANY_REQUESTS = 429;
/** One row carries a weight of 1 / sampleRate and the Worker's rows allow a sampleRate down to 0.001 (MIN_SAMPLE_RATE), so one row stands for at most this many counts. */
export const MAX_WEIGHT_PER_ROW = 1000;
/** A hard cap per key (day, plan, country, kind): at most this many rows, so one key counts at most MAX_ROWS_PER_KEY * MAX_WEIGHT_PER_ROW (100,000) and a bad API answer cannot flood the dataset. */
export const MAX_ROWS_PER_KEY = 100;
const MAX_PAGES = 50;
const PLAN_BY_WORD: Readonly<Record<string, string>> = { monthly: "sub_monthly", yearly: "sub_yearly" };

export interface WindowsEnv extends StoreNotificationsEnv {
  readonly MS_STORE_TENANT_ID?: string;
  readonly MS_STORE_CLIENT_ID?: string;
  readonly MS_STORE_CLIENT_SECRET?: string;
}

export interface WindowsDeps {
  readonly fetchFn?: typeof fetch;
  readonly now?: Date;
  readonly sleep?: (ms: number) => Promise<void>;
}

/** One day/add-on/market row of the API (only the fields used). */
interface ApiRow {
  readonly date?: string;
  readonly subscriptionProductName?: string;
  readonly market?: string;
  readonly [field: string]: unknown;
}

export interface WindowsCount extends StoreCount {
  readonly day: string;
  readonly count: number;
}

/** The ISO day `POLL_LAG_DAYS` before `now` (UTC). */
export const pollDay = (now: Date): string => new Date(now.getTime() - POLL_LAG_DAYS * MS_PER_DAY).toISOString().slice(0, ISO_DAY_LENGTH);

/** The days one run polls, newest first: `POLL_WINDOW_DAYS` days ending `POLL_LAG_DAYS` before `now`. */
export const pollDays = (now: Date): string[] =>
  Array.from({ length: POLL_WINDOW_DAYS }, (_, i) => new Date(now.getTime() - (POLL_LAG_DAYS + i) * MS_PER_DAY).toISOString().slice(0, ISO_DAY_LENGTH));

/** The request URL for one day, grouped by day, add-on and market (no `skip` or `top`: the live API refuses them, paging follows `@nextLink`). */
export function subscriptionsUrl(day: string): string {
  const query = new URLSearchParams({ applicationId: DINO_STORE_ID, startDate: day, endDate: day, aggregationLevel: "day", groupby: "date,subscriptionProductName,market" });
  return `${SUBSCRIPTIONS_URL}?${query}`;
}

const numberOf = (value: unknown): number => (typeof value === "number" && Number.isFinite(value) && value > 0 ? Math.floor(value) : 0);

/** The plan source of a row: the add-on name ends in monthly or yearly (`uk.sirous.dinoreader.sub.monthly`), else `none`. */
export function sourceOf(row: ApiRow): string {
  const word = String(row.subscriptionProductName ?? "").toLowerCase().split(/[.\s_-]+/).find((part) => part in PLAN_BY_WORD);
  return word === undefined ? NO_PLAN : (PLAN_BY_WORD[word] ?? NO_PLAN);
}

/** Pure: one API row to the counts it holds (kinds from STORE_SUBSCRIPTION_KINDS, offer `paid`, a daily `count` each; zero counts are dropped). */
export function rowToCounts(row: ApiRow): WindowsCount[] {
  const market = typeof row.market === "string" ? row.market : "";
  const base = { platform: WINDOWS_PLATFORM, day: String(row.date ?? "").slice(0, ISO_DAY_LENGTH), source: sourceOf(row), book: NO_COUNTRY, country: /^[A-Z]{2}$/.test(market) ? market : NO_COUNTRY, offer: PAID, test: false };
  const kinds: ReadonlyArray<readonly [string, number]> = [
    ["subscribed", numberOf(row["newCount"])], // trials included: the API does not split them out
    ["renewed", numberOf(row["renewCount"])],
    ["cancelled", numberOf(row["nonRenewalChurnCount"])],
    ["refunded", numberOf(row["refundChurnCount"]) + numberOf(row["chargebackChurnCount"])],
    ["expired", numberOf(row["billingChurnCount"]) + numberOf(row["earlyChurnCount"]) + numberOf(row["otherChurnCount"])],
    // no `grace`: graceActiveCount is a stock (subscriptions in grace today), not an event; summed over daily polls it would count one subscriber once a day
  ];
  return kinds.filter(([, count]) => count > 0).map(([kind, count]) => ({ ...base, kind, count }));
}

/** The dedup key of one count: `windows:<day>:<source>:<country>:<kind>`. Several API rows of one key (two markets mapped to `none`) are summed first. */
export const dedupKeyOf = (c: WindowsCount): string => `${WINDOWS_PLATFORM}:${c.day}:${c.source}:${c.country}:${c.kind}`;

/** Sums the counts that share a dedup key, so a key is written (and remembered) once. */
export function mergeByKey(counts: readonly WindowsCount[]): WindowsCount[] {
  const byKey = new Map<string, WindowsCount>();
  for (const c of counts) {
    const key = dedupKeyOf(c);
    const seen = byKey.get(key);
    byKey.set(key, seen === undefined ? c : { ...seen, count: seen.count + c.count });
  }
  return [...byKey.values()];
}

/** The weights of the rows one count is written as: rows of up to MAX_WEIGHT_PER_ROW each, at most MAX_ROWS_PER_KEY of them (the rest is dropped and logged by the caller). */
export function weightsOf(count: number): number[] {
  const weights: number[] = [];
  let left = Math.min(count, MAX_ROWS_PER_KEY * MAX_WEIGHT_PER_ROW);
  while (left > 0) {
    const weight = Math.min(left, MAX_WEIGHT_PER_ROW);
    weights.push(weight);
    left -= weight;
  }
  return weights;
}

async function fetchToken(fetchFn: typeof fetch, env: WindowsEnv): Promise<string | null> {
  const body = new URLSearchParams({ grant_type: "client_credentials", client_id: env.MS_STORE_CLIENT_ID ?? "", client_secret: env.MS_STORE_CLIENT_SECRET ?? "", resource: TOKEN_RESOURCE });
  const response = await fetchFn(`${TOKEN_HOST}${env.MS_STORE_TENANT_ID}/oauth2/token`, { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: body.toString() });
  if (!response.ok) {
    console.warn(`windows-subscriptions token request failed status=${response.status}`);
    return null;
  }
  const json = (await response.json()) as { access_token?: string };
  return json.access_token ?? null;
}

const sleepFor = (ms: number): Promise<void> => new Promise((resolve) => setTimeout(resolve, ms));

/** The wait a 429 names (`Retry-After` seconds), capped at MAX_RETRY_WAIT_MS; a missing or unreadable header waits DEFAULT_RETRY_WAIT_MS. */
export function retryWaitMs(response: Response): number {
  const seconds = Number(response.headers.get("Retry-After"));
  return Number.isFinite(seconds) && seconds > 0 ? Math.min(seconds * 1000, MAX_RETRY_WAIT_MS) : DEFAULT_RETRY_WAIT_MS;
}

/** One GET; a 429 is retried once after the wait it names. */
async function getWithRetry(fetchFn: typeof fetch, url: string, token: string, sleep: (ms: number) => Promise<void>): Promise<Response> {
  const get = (): Promise<Response> => fetchFn(url, { method: "GET", headers: { Authorization: `Bearer ${token}` } });
  const first = await get();
  if (first.status !== TOO_MANY_REQUESTS) return first;
  await sleep(retryWaitMs(first));
  return get();
}

/** Every page of the day's rows (GET; `@nextLink` is followed, capped at MAX_PAGES), or null when a call failed or the cap cut the list short (a partial day is never counted). */
async function readRows(fetchFn: typeof fetch, token: string, day: string, sleep: (ms: number) => Promise<void>): Promise<ApiRow[] | null> {
  const rows: ApiRow[] = [];
  let url: string | undefined = subscriptionsUrl(day);
  for (let page = 0; url !== undefined; page++) {
    if (page >= MAX_PAGES) {
      console.warn(`windows-subscriptions page cap reached day=${day}`);
      return null;
    }
    const response = await getWithRetry(fetchFn, url, token, sleep);
    if (!response.ok) {
      console.warn(`windows-subscriptions read failed status=${response.status}`);
      return null;
    }
    const body = (await response.json()) as { Value?: ApiRow[]; "@nextLink"?: string | null };
    rows.push(...(body.Value ?? []));
    url = body["@nextLink"] || undefined;
  }
  return rows;
}

/** The count already written under a key (the KV value). A KV that throws counts as 0 written (as handler.ts does: a double count beats a lost one). */
async function writtenBefore(env: WindowsEnv, key: string): Promise<number> {
  try {
    return await rememberedCount(env.STORE_DEDUP, key);
  } catch {
    console.warn("windows-subscriptions dedup read failed"); // no-fallback: nothing written yet, so the key is counted
    return 0;
  }
}

/** A KV write that throws is logged and the run goes on (the rows exist; accepted by design, as in handler.ts). */
async function remember(env: WindowsEnv, key: string, count: number): Promise<void> {
  try {
    await markCount(env.STORE_DEDUP, key, count);
  } catch {
    console.warn("windows-subscriptions dedup write failed"); // no-fallback: the rest of the keys are still written
  }
}

/** The data-point budget of one run, shared by all its days. */
interface Budget {
  points: number;
}

/** The Store day as the event's clock (noon UTC of that day), so the row carries the day the count belongs to, not the poll date; null for an unreadable day. */
const storeDayClock = (day: string): Date | null => {
  const clock = new Date(`${day}T12:00:00Z`);
  return Number.isNaN(clock.getTime()) ? null : clock;
};

/** Writes what one merged count grew by since the key was last written (the KV value is the count written; a lower or equal count writes nothing, never a negative), then remembers the new total. Returns the counts written (0 when nothing grew, dropped, unwritable or over the run's budget: those stay as they were). */
async function writeOne(count: WindowsCount, env: WindowsEnv, budget: Budget): Promise<number> {
  const key = dedupKeyOf(count);
  const clock = storeDayClock(count.day);
  if (clock === null) return 0;
  const before = await writtenBefore(env, key);
  const delta = count.count - before;
  if (delta <= 0) return 0;
  const weights = weightsOf(delta);
  if (weights.length > budget.points) {
    console.warn(`windows-subscriptions deferred to the next run key=${key}`);
    return 0; // not written, so not remembered
  }
  if (delta > MAX_ROWS_PER_KEY * MAX_WEIGHT_PER_ROW) console.warn(`windows-subscriptions count capped key=${key} count=${count.count}`);
  for (const weight of weights) {
    const result = writeWeightedCount(count, env, clock, weight);
    if (result !== "written") {
      console.warn(`windows-subscriptions row dropped reason=${result}`);
      return 0; // a key with a failed row is never remembered
    }
    budget.points -= 1;
  }
  const written = weights.reduce((sum, weight) => sum + weight, 0);
  await remember(env, key, before + written);
  return written;
}

/** Writes every merged count of one day's rows; returns the counts written. */
async function writeDay(rows: readonly ApiRow[], env: WindowsEnv, budget: Budget): Promise<number> {
  let written = 0;
  for (const count of mergeByKey(rows.flatMap(rowToCounts))) written += await writeOne(count, env, budget);
  return written;
}

/** One day: read, write, log. A thrown error (a network failure, an unreadable body) is logged and ends only this day. */
async function pollOneDay(day: string, env: WindowsEnv, ctx: { fetchFn: typeof fetch; token: string; sleep: (ms: number) => Promise<void>; budget: Budget }): Promise<number> {
  try {
    const rows = await readRows(ctx.fetchFn, ctx.token, day, ctx.sleep); // a failed day is logged and the next day still runs
    if (rows === null) return 0;
    const counted = await writeDay(rows, env, ctx.budget);
    console.log(`windows-subscriptions polled day=${day} rows=${rows.length} counted=${counted}`);
    return counted;
  } catch (error) {
    console.warn(`windows-subscriptions day failed day=${day}: ${error instanceof Error ? error.name : "error"}`); // no-fallback: the other days still run; no message (it could echo a body)
    return 0;
  }
}

/** The daily poll: reads one finished day and writes its counts. Fail open: every problem is a logged line. Returns how many counts were written (for tests). */
export async function runWindowsPoll(env: WindowsEnv, deps: WindowsDeps = {}): Promise<number> {
  if (!env.MS_STORE_TENANT_ID || !env.MS_STORE_CLIENT_ID || !env.MS_STORE_CLIENT_SECRET || env.DINO_USAGE === undefined || env.STORE_DEDUP === undefined) {
    console.warn("windows-subscriptions skipped: a secret or binding is missing"); // no value is logged
    return 0;
  }
  const fetchFn = deps.fetchFn ?? ((url, init) => fetch(url, init));
  const now = deps.now ?? new Date();
  try {
    const token = await fetchToken(fetchFn, env);
    if (token === null) return 0;
    const sleep = deps.sleep ?? sleepFor;
    const budget: Budget = { points: MAX_POINTS_PER_RUN };
    let written = 0;
    for (const day of pollDays(now)) written += await pollOneDay(day, env, { fetchFn, token, sleep, budget });
    return written;
  } catch (error) {
    console.warn(`windows-subscriptions failed: ${error instanceof Error ? error.name : "error"}`); // no-fallback: the next day's poll runs as usual; no message (it could echo a body)
    return 0;
  }
}
