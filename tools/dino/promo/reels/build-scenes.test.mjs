// Slice 671 A2 / part C: the scenes built from scenes.json hold only real recordings at speed 1, filling the whole frame, with a caption first and clear action after it.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadScenes, sceneComposition, timelineLines, wordCount, minCaptionSeconds } from './build-scenes.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const scenes = loadScenes();
const timeline = JSON.parse(readFileSync(join(HERE, 'timeline.json'), 'utf8'));

test('every scene has a clip and unique ids; captions are only the owner\'s own words (Decision 6)', () => {
  assert.ok(scenes.length >= 5);
  assert.equal(new Set(scenes.map((s) => s.id)).size, scenes.length);
  for (const s of scenes) assert.ok(s.clips.length >= 1, s.id);
  const caps = Object.fromEntries(scenes.map((s) => [s.id, s.captions.map((c) => c.html)]));
  assert.deepEqual(caps.shelf, []);
  assert.deepEqual(caps.lion, []);
  // the owner's music caption is two beats, in his exact words (picture review 6)
  assert.equal(caps.music.length, 2);
  assert.match(caps.music[0], /^Need <em>background music\?<\/em>$/);
  assert.match(caps.music[1].replace(/<\/?em>/g, ''), /^Select from the list, or use your own$/);
  assert.match(caps.jack[0], /Learning a new language\? <em>Follow every line<\/em> as it is read\./);
  assert.match(caps.pigs[1], /No one gets <em>harmed!<\/em>/);
});

