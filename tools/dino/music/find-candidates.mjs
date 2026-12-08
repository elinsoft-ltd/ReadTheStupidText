// Slice 483 item 1: search Openverse (which records each source's own licence field) for calm instrumental
// tracks and write the 20 chosen, with source URL, author, licence text and date, to licences.json.
// Usage: node find-candidates.mjs [--dry-run] [--force]    (--dry-run prints the choice and writes nothing; --force replaces an existing licences.json, which loses its sha256 pins)
import { writeFileSync, existsSync } from 'node:fs';
import { OPENVERSE_AUDIO, CANDIDATE_COUNT,ALLOWED_LICENSES, QUERIES, LICENCES_FILE, selectTracks, slugify, isEntryPoint, LICENCE_TEXT } from './music-lib.mjs';

async function search(query, license) {
  const url = new URL(OPENVERSE_AUDIO);
  url.search = new URLSearchParams({ q: query, license, page_size: '20' }).toString();
  const res = await fetch(url, { signal: AbortSignal.timeout(40000) });
  if (!res.ok) throw new Error(`Openverse ${query}/${license} -> ${res.status} (a throttled search would shrink the pool and change the 20)`);
  return (await res.json()).results;
}

async function gather() {
  const all = [];
  for (const q of QUERIES) for (const l of ALLOWED_LICENSES) all.push(...await search(q, l));
  return all;
}

function toRecord(r, dateFound) {
  return {
    id: `${slugify(r.title)}-${r.id.slice(0, 8)}`, title: r.title, author: r.creator, authorUrl: r.creator_url ?? null,
    source: r.source, sourcePageUrl: r.foreign_landing_url, downloadUrl: r.url, seconds: Math.round(r.duration / 1000),
    license: r.license, licenseVersion: r.license_version, licenseUrl: r.license_url,
    licenseText: LICENCE_TEXT[r.license],
    attribution: r.attribution, dateFound,
  };
}

export async function main(argv) {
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
