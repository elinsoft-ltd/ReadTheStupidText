// Slice 671 A2: the scenes built from scenes.json hold only real recordings, on the scene's clock, with no clip longer than its scene.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { loadScenes, sceneComposition, sourceSeconds, timelineLines } from './build-scenes.mjs';

const scenes = loadScenes();

test('every scene has a clip and unique ids; captions are only the owner\'s own words (Decision 6)', () => {
  assert.ok(scenes.length >= 5);
  assert.equal(new Set(scenes.map((s) => s.id)).size, scenes.length);
  for (const s of scenes) assert.ok(s.clips.length >= 1, s.id);
  const caps = Object.fromEntries(scenes.map((s) => [s.id, s.captions.map((c) => c.html)]));
  assert.deepEqual(caps.shelf, []);
  assert.deepEqual(caps.lion, []);
  assert.match(caps.music[0], /Select from the list, or use your own/);
});

test('no scene zooms: the frame is never scaled and captions sit below the top 250 px', () => {
  for (const s of scenes) {
    assert.doesNotMatch(timelineLines(s), /-frame[^;]*scale/);
    const html = sceneComposition(s);
    assert.doesNotMatch(html, /\.frame[^}]*scale/);
    assert.match(html, /\.cap \{[^}]*top: 310px/);
  }
});

test('clips follow each other inside the scene and end with it', () => {
  for (const s of scenes) {
    let at = 0;
    for (const c of s.clips) {
      assert.equal(c.at, at, `${s.id} clip starts where the last ended`);
      at += c.duration;
    }
    assert.equal(at, s.duration, `${s.id} clips fill the scene`);
  }
});

test('captions are in order and inside the scene', () => {
  for (const s of scenes) {
    const times = s.captions.map((c) => c.at);
    assert.deepEqual([...times].sort((a, b) => a - b), times, s.id);
    assert.ok(times.every((t) => t >= 0 && t < s.duration), s.id);
  }
});

test('the pigs scene keeps its two captions and a 2x clip uses twice its length of footage', () => {
  const pigs = scenes.find((s) => s.id === 'pigs');
  assert.equal(pigs.captions.length, 2);
  assert.equal(sourceSeconds({ duration: 2, rate: 2 }), 4);
});

test('a built scene is a muted video in an untimed frame with a registered timeline', () => {
  for (const s of scenes) {
    const html = sceneComposition(s);
    assert.match(html, new RegExp(`window.__timelines\\["${s.id}"\\]`));
    assert.match(html, /<video [^>]*muted /);
    assert.doesNotMatch(html, /<div class="frame"[^>]*data-start/);
    assert.match(timelineLines(s), /fromTo/);
  }
});
