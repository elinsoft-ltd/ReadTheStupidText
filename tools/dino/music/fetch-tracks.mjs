// Slice 483 item 1: download every track in licences.json into <outDir> and check its licence on the source's own page.
// Usage: node fetch-tracks.mjs <outDir> [--picks]    (--picks: only the owner's 10 picks; fails at once when picks.json is missing)
// A track whose source page does not name its licence is reported and not downloaded (exit 1): never ship a licence we did not read.
// The first run records each download's sha256 in licences.json (sourceSha256, saved after every track so a stopped run resumes);
// later runs (CI) refuse a changed file.
import { writeFileSync, mkdirSync, existsSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { readLicences, selectedTracks, sha256File, LICENCES_FILE, isEntryPoint } from './music-lib.mjs';

const DOWNLOAD_TIMEOUT_MS = 600000; // some hosts serve a 5 MB preview at under 100 KB/s

const RETRY_WAIT_MS = 30000;
const ATTEMPTS = 4;

// Rate limits, any server error and a thrown network error or timeout are retried; other client errors are not.
function isRetryable(status) {
  return status === 429 || status >= 500;
}

async function get(url) {
  for (let attempt = 1; ; attempt++) {
    let res;
    try {
      res = await fetch(url, { signal: AbortSignal.timeout(DOWNLOAD_TIMEOUT_MS), headers: { 'User-Agent': 'dino-music-fetch' } });
    } catch (e) {
      if (attempt === ATTEMPTS) throw e;
      console.log(`retry ${attempt} after ${e.message}: ${url}`);
      await new Promise((resolve) => setTimeout(resolve, RETRY_WAIT_MS));
      continue;
    }
    if (res.ok) return res;
    if (!isRetryable(res.status) || attempt === ATTEMPTS) throw new Error(`${url} -> ${res.status}`);
    console.log(`retry ${attempt} after ${res.status}: ${url}`);
    await new Promise((resolve) => setTimeout(resolve, RETRY_WAIT_MS));
  }
}

// The licence a page names: the track's own deed URL (same licence and version, so by/4.0 never matches by-nc/4.0) appears in the page.
// Only that exact URL counts: loose words such as "Attribution" or "CC0" also appear in filters and footers.
export function pageNamesLicence(html, track) {
  const deed = track.licenseUrl.replace(/^https?:\/\//, '').replace(/\/(deed(\.[a-z-]+)?)?\/?$/, '');
  const escaped = deed.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  return new RegExp(`${escaped}(?![A-Za-z0-9.-])`).test(html);
}

// --missing: a track is skipped only when its file is on disk and matches its sha256 pin (a pin with no file is downloaded).
export function isFetched(track, outDir) {
  const dest = join(outDir, `${track.id}.src`);
  return Boolean(track.sourceSha256) && existsSync(dest) && sha256File(dest) === track.sourceSha256;
}

async function fetchOne(track, outDir) {
  const html = await (await get(track.sourcePageUrl)).text();
  if (!pageNamesLicence(html, track)) return `licence not confirmed on ${track.sourcePageUrl}`;
  const dest = join(outDir, `${track.id}.src`);
  if (!existsSync(dest)) writeFileSync(dest, Buffer.from(await (await get(track.downloadUrl)).arrayBuffer()));
  const sha = sha256File(dest);
  if (track.sourceSha256 && track.sourceSha256 !== sha) {
    rmSync(dest); // never keep a file that does not match its pin, so the next run downloads it again
    return `download changed (sha256 ${sha})`;
  }
  track.sourceSha256 = sha;
  return null;
}

export async function main(argv) {
  const outDir = argv[0];
  if (!outDir) throw new Error('usage: fetch-tracks.mjs <outDir>');
  mkdirSync(outDir, { recursive: true });
  const tracks = readLicences();
  // same objects as in `tracks`, so the pins are saved into the full list; --missing skips tracks whose file is on disk and matches the pin (a second round adds tracks to a downloaded set)
  const selected = selectedTracks(argv, tracks).filter((t) => !argv.includes('--missing') || !isFetched(t, outDir));
  let failed = 0;
  for (const t of selected) {
    const problem = await fetchOne(t, outDir).catch((e) => e.message);
    console.log(problem ? `FAIL ${t.id}: ${problem}` : `ok   ${t.id}`);
    if (problem) failed++;
    writeFileSync(LICENCES_FILE, JSON.stringify(tracks, null, 2) + '\n');
  }
  process.exitCode = failed ? 1 : 0;
}

if (isEntryPoint(import.meta.url)) await main(process.argv.slice(2));
