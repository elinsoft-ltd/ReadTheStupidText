// Slice 435: fast tests for the renderer's pure parts (no Chrome, ffmpeg or network). Run: node --test "*.test.mjs" inside this folder.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { checkVideo } from './lib/check.mjs';
import { OVERFLOW_MARK, PANEL_TOLERANCE_PX, SITE_ADDRESS, SITE_URL, closingStill, openingStill, pageStill, textOverflowOf, textSizePx } from './lib/frame.mjs';
import { readLogoSvg } from './lib/logo.mjs';
import { qrSvg } from './lib/qr.mjs';
import { playlistTitle, videoMetadata, youtubeLanguage } from './lib/metadata.mjs';
import { groupByPage, piecesOfLanguage, placePieces, splitPages } from './lib/pages.mjs';
import { LANGUAGES, STRINGS, fill } from './lib/strings.mjs';
import { FPS, PAGE_GAP_SEC, SENTENCE_GAP_SEC, buildTimeline, sceneFrames } from './lib/timeline.mjs';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { concatFileLine, materialise, readLfs } from './lib/tools.mjs';
import { checkedList, parseArgs as parseVoiceArgs, voiceLines } from './voice-lines.mjs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { CHECK_FILE } from './lib/render-video.mjs';
import { apiErrorDetail, assertTokenOutsideRepo, backoffMs, ensurePlaylist, insertBody, isQuotaExceeded, playlistHasVideo, quotaKind, uploadVideo } from './lib/youtube.mjs';
import { UPLOADED_FILE, exitCodeFor, applyChanges, quotaStopLine, sidecarHashes, entryFor, languagesOf, playlistStep, publishIfNeeded, thumbnailStep, uploadAll, main as mainUpload, parseArgs as parseUpload, plan as planUpload, refusalOf, videoHash } from './upload.mjs';
import { voicePath } from './lib/render-video.mjs';
import { fileURLToPath } from 'node:url';
import { parseArgs as parseRender } from './render.mjs';
import { BOOK_CACHE, EXIT_UPLOAD_STOP, WORK_ROOT, alreadyUp, assertWorkRoot, bookCacheDir, matchUploads, runLoop } from './lib/loop.mjs';
import { listUploads } from './lib/youtube.mjs';
import { jobsOf, parseArgs as parseRun } from './run.mjs';

const STORY_MD = 'One. Two.\n\nThree.\n---\n"Four?" said Lion. Five & six.\n---\n';
const ENGLISH = [
  { index: 0, text: 'One.', clip: 'a.m4a' }, { index: 1, text: 'Two.', clip: 'b.m4a' }, { index: 2, text: 'Three.', clip: 'c.m4a' },
  { index: 3, text: 'Four?', clip: 'd.m4a' }, { index: 4, text: 'said Lion.', clip: 'e.m4a' }, { index: 5, text: 'Five & six.', clip: 'f.m4a' },
];

test('splitPages splits on --- lines and trims', () => {
  assert.deepEqual(splitPages(STORY_MD), ['One. Two.\n\nThree.', '"Four?" said Lion. Five & six.']);
});

test('placePieces finds each piece on its page and notes paragraph breaks', () => {
  const placed = placePieces(splitPages(STORY_MD), ENGLISH);
  assert.deepEqual(placed.map((p) => p.page), [0, 0, 0, 1, 1, 1]);
  assert.deepEqual(placed.map((p) => p.breakBefore), [false, false, true, false, false, false]);
});

test('placePieces fails on a piece that is on no page', () => {
  assert.throws(() => placePieces(splitPages(STORY_MD), [{ index: 0, text: 'Nowhere', clip: 'x' }]), /not in any story page/);
});

test('piecesOfLanguage takes the English page and refuses a count mismatch', () => {
  const placed = placePieces(splitPages(STORY_MD), ENGLISH);
  const translated = ENGLISH.map((e) => ({ ...e, text: `T${e.index}` }));
  assert.equal(piecesOfLanguage(placed, translated, 'de')[3].page, 1);
  assert.throws(() => piecesOfLanguage(placed, translated.slice(1), 'de'), /manifest entries/);
});

test('piecesOfLanguage matches by sentence when a speaker-first language splits a piece (Slice 491)', () => {
  const english = ENGLISH.map((e) => ({ ...e, sentence: e.index < 3 ? e.index : e.index < 5 ? 3 : 4 })); // pieces 3 and 4 are one sentence ("Four?" said Lion.)
  const placed = placePieces(splitPages(STORY_MD), english);
  const arabic = [
    { index: 0, sentence: 0, text: 'A', clip: 'a' }, { index: 1, sentence: 1, text: 'B', clip: 'b' }, { index: 2, sentence: 2, text: 'C', clip: 'c' },
    { index: 3, sentence: 3, text: 'D1', clip: 'd1' }, { index: 4, sentence: 3, text: 'D2', clip: 'd2' }, { index: 5, sentence: 3, text: 'D3', clip: 'd3' }, { index: 6, sentence: 4, text: 'E', clip: 'e' },
  ];
  const pieces = piecesOfLanguage(placed, arabic, 'ar');
  assert.deepEqual(pieces.map((p) => p.page), [0, 0, 0, 1, 1, 1, 1]);
  assert.deepEqual(pieces.map((p) => p.breakBefore), [false, false, true, false, false, false, false]);
  assert.throws(() => piecesOfLanguage(placed, arabic.slice(0, 3), 'ar'), /covers 3 sentences/);
  assert.throws(() => piecesOfLanguage(placed, [...arabic, { index: 7, sentence: 9, text: 'X', clip: 'x' }], 'ar'), /no English sentence/);
  assert.throws(() => piecesOfLanguage(placed, [arabic[3], arabic[0], ...arabic.slice(1)], 'ar'), /goes back/);
});

const timelineInput = () => ({
  pages: [
    { page: 0, pieces: [{ index: 0, clip: 'a', sec: 2 }, { index: 1, clip: 'b', sec: 3.333 }] },
    { page: 1, pieces: [{ index: 2, clip: 'c', sec: 1.5 }] },
  ],
});

test('timeline uses the listening track gaps and is frame-exact', () => {
  const t = buildTimeline(timelineInput());
  const gaps = t.audio.filter((a) => 'silence' in a).map((a) => a.silence);
  assert.ok(gaps.includes(SENTENCE_GAP_SEC) && gaps.includes(PAGE_GAP_SEC));
  assert.equal(t.totalFrames, Math.round(t.totalSec * FPS));
  assert.equal(t.scenes.map(sceneFrames).reduce((a, b) => a + b, 0), t.totalFrames);
  assert.deepEqual(t.scenes.map((s) => s.kind), ['opening', 'page', 'page', 'closing']);
});

test('timeline lengthens the cards for a spoken line', () => {
  const quiet = buildTimeline(timelineInput());
  const spoken = buildTimeline({ ...timelineInput(), closingVoice: { file: 'v', sec: 12 } });
  assert.ok(spoken.totalSec > quiet.totalSec);
});

function stillsFor(pieces) {
  return pieces.map((p) => ({ pieceIndex: p.index, html: pageStill({ language: 'en', pictureUrl: 'file:///x.jpg', pieces, activeIndex: p.index }) }));
}
const pageOne = () => ENGLISH.slice(0, 3).map((e) => ({ ...e, breakBefore: e.index === 2 }));
const auditOf = (entries) => entries.map((e) => ({ kind: 'clip', index: e.index, file: e.clip }));

test('checkVideo passes a faithful video', () => {
  assert.deepEqual(checkVideo({ entries: pageOne(), stills: stillsFor(pageOne()), audio: auditOf(pageOne()) }), []);
});

test('checkVideo catches a highlighted text that is not the manifest text, a wrong clip and a wrong order', () => {
  const entries = pageOne();
  const stills = stillsFor(entries);
  stills[1].html = stills[1].html.replace('>Two.<', '>Too.<');
  const audio = auditOf(entries);
  audio[0].file = 'wrong.m4a';
  const problems = checkVideo({ entries, stills, audio });
  assert.ok(problems.some((p) => p.includes('not the manifest text')));
  assert.ok(problems.some((p) => p.includes('audio plays wrong.m4a')));
  assert.ok(checkVideo({ entries, stills: stillsFor(entries).reverse(), audio: auditOf(entries) }).some((p) => p.includes('highlight order')));
});

test('page text is escaped and survives the round trip the check reads', () => {
  const entries = [{ index: 0, text: 'Fish & <chips> "ok"', clip: 'a' }];
  assert.deepEqual(checkVideo({ entries, stills: stillsFor(entries), audio: auditOf(entries) }), []);
});

test('text never goes below the TV floor and shrinks with length', () => {
  assert.ok(textSizePx(100) > textSizePx(500));
  assert.ok(textSizePx(2000) >= 40);
});

test('cards carry the address, the QR only when given, and the grown-ups line', () => {
  const closing = closingStill({ language: 'de', backCoverUrl: 'x', credits: 'c', aiLine: 'a', grownUps: STRINGS.de.grownUps, qrSvg: '<svg></svg>' });
  assert.match(closing, /elinsoft\.co\.uk\/dino/);
  assert.match(closing, /<svg>/);
  assert.match(closing, /Für Erwachsene/);
  assert.doesNotMatch(openingStill({ language: 'en', coverUrl: 'x', title: 'T', author: 'A', qrSvg: null }), /<svg/);
  assert.match(openingStill({ language: 'ar', coverUrl: 'x', title: 'T', author: 'A', qrSvg: null }), /dir="rtl"/);
});

