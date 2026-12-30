import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { cacheName, fetchOne, filesToFetch, inParallel, optionsOf, readArgs } from './fetch-live-audio-packs.mjs';

const list = {
    stories: [
        { id: 'aa', version: 7, bytes: 4, downloadUrl: '/api/stories/aa/download?v=7', audio: { fa: { version: 2, bytes: 5, url: '/api/stories/aa/audio/fa?v=2' } } },
        { id: 'bb', version: 1, bytes: 6, downloadUrl: '/api/stories/bb/download?v=1' },
    ],
};
const pack = { label: 'aa fa v2', key: 'dinoreader/stories/aa/audio-fa-v2.zip', bytes: 5, file: 'pack' };

/** Runs `work` in its own temp folder, removed afterwards. */
async function inFolder(work) {
    const folder = mkdtempSync(join(tmpdir(), 'live-packs-'));
    try {
        await work(folder);
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

/** A wrangler stand-in that writes `contents` in turn to the `--file` path (null: fails instead). */
function wranglerWriting(...contents) {
    const calls = [];
    const run = async (args) => {
        const content = contents[calls.length];
        calls.push(args);
        if (content === null) return 'wrangler ended with 1';
        writeFileSync(args[args.indexOf('--file') + 1], content);
        return null;
    };
    return { calls, run };
}

test('a cache file is named the way check-audio --live looks for it', () => {
    assert.equal(cacheName('/api/stories/aa/audio/fa?v=2'), '_api_stories_aa_audio_fa_v_2');
    assert.equal(cacheName('/dl/fa-v2.zip'), '_dl_fa-v2.zip');
});

test('the text and every sound pack of a book are fetched, at the live versions', () => {
    assert.deepEqual(filesToFetch(list).map((file) => file.key), [
        'dinoreader/stories/aa/story-v7.dino', 'dinoreader/stories/aa/audio-fa-v2.zip', 'dinoreader/stories/bb/story-v1.dino',
    ]);
    assert.deepEqual(filesToFetch(list, ['bb']).map((file) => file.file), ['_api_stories_bb_download_v_1']);
    assert.throws(() => filesToFetch(list, ['zz']), /not in the live store list: zz/);
});

test('the bucket is only ever read', () => {
    assert.deepEqual(readArgs('k', 'f').slice(0, 3), ['r2', 'object', 'get']);
    const source = readFileSync(new URL('./fetch-live-audio-packs.mjs', import.meta.url), 'utf8');
    assert.doesNotMatch(source, /'(put|delete|deploy)'|wranglerArgs|wranglerDeleteArgs/);
});

test('a whole file already there is kept, one of another size is fetched again', () => inFolder(async (folder) => {
    writeFileSync(join(folder, pack.file), 'whole');
    const { calls, run } = wranglerWriting('fresh');
    assert.equal((await fetchOne(pack, folder, run)).state, 'kept');
    assert.equal(calls.length, 0);

    writeFileSync(join(folder, pack.file), 'cut');
    assert.equal((await fetchOne(pack, folder, run)).state, 'fetched');
    assert.equal(readFileSync(join(folder, pack.file), 'utf8'), 'fresh');
}));

test('a failed or short read is tried again, and three failures leave no file', () => inFolder(async (folder) => {
    const second = wranglerWriting(null, 'cut', 'whole');
    assert.equal((await fetchOne(pack, folder, second.run)).state, 'fetched');
    assert.equal(second.calls.length, 3);

    rmSync(join(folder, pack.file));
    const never = wranglerWriting('cut', 'cut', 'cut', 'whole');
    const result = await fetchOne(pack, folder, never.run);
    assert.equal(result.state, 'failed');
    assert.match(result.why, /not the 5 bytes/);
    assert.equal(never.calls.length, 3);
    assert.equal(existsSync(join(folder, pack.file)), false);
    assert.deepEqual(readdirSync(folder), []);
}));

test('work runs at most the given number at once and answers in order', async () => {
    let running = 0;
    let most = 0;
    const results = await inParallel([1, 2, 3, 4, 5], 2, async (value) => {
        most = Math.max(most, ++running);
        await new Promise((done) => { setTimeout(done, 5); });
        running--;
        return value * 10;
    });
    assert.deepEqual(results, [10, 20, 30, 40, 50]);
    assert.equal(most, 2);
});

test('the command line names the folder and the books, and defaults to the folder the check reads', () => {
    assert.deepEqual(optionsOf(['--book', 'aa', '--book', 'bb'], 'temp'), { ids: ['aa', 'bb'], folder: join('temp', 'dino-live-audio') });
    assert.match(optionsOf(['cache', '--book', 'aa']).folder, /cache$/);
});

test('a mistyped option or a --book with no id is an error, never "every book" (Slice 769 B1)', () => {
    assert.throws(() => optionsOf(['--bok', 'aa']), /unknown option --bok/);
    assert.throws(() => optionsOf(['--book']), /--book needs a book id/);
    assert.throws(() => optionsOf(['--book', '--book', 'aa']), /--book needs a book id/);
});

test('an entry whose list has no byte count is fetched and kept as a non-empty file, never reused later (Slice 769 B1)', async () => {
    const folder = mkdtempSync(join(tmpdir(), 'live-null-'));
    try {
        const run = async (args) => { writeFileSync(args.at(-1), 'data'); return null; };
        const item = { label: 'x', key: 'k', bytes: null, file: 'f' };
        assert.equal((await fetchOne(item, folder, run)).state, 'fetched');
        assert.equal((await fetchOne(item, folder, run)).state, 'fetched', 'unknown size: refetched, not kept');
        const empty = async (args) => { writeFileSync(args.at(-1), ''); return null; };
        assert.equal((await fetchOne({ ...item, file: 'g' }, folder, empty)).state, 'failed');
    } finally { rmSync(folder, { recursive: true, force: true }); }
});
