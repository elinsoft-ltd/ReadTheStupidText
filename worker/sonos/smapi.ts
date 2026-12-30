// The SMAPI actions: browse, metadata, media URI, last update, search and the story-language choice (Slice 559: moved out of worker/sonos.ts, unchanged).

import type { SonosActionName, SonosRequest } from "../sonos-soap.ts";
import { FaultCode, FaultMessage, SoapFault, SonosAction, escapeXml, resultResponse, tag } from "../sonos-soap.ts";
import { isSearchCategory, searchTracks } from "../sonos-search.ts";
import { saveStoryLanguage, guarded } from "../sonos-link.ts";
import type { SonosLinks } from "../sonos-link.ts";
import { SPEAKER_PLATFORM_SONOS, recordSpeakerFault } from "../speaker-usage.ts";
import type { SpeakerUsage } from "../speaker-usage.ts";
import { ID_SEPARATOR, SAFE_PART, findTrack, requireTrack, tracksOfLanguage } from "./catalogue.ts";
import type { Track } from "./catalogue.ts";
import { AUTHORIZATION_HEADER, BEARER_PREFIX, MEDIA_PATH_PREFIX } from "./media.ts";
import { LABEL_JOIN, ROOT_ID, SET_PREFIX, browseOf, catalogToken, folderOfId, labelOfRequest, noSuchItem, pageOfItems, searchLanguageOf, searchRow, trackFields, trackItem, trackLabel } from "./views.ts";
import type { Browse, Page } from "./views.ts";

const HTTP_HEADERS_TAG = "httpHeaders";
const DEFAULT_PAGE = 100;
const MAX_PAGE = 500;
const POLL_SECONDS = 600;
const NO_FAVORITES = "0";
const POLL_SUBSCRIBED_BIT = "subscribed"; // part of the catalogue poll token of a home that holds a proof
const HEADER_MISSING_LOG = "[sonos] getMediaURI httpHeaders not added";

/** Slice 440: `search` (id = category, term, index, count); an unknown category is an unknown item, an empty term an empty page. */
function search(browse: Browse, request: SonosRequest): Response {
  if (!isSearchCategory(request.id)) throw noSuchItem();
  const label = labelOfRequest(browse);
  const hits = searchTracks(browse.tracks, request.id, request.term, searchLanguageOf(browse));
  return resultResponse(SonosAction.Search, pageOf(pageOfItems(hits.map((hit) => searchRow(hit, label))), request));
}

function pageOf(source: Page, request: SonosRequest): string {
  const start = Math.min(request.index ?? 0, source.total);
  const wanted = Math.min(Math.max(request.count ?? DEFAULT_PAGE, 0), MAX_PAGE);
  const items = source.items.slice(start, start + wanted);
  return [tag("index", start), tag("count", items.length), tag("total", source.total), ...items].join("");
}

function getMetadata(browse: Browse, request: SonosRequest): Response {
  const page = browseOf(browse, request.id ?? ROOT_ID, request.recursive);
  return resultResponse(SonosAction.GetMetadata, pageOf(page, request));
}

function getExtendedMetadata(browse: Browse, request: SonosRequest): Response {
  const track = findTrack(browse.tracks, request.id);
  return resultResponse(SonosAction.GetExtendedMetadata, track !== null ? trackItem(track, trackLabel(browse, track)) : folderOfId(browse, request.id));
}

function getMediaMetadata(browse: Browse, request: SonosRequest): Response {
  const track = requireTrack(browse.tracks, request.id);
  return resultResponse(SonosAction.GetMediaMetadata, trackFields(track, trackLabel(browse, track)));
}

// Slice 436: getMediaURI is not a play count (Sonos sends it for a queued next track as well); plays are counted from the player's own report at /timePlayed (sonos-reporting.ts). An unplayable request is a fault row (A3).
async function getMediaUri(browse: Browse, request: SonosRequest, usage: SpeakerUsage | undefined, httpRequest: Request, links: SonosLinks | undefined): Promise<Response> {
  const track = findTrack(browse.tracks, request.id);
  if (track === null) {
    const faulting = recordSpeakerFault(usage, SPEAKER_PLATFORM_SONOS, httpRequest).catch(() => false);
    if (usage?.defer === undefined) await faulting;
    else usage.defer(faulting);
    throw new SoapFault(FaultCode.ItemNotFound, FaultMessage.NoSuchItem);
  }
  // Slice 437 A1: an anonymous call for a paid book (a queue or favourite made elsewhere) gets Client.ItemNotFound, which starts no login flow; this service has no accounts there (owner's sandbox decides, Not yet verified).
  // Slice 439: a linked home's paid book answers with this Worker's media URL and the home's own Sonos auth token as the `Authorization` header (Sonos holds that token already). The media route asks the store at play time and
  // streams the story or the spoken "subscribe in the Dino app" message; getMediaURI itself never calls the store (review 1, finding 10) and never carries the subscription proof (finding 2).
  // Slice 771 B2: with "Sonos needs Plus" on, a free book of a linked home goes through the media route as well (it plays the subscribe message for a home without a plan).
  if (track.paid || (links?.rule?.needsPlus === true && browse.home !== null)) {
    const token = request.login?.token;
    if (browse.home === null || token === undefined) throw new SoapFault(FaultCode.ItemNotFound, FaultMessage.NotPlayable);
    return withHttpHeader(resultResponse(SonosAction.GetMediaURI, escapeXml(mediaUrl(browse, track))), AUTHORIZATION_HEADER, `${BEARER_PREFIX}${token}`);
  }
  return resultResponse(SonosAction.GetMediaURI, escapeXml(track.listenUrl));
}

