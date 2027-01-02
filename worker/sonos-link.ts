// Slice 438: every Sonos home links once through the Dino app (Sonos AppLink) and saves its story language. This file holds the whole link:
// the three SMAPI calls (getAppLink, getDeviceAuthToken, refreshAuthToken), the JSON calls the Dino app makes (confirm, unlink), the D1 rows
// (worker/schema/sonos-homes.sql) and the words of the "Story language" row. Sources: docs/plan/slices/438-dino-sonos-link-story-language.md (B1).
// A home is kept as hashes (SHA-256 of the household id, of the authToken and privateKey given to Sonos and of the subscription proof key) plus, since Slice 439, the subscription proof itself
// in the `proof` column (sealed as `enc1:` AES-GCM when SONOS_PROOF_KEY is set, plain otherwise; reachable only by this Worker; the proof is asked of Apple or Google here and is never sent to Sonos, a speaker or the app). The household id, the tokens and
// the proof never reach a log. The page Sonos opens is site/dino/sonos-link.html.

import { isSubscriptionProduct } from "./products.ts";
import { parseProof } from "./entitlements/proof.ts";
import { isSealed, openStoredProof, proofSealFor, sealForStorage } from "./proof-seal.ts";
import type { ProofSeal, ProofSealEnv } from "./proof-seal.ts";
import { SubscriptionAnswerKind } from "./entitlements/subscription.ts";
import type { SubscriptionSource } from "./entitlements/subscription.ts";
import { Store, SubscriptionState } from "./entitlements/types.ts";
import { LinkStep, RefusalReason, RefusedCall, recordLinkRefusal, recordLinkStep } from "./sonos-fault-usage.ts";
import type { LinkStepName, NoteRefusal, NoteStep, RefusalReasonName } from "./sonos-fault-usage.ts";
import type { SpeakerUsage } from "./speaker-usage.ts";
import { FaultCode, FaultMessage, SoapFault, SonosAction, escapeXml, readBoundedText, resultResponse, tag } from "./sonos-soap.ts";
import type { LoginToken, SonosRequest } from "./sonos-soap.ts";

const HOME_TABLE = "sonos_homes";
const PENDING_TABLE = "sonos_pending_links";
// Slice 837: the logins a later link of the same household replaced (a second Sonos account of one household sends the same household id and no account id). Hashes only, at most MAX_KEPT_LOGINS per home.
const LOGIN_TABLE = "sonos_logins";
const MAX_KEPT_LOGINS = 4;
const MISSING_LOGINS_TABLE = /no such table:\s*(?:main\.)?sonos_logins/i; // a D1 error says this when the table was never created; MISSING_COLUMN does not match it
const STATE_PREFIX = "state=";
const LINK_CODE_BYTES = 16;
const TOKEN_BYTES = 32;
const LINK_LIFETIME_MS = 3_600_000;
const DAY_MS = 86_400_000;
const IDLE_HOME_MS = 400 * DAY_MS;
const MAX_PENDING_PER_HOME = 3;
const PREVIOUS_TOKEN_MS = 3_600_000;
const MAX_HOUSEHOLD_LENGTH = 255;
const MAX_CALLBACK_LENGTH = 1024;
const LINK_CODE_PATTERN = /^[0-9a-f]{32}$/;
const PROOF_PATTERN = /^[A-Za-z0-9_.:=+/-]{8,8320}$/; // Slice 649: Apple's signed transaction is about 3 KB; 8320 = the proof parser's 8192-character token cap (entitlements/proof.ts) plus the `<store>:<product>:` prefix
const SONOS_SCHEME = /^sonos[a-z0-9+.-]*:$/;
const SONOS_HOST = "sonos.com";
const LINK_PAGE_PATH = "/dino/sonos-link.html";
const APP_URL_STRING_ID = "SIGN_IN";
// Slice 766 item 6: the appUrl fields Sonos lists (docs.sonos.com/docs/getapplink). The docs pages do not give the values of scope and client_id for this service (not documented): "mcs" and the integration's own name are the ones the Sonos app's own log showed for it (read 2026-12-29).
const APP_URL_SCOPE = "mcs";
const APP_URL_CLIENT_ID = "uk.sirous.dinoreader";
const APP_URL_RESPONSE_TYPE = "code";
const JSON_CONTENT_TYPE = "application/json";
const D1_ERROR_LOG = "sonos link d1";
const notLinkedDetail = (info: string, code: number): string => `<ExceptionInfo>${info}</ExceptionInfo><SonosError>${code}</SonosError>`;

