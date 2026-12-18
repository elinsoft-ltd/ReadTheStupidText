// Slice 671 part C review (picture finding 1): a clean, steady scroll built from the REAL frames of a recorded list.
// The emulator records a scroll at about 10 frames a second, so cutting it plays as a jerk and smoothing it (minterpolate) ghosts every cover
// as a double exposure. Instead: find how far the list moved between two recorded frames, paint every frame at its place on one tall
// picture (the status and top bars and the bottom bar stay a fixed overlay), then move a window over that picture at a steady speed, 30 frames a second.
//   node stitch-scroll.mjs <recording.mp4> <out.mp4> --duration 8 [--lead 0.8] [--tail 1] [--ramp 0.3] [--mask-right 40] [--png <tall.png>]
// Exit 0 done, 2 usage or ffmpeg error. Only a list that scrolls down is handled (every real scroll of the shelf, playlists and music lists).
import { spawn, spawnSync } from 'node:child_process';
import { dirname } from 'node:path';
import { mkdirSync } from 'node:fs';
import { isEntryPoint } from '../../music/music-lib.mjs';

export const W = 1080;
export const H = 1920;
export const FPS = 30;

// Pure: the gray picture (green channel) of an rgb24 frame.
export function toGray(rgb, width, height) {
  const g = new Uint8Array(width * height);
  for (let i = 0; i < g.length; i++) g[i] = rgb[i * 3 + 1];
  return g;
}

// Pure: a gray picture reduced 4 times in each direction (mean of 4 x 4).
export function down4(gray, width, height) {
  const w = width >> 2;
  const h = height >> 2;
  const out = new Uint8Array(w * h);
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      let sum = 0;
      for (let dy = 0; dy < 4; dy++) for (let dx = 0; dx < 4; dx++) sum += gray[(y * 4 + dy) * width + x * 4 + dx];
      out[y * w + x] = sum >> 4;
    }
  }
  return out;
}

// Pure: mean absolute difference between prev rows [r + dy] and cur rows [r], r in [top, bottom - dy), sampled every colStep columns.
export function shiftCost(prev, cur, width, top, bottom, dy, colStep = 1) {
  let sum = 0;
  let count = 0;
  for (let r = top; r < bottom - dy; r++) {
    const a = (r + dy) * width;
    const b = r * width;
    for (let x = 0; x < width; x += colStep) { sum += Math.abs(prev[a + x] - cur[b + x]); count++; }
  }
  return count ? sum / count : Infinity;
}

// Pure: the dy (0 or more) with the least cost among `candidates`; ties keep the smaller shift.
export function bestShift(prev, cur, width, top, bottom, candidates, colStep = 1, minOverlap = 40) {
  let best = { dy: 0, cost: Infinity };
  for (const dy of candidates) {
    if (bottom - top - dy < minOverlap) continue;
    const cost = shiftCost(prev, cur, width, top, bottom, dy, colStep);
    if (cost < best.cost) best = { dy, cost };
  }
  return best;
}

const range = (from, to) => Array.from({ length: Math.max(0, to - from + 1) }, (_, i) => from + i);

// Pure: how far the list moved between two gray frames (content rows [top, bottom)): coarse on the 1/4 pictures, then exact on the full ones.
export function estimateShift(prev, cur, width, height, top, bottom) {
  const coarse = bestShift(down4(prev, width, height), down4(cur, width, height), width >> 2, Math.floor(top / 4), Math.floor(bottom / 4), range(0, Math.floor((bottom - top) / 4) - 10), 1, 10);
  const centre = coarse.dy * 4;
  return bestShift(prev, cur, width, top, bottom, range(Math.max(0, centre - 6), centre + 6), 2);
}

// Pure: the rows that are never the same as the first frame's in at least `votes` frames: [top, bottom) is the scrolling part,
// the rows above and below stay a fixed overlay. (A clock changing in the last frame is not enough votes.)
export function contentRows(grays, width, height, votes = Math.max(3, Math.ceil(grays.length * 0.1))) {
  const first = grays[0];
  const hits = new Int32Array(height);
  for (let i = 1; i < grays.length; i++) {
    for (let r = 0; r < height; r++) {
      let sum = 0;
      for (let x = 0; x < width; x += 2) sum += Math.abs(grays[i][r * width + x] - first[r * width + x]);
      if (sum / (width / 2) > 1.5) hits[r]++;
    }
  }
  let top = 0;
  while (top < height && hits[top] < votes) top++;
  let bottom = height;
  while (bottom > top && hits[bottom - 1] < votes) bottom--;
  return { top, bottom };
}