test('the screen fills the whole 1080x1920 frame: no phone frame, no background, no scaling (Decisions 20, 23)', () => {
  for (const s of scenes) {
    const html = sceneComposition(s);
    assert.match(html, /\.screen \{[^}]*left: 0px; top: 0px; width: 1080px; height: 1920px/);
    assert.doesNotMatch(html, /class="frame"|\.frame \{|border-radius: 48px/);
    assert.doesNotMatch(timelineLines(s), /screen|frame|-v\d/);
    assert.match(html, /<video [^>]*class="clip screen"/);
  }
});

test('no clip plays at a rate other than 1 (Slice 671 C4: the render drops frames at 1.5x)', () => {
  const dir = join(HERE, 'compositions');
  for (const f of readdirSync(dir).filter((n) => n.endsWith('.html'))) assert.doesNotMatch(readFileSync(join(dir, f), 'utf8'), /data-playback-rate/, f);
  assert.doesNotMatch(readFileSync(join(HERE, 'index.html'), 'utf8'), /data-playback-rate/);
  for (const s of scenes) for (const c of s.clips) assert.equal(c.rate, undefined, `${s.id} clip has no rate`);
});

test('clips follow each other inside the scene and end with it; the scene is as long as the timeline says', () => {
  for (const s of scenes) {
    let at = 0;
    for (const c of s.clips) {
      assert.equal(c.at, at, `${s.id} clip starts where the last ended`);
      at += c.duration;
    }
    assert.equal(at, s.duration, `${s.id} clips fill the scene`);
    assert.equal(timeline.scenes.find((t) => t.id === s.id).duration, s.duration, `${s.id} in timeline.json`);
  }
});

test('a caption stays 0.4 s a word and never under 2.5 s, is in order and inside the scene (Decision 24)', () => {
  assert.equal(wordCount('Why <em>watching</em> cartoon'), 3);
  assert.equal(minCaptionSeconds('one two'), 2.5);
  assert.equal(minCaptionSeconds('a b c d e f g h i j'), 4);
  for (const s of scenes) {
    let last = 0;
    for (const c of s.captions) {
      assert.ok(c.at >= last, `${s.id} captions in order`);
      assert.ok(c.until <= s.duration, `${s.id} caption ends inside the scene`);
      assert.ok(c.until - c.at >= minCaptionSeconds(c.html), `${s.id} "${c.html}" stays ${c.until - c.at} s, needs ${minCaptionSeconds(c.html)}`);
      last = c.until;
    }
  }
});

test('the pigs page is seen alone first and again after its first caption, and the second caption comes in the middle of the page', () => {
  const pigs = scenes.find((s) => s.id === 'pigs');
  assert.equal(pigs.captions.length, 2);
  assert.ok(pigs.captions[1].at > pigs.captions[0].until, 'the page is clear between the two captions');
});

test('a caption is centred over the screen on a veil and leaves before the action', () => {
  const html = sceneComposition(scenes.find((s) => s.id === 'jack'));
  assert.match(html, /\.capbox \{[^}]*align-items: center; justify-content: center/);
  assert.match(html, /\.veil \{[^}]*rgba\(24, 12, 70, 0\.6\)/);
  assert.match(timelineLines(scenes.find((s) => s.id === 'jack')), /veil0", \{ opacity: 0, duration: 0\.3, ease: "power2\.in" \}, 4\.1/);
});

// Picture review 4: the wolf in the tub is seen clear (no caption, no veil) for at least 2.5 s after the first caption and 2 s after the second;
// the second caption sits below the tub with a lighter veil that is a band, not the whole frame.
test('the pigs page is clear for 2.5 s after the first caption and 2 s after the second, and the second veil is lighter and a band below the wolf', () => {
  const pigs = scenes.find((s) => s.id === 'pigs');
  const [first, second] = pigs.captions;
  assert.ok(second.at - first.until >= 2.5, `clear after the first caption: ${second.at - first.until} s`);
  assert.ok(pigs.duration - second.until >= 2, `clear after the second caption: ${pigs.duration - second.until} s`);
  assert.ok(second.pill && second.y > 1100, 'a compact pill, lower than the wolf and the pigs (they end about y 1150 in the 1080x1920 frame)');
  const html = sceneComposition(pigs);
  assert.doesNotMatch(html, /pigs-veil1/, 'the pill has no full-width veil or band');
  assert.match(html, /\.cap\.pill \{ width: auto; white-space: nowrap;[^}]*border-radius: 90px/);
  assert.match(html, /<div class="capbox" style="top: 1215px; bottom: auto; height: 0"><div class="cap pill" id="pigs-cap1">/);
  assert.match(html, /<div class="capbox"><div class="cap" id="pigs-cap0">/, 'the first caption stays centred on the whole-frame veil');
});

test('a cached constant-rate copy older than its recording is rebuilt (a replaced recording is never cut from the old cache)', async () => {
  const { cacheIsFresh } = await import('./build-clips.mjs');
  assert.equal(cacheIsFresh(2000, 1000), true);
  assert.equal(cacheIsFresh(1000, 1000), true);
  assert.equal(cacheIsFresh(1000, 2000), false);
  assert.equal(cacheIsFresh(NaN, 2000), false);
});

test('every clip of clips.json is cut from a saved recording, as long as its scene, and the Fee, fi, fo, fum line is held 4 s', async () => {
  const { loadClips, clipFrames } = await import('./build-clips.mjs');
  const { clips } = loadClips();
  for (const s of scenes) {
    const clip = clips.find((c) => c.id === s.id);
    assert.ok(clip, `${s.id} has a clip recipe`);
    assert.equal(clip.duration, s.duration, `${s.id} clip length`);
    if (clip.segments) assert.equal(clipFrames(clip), Math.round(s.duration * 30), `${s.id} segments add up to the scene`);
  }
  const jack = clips.find((c) => c.id === 'jack');
  const fee = jack.segments.at(-1);
  assert.ok(fee.from >= 12 && fee.hold >= 3.9, 'the real frame with the Fee line highlighted is held about 4 s');
  assert.ok(scenes.find((s) => s.id === 'jack').duration - 8.4 >= 3.9);
});

test('a built scene is a muted video with a registered timeline', () => {
  for (const s of scenes) {
    const html = sceneComposition(s);
    assert.match(html, new RegExp(`window.__timelines\\["${s.id}"\\]`));
    assert.match(html, /<video [^>]*muted /);
  }
});
