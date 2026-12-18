// Slice 671 A1: the ducking expression and the 8 dB rule (the ffmpeg run itself is measured by `music.mjs measure`).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { gridFilter, duckExpression, rampExpression, dropDb, loadCues, MIN_DROP_DB, onsetEnvelope, estimateTempo, fadeInFilter, FADE_IN_SECONDS, levelDb } from './music.mjs';
import { fileURLToPath } from 'node:url';
import { COMBINED, loadVideo, loadVideos, musicFile } from './videos.mjs';

// A click every `beat` seconds at 11025 Hz, the first at `first`.
function clicks(beat, first, seconds) {
  const rate = 11025;
  const samples = new Float32Array(rate * seconds);
  for (let t = first; t < seconds; t += beat) samples.fill(0.9, Math.round(t * rate), Math.round(t * rate) + 400);
  return samples;
}

test('the tempo of a click track is found, with the first beat', () => {
  const found = estimateTempo(onsetEnvelope(clicks(0.5, 0.05, 20)), 110 / 11025);
  assert.ok(Math.abs(found.bpm - 120) < 2, `bpm ${found.bpm}`);
  assert.ok(Math.abs(found.beatOffset - 0.05) < 0.03, `offset ${found.beatOffset}`);
});

test('the expression has one ramp per voice window and the -12 dB gain (0.25)', () => {
  const cues = loadCues();
  const expr = duckExpression(cues);
  assert.match(expr, /^1-0\.7488\*/);
  assert.equal((expr.match(/clip\(/g) ?? []).length, cues.voices.length);
});

test('a ramp starts before the voice and ends after it', () => {
  assert.match(rampExpression({ start: 10, end: 12 }, 0.15, 0.35), /\(t-9\.85\)\/0\.15.*\(12\.35-t\)\/0\.35/);
});

test('voice windows are inside the reel and do not overlap', () => {
  const { voices, duration } = loadCues();
  voices.forEach((v, i) => {
    assert.ok(v.start >= 0 && v.end <= duration && v.start < v.end);
    if (i > 0) assert.ok(v.start > voices[i - 1].end + 1);
  });
});

test('the drop is before minus during, and 12 dB passes the 8 dB rule', () => {
  assert.equal(dropDb(-20, -32), 12);
  assert.ok(12 >= MIN_DROP_DB);
});

test('the grid filter speeds the track up to the reel tempo and drops the lead-in before its first beat', () => {
  assert.equal(gridFilter({ speed: 1.0225, skip: 0.108 }), 'atempo=1.0225,atrim=start=0.108,asetpts=PTS-STARTPTS');
  const cues = loadCues();
  assert.ok(Math.abs(146.7 * cues.track.speed - cues.bpm) < 0.5, 'the measured tempo times the speed is the cues bpm');
});

// Slice 671 part B review fix 2: a feature video's music comes in from silence over 0.2 s (as the combined reel's quiet intro does); the combined mix has no such filter.
test('a feature video fades its music in over 0.2 s, the combined mix does not', () => {
  assert.equal(fadeInFilter(loadCues()), '');
  for (const v of loadVideos().filter((d) => d.id !== COMBINED)) {
    assert.equal(fadeInFilter(loadVideo(v.id).cues), `afade=t=in:st=0:d=${FADE_IN_SECONDS},`, v.id);
  }
  assert.equal(FADE_IN_SECONDS, 0.2);
});

test('each feature video\'s mix on disk starts quiet: the first 0.1 s are at least 6 dB below the level at 0.5 s to 1.5 s', () => {
  for (const v of loadVideos().filter((d) => d.id !== COMBINED)) {
    const file = fileURLToPath(new URL(`./${musicFile(v.id)}`, import.meta.url));
    const start = levelDb(file, 0, 0.1);
    const groove = levelDb(file, 0.5, 1.5);
    assert.ok(groove - start >= 6, `${v.id}: first 0.1 s ${start} dB, 0.5 s to 1.5 s ${groove} dB`);
  }
});
