// Slice 671 A2 / part C: the scenes made of real app recordings, built from scenes.json (the one data file).
// Pure functions first (captionHtml, clipHtml, sceneComposition); the CLI writes compositions/<id>.html for every scene.
//   node build-scenes.mjs
// Part C layout (Decisions 20, 23, 24): the recording fills the whole 1080x1920 frame (no phone frame, no background, no scaling); a caption comes first,
// centred over the app on a dark veil, then leaves and the action plays clear. Every clip plays at speed 1 (no data-playback-rate).
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const MIN_CAPTION_SECONDS = 2.5;
export const SECONDS_PER_WORD = 0.4;

export function loadScenes(path = join(HERE, 'scenes.json')) {
  return JSON.parse(readFileSync(path, 'utf8')).scenes;
}

// Pure: the words of a caption (tags removed).
export function wordCount(html) {
  return html.replace(/<[^>]*>/g, ' ').split(/\s+/).filter(Boolean).length;
}

// Pure: the least seconds a caption must stay (Decision 24: about 0.4 s a word, never under 2.5 s).
export function minCaptionSeconds(html) {
  return Math.max(MIN_CAPTION_SECONDS, Math.round(wordCount(html) * SECONDS_PER_WORD * 10) / 10);
}

export const BAND_HEIGHT = 340; // a lighter veil is a band this tall round the caption, feathered at both edges
export const VEIL_RGB = '24, 12, 70';

// Pure: the inline style of a caption's veil: the whole frame (default 0.6) or, when the caption sits at `y` with its own `veil`, a feathered band round it.
export function veilStyle(c) {
  if (c.y === undefined) return c.veil === undefined ? '' : ` style="background: rgba(${VEIL_RGB}, ${c.veil})"`;
  const a = c.veil ?? 0.6;
  const solid = `rgba(${VEIL_RGB}, ${a})`;
  const clear = `rgba(${VEIL_RGB}, 0)`;
  return ` style="top: ${c.y - BAND_HEIGHT / 2}px; bottom: auto; height: ${BAND_HEIGHT}px; background: linear-gradient(to bottom, ${clear}, ${solid} 28%, ${solid} 72%, ${clear})"`;
}

// Pure: a caption at `y` is centred on that line (a zero-height box at y whose child overflows evenly), else on the middle of the frame.
export const capboxStyle = (c) => (c.y === undefined ? '' : ` style="top: ${c.y}px; bottom: auto; height: 0"`);

// A `pill` caption (Slice 671 part C review) has no veil: the caption itself sits on a compact rounded pill, so the picture round it stays clear.
export function captionHtml(scene) {
  return scene.captions.map((c, i) => {
    const veil = c.pill ? '' : `<div class="veil" id="${scene.id}-veil${i}"${veilStyle(c)}></div>\n    `;
    return `${veil}<div class="capbox"${capboxStyle(c)}><div class="cap${c.pill ? ' pill' : ''}" id="${scene.id}-cap${i}">${c.html}</div></div>`;
  }).join('\n    ');
}

export function clipHtml(scene) {
  return scene.clips
    .map((c, i) => `<video id="${scene.id}-v${i}" class="clip screen" muted playsinline src="${c.src}" data-start="${c.at}" data-duration="${c.duration}" data-track-index="1" data-layout-allow-occlusion></video>`)
    .join('\n    ');
}

// Pure: the timeline lines. A caption pops in on `at` with its veil and leaves on `until`; the screen itself never moves, scales or fades (no zoom, owner 2026-12-17).
// `open` (Slice 671 part B, a feature video's first scene): a caption that starts at 0 is already on, with its veil, at frame 0 (the cover frame a platform shows),
// and only settles in its size; every other caption pops in as before.
export function timelineLines(scene, { open = false } = {}) {
  const lines = [];
  scene.captions.forEach((c, i) => {
    const onAtZero = open && c.at === 0;
    if (!c.pill) lines.push(onAtZero
      ? `tl.set("#${scene.id}-veil${i}", { opacity: 1 }, 0);`
      : `tl.fromTo("#${scene.id}-veil${i}", { opacity: 0 }, { opacity: 1, duration: 0.25, ease: "power2.out" }, ${c.at});`);
    lines.push(onAtZero
      ? `tl.fromTo("#${scene.id}-cap${i}", { opacity: 1, scale: 1.15 }, { opacity: 1, scale: 1, duration: 0.35, ease: "back.out(1.7)" }, 0);`
      : `tl.fromTo("#${scene.id}-cap${i}", { opacity: 0, scale: 1.3 }, { opacity: 1, scale: 1, duration: 0.35, ease: "back.out(1.7)" }, ${c.at});`);
    lines.push(`tl.to("#${scene.id}-cap${i}", { opacity: 0, scale: 0.92, duration: 0.2, ease: "power2.in" }, ${c.until - 0.2});`);
    if (!c.pill) lines.push(`tl.to("#${scene.id}-veil${i}", { opacity: 0, duration: 0.3, ease: "power2.in" }, ${c.until - 0.3});`);
  });
  return lines.join('\n      ');
}

export const CAPTION_CSS = `.veil { position: absolute; inset: 0; background: rgba(24, 12, 70, 0.6); opacity: 0; z-index: 2; }
    .capbox { position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; z-index: 3; }
    .cap { width: 880px; text-align: center; font-family: "Fredoka", sans-serif; font-weight: 700; font-size: 88px; line-height: 1.08; color: #ffffff; text-shadow: 0 6px 0 #3b2fb0, 0 14px 30px rgba(20, 10, 80, 0.5); opacity: 0; }
    .cap em { font-style: normal; color: #ffd84a; }
    .cap.pill { width: auto; white-space: nowrap; font-size: 72px; padding: 22px 52px 26px; border-radius: 90px; background: rgba(24, 12, 70, 0.78); }`;

export function sceneComposition(scene, options = {}) {
  return `<template>
  <style>
    @font-face { font-family: "Fredoka"; src: url("assets/fonts/Fredoka.ttf"); font-weight: 300 700; }
    #root { position: absolute; inset: 0; overflow: hidden; background: #000; }
    /* the recording is the whole screen, 1080x1920, as the phone shows it: no frame, no background, no scaling */
    .screen { position: absolute; left: 0px; top: 0px; width: 1080px; height: 1920px; display: block; z-index: 1; }
    ${CAPTION_CSS}
  </style>
  <div id="root" data-composition-id="${scene.id}" data-width="1080" data-height="1920">
    ${clipHtml(scene)}
    ${captionHtml(scene)}
  </div>
  <script>
    (function () {
      const tl = gsap.timeline({ paused: true });
      tl.set(".screen", { opacity: 1 }, 0);
      ${timelineLines(scene, options)}
      window.__timelines["${scene.id}"] = tl;
    })();
  </script>
</template>
`;
}

if (isEntryPoint(import.meta.url)) {
  for (const scene of loadScenes()) {
    writeFileSync(join(HERE, 'compositions', `${scene.id}.html`), sceneComposition(scene));
    console.log(`compositions/${scene.id}.html: ${scene.clips.length} clip(s), ${scene.duration} s`);
  }
}
