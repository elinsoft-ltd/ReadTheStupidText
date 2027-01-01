// Slice 801 part C: the guard that stops a publish from hiding a sound language from a reader the app minimum still allows. No network, no git: every input is passed in.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { allowedReaders, check, exceptionsFrom, hiddenProblems, minimumsFromConfig, readersByTag } from './check-hidden-packs.mjs';

const live = JSON.parse(readFileSync(new URL('./check-hidden-packs.live.json', import.meta.url), 'utf8'));
const trackedExceptions = readFileSync(new URL('../../tools/dino/reader-schema/hidden-packs.json', import.meta.url), 'utf8');

const SCHEMA_AT = { '1.140.4': null, '1.149.0': null, '1.149.10': null, '1.149.11': 2, '1.151.0': 2, '1.152.0': 3, '1.152.6': 4 };
const schemaText = (tag) => {
  const version = SCHEMA_AT[tag.replace('dino-v', '')];
  return version === null ? null : `public const int Version = ${version};`;
};
const table = readersByTag(Object.keys(SCHEMA_AT).map((version) => `dino-v${version}`), schemaText);
const config = (android, ios, windows) => ({ android: { minVersion: android }, ios: { minVersion: ios }, windows: { minVersion: windows } });
const today = minimumsFromConfig(config('1.140.4', '1.140.4', '1.149.0'));
const CURRENT = 4;

const liveStories = (books = live.books) => books.map(({ id, audio }) => ({
  id,
  audio: Object.fromEntries(Object.entries(audio).map(([language, [own, ...older]]) => [language, { 'Schema-version': own, 'Compatibility-Schema-Versions': older }])),
}));
const verdictOf = (books, current) => ({
  packs: books.flatMap(({ stem, id, audio }) => Object.entries(audio).map(([language, readers]) => ({ id, stem, language, version: 1, readers: readers.filter((reader) => reader < current) }))),
});
const verdictMap = (books, current = CURRENT) => new Map(verdictOf(books, current).packs.map((pack) => [`${pack.id}/${pack.language}`, pack]));
const contentOf = (books) => books.map(({ stem, id }) => ({ stem, id, kind: 'story' }));
const run = (overrides = {}) => hiddenProblems({
  verdict: verdictMap(live.books), live: liveStories(), books: contentOf(live.books), minimums: today, table, exceptions: exceptionsFrom(trackedExceptions), current: CURRENT, ...overrides,
});

test('the tags map to readers: 1 up to 1.149.10, 2 from 1.149.11, 3 from 1.152.0', () => {
  const byVersion = Object.fromEntries(table.map(({ version, reader }) => [version.join('.'), reader]));
  assert.deepEqual(byVersion, { '1.140.4': 1, '1.149.0': 1, '1.149.10': 1, '1.149.11': 2, '1.151.0': 2, '1.152.0': 3, '1.152.6': 4 });
});

test('no tag at all fails', () => {
  assert.throws(() => readersByTag([], () => null), /No dino-v/);
  assert.throws(() => readersByTag(['v1.2.3', 'dino-v1.2'], () => null), /No dino-v/);
});

test("today's live catalogue passes with the tracked exceptions", () => {
  assert.deepEqual(run(), []);
});

test('without the tracked exceptions the hidden reader 1 languages are named', () => {
  const found = run({ exceptions: new Set() });
  assert.ok(found.length > 0);
  assert.ok(found.every((text) => /reader 1 /.test(text)));
  assert.ok(found.some((text) => text.startsWith('ali-baba: Hindi (hi)')));
});

test('a removed exception fails', () => {
  const kept = JSON.parse(trackedExceptions);
  kept.exceptions = kept.exceptions.filter((entry) => entry.language !== 'ar');
  const found = run({ exceptions: exceptionsFrom(JSON.stringify(kept)) });
  assert.equal(found.length, 5);
  assert.ok(found.every((text) => text.includes('(ar)')));
});

