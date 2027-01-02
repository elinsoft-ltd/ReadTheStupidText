// The free Dino Reader story store (Slice 92, Decisions 94-99). Stories are uploaded by hand into the
// `DOWNLOADS` R2 bucket (layout in download-keys.mjs: dinoreader/stories/<id>/{meta.json, cover.jpg,
// story-v<n>.dino}). This answers:
//   GET /api/stories                  the list of complete stories (a held copy up to 5 min old, refreshed after the answer: sharedEntries)
//   GET /api/stories/<id>/cover       the cover picture
//   GET /api/stories/<id>/preview?v=<n>   Slice 648 E2: a paid book's 2-page preview package (preview-v<n>.dino), no proof; /preview-audio/<lang>?v=<n> its sound (preview-audio-<lang>-v<n>.zip); a free book has none (404)
//   GET /api/stories/<id>/download    the newest package; add ?v=<n> for that version, which is cached for a day
//                                     Slice 375 B: add &size=hd for the high-res package (story-v<n>.hd.dino, behind the same entitlement gate); `standard` is the default, any other size is a 400,
//                                     and a book whose folder holds no high-res file at that version is a 404
//                                     Slice 463: add &size=quick for the small first-book package (story-v<n>.quick.dino), same rules as hd
//   GET /api/stories/<id>/audio/<lang>?v=<n>   (Slice 463 item 6: an audio pack has no quick copy, `size=quick` is a 400)   Slice 246 B2: the audio pack of that book language (audio-<lang>-v<n>.zip), only when meta.json's `audio` lists exactly
//                                     that language and version and the zip is in the folder; a missing or different ?v= is a 404. Immutable per version, cached for a day
//   GET /api/stories/<id>/listen/<lang>?v=<n>[&t=<k>]   Slice 281: the one listening track of that book language (listen-<lang>-v<n>.m4a, or listen-<lang>-v<n>-t<k>.m4a for a track rebuilt at the same pack version
//                                     (Slice 771 E3: the list's `listenUrl` carries `&t=<k>` then; a `t` that is not the entry's take, or one that is not a positive whole number, is a 404; no `t` gets the entry's current track),
//                                     audio/mp4, inline, Range for smart speakers), only when meta.json's `audio` lists that language at that version WITH `listenSeconds` and the .m4a is in the folder; same 404 rules as the audio route
// A folder counts only when its meta.json and at least one package are both there (meta.json goes up
// last, the APK-manifest convention), so a half upload is never offered. Nothing about the caller is
// read or stored. Only Dino Reader's host and its /dino/ prefix on workers.dev route here (index.ts).
// This file imports values only from download-keys.mjs, and takes the byte streamer as a parameter, so
// worker/downloads.test.mjs can run it under node's type stripping (an extensionless import of
// downloads.ts would not resolve there). Keep it free of enums and parameter properties.

import {
  JSON_CONTENT_TYPE,
  LISTING_CACHE_MS,
  LIST_PAGE_SIZE,
  MAX_LIST_PAGES,
  NO_CACHE,
  STORIES_PREFIX,
  STORY_COVER_FILE,
  STORY_ID_PATTERN,
  STORY_META_FILE,
  VERSIONED_CACHE,
  storyCoverKey,
  storyFolder,
  storyHdPackageFileName,
  storyHdPackageKey,
  storyMetaKey,
  storyPackageFileName,
  storyPackageKey,
} from "./download-keys.mjs";
import type { ServedFile } from "./downloads";
import { GateAnswer } from "./entitlements/gate.ts";
import { claimsKeptFree } from "./kept-free.ts";
import type { PaidGate } from "./entitlements/gate.ts";
import { PROOF_HEADER, WindowsReference } from "./entitlements/proof.ts";
import type { WindowsReferenceName } from "./entitlements/proof.ts";
import { SubscriptionAnswerKind } from "./entitlements/subscription.ts";
import type { SubscriptionAnswer, SubscriptionSource } from "./entitlements/subscription.ts";
import { TestAnswerKind } from "./entitlements/purchase-test.ts";
import type { TestAnswer, TestSource } from "./entitlements/purchase-test.ts";
import { ProductFamily, isProductId, printProductOf, productsUnlocking } from "./products.ts";
import { keptSquareCover, squareCoverResponse } from "./sonos-art.ts";
import { ReadFrom, SHARED_SCHEMA_VERSION, withTableEditions, carryWriterNames, isEntryShape, listFileExists, readListFile, readTableList, readTagCandidates, writeListFile, writerNamesOf } from "./book-list.ts";
import type { ReadConstraint } from "./book-list.ts";
import type { AuthorNames } from "./author-names.ts";
import { CLIENT_HEADER, COPY_HEADER, ListSource } from "./api-timing.ts";
import { EDITION_FILE, Pick, choosable, heldOfEdition, labelVersionOf, newestSchemaIn, pickFor, readEditions, readReaderPlan, readersOfRequest, schemaRequestOf } from "./book-editions.ts";
import type { BookPick, Edition, HeldFiles, ReaderPlan } from "./book-editions.ts";
import type { ListSourceName } from "./api-timing.ts";
import { computeStoreTags, storeTagsOf } from "./store-tags.ts";
import type { StoreTag, TagCandidate } from "./store-tags.ts";

export const STORIES_API_PATH = "/api/stories";
const STORY_PATH_PREFIX = "/api/stories/";
const COVER_SEGMENT = "cover";
const DOWNLOAD_SEGMENT = "download";
const AUDIO_SEGMENT = "audio";
const LISTEN_SEGMENT = "listen";
/** Slice 648 E2: the free 2-page preview of a paid book: `preview-v<n>.dino` (`/preview`) and one `preview-audio-<lang>-v<n>.zip` per language (`/preview-audio/<lang>`), both served with no proof. */
const PREVIEW_SEGMENT = "preview";
const PREVIEW_AUDIO_SEGMENT = "preview-audio";
const PRINT_ACCESS_SEGMENT = "print-access";
const VERSION_PARAM = "v";
const SIZE_PARAM = "size";

/** Slice 375 B: the package sizes `?size=` may name. Standard is the default (no parameter). */
/** Slice 463: `quick` is the small first-book package (448x600 pictures, AAC 24 kb/s), `story-v<n>.quick.dino`; an audio pack's is `audio-<lang>-v<n>.quick.zip`. */
export const PACKAGE_SIZES = ["standard", "hd", "quick"] as const;
type PackageSize = (typeof PACKAGE_SIZES)[number];

/** The list response format; the app reads `stories` and ignores fields it does not know. */
export const LIST_SCHEMA_VERSION = 1;

