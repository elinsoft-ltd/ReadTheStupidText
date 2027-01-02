// Run: node --test .github/scripts/publish-square-covers.test.mjs (Slice 839 C; injected fakes, no network, no ImageMagick except the one real cut test when it is installed).
import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import {
    coverAddressOf, cutArguments, imageMagickCommands, imageMagickCutter, looksLikeJpeg, publishSquareCovers, sameBytes, squareAddressOf, squareOneBook, squareSideOf, summaryOf, wranglerUploader,
} from './publish-square-covers.mjs';
import { wranglerCommand } from './r2-wrangler.mjs';

const LIST = 'https://dinoreader.sirous.uk/api/stories';
const A = 'a'.repeat(32);
const B = 'b'.repeat(32);
const C = 'c'.repeat(32);
const jpeg = (...rest) => Buffer.from([0xff, 0xd8, 0xff, ...rest]);
const UNCUT = jpeg(1, 2, 3, 4);
const SQUARE = jpeg(9, 9, 9, 9);
const coverOf = (id) => `/api/stories/${id}/cover?v=2`;
const story = (id) => ({ id, coverUrl: coverOf(id) });

/** A fake web: `answers` maps a full URL (without the list's cache-buster) to bytes or a status. */
function fakeFetch(stories, answers, seen = []) {
    return async (url) => {
        seen.push(url);
        const parsed = new URL(url);
        if (parsed.pathname === '/api/stories') return { status: 200, json: async () => ({ stories }) };
        const key = `${parsed.pathname}${parsed.search}`;
        const answer = answers[key];
        if (answer === undefined) return { status: 404, arrayBuffer: async () => new ArrayBuffer(0) };
        if (typeof answer === 'number') return { status: answer, arrayBuffer: async () => new ArrayBuffer(0) };
        return { status: 200, arrayBuffer: async () => answer.buffer.slice(answer.byteOffset, answer.byteOffset + answer.length) };
    };
}

function harness(stories, answers, { dryRun = false, cut = async () => SQUARE } = {}) {
    const uploads = [];
    const seen = [];
    const logs = [];
    const run = () => publishSquareCovers({ listUrl: LIST, fetchImpl: fakeFetch(stories, answers, seen), cut, upload: async (key, bytes) => void uploads.push({ key, bytes }), dryRun, log: (line) => logs.push(line) });
    return { run, uploads, seen, logs };
}

test('a book whose ?sq=1 answer is still the uncut cover gets its square uploaded under cover-square.jpg, and nothing else is written', async () => {
    const h = harness([story(A)], { [coverOf(A)]: UNCUT, [`${coverOf(A)}&sq=1`]: UNCUT });
    const result = await h.run();
    assert.deepEqual(result.uploaded, [A]);
    assert.deepEqual(h.uploads.map((upload) => upload.key), [`dinoreader/stories/${A}/cover-square.jpg`]);
    assert.ok(sameBytes(h.uploads[0].bytes, SQUARE));
});

test('a second run uploads nothing: the live ?sq=1 answer already is the square', async () => {
    const h = harness([story(A)], { [coverOf(A)]: UNCUT, [`${coverOf(A)}&sq=1`]: SQUARE });
    const result = await h.run();
    assert.deepEqual(result.same, [A]);
    assert.equal(h.uploads.length, 0);
});

test('a replaced cover gets a new square: the square of the new cover differs from the live answer', async () => {
    const h = harness([story(A)], { [coverOf(A)]: jpeg(7, 7, 7), [`${coverOf(A)}&sq=1`]: SQUARE }, { cut: async (bytes) => jpeg(...bytes.subarray(3), 1) });
    assert.deepEqual((await h.run()).uploaded, [A]);
});

test('--dry-run uploads nothing and says which books would be', async () => {
    const h = harness([story(A)], { [coverOf(A)]: UNCUT, [`${coverOf(A)}&sq=1`]: UNCUT }, { dryRun: true });
    const result = await h.run();
    assert.deepEqual(result.dry, [A]);
    assert.equal(h.uploads.length, 0);
    assert.match(summaryOf(result, true).line, /dry run.*1 would be uploaded/);
});

