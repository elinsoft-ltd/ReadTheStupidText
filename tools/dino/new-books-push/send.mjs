// Slice 470 P6: the weekly "new books" push. Runs every 15 minutes through Saturday (UTC+14 to UTC-12) from
// .github/workflows/dino-new-books-push.yml and sends, for every language, to each time-zone topic whose local clock has
// reached Saturday 17:00 and that was not sent yet this week. The batch is the live store books added since the last batch;
// no books means nothing is sent. Topic names match DinoReader.Core NewBooksPushRules.Topic (dino-new-books-<lang>-<p|m>HHMM).
//   node tools/dino/new-books-push/send.mjs [--dry-run] [--test-topic <topic>] [--state <file>]
// Env: FCM_SERVICE_ACCOUNT_JSON (the service-account key; its project_id is the FCM project). No secret value is printed.
import { createSign } from "node:crypto";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { isEntryPoint } from "../music/music-lib.mjs";
import { DEFAULT_LANGUAGE, LANGUAGES, MESSAGES } from "./strings.mjs";

export const STORIES_URL = "https://dinoreader.sirous.uk/api/stories";
export const TOKEN_URL = "https://oauth2.googleapis.com/token";
export const FCM_SCOPE = "https://www.googleapis.com/auth/firebase.messaging";
export const TOPIC_PREFIX = "dino-new-books";
export const SINCE_KEY = "since";
export const ANDROID_CHANNEL = "new_books";
export const SEND_FROM_HOUR = 17;
export const MESSAGE_TTL_SECONDS = 12 * 60 * 60;
export const COLLAPSE_KEY = "dino-new-books-weekly";
const SATURDAY = 6;
const STEP_MINUTES = 15;
const MIN_OFFSET_MINUTES = -12 * 60;
const MAX_OFFSET_MINUTES = 14 * 60;
const DAY_MS = 24 * 60 * 60 * 1000;
const DEFAULT_STATE_FILE = "new-books-push-state.json";

export const emptyState = () => ({ weekKey: null, since: null, count: 0, sent: [], lastSendAt: null, pending: [] });

/** Pure: the topic of a language and a UTC offset in minutes (same text as the app computes). */
export function topicName(language, offsetMinutes) {
  const sign = offsetMinutes < 0 ? "m" : "p";
  const abs = Math.abs(offsetMinutes);
  const two = (n) => String(n).padStart(2, "0");
  return `${TOPIC_PREFIX}-${language.toLowerCase()}-${sign}${two(Math.floor(abs / 60))}${two(abs % 60)}`;
}

/** Pure: every quarter-hour offset from UTC-12:00 to UTC+14:00. */
export function allOffsets() {
  const offsets = [];
  for (let minutes = MIN_OFFSET_MINUTES; minutes <= MAX_OFFSET_MINUTES; minutes += STEP_MINUTES) offsets.push(minutes);
  return offsets;
}

/** Pure: has the local clock at this offset reached Saturday 17:00 (and not yet midnight)? */
export function isDue(nowMs, offsetMinutes) {
  const local = new Date(nowMs + offsetMinutes * 60000);
  return local.getUTCDay() === SATURDAY && local.getUTCHours() >= SEND_FROM_HOUR;
}

/** Pure: the UTC date (YYYY-MM-DD) of the Saturday this run belongs to; a Sunday-morning run belongs to the day before. */
export function weekKeyOf(nowMs) {
  const date = new Date(nowMs);
  const back = date.getUTCDay() === 0 ? 1 : 0;
  return new Date(nowMs - back * DAY_MS).toISOString().slice(0, 10);
}

/** Pure: the books added after `afterMs`, as { count, since } where since = earliest addedAt minus one second (ISO) or null. */
export function pickBatch(stories, afterMs, nowMs, pendingIds = []) {
  const pending = new Set(pendingIds);
  const times = (stories ?? [])
    .map((story) => ({ time: Date.parse(story?.addedAt ?? ""), id: story?.id }))
    .filter(({ time, id }) => Number.isFinite(time) && (time > afterMs || pending.has(id)) && time <= nowMs) // a book held earlier (Slice 662) counts once it is ready, whatever its age
    .map(({ time }) => time);
  if (times.length === 0) return { count: 0, since: null };
  return { count: times.length, since: new Date(Math.min(...times) - 1000).toISOString() };
}

/** Pure (Slice 662): the paid stories of a list, as `{ id, productId }`; a story is paid unless its access is "free" (the Worker's rule). */
export function paidStories(stories) {
  return (stories ?? []).filter((story) => story?.access !== "free" && typeof story?.productId === "string" && story.productId !== "").map((story) => ({ id: story.id, productId: story.productId }));
}

