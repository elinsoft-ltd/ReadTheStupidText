// Put the real QR code into the empty white square ChatGPT left on a flyer, check it scans and prints big enough,
// then write flyer.png (or flyer.jpg q95 when the PNG would pass 15 MB) and flyer.pdf. Slice 509.
// Usage (run from the repo root):
//   node .claude/skills/ad-builder/place-qr.mjs <packDir> <link> [--page A5|A4] [--src <picture.png>] [--rebuild]
//   packDir holds qr.png (1200 px) and, by default, chatgpt.png; --src names the picture to use instead (for
//   example the 4x upscaled copy in a work folder). --rebuild keeps the QR already in packDir/flyer.jpg|png and only
//   checks it and rebuilds flyer.pdf.
// Page: A5 = 148 x 210 mm + 3 mm bleed = 154 x 216 mm; A4 = 210 x 297 + bleed = 216 x 303 mm. The whole picture is fitted
// inside the page (never cropped); the leftover strip is filled with the colour at the picture's edge.
// Checks before anything is written, run on the encoded bytes (PNG or JPEG decoded again): the QR decodes to <link> and its
// dark area prints at least 25 mm wide. Quiet zone: 4 modules, or 3 with a printed warning, never fewer. When that check
// fails the script exits 1 and removes flyer.png, flyer.jpg and flyer.pdf from packDir (no stale files stay); a usage or
// input error (bad --page, missing --src) exits 1 without touching any file.
// Dependencies (pngjs, jsqr, jpeg-js, pdf-lib) are read from <cwd>/tmp/node_modules: see SKILL.md for the install line.
import { readFileSync, writeFileSync, rmSync, existsSync } from 'node:fs';
import { resolve, basename } from 'node:path';
import { createRequire } from 'node:module';

const req = createRequire(resolve(process.cwd(), 'tmp', 'x.js'));
const { PNG } = req('pngjs');
const jsQR = req('jsqr');
const jpeg = req('jpeg-js');
const { PDFDocument, rgb } = req('pdf-lib');

export const PAGES = { A5: { w: 154, h: 216 }, A4: { w: 216, h: 303 } }; // mm, trim plus 3 mm bleed
export const MIN_QR_MM = 25;
const QUIET_ZONES = [4, 3]; // modules; 4 is the spec's, 3 only with a printed warning, never fewer
const MAX_PNG_BYTES = 15 * 1024 * 1024;
const JPEG_QUALITY = 95;
const MM_PER_PT = 25.4 / 72;
const WHITE = 248;
const isWhite = (d, i) => d[i] >= WHITE && d[i + 1] >= WHITE && d[i + 2] >= WHITE;

function whiteMask(img) {
  const m = new Uint8Array(img.width * img.height);
  for (let p = 0; p < m.length; p++) m[p] = isWhite(img.data, p * 4) ? 1 : 0;
  return m;
}