// Pure: the window's top row in the tall picture for each output frame: hold `lead` s, move at one steady speed (with a short ramp
// at each end so it starts and stops softly), hold `tail` s. Rounded to whole rows.
export function viewOffsets(total, duration, lead, tail, ramp, fps = FPS) {
  const frames = Math.round(duration * fps);
  const moveTime = duration - lead - tail;
  if (moveTime <= 2 * ramp) throw new Error('the scroll time is shorter than its two ramps');
  const speed = total / (moveTime - ramp);
  const out = [];
  for (let i = 0; i < frames; i++) {
    const t = Math.min(Math.max(i / fps - lead, 0), moveTime);
    let y;
    if (t < ramp) y = (speed * t * t) / (2 * ramp);
    else if (t <= moveTime - ramp) y = (speed * ramp) / 2 + speed * (t - ramp);
    else { const r = moveTime - t; y = total - (speed * r * r) / (2 * ramp); }
    out.push(Math.round(Math.min(total, Math.max(0, y))));
  }
  return { offsets: out, speed };
}

function frameStream(file) {
  const child = spawn('ffmpeg', ['-hide_banner', '-v', 'fatal', '-i', file, '-fps_mode', 'passthrough', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], { stdio: ['ignore', 'pipe', 'inherit'] });
  return child;
}

// Calls onFrame(rgbBuffer, index) for every recorded frame, in order.
async function eachFrame(file, onFrame) {
  const size = W * H * 3;
  const child = frameStream(file);
  let pending = Buffer.alloc(0);
  let index = 0;
  for await (const chunk of child.stdout) {
    pending = pending.length ? Buffer.concat([pending, chunk]) : chunk;
    while (pending.length >= size) {
      onFrame(pending.subarray(0, size), index++);
      pending = pending.subarray(size);
    }
  }
  return index;
}

// The shifts of every recorded frame against the one before it, and the rows that scroll.
async function analyse(file) {
  const grays = [];
  await eachFrame(file, (rgb) => grays.push(toGray(rgb, W, H)));
  const { top, bottom } = contentRows(grays, W, H);
  const shifts = [0];
  const costs = [0];
  for (let i = 1; i < grays.length; i++) {
    const s = estimateShift(grays[i - 1], grays[i], W, H, top, bottom);
    shifts.push(s.dy);
    costs.push(s.cost);
  }
  return { top, bottom, shifts, costs, count: grays.length };
}

export const EDGE_ROWS = 24;
export const RESTING_COST = 0.15; // a list at rest for a moment: the best frames of all
export const SETTLED_COST = 1.2; // two frames that differ by less than this (mean gray, after the shift) are both sharp: the recorder's encoder blurs a fast scroll

// Pure: which frames are sharp: those that match both neighbours (after their shifts) closely. A fast scroll is encoded coarsely and must not overwrite a sharp frame.
export function settledFrames(costs, limit = SETTLED_COST) {
  return costs.map((c, i) => c < limit && (i + 1 >= costs.length || costs[i + 1] < limit));
}

// The tall picture: every recorded frame's scrolling rows painted at their place. A sharp frame (settledFrames) is painted over a blurred one,
// never the other way round, so each row of the picture comes from the sharpest frame that shows it.
async function paint(file, { top, bottom, shifts, costs }) {
  const content = bottom - top;
  const total = shifts.reduce((a, b) => a + b, 0);
  const tall = Buffer.alloc(W * (content + total) * 3);
  const tier = new Uint8Array(content + total);
  const settled = settledFrames(costs);
  const resting = settledFrames(costs, RESTING_COST);
  let at = 0;
  let first = null;
  await eachFrame(file, (rgb, i) => {
    at += shifts[i];
    if (i === 0) first = Buffer.from(rgb);
    const mine = resting[i] ? 3 : settled[i] ? 2 : 1;
    // The rows next to the fixed bars fade under them (a scrim): they are taken from a frame only where that frame is the first or the last.
    const start = i === 0 ? 0 : EDGE_ROWS;
    const end = i === shifts.length - 1 ? content : content - EDGE_ROWS;
    let from = start;
    while (from < end) {
      if (tier[at + from] > mine) { from++; continue; }
      let to = from;
      while (to < end && tier[at + to] <= mine) { tier[at + to] = mine; to++; }
      rgb.copy(tall, (at + from) * W * 3, (top + from) * W * 3, (top + to) * W * 3);
      from = to;
    }
  });
  const gaps = tier.reduce((n, t) => n + (t === 0 ? 1 : 0), 0);
  const blurred = tier.reduce((n, t) => n + (t === 1 ? 1 : 0), 0);
  console.log(`rows of the tall picture: ${tier.length}, never seen ${gaps}, only from a blurred frame ${blurred}`);
  return { tall, first, total, content };
}

export const BAR_DARKEN = 0.7; // Android's scroll bar is a translucent dark bar: it multiplies what is under it by about 0.7

