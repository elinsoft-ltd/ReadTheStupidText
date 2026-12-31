// The request handling of POST /api/events and the data point a count becomes (Slice 559: moved out of worker/events.ts, unchanged).
// Both products share handleBatch; dino.ts decides what a valid Dino count is, rtst.ts what a valid phone count is.

import { JSON_CONTENT_TYPE, NO_CACHE } from "../download-keys.mjs";
import { NO_CONTEXT, countryOf, isRobotCount, parseDevice } from "./device.ts";
import type { BatchContext } from "./device.ts";
import { parseEvent } from "./dino.ts";
import type { UsageEvent } from "./dino.ts";
import { EVENTS_PATH, LISTEN_NUMBERS, MAX_EVENTS_PER_REQUEST, NO_COUNT, PLAN_STATES, PURCHASE_EVENT, PURCHASE_ID_KEY, PURCHASE_ID_PATTERN, TEST_KEY, UNVERIFIED_KEY, isRecord } from "./lists.ts";
import { NO_CODE, STORE_CALL_NETWORKS, STORE_CALL_SITES, STORE_CALL_SOURCES } from "./lists.ts"; // Slice 754 part E
import { alreadySeen, markSeen } from "../store-notifications/dedup.ts";
import type { DedupStore } from "../store-notifications/dedup.ts";
import { isAbovePublic, publicVersionLookup } from "./public-version.ts";
import type { LookupDeps } from "./public-version.ts";

const MAX_BODY_BYTES = 32 * 1024;
const ALLOWED_METHODS = "POST";
const ErrorCode = {
  BadRequest: "bad-request",
  TooMany: "too-many-events",
  TooLarge: "body-too-large",
  Unavailable: "events-unavailable",
} as const;

/** What this module needs from the Worker's bindings (`DINO_USAGE` is declared in wrangler.jsonc). */
export interface EventsEnv {
  readonly DINO_USAGE?: AnalyticsEngineDataset;
  /** Slice 251: TestFlight builds' counts (`dino_usage_beta`), never mixed into `DINO_USAGE`. */
  readonly DINO_USAGE_BETA?: AnalyticsEngineDataset;
  /** Slice 523: the KV namespace (bound by Slice 458) that remembers a purchase count's id for seven days, so a resend never counts twice. Without it every count is written as before. */
  readonly STORE_DEDUP?: DedupStore;
}

/** Slice 251: TestFlight batches post to their own route, which only writes `DINO_USAGE_BETA`. A Worker without it answers 404, so a beta batch can never reach `dino_usage`. */
export const BETA_EVENTS_PATH = "/api/events/beta";
const DINO_PATH_PREFIX = "/dino";
/** A `channel: "beta"` body on the production route is refused, so a beta batch that reaches it by mistake is never counted as production. */
const BETA_CHANNEL = "beta";

/** True while the remote config has telemetry on; false when it is off or missing. Rejects when the config cannot be read (answered 503, so the app retries). */
export type TelemetryCheck = () => Promise<boolean>;

/** The Analytics Engine data point for a count: the name is the sampling index, every field a blob (blob10-blob15 are the batch's country and device facts, Slice 166; blob16 is the per-launch session id, Slice 250, empty for a build that sent none), and double1 is the count's weight (1 / the sample rate the app counted at), so SUM(double1) estimates the true total; double2 is the count's order inside its session (-1 for none); double3 and double4 (Slice 273) are the count's `count` and `deviceCount` (-1 for none); double5 (Slice 288) is the played `seconds` of a read_paused or read_stopped (-1 for none). Analytics Engine takes up to 20 blobs and 20 doubles, so there is room left. */
export function toDataPoint(event: UsageEvent, context: BatchContext = NO_CONTEXT): AnalyticsEngineDataPoint {
  const { country, device } = context;
  return {
    indexes: [event.name],
    blobs: [
      event.name, event.book, event.language, event.source, event.hasRecording ? "yes" : "no", event.version, event.platform, event.day, event.detail,
      country, device.osMajor, device.formFactor, device.arch, device.cores, device.ram,
      event.session,
      event.uiLang, event.installAge, event.launchNo, // blob17-blob19 (Slice 351)
      event.screen, // blob20 (Slice 352): the screen the count was made on
    ],
    doubles: [1 / event.sampleRate, event.seq, event.count, event.deviceCount, event.seconds, event.sinceLaunch, codeOf(LISTEN_NUMBERS, event.listenNo), codeOf(PLAN_STATES, event.planState), ...versionDoubles(event), ...shopDoubles(event)], // double7 listen range, double8 plan state (Slice 500); double9 text version and double10 pack version only on a premade_audio fallback that carries them (Slice 622) double7 listen range, double8 plan state (Slice 500)
  };
}

