// Slice 509: slug, tracked short link and QR code for one ad (link format: Slice 508, worker/campaign-links.ts).
// Pure functions first; the QR functions load `qrcode` (pinned in tools/dino/promo/youtube/package.json, context7 /soldair/node-qrcode:
// toString type 'svg', toBuffer with width) only when called, so the slug and link logic runs without any install.
//
// CLI:  node campaign-link.mjs link  <target> <channel> <audience> <lang> <yymm> [n]
//       node campaign-link.mjs qr    <target> <channel> <audience> <lang> <yymm> [n] <outFolder>   (writes qr.svg and qr.png 1200 px)
//       node campaign-link.mjs row   <target> <channel> <audience> <lang> <yymm> [n] <posted> <date> <packFolder>   (prints the table row)
// A slug starting `test-` is a test link (Slice 508 counts it in `campaigns_test`); the skill's own checks use only those.

import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { mkdirSync, writeFileSync } from 'node:fs';

export const LINK_HOST = 'https://go.elinsoft.co.uk';
export const TARGETS = Object.freeze(['dino', 'play', 'ios', 'windows', 'books']);
export const TEST_PREFIX = 'test-';
export const QR_PNG_WIDTH = 1200;
const SLUG_PART = /^[a-z0-9]+$/;
const YYMM = /^\d{4}$/;
const QR_DARK = '#2b2540';
const QR_LIGHT = '#ffffff';
const QR_MARGIN = 4; // the spec's quiet zone (also the generator's default)
export const MAX_SLUG_LENGTH = 64; // worker/campaign-links.ts: a longer slug is counted as `other`
const QR_ERROR_LEVEL = 'M';

// A test link is channel `test` (slug `test-<audience>-<lang>-<yymm>`), exactly the row Slice 508 put in campaigns.md.
export function buildSlug({ channel, audience, lang, yymm, n }) {
  const parts = [channel, audience, lang, yymm];
  for (const p of parts) {
    if (typeof p !== 'string' || !SLUG_PART.test(p)) throw new Error(`slug part must be lower-case a-z0-9: ${JSON.stringify(p)}`);
  }
  if (!YYMM.test(yymm)) throw new Error(`yymm must be 4 digits: ${yymm}`);
  if (n !== undefined && n !== null && !(Number.isInteger(n) && n >= 2)) throw new Error(`n must be an integer >= 2 (the first ad has none): ${n}`);
  const slug = parts.join('-') + (n ? `-${n}` : '');
  if (slug.length > MAX_SLUG_LENGTH) throw new Error(`slug is ${slug.length} chars, the Worker allows ${MAX_SLUG_LENGTH}: shorten the audience (${slug})`);
  return slug;
}

export function parseSlug(slug) {
  const test = slug.startsWith(TEST_PREFIX);
  const pattern = /^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-(\d{4})(?:-(\d+))?$/;
  // `test-check-en-2612` has channel `test`; `test-flyer-nursery-en-2612` is a real slug with the prefix on it.
  const m = pattern.exec(slug) ?? (test ? pattern.exec(slug.slice(TEST_PREFIX.length)) : null);
  if (!m) return null;
  return { test, channel: m[1], audience: m[2], lang: m[3], yymm: m[4], n: m[5] ? Number(m[5]) : undefined };
}

// qr: true adds `?q=1`, so the Worker counts the hit as a QR scan; printed material is always qr.
export function buildLink({ target = 'dino', slug, qr = false }) {
  if (!TARGETS.includes(target)) throw new Error(`unknown target ${target}; one of ${TARGETS.join(', ')}`);
  if (!parseSlug(slug)) throw new Error(`slug does not match <channel>-<audience>-<lang>-<yymm>[-<n>]: ${slug}`);
  return `${LINK_HOST}/${target}/${slug}${qr ? '?q=1' : ''}`;
}

export function isPrintChannel(channel) {
  return channel === 'flyer' || channel === 'poster';
}

function loadQrCode() {
  const here = dirname(fileURLToPath(import.meta.url));
  const pkg = resolve(here, '../../../tools/dino/promo/youtube/package.json');
  return createRequire(pkg)('qrcode');
}

export async function qrSvg(link) {
  return loadQrCode().toString(link, { type: 'svg', margin: QR_MARGIN, errorCorrectionLevel: QR_ERROR_LEVEL, color: { dark: QR_DARK, light: QR_LIGHT } });
}

export async function qrPng(link) {
  return loadQrCode().toBuffer(link, { type: 'png', width: QR_PNG_WIDTH, margin: QR_MARGIN, errorCorrectionLevel: QR_ERROR_LEVEL, color: { dark: QR_DARK, light: QR_LIGHT } });
}

export async function writeQr(link, folder) {
  mkdirSync(folder, { recursive: true });
  writeFileSync(join(folder, 'qr.svg'), await qrSvg(link));
  writeFileSync(join(folder, 'qr.png'), await qrPng(link));
}

// One row of docs/marketing/campaigns.md (the column order is the file's header).
export function campaignRow({ slug, target, purpose = 'product', channel, audience, lang, posted, date, packFolder }) {
  const link = buildLink({ target, slug });
  const cell = (v) => String(v).replace(/\r?\n/g, ' ').replace(/\|/g, '\\|');
  const cells = [`\`${slug}\``, `\`${link}\``, target, purpose, channel, audience, lang, posted, date, packFolder].map(cell);
  return `| ${cells.join(' | ')} |`;
}

const USAGE = 'usage: link|qr|row <target> <channel> <audience> <lang> <yymm> [--n <2..>] [outFolder | posted date packFolder]';
const TRAILING = { link: 0, qr: 1, row: 3 };

// `--n <number>` is a named flag, so a numeric trailing argument is never taken for it.
export function slugArgs(a) {
  const args = [...a];
  const i = args.indexOf('--n');
  let n;
  if (i >= 0) {
    const raw = args[i + 1];
    if (!/^\d+$/.test(raw ?? '')) throw new Error(USAGE);
    n = Number(raw);
    args.splice(i, 2);
  }
  const [target, channel, audience, lang, yymm, ...trailing] = args;
  return { target, parts: { channel, audience, lang, yymm, n }, trailing };
}

async function main(argv) {
  const [cmd, ...rest] = argv;
  if (!(cmd in TRAILING)) throw new Error(USAGE);
  const { target, parts, trailing } = slugArgs(rest);
  if (!target || !parts.yymm || trailing.length !== TRAILING[cmd]) throw new Error(USAGE);
  const slug = buildSlug(parts);
  if (cmd === 'link') return console.log(buildLink({ target, slug, qr: isPrintChannel(parts.channel) }));
  if (cmd === 'qr') return writeQr(buildLink({ target, slug, qr: true }), trailing[0]);
  const [posted, date, packFolder] = trailing;
  return console.log(campaignRow({ slug, target, channel: parts.channel, audience: parts.audience, lang: parts.lang, posted, date, packFolder }));
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  main(process.argv.slice(2)).catch((e) => { console.error(e.message); process.exit(1); });
}