/** Pure (Slice 662): the stories without the paid ones whose products are not all ready (`readiness` is book-store-ready.mjs's Map<productId, { ready }>), so the message never announces a book nobody can buy yet. Returns { stories, held }. */
export function withoutUnsellable(stories, readiness) {
  const unsold = new Set(paidStories(stories).filter(({ productId }) => readiness.get(productId)?.ready !== true).map(({ id }) => id));
  return { stories: (stories ?? []).filter((story) => !unsold.has(story?.id)), held: [...unsold], heldStories: (stories ?? []).filter((story) => unsold.has(story?.id)) };
}

/**
 * Pure: the state for this run. The first run of a week fixes the week's batch; later runs keep it. `held` are the listed stories left out because they cannot be bought yet (Slice 662):
 * their ids stay in `pending`, and a later week's batch takes them once they are ready, even though the week's `lastSendAt` has passed their `addedAt`.
 */
export function stateForRun(state, nowMs, stories, held = []) {
  const weekKey = weekKeyOf(nowMs);
  if (state?.weekKey === weekKey) return state;
  const afterMs = state?.lastSendAt ? Date.parse(state.lastSendAt) : nowMs - 7 * DAY_MS;
  const wasPending = new Set(state?.pending ?? []);
  const batch = pickBatch(stories, afterMs, nowMs, [...wasPending]);
  const pending = held.filter((story) => wasPending.has(story?.id) || Date.parse(story?.addedAt ?? "") > afterMs).map((story) => story.id);
  return { weekKey, since: batch.since, count: batch.count, sent: [], lastSendAt: new Date(nowMs).toISOString(), pending };
}

/** Pure: the topics to send now: every language at every due offset not yet in `sent`. */
export function dueTopics(nowMs, sent) {
  const done = new Set(sent ?? []);
  const topics = [];
  for (const offset of allOffsets()) {
    if (!isDue(nowMs, offset)) continue;
    for (const language of LANGUAGES) {
      const topic = topicName(language, offset);
      if (!done.has(topic)) topics.push({ topic, language });
    }
  }
  return topics;
}

/** Pure: the FCM HTTP v1 message body for one topic. The message lives 12 hours (to about 05:00 the next morning in the zone) and a newer one replaces an older one: a phone that was off over the weekend never gets a stale alert. */
export function buildMessage(topic, language, since, nowMs = Date.now()) {
  const text = MESSAGES[language] ?? MESSAGES[DEFAULT_LANGUAGE];
  return {
    message: {
      topic,
      notification: { title: text.title, body: text.body },
      data: { [SINCE_KEY]: since },
      android: { ttl: `${MESSAGE_TTL_SECONDS}s`, collapse_key: COLLAPSE_KEY, notification: { channel_id: ANDROID_CHANNEL } },
      apns: {
        headers: { "apns-expiration": String(Math.floor(nowMs / 1000) + MESSAGE_TTL_SECONDS), "apns-collapse-id": COLLAPSE_KEY },
        payload: { aps: { sound: "default" } },
      },
    },
  };
}

const base64Url = (value) => Buffer.from(value).toString("base64url");

/** Pure: the RS256 JWT a service account exchanges for an access token. */
export function makeAssertion(account, nowSeconds) {
  const header = base64Url(JSON.stringify({ alg: "RS256", typ: "JWT" }));
  const claims = base64Url(JSON.stringify({ iss: account.client_email, scope: FCM_SCOPE, aud: TOKEN_URL, iat: nowSeconds, exp: nowSeconds + 3600 }));
  const signature = createSign("RSA-SHA256").update(`${header}.${claims}`).sign(account.private_key).toString("base64url");
  return `${header}.${claims}.${signature}`;
}

