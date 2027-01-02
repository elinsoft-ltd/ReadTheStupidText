// Serves the landing sites in ./site: Read The Stupid Text at the root of
// `site/`, Dino Reader (Slice 74) in `site/dino/`. The Host header picks the
// site (resolveSite, in downloads.ts so node can test it); an unknown host gets
// the Read The Stupid Text site. On *.workers.dev (the pre-cut-over check) the
// Dino site is reached under a `/dino/` prefix. The free story store API
// (/api/stories, worker/stories.ts, Slice 92) and its remote config (/api/app-config,
// worker/appconfig.ts, Slice 132) and its anonymous usage counts (/api/events, worker/events.ts, Slice 133) are Dino Reader's;
// Read The Stupid Text answers those two as well since Slice 137 (its own config object and dataset).
// Static files are answered by the assets layer without invoking this Worker;
// only the paths listed in wrangler.jsonc's `assets.run_worker_first` come
// here, to be mapped onto a file and to get the security headers below. `Env`
// is generated into worker-configuration.d.ts by `npm run types`; rerun it
// after editing wrangler.jsonc.

import { DINO_PATH_PREFIX, Product, assetPageFor, canonicalRedirect, handleDownload, isDownloadPath, isHiddenDinoPath, resolveSite, serveObject } from "./downloads";
import type { ResolvedSite } from "./downloads";
import { APP_CONFIG_KEY, RTST_APP_CONFIG_KEY, handleAppConfig, isAppConfigPath, parseAppConfig } from "./appconfig";
import { handleCrash, isCrashPath } from "./crashes";
import { handleAppleAdsSource, isAppleAdsPath } from "./apple-ads-source";
import type { AppleAdsEnv } from "./apple-ads-source";
import type { CrashesEnv } from "./crashes";
import { handleEvents, handleRtstEvents, isEventsPath } from "./events";
import type { EventsEnv, RtstEventsEnv } from "./events";
import { ninjalogTee } from "./ninjalog";
import { SyncTrigger, planRow, timeRequest, timerFor } from "./api-timing.ts";
import type { RequestTiming, RowPlan } from "./api-timing.ts";
import type { NinjalogEnv } from "./ninjalog";
import { BOOK_SYNC_PATH, handleBookSync, timedBookSync } from "./book-sync";
import { APPLE_PRICES_PATH, handleApplePrices } from "./apple-prices";
import { BOOK_PRICES_PATH, handleBookPrices } from "./book-prices";
import { handleBooks, isBooksPath } from "./books-api";
import type { BookSyncEnv } from "./book-sync";
import { handleStories, isStoryPath, refreshStoreTags } from "./stories";
import type { CatalogueRuntime, WindowsTicketSource } from "./stories";
import { serviceTicket } from "./entitlements/microsoft";
import { createPaidGate } from "./entitlements/gate";
import type { PaidGate, StoreCallLimit } from "./entitlements/gate";
import { createSubscriptionSource } from "./entitlements/subscription";
import type { SubscriptionSource } from "./entitlements/subscription";
import { createTestSource } from "./entitlements/purchase-test";
import type { TestSource } from "./entitlements/purchase-test";
import type { EntitlementEnv } from "./entitlements/types";
import { handleBookLink, isBookLinkPath } from "./book-links";
import { CAMPAIGN_HOST, handleCampaignLink } from "./campaign-links";
import { FILES_HOST, handleFilesGate } from "./files-gate";
import { LEGACY_REDIRECT_STATUS, legacyHostRedirect } from "./legacy-host-redirect.mjs";
import { handleSonos, isSonosPath } from "./sonos";
import { handleSonosReporting, isSonosReportingPath } from "./sonos-reporting";
import { handleAlexa, isAlexaPath } from "./alexa";
import type { AlexaEnv } from "./alexa";
import { handleStoreNotification, isStorePath } from "./store-notifications/handler";
import type { StoreNotificationsEnv } from "./store-notifications/handler";
import { handleStats, isStatsApiPath, isStatsPath } from "./stats";
import { runRollup } from "./stats-rollup";
import { WINDOWS_CRON, runWindowsPoll } from "./store-notifications/windows";
import type { WindowsEnv } from "./store-notifications/windows";
import type { StatsEnv } from "./stats-rollup";
import type { ProofSealEnv } from "./proof-seal.ts";
import { sonosRuleOf } from "./sonos-link.ts";
import type { SonosRuleEnv } from "./sonos-link.ts";

