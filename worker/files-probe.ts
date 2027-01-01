// Slice 806a: a probe for part B. One free book's folder on files.elinsoft.co.uk (the public bucket's custom domain) gets a Worker route;
// the Worker answers the probe path itself (proves the route runs before R2 and the cache) and passes every other request through unchanged.
import { FREE_FILES_TTL_BY_STATUS } from "./stories.ts";

export const FILES_HOST = "files.elinsoft.co.uk";
/** The one path with no object behind it; the Worker answers it. */
export const PROBE_PATH_SUFFIX = "/probe-806";
export const PROBE_BODY = "slice 806a route probe\n";
export const PROBE_HEADER = "X-Dino-Probe";
export const PROBE_HEADER_VALUE = "route";
const PROBE_STATUS_UNREACHABLE = 502;
const PROBE_STATUS_METHOD = 405;

export type ProbeFetch = (request: Request, init: RequestInit) => Promise<Response>;
export type ProbeLog = (line: string) => void;

const defaultFetch: ProbeFetch = (request, init) => fetch(request, init);
const defaultLog: ProbeLog = (line) => console.log(line);

/** One line per probed request: no IP, no user agent. `cf-worker` on the request says our own Worker's read came back through the route. */
function logLine(request: Request, status: number, cacheStatus: string | null): string {
  const range = request.headers.has("Range") ? "yes" : "no";
  return `files_probe method=${request.method} range=${range} cf-worker=${request.headers.get("cf-worker") ?? "none"} status=${status} cf-cache-status=${cacheStatus ?? "none"}`;
}

function probeAnswer(request: Request): Response {
  return new Response(request.method === "HEAD" ? null : PROBE_BODY, {
    status: 200,
    headers: { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store", [PROBE_HEADER]: PROBE_HEADER_VALUE },
  });
}

/** The cover, the page pictures and meta.json are one key the owner may replace: they never get the 30-day rule (as in stories.ts). */
const MUTABLE_FILE = /\/(cover\.[a-z]+|meta\.json|inside-\d+\.[a-z]+)$/;

export function cacheOptionsFor(pathname: string): RequestInit {
  return MUTABLE_FILE.test(pathname) ? {} : ({ cf: { cacheEverything: true, cacheTtlByStatus: FREE_FILES_TTL_BY_STATUS } } as RequestInit);
}

async function passThrough(request: Request, fetcher: ProbeFetch): Promise<Response> {
  const answer = await fetcher(request, cacheOptionsFor(new URL(request.url).pathname));
  const marked = new Response(answer.body, answer);
  marked.headers.set(PROBE_HEADER, PROBE_HEADER_VALUE);
  return marked;
}

export async function handleFilesProbe(request: Request, fetcher: ProbeFetch = defaultFetch, log: ProbeLog = defaultLog): Promise<Response> {
  const url = new URL(request.url);
  let answer: Response;
  if (request.method !== "GET" && request.method !== "HEAD") {
    answer = new Response("Method not allowed", { status: PROBE_STATUS_METHOD, headers: { Allow: "GET, HEAD", [PROBE_HEADER]: PROBE_HEADER_VALUE } });
  } else if (url.pathname.endsWith(PROBE_PATH_SUFFIX)) {
    answer = probeAnswer(request);
  } else {
    try {
      answer = await passThrough(request, fetcher);
    } catch {
      // no-fallback: the probe must not hide a failed read; it answers 502 and logs it
      answer = new Response("Bad gateway", { status: PROBE_STATUS_UNREACHABLE, headers: { [PROBE_HEADER]: PROBE_HEADER_VALUE } });
    }
  }
  log(logLine(request, answer.status, answer.headers.get("cf-cache-status")));
  return answer;
}
