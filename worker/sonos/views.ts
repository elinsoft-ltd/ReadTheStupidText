// Sonos folder and shelf views, the item XML and the search container (Slice 559: moved out of worker/sonos.ts, unchanged).
// Browse tree (Slice 437): root opens in the first Accept-Language language that has books (its shelves: Bedtime, New, ages, A-Z;
// the phone's second language; Other languages), else lists the languages; `lang:<code>` and `lang:<code>/<shelf>` carry the language.

import { FaultCode, FaultMessage, SoapFault, tag } from "../sonos-soap.ts";
import { folderArtUrl, languageTileUrl } from "../sonos-art.ts";
import { LABEL_LANGUAGES, Shelf, bookSubtitle, languageNameIn, languageSubtitle, shelfSubtitle, shelfTitle, storiesLabel } from "../sonos-labels.ts";
import type { ShelfName } from "../sonos-labels.ts";
import { languageFolderId, otherLanguages, parseShelfId, shelfId, shelfTracks, shelvesOf } from "../sonos-shelves.ts";
import type { ShelfTarget } from "../sonos-shelves.ts";
import { SEARCH_ID, searchCategories } from "../sonos-search.ts";
import type { CategoryRow, SearchHit } from "../sonos-search.ts";
import { currentWord, languageNameFor, storyLanguageTap, storyLanguageTitle } from "../sonos-link.ts";
import type { Home } from "../sonos-link.ts";
import { ID_SEPARATOR, TRACK_MIME, languageIds, languageName, playable, tracksOfLanguage, trackId } from "./catalogue.ts";
import type { Track } from "./catalogue.ts";

export const ROOT_ID = "root";
const ITEM_TRACK = "track";
const ITEM_CONTAINER = "container";
const ITEM_SEARCH = "search";
const ARTIST_FALLBACK = "Dino: Kids Books & Stories";
const ALBUM_NAME = "Dino: Kids Books & Stories";
const MAX_TITLE = 64;
const MEDIA_METADATA = "mediaMetadata";
const MEDIA_COLLECTION = "mediaCollection";
// Slice 438: a linked home's folder ids carry the story language and the phone's language (`lang:fa-en/bedtime`), because a speaker sends no Accept-Language;
// `pick:<label>` is the story-language picker and `setlang:<code>:<label>` saves the choice (a browse of it answers with the new root).
export const LABEL_JOIN = "-";
const PICK_PREFIX = "pick:";
export const SET_PREFIX = "setlang:";
const FALLBACK_LABEL = "en";
const PART_SEPARATOR = " · ";

export interface Page {
  readonly items: readonly string[];
  readonly total: number;
}

function clip(text: string, max: number): string {
  const chars = [...text];
  return chars.length <= max ? text : `${chars.slice(0, max - 1).join("")}…`;
}

/** One folder's row as the browse and the catalog token both see it: id, words, picture and the books under it, in order. */
interface FolderView {
  readonly id: string;
  readonly title: string;
  readonly subtitle: string;
  readonly art: string | null;
  readonly canPlay: boolean;
  readonly books: readonly Track[];
}

/** The language code a folder id carries: the story language alone, or `<story>-<label>` when the phone's language (the words) differs. */
function idLanguage(language: string, label: string): string {
  return label === language ? language : `${language}${LABEL_JOIN}${label}`;
}

/** Splits an id's language code into the story language and the label language (the label is the story language when the id has none). */
function splitLanguage(code: string): { readonly language: string; readonly label: string } {
  const [language = "", label] = code.split(LABEL_JOIN);
  return { language, label: label ?? language };
}

/** `label` is the language of the words (the phone's), `language` the books' language; the anonymous browse has them equal. */
function shelfView(origin: string, language: string, label: string, shelf: ShelfName, books: readonly Track[]): FolderView {
  const canPlay = shelf !== Shelf.Others && playable(books).length > 0;
  return { id: shelfId(idLanguage(language, label), shelf), title: shelfTitle(label, shelf), subtitle: shelfSubtitle(label, shelf, books.length), art: folderArtUrl(origin, shelf), canPlay, books };
}

/** The shelves of one language (empty ones left out), then its Other languages folder when the catalogue has another language. */
function languageViews(tracks: readonly Track[], origin: string, language: string, firstLanguages: readonly string[] = [], label: string = language, withOthers = true): FolderView[] {
  const shelves = shelvesOf(tracksOfLanguage(tracks, language), language).map((row) => shelfView(origin, language, label, row.shelf, row.tracks));
  const others = withOthers ? otherLanguages(languageIds(tracks), language, firstLanguages, (code) => languageNameIn(code, label)) : [];
  if (others.length === 0) return shelves;
  const folder = shelfView(origin, language, label, Shelf.Others, []);
  return [...shelves, { ...folder, id: shelfId(idLanguage(language, label), Shelf.Others, firstLanguages.filter((code) => others.includes(code))), subtitle: shelfSubtitle(label, Shelf.Others, others.length) }];
}

