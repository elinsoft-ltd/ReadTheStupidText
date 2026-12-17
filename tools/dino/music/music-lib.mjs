// Slice 483: shared constants and pure helpers for the Dino background-music scripts.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const OPENVERSE_AUDIO = 'https://api.openverse.org/v1/audio/';
export const ALLOWED_LICENSES = ['cc0', 'pdm', 'by']; // CC0 / public domain first, credit-only second. Never by-sa, nc, nd.
// Sources whose track page is script-rendered, so fetch-tracks.mjs cannot read the licence there: left out (a licence we did not read is not shipped).
export const UNVERIFIABLE_SOURCES = ['jamendo'];
export const MIN_SECONDS = 120;
export const MAX_SECONDS = 360;
export const CANDIDATE_COUNT = 20;
export const MAX_PER_CREATOR = 3;
export const QUERIES = ['lullaby piano', 'soft piano', 'calm piano', 'music box', 'gentle guitar', 'harp', 'ambient pad', 'soothing instrumental', 'peaceful ambient', 'sleep music', 'meditation music', 'relaxing instrumental', 'dreamy piano', 'gentle ambient', 'calm instrumental', 'slow piano', 'classical piano', 'nocturne'];
export const EXTRA_QUERIES = ['piano ambient', 'soft ambient', 'lofi piano', 'solo piano', 'chill instrumental', 'calm guitar', 'acoustic instrumental', 'lullaby', 'ambient piano', 'peaceful piano', 'slow ambient', 'relaxing piano', 'soft pads', 'serene', 'tranquil', 'cinematic calm', 'new age', 'sleepy', 'gymnopedie', 'minimal piano']; // second round: the first round's QUERIES found the 20 already
// A title that names words, a field recording or a loud genre is not a calm instrumental track.
// Whole words only (\b), so "Passing", "Window" or "Childhood" are not dropped; "rock", "wind" and "test" are left out (Rock-a-bye, a wind-chime piano, a contest) and "child" stays (a sung children's track).
export const REJECT_TITLE = /\b(vocals?|vox|sing(ing|er|s)?|voices?|choir|kids|child|speech|talk(ing)?|rain|forest|birds?|stream|fire|crickets?|noise|drone|beat|trap|metal|dubstep|march|epic|horror|dark|scary|battle|drums?|bass|chok\w*|ghosts?|vitriol|zombie|kill\w*|death|haunt\w*|cyberpunk|bonkers|commut\w*|christmas|psyche\w*|alleyway|broken|empty|tribute|sfx|loop|demo)\b|\.wav|\.mp3/i;
export const LICENCE_TEXT = { cc0: 'CC0 1.0 Universal (public domain dedication)', pdm: 'Public Domain Mark 1.0', by: 'Creative Commons Attribution (CC BY)' };
export const SAMPLE_RATE = 44100;
export const BITRATE = '96k';
export const TARGET_LUFS = -20; // the same loudness for every track; the owner sets the app's music level on top (Decision 4)
export const FADE_SECONDS = 2;
export const TRACK_EXTENSION = 'm4a';
export const LICENCES_FILE = new URL('./licences.json', import.meta.url);

export function licenceRank(license) {
  return license === 'by' ? 1 : 0;
}

// CC BY asks only for a credit; 3.0 and 4.0 both do (slice item 1: credit-only second, never SA/NC/ND). No other version is taken.
export const ALLOWED_BY_VERSIONS = ['3.0', '4.0'];

export function licenceVersionAllowed(license, version) {
  return license !== 'by' || ALLOWED_BY_VERSIONS.includes(String(version));
}

