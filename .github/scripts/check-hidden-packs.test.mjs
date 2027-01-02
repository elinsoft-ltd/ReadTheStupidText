// Slice 801 part C: the guard that stops a publish from hiding a sound language from a reader the app minimum still allows. No network, no git: every input is passed in.
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { allowedReaders, allowedText, check, countsWith, readBookEditions, exceptionsFrom, hiddenProblems, minimumsFromConfig, previewReadBackProblems, readBack, readersByTag, schemaAtTag } from './check-hidden-packs.mjs';
import { assertPreviewInBucket, liveFromApi, previewGaps } from './publish-store-books.mjs';
import { fileURLToPath } from 'node:url';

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
  const args = ['--reader-verdict', fileURLToPath(new URL('./check-hidden-packs.live.json', import.meta.url)), '--live-file', fileURLToPath(new URL('./check-hidden-packs.live.json', import.meta.url))];
  await assert.rejects(check(args, { fetchFn: failing, wait: async () => {}, tags: () => [], schema: () => null }), /could not be read after 3 tries|No dino-v|names no pack/);
});

// ---- Slice 801 C6: a failed git read stops the check ----

const gitRunner = (answers) => (_cmd, args) => {
  const answer = answers[args[0]];
  if (answer instanceof Error) throw answer;
  return answer;
};

test('C6: a tag that holds no ReaderSchema.cs is reader 1, a tag that holds it is read', () => {
  assert.equal(schemaAtTag('dino-v1.0.0', gitRunner({ 'ls-tree': '', show: 'never' })), null);
  assert.equal(schemaAtTag('dino-v1.2.0', gitRunner({ 'ls-tree': 'src/x.cs\n', show: 'public const int Version = 3;' })), 'public const int Version = 3;');
});

test('C6: a failing git command throws, naming the tag and saying the publish stops', () => {
  assert.throws(() => schemaAtTag('dino-v1.2.0', gitRunner({ 'ls-tree': new Error('fatal: bad object') })), /dino-v1\.2\.0.*publish stops/s);
  assert.throws(() => schemaAtTag('dino-v1.2.0', gitRunner({ 'ls-tree': 'src/x.cs\n', show: new Error('fatal: cannot read') })), /dino-v1\.2\.0.*publish stops/s);
});

test('C6: a ReaderSchema.cs with no readable version throws instead of counting as reader 1', () => {
  assert.throws(() => readersByTag(['dino-v1.2.0'], () => 'public const string Nothing = "x";'), /dino-v1\.2\.0.*publish stops/s);
});

// ---- Slice 801 C7: the meta.json to be sent ----

const ID = live.books[0].id;
const liveAudio = Object.keys(live.books[0].audio);
const exceptionsFile = fileURLToPath(new URL('../../tools/dino/reader-schema/hidden-packs.json', import.meta.url));
const CHECK_OPTIONS = { tags: () => Object.keys(SCHEMA_AT).map((version) => `dino-v${version}`), schema: (tag) => schemaText(tag), wait: async () => {}, readBooks: () => contentOf([live.books[0]]) };
const olderOf = (language) => live.books[0].audio[language].slice(1);
const builtMeta = (languages) => JSON.stringify({ version: 1, audio: Object.fromEntries(languages.map((language) => [language, { version: 1, bytes: 10, 'Schema-version': CURRENT }])) });
const verdictJson = (languages, readersOf) => JSON.stringify({ packs: languages.map((language) => ({ id: ID, stem: 'ali-baba', language, version: 1, readers: readersOf(language) })) });