const JPEG_CONTENT_TYPE = "image/jpeg";
const PACKAGE_CONTENT_TYPE = "application/octet-stream";
const AUDIO_CONTENT_TYPE = "application/zip";
const LISTEN_CONTENT_TYPE = "audio/mp4";
const LIST_CACHE_CONTROL = "public, max-age=60";
const COVER_CACHE = "public, max-age=3600";
// Slice 283 F1/F2: how long the colo's shared list is served without waiting for a rebuild, how long the Cache API keeps it (a stale copy beats none), how long a caller waits for a rebuild while an older list is held, and its cache key (never fetched).
const SHARED_FRESH_MS = 5 * 60_000;
const SHARED_HOLD_SECONDS = 30 * 60; // Slice 436 C1: staleness bound: isolate list fresh 60 s, a held list up to SHARED_FRESH_MS (5 min) served while refreshing; one older is rebuilt before the answer (a new listening track shows within about 5 min), and is kept up to 30 min only as the list to fall back on when the rebuild fails (Sonos: or runs past REBUILD_BUDGET_MS; sharedEntries)
const SHARED_HOLD_MS = SHARED_HOLD_SECONDS * 1000;
const REBUILD_BUDGET_MS = 1000; // Slice 771 F2: only Sonos waits on it (the apps have oldOnlyOnFailure, Alexa no runtime), and Sonos gives up on a call after 2 s
const META_READ_CONCURRENCY = 24; // meta.json reads in flight at once, for every caller of buildEntries
const REBUILD_BACKOFF_MS = 30_000; // after a failed rebuild the held list is served this long before R2 is tried again
const REBUILD_NOTE_MS = 10_000; // how long one request's running rebuild keeps the others from starting theirs (the slowest list seen took 10 s)
/** Bump when a StoryEntry field is added, renamed or reshaped: an older copy in the Cache API is then never read. */
// SHARED_SCHEMA_VERSION lives in book-list.ts (Slice 470: 2 adds meta.addedAt; 643: 3 moves tags to the entry; 648 A: 4 adds blurbs, themes, heldInside; 648 E: 5 adds heldPreview, heldPreviewAudio; Slice 786 B: 6 the list comes from the tables; Slice 775 E: 7 adds paperbacks; Slice 776 A: 8 adds authorNames)
const SHARED_CATALOGUE_URL = `https://catalogue.internal/dino/stories-entries/v${SHARED_SCHEMA_VERSION}`;
const MAX_STORIES = 200;
const MAX_TITLE_LENGTH = 200;
const MAX_LANGUAGE_LENGTH = 12;
const MAX_CREDITS_LENGTH = 200;
const MAX_AUTHOR_LENGTH = 100;
const MAX_AUTHORS = 4;
const MAX_AGE = 18;
/** Slice 717 A3: the one limit on languages per map (titles, credits, blurbs and audio). The app keeps as many (StoreCatalog.MaxTitleLanguages and MaxAudioLanguages); SmallFindings719RulesTests fails when one of the three changes alone. */
export const MAX_LANGUAGES_PER_MAP = 50;
/** Slice 717 A1: the languages every app up to 1.149.8 supports; they are listed first, because those apps read only the first 20 entries of a map. */
export const OLDER_APP_LANGUAGES = ["en", "ar", "da", "de", "es", "fa", "fi", "fr", "it", "ja", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh"] as const;
/** Slice 717 A1: the languages first shipped with the app limit of 40, listed after the older ones in this order; add the next new language at the end (`hi` is next). An unknown language goes after all of these. */
export const NEWER_APP_LANGUAGES = ["ko", "hi"] as const;
const MAX_BLURB_LENGTH = 300;
const MAX_THEMES = 2;
/** Slice 648 A: the closed set of store themes, as the wire carries them (`book.json` may spell them "Fairy tales"; the builder writes these ids). */
export const STORE_THEMES = ["bedtime", "animals", "funny", "fairy-tales"] as const;
export type StoreTheme = (typeof STORE_THEMES)[number];
/** Slice 648 A3: a store book's first page pictures are published as `inside-1.jpg` .. `inside-3.jpg` beside the cover, and served at `/api/stories/<id>/inside-<n>` with no proof. */
export const INSIDE_PICTURE_COUNT = 3;
const INSIDE_SEGMENT = /^inside-([1-9])$/;
const LANGUAGE_CODE = /^[a-z]{2,3}(-[a-z0-9]{2,8})?$/;
const ALLOWED_METHODS = "GET, HEAD";
const PACKAGE_FILE = /^story-v(\d+)\.dino$/;
const HD_PACKAGE_FILE = /^story-v(\d+)\.hd\.dino$/;
const QUICK_PACKAGE_FILE = /^story-v(\d+)\.quick\.dino$/;
const AUDIO_FILE = /^audio-([a-z]{2,3}(?:-[a-z0-9]{2,8})?)-v(\d+)\.zip$/;
const PREVIEW_FILE = /^preview-v(\d+)\.dino$/;
const PREVIEW_AUDIO_FILE = /^preview-audio-([a-z]{2,3}(?:-[a-z0-9]{2,8})?)-v(\d+)\.zip$/;
const LISTEN_FILE = /^listen-([a-z]{2,3}(?:-[a-z0-9]{2,8})?)-v(\d+)(?:-t(\d+))?\.m4a$/;
const TAKE_PARAM = "t"; // Slice 771 E3: the take of a rebuilt listening track (`?v=<n>&t=<k>`); absent means the entry's current track
const MAX_LISTEN_SECONDS = 86_400;
const MAX_LISTED_SCHEMAS = 10;
const MAX_AUDIO_BYTES = 2_000_000_000;
const POSITIVE_INTEGER = /^[1-9]\d{0,8}$/;

/** Slice 346: whether a book is sold. Closed set; a meta without `access` (or with anything but "free") is paid, as a book's `book.json` is. */
export const BOOK_ACCESS = ["free", "paid"] as const;
export type BookAccess = (typeof BOOK_ACCESS)[number];
/** The paid member of `BOOK_ACCESS`, for code that compares against it. */
export const PAID_ACCESS: BookAccess = "paid";

// Slice 357: an error answer is its status only; the app supplies the text. The one slug left is downloads.ts's `ServedFile.unavailable`
// (the 502 body serveObject writes when a listed file is missing from the bucket).
const ErrorCode = {
  StoryUnavailable: "story-unavailable",
} as const;

const HTTP_OK = 200;
const HTTP_NOT_FOUND = 404;
const HTTP_BAD_REQUEST = 400;
const HTTP_PAYMENT_REQUIRED = 402;
const HTTP_FORBIDDEN = 403;
const HTTP_UNAVAILABLE = 503;

/** What `meta.json` holds, checked. `schemaVersion` is the `.dino` format the package is in. */
export interface StoryMeta {
  readonly schemaVersion: number;
  readonly title: string;
  readonly language: string;
  readonly version: number | null;
  readonly pageCount: number | null;
  readonly minutes: number | null;
  readonly added: string | null;
  /** Slice 470: the exact UTC time the book first went live (ISO 8601, written once by publish-store-books.mjs); null when meta has none, and the app then never counts the book as new. */
  readonly addedAt: string | null;
  /** The optional one-line credit the store card shows ("Beatrix Potter, 1902"); older entries have none. */
  readonly credits: string | null;
  /** Slice 112: the age range the story suits (both set or both null; integers 0-18, min <= max). */
  readonly ageMin: number | null;
  readonly ageMax: number | null;
  /** Slice 112: the author the store filters by ("Beatrix Potter"). */
  readonly author: string | null;
  /** Owner 2026-12-26: the book's authors one by one (at most 4, each trimmed and at most 100 characters, repeats dropped); null when meta lists none. `author` stays the one combined line older apps read. */
  readonly authors: readonly string[] | null;
  /** Slice 159: the title per language code ("fa": "..."), the store builder's copy of the book's bundled translations; null when the entry has none. */
  readonly titles: Readonly<Record<string, string>> | null;
  /** Slice 192: the credit line per language code, the store builder's copy of the book's `creditsByLanguage`; null when the entry has none (the card then shows `credits`). */
  readonly creditsByLanguage: Readonly<Record<string, string>> | null;
  /** Slice 648 A: the one-sentence blurb per language code, the store builder's copy of the book's `blurbs`; null when the entry has none. */
  readonly blurbs: Readonly<Record<string, string>> | null;
  /** Slice 648 A: the book's themes (at most 2 of `STORE_THEMES`); empty when meta has none. */
  readonly themes: readonly StoreTheme[];
  /** Slice 246 B2: the audio pack each book language has (pack version and zip size), the store builder's copy of the book's pack record; null when the book has none. Old apps ignore it. */
  readonly audio: Readonly<Record<string, AudioPackInfo>> | null;
  /** Slice 260: the size of the `story-v<n>.dino` package in bytes; null when absent or not a positive integer. */
  readonly bytes: number | null;
  /** Slice 375 B: the size of the `story-v<n>.hd.dino` high-res package in bytes; null when meta does not list one. */
  readonly hdBytes: number | null;
  /** Slice 463: the size of the `story-v<n>.quick.dino` first-book package in bytes; null when meta does not list one. */
  readonly quickBytes: number | null;
  /** Slice 346: free or paid, and the store product id of a paid book (null when it has none). */
  readonly access: BookAccess;
  readonly productId: string | null;
  /** Slice 647a: the book's price group from its `book.json`; null when it names none (a paid book is then in the standard group). */
  readonly priceGroup: string | null;
}

/** One audio pack of a book language: `audio-<lang>-v<version>.zip`; `bytes` (null when unknown) lets the app show a size. */
export interface AudioPackInfo {
  readonly version: number;
  readonly bytes: number | null;
  /** Slice 281: the length in whole seconds of the book's `listen-<lang>-v<version>.m4a` track; the key is absent when the book has no track (or, on an offered entry, when the track is not in the folder). */
  readonly listenSeconds?: number;
  /** Slice 771 E3: the take of the listening track (a rebuild of the same pack version gets the next one); absent for a track with no take (`listen-<lang>-v<n>.m4a`). Never part of the list item's pack fields the app reads. */
  readonly listenTake?: number;
  /** Slice 641: which app reader built the pack, and the older readers proven to read it; absent on a pack with no such fields (the app reads that as version 1). */
  readonly "Schema-version"?: number;
  readonly "Compatibility-Schema-Versions"?: readonly number[];
}

/** One complete story: its checked meta, the package version it offers, and whether a cover was uploaded. */
export interface StoryEntry {
  readonly id: string;
  readonly meta: StoryMeta;
  readonly version: number;
  readonly hasCover: boolean;
  /** The audio packs meta.json lists AND the folder holds (a listed pack that was never uploaded is not offered); absent or null = none. */
  readonly audio?: Readonly<Record<string, AudioPackInfo>> | null;
  /** Slice 360: the versions of each language's audio pack the folder holds (older ones stay in the bucket), so a phone holding the listing from one version ago still gets its pack; absent = none known. */
  readonly heldAudio?: Readonly<Record<string, readonly number[]>>;
  /** Slice 375 B: the versions of `story-v<n>.hd.dino` the folder holds; absent = none known. The list offers the high-res package only for the listed version when meta lists `hdBytes` too. */
  readonly heldHd?: readonly number[];
  /** Slice 463: the versions of `story-v<n>.quick.dino` the folder holds; absent = none known. */
  readonly heldQuick?: readonly number[];
  /** Slice 648 A3: which of `inside-1.jpg` .. `inside-3.jpg` the folder holds; absent = none. */
  readonly heldInside?: readonly number[];
  /** Slice 648 E2: the versions of `preview-v<n>.dino` the folder holds, and of each language's `preview-audio-<lang>-v<n>.zip`; absent = none. */
  readonly heldPreview?: readonly number[];
  readonly heldPreviewAudio?: Readonly<Record<string, readonly number[]>>;
  /** Slice 643: the store tags worked out over all books (at most one, `storeTagsOf`); absent = none. meta.json's `tags` are never read. */
  readonly tags?: readonly StoreTag[];
  /** Slice 775 E: the paperback link per language (a table, `paperbacks`); absent = none. Never in meta.json. */
  readonly paperbacks?: Readonly<Record<string, string>>;
  /** Slice 776 A1: each writer's name per language (table `author_names`); absent = no writer has names. Never in meta.json. */
  readonly authorNames?: AuthorNames;
  /** Slice 806 A: the good editions of the book, newest first (table `book_editions`, or read from the folder by the book update); absent = none, the book is listed as its meta.json says. */
  readonly editions?: readonly Edition[];
  /** Slice 806 A: the `edition-<time>.json` names the folder holds (bucket reads only). */
  readonly editionFiles?: readonly string[];
  /** Slice 806 A4: set on the entry made for a request with a schema when no edition of the book is readable by it; such an entry has no files. */
  readonly needsNewerApp?: boolean;
}

interface Folder {
  hasMeta: boolean;
  hasCover: boolean;
  versions: number[];
  /** Slice 375 B: the versions of `story-v<n>.hd.dino` in the folder. */
  hdVersions: number[];
  /** Slice 463: the versions of `story-v<n>.quick.dino` in the folder. */
  quickVersions: number[];
  /** Slice 648 A3: the numbers of the `inside-<n>.jpg` files in the folder. */
  inside: number[];
  /** Slice 648 E2: the versions of `preview-v<n>.dino` and of each language's `preview-audio-<lang>-v<n>.zip` in the folder. */
  preview: number[];
  previewAudio: Record<string, number[]>;
  audio: Record<string, number[]>;
  /** Slice 281: the versions of each language's `listen-<lang>-v<n>.m4a` track in the folder. */
  listen: Record<string, number[]>;
  /** Slice 771 E3: `<version>-<take>` of each language's `listen-<lang>-v<n>-t<k>.m4a` track in the folder (a track with a take never counts in `listen`). */
  listenTaken?: Record<string, string[]>;
  /** Slice 806 A: the `edition-<time>.json` files in the folder. */
  editionFiles?: string[];
}

/** The `<id>` and file name of a key under the stories prefix, or null for any other key. */
export function parseStoryKey(key: string): { id: string; file: string } | null {
  if (!key.startsWith(STORIES_PREFIX)) return null;
  const parts = key.slice(STORIES_PREFIX.length).split("/");
  const id = parts[0] ?? "";
  const file = parts[1] ?? "";
  return parts.length === 2 && STORY_ID_PATTERN.test(id) && file !== "" ? { id, file } : null;
}

/** The language and version an `audio-<lang>-v<n>.zip` file name carries, or null for any other name. */
export function audioPackOf(file: string): { language: string; version: number } | null {
  const match = AUDIO_FILE.exec(file);
  const language = match?.[1] ?? "";
  const digits = match?.[2] ?? "";
  return language !== "" && POSITIVE_INTEGER.test(digits) ? { language, version: Number(digits) } : null;
}

/** Slice 281: the language and version a `listen-<lang>-v<n>.m4a` file name carries, or null for any other name. */
export function listenTrackOf(file: string): { language: string; version: number; take?: number } | null {
  const match = LISTEN_FILE.exec(file);
  const language = match?.[1] ?? "";
  const digits = match?.[2] ?? "";
  const takeDigits = match?.[3];
  if (language === "" || !POSITIVE_INTEGER.test(digits)) return null;
  if (takeDigits === undefined) return { language, version: Number(digits) };
  return POSITIVE_INTEGER.test(takeDigits) ? { language, version: Number(digits), take: Number(takeDigits) } : null;
}

/** Slice 771 E3: the file name of a listening track; a take adds `-t<k>`, none gives the name from before takes. */
export function listenFileName(language: string, version: number, take?: number): string {
  return take === undefined ? `listen-${language}-v${version}.m4a` : `listen-${language}-v${version}-t${take}.m4a`;
}

/** The version a `story-v<n>.dino` file name carries, or null for any other name. */
export function packageVersionOf(file: string): number | null {
  const match = PACKAGE_FILE.exec(file);
  const digits = match?.[1] ?? "";
  return POSITIVE_INTEGER.test(digits) ? Number(digits) : null;
}

/** Slice 375 B: the version a `story-v<n>.hd.dino` file name carries, or null for any other name. */
export function hdPackageVersionOf(file: string): number | null {
  const match = HD_PACKAGE_FILE.exec(file);
  const digits = match?.[1] ?? "";
  return POSITIVE_INTEGER.test(digits) ? Number(digits) : null;
}

/** Slice 648 A3: the number an `inside-<n>.jpg` file name carries (1 to `INSIDE_PICTURE_COUNT`), or null for any other name. */
export function insidePictureOf(file: string): number | null {
  const match = /^inside-([1-9])\.jpg$/.exec(file);
  const number = match === null ? 0 : Number(match[1]);
  return number >= 1 && number <= INSIDE_PICTURE_COUNT ? number : null;
}

/** Slice 648 E2: the version a `preview-v<n>.dino` file name carries, or null for any other name. */
export function previewVersionOf(file: string): number | null {
  const digits = PREVIEW_FILE.exec(file)?.[1] ?? "";
  return POSITIVE_INTEGER.test(digits) ? Number(digits) : null;
}

/** Slice 648 E2: the language and version a `preview-audio-<lang>-v<n>.zip` file name carries, or null for any other name. */
export function previewAudioOf(file: string): { language: string; version: number } | null {
  const match = PREVIEW_AUDIO_FILE.exec(file);
  const language = match?.[1] ?? "";
  const digits = match?.[2] ?? "";
  return language !== "" && POSITIVE_INTEGER.test(digits) ? { language, version: Number(digits) } : null;
}

/** Slice 463: the version a `story-v<n>.quick.dino` file name carries, or null for any other name. */
export function quickPackageVersionOf(file: string): number | null {
  const digits = QUICK_PACKAGE_FILE.exec(file)?.[1] ?? "";
  return POSITIVE_INTEGER.test(digits) ? Number(digits) : null;
}

function emptyFolder(): Folder {
  return { hasMeta: false, hasCover: false, versions: [], hdVersions: [], quickVersions: [], inside: [], preview: [], previewAudio: {}, audio: {}, listen: {} };
}

/** Groups listed keys by story id; keys that are not a story file are ignored. */
export function groupFolders(keys: readonly string[]): Map<string, Folder> {
  const folders = new Map<string, Folder>();
  for (const key of keys) {
    const parsed = parseStoryKey(key);
    if (parsed === null) continue;
    const folder = folders.get(parsed.id) ?? emptyFolder();
    const version = packageVersionOf(parsed.file);
    const hdVersion = hdPackageVersionOf(parsed.file);
    if (hdVersion !== null) folder.hdVersions.push(hdVersion);
    const quickVersion = quickPackageVersionOf(parsed.file);
    if (quickVersion !== null) folder.quickVersions.push(quickVersion);
    const inside = insidePictureOf(parsed.file);
    if (inside !== null) folder.inside.push(inside);
    const preview = previewVersionOf(parsed.file);
    if (preview !== null) folder.preview.push(preview);
    const previewAudio = previewAudioOf(parsed.file);
    if (previewAudio !== null) (folder.previewAudio[previewAudio.language] ??= []).push(previewAudio.version);
    const audio = audioPackOf(parsed.file);
    if (audio !== null) (folder.audio[audio.language] ??= []).push(audio.version);
    const listen = listenTrackOf(parsed.file);
    if (listen !== null && listen.take === undefined) (folder.listen[listen.language] ??= []).push(listen.version);
    else if (listen !== null) ((folder.listenTaken ??= {})[listen.language] ??= []).push(`${listen.version}-${listen.take}`);
    if (EDITION_FILE.test(parsed.file)) (folder.editionFiles ??= []).push(parsed.file);
    if (parsed.file === STORY_META_FILE) folder.hasMeta = true;
    else if (parsed.file === STORY_COVER_FILE) folder.hasCover = true;
    else if (version !== null) folder.versions.push(version);
    folders.set(parsed.id, folder);
  }
  return folders;
}

/** The ids whose folder has a meta.json and at least one package, sorted so the list is stable. */
export function completeIds(folders: ReadonlyMap<string, Folder>): string[] {
  return [...folders.entries()]
    .filter(([, folder]) => folder.hasMeta && folder.versions.length > 0)
    .map(([id]) => id)
    .sort();
}

function positiveIntegerOrNull(value: unknown): number | null {
  return typeof value === "number" && Number.isInteger(value) && value >= 1 && value <= 1_000_000_000 ? value : null;
}

/** Slice 112: a valid age range, or null for both ends when either is missing, not a 0-18 integer, or min > max. */
export function parseAgeRange(rawMin: unknown, rawMax: unknown): { ageMin: number | null; ageMax: number | null } {
  const valid = (v: unknown): v is number => typeof v === "number" && Number.isInteger(v) && v >= 0 && v <= MAX_AGE;
  return valid(rawMin) && valid(rawMax) && rawMin <= rawMax ? { ageMin: rawMin, ageMax: rawMax } : { ageMin: null, ageMax: null };
}

/** Slice 246 B2: the one rule for an audio language key, used by parseAudio and the audio route: exactly the app's lower-case code (no trimming, no case folding), so meta key, URL and zip name agree. */
export function isAudioLanguage(code: string): boolean {
  return LANGUAGE_CODE.test(code);
}

/** Slice 246 B2: the `audio` map of a meta.json (language code to {version, bytes}); bad codes and versions are dropped, null when nothing is left. */
export function parseAudio(raw: unknown): Record<string, AudioPackInfo> | null {
  if (typeof raw !== "object" || raw === null || Array.isArray(raw)) return null;
  const kept: Record<string, AudioPackInfo> = {};
  for (const [code, value] of Object.entries(raw)) {
    const pack = typeof value === "object" && value !== null ? (value as Record<string, unknown>) : {};
    const version = positiveIntegerOrNull(pack["version"]);
    const bytes = positiveIntegerOrNull(pack["bytes"]);
    const sized = bytes !== null && bytes <= MAX_AUDIO_BYTES ? bytes : null;
    const seconds = positiveIntegerOrNull(pack["listenSeconds"]);
    const take = positiveIntegerOrNull(pack["listenTake"]);
    const listen = seconds !== null && seconds <= MAX_LISTEN_SECONDS ? { listenSeconds: seconds, ...(take !== null ? { listenTake: take } : {}) } : {};
    if (isAudioLanguage(code) && version !== null && Object.keys(kept).length < MAX_LANGUAGES_PER_MAP) kept[code] = { version, bytes: sized, ...listen, ...schemaFields(pack) };
  }
  return Object.keys(kept).length > 0 ? kept : null;
}

/** Slice 641: a pack's two reader-schema fields as they are passed to the app; nothing when the pack names no version. */
function schemaFields(pack: Record<string, unknown>): Pick<AudioPackInfo, "Schema-version" | "Compatibility-Schema-Versions"> {
  const version = positiveIntegerOrNull(pack["Schema-version"]);
  if (version === null) return {};
  const listed = Array.isArray(pack["Compatibility-Schema-Versions"]) ? pack["Compatibility-Schema-Versions"] : [];
  const older = listed.map((value) => positiveIntegerOrNull(value)).filter((value): value is number => value !== null);
  return { "Schema-version": version, "Compatibility-Schema-Versions": older.slice(0, MAX_LISTED_SCHEMAS) };
}

/** Slice 281: a listed pack as offered: the listening track is kept only when its .m4a is in the folder at the pack's version. */
function withHeldTrack(language: string, pack: AudioPackInfo, folder: Folder): AudioPackInfo {
  if (pack.listenSeconds === undefined || heldTrack(language, pack, folder)) return pack;
  const { listenSeconds: _track, listenTake: _take, ...rest } = pack;
  return rest;
}

/** Slice 771 E3: true when the .m4a the pack's entry names (with its take, or with none) is in the folder. */
function heldTrack(language: string, pack: AudioPackInfo, folder: Folder): boolean {
  if (pack.listenTake === undefined) return folder.listen[language]?.includes(pack.version) === true;
  return folder.listenTaken?.[language]?.includes(`${pack.version}-${pack.listenTake}`) === true;
}

/** The packs meta.json lists that the folder really holds; null when none. */
export function offeredAudio(meta: StoryMeta, folder: Folder): Record<string, AudioPackInfo> | null {
  const listed = Object.entries(meta.audio ?? {})
    .filter(([language, pack]) => folder.audio[language]?.includes(pack.version) === true)
    .map(([language, pack]) => [language, withHeldTrack(language, pack, folder)] as const);
  return listed.length > 0 ? Object.fromEntries(listed) : null;
}

/** Owner 2026-12-26: the `authors` list of a book's meta: strings only, each trimmed, blank or over-long ones and repeats (letter case ignored) dropped, at most 4; null when nothing is left or the value is no array. */
export function parseAuthors(raw: unknown): string[] | null {
  if (!Array.isArray(raw)) return null;
  const names: string[] = [];
  for (const entry of raw) {
    const name = boundedText(entry, MAX_AUTHOR_LENGTH);
    if (name !== null && names.length < MAX_AUTHORS && !names.some((n) => n.toLowerCase() === name.toLowerCase())) names.push(name);
  }
  return names.length > 0 ? names : null;
}

function boundedText(value: unknown, max: number): string | null {
  if (typeof value !== "string") return null;
  const trimmed = value.trim();
  return trimmed !== "" && trimmed.length <= max ? trimmed : null;
}

/** Slice 159: the language-to-title map, with bad codes and empty or over-long titles dropped and the count capped; null when nothing is left. */
export function parseTitles(raw: unknown): Record<string, string> | null {
  return parseLanguageTexts(raw, MAX_TITLE_LENGTH);
}

/** Slice 192: the language-to-credit-line map, checked like the titles but capped at the credit length (200); null when nothing is left. */
export function parseCreditsByLanguage(raw: unknown): Record<string, string> | null {
  return parseLanguageTexts(raw, MAX_CREDITS_LENGTH);
}

function parseLanguageTexts(raw: unknown, maxLength: number): Record<string, string> | null {
  if (typeof raw !== "object" || raw === null || Array.isArray(raw)) return null;
  const kept: Record<string, string> = {};
  for (const [code, value] of Object.entries(raw)) {
    const language = code.trim().toLowerCase();
    const title = boundedText(value, maxLength);
    if (LANGUAGE_CODE.test(language) && title !== null && Object.keys(kept).length < MAX_LANGUAGES_PER_MAP) kept[language] = title;
  }
  return Object.keys(kept).length > 0 ? kept : null;
}

/** Slice 648 A: the language-to-blurb map, checked like the titles but capped at one sentence's length (300); null when nothing is left. */
export function parseBlurbs(raw: unknown): Record<string, string> | null {
  return parseLanguageTexts(raw, MAX_BLURB_LENGTH);
}

/** Slice 648 A: the theme ids of a meta `themes` list: only members of `STORE_THEMES`, no repeats, at most 2, in the order given; anything else is dropped. */
export function parseThemes(raw: unknown): StoreTheme[] {
  if (!Array.isArray(raw)) return [];
  const kept: StoreTheme[] = [];
  for (const value of raw) {
    const theme = (STORE_THEMES as readonly unknown[]).find((id) => id === value) as StoreTheme | undefined;
    if (theme !== undefined && !kept.includes(theme) && kept.length < MAX_THEMES) kept.push(theme);
  }
  return kept;
}

/** Slice 806 B2: a meta.json the publisher marked `withdrawn` (any value but absent, null or false; fail closed) is a book that is taken out of the store: it is not offered anywhere, its files stay. */
export function isWithdrawnMeta(parsed: unknown): boolean {
  if (typeof parsed !== "object" || parsed === null) return false;
  const value = (parsed as Record<string, unknown>)["withdrawn"];
  return value !== undefined && value !== null && value !== false;
}

/** A checked meta, or null when a required field is missing or malformed, or the book is withdrawn (the story is then not offered). */
export function parseMeta(parsed: unknown): StoryMeta | null {
  if (typeof parsed !== "object" || parsed === null || isWithdrawnMeta(parsed)) return null;
  const raw = parsed as Record<string, unknown>;
  const schemaVersion = positiveIntegerOrNull(raw["schemaVersion"]);
  const title = boundedText(raw["title"], MAX_TITLE_LENGTH);
  const language = boundedText(raw["language"], MAX_LANGUAGE_LENGTH);
  if (schemaVersion === null || title === null || language === null) return null;
  const ages = parseAgeRange(raw["ageMin"], raw["ageMax"]);
  return {
    schemaVersion,
    title,
    language,
    version: positiveIntegerOrNull(raw["version"]),
    pageCount: positiveIntegerOrNull(raw["pageCount"]),
    minutes: positiveIntegerOrNull(raw["minutes"]),
    added: boundedText(raw["added"], MAX_TITLE_LENGTH),
    addedAt: parseAddedAt(raw["addedAt"]),
    credits: boundedText(raw["credits"], MAX_CREDITS_LENGTH),
    ageMin: ages.ageMin,
    ageMax: ages.ageMax,
    author: boundedText(raw["author"], MAX_AUTHOR_LENGTH),
    authors: parseAuthors(raw["authors"]),
    titles: parseTitles(raw["titles"]),
    creditsByLanguage: parseCreditsByLanguage(raw["creditsByLanguage"]),
    blurbs: parseBlurbs(raw["blurbs"]),
    themes: parseThemes(raw["themes"]),
    audio: parseAudio(raw["audio"]),
    bytes: positiveIntegerOrNull(raw["bytes"]),
    hdBytes: positiveIntegerOrNull(raw["hdBytes"]),
    quickBytes: positiveIntegerOrNull(raw["quickBytes"]),
    access: parseAccess(raw["access"]),
    productId: parseProductId(raw["productId"]),
    priceGroup: boundedText(raw["priceGroup"], MAX_TITLE_LENGTH),
  };
}

/** Slice 647a: the one product the app asks each store for to price a whole group. Every book of a group costs the same; a new price group is a new row here. */
const PRICE_GROUP_PRODUCTS: Readonly<Record<string, string>> = { standard: "uk.sirous.dinoreader.book.goldilocks" };
const DEFAULT_PRICE_GROUP = "standard";

/** Slice 647a: a paid book's price group and the product asked for it; a group this table does not know is priced by the book's own product. Both null for a book that is not sold. */
export function priceOf(meta: StoryMeta): { priceGroup: string | null; priceProductId: string | null } {
  if (meta.access !== "paid" || meta.productId === null) return { priceGroup: null, priceProductId: null };
  const priceGroup = meta.priceGroup ?? DEFAULT_PRICE_GROUP;
  const known = Object.hasOwn(PRICE_GROUP_PRODUCTS, priceGroup) ? PRICE_GROUP_PRODUCTS[priceGroup] : undefined;
  return { priceGroup, priceProductId: known ?? meta.productId };
}

const ISO_8601_TIME = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,9})?)?(Z|[+-]\d{2}:\d{2})$/;