test('all 19 languages carry every string and the closing line promises nothing to buy', () => {
  assert.equal(LANGUAGES.length, 19);
  for (const language of LANGUAGES) {
    const s = STRINGS[language];
    for (const key of ['name', 'grownUps', 'ai', 'kids', 'intro', 'playlist']) assert.ok(s[key]?.length > 0, `${language}.${key}`);
    assert.match(s.intro, /\{title\}/);
    assert.match(s.playlist, /\{name\}/);
    assert.doesNotMatch(s.grownUps, /\d|€|\$|£/);
  }
  assert.equal(fill('a {x}', { x: 'b' }), 'a b');
});

const STORY = { title: 'Title', credits: 'Credit', creditsByLanguage: {}, titles: Object.fromEntries(LANGUAGES.map((l) => [l, `T-${l}`])), stem: 'book' };

test('metadata is in the video language and within YouTube limits', () => {
  for (const language of LANGUAGES) {
    const meta = videoMetadata(STORY, language);
    assert.ok(meta.title.length <= 100 && meta.description.length <= 5000);
    assert.ok(meta.description.includes(STRINGS[language].grownUps));
    assert.ok(playlistTitle(language).includes(STRINGS[language].name));
  }
  assert.equal(videoMetadata(STORY, 'zh').defaultLanguage, 'zh-Hans');
});

test('every language maps to a code YouTube accepts (nb is no; i18nLanguages has no nb)', () => {
  const accepted = new Set(['en', 'ar', 'da', 'de', 'es', 'fa', 'fi', 'fr', 'it', 'ja', 'no', 'nl', 'pl', 'pt', 'ru', 'sv', 'tr', 'uk', 'zh-Hans']);
  assert.deepEqual(new Set(LANGUAGES.map(youtubeLanguage)), accepted);
  const meta = videoMetadata(STORY, 'nb');
  assert.equal(meta.defaultLanguage, 'no');
  assert.equal(meta.defaultAudioLanguage, 'no');
});

test('the upload body is always made for kids and unlisted by default', () => {
  const body = insertBody(videoMetadata(STORY, 'en'), { privacy: 'unlisted', containsSyntheticMedia: false });
  assert.equal(body.status.selfDeclaredMadeForKids, true);
  assert.equal(body.status.privacyStatus, 'unlisted');
  assert.equal(parseUpload(['--out', 'o', '--book', 'b']).yes, false);
});

test('public upload is refused until the owner approved', () => {
  assert.throws(() => parseUpload(['--privacy', 'public']), /owner/);
  assert.equal(parseUpload(['--privacy', 'public', '--owner-approved']).privacy, 'public');
});

test('render needs an --out folder and rejects unknown flags', () => {
  assert.throws(() => parseRender([]), /--out/);
  assert.throws(() => parseRender(['--out', 'x', '--wat']), /Unknown/);
  assert.equal(parseRender(['--out', 'x', '--no-qr']).noQr, true);
  assert.equal(typeof planUpload, 'function');
});

test('dry run makes no network call, reads no secrets and writes nothing', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-dry-'));
  const lang = join(dir, 'book', 'en');
  mkdirSync(lang, { recursive: true });
  writeFileSync(join(lang, 'meta.json'), JSON.stringify(videoMetadata(STORY, 'en')));
  const realFetch = globalThis.fetch;
  globalThis.fetch = () => { throw new Error('network call in a dry run'); };
  try {
    await mainUpload(['--out', dir, '--book', 'book', '--lang', 'en']);
  } finally {
    globalThis.fetch = realFetch;
  }
  assert.equal(existsSync(join(dir, 'book', UPLOADED_FILE)), false);
});

test('an option without a value is refused up front', () => {
  assert.throws(() => parseUpload(['--lang']), /--lang needs a value/);
  assert.throws(() => parseUpload(['--out', '--book', 'b']), /--out needs a value/);
});

test('upload refuses a sample, a failed check, a missing check and missing files', () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-ref-'));
  const files = { video: join(dir, 'v.mp4'), thumbnail: join(dir, 't.jpg'), meta: join(dir, 'm.json'), check: join(dir, CHECK_FILE) };
  assert.match(refusalOf(files, {}), /missing video/);
  for (const path of [files.video, files.thumbnail, files.meta]) writeFileSync(path, 'x');
  assert.match(refusalOf(files, {}), /no check\.json/);
  writeFileSync(files.check, JSON.stringify({ pass: false, sample: false }));
  assert.match(refusalOf(files, {}), /did not PASS/);
  writeFileSync(files.check, JSON.stringify({ pass: true, sample: true, maxPages: 2 }));
  assert.match(refusalOf(files, {}), /SAMPLE/);
  writeFileSync(files.check, JSON.stringify({ pass: true, sample: false }));
  assert.equal(refusalOf(files, {}), null);
});

test('render rejects a NaN or zero --max-pages', () => {
  assert.throws(() => parseRender(['--out', 'x', '--max-pages', 'abc']), /--max-pages/);
  assert.throws(() => parseRender(['--out', 'x', '--max-pages', '0']), /--max-pages/);
  assert.equal(parseRender(['--out', 'x', '--max-pages', '2']).maxPages, 2);
});

test('the check fails when a page shows fewer sentences than its group', () => {
  const entries = [{ index: 0, text: 'One.', clip: 'a' }, { index: 1, text: 'Two.', clip: 'b' }];
  const html = '<span class="piece on" data-piece="0">One.</span>';
  const problems = checkVideo({ entries, stills: [{ pieceIndex: 0, html, pageIndexes: [0, 1] }, { pieceIndex: 1, html: '<span class="piece on" data-piece="1">Two.</span>', pageIndexes: [1] }], audio: [{ kind: 'clip', index: 0, file: 'a' }, { kind: 'clip', index: 1, file: 'b' }] });
  assert.ok(problems.some((p) => /the page holds/.test(p)));
});

test('quota errors are recognised, and a token file inside the repo is refused', () => {
  assert.equal(isQuotaExceeded({ status: 403, body: '{"error":{"errors":[{"reason":"quotaExceeded"}]}}' }), true);
  assert.equal(isQuotaExceeded({ status: 403, body: 'forbidden' }), false);
  const noGit = () => false;
  assert.throws(() => assertTokenOutsideRepo('/repo/sub/youtube-token.json', '/repo', [], noGit), /inside the repo/);
  assert.doesNotThrow(() => assertTokenOutsideRepo('/secrets/youtube-token.json', '/repo', [], noGit));
});

test('item 3: a token path under any folder holding .git is refused, except the secrets store itself', () => {
  const gitAt = (...roots) => (path) => roots.some((root) => resolve(path) === resolve(root, '.git'));
  assert.throws(() => assertTokenOutsideRepo('/other/clone/deep/token.json', '/repo', [], gitAt('/other/clone')), /git working tree/);
  assert.throws(() => assertTokenOutsideRepo('/other/clone/token.json', '/repo', ['/secrets'], gitAt('/other/clone')), /git working tree/);
  assert.doesNotThrow(() => assertTokenOutsideRepo('/secrets/dinoreader/token.json', '/repo', ['/secrets'], gitAt('/secrets')));
  assert.doesNotThrow(() => assertTokenOutsideRepo('/plain/token.json', '/repo', [], gitAt()));
});

test('item 3: the quota stop says which cap it is: the API quota or the channel upload limit', () => {
  assert.equal(quotaKind({ status: 403, body: '{"reason":"quotaExceeded"}' }), 'quota');
  assert.equal(quotaKind({ status: 400, body: '{"reason":"uploadLimitExceeded"}' }), 'uploadLimit');
  assert.equal(quotaKind({ status: 500, body: 'x' }), null);
  assert.match(quotaStopLine('quota', 'de', ['de', 'fr'], 'uploaded.json'), /API quota .*midnight Pacific/);
  const limit = quotaStopLine('uploadLimit', 'de', ['de'], 'uploaded.json');
  assert.match(limit, /upload limit for this channel/);
  assert.doesNotMatch(limit, /midnight/);
});

test('item 3: the retry counter resets when the session holds more bytes than before, but still bounds a stall', async () => {
  const stalls = [];
  for (let held = 0; held < 8; held += 1) stalls.push({ status: 503 }, { status: 308, headers: { range: `bytes=0-${held}` } });
  const progressing = await runUpload([SESSION, ...stalls, DONE]); // 8 failures in all, more than the bound of 5
  assert.equal(progressing.id, 'VID1');
  assert.ok(progressing.logs.some((line) => /UPLOAD PROGRESS/.test(line)));
  const stuck = await runUpload([SESSION, ...Array.from({ length: 8 }, () => [{ status: 503 }, { status: 308, headers: { range: 'bytes=0-3' } }]).flat(), DONE]);
  assert.equal(stuck.error.status, 503, 'a stall that holds the same bytes every time fails after the bound');
});