function mediaUrl(browse: Browse, track: Track): string {
  return `${browse.origin}${browse.pathPrefix}${MEDIA_PATH_PREFIX}${track.language}/${track.storyId}.m4a`;
}

/** The response with one `httpHeaders` entry added after the result (resultResponse has no place for it). */
export async function withHttpHeader(response: Response, name: string, value: string): Promise<Response> {
  const entry = `<${HTTP_HEADERS_TAG}><httpHeader>${tag("header", name)}${tag("value", value)}</httpHeader></${HTTP_HEADERS_TAG}>`;
  const closing = `</${SonosAction.GetMediaURI}Response>`;
  const original = await response.text();
  // Slice 466: a body without the closing tag would go out with no header (the speaker then gets 401 on every paid book, silently): refuse it, as a service-unavailable fault, with one log line.
  if (!original.includes(closing)) {
    console.warn(`${HEADER_MISSING_LOG} tag=${closing}`);
    throw new SoapFault(FaultCode.Unavailable, FaultMessage.Unavailable);
  }
  const text = original.replace(closing, `${entry}${closing}`);
  return new Response(text, { status: response.status, headers: response.headers });
}

function getLastUpdate(browse: Browse): Response {
  // Slice 438: a linked home's saved language is part of the token, so its root is fetched again after the language changes (the catalogue itself is unchanged).
  const token = catalogToken(browse.tracks, browse.origin);
  // Review finding 5: a home gaining a subscription (a proof attached by claim or link) moves the token once, so Sonos fetches the unlocked catalogue; a renew keeps the bit; a lapse does not clear it (the proof stays on the row, and the media route answers the subscribe message for an inactive one), only an unlink or a link without a proof does. Read from the home row, never from the store.
  const proofBit = browse.home?.proof ? `${LABEL_JOIN}${POLL_SUBSCRIBED_BIT}` : "";
  const inner = [tag("catalog", browse.home === null ? token : `${token}${LABEL_JOIN}${browse.home.storyLanguage}${proofBit}`), tag("favorites", NO_FAVORITES), tag("pollInterval", POLL_SECONDS)].join("");
  return resultResponse(SonosAction.GetLastUpdate, inner);
}

// Only `root` reads `browse.languages` (the request's Accept-Language); every other id carries its language, because a speaker sends no header (worker/CLAUDE.md).
/** `setlang:<code>:<label>` as the story language and the words' language it names, or null for any other id. */
function parseSetLanguage(id: string | null): { readonly code: string; readonly label: string } | null {
  if (id === null || !id.startsWith(SET_PREFIX)) return null;
  const [code = "", label = "", extra] = id.slice(SET_PREFIX.length).split(ID_SEPARATOR);
  return extra !== undefined || !SAFE_PART.test(code) || !SAFE_PART.test(label) ? null : { code, label };
}

// Slice 438: browsing `setlang:<code>:<label>` saves that language for the home and answers with the root in it (the words stay in the phone's language, `label`).
async function chooseLanguage(browse: Browse, request: SonosRequest, links: SonosLinks | undefined): Promise<Response> {
  const chosen = parseSetLanguage(request.id);
  const db = links?.db;
  if (chosen === null || browse.home === null || db === undefined || tracksOfLanguage(browse.tracks, chosen.code).length === 0) throw noSuchItem();
  const home = browse.home;
  const stored = await guarded(() => saveStoryLanguage(db, home, chosen.code));
  if (!stored) throw new SoapFault(FaultCode.AuthTokenExpired, FaultMessage.NotLoggedIn);
  const saved = { ...browse, home: { ...home, storyLanguage: chosen.code }, languages: [chosen.label] };
  return getMetadata(saved, { ...request, id: ROOT_ID });
}

export async function answer(browse: Browse, request: SonosRequest, usage: SpeakerUsage | undefined, httpRequest: Request, links: SonosLinks | undefined): Promise<Response> {
  const action = request.action as SonosActionName;
  switch (action) {
    case SonosAction.GetMetadata:
      return parseSetLanguage(request.id) === null ? getMetadata(browse, request) : chooseLanguage(browse, request, links);
    case SonosAction.GetExtendedMetadata:
      return getExtendedMetadata(browse, request);
    case SonosAction.GetMediaMetadata:
      return getMediaMetadata(browse, request);
    case SonosAction.GetMediaURI:
      return getMediaUri(browse, request, usage, httpRequest, links);
    case SonosAction.GetLastUpdate:
      return getLastUpdate(browse);
    case SonosAction.Search:
      return search(browse, request);
    default:
      throw new SoapFault(FaultCode.Unknown, FaultMessage.Unsupported);
  }
}
