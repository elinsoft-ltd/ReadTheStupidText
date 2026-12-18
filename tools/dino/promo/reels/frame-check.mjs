// Slice 671 part C4: the frame check. A scroll that "blinks" is found here, not by eye:
//   node frame-check.mjs recording <file.mp4> [--moving 0.7-5.0,...] [--action 2-6,...]   a recording (or a trimmed clip): blank frames, blinks, repeated frames, a frozen action
//   node frame-check.mjs video <file.mp4> [--timeline timeline.json | --video <id>]     the rendered reel (or a feature video of videos.json): the same, scene window by scene window
// Exit 0 when clean, 1 when a rule below is broken, 2 on a usage or ffmpeg error.
// Rules: no blank frame (one flat colour or black); no blink (one frame unlike both neighbours that are like each other);
// in a moving window at most MAX_REPEAT_SHARE of the frames repeat the one before and no run of repeats is longer than MAX_RUN_SECONDS.
// An action window (a highlight, a tap) may change only a few pixels but is never frozen for more than MAX_ACTION_HOLD_SECONDS.
// A hold (a page held on purpose) may repeat as much as it likes: only blank frames and blinks count there; a window past the end of the file always fails.
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';
import { loadVideo } from './videos.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const FPS = 30;
export const WIDTH = 54;
export const HEIGHT = 96;
export const FRAME_BYTES = WIDTH * HEIGHT;
export const SAME = 0.6; // mean absolute difference (0-255) under which two frames count as the same picture
export const BIG = 8; // ... over which two frames are clearly different pictures
export const MAX_REPEAT_SHARE = 0.15;
export const MAX_RUN_SECONDS = 0.35;
// An `action` window (a highlight moving word by word, a tap, a tick) changes only a few pixels, so it is judged on a finer
// difference (ACTION_SAME) and may hold one picture for at most MAX_ACTION_HOLD_SECONDS before the frame is called frozen.
export const ACTION_SAME = 0.04;
export const MAX_ACTION_HOLD_SECONDS = 1.6;
export const MIN_WINDOW_FRAMES = 2;
const FLAT_STDDEV = 4;
const DARK_MEAN = 10;

export const frameAt = (frames, i) => frames.subarray(i * FRAME_BYTES, (i + 1) * FRAME_BYTES);
export const frameCount = (frames) => Math.floor(frames.length / FRAME_BYTES);

// Mean absolute difference of two gray frames.
export function meanDiff(a, b) {
  let sum = 0;
  for (let i = 0; i < a.length; i++) sum += Math.abs(a[i] - b[i]);
  return sum / a.length;
}

// Pure: diffs[i] is the difference between frame i and frame i+1.
export function consecutiveDiffs(frames) {
  const out = [];
  for (let i = 0; i + 1 < frameCount(frames); i++) out.push(meanDiff(frameAt(frames, i), frameAt(frames, i + 1)));
  return out;
}

// Pure: a frame of one flat colour, or black (mean and spread of its gray values).
export function isBlank(frame) {
  let sum = 0;
  for (const v of frame) sum += v;
  const mean = sum / frame.length;
  let sq = 0;
  for (const v of frame) sq += (v - mean) ** 2;
  return Math.sqrt(sq / frame.length) < FLAT_STDDEV || mean < DARK_MEAN;
}

// Pure: indices of the frames that are blank.
export function blankFrames(frames, from = 0, to = frameCount(frames)) {
  const out = [];
  for (let i = from; i < to; i++) if (isBlank(frameAt(frames, i))) out.push(i);
  return out;
}

// Pure: indices of a blink: a flash of one frame, or of two frames that are alike, that differs a lot from the frame before
// and the frame after while those two are alike. The index is the first frame of the flash.
export function blinkFrames(frames, from = 0, to = frameCount(frames)) {
  const out = [];
  const last = frameCount(frames);
  for (let i = Math.max(1, from); i < Math.min(to, last - 1); i++) {
    const prev = frameAt(frames, i - 1);
    const here = frameAt(frames, i);
    const next = frameAt(frames, i + 1);
    if (meanDiff(prev, here) > BIG && meanDiff(here, next) > BIG && meanDiff(prev, next) < BIG / 2) { out.push(i); continue; }
    if (i + 2 < last) {
      const after = frameAt(frames, i + 2);
      if (meanDiff(prev, here) > BIG && meanDiff(here, next) < BIG / 2 && meanDiff(next, after) > BIG && meanDiff(prev, after) < BIG / 2) out.push(i);
    }
  }
  return out;
}