/** Slice 500: the 1-based position of `value` in `list` (the code a double keeps), or NO_CODE (0) for "none" or anything not on it. */
export function codeOf(list: readonly string[], value: string): number {
  return list.indexOf(value) + 1;
}

export function reply(status: number, code?: string): Response {
  const headers: Record<string, string> = { "Cache-Control": NO_CACHE };
  if (code === undefined) return new Response(null, { status, headers });
  headers["Content-Type"] = JSON_CONTENT_TYPE;
  return new Response(JSON.stringify({ code }), { status, headers });
}

// Reads at most `maxBytes` (the events cap by default; Slice 227's crash reports allow more): the stream is cut off as soon as it passes the cap, so a chunked or lying request is never buffered whole.
export async function readCappedText(request: Request, maxBytes: number = MAX_BODY_BYTES): Promise<string | "too-large"> {
  if (request.body === null) return "";
  const reader = request.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > maxBytes) {
      await reader.cancel();
      return "too-large";
    }
    chunks.push(value);
  }
  return new TextDecoder().decode(await new Blob(chunks).arrayBuffer());
}

async function readBody(request: Request): Promise<unknown | "too-large" | "invalid"> {
  const declared = Number(request.headers.get("Content-Length") ?? 0);
  if (declared > MAX_BODY_BYTES) return "too-large";
  const text = await readCappedText(request);
  if (text === "too-large") return text;
  try {
    return JSON.parse(text);
  } catch {
    return "invalid";
  }
}

/** True only for the exact beta path, plain or under the workers.dev `/dino` prefix; any other path (a lookalike) is the production route. */
export function isBetaPath(pathname: string): boolean {
  return pathname === BETA_EVENTS_PATH || pathname === DINO_PATH_PREFIX + BETA_EVENTS_PATH;
}

/** True for the one path this module answers (after the `/dino` prefix is stripped). */
export function isEventsPath(pathname: string): boolean {
  return pathname === EVENTS_PATH || pathname === BETA_EVENTS_PATH;
}

/** Turns one raw count into a data point; null when the count is invalid. */
/** Slice 623: `tester` is true when the batch says its install made a store test buy; every count in it then goes to the beta dataset. */
export type TesterContext = BatchContext & { readonly tester: boolean };
type PointMaker = (raw: unknown, context: TesterContext) => AnalyticsEngineDataPoint | null | Promise<AnalyticsEngineDataPoint | null>;

// The connection's country as Cloudflare saw it (undefined in tests and local dev, where there is no `cf`); nothing else about the connection is read.
export function requestCountry(request: Request): unknown {
  return (request as { cf?: { country?: unknown } }).cf?.country;
}

