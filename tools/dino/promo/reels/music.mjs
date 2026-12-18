// Slice 671 A1: the music mix. Three steps, all through ffmpeg (ffmpeg 9, expressions per its filter docs: volume eval=frame, aevalsrc):
//   node music.mjs tempo <track>      prints the track's tempo and first beat (cues.json "track" holds the speed-up and skip that put it on the reel's beat)
//   node music.mjs duck <track>       writes assets/bgm/music-ducked.m4a: the track on the beat grid, quieter by cues.json duckDb under every voice window
//   node music.mjs measure [file]     prints the level before and during each voice window and fails (exit 1) when the drop is under 8 dB
// Both take `--video <id>` (a feature video of videos.json): its own voice windows, written to / read from assets/bgm/music-ducked-<id>.m4a.
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';
import { COMBINED, loadVideo, musicFile } from './videos.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const MIN_DROP_DB = 8;
const BEFORE_SECONDS = 0.6;
const GAP_BEFORE = 0.4;

export const loadCues = () => JSON.parse(readFileSync(join(HERE, 'cues.json'), 'utf8'));

// One window's ramp: 0 outside, rises over `attack` before start, falls over `release` after end, 1 in between.
export function rampExpression(win, attack, release) {
  return `clip(min((t-${win.start - attack})/${attack},(${win.end + release}-t)/${release}),0,1)`;
}

// The ffmpeg volume expression: gain = 1 - (1 - duckGain) * strongest ramp.
export function duckExpression(cues) {
  const gain = 10 ** (cues.duckDb / 20);
  const ramps = cues.voices.map((v) => rampExpression(v, cues.attack, cues.release));
  if (!ramps.length) return '1'; // a video with no app voice (shelf, playlist, music) keeps the track at full level
  const strongest = ramps.reduce((a, b) => `max(${a},${b})`);
  return `1-${(1 - gain).toFixed(4)}*${strongest}`;
}

export function dropDb(beforeDb, duringDb) {
  return beforeDb - duringDb;
}

const run = (args) => spawnSync('ffmpeg', ['-hide_banner', '-v', 'error', '-y', ...args], { encoding: 'utf8' });

// Pure: the filter that puts the track's beat on the reel's grid: `speed` (the cues' bpm over the measured bpm, a few percent) and `skip`
// (seconds before its first beat), so a beat falls on 0 s and every 60/bpm after it.
// `track.from` (a feature video, videos.json `musicFrom`: seconds into the gridded track, a whole bar of 1.6 s) starts the video on the groove instead of the track's quiet 12.8 s intro.
export function gridFilter(track) {
  const start = track.from ? Math.round((track.skip + track.from) * 1000) / 1000 : track.skip;
  return `atempo=${track.speed},atrim=start=${start},asetpts=PTS-STARTPTS`;
}

export const FADE_IN_SECONDS = 0.2;

// Pure: a feature video (it has `track.from`) starts its music from silence over 0.2 s, as the combined reel's quiet intro does; the combined mix has no such filter.
export const fadeInFilter = (cues) => (cues.track.from ? `afade=t=in:st=0:d=${FADE_IN_SECONDS},` : '');

function duck(track, cues, out) {
  // Fun Funk Upbeat is 136 s, longer than the 67 s reel, so it is cut, not looped.
  const r = run(['-i', track, '-t', String(cues.duration), '-af', `${gridFilter(cues.track)},${fadeInFilter(cues)}volume='${duckExpression(cues)}':eval=frame,afade=t=out:st=${cues.duration - 1.5}:d=1.5`, '-c:a', 'aac', '-b:a', '192k', out]);
  return r.status === 0 ? out : fail(r);
}

function fail(r) {
  throw new Error(`ffmpeg failed: ${r.stderr || r.error}`);
}

// Mean level (dB) of [from, to] of a file, from ffmpeg's volumedetect.
export function levelDb(file, from, to) {
  const r = spawnSync('ffmpeg', ['-hide_banner', '-ss', String(from), '-t', String(to - from), '-i', file, '-af', 'volumedetect', '-f', 'null', '-'], { encoding: 'utf8' });
  const m = /mean_volume: (-?[\d.]+) dB/.exec(r.stderr);
  if (!m) throw new Error(`no level for ${file} ${from}-${to}: ${r.stderr}`);
  return Number(m[1]);
}

