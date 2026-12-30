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
  // Slice 759: why a call's login was refused (beside its Client.AuthTokenExpired fault row), for a browse and, since Slice 780, for a refused refreshAuthToken.
  // How to read the counts (Slice 780): `login_other_home` means "no linked home for this household", so a home that was unlinked or purged counts there too;
  // `refused:app_link:no_state` is in old rows only ("Reauthorize account" sends a callback with no state, accepted since Slice 771 F1); `refused:confirm:*` counts refused calls, not failed adds, so a first
  // refused call of a link that then succeeds is in it; a confirm that throws writes `refused:confirm:unavailable` and `confirm_refused`.
  LoginMissing: "login_missing",
  LoginPartial: "login_partial",
  LoginOtherHome: "login_other_home",
  LoginOldToken: "login_old_token",
  // Slice 771 B4: a home reached the reconnect limit and was asked to connect again, and a home that was over it connected again.
  ReconnectAsked: "reconnect_asked",
  ReconnectDone: "reconnect_done",
} as const;
export type LinkStepName = (typeof LinkStep)[keyof typeof LinkStep];

/**
 * Slice 766 item 7: the links the flow refuses, each with a closed list of reasons (`sonos_link` detail `refused:<call>:<reason>`). Never an address, a code, a state or a household.
 * `confirm_refused` and `token_failed` are still written beside these, so older numbers compare.
 */
export const RefusedCall = { AppLink: "app_link", Confirm: "confirm", Token: "token", Play: "play", Browse: "browse" } as const;
export type RefusedCallName = (typeof RefusedCall)[keyof typeof RefusedCall];
export const RefusalReason = {
  NoHousehold: "no_household",
  BadCallback: "bad_callback",
  NoState: "no_state",
  BadRequest: "bad_request",
  NotSubscription: "not_subscription",
  SubscriptionInactive: "subscription_inactive",
  UnknownLink: "unknown_link",
  RateLimited: "rate_limited",
  NotLinked: "not_linked",
  Unavailable: "unavailable",
  // Slice 771 B4: "Sonos needs Plus" (a reason is a name only, never a home, token or proof).
  NoPlan: "no_plan",
  NoProof: "no_proof",
  Ended: "ended",
  ThreeMonths: "three_months",
  StoreNotReached: "store_not_reached",
} as const;
export type RefusalReasonName = (typeof RefusalReason)[keyof typeof RefusalReason];
/** The reasons each call may give; a pair not listed here is never written. */
export const REFUSAL_REASONS: Readonly<Record<RefusedCallName, readonly RefusalReasonName[]>> = {
  [RefusedCall.AppLink]: [RefusalReason.NoHousehold, RefusalReason.BadCallback, RefusalReason.NoState, RefusalReason.Unavailable],
  [RefusedCall.Confirm]: [RefusalReason.BadRequest, RefusalReason.NotSubscription, RefusalReason.SubscriptionInactive, RefusalReason.UnknownLink, RefusalReason.RateLimited, RefusalReason.Unavailable, RefusalReason.NoPlan],
  [RefusedCall.Token]: [RefusalReason.BadRequest, RefusalReason.NotLinked, RefusalReason.Unavailable, RefusalReason.ThreeMonths],
  [RefusedCall.Play]: [RefusalReason.NoProof, RefusalReason.Ended, RefusalReason.ThreeMonths, RefusalReason.StoreNotReached],
  [RefusedCall.Browse]: [RefusalReason.ThreeMonths],
};
const REFUSED_PREFIX = "refused";

/** What a link call tells the counter when it refuses (set by sonos.ts and the confirm call; counting never changes the answer). */
export type NoteRefusal = (call: RefusedCallName, reason: RefusalReasonName) => void;
/** Slice 771 B4: the same for a step (reconnect asked, reconnect done). */
export type NoteStep = (step: LinkStepName | (() => Promise<LinkStepName>)) => void; // Slice 780: a function is read only after the telemetry switch says a row can be written (a D1 lookup nobody waits for)

