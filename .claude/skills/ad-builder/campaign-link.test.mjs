import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';
import { TARGETS, slugArgs, buildSlug, parseSlug, buildLink, campaignRow, isPrintChannel, qrSvg, qrPng } from './campaign-link.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const qrAvailable = (() => {
  try { createRequire(resolve(here, '../../../tools/dino/promo/youtube/package.json'))('qrcode'); return true; } catch { return false; }
})();

test('slug is channel-audience-lang-yymm with an optional -n from 2', () => {
  assert.equal(buildSlug({ channel: 'flyer', audience: 'nursery', lang: 'en', yymm: '2612' }), 'flyer-nursery-en-2612');
  assert.equal(buildSlug({ channel: 'fb', audience: 'persianparents', lang: 'fa', yymm: '2612', n: 2 }), 'fb-persianparents-fa-2612-2');
});

test('slug parts must be lower-case a-z0-9, yymm four digits, n an integer >= 2', () => {
  assert.throws(() => buildSlug({ channel: 'Flyer', audience: 'a', lang: 'en', yymm: '2612' }));
  assert.throws(() => buildSlug({ channel: 'fly-er', audience: 'a', lang: 'en', yymm: '2612' }));
  assert.throws(() => buildSlug({ channel: 'flyer', audience: '', lang: 'en', yymm: '2612' }));
  assert.throws(() => buildSlug({ channel: 'flyer', audience: 'a', lang: 'en', yymm: '26' }));
  assert.throws(() => buildSlug({ channel: 'flyer', audience: 'a', lang: 'en', yymm: '2612', n: 1 }));
});

test('slug over the Worker 64-char limit is refused, exactly 64 is allowed', () => {
  const base = { channel: 'flyer', lang: 'en', yymm: '2612' }; // 'flyer-' + audience + '-en-2612' = 14 + audience
  assert.equal(buildSlug({ ...base, audience: 'a'.repeat(50) }).length, 64);
  assert.throws(() => buildSlug({ ...base, audience: 'a'.repeat(51) }), /64/);
  assert.throws(() => buildSlug({ ...base, audience: 'a'.repeat(45), n: 12345 }), /64/);
});

test('parseSlug splits a slug and flags test links; it matches Slice 508 test row', () => {
  assert.deepEqual(parseSlug('fb-persianparents-fa-2612-2'), { test: false, channel: 'fb', audience: 'persianparents', lang: 'fa', yymm: '2612', n: 2 });
  assert.equal(parseSlug('test-check-en-2612').test, true);
  assert.equal(parseSlug('flyer-nursery-en'), null);
});

test('link is go.elinsoft.co.uk/<target>/<slug>; qr adds ?q=1', () => {
  const slug = 'flyer-nursery-en-2612';
  assert.equal(buildLink({ slug }), 'https://go.elinsoft.co.uk/dino/flyer-nursery-en-2612');
  assert.equal(buildLink({ target: 'play', slug, qr: true }), 'https://go.elinsoft.co.uk/play/flyer-nursery-en-2612?q=1');
  for (const t of TARGETS) assert.match(buildLink({ target: t, slug }), new RegExp(`/${t}/${slug}$`));
});

test('link refuses cv (career is not this skill), unknown targets and bad slugs', () => {
  assert.throws(() => buildLink({ target: 'cv', slug: 'flyer-a-en-2612' }));
  assert.throws(() => buildLink({ target: 'nope', slug: 'flyer-a-en-2612' }));
  assert.throws(() => buildLink({ slug: 'not a slug' }));
});

test('flyers and posters are print channels, social posts are not', () => {
  assert.equal(isPrintChannel('flyer'), true);
  assert.equal(isPrintChannel('poster'), true);
  assert.equal(isPrintChannel('fb'), false);
});

test('campaign row follows the campaigns.md column order', () => {
  const row = campaignRow({ slug: 'flyer-nursery-en-2612', target: 'dino', channel: 'flyer', audience: 'nursery', lang: 'en', posted: 'handed out at a nursery', date: '2026-12', packFolder: 'docs/marketing/packs/flyer-nursery-en-2612/' });
  assert.equal(row, '| `flyer-nursery-en-2612` | `https://go.elinsoft.co.uk/dino/flyer-nursery-en-2612` | dino | product | flyer | nursery | en | handed out at a nursery | 2026-12 | docs/marketing/packs/flyer-nursery-en-2612/ |');
});

test('campaign row escapes pipes and newlines in free-text cells', () => {
  const row = campaignRow({ slug: 'flyer-nursery-en-2612', target: 'dino', channel: 'flyer', audience: 'nursery', lang: 'en', posted: 'a | b\nc', date: '2026-12', packFolder: 'x/' });
  assert.equal(row.split(/(?<!\\)\|/).length, 12);
  assert.ok(!row.includes('\n'));
});

test('slugArgs takes n only from --n, so a numeric trailing argument stays a trailing argument', () => {
  const a = slugArgs(['dino', 'flyer', 'nursery', 'en', '2612', '2026', '2026-12', 'docs/x/']);
  assert.equal(a.parts.n, undefined);
  assert.deepEqual(a.trailing, ['2026', '2026-12', 'docs/x/']);
  const b = slugArgs(['dino', 'flyer', 'nursery', 'en', '2612', '--n', '2', 'out']);
  assert.equal(b.parts.n, 2);
  assert.deepEqual(b.trailing, ['out']);
  assert.throws(() => slugArgs(['dino', 'flyer', 'nursery', 'en', '2612', '--n']), /usage/);
});

test('CLI: unknown command and missing trailing arguments print usage', () => {
  const cli = resolve(here, 'campaign-link.mjs');
  const run = (...args) => spawnSync(process.execPath, [cli, ...args], { encoding: 'utf8' });
  assert.match(run('nope', 'dino').stderr, /usage/);
  assert.match(run('qr', 'dino', 'flyer', 'nursery', 'en', '2612').stderr, /usage/);
  assert.match(run('row', 'dino', 'flyer', 'nursery', 'en', '2612', 'posted').stderr, /usage/);
  const ok = run('row', 'dino', 'flyer', 'nursery', 'en', '2612', '2026', '2026-12', 'docs/x/');
  assert.equal(ok.status, 0);
  assert.match(ok.stdout, /^\| `flyer-nursery-en-2612` .* \| 2026 \| 2026-12 \| docs\/x\/ \|/);
});

test('qr svg and 1200 px png (needs qrcode from tools/dino/promo/youtube)', { skip: !qrAvailable && 'qrcode not installed (npm ci in tools/dino/promo/youtube)' }, async () => {
  const link = buildLink({ slug: 'test-check-en-2612', qr: true });
  assert.match(await qrSvg(link), /^<\?xml|^<svg/);
  const png = await qrPng(link);
  assert.deepEqual([...png.subarray(0, 4)], [0x89, 0x50, 0x4e, 0x47]);
  assert.equal(png.readUInt32BE(16), 1200);
  assert.equal(png.readUInt32BE(20), 1200);
});
