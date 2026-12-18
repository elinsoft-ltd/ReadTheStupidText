// Slice 671 D6: every sentence highlighted in the Jack scene is heard while it is highlighted, in the app's own clips; the picture is the saved recording's real frames held as long as the audio lasts.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadPlan, loadTiming, planRead, mixFilter, FPS } from './build-jack-read.mjs';
import { loadClips, segmentFrames } from './build-clips.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const read = (f) => JSON.parse(readFileSync(join(HERE, f), 'utf8'));
const plan = loadPlan();
const timing = loadTiming();
const timeline = read('timeline.json');
const cues = read('cues.json');
const jackScene = timeline.scenes.find((s) => s.id === 'jack');
const frames = (s) => Math.round(s * FPS);

test('planRead puts each sentence after the last, on a frame, with the pieces of one sentence in order and the holds touching', () => {
  const p = { firstStart: 1, gap: 0.3, inner: 0.1, tail: 0.5, sentences: [
    { id: 'a', rec: 1, pieces: [{ file: 'x' }] },
    { id: 'b', rec: 2, pieces: [{ file: 'y' }, { file: 'z' }] },
  ] };
  const out = planRead(p, { x: 2, y: 1, z: 1 }, 10);
  assert.equal(out.sentences[0].start, 1);
  assert.equal(out.sentences[0].end, 3);
  assert.equal(out.sentences[1].start, Math.round(3.3 * FPS) / FPS);
  assert.ok(out.sentences[1].pieces[1].start > out.sentences[1].pieces[0].end);
  assert.equal(out.sentences[0].holdEnd, out.sentences[1].start);
  assert.equal(out.sentences[1].holdEnd, 10);
  assert.equal(out.voiceEnd, out.sentences[1].end);
  assert.throws(() => planRead(p, { x: 2, y: 1, z: 1 }, 5), /ends before the last sound/);
});

test('the mix puts every piece at its second, relative to the first sentence', () => {
  const f = mixFilter([{ start: 5 }, { start: 7.25 }], 5);
  assert.match(f, /adelay=0\[a0\]/);
  assert.match(f, /adelay=2250\[a1\]/);
  assert.match(f, /amix=inputs=2:normalize=0/);
});

test('the scene has one voice, the Giant\'s sung clip alone (no narrator, no "sang Giant"), and its clip file is in the repo', () => {
  assert.deepEqual(plan.sentences.map((s) => s.id), ['s43']);
  assert.equal(plan.sentences[0].pieces.length, 1);
  assert.match(plan.sentences[0].pieces[0].file, /s43-giant\.m4a$/);
  assert.ok(existsSync(join(HERE, plan.sentences[0].pieces[0].file)));
  assert.ok(!existsSync(join(HERE, 'assets', 'audio', 'jack', 's43-narrator.m4a')) && !existsSync(join(HERE, 'assets', 'audio', 'jack', 's42-narrator.m4a')), 'no narrator clip is in the kit');
  assert.match(plan.sentences[0].text, /Fee, fi, fo, fum! Hello, hello, everyone!/);
});

test('the timing file ends inside the scene and the scene is on the timeline at the length the timing says', () => {
  assert.equal(timing.sceneSeconds, jackScene.duration);
  assert.ok(timing.sentences.at(-1).audioEnd + plan.tail <= jackScene.duration + 1e-9);
  assert.equal(timing.sentences[0].audioStart, plan.firstStart);
  timing.sentences.forEach((s, i) => {
    assert.ok(s.audioEnd > s.audioStart);
    assert.equal(s.holdFrom, s.audioStart, `${s.id}: its highlight frame comes on when its audio starts`);
    if (i > 0) assert.equal(s.audioStart, timing.sentences[i - 1].holdTo, `${s.id}: the last frame stays until this one starts`);
    if (i > 0) assert.ok(s.audioStart >= timing.sentences[i - 1].audioEnd, `${s.id} does not overlap the sentence before`);
  });
});

test('the picture: each highlight state is the saved recording frame, held from the frame its audio starts for as many frames as its hold lasts', () => {
  const clip = loadClips().clips.find((c) => c.id === 'jack');
  assert.equal(clip.duration, jackScene.duration);
  // one segment per sentence; the first one is on screen from the first frame (through the caption, with nothing else highlighted before it), the others from the frame their audio starts
  assert.equal(clip.segments.length, timing.sentences.length);
  const states = clip.segments;
  let at = 0;
  states.forEach((seg, i) => {
    const s = timing.sentences[i];
    assert.equal(seg.recording, 'jack-916');
    assert.equal(frames(seg.from), frames(plan.sentences[i].rec), `${s.id} shows the recording frame chosen for it`);
    // the first frame is on screen from frame 0 (its audio starts inside the hold); every other frame comes on exactly where its audio starts
    const shownFrom = i === 0 ? 0 : frames(s.audioStart);
    assert.equal(at, shownFrom, `${s.id}: frame ${at} is where its picture starts`);
    assert.ok(frames(s.audioStart) >= shownFrom && frames(s.audioStart) < at + segmentFrames(seg), `${s.id}: its audio starts while its frame is on screen`);
    assert.equal(at + segmentFrames(seg), frames(s.holdTo), `${s.id}: its frame stays until the next sentence starts (the last, the scene end)`);
    at += segmentFrames(seg);
  });
  assert.equal(at, frames(jackScene.duration));
});

test('the voice of cues.json is the mixed file, starts and ends at the scene second the timing says, and ducks the music (no other voice overlaps it)', () => {
  const voice = cues.voices.find((v) => v.id === 'jack-read');
  assert.ok(voice, 'jack-read is a voice');
  assert.ok(Math.abs(voice.start - (jackScene.start + timing.voiceStart)) < 0.011);
  assert.ok(Math.abs(voice.end - (jackScene.start + timing.voiceEnd)) < 0.011);
  assert.ok(voice.end <= jackScene.start + jackScene.duration);
  assert.equal(cues.voices.filter((v) => v.start < voice.end && v.end > voice.start).length, 1);
  assert.ok(!cues.voices.some((v) => v.id === 'giant'), 'the cut-off Giant clip is gone');
});

test('the mixed voice file is as long as the timing says', () => {
  const file = join(HERE, 'assets', 'audio', 'jack-read.m4a');
  assert.ok(existsSync(file));
  const r = spawnSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file], { encoding: 'utf8' });
  assert.ok(Math.abs(Number(r.stdout) - (timing.voiceEnd - timing.voiceStart)) < 0.1, `${r.stdout.trim()} s`);
});