/** Slice 346: the rate limit in front of `windows-ticket` (wrangler `ratelimits`, both configs). */
interface TicketLimiterEnv {
  readonly TICKET_LIMITER?: RateLimit;
  /** Slice 346: the per-client limit on paid-book proof checks that reach a store (wrangler `ratelimits`, both configs). */
  readonly PAID_LIMITER?: RateLimit;
  /** Slice 546 item 3: the Worker-wide limit on Sonos link renews per claim (wrangler `ratelimits`, both configs). */
  readonly RENEW_LIMITER?: RateLimit;
}

// Slice 546 item 3: renews for one claim (keyed on its hash, so every isolate and IP shares the count) get RENEW_LIMITER's rate (no limiter bound = no renew, fail closed: 429, like PAID_LIMITER).
function renewLimitFor(env: Env): (claimHash: string) => Promise<boolean> {
  return async (claimHash) => {
    const limiter = (env as Env & TicketLimiterEnv).RENEW_LIMITER;
    return limiter !== undefined && (await limiter.limit({ key: claimHash })).success;
  };
}

const SECURITY_HEADERS: Readonly<Record<string, string>> = {
  "X-Content-Type-Options": "nosniff",
  "Referrer-Policy": "strict-origin-when-cross-origin",
  "X-Frame-Options": "DENY",
};

function withSecurityHeaders(response: Response): Response {
  const secured = new Response(response.body, response);
  for (const [name, value] of Object.entries(SECURITY_HEADERS)) {
    secured.headers.set(name, value);
  }
  return secured;
}

function withPath(request: Request, url: URL, pathname: string): Request {
  if (url.pathname === pathname) return request;
  const target = new URL(url);
  target.pathname = pathname;
  return new Request(target, request);
}

// The Windows app's ticket for a Store ID key (Slice 346): 404 while books are not sold (nothing is asked, no limit used), then at most
// TICKET_LIMITER's rate per connection (no limiter bound = no ticket, fail closed); only then is the Entra token (Store collections audience) requested.
// The connection's IP is only the limiter's key; nothing is logged.
function windowsTicketFor(env: Env, enabled: () => Promise<boolean>, fetcher: (input: string, init?: RequestInit) => Promise<Response>): WindowsTicketSource {
  return async (clientKey, reference) => {
    const limiter = (env as Env & TicketLimiterEnv).TICKET_LIMITER;
    if (!(await enabled()) || limiter === undefined) return { none: true };
    if (!(await limiter.limit({ key: clientKey })).success) return { limited: true };
    const ticket = await serviceTicket(env as Env & EntitlementEnv, fetcher, reference); // Slice 408: the reference ("dino" or "print") picks the Entra app
    return ticket === null ? { none: true } : { ticket };
  };
}

// Slice 346: a proof the gate has not seen costs one call to a store, so each connection gets PAID_LIMITER's rate of them (no limiter bound = no call, fail closed: 429, never "owned").
function storeCallLimitFor(env: Env): StoreCallLimit {
  return async (clientKey) => {
    const limiter = (env as Env & TicketLimiterEnv).PAID_LIMITER;
    return limiter !== undefined && (await limiter.limit({ key: clientKey })).success;
  };
}

