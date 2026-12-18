// Slice 671 part C4: the frame check on synthetic gray frames (the ffmpeg reader is exercised by the CLI run on the real files).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { FRAME_BYTES, FPS, meanDiff, consecutiveDiffs, isBlank, blankFrames, blinkFrames, repeatStats, checkWindow, parseMoving, timelineWindows } from './frame-check.mjs';

// A frame with a diagonal ramp, shifted by `shift`, so two shifts differ and equal shifts are the same picture.
function picture(shift) {
  const f = new Uint8Array(FRAME_BYTES);
  for (let i = 0; i < f.length; i++) f[i] = (i * 3 + shift * 40) % 200 + 20;
  return f;
}
const flat = (v) => new Uint8Array(FRAME_BYTES).fill(v);
const join = (list) => { const out = new Uint8Array(list.length * FRAME_BYTES); list.forEach((f, i) => out.set(f, i * FRAME_BYTES)); return out; };
const framesOf = (shifts) => join(shifts.map(picture));

test('the same picture is no difference, a shifted one is', () => {
  assert.equal(meanDiff(picture(1), picture(1)), 0);
  assert.ok(meanDiff(picture(1), picture(2)) > 8);
});

test('a flat or black frame is blank, a picture is not', () => {
  assert.ok(isBlank(flat(120)));
  assert.ok(isBlank(flat(0)));
  assert.ok(!isBlank(picture(1)));
});

test('blank frames are listed by index', () => {
  const frames = join([picture(1), flat(0), picture(2)]);
  assert.deepEqual(blankFrames(frames), [1]);
});

test('a single odd frame between two alike ones is a blink; a cut is not', () => {
  assert.deepEqual(blinkFrames(join([picture(1), picture(1), picture(3), picture(1), picture(1)])), [2]);
  assert.deepEqual(blinkFrames(framesOf([1, 1, 1, 2, 2, 2])), []);
});

test('repeat share and the longest run count frames equal to the one before', () => {
  const diffs = consecutiveDiffs(framesOf([1, 1, 1, 1, 2, 3, 3]));
  const stats = repeatStats(diffs);
  assert.equal(diffs.length, 6);
  assert.equal(stats.longestRun, 3);
  assert.equal(stats.share, 4 / 6);
});

test('a moving window fails on many repeats, a still window does not', () => {
  const shifts = [...Array(30).keys()].map((i) => Math.floor(i / 6)); // a new picture every 6 frames: the jerk of the old shelf clip
  const frames = framesOf(shifts);
  const diffs = consecutiveDiffs(frames);
  const moving = checkWindow(frames, diffs, { name: 'shelf', start: 0, end: 1, moving: true });
  assert.ok(moving.problems.some((p) => /repeat the one before/.test(p)), moving.problems.join('; '));
  const still = checkWindow(frames, diffs, { name: 'page', start: 0, end: 1 });
  assert.deepEqual(still.problems, []);
});

test('a smooth moving window passes', () => {
  const frames = framesOf([...Array(30).keys()]);
  const result = checkWindow(frames, consecutiveDiffs(frames), { name: 'smooth', start: 0, end: 1, moving: true });
  assert.deepEqual(result.problems, []);
});

test('a window reports a blank frame and a blink with their times', () => {
  const frames = join([picture(1), picture(1), flat(0), picture(1), picture(1), picture(4), picture(1), picture(1)]);
  const result = checkWindow(frames, consecutiveDiffs(frames), { name: 'x', start: 0, end: 8 / FPS });
  assert.ok(result.problems.some((p) => /blank frame at 0\.07/.test(p)), result.problems.join('; '));
  assert.ok(result.problems.some((p) => /blink .* at 0\.17/.test(p)), result.problems.join('; '));
});

test('moving windows parse and a bad one throws', () => {
  assert.deepEqual(parseMoving('0.7-5.0,6-7'), [{ start: 0.7, end: 5 }, { start: 6, end: 7 }]);
  assert.deepEqual(parseMoving(undefined), []);
  assert.throws(() => parseMoving('5-2'));
});

