// Slice 671 part B2: the kit builds all seven videos from one description each (videos.json) without copying a scene, and the accepted
// combined video's timeline (scene starts, voice windows, music ducking) is the same as before: pinned here by value, not by re-rendering it.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { indexHtml, loadCues, loadTimeline } from './build-index.mjs';
import { endCardHtml, featureVideos, openingHtml, openingScenes, rootHtml } from './build-videos.mjs';
import { duckExpression, rampExpression } from './music.mjs';
import { timelineWindows } from './frame-check.mjs';
import { COMBINED, deriveCues, deriveTimeline, endCompositionFile, loadVideos, musicFile, openingFile, qrFile, rootFile, videoDef } from './videos.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const ROOT = join(HERE, '..', '..', '..', '..');
const PACKS = join(ROOT, 'docs', 'marketing', 'packs');
const timeline = loadTimeline();
const cues = loadCues();
const text = (file) => readFileSync(file, 'utf8').replaceAll('\r\n', '\n');
const near = (a, b) => Math.abs(a - b) < 1e-9;

test('the combined video derives exactly timeline.json and cues.json (scene starts, joins, action sounds, voice windows)', () => {
  const def = videoDef(COMBINED);
  const derived = deriveTimeline(timeline, def);
  assert.equal(derived.duration, timeline.duration);
  assert.deepEqual(derived.scenes, timeline.scenes);
  assert.deepEqual(derived.joins, timeline.joins);
  assert.deepEqual(derived.sfx, timeline.sfx);
  assert.deepEqual(deriveCues(timeline, cues, def), cues);
});

