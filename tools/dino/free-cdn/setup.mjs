// Slice 570: one-time Cloudflare setup for the public free-files bucket behind files.elinsoft.co.uk.
//   node tools/dino/free-cdn/setup.mjs            dry run (default): reads, prints what --apply would change, writes nothing
//   node tools/dino/free-cdn/setup.mjs --apply    makes the changes (needs the owner's go; never run by an agent unasked)
// Needs CLOUDFLARE_API_TOKEN (R2 edit, Zone edit, Cache Settings edit, Zone Settings edit) and CLOUDFLARE_ACCOUNT_ID.
// Every step reads first, so a second run changes nothing. The steps: the bucket (WEUR hint), its custom domain with the
// managed r2.dev domain kept off, Smart Tiered Cache on for the zone, and one Cache Rule for the files host.
import { isEntryPoint } from '../music/music-lib.mjs';

export const FREE_BUCKET = 'dino-free-files';
export const FILES_HOST = 'files.elinsoft.co.uk';
export const ZONE_NAME = 'elinsoft.co.uk';
export const BUCKET_LOCATION = 'weur';
export const EDGE_TTL_SECONDS = 2_592_000;
export const CACHED_STATUSES = [200, 206];
export const CACHE_RULE_DESCRIPTION = 'dino-free-files: cache 200 and 206 answers for 30 days';
export const CACHE_PHASE = 'http_request_cache_settings';
const API = 'https://api.cloudflare.com/client/v4';

/**
 * The one cache rule: everything on the files host is cacheable, but only a 200 or 206 answer is kept (30 days, whatever the origin says). `bypass_by_default` leaves every other status
 * (a 404 for a file not copied yet, a 5xx or 429 from R2) uncached, so an error answer never sticks at the edge.
 */
export function cacheRule() {
  return {
    description: CACHE_RULE_DESCRIPTION,
    expression: `(http.host eq "${FILES_HOST}")`,
    action: 'set_cache_settings',
    action_parameters: {
      cache: true,
      edge_ttl: { mode: 'bypass_by_default', status_code_ttl: CACHED_STATUSES.map((status_code) => ({ status_code, value: EDGE_TTL_SECONDS })) },
    },
    enabled: true,
  };
}

/** The entry point PUT body: the API accepts only name, description and rules (live 2026-12-10: `kind` or `phase` answer 400 "unknown field"; the phase is in the path). */
export function entrypointBody() {
  return { name: 'default', description: 'dino-free-files cache rules', rules: [cacheRule()] };
}

/** A small Cloudflare API client: `call(method, path, body)` returns `{status, result}`; a non-2xx answer other than the allowed ones throws. */
export function cloudflareApi(token, fetchFn = fetch) {
  return async function call(method, path, body, okStatuses = []) {
    const response = await fetchFn(`${API}${path}`, {
      method,
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    const json = await response.json().catch(() => ({}));
    if (!response.ok && !okStatuses.includes(response.status)) {
      throw new Error(`${method} ${path} -> ${response.status} ${JSON.stringify(json.errors ?? json)}`);
    }
    return { status: response.status, result: json.result };
  };
}

async function ensureBucket(call, account, apply, say) {
  const path = `/accounts/${account}/r2/buckets`;
  const found = await call('GET', `${path}/${FREE_BUCKET}`, undefined, [404]);
  if (found.status !== 404) return say(`bucket ${FREE_BUCKET}: exists`);
  say(`bucket ${FREE_BUCKET}: ${apply ? 'creating' : 'would create'} (location hint ${BUCKET_LOCATION})`);
  if (apply) await call('POST', path, { name: FREE_BUCKET, locationHint: BUCKET_LOCATION });
}

async function ensureCustomDomain(call, account, zoneId, apply, say) {
  const base = `/accounts/${account}/r2/buckets/${FREE_BUCKET}/domains`;
  const listed = await call('GET', `${base}/custom`, undefined, [404]);
  const domains = listed.result?.domains ?? [];
  if (domains.some((entry) => entry.domain === FILES_HOST)) return say(`custom domain ${FILES_HOST}: bound`);
  say(`custom domain ${FILES_HOST}: ${apply ? 'binding' : 'would bind'}`);
  if (apply) await call('POST', `${base}/custom`, { domain: FILES_HOST, enabled: true, zoneId, minTLS: '1.2' });
}

async function ensureManagedDomainOff(call, account, apply, say) {
  const path = `/accounts/${account}/r2/buckets/${FREE_BUCKET}/domains/managed`;
  const current = await call('GET', path, undefined, [404]);
  if (current.status === 404 || current.result?.enabled !== true) return say('r2.dev public URL: off');
  say(`r2.dev public URL: ${apply ? 'turning off' : 'would turn off'}`);
  if (apply) await call('PUT', path, { enabled: false });
}

async function ensureSmartTieredCache(call, zoneId, apply, say) {
  const path = `/zones/${zoneId}/cache/tiered_cache_smart_topology_enable`;
  const current = await call('GET', path);
  if (current.result?.value === 'on') return say('smart tiered cache: on');
  say(`smart tiered cache: ${apply ? 'turning on' : 'would turn on'}`);
  if (apply) await call('PATCH', path, { value: 'on' });
}

async function ensureCacheRule(call, zoneId, apply, say) {
  const entrypoint = `/zones/${zoneId}/rulesets/phases/${CACHE_PHASE}/entrypoint`;
  const current = await call('GET', entrypoint, undefined, [404]);
  const ruleset = current.status === 404 ? null : current.result;
  if ((ruleset?.rules ?? []).some((rule) => rule.description === CACHE_RULE_DESCRIPTION)) return say('cache rule: present');
  say(`cache rule: ${apply ? 'adding' : 'would add'} (${FILES_HOST}, cache only 200 and 206, edge TTL ${EDGE_TTL_SECONDS} s)`);
  if (!apply) return;
  if (ruleset?.id) await call('POST', `/zones/${zoneId}/rulesets/${ruleset.id}/rules`, cacheRule());
  else await call('PUT', entrypoint, entrypointBody());
}

async function findZoneId(call) {
  const found = await call('GET', `/zones?name=${ZONE_NAME}`);
  const zone = (found.result ?? []).find((entry) => entry.name === ZONE_NAME);
  if (!zone) throw new Error(`zone ${ZONE_NAME} not found for this token`);
  return zone.id;
}

/** Runs every step in order; returns the printed lines. `apply` false reads only. */
export async function runSetup({ call, account, apply = false, say = () => {} }) {
  const lines = [];
  const note = (line) => { lines.push(line); say(line); };
  note(apply ? 'mode: apply' : 'mode: dry run (nothing is written; pass --apply to change)');
  const zoneId = await findZoneId(call);
  await ensureBucket(call, account, apply, note);
  await ensureCustomDomain(call, account, zoneId, apply, note);
  await ensureManagedDomainOff(call, account, apply, note);
  await ensureSmartTieredCache(call, zoneId, apply, note);
  await ensureCacheRule(call, zoneId, apply, note);
  return lines;
}

async function main(argv) {
  const token = process.env.CLOUDFLARE_API_TOKEN;
  const account = process.env.CLOUDFLARE_ACCOUNT_ID;
  if (!token || !account) throw new Error('set CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID');
  await runSetup({ call: cloudflareApi(token), account, apply: argv.includes('--apply'), say: (line) => console.log(line) });
}

if (isEntryPoint(import.meta.url)) {
  main(process.argv.slice(2)).catch((error) => {
    console.error(error.message);
    process.exit(1);
  });
}
