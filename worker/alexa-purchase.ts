// Slice 415 item D: Alexa In-Skill Purchasing for the kid skill. Amazon sells and holds the subscription (product reference name
// `dino_subscription_monthly` 1.99 USD and `dino_subscription_yearly` 9.99 USD in the product files, US only (Amazon allows kid-skill purchases only there, at most 9.99), no trial: Decision 7); this Worker only asks Amazon whether the
// customer is entitled, and nothing new is stored. Kept free of enums and parameter properties so node's type stripping can run it in tests.
//
// Entitlement: GET <context.System.apiEndpoint>/v1/users/~current/skills/~current/inSkillProducts with `Authorization: bearer <apiAccessToken>`
// and `Accept-Language: <locale>`; each product has `referenceName`, `entitled` (ENTITLED | NOT_ENTITLED) and `purchasable` (PURCHASABLE | NOT_PURCHASABLE)
// (https://developer.amazon.com/en-US/docs/alexa/in-skill-purchase/add-isps-to-a-skill.html).
// Offer: a `Connections.SendRequest` directive named `Upsell` with `payload.InSkillProduct.productId` and `payload.upsellMessage`; the answer comes
// back as a `Connections.Response` request with `payload.purchaseResult` (https://developer.amazon.com/en-US/docs/alexa/in-skill-purchase/add-isps-to-a-skill.html).
// Paid audio: AudioPlayer streams carry no headers, so an entitled customer's Play url is a short-lived HMAC-signed url of this skill's own endpoint
// (`GET /alexa?m=<language>/<book>&v=<version>&exp=<ms>&sig=<hmac>`), signed with the Worker secret ALEXA_MEDIA_KEY; without the secret paid books stay locked.

import { objectAt } from "./object-path.ts";
import { handleStories } from "./stories.ts";
import type { ObjectServer } from "./stories.ts";
import type { AlexaEnvelope } from "./alexa-verify.ts";

/** The two Amazon products (monthly first: it is the one Alexa offers); reference names in alexa/skill-package/isps/. */
export const SUBSCRIPTION_REFERENCE_NAMES: readonly string[] = ["dino_subscription_monthly", "dino_subscription_yearly"];
export const MEDIA_KEY_SECRET_NAME = "ALEXA_MEDIA_KEY";
export const MEDIA_TTL_MS = 6 * 60 * 60 * 1000;
export const MEDIA_QUERY = { Media: "m", Version: "v", Expires: "exp", Signature: "sig" } as const;
export const PurchaseResult = { Accepted: "ACCEPTED", AlreadyPurchased: "ALREADY_PURCHASED", Pending: "PENDING_PURCHASE", Declined: "DECLINED", Error: "ERROR" } as const;

const PRODUCTS_PATH = "/v1/users/~current/skills/~current/inSkillProducts";
const ENTITLED = "ENTITLED";
const PURCHASABLE = "PURCHASABLE";
const AMAZON_API_HOST = /(^|\.)amazonalexa\.com$/;
const MEDIA_PART = /^[A-Za-z0-9_-]{1,64}$/;
const FETCH_TIMEOUT_MS = 3000;
const RANGE_HEADERS = ["Range", "If-Range", "If-None-Match", "If-Modified-Since"];

export interface Entitlement {
  /** The customer holds the subscription. */
  readonly entitled: boolean;
  /** The product to offer (set only when not entitled and Amazon says it is purchasable here); null otherwise. */
  readonly offerProductId: string | null;
}

export const NOT_ENTITLED: Entitlement = { entitled: false, offerProductId: null };

export type EntitlementFetcher = (url: string, init: { headers: Record<string, string>; signal: AbortSignal }) => Promise<{ ok: boolean; json(): Promise<unknown> }>;

function apiEndpointOf(envelope: AlexaEnvelope): URL | null {
  const raw = objectAt(envelope, "context", "System", "apiEndpoint");
  if (typeof raw !== "string") return null;
  try {
    const url = new URL(raw);
    return url.protocol === "https:" && AMAZON_API_HOST.test(url.hostname) ? url : null;
  } catch {
    return null;
  }
}