async function inTempFolder(metaText, verdictText, body) {
  const dir = mkdtempSync(join(tmpdir(), 'hidden-meta-'));
  const paths = { metaPath: join(dir, 'meta.json'), verdictPath: join(dir, 'verdict.json'), configPath: join(dir, 'config.json'), livePath: join(dir, 'live.json') };
  writeFileSync(paths.metaPath, metaText);
  writeFileSync(paths.verdictPath, verdictText);
  writeFileSync(paths.configPath, JSON.stringify(config('1.140.4', '1.140.4', '1.149.0')));
  writeFileSync(paths.livePath, JSON.stringify({ stories: liveStories([live.books[0]]) }));
  try { return await body(paths); } finally { rmSync(dir, { recursive: true, force: true }); }
}
const metaArgs = ({ metaPath, verdictPath, configPath, livePath }, id = ID) => ['--meta', metaPath, '--id', id, '--reader-verdict', verdictPath, '--live-file', livePath, '--config-file', configPath, '--exceptions', exceptionsFile];

// ---- Slice 806 A6: a book that has an edition keeps each schema's language from that edition ----

const replay = () => {
  const book = live.books[0];
  const hidden = ['de', 'fr', 'it', 'pl', 'pt'];
  const before = { ...book, audio: Object.fromEntries(Object.entries(book.audio).map(([language, list]) => [language, hidden.includes(language) ? [2, 1] : list])) };
  const after = { ...book, audio: Object.fromEntries(Object.entries(book.audio).map(([language, list]) => [language, hidden.includes(language) ? [3] : list.map((reader) => (reader === 4 ? 3 : reader)).filter((reader) => reader <= 3)])) };
  return (counts) => hiddenProblems({ verdict: verdictMap([after], 3), live: liveStories([before]), books: contentOf([book]), minimums: today, table, exceptions: new Set(), current: 3, ...(counts ? { counts } : {}) });
};
const editionWith = (deReaders) => ({ id: '20270101T100000Z', version: 1, formatVersion: 1, bytes: null, hdBytes: null, quickBytes: null, preview: null, audio: { de: { version: 1, 'Schema-version': deReaders[0], 'Compatibility-Schema-Versions': deReaders.slice(1) } } });
const germanLines = (found) => found.filter((text) => text.includes('German'));

test('A6: a book with no edition is exactly as strict as before (the default and an empty table)', () => {
  const strict = replay()();
  assert.equal(germanLines(strict).length, 2);
  assert.deepEqual(replay()(countsWith({})), strict);
  assert.deepEqual(replay()(countsWith({ [ID]: [] })), strict);
});

test('A6: a book with an edition fails only for a schema that reads the language in its own edition', () => {
  const both = germanLines(replay()(countsWith({ [ID]: [editionWith([2, 1])] })));
  assert.equal(both.length, 2, 'both readers read German in that edition, so losing it still fails');
  const onlyOne = germanLines(replay()(countsWith({ [ID]: [editionWith([1])] })));
  assert.equal(onlyOne.length, 1);
  assert.match(onlyOne[0], /reader 1 /);
  const nobody = germanLines(replay()(countsWith({ [ID]: [editionWith([3])] })));
  assert.deepEqual(nobody, [], 'neither reader 1 nor 2 ever read German in its edition: nothing is lost');
});

test('A6: another book\'s edition never relaxes this book', () => {
  assert.equal(germanLines(replay()(countsWith({ [BOOK_ID]: [editionWith([3])] }))).length, 2);
});

const fetchHeld = (names) => async () => ({ ok: true, status: 200, json: async () => ({ result: names.map((name) => ({ key: `dinoreader/stories/${ID}/${name}`, size: 1 })), result_info: { cursor: '' } }) });
const CREDS = { CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'acc' };
const EDITION_FILES = ['story-v1.dino', 'audio-de-v1.zip', 'edition-20270101T100000Z.json'];
const editionText = JSON.stringify({ editionFormat: 1, version: 1, formatVersion: 1, bytes: null, hdBytes: null, quickBytes: null, preview: null, audio: { de: { version: 1, 'Schema-version': 1, 'Compatibility-Schema-Versions': [] } } });

test('A6: the editions are read from the bucket listing; no credentials and no held file means the rule of today, without a warning', async () => {
  const warnings = [];
  const warn = (text) => warnings.push(text);
  const found = await readBookEditions([], { env: CREDS, fetchFn: fetchHeld(EDITION_FILES), readObject: async () => editionText, warn });
  assert.deepEqual(Object.keys(found), [ID]);
  assert.equal(found[ID][0].audio.de.version, 1);
  assert.deepEqual(await readBookEditions([], { env: {}, warn }), {});
  assert.deepEqual(warnings, []);
});