async function accessToken(account, fetchFn, nowSeconds) {
  const body = new URLSearchParams({ grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer", assertion: makeAssertion(account, nowSeconds) });
  const response = await fetchFn(TOKEN_URL, { method: "POST", headers: { "content-type": "application/x-www-form-urlencoded" }, body });
  if (!response.ok) throw new Error(`token exchange failed: ${response.status}`);
  return (await response.json()).access_token;
}

/** One send: null when FCM accepted it, else the reason. A thrown fetch (reset connection, timeout) is a failed topic, never an abort of the loop. */
async function sendOne(url, token, payload, fetchFn) {
  try {
    const response = await fetchFn(url, { method: "POST", headers: { authorization: `Bearer ${token}`, "content-type": "application/json" }, body: JSON.stringify(payload) });
    return response.ok ? null : `${response.status} ${(await response.text()).slice(0, 200)}`;
  } catch (error) {
    return `request error: ${error?.message ?? error}`;
  }
}

/**
 * Sends what is due. Returns { state, sent, failed, plan }. `dryRun` builds the plan and sends nothing. `testTopic` sends one message
 * to that topic (a phone subscribed to it) with the current batch or, with none, a since of one day ago, and changes no state.
 */
export async function run({ nowMs, state, stories, held = [], account, fetchFn, dryRun = false, testTopic = null, log = () => {}, save = () => {} }) {
  if (testTopic) return runTest({ nowMs, account, fetchFn, dryRun, testTopic, state, log });
  const next = stateForRun(state ?? emptyState(), nowMs, stories, held);
  if (next.count === 0 || !next.since) { log(`no new books this week (${next.weekKey}): nothing sent`); return { state: next, sent: [], failed: [], plan: [] }; }
  const plan = dueTopics(nowMs, next.sent);
  log(`${next.count} new book(s) since ${next.since}; ${plan.length} topic(s) due`);
  if (dryRun || plan.length === 0) return { state: next, sent: [], failed: [], plan };
  return sendAll({ next, plan, account, fetchFn, nowMs, log, save });
}

/** `save(state)` runs after every accepted topic, so a crash or the job's timeout never makes the next run send those topics again. */
async function sendAll({ next, plan, account, fetchFn, nowMs, log, save = () => {} }) {
  const url = `https://fcm.googleapis.com/v1/projects/${account.project_id}/messages:send`;
  const token = await accessToken(account, fetchFn, Math.floor(nowMs / 1000));
  const sent = [];
  const failed = [];
  for (const { topic, language } of plan) {
    const error = await sendOne(url, token, buildMessage(topic, language, next.since, nowMs), fetchFn);
    if (error) { failed.push({ topic, error }); log(`FAILED ${topic}: ${error}`); continue; }
    sent.push(topic);
    await save({ ...next, sent: [...next.sent, ...sent] });
  }
  return { state: { ...next, sent: [...next.sent, ...sent] }, sent, failed, plan };
}

async function runTest({ nowMs, account, fetchFn, dryRun, testTopic, state, log }) {
  const language = testTopic.split("-")[3] ?? DEFAULT_LANGUAGE;
  const since = state?.since ?? new Date(nowMs - DAY_MS).toISOString();
  const plan = [{ topic: testTopic, language }];
  log(`test send to ${testTopic} (since ${since})`);
  if (dryRun) return { state, sent: [], failed: [], plan };
  const result = await sendAll({ next: { ...emptyState(), since, sent: [] }, plan, account, fetchFn, nowMs, log });
  return { ...result, state };
}

function readState(file) {
  if (!existsSync(file)) return emptyState();
  try { return { ...emptyState(), ...JSON.parse(readFileSync(file, "utf8")) }; } catch { return emptyState(); }
}

function parseArgs(argv) {
  const args = { dryRun: false, testTopic: null, stateFile: DEFAULT_STATE_FILE, requireSaleProducts: false };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === "--dry-run") args.dryRun = true;
    else if (argv[i] === "--require-sale-products") args.requireSaleProducts = true;
    else if (argv[i] === "--test-topic") args.testTopic = argv[++i];
    else if (argv[i] === "--state") args.stateFile = argv[++i];
  }
  return args;
}

/** Slice 662: drops the paid books whose store products are not all ready (read-only store check, keys from the environment) and says which. */
async function sellableOnly(stories) {
  const paid = paidStories(stories);
  if (paid.length === 0) return { stories, heldStories: [] };
  const { readinessOrHeld } = await import("../../../.github/scripts/book-store-ready.mjs");
  const readiness = await readinessOrHeld([...new Set(paid.map(({ productId }) => productId))]); // an unreadable store holds the paid books, never the whole push
  const { stories: kept, held, heldStories } = withoutUnsellable(stories, readiness);
  for (const id of held) console.log(`not announced: ${id} cannot be bought yet\n${readiness.get(paid.find((story) => story.id === id).productId).lines.join("\n")}`);
  return { stories: kept, heldStories };
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const account = process.env.FCM_SERVICE_ACCOUNT_JSON ? JSON.parse(process.env.FCM_SERVICE_ACCOUNT_JSON) : null;
  if (!account && !args.dryRun) { console.error("FCM_SERVICE_ACCOUNT_JSON is not set"); process.exit(1); }
  const listed = (await (await fetch(STORIES_URL)).json()).stories ?? [];
  const { stories, heldStories } = args.requireSaleProducts ? await sellableOnly(listed) : { stories: listed, heldStories: [] };
  const save = (state) => writeFileSync(args.stateFile, JSON.stringify(state));
  const result = await run({ nowMs: Date.now(), state: readState(args.stateFile), stories, held: heldStories, account, fetchFn: fetch, dryRun: args.dryRun, testTopic: args.testTopic, log: console.log, save: args.dryRun || args.testTopic ? undefined : save });
  if (!args.dryRun && !args.testTopic) writeFileSync(args.stateFile, JSON.stringify(result.state));
  console.log(`sent ${result.sent.length}, failed ${result.failed.length}, planned ${result.plan.length}`);
  if (result.failed.length > 0) process.exit(1);
}

if (isEntryPoint(import.meta.url)) await main();