function component(mask, w, h, start, seen) {
  const stack = [start]; seen[start] = 1;
  let x0 = w, y0 = h, x1 = 0, y1 = 0, n = 0;
  while (stack.length) {
    const p = stack.pop(); const x = p % w, y = (p / w) | 0; n++;
    x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y);
    for (const q of [p - 1, p + 1, p - w, p + w]) {
      if (q < 0 || q >= mask.length || seen[q] || !mask[q]) continue;
      if ((q === p - 1 && x === 0) || (q === p + 1 && x === w - 1)) continue;
      seen[q] = 1; stack.push(q);
    }
  }
  return { x0, y0, x1, y1, n, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

// The square: bbox nearly square, 12-35% of the page width, in the lower 45%, almost fully white (rounded corners allowed).
export function findSquare(img) {
  const { width: w, height: h } = img; const mask = whiteMask(img); const seen = new Uint8Array(mask.length);
  let best = null;
  for (let p = Math.floor(h * 0.55) * w; p < mask.length; p++) {
    if (!mask[p] || seen[p]) continue;
    const c = component(mask, w, h, p, seen);
    const ratio = c.w / c.h, fill = c.n / (c.w * c.h);
    if (ratio < 0.9 || ratio > 1.1 || c.w < w * 0.12 || c.w > w * 0.35 || fill < 0.9) continue;
    if (!best || c.n > best.n) best = c;
  }
  if (!best) throw new Error('no empty white square found in the lower part of the picture');
  return best;
}

function sample(src, u, v) { // bilinear, src is a PNG
  const x = Math.min(src.width - 1.001, Math.max(0, u)), y = Math.min(src.height - 1.001, Math.max(0, v));
  const x0 = x | 0, y0 = y | 0, fx = x - x0, fy = y - y0, out = [0, 0, 0];
  for (let c = 0; c < 3; c++) {
    const g = (xx, yy) => src.data[(yy * src.width + xx) * 4 + c];
    out[c] = g(x0, y0) * (1 - fx) * (1 - fy) + g(x0 + 1, y0) * fx * (1 - fy) + g(x0, y0 + 1) * (1 - fx) * fy + g(x0 + 1, y0 + 1) * fx * fy;
  }
  return out;
}

// Dark-area box of qr.png as a fraction of its width, and the module count (the generator's quiet zone is 4 modules each side).
export function qrGeometry(qr) {
  let x0 = qr.width, x1 = 0;
  for (let y = 0; y < qr.height; y++) for (let x = 0; x < qr.width; x++) {
    if (qr.data[(y * qr.width + x) * 4] < 128) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); }
  }
  const dark = (x1 - x0 + 1) / qr.width;
  return { dark, modules: Math.round(8 * dark / (1 - dark)) };
}

// quiet = modules of white kept round the dark area (4 = the whole qr.png; less crops qr.png's quiet zone, the white square
// around it supplies the rest).
export function placeQr(img, qr, sq, quiet = 4) {
  const inset = 2, size = Math.min(sq.w, sq.h) - inset * 2; // keep the white rim of the square
  const { modules } = qrGeometry(qr);
  const keep = (modules + 2 * quiet) / (modules + 8), off = (1 - keep) / 2; // visible part of qr.png
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const u = (off + (x + 0.5) / size * keep) * qr.width - 0.5, v = (off + (y + 0.5) / size * keep) * qr.height - 0.5;
    const [r, g, b] = sample(qr, u, v);
    const i = ((sq.y0 + inset + y) * img.width + sq.x0 + inset + x) * 4;
    img.data[i] = r; img.data[i + 1] = g; img.data[i + 2] = b; img.data[i + 3] = 255;
  }
}

export const mmPerPixel = (img, page) => Math.min(page.w / img.width, page.h / img.height);

// Decode the QR and measure its dark area (finder-to-finder width) in printed millimetres.
export function checkQr(img, link, page) {
  const got = jsQR(new Uint8ClampedArray(img.data), img.width, img.height);
  if (!got) return { ok: false, why: 'the QR does not decode' };
  if (got.data !== link) return { ok: false, why: `the QR decodes to ${got.data}, not the link` };
  const { topLeftCorner: a, topRightCorner: b, bottomLeftCorner: c } = got.location;
  const px = (Math.hypot(b.x - a.x, b.y - a.y) + Math.hypot(c.x - a.x, c.y - a.y)) / 2;
  const mm = px * mmPerPixel(img, page);
  return { ok: mm >= MIN_QR_MM, mm, why: `the printed QR is ${mm.toFixed(1)} mm wide, under ${MIN_QR_MM} mm` };
}