test('a replay of 2026-12-31 (de fr it pl pt listed with no older reader) fails and says book, language, reader and app versions', () => {
  const book = live.books[0];
  const hidden = ['de', 'fr', 'it', 'pl', 'pt'];
  const before = { ...book, audio: Object.fromEntries(Object.entries(book.audio).map(([language, list]) => [language, hidden.includes(language) ? [2, 1] : list])) };
  const after = { ...book, audio: Object.fromEntries(Object.entries(book.audio).map(([language, list]) => [language, hidden.includes(language) ? [3] : list.map((reader) => (reader === 4 ? 3 : reader)).filter((reader) => reader <= 3)])) };
  const found = hiddenProblems({
    verdict: verdictMap([after], 3), live: liveStories([before]), books: contentOf([book]), minimums: today, table, exceptions: new Set(), current: 3,
  }).filter((text) => text.includes('German'));
  assert.equal(found.length, 2);
  const reader2 = found.find((text) => text.includes('reader 2'));
  assert.match(reader2, /^ali-baba: German \(de\) would not be listed for reader 2 \(apps 1\.149\.11 to 1\.151\.0\), which the app minimum still allows on Android, iOS, Windows\./);
  assert.match(reader2, /raise the app minimum/);
  assert.match(reader2, /hidden-packs\.json with a reason/);
  assert.ok(found.some((text) => text.includes('reader 1 (apps 1.140.4 to 1.149.10)')));
});

test('a language the verdict no longer holds, that the live list offers an allowed reader, fails', () => {
  const book = live.books[1];
  const verdict = verdictMap([{ ...book, audio: Object.fromEntries(Object.entries(book.audio).filter(([language]) => language !== 'fr')) }]);
  const found = run({ verdict, books: contentOf([book]), live: liveStories([book]) });
  assert.ok(found.length >= 3);
  assert.ok(found.every((text) => text.startsWith('ali-cogia: French (fr)') && text.includes('dropped')));
});

test('a delisted book (no content folder) is not a failure', () => {
  const book = live.books[1];
  assert.deepEqual(run({ verdict: verdictMap([]), books: [], live: liveStories([book]) }), []);
});

test('a reader below every minimum is ignored', () => {
  const book = live.books[0];
  const verdict = verdictMap([{ ...book, audio: { ...book.audio, de: [4, 2, 3] } }]);
  const strict = minimumsFromConfig(config('1.149.11', '1.149.11', '1.149.11'));
  assert.deepEqual(run({ verdict, books: contentOf([book]), live: liveStories([book]), minimums: strict }), []);
  assert.equal(run({ verdict, books: contentOf([book]), live: liveStories([book]), minimums: today }).some((text) => text.includes('(de)') && text.includes('reader 1 ')), true);
});

test('the platforms that still allow a reader are named', () => {
  const allowed = allowedReaders(table, today, CURRENT);
  const one = allowed.find((entry) => entry.reader === 1);
  assert.deepEqual(one.platforms, ['Android', 'iOS', 'Windows']);
  assert.equal(one.from, '1.140.4');
  assert.equal(one.to, '1.149.10');
  const windowsOnlyOld = allowedReaders(table, minimumsFromConfig(config('1.149.11', '1.149.11', '1.149.0')), CURRENT);
  assert.deepEqual(windowsOnlyOld.find((entry) => entry.reader === 1).platforms, ['Windows']);
});

test('an exception with no reason is an error', () => {
  assert.throws(() => exceptionsFrom(JSON.stringify({ exceptions: [{ reader: 1, language: 'hi', books: ['a'] }] })), /no reason/);
  assert.throws(() => exceptionsFrom(JSON.stringify({ exceptions: [{ reader: 1, language: 'hi', reason: '  ', books: ['a'] }] })), /no reason/);
});

test('an unreadable config fails', () => {
  assert.throws(() => minimumsFromConfig(null), /not a JSON object/);
  assert.throws(() => minimumsFromConfig({ android: { minVersion: '1.2.0' }, ios: {} }), /minVersion for ios/);
  assert.throws(() => minimumsFromConfig(config('1.2.0', 'latest', '1.2.0')), /minVersion for ios/);
});

test('check() stops when the config or the list cannot be read', async () => {
  const failing = async () => ({ ok: false, status: 503, json: async () => ({}) });
  const args = ['--reader-verdict', new URL('./check-hidden-packs.live.json', import.meta.url).pathname, '--live-file', new URL('./check-hidden-packs.live.json', import.meta.url).pathname];
  await assert.rejects(check(args, { fetchFn: failing, wait: async () => {}, tags: () => [], schema: () => null }), /could not be read after 3 tries|No dino-v|names no pack/);
});