test('review 3: a few bytes of progress per cycle do not reset the retry counter', async () => {
  const trickle = [];
  for (let held = 0; held < 8; held += 1) trickle.push({ status: 503 }, { status: 308, headers: { range: `bytes=0-${held}` } });
  const result = await runUpload([SESSION, ...trickle, DONE], 'x'.repeat(1000));
  assert.equal(result.error.status, 503, '1 byte in 1000 is under 1 percent, so the bound still stops it');
});

test('review 2: a failed update of one uploaded language does not stop the later ones; the run fails at the end', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-fail-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  const b = { ...sidecarItem(join(out, 'book', 'de'), 'meta two'), language: 'de' };
  const record = {};
  for (const item of [a, b]) {
    writeFileSync(item.video, `video ${item.language}`);
    record[item.language] = { hash: await videoHash(item.video), id: `ID-${item.language}`, thumbnail: true, playlist: true, done: true, privacy: 'unlisted', metaHash: 'old', thumbHash: item.hashes.thumb };
  }
  writeFileSync(join(out, 'book', UPLOADED_FILE), JSON.stringify(record));
  const stub = scriptedUpload([{ status: 400, body: '{"error":{"message":"title too long"}}' }, { status: 200, body: '{}' }]);
  const realLog = console.log;
  console.log = () => {};
  try { await assert.rejects(uploadAll([a, b], { out, book: 'book', privacy: 'unlisted' }, AUTH), /Updating en failed/); } finally { stub.restore(); console.log = realLog; }
  assert.equal(stub.calls.length, 2, 'the second language was still updated');
});

test('item 3: the page-text overflow probe is only in a probe still, and its mark is read from the dumped DOM', () => {
  const pieces = [{ index: 0, text: 'One.', breakBefore: false }];
  const args = { language: 'en', pictureUrl: 'file:///x.jpg', pieces, activeIndex: 0 };
  assert.doesNotMatch(pageStill(args), /<script/);
  assert.match(pageStill({ ...args, probe: true }), new RegExp(`<script>.*${OVERFLOW_MARK}`));
  assert.match(pageStill({ ...args, probe: true }), /querySelectorAll\('\.piece'\)/); // horizontal check uses the pieces' real boxes, not scrollWidth (a padded piece ending a line tripped it, 2026-12-07)
  assert.doesNotMatch(pageStill({ ...args, probe: true }), /scrollWidth/);
  // a word wider than its panel spills into the page padding, far from the page edge: the probe also compares each piece with the .panel box
  assert.match(pageStill({ ...args, probe: true }), /querySelector\('\.panel'\)\.getBoundingClientRect\(\)/);
  assert.match(pageStill({ ...args, probe: true }), /b\.right>pn\.right\+tol/);
  // a line-ending piece overshoots the panel by its own clone padding (12-14 px at 54-62 px text, pt/ru/sv 2026-12-08): the tolerance adds that padding
  assert.match(pageStill({ ...args, probe: true }), new RegExp(`var tol=parseFloat\\(getComputedStyle\\(p\\)\\.paddingRight\\)\\+${PANEL_TOLERANCE_PX};`));
  assert.equal(textOverflowOf(`<html lang="en" ${OVERFLOW_MARK}="1"><body></body></html>`), true);
  assert.equal(textOverflowOf(`<html lang="en" ${OVERFLOW_MARK}="0"><body></body></html>`), false);
  assert.equal(textOverflowOf('<html lang="en"><body></body></html>'), null);
});

function sidecarItem(dir, meta = 'meta one', thumb = 'thumb one') {
  mkdirSync(dir, { recursive: true });
  writeFileSync(join(dir, 'meta.json'), meta);
  writeFileSync(join(dir, 'thumbnail.jpg'), thumb);
  const body = insertBody(videoMetadata(STORY, 'en'), { privacy: 'unlisted', containsSyntheticMedia: false });
  const item = { language: 'en', dir, video: join(dir, 'video.mp4'), thumbnail: join(dir, 'thumbnail.jpg'), body, playlist: 'T', refusal: null };
  item.hashes = sidecarHashes(item);
  return item;
}

test('item 3: a changed title/description/tags goes up with videos.update and a changed thumbnail with thumbnails.set, each only when its file changed', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-apply-'));
  const item = sidecarItem(dir);
  const entry = { id: 'VID1', done: true, metaHash: item.hashes.meta, thumbHash: item.hashes.thumb };
  const none = scriptedUpload([]);
  try { assert.deepEqual(await applyChanges(AUTH, item, entry, () => {}), []); } finally { none.restore(); }
  assert.equal(none.calls.length, 0);

  writeFileSync(join(dir, 'meta.json'), 'meta two');
  const metaOnly = { ...item, hashes: sidecarHashes(item) };
  const first = scriptedUpload([{ status: 200, body: '{}' }]);
  try { assert.deepEqual(await applyChanges(AUTH, metaOnly, entry, () => {}), ['title/description/tags']); } finally { first.restore(); }
  assert.equal(first.calls.length, 1);
  assert.equal(first.calls[0].method, 'PUT');
  assert.match(first.calls[0].url, /\/videos\?part=snippet$/);
  const sent = JSON.parse(first.calls[0].body);
  assert.equal(sent.id, 'VID1');
  assert.deepEqual(sent.snippet, item.body.snippet);
  assert.equal(entry.metaHash, metaOnly.hashes.meta);

  writeFileSync(join(dir, 'thumbnail.jpg'), 'thumb two');
  const both = { ...item, hashes: sidecarHashes(item) };
  const second = scriptedUpload([{ status: 200, body: '{}' }]);
  try { assert.deepEqual(await applyChanges(AUTH, both, entry, () => {}), ['thumbnail']); } finally { second.restore(); }
  assert.match(second.calls[0].url, /thumbnails\/set\?videoId=VID1/);
  assert.equal(entry.thumbHash, both.hashes.thumb);
});

test('item 3: a record from before the hashes (none stored) is applied once, then a rerun does nothing', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-legacy-'));
  const item = sidecarItem(dir);
  const entry = { id: 'VID1', done: true };
  const stub = scriptedUpload([{ status: 200, body: '{}' }, { status: 200, body: '{}' }]);
  try {
    assert.deepEqual(await applyChanges(AUTH, item, entry, () => {}), ['title/description/tags', 'thumbnail']);
    assert.deepEqual(await applyChanges(AUTH, item, entry, () => {}), []);
  } finally { stub.restore(); }
  assert.equal(stub.calls.length, 2);
});

test('item 3: uploadAll applies a changed meta.json of an uploaded video, and records the hashes of a new upload', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-all-'));
  const dir = join(out, 'book', 'en');
  const item = sidecarItem(dir);
  writeFileSync(item.video, 'video bytes');
  const hash = await videoHash(item.video);
  const recordFile = join(out, 'book', UPLOADED_FILE);
  writeFileSync(recordFile, JSON.stringify({ en: { hash, id: 'VID1', thumbnail: true, playlist: true, done: true, privacy: 'unlisted', metaHash: 'old', thumbHash: item.hashes.thumb } }));
  const stub = scriptedUpload([{ status: 200, body: '{}' }]);
  const realLog = console.log;
  console.log = () => {};
  try { assert.deepEqual(await uploadAll([item], { out, book: 'book', privacy: 'unlisted' }, AUTH), []); } finally { stub.restore(); console.log = realLog; }
  assert.equal(stub.calls.length, 1);
  assert.match(stub.calls[0].url, /videos\?part=snippet/);
  assert.equal(JSON.parse(readFileSync(recordFile, 'utf8')).en.metaHash, item.hashes.meta);
});

test('uploadLimitExceeded counts as the quota stop whether YouTube sends 400 or 403', () => {
  assert.equal(isQuotaExceeded({ status: 400, body: '{"error":{"errors":[{"reason":"uploadLimitExceeded"}]}}' }), true);
  assert.equal(isQuotaExceeded({ status: 403, body: '{"reason":"uploadLimitExceeded"}' }), true);
  assert.equal(isQuotaExceeded({ status: 400, body: '{"reason":"quotaExceeded"}' }), false);
  assert.equal(isQuotaExceeded({ status: 400, body: 'badRequest' }), false);
});

test('a re-rendered video uploads again as a new one (named), an unchanged one is skipped', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-hash-'));
  const file = join(dir, 'video.mp4');
  writeFileSync(file, 'first render');
  const first = await videoHash(file);
  writeFileSync(file, 'second render');
  const second = await videoHash(file);
  assert.notEqual(first, second);
  const record = { en: { hash: first, id: 'OLD', thumbnail: true, playlist: true, done: true } };
  const same = entryFor(record, 'en', first);
  assert.equal(same.replaced, null);
  assert.equal(same.entry.done, true);
  const changed = entryFor(record, 'en', second);
  assert.equal(changed.replaced, 'OLD');
  assert.deepEqual(changed.entry, { hash: second });
  assert.equal(entryFor({}, 'de', second).replaced, null);
  assert.equal(entryFor({ de: { hash: first } }, 'de', second).replaced, null); // nothing was uploaded yet: just carry on
});