// Pure: the rows (of an rgb24 picture `width` wide) where a dark scroll bar covers the band [x0, x1]: the left edge of the band is about 0.7 times
// as bright as the pixels left of it, over a run of at least `minRun` rows (gaps up to 6 rows are bridged).
export function scrollBarRows(rgb, width, rows, x0, minRun = 20) {
  const lum = (y, x) => { const o = (y * width + x) * 3; return rgb[o] + rgb[o + 1] + rgb[o + 2]; };
  const hit = new Uint8Array(rows);
  for (let y = 0; y < rows; y++) {
    const inside = lum(y, x0) + lum(y, x0 + 1);
    const outside = lum(y, x0 - 2) + lum(y, x0 - 1);
    const ratio = outside ? inside / outside : 1;
    hit[y] = ratio > BAR_DARKEN - 0.1 && ratio < BAR_DARKEN + 0.1 ? 1 : 0;
  }
  const marked = new Uint8Array(rows);
  let y = 0;
  while (y < rows) {
    if (!hit[y]) { y++; continue; }
    let end = y;
    let gap = 0;
    for (let k = y; k < rows && gap <= 6; k++) { if (hit[k]) { end = k; gap = 0; } else gap++; }
    if (end - y + 1 >= minRun) marked.fill(1, y, end + 1);
    y = end + 1;
  }
  return marked;
}

// Takes the dark scroll bar out of the tall picture: the band [x0, x1] is divided by BAR_DARKEN on the rows scrollBarRows finds.
function removeScrollBar(tall, width, rows, x0, x1) {
  const marked = scrollBarRows(tall, width, rows, x0);
  let count = 0;
  for (let y = 0; y < rows; y++) {
    if (!marked[y]) continue;
    count++;
    for (let x = x0; x <= x1; x++) for (let c = 0; c < 3; c++) { const p = (y * width + x) * 3 + c; tall[p] = Math.min(255, Math.round(tall[p] / BAR_DARKEN)); }
  }
  console.log(`scroll bar taken out of ${count} rows`);
}

// A band of the tall picture's right edge (the scroll bar shown while a list moves) filled with the page's own colour, read from `sample` (x, y in the tall picture).
function maskRight(tall, width, rows, bandWidth, sampleX, sampleY) {
  const o = (sampleY * width + sampleX) * 3;
  const [r, g, b] = [tall[o], tall[o + 1], tall[o + 2]];
  for (let y = 0; y < rows; y++) {
    for (let x = width - bandWidth; x < width; x++) { const p = (y * width + x) * 3; tall[p] = r; tall[p + 1] = g; tall[p + 2] = b; }
  }
}

async function render(out, { tall, first, total, content }, { top, bottom }, { duration, lead, tail, ramp }) {
  mkdirSync(dirname(out), { recursive: true });
  const { offsets, speed } = viewOffsets(total, duration, lead, tail, ramp);
  const enc = spawn('ffmpeg', ['-hide_banner', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${H}`, '-r', String(FPS), '-i', '-', '-c:v', 'libx264', '-crf', '16', '-pix_fmt', 'yuv420p', '-an', out], { stdio: ['pipe', 'inherit', 'inherit'] });
  const done = new Promise((resolve) => enc.on('close', resolve));
  const frame = Buffer.from(first);
  for (const y of offsets) {
    tall.copy(frame, top * W * 3, y * W * 3, (y + content) * W * 3);
    if (!enc.stdin.write(Buffer.from(frame))) await new Promise((r) => enc.stdin.once('drain', r));
  }
  enc.stdin.end();
  const code = await done;
  if (code !== 0) throw new Error(`ffmpeg could not write ${out}`);
  return { speed, frames: offsets.length };
}

function flag(argv, name, fallback) {
  const i = argv.indexOf(name);
  return i >= 0 ? Number(argv[i + 1]) : fallback;
}

async function main(argv) {
  const [file, out] = argv;
  if (!file || !out || !argv.includes('--duration')) { console.error('usage: stitch-scroll.mjs <recording.mp4> <out.mp4> --duration S [--lead S] [--tail S] [--ramp S] [--scroll-bar 1026-1037] [--mask-right PX] [--png tall.png]'); return 2; }
  const rows = await analyse(file);
  const picture = await paint(file, rows);
  const mask = flag(argv, '--mask-right', 0);
  if (mask) maskRight(picture.tall, W, picture.content + picture.total, mask, W - mask - 2, 4);
  const barAt = argv.indexOf('--scroll-bar');
  if (barAt >= 0) { const [x0, x1] = argv[barAt + 1].split('-').map(Number); removeScrollBar(picture.tall, W, picture.content + picture.total, x0, x1); }
  console.log(`${rows.count} recorded frames, scrolling rows ${rows.top}-${rows.bottom}, ${picture.total} px of list in all`);
  const pngAt = argv.indexOf('--png');
  if (pngAt >= 0) {
    const r = spawnSync('ffmpeg', ['-hide_banner', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${W}x${picture.content + picture.total}`, '-i', '-', argv[pngAt + 1]], { input: picture.tall, maxBuffer: 1 << 28 });
    if (r.status !== 0) throw new Error(`ffmpeg could not write the picture: ${r.stderr}`);
  }
  const r = await render(out, picture, rows, { duration: flag(argv, '--duration'), lead: flag(argv, '--lead', 0.8), tail: flag(argv, '--tail', 1), ramp: flag(argv, '--ramp', 0.3) });
  console.log(`${out}: ${r.frames} frames, ${Math.round(r.speed)} px/s`);
  return 0;
}

if (isEntryPoint(import.meta.url)) main(process.argv.slice(2)).then((c) => { process.exitCode = c; }, (e) => { console.error(e.message); process.exitCode = 2; });
