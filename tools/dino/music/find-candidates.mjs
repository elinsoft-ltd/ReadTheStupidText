// Slice 483 item 1: search Openverse (which records each source's own licence field) for calm instrumental
// tracks and write the chosen ones, with source URL, author, licence text and date, to licences.json.
// Usage: node find-candidates.mjs [--dry-run] [--force]   (first run: writes the 20 first candidates; refuses to replace an existing licences.json unless --force, which loses its sha256 pins)
//        node find-candidates.mjs --extend <n> [--dry-run]   (second round: KEEPS every entry already in licences.json and its pins, adds n new tracks from EXTRA_QUERIES; n is required)
// --dry-run prints the choice and writes nothing.
import { writeFileSync, existsSync } from 'node:fs';
import { OPENVERSE_AUDIO, CANDIDATE_COUNT, ALLOWED_LICENSES, QUERIES, EXTRA_QUERIES, readLicences, LICENCES_FILE, selectTracks, trackId, isEntryPoint, LICENCE_TEXT } from './music-lib.mjs';

async function search(query, license) {
  const url = new URL(OPENVERSE_AUDIO);
  url.search = new URLSearchParams({ q: query, license, page_size: '20' }).toString();
  const res = await fetch(url, { signal: AbortSignal.timeout(40000) });
  if (!res.ok) throw new Error(`Openverse ${query}/${license} -> ${res.status} (a throttled search would shrink the pool and change the 20)`);
  return (await res.json()).results;
}

async function gather(queries = QUERIES) {
  const all = [];
  for (const q of queries) for (const l of ALLOWED_LICENSES) all.push(...await search(q, l));
  return all;
}

function toRecord(r, dateFound) {
  return {
    id: trackId(r), title: r.title, author: r.creator, authorUrl: r.creator_url ?? null,
    source: r.source, sourcePageUrl: r.foreign_landing_url, downloadUrl: r.url, seconds: Math.round(r.duration / 1000),
    license: r.license, licenseVersion: r.license_version, licenseUrl: r.license_url,
    licenseText: LICENCE_TEXT[r.license],
    attribution: r.attribution, dateFound,
  };
}

// The count after --extend: a whole number above 0, else a usage error (never NaN, which would select every candidate).
export function parseExtendCount(argv) {
  const raw = argv[argv.indexOf('--extend') + 1];
  const count = /^\d+$/.test(raw ?? '') ? Number(raw) : NaN;
  if (!(count > 0)) throw new Error('usage: find-candidates.mjs --extend <n> [--dry-run]  (n = how many new tracks, a whole number above 0)');
  return count;
}

// Search results not already in licences.json, by source page and by download URL (the same file can sit on two pages).
export function notYetKnown(results, existing) {
  const pages = new Set(existing.map((t) => t.sourcePageUrl));
  const files = new Set(existing.map((t) => t.downloadUrl));
  return results.filter((r) => !pages.has(r.foreign_landing_url) && !files.has(r.url));
}

async function extend(argv) {
  const count = parseExtendCount(argv);
  const existing = readLicences();
  const fresh = notYetKnown(await gather(EXTRA_QUERIES), existing);
  const records = selectTracks(fresh, count, undefined, existing).map((r) => toRecord(r, new Date().toISOString().slice(0, 10)));
  if (records.length < count) throw new Error(`only ${records.length} of ${count} new tracks found: nothing written`);
  const all = [...existing, ...records];
  if (new Set(all.map((t) => t.id)).size !== all.length) throw new Error('duplicate track id after --extend: nothing written');
  if (!argv.includes('--dry-run')) writeFileSync(LICENCES_FILE, JSON.stringify(all, null, 2) + '\n');
  for (const r of records) console.log(r.license, r.seconds, r.id, '|', r.author);
  console.log(`${records.length} new tracks${argv.includes('--dry-run') ? ' (dry run)' : ' added'}`);
}

export async function main(argv) {
  if (argv.includes('--extend')) return extend(argv);
  const picked = selectTracks(await gather());
  const records = picked.map((r) => toRecord(r, new Date().toISOString().slice(0, 10)));
  if (records.length < CANDIDATE_COUNT) throw new Error(`only ${records.length} of ${CANDIDATE_COUNT} tracks found: nothing written`);
  if (!argv.includes('--dry-run') && existsSync(LICENCES_FILE) && !argv.includes('--force')) {
    throw new Error('licences.json already exists: rewriting it drops the sourceSha256 pins and can change the 20 ids the owner picked from; pass --force to replace it');
  }
  if (!argv.includes('--dry-run')) writeFileSync(LICENCES_FILE, JSON.stringify(records, null, 2) + '\n');
  for (const r of records) console.log(r.license, r.seconds, r.id, '|', r.author);
  console.log(`${records.length} tracks${argv.includes('--dry-run') ? ' (dry run)' : ' written'}`);
}

if (isEntryPoint(import.meta.url)) await main(process.argv.slice(2));
