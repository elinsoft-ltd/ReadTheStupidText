// The Sonos catalogue: the store list as listening tracks (Slice 559: moved out of worker/sonos.ts, unchanged). Every other part of the Sonos service imports this one;
// it imports none of them, so no part can make a cycle. The few constants more than one part needs (the paths, the audio type, the HTTP statuses) live here too.

import { PAID_ACCESS, handleStories } from "../stories.ts";
import type { CatalogueRuntime, ListItem, ObjectServer } from "../stories.ts";
import { FaultCode, FaultMessage, SoapFault } from "../sonos-soap.ts";
import { fitArt, squareCoverPath } from "../sonos-art.ts";

export const SONOS_PATH = "/sonos";
export const TRACK_MIME = "audio/mp4";
export const STATUS_NOT_FOUND = 404;
export const STATUS_UNAVAILABLE = 503;
export const STATUS_BAD_GATEWAY = 502;
export const TRACK_PREFIX = "track:";
export const ID_SEPARATOR = ":";
export const SAFE_PART = /^[A-Za-z0-9_-]{1,64}$/;
const STORIES_PATH = "/api/stories";

/** Each book language's name in that language, for the folder list; an unknown code shows in capitals. */
const LANGUAGE_NAMES: Readonly<Record<string, string>> = {
  en: "English",
  ar: "العربية",
  da: "Dansk",
  de: "Deutsch",
  es: "Español",
  fa: "فارسی",
  fi: "Suomi",
  fr: "Français",
  it: "Italiano",
  ja: "日本語",
  ko: "한국어",
  hi: "हिन्दी",
  nb: "Norsk",
  nl: "Nederlands",
  pl: "Polski",
  pt: "Português",
  ro: "Română",
  ru: "Русский",
  sv: "Svenska",
  uk: "Українська",
  tr: "Türkçe",
  zh: "中文",
};

export interface Track {
  readonly language: string;
  readonly storyId: string;
  readonly title: string;
  readonly author: string | null;
  readonly seconds: number;
  readonly version: number;
  readonly coverUrl: string | null;
  /** Slice 437: the cover link asking for the square crop Sonos shows (null when it would pass 128 characters). */
  readonly squareCoverUrl: string | null;
  readonly listenUrl: string;
  /** Slice 437: what the shelves sort and filter on. */
  readonly tags: readonly string[];
  readonly ageMin: number | null;
  readonly ageMax: number | null;
  readonly added: string | null;
  /** A paid book is listed ("In the Dino app") but not playable on this anonymous service. */
  readonly paid: boolean;
  /** Slice 439: a paid book the linked home's active subscription opens (set only on the copy a browse works with; `paid` is then false). */
  readonly unlocked?: boolean;
  /** Slice 439 (review 1, finding 9): a paid book of a linked home without an active subscription; it is listed playable so a press on it plays the spoken subscribe message (set only on the copy a browse works with; `paid` stays true). */
  readonly subscribePrompt?: boolean;
  /** Slice 438: the book's title in each language it has one, for the phone-language title under a story language's row (absent in older callers). */
  readonly altTitles?: Readonly<Record<string, string>>;
}

export function trackOf(item: ListItem, language: string, origin: string): Track | null {
  const pack = item.audio?.[language];
  if (pack === undefined || pack === null || pack.listenSeconds === undefined || pack.listenUrl === undefined) return null;
  if (typeof item.id !== "string" || !SAFE_PART.test(item.id) || !SAFE_PART.test(language)) return null;
  const title = item.titles?.[language] ?? item.title;
  if (typeof title !== "string" || typeof pack.listenSeconds !== "number" || typeof pack.listenUrl !== "string") return null;
  const cover = typeof item.coverUrl === "string" ? item.coverUrl : null;
  return {
    language,
    storyId: item.id,
    title,
    author: item.author,
    seconds: pack.listenSeconds,
    version: pack.version,
    coverUrl: fitArt(cover === null ? null : `${origin}${cover}`),
    squareCoverUrl: fitArt(cover === null ? null : `${origin}${squareCoverPath(cover)}`),
    listenUrl: `${origin}${pack.listenUrl}`,
    tags: item.tags ?? [],
    ageMin: item.ageMin ?? null,
    ageMax: item.ageMax ?? null,
    added: item.added ?? null,
    paid: item.access === PAID_ACCESS,
    altTitles: { [item.language]: item.title, ...(item.titles ?? {}) },
  };
}

function tracksOf(items: readonly ListItem[], origin: string): Track[] {
  const tracks: Track[] = [];
  for (const item of items) {
    for (const language of Object.keys(item.audio ?? {})) {
      const track = trackOf(item, language, origin);
      if (track !== null) tracks.push(track);
    }
  }
  return tracks;
}

// The catalogue is this Worker's own list, asked for through the same handler the apps use, so the rules for what is offered live in one place.
// That handler caches the built list per bucket for 60 s (stories.ts currentEntries), so most SOAP calls do not re-list R2 or re-read meta.json; no call waits on another's rebuild (Slice 754 A2).
// Slice 283 F1/F2: `catalogue` lets that handler serve the last good list while it rebuilds and keep the list in the colo's Cache API, so a cold isolate does not rebuild before answering Sonos.
export async function loadTracks(request: Request, env: { DOWNLOADS?: R2Bucket; STATS?: D1Database },pathPrefix: string, serve: ObjectServer, catalogue?: CatalogueRuntime): Promise<Track[]> {
  const origin = new URL(request.url).origin;
  const listRequest = new Request(`${origin}${pathPrefix}${STORIES_PATH}?schema=latest`, { method: "GET" }); // Slice 806 A3: the newest books with their listening tracks, whatever an older app is given
  const response = await handleStories(listRequest, env, pathPrefix, serve, undefined, undefined, undefined, catalogue);
  if (!response.ok) throw new SoapFault(FaultCode.Unavailable, FaultMessage.NoCatalogue);
  const body = (await response.json()) as { stories?: ListItem[] };
  return tracksOf(Array.isArray(body.stories) ? body.stories : [], origin);
}

export function languageIds(tracks: readonly Track[]): string[] {
  return [...new Set(tracks.map((track) => track.language))].sort();
}

export function languageName(code: string): string {
  return LANGUAGE_NAMES[code] ?? code.toUpperCase();
}

export function trackId(track: Track): string {
  return `${TRACK_PREFIX}${track.language}${ID_SEPARATOR}${track.storyId}`;
}

export function findTrack(tracks: readonly Track[], id: string | null): Track | null {
  if (id === null || !id.startsWith(TRACK_PREFIX)) return null;
  const [language, storyId, extra] = id.slice(TRACK_PREFIX.length).split(ID_SEPARATOR);
  if (extra !== undefined) return null;
  return tracks.find((track) => track.language === language && track.storyId === storyId) ?? null;
}

export function requireTrack(tracks: readonly Track[], id: string | null): Track {
  const track = findTrack(tracks, id);
  if (track === null) throw new SoapFault(FaultCode.ItemNotFound, FaultMessage.NoSuchItem);
  return track;
}

export function tracksOfLanguage(tracks: readonly Track[], language: string): Track[] {
  return tracks.filter((track) => track.language === language);
}

export function playable(tracks: readonly Track[]): Track[] {
  return tracks.filter((track) => !track.paid);
}