// Median colour of the picture's outer 3 px, one colour per side that the page leaves a strip beside:
// { byHeight, first } = left (or top) edge, { second } = right (or bottom) edge.
export function edgeColours(img, page) {
  const byHeight = page.h / img.height <= page.w / img.width; // fitted by height: strips left and right
  const edge = () => ({ hist: [new Uint32Array(256), new Uint32Array(256), new Uint32Array(256)], n: 0 });
  const [a, b] = [edge(), edge()];
  const add = (e, x, y) => { const i = (y * img.width + x) * 4; for (let c = 0; c < 3; c++) e.hist[c][img.data[i + c]]++; e.n++; };
  if (byHeight) for (let y = 0; y < img.height; y++) for (let x = 0; x < 3; x++) { add(a, x, y); add(b, img.width - 1 - x, y); }
  else for (let x = 0; x < img.width; x++) for (let y = 0; y < 3; y++) { add(a, x, y); add(b, x, img.height - 1 - y); }
  const median = (e) => e.hist.map((h) => { let s = 0, v = 0; while (s + h[v] < e.n / 2) s += h[v++]; return v; });
  return { byHeight, first: median(a), second: median(b) };
}

function encodeBest(img) { // PNG unless over 15 MB, then JPEG q95
  const png = PNG.sync.write(img);
  if (png.length <= MAX_PNG_BYTES) return { name: 'flyer.png', bytes: png, kind: 'png' };
  const jpg = jpeg.encode({ data: img.data, width: img.width, height: img.height }, JPEG_QUALITY).data;
  return { name: 'flyer.jpg', bytes: Buffer.from(jpg), kind: 'jpg' };
}

async function pdfBytes(img, file, page) {
  const doc = await PDFDocument.create();
  const pw = page.w / MM_PER_PT, ph = page.h / MM_PER_PT; // points
  const p = doc.addPage([pw, ph]);
  const { byHeight, first, second } = edgeColours(img, page);
  const col = ([r, g, b]) => rgb(r / 255, g / 255, b / 255);
  if (byHeight) { // left half takes the left edge colour, right half the right edge colour
    p.drawRectangle({ x: 0, y: 0, width: pw / 2, height: ph, color: col(first) });
    p.drawRectangle({ x: pw / 2, y: 0, width: pw / 2, height: ph, color: col(second) });
  } else { // PDF y runs upwards: the top half takes the top edge colour
    p.drawRectangle({ x: 0, y: ph / 2, width: pw, height: ph / 2, color: col(first) });
    p.drawRectangle({ x: 0, y: 0, width: pw, height: ph / 2, color: col(second) });
  }
  const scale = Math.min(pw / img.width, ph / img.height);
  const w = img.width * scale, h = img.height * scale;
  const pic = file.kind === 'png' ? await doc.embedPng(file.bytes) : await doc.embedJpg(file.bytes);
  p.drawImage(pic, { x: (pw - w) / 2, y: (ph - h) / 2, width: w, height: h });
  return doc.save();
}

const decodeBytes = ({ kind, bytes }) => kind === 'png'
  ? PNG.sync.read(bytes)
  : (({ width, height, data }) => ({ width, height, data }))(jpeg.decode(bytes, { useTArray: true, formatAsRGBA: true, maxMemoryUsageInMB: 2048 }));
const readImage = (path) => decodeBytes({ kind: /\.jpe?g$/i.test(path) ? 'jpg' : 'png', bytes: readFileSync(path) });

// An argument or input error exits before any file is touched; only a failed QR check removes stale outputs.
class CheckError extends Error {}

function optionValue(argv, i) {
  if (i + 1 >= argv.length || argv[i + 1].startsWith('--')) throw new Error(`${argv[i]} needs a value`);
  return argv[i + 1];
}

function parseArgs(argv) {
  const pos = [], o = { page: 'A5', src: null, rebuild: false };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--page') o.page = optionValue(argv, i++).toUpperCase();
    else if (argv[i] === '--src') o.src = optionValue(argv, i++);
    else if (argv[i] === '--rebuild') o.rebuild = true;
    else pos.push(argv[i]);
  }
  return { dir: pos[0] && resolve(pos[0]), link: pos[1], ...o };
}

function removeOutputs(dir, names) { for (const n of names) rmSync(resolve(dir, n), { force: true }); }

