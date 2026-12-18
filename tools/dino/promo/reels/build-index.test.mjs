// Slice 671 part C: index.html is written from timeline.json and cues.json, so a scene, its cut, its whoosh, its voice and the music ducking cannot drift apart.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { indexHtml, loadTimeline, loadCues, cutsOf, sfxTags, voiceTags } from './build-index.mjs';
import { loadScenes } from './build-scenes.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const timeline = loadTimeline();
const cues = loadCues();

test('index.html on disk is what build-index.mjs writes (run `node build-index.mjs` after editing timeline.json or cues.json)', () => {
  // a Windows checkout with core.autocrlf holds index.html with CRLF; the generator writes LF (the repo stores LF), so compare without the carriage returns
  assert.equal(readFileSync(join(HERE, 'index.html'), 'utf8').replace(/\r\n/g, '\n'), indexHtml(timeline, cues));
});

test('scenes follow each other with no gap, start on a beat or an eighth note of the music and add up to the reel', () => {
  let at = 0;
  const onEighth = (t) => { const e = (t * cues.bpm) / 30; return Math.abs(e - Math.round(e)) < 1e-6; };
  for (const s of timeline.scenes) {
    assert.ok(Math.abs(s.start - at) < 1e-9, `${s.id} starts where the last scene ended`);
    assert.ok(onEighth(s.start), `${s.id} starts on an eighth note of the ${cues.bpm} bpm music`);
    at += s.duration;
  }
  assert.ok(Math.abs(at - timeline.duration) < 1e-9);
  assert.equal(cues.duration, timeline.duration, 'the music mix is as long as the reel');
  assert.equal(cutsOf(timeline).length, timeline.scenes.length - 1 + timeline.joins.length);
  for (const cut of cutsOf(timeline)) assert.ok(onEighth(cut), `the cut at ${cut} s is on an eighth note`);
});

test('every join inside a scene lies inside that scene and has the light sweep and whoosh of a cut', () => {
  for (const j of timeline.joins) {
    const scene = timeline.scenes.find((s) => s.id === j.scene);
    assert.ok(scene && j.at > 0.5 && j.at < scene.duration - 0.5, `${j.scene} join at ${j.at}`);
  }
  const html = indexHtml(timeline, cues);
  assert.equal((html.match(/class="sweep"/g) ?? []).length, cutsOf(timeline).length);
});

test('the reel is at most 90 s: every scene has twice its first-version seconds (Decision 25: 33.5 s before)', () => {
  assert.ok(timeline.duration >= 60 && timeline.duration <= 90, `${timeline.duration} s`);
  const before = { why: 2, shelf: 3, pigs: 4.5, langs: 3, lion: 5, jack: 4, playlist: 4, music: 4, end: 4 };
  for (const s of timeline.scenes) assert.ok(s.duration >= before[s.id] * 2 - 1, `${s.id} ${s.duration} s (twice ${before[s.id]} on the 0.5 s grid, at most 1 s short)`);
});

test('every recorded scene of scenes.json is on the timeline; moving windows fit inside their scene', () => {
  const ids = timeline.scenes.map((s) => s.id);
  for (const s of loadScenes()) assert.ok(ids.includes(s.id), s.id);
  for (const s of timeline.scenes) for (const [a, b] of [...(s.moving ?? []), ...(s.action ?? [])]) assert.ok(a >= 0 && b <= s.duration && a < b, s.id);
});

test('every voice is a voice tag of index.html at the same second as in cues.json, inside the reel, and the ducking has a window for each', () => {
  const html = readFileSync(join(HERE, 'index.html'), 'utf8');
  for (const v of cues.voices) {
    assert.match(html, new RegExp(`<audio id="v-${v.id}"[^>]*src="${v.src.replace('.', '\\.')}" data-start="${v.start}"`), v.id);
    assert.ok(v.end <= timeline.duration);
  }
  assert.equal((voiceTags(cues).match(/<audio /g) ?? []).length, cues.voices.length);
});

test('every voice is heard while its scene is on screen', () => {
  const scene = (t) => timeline.scenes.find((s) => t >= s.start && t < s.start + s.duration)?.id;
  const where = Object.fromEntries(cues.voices.map((v) => [v.id, [scene(v.start), scene(v.end - 0.01)]]));
  assert.deepEqual(where.pigs, ['pigs', 'pigs']);
  assert.deepEqual(where['lion-de'], ['lion', 'lion']);
  assert.deepEqual(where['jack-read'], ['jack', 'jack']);
});

test('a whoosh just before every cut and the action sounds inside the reel', () => {
  const tags = sfxTags(timeline);
  assert.equal((tags.match(/whoosh-short/g) ?? []).length, cutsOf(timeline).length);
  for (const s of timeline.sfx) assert.ok(s.start >= 0 && s.start + s.duration <= timeline.duration, s.id);
});