/** The story languages a home can choose (the apps' languages, the same codes as the catalogue's). */
export const STORY_LANGUAGES: readonly string[] = ["en", "ar", "da", "de", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh"];

/** Slice 438: what handleSonos needs to know about links. `db` is the STATS binding; a missing one means no link can be checked and every call faults. */
export interface SonosLinks {
  readonly db: D1Database | undefined;
  /** Epoch milliseconds; tests pass a fixed clock. */
  readonly now?: () => number;
  /** Slice 439: asks the store whether a home's subscription proof is active (the paid gate's switch, limit and cache, built in index.ts). Absent = no home has a subscription. */
  readonly subscription?: SubscriptionSource;
  /** Slice 469 item 14: the Worker env holding the proof-sealing secret (worker/proof-seal.ts); absent or without the secret = proofs are stored plain, as before. */
  readonly proofEnv?: ProofSealEnv;
  /** Slice 546 item 3: the Worker-wide limit on renew calls for one claim (keyed on the claim's hash, the same for every isolate and every IP), built in index.ts from the RENEW_LIMITER binding. Absent = no extra limit (tests); index.ts answers false with no binding (fail closed). */
  readonly renewLimit?: (claimHash: string) => Promise<boolean>;
  /** Slice 771 B1: "Sonos needs Plus" and the reconnect limit (index.ts reads the two Worker vars). Absent = the rule is off and every answer is as before. */
  readonly rule?: SonosRule;
}

/** Slice 771 B1: the rule's switch (off in the committed configs) and the months after which a home must connect again (a plain var, so a device test can shorten it). */
export interface SonosRule {
  readonly needsPlus: boolean;
  readonly relinkMonths: number;
}

export const DEFAULT_RELINK_MONTHS = 3;
const MAX_RELINK_MONTHS = 120;

/** The two Worker vars of the rule (both wrangler configs; the committed values leave the rule off). */
export interface SonosRuleEnv {
  readonly SONOS_NEEDS_PLUS?: string;
  readonly SONOS_RELINK_MONTHS?: string;
}

/** The rule from the two Worker vars: `SONOS_NEEDS_PLUS` is on only when exactly "true"; `SONOS_RELINK_MONTHS` is a whole number of months, else 3. */
export function sonosRuleOf(env: SonosRuleEnv): SonosRule {
  const months = Number(env.SONOS_RELINK_MONTHS);
  const valid = Number.isInteger(months) && months >= 1 && months <= MAX_RELINK_MONTHS;
  return { needsPlus: env.SONOS_NEEDS_PLUS === "true", relinkMonths: valid ? months : DEFAULT_RELINK_MONTHS };
}

/** `ms` plus `months` calendar months in UTC, clamped to the last day of a shorter month (30 November + 3 = the last day of February). */
export function addCalendarMonths(ms: number, months: number): number {
  const from = new Date(ms);
  const first = new Date(Date.UTC(from.getUTCFullYear(), from.getUTCMonth() + months, 1, from.getUTCHours(), from.getUTCMinutes(), from.getUTCSeconds(), from.getUTCMilliseconds()));
  const lastDay = new Date(Date.UTC(first.getUTCFullYear(), first.getUTCMonth() + 1, 0)).getUTCDate();
  first.setUTCDate(Math.min(from.getUTCDate(), lastDay));
  return first.getTime();
}

/** True when the rule is on and this home was connected `relinkMonths` calendar months ago or more. Never asks the store; `reconnectRequired` also honours the paid-books switch. */
export function reconnectDue(home: Home, links: SonosLinks): boolean {
  const rule = links.rule;
  return rule !== undefined && rule.needsPlus && home.linkedAt !== undefined && clock(links) >= addCalendarMonths(home.linkedAt, rule.relinkMonths);
}

/** `reconnectDue`, unless the paid-books switch is off (then nothing is refused). */
export async function reconnectRequired(home: Home, links: SonosLinks): Promise<boolean> {
  return reconnectDue(home, links) && !(await paidBooksOff(links, homeKeyOf(home)));
}

/** The seal for these links (null without the secret). */
export function sealOf(links: SonosLinks): Promise<ProofSeal | null> {
  return proofSealFor(links.proofEnv ?? {});
}

/** A linked home as a browse sees it. `proof` is the subscription proof the app linked with (Slice 439), null for a home linked without one. */
export interface Home {
  readonly homeHash: string;
  readonly storyLanguage: string;
  readonly proof?: string | null;
  /** Slice 771 B2: when the home last connected through the Dino app (epoch ms, the row's `created_at`). */
  readonly linkedAt?: number;
}

/** The JSON operations the Dino app sends to `POST /sonos` with `Content-Type: application/json`. `renew` (Slice 439) swaps the stored proof when the subscription renews or changes. */
export const LinkOp = { Confirm: "confirm", Unlink: "unlink", Renew: "renew" } as const;

const NOT_SUBSCRIPTION_ERROR = "not_subscription";
const NO_HOME_ERROR = "unknown_home";
const NO_CLAIM_ERROR = "unknown_claim";
const INACTIVE_ERROR = "subscription_inactive";
const PROOF_TAKEN_ERROR = "proof_taken";
const PAID_BOOKS_OFF = "paid_books_off";
const PLUS_NEEDED_ERROR = "plus_needed";
const SUBSCRIPTION_LOG = "sonos subscription";

/** True for a proof the subscription check can use: a store proof (not Windows, which reads its end on the device) whose product is a Dino subscription. A single-book or bundle proof is not one. */
export function isSubscriptionProof(proof: string): boolean {
  const parsed = parseProof(proof);
  return parsed !== null && parsed.store !== Store.Windows && isSubscriptionProduct(parsed.productId);
}

const UNKNOWN_CLIENT = "unknown";
const CLIENT_IP_HEADER = "CF-Connecting-IP";
const LAST_ANSWER_MS = 10 * 60_000;
const MAX_LAST_ANSWERS = 500;

/** The key the store-call limit counts a request under: the connection's IP, exactly as the paid gate keys its own limit (stories.ts); only the limiter sees it, nothing stores or logs it. */
export function clientKeyOf(request: Request): string {
  return request.headers.get(CLIENT_IP_HEADER) ?? UNKNOWN_CLIENT;
}

/**
 * Slice 439 (review 3, finding 1): the store-call key for a call that comes from Sonos (browse, getMediaURI, the media route). Those arrive from Sonos's cloud servers, so one IP stands for every home; a linked home
 * (made only by a store-checked confirm, so a fake one cannot be made) gets its own bucket. The app's own calls (confirm, renew) stay on clientKeyOf.
 */
export function homeKeyOf(home: Home): string {
  return `home:${home.homeHash}`;
}

/** What the store says about one subscription proof: `Active` (active or grace), `Inactive` (lapsed, unknown, not a subscription), `Limited` (over the client's store-call limit) or `Unavailable` (the store cannot be asked, or nothing can ask it). */
export const ProofCheck = { Active: "active", Inactive: "inactive", Limited: "limited", Unavailable: "unavailable", Off: "off" } as const;
export type ProofCheckName = (typeof ProofCheck)[keyof typeof ProofCheck];

function checkOfAnswer(kind: string, state: string | undefined): ProofCheckName {
  if (kind === SubscriptionAnswerKind.Off) return ProofCheck.Off;
  if (kind === SubscriptionAnswerKind.RateLimited) return ProofCheck.Limited;
  if (kind === SubscriptionAnswerKind.Status) return state === SubscriptionState.Active || state === SubscriptionState.Grace ? ProofCheck.Active : ProofCheck.Inactive;
  return kind === SubscriptionAnswerKind.BadProof || kind === SubscriptionAnswerKind.NoProof ? ProofCheck.Inactive : ProofCheck.Unavailable;
}

/** Asks the store (through the paid gate's source: its switch, store-call limit and cache) about one proof. The proof never reaches a log. */
export async function checkProof(proof: string, links: SonosLinks, clientKey: string): Promise<ProofCheckName> {
  return (await checkProofDetail(proof, links, clientKey)).check;
}

/** Slice 771 B3: what the store said and, for an active plan, its end (ISO time) when the store gave one; never a guess. */
export interface ProofDetail {
  readonly check: ProofCheckName;
  readonly expiresAt: string | null;
}

export async function checkProofDetail(proof: string, links: SonosLinks, clientKey: string): Promise<ProofDetail> {
  if (links.subscription === undefined) return { check: ProofCheck.Unavailable, expiresAt: null };
  try {
    const answer = await links.subscription(proof, clientKey);
    if (answer.kind !== SubscriptionAnswerKind.Status && answer.kind !== SubscriptionAnswerKind.NoProof) console.warn(`${SUBSCRIPTION_LOG} answer=${answer.kind}`);
    return { check: checkOfAnswer(answer.kind, answer.status?.state), expiresAt: answer.status?.state === SubscriptionState.Active ? (answer.status.expiresAt ?? null) : null }; // a grace answer can carry "now" as its end: no date then, never a guess
  } catch (error) {
    // no-fallback: a store check that throws is "cannot ask" (the caller keeps the last answer or refuses); logged by error name only
    console.warn(`${SUBSCRIPTION_LOG} error=${error instanceof Error ? error.name : typeof error}`);
    return { check: ProofCheck.Unavailable, expiresAt: null };
  }
}

// Slice 439 (review 1, finding 10): the last real answer per home, kept for LAST_ANSWER_MS. A store error or rate limit gives this answer back instead of flipping a paying home to the message.
const lastAnswers = new Map<string, { readonly at: number; readonly proof: string; readonly subscribed: boolean }>();

function rememberAnswer(home: Home, proof: string, subscribed: boolean, now: number): void {
  lastAnswers.delete(home.homeHash);
  if (lastAnswers.size >= MAX_LAST_ANSWERS) lastAnswers.delete(lastAnswers.keys().next().value as string);
  lastAnswers.set(home.homeHash, { at: now, proof, subscribed });
}

/** The last real answer for this home and this proof, while it is fresh; null when there is none. Never asks the store. */
function lastAnswer(home: Home, now: number): boolean | null {
  const held = lastAnswers.get(home.homeHash);
  return held !== undefined && held.proof === home.proof && now - held.at < LAST_ANSWER_MS ? held.subscribed : null;
}

/**
 * Slice 466 (items 4 and 5): what the poll for a changed catalogue (getLastUpdate) shows of paid books. It never asks the store and reads no per-isolate or per-home answer, so the token cannot flip on a cold isolate:
 * a linked home's paid books show as "subscribe" in the token, and only the paid-books switch (read, not the store; an empty proof stops before any store call) moves it, to the unlocked view a browse then shows.
 */
export async function paidBooksOff(links: SonosLinks, clientKey: string): Promise<boolean> {
  if (links.subscription === undefined) return false;
  try {
    return (await links.subscription("", clientKey)).kind === SubscriptionAnswerKind.Off;
  } catch {
    // no-fallback: the source already reads an unreadable switch as "off" (as the paid gate does), so this catch is only a guard; a transient switch-read error moves the poll token for one poll, as it moves the browse
    return false;
  }
}

/**
 * Whether the home may play the paid books: true while its proof is active (or in grace) and, with the paid-books switch off, always (review 3, finding 2: the app's own paid-file route is free then, so a linked home's
 * paid tracks play like everyone else's, linked with a proof or not); false for no source, no proof, or a lapsed or unknown subscription. A store that cannot be
 * asked, an error or a rate limit keeps the last real answer for LAST_ANSWER_MS, and answers null (unknown) when there is none (review 2, finding 5: the media route then asks the player to retry). The proof never reaches a log.
 */
export async function subscriptionAnswer(home: Home, links: SonosLinks, clientKey: string): Promise<boolean | null> {
  if (links.subscription === undefined) return false;
  const proof = home.proof ?? "";
  const check = await checkProof(proof, links, clientKey); // an empty proof still reads the switch first: Off answers before the proof is looked at
  if (check === ProofCheck.Off) return true;
  if (proof === "") return false;
  if (check === ProofCheck.Active || check === ProofCheck.Inactive) {
    rememberAnswer(home, proof, check === ProofCheck.Active, clock(links));
    return check === ProofCheck.Active;
  }
  return lastAnswer(home, clock(links));
}

/**
 * Review 3, finding 5: what the media route knows for a Range or HEAD request (a continuation of a play already started): the kept answer while it is fresh, so the store-call limit is spent once
 * per play and cannot cut a book mid-way; with none kept, or for the first request, the store is asked as `subscriptionAnswer` does.
 */
export async function subscriptionForPlayback(home: Home, links: SonosLinks, clientKey: string, continuation: boolean): Promise<boolean | null> {
  const kept = continuation ? lastAnswer(home, clock(links)) : null;
  return kept ?? subscriptionAnswer(home, links, clientKey);
}

/** True while the home's subscription is active; an unknown answer counts as false (a browse then lists the paid books as "In the Dino app"). */
export async function subscriptionActive(home: Home, links: SonosLinks, clientKey: string): Promise<boolean> {
  return (await subscriptionAnswer(home, links, clientKey)) ?? false;
}

/** Test seam: forgets every kept answer. */
export function resetSubscriptionAnswers(): void {
  lastAnswers.clear();
  renewLookups.clear();
}

export function isLinkAction(action: string): boolean {
  return action === SonosAction.GetAppLink || action === SonosAction.GetDeviceAuthToken || action === SonosAction.RefreshAuthToken;
}

export function isJsonRequest(request: Request): boolean {
  return (request.headers.get("Content-Type") ?? "").toLowerCase().startsWith(JSON_CONTENT_TYPE);
}

function clock(links: SonosLinks): number {
  return (links.now ?? Date.now)();
}

async function sha256Hex(domain: string, value: string): Promise<string> {
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(`${domain}:${value}`));
  return [...new Uint8Array(digest)].map((byte) => byte.toString(16).padStart(2, "0")).join("");
}

function randomHex(bytes: number): string {
  return [...crypto.getRandomValues(new Uint8Array(bytes))].map((byte) => byte.toString(16).padStart(2, "0")).join("");
}

const hashHome = (householdId: string): Promise<string> => sha256Hex("home", householdId);
const hashToken = (token: string): Promise<string> => sha256Hex("token", token);
const hashKey = (key: string): Promise<string> => sha256Hex("key", key);
const hashCode = (code: string): Promise<string> => sha256Hex("code", code);
const hashProof = (proof: string): Promise<string> => sha256Hex("proof", proof);
const hashClaim = (claim: string): Promise<string> => sha256Hex("claim", claim);
const hashUser = (homeHash: string): Promise<string> => sha256Hex("user", homeHash);

/** True for the one kind of URL Sonos hands us to come back to: its own app scheme (`sonos:`, `sonos-xyz:`) or an https URL on sonos.com. */
export function isSonosCallback(text: string | null): text is string {
  if (text === null || text.length === 0 || text.length > MAX_CALLBACK_LENGTH) return false;
  let url: URL;
  try {
    url = new URL(text);
  } catch {
    // no-fallback: a callback that does not parse is refused, never opened
    return false;
  }
  if (url.protocol === "https:") return url.hostname === SONOS_HOST || url.hostname.endsWith(`.${SONOS_HOST}`);
  return SONOS_SCHEME.test(url.protocol);
}

