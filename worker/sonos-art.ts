// Slice 437: the pictures the Sonos browse tree shows. Folder and language tiles are static PNGs in site/dino/sonos-art/ (made once by
// tools/dino/sonos-art/make-art.mjs). A book's square cover (Slice 839 C) is a file of its own, `cover-square.jpg`, made in the book publish
// pipeline (.github/scripts/publish-square-covers.mjs); `cover?sq=1` serves it when it exists, else the uncut cover. No Images binding, no crop here.
// Sonos asks for an absolute URI of at most 128 characters; a longer one is dropped (the row then has no picture).

import { STORY_ID_PATTERN, storySquareCoverKey } from "./download-keys.mjs";
import type { ShelfName } from "./sonos-labels.ts";

export const MAX_ART_URI = 128;
const ART_PATH = "/dino/sonos-art/";
const ART_EXTENSION = ".png";
const LANGUAGE_TILE_PREFIX = "lang-";
const SQUARE_PARAM = "sq";
const SQUARE_VALUE = "1";
const COVER_PATH = /\/api\/stories\/([^/]+)\/cover$/;
const JPEG_TYPE = "image/jpeg";
/** Used when the cover's own answer names no cache rule. Never `immutable`: the owner may replace a cover without bumping its version. */
const DEFAULT_CACHE_CONTROL = "public, max-age=3600";
/** The languages that have a tile (the 15 app languages); any other code has no picture. */
export const TILE_LANGUAGES: readonly string[] = ["ar", "da", "de", "en", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh"];
/** Headers that describe the original bytes and must not be copied onto the square picture. */
const ORIGINAL_ONLY_HEADERS = ["Content-Length", "Content-Range", "Accept-Ranges", "ETag", "Content-Encoding"] as const;

/** The URL itself when it fits Sonos's limit, else null. */
export function fitArt(url: string | null): string | null {
  return url !== null && url.length <= MAX_ART_URI ? url : null;
}

/** The square tile of a shelf (Bedtime moon, New sparkle, ...); the shelf's own name is the file name. */
export function folderArtUrl(origin: string, shelf: ShelfName): string | null {
  return fitArt(`${origin}${ART_PATH}${shelf}${ART_EXTENSION}`);
}

/** The tile with a language's two-letter code, null for a language with no tile. */
export function languageTileUrl(origin: string, code: string): string | null {
  return TILE_LANGUAGES.includes(code) ? fitArt(`${origin}${ART_PATH}${LANGUAGE_TILE_PREFIX}${code}${ART_EXTENSION}`) : null;
}

/** A cover link that asks for the square copy (`/api/stories/<id>/cover?v=2` becomes `...?v=2&sq=1`). */
export function squareCoverPath(coverPath: string): string {
  return `${coverPath}${coverPath.includes("?") ? "&" : "?"}${SQUARE_PARAM}=${SQUARE_VALUE}`;
}

/** The story id of a `cover?sq=1` GET, or null for any other request (a HEAD, another path, no `sq=1`, an id of the wrong shape). */
function squareCoverId(request: Request): string | null {
  if (request.method !== "GET") return null;
  const url = new URL(request.url);
  if (url.searchParams.get(SQUARE_PARAM) !== SQUARE_VALUE) return null;
  const id = COVER_PATH.exec(url.pathname)?.[1] ?? "";
  return STORY_ID_PATTERN.test(id) ? id : null;
}

function withoutOriginalHeaders(source: Headers): Headers {
  const headers = new Headers(source);
  for (const name of ORIGINAL_ONLY_HEADERS) headers.delete(name);
  return headers;
}

/** The cover route's answers that mean "this book's cover may be served": a full 200, a 206 for a Range, a 304 for a held copy. Anything else (refused, delisted, missing) gets no square. */
const COVER_OK_STATUSES = [200, 206, 304];

function matchesEtag(header: string | null, etag: string): boolean {
  return header !== null && header.split(",").some((part) => part.trim() === etag || part.trim() === `W/${etag}`);
}

function cacheRuleOf(response: Response): string {
  const rule = response.headers.get("Cache-Control");
  return rule === null || /immutable/i.test(rule) ? DEFAULT_CACHE_CONTROL : rule;
}

/**
 * A `cover?sq=1` answer that is a 200 becomes the book's stored `cover-square.jpg` when the bucket has it. Every other answer (a refused, delisted
 * or missing cover, a 206 or 304, a HEAD), a missing object, a missing binding and a read error are returned as they are (the uncut cover), so Sonos
 * always gets a picture and a book the cover route refused never serves a square.
 */
export async function squareCoverResponse(request: Request, env: { DOWNLOADS?: R2Bucket }, response: Response): Promise<Response> {
  const id = squareCoverId(request);
  if (id === null || env.DOWNLOADS === undefined || !COVER_OK_STATUSES.includes(response.status)) return response;
  try {
    const stored = await env.DOWNLOADS.get(storySquareCoverKey(id));
    if (stored === null) return response;
    const headers = withoutOriginalHeaders(response.headers);
    headers.set("Content-Type", JPEG_TYPE);
    headers.set("ETag", stored.httpEtag);
    headers.set("Cache-Control", cacheRuleOf(response));
    // The cover route judged the request against the uncut cover's ETag and range; the square has its own ETag, so it is judged again here.
    if (matchesEtag(request.headers.get("If-None-Match"), stored.httpEtag)) return new Response(null, { status: 304, headers });
    headers.set("Content-Length", String(stored.size));
    return new Response(stored.body, { status: 200, headers });
  } catch {
    // no-fallback: the uncut cover is a fine picture for Sonos; nothing is logged (worker/CLAUDE.md)
    return response;
  }
}

/** Kept for the caller in stories.ts: there is no kept crop any more (the square copy is a stored file), so no request is answered before the cover route. */
export async function keptSquareCover(_request: Request, _env: object): Promise<Response | undefined> {
  return undefined;
}