// Pure: of the diffs in [from, to), the share that repeat the previous frame (under `same`) and the longest run of repeats (in frames).
export function repeatStats(diffs, from = 0, to = diffs.length, same = SAME) {
  let repeats = 0;
  let run = 0;
  let longest = 0;
  const count = Math.max(0, Math.min(to, diffs.length) - from);
  for (let i = from; i < Math.min(to, diffs.length); i++) {
    if (diffs[i] < same) { repeats++; run++; longest = Math.max(longest, run); } else run = 0;
  }
  return { share: count ? repeats / count : 0, longestRun: longest, frames: count };
}

// Pure: the problems of one window [startSec, endSec) of a frame buffer; `moving` windows also obey the repeat rules.
export function checkWindow(frames, diffs, window) {
  const from = Math.round(window.start * FPS);
  const wanted = Math.round(window.end * FPS);
  const to = Math.min(wanted, frameCount(frames));
  const problems = [];
  // A window the file does not reach is a fault (a cut or interrupted render), never an empty "ok".
  if (wanted - to > 1) problems.push(`the file ends at ${(frameCount(frames) / FPS).toFixed(2)} s, ${((wanted - to) / FPS).toFixed(2)} s before this window ends`);
  else if (to - from < MIN_WINDOW_FRAMES) problems.push(`the window holds ${Math.max(0, to - from)} frame(s), too few to check`);
  for (const i of blankFrames(frames, from, to)) problems.push(`blank frame at ${(i / FPS).toFixed(2)} s`);
  for (const i of blinkFrames(frames, from, to)) problems.push(`blink (one or two frames unlike both neighbours) at ${(i / FPS).toFixed(2)} s`);
  const stats = repeatStats(diffs, from, to - 1);
  if (window.moving) {
    if (stats.share > MAX_REPEAT_SHARE) problems.push(`${Math.round(stats.share * 100)}% of the frames repeat the one before (limit ${MAX_REPEAT_SHARE * 100}%)`);
    if (stats.longestRun / FPS > MAX_RUN_SECONDS) problems.push(`a run of ${stats.longestRun} repeated frames (${(stats.longestRun / FPS).toFixed(2)} s, limit ${MAX_RUN_SECONDS} s)`);
  }
  if (window.action) {
    const fine = repeatStats(diffs, from, to - 1, ACTION_SAME);
    if (fine.longestRun / FPS > MAX_ACTION_HOLD_SECONDS) problems.push(`frozen where an action is expected: ${(fine.longestRun / FPS).toFixed(2)} s with no change (limit ${MAX_ACTION_HOLD_SECONDS} s)`);
  }
  return { name: window.name, start: window.start, end: window.end, moving: Boolean(window.moving), action: Boolean(window.action), share: stats.share, longestRun: stats.longestRun, problems };
}

// Pure: "0.7-5.0,6-7" -> [{start, end}].
export function parseMoving(text) {
  if (!text) return [];
  return text.split(',').map((part) => {
    const [start, end] = part.split('-').map(Number);
    if (!Number.isFinite(start) || !Number.isFinite(end) || end <= start) throw new Error(`bad moving window "${part}"`);
    return { start, end };
  });
}