// Try quiet zones 4, 3, 2 modules: the first that decodes and prints >= 25 mm wins.
// The check runs on the bytes that will be written (the PNG or JPEG q95 decoded again), not on the raw pixels.
function placeAndCheck(base, qr, link, page, name) {
  const sq = findSquare(base); let last;
  for (const quiet of QUIET_ZONES) {
    const img = { width: base.width, height: base.height, data: Buffer.from(base.data) };
    placeQr(img, qr, sq, quiet);
    const file = encodeBest(img);
    last = checkQr(decodeBytes(file), link, page);
    if (!last.ok) continue;
    if (quiet < 4) console.warn(`WARNING: ${name}: quiet zone cut from 4 to ${quiet} modules to reach ${MIN_QR_MM} mm; some scanners are less reliable with it, say so in post.md`);
    return { img, file, sq, quiet, ...last };
  }
  throw new CheckError(`${last.why} (quiet zones ${QUIET_ZONES.join(' and ')} modules tried, never fewer than ${QUIET_ZONES.at(-1)}: the white square is too small, ask ChatGPT for a bigger one)`);
}

function rebuildInput(dir, link, page) {
  const name = ['flyer.jpg', 'flyer.png'].find((n) => existsSync(resolve(dir, n)));
  if (!name) throw new Error('--rebuild needs flyer.jpg or flyer.png in the pack folder');
  const bytes = readFileSync(resolve(dir, name)), img = readImage(resolve(dir, name)), c = checkQr(img, link, page);
  if (!c.ok) throw new CheckError(c.why);
  return { img, file: { kind: name.endsWith('jpg') ? 'jpg' : 'png', bytes }, note: `${c.mm.toFixed(1)} mm QR` };
}

function placeInput(dir, src, link, page) {
  const base = readImage(src ? resolve(src) : resolve(dir, 'chatgpt.png'));
  const r = placeAndCheck(base, PNG.sync.read(readFileSync(resolve(dir, 'qr.png'))), link, page, basename(dir));
  return { img: r.img, file: r.file, note: `square ${r.sq.w}x${r.sq.h} at ${r.sq.x0},${r.sq.y0}; ${r.mm.toFixed(1)} mm QR, quiet zone ${r.quiet} modules` };
}

async function main() {
  const { dir, link, page: pageName, src, rebuild } = parseArgs(process.argv.slice(2));
  const page = PAGES[pageName];
  if (!dir || !link || !page) throw new Error('usage: place-qr.mjs <packDir> <link> [--page A5|A4] [--src picture.png] [--rebuild]');
  const { img, file, note } = rebuild ? rebuildInput(dir, link, page) : placeInput(dir, src, link, page);
  const pdf = await pdfBytes(img, file, page); // every check has passed: now write
  if (!rebuild) removeOutputs(dir, ['flyer.png', 'flyer.jpg']);
  if (!rebuild) writeFileSync(resolve(dir, file.name), file.bytes);
  writeFileSync(resolve(dir, 'flyer.pdf'), pdf);
  const k = mmPerPixel(img, page);
  console.log(`ok: ${note}; picture ${img.width}x${img.height}px placed whole at ${(img.width * k).toFixed(1)}x${(img.height * k).toFixed(1)} mm on a ${page.w}x${page.h} mm ${pageName} page; the link decodes; ${rebuild ? 'flyer.pdf rebuilt' : `${file.name} and flyer.pdf written`}`);
}

if (process.argv[1] && import.meta.url.endsWith(process.argv[1].replace(/\\/g, '/').split('/').pop())) {
  let parsed = { dir: null, rebuild: false };
  try { parsed = parseArgs(process.argv.slice(2)); } catch (e) { console.error(`FAILED: ${e.message}`); process.exit(1); }
  const { dir, rebuild } = parsed;
  main().catch((e) => {
    console.error(`FAILED: ${e.message}`);
    if (dir && e instanceof CheckError) removeOutputs(dir, rebuild ? ['flyer.pdf'] : ['flyer.png', 'flyer.jpg', 'flyer.pdf']);
    process.exit(1);
  });
}
