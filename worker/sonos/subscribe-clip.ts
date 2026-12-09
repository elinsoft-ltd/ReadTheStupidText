// The spoken "subscribe in the Dino app" clip (Slice 559: moved out of worker/sonos.ts, unchanged).
// Slice 439: the spoken "subscribe in the Dino app" message, one file per story language, rendered once with the apps' narrator voices (tools/dino/sonos-subscribe) and kept in R2 under SUBSCRIBE_KEY_PREFIX.

import type { ObjectServer } from "../stories.ts";
import type { ServedFile } from "../downloads.ts";
import { STORY_LANGUAGES } from "../sonos-link.ts";
import { SONOS_PATH, STATUS_BAD_GATEWAY, STATUS_NOT_FOUND, STATUS_UNAVAILABLE, TRACK_MIME } from "./catalogue.ts";

const SUBSCRIBE_PATH_PREFIX = `${SONOS_PATH}/subscribe/`;
const SUBSCRIBE_FILE = /^([a-z]{2})\.m4a$/;
const SUBSCRIBE_KEY_PREFIX = "dinoreader/sonos/subscribe-";
const SUBSCRIBE_CACHE = "public, max-age=3600";
const SUBSCRIBE_UNAVAILABLE = "story-unavailable";
const FALLBACK_MESSAGE_LANGUAGE = "en";
const SUBSCRIBE_MISSING_LOG = "[sonos] subscribe clip missing";

export function spokenLanguage(language: string): string {
  return STORY_LANGUAGES.includes(language) ? language : FALLBACK_MESSAGE_LANGUAGE;
}

/** True for the one file route this module serves besides SMAPI: `/sonos/subscribe/<language>.m4a`. */
export function subscribeLanguageOf(pathname: string): string | null {
  if (!pathname.startsWith(SUBSCRIBE_PATH_PREFIX)) return null;
  const language = SUBSCRIBE_FILE.exec(pathname.slice(SUBSCRIBE_PATH_PREFIX.length))?.[1];
  return language !== undefined && STORY_LANGUAGES.includes(language) ? language : null;
}

export function serveSubscribeMessage(request: Request, env: { DOWNLOADS?: R2Bucket }, serve: ObjectServer, language: string): Promise<Response> {
  if (env.DOWNLOADS === undefined) return Promise.resolve(new Response(null, { status: 404 }));
  const fileName = `subscribe-${language}.m4a`;
  const file: ServedFile = { key: `${SUBSCRIBE_KEY_PREFIX}${language}.m4a`, contentType: TRACK_MIME, fileName, disposition: "inline", unavailable: SUBSCRIBE_UNAVAILABLE };
  return serve(request, env.DOWNLOADS, file, SUBSCRIBE_CACHE);
}

/** True when `serve` could not find the clip: the 502 `story-unavailable` of a missing R2 object, or the 404 of a Worker with no bucket. */
function clipMissing(response: Response): boolean {
  return response.status === STATUS_NOT_FOUND || response.status === STATUS_BAD_GATEWAY;
}

/**
 * Review 3, finding 6: the clip a paid book's media route plays to a home without a subscription. A language whose clip is not in R2 yet plays the English one; with that missing too the answer is a plain
 * 503 (the player retries), never a 404 or a 502 error body; each miss is logged by language only.
 */
export async function serveSubscribeForMedia(request: Request, env: { DOWNLOADS?: R2Bucket }, serve: ObjectServer, language: string): Promise<Response> {
  const wanted = await serveSubscribeMessage(request, env, serve, language);
  if (!clipMissing(wanted)) return wanted;
  console.warn(`${SUBSCRIBE_MISSING_LOG} language=${language}`);
  if (language === FALLBACK_MESSAGE_LANGUAGE) return new Response(null, { status: STATUS_UNAVAILABLE });
  const english = await serveSubscribeMessage(request, env, serve, FALLBACK_MESSAGE_LANGUAGE);
  if (!clipMissing(english)) return english;
  console.warn(`${SUBSCRIBE_MISSING_LOG} language=${FALLBACK_MESSAGE_LANGUAGE}`);
  return new Response(null, { status: STATUS_UNAVAILABLE });
}