const NO_BOOK_SOURCE = "none";
const NO_VERSION = "";
const FULL_WEIGHT = 1;
const ISO_DAY_LENGTH = 10;
const DETAIL_SEPARATOR = ":";
/** Slice 771 F3: why a Sonos play report was not counted (`sonos_fault` detail `report_skipped:<reason>`): a closed list, a reason name only. */
export const ReportSkip = {
  UpdateOnly: "update_only", // an in-progress report, never a finished play
  OtherType: "other_type", // neither `final` nor `update`, or not an object
  NoId: "no_id",
  NoPlayedTime: "no_played_time",
  TooShort: "too_short",
  UnknownBook: "unknown_book",
} as const;
export type ReportSkipName = (typeof ReportSkip)[keyof typeof ReportSkip];
const REPORT_SKIPS: ReadonlySet<string> = new Set<string>(Object.values(ReportSkip));
const REPORT_SKIPPED_PREFIX = "report_skipped";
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

/** The row for a refused link: `refused:app_link:bad_callback`; null for a call or reason that is not on the closed list. */
export function linkRefusalEvent(call: RefusedCallName, reason: RefusalReasonName, version: string | null, now: Date): UsageEvent | null {
  if (!(REFUSAL_REASONS[call] ?? []).includes(reason)) return null;
  return baseEvent(SONOS_LINK_EVENT, [REFUSED_PREFIX, call, reason].join(DETAIL_SEPARATOR), matches(VERSION_PATTERN, version) ? version : NO_VERSION, now);
}

/** The row for a fault: `Client.AuthTokenExpired:getMetadata`. A method that is not a Sonos SMAPI action (a made-up SOAP action) is counted as `unparsed`. */
export function faultEvent(code: string, method: string | null, now: Date): UsageEvent {
  const known = method !== null && KNOWN_METHODS.has(method) ? method : UNPARSED_METHOD;
  return baseEvent(SONOS_FAULT_EVENT, `${code}${DETAIL_SEPARATOR}${known}`, NO_VERSION, now);
}

/** The row for a skipped play report: `report_skipped:too_short`; null for a reason that is not on the closed list. */
export function reportSkipEvent(reason: ReportSkipName, now: Date): UsageEvent | null {
  return REPORT_SKIPS.has(reason) ? baseEvent(SONOS_FAULT_EVENT, `${REPORT_SKIPPED_PREFIX}${DETAIL_SEPARATOR}${reason}`, NO_VERSION, now) : null;
}

async function write(usage:SpeakerUsage | undefined, event: UsageEvent, request: Request): Promise<boolean> {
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

/** Counts one refused link (Slice 766 item 7), production only like every row here; a 99.0.0 test build and a pair off the closed list write nothing. */
export function recordLinkRefusal(usage: SpeakerUsage | undefined, call: RefusedCallName, reason: RefusalReasonName, request: Request, version: string | null = null, now: Date = new Date()): Promise<boolean> {
  if (matches(VERSION_PATTERN, version) && isUnstampedVersion(version)) return Promise.resolve(false);
  const event = linkRefusalEvent(call, reason, version, now);
  return event === null ? Promise.resolve(false) : count(usage, event, request);
}

/** Slice 771 F3: counts one reason a play report was skipped, production only like every row here. */
export function recordReportSkip(usage: SpeakerUsage | undefined, reason: ReportSkipName, request: Request, now: Date = new Date()): Promise<boolean> {
  const event = reportSkipEvent(reason, now);
  return event === null ? Promise.resolve(false) : count(usage, event, request);
}

export function recordSonosFault(usage: SpeakerUsage | undefined, code: string, method: string | null, request: Request, now: Date = new Date()): Promise<boolean> {
  return count(usage, faultEvent(code, method, now), request);
}
