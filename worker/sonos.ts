// Slice 283: Dino Reader as an anonymous Sonos music service (SMAPI over SOAP) at /sonos (workers.dev: /dino/sonos). The
// catalogue is the store list this Worker already serves (/api/stories, Slice 281's listening tracks): only a book that has a
// track in a language appears, under that language. No household state and no logging of ids or titles (worker/CLAUDE.md).
// Slice 559: one file per part under worker/sonos/ (catalogue, views, smapi, media, subscribe-clip, gate); this file keeps the
// request entry (`respond`, `isSonosPath`, `handleSonos`) and re-exports what other modules and the tests import from here.
// A new Sonos route or action goes in its part's file.

import type { CatalogueRuntime, ObjectServer } from "./stories.ts";
import { recordLinkRefusal, recordLinkStep, recordSonosFault, LinkStep, RefusalReason, RefusedCall } from "./sonos-fault-usage.ts";
import type { LinkStepName } from "./sonos-fault-usage.ts";
import type { FaultCodeName } from "./sonos-soap.ts";
import { FaultCode, FaultMessage, SonosAction, SoapFault, acceptedLanguages, faultResponse, hasLoginToken, parseSonosRequest, readBoundedText } from "./sonos-soap.ts";
import { answerLinkAction, handleLinkApi, isJsonRequest, isLinkAction, reconnectRequired, refusedLoginStep, requireHome } from "./sonos-link.ts";
import type { Home, SonosLinks } from "./sonos-link.ts";
import type { SonosRequest } from "./sonos-soap.ts";
import type { SpeakerUsage } from "./speaker-usage.ts";
import { answerAccountAction, isAccountAction } from "./sonos/account.ts";
import { SONOS_PATH, loadTracks } from "./sonos/catalogue.ts";
import { isSubscribed, unlockPaid } from "./sonos/gate.ts";
import { answerMedia, mediaOf } from "./sonos/media.ts";
import { answer } from "./sonos/smapi.ts";
import { serveSubscribeMessage, subscribeLanguageOf } from "./sonos/subscribe-clip.ts";

export { SONOS_PATH, findTrack, languageIds, languageName, loadTracks, trackId, trackOf } from "./sonos/catalogue.ts";
export type { Track } from "./sonos/catalogue.ts";
export { catalogToken } from "./sonos/views.ts";
export { withHttpHeader } from "./sonos/smapi.ts";

const ACCEPT_LANGUAGE_HEADER = "Accept-Language";
const ALLOWED_METHODS = "POST";
const NOT_ALLOWED_STATUS = 405;

// Slice 479 B2: the link call that succeeded, as the step it counts for.
const LINK_STEP_OF_ACTION: Readonly<Record<string, LinkStepName>> = { [SonosAction.GetAppLink]: LinkStep.AppLink, [SonosAction.GetDeviceAuthToken]: LinkStep.TokenOk, [SonosAction.RefreshAuthToken]: LinkStep.Refresh };
const LINK_STEP_OF_FAULT: Readonly<Record<string, LinkStepName>> = { [FaultCode.NotLinkedRetry]: LinkStep.TokenRetry, [FaultCode.NotLinkedFailure]: LinkStep.TokenFailed };

/** What the catch needs to count a fault: the SOAP method, once the request was read. */
interface Seen {
  method: string | null;
}

/** requireHome, with the reason of a refused login counted after the answer (Slice 759). */
async function requireCountedHome(parsed: SonosRequest, text: string, links: SonosLinks, usage: SpeakerUsage | undefined, request: Request): Promise<Home> {
  try {
    return await requireHome(parsed, links);
  } catch (error) {
    if (usage !== undefined && error instanceof SoapFault && error.code === FaultCode.AuthTokenExpired) countRefusedLogin(parsed, text, links, usage, request);
    throw error;
  }
}

/** Slice 780: counts a link step; a step given as a function (a D1 lookup for the reason) is run only when the switch says a row can be written, and handed to `usage.defer`, so nothing waits for it. */
function noteLinkStep(usage: SpeakerUsage | undefined, step: LinkStepName | (() => Promise<LinkStepName>), request: Request): Promise<unknown> {
  if (typeof step === "string") return recordLinkStep(usage, step, request);
  if (usage === undefined || usage.dataset === undefined) return Promise.resolve(false); // no dataset: nothing can be written, so no switch read and no D1 lookup
  const work = usage.telemetryEnabled().catch(() => false) // no-fallback: an unreadable switch counts as off
    .then(async (on) => (on ? recordLinkStep(usage, await step(), request) : false))
    .catch(() => false); // no-fallback: a count is best effort and never changes the answer
  usage.defer?.(work);
  return work;
}

function countRefusedLogin(parsed: SonosRequest, text: string, links: SonosLinks, usage: SpeakerUsage, request: Request): void {
  if (usage.dataset === undefined) return; // no dataset: nothing can be written, so no switch read and no D1 lookup
  // Slice 780: the reason is read from D1 only when a row can be written (telemetry on), so a switched-off count costs no read.
  const work = usage.telemetryEnabled().catch(() => false) // no-fallback: an unreadable switch counts as off
    .then(async (on) => (on ? recordLinkStep(usage, await refusedLoginStep(parsed, hasLoginToken(text), links), request) : false))
    .catch(() => false); // no-fallback: a count is best effort and never changes the answer
  usage.defer?.(work);
}