// The shared request handling (method, telemetry switch, binding, size caps, batch limit); the two products differ only in the dataset and in what a valid count is.
export async function handleBatch(request: Request, dataset: AnalyticsEngineDataset | undefined, telemetryEnabled: TelemetryCheck, makePoint: PointMaker, refuseBetaChannel = false): Promise<Response> {
  if (request.method !== "POST") {
    return new Response(null, { status: 405, headers: { Allow: ALLOWED_METHODS } });
  }
  // The cheap checks come first: a switched-off or unconfigured endpoint never reads the body.
  const enabled = await telemetryEnabled().catch(() => null);
  if (enabled === null) return reply(503, ErrorCode.Unavailable);
  if (!enabled) return reply(204);
  if (!dataset) return reply(503, ErrorCode.Unavailable);
  const body = await readBody(request);
  if (body === "too-large") return reply(413, ErrorCode.TooLarge);
  const events = isRecord(body) ? body["events"] : undefined;
  if (body === "invalid" || !Array.isArray(events)) return reply(400, ErrorCode.BadRequest);
  if (events.length > MAX_EVENTS_PER_REQUEST) return reply(413, ErrorCode.TooMany);
  if (refuseBetaChannel && isRecord(body) && body["channel"] === BETA_CHANNEL) return reply(400, ErrorCode.BadRequest);
  const context = { country: countryOf(requestCountry(request)), device: parseDevice(isRecord(body) ? body["device"] : undefined), tester: isRecord(body) && body["tester"] === true };
  for (const raw of events) {
    if (isRobotCount(raw, context.device)) continue;
    const point = await makePoint(raw, context);
    if (point !== null) dataset.writeDataPoint(point);
  }
  return reply(204);
}

/** Slice 419: a production count that was written to `dino_usage`, with its batch's context. */
export interface WrittenCount {
  readonly event: UsageEvent;
  readonly context: BatchContext;
}
/** Slice 419: gets a production batch's written counts once it is answered (Ninjalog); never called for the beta route. */
export type WrittenTee = (written: readonly WrittenCount[]) => void;

const NO_CONTENT = 204;

/** Calls the tee so that a throwing one can never change the answer (the counts are already written). */
export function runTee(tee: WrittenTee | undefined, written: readonly WrittenCount[]): void {
  try {
    tee?.(written);
  } catch {
    // no-fallback: Ninjalog forwarding is best effort; a failing tee must never change the app's 204
  }
}

/** Slice 502: a `purchase` count the app marked as a store test purchase (`test`: a Play license tester or an Apple sandbox buy) or whose store check gave no answer (`unverified`). Neither is a sale, so it is only ever written to `DINO_USAGE_BETA`. */
export function isTestPurchase(raw: unknown): boolean {
  return isRecord(raw) && raw["name"] === PURCHASE_EVENT && (raw[TEST_KEY] === true || raw[UNVERIFIED_KEY] === true);
}

const PURCHASE_DEDUP_PREFIX = "purchase:";

/** Slice 523: the KV key of a purchase count's id, or null when the count has none (an older build, or not a purchase). The dataset is part of the key: the same id first sent unverified (beta) and later answered as a real sale must still count once in production. */
export function purchaseDedupKey(raw: unknown, toBeta: boolean): string | null {
  if (!isRecord(raw) || raw["name"] !== PURCHASE_EVENT) return null;
  const id = raw[PURCHASE_ID_KEY];
  return typeof id === "string" && PURCHASE_ID_PATTERN.test(id) ? `${PURCHASE_DEDUP_PREFIX}${id}:${toBeta ? "beta" : "prod"}` : null;
}

// A KV failure must never lose a count: an unreadable key counts as not seen, an unwritable one is skipped.
async function seenBefore(store: DedupStore | undefined, key: string | null): Promise<boolean> {
  if (key === null) return false;
  try {
    return await alreadySeen(store, key);
  } catch {
    // no-fallback: the dedup store is best effort; a double count beats a lost one
    return false;
  }
}

async function remember(store: DedupStore | undefined, key: string | null): Promise<void> {
  if (key === null) return;
  try {
    await markSeen(store, key);
  } catch {
    // no-fallback: the dedup store is best effort; a double count beats a lost one
  }
}

/** Slice 790: what the Apple lookup needs besides the KV store (which is `env.STORE_DEDUP`): the fetch and the clock, passed in so tests never touch the network. */
export type AppleLookup = Pick<LookupDeps, "fetch" | "now">;
const REAL_LOOKUP: AppleLookup = { fetch: (url, init) => fetch(url, init), now: () => Date.now() };
const IOS_PLATFORM = "ios";