test('A6: an unreadable bucket, or an unreadable, broken or incomplete edition file, is strict and says so', async () => {
  const warnings = [];
  const warn = (text) => warnings.push(text);
  assert.deepEqual(await readBookEditions([], { env: CREDS, fetchFn: async () => ({ ok: false, status: 500 }), warn }), {});
  assert.match(warnings.at(-1), /editions could not be read.*strictly/);
  assert.deepEqual(await readBookEditions([], { env: CREDS, fetchFn: fetchHeld(EDITION_FILES), readObject: async () => { throw new Error('R2 down'); }, warn }), {});
  assert.match(warnings.at(-1), /editions could not be read|unreadable or incomplete/);
  assert.deepEqual(await readBookEditions([], { env: CREDS, fetchFn: fetchHeld(EDITION_FILES), readObject: async () => '{not json', warn }), {});
  assert.deepEqual(await readBookEditions([], { env: CREDS, fetchFn: fetchHeld(EDITION_FILES), readObject: async () => JSON.stringify({ editionFormat: 2 }), warn }), {});
  assert.match(warnings.at(-1), new RegExp(`${ID}: edition file\\(s\\) edition-20270101T100000Z\\.json unreadable or incomplete`));
  assert.deepEqual(await readBookEditions([], { env: CREDS, fetchFn: fetchHeld(['story-v1.dino', 'edition-20270101T100000Z.json']), readObject: async () => editionText, warn }), {}, 'the edition names a sound the folder does not hold');
});

test('A6: check() with a saved held-file relaxes a book with an edition and stays strict for one without', async () => {
  await inTempFolder(builtMeta(liveAudio), verdictJson(liveAudio, (language) => (language === 'de' ? [] : olderOf(language))), async (paths) => {
    const held = join(paths.metaPath, '..', 'held.json');
    const strictFound = await check(metaArgs(paths), CHECK_OPTIONS);
    assert.ok(strictFound.length > 0);
    const only = (name) => name;
    writeFileSync(held, JSON.stringify({ [ID]: EDITION_FILES.map((name) => ({ name: only(name) })) }));
    const silent = { ...CHECK_OPTIONS, readObject: async () => JSON.stringify({ editionFormat: 1, version: 1, formatVersion: 1, audio: { de: { version: 1, 'Schema-version': 4, 'Compatibility-Schema-Versions': [] } } }) };
    const relaxed = await check([...metaArgs(paths), '--held-file', held], silent);
    assert.ok(relaxed.length < strictFound.length, 'the languages none of the schemas read in their own edition no longer count');
    assert.ok(relaxed.every((text) => !text.includes('(de)') || !text.includes('reader 1 ')));
    const otherBook = join(paths.metaPath, '..', 'held-other.json');
    writeFileSync(otherBook, JSON.stringify({ [BOOK_ID]: EDITION_FILES.map((name) => ({ name })) }));
    assert.deepEqual(await check([...metaArgs(paths), '--held-file', otherBook], silent), strictFound);
  });
});

// ---- Slice 806 A2: --print-allowed ----

test('--print-allowed names every older reader the minimums allow, never the current one', async () => {
  await inTempFolder('{}', '{}', async ({ configPath, metaPath: sourcePath }) => {
    const allowedAt = (current, ...minimums) => {
      writeFileSync(configPath, JSON.stringify(config(...minimums)));
      writeFileSync(sourcePath, `public const int Version = ${current};`);
      return allowedText(['--print-allowed', '--config-file', configPath, '--source', sourcePath], CHECK_OPTIONS);
    };
    assert.equal(await allowedAt(4, '1.140.4', '1.140.4', '1.149.0'), '1,2,3');
    assert.equal(await allowedAt(5, '1.140.4', '1.140.4', '1.149.0'), '1,2,3,4');
    assert.equal(await allowedAt(5, '1.152.0', '1.152.0', '1.149.11'), '2,3,4', 'the lowest minimum of any platform decides');
    assert.equal(await allowedAt(4, '1.152.6', '1.152.6', '1.152.6'), '');
  });
});

