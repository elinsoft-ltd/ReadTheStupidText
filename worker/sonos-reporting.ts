// Slice 436 A2: Sonos playback reports. A player POSTs `/timePlayed` to the integration's Reporting Endpoint (Sonos Dev Portal) with the
// played time of a track; one `final` report of 30 s or more is one counted play of one book (the apps' own bar, "played for 30 s or more").
// getMediaURI is not a play count (sonos.ts). Nothing about the home is read or stored: no household id, IP or account, only book, language, seconds.
// Payload shape, read from https://docs.sonos.com/docs/add-reporting (final report examples: SMAPI items carry `objectId`) and
// https://docs.sonos.com/reference/timeplayed (OpenAPI: body `items[]` with `reportId`, `id`, `mediaUrl`, `type`, `positionMillis`,
// `durationPlayedMillis`, ...): an `items` array; each entry names its item (`objectId`, or `id` on a cloud queue), a `type` (`final` or
// `update`) and `durationPlayedMillis`, the only played time counted (`positionMillis` and any duration are the playhead or the track's
// length, never time listened). A final report without them is skipped, never counted. The endpoint is anonymous (Sonos sends an access
// token that a service with no accounts cannot check), so it only counts, and caps the rows one request can write.
// Read again 2026-12-30 (Slice 771 F3): a player sends one `final` report at the end of a track (finished, skipped, switched, or 30 minutes
// without playback) and `update` reports only when asked for them; the documented shape is the one read here. So what Sonos really sends is
// logged per request (names only), and each reason a report was skipped is one `sonos_fault` row `report_skipped:<reason>`, at most once per request.
// What a real player sent that day (Slice 771 G2): no `objectId`, `id` or `reportId`, only `mediaUrl`, `type`, `durationPlayedMillis` and the three
// playhead and clock fields. So with no id the book is read from `mediaUrl`, when it is an address of ours (never logged, never stored).
// Slice 771 G3: the real speaker's own queue shows the form for our sound files: `x-sonos-http:<our item id, percent-encoded>.mp4?sid=..&flags=..&sn=..`.
// So with no id, that exact form gives the item id (decoded, `.mp4` dropped); any other x-sonos form stays skipped. Never logged, never stored.

import { loadTracks, findTrack } from "./sonos.ts";
import type { Track } from "./sonos.ts";
import { TRACK_PREFIX } from "./sonos/catalogue.ts";
import { mediaOf } from "./sonos/media.ts";
import { DINO_PATH_PREFIX, isDinoHost } from "./download-keys.mjs";
import { readBoundedText } from "./sonos-soap.ts";
import type { CatalogueRuntime, ObjectServer } from "./stories.ts";
import { DETAIL_REPORTED, SPEAKER_PLATFORM_SONOS, recordSpeakerPlay } from "./speaker-usage.ts";
import type { SpeakerUsage } from "./speaker-usage.ts";
import { ReportSkip, recordReportSkip } from "./sonos-fault-usage.ts";
import type { ReportSkipName } from "./sonos-fault-usage.ts";