/** Slice 470: an ISO 8601 timestamp (date, "T", time and a zone; the same pattern as the publish script and the app), normalised to UTC ("2026-12-01T10:00:00.000Z"); a wrong type or a non-date is null. */
export function parseAddedAt(raw: unknown): string | null {
  const text = boundedText(raw, MAX_TITLE_LENGTH);
  if (text === null || !ISO_8601_TIME.test(text)) return null;
  const time = new Date(text).getTime();
  return Number.isNaN(time) ? null : new Date(time).toISOString();
}

/** Slice 346: a meta without an `access` field is free (a listing published before the field existed stays open); only an explicit non-"free" value, "paid" or a wrong one, is paid. */
export function parseAccess(raw: unknown): "free" | "paid" {
  return raw === undefined || raw === null || raw === "free" ? "free" : "paid";
}

/** Slice 346: a store product id as the stores carry it, else null. */
export function parseProductId(raw: unknown): string | null {
  return typeof raw === "string" && isProductId(raw) ? raw : null;
}

/** The package version to offer: meta's own `version` when that file is there, else the highest uploaded; null when meta names a missing one. */
export function offeredVersion(meta: StoryMeta, uploaded: readonly number[]): number | null {
  if (meta.version !== null) return uploaded.includes(meta.version) ? meta.version : null;
  return uploaded.length === 0 ? null : Math.max(...uploaded);
}

/** Slice 470: the release key a book sorts by: its exact `addedAt`, else the date-only `added`, else none. */
function releaseKey(entry: StoryEntry): string {
  return entry.meta.addedAt ?? entry.meta.added ?? "";
}

/** Slice 260 (470): tagged books first, then newest first by `addedAt` (falling back to `added`), then by title and id so equal dates stay in one order. */
export function compareEntries(a: StoryEntry, b: StoryEntry): number {
  const byTagged = Number(isTagged(b)) - Number(isTagged(a));
  if (byTagged !== 0) return byTagged;
  const byDate = releaseKey(b).localeCompare(releaseKey(a));
  return byDate !== 0 ? byDate : a.meta.title.localeCompare(b.meta.title) || a.id.localeCompare(b.id);
}

function isTagged(entry: StoryEntry): boolean {
  return (entry.tags?.length ?? 0) > 0;
}

/** Slice 643: what the tag rules need of each entry. */
function tagCandidates(entries: readonly StoryEntry[]): TagCandidate[] {
  return entries.map((entry) => ({ id: entry.id, added: releaseKey(entry) || null }));
}

/** Slice 643: every entry with its tag: New worked out live over all of them (a new book is New at once), then the saved Kids' favourite and Popular rows on the books that are not New. */
function withStoreTags(entries: readonly StoryEntry[], saved: ReadonlyMap<string, StoreTag> | null): StoryEntry[] {
  const tags = new Map(storeTagsOf(tagCandidates(entries), Date.now()));
  for (const [id, tag] of saved ?? []) if (tag !== "New" && !tags.has(id)) tags.set(id, tag);
  return entries.map((entry) => {
    const tag = tags.get(entry.id);
    return { ...entry, tags: tag === undefined ? [] : [tag] };
  });
}

export interface ListItem {
  readonly id: string;
  readonly title: string;
  readonly language: string;
  readonly schemaVersion: number;
  readonly version: number;
  readonly pageCount: number | null;
  readonly minutes: number | null;
  readonly credits: string | null;
  readonly ageMin: number | null;
  readonly ageMax: number | null;
  readonly author: string | null;
  /** Owner 2026-12-26: the authors one by one; null when the book lists none (older apps ignore it and read `author`). */
  readonly authors: readonly string[] | null;
  /** Slice 437: the date the book was added to the store (meta's `added`, YYYY-MM-DD), null when meta has none; Sonos orders "New stories" by it. */
  readonly added: string | null;
  /** Slice 470: the exact UTC time the book first went live (ISO 8601); null when unknown. */
  readonly addedAt: string | null;
  readonly titles: Readonly<Record<string, string>> | null;
  readonly creditsByLanguage: Readonly<Record<string, string>> | null;
  /** Slice 648 A: the blurb per language and the themes (empty when none); passed through from meta. */
  readonly blurbs: Readonly<Record<string, string>> | null;
  readonly themes: readonly StoreTheme[];
  /** Slice 246 B2: the packs on offer per language (version, size, link); null when the book has none. */
  readonly audio: Readonly<Record<string, AudioPackInfo & { readonly url: string; readonly listenUrl?: string }>> | null;
  /** Slice 260: the store tags in list order (empty when none) and the package size in bytes (null when unknown). */
  readonly tags: readonly StoreTag[];
  readonly bytes: number | null;
  /** Slice 346: free or paid; the book's own product id and every product that unlocks it (its own plus each bundle that lists it). */
  readonly access: BookAccess;
  readonly productId: string | null;
  /** Slice 408: the book's print product (the print app's own product, never in `unlockedBy`); null for a free book or one with no reading product. */
  readonly printProductId: string | null;
  readonly unlockedBy: readonly string[];
  /** Slice 647a: the paid book's price group and the one product the app asks the store for to price that group; null for a free book. Old apps ignore them. */
  readonly priceGroup: string | null;
  readonly priceProductId: string | null;
  readonly coverUrl: string | null;
  readonly downloadUrl: string;
  /** Slice 375 B: the high-res package's link and size; the keys are absent unless meta lists `hdBytes` and the folder holds `story-v<version>.hd.dino`. Old apps ignore them. */
  readonly hdDownloadUrl?: string;
  readonly hdBytes?: number;
  /** Slice 463: the quick first-book package's link and size; absent unless meta lists `quickBytes` and the folder holds `story-v<version>.quick.dino`. Old apps ignore them. */
  readonly quickDownloadUrl?: string;
  readonly quickBytes?: number;
  /** Slice 648 E2: the free preview's package link (a paid book whose folder holds `preview-v<version>.dino`) and, per language, its sound pack; absent otherwise. Old apps ignore them. */
  readonly previewUrl?: string;
  readonly previewAudio?: Readonly<Record<string, PreviewAudioItem>>;
  /** Slice 775 E: the paperback link per language on Amazon; the key is absent for a book with none. Old apps ignore it. */
  readonly paperbacks?: Readonly<Record<string, string>>;
  /** Slice 776 A1: each writer's name per language, by the writer's name as `authors` gives it; the key is absent when no writer has names. Old apps ignore it; a new app without it uses the one name. */
  readonly authorNames?: AuthorNames;
  /** Slice 806 A4: true only in a list asked for with a `schema`, for a book none of whose editions that schema reads: it has no files (`downloadUrl` is empty). */
  readonly needsNewerApp?: boolean;
}

