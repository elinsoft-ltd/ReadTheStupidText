// Slice 806 B1: the public bucket's custom domain (files.elinsoft.co.uk) answers only for a book that is listed and free.
// A Worker route on the whole host (wrangler.jsonc) runs before R2 and before the cache (read live, Slice 806 A1), so a withdrawn book, a book that turned paid and
// any name the bucket should never serve get a 404 at once, whatever the bucket or the cache still hold. Our own Worker's read of a free file does not pass through this route.
import { parseMeta, type StoryMeta } from "./stories.ts";
import { storyMetaKey } from "./download-keys.mjs";

export const FILES_HOST = "files.elinsoft.co.uk";
/** The custom domain's origin is the public bucket; every key is the same as in the private bucket. */
const KEY_PREFIX = "dinoreader/stories";
const CACHE_TTL_SECONDS = 2_592_000;
const CACHE_TTL_BY_STATUS = { "200-299": CACHE_TTL_SECONDS, "300-599": -1 } as const;
const STATUS_NOT_FOUND = 404;
const STATUS_METHOD = 405;
const STATUS_UNAVAILABLE = 503;
const STATUS_UNREACHABLE = 502;

/** The whole set of names the public bucket may serve: the package (plain, high-res, quick), an audio pack, the cover and the inside pictures. Nothing else is a file of a free book. */
const PUBLIC_FILE = /^(?:story-v\d+(?:\.hd|\.quick)?\.dino|audio-[a-z]{2,3}(?:-[a-z0-9]{2,8})?-v\d+\.zip|cover\.jpg|inside-[1-9]\.jpg)$/;
/** Tested on the raw (still percent-encoded) path: a `%` or a second `/` never matches, so an encoded dot, slash or other id cannot reach a key. */
const PUBLIC_PATH = new RegExp(`^/${KEY_PREFIX}/([0-9a-f]{32})/([^/%]+)$`);
/** The cover and the inside pictures are keys the owner may replace: they never get the 30-day rule (as in stories.ts). */
const MUTABLE_FILE = /^(?:cover\.jpg|inside-[1-9]\.jpg)$/;

export type GateFetch = (request: Request, init: RequestInit) => Promise<Response>;
export type GateLog = (line: string) => void;
export type GateEnv = { DOWNLOADS?: { get(key: string): Promise<{ json(): Promise<unknown> } | null> } };

const defaultFetch: GateFetch = (request, init) => fetch(request, init);
const defaultLog: GateLog = (line) => console.log(line);

export const Verdict = { Serve: "serve", NotFound: "not-found", Unavailable: "unavailable" } as const;
export type VerdictKind = (typeof Verdict)[keyof typeof Verdict];

/** The id and file name of a public path, or null for any other path. */
export function publicTarget(pathname: string): { id: string; file: string } | null {
  const match = PUBLIC_PATH.exec(pathname);
  const file = match?.[2];
  return match === null || file === undefined || !PUBLIC_FILE.test(file) ? null : { id: match[1] as string, file };
}

/** The meta.json as the Worker lists a book: a missing, unreadable or withdrawn one is `null` (parseMeta). Throws when the bucket read fails. */
async function readListedMeta(env: GateEnv, id: string): Promise<StoryMeta | null> {
  const object = await env.DOWNLOADS?.get(storyMetaKey(id));
  if (object === undefined) throw new Error("no DOWNLOADS binding");
  if (object === null) return null;
  try {
    return parseMeta(await object.json());
  } catch {
    return null; // no-fallback: a meta.json that is not JSON lists nothing, so the public host serves nothing of it
  }
}

/** `serve` only for a listed free book; a failed lookup is `unavailable` (fail closed: nothing is served when the listing cannot be read, paid or free). */
export async function verdictFor(env: GateEnv, id: string): Promise<VerdictKind> {
  try {
    const meta = await readListedMeta(env, id);
    return meta !== null && meta.access === "free" ? Verdict.Serve : Verdict.NotFound;
  } catch {
    return Verdict.Unavailable; // no-fallback: reported by the caller's log line; the answer is 503, never a file
  }
}

export function cacheOptionsFor(file: string): RequestInit {
  return MUTABLE_FILE.test(file) ? {} : ({ cf: { cacheEverything: true, cacheTtlByStatus: CACHE_TTL_BY_STATUS } } as RequestInit);
}

function refusal(status: number, allow?: string): Response {
  const headers: Record<string, string> = { "Cache-Control": "no-store" };
  if (allow !== undefined) headers["Allow"] = allow;
  return new Response(status === STATUS_METHOD ? "Method not allowed" : null, { status, headers });
}

/** The one request sent on: the validated key on the same host, no query, the client's own headers (Range, If-None-Match ...). */
function originRequest(request: Request, id: string, file: string): Request {
  return new Request(`https://${FILES_HOST}/${KEY_PREFIX}/${id}/${file}`, request);
}

async function answerFor(request: Request, env: GateEnv, fetcher: GateFetch): Promise<{ response: Response; verdict: string }> {
  if (request.method !== "GET" && request.method !== "HEAD") return { response: refusal(STATUS_METHOD, "GET, HEAD"), verdict: "method" };
  const target = publicTarget(new URL(request.url).pathname);
  if (target === null) return { response: refusal(STATUS_NOT_FOUND), verdict: "not-public" };
  const verdict = await verdictFor(env, target.id);
  if (verdict === Verdict.NotFound) return { response: refusal(STATUS_NOT_FOUND), verdict: "closed" };
  if (verdict === Verdict.Unavailable) return { response: refusal(STATUS_UNAVAILABLE), verdict: "lookup-failed" };
  try {
    return { response: await fetcher(originRequest(request, target.id, target.file), cacheOptionsFor(target.file)), verdict: "open" };
  } catch {
    return { response: refusal(STATUS_UNREACHABLE), verdict: "unreachable" }; // no-fallback: a failed read is an error answer, never another copy
  }
}

/** One line per request: no IP, no user agent; the id is a public book id. */
function logLine(request: Request, response: Response, verdict: string): string {
  return `files_gate method=${request.method} verdict=${verdict} status=${response.status} range=${request.headers.has("Range") ? "yes" : "no"}`;
}

export async function handleFilesGate(request: Request, env: GateEnv, fetcher: GateFetch = defaultFetch, log: GateLog = defaultLog): Promise<Response> {
  const { response, verdict } = await answerFor(request, env, fetcher);
  log(logLine(request, response, verdict));
  return response;
}
