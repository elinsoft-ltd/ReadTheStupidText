// Slice 671 A3: the flag strip comes from languages.json; Persian is the plain tricolour with no emblem.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { loadLanguages, flagSvg, flagInner, caption, langsComposition, gridLayout } from './build-langs.mjs';

const languages = loadLanguages();

test('one flag with a two-letter code per supported language', () => {
  assert.ok(languages.length >= 16);
  const italian = languages.find((l) => l.code === 'it');
  assert.equal(italian?.name, 'Italian');
  assert.deepEqual(italian.flag, { kind: 'v', stripes: [['#009246', 1], ['#ffffff', 1], ['#ce2b37', 1]] }, 'green, white and red vertical stripes');
  for (const l of languages) assert.match(l.code, /^[a-z]{2}$/);
  assert.equal(new Set(languages.map((l) => l.code)).size, languages.length);
});

test('Persian is green, white and red stripes with nothing drawn on them', () => {
  const fa = languages.find((l) => l.code === 'fa');
  assert.equal(fa.flag.kind, 'h');
  assert.equal(fa.flag.stripes.length, 3);
  assert.equal(fa.flag.disc, undefined);
  const inner = flagInner(fa.flag);
  assert.equal((inner.match(/<rect/g) ?? []).length, 3);
  assert.doesNotMatch(inner, /<(circle|path|polygon|text)/);
});

test('every flag draws shapes only, never text', () => {
  for (const l of languages) assert.doesNotMatch(flagSvg(l.flag), /<text/);
});

test('the caption number and the generated scene follow the data file', () => {
  const n = languages.length;
  assert.equal(caption(n), `Switch between ${n} languages`);
  const html = langsComposition(languages);
  assert.equal((html.match(/class="lg-t"/g) ?? []).length, n);
  assert.match(html, new RegExp(`<b>${n}</b> languages`));
  assert.match(html, /lg-fa/);
});

test('the grid lays out any count from the data file and stays above the bottom social zone (16 today, 22 planned)', () => {
  const extra = Array.from({ length: 22 - languages.length }, (_, i) => ({ code: `x${String.fromCharCode(97 + i)}`, name: `Extra ${i}`, flag: { kind: 'h', stripes: [['#c00', 1], ['#fff', 1]] } }));
  const many = [...languages, ...extra];
  assert.equal(many.length, 22);
  assert.equal(gridLayout(16).cols * gridLayout(16).rows, 16, '16 flags are a full 4 x 4 grid: no short last row');
  for (const count of [languages.length, 15, 16, 22, 30]) {
    const g = gridLayout(count);
    assert.ok(g.bottom <= 1640, `${count} flags end at ${g.bottom}`);
    assert.ok(g.cols * g.rows >= count);
  }
  const html = langsComposition(many);
  assert.equal((html.match(/class="lg-t"/g) ?? []).length, 22);
  assert.match(html, /<b>22<\/b> languages/);
  assert.match(html, /repeat\(6, 1fr\)/);
});
