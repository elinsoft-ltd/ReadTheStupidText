// Slice 479 B2: each step of linking a Sonos home to Dino, and every fault the Sonos service returns, counted in `dino_usage` so a stuck link can be read from
// live data instead of guessed. A row is platform `sonos`, event `sonos_link` (detail = the step) or `sonos_fault` (detail = fault code, a colon, the SOAP method).
// Nothing that names a home is read: no household id, token, proof, claim or link code; only the step or fault, the app version when the confirm body carries one,
// and the connection's country like every row. Same switch as every count (`telemetry.enabled`), never throws, and with `defer` it never delays the answer.
// Production only: the dataset binding is absent in the workers.dev config and in tests, which write nothing. Kept free of enums and parameter properties for node's type stripping.

import { NO_CONTEXT, NO_EXTRA_FIELDS, countryOf, isUnstampedVersion, matches, requestCountry, runTee, toDataPoint, VERSION_PATTERN } from "./events.ts";
import type { UsageEvent } from "./events.ts";
import type { SpeakerUsage } from "./speaker-usage.ts";
import { SonosAction } from "./sonos-soap.ts";

export const SONOS_PLATFORM = "sonos";
export const SONOS_LINK_EVENT = "sonos_link";
export const SONOS_FAULT_EVENT = "sonos_fault";

/** The linking steps counted: Sonos asked for the app link, the app confirmed or was refused, Sonos fetched the tokens (retry, ok, failed) or refreshed them, and reported an account action (sent once it has added the account; Slice 759). */
export const LinkStep = {
  AppLink: "app_link",
  ConfirmOk: "confirm_ok",
  ConfirmRefused: "confirm_refused",
  TokenRetry: "token_retry",
  TokenOk: "token_ok",
  TokenFailed: "token_failed",
  Refresh: "refresh",
  AccountReported: "account_reported",
  // Slice 759: why a call's login was refused (beside its Client.AuthTokenExpired fault row).
  LoginMissing: "login_missing",
  LoginPartial: "login_partial",
  LoginOtherHome: "login_other_home",
  LoginOldToken: "login_old_token",
} as const;
export type LinkStepName = (typeof LinkStep)[keyof typeof LinkStep];

const NO_BOOK_SOURCE = "none";
const NO_VERSION = "";
const FULL_WEIGHT = 1;
const ISO_DAY_LENGTH = 10;
const DETAIL_SEPARATOR = ":";
const UNPARSED_METHOD = "unparsed";
/** Sonos SMAPI actions this service does not answer: the rest of portType SonosSoap in the Sonos WSDL 1.19.6 (read 2026-12-26). */
const UNANSWERED_SMAPI_ACTIONS = [
  "getSessionId", "getExtendedMetadataText", "rateItem", "createItem", "deleteItem", "getScrollIndices",
  "reportStatus", "setPlayedSeconds", "reportPlaySeconds", "reportPlayStatus", "getDeviceLinkCode",
  "getContentKey", "createContainer", "addToContainer", "renameContainer", "deleteContainer", "removeFromContainer", "reorderContainer",
] as const;
/** The only method names a fault row may carry: every SMAPI action, the answered ones from `SonosAction` (`sonos-soap.ts`) plus the unanswered ones above. The name comes from an unauthenticated body, so anything else (exact case) is `unparsed`. */
const KNOWN_METHODS: ReadonlySet<string> = new Set<string>([...Object.values(SonosAction), ...UNANSWERED_SMAPI_ACTIONS]);

function baseEvent(name: string, detail: string, version: string, now: Date): UsageEvent {
  return { ...NO_EXTRA_FIELDS, name, book: "", language: "", source: NO_BOOK_SOURCE, hasRecording: false, version, platform: SONOS_PLATFORM, day: now.toISOString().slice(0, ISO_DAY_LENGTH), sampleRate: FULL_WEIGHT, detail };
}

/** The row for a linking step. `version` is the app version from a confirm body; anything that is not a dotted version is dropped. */
export function linkStepEvent(step: LinkStepName, version: string | null, now: Date): UsageEvent {
  return baseEvent(SONOS_LINK_EVENT, step, matches(VERSION_PATTERN, version) ? version : NO_VERSION, now);
}

/** The row for a fault: `Client.AuthTokenExpired:getMetadata`. A method that is not a Sonos SMAPI action (a made-up SOAP action) is counted as `unparsed`. */
export function faultEvent(code: string, method: string | null, now: Date): UsageEvent {
  const known = method !== null && KNOWN_METHODS.has(method) ? method : UNPARSED_METHOD;
  return baseEvent(SONOS_FAULT_EVENT, `${code}${DETAIL_SEPARATOR}${known}`, NO_VERSION, now);
}

async function write(usage: SpeakerUsage | undefined, event: UsageEvent, request: Request): Promise<boolean> {
  if (usage === undefined || usage.dataset === undefined) return false;
  try {
    if (!(await usage.telemetryEnabled())) return false;
    const context = { ...NO_CONTEXT, country: countryOf(requestCountry(request)) };
    usage.dataset.writeDataPoint(toDataPoint(event, context));
    runTee(usage.tee, [{ event, context }]);
    return true;
  } catch {
    // no-fallback: a failed count must never fail the Sonos call; counts are best effort like the apps'
    return false;
  }
}

/** Counts one row after the answer: handed to `usage.defer` (ctx.waitUntil) when there is one, otherwise started and left to finish. Returns the work so a test can await it. */
function count(usage: SpeakerUsage | undefined, event: UsageEvent, request: Request): Promise<boolean> {
  const work = write(usage, event, request);
  usage?.defer?.(work);
  return work;
}

/** A step confirmed by a test or dev build (a well-formed version that `isUnstampedVersion` refuses, Slice 639) is not counted at all; one with no usable version still is. */
export function recordLinkStep(usage: SpeakerUsage | undefined, step: LinkStepName, request: Request, version: string | null = null, now: Date = new Date()): Promise<boolean> {
  if (matches(VERSION_PATTERN, version) && isUnstampedVersion(version)) return Promise.resolve(false);
  return count(usage, linkStepEvent(step, version, now), request);
}

export function recordSonosFault(usage: SpeakerUsage | undefined, code: string, method: string | null, request: Request, now: Date = new Date()): Promise<boolean> {
  return count(usage, faultEvent(code, method, now), request);
}
