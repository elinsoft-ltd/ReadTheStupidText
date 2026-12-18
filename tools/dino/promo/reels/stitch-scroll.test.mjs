// Slice 671 part C review (picture finding 1): the scroll stitcher's pure parts, on a synthetic tall picture.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { estimateShift, contentRows, viewOffsets, down4, settledFrames } from './stitch-scroll.mjs';

const WIDTH = 64;
const HEIGHT = 240;
const TOP = 24;
const BOTTOM = 200;

// A tall picture of seeded noise made of blobs (so a 1/4 reduction still has detail).
function tallPicture(rows) {
  let seed = 7;
  const next = () => { seed = (seed * 1103515245 + 12345) & 0x7fffffff; return seed; };
  const t = new Uint8Array(WIDTH * rows);
  for (let by = 0; by < rows; by += 6) {
    for (let bx = 0; bx < WIDTH; bx += 6) {
      const v = next() % 256;
      for (let y = by; y < Math.min(rows, by + 6); y++) for (let x = bx; x < Math.min(WIDTH, bx + 6); x++) t[y * WIDTH + x] = v;
    }
  }
  return t;
}

// One recorded frame: fixed bars (rows < TOP and >= BOTTOM) and the tall picture seen from `offset`.
function frameAt(tall, offset, bars = 99) {
  const f = new Uint8Array(WIDTH * HEIGHT).fill(bars);
  for (let r = TOP; r < BOTTOM; r++) f.set(tall.subarray((r - TOP + offset) * WIDTH, (r - TOP + offset + 1) * WIDTH), r * WIDTH);
  return f;
}

test('the shift between two frames of a scrolling list is found exactly', () => {
  const tall = tallPicture(900);
  for (const dy of [0, 1, 37, 80, 123]) {
    assert.equal(estimateShift(frameAt(tall, 100), frameAt(tall, 100 + dy), WIDTH, HEIGHT, TOP, BOTTOM).dy, dy, `dy ${dy}`);
  }
});

test('the scrolling rows are found, the fixed bars stay out, and a clock in one last frame does not count', () => {
  const tall = tallPicture(900);
  const grays = [0, 30, 60, 90, 120].map((o) => frameAt(tall, o));
  grays[4][2 * WIDTH + 5] = 255; // one pixel of a clock changing in the last frame only
  assert.deepEqual(contentRows(grays, WIDTH, HEIGHT), { top: TOP, bottom: BOTTOM });
});

test('the window moves at one steady speed between a hold and a hold, and ends on the last row', () => {
  const { offsets, speed } = viewOffsets(3000, 8, 0.8, 1, 0.3);
  assert.equal(offsets.length, 240);
  assert.equal(offsets[0], 0);
  assert.equal(offsets.at(-1), 3000);
  assert.ok(offsets.every((v, i) => i === 0 || v >= offsets[i - 1]), 'never goes back');
  const middle = offsets.slice(60, 200).map((v, i, a) => (i ? v - a[i - 1] : 0)).slice(1);
  const step = speed / 30;
  assert.ok(middle.every((d) => Math.abs(d - step) <= 1.01), `steps ${Math.min(...middle)}-${Math.max(...middle)} against ${step.toFixed(1)}`);
  assert.throws(() => viewOffsets(3000, 1, 0.5, 0.4, 0.3), /ramps/);
});

test('frames next to a fast, coarsely encoded scroll are not settled; slow and resting ones are', () => {
  assert.deepEqual(settledFrames([0, 0.4, 0.5, 3.5, 4.1, 1.6, 0.1, 0.0]), [true, true, false, false, false, false, true, true]);
});

test('a 1/4 reduction is the mean of each 4 x 4 block', () => {
  const g = new Uint8Array(8 * 8).fill(10);
  for (let y = 0; y < 4; y++) for (let x = 0; x < 4; x++) g[y * 8 + x] = 200;
  const d = down4(g, 8, 8);
  assert.deepEqual([...d], [200, 10, 10, 10]);
});
