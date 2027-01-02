// Slice 756 part B: did this iPhone install come from an Apple ad? The app sends the one-day AdServices token (plain text, POST); this asks Apple
// and answers only "apple-ads" or "organic". The token and Apple's reply are never stored, logged or forwarded: nothing here writes anywhere, and
// the route is not a counted event, so the Ninjalog tee never sees the body. Any failure is an error status, so the app asks again at a later launch:
// Apple still saying 404 ("no record yet") after the last attempt is answered 404, because that is Apple's answer and not a server fault (Slice 837); every other failure, a thrown fetch included, stays 502.
// The app reads any non-success status as "ask again later", so it treats the two alike.

export const APPLE_ADS_PATH = "/api/apple-ads-source";
export const APPLE_ADS_URL = "https://api-adservices.apple.com/api/v1/";
export const APPLE_ADS_ANSWERS = ["apple-ads", "organic"] as const;
/** A real token is a few hundred bytes of Base64; anything over this is refused before it is read whole. */
export const MAX_TOKEN_BYTES = 4096;
/** Apple: a 404 can mean "too early"; try again every 5 seconds, three attempts at most. */
export const MAX_ATTEMPTS = 3;
export const RETRY_MILLISECONDS = 5000;
/** One call to Apple never waits longer than this, so the whole answer stays inside the app's own time limit. */
export const APPLE_CALL_MILLISECONDS = 4000;

const TOKEN_SHAPE = /^[A-Za-z0-9+/=_-]+$/;
const NO_CACHE = "no-store";

export interface AppleAdsDeps {
  readonly fetcher?: (input: string, init: RequestInit) => Promise<Response>;
  readonly sleep?: (milliseconds: number) => Promise<void>;
  /** The `APPLE_ADS_LIMITER` binding (6 per connection and minute). Without it the route answers 429: it never relays to Apple unlimited. */
  readonly limiter?: RateLimit;
}

export interface AppleAdsEnv {
  readonly APPLE_ADS_LIMITER?: RateLimit;
}

const UNKNOWN_CLIENT = "unknown";

// The IP is only the limiter's key inside Cloudflare and is never written anywhere by this Worker.
async function withinRateLimit(request: Request, limiter: RateLimit | undefined): Promise<boolean> {
  if (limiter === undefined) return false;
  return (await limiter.limit({ key: request.headers.get("CF-Connecting-IP") ?? UNKNOWN_CLIENT })).success;
}

export function isAppleAdsPath(pathname: string): boolean {
  return pathname === APPLE_ADS_PATH;
}

function answer(status: number, body?: string): Response {
  const headers: Record<string, string> = { "Cache-Control": NO_CACHE };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  return new Response(body === undefined ? null : JSON.stringify({ source: body }), { status, headers });
}

async function readToken(request: Request): Promise<string | "too-large"> {
  if (request.body === null) return "";
  const reader = request.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    total += value.byteLength;
    if (total > MAX_TOKEN_BYTES) {
      await reader.cancel();
      return "too-large";
    }
    chunks.push(value);
  }
  return new TextDecoder().decode(await new Blob(chunks).arrayBuffer()).trim();
}

/** Apple's 200 body says `attribution` true or false; anything else is not an answer. */
function sourceOf(body: unknown): "apple-ads" | "organic" | null {
  if (typeof body !== "object" || body === null) return null;
  const attribution = (body as Record<string, unknown>).attribution;
  if (attribution === true) return "apple-ads";
  return attribution === false ? "organic" : null;
}

const NOT_YET = "not-yet";

async function askApple(token: string, deps: AppleAdsDeps): Promise<"apple-ads" | "organic" | typeof NOT_YET | null> {
  const fetcher = deps.fetcher ?? ((input, init) => fetch(input, init));
  const sleep = deps.sleep ?? ((milliseconds) => new Promise<void>((resolve) => setTimeout(resolve, milliseconds)));
  for (let attempt = 1; attempt <= MAX_ATTEMPTS; attempt++) {
    const response = await fetcher(APPLE_ADS_URL, { method: "POST", headers: { "Content-Type": "text/plain" }, body: token, signal: AbortSignal.timeout(APPLE_CALL_MILLISECONDS) });
    if (response.status === 200) return sourceOf(await response.json().catch(() => null));
    if (response.status !== 404) return null;
    if (attempt === MAX_ATTEMPTS) return NOT_YET;
    await sleep(RETRY_MILLISECONDS);
  }
  return null;
}

export async function handleAppleAdsSource(request: Request, deps: AppleAdsDeps = {}): Promise<Response> {
  if (request.method !== "POST") return answer(405);
  if (!(await withinRateLimit(request, deps.limiter))) return answer(429);
  const token = await readToken(request);
  if (token === "too-large") return answer(413);
  if (token === "" || !TOKEN_SHAPE.test(token)) return answer(400);
  try {
    const source = await askApple(token, deps);
    if (source === NOT_YET) return answer(404);
    return source === null ? answer(502) : answer(200, source);
  } catch {
    // no-fallback: a slow or refused Apple is an error status, so the app asks again at a later launch; nothing of the token or Apple's reply is kept
    return answer(502);
  }
}