test('--print-allowed stops when the config or the tags cannot be read', async () => {
  const failing = async () => ({ ok: false, status: 503, json: async () => ({}) });
  const source = ['--source', fileURLToPath(new URL('../../src/Dino/DinoReader.Core/ReaderSchema.cs', import.meta.url))];
  await assert.rejects(allowedText(source, { ...CHECK_OPTIONS, fetchFn: failing }), /could not be read after 3 tries/);
  await inTempFolder('{}', '{}', async ({ configPath }) => {
    await assert.rejects(allowedText([...source, '--config-file', configPath], { ...CHECK_OPTIONS, tags: () => [] }), /No dino-v/);
  });
});

test('meta mode: the verdict older readers are written into the file and it passes',async () => {
  await inTempFolder(builtMeta(liveAudio), verdictJson(liveAudio, olderOf), async (paths) => {
    assert.deepEqual(await check(metaArgs(paths), CHECK_OPTIONS), []);
    assert.deepEqual(JSON.parse(readFileSync(paths.metaPath, 'utf8')).audio.en['Compatibility-Schema-Versions'], [1, 2, 3]);
  });
});

test('meta mode: a language listed with no older readers fails', async () => {
  await inTempFolder(builtMeta(liveAudio), verdictJson(liveAudio, (language) => (language === 'de' ? [] : olderOf(language))), async (paths) => {
    const found = await check(metaArgs(paths), CHECK_OPTIONS);
    assert.ok(found.length > 0);
    assert.ok(found.every((text) => text.includes('(de)') && text.includes('meta.json to be sent')));
  });
});

test('meta mode: a live language the file no longer holds fails', async () => {
  const kept = liveAudio.filter((language) => language !== 'fr');
  await inTempFolder(builtMeta(kept), verdictJson(kept, olderOf), async (paths) => {
    const found = await check(metaArgs(paths), CHECK_OPTIONS);
    assert.ok(found.length >= 3);
    assert.ok(found.every((text) => text.includes('(fr)') && text.includes('no longer holds it')));
  });
});

test('meta mode: a verdict that lacks a listed pack throws and leaves the file alone', async () => {
  const metaText = builtMeta(liveAudio);
  await inTempFolder(metaText, verdictJson(liveAudio.filter((language) => language !== 'de'), olderOf), async (paths) => {
    await assert.rejects(check(metaArgs(paths), CHECK_OPTIONS), /does not hold sound pack de/);
    assert.equal(readFileSync(paths.metaPath, 'utf8'), metaText);
  });
});

test('meta mode: an id that is not a content book throws', async () => {
  await inTempFolder(builtMeta(liveAudio), verdictJson(liveAudio, olderOf), async (paths) => {
    await assert.rejects(check(metaArgs(paths, '0'.repeat(32)), CHECK_OPTIONS), /No content\/dino book has the id/);
  });
});

test('upload-store-story.ps1 runs the guard before its first send or delete, -CheckOnly on a copy', () => {
  const script = readFileSync(new URL('../../tools/dino/upload-store-story.ps1', import.meta.url), 'utf8');
  const guardCall = script.indexOf('\nInvoke-HiddenPackGuard (Join-Path $folder');
  assert.ok(guardCall > 0);
  for (const later of ["\nif ($meta.access -eq 'paid') { Remove-PublicBook }", '\nif (-not $MetaOnly) {', "\nSend-Object 'meta.json'"]) assert.ok(guardCall < script.indexOf(later), later);
  assert.ok(script.includes('Invoke-HiddenPackGuard $copy'), 'the dry run checks a temporary copy');
  assert.ok(script.indexOf('GetUnresolvedProviderPathFromPSPath($MetaPath') > 0 && script.indexOf('GetUnresolvedProviderPathFromPSPath($MetaPath') < script.indexOf('Push-Location $repoRoot'), 'the meta path is made absolute before the folder changes');
  assert.match(script, /check-schema \$stem --verdict \$verdict/);
  assert.match(script, /check-hidden-packs\.mjs --reader-verdict \$verdict --meta \$MetaPath --id \$Id/);
  assert.match(script, /the hidden-language guard did not run/);
});