test('one failed book does not stop the others; the summary names it and the exit code is 1', async () => {
    const h = harness([story(A), story(B), story(C)], {
        [coverOf(A)]: UNCUT, [`${coverOf(A)}&sq=1`]: UNCUT,
        [coverOf(B)]: 500,
        [coverOf(C)]: UNCUT, [`${coverOf(C)}&sq=1`]: UNCUT,
    });
    const result = await h.run();
    assert.deepEqual(result.uploaded, [A, C]);
    assert.deepEqual(result.failed.map((entry) => entry.id), [B]);
    const summary = summaryOf(result, false);
    assert.equal(summary.exitCode, 1);
    assert.ok(summary.line.includes(B));
    assert.equal(summaryOf({ uploaded: [A], same: [], dry: [], skipped: [], failed: [] }, false).exitCode, 0);
});

test('a cover that is not a JPEG, or a cut that is not, fails that book and uploads nothing', async () => {
    const notJpeg = Buffer.from('<html>');
    const h = harness([story(A), story(B)], { [coverOf(A)]: notJpeg, [coverOf(B)]: UNCUT, [`${coverOf(B)}&sq=1`]: UNCUT }, { cut: async (bytes) => (bytes.equals(UNCUT) ? notJpeg : SQUARE) });
    const result = await h.run();
    assert.deepEqual(result.failed.map((entry) => entry.id).sort(), [A, B]);
    assert.equal(h.uploads.length, 0);
});

test('a story with no coverUrl is left alone', async () => {
    const h = harness([{ id: A }, { id: B, coverUrl: null }], {});
    const result = await h.run();
    assert.deepEqual(result, { uploaded: [], same: [], dry: [], skipped: [], failed: [] });
    assert.equal(h.seen.length, 1, 'only the list was read');
});

test('an id or address of the wrong shape never becomes a key, a file path or a request', async () => {
    assert.equal(coverAddressOf({ id: '../../x', coverUrl: '/api/stories/../../x/cover' }, LIST), null);
    assert.equal(coverAddressOf({ id: A.toUpperCase(), coverUrl: `/api/stories/${A.toUpperCase()}/cover` }, LIST), null);
    assert.equal(coverAddressOf({ id: A, coverUrl: `/api/stories/${B}/cover` }, LIST), null, 'the id in the path must be the story id');
    assert.equal(coverAddressOf({ id: A, coverUrl: `https://evil.test/api/stories/${A}/cover` }, LIST), null, 'another host is never asked');
    assert.equal(coverAddressOf({ id: A, coverUrl: `/api/stories/${A}/download` }, LIST), null);
    assert.equal(coverAddressOf({ id: A, coverUrl: `/api/stories/${A}/cover/x` }, LIST), null);
    assert.equal(coverAddressOf({ id: A, coverUrl: 7 }, LIST), null);
    assert.equal(coverAddressOf(null, LIST), null);
    const h = harness([{ id: '../../x', coverUrl: '/api/stories/../../x/cover' }, { id: A, coverUrl: `https://evil.test/api/stories/${A}/cover` }], {});
    const result = await h.run();
    assert.equal(result.uploaded.length, 0);
    assert.equal(h.seen.length, 1, 'no request but the list');
    assert.deepEqual(result.skipped, ['invalid-id', A]);
});

test('the address of a book keeps its version and the square address adds sq=1', () => {
    const cover = coverAddressOf(story(A), LIST);
    assert.equal(cover.toString(), `https://dinoreader.sirous.uk${coverOf(A)}`);
    assert.equal(squareAddressOf(cover).toString(), `https://dinoreader.sirous.uk${coverOf(A)}&sq=1`);
    assert.equal(coverAddressOf({ id: A, coverUrl: `/dino/api/stories/${A}/cover` }, 'https://x.workers.dev/dino/api/stories').pathname, `/dino/api/stories/${A}/cover`);
});

test('squareOneBook reads the cover before anything is cut, and a 404 ?sq=1 fails the book', async () => {
    const deps = { listUrl: LIST, cut: async () => SQUARE, upload: async () => { throw new Error('no upload'); }, dryRun: false };
    await assert.rejects(squareOneBook(story(A), { ...deps, fetchImpl: fakeFetch([], { [coverOf(A)]: UNCUT }) }), /answered 404/);
});

