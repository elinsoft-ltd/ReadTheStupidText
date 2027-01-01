// Slice 790: the version of Dino Reader that is public on the App Store, read from Apple's public lookup, so an iOS count from a higher version (App Review, an unreleased build)
// goes to the beta dataset instead of production. The fetch, the clock and the KV store are passed in: nothing here touches the network by itself, and nothing here ever throws.
// The request carries only the app id. Keep this file free of enums and parameter properties (node type stripping).

import { VERSION_PATTERN } from "./dino.ts";

/** Dino Reader's App Store id (also in src/Dino/DinoReader.App/IosUpdateTarget.cs). */
export const DINO_APP_STORE_ID = "6825053435";
export const LOOKUP_URL = `https://itunes.apple.com/lookup?id=${DINO_APP_STORE_ID}`;
/** How long the lookup may take before the count goes to production as before. */
export const LOOKUP_TIMEOUT_MS = 2000;
/** How long a read version is kept: a new release counts as public within 15 minutes. KV's smallest expirationTtl is 60 seconds, so this is above it. */
export const CACHE_TTL_S = 15 * 60;
export const CACHE_KEY = `applookup:${DINO_APP_STORE_ID}`;

/** The part of KV used here (the same shape as `DedupStore`). */
export interface VersionStore {
  get(key: string): Promise<string | null>;
  put(key: string, value: string, options: { expirationTtl: number }): Promise<void>;
}

export interface LookupDeps {
  readonly fetch: (url: string, init: { signal: AbortSignal }) => Promise<Response>;
  /** Milliseconds since the epoch. */
  readonly now: () => number;
  readonly store: VersionStore | undefined;
  /** Where a failure is logged (a short fixed text, never a version or an id). */
  readonly log?: (message: string) => void;
}

/** The public version, or null when it cannot be read (no store, timeout, error status, bad answer): the caller then counts as production. */
export type PublicVersion = () => Promise<string | null>;

/** Compares two dotted versions number by number (1.150.10 is above 1.150.9); a missing part is 0. Both must match VERSION_PATTERN. */
export function compareVersions(a: string, b: string): number {
  const left = a.split(".").map(Number);
  const right = b.split(".").map(Number);
  for (let i = 0; i < Math.max(left.length, right.length); i++) {
    const diff = (left[i] ?? 0) - (right[i] ?? 0);
    if (diff !== 0) return diff < 0 ? -1 : 1;
  }
  return 0;
}

/** True when `version` is well formed and strictly above `publicVersion`. */
export function isAbovePublic(version: string, publicVersion: string): boolean {
  return VERSION_PATTERN.test(version) && VERSION_PATTERN.test(publicVersion) && compareVersions(version, publicVersion) > 0;
}

/** The version in Apple's answer: resultCount 1 and a well-formed results[0].version; anything else is null. */
export function versionOfAnswer(body: unknown): string | null {
  if (typeof body !== "object" || body === null) return null;
  const { resultCount, results } = body as { resultCount?: unknown; results?: unknown };
  if (resultCount !== 1 || !Array.isArray(results)) return null;
  const first: unknown = results[0];
  const version = typeof first === "object" && first !== null ? (first as { version?: unknown }).version : undefined;
  return typeof version === "string" && VERSION_PATTERN.test(version) ? version : null;
}

// The KV value is "<read at, ms>|<version>"; an entry older than the TTL by our own clock is ignored (KV expiry can lag), and a value that does not parse is no entry.
function parseCached(raw: string | null, now: number): string | null {
  if (raw === null) return null;
  const [at, version] = raw.split("|");
  const readAt = Number(at);
  if (version === undefined || !Number.isFinite(readAt) || now - readAt >= CACHE_TTL_S * 1000 || readAt > now) return null;
  return VERSION_PATTERN.test(version) ? version : null;
}

async function readCached(deps: LookupDeps): Promise<string | null> {
  try {
    return parseCached((await deps.store?.get(CACHE_KEY)) ?? null, deps.now());
  } catch {
    // no-fallback: the cache is best effort; an unreadable entry means ask Apple
    return null;
  }
}

async function askApple(deps: LookupDeps): Promise<string | null> {
  try {
    const response = await deps.fetch(LOOKUP_URL, { signal: AbortSignal.timeout(LOOKUP_TIMEOUT_MS) });
    if (!response.ok) {
      deps.log?.(`app store lookup: status ${response.status}`);
      return null;
    }
    const version = versionOfAnswer(await response.json());
    if (version === null) deps.log?.("app store lookup: unusable answer");
    return version;
  } catch (error) {
    // no-fallback: a failed lookup means the count goes to production as before (never cached as a version)
    deps.log?.(`app store lookup: failed (${error instanceof Error ? error.name : "error"})`);
    return null;
  }
}

async function remember(deps: LookupDeps, version: string): Promise<void> {
  try {
    await deps.store?.put(CACHE_KEY, `${deps.now()}|${version}`, { expirationTtl: CACHE_TTL_S });
  } catch {
    // no-fallback: the cache is best effort; the next batch asks Apple again
  }
}

/**
 * One lookup per batch: the first call reads the cache, then asks Apple, and every later call in the batch gets the same answer. Without a store it answers null and never asks
 * (the cache is what keeps this to one request per 15 minutes). A failure is never remembered, in the batch or in KV beyond the batch.
 */
export function publicVersionLookup(deps: LookupDeps): PublicVersion {
  let pending: Promise<string | null> | undefined;
  const load = async (): Promise<string | null> => {
    if (deps.store === undefined) return null;
    const cached = await readCached(deps);
    if (cached !== null) return cached;
    const version = await askApple(deps);
    if (version !== null) await remember(deps, version);
    return version;
  };
  return () => (pending ??= load());
}
