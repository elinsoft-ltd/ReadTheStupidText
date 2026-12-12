// Slice 508: campaign short links on go.elinsoft.co.uk. `/<target>/<campaign>` is counted (one Ninjalog document, no IP, no cookie, no user-agent
// string) and answered with a 302 to the target's store or page, carrying the campaign. The Worker has a fixed list of targets and accepts any
// campaign that matches the slug pattern, so a new ad needs no deploy. Robots (link previews) and HEAD requests are redirected but never counted.
import { ninjalogToken, postDocumentToIndex } from "./ninjalog.ts";
import type { NinjalogEnv, NinjalogFetch } from "./ninjalog.ts";

export const CAMPAIGN_HOST = "go.elinsoft.co.uk";
export const CAMPAIGN_REDIRECT_STATUS = 302;
export const CAMPAIGN_INDEX = "campaigns";
/** A campaign starting `test-` is a test link: redirected, written to this index, never to `campaigns`. */
export const CAMPAIGN_TEST_INDEX = "campaigns_test";
export const TEST_CAMPAIGN_PREFIX = "test-";
export const OTHER_CAMPAIGN = "other";
/** QR codes add this to the short link; it is removed (never forwarded) and sets the medium to `qr`. */
export const QR_PARAM = "q";

export type Purpose = "product" | "career";
export type Medium = "qr" | "link";
export type Device = "mobile" | "desktop" | "other";
type Style = "utm" | "play" | "apple" | "bare";

interface CampaignTarget {
  readonly url: string;
  readonly purpose: Purpose;
  readonly style: Style;
  /** Appended after the query (the books section of the Dino page). */
  readonly fragment?: string;
}

/** The one table of targets (Decision 3). `ios` gets `ct=` always and `pt=` only when APPLE_PROVIDER_TOKEN is set (see its note). */
export const TARGETS: Readonly<Record<string, CampaignTarget>> = {
  dino: { url: "https://elinsoft.co.uk/dino", purpose: "product", style: "utm" },
  play: { url: "https://play.google.com/store/apps/details?id=uk.sirous.dinoreader", purpose: "product", style: "play" },
  ios: { url: "https://apps.apple.com/app/apple-store/id6825053435", purpose: "product", style: "apple" },
  windows: { url: "https://apps.microsoft.com/detail/9N9VHRLCZXN5", purpose: "product", style: "bare" },
  // The paperbacks section of the Dino page: its heading id in elinsoft-site src/pages/dino.astro.
  books: { url: "https://elinsoft.co.uk/dino", purpose: "product", style: "utm", fragment: "paper-h" },
  cv: { url: "https://ashkan.sirous.uk/", purpose: "career", style: "utm" },
};

/**
 * Apple's campaign-link provider token (`pt=`), read from App Store Connect's campaign link generator (Analytics > Acquisition)
 * on 2026-12-06 (Slice 508). Empty would mean `ct=` only.
 */
export const APPLE_PROVIDER_TOKEN: string = "129596048";
const APPLE_MEDIA_TYPE = "8";

const SLUG = /^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})(?:-(\d+))?$/;
const MAX_SLUG_LENGTH = 64;

export interface ParsedCampaign {
  /** The full slug, or `other` when it does not match the pattern. */
  readonly campaign: string;
  readonly channel: string;
  readonly audience: string;
  readonly lang: string;
  readonly month: string;
  readonly n: string;
}

const OTHER: ParsedCampaign = { campaign: OTHER_CAMPAIGN, channel: OTHER_CAMPAIGN, audience: OTHER_CAMPAIGN, lang: OTHER_CAMPAIGN, month: OTHER_CAMPAIGN, n: "" };

/** Splits `<channel>-<audience>-<lang>-<yymm>[-<n>]`; anything else is `other`. */
export function parseCampaign(slug: string): ParsedCampaign {
  const match = slug.length <= MAX_SLUG_LENGTH ? SLUG.exec(slug) : null;
  if (match === null) return OTHER;
  const [, channel = "", audience = "", lang = "", month = "", n = ""] = match;
  return { campaign: slug, channel, audience, lang, month, n };
}

/** A `test-<slug>` campaign: the fields come from the slug after the prefix, the campaign value stays the full slug; an odd rest is `other`. */
export function parseTestCampaign(slug: string): ParsedCampaign {
  const rest = parseCampaign(slug.slice(TEST_CAMPAIGN_PREFIX.length));
  return rest === OTHER ? parseCampaign(slug) : { ...rest, campaign: slug };
}

