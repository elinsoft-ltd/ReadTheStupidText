// Slice 786 part C: one Ninjalog row per answered request to the Dino site's API (index `api_requests`), and one per book update (`book_sync`).
// Closed lists and shapes only: no IP, user-agent text or session; a book file's row also holds the book's code and, for some, the language. Sent after the answer through `postDocumentToIndex` (3 s limit, never throws);
// a failure never changes an answer. Off unless `ninjalogToken` says so. `ms` runs from the request's start to the answer's headers, never the work after it.
import { ninjalogToken, postDocumentToIndex } from "./ninjalog.ts";
import type { NinjalogEnv, NinjalogFetch } from "./ninjalog.ts";
import { isDinoHost } from "./download-keys.mjs";
import type { FaultCodeName } from "./sonos-soap.ts";

export const API_REQUESTS_INDEX = "api_requests";
export const BOOK_SYNC_INDEX = "book_sync";
export const CLIENT_HEADER = "X-Dino-Client";
/** The status a row carries for a request whose phone hung up before the answer (nginx's convention; no answer was ever sent). */
export const CLIENT_GONE_STATUS = 499;
const SERVER_ERROR_STATUS = 500;
/** One good cover in this many is sent, with `sampleRate` on the row; every other request is sent whole. */
export const COVER_SAMPLE_EVERY = 10;
const NO_VALUE = "none";

export const ApiRoute = {
  Stories: "stories", Cover: "cover", Inside: "inside", Download: "download", Audio: "audio", Listen: "listen", Preview: "preview",
  PreviewAudio: "preview_audio", PrintAccess: "print_access", Subscription: "subscription", WindowsTicket: "windows_ticket",
  PurchaseTest: "purchase_test", Sync: "sync", AppConfig: "app_config", Sonos: "sonos", Alexa: "alexa", Other: "other",
  // Slice 789 B6: the books API (worker/books-api.ts), each address its own name.
  Books: "books", BooksCover: "books_cover", BooksFile: "books_file", BooksSound: "books_sound", BooksPreview: "books_preview", BooksPreviewSound: "books_preview_sound", BooksInside: "books_inside",
} as const;
export type ApiRouteName = (typeof ApiRoute)[keyof typeof ApiRoute];

export const ListSource = { Isolate: "isolate", Location: "location", Database: "database", File: "file", None: "none" } as const;
export type ListSourceName = (typeof ListSource)[keyof typeof ListSource];

export const ClientKind = { Ios: "ios", Android: "android", Windows: "windows", Speaker: "speaker", Other: "other" } as const;
export type ClientKindName = (typeof ClientKind)[keyof typeof ClientKind];

export const BuildKind = { Release: "release", Test: "test", Unknown: "unknown" } as const;
export type BuildKindName = (typeof BuildKind)[keyof typeof BuildKind];

export const Outcome = { Answered: "answered", ClientGone: "client_gone" } as const;
export type OutcomeName = (typeof Outcome)[keyof typeof Outcome];

export const SyncTrigger = { Hourly: "hourly", Publish: "publish" } as const;
export type SyncTriggerName = (typeof SyncTrigger)[keyof typeof SyncTrigger];

export const SyncResultName = { Ok: "ok", Unchanged: "unchanged", Refused: "refused", Failed: "failed" } as const;
export type SyncResultKind = (typeof SyncResultName)[keyof typeof SyncResultName];

/** What the serving code tells the timer about one request (made per request, never shared): where the list came from. */
export interface RequestTiming {
  source?: ListSourceName;
  /** A Sonos call that answered with a SOAP fault: its code from the closed list `FaultCode`, no text, no id. */
  fault?: FaultCodeName;
}

