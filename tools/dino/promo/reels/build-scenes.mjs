// Slice 671 A2: the scenes made of real app recordings, built from scenes.json (the one data file).
// Pure functions first (captionHtml, clipHtml, sceneComposition); the CLI writes compositions/<id>.html for every scene.
//   node build-scenes.mjs
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));

export function loadScenes(path = join(HERE, 'scenes.json')) {
  return JSON.parse(readFileSync(path, 'utf8')).scenes;
}

export function captionHtml(scene) {
  return scene.captions.map((c, i) => `<div class="cap" id="${scene.id}-cap${i}">${c.html}</div>`).join('\n    ');
}

export function clipHtml(scene) {
  return scene.clips
    .map((c, i) => `<video id="${scene.id}-v${i}" class="clip" muted playsinline src="${c.src}" data-start="${c.at}" data-duration="${c.duration}" data-playback-rate="${c.rate}" data-track-index="1"></video>`)
    .join('\n      ');
}

// Source seconds a clip uses (its timeline length times its speed): the trim in README.md must give at least this much.
export function sourceSeconds(clip) {
  return clip.duration * clip.rate;
}

// Pure: the timeline lines. Captions pop in on their `at` and leave when the next one starts. The frame never scales (no zoom, owner 2026-12-17).
export function timelineLines(scene) {
  const lines = [];
  scene.captions.forEach((c, i) => {
    const id = `#${scene.id}-cap${i}`;
    lines.push(`tl.fromTo("${id}", { opacity: 0, scale: 1.4 }, { opacity: 1, scale: 1, duration: 0.35, ease: "back.out(1.7)" }, ${c.at});`);
    const next = scene.captions[i + 1];
    if (next) lines.push(`tl.to("${id}", { opacity: 0, x: -160, duration: 0.18, ease: "power3.in" }, ${next.at - 0.18});`);
  });
  lines.push(`tl.fromTo("#${scene.id}-frame", { x: 320, rotation: 3 }, { x: 0, rotation: 0, duration: 0.3, ease: "back.out(1.3)" }, 0);`);
  return lines.join('\n      ');
}

export function sceneComposition(scene) {
  return `<template>
  <style>
    @font-face { font-family: "Fredoka"; src: url("assets/fonts/Fredoka.ttf"); font-weight: 300 700; }
    #root { position: absolute; inset: 0; overflow: hidden; }
    /* captions start at y=310: the top 250 px is covered by the Reels and TikTok interface */
    .cap { position: absolute; left: 210px; width: 660px; top: 310px; text-align: center; font-family: "Fredoka", sans-serif; font-weight: 700; font-size: 60px; line-height: 1.08; color: #ffffff; text-shadow: 0 6px 0 #3b2fb0, 0 14px 30px rgba(20, 10, 80, 0.5); opacity: 0; }
    .cap em { font-style: normal; color: #ffd84a; }
    /* the phone screen is shown whole, as recorded (status bar and navigation included), 531x1180 of the 720x1600 clip, under the caption (four lines at most) */
    .frame { position: absolute; left: 274px; top: 590px; width: 531px; height: 1180px; border-radius: 48px; overflow: hidden; background: #fff6e6; box-shadow: 0 30px 70px rgba(20, 10, 80, 0.55), 0 0 0 10px rgba(255, 255, 255, 0.9); }
    .frame video { position: absolute; left: 0; top: 0; width: 531px; height: 1180px; display: block; }
  </style>
  <div id="root" data-composition-id="${scene.id}" data-width="1080" data-height="1920">
    ${captionHtml(scene)}
    <div class="frame" id="${scene.id}-frame">
      ${clipHtml(scene)}
    </div>
  </div>
  <script>
    (function () {
      const tl = gsap.timeline({ paused: true });
      ${timelineLines(scene)}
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