export interface PreviewAudioItem {
  readonly version: number;
  readonly url: string;
}

/** Slice 648 E2: only a paid book has a preview, and it is offered only at the listed version of the package. */
export function offersPreview(entry: StoryEntry): boolean {
  return entry.meta.access === "paid" && entry.heldPreview?.includes(entry.version) === true;
}

function previewItem(entry: StoryEntry, base: string): { previewUrl: string } | Record<string, never> {
  return offersPreview(entry) ? { previewUrl: `${base}${PREVIEW_SEGMENT}?${VERSION_PARAM}=${entry.version}` } : {};
}

/** Slice 648 E2: a language's preview sound is offered when the book is paid, the list offers that language's pack, and the folder holds the preview at that pack's listed version. */
export function offeredPreviewAudio(entry: StoryEntry, base: string): Record<string, PreviewAudioItem> {
  if (entry.meta.access !== "paid") return {};
  const offered = Object.entries(entry.audio ?? {}).filter(([language, pack]) => entry.heldPreviewAudio?.[language]?.includes(pack.version) === true);
  return Object.fromEntries(offered.map(([language, pack]) => [language, { version: pack.version, url: `${base}${PREVIEW_AUDIO_SEGMENT}/${language}?${VERSION_PARAM}=${pack.version}` }]));
}

function previewAudioItem(entry: StoryEntry, base: string): { previewAudio: Record<string, PreviewAudioItem> } | Record<string, never> {
  const offered = inOlderAppsOrder(offeredPreviewAudio(entry, base)) ?? {};
  return Object.keys(offered).length === 0 ? {} : { previewAudio: offered };
}

/** Slice 375 B: whether the list offers the high-res package: meta lists its size AND the folder holds the file at the listed version (a listed pack nobody uploaded is not offered). */
export function offersHd(entry: StoryEntry): boolean {
  return entry.meta.hdBytes !== null && entry.heldHd?.includes(entry.version) === true;
}

function hdItem(entry: StoryEntry, base: string): { hdDownloadUrl: string; hdBytes: number } | Record<string, never> {
  if (!offersHd(entry) || entry.meta.hdBytes === null) return {};
  return { hdDownloadUrl: `${base}${DOWNLOAD_SEGMENT}?${VERSION_PARAM}=${entry.version}&${SIZE_PARAM}=hd`, hdBytes: entry.meta.hdBytes };
}

/** Slice 463: whether the list offers the quick package: meta lists its size AND the folder holds the file at the listed version. */
export function offersQuick(entry: StoryEntry): boolean {
  return entry.meta.quickBytes !== null && entry.heldQuick?.includes(entry.version) === true;
}

function quickItem(entry: StoryEntry, base: string): { quickDownloadUrl: string; quickBytes: number } | Record<string, never> {
  if (!offersQuick(entry) || entry.meta.quickBytes === null) return {};
  return { quickDownloadUrl: `${base}${DOWNLOAD_SEGMENT}?${VERSION_PARAM}=${entry.version}&${SIZE_PARAM}=quick`, quickBytes: entry.meta.quickBytes };
}

type AudioItem = AudioPackInfo & { url: string; listenUrl?: string };

function audioItem(base: string, language: string, pack: AudioPackInfo): AudioItem {
  const query = `/${language}?${VERSION_PARAM}=${pack.version}`;
  const { listenTake, ...visible } = pack; // the take is for the listening address only: the app's pack list never sees it
  const item: AudioItem = { ...visible, url: `${base}${AUDIO_SEGMENT}${query}` };
  const takeQuery = listenTake === undefined ? "" : `&${TAKE_PARAM}=${listenTake}`;
  return pack.listenSeconds === undefined ? item : { ...item, listenUrl: `${base}${LISTEN_SEGMENT}${query}${takeQuery}` };
}

function audioItems(entry: StoryEntry, base: string): Record<string, AudioItem> | null {
  const packs = Object.entries(entry.audio ?? {});
  if (packs.length === 0) return null;
  return inOlderAppsOrder(Object.fromEntries(packs.map(([language, pack]) => [language, audioItem(base, language, pack)])));
}

function languageRank(language: string): number {
  const older = OLDER_APP_LANGUAGES.indexOf(language as (typeof OLDER_APP_LANGUAGES)[number]);
  if (older >= 0) return older;
  const newer = NEWER_APP_LANGUAGES.indexOf(language as (typeof NEWER_APP_LANGUAGES)[number]);
  return newer >= 0 ? OLDER_APP_LANGUAGES.length + newer : OLDER_APP_LANGUAGES.length + NEWER_APP_LANGUAGES.length;
}

/** Slice 717 A1: the same entries with the languages older apps know first, the newer ones after them and an unknown one last (ties keep their order); null stays null, nothing is dropped or added. */
export function inOlderAppsOrder<T>(map: Readonly<Record<string, T>> | null): Record<string, T> | null {
  if (map === null) return null;
  return Object.fromEntries(Object.entries(map).sort(([a], [b]) => languageRank(a) - languageRank(b)));
}

/** The list line for one story. `pathPrefix` is "" on the Dino host and "/dino" on workers.dev. */
export function toListItem(entry: StoryEntry, pathPrefix: string): ListItem {
  const base = `${pathPrefix}${STORY_PATH_PREFIX}${entry.id}/`;
  const versioned = `?${VERSION_PARAM}=${entry.version}`;
  return {
    id: entry.id,
    title: entry.meta.title,
    language: entry.meta.language,
    schemaVersion: entry.meta.schemaVersion,
    version: entry.version,
    pageCount: entry.meta.pageCount,
    minutes: entry.meta.minutes,
    credits: entry.meta.credits,
    ageMin: entry.meta.ageMin,
    ageMax: entry.meta.ageMax,
    author: entry.meta.author,
    authors: entry.meta.authors,
    added: entry.meta.added,
    addedAt: entry.meta.addedAt,
    titles: inOlderAppsOrder(entry.meta.titles),
    creditsByLanguage: inOlderAppsOrder(entry.meta.creditsByLanguage),
    blurbs: inOlderAppsOrder(entry.meta.blurbs),
    themes: entry.meta.themes,
    audio: audioItems(entry, base),
    tags: entry.tags ?? [],
    bytes: entry.meta.bytes,
    access: entry.meta.access,
    productId: entry.meta.productId,
    printProductId: entry.meta.access === "paid" ? printProductOf(entry.meta.productId) : null,
    unlockedBy: entry.meta.access === "paid" ? productsUnlocking(entry.id, entry.meta.productId) : [],
    ...priceOf(entry.meta),
    coverUrl: entry.hasCover ? `${base}${COVER_SEGMENT}${versioned}` : null,
    downloadUrl: entry.needsNewerApp === true ? "" : `${base}${DOWNLOAD_SEGMENT}${versioned}`,
    ...(entry.needsNewerApp === true ? { needsNewerApp: true } : {}),
    ...hdItem(entry, base),
    ...quickItem(entry, base),
    ...previewItem(entry, base),
    ...previewAudioItem(entry, base),
    ...(entry.paperbacks === undefined ? {} : { paperbacks: inOlderAppsOrder(entry.paperbacks) ?? {} }),
    ...(entry.authorNames === undefined ? {} : { authorNames: entry.authorNames }),
  };
}

interface CachedStories {
  readonly at: number;
  readonly entries: readonly StoryEntry[];
}

// Slice 754 A2: only finished data may live at module level, never a promise. An isolate serves many requests, and a promise dies with the
// request that made it: a later request awaiting it is killed with a 500 (1 in 10 book lists, December 2026). A test refuses one in worker/.
/** Per-isolate listing cache of the callers with no runtime (Alexa), keyed by bucket object so a test's fake never sees another's. */
const cache = new WeakMap<R2Bucket, CachedStories>();
/** The isolate's list for the callers with a runtime: the apps' /api/stories (Slice 754 A3) and Sonos. */
const sharedCache = new WeakMap<R2Bucket, CachedStories>();

/** Two requests may build at once: the list whose build started later stays, whichever ends last. */
function keepNewest(lists: WeakMap<R2Bucket, CachedStories>, bucket: R2Bucket, built: CachedStories): void {
  const kept = lists.get(bucket);
  if (kept === undefined || kept.at <= built.at) lists.set(bucket, built);
}

async function listStoryKeys(bucket: R2Bucket, prefix: string = STORIES_PREFIX, strict = false): Promise<string[]> {
  const keys: string[] = [];
  let cursor: string | undefined;
  for (let page = 0; page < MAX_LIST_PAGES; page += 1) {
    const result = await bucket.list({ prefix, cursor, limit: LIST_PAGE_SIZE });
    keys.push(...result.objects.map((object) => object.key));
    if (!result.truncated) return keys;
    cursor = result.cursor;
  }
  // Slice 786 A3: the book update never works from a half-read bucket; the list keeps what it read.
  if (strict) throw new Error("bucket listing is longer than the page limit");
  return keys;
}

// A missing or malformed meta.json means "not offered"; a failed R2 read throws, so the whole list is
// "unavailable" (503, not cached) instead of silently dropping the stories that could not be read.
async function readMeta(bucket: R2Bucket, id: string, withdrawn?: Set<string>): Promise<StoryMeta | null> {
  const object = await bucket.get(storyMetaKey(id));
  if (!object) return null;
  try {
    const json = await object.json();
    if (isWithdrawnMeta(json)) withdrawn?.add(id); // Slice 806 B2: a withdrawn book is gone on purpose, not unreadable
    return parseMeta(json);
  } catch {
    return null;
  }
}

async function entryFor(bucket: R2Bucket, id: string, folder: Folder, withdrawn?: Set<string>): Promise<StoryEntry | null> {
  const meta = await readMeta(bucket, id, withdrawn);
  const version = meta === null ? null : offeredVersion(meta, folder.versions);
  return meta === null || version === null ? null : { id, meta, version, hasCover: folder.hasCover, audio: offeredAudio(meta, folder), heldAudio: folder.audio, heldHd: folder.hdVersions, heldQuick: folder.quickVersions, heldInside: folder.inside, heldPreview: folder.preview, heldPreviewAudio: folder.previewAudio, ...(folder.editionFiles === undefined ? {} : { editionFiles: folder.editionFiles }) };
}

function heldFilesOf(folder: Folder): HeldFiles {
  return { packages: folder.versions, hd: folder.hdVersions, quick: folder.quickVersions, audio: folder.audio, preview: folder.preview, previewAudio: folder.previewAudio };
}

/** Slice 806 A: the entry with the good editions of its folder (an unreadable, broken or incomplete one is left out and named in `skipped`). Never throws. */
async function withFolderEditions(bucket: R2Bucket, entry: StoryEntry, folder: Folder, skipped: string[] = []): Promise<StoryEntry> {
  if (folder.editionFiles === undefined) return entry;
  const read = async (name: string): Promise<unknown> => (await bucket.get(`${storyFolder(entry.id)}${name}`))?.json() ?? null;
  const editions = await readEditions(folder.editionFiles, heldFilesOf(folder), read, skipped);
  return editions.length === 0 ? entry : { ...entry, editions };
}

/** Every complete story of the bucket, without tags. `strict` (the book update, Slice 786 A3) throws on a listing it could not read to the end. */
export async function readEntries(bucket: R2Bucket, strict = false, unreadable?: string[], editions = false, skippedEditions: string[] = []): Promise<StoryEntry[]> {
  const folders = groupFolders(await listStoryKeys(bucket, STORIES_PREFIX, strict));
  const ids = completeIds(folders).slice(0, MAX_STORIES);
  // Slice 283 F3: meta.json reads run at a fixed concurrency (META_READ_CONCURRENCY), a sliding window: not all at once, not in sequential batches.
  const withdrawn = new Set<string>();
  const entries = await mapWithConcurrency(ids, META_READ_CONCURRENCY, async (id) => {
    const folder = folders.get(id) ?? emptyFolder();
    const entry = await entryFor(bucket, id, folder, withdrawn);
    return entry !== null && editions ? withFolderEditions(bucket, entry, folder, skippedEditions) : entry;
  });
  // Slice 786 A3: a folder with a meta.json and a package that gave no entry (unparseable meta, a version not uploaded) is named to the book update, which keeps it listed.
  if (unreadable !== undefined) ids.forEach((id, index) => { if (entries[index] === null && !withdrawn.has(id)) unreadable.push(id); });
  return entries.filter((entry): entry is StoryEntry => entry !== null);
}

/**
 * Slice 786 B2: the finished list from the tables (listed books, their tags put on, in list order), one batch in one D1 session. Throws when the
 * database does or holds no book, so an empty table is never served as an empty store. The tags are the saved ones: `book_tags` once the daily
 * job has written them, else the latest `store_tags` day (the first deploy), and New is worked out here, live.
 */
export async function entriesFromTables(db: D1Database, readFrom: ReadConstraint = ReadFrom.AnyCopy): Promise<StoryEntry[]> {
  const { entries, saved, writers } = await readTableList(db, readFrom);
  return carryWriterNames(listedFrom(await withTableEditions(db, entries, readFrom), saved), writers); // Slice 806 A: editions are read on their own, so a missing table changes nothing
}

/** The entries with their tags put on, in list order: the one place both reads end in (the comparison command, worker/compare-book-lists.mjs, uses it too). */
export function listedFrom(entries: readonly StoryEntry[], saved: ReadonlyMap<string, StoreTag> | null): StoryEntry[] {
  return withStoreTags(entries, saved).sort(compareEntries);
}