const SEGMENT_ROUTES: Readonly<Record<string, ApiRouteName>> = {
  cover: ApiRoute.Cover, download: ApiRoute.Download, audio: ApiRoute.Audio, listen: ApiRoute.Listen, preview: ApiRoute.Preview,
  "preview-audio": ApiRoute.PreviewAudio, "print-access": ApiRoute.PrintAccess,
};
const NAMED_ROUTES: Readonly<Record<string, ApiRouteName>> = {
  "/api/stories": ApiRoute.Stories, "/api/stories/sync": ApiRoute.Sync, "/api/stories/subscription": ApiRoute.Subscription,
  "/api/stories/windows-ticket": ApiRoute.WindowsTicket, "/api/stories/purchase-test": ApiRoute.PurchaseTest, "/api/app-config": ApiRoute.AppConfig,
};
const STORY_PREFIX = "/api/stories/";
const BOOKS_PATH = "/api/books";
const BOOKS_PREFIX = "/api/books/";
const BOOKS_SEGMENT_ROUTES: Readonly<Record<string, ApiRouteName>> = {
  cover: ApiRoute.BooksCover, file: ApiRoute.BooksFile, sound: ApiRoute.BooksSound, preview: ApiRoute.BooksPreview, "preview-sound": ApiRoute.BooksPreviewSound,
};
const INSIDE_SEGMENT = /^inside-[1-9]$/;

/** The route of a Dino-site path (after the `/dino` prefix is stripped), or null when the path is not an API call (a page, an asset, a link). */
export function routeOf(whole: string): ApiRouteName | null {
  const path = whole.split("?")[0] ?? "";
  const named = NAMED_ROUTES[path];
  if (named !== undefined) return named;
  if (path === "/sonos" || path.startsWith("/sonos/")) return ApiRoute.Sonos;
  if (path === "/alexa" || path.startsWith("/alexa/")) return ApiRoute.Alexa;
  if (path.startsWith(STORY_PREFIX)) return storyRouteOf(path.slice(STORY_PREFIX.length).split("/")[1] ?? "");
  if (path === BOOKS_PATH) return ApiRoute.Books;
  if (path.startsWith(BOOKS_PREFIX)) return booksRouteOf(path.slice(BOOKS_PREFIX.length).split("/")[1] ?? "");
  return path.startsWith("/api/") ? ApiRoute.Other : null;
}

function booksRouteOf(segment: string): ApiRouteName {
  if (INSIDE_SEGMENT.test(segment)) return ApiRoute.BooksInside;
  return Object.hasOwn(BOOKS_SEGMENT_ROUTES, segment) ? (BOOKS_SEGMENT_ROUTES[segment] as ApiRouteName) : ApiRoute.Other;
}

function storyRouteOf(segment: string): ApiRouteName {
  if (INSIDE_SEGMENT.test(segment)) return ApiRoute.Inside;
  return Object.hasOwn(SEGMENT_ROUTES, segment) ? (SEGMENT_ROUTES[segment] as ApiRouteName) : ApiRoute.Other;
}

interface ParsedLabel {
  readonly platform: ClientKindName | null;
  readonly build: BuildKindName;
}

/** The app's `platform/version/kind` label (ClientLabel.cs). Anything unreadable is `unknown`, never `release`. */
export function parseLabel(header: string | null): ParsedLabel {
  const parts = (header ?? "").split("/");
  if (parts.length !== 3) return { platform: null, build: BuildKind.Unknown };
  const platform = [ClientKind.Ios, ClientKind.Android, ClientKind.Windows].find((kind) => kind === parts[0]) ?? null;
  const real = parts[2] === BuildKind.Release && platform !== null; // a label with a platform we do not know is unreadable, so never `release`
  const build = real ? BuildKind.Release : parts[2] === BuildKind.Test ? BuildKind.Test : BuildKind.Unknown;
  return { platform, build };
}

const TOOL_AGENT = /^(curl|node|undici|wget|python|postman|go-http)/i;

/** `test` for a tool, the publish job or a host that is not production (also when a label says `release`); else the label's kind. */
export function buildOf(request: Request, hostname: string): BuildKindName {
  const label = parseLabel(request.headers.get(CLIENT_HEADER));
  if (!isDinoHost(hostname) || TOOL_AGENT.test(request.headers.get("user-agent") ?? "")) return BuildKind.Test;
  return label.build;
}

function clientOf(request: Request, route: ApiRouteName): ClientKindName {
  if (route === ApiRoute.Sonos || route === ApiRoute.Alexa) return ClientKind.Speaker;
  return parseLabel(request.headers.get(CLIENT_HEADER)).platform ?? ClientKind.Other;
}

function placeOf(request: Request): { readonly country: string; readonly colo: string } {
  const cf = (request as Request & { cf?: { country?: string; colo?: string } }).cf;
  return { country: cf?.country || NO_VALUE, colo: cf?.colo || NO_VALUE };
}