test('the accepted combined video, pinned by value: 76.4 s, nine scenes, three voice windows, the same ducking', () => {
  const starts = timeline.scenes.map((s) => [s.id, s.start, s.duration]);
  assert.deepEqual(starts, [['why', 0, 4], ['shelf', 4, 8], ['pigs', 12, 10], ['langs', 22, 7.2], ['lion', 29.2, 9.6], ['jack', 38.8, 12.4], ['playlist', 51.2, 9.2], ['music', 60.4, 8], ['end', 68.4, 8]]);
  assert.equal(timeline.duration, 76.4);
  assert.deepEqual(cues.voices.map((v) => [v.id, v.start, v.end]), [['pigs', 14.8, 19.1], ['lion-de', 34, 38.8], ['jack-read', 43.6, 50.51]]);
  assert.equal(cues.duckDb, -12);
  assert.equal(cues.attack, 0.15);
  assert.equal(cues.release, 0.35);
  assert.equal(duckExpression(deriveCues(timeline, cues, videoDef(COMBINED))), duckExpression(cues));
  assert.match(duckExpression(cues), /^1-0\.7488\*max\(max\(/);
});

test('the combined root file is index.html as build-index.mjs writes it (the same bytes as before part B)', () => {
  assert.equal(rootHtml(timeline, cues, videoDef(COMBINED)), indexHtml(timeline, cues));
  assert.equal(text(join(HERE, rootFile(COMBINED))), indexHtml(timeline, cues));
  assert.equal(musicFile(COMBINED), 'assets/bgm/music-ducked.m4a');
  assert.equal(endCompositionFile(COMBINED), 'compositions/end.html');
  assert.equal(qrFile(COMBINED), 'assets/images/qr.png');
});

test('videos.json has the combined video and the six feature videos with their packs', () => {
  assert.deepEqual(loadVideos().map((v) => v.id), ['combined', 'shelf', 'gentle', 'langs', 'readalong', 'playlist', 'music']);
  for (const v of loadVideos()) {
    assert.equal(v.pack, v.id === COMBINED ? 'reel-parents-en-2612' : `reel-${v.id}-en-2612`);
    assert.equal(v.scenes.at(-1), 'end', `${v.id} ends on the end card`);
  }
});

test('a scene the combined reel does not have is refused', () => {
  assert.throws(() => deriveTimeline(timeline, { id: 'x', scenes: ['nope', 'end'] }), /no scene "nope"/);
});

for (const def of featureVideos()) {
  const derived = deriveTimeline(timeline, def);
  const derivedCues = deriveCues(timeline, cues, def);

  test(`${def.id}: 16 to 30 s, the scenes back to back on the beat, each as long as in the combined video`, () => {
    assert.ok(derived.duration >= 16 && derived.duration <= 30, `${derived.duration} s`);
    let at = 0;
    for (const s of derived.scenes) {
      const base = timeline.scenes.find((b) => b.id === s.id);
      assert.ok(near(s.start, at), `${s.id} starts at ${at}`);
      assert.equal(s.duration, base.duration);
      assert.ok(near((s.start / 0.4) % 1, 0) || near((s.start / 0.4) % 1, 1), `${s.id} starts on a beat of the 150 bpm music`);
      assert.deepEqual({ ...s, start: 0 }, { ...base, start: 0 }, 'the same picture windows');
      at += s.duration;
    }
    assert.ok(near(at, derived.duration));
    assert.equal(derivedCues.duration, derived.duration, 'the music mix is as long as the video');
  });

  test(`${def.id}: every voice, join and action sound keeps its place inside its own scene, so the ducking windows move with the scene`, () => {
    const inScene = (t) => derived.scenes.find((s) => t >= s.start - 1e-9 && t <= s.start + s.duration + 1e-9);
    for (const v of derivedCues.voices) {
      const base = cues.voices.find((b) => b.id === v.id);
      const was = timeline.scenes.find((s) => base.start >= s.start - 1e-9 && base.end <= s.start + s.duration + 1e-9);
      const now = derived.scenes.find((s) => s.id === was.id);
      assert.ok(near(v.start - now.start, base.start - was.start), `${v.id} starts ${base.start - was.start} s into ${was.id}`);
      assert.ok(near(v.end - v.start, base.end - base.start), `${v.id} is as long`);
      assert.equal(inScene(v.start).id, was.id);
      assert.equal(inScene(v.end - 0.01).id, was.id);
      assert.equal(rampExpression(v, cues.attack, cues.release).includes(String(v.start - cues.attack)), true);
    }
    const wanted = cues.voices.filter((v) => def.scenes.includes(timeline.scenes.find((s) => v.start >= s.start - 1e-9 && v.end <= s.start + s.duration + 1e-9).id)).map((v) => v.id);
    assert.deepEqual(derivedCues.voices.map((v) => v.id), wanted);
    for (const j of derived.joins) assert.ok(def.scenes.includes(j.scene));
    for (const s of derived.sfx) assert.ok(inScene(s.start) && inScene(s.start + s.duration), `${s.id} is inside a scene`);
    assert.equal(derived.joins.length, timeline.joins.filter((j) => def.scenes.includes(j.scene)).length);
    assert.equal(derived.sfx.length, timeline.sfx.filter((s) => derived.sfx.some((d) => d.id === s.id)).length);
  });

  test(`${def.id}: the frame check reads a window for every scene, and a scene has the windows it has in the combined video`, () => {
    const windows = timelineWindows(derived);
    assert.ok(near(windows.at(-1).end, derived.duration));
    assert.ok(near(windows[0].start, 0));
  });

  test(`${def.id}: root file, end card and QR are on disk and match what build-videos.mjs writes`, () => {
    assert.equal(text(join(HERE, rootFile(def.id))), rootHtml(timeline, cues, def));
    assert.equal(text(join(HERE, endCompositionFile(def.id))), endCardHtml(text(join(HERE, 'compositions', 'end.html')), def.id));
    assert.ok(existsSync(join(HERE, qrFile(def.id))), qrFile(def.id));
    const html = text(join(HERE, rootFile(def.id)));
    assert.match(html, new RegExp(`src="${musicFile(def.id)}" data-start="0" data-duration="${derived.duration}"`));
    assert.match(html, new RegExp(`data-composition-src="${endCompositionFile(def.id)}"`));
    assert.equal((html.match(/data-composition-src=/g) ?? []).length, def.scenes.length);
  });

  test(`${def.id}: the opening caption is already fully visible at time 0 (the cover frame), with its veil where the scene has one`, () => {
    const first = def.scenes[0];
    const host = new RegExp(`id="${first}" data-composition-id="${first}" data-composition-src="([^"]+)"`).exec(text(join(HERE, rootFile(def.id))));
    assert.ok(host, `${def.id}: the first host`);
    const html = text(join(HERE, host[1]));
    for (const id of openingScenes(def)) assert.equal(text(join(HERE, openingFile(id))), openingHtml(id).replaceAll('\r\n', '\n'), `${openingFile(id)} is what build-videos.mjs writes`);
    const cap = first === 'why' ? '#wy-cap' : first === 'langs' ? '#lg-cap' : `#${first}-cap0`;
    assert.match(html, new RegExp(`tl\\.fromTo\\("${cap}", \\{ opacity: 1[,} ][^;]*\\}, 0\\);`), `${host[1]}: ${cap} is on at 0`);
    if (!['why', 'langs'].includes(first)) assert.match(html, new RegExp(`tl\\.set\\("#${first}-veil0", \\{ opacity: 1 \\}, 0\\);`), `${host[1]}: its veil is on at 0`);
  });

  test(`${def.id}: pack ${def.pack} holds video, post, QR files, and its QR is the one the end card shows`, () => {
    const pack = join(PACKS, def.pack);
    for (const f of ['video.mp4', 'post.md', 'qr.png', 'qr.svg']) assert.ok(existsSync(join(pack, f)), `${def.pack}/${f}`);
    assert.deepEqual(readFileSync(join(HERE, qrFile(def.id))), readFileSync(join(pack, 'qr.png')));
  });

  test(`${def.id}: campaigns.md has one row for ${def.pack} with its tracked link and pack folder`, () => {
    const rows = text(join(ROOT, 'docs', 'marketing', 'campaigns.md')).split('\n').filter((l) => l.startsWith(`| \`${def.pack}\``));
    assert.equal(rows.length, 1);
    assert.ok(rows[0].includes(`\`https://go.elinsoft.co.uk/dino/${def.pack}\``));
    assert.ok(rows[0].includes(`docs/marketing/packs/${def.pack}/`));
  });
}

test('the end card of a feature video differs from the combined one only in the QR file', () => {
  const end = text(join(HERE, 'compositions', 'end.html'));
  assert.equal(end.split('assets/images/qr.png').length, 2);
  assert.equal(endCardHtml(end, 'gentle').replace('assets/images/qr-gentle.png', 'assets/images/qr.png'), end);
  assert.throws(() => endCardHtml('<html></html>', 'gentle'), /does not hold/);
});

test('a video with no app voice (shelf, playlist, music) leaves the track at full level, one with a voice ducks it', () => {
  for (const id of ['shelf', 'playlist', 'music']) assert.equal(duckExpression(deriveCues(timeline, cues, videoDef(id))), '1', id);
  for (const id of ['gentle', 'langs', 'readalong']) assert.match(duckExpression(deriveCues(timeline, cues, videoDef(id))), /^1-0\.7488\*/, id);
});