async function respond(request: Request, env: { DOWNLOADS?: R2Bucket; STATS?: D1Database },pathPrefix: string, serve: ObjectServer, usage: SpeakerUsage | undefined, catalogue: CatalogueRuntime | undefined, links: SonosLinks | undefined, seen: Seen): Promise<Response> {
  const text = await readBoundedText(request);
  if (text === null) throw new SoapFault(FaultCode.Unknown, FaultMessage.TooLarge);
  const parsed = parseSonosRequest(text);
  if (parsed === null) throw new SoapFault(FaultCode.Unknown, FaultMessage.NotSoap);
  seen.method = parsed.action;
  const origin = new URL(request.url).origin;
  if (isLinkAction(parsed.action)) {
    if (links === undefined) throw new SoapFault(FaultCode.Unknown, FaultMessage.Unsupported);
    const answered = await answerLinkAction(parsed, links, origin, (call, reason) => void recordLinkRefusal(usage, call, reason, request), (step) => void noteLinkStep(usage, step, request));
    void recordLinkStep(usage, LINK_STEP_OF_ACTION[parsed.action] as LinkStepName, request);
    return answered;
  }
  // Slice 438: with links, every other call needs the home's login token (an unlinked home gets Client.AuthTokenExpired, which makes Sonos ask the grown-up to link again).
  const home = links === undefined ? null : await requireCountedHome(parsed, text, links, usage, request);
  if (isAccountAction(parsed.action)) {
    const answered = await answerAccountAction(parsed.action, home);
    if (parsed.action === SonosAction.ReportAccountAction) void recordLinkStep(usage, LinkStep.AccountReported, request);
    return answered;
  }
  // Slice 771 B2: a home connected 3 calendar months ago or more is asked to connect again, on every browse and getMediaURI (the 401 on a play's first request is the media route's).
  if (home !== null && links !== undefined && (await reconnectRequired(home, links))) {
    void recordLinkRefusal(usage, RefusedCall.Browse, RefusalReason.ThreeMonths, request);
    void recordLinkStep(usage, LinkStep.ReconnectAsked, request);
    throw new SoapFault(FaultCode.AuthTokenExpired, FaultMessage.NotLoggedIn);
  }
  const subscribed = await isSubscribed(parsed.action, home, links);
  const tracks = unlockPaid(await loadTracks(request, env, pathPrefix, serve, catalogue), subscribed, home !== null);
  const browse = { tracks, origin, languages: acceptedLanguages(request.headers.get(ACCEPT_LANGUAGE_HEADER)), home, pathPrefix };
  return answer(browse, parsed, usage, request, links);
}

/** True for the paths this module answers (after the `/dino` prefix is stripped): the SMAPI endpoint and, since Slice 439, the spoken subscribe message files and the paid-book media route. */
export function isSonosPath(pathname: string): boolean {
  return pathname === SONOS_PATH || subscribeLanguageOf(pathname) !== null || mediaOf(pathname) !== null;
}

/**
 * The Sonos SMAPI endpoint: POST only, every failure a SOAP fault with HTTP 500. `pathPrefix` is "" on the Dino host and "/dino" under workers.dev. `usage` (Slice 436) records an unplayable getMediaURI as a fault row; plays are counted at /timePlayed, not here.
 * `links` (Slice 438) turns the link on: the Dino app's JSON calls (confirm, unlink) are answered here too, and without `links` the service stays the anonymous one of Slice 283.
 */
export async function handleSonos(request: Request, env: { DOWNLOADS?: R2Bucket; STATS?: D1Database },pathPrefix: string, serve: ObjectServer, usage?: SpeakerUsage, catalogue?: CatalogueRuntime, links?: SonosLinks, reportFault?: (code: FaultCodeName) => void): Promise<Response> {
  const spoken = subscribeLanguageOf(new URL(request.url).pathname);
  const media = mediaOf(new URL(request.url).pathname);
  if (spoken !== null || media !== null) {
    if (request.method !== "GET" && request.method !== "HEAD") return new Response(null, { status: NOT_ALLOWED_STATUS, headers: { Allow: "GET, HEAD" } });
    return spoken !== null ? serveSubscribeMessage(request, env, serve, spoken) : answerMedia(request, { env, pathPrefix, serve, catalogue, links, usage }, media as { language: string; storyId: string });
  }
  if (request.method !== "POST") return new Response(null, { status: NOT_ALLOWED_STATUS, headers: { Allow: ALLOWED_METHODS } });
  if (links !== undefined && isJsonRequest(request)) return handleLinkApi(request, links, usage);
  const seen: Seen = { method: null };
  try {
    return await respond(request, env, pathPrefix, serve, usage, catalogue, links, seen);
  } catch (error) {
    // no-fallback: the fault is the answer; a failure is never logged here (ids and titles stay out of logs; stories.ts logs only a catalogue rebuild's error name)
    const fault = error instanceof SoapFault ? error : new SoapFault(FaultCode.Unavailable, FaultMessage.Unavailable);
    countFault(usage, fault, seen.method, request);
    reportFault?.(fault.code); // Slice 816: the request row of the timer carries the code
    return faultResponse(fault);
  }
}

/** Slice 479 B2: every fault is counted (code and method only), and a link fault Sonos reads as "try again" or "failed" also as its link step. */
function countFault(usage: SpeakerUsage | undefined, fault: SoapFault, method: string | null, request: Request): void {
  void recordSonosFault(usage, fault.code, method, request);
  const step = LINK_STEP_OF_FAULT[fault.code];
  if (step !== undefined && method === SonosAction.GetDeviceAuthToken) void recordLinkStep(usage, step, request);
}