/** What a request is before it is answered, or null when it gets no row. */
export interface RowPlan {
  /** Slice 806 A: the reader schema of the request (`?schema=`, a whole number or `latest`; `none` when absent), and for a book file the book and the language of its address. Keys left out of a row when the request has none. */
  readonly schema?: string;
  readonly book?: string;
  readonly language?: string;
  readonly route: ApiRouteName;
  readonly client: ClientKindName;
  readonly build: BuildKindName;
  readonly country: string;
  readonly colo: string;
}

export function planRow(request: Request, path: string, hostname: string): RowPlan | null {
  const route = routeOf(path);
  if (route === null) return null;
  return { route, client: clientOf(request, route), build: buildOf(request, hostname), ...placeOf(request), ...bookFieldsOf(request, path, route) };
}

const FILE_ROUTES: readonly ApiRouteName[] = [ApiRoute.Download, ApiRoute.Audio, ApiRoute.Listen, ApiRoute.Preview, ApiRoute.PreviewAudio];
const BOOKS_FILE_ROUTES: readonly ApiRouteName[] = [ApiRoute.BooksCover, ApiRoute.BooksFile, ApiRoute.BooksSound, ApiRoute.BooksPreview, ApiRoute.BooksPreviewSound, ApiRoute.BooksInside];
const BOOK_ID = /^[0-9a-f]{32}$/;
const LANGUAGE = /^[a-z]{2,3}(-[a-z0-9]{2,8})?$/;
const SCHEMA_VALUE = /^([1-9]\d?|latest)$/;
/** The response header the story routes set on a book file: `newest` when the file is the listed version, `older` when an older edition's file is sent. The timer reads it into the row. */
export const COPY_HEADER = "X-Dino-Copy";

/** Slice 806 A: `schema` on the list and on book files, `book` and `language` on book files; closed shapes only (a value of another shape is `none` or left out). */
function bookFieldsOf(request: Request, path: string, route: ApiRouteName): Pick<RowPlan, "schema" | "book" | "language"> {
  if (route === ApiRoute.Books || BOOKS_FILE_ROUTES.includes(route)) return booksFieldsOf(request, path, route);
  const isFile = FILE_ROUTES.includes(route);
  if (route !== ApiRoute.Stories && !isFile) return {};
  const asked = new URL(request.url).searchParams.get("schema") ?? "";
  const schema = SCHEMA_VALUE.test(asked) ? asked : NO_VALUE;
  if (!isFile) return { schema };
  const [id = "", , language = ""] = (path.split("?")[0] ?? "").slice(STORY_PREFIX.length).split("/");
  return { schema, ...(BOOK_ID.test(id) ? { book: id } : {}), ...(LANGUAGE.test(language) ? { language } : {}) };
}

/** Slice 789 B6: the books API's rows carry `schema` too; a file address also its book (from the path) and, for a sound, its `language` (from the query). Same closed shapes. */
function booksFieldsOf(request: Request, path: string, route: ApiRouteName): Pick<RowPlan, "schema" | "book" | "language"> {
  const url = new URL(request.url);
  const asked = url.searchParams.get("schema") ?? "";
  const schema = SCHEMA_VALUE.test(asked) ? asked : NO_VALUE;
  if (route === ApiRoute.Books) return { schema };
  const [id = ""] = (path.split("?")[0] ?? "").slice(BOOKS_PREFIX.length).split("/");
  const language = url.searchParams.get("language") ?? "";
  return { schema, ...(BOOK_ID.test(id) ? { book: id } : {}), ...(LANGUAGE.test(language) ? { language } : {}) };
}

export interface Answer {
  readonly status: number;
  readonly ms: number;
  readonly outcome: OutcomeName;
  readonly source: ListSourceName | undefined;
  readonly fault?: FaultCodeName | undefined;
  /** Slice 806 A: `newest` or `older`, read from the response's `X-Dino-Copy`; undefined for anything else. */
  readonly copy?: string | undefined;
}