/** With no database binding at all (a bare bucket, as in a test or a dev run) the list is still read from the bucket; every deployed config binds STATS. */
async function bucketEntries(bucket: R2Bucket): Promise<StoryEntry[]> {
  return listedFrom(await readEntries(bucket), null);
}

function buildEntries(bucket: R2Bucket, db: D1Database | undefined): Promise<StoryEntry[]> {
  return db === undefined ? bucketEntries(bucket) : entriesFromTables(db);
}

/** Slice 786 B3: the kept copy of the finished list, whatever its age, for when the tables can't be read; one log line says so. Null when there is none. */
async function keptList(bucket: R2Bucket): Promise<readonly StoryEntry[] | null> {
  const kept = await readListFile(bucket);
  if (kept === null) return null;
  console.warn(`book list: served from the kept file, written ${Math.round((Date.now() - kept.at) / 60_000)} minutes ago`);
  return kept.entries;
}

/** Slice 786 B3: writes the finished list as the kept file, from a good non-empty read only. Never throws. */
export async function writeKeptList(bucket: R2Bucket, db: D1Database): Promise<boolean> {
  try {
    return await writeListFile(bucket, await entriesFromTables(db, ReadFrom.Primary)); // the primary: a lagging read copy must not become the file the outage serves
  } catch (error) {
    console.warn(`book list: the kept file was not written, the tables could not be read (${errorName(error)})`);
    return false;
  }
}

/** Slice 786 B3: writes the kept file when it does not exist yet (the first hourly run after the deploy changes nothing and would never write it). */
export async function writeKeptListIfMissing(bucket: R2Bucket, db: D1Database): Promise<boolean> {
  // Slice 806 A: also when the file is of an older shape: the older one still answers an outage, and is replaced here by the current one
  return (await listFileExists(bucket)) && (await readListFile(bucket, true)) !== null ? false : writeKeptList(bucket, db);
}

/** Slice 643 (786 B): the daily cron's work (worker/index.ts): ranks the listed books (from the tables) by their play counts, saves the day's tags in `book_tags`, then writes the kept list. */
export async function refreshStoreTags(env: { DOWNLOADS?: R2Bucket; STATS?: D1Database }, now: number = Date.now()): Promise<void> {
  if (env.STATS === undefined) {
    console.warn("store tags: skipped, no STATS binding");
    return;
  }
  await computeStoreTags(env.STATS, await readTagCandidates(env.STATS), now);
  if (env.DOWNLOADS !== undefined) await writeKeptList(env.DOWNLOADS, env.STATS);
}

async function mapWithConcurrency<T, R>(items: readonly T[], limit: number, work: (item: T) => Promise<R>): Promise<R[]> {
  const results = new Array<R>(items.length);
  let next = 0;
  const lane = async (): Promise<void> => {
    while (next < items.length) {
      const index = next++;
      results[index] = await work(items[index] as T);
    }
  };
  await Promise.all(Array.from({ length: Math.min(limit, items.length) }, lane));
  return results;
}

/**
 * Slice 283 F2: what the Worker lends the listing so a new isolate or colo need not rebuild it on the request path.
 * `defer` finishes work after the answer (the Worker's `ctx.waitUntil`); `shared` is the colo's Cache API (`caches.default`);
 * `rebuildBudgetMs` is how long a caller waits for a rebuild while an older list is held (F1).
 * `oldOnlyOnFailure` (the apps' list) has no such budget: see `sharedEntries`.
 */
export interface CatalogueRuntime {
  readonly defer?: (work: Promise<unknown>) => void;
  readonly shared?: SharedCatalogue;
  readonly rebuildBudgetMs?: number;
  readonly oldOnlyOnFailure?: boolean;
  /** Slice 786 C1: told where the list of this one request came from (made per request, so a parallel request never overwrites it). */
  readonly reportSource?: (source: ListSourceName) => void;
}

/** The two Cache API calls used (`caches.default` has both). */
export interface SharedCatalogue {
  match(request: Request): Promise<Response | undefined>;
  put(request: Request, response: Response): Promise<void>;
}

function sharedKey(): Request {
  return new Request(SHARED_CATALOGUE_URL);
}

function errorName(error: unknown): string {
  return error instanceof Error ? error.name : typeof error;
}

function parseShared(body: unknown): CachedStories | null {
  const stored = body as { v?: unknown; at?: unknown; entries?: unknown; writers?: Parameters<typeof carryWriterNames>[1] } | null;
  if (typeof stored !== "object" || stored === null || stored.v !== SHARED_SCHEMA_VERSION || typeof stored.at !== "number" || !Array.isArray(stored.entries)) return null;
  if (Date.now() - stored.at >= SHARED_HOLD_MS || !stored.entries.every(isEntryShape)) return null;
  return { at: stored.at, entries: carryWriterNames(stored.entries, stored.writers) };
}

async function fetchShared(shared: SharedCatalogue): Promise<CachedStories | null> {
  const hit = await shared.match(sharedKey());
  return hit === undefined ? null : parseShared(await hit.json());
}

async function readShared(runtime: CatalogueRuntime | undefined): Promise<CachedStories | null> {
  if (runtime?.shared === undefined) return null;
  try {
    return await fetchShared(runtime.shared);
  } catch (error) {
    // no-fallback: the shared copy is an extra; the list is rebuilt from R2. Only the error's name is logged, so a broken Cache API shows.
    console.warn(`catalogue shared read failed: ${errorName(error)}`);
    return null;
  }
}

// An older build (a slow rebuild that ends after a newer one) never replaces a newer copy.
async function writeShared(runtime: CatalogueRuntime | undefined, built: CachedStories): Promise<void> {
  if (runtime?.shared === undefined) return;
  try {
    const stored = await fetchShared(runtime.shared).catch(() => null); // an unreadable copy is overwritten
    if (stored !== null && stored.at >= built.at) return;
    const headers = { "Content-Type": "application/json", "Cache-Control": `public, s-maxage=${SHARED_HOLD_SECONDS}` };
    await runtime.shared.put(sharedKey(), new Response(JSON.stringify({ v: SHARED_SCHEMA_VERSION, ...built, writers: writerNamesOf(built.entries) }), { headers }));
  } catch (error) {
    // no-fallback: the shared copy is an extra; the next isolate rebuilds
    console.warn(`catalogue shared write failed: ${errorName(error)}`);
  }
}

// The list with no runtime (Alexa): a 60 s isolate cache, each caller builds its own when it is stale, null (503) on failure.
async function plainEntries(bucket: R2Bucket, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  const cached = cache.get(bucket);
  if (cached && Date.now() - cached.at < LISTING_CACHE_MS) return cached.entries;
  try {
    const built = { at: Date.now(), entries: await buildEntries(bucket, db) };
    keepNewest(cache, bucket, built);
    return built.entries;
  } catch {
    return keptList(bucket); // not kept in the isolate: the next request tries the tables again
  }
}

/** A note that a request of this isolate is rebuilding, so the others that hold a list serve it and start no rebuild of their own (the apps only while it is under `SHARED_FRESH_MS` old). */
interface RebuildNote {
  readonly at: number;
}

const rebuildNotes = new WeakMap<R2Bucket, RebuildNote>();
const rebuildFailedAt = new WeakMap<R2Bucket, number>();

// Slice 283 F4: a failed rebuild is one console line with the error's name only (no ids or titles), logged here and nowhere else.
async function refreshShared(bucket: R2Bucket, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  const note: RebuildNote = { at: Date.now() };
  rebuildNotes.set(bucket, note);
  try {
    const built = { at: note.at, entries: await buildEntries(bucket, db) };
    keepNewest(sharedCache, bucket, built);
    rebuildFailedAt.delete(bucket);
    const writing = writeShared(runtime, built);
    if (runtime.defer !== undefined) runtime.defer(writing);
    else await writing;
    return built.entries;
  } catch (error) {
    rebuildFailedAt.set(bucket, Date.now());
    console.warn(`catalogue rebuild failed: ${errorName(error)}`);
    return null;
  } finally {
    if (rebuildNotes.get(bucket) === note) rebuildNotes.delete(bucket);
  }
}

/** This request's own rebuild; its promise is never kept for another request. */
function rebuild(bucket: R2Bucket, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  const started = refreshShared(bucket, runtime, db);
  runtime.defer?.(started); // finishes, and keeps its list, after this caller answered from the older one or hung up
  return started;
}

/** Another request started a rebuild that has not ended. The note is trusted only for `REBUILD_NOTE_MS`: a killed request never takes its own away. */
function rebuildRunning(bucket: R2Bucket): boolean {
  const note = rebuildNotes.get(bucket);
  return note !== undefined && Date.now() - note.at < REBUILD_NOTE_MS;
}

/** The newer of the isolate's own list and the colo's shared one; neither is discarded for being old (F1). */
function newest(own: CachedStories | undefined, shared: CachedStories | null): CachedStories | null {
  if (own === undefined) return shared;
  return shared !== null && shared.at > own.at ? shared : own;
}

function afterBudget(entries: readonly StoryEntry[], runtime: CatalogueRuntime): { promise: Promise<readonly StoryEntry[]>; cancel: () => void } {
  let timer: ReturnType<typeof setTimeout> | null = null;
  const promise = new Promise<readonly StoryEntry[]>((resolve) => {
    timer = setTimeout(() => resolve(entries), runtime.rebuildBudgetMs ?? REBUILD_BUDGET_MS);
  });
  return { promise, cancel: () => clearTimeout(timer) };
}

