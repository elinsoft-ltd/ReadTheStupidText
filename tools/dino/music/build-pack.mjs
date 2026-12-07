// Slice 483 item 4: build the music pack folder from the owner's picks (content/dino/music/picks.json) and the encoded tracks.
// Usage: node build-pack.mjs <encodedDir> <packDir> <version>
// picks.json: { "defaultLoudness": 0.5, "order": ["<track id>", ...] }   (written from the owner's listening answers)
import { readFileSync, mkdirSync, copyFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { readLicences, sha256File, creditLine, trackFileName, isEntryPoint, PICKS_FILE, validatePicks } from './music-lib.mjs';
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

export function main(argv) {
  const [encodedDir, packDir, version] = argv;
  if (!encodedDir || !packDir || !version) throw new Error('usage: build-pack.mjs <encodedDir> <packDir> <version>');
  const picks = JSON.parse(readFileSync(PICKS_FILE, 'utf8'));
  const licences = readLicences();
  validatePicks(picks, licences);
  mkdirSync(packDir, { recursive: true });
  const ffprobe = process.env.FFPROBE || 'ffprobe';
  const entries = picks.order.map((id, i) => {
    const track = licences.find((t) => t.id === id);
    const dest = join(packDir, trackFileName(track));
    copyFileSync(join(encodedDir, trackFileName(track)), dest);
    return manifestEntry(track, i + 1, dest, probeSeconds(ffprobe, dest));
  });
  const manifest = buildManifest(picks, licences, entries, version);
  manifest.files = [...entries.map((e) => e.file), MANIFEST_FILE, 'LICENCES.json'];
  writeFileSync(join(packDir, MANIFEST_FILE), JSON.stringify(manifest, null, 2) + '\n');
  const picked = picks.order.map((id) => licences.find((t) => t.id === id));
  writeFileSync(join(packDir, 'LICENCES.json'), JSON.stringify(picked, null, 2) + '\n');
  console.log(`built ${PACK_ID} ${version}: ${entries.length} tracks`);
}

if (isEntryPoint(import.meta.url)) main(process.argv.slice(2));