/** Slice 790: true only for an iOS count whose version is above the version public on the App Store. A version that cannot be read means false (production, as before); nothing is asked for any other count. */
async function isUnreleasedIos(event: UsageEvent, publicVersion: () => Promise<string | null>): Promise<boolean> {
  if (event.platform !== IOS_PLATFORM) return false;
  const current = await publicVersion();
  return current !== null && isAbovePublic(event.version, current);
}

/** Answers POST /api/events: 204 when taken or deliberately dropped, 400/413 for a body that is not a batch of counts. `tee` gets the counts written to `DINO_USAGE` (never the beta route's) after a 204. A flagged test purchase (Slice 502) goes to `DINO_USAGE_BETA` on either route, never to `DINO_USAGE`. */
export async function handleEvents(request: Request, env: EventsEnv, telemetryEnabled: TelemetryCheck, tee?: WrittenTee, lookup: AppleLookup = REAL_LOOKUP): Promise<Response> {
  const beta = isBetaPath(new URL(request.url).pathname);
  const written: WrittenCount[] = [];
  // Slice 790: one public-version read per batch, asked only for an iOS count that would go to production.
  const publicVersion = publicVersionLookup({ ...lookup, store: env.STORE_DEDUP, log: (message) => console.warn(message) });
  const response = await handleBatch(request, beta ? env.DINO_USAGE_BETA : env.DINO_USAGE, telemetryEnabled, async (raw, context) => {
    const event = parseEvent(raw);
    if (event === null) return null;
    const toBeta = beta || context.tester || isTestPurchase(raw) || (await isUnreleasedIos(event, publicVersion));
    const dedupKey = purchaseDedupKey(raw, toBeta);
    if (await seenBefore(env.STORE_DEDUP, dedupKey)) return null; // Slice 523: a resent purchase id is dropped
    if (!beta && toBeta) {
      env.DINO_USAGE_BETA?.writeDataPoint(toDataPoint(event, context)); // no beta binding: the count is dropped, never written to production
      await remember(env.STORE_DEDUP, dedupKey);
      return null;
    }
    if (!beta) written.push({ event, context });
    await remember(env.STORE_DEDUP, dedupKey);
    return toDataPoint(event, context);
  }, !beta);
  if (response.status === NO_CONTENT && written.length > 0) runTee(tee, written);
  return response;
}

/**
 * Slice 754 part E: double12-double17 of a store fallback that says who was asked (source, call site, HTTP status, network, try, milliseconds; the three lists as 1-based positions, 0 for none, the numbers -1 for none)
 * and double18 = 1 of a purchase whose sheet opened with ownership unread. Such a row writes -1 in double9-double11, so its own columns never move; every other row keeps its length.
 */
function shopDoubles(event: UsageEvent): number[] {
  const call = event.storeCall ?? null;
  if (call !== null) return [...NO_VERSIONS, codeOf(STORE_CALL_SOURCES, call.source), codeOf(STORE_CALL_SITES, call.site), call.httpStatus, codeOf(STORE_CALL_NETWORKS, call.network), call.tryNo, call.elapsedMs];
  return event.ownedUnread === true ? [...NO_VERSIONS, ...NO_STORE_CALL, OWNED_UNREAD] : [];
}

const NO_VERSIONS = [NO_COUNT, NO_COUNT, NO_COUNT]; // double9-double11
const NO_STORE_CALL = [NO_CODE, NO_CODE, NO_COUNT, NO_CODE, NO_COUNT, NO_COUNT]; // double12-double17
const OWNED_UNREAD = 1; // double18

/** Slice 622: double9 (text version) and double10 (pack version) of a premade_audio fallback, -1 for one the build did not send; Slice 572: double11 is the first missed pack position (-1 for none). No doubles at all for every other row, so their rows keep their length. */
function versionDoubles(event: UsageEvent): number[] {
  return event.textVersion === NO_COUNT && event.packVersion === NO_COUNT && event.missedPosition === NO_COUNT ? [] : [event.textVersion, event.packVersion, event.missedPosition];
}