// MIDI is not a recording: judged by Openverse's filetype when it has one, and by the URL path without its query string.
export function isMidi(r) {
  if (/^midi?$/i.test(r.filetype ?? '')) return true;
  const path = (r.url ?? '').split(/[?#]/)[0];
  return /\.midi?$/i.test(path);
}

export function trackId(r) {
  return `${slugify(r.title)}-${r.id.slice(0, 8)}`;
}

export function isCandidate(r) {
  const seconds = (r.duration ?? 0) / 1000;
  return ALLOWED_LICENSES.includes(r.license) && licenceVersionAllowed(r.license, r.license_version) && !r.mature
    && seconds >= MIN_SECONDS && seconds <= MAX_SECONDS
    && !REJECT_TITLE.test(r.title ?? '') && !!r.url && !isMidi(r) && !UNVERIFIABLE_SOURCES.includes(r.source);
}

export function slugify(text) {
  return text.toLowerCase().normalize('NFKD').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40);
}

// Picks `count` distinct tracks, licence-free ones first, at most `perCreator` from one author.
// `existing` (licences.json entries already kept) counts toward the author cap and is never picked again, by generated id.
// The cap limits only NEW candidates: an author who already has `perCreator` or more kept entries gets no new one, but their
// existing entries are never removed (some are round-1 tracks the owner already picked).
export function selectTracks(results, count = CANDIDATE_COUNT, perCreator = MAX_PER_CREATOR, existing = []) {
  const seen = new Set(existing.map((t) => t.id));
  const perAuthor = new Map();
  for (const t of existing) perAuthor.set(t.author ?? 'unknown', (perAuthor.get(t.author ?? 'unknown') ?? 0) + 1);
  const sorted = results.filter(isCandidate).sort((a, b) => licenceRank(a.license) - licenceRank(b.license));
  const picked = [];
  for (const r of sorted) {
    const author = r.creator ?? 'unknown';
    if (seen.has(trackId(r)) || (perAuthor.get(author) ?? 0) >= perCreator) continue;
    seen.add(trackId(r));
    perAuthor.set(author, (perAuthor.get(author) ?? 0) + 1);
    picked.push(r);
    if (picked.length === count) break;
  }
  return picked;
}

export function sha256File(path) {
  return createHash('sha256').update(readFileSync(path)).digest('hex');
}

export function readLicences() {
  return JSON.parse(readFileSync(LICENCES_FILE, 'utf8'));
}

// The credit line a licence asks for (CC-BY); null for CC0 / public domain (Work item 5).
// Built from title, author, licence name + version and URL, and says the audio was adapted (CC BY asks for that).
// A CC BY track with no author cannot be credited, so it throws instead of shipping with no credit.
export function creditLine(track) {
  if (track.license !== 'by') return null;
  if (!track.author || !track.licenseUrl) throw new Error(`${track.id} is CC BY but has no author or licence URL: it cannot be credited`);
  const version = track.licenseVersion ? ` ${track.licenseVersion}` : '';
  return `"${track.title}" by ${track.author}, ${track.licenseText}${version} (${track.licenseUrl}). Adapted: loudness-normalised, faded in and out.`;
}

export const PICKS_FILE = new URL('./picks.json', import.meta.url);
export const PICK_COUNT = 9;

export function validatePicks(picks, licences) {
  const known = new Set(licences.map((t) => t.id));
  if (!Array.isArray(picks.order) || picks.order.length !== PICK_COUNT) throw new Error(`picks.order must list exactly ${PICK_COUNT} track ids`);
  if (new Set(picks.order).size !== PICK_COUNT) throw new Error('picks.order has a repeated track id');
  for (const id of picks.order) if (!known.has(id)) throw new Error(`picks.order names ${id}, which is not in licences.json`);
  if (!(picks.defaultLoudness >= 0 && picks.defaultLoudness <= 1)) throw new Error('picks.defaultLoudness must be 0..1');
}

// With --picks the scripts handle only the owner's picks (fails at once when picks.json is missing or wrong).
export function selectedTracks(argv, licences = readLicences()) {
  if (!argv.includes('--picks')) return licences;
  let picks;
  try { picks = JSON.parse(readFileSync(PICKS_FILE, 'utf8')); } catch (e) { throw new Error(`tools/dino/music/picks.json is missing or unreadable (${e.message}): the owner's picks must be merged before a music release`); }
  validatePicks(picks, licences);
  return picks.order.map((id) => licences.find((t) => t.id === id));
}

export function trackFileName(track) {
  return `${track.id}.${TRACK_EXTENSION}`;
}

// Slice 656a: each track is published as its own release asset, named by its id and the first 8 hex digits of its sha256,
// so a changed track gets a new name and an unchanged one keeps its name (and can be carried over from the earlier release).
export const TRACKS_ID = 'dino-music-tracks';
export const SHA_PREFIX_LENGTH = 8;

export function publishedTrackName(track, sha256) {
  return `${PACK_FILE_PREFIX}-${track.id}-${sha256.slice(0, SHA_PREFIX_LENGTH)}.${TRACK_EXTENSION}`;
}

export function trackListName(version) {
  return `${TRACKS_ID}-${version}.json`;
}

export const PACK_FILE_PREFIX = 'dino-music';

// Slice 656e: the encoder is not byte-for-byte repeatable, so a fresh rebuild would change every track's file and sha.
// A pick is reused from the previous release's track list when its id is there and its licence record (source, pinned
// source sha256, credit) is unchanged; the result maps id -> the previous track entry (file name and sha256 to keep).
export function reusableTracks(order, licences, previousList) {
  const reuse = new Map();
  if (!previousList || !Array.isArray(previousList.tracks)) return reuse;
  for (const id of order) {
    const before = previousList.tracks.find((t) => t.id === id);
    const was = (previousList.licences ?? []).find((t) => t && t.id === id);
    const now = licences.find((t) => t.id === id);
    if (before && was && now && JSON.stringify(was) === JSON.stringify(now)) reuse.set(id, before);
  }
  return reuse;
}

// The previous track file is trusted only when its bytes still hash to the sha256 its track list names.
export function checkReusedFile(entry, actualSha256) {
  if (actualSha256 !== entry.sha256) throw new Error(`reused track ${entry.id}: ${entry.file} hashes to ${actualSha256}, its track list says ${entry.sha256}`);
}

// True when the module is the script node was started with (this repo has no shared helper; same idiom as check-public-name.mjs).
export function isEntryPoint(metaUrl) {
  return process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(metaUrl);
}