test('render options without a value are refused, not a TypeError', () => {
  assert.throws(() => parseRender(['--out', 'x', '--book']), /--book needs a value/);
  assert.throws(() => parseRender(['--lang', '--out', 'x']), /--lang needs a value/);
  assert.throws(() => parseRender(['--out']), /--out needs a value/);
  assert.throws(() => parseRender(['--out', 'x', '--max-pages']), /--max-pages needs a value/);
});

test('the voice clip path is the platform file path of the voice folder', () => {
  const expected = fileURLToPath(new URL('./voice/en/grown-ups.m4a', import.meta.url));
  assert.equal(voicePath('en', 'grown-ups'), expected);
  assert.doesNotMatch(voicePath('en', 'x'), /%20|^[/\\][A-Za-z]:/);
});

test('placePieces places by sequence: a repeated short sentence cannot pull a later piece to the wrong spot', () => {
  const pages = splitPages('Run. Then he sat down. Run.\n---\nThe end.');
  const entries = [{ index: 0, text: 'Run.' }, { index: 1, text: 'Run.' }, { index: 2, text: 'The end.' }];
  assert.throws(() => placePieces(pages, entries), /unspoken words/); // piece 1 would jump over "Then he sat down."
  const ok = placePieces(pages, [{ index: 0, text: 'Run.' }, { index: 1, text: 'Then he sat down.' }, { index: 2, text: 'Run.' }, { index: 3, text: 'The end.' }]);
  assert.deepEqual(ok.map((p) => p.page), [0, 0, 0, 1]);
});

test('placePieces fails when a whole page tail is skipped between two pieces', () => {
  const pages = splitPages('One. Two.\n---\nThree.');
  assert.throws(() => placePieces(pages, [{ index: 0, text: 'One.' }, { index: 1, text: 'Three.' }]), /unspoken words/);
});

// Resumable upload (docs: using_resumable_upload_protocol): fetch is stubbed, nothing leaves the machine.
function scriptedUpload(answers) {
  const calls = [];
  const realFetch = globalThis.fetch;
  globalThis.fetch = async (url, init) => {
    calls.push({ url: String(url), method: init.method, headers: init.headers, body: init.body });
    const next = answers.shift();
    if (next instanceof Error) throw next;
    return new Response(next.body ?? '', { status: next.status, headers: next.headers ?? {} });
  };
  return { calls, restore: () => { globalThis.fetch = realFetch; } };
}

const SESSION = { status: 200, headers: { location: 'https://upload.example/session1' } };
const DONE = { status: 200, body: JSON.stringify({ id: 'VID1' }) };
const AUTH = { get: async () => 'tok' };

async function runUpload(answers, content = 'abcdefghij') {
  const file = join(mkdtempSync(join(tmpdir(), 'yt-up-')), 'v.mp4');
  writeFileSync(file, content);
  const stub = scriptedUpload(answers);
  const sleeps = [];
  const logs = [];
  try {
    const id = await uploadVideo(AUTH, file, {}, { sleep: async (ms) => { sleeps.push(ms); }, log: (line) => logs.push(line) });
    return { id, sleeps, logs, calls: stub.calls };
  } catch (error) {
    return { error, sleeps, logs, calls: stub.calls };
  } finally { stub.restore(); }
}

test('only 500, 502, 503 and 504 are retried; other errors are permanent', async () => {
  const permanent = await runUpload([SESSION, { status: 400, body: 'bad' }]);
  assert.equal(permanent.error.status, 400);
  assert.equal(permanent.calls.length, 2);
  const notImplemented = await runUpload([SESSION, { status: 501, body: 'no' }]);
  assert.equal(notImplemented.error.status, 501);
  const retried = await runUpload([SESSION, { status: 503 }, { status: 308, headers: { range: 'bytes=0-4' } }, { status: 502 }, { status: 308, headers: { range: 'bytes=0-6' } }, DONE]);
  assert.equal(retried.id, 'VID1');
  assert.equal(retried.calls.at(-1).headers['Content-Range'], 'bytes 7-9/10');
  assert.equal(retried.calls.filter((c) => c.method === 'POST').length, 1); // never a second videos.insert
});

test('the status query and the resume PUT carry the bearer token, and the query has Content-Length 0', async () => {
  const run = await runUpload([SESSION, { status: 503 }, { status: 308 }, DONE]);
  const [, put, status, resume] = run.calls;
  assert.equal(put.headers.Authorization, 'Bearer tok');
  assert.equal(status.headers.Authorization, 'Bearer tok');
  assert.equal(status.headers['Content-Length'], '0');
  assert.equal(status.headers['Content-Range'], 'bytes */10');
  assert.equal(resume.headers.Authorization, 'Bearer tok');
});

test('retries back off exponentially and a 308 Retry-After is honoured; the retries are bounded', async () => {
  const run = await runUpload([SESSION, { status: 503 }, { status: 308, headers: { 'retry-after': '3' } }, { status: 503 }, { status: 308 }, DONE]);
  assert.deepEqual(run.sleeps, [1000, 3000, 2000]);
  const endless = await runUpload([SESSION, ...Array.from({ length: 12 }, () => ({ status: 503 }))]);
  assert.equal(endless.error.status, 503);
  assert.equal(endless.sleeps.length, 5);
  assert.equal(backoffMs(0), 1000);
  assert.equal(backoffMs(2), 4000);
  assert.equal(backoffMs(20), 60000);
  assert.equal(backoffMs(1, 7000), 7000);
});

test('a 404 means the session expired: a new session from byte 0, said in the run line and counted in the bound', async () => {
  const run = await runUpload([SESSION, { status: 503 }, { status: 404 }, { status: 200, headers: { location: 'https://upload.example/session2' } }, DONE]);
  assert.equal(run.id, 'VID1');
  assert.equal(run.calls.filter((c) => c.method === 'POST').length, 2);
  assert.equal(run.calls.at(-1).url, 'https://upload.example/session2');
  assert.equal(run.calls.at(-1).headers['Content-Range'], undefined);
  assert.ok(run.logs.some((l) => /NEW upload session from byte 0.*one more videos\.insert/.test(l)));
  const always = await runUpload([SESSION, ...Array.from({ length: 6 }, () => [{ status: 404 }, SESSION]).flat()]);
  assert.equal(always.logs.length, 5);
  assert.ok(always.error);
});

test('the quota reason is matched against the whole error body, not its first 400 characters', async () => {
  const body = `{"error":{"message":"${'x'.repeat(900)}","errors":[{"reason":"uploadLimitExceeded"}]}}`;
  const run = await runUpload([{ status: 400, body }]);
  assert.equal(run.error.body.length, body.length);
  assert.ok(run.error.message.length < 600);
  assert.equal(isQuotaExceeded(run.error), true);
});

const json = (value, status = 200) => ({ status, body: JSON.stringify(value) });

test('startSession retries 500/502/503/504 and a dropped connection with the same backoff; 400 is permanent', async () => {
  const run = await runUpload([{ status: 502 }, new Error('socket hang up'), { status: 503 }, SESSION, DONE]);
  assert.equal(run.id, 'VID1');
  assert.deepEqual(run.sleeps, [1000, 2000, 4000]);
  assert.equal(run.calls.filter((c) => c.method === 'POST').length, 4);
  const permanent = await runUpload([{ status: 400, body: 'bad' }]);
  assert.equal(permanent.error.status, 400);
  assert.equal(permanent.calls.length, 1);
  const endless = await runUpload(Array.from({ length: 12 }, () => ({ status: 500 })));
  assert.equal(endless.error.status, 500);
  assert.equal(endless.sleeps.length, 5);
});

test('an unlisted video never goes into a public playlist; a non-public one is used', async () => {
  const playlists = (privacyStatus) => json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus } }] });
  const publicStub = scriptedUpload([playlists('public')]);
  try { assert.equal(await ensurePlaylist(AUTH, 'T', 'en', 'unlisted'), null); } finally { publicStub.restore(); }
  const privateStub = scriptedUpload([playlists('private')]);
  try { assert.equal(await ensurePlaylist(AUTH, 'T', 'en', 'unlisted'), 'PL1'); } finally { privateStub.restore(); }
});

test('a video already in its playlist is not inserted again on a rerun', async () => {
  const lists = json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus: 'private' } }] });
  const member = json({ items: [{ contentDetails: { videoId: 'VID1' } }] });
  const stub = scriptedUpload([lists, member, member]);
  try {
    assert.equal(await playlistStep(AUTH, { language: 'en', playlist: 'T' }, 'unlisted', 'VID1'), true);
  } finally { stub.restore(); }
  assert.equal(stub.calls.filter((c) => c.method === 'POST').length, 0);
});

test('a lagging playlist read-back is retried before it counts as missing', async () => {
  const lists = json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus: 'private' } }] });
  const empty = json({ items: [] });
  const member = json({ items: [{ contentDetails: { videoId: 'VID1' } }] });
  const stub = scriptedUpload([lists, empty, { status: 200, body: '{}' }, empty, member]);
  const pauses = [];
  try {
    assert.equal(await playlistStep(AUTH, { language: 'en', playlist: 'T' }, 'unlisted', 'VID1', async (ms) => { pauses.push(ms); }), true);
  } finally { stub.restore(); }
  assert.equal(pauses.length, 1);
});