test('the cut arguments strip metadata, cut the centre and name the output format, and the side is the shorter edge', () => {
    const args = cutArguments('in.jpg[0]', 'out.jpg', 288);
    assert.deepEqual(args, ['in.jpg[0]', '-gravity', 'center', '-crop', '288x288+0+0', '+repage', '-strip', '-quality', '90', 'jpeg:out.jpg']);
    assert.equal(squareSideOf('288 384\n'), 288);
    assert.equal(squareSideOf('500 300'), 300);
    assert.throws(() => squareSideOf('x y'), /unreadable/);
    assert.throws(() => squareSideOf('0 5'), /unreadable/);
});

test('magick is preferred, convert and identify are the fallback, none is an error', () => {
    assert.deepEqual(imageMagickCommands((command) => command === 'magick').convert, ['magick']);
    assert.deepEqual(imageMagickCommands((command) => command !== 'magick'), { convert: ['convert'], identify: ['identify'] });
    assert.throws(() => imageMagickCommands(() => false), /not installed/);
});

test('the uploader puts the bytes with wrangler, tries three times, and never prints wrangler output', async () => {
    const calls = [];
    const spawn = (command, args) => { calls.push(args); return { status: calls.length < 3 ? 1 : 0, stdout: 'secret account', stderr: 'secret' }; };
    const commandOf = (args) => wranglerCommand(args, 'node', 'wrangler.js'); // the test job installs no wrangler
    await wranglerUploader(process.env.TMPDIR || '/tmp', spawn, commandOf)(`dinoreader/stories/${A}/cover-square.jpg`, SQUARE);
    assert.equal(calls.length, 3);
    assert.ok(calls[0].includes(`readthestupidtext-downloads/dinoreader/stories/${A}/cover-square.jpg`));
    assert.ok(calls[0].includes('--remote') && calls[0].includes('image/jpeg'));
    await assert.rejects(wranglerUploader(process.env.TMPDIR || '/tmp', () => ({ status: 7 }), commandOf)('k', SQUARE),(error) => /failed after 3 tries/.test(error.message) && !/secret/.test(error.message));
});

test('the script itself removes nothing and writes only the one key it is given', () => {
    const text = readFileSync(new URL('./publish-square-covers.mjs', import.meta.url), 'utf8');
    assert.ok(!/r2\s+object\s+delete|wranglerDeleteArgs|DELETE/i.test(text));
    assert.equal((text.match(/upload\(/g) ?? []).length, 1);
    assert.ok(!/\$\{\s*(?:story|cover)\.[a-z]+\s*\}.*(?:spawn|exec)/.test(text));
});

test('review 1 #2: the workflow step has a time limit, never blocks the others, and the tools are killed after a limit', () => {
    const workflow = readFileSync(new URL('../workflows/dino-store.yml', import.meta.url), 'utf8').replaceAll('\r\n', '\n');
    const at = workflow.indexOf('id: squarecovers\n');
    const step = workflow.slice(at, workflow.indexOf('- name:', at));
    assert.match(step, /continue-on-error: true/);
    assert.match(step, /timeout-minutes: \d+/);
    assert.match(step, /steps\.publish\.outputs\.ran == 'true'/);
    assert.match(workflow, /if: always\(\) && steps\.squarecovers\.outcome == 'failure'/);
    assert.match(workflow, /- '\.github\/scripts\/publish-square-covers\.mjs'/);
    const text = readFileSync(new URL('./publish-square-covers.mjs', import.meta.url), 'utf8');
    assert.equal((text.match(/timeout: TOOL_TIMEOUT_MS/g) ?? []).length, 2, 'ImageMagick and wrangler');
    assert.match(text, /redirect: 'error'/);
});

const haveMagick = spawnSync('convert', ['-version']).status === 0 && spawnSync('identify', ['-version']).status === 0;
test('real ImageMagick: a 40x60 picture is cut to its centre 40x40 square, the same bytes twice', { skip: !haveMagick }, async () => {
    const made = spawnSync('convert', ['-size', '40x60', 'gradient:red-blue', 'jpeg:-'], { maxBuffer: 1 << 20 });
    assert.equal(made.status, 0);
    const cutter = imageMagickCutter();
    const first = await cutter(made.stdout);
    const second = await cutter(made.stdout);
    assert.ok(looksLikeJpeg(first));
    assert.ok(sameBytes(first, second));
    const size = spawnSync('identify', ['-format', '%w %h', 'jpeg:-'], { input: first });
    assert.equal(String(size.stdout), '40 40');
});