// ---- Slice 804 part B: the guard checks previews ----

const BOOK_ID = 'a'.repeat(32);
const paidMeta = { access: 'paid', audio: { en: { version: 3 }, de: { version: 2 } } };
const bucketWith = (...names) => ({ key }) => names.some((name) => key === `${'store'}/${BOOK_ID}/${name}` || key.endsWith(`/${BOOK_ID}/${name}`));

test('B1: all preview files present passes, including the ones the live list already names', () => {
  const exists = bucketWith('preview-v5.dino', 'preview-audio-en-v3.zip', 'preview-audio-de-v2.zip');
  assert.deepEqual(previewGaps({ id: BOOK_ID, version: 5, meta: paidMeta }, exists), []);
  assert.doesNotThrow(() => assertPreviewInBucket({ id: BOOK_ID, version: 5, meta: paidMeta }, exists));
});

test('B1: one language missing fails, naming the book and the language; the package is named when it is missing', () => {
  const noGerman = bucketWith('preview-v5.dino', 'preview-audio-en-v3.zip');
  assert.deepEqual(previewGaps({ id: BOOK_ID, version: 5, meta: paidMeta }, noGerman), [{ name: 'preview-audio-de-v2.zip', language: 'de' }]);
  assert.throws(() => assertPreviewInBucket({ id: BOOK_ID, version: 5, meta: paidMeta }, noGerman), new RegExp(`${BOOK_ID}: the preview sound of de not in the bucket`));
  assert.throws(() => assertPreviewInBucket({ id: BOOK_ID, version: 5, meta: paidMeta }, bucketWith()), /the preview package and the preview sound of de, en not in the bucket/);
});

test('B1: a free book needs no preview', () => {
  assert.deepEqual(previewGaps({ id: BOOK_ID, version: 5, meta: { access: 'free', audio: { en: { version: 3 } } } }, bucketWith()), []);
});

const TITLES = ['The Fox and the Crow', 'The Ant and the Grasshopper', 'Freddy and the Slipper', 'The Three Billy Goats Gruff', 'The Town Mouse and the Country Mouse', 'The Ugly Duckling'];
const audioOf = () => ({ en: { version: 3 }, de: { version: 2 } });
const liveOf2027 = () => ({
  stories: [
    ...TITLES.map((title, index) => ({ id: `id${index}`, title, version: 2, access: 'paid', audio: audioOf(), previewUrl: `/api/stories/id${index}/preview?v=2` })),
    { id: 'tortoise', title: 'The Tortoise and the Hare', version: 2, access: 'paid', audio: audioOf() },
    { id: 'whole', title: 'A Whole Book', version: 2, access: 'paid', audio: audioOf(), previewUrl: '/api/stories/whole/preview?v=2', previewAudio: { en: { version: 3 }, de: { version: 2 } } },
    { id: 'open', title: 'A Free Book', version: 2, access: 'free', audio: audioOf() },
  ],
});

test('B2: a replay of the live list of 2027-01-01 names all seven paid books, and only them', () => {
  const found = previewReadBackProblems(liveFromApi(liveOf2027()));
  assert.equal(found.length, 7);
  for (const title of [...TITLES, 'The Tortoise and the Hare']) assert.ok(found.some((text) => text.startsWith(title)), title);
  assert.ok(found.find((text) => text.startsWith('The Tortoise')).includes('no preview at all'));
  assert.ok(found.find((text) => text.startsWith('The Fox and the Crow')).includes('no preview sound for en, de'));
  assert.ok(!found.some((text) => /Whole Book|Free Book/.test(text)));
});