test('a playlist created a moment ago that answers 404 playlistNotFound is retried; any other error is thrown at once', async () => {
  const { whileNew } = await import('./upload.mjs');
  const lag = () => Object.assign(new Error('404'), { status: 404, body: '{"reason":"playlistNotFound"}' });
  let calls = 0;
  const pauses = [];
  const value = await whileNew(async () => { calls += 1; if (calls < 3) throw lag(); return 'ok'; }, async (ms) => { pauses.push(ms); });
  assert.equal(value, 'ok');
  assert.equal(pauses.length, 2);
  await assert.rejects(() => whileNew(async () => { throw Object.assign(new Error('403'), { status: 403, body: 'forbidden' }); }, async () => { throw new Error('must not wait'); }), /403/);
  await assert.rejects(() => whileNew(async () => { throw lag(); }, async () => {}), /404/);
});

test('after the owner yes a rerun makes an uploaded unlisted video public with videos.update, without uploading again', async () => {
  const status = { privacyStatus: 'unlisted', selfDeclaredMadeForKids: true, madeForKids: true, embeddable: true, uploadStatus: 'processed' };
  const video = (privacyStatus) => json({ items: [{ snippet: { title: 'T', defaultLanguage: 'en' }, status: { ...status, privacyStatus } }] });
  const stub = scriptedUpload([
    video('unlisted'), video('unlisted'), { status: 200, body: '{}' },
    json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus: 'unlisted' } }] }), { status: 200, body: '{}' }, json({ items: [] }), { status: 200, body: '{}' }, video('public'),
  ]);
  const entry = { hash: 'h', id: 'VID1', thumbnail: true, playlist: 'skipped', done: true, privacy: 'unlisted' };
  try {
    assert.equal(await publishIfNeeded(AUTH, { language: 'en', playlist: 'T' }, entry, () => {}), true);
  } finally { stub.restore(); }
  const put = stub.calls.find((c) => c.method === 'PUT' && c.url.includes('/videos?part=status'));
  assert.deepEqual(JSON.parse(put.body), { id: 'VID1', status: { embeddable: true, selfDeclaredMadeForKids: true, privacyStatus: 'public' } });
  assert.equal(stub.calls.some((c) => c.url.includes('uploadType=resumable')), false);
  assert.equal(entry.privacy, 'public');
  assert.equal(entry.playlist, true);
});

test('Slice 543 review 1: a quota stop after a thumbnail failure names it as a thumbnail failure and exits 3', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-thumbquota-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  const b = { ...sidecarItem(join(out, 'book', 'de'), 'meta two'), language: 'de' };
  const record = {};
  for (const item of [a, b]) {
    writeFileSync(item.video, `video ${item.language}`);
    record[item.language] = { hash: await videoHash(item.video), id: `ID-${item.language}`, playlist: true, privacy: 'unlisted', metaHash: item.hashes.meta };
  }
  writeFileSync(join(out, 'book', UPLOADED_FILE), JSON.stringify(record));
  const refusal = { status: 403, body: JSON.stringify({ error: { code: 403, message: 'no custom thumbnails', errors: [{ domain: 'youtube.thumbnail', reason: 'forbidden' }] } }) };
  const stub = scriptedUpload([refusal, { status: 403, body: '{"error":{"errors":[{"reason":"quotaExceeded"}]}}' }]);
  const lines = [];
  const realLog = console.log;
  console.log = (line) => lines.push(String(line));
  let left;
  const report = {};
  try { left = await uploadAll([a, b], { out, book: 'book', privacy: 'unlisted' }, AUTH, report); } finally { stub.restore(); console.log = realLog; }
  assert.deepEqual(left, ['de']);
  assert.deepEqual(report.failed, ['en']);
  assert.equal(exitCodeFor(left, report.failed), 3);
  assert.ok(lines.some((line) => /The thumbnail of en failed earlier .*THUMBNAIL FAILED/.test(line)), lines.join('\n'));
  assert.ok(!lines.some((line) => /Updating en failed earlier/.test(line)), lines.join('\n'));
});

test('Slice 543 review 2: a thumbnail failure followed by a playlist failure still carries on with the next language and fails at the end', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-thumbplaylist-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  const b = { ...sidecarItem(join(out, 'book', 'de'), 'meta two'), language: 'de' };
  const record = {};
  for (const item of [a, b]) writeFileSync(item.video, `video ${item.language}`);
  record.en = { hash: await videoHash(a.video), id: 'ID-en', privacy: 'unlisted', metaHash: a.hashes.meta };
  record.de = { hash: await videoHash(b.video), id: 'ID-de', thumbnail: true, playlist: true, done: true, privacy: 'unlisted', metaHash: b.hashes.meta, thumbHash: b.hashes.thumb };
  writeFileSync(join(out, 'book', UPLOADED_FILE), JSON.stringify(record));
  const realFetch = globalThis.fetch;
  globalThis.fetch = async (url) => (String(url).includes('/thumbnails/set')
    ? new Response(JSON.stringify({ error: { code: 403, errors: [{ reason: 'forbidden' }] } }), { status: 403 })
    : new Response('{}', { status: 500 }));
  const realLog = console.log;
  const lines = [];
  console.log = (line) => lines.push(String(line));
  const report = {};
  try {
    await assert.rejects(() => uploadAll([a, b], { out, book: 'book', privacy: 'unlisted' }, AUTH, report), /The playlist of en failed.*The thumbnail of en failed/s);
  } finally { globalThis.fetch = realFetch; console.log = realLog; }
  assert.deepEqual(report.failed, ['en']);
  assert.ok(lines.some((line) => /^PLAYLIST FAILED en ID-en: .*500/.test(line)), `the playlist error keeps its own line:\n${lines.join('\n')}`);
  assert.ok(!lines.some((line) => /THUMBNAIL RECORDED/.test(line)), 'a playlist failure is not reported as a thumbnail-only failure');
});

test('Slice 543 check 3: a quota stop in the playlist step after a thumbnail failure lists the thumbnail failure in the summary', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-thumbquota-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  writeFileSync(a.video, 'video en');
  const record = { en: { hash: await videoHash(a.video), id: 'ID-en', privacy: 'unlisted', metaHash: a.hashes.meta } };
  writeFileSync(join(out, 'book', UPLOADED_FILE), JSON.stringify(record));
  const realFetch = globalThis.fetch;
  globalThis.fetch = async (url) => (String(url).includes('/thumbnails/set')
    ? new Response(JSON.stringify({ error: { code: 403, errors: [{ reason: 'forbidden' }] } }), { status: 403 })
    : new Response('{"error":{"errors":[{"reason":"quotaExceeded"}]}}', { status: 403 }));
  const lines = [];
  const realLog = console.log;
  console.log = (line) => lines.push(String(line));
  const report = {};
  let left;
  try { left = await uploadAll([a], { out, book: 'book', privacy: 'unlisted' }, AUTH, report); } finally { globalThis.fetch = realFetch; console.log = realLog; }
  assert.deepEqual(left, ['en']);
  assert.deepEqual(report.failed, ['en']);
  assert.ok(lines.some((line) => /The thumbnail of en failed earlier .*THUMBNAIL FAILED/.test(line)), lines.join('\n'));
});

test('review 1: a failed update is summarised when a later quota stop returns early; the quota list (exit 2) is kept', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-failquota-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  const b = { ...sidecarItem(join(out, 'book', 'de'), 'meta two'), language: 'de' };
  const record = {};
  for (const item of [a, b]) {
    writeFileSync(item.video, `video ${item.language}`);
    record[item.language] = { hash: await videoHash(item.video), id: `ID-${item.language}`, thumbnail: true, playlist: true, done: true, privacy: 'unlisted', metaHash: 'old', thumbHash: item.hashes.thumb };
  }
  writeFileSync(join(out, 'book', UPLOADED_FILE), JSON.stringify(record));
  const stub = scriptedUpload([{ status: 400, body: '{"error":{"message":"title too long"}}' }, { status: 403, body: '{"error":{"errors":[{"reason":"quotaExceeded"}]}}' }]);
  const lines = [];
  const realLog = console.log;
  console.log = (line) => lines.push(String(line));
  let left;
  const report = {};
  try { left = await uploadAll([a, b], { out, book: 'book', privacy: 'unlisted' }, AUTH, report); } finally { stub.restore(); console.log = realLog; }
  assert.deepEqual(left, ['de']);
  assert.deepEqual(report.failed, ['en']);
  assert.equal(exitCodeFor(left, report.failed), 3, 'a quota stop after a failed update exits 3, not 2');
  assert.equal(exitCodeFor(left, []), 2);
  assert.equal(exitCodeFor([], []), 0);
  assert.ok(lines.some((line) => /Updating en failed earlier/.test(line)), lines.join('\n'));
});

test('a quota stop returns the languages left (the process then exits 2)', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-quota-'));
  mkdirSync(join(out, 'book'));
  const items = ['en', 'de'].map((language) => {
    const video = join(out, `${language}.mp4`);
    writeFileSync(video, `video ${language}`);
    writeFileSync(join(out, 'meta.json'), '{}');
    return { language, dir: out, video, thumbnail: video, playlist: 'T', body: {}, refusal: null };
  });
  const stub = scriptedUpload([{ status: 403, body: '{"error":{"errors":[{"reason":"quotaExceeded"}]}}' }]);
  try {
    assert.deepEqual(await uploadAll(items, { out, book: 'book', privacy: 'unlisted' }, AUTH), ['en', 'de']);
  } finally { stub.restore(); }
});