/** The subscription product in Amazon's answer, as an Entitlement. */
export function entitlementOf(body: unknown): Entitlement {
  const products = objectAt(body, "inSkillProducts");
  if (!Array.isArray(products)) return NOT_ENTITLED;
  const ours = products.filter((candidate) => SUBSCRIPTION_REFERENCE_NAMES.includes(String(objectAt(candidate, "referenceName"))));
  if (ours.some((product) => objectAt(product, "entitled") === ENTITLED)) return { entitled: true, offerProductId: null }; // either the monthly or the yearly plan opens the books
  const offered = SUBSCRIPTION_REFERENCE_NAMES.map((name) => ours.find((product) => objectAt(product, "referenceName") === name)).find((product) => product !== undefined && offerableId(product) !== null);
  return offered === undefined ? NOT_ENTITLED : { entitled: false, offerProductId: offerableId(offered) };
}

function offerableId(product: unknown): string | null {
  const id = objectAt(product, "productId");
  return objectAt(product, "purchasable") === PURCHASABLE && typeof id === "string" && id !== "" ? id : null;
}

/**
 * Asks Amazon whether this customer holds the subscription. Any problem (no token, a host that is not Amazon's, a timeout, a bad answer) is "not entitled
 * and nothing to offer": paid books stay locked, which is the safe side. The customer is never identified in a log.
 */
export async function fetchEntitlement(envelope: AlexaEnvelope, fetcher: EntitlementFetcher = fetch as unknown as EntitlementFetcher): Promise<Entitlement> {
  const endpoint = apiEndpointOf(envelope);
  const token = objectAt(envelope, "context", "System", "apiAccessToken");
  const locale = objectAt(envelope, "request", "locale");
  if (endpoint === null || typeof token !== "string" || token === "" || typeof locale !== "string") return NOT_ENTITLED;
  const timer = new AbortController();
  const timeout = setTimeout(() => timer.abort(), FETCH_TIMEOUT_MS);
  try {
    const response = await fetcher(`${endpoint.origin}${PRODUCTS_PATH}`, { headers: { Authorization: `bearer ${token}`, "Accept-Language": locale, "Content-Type": "application/json" }, signal: timer.signal });
    return response.ok ? entitlementOf(await response.json()) : NOT_ENTITLED;
  } catch {
    // no-fallback: Amazon could not be asked, so paid books stay locked and no purchase is offered (the safe side)
    return NOT_ENTITLED;
  } finally {
    clearTimeout(timeout);
  }
}

/** The directive that makes Alexa offer the subscription (parent approval is Amazon's own kid-skill rule). */
export function upsellDirective(productId: string, message: string, token: string): { readonly type: string; readonly [key: string]: unknown } {
  return { type: "Connections.SendRequest", name: "Upsell", payload: { InSkillProduct: { productId }, upsellMessage: message }, token };
}

// ---- signed media url ----

const encoder = new TextEncoder();

const toBase64Url = (bytes: Uint8Array): string => btoa(String.fromCharCode(...bytes)).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");

function fromBase64Url(text: string): Uint8Array | null {
  if (!/^[A-Za-z0-9_-]+$/.test(text)) return null;
  const standard = text.replace(/-/g, "+").replace(/_/g, "/");
  try {
    return Uint8Array.from(atob(standard + "=".repeat((4 - (standard.length % 4)) % 4)), (character) => character.charCodeAt(0));
  } catch {
    // no-fallback: a signature that is not base64 is simply not valid (a 403 for the caller), never a 500
    return null;
  }
}

/** How long a positive answer from Amazon is kept in the isolate's memory (never stored, never logged). */
export const ENTITLED_CACHE_MS = 5 * 60 * 1000;
export type EntitledCache = Map<string, number>;

