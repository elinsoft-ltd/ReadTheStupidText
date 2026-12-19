import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import test from 'node:test';

import { EVERYTHING, expandLockChange, parseChanged, presentPaths, readChanges } from './content-lock-paths.mjs';

const OUTPUT = 'changed\tcontent/dino/b1/pictures/1.jpg\nadded\tcontent/dino/b2/story.md\ndeleted\tcontent/dino/b3/audio/fa/a.m4a\n';

test('parseChanged reads status and path from each line', () => {
    assert.deepEqual(parseChanged(OUTPUT), [
        { status: 'changed', path: 'content/dino/b1/pictures/1.jpg' },
        { status: 'added', path: 'content/dino/b2/story.md' },
        { status: 'deleted', path: 'content/dino/b3/audio/fa/a.m4a' },
    ]);
    assert.deepEqual(parseChanged(''), []);
});

test('a change without content.lock is returned as it is', () => {
    const files = ['src/a.cs', 'content/dino/b1/story.md'];
    assert.equal(expandLockChange(files, null), files);
});

test('content.lock is replaced by the paths it moved, never kept', () => {
    const out = expandLockChange(['content.lock', 'tools/x.mjs'], parseChanged(OUTPUT));
    assert.deepEqual(out, ['tools/x.mjs', 'content/dino/b1/pictures/1.jpg', 'content/dino/b2/story.md', 'content/dino/b3/audio/fa/a.m4a']);
});

test('an unknown answer becomes the everything prefix, so a caller runs more and never less', () => {
    assert.deepEqual(expandLockChange(['content.lock'], null), [EVERYTHING]);
});

test('presentPaths drops deleted paths', () => {
    assert.deepEqual(presentPaths(parseChanged(OUTPUT)), ['content/dino/b1/pictures/1.jpg', 'content/dino/b2/story.md']);
});

test('readChanges: exit 3 and any failure are unknown, exit 0 is parsed', () => {
    const run = (status, stdout = '') => () => ({ status, stdout });
    assert.equal(readChanges('origin/main', run(3)), null);
    assert.equal(readChanges('origin/main', run(1)), null);
    assert.deepEqual(readChanges('origin/main', run(0, OUTPUT)).map((change) => change.status), ['changed', 'added', 'deleted']);
});

test('readChanges reads an answer above 1 MiB (a large pin move) with the real spawnSync', () => {
    const lines = 60000;
    const emit = `process.stdout.write('changed\\tcontent/dino/book/audio/fa/clip-0000000000000000000000000000.m4a\\n'.repeat(${lines}))`;
    const run = (_command, _args, options) => spawnSync(process.execPath, ['-e', emit], options);
    const changes = readChanges('origin/main', run);
    assert.equal(changes?.length, lines);
});

test('readChanges names the error code of a child that could not run', () => {
    const logged = [];
    const original = console.error;
    console.error = (text) => logged.push(text);
    try {
        assert.equal(readChanges('origin/main', () => ({ status: null, error: { code: 'ENOBUFS' } })), null);
    } finally {
        console.error = original;
    }
    assert.match(logged.join('\n'), /could not run \(ENOBUFS\)/);
});