test('--lang is trimmed and validated', () => {
  assert.deepEqual(languagesOf(' en, de ,'), ['en', 'de']);
  assert.throws(() => languagesOf('en,xx'), /unknown: xx/);
  assert.throws(() => languagesOf(' , '), /--lang must be/);
  assert.throws(() => parseUpload(['--lang', 'zz']), /--lang must be/);
});

test('a re-rendered picture or clip is copied again, never served from the old copy', () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-mat-'));
  const source = join(dir, 'page.jpg');
  writeFileSync(source, 'old picture');
  const first = materialise(source, join(dir, 'pictures', 'page.jpg'));
  writeFileSync(source, 'new picture');
  const second = materialise(source, join(dir, 'pictures', 'page.jpg'));
  assert.notEqual(first, second);
  assert.equal(readFileSync(second, 'utf8'), 'new picture');
  assert.equal(materialise(source, join(dir, 'pictures', 'page.jpg')), second);
});

test('Slice 675 part D: a real file is read as it is; a pointer that cannot be smudged is an error naming the pull command, never the pointer bytes', () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-lfs-'));
  const real = join(dir, 'manifest.json');
  const pointer = join(dir, 'pointer.json');
  writeFileSync(real, '{"entries":[]}');
  writeFileSync(pointer, `version https://git-lfs.github.com/spec/v1\noid sha256:${'0'.repeat(64)}\nsize 5\n`);
  assert.equal(readLfs(real).toString('utf8'), '{"entries":[]}');
  assert.throws(() => readLfs(pointer), /is a pointer, not the file.*node tools\/dino\/content\/content\.mjs pull --dir content\/dino --include/);
});

test('voice lines: one grown-ups line per language and one title line per book and language', () => {
  const stories = [{ stem: 'lion-and-mouse', title: 'The Lion and the Mouse', titles: {} }];
  const lines = voiceLines(stories, ['en']);
  assert.deepEqual(lines.map((l) => l.key), ['grown-ups', 'title-lion-and-mouse']);
  assert.equal(lines[0].text, STRINGS.en.grownUps);
  assert.equal(lines[1].text, 'The Lion and the Mouse');
  const warnings = [];
  const faLines = voiceLines(stories, ['fa'], (message) => warnings.push(message));
  assert.deepEqual(faLines.map((l) => l.key), ['grown-ups']);
  assert.match(warnings[0], /title-lion-and-mouse in fa.*no title in fa/);
  assert.throws(() => parseVoiceArgs(['--x', '1']), /Unknown argument/);
  assert.throws(() => checkedList('', ['a'], 'book'), /lists nothing/);
  assert.throws(() => checkedList(',', LANGUAGES, 'lang'), /lists nothing/);
  assert.throws(() => checkedList('en,zz', LANGUAGES, 'lang'), /unknown code\(s\): zz/);
  assert.deepEqual(checkedList('all', ['a', 'b'], 'book'), ['a', 'b']);
});

test('item 8: the opening card shows the credits line under the author, in the video language, and the Elinsoft logo; the closing card the logo', () => {
  const logoSvg = readLogoSvg();
  const opening = openingStill({ language: 'de', coverUrl: 'x', title: 'T', author: 'A', credits: 'Frei erzählt <Märchen>', logoSvg, qrSvg: null });
  assert.match(opening, /class="retold">Frei erzählt &lt;Märchen&gt;</);
  assert.ok(opening.indexOf('class="author"') < opening.indexOf('class="retold"'));
  assert.ok(opening.includes(`<div class="logo">${logoSvg}</div>`));
  const closing = closingStill({ language: 'de', backCoverUrl: 'x', credits: 'c', aiLine: 'a', grownUps: 'g', logoSvg, qrSvg: null });
  assert.ok(closing.includes(`<div class="logo">${logoSvg}</div>`));
  const bare = openingStill({ language: 'en', coverUrl: 'x', title: 'T', author: 'A', qrSvg: null });
  assert.doesNotMatch(bare, /class="retold"|class="logo"/);
});

test('item 8: every card, the QR and the description point at elinsoft.co.uk/dino, never the old address; the logo file is the purple E', async () => {
  assert.equal(SITE_URL, 'https://elinsoft.co.uk/dino');
  assert.equal(SITE_ADDRESS, 'elinsoft.co.uk/dino');
  assert.match(videoMetadata(STORY, 'en').description, /https:\/\/elinsoft\.co\.uk\/dino$/);
  assert.doesNotMatch(videoMetadata(STORY, 'en').description, /sirous/);
  assert.match(await qrSvg(), /^<svg/);
  assert.match(readLogoSvg(), /^<svg[^>]*viewBox="0 0 64 64"/);
  assert.match(readLogoSvg(), /#7B4DFF/);
});

test('item 4: the API error body of a failed call is read into status, reason, domain and message', () => {
  const body = JSON.stringify({ error: { code: 403, message: "The thumbnail can't be set for the specified video.", errors: [{ domain: 'youtube.thumbnail', reason: 'forbidden', message: 'No custom thumbnails' }] } });
  assert.deepEqual(apiErrorDetail({ status: 403, body, message: 'x' }), { status: 403, reason: 'forbidden', domain: 'youtube.thumbnail', message: 'No custom thumbnails', body });
  const plain = apiErrorDetail({ status: 502, body: '<html>bad gateway</html>', message: 'POST answered 502' });
  assert.equal(plain.reason, null);
  assert.equal(plain.message, 'POST answered 502');
  assert.equal(plain.body, '<html>bad gateway</html>');
  assert.equal(apiErrorDetail({ status: 403, body: 'x'.repeat(5000) }).body.length, 2000);
  assert.equal(apiErrorDetail(new Error('network down')).body, '');
});

test('item 4: a failed thumbnail is logged in full and recorded, the playlist step still runs, and a rerun retries only the thumbnail', async () => {
  const dir = mkdtempSync(join(tmpdir(), 'yt-thumb-'));
  const file = join(dir, 'thumbnail.jpg');
  writeFileSync(file, 'jpg');
  const refusal = { status: 403, body: JSON.stringify({ error: { code: 403, message: "The thumbnail can't be set for the specified video.", errors: [{ domain: 'youtube.thumbnail', reason: 'forbidden' }] } }) };
  const logs = [];
  const realLog = console.log;
  console.log = (line) => logs.push(line);
  const entry = { id: 'VID1' };
  const item = { language: 'en', thumbnail: file };
  const stub = scriptedUpload([refusal]);
  let failure;
  try { failure = await thumbnailStep(AUTH, item, entry, () => {}); } finally { stub.restore(); console.log = realLog; }
  assert.equal(failure.status, 403);
  assert.equal(entry.thumbnail, undefined);
  assert.equal(entry.thumbnailError.reason, 'forbidden');
  assert.equal(entry.thumbnailError.domain, 'youtube.thumbnail');
  assert.match(logs.join('\n'), /THUMBNAIL FAILED en VID1: HTTP 403 reason=forbidden/);
  assert.match(logs.join('\n'), /response body: .*youtube\.thumbnail/);
  const retry = scriptedUpload([{ status: 200, body: '{}' }]);
  try { assert.equal(await thumbnailStep(AUTH, item, entry, () => {}), null); } finally { retry.restore(); }
  assert.equal(entry.thumbnail, true);
  assert.equal(entry.thumbnailError, undefined);
});

test('item 4: playlist membership is read back through every page of playlistItems.list', async () => {
  const page = (ids, next) => json({ items: ids.map((videoId) => ({ contentDetails: { videoId } })), ...(next ? { nextPageToken: next } : {}) });
  const found = scriptedUpload([page(['A'], 'p2'), page(['VID1'])]);
  try { assert.equal(await playlistHasVideo(AUTH, 'PL1', 'VID1'), true); } finally { found.restore(); }
  assert.match(found.calls[1].url, /pageToken=p2/);
  const absent = scriptedUpload([page(['A'])]);
  try { assert.equal(await playlistHasVideo(AUTH, 'PL1', 'VID1'), false); } finally { absent.restore(); }
});

test('an apostrophe in an ffconcat path is escaped the ffmpeg way', () => {
  assert.equal(concatFileLine("C:\\out\\Tom's book\\a.png"), "file 'C:/out/Tom'\\''s book/a.png'");
  assert.equal(concatFileLine('/plain/a.png'), "file '/plain/a.png'");
});

test('item 7: channel set-up bodies keep what the channel has, set the text and the kids flag, and the banner is 16:9 at 2560x1440', async () => {
  const { BANNER_HEIGHT, BANNER_WIDTH, CHANNEL_DESCRIPTION, bannerHtml, brandingBody, keywordsString, statusBody } = await import('./lib/channel.mjs');
  const { parseArgs } = await import('./channel.mjs');
  const channel = { id: 'UC1', brandingSettings: { channel: { title: 'Dino', profileColor: '#006600' }, image: { bannerExternalUrl: 'old' } } };
  const body = brandingBody(channel, { bannerUrl: 'new' });
  assert.equal(body.id, 'UC1');
  assert.equal(body.brandingSettings.channel.title, 'Dino');
  assert.equal(body.brandingSettings.channel.profileColor, '#006600');
  assert.equal(body.brandingSettings.channel.description, CHANNEL_DESCRIPTION);
  assert.equal(body.brandingSettings.channel.defaultLanguage, 'en');
  assert.equal(body.brandingSettings.image.bannerExternalUrl, 'new');
  assert.equal(brandingBody(channel).brandingSettings.image.bannerExternalUrl, 'old');
  assert.ok(CHANNEL_DESCRIPTION.includes(SITE_URL));
  assert.equal(keywordsString(['a b', 'c']), '"a b" c');
  assert.deepEqual(statusBody(channel), { id: 'UC1', status: { selfDeclaredMadeForKids: true } });
  assert.equal(BANNER_WIDTH / BANNER_HEIGHT, 16 / 9);
  assert.match(bannerHtml('file:///i.png'), /Dino: Kids Books &amp; Stories/);
  assert.throws(() => parseArgs([]), /--out/);
  assert.equal(parseArgs(['--out', 'x']).yes, false);
});

test('review 1 finding 1: the banner content is sized to sit inside the 773 x 211 safe area', async () => {
  const { BANNER_SAFE_HEIGHT, BANNER_SAFE_WIDTH, bannerHtml } = await import('./lib/channel.mjs');
  const html = bannerHtml('file:///i.png');
  const icon = Number(/img\{height:(\d+)px/.exec(html)[1]);
  const gap = Number(/gap:(\d+)px/.exec(html)[1]);
  const name = Number(/\.name\{font-size:(\d+)px/.exec(html)[1]);
  const tag = Number(/\.tag\{[^}]*font-size:(\d+)px/.exec(html)[1]);
  const wide = (font, text) => font * 0.62 * text.length; // generous bold-sans estimate
  const textWidth = Math.max(wide(name, 'Dino: Kids Books & Stories'), wide(tag * 0.9, 'Read-aloud stories in 15 languages - dinoreader.sirous.uk'));
  assert.ok(icon + gap + textWidth <= BANNER_SAFE_WIDTH, `content ${icon + gap + textWidth} px wide`);
  assert.ok(icon <= BANNER_SAFE_HEIGHT);
});

test('review 1 finding 2: the channel read-back names every wrong field and is empty only when all took', async () => {
  const { CHANNEL_DESCRIPTION, readBackProblems } = await import('./lib/channel.mjs');
  const good = { brandingSettings: { channel: { description: CHANNEL_DESCRIPTION }, image: { bannerExternalUrl: 'u' } }, status: { selfDeclaredMadeForKids: true } };
  assert.deepEqual(readBackProblems(good), []);
  assert.equal(readBackProblems({}).length, 3);
  assert.match(readBackProblems({ ...good, status: { selfDeclaredMadeForKids: false } })[0], /selfDeclaredMadeForKids/);
});

test('review 1 finding 3: publishIfNeeded retries the first insert into a playlist it just created', async () => {
  const status = { privacyStatus: 'unlisted', selfDeclaredMadeForKids: true, madeForKids: true, embeddable: true, uploadStatus: 'processed' };
  const video = (privacyStatus) => json({ items: [{ snippet: { title: 'T', defaultLanguage: 'en' }, status: { ...status, privacyStatus } }] });
  const lag = { status: 404, body: JSON.stringify({ error: { errors: [{ reason: 'playlistNotFound' }] } }) };
  const stub = scriptedUpload([
    video('unlisted'), video('unlisted'), { status: 200, body: '{}' },
    json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus: 'unlisted' } }] }), { status: 200, body: '{}' }, json({ items: [] }),
    lag, { status: 200, body: '{}' }, video('public'),
  ]);
  const entry = { hash: 'h', id: 'VID1', thumbnail: true, playlist: 'skipped', done: true, privacy: 'unlisted' };
  try {
    assert.equal(await publishIfNeeded(AUTH, { language: 'en', playlist: 'T' }, entry, () => {}, async () => {}), true);
  } finally { stub.restore(); }
  assert.equal(entry.playlist, true);
});

