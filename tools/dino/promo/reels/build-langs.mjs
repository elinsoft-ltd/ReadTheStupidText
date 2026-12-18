// Slice 671 A3: the "Switch between N languages" scene, built from languages.json (the one data file).
// Pure functions first (flagSvg, caption, langsComposition); the CLI writes compositions/langs.html.
//   node build-langs.mjs
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const W = 150;
const H = 100;

export function loadLanguages(path = join(HERE, 'languages.json')) {
  return JSON.parse(readFileSync(path, 'utf8')).languages;
}

function stripes(kind, list) {
  const total = list.reduce((sum, [, weight]) => sum + weight, 0);
  let at = 0;
  return list.map(([color, weight]) => {
    const size = ((kind === 'h' ? H : W) * weight) / total;
    const rect = kind === 'h' ? `<rect x="0" y="${at}" width="${W}" height="${size}" fill="${color}"/>` : `<rect x="${at}" y="0" width="${size}" height="${H}" fill="${color}"/>`;
    at += size;
    return rect;
  }).join('');
}

function cross(flag) {
  const base = `<rect width="${W}" height="${H}" fill="${flag.bg}"/>`;
  const bars = (color, t) => `<rect x="0" y="${H / 2 - t / 2}" width="${W}" height="${t}" fill="${color}"/><rect x="${W * 0.36 - t / 2}" y="0" width="${t}" height="${H}" fill="${color}"/>`;
  return base + bars(flag.cross, 18) + (flag.inner ? bars(flag.inner, 8) : '');
}

const JACK = `<rect width="${W}" height="${H}" fill="#012169"/><path d="M0 0L150 100M150 0L0 100" stroke="#fff" stroke-width="16"/><path d="M0 0L150 100M150 0L0 100" stroke="#c8102e" stroke-width="6"/><path d="M75 0V100M0 50H150" stroke="#fff" stroke-width="28"/><path d="M75 0V100M0 50H150" stroke="#c8102e" stroke-width="16"/>`;
const STAR_POINTS = '36,14 41.5,29.5 58,30 45,40 49.5,56 36,47 22.5,56 27,40 14,30 30.5,29.5';

// The flag's inner drawing: only shapes, never an emblem or text.
export function flagInner(flag) {
  switch (flag.kind) {
    case 'h':
    case 'v': {
      const disc = flag.disc ? `<circle cx="${W * flag.discAt}" cy="${H / 2}" r="16" fill="${flag.disc}"/>` : '';
      return stripes(flag.kind, flag.stripes) + disc;
    }
    case 'cross': return cross(flag);
    case 'disc': return `<rect width="${W}" height="${H}" fill="${flag.bg}"/><circle cx="${W / 2}" cy="${H / 2}" r="30" fill="${flag.disc}"/>`;
    case 'star': return `<rect width="${W}" height="${H}" fill="${flag.bg}"/><polygon points="${STAR_POINTS}" fill="${flag.star}"/>`;
    case 'jack': return JACK;
    default: throw new Error(`unknown flag kind ${flag.kind}`);
  }
}

export function flagSvg(flag) {
  return `<svg viewBox="0 0 ${W} ${H}" width="${W}" height="${H}" xmlns="http://www.w3.org/2000/svg">${flagInner(flag)}</svg>`;
}

export function caption(count) {
  return `Switch between ${count} languages`;
}

const GRID_W = 900;
const GRID_TOP = 760;
const GRID_BOTTOM = 1640; // keeps the grid out of the bottom social-UI zone
const MAX_ROW_GAP = 70;
export const BLOCK_GAP = 64; // between the caption and the flags
export const STAGGER = 0.14; // seconds between two flags coming in
export const FLAGS_START = 0.8;
export const FLAG_IN = 0.35;

// Pure: the second at which the last of `count` flags has finished coming in (every flag must then be held 3 s: a test checks it).
export const allFlagsIn = (count) => FLAGS_START + (count - 1) * STAGGER + FLAG_IN;