export interface CampaignRequest {
  readonly target: string;
  /** The raw slug ("" when the path had none). */
  readonly slug: string;
}

/** Percent-decoded and lower-cased (QR generators often upper-case a link); a bad escape is kept as written, lower-cased. */
function normalSlug(raw: string): string {
  try {
    return decodeURIComponent(raw).toLowerCase();
  } catch {
    // no-fallback: a malformed escape is not a slug; it stays as written and counts as `other`
    return raw.toLowerCase();
  }
}

/** `/<target>/<slug>[/]` (or just `/<target>`) for a known target, else null. */
export function parseCampaignPath(pathname: string): CampaignRequest | null {
  const parts = pathname.split("/").slice(1);
  if (parts.length > 1 && parts[parts.length - 1] === "") parts.pop();
  const [rawTarget = "", rawSlug = ""] = parts;
  const target = rawTarget.toLowerCase();
  if (parts.length > 2 || !Object.hasOwn(TARGETS, target)) return null;
  return { target, slug: normalSlug(rawSlug) };
}

// `bot` matches anywhere (Applebot, GPTBot, AhrefsBot) except right after "cu", so a phone such as the Cubot is not dropped.
const ROBOT_AGENT = new RegExp(
  [
    "facebookexternalhit", "facebot", "meta-external", "linkedinbot", "twitterbot", "slackbot", "whatsapp", "telegrambot", "discordbot", "googlebot", "bingbot", "bytespider",
    "tiktokspider", "(?<!cu)bot", "crawler", "spider", "preview",
    // Scripts, monitors and headless browsers are never a person scanning an ad.
    "curl", "wget", "python", "http-client", "httpclient", "axios", "node-fetch", "\\bnode\\b", "undici", "libwww", "java/", "okhttp", "postman", "headless", "playwright", "puppeteer", "lighthouse",
  ].join("|"),
  "i",
);

/** True for a link-preview robot, crawler or a request with no user agent (never a person's browser). */
export function isRobot(userAgent: string | null): boolean {
  return userAgent === null || userAgent.trim() === "" || ROBOT_AGENT.test(userAgent);
}

const MOBILE_AGENT = /mobi|android|iphone|ipad|ipod/i;
const DESKTOP_AGENT = /windows|macintosh|x11|linux|cros/i;

/** Nothing finer than mobile or desktop is kept. */
export function deviceOf(userAgent: string | null): Device {
  if (userAgent === null) return "other";
  if (MOBILE_AGENT.test(userAgent)) return "mobile";
  return DESKTOP_AGENT.test(userAgent) ? "desktop" : "other";
}

function utmParams(parsed: ParsedCampaign, medium: Medium): URLSearchParams {
  return new URLSearchParams({ utm_source: parsed.channel, utm_medium: medium, utm_campaign: parsed.campaign });
}

function applePath(target: CampaignTarget, parsed: ParsedCampaign): string {
  const params = new URLSearchParams();
  if (APPLE_PROVIDER_TOKEN !== "") params.set("pt", APPLE_PROVIDER_TOKEN);
  params.set("ct", parsed.campaign);
  params.set("mt", APPLE_MEDIA_TYPE);
  return `${target.url}?${params.toString()}`;
}

/** Where a campaign link goes: the target with the campaign in the form its store or page reads. */
export function redirectLocation(targetName: string, parsed: ParsedCampaign, medium: Medium): string {
  const target = TARGETS[targetName];
  if (target === undefined) throw new Error("unknown campaign target");
  if (target.style === "bare") return target.url;
  if (target.style === "apple") return applePath(target, parsed);
  const utm = utmParams(parsed, medium);
  if (target.style === "play") {
    return `${target.url}&${new URLSearchParams({ referrer: utm.toString() }).toString()}`;
  }
  return `${target.url}?${utm.toString()}${target.fragment === undefined ? "" : `#${target.fragment}`}`;
}

export interface CampaignHit {
  readonly target: string;
  readonly purpose: Purpose;
  readonly parsed: ParsedCampaign;
  readonly medium: Medium;
  readonly country: string;
  readonly device: Device;
  /** True for a `test-` campaign: written to the test index. */
  readonly test: boolean;
  /** The slug as requested, for the `slug` field of an `other` hit only (see `otherSlug`). */
  readonly rawSlug?: string;
}