// Slice 346: paid books. `paidBooks.enabled` (default off) in the Dino config object, read through the same short cache as the other switches;
// the store keys are Worker secrets, and while one is missing that store answers "cannot verify" (403), never "owned".
function paidGateFor(env: Env): { readonly gate: PaidGate; readonly ticket: WindowsTicketSource; readonly subscription: SubscriptionSource; readonly purchaseTest: TestSource } {
  const enabled = configCheck(env, APP_CONFIG_KEY, "paidBooks", (config) => config.paidBooks.enabled);
  const fetcher = (input: string, init?: RequestInit) => fetch(input, init);
  const options = { enabled, env: env as Env & EntitlementEnv, fetcher, limit: storeCallLimitFor(env) };
  return { gate: createPaidGate(options), ticket: windowsTicketFor(env, enabled, fetcher), subscription: createSubscriptionSource(options), purchaseTest: createTestSource(options) }; // Slice 502: the purchase-test route too; Slice 384: the subscription route shares the gate's switch and store-call limit
}

// Slice 283 F1/F2, Slice 754 A3 (the apps' list too): the catalogue rebuild runs after the answer and its list is kept in the colo's Cache API.
function catalogueFor(ctx: ExecutionContext): CatalogueRuntime {
  return { defer: (work) => ctx.waitUntil(work), shared: caches.default };
}

// Slice 754 A4/A5: the apps get a list over 5 minutes old only when its rebuild failed; Sonos keeps its 3 s budget (stories.ts sharedEntries).
function appsCatalogueFor(ctx: ExecutionContext, timing: RequestTiming): CatalogueRuntime {
  return { ...catalogueFor(ctx), oldOnlyOnFailure: true, reportSource: (source) => { timing.source = source; } }; // Slice 786 C1: this request's own note of where the list came from
}

function serveStories(request: Request, url: URL, env: Env & StatsEnv & BookSyncEnv, site: ResolvedSite, ctx: ExecutionContext, timing: RequestTiming): Promise<Response> | Response {
  if (site.product !== Product.DinoReader) return new Response("Not found", { status: 404 });
  if (site.path === BOOK_SYNC_PATH) return handleBookSync(request, env, (work) => ctx.waitUntil(work)); // Slice 786 A4: the publish job's call, answered before the list's GET-only rule
  if (site.path === BOOK_PRICES_PATH) return handleBookPrices(request, env); // Slice 786 E2: the daily price job's call, same key
  if (site.path === APPLE_PRICES_PATH) return handleApplePrices(request, env); // Slice 775 B3: the iPhone's offers for its store country, public and read-only
  const pathPrefix = site.home === "/" ? "" : DINO_PATH_PREFIX;
  const paid = paidGateFor(env);
  return handleStories(withPath(request, url, site.path), env, pathPrefix, serveObject, paid.gate, paid.ticket, paid.subscription, appsCatalogueFor(ctx, timing), paid.purchaseTest);
}

// Slice 283: Dino Reader's anonymous Sonos music service (worker/sonos.ts).
// Slice 289: each play is counted in `dino_usage` under the apps' own telemetry switch (declared further down: function declarations are hoisted).
// Slice 438: every home links through the Dino app, so the SMAPI calls need a login token checked against the STATS D1 (worker/sonos-link.ts); without the binding every call faults (fail closed).
function serveSonos(request: Request, url: URL, env: Env & EventsEnv & NinjalogEnv & StatsEnv & ProofSealEnv & SonosRuleEnv, site: ResolvedSite, ctx: ExecutionContext, timing: RequestTiming): Promise<Response> | Response {
  if (site.product !== Product.DinoReader) return new Response("Not found", { status: 404 });
  const pathPrefix = site.home === "/" ? "" : DINO_PATH_PREFIX;
  // ctx.waitUntil is called as a method (destructuring it throws "Illegal invocation"); the play is counted after the answer is sent.
  const defer = (work: Promise<unknown>) => ctx.waitUntil(work);
  const usage = { dataset: env.DINO_USAGE, telemetryEnabled: telemetryCheck(env, APP_CONFIG_KEY), defer, tee: ninjalogTee(env, defer) };
  const catalogue = catalogueFor(ctx);
  const forwarded = withPath(request, url, site.path);
  if (isSonosReportingPath(site.path)) return handleSonosReporting(forwarded, env, pathPrefix, serveObject, usage, catalogue); // Slice 436: the players' play reports are the only place a Sonos play is counted
  // Slice 439: a linked home's subscription proof is checked with the paid gate's switch, store-call limit and cache (paidGateFor), never a second copy of them.
  return handleSonos(forwarded, env, pathPrefix, serveObject, usage, catalogue, { db: env.STATS, subscription: paidGateFor(env).subscription, proofEnv: env, renewLimit: renewLimitFor(env), rule: sonosRuleOf(env) }, (code) => { timing.fault = code; }); // Slice 771 B1: "Sonos needs Plus" and the reconnect months, two wrangler vars (off in the committed configs)
}