async function rebuildOrKeep(bucket: R2Bucket, held: CachedStories, heldFrom: ListSourceName, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[]> {
  const answer = await rebuiltOrHeld(bucket, held, runtime, db);
  return reported(runtime, answer === held.entries ? heldFrom : ListSource.Database, answer);
}

async function rebuiltOrHeld(bucket: R2Bucket, held: CachedStories, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[]> {
  if (runtime.oldOnlyOnFailure) return (await rebuild(bucket, runtime, db)) ?? held.entries;
  const slow = afterBudget(held.entries, runtime);
  try {
    return (await Promise.race([rebuild(bucket, runtime, db), slow.promise])) ?? held.entries;
  } finally {
    slow.cancel();
  }
}

function recentlyFailed(bucket: R2Bucket): boolean {
  const failedAt = rebuildFailedAt.get(bucket);
  return failedAt !== undefined && Date.now() - failedAt < REBUILD_BACKOFF_MS;
}

// This request's own build failed with no list held: another request of a cold burst may have stored one since (Slice 754 A4).
async function storedMeanwhile(bucket: R2Bucket, runtime: CatalogueRuntime): Promise<readonly StoryEntry[] | null> {
  const own = sharedCache.get(bucket);
  if (own !== undefined && Date.now() - own.at < SHARED_HOLD_MS) return reported(runtime, ListSource.Isolate, own.entries);
  const shared = await readShared(runtime);
  if (shared !== null) return reported(runtime, ListSource.Location, shared.entries);
  const file = await keptList(bucket);
  return reported(runtime, file === null ? ListSource.None : ListSource.File, file);
}

/** Tells the request's reporter where the list came from, and passes the list on. */
function reported<T>(runtime: CatalogueRuntime, source: ListSourceName, entries: T): T {
  runtime.reportSource?.(source);
  return entries;
}

/**
 * The apps' and the Sonos list (a runtime was passed). Slice 283 F1/F2: the isolate's list is fresh for a minute. A list up to
 * `SHARED_FRESH_MS` old (here or in the colo's Cache API) is served at once while a rebuild runs after the answer, when the caller can
 * defer work. An older one, up to `SHARED_HOLD_MS`:
 * - the apps (`oldOnlyOnFailure`, Slice 754 A4/A5) get it only when a rebuild failed (their own, or one in the last `REBUILD_BACKOFF_MS`,
 *   when R2 is not tried again); otherwise each request builds its own and waits for it, also while another request is building;
 * - Sonos also gets it when its rebuild runs past `REBUILD_BUDGET_MS` or another request's is running.
 * With no list held each caller builds its own (A2: nobody waits on another request) and, if that fails, takes one stored meanwhile.
 * Null only when no list of the last `SHARED_HOLD_MS` is held and the bucket can't be read.
 */
async function sharedEntries(bucket: R2Bucket, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  const stored = sharedCache.get(bucket);
  const age = stored === undefined ? Infinity : Date.now() - stored.at;
  if (stored && age < LISTING_CACHE_MS) return reported(runtime, ListSource.Isolate, stored.entries);
  if (stored && age < SHARED_FRESH_MS && (recentlyFailed(bucket) || rebuildRunning(bucket))) return reported(runtime, ListSource.Isolate, stored.entries);
  const held = newest(age < SHARED_HOLD_MS ? stored : undefined, await readShared(runtime));
  if (held === null) return rebuiltOrStored(bucket, runtime, db);
  const heldFrom = held === stored ? ListSource.Isolate : ListSource.Location;
  const fresh = Date.now() - held.at < SHARED_FRESH_MS;
  if (recentlyFailed(bucket) || (rebuildRunning(bucket) && (fresh || !runtime.oldOnlyOnFailure))) return reported(runtime, heldFrom, held.entries);
  if (runtime.defer !== undefined && fresh) {
    keepNewest(sharedCache, bucket, held);
    void rebuild(bucket, runtime, db);
    return reported(runtime, heldFrom, held.entries);
  }
  return rebuildOrKeep(bucket, held, heldFrom, runtime, db);
}

/** No list held: this request's own build (the tables), else one stored meanwhile. */
async function rebuiltOrStored(bucket: R2Bucket, runtime: CatalogueRuntime, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  const built = await rebuild(bucket, runtime, db);
  return built === null ? storedMeanwhile(bucket, runtime) : reported(runtime, ListSource.Database, built);
}

/** Complete stories; null when the bucket can't be read (never "empty"); a failed read is not cached. */
function currentEntries(bucket: R2Bucket, runtime: CatalogueRuntime | undefined, db: D1Database | undefined): Promise<readonly StoryEntry[] | null> {
  return runtime === undefined ? plainEntries(bucket, db) : sharedEntries(bucket, runtime, db);
}

// A cover or download is checked against the story's own folder, not the cached listing, so a story that was
// just uploaded or replaced is served at once. A failed R2 read throws and becomes a 503.
async function freshEntry(bucket: R2Bucket, id: string, editions = false): Promise<StoryEntry | null> {
  const folder = groupFolders(await listStoryKeys(bucket, `${STORIES_PREFIX}${id}/`)).get(id);
  const entry = folder === undefined ? null : await entryFor(bucket, id, folder);
  return entry !== null && folder !== undefined && editions ? withFolderEditions(bucket, entry, folder) : entry;
}

/** The entry with its editions read from the folder; the entry itself when that fails (the request is then judged as it was before editions). */
async function withEditionsRead(bucket: R2Bucket, id: string, entry: StoryEntry): Promise<StoryEntry> {
  try {
    return (await freshEntry(bucket, id, true)) ?? entry;
  } catch {
    return entry; // no-fallback: an edition that cannot be read only means the older sound is not offered
  }
}

function jsonResponse(body: unknown, status: number, cacheControl: string): Response {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": JSON_CONTENT_TYPE, "Cache-Control": cacheControl } });
}

/** Slice 357: every error but a 400 is the status alone, with no body; the app shows its own translated text for it. */
function statusOnly(status: number): Response {
  return new Response(null, { status, headers: { "Cache-Control": NO_CACHE } });
}

/** Slice 357: a 400 is the only error that speaks: `{"message": "<English sentence>"}`, shown by the app as it is. For a request the user can fix. */
export function badRequest(message: string): Response {
  return jsonResponse({ message }, HTTP_BAD_REQUEST, NO_CACHE);
}

// ---- Slice 806 A3: the list for one reader schema ----

/** The lists made from one list of entries, by who asked; the entries array is the key, so a rebuilt list never shows an old answer and two schemas never share one. */
const listsBySchema = new WeakMap<readonly StoryEntry[], Map<string, readonly StoryEntry[]>>();

/** The entry as one of its editions says (its version, sounds, preview and sizes); titles, prices, tags and pictures stay the newest meta.json's (decision 8). */
export function entryAsEdition(entry: StoryEntry, edition: Edition): StoryEntry {
  const held = heldOfEdition(edition);
  const audio = Object.fromEntries(Object.entries(edition.audio).map(([language, { listenSeconds: _seconds, listenTake: _take, ...pack }]) => [language, pack]));
  const offered = Object.keys(audio).length > 0 ? audio : null;
  const meta = { ...entry.meta, version: edition.version, schemaVersion: edition.formatVersion, audio: offered, bytes: edition.bytes, hdBytes: edition.hdBytes, quickBytes: edition.quickBytes };
  return {
    ...entry, version: edition.version, meta, audio: offered, heldAudio: held.audio, heldHd: edition.hdBytes === null ? [] : [edition.version], heldQuick: edition.quickBytes === null ? [] : [edition.version],
    heldPreview: held.preview, heldPreviewAudio: held.previewAudio,
  };
}

/** The state meta.json says now, as an edition: always the newest candidate, so a book's stored editions can only add older states, never hide the current one (even a stale edition file). */
export function currentAsEdition(entry: StoryEntry): Edition {
  const previewVersion = entry.heldPreview?.includes(entry.version) === true ? entry.version : null;
  const audio = entry.audio ?? {};
  const sounds = Object.entries(audio).filter(([language, pack]) => entry.heldPreviewAudio?.[language]?.includes(pack.version) === true).map(([language, pack]) => [language, pack.version] as const);
  return {
    id: "~current", version: entry.version, formatVersion: entry.meta.schemaVersion, bytes: entry.meta.bytes, hdBytes: entry.heldHd?.includes(entry.version) === true ? entry.meta.hdBytes : null,
    quickBytes: entry.heldQuick?.includes(entry.version) === true ? entry.meta.quickBytes : null, preview: previewVersion === null ? null : { version: previewVersion, audio: Object.fromEntries(sounds) }, audio,
  };
}

/** The editions a reader may get for a book, newest first: what meta.json says now, then the stored editions. Undefined (the book is left as it is) when the book has no stored edition. */
function candidatesOf(entry: StoryEntry): readonly Edition[] | undefined {
  const stored = choosable(entry);
  return stored === undefined ? undefined : [currentAsEdition(entry), ...stored];
}

/** True when the edition says what the entry already says (same package and same sound pack versions): then the entry is kept whole, with its listening tracks and sizes. */
function sameFiles(entry: StoryEntry, edition: Edition): boolean {
  const own = Object.entries(entry.audio ?? {});
  return edition.version === entry.version && own.length === Object.keys(edition.audio).length && own.every(([language, pack]) => edition.audio[language]?.version === pack.version);
}

/** A book no schema the app reads has an edition for: in the list, marked, with no files. */
export function entryNeedingNewerApp(entry: StoryEntry): StoryEntry {
  return { ...entry, needsNewerApp: true, audio: null, heldAudio: {}, heldHd: [], heldQuick: [], heldPreview: [], heldPreviewAudio: {}, meta: { ...entry.meta, audio: null, hdBytes: null, quickBytes: null } };
}

function entryFor806(entry: StoryEntry, pick: BookPick, marked: boolean): StoryEntry[] {
  if (pick.kind === Pick.AsIs) return [entry];
  if (pick.kind === Pick.Edition) return [sameFiles(entry, pick.edition) ? entry : entryAsEdition(entry, pick.edition)];
  return marked ? [entryNeedingNewerApp(entry)] : []; // decision 11: an app that sends no schema cannot be told, so the book is left out of its list
}

/**
 * Slice 789 B: the one book as the readers (a schema's `[n]`, or null for the newest) get it, by the same choice the list makes (Slice 806 decision 9): the entry itself, one made from an edition,
 * or (`marked`) one with no files that says it needs a newer app; empty when the book is left out. The books API and the date derivation use this, never a second way.
 */
export function entryForReaders(entry: StoryEntry, readers: readonly number[] | null, marked: boolean): StoryEntry[] {
  return readers === null ? [entry] : entryFor806(entry, pickFor(candidatesOf(entry), readers), marked);
}

/**
 * Slice 789 B3: the book's own folder read fresh (with its editions) as the request's schema gets it: the entry (with `needsNewerApp` and no files when no edition is readable),
 * or null when the book is not there. The folder is read on every call (a file just uploaded is answered at once, as the story routes do); a failed R2 read throws.
 */
export async function entryReadBy(bucket: R2Bucket, id: string, asked: ReturnType<typeof schemaRequestOf>, label: string | null): Promise<{ readonly newest: StoryEntry; readonly given: StoryEntry } | null> {
  const newest = await freshEntry(bucket, id, true);
  if (newest === null) return null;
  const readers = readersOfRequest(asked, await readersPlanFor([newest], bucket), labelVersionOf(label));
  return { newest, given: entryForReaders(newest, readers, true)[0] ?? newest };
}

export async function readersPlanFor(entries: readonly StoryEntry[], bucket: R2Bucket): Promise<ReaderPlan> {
  const seen = Math.max(1, ...entries.flatMap((entry) => (entry.editions === undefined ? [] : [newestSchemaIn(entry.editions)])));
  return readReaderPlan(bucket, Date.now(), seen);
}

/**
 * The list an app gets. With no edition anywhere (no table, no file, a broken file) this returns `entries` itself, so the list is today's list byte for byte. `latest` and a schema
 * newer than any known one get the newest books too. The answer is kept per (entries, request kind, readers).
 */
export async function listForReader(entries: readonly StoryEntry[], asked: ReturnType<typeof schemaRequestOf>, label: string | null, bucket: R2Bucket): Promise<readonly StoryEntry[]> {
  if (asked.kind === "latest" || !entries.some((entry) => choosable(entry) !== undefined)) return entries;
  try {
    const plan = await readersPlanFor(entries, bucket);
    const readers = readersOfRequest(asked, plan, labelVersionOf(label));
    if (readers === null) return entries;
    const key = `${asked.kind}:${readers.join(",")}`;
    const kept = listsBySchema.get(entries)?.get(key);
    if (kept !== undefined) return kept;
    const picked = entries.flatMap((entry) => entryFor806(entry, pickFor(candidatesOf(entry), readers), asked.kind === "schema"));
    const unchanged = picked.length === entries.length && picked.every((entry, index) => entry === entries[index]);
    const made = unchanged ? entries : carryWriterNames(picked, writerNamesOf(entries));
    listsBySchema.set(entries, (listsBySchema.get(entries) ?? new Map()).set(key, made));
    return made;
  } catch {
    return entries; // no-fallback: whatever goes wrong here, the list is today's list
  }
}

function listResponse(entries: readonly StoryEntry[], pathPrefix: string, isHead: boolean, variesByApp = false): Response {
  const writerNames = writerNamesOf(entries); // Slice 776: the writers with names and no listed book; `{}` too, so the publish check sees this Worker carries names
  const body = { schemaVersion: LIST_SCHEMA_VERSION, stories: entries.map((entry) => toListItem(entry, pathPrefix)), ...(writerNames === undefined ? {} : { writerNames }) };
  const response = jsonResponse(body, 200, LIST_CACHE_CONTROL);
  if (variesByApp) response.headers.set("Vary", CLIENT_HEADER); // Slice 806 A3: with no `schema` in the address the app's label decides (1.152.6 gets schema 4), so a cache must not share the answer
  return isHead ? new Response(null, { status: 200, headers: response.headers }) : response;
}

/** Streams an R2 object with Range and conditional support (downloads.ts `serveObject`), passed in by index.ts. */
export type ObjectServer = (request: Request, bucket: R2Bucket, file: ServedFile, cacheControl: string) => Promise<Response>;

function requestedVersion(url: URL): number | null | "invalid" {
  const text = url.searchParams.get(VERSION_PARAM);
  if (text === null) return null;
  return POSITIVE_INTEGER.test(text) ? Number(text) : "invalid";
}

function coverFile(id: string): ServedFile {
  return { key: storyCoverKey(id), contentType: JPEG_CONTENT_TYPE, fileName: STORY_COVER_FILE, disposition: "inline", unavailable: ErrorCode.StoryUnavailable };
}

function packageFile(id: string, version: number): ServedFile {
  return {
    key: storyPackageKey(id, version),
    contentType: PACKAGE_CONTENT_TYPE,
    fileName: storyPackageFileName(version),
    disposition: "attachment",
    unavailable: ErrorCode.StoryUnavailable,
  };
}

// cover.jpg is one key per story that the owner may replace, so a cover is never cached as immutable, ?v= or not.
function serveCover(request: Request, bucket: R2Bucket, entry: StoryEntry, serve: ObjectServer): Promise<Response> {
  if (!entry.hasCover) return Promise.resolve(statusOnly(404));
  return serve(request, bucket, coverFile(entry.id), COVER_CACHE);
}

/** Slice 648 A3: the picture number of an `inside-<n>` path segment (1 to `INSIDE_PICTURE_COUNT`), or null for any other segment. */
export function insideNumberOf(segment: string): number | null {
  const number = Number(INSIDE_SEGMENT.exec(segment)?.[1] ?? 0);
  return number >= 1 && number <= INSIDE_PICTURE_COUNT ? number : null;
}

function insideFile(id: string, number: number): ServedFile {
  const fileName = `inside-${number}.jpg`;
  return { key: `${storyFolder(id)}${fileName}`, contentType: JPEG_CONTENT_TYPE, fileName, disposition: "inline", unavailable: ErrorCode.StoryUnavailable };
}

// Slice 648 A3: a small copy of one of the book's first page pictures, served with no purchase proof like the cover (paidDenial lets any segment but the files pass); like the cover it is one key the owner may replace, so never immutable.
function serveInside(request: Request, bucket: R2Bucket, entry: StoryEntry, number: number, serve: ObjectServer): Promise<Response> {
  if (entry.heldInside?.includes(number) !== true) return Promise.resolve(statusOnly(404));
  return serve(request, bucket, insideFile(entry.id, number), COVER_CACHE);
}

function previewFile(id: string, version: number): ServedFile {
  const fileName = `preview-v${version}.dino`;
  return { key: `${storyFolder(id)}${fileName}`, contentType: PACKAGE_CONTENT_TYPE, fileName, disposition: "attachment", unavailable: ErrorCode.StoryUnavailable };
}

function previewAudioFile(id: string, language: string, version: number): ServedFile {
  const fileName = `preview-audio-${language}-v${version}.zip`;
  return { key: `${storyFolder(id)}${fileName}`, contentType: AUDIO_CONTENT_TYPE, fileName, disposition: "attachment", unavailable: ErrorCode.StoryUnavailable };
}

// Slice 648 E2: the 2-page preview of a PAID book, with no purchase proof (paidDenial lets these segments pass; the full package, audio and listen routes stay behind it). A free book has no preview (404), and so does
// a version the folder does not hold. Like the cover and the inside pictures the files carry the short public cache rule, so a rebuilt preview of the same version is seen within the hour.
// Slice 804 A4: a phone still holding the list from before a publish asks for the preview version that list named, so any version whose file is in the private bucket is served (paid books only; a missing file stays 404),
// not only the version the list offers now. The key is built from the validated id, a positive whole version and a validated language, so nothing else of the bucket can be named.
async function previewHeld(bucket: R2Bucket, file: ServedFile, offered: boolean): Promise<boolean | "unreadable"> {
  if (offered) return true;
  try {
    return (await bucket.head(file.key)) !== null;
  } catch {
    return "unreadable";
  }
}

async function servePreview(request: Request, bucket: R2Bucket, entry: StoryEntry, serve: ObjectServer): Promise<Response> {
  const version = requestedVersion(new URL(request.url));
  const wanted = version === "invalid" ? null : (version ?? entry.version);
  if (entry.meta.access !== "paid" || wanted === null) return statusOnly(404);
  const file = previewFile(entry.id, wanted);
  const held = await previewHeld(bucket, file, entry.heldPreview?.includes(wanted) === true);
  if (held === "unreadable") return statusOnly(503);
  return held ? serve(request, bucket, file, COVER_CACHE) : statusOnly(404);
}

async function servePreviewAudio(request: Request, bucket: R2Bucket, entry: StoryEntry, language: string, serve: ObjectServer): Promise<Response> {
  const version = requestedVersion(new URL(request.url));
  if (entry.meta.access !== "paid" || version === null || version === "invalid" || !isAudioLanguage(language)) return statusOnly(404);
  const file = previewAudioFile(entry.id, language, version);
  const held = await previewHeld(bucket, file, entry.heldPreviewAudio?.[language]?.includes(version) === true);
  if (held === "unreadable") return statusOnly(503);
  return held ? serve(request, bucket, file, COVER_CACHE) : statusOnly(404);
}

/** Slice 346: while the paid-books switch is on, a paid book's files are never kept by a shared cache (a proof-bearing 200 must not be served to a caller with no proof). With the switch off every response and header is origin/main's. */
export const PAID_CACHE = "private, no-store";

// Without ?v= the newest package is sent and never kept; with it, that exact version is immutable.
function serveDownload(request: Request, bucket: R2Bucket, entry: StoryEntry, version: number | null, serve: ObjectServer): Promise<Response> {
  return serve(request, bucket, packageFile(entry.id, version ?? entry.version), version === null ? NO_CACHE : VERSIONED_CACHE);
}

function hdPackageFile(id: string, version: number): ServedFile {
  return {
    key: storyHdPackageKey(id, version),
    contentType: PACKAGE_CONTENT_TYPE,
    fileName: storyHdPackageFileName(version),
    disposition: "attachment",
    unavailable: ErrorCode.StoryUnavailable,
  };
}

function quickPackageFile(id: string, version: number): ServedFile {
  const fileName = `story-v${version}.quick.dino`;
  return { key: `${storyFolder(id)}${fileName}`, contentType: PACKAGE_CONTENT_TYPE, fileName, disposition: "attachment", unavailable: ErrorCode.StoryUnavailable };
}

// Slice 463: the quick package of one version, only when the folder holds that file (a missing one is a 404, never a fall back to the standard pack: the app asked for these pictures).
function serveQuickDownload(request: Request, bucket: R2Bucket, entry: StoryEntry, version: number | null, serve: ObjectServer): Promise<Response> {
  const wanted = version ?? entry.version;
  if (entry.heldQuick?.includes(wanted) !== true) return Promise.resolve(statusOnly(404));
  return serve(request, bucket, quickPackageFile(entry.id, wanted), version === null ? NO_CACHE : VERSIONED_CACHE);
}

/** Slice 375 B: the `?size=` of a download request: standard when absent, `invalid` for any name outside PACKAGE_SIZES. */
function requestedSize(url: URL): PackageSize | "invalid" {
  const text = url.searchParams.get(SIZE_PARAM);
  if (text === null) return "standard";
  return (PACKAGE_SIZES as readonly string[]).includes(text) ? (text as PackageSize) : "invalid";
}

// Slice 375 B: the high-res package of one version, only when the folder holds that file (a missing one is a 404, never a fall back to the standard pack: the app asked for these pictures).
function serveHdDownload(request: Request, bucket: R2Bucket, entry: StoryEntry, version: number | null, serve: ObjectServer): Promise<Response> {
  const wanted = version ?? entry.version;
  if (entry.heldHd?.includes(wanted) !== true) return Promise.resolve(statusOnly(404));
  return serve(request, bucket, hdPackageFile(entry.id, wanted), version === null ? NO_CACHE : VERSIONED_CACHE);
}

// Slice 246 B2: the pack of one book language at one version. Both must be what meta.json lists and the folder holds (entry.audio), so a stale or guessed pair is a 404.
// Slice 360: the one version just below the listed one is served too when the folder still holds it (a phone with the listing from before the last re-render asks for it, and used to get a 404).
function serveAudio(request: Request, bucket: R2Bucket, entry: StoryEntry, language: string, serve: ObjectServer): Promise<Response> {
  const version = requestedVersion(new URL(request.url));
  const offered = isAudioLanguage(language) ? entry.audio?.[language] : undefined;
  if (version === null || version === "invalid" || offered === undefined || !(servesAudioVersion(entry, language, offered.version, version) || servesEditionAudio(entry, language, version))) return Promise.resolve(statusOnly(404));
  const size = requestedSize(new URL(request.url));
  if (size !== "standard") return Promise.resolve(badRequest("Unknown pack size. Use standard.")); // Slice 463 F5 and item 6: an audio pack has no high-res and no quick copy
  return serve(request, bucket, audioFile(entry.id, language, version), VERSIONED_CACHE);
}

/** Slice 360: the listed version, or the highest older one the folder holds. */
export function servesAudioVersion(entry: StoryEntry, language: string, listed: number, asked: number): boolean {
  if (asked === listed) return true;
  const older = (entry.heldAudio?.[language] ?? []).filter((held) => held < listed);
  return older.length > 0 && asked === Math.max(...older);
}

/** Slice 806 A3: a sound pack version that one of the book's editions names is served too (an app that was given an older edition asks for that pack), as long as its file is in the folder (`serve` answers 404 otherwise). */
export function servesEditionAudio(entry: StoryEntry, language: string, asked: number): boolean {
  return choosable(entry)?.some((edition) => edition.audio[language]?.version === asked) === true;
}

/** True when the listed sound (or the one just below it) answers the request, so no edition needs to be read. */
function answeredByListing(entry: StoryEntry, language: string, url: URL): boolean {
  const version = requestedVersion(url);
  const offered = isAudioLanguage(language) ? entry.audio?.[language] : undefined;
  return typeof version === "number" && offered !== undefined && servesAudioVersion(entry, language, offered.version, version);
}

function audioFile(id: string, language: string, version: number): ServedFile {
  const fileName = `audio-${language}-v${version}.zip`;
  return { key: `${storyFolder(id)}${fileName}`, contentType: AUDIO_CONTENT_TYPE, fileName, disposition: "attachment", unavailable: ErrorCode.StoryUnavailable };
}

// Slice 281: the one listening track of a book language, for smart speakers. Same rule as the pack: meta lists that language at that version with a track length AND the .m4a is in the folder.
// Range, HEAD and If-Range are serveObject's (downloads.ts), passed in as `serve`.
function serveListen(request: Request, bucket: R2Bucket, entry: StoryEntry, language: string, serve: ObjectServer): Promise<Response> {
  const version = requestedVersion(new URL(request.url));
  const offered = isAudioLanguage(language) ? entry.audio?.[language] : undefined;
  if (version === null || version === "invalid" || offered === undefined || offered.version !== version || offered.listenSeconds === undefined) {
    return Promise.resolve(statusOnly(404));
  }
  const take = requestedTake(new URL(request.url));
  // Slice 771 E3: a request with no `t` (an old app, Alexa's signed link) gets the entry's current track; a `t` that is not the entry's take is a stale address.
  if (take === "invalid" || (take !== null && take !== offered.listenTake)) return Promise.resolve(statusOnly(404));
  return serve(request, bucket, listenFile(entry.id, language, version, offered.listenTake), VERSIONED_CACHE);
}

function requestedTake(url: URL): number | null | "invalid" {
  const raw = url.searchParams.get(TAKE_PARAM);
  if (raw === null) return null;
  return POSITIVE_INTEGER.test(raw) ? Number(raw) : "invalid";
}

function listenFile(id: string, language: string, version: number, take?: number): ServedFile {
  const fileName = listenFileName(language, version, take);
  return { key: `${storyFolder(id)}${fileName}`, contentType: LISTEN_CONTENT_TYPE, fileName, disposition: "inline", unavailable: ErrorCode.StoryUnavailable };
}

function serveStoryFile(request: Request, bucket: R2Bucket, entry: StoryEntry, segment: string, serve: ObjectServer): Promise<Response> {
  const version = requestedVersion(new URL(request.url));
  const inside = insideNumberOf(segment);
  if (version === "invalid" || (segment !== COVER_SEGMENT && segment !== DOWNLOAD_SEGMENT && segment !== PREVIEW_SEGMENT && inside === null)) {
    return Promise.resolve(statusOnly(404));
  }
  if (segment === COVER_SEGMENT) return serveCover(request, bucket, entry, serve);
  if (segment === PREVIEW_SEGMENT) return servePreview(request, bucket, entry, serve);
  if (inside !== null) return serveInside(request, bucket, entry, inside, serve);
  const size = requestedSize(new URL(request.url));
  if (size === "invalid") return Promise.resolve(badRequest(`Unknown picture size. Use ${PACKAGE_SIZES.join(" or ")}.`));
  if (size === "quick") return serveQuickDownload(request, bucket, entry, version, serve);
  return size === "hd" ? serveHdDownload(request, bucket, entry, version, serve) : serveDownload(request, bucket, entry, version, serve);
}

// Slice 346: the files of a paid book (package, audio packs, listening track; not the cover or the list) need a purchase proof while
// `paidBooks.enabled` is on. 402 = no proof, 403 = the store does not confirm it (or could not be asked). With the switch off, or when
// the gate cannot read it (the gate counts that as off), nothing is asked and the response is origin/main's: `Gate.Open`; `Gate.Passed` is a
// proof the store confirmed, whose file is then sent with PAID_CACHE.
const Gate = { Open: "open", Passed: "passed" } as const;

async function paidDenial(request: Request, entry: StoryEntry, segment: string, paid: PaidGate | undefined): Promise<Response | typeof Gate.Open | typeof Gate.Passed> {
  const isFile = segment === DOWNLOAD_SEGMENT || segment === AUDIO_SEGMENT || segment === LISTEN_SEGMENT || segment === PRINT_ACCESS_SEGMENT; // Slice 408: print-access is checked like a file, with the print family
  const family = segment === PRINT_ACCESS_SEGMENT ? ProductFamily.Print : ProductFamily.Read;
  if (paid === undefined || !isFile || entry.meta.access !== "paid") return Gate.Open;
  let answer: string;
  try {
    answer = await paid(request.headers.get(PROOF_HEADER), { id: entry.id, productId: entry.meta.productId, family }, request.headers.get(CLIENT_IP_HEADER) ?? UNKNOWN_CLIENT);
  } catch {
    return statusOnly(503); // the switch is on but a store check broke unexpectedly; never guess "owned"
  }
  if (answer === GateAnswer.Off) return Gate.Open;
  if (answer === GateAnswer.Allowed) return Gate.Passed;
  if (keptFreePasses(request, entry, segment, answer)) return Gate.Passed; // Slice 773 B1: a kept free book, no proof or one the store refuses
  if (answer === GateAnswer.RateLimited) return statusOnly(HTTP_TOO_MANY_REQUESTS); // over the per-client limit on store calls: never "owned"
  if (answer === GateAnswer.NoProof) return statusOnly(HTTP_PAYMENT_REQUIRED);
  return statusOnly(answer === GateAnswer.CannotVerify ? HTTP_UNAVAILABLE : HTTP_FORBIDDEN); // Slice 357: a store that cannot be asked is a server problem (503), not a refusal
}

/**
 * Slice 773 B1: `X-Kept-Free: 1` opens the package, audio and listening files of one of the 4 kept books when there is no proof or the store refuses it.
 * A switch off, a rate limit or a store that cannot be asked keep today's answer; the print check never takes this path. The file is sent as a proven one is (`Gate.Passed`, PAID_CACHE).
 */
function keptFreePasses(request: Request, entry: StoryEntry, segment: string, answer: string): boolean {
  if (segment === PRINT_ACCESS_SEGMENT) return false;
  if (answer !== GateAnswer.NoProof && answer !== GateAnswer.BadProof) return false;
  return claimsKeptFree(request, entry.id);
}

/** Slice 346: what the ticket source answers: a ticket, none (switch off, no Microsoft keys or no limiter: 404) or over the per-client limit (429). */
export type WindowsTicketAnswer = { readonly ticket: string } | { readonly none: true } | { readonly limited: true };

/** Slice 346: hands the Windows app the short-lived Entra ID ticket it needs to make a Microsoft Store ID key; `clientKey` only keys the rate limit and is never stored. */
export type WindowsTicketSource = (clientKey: string, reference?: WindowsReferenceName) => Promise<WindowsTicketAnswer>;

export const WINDOWS_TICKET_PATH = "/api/stories/windows-ticket";
const UNKNOWN_CLIENT = "unknown";
const CLIENT_IP_HEADER = "CF-Connecting-IP";
const HTTP_TOO_MANY_REQUESTS = 429;

const TICKET_APP_PARAM = "app";

/** Slice 408: `?app=print` asks for the print app's ticket; a missing or any other value is the Dino reader's. */
function ticketReferenceOf(request: Request): WindowsReferenceName {
  return new URL(request.url).searchParams.get(TICKET_APP_PARAM) === WindowsReference.Print ? WindowsReference.Print : WindowsReference.Dino;
}

async function ticketResponse(request: Request, ticket: WindowsTicketSource | undefined): Promise<Response> {
  let answer: WindowsTicketAnswer = { none: true };
  try {
    answer = ticket === undefined ? answer : await ticket(request.headers.get(CLIENT_IP_HEADER) ?? UNKNOWN_CLIENT, ticketReferenceOf(request));
  } catch {
    answer = { none: true }; // no ticket: the app then cannot make a Store ID key, so a Windows book stays unowned (never "owned")
  }
  if ("limited" in answer) return statusOnly(HTTP_TOO_MANY_REQUESTS);
  return "ticket" in answer ? jsonResponse({ ticket: answer.ticket }, 200, NO_CACHE) : statusOnly(404);
}

export const SUBSCRIPTION_PATH = "/api/stories/subscription";

/** The answer's JSON. Slice 502: `test` only when Play says the purchase is a test one. Slice 777 part B: `trial` and `autoRenew` only when the store said them. */
function subscriptionBody({ state, expiresAt, test, trial, autoRenew }: NonNullable<SubscriptionAnswer["status"]>): Record<string, unknown> {
  return { state, expiresAt, ...(test === true ? { test: true } : {}), ...(trial === undefined ? {} : { trial }), ...(autoRenew === undefined ? {} : { autoRenew }) };
}

/** Slice 384: the subscription's state and end date for the app (`{ state, expiresAt }`), never cached; error codes as the paid gate's (404 off, 402 no proof, 403 bad proof, 429, 503). */
async function subscriptionResponse(request: Request, source: SubscriptionSource | undefined): Promise<Response> {
  if (request.method === "HEAD") return statusOnly(source === undefined ? HTTP_NOT_FOUND : HTTP_OK); // review finding 8: a HEAD never asks a store or spends a rate-limit slot
  let answer: SubscriptionAnswer = { kind: SubscriptionAnswerKind.Off };
  try {
    answer = source === undefined ? answer : await source(request.headers.get(PROOF_HEADER), request.headers.get(CLIENT_IP_HEADER) ?? UNKNOWN_CLIENT);
  } catch (error) {
    // no-fallback: a store check broke unexpectedly (a bad proof, a signing failure); the app keeps what it holds. The error's name is logged (never the proof) so it is not mistaken for a store outage.
    console.warn(`subscription check threw ${error instanceof Error ? error.name : typeof error}`);
    return statusOnly(HTTP_UNAVAILABLE);
  }
  if (answer.kind === SubscriptionAnswerKind.Status && answer.status !== undefined) return jsonResponse(subscriptionBody(answer.status), 200, NO_CACHE);
  const codes: Record<string, number> = { [SubscriptionAnswerKind.NoProof]: HTTP_PAYMENT_REQUIRED, [SubscriptionAnswerKind.BadProof]: HTTP_FORBIDDEN, [SubscriptionAnswerKind.CannotVerify]: HTTP_UNAVAILABLE, [SubscriptionAnswerKind.RateLimited]: HTTP_TOO_MANY_REQUESTS };
  return statusOnly(codes[answer.kind] ?? 404);
}

export const PURCHASE_TEST_PATH = "/api/stories/purchase-test";

/** Slice 502 (review finding 8): a HEAD is 404 when the paid-books switch is off, as GET. It asks the source with no proof, which answers off or "no proof" before any store call or rate-limit slot. */
async function purchaseTestHead(source: TestSource | undefined): Promise<Response> {
  if (source === undefined) return statusOnly(HTTP_NOT_FOUND);
  try {
    return statusOnly((await source(null, UNKNOWN_CLIENT)).kind === TestAnswerKind.Off ? HTTP_NOT_FOUND : HTTP_OK);
  } catch {
    return statusOnly(HTTP_UNAVAILABLE); // no-fallback: a probe only; the switch could not be read
  }
}

/** Slice 502: `{ test }`, whether Play says the purchase behind the proof was a test one; never cached, error codes as the subscription route's (404 off, 402 no proof, 403 bad proof, 429, 503). */
async function purchaseTestResponse(request: Request, source: TestSource | undefined): Promise<Response> {
  if (request.method === "HEAD") return purchaseTestHead(source);
  let answer: TestAnswer = { kind: TestAnswerKind.Off };
  try {
    answer = source === undefined ? answer : await source(request.headers.get(PROOF_HEADER), request.headers.get(CLIENT_IP_HEADER) ?? UNKNOWN_CLIENT);
  } catch (error) {
    // no-fallback: the store check broke unexpectedly; the app counts the buy as unverified. The error's name is logged (never the proof).
    console.warn(`purchase test check threw ${error instanceof Error ? error.name : typeof error}`);
    return statusOnly(HTTP_UNAVAILABLE);
  }
  if (answer.kind === TestAnswerKind.Answer && answer.test !== undefined) return jsonResponse({ test: answer.test }, 200, NO_CACHE);
  const codes: Record<string, number> = { [TestAnswerKind.NoProof]: HTTP_PAYMENT_REQUIRED, [TestAnswerKind.BadProof]: HTTP_FORBIDDEN, [TestAnswerKind.CannotVerify]: HTTP_UNAVAILABLE, [TestAnswerKind.RateLimited]: HTTP_TOO_MANY_REQUESTS };
  return statusOnly(codes[answer.kind] ?? 404);
}

async function route(request: Request, bucket: R2Bucket, pathPrefix: string, serve: ObjectServer, paid?: PaidGate, ticket?: WindowsTicketSource, subscription?: SubscriptionSource, catalogue?: CatalogueRuntime, purchaseTest?: TestSource, freeFiles?: FreeFilesFetch, db?: D1Database): Promise<Response> {
  const { pathname } = new URL(request.url);
  if (pathname === SUBSCRIPTION_PATH) return subscriptionResponse(request, subscription);
  if (pathname === PURCHASE_TEST_PATH) return purchaseTestResponse(request, purchaseTest);
  if (pathname === STORIES_API_PATH) {
    const asked = schemaRequestOf(new URL(request.url));
    if (asked.kind === "invalid") return badRequest("Unknown schema. Use a whole number from 1 to 99, or latest.");
    const entries = await currentEntries(bucket, catalogue, db);
    if (entries === null) return statusOnly(503);
    const shown = await listForReader(entries, asked, request.headers.get(CLIENT_HEADER), bucket);
    return listResponse(shown, pathPrefix, request.method === "HEAD", asked.kind === "none" && entries.some((entry) => choosable(entry) !== undefined));
  }
  if (pathname === WINDOWS_TICKET_PATH) return ticketResponse(request, ticket);
  const [id = "", segment = "", ...extra] = pathname.slice(STORY_PATH_PREFIX.length).split("/");
  const withLanguage = (segment === AUDIO_SEGMENT || segment === LISTEN_SEGMENT || segment === PREVIEW_AUDIO_SEGMENT) && extra.length === 1;
  const audioLanguage = withLanguage ? (extra[0] ?? "") : null; // audio/<lang>, listen/<lang> and preview-audio/<lang> are the routes with a third part
  if (!STORY_ID_PATTERN.test(id) || (extra.length > 0 && audioLanguage === null)) return statusOnly(404);
  let entry: StoryEntry | null;
  try {
    entry = await freshEntry(bucket, id);
  } catch {
    return statusOnly(503);
  }
  if (entry === null) return statusOnly(404);
  if (segment === AUDIO_SEGMENT && audioLanguage !== null && entry.editionFiles !== undefined && !answeredByListing(entry, audioLanguage, new URL(request.url))) {
    entry = await withEditionsRead(bucket, id, entry); // Slice 806 A3: only a request the listing does not answer reads the editions
  }
  const gate = await paidDenial(request, entry, segment, paid);
  if (gate instanceof Response) return gate;
  if (segment === PRINT_ACCESS_SEGMENT) return statusOnly(HTTP_OK); // Slice 408: the print app's check; Open (free book or switch off) and Passed both mean "may print"
  const copy = copyOf(entry, segment, audioLanguage, new URL(request.url));
  if (gate === Gate.Passed) return withCopy(await serveFile(request, bucket, { entry, segment, audioLanguage }, privateServer(serve)), copy);
  const viaCdn = isCdnFile(entry, segment) ? cdnServer(serve, freeFiles ?? defaultFreeFiles) : serve;
  return withCopy(await serveFile(request, bucket, { entry, segment, audioLanguage }, viaCdn), copy);
}

/** Slice 806 A: `newest` when the file asked for is the listed version, `older` when another version is asked for; null for a file with no version (cover, pictures) or a request with none. */
function copyOf(entry: StoryEntry, segment: string, language: string | null, url: URL): "newest" | "older" | null {
  const asked = requestedVersion(url);
  if (typeof asked !== "number") return null;
  if (segment === DOWNLOAD_SEGMENT || segment === PREVIEW_SEGMENT) return asked === entry.version ? "newest" : "older";
  const listed = language === null ? undefined : entry.audio?.[language]?.version;
  return (segment === AUDIO_SEGMENT || segment === LISTEN_SEGMENT || segment === PREVIEW_AUDIO_SEGMENT) && listed !== undefined ? (asked === listed ? "newest" : "older") : null;
}

/** The answer with the copy note the timer reads (one header, for the server's own row; nothing else changes). */
function withCopy(response: Response, copy: "newest" | "older" | null): Response {
  if (copy === null) return response;
  const marked = new Response(response.body, response);
  marked.headers.set(COPY_HEADER, copy);
  return marked;
}

// ---- Slice 570: a free book's package and audio packs are read through the CDN (files.elinsoft.co.uk, the public bucket `dino-free-files`), never a paid book's ----

/** The public bucket's custom domain; every key is the same as in the private bucket. */
export const FREE_FILES_ORIGIN = "https://files.elinsoft.co.uk/";
/** 30 days: every file name carries its version and is never overwritten. */
export const FREE_FILES_TTL_SECONDS = 2_592_000;
/** Only a 200-299 answer is cached; every other status gets a negative TTL (do not cache at all), so a 404 for a file not copied yet or a 5xx never sticks for 30 days. */
export const FREE_FILES_TTL_BY_STATUS = { "200-299": FREE_FILES_TTL_SECONDS, "300-599": -1 } as const;
/** The CDN read gives up after this long and the private bucket answers instead. */
export const FREE_FILES_TIMEOUT_MS = 5000;
const CDN_STATUSES: readonly number[] = [200, 206, 304];
const CDN_FORWARDED_HEADERS = ["Range", "If-Range", "If-None-Match"] as const;

/** `fetch` with Cloudflare's `cf` options; injected so a test can see the exact URL and options. */
export type FreeFilesFetch = (url: string, init: RequestInit) => Promise<Response>;

const defaultFreeFiles: FreeFilesFetch = (url, init) => fetch(url, init);

/** Only a free book's download and audio routes use the CDN: paid is never, the cover is a key the owner may replace (so never cached for 30 days), a listening track is not copied. */
function isCdnFile(entry: StoryEntry, segment: string): boolean {
  return entry.meta.access !== "paid" && (segment === DOWNLOAD_SEGMENT || segment === AUDIO_SEGMENT);
}

/** The answer's headers are today's (file headers, the route's cache rule); the validators and length come from the CDN's own answer. */
function cdnHeaders(file: ServedFile, from: Response, cacheControl: string): Headers {
  const headers = new Headers({
    "Content-Type": file.contentType,
    "Content-Disposition": `${file.disposition}; filename="${file.fileName}"`,
    "Cache-Control": cacheControl,
    "Accept-Ranges": "bytes",
  });
  for (const name of ["ETag", "Content-Length", "Content-Range"]) {
    const value = from.headers.get(name);
    if (value !== null) headers.set(name, value);
  }
  return headers;
}

/** Slice 570: one line per fallback so the log shows which path served. The key is public; nothing else is logged. */
function reportCdnFallback(key: string, reason: string): void {
  // no-fallback: this IS the reported fallback of the CDN read (the private bucket answers instead)
  console.warn(`free_files fallback: ${reason} ${key}`);
}

/** The timeout covers only the wait for the response headers: the timer is cleared once the fetch resolves, so a large body streams with no deadline (a signal left armed would cut it). */
export async function fetchUntilHeaders(fetcher: FreeFilesFetch, url: string, init: RequestInit, timeoutMs: number): Promise<Response> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(new DOMException("timed out", "TimeoutError")), timeoutMs);
  try {
    return await fetcher(url, { ...init, signal: controller.signal });
  } finally {
    clearTimeout(timer);
  }
}