test('B2: a paid book missing the sound of one language only names that language', () => {
  const list = liveOf2027();
  list.stories = [{ ...list.stories[7], previewAudio: { en: { version: 3 } } }];
  assert.deepEqual(previewReadBackProblems(liveFromApi(list)), ['A Whole Book (whole): the live list offers a preview with no preview sound for de.']);
});

test('B2: the read-back runs by hand against a list file and reports it; an unreadable list throws', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'read-back-'));
  try {
    const path = join(dir, 'list.json');
    writeFileSync(path, JSON.stringify(liveOf2027()));
    assert.equal((await readBack(['--read-back', '--live-file', path])).length, 7);
    writeFileSync(path, JSON.stringify({ stories: liveOf2027().stories.slice(7) }));
    assert.deepEqual(await readBack(['--read-back', '--live-file', path]), []);
    const down = async () => ({ ok: false, status: 503 });
    await assert.rejects(readBack(['--read-back'], { fetchFn: down, wait: async () => {} }), /could not be read/);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
});

test('B2: a stale list that is whole on a later read passes; one that never is fails after 6 reads', async () => {
  const bodies = [liveOf2027(), liveOf2027(), { stories: liveOf2027().stories.slice(7) }];
  let reads = 0;
  const waits = [];
  const fetchFn = async () => ({ ok: true, json: async () => bodies[Math.min(reads++, bodies.length - 1)] });
  assert.deepEqual(await readBack(['--read-back'], { fetchFn, wait: async (ms) => waits.push(ms) }), []);
  assert.equal(reads, 3);
  assert.deepEqual(waits, [60_000, 60_000]);
  reads = 0;
  const stale = async () => { reads += 1; return { ok: true, json: async () => liveOf2027() }; };
  assert.equal((await readBack(['--read-back'], { fetchFn: stale, wait: async () => {} })).length, 7);
  assert.equal(reads, 6);
});

test('B2: dino-store.yml reads the list back after the publish, with no secret', () => {
  const workflow = readFileSync(new URL('../workflows/dino-store.yml', import.meta.url), 'utf8');
  const step = workflow.slice(workflow.indexOf('- name: Read the live list back for previews'));
  assert.match(step.split('\n\n')[0], /check-hidden-packs\.mjs --read-back/);
  assert.ok(workflow.indexOf('Read the live list back for previews') > workflow.indexOf('Check that no built book is still behind'));
  assert.doesNotMatch(step.split('\n\n')[0], /secrets\./);
});

test('B1: the publisher asks the bucket for every preview file after ensurePreview and before meta.json', () => {
  const source = readFileSync(new URL('./publish-store-books.mjs', import.meta.url), 'utf8');
  assert.match(source, /assertPreviewInBucket\(\{ id, version, meta \}, \(upload\) => io\.packageExists\(upload\)\)/);
  assert.doesNotMatch(source, /listed\.has\(upload\.key\) \|\| io\.packageExists/);
});

test('Slice 806 A3: the live list is read with schema=latest and one query string (the cache-buster joins with &)', async () => {
  const urls = [];
  const fetchFn = async (url) => { urls.push(url); return { ok: true, json: async () => ({ stories: [] }) }; };
  await readBack(['--read-back'], { env: {}, fetchFn, wait: async () => {} });
  assert.equal(urls.length, 1);
  assert.match(urls[0], /\/api\/stories\?schema=latest&t=\d+$/);
});

test('Slice 806 A3: every script that reads the live list names schema=latest, and none reads the parameter back', () => {
  const root = fileURLToPath(new URL('../../', import.meta.url));
  const files = ['.github/scripts/compare-live-store.mjs', 'tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs', 'tools/dino/paperbacks/paperbacks.mjs', 'tools/dino/new-books-push/send.mjs', '.github/scripts/upload-worker-secrets.mjs'];
  for (const file of files) assert.match(readFileSync(join(root, file), 'utf8'), /schema=latest/, file);
});