// Slice 282: Dino Reader's anonymous Alexa kid skill (worker/alexa.ts); each segment played is counted like a Sonos play.
function serveAlexa(request: Request, url: URL, env: Env & EventsEnv & AlexaEnv & NinjalogEnv, site: ResolvedSite, ctx: ExecutionContext): Promise<Response> | Response {
  if (site.product !== Product.DinoReader) return new Response("Not found", { status: 404 });
  const pathPrefix = site.home === "/" ? "" : DINO_PATH_PREFIX;
  const defer = (work: Promise<unknown>) => ctx.waitUntil(work);
  const usage = { dataset: env.DINO_USAGE, telemetryEnabled: telemetryCheck(env, APP_CONFIG_KEY), defer, tee: ninjalogTee(env, defer) };
  // Slice 457: paid books are locked on Alexa only while the Slice 346 paid-books switch is on.
  const paidBooksEnabled = configCheck(env, APP_CONFIG_KEY, "paidBooks", (config) => config.paidBooks.enabled);
  return handleAlexa(withPath(request, url, site.path), env, pathPrefix, serveObject, usage, {}, { paidBooksEnabled });
}

// Each product has its own config object in the downloads bucket (Slice 137 added Read The Stupid Text's).
function configKeyFor(site: ResolvedSite): string {
  return site.product === Product.DinoReader ? APP_CONFIG_KEY : RTST_APP_CONFIG_KEY;
}

function serveAppConfig(request: Request, env: Env, site: ResolvedSite): Promise<Response> | Response {
  return handleAppConfig(request, env, configKeyFor(site));
}

// Slice 133: a missing config means telemetry is off, so counts are dropped. An R2 read error is not "off": it throws, handleEvents
// answers 503 (the app retries later) and nothing is cached. The answer is kept briefly per isolate so a flood of requests does not
// turn into a flood of R2 reads.
const TELEMETRY_CACHE_MS = 60_000;
const telemetryCache = new Map<string, { readonly enabled: boolean; readonly at: number }>();

// A switch of the config object, read through the same short cache (Slice 227 adds the crash-report switch next to the telemetry one).
type ConfigSwitch = (config: ReturnType<typeof parseAppConfig>) => boolean;

async function readConfigFlag(env: Env, key: string, pick: ConfigSwitch): Promise<boolean> {
  const object = await env.DOWNLOADS.get(key);
  return object ? pick(parseAppConfig(await object.json())) : false;
}

function configCheck(env: Env, key: string, name: string, pick: ConfigSwitch): () => Promise<boolean> {
  const cacheKey = `${key}#${name}`;
  return async () => {
    const now = Date.now();
    const cached = telemetryCache.get(cacheKey);
    if (cached !== undefined && now - cached.at < TELEMETRY_CACHE_MS) return cached.enabled;
    const enabled = await readConfigFlag(env, key, pick);
    telemetryCache.set(cacheKey, { enabled, at: now });
    return enabled;
  };
}