// A value that changes whenever anything Sonos shows changes: a book or its track added, replaced or removed, a title, author,
// cover, track URL, length, tag, age range, date or access edited (meta.json edits need no version bump), and every shelf's id,
// words, picture and book order. FNV-1a over those lines.
export function catalogToken(tracks: readonly Track[], origin = ""): string {
  const trackLines = tracks.map((track) =>
    JSON.stringify([track.language, track.storyId, track.version, track.seconds, track.title, track.author, track.coverUrl, track.squareCoverUrl, track.listenUrl, track.tags, track.ageMin, track.ageMax, track.added, track.paid, track.unlocked === true, track.subscribePrompt === true]),
  );
  const folderLines = languageIds(tracks).flatMap((language) =>
    languageViews(tracks, origin, language).map((view) => JSON.stringify([view.id, view.title, view.subtitle, view.art, view.canPlay, view.books.map(trackId), languageTileUrl(origin, language)])),
  );
  const lines = [...trackLines, ...folderLines].sort();
  let hash = 0x811c9dc5;
  for (const char of lines.join("\n")) {
    hash = Math.imul(hash ^ char.codePointAt(0)!, 0x01000193) >>> 0;
  }
  return `${tracks.length}-${hash.toString(16)}`;
}

/**
 * The line under a book. In the story language's own words it is "Ages 3–5 · 6 min" (the book's own range; the shelf title "Ages 1–5" is a wider band on purpose); with a phone language that differs and a title in it,
 * the title leads and the age part drops: "The Lion and the Mouse · 6 min" (Slice 438, SET-Saved).
 */
function bookLine(track: Track, label: string): string {
  const title = label === track.language ? undefined : track.altTitles?.[label];
  if (title === undefined || title === track.title) return bookSubtitle(track, label);
  return `${title}${PART_SEPARATOR}${bookSubtitle({ ...track, ageMin: null, ageMax: null }, label)}`;
}

export function trackFields(track: Track, label: string = track.language, subtitleOverride?: string): string {
  const subtitle = subtitleOverride ?? bookLine(track, label);
  const art = track.squareCoverUrl ?? track.coverUrl;
  const meta = [
    tag("artist", clip(track.author ?? ARTIST_FALLBACK, MAX_TITLE)),
    tag("album", clip(subtitle === "" ? ALBUM_NAME : subtitle, MAX_TITLE)),
    tag("duration", track.seconds),
    art === null ? "" : tag("albumArtURI", art),
    tag("canPlay", !track.paid || track.subscribePrompt === true),
    tag("canSkip", true),
  ].join("");
  return [tag("id", trackId(track)), tag("itemType", ITEM_TRACK), tag("title", clip(track.title, MAX_TITLE)), tag("mimeType", TRACK_MIME), `<trackMetadata>${meta}</trackMetadata>`].join("");
}

export function trackItem(track: Track, label: string = track.language, subtitleOverride?: string): string {
  return `<${MEDIA_METADATA}>${trackFields(track, label, subtitleOverride)}</${MEDIA_METADATA}>`;
}

/** A folder row: title, the line under it (as `artist`), its square picture, and whether Play queues all of it. */
function folderItem(view: Pick<FolderView, "id" | "title" | "subtitle" | "art" | "canPlay">): string {
  const fields = [
    tag("id", view.id),
    tag("itemType", ITEM_CONTAINER),
    tag("title", clip(view.title, MAX_TITLE)),
    view.subtitle === "" ? "" : tag("artist", clip(view.subtitle, MAX_TITLE)),
    view.art === null ? "" : tag("albumArtURI", view.art),
    tag("canPlay", view.canPlay),
    tag("canEnumerate", true),
  ].join("");
  return `<${MEDIA_COLLECTION}>${fields}</${MEDIA_COLLECTION}>`;
}

/** The plain row of the language list a request with no usable Accept-Language gets: the language's own name, nothing under it. */
function languageItem(code: string, origin: string): string {
  return folderItem({ id: languageFolderId(code), title: languageName(code), subtitle: "", art: languageTileUrl(origin, code), canPlay: false });
}

/** A language row among shelves: own name on top, "<name in the parent's language> · N stories" under it. */
function languageRow(code: string, parentLanguage: string, tracks: readonly Track[], origin: string): string {
  const count = tracksOfLanguage(tracks, code).length;
  return folderItem({ id: languageFolderId(code), title: languageName(code), subtitle: languageSubtitle(code, parentLanguage, count), art: languageTileUrl(origin, code), canPlay: false });
}