// Pure: the windows of the rendered reel from timeline.json. Every scene must say what its picture does, on the scene's own clock:
// `moving` [[from, to]] a scroll (smooth frames demanded), `action` [[from, to]] a highlight, tap or tick (never frozen),
// `hold: true` a page held on purpose for the whole scene. The seconds of a scene outside its windows are deliberate holds (named "<id> hold").
export function timelineWindows(timeline) {
  const out = [];
  for (const scene of timeline.scenes) {
    const marked = [
      ...(scene.moving ?? []).map(([start, end]) => ({ start, end, moving: true, kind: 'moving' })),
      ...(scene.action ?? []).map(([start, end]) => ({ start, end, action: true, kind: 'action' })),
    ].sort((a, b) => a.start - b.start);
    if (!marked.length && !scene.hold) throw new Error(`scene "${scene.id}" declares no moving or action window and is not a hold: say what its picture does in timeline.json`);
    let at = 0;
    for (const m of marked) {
      if (m.start < at) throw new Error(`scene "${scene.id}": windows overlap at ${m.start} s`);
      if (m.start > at) out.push({ name: `${scene.id} hold`, start: scene.start + at, end: scene.start + m.start });
      out.push({ name: `${scene.id} ${m.kind}`, start: scene.start + m.start, end: scene.start + m.end, moving: m.moving, action: m.action });
      at = m.end;
    }
    if (at < scene.duration) out.push({ name: `${scene.id} hold`, start: scene.start + at, end: scene.start + scene.duration });
  }
  return out;
}

// The clip decoded to gray 54 x 96 frames at 30 per second (a constant rate, so a repeat in the source shows as a repeat here).
export function readFrames(file) {
  const r = spawnSync('ffmpeg', ['-hide_banner', '-v', 'error', '-i', file, '-vf', `fps=${FPS},scale=${WIDTH}:${HEIGHT}:flags=area,format=gray`, '-f', 'rawvideo', '-'], { maxBuffer: 1 << 30 });
  if (r.status !== 0) throw new Error(`ffmpeg could not read ${file}: ${r.stderr}`);
  return new Uint8Array(r.stdout.buffer, r.stdout.byteOffset, r.stdout.length);
}

export function checkFile(file, windows) {
  const frames = readFrames(file);
  const diffs = consecutiveDiffs(frames);
  const seconds = frameCount(frames) / FPS;
  const list = windows ?? [{ name: 'whole file', start: 0, end: seconds }];
  return { seconds, results: list.map((w) => checkWindow(frames, diffs, w)) };
}

function report({ seconds, results }) {
  let bad = 0;
  for (const r of results) {
    const state = r.problems.length ? 'FAIL' : 'ok';
    console.log(`${state} ${r.name} ${r.start.toFixed(2)}-${r.end.toFixed(2)} s${r.moving ? ' (moving)' : ''}${r.action ? ' (action)' : ''}: repeated ${Math.round(r.share * 100)}%, longest run ${r.longestRun} frames`);
    for (const p of r.problems) { console.log(`   ${p}`); bad++; }
  }
  console.log(`${seconds.toFixed(2)} s checked, ${bad} problem(s)`);
  return bad === 0 ? 0 : 1;
}

function main(argv) {
  const [cmd, file, ...rest] = argv;
  const opt = (name) => { const i = rest.indexOf(name); return i >= 0 ? rest[i + 1] : undefined; };
  if (cmd === 'recording' && file) {
    const marked = [...parseMoving(opt('--moving')).map((w) => ({ ...w, name: 'moving', moving: true })), ...parseMoving(opt('--action')).map((w) => ({ ...w, name: 'action', action: true }))].sort((a, b) => a.start - b.start);
    const first = checkFile(file, null);
    if (!marked.length) return report(first);
    const windows = [];
    let at = 0;
    for (const m of marked) {
      if (m.start > at) windows.push({ name: 'hold', start: at, end: m.start });
      windows.push(m);
      at = m.end;
    }
    if (at < first.seconds) windows.push({ name: 'hold', start: at, end: first.seconds });
    return report(checkFile(file, windows));
  }
  if (cmd === 'video' && file) {
    const video = opt('--video'); // a feature video of videos.json: its timeline is derived from the combined reel's
    const timeline = video ? loadVideo(video).timeline : JSON.parse(readFileSync(opt('--timeline') ?? join(HERE, 'timeline.json'), 'utf8'));
    return report(checkFile(file, timelineWindows(timeline)));
  }
  console.error('usage: frame-check.mjs recording <file> [--moving a-b,...] [--action a-b,...] | video <file> [--timeline timeline.json | --video <id>]');
  return 2;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