/** The address Sonos gave without its query or fragment: the `redirect_uri` of the appUrl and the base of the hand-back (Slice 766 item 6). */
export function redirectUriOf(callback: string): string {
  return callback.split(/[?#]/)[0] as string;
}

/** The `state` of a callback as sent (still percent-encoded), or "" when it has none. */
function rawStateOf(callback: string): string {
  const query = callback.split("#")[0]?.split("?").slice(1).join("?") ?? "";
  return query.split("&").find((part) => part.startsWith(STATE_PREFIX))?.slice(STATE_PREFIX.length) ?? "";
}

/** The `state` of a Sonos callback, percent-decoded once (a plus stays a plus), or null when it has none, an empty one or one that is not valid percent-encoding. */
export function stateOf(callback: string): string | null {
  try {
    return decodeURIComponent(rawStateOf(callback)) || null;
  } catch {
    // no-fallback: a state that is not valid percent-encoding cannot be handed back unchanged, so the callback is refused (appLinkRefusal)
    return null;
  }
}

/**
 * The hand-back address: the callback's own address (`redirect_uri`) with exactly `code` then `state` (as decoded once, encoded once), the order Sonos documents (add-app-authentication), so Sonos gets back the value it gave.
 * A callback with no state ("Reauthorize account" sends one, Slice 771 F1) keeps its own query with the code set.
 */
export function callbackWithCode(callback: string, code: string): string {
  const state = stateOf(callback);
  if (state === null) {
    const url = new URL(callback);
    url.searchParams.set("code", code);
    return url.toString();
  }
  return `${redirectUriOf(callback)}?code=${encodeURIComponent(code)}&state=${encodeURIComponent(state)}`;
}

function validHousehold(householdId: string | null): householdId is string {
  return householdId !== null && householdId.length > 0 && householdId.length <= MAX_HOUSEHOLD_LENGTH;
}

/** A D1 failure is one log line with the error's name only (never the SQL, an id or a token) and a service-unavailable fault. */
export async function guarded<T>(work: () => Promise<T>): Promise<T> {
  try {
    return await work();
  } catch (error) {
    if (error instanceof SoapFault) throw error;
    console.warn(`${D1_ERROR_LOG} error=${error instanceof Error ? error.name : typeof error}`);
    throw new SoapFault(FaultCode.Unavailable, FaultMessage.Unavailable);
  }
}

function requireDb(links: SonosLinks): D1Database {
  if (links.db === undefined) throw new SoapFault(FaultCode.Unavailable, FaultMessage.Unavailable);
  return links.db;
}

/** Asks for a link: stores the pending row and returns the link code. The stored home (token, key, language) is not touched; only a confirmed, unexpired code replaces it (issueTokens). */
export async function startLink(db: D1Database, householdId: string, callback: string, now: number): Promise<string> {
  const code = randomHex(LINK_CODE_BYTES);
  await purgeExpired(db, now);
  const homeHash = await hashHome(householdId);
  // At most MAX_PENDING_PER_HOME pending rows per home: the insert, then the oldest rows beyond the cap go (one batch, so a loop of getAppLink calls cannot grow the table).
  await db.batch([
    db
      .prepare(`INSERT INTO ${PENDING_TABLE} (code_hash, home_hash, callback, story_language, proof_hash, expires_at) VALUES (?1, ?2, ?3, NULL, NULL, ?4)`)
      .bind(await hashCode(code), homeHash, callback, now + LINK_LIFETIME_MS),
    db
      .prepare(`DELETE FROM ${PENDING_TABLE} WHERE home_hash = ?1 AND code_hash NOT IN (SELECT code_hash FROM ${PENDING_TABLE} WHERE home_hash = ?1 ORDER BY expires_at DESC LIMIT ?2)`)
      .bind(homeHash, MAX_PENDING_PER_HOME),
  ]);
  return code;
}

export interface ConfirmBody {
  readonly code: string;
  readonly language: string;
  readonly proof: string | null;
  /** Slice 466: a random claim the app made for this link (32 hex digits); only its hash is kept. Lets the app attach a proof later to a home linked without one. */
  readonly claim?: string | null;
}

/** `claimStored` (Slice 466 review, medium #1): false on a database without the `claim_hash` column, so the app does not remember a claim the Worker never kept. */
export interface ConfirmedLink {
  readonly callback: string;
  readonly proofStored: boolean;
  readonly claimStored: boolean;
}

/** The Dino app's answer: saves the language (and the subscription proof, when it has one) on the pending row; returns the Sonos URL to open and whether the proof was kept (review 3, finding 1: a database without the `proof` column keeps none), or null for an unknown or expired code. */
export async function confirmLink(db: D1Database, body: ConfirmBody, now: number, seal: ProofSeal | null = null): Promise<ConfirmedLink | null> {
  await purgeExpired(db, now);
  const storedProof = await sealForStorage(seal, body.proof);
  const proof = body.proof === null ? null : await hashProof(body.proof);
  const claim = body.claim == null ? null : await hashClaim(body.claim);
  const codeHash = await hashCode(body.code);
  const base = [codeHash, body.language, proof, now] as const; // ?1..?4, every variant binds these
  // Slice 466: three steps down, each only on a "no such column" error. With every column the claim is kept; a database with the `proof` column but not `claim_hash` (the Slice 466 ALTERs not run yet) keeps the proof and no
  // claim; a database with neither (Review 2, finding 1) still links, as a home without a subscription.
  try {
    const row = await confirmUpdate(db, `proof = ?5, claim_hash = ?6`, [...base, storedProof, claim]); // the claim the app sends is the one stored (check-2 #4): the app sends its persisted claim for the code, so a retry is the same claim
    return confirmResult(row, body, body.proof !== null, claim !== null && row !== null && (await homesKeepClaim(db)));
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-claim-column", error);
  }
  try {
    return confirmResult(await confirmUpdate(db, `proof = ?5`, [...base, storedProof]), body, body.proof !== null, false);
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-proof-column", error);
  }
  return confirmResult(await confirmUpdate(db, null, [...base]), body, false, false);
}

/** Slice 512 (s466 check pass): the pending row kept the claim, but the link later copies it into the homes table; a homes table without `claim_hash` (a half-run ALTER) drops it then, so the app is told "not stored". */
async function homesKeepClaim(db: D1Database): Promise<boolean> {
  try {
    await db.prepare(`SELECT claim_hash FROM ${HOME_TABLE} LIMIT 1`).first();
    return true;
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-home-claim-column", error);
    return false;
  }
}

/** `bind` is exactly the values for ?1..?n of this statement variant, in order (D1 rejects a binding count that differs from the placeholders). */
function confirmUpdate(db: D1Database, extra: string | null, bind: readonly (string | number | null)[]): Promise<{ callback: string } | null> {
  const sets = `story_language = ?2, proof_hash = ?3${extra === null ? "" : `, ${extra}`}`;
  return db
    .prepare(`UPDATE ${PENDING_TABLE} SET ${sets} WHERE code_hash = ?1 AND expires_at >= ?4 RETURNING callback`)
    .bind(...bind)
    .first<{ callback: string }>();
}

function confirmResult(row: { callback: string } | null, body: ConfirmBody, proofStored: boolean, claimStored: boolean): ConfirmedLink | null {
  return row === null ? null : { callback: callbackWithCode(row.callback, body.code), proofStored, claimStored };
}

interface PendingRow {
  readonly home_hash: string;
  readonly story_language: string | null;
  readonly proof_hash: string | null;
}

export interface IssuedTokens {
  readonly authToken: string;
  readonly privateKey: string;
}

/** getDeviceAuthToken: success only once the app confirmed; a wrong home or unknown code is a permanent failure, an unconfirmed one asks Sonos to retry. */
export async function issueTokens(db: D1Database, householdId: string, linkCode: string, now: number): Promise<IssuedTokens> {
  await purgeExpired(db, now);
  const codeHash = await hashCode(linkCode);
  const homeHash = await hashHome(householdId);
  const pending = await db.prepare(`SELECT home_hash, story_language, proof_hash FROM ${PENDING_TABLE} WHERE code_hash = ?1 AND expires_at >= ?2`).bind(codeHash, now).first<PendingRow>();
  if (pending === null || pending.home_hash !== homeHash) throw notLinked(FaultCode.NotLinkedFailure, "NOT_LINKED_FAILURE", 6);
  if (pending.story_language === null) throw notLinked(FaultCode.NotLinkedRetry, "NOT_LINKED_RETRY", 5);
  // One token pair per link, and the link is never lost: the home row is written from the pending row and the pending row deleted in ONE batch (a D1 batch is one
  // transaction, so both happen or neither). Only the call whose insert changed a row issues tokens; a second call for the same code finds no pending row and fails.
  const tokens = { authToken: randomHex(TOKEN_BYTES), privateKey: randomHex(TOKEN_BYTES) };
  const results = await batchLink(db, { codeHash, homeHash }, await hashToken(tokens.authToken), await hashKey(tokens.privateKey), now);
  const written = results[results.length - 2];
  if (written === undefined || written.meta.changes === 0) throw notLinked(FaultCode.NotLinkedFailure, "NOT_LINKED_FAILURE", 6);
  return tokens;
}

/** Expired pending links and homes idle for 400 days go; every link call runs this first, so nothing outlives its time by more than the gap to the next link call. */
export async function purgeExpired(db: D1Database, now: number): Promise<void> {
  const idle = now - IDLE_HOME_MS;
  await batchWithLogins(db, (withLogins) => [
    db.prepare(`DELETE FROM ${PENDING_TABLE} WHERE expires_at < ?1`).bind(now),
    ...(withLogins ? [db.prepare(`DELETE FROM ${LOGIN_TABLE} WHERE home_hash IN (SELECT home_hash FROM ${HOME_TABLE} WHERE last_seen < ?1)`).bind(idle)] : []),
    db.prepare(`DELETE FROM ${HOME_TABLE} WHERE last_seen < ?1`).bind(idle),
  ]);
}

function isMissingLoginsTable(error: unknown): boolean {
  return error instanceof Error && MISSING_LOGINS_TABLE.test(error.message);
}

/**
 * Slice 837: runs a batch that also touches `sonos_logins`. A database where that table was never created (the deploy applies the schema first, so only a hand-run or old database) gets the same batch without it, and every call
 * behaves as before the table existed; a failing statement fails the whole D1 batch, so nothing of the first try is kept. Any other error is thrown.
 */
async function batchWithLogins(db: D1Database, build: (withLogins: boolean) => D1PreparedStatement[]): Promise<D1Result[]> {
  try {
    return await db.batch(build(true));
  } catch (error) {
    if (!isMissingLoginsTable(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-logins-table`);
  }
  return db.batch(build(false));
}

function notLinked(code: typeof FaultCode.NotLinkedFailure | typeof FaultCode.NotLinkedRetry, info: string, sonosError: number): SoapFault {
  return new SoapFault(code, FaultMessage.NotLinked, notLinkedDetail(info, sonosError));
}

function isMissingColumn(error: unknown): boolean {
  return error instanceof Error && MISSING_COLUMN.test(error.message);
}

const MISSING_COLUMN_NAME = /(?:no such column:|has no column named)\s+([\w.]+)/i;

/** Slice 512: the column a "no such column" error names (the first one the statement could not find), or null; a column name is schema, never user data. */
export function missingColumnOf(error: unknown): string | null {
  return error instanceof Error ? (MISSING_COLUMN_NAME.exec(error.message)?.[1] ?? null) : null;
}

/** Slice 512 (s466 review): a fallback log names the column that was really missing, so a half-run ALTER is not reported as the wrong column. */
function warnFallback(name: string, error: unknown): void {
  console.warn(`${D1_ERROR_LOG} fallback=${name} column=${missingColumnOf(error) ?? "unknown"}`);
}

type LinkKey = { readonly codeHash: string; readonly homeHash: string };

// Review 2, finding 1: the batch writes the `proof` column; a database without it (the hand-run ALTER not done yet) gets the same batch without the column, so the link still works (with no proof).
async function batchLink(db: D1Database, key: LinkKey, tokenHash: string, keyHash: string, now: number): Promise<D1Result[]> {
  // Slice 837: the replaced login is kept in the same batch; a database without the `sonos_logins` table links as it did before.
  try {
    return await batchLinkColumns(db, key, tokenHash, keyHash, now, true);
  } catch (error) {
    if (!isMissingLoginsTable(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-logins-table`);
  }
  return batchLinkColumns(db, key, tokenHash, keyHash, now, false);
}

async function batchLinkColumns(db: D1Database, key: LinkKey, tokenHash: string, keyHash: string, now: number, keep: boolean): Promise<D1Result[]> {
  // Slice 466: full columns, then proof without the claim (the Slice 466 ALTERs not run yet), then neither (as Review 2).
  try {
    return await db.batch(linkStatements(db, key, tokenHash, keyHash, now, LinkColumns.WithClaim, keep));
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-claim-column", error);
  }
  try {
    return await db.batch(linkStatements(db, key, tokenHash, keyHash, now, LinkColumns.ProofOnly, keep));
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-proof-column", error);
  }
  return db.batch(linkStatements(db, key, tokenHash, keyHash, now, LinkColumns.Plain, keep));
}

const LinkColumns = { WithClaim: "claim", ProofOnly: "proof", Plain: "plain" } as const;
type LinkColumnSet = (typeof LinkColumns)[keyof typeof LinkColumns];

// One home per subscription: a new home with the same proof replaces the old rows (Slice 415 decision 5). A relink now sets `created_at` again (Slice 771 B2; it was kept before).
// A relink without a proof clears the stored proof and its hash (review 2, finding 4: the app forgets it too, so the two sides agree).
// The statements read the confirmed pending row themselves, so a call that finds none changes nothing; the upsert is always second to last (issueTokens reads its `changes`).
function linkStatements(db: D1Database, key: LinkKey, tokenHash: string, keyHash: string, now: number, set: LinkColumnSet, keep: boolean): D1PreparedStatement[] {
  const confirmed = `code_hash = ?1 AND home_hash = ?2 AND story_language IS NOT NULL AND expires_at >= ?3`;
  const replaced = `home_hash <> ?2 AND proof_hash = (SELECT proof_hash FROM ${PENDING_TABLE} WHERE ${confirmed})`;
  const replace = db.prepare(`DELETE FROM ${HOME_TABLE} WHERE ${replaced}`).bind(key.codeHash, key.homeHash, now);
  // Slice 466: the claim travels with the proof column (the hand-run ALTERs add both).
  const columns = { claim: "proof_hash, proof, claim_hash", proof: "proof_hash, proof", plain: "proof_hash" }[set];
  // Slice 771 B2: a Connect by the app sets `created_at` to the time of that Connect (the reconnect limit counts from it); a renew or an attach by claim never touches it.
  const updates = { claim: "proof_hash = excluded.proof_hash, proof = excluded.proof, claim_hash = excluded.claim_hash, prev_token_hash = NULL, prev_token_at = NULL, prev_proof_hash = NULL, created_at = excluded.created_at", proof: "proof_hash = excluded.proof_hash, proof = excluded.proof, created_at = excluded.created_at", plain: "proof_hash = excluded.proof_hash, created_at = excluded.created_at" }[set];
  const upsert = db
    .prepare(
      `INSERT INTO ${HOME_TABLE} (home_hash, story_language, token_hash, key_hash, ${columns}, created_at, last_seen) ` +
        `SELECT home_hash, story_language, ?4, ?5, ${columns}, ?3, ?3 FROM ${PENDING_TABLE} WHERE ${confirmed} ` +
        `ON CONFLICT(home_hash) DO UPDATE SET story_language = excluded.story_language, token_hash = excluded.token_hash, key_hash = excluded.key_hash, ${updates}, last_seen = excluded.last_seen`,
    )
    .bind(key.codeHash, key.homeHash, now, tokenHash, keyHash);
  const consume = db.prepare(`DELETE FROM ${PENDING_TABLE} WHERE ${confirmed}`).bind(key.codeHash, key.homeHash, now);
  if (!keep) return [replace, upsert, consume];
  // Slice 837: the logins of a replaced home go first (the replace reads the homes table), then the login this link replaces is kept, then the oldest beyond the cap go; all before the upsert, which stays second to last.
  const dropLogins = db.prepare(`DELETE FROM ${LOGIN_TABLE} WHERE home_hash IN (SELECT home_hash FROM ${HOME_TABLE} WHERE ${replaced})`).bind(key.codeHash, key.homeHash, now);
  return [dropLogins, replace, ...keepLoginStatements(db, key, confirmed, now), upsert, consume];
}

/** Slice 837: copies the home's current login (the one the upsert is about to overwrite) into `sonos_logins`, only for a confirmed, unexpired pending link, then trims the home's kept logins to MAX_KEPT_LOGINS (newest first). Hashes only. */
function keepLoginStatements(db: D1Database, key: LinkKey, confirmed: string, now: number): D1PreparedStatement[] {
  const keepCurrent = db
    .prepare(
      `INSERT OR REPLACE INTO ${LOGIN_TABLE} (token_hash, home_hash, key_hash, created_at, proof_hash) SELECT token_hash, home_hash, key_hash, created_at, proof_hash FROM ${HOME_TABLE} ` +
        `WHERE home_hash = ?2 AND EXISTS (SELECT 1 FROM ${PENDING_TABLE} WHERE ${confirmed})`,
    )
    .bind(key.codeHash, key.homeHash, now);
  // Review 1, finding 1: a login is kept only for the subscription it was made under. A link that carries another proof (another person's subscription) drops every kept login of the home that does not carry that proof;
  // a link with no proof changes nothing here (the home then has no subscription, so a kept login gains none).
  const dropOtherProofs = db
    .prepare(`DELETE FROM ${LOGIN_TABLE} WHERE home_hash = ?2 AND EXISTS (SELECT 1 FROM ${PENDING_TABLE} WHERE ${confirmed} AND proof_hash IS NOT NULL AND proof_hash IS NOT ${LOGIN_TABLE}.proof_hash)`)
    .bind(key.codeHash, key.homeHash, now);
  const trim = db
    .prepare(`DELETE FROM ${LOGIN_TABLE} WHERE home_hash = ?2 AND token_hash NOT IN (SELECT token_hash FROM ${LOGIN_TABLE} WHERE home_hash = ?2 ORDER BY created_at DESC, token_hash LIMIT ?4)`)
    .bind(key.codeHash, key.homeHash, now, MAX_KEPT_LOGINS);
  return [keepCurrent, dropOtherProofs, trim];
}

/** The home a request's login token belongs to, or null when the token is not (or no longer) one. Notes a use at most once a day. */
export async function homeFor(db: D1Database, login: LoginToken, now: number, seal: ProofSeal | null = null): Promise<Home | null> {
  const homeHash = await hashHome(login.householdId);
  const row = await homeRowOfLogin(db, homeHash, await hashToken(login.token));
  if (row === null) return null;
  if (now - row.last_seen >= DAY_MS) await db.prepare(`UPDATE ${HOME_TABLE} SET last_seen = ?2 WHERE home_hash = ?1`).bind(homeHash, now).run();
  await resealPlainProof(db, homeHash, row.proof, seal);
  return { homeHash, storyLanguage: row.story_language, proof: await openStoredProof(seal, row.proof), linkedAt: row.created_at };
}

/** Slice 837: the home row whose current login, or a kept login of that household made under the subscription proof the home holds now (review 2: never under another person's), has this token. A database without `sonos_logins` answers for the current login only, as before. */
async function homeRowOfLogin(db: D1Database, homeHash: string, tokenHash: string): Promise<HomeRow | null> {
  try {
    return await homeRow(db, `home_hash = ?1 AND (token_hash = ?2 OR EXISTS (SELECT 1 FROM ${LOGIN_TABLE} l WHERE l.home_hash = ?1 AND l.token_hash = ?2 AND l.proof_hash IS ${HOME_TABLE}.proof_hash))`, [homeHash, tokenHash]);
  } catch (error) {
    if (!isMissingLoginsTable(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-logins-table`);
    return homeRow(db, "home_hash = ?1 AND token_hash = ?2", [homeHash, tokenHash]);
  }
}

/**
 * Slice 469 item 16: a row linked before SONOS_PROOF_KEY existed holds its proof plain; the first read with a seal present rewrites it as `enc1:` (the home row, and any pending row carrying the same plain proof).
 * Best effort: a failed write never fails the read (one log line, error name only), the guard `proof = plain` leaves a row a renew changed meanwhile alone, and nothing happens without a seal or for a sealed row.
 */
async function resealPlainProof(db: D1Database, homeHash: string, stored: string | null, seal: ProofSeal | null): Promise<void> {
  if (seal === null || stored === null || isSealed(stored)) return;
  try {
    const sealed = await seal.seal(stored);
    await db.prepare(`UPDATE ${HOME_TABLE} SET proof = ?2 WHERE home_hash = ?1 AND proof = ?3`).bind(homeHash, sealed, stored).run();
    await db.prepare(`UPDATE ${PENDING_TABLE} SET proof = ?1 WHERE proof = ?2`).bind(sealed, stored).run();
  } catch (error) {
    console.warn(`${D1_ERROR_LOG} fallback=proof-reseal-failed name=${(error as Error)?.name ?? "unknown"}`);
  }
}

/** Slice 439: the home whose Sonos auth token this is (the media file route has no household id, only the token the player sends as `Authorization: Bearer`); null when it is not (or no longer) one. */
export async function homeForToken(db: D1Database, token: string, now: number, seal: ProofSeal | null = null): Promise<Home | null> {
  const tokenHash = await hashToken(token);
  const row = await mediaRow(db, tokenHash, now);
  if (row === null) return null;
  await resealPlainProof(db, row.home_hash, row.proof, seal);
  return { homeHash: row.home_hash, storyLanguage: row.story_language, proof: await openStoredProof(seal, row.proof), linkedAt: row.created_at };
}

// Slice 466: the token a refresh just replaced is still taken here for PREVIOUS_TOKEN_MS (a track queued before the refresh must not get 401). Browse and the other SMAPI calls take only the current token.
// A database without the previous-token columns (the hand-run ALTER not done yet) takes the current token only.
// Slice 837: a kept login of the household (and its own previous token, after a refresh) is taken here too; the home row's language and proof answer.
async function mediaRow(db: D1Database, tokenHash: string, now: number): Promise<HomeRow | null> {
  try {
    return await mediaRowFor(db, tokenHash, now, true);
  } catch (error) {
    if (!isMissingLoginsTable(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-logins-table`);
  }
  return mediaRowFor(db, tokenHash, now, false);
}

async function mediaRowFor(db: D1Database, tokenHash: string, now: number, logins: boolean): Promise<HomeRow | null> {
  const kept = logins ? ` OR EXISTS (SELECT 1 FROM ${LOGIN_TABLE} l WHERE l.home_hash = ${HOME_TABLE}.home_hash AND l.proof_hash IS ${HOME_TABLE}.proof_hash AND (l.token_hash = ?1 OR (l.prev_token_hash = ?1 AND l.prev_token_at >= ?2)))` : "";
  try {
    return await homeRow(db, `(token_hash = ?1 OR (prev_token_hash = ?1 AND prev_token_at >= ?2)${kept})`, [tokenHash, now - PREVIOUS_TOKEN_MS]);
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-previous-token-column`);
    const plainKept = logins ? ` OR EXISTS (SELECT 1 FROM ${LOGIN_TABLE} l WHERE l.home_hash = ${HOME_TABLE}.home_hash AND l.proof_hash IS ${HOME_TABLE}.proof_hash AND l.token_hash = ?1)` : "";
    return homeRow(db, `(token_hash = ?1${plainKept})`, [tokenHash]);
  }
}

interface HomeRow {
  readonly home_hash: string;
  readonly story_language: string;
  readonly last_seen: number;
  readonly created_at: number;
  readonly proof: string | null;
}

const PREVIOUS_TOKEN_COLUMN = /prev_token/i;
const MISSING_COLUMN = /no such column|has no column named/i; // a SELECT or UPDATE says the first, an INSERT the second

// Slice 439 (review 1, finding 4): the `proof` column is added by hand (docs/DEPLOYING.md), so a Worker deployed before that step still reads the home: without the column the home has no proof (its paid books
// play the message) instead of every call faulting. The fallback is reported by one log line, error name only.
async function homeRow(db: D1Database, condition: string, bindings: readonly (string | number)[]): Promise<HomeRow | null> {
  try {
    return await db.prepare(`SELECT home_hash, story_language, last_seen, created_at, proof FROM ${HOME_TABLE} WHERE ${condition}`).bind(...bindings).first<HomeRow>();
  } catch (error) {
    // a missing prev_token column is mediaRow's to handle, not a missing proof column; Slice 512: told by the column the error names, not by words anywhere in the message (a message that echoes the SQL would name prev_token for a media query too)
    if (!isMissingColumn(error) || PREVIOUS_TOKEN_COLUMN.test(missingColumnOf(error) ?? (error as Error).message)) throw error;
    warnFallback("no-proof-column", error);
    const row = await db.prepare(`SELECT home_hash, story_language, last_seen, created_at FROM ${HOME_TABLE} WHERE ${condition}`).bind(...bindings).first<Omit<HomeRow, "proof">>();
    return row === null ? null : { ...row, proof: null };
  }
}

/** refreshAuthToken: new tokens for the home whose current token and key match; null when they do not. */
export async function refreshTokens(db: D1Database, login: LoginToken, now: number): Promise<IssuedTokens | null> {
  if (login.key === null) return null; // Slice 759: only a refresh needs the key
  await purgeExpired(db, now);
  const homeHash = await hashHome(login.householdId);
  const oldToken = await hashToken(login.token);
  const tokens = { authToken: randomHex(TOKEN_BYTES), privateKey: randomHex(TOKEN_BYTES) };
  const bindings = [homeHash, oldToken, await hashKey(login.key), await hashToken(tokens.authToken), await hashKey(tokens.privateKey), now];
  const changes = await refreshRow(db, bindings);
  if (changes === 1) return tokens;
  return (await refreshKeptLogin(db, bindings)) ? tokens : null;
}

/** Slice 837: a refresh by a kept login rotates that login and no other (the home's current login is untouched); its old token is taken by the media route for an hour, and the home is marked seen so it is not purged as idle. False without the table. */
async function refreshKeptLogin(db: D1Database, bindings: readonly (string | number)[]): Promise<boolean> {
  const [homeHash, oldToken, oldKey, newToken, newKey, now] = bindings;
  try {
    const [rotated] = await db.batch([
      db.prepare(`UPDATE ${LOGIN_TABLE} SET prev_token_hash = ?2, prev_token_at = ?6, token_hash = ?4, key_hash = ?5 WHERE home_hash = ?1 AND token_hash = ?2 AND key_hash = ?3 AND proof_hash IS (SELECT proof_hash FROM ${HOME_TABLE} WHERE home_hash = ?1)`).bind(homeHash, oldToken, oldKey, newToken, newKey, now),
      db.prepare(`UPDATE ${HOME_TABLE} SET last_seen = ?3 WHERE home_hash = ?1 AND EXISTS (SELECT 1 FROM ${LOGIN_TABLE} WHERE home_hash = ?1 AND token_hash = ?2)`).bind(homeHash, newToken, now),
    ]);
    return rotated?.meta.changes === 1;
  } catch (error) {
    if (!isMissingLoginsTable(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-logins-table`);
    return false;
  }
}

// Slice 466: the replaced token hash and the time go to prev_token_hash / prev_token_at in the same statement (the media route accepts it for PREVIOUS_TOKEN_MS); without those columns only the new token is written.
async function refreshRow(db: D1Database, bindings: readonly (string | number)[]): Promise<number> {
  const where = `WHERE home_hash = ?1 AND token_hash = ?2 AND key_hash = ?3`;
  try {
    const kept = await db.prepare(`UPDATE ${HOME_TABLE} SET prev_token_hash = ?2, prev_token_at = ?6, token_hash = ?4, key_hash = ?5, last_seen = ?6 ${where}`).bind(...bindings).run();
    return kept.meta.changes;
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-previous-token-column`);
    const plain = await db.prepare(`UPDATE ${HOME_TABLE} SET token_hash = ?4, key_hash = ?5, last_seen = ?6 ${where}`).bind(...bindings).run();
    return plain.meta.changes;
  }
}

/** Saves the story language the grown-up picked in Sonos (`setlang:<code>`); false when the home is gone (unlinked meanwhile), so nothing was saved. */
export async function saveStoryLanguage(db: D1Database, home: Home, language: string): Promise<boolean> {
  const result = await db.prepare(`UPDATE ${HOME_TABLE} SET story_language = ?2 WHERE home_hash = ?1`).bind(home.homeHash, language).run();
  return result.meta.changes > 0;
}

/** Deletes the homes linked with this subscription proof, and any confirmed pending link carrying it; returns how many homes went. */
export async function unlinkProof(db: D1Database, proof: string): Promise<number> {
  const proofHash = await hashProof(proof);
  const results = await batchWithLogins(db, (withLogins) => [
    ...(withLogins ? [db.prepare(`DELETE FROM ${LOGIN_TABLE} WHERE proof_hash = ?1 OR home_hash IN (SELECT home_hash FROM ${HOME_TABLE} WHERE proof_hash = ?1)`).bind(proofHash)] : []),
    db.prepare(`DELETE FROM ${HOME_TABLE} WHERE proof_hash = ?1`).bind(proofHash),
    db.prepare(`DELETE FROM ${PENDING_TABLE} WHERE proof_hash = ?1`).bind(proofHash),
  ]);
  return results[results.length - 2]?.meta.changes ?? 0;
}

/** True when some home is linked with this subscription proof. */
export async function holdsProof(db: D1Database, proof: string): Promise<boolean> {
  return (await db.prepare(`SELECT 1 AS held FROM ${HOME_TABLE} WHERE proof_hash = ?1 LIMIT 1`).bind(await hashProof(proof)).first()) !== null;
}

/**
 * Slice 439: the subscription renewed or changed, so the app sends the new proof with the old one. The home holding the old proof gets the new proof (and its hash). It changes nothing and deletes no
 * home when no home holds the old proof, or when another home already holds the new one (one subscription, one home: that is a relink's job, never a renew's). Returns how many homes were updated.
 * The caller has checked the new proof with the store first (renewCall).
 */
export async function renewProof(db: D1Database, oldProof: string, newProof: string, seal: ProofSeal | null = null): Promise<number> {
  const oldHash = await hashProof(oldProof);
  const newHash = await hashProof(newProof);
  const free = `?1 = ?2 OR NOT EXISTS (SELECT 1 FROM ${HOME_TABLE} WHERE proof_hash = ?2)`;
  return followProof(db, oldHash, newHash, await swapProof(db, "proof_hash = ?1", free, [oldHash, newHash, (await sealForStorage(seal, newProof)) as string]));
}

/**
 * Review 1, finding 1 and review 2, finding 1: after a renew swapped a home's proof, the kept logins that carried the OLD proof carry the new one (else the next link would drop them as another person's). Only those move:
 * a login tagged with anyone else's proof, or none, never gains the subscription, and an attach moves nothing (its kept logins with no proof are dropped at the next link with a proof). Best effort after the swap
 * committed: a failure here only leaves the kept logins on the old hash (they are dropped at the next link), so it is logged by error name and never changes the renew's answer.
 */
async function followProof(db: D1Database, oldHash: string, newHash: string, swapped: number): Promise<number> {
  if (swapped === 0 || oldHash === newHash) return swapped;
  try {
    await db.prepare(`UPDATE ${LOGIN_TABLE} SET proof_hash = ?2 WHERE proof_hash = ?1 AND home_hash IN (SELECT home_hash FROM ${HOME_TABLE} WHERE proof_hash = ?2)`).bind(oldHash, newHash).run();
  } catch (error) {
    if (!isMissingLoginsTable(error)) console.warn(`${D1_ERROR_LOG} error=${error instanceof Error ? error.name : typeof error}`);
  }
  return swapped;
}

/**
 * The swap shared by renew and attach (check-2 #1): the home found by `where` gets the new proof and records the hash of the proof it replaces in `prev_proof_hash` (an UPDATE reads the old row, so `prev_proof_hash = proof_hash`
 * is the replaced hash; swapping a proof for itself keeps the earlier one). A database without that column swaps the same way and records nothing (the repeated-renew answer then falls back to 404, as before).
 */
async function swapProof(db: D1Database, where: string, free: string, bindings: readonly string[]): Promise<number> {
  const statement = (previous: string) => `UPDATE ${HOME_TABLE} SET proof = ?3, proof_hash = ?2${previous} WHERE ${where} AND (${free})`;
  try {
    return (await db.prepare(statement(", prev_proof_hash = CASE WHEN proof_hash = ?2 THEN prev_proof_hash ELSE proof_hash END")).bind(...bindings).run()).meta.changes;
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-prev-proof-column`);
    return (await db.prepare(statement("")).bind(...bindings).run()).meta.changes;
  }
}

/** Check-2 #1: true only when the home holding `newProof` recorded `oldProof` as the proof it replaced, so "already renewed" needs both proofs and a different home never matches. False without the column. */
export async function renewedFrom(db: D1Database, oldProof: string, newProof: string): Promise<boolean> {
  try {
    return (await db.prepare(`SELECT 1 AS done FROM ${HOME_TABLE} WHERE proof_hash = ?1 AND prev_proof_hash = ?2 LIMIT 1`).bind(await hashProof(newProof), await hashProof(oldProof)).first()) !== null;
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    console.warn(`${D1_ERROR_LOG} fallback=no-prev-proof-column`);
    return false;
  }
}

/** True when some home holds the link claim whose hash this is (Slice 466). */
export async function holdsClaim(db: D1Database, claim: string): Promise<boolean> {
  return (await db.prepare(`SELECT 1 AS held FROM ${HOME_TABLE} WHERE claim_hash = ?1 LIMIT 1`).bind(await hashClaim(claim)).first()) !== null;
}

/**
 * Slice 466: attaches (or swaps) the subscription proof of the home that holds this claim, so a home linked without a proof needs no relink when the grown-up subscribes later. As `renewProof`, it changes nothing when another
 * home already holds the proof (one subscription, one home). Returns how many homes were updated. The caller has checked the proof with the store first.
 */
export async function attachProof(db: D1Database, claim: string, proof: string, seal: ProofSeal | null = null): Promise<number> {
  const claimHash = await hashClaim(claim);
  const proofHash = await hashProof(proof);
  const free = `proof_hash = ?2 OR NOT EXISTS (SELECT 1 FROM ${HOME_TABLE} WHERE proof_hash = ?2)`;
  return swapProof(db, "claim_hash = ?1", free, [claimHash, proofHash, (await sealForStorage(seal, proof)) as string]);
}

/** The home of a browse request, or the not-logged-in fault Sonos answers with its re-authorize prompt (Client.AuthTokenExpired). */
export async function requireHome(request: SonosRequest, links: SonosLinks): Promise<Home> {
  const db = requireDb(links);
  const home = request.login === null ? null : await guarded(async () => homeFor(db, request.login as LoginToken, clock(links), await sealOf(links)));
  if (home === null) throw new SoapFault(FaultCode.AuthTokenExpired, FaultMessage.NotLoggedIn);
  return home;
}

/** Slice 759: the fields of a Sonos `userInfo`: one opaque id per linked home, the same after a relink. It is a hash of the stored home hash, so neither the household id nor our row key is given out; no nickname is sent. */
export async function userInfoXml(homeHash: string): Promise<string> {
  return tag("userIdHashCode", await hashUser(homeHash));
}

/** Slice 759: why requireHome refused a call, as a counted step: no login at all, a login with a part missing, a household we never linked, or a linked household with another token. */
export async function refusedLoginStep(request: SonosRequest, sentLogin: boolean, links: SonosLinks): Promise<LinkStepName> {
  if (request.login === null) return sentLogin ? LinkStep.LoginPartial : LinkStep.LoginMissing;
  const homeHash = await hashHome(request.login.householdId);
  return (await homeRow(requireDb(links), "home_hash = ?1", [homeHash])) === null ? LinkStep.LoginOtherHome : LinkStep.LoginOldToken;
}

function tokensXml(tokens: IssuedTokens): string {
  return [tag("authToken", tokens.authToken), tag("privateKey", tokens.privateKey)].join("");
}

// The page Sonos opens: the Dino site's link page with the link code. It is reached by its file path, which needs no Worker route (site/dino/sonos-link.html).
function linkPageUrl(origin: string, code: string): string {
  return `${origin}${LINK_PAGE_PATH}?code=${code}`;
}

// Slice 766 item 6: the appUrl with every field Sonos lists for it (code, scope, client_id, response_type, state, redirect_uri), each percent-encoded once; the page and the app read `code` and ignore the rest.
// Slice 771 F1: `state` is left out when the callback has none.
function appUrlOf(origin: string, code: string, callback: string): string {
  const state = stateOf(callback);
  const fields = [
    ["code", code], ["scope", APP_URL_SCOPE], ["client_id", APP_URL_CLIENT_ID], ["response_type", APP_URL_RESPONSE_TYPE],
    ...(state === null ? [] : [["state", state]]), ["redirect_uri", redirectUriOf(callback)],
  ];
  return `${origin}${LINK_PAGE_PATH}?${fields.map(([name, value]) => `${name}=${encodeURIComponent(value as string)}`).join("&")}`;
}

function appLinkXml(origin: string, code: string, callback: string): string {
  const url = escapeXml(appUrlOf(origin, code, callback));
  const deviceLink = `<deviceLink><regUrl>${escapeXml(linkPageUrl(origin, code))}</regUrl>${tag("linkCode", code)}${tag("showLinkCode", false)}</deviceLink>`;
  return `<authorizeAccount><appUrl>${url}</appUrl>${tag("appUrlStringId", APP_URL_STRING_ID)}${deviceLink}</authorizeAccount>`;
}

/** Why a getAppLink is refused before anything is stored (Slice 766 item 7), or null when it can go on. A callback with no state goes on (Slice 771 F1); one whose state cannot be decoded is a bad callback. */
function appLinkRefusal(request: SonosRequest): RefusalReasonName | null {
  if (!validHousehold(request.householdId)) return RefusalReason.NoHousehold;
  if (!isSonosCallback(request.callbackPath)) return RefusalReason.BadCallback;
  return rawStateOf(request.callbackPath) !== "" && stateOf(request.callbackPath) === null ? RefusalReason.BadCallback : null;
}

/** A SOAP fault the work throws is counted as a refusal of `call` (a database fault as `unavailable`, a failed token as `not_linked`), then thrown again unchanged. */
async function refusing<T>(call: typeof RefusedCall.AppLink | typeof RefusedCall.Token, note: NoteRefusal | undefined, work: () => Promise<T>): Promise<T> {
  try {
    return await work();
  } catch (error) {
    if (error instanceof SoapFault && error.code === FaultCode.Unavailable) note?.(call, RefusalReason.Unavailable);
    if (error instanceof SoapFault && error.code === FaultCode.NotLinkedFailure) note?.(call, RefusalReason.NotLinked);
    throw error;
  }
}

async function getAppLink(request: SonosRequest, links: SonosLinks, origin: string, note?: NoteRefusal): Promise<Response> {
  const refusal = appLinkRefusal(request);
  if (refusal !== null) {
    note?.(RefusedCall.AppLink, refusal);
    throw new SoapFault(FaultCode.Unknown, FaultMessage.BadLink);
  }
  const db = requireDb(links);
  const householdId = request.householdId as string;
  const callback = request.callbackPath as string;
  const code = await refusing(RefusedCall.AppLink, note, () => guarded(() => startLink(db, householdId, callback, clock(links))));
  return resultResponse(SonosAction.GetAppLink, appLinkXml(origin, code, callback));
}

/** Slice 771 B2: when the home with this hash last connected (epoch ms), or null for a home that is not linked. Read only when the rule is on. */
async function linkedAtOf(db: D1Database, homeHash: string): Promise<number | null> {
  return (await db.prepare(`SELECT created_at FROM ${HOME_TABLE} WHERE home_hash = ?1`).bind(homeHash).first<{ created_at: number }>())?.created_at ?? null;
}

/** Slice 771 B2: the connect time of the home whose current token this is (a refresh needs the same token it replaces), or null. */
async function linkedAtOfLogin(db: D1Database, login: LoginToken): Promise<number | null> {
  return (await homeRowOfLogin(db, await hashHome(login.householdId), await hashToken(login.token)))?.created_at ?? null;
}

function isOverLimit(linkedAt: number | null, links: SonosLinks): boolean {
  const rule = links.rule;
  return rule !== undefined && rule.needsPlus && linkedAt !== null && clock(links) >= addCalendarMonths(linkedAt, rule.relinkMonths);
}

async function getDeviceAuthToken(request: SonosRequest, links: SonosLinks, note?: NoteRefusal, noteStep?: NoteStep): Promise<Response> {
  if (!validHousehold(request.householdId) || request.linkCode === null || !LINK_CODE_PATTERN.test(request.linkCode)) {
    note?.(RefusedCall.Token, RefusalReason.BadRequest);
    throw notLinked(FaultCode.NotLinkedFailure, "NOT_LINKED_FAILURE", 6);
  }
  const db = requireDb(links);
  const householdId = request.householdId;
  const linkCode = request.linkCode;
  const wasOver = links.rule?.needsPlus === true && isOverLimit(await guarded(async () => linkedAtOf(db, await hashHome(householdId))), links);
  const tokens = await refusing(RefusedCall.Token, note, () => guarded(() => issueTokens(db, householdId, linkCode, clock(links))));
  if (wasOver) noteStep?.(LinkStep.ReconnectDone);
  const userInfo = `<userInfo>${await userInfoXml(await hashHome(householdId))}</userInfo>`; // Slice 759: the same id getUserInfo gives, so Sonos can match the account it just added
  return resultResponse(SonosAction.GetDeviceAuthToken, `${tokensXml(tokens)}${userInfo}`);
}

async function refreshAuthToken(request: SonosRequest, links: SonosLinks, note?: NoteRefusal, noteStep?: NoteStep): Promise<Response> {
  const db = requireDb(links);
  const login = request.login;
  // Slice 771 B2: a home over the reconnect limit is asked to connect again (Client.AuthTokenExpired shows Sonos's reauthorization); its row and tokens stay until that Connect replaces them. Nothing is refused while the paid-books switch is off.
  if (login !== null && links.rule?.needsPlus === true && isOverLimit(await guarded(() => linkedAtOfLogin(db, login)), links) && !(await paidBooksOff(links, `home:${await hashHome(login.householdId)}`))) { // the same key homeKeyOf gives
    note?.(RefusedCall.Token, RefusalReason.ThreeMonths);
    noteStep?.(LinkStep.ReconnectAsked);
    throw new SoapFault(FaultCode.AuthTokenExpired, FaultMessage.NotLoggedIn);
  }
  const tokens = login === null ? null : await guarded(() => refreshTokens(db, login, clock(links)));
  if (tokens === null) {
    noteRefusedRefresh(request, links, noteStep);
    throw new SoapFault(FaultCode.AuthTokenExpired, FaultMessage.NotLoggedIn);
  }
  return resultResponse(SonosAction.RefreshAuthToken, tokensXml(tokens));
}

/** Slice 780: a refused refresh is counted with its login reason too (no login, no key, a household we never linked, or an old token). Best effort: a failed read never changes the answer. */
function noteRefusedRefresh(request: SonosRequest, links: SonosLinks, noteStep?: NoteStep): void {
  if (noteStep === undefined) return;
  const login = request.login;
  noteStep(login === null ? LinkStep.LoginMissing : login.key === null ? LinkStep.LoginPartial : () => refusedLoginStep(request, true, links)); // the D1 read is the caller's to run after its switch, never awaited here
}

/** The three SMAPI link calls (the caller checked `isLinkAction`). */
export function answerLinkAction(request: SonosRequest, links: SonosLinks, origin: string, note?: NoteRefusal, noteStep?: NoteStep): Promise<Response> {
  if (request.action === SonosAction.GetAppLink) return getAppLink(request, links, origin, note);
  if (request.action === SonosAction.GetDeviceAuthToken) return getDeviceAuthToken(request, links, note, noteStep);
  return refreshAuthToken(request, links, note, noteStep);
}

function jsonResponse(status: number, body: Readonly<Record<string, unknown>>): Response {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": JSON_CONTENT_TYPE, "Cache-Control": "no-store" } });
}

function badRequest(): Response {
  return jsonResponse(400, { error: "bad_request" });
}

function stringField(body: unknown, name: string): string | null {
  const value = typeof body === "object" && body !== null ? (body as Record<string, unknown>)[name] : undefined;
  return typeof value === "string" ? value : null;
}

function confirmBodyOf(body: unknown): ConfirmBody | null {
  const code = stringField(body, "code");
  const language = stringField(body, "language");
  const proof = stringField(body, "proof");
  const claim = stringField(body, "claim");
  if (code === null || !LINK_CODE_PATTERN.test(code) || language === null || !STORY_LANGUAGES.includes(language)) return null;
  if (proof !== null && !PROOF_PATTERN.test(proof)) return null;
  if (claim !== null && !LINK_CODE_PATTERN.test(claim)) return null;
  return { code, language, proof, claim };
}

/** The refusal for a proof the store did not confirm as active: 403 for a lapsed or unknown one, 429 over the client's store-call limit, 503 when the store cannot be asked; null for an active one. */
function refusalOf(check: ProofCheckName): Response | null {
  if (check === ProofCheck.Active) return null;
  if (check === ProofCheck.Inactive) return jsonResponse(403, { error: INACTIVE_ERROR });
  return check === ProofCheck.Limited ? jsonResponse(429, { error: "rate_limited" }) : jsonResponse(503, { error: "unavailable" });
}

async function confirmCall(body: unknown, db: D1Database, links: SonosLinks, request: Request): Promise<Response> {
  const sent = confirmBodyOf(body);
  if (sent === null) return badRequest();
  if (sent.proof !== null && !isSubscriptionProof(sent.proof)) return jsonResponse(400, { error: NOT_SUBSCRIPTION_ERROR });
  // Review 1, finding 3: the store confirms the proof before it is kept, so a made-up proof never becomes a stored one.
  // Review 2, finding 2: with the paid-books switch off the store is not asked and the proof is not stored: the home links with the free books, exactly as one without a subscription.
  // Slice 771 B2: with "Sonos needs Plus" on, a Connect with no proof is refused with its own reason and stores nothing (unless the paid-books switch is off: then nothing is refused).
  if (sent.proof === null && links.rule?.needsPlus === true && !(await paidBooksOff(links, clientKeyOf(request)))) return jsonResponse(403, { error: PLUS_NEEDED_ERROR });
  const detail = sent.proof === null ? { check: ProofCheck.Active, expiresAt: null } : await checkProofDetail(sent.proof, links, clientKeyOf(request));
  const check = detail.check;
  const refused = check === ProofCheck.Off ? null : refusalOf(check);
  if (refused !== null) return refused;
  const confirm = check === ProofCheck.Off ? { ...sent, proof: null } : sent;
  const linked = await confirmLink(db, confirm, clock(links), await sealOf(links));
  if (linked === null) return jsonResponse(404, { error: "unknown_link" });
  return jsonResponse(200, { callback: linked.callback, proofStored: linked.proofStored, claimStored: linked.claimStored, ...datesOf(links, check === ProofCheck.Active ? detail.expiresAt : null) });
}

/** Slice 771 B3: the plan's end (only when the store gave one: never a guess) and the next reconnect date (this Connect plus the limit's calendar months), both ISO times. */
function datesOf(links: SonosLinks, planEndsAt: string | null): Readonly<Record<string, string>> {
  const next = new Date(addCalendarMonths(clock(links), links.rule?.relinkMonths ?? DEFAULT_RELINK_MONTHS)).toISOString();
  return planEndsAt === null ? { nextReconnectAt: next } : { planEndsAt, nextReconnectAt: next };
}

async function unlinkCall(body: unknown, db: D1Database, now: number): Promise<Response> {
  const proof = stringField(body, "proof");
  if (proof === null || !PROOF_PATTERN.test(proof)) return badRequest();
  await purgeExpired(db, now);
  return jsonResponse(200, { removed: await unlinkProof(db, proof) });
}

/** Slice 466: the home holding `claim` is found by the claim, not by an old proof, so a home linked without a proof can be given one. Null means the database has no claim column (renewHomeOf then falls back to the old proof, or answers 503). */
async function holdsClaimSafely(db: D1Database, claim: string): Promise<boolean | null> {
  try {
    return await holdsClaim(db, claim);
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-claim-column", error);
    return null;
  }
}

/** True when an unexpired pending link row holds this claim: the home is being linked, the Sonos callback has not run yet. A pending table without the claim column holds none. */
async function holdsPendingClaim(db: D1Database, claim: string, now: number): Promise<boolean> {
  try {
    return (await db.prepare(`SELECT 1 AS held FROM ${PENDING_TABLE} WHERE claim_hash = ?1 AND expires_at >= ?2 LIMIT 1`).bind(await hashClaim(claim), now).first()) !== null;
  } catch (error) {
    if (!isMissingColumn(error)) throw error;
    warnFallback("no-claim-column", error);
    return false;
  }
}

/** `answer` is what a call finding no home gets; `repeat` says the call named both proofs, so it may be a repeated renew whose swap already happened (renewCall asks the store first, then `renewedFrom`). */
type RenewHome = { readonly found: true; readonly byClaim: boolean } | { readonly found: false; readonly answer: Response; readonly repeat: boolean };

/**
 * Review finding 2: the home a renew is for. A claim is tried first; a claim that no home holds, or a database without the claim column, falls back to the old proof when the app sent one (the same home, found the old way),
 * so a missing column or a claim the Worker never stored never makes the app forget a home that exists. With no old proof to fall back on, a missing column answers 503 (the app tries again) and an unknown claim 404.
 * When the claim matches, the old proof is not looked at (s466 review, pr-1437-check-2 #7): the claim is a secret of 128 random bits kept in the app's SecureStorage, so only the app that linked the home can use it, and the new proof was already confirmed by the store.
 */
async function renewHomeOf(db: D1Database, claim: string | null, oldProof: string | null, now: number): Promise<RenewHome> {
  const byClaim = claim === null ? false : await holdsClaimSafely(db, claim);
  if (byClaim === true) return { found: true, byClaim: true };
  if (oldProof !== null && (await holdsProof(db, oldProof))) return { found: true, byClaim: false };
  const repeat = oldProof !== null;
  if (byClaim === null && !repeat) return { found: false, answer: jsonResponse(503, { error: "unavailable" }), repeat };
  // Slice 512 (s466 check pass): a claim-only call whose claim no home holds says so (`unknown_claim`), so the app drops that claim; `unknown_home` stays the answer for an old proof, which can prove a home gone.
  // Review 1 #2: a claim the Sonos callback has not yet turned into a home is held by the pending link row; that is still "unknown_home" (the app keeps its claim and retries), never "unknown_claim".
  if (byClaim === false && !repeat && claim !== null && !(await holdsPendingClaim(db, claim, now))) return { found: false, answer: jsonResponse(404, { error: NO_CLAIM_ERROR }), repeat };
  return { found: false, answer: jsonResponse(404, { error: NO_HOME_ERROR }), repeat };
}

const RENEW_LOOKUPS_PER_WINDOW = 20;
const RENEW_LOOKUP_WINDOW_MS = 60_000;
const MAX_RENEW_CLIENTS = 500;
const renewLookups = new Map<string, { readonly windowStart: number; readonly count: number }>();

/** Slice 512 (s466 check pass): a per-client limit on the D1 lookups a renew makes before the store check (which has its own limit), counted per isolate; over it the call answers 429 and the app tries after its next store read. */
function renewLookupAllowed(clientKey: string, now: number): boolean {
  const kept = renewLookups.get(clientKey);
  const fresh = kept === undefined || now - kept.windowStart >= RENEW_LOOKUP_WINDOW_MS;
  const count = fresh ? 1 : kept.count + 1;
  if (fresh && renewLookups.size >= MAX_RENEW_CLIENTS) renewLookups.delete(renewLookups.keys().next().value as string);
  renewLookups.set(clientKey, { windowStart: fresh ? now : (kept as { windowStart: number }).windowStart, count });
  return count <= RENEW_LOOKUPS_PER_WINDOW;
}

async function renewCall(body: unknown, db: D1Database, links: SonosLinks, request: Request): Promise<Response> {
  const oldProof = stringField(body, "oldProof");
  const newProof = stringField(body, "newProof");
  const claim = stringField(body, "claim");
  if (newProof === null || !PROOF_PATTERN.test(newProof) || (claim === null && oldProof === null)) return badRequest();
  if (claim !== null && !LINK_CODE_PATTERN.test(claim)) return badRequest();
  if (oldProof !== null && !PROOF_PATTERN.test(oldProof)) return badRequest();
  if ((oldProof !== null && !isSubscriptionProof(oldProof)) || !isSubscriptionProof(newProof)) return jsonResponse(400, { error: NOT_SUBSCRIPTION_ERROR });
  if (!renewLookupAllowed(clientKeyOf(request), clock(links))) return jsonResponse(429, { error: "rate_limited" });
  if (claim !== null && links.renewLimit !== undefined && !(await links.renewLimit(await hashClaim(claim)))) return jsonResponse(429, { error: "rate_limited" });
  await purgeExpired(db, clock(links));
  const home = await renewHomeOf(db, claim, oldProof, clock(links));
  // Review high #1: a caller with no old proof, or one whose old/new pair never swapped, has nothing to repeat: it gets the 404 without a store call. Only a real repeat goes on to the store check below.
  if (!home.found && (!home.repeat || !(await renewedFrom(db, oldProof as string, newProof)))) return home.answer;
  // Review 1, finding 1: the stored proof is replaced only by one the store confirms as active; anything else refuses and changes nothing.
  // Review 2, finding 2: with the paid-books switch off there is nothing to swap; the app reads this status as "nothing to do" (never a 503 it would retry).
  // Check-2 #1 and #2: this runs before any "already renewed" answer, so that answer is throttled by the store-call limit and never hides the paid-books switch.
  const check = await checkProof(newProof, links, clientKeyOf(request));
  if (check === ProofCheck.Off) return jsonResponse(200, { renewed: 0, status: PAID_BOOKS_OFF });
  const unconfirmed = refusalOf(check);
  if (unconfirmed !== null) return unconfirmed;
  if (!home.found) return jsonResponse(200, { renewed: 0 }); // a repeat of a swap that already happened (renewedFrom said so above): only a caller who knows both proofs gets "done"
  const seal = await sealOf(links);
  const renewed = home.byClaim ? await attachProof(db, claim as string, newProof, seal) : await renewProof(db, oldProof as string, newProof, seal);
  return renewed === 0 ? jsonResponse(409, { error: PROOF_TAKEN_ERROR }) : jsonResponse(200, { renewed });
}

async function parseJson(request: Request): Promise<unknown> {
  const text = await readBoundedText(request);
  if (text === null) return null;
  try {
    return JSON.parse(text) as unknown;
  } catch {
    // no-fallback: a body that is not JSON is a bad request, answered below
    return null;
  }
}

/** Slice 479 B2: the confirm call, counted as `confirm_ok` (200) or `confirm_refused` (any other answer), with the app version when the body carries one. Nothing of the body but its version is read. */
async function countedConfirm(body: unknown, db: D1Database, links: SonosLinks, request: Request, usage: SpeakerUsage | undefined): Promise<Response> {
  const response = await confirmCall(body, db, links, request);
  const version = stringField(body, "version");
  void recordLinkStep(usage, response.status === 200 ? LinkStep.ConfirmOk : LinkStep.ConfirmRefused, request, version);
  if (response.status !== 200) void recordLinkRefusal(usage, RefusedCall.Confirm, await confirmRefusalOf(response), request, version);
  return response;
}

/** Slice 766 item 7: the closed reason of a refused confirm, from its status and the error word the answer carries (nothing else of the answer is read). */
async function confirmRefusalOf(response: Response): Promise<RefusalReasonName> {
  if (response.status === 403) return stringField(await response.clone().json().catch(() => null), "error") === PLUS_NEEDED_ERROR ? RefusalReason.NoPlan : RefusalReason.SubscriptionInactive; // no-fallback: an unreadable body is the older reason
  if (response.status === 404) return RefusalReason.UnknownLink;
  if (response.status === 429) return RefusalReason.RateLimited;
  if (response.status !== 400) return RefusalReason.Unavailable;
  const error = stringField(await response.clone().json().catch(() => null), "error"); // no-fallback: an unreadable body is a plain bad request
  return error === NOT_SUBSCRIPTION_ERROR ? RefusalReason.NotSubscription : RefusalReason.BadRequest;
}

/** The Dino app's calls (`confirm`, `unlink`): JSON in, JSON out; a failure of D1 is 503 and logged by name only. */
export async function handleLinkApi(request: Request, links: SonosLinks, usage?: SpeakerUsage): Promise<Response> {
  const body = await parseJson(request);
  const op = stringField(body, "op");
  if (op !== LinkOp.Confirm && op !== LinkOp.Unlink && op !== LinkOp.Renew) return badRequest();
  if (links.db === undefined) return jsonResponse(503, { error: "unavailable" });
  try {
    if (op === LinkOp.Confirm) return await countedConfirm(body, links.db, links, request, usage);
    return op === LinkOp.Renew ? await renewCall(body, links.db, links, request) : await unlinkCall(body, links.db, clock(links));
  } catch (error) {
    console.warn(`${D1_ERROR_LOG} error=${error instanceof Error ? error.name : typeof error}`);
    if (op === LinkOp.Confirm) {
      void recordLinkRefusal(usage, RefusedCall.Confirm, RefusalReason.Unavailable, request, stringField(body, "version"));
      void recordLinkStep(usage, LinkStep.ConfirmRefused, request, stringField(body, "version")); // Slice 780: a confirm that threw is a refused one too, so older numbers compare
    }
    return jsonResponse(503, { error: "unavailable" });
  }
}

interface StoryLanguageWords {
  /** "Story language: {name}" */
  readonly row: string;
  readonly tap: string;
  readonly current: string;
}

// The words of the story-language row and its picker, in the 15 app languages. English and Farsi are the mock's (docs/design/sonos/, SET-Home, SET-Pick, SET-FA-Home); the rest are translated from them.
const WORDS: Readonly<Record<string, StoryLanguageWords>> = {
  en: { row: "Story language: {name}", tap: "Tap to change · saved for your home", current: "current" },
  fa: { row: "زبان قصه‌ها: {name}", tap: "برای تغییر بزنید · برای خانه‌ی شما ذخیره می‌شود", current: "فعلی" },
  ar: { row: "لغة القصص: {name}", tap: "اضغط للتغيير · محفوظة لمنزلك", current: "الحالية" },
  da: { row: "Historiernes sprog: {name}", tap: "Tryk for at ændre · gemt for dit hjem", current: "nuværende" },
  de: { row: "Sprache der Geschichten: {name}", tap: "Zum Ändern tippen · für Ihr Zuhause gespeichert", current: "aktuell" },
  es: { row: "Idioma de los cuentos: {name}", tap: "Toca para cambiar · guardado para tu hogar", current: "actual" },
  fi: { row: "Tarinoiden kieli: {name}", tap: "Vaihda napauttamalla · tallennettu kotiisi", current: "nykyinen" },
  fr: { row: "Langue des histoires : {name}", tap: "Touchez pour changer · enregistrée pour votre foyer", current: "actuelle" },
  it: { row: "Lingua delle storie: {name}", tap: "Tocca per cambiare · salvata per la tua casa", current: "attuale" },
  ja: { row: "お話の言語：{name}", tap: "タップして変更 · このホームに保存されます", current: "現在" },
  nb: { row: "Historienes språk: {name}", tap: "Trykk for å endre · lagret for hjemmet ditt", current: "gjeldende" },
  nl: { row: "Taal van de verhalen: {name}", tap: "Tik om te wijzigen · bewaard voor jouw huis", current: "huidig" },
  pl: { row: "Język bajek: {name}", tap: "Dotknij, aby zmienić · zapisane dla Twojego domu", current: "obecny" },
  pt: { row: "Idioma das histórias: {name}", tap: "Toque para mudar · guardado para a sua casa", current: "atual" },
  ro: { row: "Limba poveștilor: {name}", tap: "Atinge pentru a schimba · salvată pentru casa ta", current: "actuală" },
  ru: { row: "Язык историй: {name}", tap: "Нажмите, чтобы изменить · сохранено для вашего дома", current: "текущий" },
  uk: { row: "Мова історій: {name}", tap: "Торкніться, щоб змінити · збережено для вашого дому", current: "поточна" },
  ko: { row: "이야기 언어: {name}", tap: "눌러서 바꾸기 · 우리 집에 저장됨", current: "현재" },
  hi: { row: "कहानियों की भाषा: {name}", tap: "बदलने के लिए दबाएँ · आपके घर के लिए सहेजी गई", current: "अभी यही" },
  sv: { row: "Berättelsernas språk: {name}", tap: "Tryck för att ändra · sparat för ditt hem", current: "nuvarande" },
  tr: { row: "Masal dili: {name}", tap: "Değiştirmek için dokunun · eviniz için kaydedilir", current: "seçili" },
  zh: { row: "故事语言：{name}", tap: "点按更改 · 已为你的家保存", current: "当前" },
};

// The mock names these two in English as "Farsi" and "Norwegian" (SET-Pick); the platform's language data says "Persian" and "Norwegian Bokmål".
const MOCK_ENGLISH_NAMES: Readonly<Record<string, string>> = { fa: "Farsi", nb: "Norwegian" };
const ENGLISH = "en";

/** A language's name in the phone's language (`label`), with the mock's English names for Farsi and Norwegian; `platformName` is the platform's answer. */
export function languageNameFor(code: string, label: string, platformName: string): string {
  return (label === ENGLISH ? MOCK_ENGLISH_NAMES[code] : undefined) ?? platformName;
}

function wordsFor(label: string): StoryLanguageWords {
  return WORDS[label] ?? (WORDS.en as StoryLanguageWords);
}

/** "Story language: English" in the phone's language (`label`), with the language named in that language. */
export function storyLanguageTitle(label: string, languageName: string): string {
  return wordsFor(label).row.replace("{name}", languageName);
}

/** "Tap to change · saved for your home". */
export function storyLanguageTap(label: string): string {
  return wordsFor(label).tap;
}

/** The word under the saved language in the picker ("English · current"). */
export function currentWord(label: string): string {
  return wordsFor(label).current;
}