export interface Browse {
  readonly tracks: readonly Track[];
  readonly origin: string;
  /** The request's Accept-Language, best first: read by `root` only; every other id carries its own language. */
  readonly languages: readonly string[];
  /** Slice 438: the linked home (its saved story language), or null for a browse with no link checks (tests, older callers). */
  readonly home: Home | null;
  /** Slice 439: "" on the Dino host, "/dino" under workers.dev; the spoken message's address needs it. */
  readonly pathPrefix: string;
}

/** The language of the words for a browse: the request's first Accept-Language the labels cover, else English. */
export function labelOfRequest(browse: Browse): string {
  return browse.languages.find((code) => LABEL_LANGUAGES.includes(code)) ?? FALLBACK_LABEL;
}

/** A linked home's story language: the saved one while it has books, else the phone's first language with books, else the first language of the catalogue. */
function storyLanguageOf(browse: Browse, home: Home): string {
  const { tracks } = browse;
  const has = (code: string): boolean => tracksOfLanguage(tracks, code).length > 0;
  return [home.storyLanguage, ...browse.languages].find(has) ?? languageIds(tracks)[0] ?? home.storyLanguage;
}

/** The label language for a track asked for by id: the anonymous browse words it in the book's language, a linked one in the phone's. */
export function trackLabel(browse: Browse, track: Track): string {
  return browse.home === null ? track.language : labelOfRequest(browse);
}

export function pageOfItems(items: readonly string[]): Page {
  return { items, total: items.length };
}

export function noSuchItem(): SoapFault {
  return new SoapFault(FaultCode.ItemNotFound, FaultMessage.NoSuchItem);
}

/** Root for a parent whose phone language has books: its shelves, the phone's second language, then Other languages. */
function rootShelves(browse: Browse, language: string): Page {
  const { tracks, origin } = browse;
  const available = browse.languages.filter((code) => tracksOfLanguage(tracks, code).length > 0);
  const second = available.find((code) => code !== language);
  const views = languageViews(tracks, origin, language, available.filter((code) => code !== language));
  const others = views.filter((view) => view.id.startsWith(shelfId(language, Shelf.Others)));
  const shelves = views.filter((view) => !others.includes(view));
  return pageOfItems([...shelves.map(folderItem), ...(second === undefined ? [] : [languageRow(second, language, tracks, origin)]), ...others.map(folderItem)]);
}

/** A language's name in the phone's language as the story-language row and picker word it (the mock says "Farsi" and "Norwegian" in English). */
function nameIn(code: string, label: string): string {
  return languageNameFor(code, label, languageNameIn(code, label));
}

/** Slice 438 root for a linked home: the "Story language: <name>" row, then the shelves of the saved language in the phone's words. No Other languages row. */
function linkedRoot(browse: Browse, home: Home, recursive: boolean): Page {
  const { tracks, origin } = browse;
  const language = storyLanguageOf(browse, home);
  const label = labelOfRequest(browse);
  if (recursive) return pageOfItems(playable(tracksOfLanguage(tracks, language)).map((track) => trackItem(track, label)));
  const row = folderItem({ id: `${PICK_PREFIX}${label}`, title: storyLanguageTitle(label, nameIn(language, label)), subtitle: storyLanguageTap(label), art: languageTileUrl(origin, language), canPlay: false });
  return pageOfItems([row, ...languageViews(tracks, origin, language, [], label, false).map(folderItem)]);
}

/** The picker: the saved language first ("English · current"), then the phone's languages, then the rest by name in the phone's language ("Farsi · 8 stories"). */
function browsePick(browse: Browse, home: Home, label: string): Page {
  const current = storyLanguageOf(browse, home);
  const codes = [current, ...otherLanguages(languageIds(browse.tracks), current, browse.languages, (code) => nameIn(code, label))];
  const row = (code: string): string => {
    const detail = code === current ? currentWord(label) : storiesLabel(label, tracksOfLanguage(browse.tracks, code).length);
    return folderItem({ id: `${SET_PREFIX}${code}${ID_SEPARATOR}${label}`, title: languageName(code), subtitle: `${nameIn(code, label)}${PART_SEPARATOR}${detail}`, art: languageTileUrl(browse.origin, code), canPlay: false });
  };
  return pageOfItems(codes.map(row));
}

function browseRoot(browse: Browse, recursive: boolean): Page {
  const { tracks, origin } = browse;
  if (browse.home !== null) return linkedRoot(browse, browse.home, recursive);
  if (recursive) return pageOfItems(playable(tracks).map((track) => trackItem(track)));
  const language = browse.languages.find((code) => tracksOfLanguage(tracks, code).length > 0);
  if (language !== undefined) return rootShelves(browse, language);
  return pageOfItems(languageIds(tracks).map((code) => languageItem(code, origin)));
}