/** Only a route-`stories` row carries `source`; a cover is sampled (`sampleRate` 10) when it is good, every other row has no rate. */
export function rowFields(plan: RowPlan, answer: Answer): Record<string, unknown> {
  const fields: Record<string, unknown> = {
    route: plan.route, status: answer.status, ms: answer.ms, outcome: answer.outcome, country: plan.country, colo: plan.colo, client: plan.client, build: plan.build,
  };
  if (plan.route === ApiRoute.Stories) fields["source"] = answer.source ?? ListSource.None;
  if (answer.fault !== undefined) fields["fault"] = answer.fault; // Slice 816: the alarm leaves out the `Client.*` answers Sonos expects
  if (plan.schema !== undefined) fields["schema"] = plan.schema;
  if (plan.book !== undefined) fields["book"] = plan.book;
  if (plan.language !== undefined) fields["language"] = plan.language;
  if (answer.copy === "newest" || answer.copy === "older") fields["copy"] = answer.copy;
  if (isGoodCover(plan, answer)) fields["sampleRate"] = COVER_SAMPLE_EVERY;
  return fields;
}

function isGoodCover(plan: RowPlan, answer: Answer): boolean {
  return plan.route === ApiRoute.Cover && answer.outcome === Outcome.Answered && answer.status < 400;
}

/** A good cover is sent one time in `COVER_SAMPLE_EVERY`; everything else (also a failed or hung-up cover) is always sent. `draw` is a test seam. */
export function shouldSend(plan: RowPlan, answer: Answer, draw: () => number = Math.random): boolean {
  return !isGoodCover(plan, answer) || draw() * COVER_SAMPLE_EVERY < 1;
}

export interface TimerOptions {
  readonly token: string;
  readonly send?: NinjalogFetch;
  readonly draw?: () => number;
  readonly now?: () => number;
}

function post(options: TimerOptions, plan: RowPlan, answer: Answer): Promise<unknown> {
  if (!shouldSend(plan, answer, options.draw)) return Promise.resolve();
  return postDocumentToIndex(options.token, API_REQUESTS_INDEX, rowFields(plan, answer), options.send);
}

/**
 * Times one request. `defer` is the Worker's `ctx.waitUntil`: it gets one promise at the start of the request, settled by the answer, the throw or
 * the phone hanging up (`signal`'s abort), so the Worker is kept alive for the post whichever comes first. One request is at most one row: an abort after
 * the answer's headers adds none. A thrown error is a row with status 500 and is thrown on.
 */
export async function timeRequest(
  request: Request,
  plan: RowPlan,
  timing: RequestTiming,
  options: TimerOptions,
  defer: (work: Promise<unknown>) => void,
  serve: () => Promise<Response>,
): Promise<Response> {
  const now = options.now ?? Date.now;
  const started = now();
  let finish: (work: Promise<unknown>) => void = () => undefined;
  defer(new Promise<unknown>((resolve) => { finish = resolve; }));
  let settled = false;
  const settle = (status: number, outcome: OutcomeName, copy?: string | null): void => {
    if (settled) return;
    settled = true;
    finish(post(options, plan, { status, ms: now() - started, outcome, source: timing.source, fault: timing.fault, copy: copy ?? undefined }).catch(() => undefined));
  };
  request.signal?.addEventListener("abort", () => settle(CLIENT_GONE_STATUS, Outcome.ClientGone), { once: true });
  try {
    const response = await serve();
    settle(response.status, Outcome.Answered, response.headers.get(COPY_HEADER));
    return response;
  } catch (error) {
    settle(SERVER_ERROR_STATUS, Outcome.Answered);
    throw error;
  }
}

/** The timer's options when forwarding is on, else null (the request is then served with no timing at all). */
export function timerFor(env: NinjalogEnv, send?: NinjalogFetch): TimerOptions | null {
  const token = ninjalogToken(env);
  return token === null ? null : { token, ...(send === undefined ? {} : { send }) };
}

export interface SyncRow {
  readonly trigger: SyncTriggerName;
  readonly result: SyncResultKind;
  readonly changed: number;
  readonly listed: number | undefined;
  readonly ms: number;
}

export function syncFields(row: SyncRow): Record<string, unknown> {
  const fields: Record<string, unknown> = { trigger: row.trigger, result: row.result, changed: row.changed, ms: row.ms };
  if (row.listed !== undefined) fields["listed"] = row.listed;
  return fields;
}

/** One `book_sync` row; never throws, resolves whether Ninjalog took it (false with the switch off). */
export function postSyncRow(env: NinjalogEnv, row: SyncRow, send?: NinjalogFetch): Promise<boolean> {
  const token = ninjalogToken(env);
  if (token === null) return Promise.resolve(false);
  return postDocumentToIndex(token, BOOK_SYNC_INDEX, syncFields(row), send);
}