const OTHER_SLUG_UNSAFE = /[^a-z0-9._-]/;

/** One character of an unplanned slug: safe ASCII stays, other ASCII becomes `_`, a non-ASCII character becomes `~<hex code point>~` so two different Chinese slugs stay different. */
function slugChar(ch: string): string {
  if (!OTHER_SLUG_UNSAFE.test(ch)) return ch;
  const code = ch.codePointAt(0) ?? 0;
  return code < 128 ? "_" : `~${code.toString(16)}~`;
}

/** Slice 627 item 16: the slug of an unplanned link, kept so its posts can be told apart. Only `a-z 0-9 . _ - ~` survive (other ASCII becomes `_`, a non-ASCII character `~hex~`), cut to MAX_SLUG_LENGTH; "" for no slug. */
export function otherSlug(raw: string): string {
  return Array.from(raw.slice(0, MAX_SLUG_LENGTH), slugChar).join("").slice(0, MAX_SLUG_LENGTH);
}

/** The Ninjalog document of a hit: closed-list fields only (no IP, no cookie, no user-agent string). */
export function campaignFields(hit: CampaignHit): Record<string, unknown> {
  const { parsed } = hit;
  return {
    campaign: parsed.campaign,
    channel: parsed.channel,
    audience: parsed.audience,
    lang: parsed.lang,
    month: parsed.month,
    n: parsed.n === "" ? undefined : parsed.n,
    slug: parsed.campaign === OTHER_CAMPAIGN && hit.rawSlug !== undefined && hit.rawSlug !== "" ? otherSlug(hit.rawSlug) : undefined,
    target: hit.target,
    purpose: hit.purpose,
    medium: hit.medium,
    country: hit.country,
    device: hit.device,
  };
}

export type CampaignEnv = NinjalogEnv;

interface CfRequest {
  readonly cf?: { readonly country?: string };
}

function countryOf(request: Request): string {
  const country = (request as Request & CfRequest).cf?.country;
  return typeof country === "string" && /^[A-Za-z]{2}$/.test(country) ? country.toUpperCase() : "none";
}

/** True when this request is a real person's visit that may be counted (production host, GET, not a robot, Ninjalog on). */
function countable(request: Request, url: URL): boolean {
  return url.hostname === CAMPAIGN_HOST && request.method === "GET" && !isRobot(request.headers.get("user-agent"));
}

/**
 * The answer for a request on the campaign host: a 302 for a known target (counted after the answer when it is a real visit), 404 for anything
 * else, 405 for a method other than GET/HEAD. `defer` is the Worker's `ctx.waitUntil`; `send` is a test seam for `fetch`.
 */
export function handleCampaignLink(request: Request, url: URL, env: CampaignEnv, defer: (work: Promise<unknown>) => void, send?: NinjalogFetch): Response {
  if (request.method !== "GET" && request.method !== "HEAD") return new Response("Method not allowed", { status: 405, headers: { Allow: "GET, HEAD" } });
  const parsedPath = parseCampaignPath(url.pathname);
  if (parsedPath === null) return new Response("Not found", { status: 404 });
  const medium: Medium = url.searchParams.has(QR_PARAM) ? "qr" : "link";
  const test = parsedPath.slug.startsWith(TEST_CAMPAIGN_PREFIX);
  const parsed = test ? parseTestCampaign(parsedPath.slug) : parseCampaign(parsedPath.slug);
  const target = TARGETS[parsedPath.target] as CampaignTarget;
  const location = redirectLocation(parsedPath.target, parsed, medium);
  const token = ninjalogToken(env);
  if (token !== null && countable(request, url)) {
    const hit: CampaignHit = { target: parsedPath.target, purpose: target.purpose, parsed, medium, country: countryOf(request), device: deviceOf(request.headers.get("user-agent")), test, rawSlug: parsedPath.slug };
    defer(postDocumentToIndex(token, test ? CAMPAIGN_TEST_INDEX : CAMPAIGN_INDEX, campaignFields(hit), send));
  }
  return new Response(null, { status: CAMPAIGN_REDIRECT_STATUS, headers: { Location: location, "Cache-Control": "no-store" } });
}