/** Sonos requires the version number in the Reporting Endpoint URL; the owner sets `<host>/sonos/v2.0` and players POST `/timePlayed` under it. */
export const SONOS_REPORTING_PATH = "/sonos/v2.0/timePlayed";
/** Slice 467: the owner's Reporting Endpoint is `<host>/sonos/v2` (no ".0"), so both bases serve `/timePlayed` and answer the portal's reachability GET. */
export const SONOS_REPORTING_BASES: readonly string[] = ["/sonos/v2", "/sonos/v2.0"];
const TIME_PLAYED_SUFFIX = "/timePlayed";
const BASE_METHODS = "GET, HEAD";
export const MIN_PLAY_SECONDS = 30;
/** The most rows one request can write: a player reports one track at a time, so more final reports in a request are left uncounted. */
export const MAX_COUNTED_PER_REQUEST = 5;
const MAX_ITEMS = 50;
const REPORT_FINAL = "final";
const REPORT_UPDATE = "update";
const REPORT_LOG = "sonos report:";
/** Slice 771 F3: a type value or field name is logged only when it is plain letters (every documented one is), so an id or token in its place never is; and at most this many of each. */
const LOGGED_NAME = /^[A-Za-z]{1,32}$/;
const UNNAMED = "other";
const MAX_LOGGED_NAMES = 30;
const ALLOWED_METHODS = "POST";
const STATUS_OK = 200;
const STATUS_BAD = 400;
const STATUS_NOT_ALLOWED = 405;
const STATUS_UNAVAILABLE = 503;
const MILLIS = 1000;
/** Slice 436 (review): a counted `reportId` is remembered this long, so a Sonos retry of the same final report counts once. */
export const REPORT_MEMORY_SECONDS = 2 * 24 * 60 * 60;
const REPORT_MEMORY_PATH = "/__sonos-report-id/";
const WEB_SCHEMES: readonly string[] = ["https:", "http:"];
/** Sonos's own addresses for a service's track. Only the plain sound file form below is read into a book; the HLS form (`x-sonosapi-hls-static:<item id>?sid=..`, never seen for our books) and any other is only named in the log. */
const SONOS_MEDIA_SCHEME = "x-sonos";
/** Slice 771 G3: what a real player holds for one of our books: the percent-encoded item id, `.mp4`, then a query (read from the speaker's queue). */
const SONOS_HTTP_TRACK = /^x-sonos-http:([^/?#]+)\.mp4\?/;
/** Slice 771 G2: what kind of address a `mediaUrl` is (logged; never the address, host or path). */
export const MediaKind = { Ours: "ours", OurHostOtherPath: "our_host_other_path", ForeignHttp: "foreign_http", SonosScheme: "sonos_scheme", Other: "other", None: "none" } as const;
export type MediaKindName = (typeof MediaKind)[keyof typeof MediaKind];
const PLAY_KEY_PREFIX = "play";
/** The numbers of a report that belong to the play itself, the same each time it is sent (`timeSincePlaybackMillis` runs on until the sending, so it is not one). */
const PLAY_MARK_FIELDS = ["durationPlayedMillis", "positionMillis", "positionMillisAtSegmentStart"];

/** One final report: the Sonos item id (or, with none, the path of our own address it played), the seconds played and, when Sonos sent one, its `reportId`; without one, the play's own numbers. */
export interface FinalReport {
  readonly id?: string;
  readonly mediaPath?: string;
  readonly seconds: number;
  readonly reportId?: string;
  readonly playMarks?: string;
}

/** The counted reports by key (a `reportId`, or the key of `repeatOf`): `has` before counting, `add` after. */
export interface ReportMemory {
  has(key: string): Promise<boolean>;
  add(key: string, seconds: number): Promise<void>;
}

function memoryKey(request: Request, key: string): Request {
  return new Request(new URL(`${REPORT_MEMORY_PATH}${encodeURIComponent(key)}`, request.url).toString());
}

/** The Cache API as the memory (no binding, no secret): per data centre, so a retry that lands elsewhere can count again; absent outside the Workers runtime. */
export function cacheReportMemory(request: Request): ReportMemory | null {
  const store = (globalThis as { caches?: { default?: Cache } }).caches?.default;
  if (store === undefined) return null;
  return {
    has: async (key) => (await store.match(memoryKey(request, key))) !== undefined,
    add: async (key, seconds) => store.put(memoryKey(request, key), new Response(null, { headers: { "Cache-Control": `max-age=${seconds}` } })),
  };
}

type Parsed = { readonly ok: true; readonly reports: readonly FinalReport[]; readonly skipped: readonly ReportSkipName[] } | { readonly ok: false };

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function reportItems(body: unknown): unknown[] | null {
  if (!isRecord(body)) return null;
  const list = body["items"];
  return Array.isArray(list) ? list : null;
}

function itemId(item: Record<string, unknown>): string | null {
  const id = item["objectId"] ?? item["id"];
  return typeof id === "string" && id !== "" ? id : null;
}

/** Slice 771 G3: our item id from a `mediaUrl` of the exact form `x-sonos-http:<encoded id>.mp4?<query>`; null for any other form, a broken escape, or an id that is not one of our `track:` ids (another service's). */
function sonosHttpItemId(item: Record<string, unknown>): string | null {
  const address = item["mediaUrl"];
  const encoded = typeof address === "string" ? SONOS_HTTP_TRACK.exec(address)?.[1] : undefined;
  if (encoded === undefined) return null;
  try {
    const id = decodeURIComponent(encoded);
    return id.startsWith(TRACK_PREFIX) ? id : null;
  } catch {
    // no-fallback: a broken escape is no id; the report is skipped as no_id
    return null;
  }
}

function playedSeconds(item: Record<string, unknown>): number | null {
  const millis = item["durationPlayedMillis"];
  return typeof millis === "number" && Number.isFinite(millis) && millis >= 0 ? millis / MILLIS : null;
}

function withoutDinoPrefix(pathname: string): string {
  return pathname.startsWith(`${DINO_PATH_PREFIX}/`) ? pathname.slice(DINO_PATH_PREFIX.length) : pathname;
}

function mediaAddress(item: Record<string, unknown>): URL | null {
  const address = item["mediaUrl"];
  return typeof address === "string" && URL.canParse(address) ? new URL(address) : null;
}

/** Slice 771 G2: the path (no `/dino` prefix, no query) of a web `mediaUrl` on a Dino host or on the host this report came to (workers.dev), else null. */
function ownMediaPath(item: Record<string, unknown>, ownHost: string): string | null {
  const address = mediaAddress(item);
  if (address === null || !WEB_SCHEMES.includes(address.protocol)) return null;
  return isDinoHost(address.hostname) || address.hostname === ownHost ? withoutDinoPrefix(address.pathname) : null;
}

/** The kind of a `mediaUrl`, from a closed list: the only thing about an address that is ever logged. */
function mediaKind(item: Record<string, unknown>, ownHost: string, tracks: readonly Track[]): MediaKindName {
  if (item["mediaUrl"] === undefined) return MediaKind.None;
  const path = ownMediaPath(item, ownHost);
  if (path !== null) return mediaOf(path) !== null || trackAtListenPath(path, tracks) !== null ? MediaKind.Ours : MediaKind.OurHostOtherPath;
  const scheme = mediaAddress(item)?.protocol ?? "";
  if (WEB_SCHEMES.includes(scheme)) return MediaKind.ForeignHttp;
  return scheme.startsWith(SONOS_MEDIA_SCHEME) ? MediaKind.SonosScheme : MediaKind.Other;
}

/** A free book plays from its listening address while "Sonos needs Plus" is off. The path alone is compared: an older `v` or `t` in the query is the same book. */
function trackAtListenPath(path: string, tracks: readonly Track[]): Track | null {
  return tracks.find((track) => withoutDinoPrefix(new URL(track.listenUrl).pathname) === path) ?? null;
}

function playMarks(item: Record<string, unknown>): string {
  return PLAY_MARK_FIELDS.map((name) => (typeof item[name] === "number" ? item[name] : "")).join("-");
}

/** The final report an item holds, or why it is skipped. */
function finalReport(item: unknown, ownHost: string): FinalReport | ReportSkipName {
  const type = isRecord(item) ? item["type"] : undefined;
  if (!isRecord(item) || type !== REPORT_FINAL) return type === REPORT_UPDATE ? ReportSkip.UpdateOnly : ReportSkip.OtherType;
  const id = itemId(item) ?? sonosHttpItemId(item);
  const mediaPath = id === null ? ownMediaPath(item, ownHost) : null;
  if (id === null && mediaPath === null) return ReportSkip.NoId;
  const seconds = playedSeconds(item);
  if (seconds === null) return ReportSkip.NoPlayedTime;
  const reportId = item["reportId"];
  const source = id !== null ? { id } : { mediaPath: mediaPath as string };
  return typeof reportId === "string" && reportId !== "" ? { ...source, seconds, reportId } : { ...source, seconds, playMarks: playMarks(item) };
}

/** The `final` reports of a payload, and the reasons (each once) the other items are skipped: an `update` report, or a final one with no `durationPlayedMillis` or with neither an item id nor a `mediaUrl` on a Dino host or `ownHost`. A payload that is not an `items` list (or has too many) is not ok. */
export function parseReports(body: unknown, ownHost = ""): Parsed {
  const items = reportItems(body);
  if (items === null || items.length > MAX_ITEMS) return { ok: false };
  const read = items.map((item) => finalReport(item, ownHost));
  const reports = read.filter((entry) => typeof entry !== "string");
  const skipped = read.filter((entry) => typeof entry === "string");
  return { ok: true, reports, skipped: [...new Set(skipped)] };
}

function loggedNames(names: readonly unknown[]): string {
  const safe = names.map((name) => (typeof name === "string" && LOGGED_NAME.test(name) ? name : UNNAMED));
  return [...new Set(safe)].slice(0, MAX_LOGGED_NAMES).join(",");
}

/** Slice 771 F3: the shape of a report for the log: the number of items, their type values, their field names and the kinds of their `mediaUrl` (`tracks` tells a book's listening address from another path of ours); never an id, a token or any other value. */
export function reportShape(body: unknown, ownHost = "", tracks: readonly Track[] = []): string {
  const items = reportItems(body) ?? [];
  const records = items.filter(isRecord);
  const kinds = new Set(records.map((item) => mediaKind(item, ownHost, tracks)));
  return `${REPORT_LOG} items=${items.length} types=${loggedNames(records.map((item) => item["type"]))} fields=${loggedNames(records.flatMap(Object.keys))} media=${[...kinds].join(",")}`;
}

/** True when the books are needed: to count a final report, or only to name an address of ours in the log. */
function needsBooks(reports: readonly FinalReport[], body: unknown, ownHost: string): boolean {
  return reports.length > 0 || (reportItems(body) ?? []).filter(isRecord).some((item) => ownMediaPath(item, ownHost) !== null);
}

/** The whole seconds a report counts: the played time capped at the book's length, or null under the 30 s bar. */
export function countedSeconds(report: FinalReport, track: Track): number | null {
  return report.seconds >= MIN_PLAY_SECONDS ? Math.round(Math.min(report.seconds, track.seconds)) : null;
}

/** True for `<base>/timePlayed` (the reports) on either base. */
export function isTimePlayedPath(pathname: string): boolean {
  return SONOS_REPORTING_BASES.some((base) => pathname === `${base}${TIME_PLAYED_SUFFIX}`);
}

/** True for a base itself, with or without a trailing slash (the portal's reachability check). */
export function isSonosReportingBase(pathname: string): boolean {
  return SONOS_REPORTING_BASES.some((base) => pathname === base || pathname === `${base}/`);
}

export function isSonosReportingPath(pathname: string): boolean {
  return isTimePlayedPath(pathname) || isSonosReportingBase(pathname);
}

/** `GET`/`HEAD` on a base: 200 with an empty body; any other method 405. */
function answerBase(request: Request): Response {
  if (request.method === "GET" || request.method === "HEAD") return new Response(null, { status: STATUS_OK });
  return new Response(null, { status: STATUS_NOT_ALLOWED, headers: { Allow: BASE_METHODS } });
}

async function readJson(request: Request): Promise<unknown> {
  const text = await readBoundedText(request);
  if (text === null) return null;
  try {
    return JSON.parse(text);
  } catch {
    // no-fallback: an unreadable body is the sender's 400, nothing to count
    return null;
  }
}

function bad(): Response {
  return new Response(null, { status: STATUS_BAD });
}

function defer(usage: SpeakerUsage | undefined, work: Promise<unknown>): Promise<unknown> {
  if (usage?.defer === undefined) return work;
  usage.defer(work);
  return Promise.resolve();
}

interface CountedReport {
  readonly track: Track;
  readonly seconds: number;
  readonly repeat: RepeatOf;
}

/** What makes a later report a repeat of this one: the key it would carry too, and for how long. */
interface RepeatOf {
  readonly key: string;
  readonly seconds: number;
}

/**
 * Slice 771 G2: tells a report sent twice from a second play. With a `reportId` that id does (it is new for every play). Without one, a report of the same book with the same played time, playhead and segment start, to the millisecond, is a
 * repeat for as long as that play lasted: a speaker cannot finish a second play of that length sooner. Sonos documents no resend of its own, so this only guards against one. Its limits: a repeat that comes later than that, or at another data
 * centre, counts again; and two homes that end the same book with the same three numbers within that time, at one data centre, count once (nothing that names a home is read, so they cannot be told apart).
 */
function repeatOf(report: FinalReport, track: Track): RepeatOf {
  if (report.reportId !== undefined) return { key: report.reportId, seconds: REPORT_MEMORY_SECONDS };
  return { key: [PLAY_KEY_PREFIX, track.language, track.storyId, report.playMarks].join(":"), seconds: Math.floor(Math.min(report.seconds, track.seconds)) };
}

/** The book a report names by id or by its own media address; `UnknownBook` for a book not listed, `NoId` for an address of ours that is no book's sound. */
function trackOfReport(report: FinalReport, tracks: readonly Track[]): Track | ReportSkipName {
  if (report.mediaPath === undefined) return findTrack(tracks, report.id ?? null) ?? ReportSkip.UnknownBook;
  const media = mediaOf(report.mediaPath);
  if (media !== null) return tracks.find((track) => track.language === media.language && track.storyId === media.storyId) ?? ReportSkip.UnknownBook;
  return trackAtListenPath(report.mediaPath, tracks) ?? ReportSkip.NoId;
}

/** Writes each row; a report is remembered only after its row was written, so a failed write is counted when Sonos retries. */
async function countAll(counted: readonly CountedReport[], memory: ReportMemory | null, usage: SpeakerUsage | undefined, request: Request): Promise<void> {
  for (const { track, seconds, repeat } of counted) {
    const written = await recordSpeakerPlay(usage, { platform: SPEAKER_PLATFORM_SONOS, book: track.storyId, language: track.language, seconds, detail: DETAIL_REPORTED }, request).catch(() => false);
    if (written) await memory?.add(repeat.key, repeat.seconds).catch(() => undefined);
  }
}

/** One row per reason (Slice 771 F3): the endpoint is anonymous, so one request writes at most the closed list, however many items it holds. */
function countSkips(reasons: ReadonlySet<ReportSkipName>, usage: SpeakerUsage | undefined, request: Request): Promise<unknown> {
  return Promise.all([...reasons].map((reason) => recordReportSkip(usage, reason, request)));
}

/** The reports to count, at most `MAX_COUNTED_PER_REQUEST`; why one is skipped is added to `skipped` (a repeat of a counted report is no reason: its play has its row). */
async function reportsToCount(reports: readonly FinalReport[], tracks: readonly Track[], memory: ReportMemory | null, skipped: Set<ReportSkipName>): Promise<CountedReport[]> {
  const counted: CountedReport[] = [];
  const keys = new Set<string>();
  for (const report of reports) {
    if (counted.length >= MAX_COUNTED_PER_REQUEST) break;
    const track = trackOfReport(report, tracks);
    if (typeof track === "string") {
      skipped.add(track);
      continue;
    }
    const seconds = countedSeconds(report, track);
    const repeat = repeatOf(report, track);
    if (seconds === null) skipped.add(ReportSkip.TooShort);
    else if (!(await alreadyCounted(repeat.key, keys, memory))) counted.push({ track, seconds, repeat });
  }
  return counted;
}

/** `POST /sonos/v2.0/timePlayed` and `POST /sonos/v2/timePlayed`: 200 with an empty body once the reports are read (at most `MAX_COUNTED_PER_REQUEST` plays, and one row per reason a report was skipped), 400 for a body that is not an `items` list, 405 for any other method. `GET`/`HEAD` on the two bases (`/sonos/v2`, `/sonos/v2.0`) answer 200 with an empty body (the portal's reachability check; Slice 467), so the base check must stay. */
export async function handleSonosReporting(request: Request, env: { DOWNLOADS?: R2Bucket; STATS?: D1Database },pathPrefix: string, serve: ObjectServer, usage?: SpeakerUsage, catalogue?: CatalogueRuntime): Promise<Response> {
  if (isSonosReportingBase(new URL(request.url).pathname)) return answerBase(request);
  if (request.method !== "POST") return new Response(null, { status: STATUS_NOT_ALLOWED, headers: { Allow: ALLOWED_METHODS } });
  const body = await readJson(request);
  const ownHost = new URL(request.url).hostname;
  const parsed = parseReports(body, ownHost);
  if (!parsed.ok) return bad();
  // Nothing to look up: the catalogue is not read.
  const loaded = needsBooks(parsed.reports, body, ownHost) ? await loadTracks(request, env, pathPrefix, serve, catalogue).catch(() => null) : [];
  const tracks = loaded ?? [];
  console.log(reportShape(body, ownHost, tracks));
  if (loaded === null && parsed.reports.length > 0) return new Response(null, { status: STATUS_UNAVAILABLE });
  const memory = cacheReportMemory(request);
  const skipped = new Set(parsed.skipped);
  const counted = await reportsToCount(parsed.reports, tracks, memory, skipped);
  await defer(usage, Promise.all([countAll(counted, memory, usage, request), countSkips(skipped, usage, request)]));
  return new Response(null, { status: STATUS_OK });
}

/** True for a report already counted in this request or remembered from an earlier one. */
async function alreadyCounted(key: string, inRequest: Set<string>, memory: ReportMemory | null): Promise<boolean> {
  if (inRequest.has(key)) return true;
  inRequest.add(key);
  return memory !== null && (await memory.has(key).catch(() => false));
}