const TEMPO_RATE = 11025;
const TEMPO_HOP = 110; // 10 ms
const MIN_BPM = 70;
const MAX_BPM = 170;

// Pure: onset strength per hop (rise of the frame energy), from mono samples.
export function onsetEnvelope(samples, hop = TEMPO_HOP) {
  const energy = [];
  for (let i = 0; i + hop <= samples.length; i += hop) {
    let sum = 0;
    for (let j = i; j < i + hop; j++) sum += samples[j] * samples[j];
    energy.push(Math.sqrt(sum / hop));
  }
  return energy.map((e, i) => (i === 0 ? 0 : Math.max(0, e - energy[i - 1])));
}

// Pure: the tempo (bpm) and the time of the first beat (seconds) from an onset envelope: the lag with the strongest self-similarity between MIN_BPM and MAX_BPM, then the phase whose beats collect the most onset strength.
export function estimateTempo(onsets, frameSec) {
  const lags = [];
  for (let lag = Math.round(60 / MAX_BPM / frameSec); lag <= Math.round(60 / MIN_BPM / frameSec); lag++) {
    let sum = 0;
    for (let i = lag; i < onsets.length; i++) sum += onsets[i] * onsets[i - lag];
    lags.push({ lag, sum });
  }
  const best = lags.reduce((a, b) => (b.sum > a.sum ? b : a));
  let bestPhase = 0;
  let bestScore = -1;
  for (let phase = 0; phase < best.lag; phase++) {
    let score = 0;
    for (let i = phase; i < onsets.length; i += best.lag) score += onsets[i];
    if (score > bestScore) { bestScore = score; bestPhase = phase; }
  }
  return { bpm: Math.round((60 / (best.lag * frameSec)) * 10) / 10, beatOffset: Math.round(bestPhase * frameSec * 1000) / 1000 };
}

function decodeMono(file) {
  const r = spawnSync('ffmpeg', ['-hide_banner', '-v', 'error', '-i', file, '-ac', '1', '-ar', String(TEMPO_RATE), '-f', 'f32le', '-'], { maxBuffer: 1 << 28 });
  if (r.status !== 0) throw new Error(`ffmpeg could not read ${file}: ${r.stderr}`);
  return new Float32Array(r.stdout.buffer.slice(r.stdout.byteOffset, r.stdout.byteOffset + r.stdout.length - (r.stdout.length % 4)));
}

function tempo(file) {
  const found = estimateTempo(onsetEnvelope(decodeMono(file)), TEMPO_HOP / TEMPO_RATE);
  console.log(`tempo ${found.bpm} bpm, first beat at ${found.beatOffset} s`);
  return found;
}

function measure(file, cues) {
  let ok = true;
  for (const v of cues.voices) {
    const before = levelDb(file, v.start - GAP_BEFORE - BEFORE_SECONDS, v.start - GAP_BEFORE);
    const during = levelDb(file, v.start + 0.1, v.end - 0.1);
    const drop = dropDb(before, during);
    console.log(`${v.id}: before ${before} dB, during ${during} dB, drop ${drop.toFixed(1)} dB (needs >= ${MIN_DROP_DB})`);
    if (drop < MIN_DROP_DB) ok = false;
  }
  return ok ? 0 : 1;
}

// `--video <id>` (videos.json) takes that video's own voice windows and music file; without it the combined reel's.
function takeVideo(argv) {
  const i = argv.indexOf('--video');
  if (i < 0) return { id: COMBINED, rest: argv };
  return { id: argv[i + 1], rest: argv.filter((_, j) => j !== i && j !== i + 1) };
}

function main(argv) {
  const { id, rest } = takeVideo(argv);
  const cues = id === COMBINED ? loadCues() : loadVideo(id).cues;
  const out = join(HERE, musicFile(id));
  const [cmd, arg] = rest;
  if (cmd === 'duck' && arg) console.log(duck(arg, cues, out));
  else if (cmd === 'tempo' && arg) tempo(arg);
  else if (cmd === 'measure') return measure(arg ?? out, cues);
  else { console.error('usage: music.mjs tempo <track> | duck <track> [--video <id>] | measure [file] [--video <id>]'); return 2; }
  return 0;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