function telemetryCheck(env: Env, key: string): () => Promise<boolean> {
  return configCheck(env, key, "telemetry", (config) => config.telemetry.enabled);
}

// Slice 227: crash and error reports from the phone apps, their own switch (`crashReports.enabled`, default off), bucket folder and dataset (APP_CRASHES, dataset
// app_crashes). The app is the product whose host the report arrived on.
function serveCrash(request: Request, env: Env & CrashesEnv, site: ResolvedSite, ctx: ExecutionContext): Promise<Response> {
  const check = configCheck(env, configKeyFor(site), "crashReports", (config) => config.crashReports.enabled);
  return handleCrash(request, env, check, site.product === Product.DinoReader ? "dino" : "rtst", { waitUntil: (work) => ctx.waitUntil(work) });
}

// Slice 137: Read The Stupid Text's phone counts take the same road with their own config object and dataset (RTST_USAGE, dataset
// rtst_usage).
// Slice 419: Dino's production counts are also forwarded to Ninjalog after the answer (off unless NINJALOG_ENABLED and NINJALOG_TOKEN are set).
function serveEvents(request: Request, env: Env & EventsEnv & RtstEventsEnv & NinjalogEnv, site: ResolvedSite, ctx: ExecutionContext): Promise<Response> | Response {
  const check = telemetryCheck(env, configKeyFor(site));
  if (site.product !== Product.DinoReader) return handleRtstEvents(request, env, check);
  return handleEvents(request, env, check, ninjalogTee(env, (work) => ctx.waitUntil(work)));
}

// Slice 287: the public Dino usage dashboard: the page (site/dino/stats.html, served by the page mapping) and its read-only data from D1 (worker/stats.ts).
// Returns null for the page path on the Dino site so the asset layer serves it.
function serveStats(request: Request, url: URL, env: StatsEnv, site: ResolvedSite): Promise<Response> | Response | null {
  if (site.product !== Product.DinoReader) return new Response("Not found", { status: 404 });
  return isStatsApiPath(site.path) ? handleStats(withPath(request, url, site.path), env) : null;
}

async function serveAsset(request: Request, env: Env & StatsEnv & NinjalogEnv & ProofSealEnv & BookSyncEnv, ctx: ExecutionContext, timing: RequestTiming): Promise<Response> {
  const url = new URL(request.url);
  // Slice 508: campaign short links (go.elinsoft.co.uk/<target>/<campaign>), before every Dino and RTST site rule.
  if (url.hostname === CAMPAIGN_HOST) return handleCampaignLink(request, url, env, (work) => ctx.waitUntil(work));
  if (isHiddenDinoPath(url.hostname, url.pathname)) return new Response("Not found", { status: 404 });
  // Slice 501: the old Dino host's home and download pages moved to elinsoft.co.uk/dino (permanent); everything else there keeps serving.
  const moved = legacyHostRedirect(url.hostname, url.pathname);
  if (moved !== null) return Response.redirect(moved, LEGACY_REDIRECT_STATUS);
  const redirect = canonicalRedirect(url.hostname, url.pathname, url.search);
  if (redirect !== null) return Response.redirect(new URL(redirect, url).toString(), 302);
  const site = resolveSite(url.hostname, url.pathname);
  // Slice 423: printed-book short links, Dino host only (the RTST host has no /book/ and falls through to the assets).
  if (site.product === Product.DinoReader && isBookLinkPath(site.path)) return handleBookLink(site.path, env.BOOK_LINK_TARGET, url.origin);
  if (isBooksPath(site.path)) return site.product === Product.DinoReader ? handleBooks(withPath(request, url, site.path), env, site.home === "/" ? "" : DINO_PATH_PREFIX) : new Response("Not found", { status: 404 }); // Slice 789 B: the phone's books API, Dino host only
  if (isStoryPath(site.path)) return serveStories(request, url, env, site, ctx, timing);
  if (isSonosPath(site.path) || isSonosReportingPath(site.path)) return serveSonos(request, url, env, site, ctx, timing);
  if (isAlexaPath(site.path)) return serveAlexa(request, url, env, site, ctx);
  if (isStatsPath(site.path)) {
    const answer = serveStats(request, url, env, site);
    if (answer !== null) return answer;
  }
  // Slice 458: the stores' server notifications (Apple App Store Server Notifications v2, Play RTDN push), Dino host only.
  if (isStorePath(site.path)) return site.product === Product.DinoReader ? handleStoreNotification(withPath(request, url, site.path), env as Env & StoreNotificationsEnv) : new Response("Not found", { status: 404 });
  if (isAppConfigPath(site.path)) return serveAppConfig(request, env, site);
  if (isEventsPath(site.path)) return serveEvents(request, env, site, ctx);
  if (isCrashPath(site.path)) return serveCrash(request, env, site, ctx);
  // Slice 756 part B: Dino host only; the token in the body and Apple's reply are never stored or logged.
  if (isAppleAdsPath(site.path)) return site.product === Product.DinoReader ? handleAppleAdsSource(request, { limiter: (env as AppleAdsEnv).APPLE_ADS_LIMITER }) : new Response("Not found", { status: 404 });
  if (isDownloadPath(site.path)) {
    return handleDownload(withPath(request, url, site.path), site.home);
  }
  const page = assetPageFor(site);
  return env.ASSETS.fetch(page === null ? request : withPath(request, url, page));
}

