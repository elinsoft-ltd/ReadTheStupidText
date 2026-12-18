// Slice 671 part B2: writes each feature video's root file (videos/<id>.html) and its end card (compositions/end-<id>.html, the same end card with that pack's own QR)
// from videos.json, timeline.json and cues.json. The combined reel's index.html stays the job of build-index.mjs.
//   node build-videos.mjs [id ...]      then render one: render -c videos/<id>.html --no-browser-gpu -w 2 -f 30 -q delivery -o <pack>/video.mp4
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';
import { indexHtml, loadCues, loadTimeline } from './build-index.mjs';
import { langsComposition, loadLanguages } from './build-langs.mjs';
import { loadScenes, sceneComposition } from './build-scenes.mjs';
import { COMBINED, END_SCENE, deriveCues, deriveTimeline, endCompositionFile, loadVideos, musicFile, openingFile, qrFile, rootFile } from './videos.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));

// Pure: the end card of a feature video: compositions/end.html with the combined reel's QR file swapped for the video's own.
export function endCardHtml(endHtml, id) {
  if (!endHtml.includes(qrFile(COMBINED))) throw new Error(`end.html does not hold ${qrFile(COMBINED)}`);
  return endHtml.replaceAll(qrFile(COMBINED), qrFile(id));
}

// The first scene of a feature video plays from compositions/open-<id>.html when its caption would not be on at frame 0 in the combined reel's own file:
// a scene of scenes.json whose first caption starts at 0, or the languages scene. (`why` already holds its caption at full opacity at 0.)
export const openingScenes = (def, scenes = loadScenes()) => {
  const id = def.scenes[0];
  const first = scenes.find((s) => s.id === id);
  if (first) return first.captions.some((c) => c.at === 0) ? [id] : [];
  return id === 'langs' ? [id] : [];
};

// Pure: the text of one opening scene file.
export const openingHtml = (id, scenes = loadScenes()) => (id === 'langs' ? langsComposition(loadLanguages(), { open: true }) : sceneComposition(scenes.find((s) => s.id === id), { open: true }));

// Pure: the root file of one video from the combined reel's description.
export function rootHtml(timeline, cues, def, opening = openingScenes(def)) {
  const sceneSrc = (sceneId) => (sceneId === END_SCENE ? endCompositionFile(def.id) : opening.includes(sceneId) ? openingFile(sceneId) : `compositions/${sceneId}.html`);
  return indexHtml(deriveTimeline(timeline, def), deriveCues(timeline, cues, def), { sceneSrc, musicSrc: musicFile(def.id) });
}

export const featureVideos = () => loadVideos().filter((v) => v.id !== COMBINED);

function build(ids) {
  const timeline = loadTimeline();
  const cues = loadCues();
  const endHtml = readFileSync(join(HERE, 'compositions', 'end.html'), 'utf8');
  mkdirSync(join(HERE, 'videos'), { recursive: true });
  for (const def of featureVideos().filter((v) => !ids.length || ids.includes(v.id))) {
    writeFileSync(join(HERE, endCompositionFile(def.id)), endCardHtml(endHtml, def.id));
    for (const id of openingScenes(def)) writeFileSync(join(HERE, openingFile(id)), openingHtml(id));
    writeFileSync(join(HERE, rootFile(def.id)), rootHtml(timeline, cues, def));
    console.log(`${rootFile(def.id)}: ${def.scenes.join(' + ')}, ${deriveTimeline(timeline, def).duration} s`);
  }
}

if (isEntryPoint(import.meta.url)) build(process.argv.slice(2));