const videoAnswer = (privacyStatus) => json({ items: [{ snippet: { title: 'T', defaultLanguage: 'en' }, status: { privacyStatus, selfDeclaredMadeForKids: true, madeForKids: true, embeddable: true, uploadStatus: 'processed' } }] });

test('Slice 543 item 3: publishing reads the playlist first and does not insert a video that is already a member', async () => {
  const stub = scriptedUpload([
    videoAnswer('unlisted'), videoAnswer('unlisted'), { status: 200, body: '{}' },
    json({ items: [{ id: 'PL1', snippet: { title: 'T' }, status: { privacyStatus: 'unlisted' } }] }),
    { status: 200, body: '{}' }, json({ items: [{ contentDetails: { videoId: 'VID1' } }] }), videoAnswer('public'),
  ]);
  const entry = { hash: 'h', id: 'VID1', thumbnail: true, playlist: 'skipped', done: true, privacy: 'unlisted' };
  const realLog = console.log;
  console.log = () => {};
  try {
    assert.equal(await publishIfNeeded(AUTH, { language: 'en', playlist: 'T' }, entry, () => {}, async () => {}), true);
  } finally { stub.restore(); console.log = realLog; }
  assert.equal(stub.calls.some((c) => c.method === 'POST' && c.url.includes('/playlistItems')), false, 'no playlistItems.insert');
  assert.equal(entry.playlist, true);
});

const LOOP_STORIES = [{ ...STORY, stem: 'book-a' }, { ...STORY, stem: 'book-b', title: 'Other', titles: Object.fromEntries(LANGUAGES.map((l) => [l, `O-${l}`])) }];
const uploadsFor = (story, languages) => languages.map((l, i) => ({ id: `${story.stem}-${l}`, title: videoMetadata(story, l).title }));

test('item 10a: the channel\'s uploads (all pages, via the uploads playlist) say which book/language is already up', async () => {
  const stub = scriptedUpload([
    { status: 200, body: JSON.stringify({ items: [{ contentDetails: { relatedPlaylists: { uploads: 'UU1' } } }] }) },
    { status: 200, body: JSON.stringify({ items: [{ snippet: { title: 'p1', resourceId: { videoId: 'V1' } } }], nextPageToken: 'NEXT' }) },
    { status: 200, body: JSON.stringify({ items: [{ snippet: { title: 'p2', resourceId: { videoId: 'V2' } } }] }) },
  ]);
  let uploads;
  try { uploads = await listUploads(AUTH); } finally { stub.restore(); }
  assert.deepEqual(uploads, [{ id: 'V1', title: 'p1' }, { id: 'V2', title: 'p2' }]);
  assert.match(stub.calls[0].url, /channels\?part=contentDetails&mine=true/);
  assert.match(stub.calls[1].url, /playlistItems\?part=snippet&playlistId=UU1&maxResults=50$/);
  assert.match(stub.calls[2].url, /pageToken=NEXT/);
  const found = matchUploads([...uploadsFor(LOOP_STORIES[0], ['en', 'de']), { id: 'X', title: 'unrelated' }], LOOP_STORIES, ['en', 'de', 'fr']);
  assert.deepEqual([...found], [['book-a/en', 'book-a-en'], ['book-a/de', 'book-a-de']]);
});

function loopHarness({ onChannel = new Map(), cache = {}, limitAt = null, failRender = null } = {}) {
  const events = [];
  const onDisk = new Set();
  let maxOnDisk = 0;
  const deps = {
    onChannel, cache: (stem) => cache[stem] ?? {}, log: (line) => events.push(`log ${line}`),
    render: async (job) => { onDisk.add(`${job.stem}/${job.language}`); maxOnDisk = Math.max(maxOnDisk, onDisk.size); events.push(`render ${job.stem}/${job.language}`); return failRender === job.language ? { pass: false, line: `FAIL ${job.language}` } : { pass: true, line: `PASS ${job.language}` }; },
    upload: async (job) => { events.push(`upload ${job.stem}/${job.language}`); return { left: limitAt === job.language ? [job.language] : [] }; },
    removeDir: (job) => { onDisk.delete(`${job.stem}/${job.language}`); events.push(`remove ${job.stem}/${job.language}`); },
  };
  return { deps, events, maxOnDisk: () => maxOnDisk, onDisk };
}
const jobsFor = (stem, languages) => languages.map((language) => ({ stem, language, story: LOOP_STORIES[0] }));
const RUN_OPTIONS = { out: 'W', book: 'book-a', lang: 'en,de,fr' };

test('item 10: one loop per video: render, upload, delete, before the next render; never two videos on disk', async () => {
  const h = loopHarness();
  const result = await runLoop(jobsFor('book-a', ['en', 'de', 'fr']), RUN_OPTIONS, h.deps);
  assert.deepEqual(h.events.filter((e) => !e.startsWith('log')), ['render book-a/en', 'upload book-a/en', 'remove book-a/en', 'render book-a/de', 'upload book-a/de', 'remove book-a/de', 'render book-a/fr', 'upload book-a/fr', 'remove book-a/fr']);
  assert.equal(h.maxOnDisk(), 1);
  assert.deepEqual([result.code, result.uploaded, result.skipped], [0, 3, 0]);
});