// Slice 786 C1: the row plan of a request, or null when it gets none (the campaign host, the RTST site, pages and assets).
function timingPlanFor(request: Request): RowPlan | null {
  const url = new URL(request.url);
  if (url.hostname === CAMPAIGN_HOST) return null;
  const site = resolveSite(url.hostname, url.pathname);
  return site.product === Product.DinoReader ? planRow(request, site.path, url.hostname) : null;
}

export default {
  async fetch(request: Request, env: Env & StatsEnv & NinjalogEnv & ProofSealEnv & BookSyncEnv, ctx: ExecutionContext): Promise<Response> {
    // Slice 806 B1: files.elinsoft.co.uk (the public bucket) is answered by host before every other rule, only for a listed free book (no security headers, no timing, never counted).
    if (new URL(request.url).hostname === FILES_HOST) return handleFilesGate(request, env);
    const timing: RequestTiming = {};
    const serve = async (): Promise<Response> => withSecurityHeaders(await serveAsset(request, env, ctx, timing));
    const options = timerFor(env);
    const plan = options === null ? null : timingPlanFor(request);
    if (options === null || plan === null) return serve();
    return timeRequest(request, plan, timing, options, (work) => ctx.waitUntil(work), serve);
  },
  // Slice 287: the hourly cron (wrangler "triggers") rolls Analytics Engine into D1; it logs and returns when the STATS binding or token is absent.
  // Slice 574: the daily cron polls the Microsoft Store's subscription counts (worker/store-notifications/windows.ts); every other cron is the hourly rollup.
  // Slice 643: the same daily cron works out the store tags; each job has its own waitUntil, so one failing does not stop the other.
  async scheduled(controller: ScheduledController, env: Env & StatsEnv & WindowsEnv & NinjalogEnv, ctx: ExecutionContext): Promise<void> {
    if (controller.cron !== WINDOWS_CRON) {
      ctx.waitUntil(runRollup(env));
      ctx.waitUntil(timedBookSync(env, SyncTrigger.Hourly)); // Slice 786 A3: the hourly book update, its own waitUntil so neither stops the other; C4 sends its row
      return;
    }
    ctx.waitUntil(runWindowsPoll(env));
    ctx.waitUntil(refreshStoreTags(env));
  },
} satisfies ExportedHandler<Env & StatsEnv & NinjalogEnv>;