test('timeline windows follow the scene starts and split a scene at its moving and action windows', () => {
  const windows = timelineWindows({ scenes: [{ id: 'a', start: 0, duration: 4, hold: true }, { id: 'shelf', start: 4, duration: 6, moving: [[0.5, 5]] }, { id: 'lion', start: 10, duration: 5, action: [[1, 3]] }] });
  assert.deepEqual(windows.map((w) => [w.name, w.start, w.end, Boolean(w.moving), Boolean(w.action)]), [
    ['a hold', 0, 4, false, false],
    ['shelf hold', 4, 4.5, false, false],
    ['shelf moving', 4.5, 9, true, false],
    ['shelf hold', 9, 10, false, false],
    ['lion hold', 10, 11, false, false],
    ['lion action', 11, 13, false, true],
    ['lion hold', 13, 15, false, false],
  ]);
});

// Review fixes (part C review, findings 3 and 4).
test('a scene that declares neither a moving or action window nor a hold is refused', () => {
  assert.throws(() => timelineWindows({ scenes: [{ id: 'lion', start: 0, duration: 4 }] }), /declares no moving or action window/);
  assert.throws(() => timelineWindows({ scenes: [{ id: 'x', start: 0, duration: 4, moving: [[0, 2]], action: [[1, 3]] }] }), /overlap/);
});

test('the saved timeline.json declares what every scene does', async () => {
  const { readFileSync } = await import('node:fs');
  const timeline = JSON.parse(readFileSync(new URL('./timeline.json', import.meta.url), 'utf8'));
  assert.ok(timelineWindows(timeline).length >= timeline.scenes.length);
});

test('an action window that stays frozen fails, one whose small change keeps coming passes', () => {
  // a small patch (a highlight) that moves every 0.5 s: below the repeat limit of a scroll, above the frozen limit of an action
  const withPatch = (n) => { const f = picture(1); for (let i = 0; i < 60; i++) f[(n * 70 + i) % f.length] = 255; return f; };
  const moving = join([...Array(90).keys()].map((i) => withPatch(Math.floor(i / 15))));
  const frozen = join([...Array(90).keys()].map(() => withPatch(0)));
  const ok = checkWindow(moving, consecutiveDiffs(moving), { name: 'lion action', start: 0, end: 3, action: true });
  assert.deepEqual(ok.problems, []);
  const bad = checkWindow(frozen, consecutiveDiffs(frozen), { name: 'lion action', start: 0, end: 3, action: true });
  assert.ok(bad.problems.some((p) => /frozen where an action is expected/.test(p)), bad.problems.join('; '));
  const hold = checkWindow(frozen, consecutiveDiffs(frozen), { name: 'lion hold', start: 0, end: 3 });
  assert.deepEqual(hold.problems, []);
});

test('a two-frame flash is a blink too', () => {
  assert.deepEqual(blinkFrames(join([picture(1), picture(1), picture(3), picture(3), picture(1), picture(1)])), [2]);
});

test('a window past the end of the file, or a file shorter than its timeline, fails', () => {
  const frames = framesOf([...Array(30).keys()]); // one second
  const diffs = consecutiveDiffs(frames);
  const past = checkWindow(frames, diffs, { name: 'end', start: 2, end: 4 });
  assert.ok(past.problems.some((p) => /file ends at 1\.00 s/.test(p)), past.problems.join('; '));
  const straddle = checkWindow(frames, diffs, { name: 'end', start: 0.5, end: 3 });
  assert.ok(straddle.problems.some((p) => /file ends/.test(p)));
  const fits = checkWindow(frames, diffs, { name: 'end', start: 0, end: 1 });
  assert.deepEqual(fits.problems, []);
  const tiny = checkWindow(frames, diffs, { name: 'end', start: 1 - 1 / FPS, end: 1 });
  assert.ok(tiny.problems.some((p) => /too few/.test(p)));
});