/** Remembers, in memory only, until when a customer was last seen entitled; only a positive answer is kept. */
export function rememberEntitled(cache: EntitledCache, userId: string | null, nowMs: number): void {
  if (userId === null) return;
  for (const [key, until] of cache) if (until <= nowMs) cache.delete(key);
  cache.set(userId, nowMs + ENTITLED_CACHE_MS);
}

export const recentlyEntitled = (cache: EntitledCache, userId: string | null, nowMs: number): boolean => userId !== null && (cache.get(userId) ?? 0) > nowMs;

const signedText = (media: string, version: string, expires: string): string => `${media}|${version}|${expires}`;

function keyOf(secret: string, usage: "sign" | "verify"): Promise<CryptoKey> {
  return crypto.subtle.importKey("raw", encoder.encode(secret), { name: "HMAC", hash: "SHA-256" }, false, [usage]);
}

/** The url Alexa fetches for an entitled customer's paid book. */
export async function signedMediaUrl(origin: string, pathPrefix: string, secret: string, book: { readonly language: string; readonly storyId: string; readonly version: number }, nowMs: number): Promise<string> {
  const media = `${book.language}/${book.storyId}`;
  const expires = String(nowMs + MEDIA_TTL_MS);
  const signature = new Uint8Array(await crypto.subtle.sign("HMAC", await keyOf(secret, "sign"), encoder.encode(signedText(media, String(book.version), expires))));
  const query = new URLSearchParams({ [MEDIA_QUERY.Media]: media, [MEDIA_QUERY.Version]: String(book.version), [MEDIA_QUERY.Expires]: expires, [MEDIA_QUERY.Signature]: toBase64Url(signature) });
  return `${origin}${pathPrefix}/alexa?${query.toString()}`;
}

/** True for a GET to the endpoint that carries a media query. */
export const isMediaRequest = (url: URL): boolean => url.searchParams.has(MEDIA_QUERY.Media);

const statusOnly = (status: number): Response => new Response(null, { status, headers: { "Cache-Control": "private, no-store" } });

async function validMedia(url: URL, secret: string, nowMs: number): Promise<{ language: string; storyId: string; version: string } | null> {
  const media = url.searchParams.get(MEDIA_QUERY.Media) ?? "";
  const version = url.searchParams.get(MEDIA_QUERY.Version) ?? "";
  const expires = url.searchParams.get(MEDIA_QUERY.Expires) ?? "";
  const signature = fromBase64Url(url.searchParams.get(MEDIA_QUERY.Signature) ?? "");
  const [language, storyId, extra] = media.split("/");
  if (extra !== undefined || language === undefined || storyId === undefined || !MEDIA_PART.test(language) || !MEDIA_PART.test(storyId)) return null;
  if (!/^\d{1,9}$/.test(version) || !/^\d{1,16}$/.test(expires) || signature === null || Number(expires) < nowMs) return null;
  const good = await crypto.subtle.verify("HMAC", await keyOf(secret, "verify"), signature, encoder.encode(signedText(media, version, expires)));
  return good ? { language, storyId, version } : null;
}

/** Serves a paid book's listening track to a valid signed url (the paid gate was answered when the url was made); anything else is 403, never the file. */
export async function serveSignedMedia(request: Request, env: { DOWNLOADS?: R2Bucket; STATS?: D1Database },secret: string | undefined, pathPrefix: string, serve: ObjectServer, nowMs: number): Promise<Response> {
  if (secret === undefined || secret === "") return statusOnly(403);
  const url = new URL(request.url);
  const media = await validMedia(url, secret, nowMs);
  if (media === null) return statusOnly(403);
  const headers = new Headers();
  for (const name of RANGE_HEADERS) {
    const value = request.headers.get(name);
    if (value !== null) headers.set(name, value);
  }
  const listen = new Request(`${url.origin}${pathPrefix}/api/stories/${media.storyId}/listen/${media.language}?v=${media.version}`, { method: request.method, headers });
  const response = await handleStories(listen, env, pathPrefix, serve);
  const out = new Headers(response.headers);
  out.set("Cache-Control", "private, no-store");
  return new Response(response.body, { status: response.status, statusText: response.statusText, headers: out });
}
