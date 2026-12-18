// Slice 671 part B2: every video of the kit (the combined reel and the six feature videos) is derived from the combined reel's own
// timeline.json and cues.json by the scene ids videos.json lists, so a scene keeps its picture, captions, voice clip, ducking and timing
// and no scene file is copied. Pure functions; build-videos.mjs writes the files, music.mjs and frame-check.mjs read the derived data.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
export const COMBINED = 'combined';
export const END_SCENE = 'end';

const read = (name) => JSON.parse(readFileSync(join(HERE, name), 'utf8'));
export const loadVideos = () => read('videos.json').videos;
const round = (n) => Math.round(n * 1000) / 1000;
const EPS = 1e-6;

export function videoDef(id, videos = loadVideos()) {
  const def = videos.find((v) => v.id === id);
  if (!def) throw new Error(`no video "${id}" in videos.json (one of ${videos.map((v) => v.id).join(', ')})`);
  return def;
}

// Where a scene's host reads its composition from, the end card's QR and the music file of a video: the combined reel keeps its own names.
// (a feature video's root file lives in videos/, not beside index.html: two root files make the HyperFrames lint fail with multiple_root_compositions)
export const rootFile = (id) => (id === COMBINED ? 'index.html' : `videos/${id}.html`);
export const musicFile = (id) => (id === COMBINED ? 'assets/bgm/music-ducked.m4a' : `assets/bgm/music-ducked-${id}.m4a`);
export const qrFile = (id) => (id === COMBINED ? 'assets/images/qr.png' : `assets/images/qr-${id}.png`);
export const endCompositionFile = (id) => (id === COMBINED ? 'compositions/end.html' : `compositions/end-${id}.html`);

// A feature video's first scene whose caption starts at 0 plays from its own copy, written by build-videos.mjs, with that caption already on at frame 0.
export const openingFile = (sceneId) => `compositions/open-${sceneId}.html`;

const baseSceneAt = (timeline, from, to) => timeline.scenes.find((s) => from >= s.start - EPS && to <= s.start + s.duration + EPS);

// Pure: the timeline of one video: the listed scenes back to back from 0 (each keeps its length, windows and joins), the action sounds that fall inside them.
export function deriveTimeline(timeline, def) {
  let at = 0;
  const shifts = new Map();
  const scenes = def.scenes.map((id) => {
    const base = timeline.scenes.find((s) => s.id === id);
    if (!base) throw new Error(`video "${def.id}": the combined reel has no scene "${id}"`);
    shifts.set(id, round(at - base.start));
    const scene = { ...base, start: round(at) };
    at = round(at + base.duration);
    return scene;
  });
  const joins = (timeline.joins ?? []).filter((j) => shifts.has(j.scene)).map((j) => ({ ...j }));
  const sfx = timeline.sfx
    .map((s) => ({ s, scene: baseSceneAt(timeline, s.start, s.start + s.duration) }))
    .filter(({ scene }) => scene && shifts.has(scene.id))
    .map(({ s, scene }) => ({ ...s, start: round(s.start + shifts.get(scene.id)) }));
  return { duration: at, scenes, joins, sfx };
}

// Pure: the voice windows of one video, moved with their scene; a voice must lie inside one scene.
export function deriveCues(timeline, cues, def) {
  const shifts = new Set(def.scenes);
  const derived = deriveTimeline(timeline, def);
  const voices = cues.voices
    .map((v) => ({ v, scene: baseSceneAt(timeline, v.start, v.end) }))
    .filter(({ scene }) => scene && shifts.has(scene.id))
    .map(({ v, scene }) => {
      const moved = derived.scenes.find((s) => s.id === scene.id).start - scene.start;
      return { ...v, start: round(v.start + moved), end: round(v.end + moved) };
    });
  const track = def.musicFrom ? { ...cues.track, from: def.musicFrom } : cues.track;
  return { ...cues, track, duration: derived.duration, voices };
}

// The derived timeline and cues of one video id, from the files on disk.
export function loadVideo(id) {
  const timeline = read('timeline.json');
  const cues = read('cues.json');
  const def = videoDef(id);
  return { def, timeline: deriveTimeline(timeline, def), cues: deriveCues(timeline, cues, def) };
}
