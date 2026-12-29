// Slice 716: makes the Sonos brand files in docs/design/dino-reader/sonos/ from the app icon (Slice 498): the source picture
// src/Dino/Branding/dino-icon-full.png and its hand-traced outline tools/dino/icon/dino-mask.svg. Run from the repo root:
//   npm ci && (cd tools/dino/icon && npm ci)
//   node tools/dino/icon/make-sonos-logos.mjs [--sheet <contact-sheet.png>]
// Sonos's rules: https://docs.sonos.com/docs/add-logos (service logo on one flat colour, badge and full logo solid white on
// transparent, SVG Basic 1.1 with plain paths only). The PNGs are the real art; the colour SVGs are a flat-colour trace of it.
// The name's outlines in full-logo.svg and support-banner.svg belong to tools/dino/wordmark/make-wordmarks.mjs and are kept as they are.
import { readFile, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import ImageTracer from "imagetracerjs";
import sharp from "sharp";

const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
const SOURCE = join(ROOT, "src/Dino/Branding/dino-icon-full.png");
const MASK = join(ROOT, "tools/dino/icon/dino-mask.svg");
const OUT = join(ROOT, "docs/design/dino-reader/sonos");
const SIDE = 1254;
const MASK_SOFTEN = 2.5; // the same three numbers as make-icons.mjs: they shrink the traced outline by about 3 px
const MASK_THRESHOLD = 225;
const MASK_EDGE = 1;

// The moon behind the dino is cream. On the icon's own sky a rim of it is invisible; on one flat colour it shows, so it is taken off here:
// the gaps between arm, book and belly and between two back spikes, and the rim round the face and the back spikes (not the book or the bobble, which are cream too).
const MOON_GAP = `<svg xmlns="http://www.w3.org/2000/svg" width="${SIDE}" height="${SIDE}"><path d="M485 775Q512 802 567 807L541 867ZM833 671L874 682L862 692L833 687Z" fill="#000"/></svg>`;
const MOON_ZONES = [{ left: 390, top: 270, right: 700, bottom: 720 }, { left: 850, top: 340, right: 1020, bottom: 900 }];
const MOON = { r: 215, g: 215, b: 135 };
const MOON_EXTRA = 2;

const BACKGROUND = "#7872DE"; // the violet at the bottom left of the icon (pixel 40,1230): the darker violet higher up swallows the purple book
const WHOLE_MARGIN = 0.05;
const HEAD = { left: 380, top: 108, side: 712 }; // hat, glasses, smile and the top of the body: the small sizes
const HEAD_MAX_SIZE = 40;
const PNG_SIZES = [20, 40, 80, 112, 200, 400];
const SVG_SIZES = [40, 400];

const TRACE_SIDE = 640;
const TRACE_COLOURS = 40;
const PALETTE_ROUNDS = 12;
const SPECK_REACH = 1;
const BODY_COLOUR = { r: 88, g: 160, b: 88 }; // the dino's middle green
const TRACE = { ltres: 1, qtres: 1, pathomit: 20, rightangleenhance: false, colorquantcycles: 1, layering: 0 };

const BANNER = { width: 800, height: 200, groupX: -5.24, groupScale: 2.33, dinoLeft: 45, dinoWidth: 150, centreY: 100, traceWidth: 540 };
const FULL_LOGO = { height: 20 };
const BADGE = 40;
const INK_SCALE = 6;
const PNG = { compressionLevel: 9, adaptiveFiltering: true };

const svgOpen = (w, h, viewBox) => `<svg xmlns="http://www.w3.org/2000/svg" version="1.1" baseProfile="basic" width="${w}" height="${h}" viewBox="${viewBox}">`;
const num = (n, digits = 2) => String(Number(n.toFixed(digits)));

// ---- the art -------------------------------------------------------------------------------------------------------------

async function loadArt() {
  const rgb = await sharp(SOURCE).removeAlpha().toBuffer();
  const outline = await sharp(MASK).resize(SIDE, SIDE).removeAlpha().extractChannel(0)
    .blur(MASK_SOFTEN).threshold(MASK_THRESHOLD).composite([{ input: Buffer.from(MOON_GAP) }]).toColourspace("b-w").raw().toBuffer({ resolveWithObject: true });
  const inside = Uint8Array.from({ length: SIDE * SIDE }, (_, i) => outline.data[i * outline.info.channels]);
  peelMoon(inside, await sharp(rgb).raw().toBuffer());
  const mask = await sharp(inside, { raw: { width: SIDE, height: SIDE, channels: 1 } }).blur(MASK_EDGE).png().toBuffer();
  const cut = await sharp(rgb).joinChannel(mask).png(PNG).toBuffer();
  return { cut, box: boxOf(await sharp(mask).extractChannel(0).raw().toBuffer(), SIDE, SIDE) };
}

const inMoonZone = (x, y) => MOON_ZONES.some((z) => x >= z.left && x < z.right && y >= z.top && y < z.bottom);

/** Takes the cream moon left just inside the outline off the mask: inwards from the outside, cream pixels only, then a hair more. */
function peelMoon(inside, rgb) {
  const isMoon = (i) => rgb[i * 3] > MOON.r && rgb[i * 3 + 1] > MOON.g && rgb[i * 3 + 2] > MOON.b;
  const around = (i) => [i - 1, i + 1, i - SIDE, i + SIDE].filter((n) => inMoonZone(n % SIDE, Math.floor(n / SIDE)));
  const peeled = [];
  const queue = [...inside.keys()].filter((i) => inside[i] === 0 && inMoonZone(i % SIDE, Math.floor(i / SIDE)));
  while (queue.length > 0) {
    for (const n of around(queue.pop())) {
      if (inside[n] === 0 || !isMoon(n)) continue;
      inside[n] = 0; peeled.push(n); queue.push(n);
    }
  }
  let edge = peeled;
  for (let step = 0; step < MOON_EXTRA; step++) {
    edge = edge.flatMap(around).filter((n) => inside[n] !== 0);
    for (const n of edge) inside[n] = 0;
  }
}

function boxOf(channel, width, height) {
  let left = width, top = height, right = 0, bottom = 0;
  for (let i = 0; i < channel.length; i++) {
    if (channel[i] <= 127) continue;
    const x = i % width, y = (i - x) / width;
    left = Math.min(left, x); right = Math.max(right, x); top = Math.min(top, y); bottom = Math.max(bottom, y);
  }
  return { left, top, width: right - left + 1, height: bottom - top + 1 };
}

function wholeView(box) {
  const side = Math.round(Math.max(box.width, box.height) / (1 - 2 * WHOLE_MARGIN));
  return { left: Math.round(box.left - (side - box.width) / 2), top: Math.round(box.top - (side - box.height) / 2), side };
}

/** The square `view` of the cut-out (it may reach past the picture) at full size, still on transparent. */
async function squareOf(art, view) {
  const pad = SIDE;
  const wide = await sharp(art.cut).extend({ top: pad, bottom: pad, left: pad, right: pad, background: { r: 0, g: 0, b: 0, alpha: 0 } }).png(PNG).toBuffer();
  return sharp(wide).extract({ left: view.left + pad, top: view.top + pad, width: view.side, height: view.side }).png(PNG).toBuffer();
}

const serviceLogoPng = async (square, size) => sharp(await sharp(square).resize(size, size).toBuffer()).flatten({ background: BACKGROUND }).removeAlpha().png(PNG).toBuffer();

// ---- the flat-colour trace -----------------------------------------------------------------------------------------------

/** One closed outline of a traced shape. */
function ring(shape) {
  const [first] = shape.segments;
  const steps = shape.segments.map((s) => (s.type === "Q" ? `Q${num(s.x2, 1)} ${num(s.y2, 1)} ${num(s.x3, 1)} ${num(s.y3, 1)}` : `L${num(s.x2, 1)} ${num(s.y2, 1)}`));
  return `M${num(first.x1, 1)} ${num(first.y1, 1)}${steps.join("")}Z`;
}

const layerPath = (layer) => layer.filter((shape) => shape.segments.length > 0).map(ring).join("");

const distance = (c, p) => (c.r - p.r) ** 2 + (c.g - p.g) ** 2 + (c.b - p.b) ** 2;
const luma = (c) => 0.299 * c.r + 0.587 * c.g + 0.114 * c.b;

function nearest(palette, p) {
  let best = 0;
  for (let k = 1; k < palette.length; k++) if (distance(palette[k], p) < distance(palette[best], p)) best = k;
  return best;
}

function meanColour(pixels) {
  const total = pixels.reduce((t, p) => ({ r: t.r + p.r, g: t.g + p.g, b: t.b + p.b }), { r: 0, g: 0, b: 0 });
  return { r: Math.round(total.r / pixels.length), g: Math.round(total.g / pixels.length), b: Math.round(total.b / pixels.length) };
}

/** The dino's own TRACE_COLOURS colours, light to dark(k-means that starts from the colours furthest apart, so every run is the same). */
function paletteOf(pixels) {
  let palette = [meanColour(pixels)];
  const gap = pixels.map((p) => distance(palette[0], p));
  while (palette.length < TRACE_COLOURS) {
    const furthest = pixels[gap.reduce((best, g, i) => (g > gap[best] ? i : best), 0)];
    palette.push(furthest);
    pixels.forEach((p, i) => { gap[i] = Math.min(gap[i], distance(furthest, p)); });
  }
  for (let round = 0; round < PALETTE_ROUNDS; round++) {
    const groups = palette.map(() => []);
    for (const p of pixels) groups[nearest(palette, p)].push(p);
    palette = groups.filter((g) => g.length > 0).map(meanColour);
  }
  return palette.sort((a, b) => luma(b) - luma(a));
}

/** Traces the pixels `inside` says yes to, as one path. */
function traceWhere(width, height, inside) {
  const data = new Uint8ClampedArray(width * height * 4);
  for (let i = 0; i < width * height; i++) data.fill(inside(i) ? 255 : 0, i * 4, i * 4 + 4);
  const pal = [{ r: 255, g: 255, b: 255, a: 255 }, { r: 0, g: 0, b: 0, a: 0 }];
  return layerPath(ImageTracer.imagedataToTracedata({ width, height, data }, { ...TRACE, pal }).layers[0]);
}

/** The commonest colour number among the inside pixels around each pixel: takes away specks too small to trace. */
function withoutSpecks(index, width, near) {
  return index.map((own, i) => {
    if (own < 0) return own;
    const votes = new Map([[own, 0.5]]);
    for (const n of near(i, SPECK_REACH)) if (index[n] >= 0) votes.set(index[n], (votes.get(index[n]) ?? 0) + 1);
    return [...votes].reduce((best, vote) => (vote[1] > best[1] ? vote : best))[0];
  });
}

/** Lists the pixels of the square that reaches `reach` around pixel i. */
const squareAround = (width, height) => (i, reach) => {
  const x = i % width, y = (i - x) / width, found = [];
  for (let v = Math.max(0, y - reach); v <= Math.min(height - 1, y + reach); v++) {
    for (let u = Math.max(0, x - reach); u <= Math.min(width - 1, x + reach); u++) found.push(v * width + u);
  }
  return found;
};

const pathOf = (c, d) => `<path fill="#${[c.r, c.g, c.b].map((v) => v.toString(16).padStart(2, "0")).join("")}" fill-rule="evenodd" d="${d}"/>`;

/**
 * The cut-out as flat colours, light to dark so the glasses, eyes and mouth stay crisp. Each colour also covers one pixel of its
 * neighbours and a slightly smaller body lies under them all, so no hairline of the ground shows between two colours at small sizes.
 */
async function traceColours(squarePng, width, height) {
  const small = await sharp(squarePng).resize(width, height).toBuffer();
  const alpha = await sharp(small).extractChannel(3).raw().toBuffer();
  const rgb = await sharp(small).removeAlpha().median(5).raw().toBuffer();
  const colourAt = (i) => ({ r: rgb[i * 3], g: rgb[i * 3 + 1], b: rgb[i * 3 + 2] });
  const palette = paletteOf([...alpha.keys()].filter((i) => alpha[i] > 127).map(colourAt));
  const near = squareAround(width, height);
  const index = withoutSpecks(Int16Array.from(alpha, (a, i) => (a > 127 ? nearest(palette, colourAt(i)) : -1)), width, near); // -1: outside the dino
  const body = pathOf(BODY_COLOUR, traceWhere(width, height, (i) => near(i, 2).every((n) => index[n] >= 0)));
  const levels = palette.map((c, level) => pathOf(c, traceWhere(width, height, (i) => index[i] >= 0 && near(i, 1).some((n) => index[n] === level))));
  return body + levels.filter((path) => !path.includes('d=""')).join("");
}

async function serviceLogoSvg(square, size) {
  const paths = await traceColours(square, TRACE_SIDE, TRACE_SIDE);
  return `${svgOpen(size, size, `0 0 ${TRACE_SIDE} ${TRACE_SIDE}`)}<rect width="${TRACE_SIDE}" height="${TRACE_SIDE}" fill="${BACKGROUND}"/>${paths}</svg>`;
}

// ---- the one-colour dino -------------------------------------------------------------------------------------------------

/** The dino in white, everything black is cut out. Drawn by hand after the icon: horn, night hat, round glasses, smile, book. */
const INK = { width: 210, height: 220, svg: (scale) => `<svg xmlns="http://www.w3.org/2000/svg" width="${210 * scale}" height="${220 * scale}" viewBox="0 0 210 220">
<rect width="210" height="220" fill="#000"/>
<g fill="none" stroke-linecap="round" stroke-linejoin="round">
<path d="M170 92L194 104L170 122ZM164 134L186 148L154 160Z" fill="#fff" stroke="#fff" stroke-width="8"/>
<path fill="#fff" d="M36 58C38 34 48 16 58 16C68 16 76 28 78 46Z"/>
<ellipse cx="86" cy="106" rx="80" ry="66" fill="#fff" stroke="#000" stroke-width="12"/>
<ellipse cx="86" cy="106" rx="80" ry="66" fill="#fff"/>
<path fill="#fff" d="M36 58C38 34 48 16 58 16C68 16 76 28 78 46Z"/>
<path d="M92 34C98 2 150 -4 174 28C184 42 188 52 190 62L164 74Z" fill="#fff" stroke="#000" stroke-width="16"/>
<path d="M92 34C98 2 150 -4 174 28C184 42 188 52 190 62L164 74Z" fill="#fff"/>
<path d="M122 6L142 48M156 8L168 54" stroke="#000" stroke-width="9"/>
<path d="M90 34L164 68" stroke="#000" stroke-width="38"/>
<path d="M90 34L164 68" stroke="#fff" stroke-width="21"/>
<circle cx="190" cy="70" r="22" fill="#000"/><circle cx="190" cy="70" r="15" fill="#fff"/>
<circle cx="48" cy="96" r="27" stroke="#000" stroke-width="10"/><circle cx="114" cy="100" r="29" stroke="#000" stroke-width="10"/>
<path d="M75 96Q80 92 85 96" stroke="#000" stroke-width="10"/>
<path d="M37 101Q48 85 59 101M102 106Q114 88 126 106" stroke="#000" stroke-width="9"/>
<path d="M54 134Q82 146 110 134Q108 162 82 162Q56 162 54 134Z" fill="#000"/>
<path d="M84 186Q54 168 10 174L10 210Q54 206 84 218Q114 206 158 210L158 174Q114 168 84 186Z" fill="#000" stroke="#000" stroke-width="16"/>
<path d="M84 186Q54 168 10 174L10 210Q54 206 84 218Q114 206 158 210L158 174Q114 168 84 186Z" fill="#fff"/>
<path d="M84 186L84 220" stroke="#000" stroke-width="8"/>
</g></svg>` };

/** The white part of INK as one path, with its own bounding box: { d, left, top, width, height } in INK units. */
async function traceInk() {
  const width = INK.width * INK_SCALE, height = INK.height * INK_SCALE;
  const white = await sharp(Buffer.from(INK.svg(INK_SCALE))).removeAlpha().extractChannel(0).threshold(128).raw().toBuffer();
  return { d: traceWhere(width, height, (i) => white[i] > 0), ...boxOf(white, width, height) };
}

/** The one-colour dino with its box put at (x, y) and `size` high. */
function inkGroup(ink, x, y, size) {
  const k = size / ink.height;
  return `<g transform="translate(${num(x - ink.left * k, 3)} ${num(y - ink.top * k, 3)}) scale(${num(k, 6)})"><path fill="#FFFFFF" fill-rule="evenodd" d="${ink.d}"/></g>`;
}

function badge(ink) {
  const size = Math.min(BADGE, (BADGE * ink.height) / ink.width);
  const width = (ink.width * size) / ink.height;
  return `${svgOpen(BADGE, BADGE, `0 0 ${BADGE} ${BADGE}`)}${inkGroup(ink, (BADGE - width) / 2, (BADGE - size) / 2, size)}</svg>`;
}

// ---- the two files that also hold the name -------------------------------------------------------------------------------

/** Swaps the character (the one <g> before the name's path) and leaves every other byte. */
function swapCharacter(svg, group) {
  const start = svg.indexOf("<g transform="), end = svg.lastIndexOf("</g>") + "</g>".length;
  if (start < 0 || end <= start || !svg.slice(end).startsWith("<path ")) throw new Error("the character group before the name's path was not found");
  return svg.slice(0, start) + group + svg.slice(end);
}

/** make-wordmarks.mjs centres mascot and name as a pair and moves this group's x for the name's real width: the dino follows that x, not a number typed here. */
function bannerGroupX(svg) {
  const found = /<g transform="translate\(([-\d.]+) [-\d.]+\) scale\(2\.33\)">/.exec(svg);
  if (!found) throw new Error("the character group (scale 2.33) of support-banner.svg was not found");
  return Number(found[1]);
}

async function banner(art, svg) {
  const { box } = art;
  const groupX = bannerGroupX(svg), dinoLeft = BANNER.dinoLeft + (groupX - BANNER.groupX);
  const trimmed = await sharp(art.cut).extract(box).png(PNG).toBuffer();
  const height = Math.round((BANNER.dinoWidth * box.height) / box.width), top = Math.round(BANNER.centreY - height / 2);
  const traceHeight = Math.round((BANNER.traceWidth * box.height) / box.width);
  // make-wordmarks.mjs finds the character by this scale(2.33) group and moves its x, so the group keeps that shape.
  const k = BANNER.dinoWidth / BANNER.traceWidth / BANNER.groupScale;
  const inner = `<g transform="translate(${num((dinoLeft - groupX) / BANNER.groupScale, 3)} 0) scale(${num(k, 6)})">${await traceColours(trimmed, BANNER.traceWidth, traceHeight)}</g>`;
  const out = swapCharacter(svg, `<g transform="translate(${groupX} ${top}) scale(${BANNER.groupScale})">${inner}</g>`);
  const words = Buffer.from(swapCharacter(svg, ""));
  const dino = await sharp(trimmed).resize(BANNER.dinoWidth, height).png(PNG).toBuffer();
  const png = await sharp(await sharp(words).png().toBuffer()).composite([{ input: dino, left: Math.round(dinoLeft), top }]).flatten({ background: "#FFFFFF" }).removeAlpha().png(PNG).toBuffer();
  return { svg: out, png };
}

// ---- the contact sheet ---------------------------------------------------------------------------------------------------

const DARK = "#262626";
const rendered = (svg, w, h) => sharp(Buffer.from(svg), { density: 72 * Math.max(1, w / Number(/width="([\d.]+)"/.exec(svg)[1])) }).resize(w, h).png().toBuffer();
const enlarged = (png, w, h) => sharp(png).resize(w, h, { kernel: "nearest" }).png().toBuffer();

async function sheet(files, path) {
  const at = [];
  const put = async (input, left, top) => at.push({ input: await input, left, top });
  let x = 20;
  for (const size of [...PNG_SIZES].reverse()) { await put(files.get(`service-logo-${size}.png`), x, 20); x += size + 20; }
  await put(enlarged(files.get("service-logo-20.png"), 160, 160), 460, 250);
  await put(enlarged(files.get("service-logo-40.png"), 160, 160), 640, 250);
  await put(rendered(files.get("service-logo-400.svg"), 400, 400), 20, 440);
  await put(rendered(files.get("service-logo-40.svg"), 400, 400), 440, 440);
  await put(rendered(files.get("service-logo-40.svg"), 40, 40), 860, 440);
  await put(rendered(files.get("badge-40.svg"), 40, 40), 860, 500);
  await put(rendered(files.get("full-logo.svg"), 180, 20), 860, 560);
  await put(rendered(files.get("badge-40.svg"), 320, 320), 860, 600);
  await put(rendered(files.get("full-logo.svg"), 1440, 160), 20, 940);
  await put(enlarged(await rendered(files.get("full-logo.svg"), 180, 20), 1440, 160), 20, 1120);
  await put(files.get("support-banner.png"), 20, 1300);
  await put(rendered(files.get("support-banner.svg"), 800, 200), 20, 1520);
  await sharp({ create: { width: 1500, height: 1740, channels: 3, background: DARK } }).composite(at).png(PNG).toFile(path);
}

/** `--sheet` needs a file name: refuse before anything is written. */
function sheetPath() {
  const flag = process.argv.indexOf("--sheet");
  if (flag < 0) return null;
  const path = process.argv[flag + 1];
  if (!path || path.startsWith("--")) throw new Error("--sheet needs a file name: node make-sonos-logos.mjs --sheet <contact-sheet.png> (nothing was written)");
  return path;
}

async function main() {
  const sheetFile = sheetPath();
  const art = await loadArt();
  const whole = await squareOf(art, wholeView(art.box)), head = await squareOf(art, HEAD);
  const viewFor = (size) => (size <= HEAD_MAX_SIZE ? head : whole);
  const files = new Map();
  for (const size of PNG_SIZES) files.set(`service-logo-${size}.png`, await serviceLogoPng(viewFor(size), size));
  for (const size of SVG_SIZES) files.set(`service-logo-${size}.svg`, await serviceLogoSvg(viewFor(size), size));
  const ink = await traceInk();
  files.set("badge-40.svg", badge(ink));
  files.set("full-logo.svg", swapCharacter(await readFile(join(OUT, "full-logo.svg"), "utf8"), inkGroup(ink, 0, 0, FULL_LOGO.height)));
  const both = await banner(art, await readFile(join(OUT, "support-banner.svg"), "utf8"));
  files.set("support-banner.svg", both.svg);
  files.set("support-banner.png", both.png);
  for (const [name, content] of files) {
    await writeFile(join(OUT, name), content);
    console.log(`${name}  ${(Buffer.byteLength(content) / 1024).toFixed(1)} KB`);
  }
  if (sheetFile) await sheet(files, sheetFile);
}

await main();
