// The paid-book media route `/sonos/media/<language>/<storyId>.m4a` (Slice 559: moved out of worker/sonos.ts, unchanged).
// Slice 439 (review 1, finding 2): a paid book's audio is served by this Worker at `/sonos/media/<language>/<storyId>.m4a`. The player sends the home's own Sonos auth token there (`Authorization: Bearer`, the
// `httpHeaders` entry of getMediaURI, https://docs.sonos.com/docs/getmediauri); the route finds the home by that token, asks the store about the home's stored proof, and streams the book or the subscribe message.
// The proof itself never leaves the Worker.

import { handleStories } from "../stories.ts";
import type { CatalogueRuntime, ObjectServer } from "../stories.ts";
import { guarded, homeForToken, homeKeyOf, reconnectRequired, sealOf, subscriptionForPlayback } from "../sonos-link.ts";
import type { Home, SonosLinks } from "../sonos-link.ts";
import { LinkStep, RefusalReason, RefusedCall, recordLinkRefusal, recordLinkStep } from "../sonos-fault-usage.ts";
import type { RefusalReasonName } from "../sonos-fault-usage.ts";
import type { SpeakerUsage } from "../speaker-usage.ts";
import { SONOS_PATH, STATUS_NOT_FOUND, STATUS_UNAVAILABLE, loadTracks } from "./catalogue.ts";
import type { Track } from "./catalogue.ts";
import { serveSubscribeForMedia, spokenLanguage } from "./subscribe-clip.ts";

export const MEDIA_PATH_PREFIX = `${SONOS_PATH}/media/`;
const MEDIA_FILE = /^([A-Za-z0-9_-]{1,64})\/([A-Za-z0-9_-]{1,64})\.m4a$/;
export const AUTHORIZATION_HEADER = "Authorization";
export const BEARER_PREFIX = "Bearer ";
const PRIVATE_NO_STORE = "private, no-store";
const RANGE_HEADER = "Range";
const FORWARDED_HEADERS = [RANGE_HEADER, "If-Range", "If-None-Match", "If-Modified-Since"];
const STATUS_UNAUTHORIZED = 401;

/** The language and book id a `/sonos/media/<language>/<storyId>.m4a` path names, or null for any other path. */
export function mediaOf(pathname: string): { readonly language: string; readonly storyId: string } | null {
  if (!pathname.startsWith(MEDIA_PATH_PREFIX)) return null;
  const found = MEDIA_FILE.exec(pathname.slice(MEDIA_PATH_PREFIX.length));
  return found === null ? null : { language: found[1] as string, storyId: found[2] as string };
}

function bearerOf(request: Request): string | null {
  const header = request.headers.get(AUTHORIZATION_HEADER) ?? "";
  const token = header.startsWith(BEARER_PREFIX) ? header.slice(BEARER_PREFIX.length).trim() : "";
  return token === "" ? null : token;
}

function privately(response: Response): Response {
  const headers = new Headers(response.headers);
  headers.set("Cache-Control", PRIVATE_NO_STORE);
  return new Response(response.body, { status: response.status, statusText: response.statusText, headers });
}

/** The story's own request, with only the headers a ranged or conditional read needs; the subscription was checked here, so the paid gate is not asked again. */
function listenRequestOf(request: Request, track: Track): Request {
  const headers = new Headers();
  for (const name of FORWARDED_HEADERS) {
    const value = request.headers.get(name);
    if (value !== null) headers.set(name, value);
  }
  return new Request(track.listenUrl, { method: request.method, headers });
}

/** A play refused with a status only; counted (reason name only) when the rule is on. */
function refusedPlay(world: MediaWorld, request: Request, reason: RefusalReasonName, status: number): Response {
  if (world.links?.rule?.needsPlus === true) {
    void recordLinkRefusal(world.usage, RefusedCall.Play, reason, request);
    if (reason === RefusalReason.ThreeMonths) void recordLinkStep(world.usage, LinkStep.ReconnectAsked, request);
  }
  return new Response(null, { status });
}

export interface MediaWorld {
  readonly env: { DOWNLOADS?: R2Bucket; STATS?: D1Database };
  readonly pathPrefix: string;
  readonly serve: ObjectServer;
  readonly catalogue: CatalogueRuntime | undefined;
  readonly links: SonosLinks | undefined;
  readonly usage?: SpeakerUsage;
}

async function mediaHome(request: Request, links: SonosLinks | undefined): Promise<Home | null> {
  const token = bearerOf(request);
  if (links?.db === undefined || token === null) return null;
  const db = links.db;
  return guarded(async () => homeForToken(db, token, (links.now ?? Date.now)(), await sealOf(links)));
}

// Slice 439 (review 1, finding 2): the media route. 401 for a token that is not a linked home's, 404 for a book that is not paid, the story for an active (or grace) subscription, else the subscribe message.
async function serveMedia(request: Request, world: MediaWorld, wanted: { readonly language: string; readonly storyId: string }): Promise<Response> {
  const home = await mediaHome(request, world.links);
  if (home === null || world.links === undefined) return new Response(null, { status: STATUS_UNAUTHORIZED });
  const tracks = await loadTracks(request, world.env, world.pathPrefix, world.serve, world.catalogue);
  // Slice 771 B2: with "Sonos needs Plus" on, a free book goes through this route too, so a home without a plan hears the subscribe message for it.
  const everyBook = world.links.rule?.needsPlus === true;
  const track = tracks.find((candidate) => (candidate.paid || everyBook) && candidate.language === wanted.language && candidate.storyId === wanted.storyId);
  if (track === undefined) return new Response(null, { status: STATUS_NOT_FOUND });
  // Review 3, finding 5: only the first request of a play asks the store; a Range or HEAD request is a continuation and uses the kept answer, so the store-call limit cannot cut a book mid-play.
  const continuation = request.method === "HEAD" || request.headers.has(RANGE_HEADER);
  // Slice 771 B2: a home over the reconnect limit gets 401 on the first request of a play (Sonos then asks it to connect again); a continuation of a play already running goes on.
  if (!continuation && (await reconnectRequired(home, world.links))) return refusedPlay(world, request, RefusalReason.ThreeMonths, STATUS_UNAUTHORIZED);
  const subscribed = await subscriptionForPlayback(home, world.links, homeKeyOf(home), continuation);
  // Review 2, finding 5: a store that cannot be asked (and no kept answer) is not "not subscribed": the player is told to retry, never given the subscribe clip.
  if (subscribed === null) return refusedPlay(world, request, RefusalReason.StoreNotReached, STATUS_UNAVAILABLE);
  if (!subscribed) {
    if (everyBook && !continuation) void recordLinkRefusal(world.usage, RefusedCall.Play, home.proof ? RefusalReason.Ended : RefusalReason.NoProof, request);
    return privately(await serveSubscribeForMedia(request, world.env, world.serve, spokenLanguage(track.language)));
  }
  return privately(await handleStories(listenRequestOf(request, track), world.env, world.pathPrefix, world.serve, undefined, undefined, undefined, world.catalogue));
}

export async function answerMedia(request: Request, world: MediaWorld, wanted: { readonly language: string; readonly storyId: string }): Promise<Response> {
  try {
    return await serveMedia(request, world, wanted);
  } catch {
    // no-fallback: a failure of D1 or the catalogue is a plain 503 here (the player retries); guarded() already logged the error name
    return new Response(null, { status: STATUS_UNAVAILABLE });
  }
}