function browseOtherLanguages(browse: Browse, target: ShelfTarget, label: string): Page {
  const codes = otherLanguages(languageIds(browse.tracks), target.language, target.firstLanguages, (code) => languageNameIn(code, label));
  return pageOfItems(codes.map((code) => languageRow(code, label, browse.tracks, browse.origin)));
}

function browseTarget(browse: Browse, target: ShelfTarget, label: string, recursive: boolean): Page {
  const books = tracksOfLanguage(browse.tracks, target.language);
  if (books.length === 0) throw noSuchItem();
  if (target.shelf === Shelf.Others) {
    if (browse.home !== null) throw noSuchItem(); // a linked home has one story language and no Other languages row
    return recursive ? pageOfItems([]) : browseOtherLanguages(browse, target, label);
  }
  const wanted = target.shelf === null ? books : shelfTracks(books, target.shelf, target.language);
  if (recursive) return pageOfItems(playable(wanted).map((track) => trackItem(track, label)));
  if (target.shelf !== null) return pageOfItems(wanted.map((track) => trackItem(track, label)));
  return rootLikeShelves(browse, target.language, label);
}

/** `lang:<code>`: the language's shelves and its Other languages folder (no second-language row: that is the root's alone; a linked home has no Other languages folder). */
function rootLikeShelves(browse: Browse, language: string, label: string): Page {
  return pageOfItems(languageViews(browse.tracks, browse.origin, language, [], label, browse.home === null).map(folderItem));
}

/** What a `lang:` id names: the shelf target for the story language, and the language of the words the id carries. */
function labelledTarget(id: string | null): { readonly target: ShelfTarget; readonly label: string } | null {
  const raw = parseShelfId(id);
  if (raw === null) return null;
  const { language, label } = splitLanguage(raw.language);
  return { target: { ...raw, language }, label };
}

export function browseOf(browse: Browse, id: string, recursive: boolean): Page {
  if (id === ROOT_ID) return browseRoot(browse, recursive);
  if (id === SEARCH_ID) return searchContainer(browse);
  if (id.startsWith(PICK_PREFIX) && browse.home !== null) return browsePick(browse, browse.home, id.slice(PICK_PREFIX.length));
  const named = labelledTarget(id);
  if (named === null) throw noSuchItem();
  return browseTarget(browse, named.target, named.label, recursive);
}

/** Slice 440: the search container a desktop app browses: one `search` item per category (the same ids as the presentation map's). */
function searchContainer(browse: Browse): Page {
  const row = (category: CategoryRow): string => `<${MEDIA_COLLECTION}>${tag("id", category.id)}${tag("title", category.name)}${tag("itemType", ITEM_SEARCH)}</${MEDIA_COLLECTION}>`;
  return pageOfItems(searchCategories(labelOfRequest(browse)).map(row));
}

/** The story language a search's Stories category looks in: a linked home's saved one, else the phone's first language with books, else the catalogue's first. */
export function searchLanguageOf(browse: Browse): string {
  if (browse.home !== null) return storyLanguageOf(browse, browse.home);
  return browse.languages.find((code) => tracksOfLanguage(browse.tracks, code).length > 0) ?? languageIds(browse.tracks)[0] ?? FALLBACK_LABEL;
}

export function searchRow(hit: SearchHit, label: string): string {
  const subtitle = hit.withLanguage ? `${languageNameIn(hit.track.language, label)}${PART_SEPARATOR}${bookSubtitle(hit.track, label)}` : undefined;
  return trackItem(hit.track, label, subtitle);
}

/** A favourite saved on `lang:<code>` still plays: Play queues that language's free books (the recursive browse of the id). */
function savedLanguageItem(browse: Browse, language: string): string {
  const canPlay = playable(tracksOfLanguage(browse.tracks, language)).length > 0;
  return folderItem({ id: languageFolderId(language), title: languageName(language), subtitle: "", art: languageTileUrl(browse.origin, language), canPlay });
}

/** The folder a `lang:` id names, as the row the browse shows for it. */
export function folderOfId(browse: Browse, id: string | null): string {
  const named = labelledTarget(id);
  if (named === null || tracksOfLanguage(browse.tracks, named.target.language).length === 0) throw noSuchItem();
  const { target, label } = named;
  if (target.shelf === null) return savedLanguageItem(browse, target.language);
  const prefix = shelfId(idLanguage(target.language, label), target.shelf);
  if (target.shelf === Shelf.Free) return folderItem(shelfView(browse.origin, target.language, label, Shelf.Free, shelfTracks(tracksOfLanguage(browse.tracks, target.language), Shelf.Free, target.language))); // Slice 771 D1: an old Free favourite
  const view = languageViews(browse.tracks, browse.origin, target.language, target.firstLanguages, label, browse.home === null).find((candidate) => candidate.id.startsWith(prefix));
  if (view === undefined) throw noSuchItem();
  return folderItem(view);
}
