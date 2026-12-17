// Slice 483 item 4: build the music pack folder from the owner's picks (tools/dino/music/picks.json) and the encoded tracks.
// Usage: node build-pack.mjs <encodedDir> <packDir> <version>
// picks.json: { "defaultLoudness": 0.5, "order": ["<track id>", ...] }   (written from the owner's listening answers)
import { readFileSync, readdirSync, mkdirSync, copyFileSync, writeFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { readLicences, sha256File, creditLine, trackFileName, isEntryPoint, PICKS_FILE, validatePicks, publishedTrackName, trackListName, TRACKS_ID, reusableTracks, checkReusedFile } from './music-lib.mjs';
import { probeSeconds } from './encode-tracks.mjs';

export const PACK_ID = 'dino-music';
export const PACK_KIND = 'music';
export const MANIFEST_FILE = 'music.json';
export { PICKS_FILE, validatePicks };

// One manifest entry per pick, in the owner's order: track id, title, length, hash, default order.
export function manifestEntry(track, order, file, seconds) {
  return { id: track.id, title: track.title, author: track.author, file: trackFileName(track), seconds: Math.round(seconds), sha256: sha256File(file), order };
}

export function buildManifest(picks, licences, entries, version) {
  return { id: PACK_ID, kind: PACK_KIND, version, defaultLoudness: picks.defaultLoudness, tracks: entries,
    credits: picks.order.map((id) => licences.find((t) => t.id === id)).map(creditLine).filter(Boolean) };
}

// Slice 656a: the track list the new apps read (dino-music-tracks-<v>.json): one entry per pick with the published file name and its size.
export function buildTrackList(manifest, licences, sizes) {
  const tracks = manifest.tracks.map((e) => ({ id: e.id, title: e.title, author: e.author, file: publishedTrackName(e, e.sha256), seconds: e.seconds, sha256: e.sha256, sizeBytes: sizes[e.id], order: e.order }));
  return { id: TRACKS_ID, kind: PACK_KIND, version: manifest.version, defaultLoudness: manifest.defaultLoudness, tracks, credits: manifest.credits,
    licences: manifest.tracks.map((e) => licences.find((t) => t.id === e.id)) };
}

// Writes each track as its own file plus the track list into tracksDir (what packs.yml uploads next to the old zip).
function writeTrackFiles(tracksDir, packDir, manifest, licences) {
  mkdirSync(tracksDir, { recursive: true });
  const sizes = {};
  for (const e of manifest.tracks) {
    const dest = join(tracksDir, publishedTrackName(e, e.sha256));
    copyFileSync(join(packDir, e.file), dest);
    sizes[e.id] = statSync(dest).size;
  }
  writeFileSync(join(tracksDir, trackListName(manifest.version)), JSON.stringify(buildTrackList(manifest, licences, sizes), null, 2) + '\n');
}

// Slice 656e: `--reuse <dir>` points at the previous release's track list and track files (fetched by packs.yml).
// An unchanged pick is copied from there (same file name and sha256); only a new or changed pick uses its fresh encode.
export function readPrevious(reuseDir) {
  if (!reuseDir) return null;
  const list = readdirSync(reuseDir).find((f) => f.startsWith(`${TRACKS_ID}-`) && f.endsWith('.json'));
  if (!list) throw new Error(`--reuse ${reuseDir} holds no ${TRACKS_ID}-<version>.json track list`);
  return JSON.parse(readFileSync(join(reuseDir, list), 'utf8'));
}

// The file to put in the pack for one pick, and whether it is the previous release's file.
export function sourceFor(track, encodedDir, reuseDir, reuse) {
  const before = reuse.get(track.id);
  if (!before) return { path: join(encodedDir, trackFileName(track)), reused: false };
  const path = join(reuseDir, before.file);
  checkReusedFile(before, sha256File(path));
  return { path, reused: true };
}

function splitArgs(argv) {
  const at = argv.indexOf('--reuse');
  if (at < 0) return { args: argv, reuseDir: null };
  return { args: [...argv.slice(0, at), ...argv.slice(at + 2)], reuseDir: argv[at + 1] };
}

export function main(argv) {
  const { args, reuseDir } = splitArgs(argv);
  const [encodedDir, packDir, version, tracksDir] = args;
  if (!encodedDir || !packDir || !version || (argv.includes('--reuse') && !reuseDir)) throw new Error('usage: build-pack.mjs <encodedDir> <packDir> <version> [<tracksDir>] [--reuse <previousDir>]');
  const picks = JSON.parse(readFileSync(PICKS_FILE, 'utf8'));
  const licences = readLicences();
  validatePicks(picks, licences);
  mkdirSync(packDir, { recursive: true });
  const ffprobe = process.env.FFPROBE || 'ffprobe';
  const reuse = reusableTracks(picks.order, licences, readPrevious(reuseDir));
  const entries = picks.order.map((id, i) => {
    const track = licences.find((t) => t.id === id);
    const dest = join(packDir, trackFileName(track));
    const source = sourceFor(track, encodedDir, reuseDir, reuse);
    copyFileSync(source.path, dest);
    console.log(`${source.reused ? 'reused' : 'encoded'} ${id}`); // Debug-style log: the run shows which path each track took
    return manifestEntry(track, i + 1, dest, probeSeconds(ffprobe, dest));
  });
  const manifest = buildManifest(picks, licences, entries, version);
  manifest.files = [...entries.map((e) => e.file), MANIFEST_FILE, 'LICENCES.json'];
  writeFileSync(join(packDir, MANIFEST_FILE), JSON.stringify(manifest, null, 2) + '\n');
  const picked = picks.order.map((id) => licences.find((t) => t.id === id));
  writeFileSync(join(packDir, 'LICENCES.json'), JSON.stringify(picked, null, 2) + '\n');
  if (tracksDir) writeTrackFiles(tracksDir, packDir, manifest, licences);
  console.log(`built ${PACK_ID} ${version}: ${entries.length} tracks${tracksDir ? `, published one by one into ${tracksDir}` : ''}`);
}

if (isEntryPoint(import.meta.url)) main(process.argv.slice(2));