/** The CDN's answer for one file, or null (reported) when the file must come from the private bucket. HEAD, Range, If-Range and If-None-Match are forwarded as they came, so the CDN's own ETag is the one the client sees. */
async function readThroughCdn(request: Request, file: ServedFile, cacheControl: string, fetcher: FreeFilesFetch): Promise<Response | null> {
  const headers = new Headers({ "Accept-Encoding": "identity" });
  for (const name of CDN_FORWARDED_HEADERS) {
    const value = request.headers.get(name);
    if (value !== null) headers.set(name, value);
  }
  let answer: Response;
  try {
    answer = await fetchUntilHeaders(fetcher, `${FREE_FILES_ORIGIN}${file.key}`, { method: request.method, headers, cf: { cacheEverything: true, cacheTtlByStatus: FREE_FILES_TTL_BY_STATUS } }, FREE_FILES_TIMEOUT_MS);
  } catch (error) {
    reportCdnFallback(file.key, `threw ${error instanceof Error ? error.name : typeof error}`);
    return null;
  }
  if (!CDN_STATUSES.includes(answer.status)) {
    reportCdnFallback(file.key, `status ${answer.status}`);
    return null;
  }
  return new Response(request.method === "HEAD" || answer.status === 304 ? null : answer.body, { status: answer.status, headers: cdnHeaders(file, answer, cacheControl) });
}