// Pure: the grid sized from the language count (15: 5 columns; 16 today: 4 columns, a full 4 x 4 so no row is short and off-centre; 22 once Slice 664 ships: 6 columns).
// Each flag keeps the 3:2 shape; the code's size follows the flag; the row gap shrinks until the grid ends above GRID_BOTTOM.
export function gridLayout(count) {
  const cols = count <= 15 ? 5 : count === 16 ? 4 : count <= 24 ? 6 : count <= 35 ? 7 : 8;
  const rows = Math.ceil(count / cols);
  const flagW = Math.round((GRID_W / cols) * (cols === 4 ? 0.74 : 0.9)); // 4 columns means 4 rows: smaller flags so the grid still ends above GRID_BOTTOM
  const flagH = Math.round((flagW * 2) / 3);
  const codeSize = Math.round((44 * flagW) / 156);
  const rowH = flagH + 12 + Math.round(codeSize * 1.2);
  const rowGap = rows > 1 ? Math.max(8, Math.min(MAX_ROW_GAP, Math.floor((GRID_BOTTOM - GRID_TOP - rows * rowH) / (rows - 1)))) : 0;
  return { cols, rows, flagW, flagH, codeSize, rowGap, bottom: GRID_TOP + rows * rowH + (rows - 1) * rowGap };
}

function tile(lang, index) {
  return `<div class="lg-t" id="lg-${lang.code}" data-i="${index}"><div class="lg-flag">${flagSvg(lang.flag)}</div><div class="lg-code">${lang.code.toUpperCase()}</div></div>`;
}

// `open` (Slice 671 part B, the first scene of the languages video): the caption is already on at frame 0 and only settles in its size.
export const captionLine = (open) => (open
  ? 'tl.fromTo("#lg-cap", { opacity: 1, scale: 1.15 }, { opacity: 1, scale: 1, duration: 0.45, ease: "back.out(1.8)" }, 0);'
  : 'tl.fromTo("#lg-cap", { opacity: 0, scale: 0.6 }, { opacity: 1, scale: 1, duration: 0.45, ease: "back.out(1.8)" }, 0.05);');

export function langsComposition(languages, { open = false } = {}) {
  const tiles = languages.map(tile).join('\n      ');
  const g = gridLayout(languages.length);
  return `<template>
  <!-- Generated by build-langs.mjs from languages.json: edit the data file, not this one. -->
  <style>
    @font-face { font-family: "Fredoka"; src: url("assets/fonts/Fredoka.ttf"); font-weight: 300 700; }
    #root { position: absolute; inset: 0; overflow: hidden; background: transparent; }
    /* One block, the caption directly above the flags, centred on the frame both ways (the picture review: caption + flags centred top to bottom) */
    #lg-block { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: ${BLOCK_GAP}px; }
    #lg-cap { width: 864px; text-align: center; font-family: "Fredoka", sans-serif; font-weight: 700; font-size: 96px; line-height: 1.05; color: #ffffff; text-shadow: 0 6px 0 #3b2fb0, 0 14px 30px rgba(20, 10, 80, 0.5); }
    #lg-cap b { color: #ffd84a; }
    #lg-grid { width: 900px; display: grid; grid-template-columns: repeat(${g.cols}, 1fr); gap: ${g.rowGap}px 0; }
    .lg-t { display: flex; flex-direction: column; align-items: center; gap: 12px; }
    .lg-flag { width: ${g.flagW}px; height: ${g.flagH}px; border-radius: 16px; overflow: hidden; box-shadow: 0 10px 0 rgba(255,255,255,0.18), 0 18px 30px rgba(20, 10, 80, 0.45); border: 4px solid #ffffff; }
    .lg-flag svg { width: 100%; height: 100%; display: block; }
    .lg-code { font-family: "Fredoka", sans-serif; font-weight: 700; font-size: ${g.codeSize}px; letter-spacing: 0.06em; color: #ffffff; text-shadow: 0 4px 0 #3b2fb0; }
  </style>
  <div id="root" data-composition-id="langs" data-width="1080" data-height="1920">
    <div id="lg-block">
      <div id="lg-cap">Switch between <b>${languages.length}</b> languages</div>
      <div id="lg-grid">
        ${tiles}
      </div>
    </div>
  </div>
  <script>
    (function () {
      const tl = gsap.timeline({ paused: true });
      ${captionLine(open)}
      tl.fromTo(".lg-t", { opacity: 0, scale: 0.3, y: 60 }, { opacity: 1, scale: 1, y: 0, duration: ${FLAG_IN}, ease: "back.out(2)", stagger: ${STAGGER} }, ${FLAGS_START});
      window.__timelines["langs"] = tl;
    })();
  </script>
</template>
`;
}

if (isEntryPoint(import.meta.url)) {
  const languages = loadLanguages();
  writeFileSync(join(HERE, 'compositions', 'langs.html'), langsComposition(languages));
  console.log(`compositions/langs.html: ${languages.length} languages`);
}
