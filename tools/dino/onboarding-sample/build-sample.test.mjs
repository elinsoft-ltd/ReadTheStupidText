// Slice 701 part B: the sample builder on a made-up book folder (the real page against the real book is OnboardingSampleTests in the Dino suite).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { FIRST_LINE, MAX_BYTES, build, checkSize, lineText, speakerOf } from './build-sample.mjs';

const EN = [[1, 'Before.'], [2, FIRST_LINE], [3, 'Knock!'], [4, 'Let me in!'], [4, 'said Wolf.'], [5, 'No!'], [5, 'said Pip.'], [6, 'After.']];
const manifest = (rows, mark) => ({ entries: rows.map(([sentence, text], index) => ({ index, sentence, text, clip: `${mark}${index}.m4a` })) });

function bookFolder() {
  const folder = mkdtempSync(join(tmpdir(), 'onboarding-sample-'));
  const write = (path, value) => writeFileSync(join(folder, path), typeof value === 'string' ? value : JSON.stringify(value));
  for (const dir of ['audio/en', 'audio/fa', 'translations', 'pictures']) mkdirSync(join(folder, dir), { recursive: true });
  write('book.json', { id: 'abc', version: 7 });
  const fa = [[1, 'b'], [2, 'f1'], [3, 'f2'], [4, 'tagW'], [4, 'quoteW'], [5, 'tagP'], [5, 'quoteP'], [6, 'a']]; // Farsi reads the tag first
  for (const [language, rows] of [['en', EN], ['fa', fa]]) {
    write(`audio/${language}/manifest.json`, manifest(rows, language));
    rows.forEach((_, i) => write(`audio/${language}/${language}${i}.m4a`, `${language} clip ${i}`));
  }
  write('translations/fa.json', { [FIRST_LINE]: 'f1', 'Knock!': 'f2', 'Let me in! ‖ said Wolf.': 'tagW «quoteW»', 'No! ‖ said Pip.': 'tagP «quoteP»' });
  return folder;
}

test('every file is written under the app\'s prefix, so no platform has to rename it, and sample.json keeps the plain clip names', () => {
  const content = bookFolder();
  const out = join(content, 'out');
  try {
    build(content, out, (_, to) => writeFileSync(to, 'picture'));
    const files = readdirSync(out);
    assert.deepEqual(files.filter((f) => !f.startsWith('onboarding-')), []);
    assert.ok(files.includes('onboarding-sample.json') && files.includes('onboarding-page.jpg'), files.join(' '));
  } finally {
    rmSync(content, { recursive: true });
  }
});

test('the page of every language is copied with flat names, its clips in the order they are read', () => {
  const content = bookFolder();
  const out = join(content, 'out');
  try {
    const { languages } = build(content, out, (_, to) => writeFileSync(to, 'picture'));
    const sample = JSON.parse(readFileSync(join(out, 'onboarding-sample.json'), 'utf8'));
    assert.deepEqual(languages, ['en', 'fa']);
    assert.equal(sample.story, 'abc');
    assert.equal(sample.page, 5);
    assert.deepEqual(sample.languages.en.map((l) => l.speaker), [null, null, 'Wolf', 'Pip']);
    assert.equal(sample.languages.en[3].text, '“No!” said Pip.');
    assert.equal(sample.languages.fa[2].text, 'tagW «quoteW»');
    assert.equal(sample.languages.fa[2].speaker, 'Wolf');
    assert.deepEqual(sample.languages.fa[2].clips, ['fa-3.m4a', 'fa-4.m4a']);
    assert.equal(readFileSync(join(out, 'onboarding-fa-3.m4a'), 'utf8'), 'fa clip 3');
    assert.equal(readdirSync(out).length, 2 * 6 + 2);
  } finally {
    rmSync(content, { recursive: true });
  }
});

test('a language without whole lines shows its pieces with a space, and a missing translation stops the build', () => {
  const words = { 'No!': 'Nein!', 'said Pip.': 'sagte Pip.' };
  assert.equal(lineText(['No!', 'said Pip.'], words), 'Nein! sagte Pip.');
  assert.throws(() => lineText(['Yes!'], words), /no translation/);
});

test('only a "said X." piece names a speaker', () => {
  assert.equal(speakerOf(['No!', 'said Pip.']), 'Pip');
  assert.equal(speakerOf(['He said nothing.']), null);
});

test('a sample over the size limit stops the build', () => {
  assert.equal(checkSize(MAX_BYTES - 1), MAX_BYTES - 1);
  assert.throws(() => checkSize(MAX_BYTES), /must stay under/);
});