function cdnServer(serve: ObjectServer, fetcher: FreeFilesFetch): ObjectServer {
  return async (request, bucket, file, cacheControl) => (await readThroughCdn(request, file, cacheControl, fetcher)) ?? serve(request, bucket, file, cacheControl);
}

// Slice 346: the same server with the file's cache rule replaced by PAID_CACHE.
function privateServer(serve: ObjectServer): ObjectServer {
  return (request, bucket, file, _cache) => serve(request, bucket, file, PAID_CACHE);
}

function serveFile(request: Request, bucket: R2Bucket, target: { readonly entry: StoryEntry; readonly segment: string; readonly audioLanguage: string | null }, serve: ObjectServer): Promise<Response> {
  const { entry, segment, audioLanguage } = target;
  if (audioLanguage === null) return serveStoryFile(request, bucket, entry, segment, serve);
  if (segment === PREVIEW_AUDIO_SEGMENT) return servePreviewAudio(request, bucket, entry, audioLanguage, serve);
  return segment === LISTEN_SEGMENT ? serveListen(request, bucket, entry, audioLanguage, serve) : serveAudio(request, bucket, entry, audioLanguage, serve);
}

/** True for every path this module answers (after the `/dino` prefix is stripped). */
export function isStoryPath(pathname: string): boolean {
  return pathname === STORIES_API_PATH || pathname.startsWith(STORY_PATH_PREFIX);
}

/**
 * Routes /api/stories, /api/stories/<id>/cover and /api/stories/<id>/download. `pathPrefix` is "" on the
 * Dino host and "/dino" under workers.dev, so the list's links work where they were fetched. A HEAD error
 * carries no body.
 */
export async function handleStories(
  request: Request,
  env: { DOWNLOADS?: R2Bucket; IMAGES?: ImagesBinding; STATS?: D1Database },
  pathPrefix: string,
  serve: ObjectServer,
  paid?: PaidGate,
  ticket?: WindowsTicketSource,
  subscription?: SubscriptionSource,
  catalogue?: CatalogueRuntime,
  purchaseTest?: TestSource,
  freeFiles?: FreeFilesFetch,
): Promise<Response> {
  if (request.method !== "GET" && request.method !== "HEAD") {
    return new Response(null, { status: 405, headers: { Allow: ALLOWED_METHODS } });
  }
  if (!env.DOWNLOADS) return statusOnly(503);
  const kept = await keptSquareCover(request, env); // Slice 437: a kept crop is answered before any R2 read
  if (kept !== undefined) return kept;
  const routed = await route(request, env.DOWNLOADS, pathPrefix, serve, paid, ticket, subscription, catalogue, purchaseTest, freeFiles, env.STATS);
  const response = await squareCoverResponse(request, env, routed); // Slice 437: ?sq=1 on a cover asks for the square crop Sonos shows
  if (request.method !== "HEAD" || response.status < 400) return response;
  return new Response(null, { status: response.status, headers: response.headers });
}