test('item 10b: when the upload limit is hit the loop stops at once, deletes that folder, renders nothing more and prints the resume command', async () => {
  const h = loopHarness({ limitAt: 'de' });
  const result = await runLoop(jobsFor('book-a', ['en', 'de', 'fr']), RUN_OPTIONS, h.deps);
  const steps = h.events.filter((e) => !e.startsWith('log'));
  assert.deepEqual(steps.slice(-2), ['upload book-a/de', 'remove book-a/de']);
  assert.equal(steps.includes('render book-a/fr'), false);
  assert.equal(h.onDisk.size, 0);
  assert.equal(result.code, EXIT_UPLOAD_STOP);
  assert.ok(h.events.includes('log resume: node run.mjs --out W --book book-a --lang en,de,fr --yes'));
});

test('s435-4 high 1: a half-done video (id, not done) keeps its entry when the re-rendered mp4 differs, so no second videos.insert', () => {
  const record = { en: { hash: 'old', id: 'HALF', thumbnail: true } };
  const result = entryFor(record, 'en', 'new-render');
  assert.equal(result.replaced, null);
  assert.equal(result.entry.id, 'HALF');
});

test('s435-4 high 2: an upload that throws (thumbnail or playlist failure) marks that video incomplete; the loop goes on and exits 1', async () => {
  const h = loopHarness();
  h.deps.upload = async (job) => { h.events.push(`upload ${job.stem}/${job.language}`); if (job.language === 'de') throw new Error('The thumbnail of de failed'); return { left: [] }; };
  const result = await runLoop(jobsFor('book-a', ['en', 'de', 'fr']), RUN_OPTIONS, h.deps);
  assert.ok(h.events.includes('render book-a/fr'));
  assert.ok(h.events.includes('remove book-a/de'));
  assert.ok(h.events.some((e) => e.startsWith('log INCOMPLETE book-a/de')));
  assert.deepEqual([result.code, result.failed, result.uploaded], [1, 1, 2]);
});

test('s435-4 high 3: a failed render check prints its problems before the folder is deleted', async () => {
  const h = loopHarness({ failRender: 'de' });
  const render = h.deps.render;
  h.deps.render = async (job) => { const r = await render(job); return r.pass ? r : { ...r, problems: ['ar has 110 manifest entries; English has 107'] }; };
  await runLoop(jobsFor('book-a', ['en', 'de']), RUN_OPTIONS, h.deps);
  assert.ok(h.events.some((e) => e.includes('problem book-a/de: ar has 110')));
});

test('item 10b: a video that fails its render check is deleted, not uploaded, and the loop goes on; the run exits 1', async () => {
  const h = loopHarness({ failRender: 'de' });
  const result = await runLoop(jobsFor('book-a', ['en', 'de', 'fr']), RUN_OPTIONS, h.deps);
  assert.equal(h.events.includes('upload book-a/de'), false);
  assert.ok(h.events.includes('render book-a/fr'));
  assert.deepEqual([result.code, result.failed, result.uploaded], [1, 1, 2]);
  assert.equal(h.onDisk.size, 0);
});

test('item 10c: the book cache folder is one per book (not per language), inside the work folder', () => {
  const out = resolve('W');
  assert.equal(bookCacheDir(out, 'book-a'), join(out, BOOK_CACHE, 'book-a'));
  assert.notEqual(bookCacheDir(out, 'book-a'), bookCacheDir(out, 'book-b'));
  const source = readFileSync(new URL('./lib/render-video.mjs', import.meta.url), 'utf8');
  assert.match(source, /sharedDir: cacheDir \? resolve\(cacheDir\) : workDir/);
  assert.match(source, /join\(sharedDir, 'pictures', name\)/);
  assert.match(source, /join\(sharedDir, 'chrome-profile'\)/);
});

test('item 10d: a rerun skips every language the channel already has, and finishes a half-done one the cache knows', async () => {
  const onChannel = new Map([['book-a/en', 'ID1'], ['book-a/de', 'ID2']]);
  assert.equal(alreadyUp('book-a/en', onChannel, { 'book-a': {} }), true, 'on the channel, no local file: skipped (a lost uploaded.json never makes a duplicate)');
  assert.equal(alreadyUp('book-a/fr', onChannel, { 'book-a': {} }), false);
  assert.equal(alreadyUp('book-a/de', onChannel, { 'book-a': { de: { id: 'ID2', done: false } } }), false, 'thumbnail or playlist still missing: resumed');
  const h = loopHarness({ onChannel, cache: { 'book-a': { de: { id: 'ID2', done: false } } } });
  const result = await runLoop(jobsFor('book-a', ['en', 'de', 'fr']), RUN_OPTIONS, h.deps);
  assert.deepEqual(h.events.filter((e) => e.startsWith('render')), ['render book-a/de', 'render book-a/fr']);
  assert.equal(result.skipped, 1);
});

test('item 10e: the work folder is D:/ReadTheStupidText-worktrees/youtube-work/, and a tmp/ folder is refused', () => {
  assert.equal(WORK_ROOT, 'D:/ReadTheStupidText-worktrees/youtube-work/');
  assert.equal(parseRun([]).out, resolve(WORK_ROOT));
  assert.throws(() => parseRun(['--out', 'D:/ReadTheStupidText-worktrees/s435-3/tmp/youtube']), /tmp\//);
  assert.throws(() => assertWorkRoot(join('x', 'tmp')), /cleanup session/);
  assert.deepEqual(parseRun(['--book', 'book-a', '--lang', 'en', '--yes']).yes, true);
  assert.deepEqual(jobsOf({ book: 'all', lang: 'en,de' }, LOOP_STORIES).map((j) => `${j.stem}/${j.language}`), ['book-a/en', 'book-a/de', 'book-b/en', 'book-b/de']);
  assert.throws(() => jobsOf({ book: 'nope', lang: 'en' }, LOOP_STORIES), /not a free book/);
});

test('Slice 543 item 4: a thumbnail error on one language is recorded, the next language still runs, and the run fails at the end', async () => {
  const out = mkdtempSync(join(tmpdir(), 'yt-thumbfail-'));
  const a = sidecarItem(join(out, 'book', 'en'));
  const b = { ...sidecarItem(join(out, 'book', 'de'), 'meta two'), language: 'de' };
  const record = {};
  for (const item of [a, b]) {
    writeFileSync(item.video, `video ${item.language}`);
    record[item.language] = { hash: await videoHash(item.video), id: `ID-${item.language}`, playlist: true, privacy: 'unlisted', metaHash: item.hashes.meta };
  }
  const recordFile = join(out, 'book', UPLOADED_FILE);
  writeFileSync(recordFile, JSON.stringify(record));
  const refusal = { status: 403, body: JSON.stringify({ error: { code: 403, message: 'no custom thumbnails', errors: [{ domain: 'youtube.thumbnail', reason: 'forbidden' }] } }) };
  const stub = scriptedUpload([refusal, { status: 200, body: '{}' }, videoAnswer('unlisted')]);
  const realLog = console.log;
  console.log = () => {};
  const report = {};
  try { await assert.rejects(uploadAll([a, b], { out, book: 'book', privacy: 'unlisted' }, AUTH, report), /thumbnail of en failed/); } finally { stub.restore(); console.log = realLog; }
  assert.equal(stub.calls.length, 3, 'de was still handled after en failed');
  assert.deepEqual(report.failed, ['en']);
  const saved = JSON.parse(readFileSync(recordFile, 'utf8'));
  assert.equal(saved.en.thumbnailError.reason, 'forbidden');
  assert.equal(saved.en.done, undefined);
  assert.equal(saved.de.done, true);
});

test('Slice 480 trailer mode: needs a title, uploads unlisted and made for kids, never twice', async () => {
  const { parseArgs, trailerBody, uploadTrailer } = await import('./upload.mjs');
  assert.throws(() => parseArgs(['--trailer', 'x.mp4']), /--title/);
  const options = parseArgs(['--trailer', 'x.mp4', '--title', 'Dino Reader trailer']);
  assert.equal(options.privacy, 'unlisted');
  const body = trailerBody(options);
  assert.equal(body.status.privacyStatus, 'unlisted');
  assert.equal(body.status.selfDeclaredMadeForKids, true);
  assert.equal(body.snippet.title, 'Dino Reader trailer');
  const dir = mkdtempSync(join(tmpdir(), 'yt-trailer-'));
  const video = join(dir, 'trailer.mp4');
  writeFileSync(video, 'not really a video');
  const sent = [];
  const logs = [];
  const io = { log: (line) => logs.push(line), uploadVideo: async (auth, file, sentBody) => { sent.push(sentBody); return 'vid1'; }, readBack: async () => ({ privacy: 'unlisted' }) };
  assert.equal(await uploadTrailer('t', { ...options, trailer: video }, io), 'vid1');
  assert.equal(sent.length, 1);
  assert.equal(await uploadTrailer('t', { ...options, trailer: video }, io), 'vid1');
  assert.equal(sent.length, 1, 'the same file is not uploaded again');
  assert.ok(logs.some((line) => line.startsWith('SKIP trailer')));
  await assert.rejects(() => uploadTrailer('t', { ...options, trailer: join(dir, 'missing.mp4') }, io), /no file/);
});
