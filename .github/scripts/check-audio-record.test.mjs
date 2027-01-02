import test from 'node:test';
import assert from 'node:assert/strict';

import { execFileSync, spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { LockUnreadableError, describe, diffArgs, missingRecords, readMovedPaths, soundBooks, withLockPaths } from './check-audio-record.mjs';

// Slice 840 C: the exact-record check runs only on books whose sound or record moved.
test('soundBooks names each book whose clips or record moved, once, and no other', () => {
    const changed = ['content/dino/b2/audio-cast.json', 'content/dino/b1/audio/fa/c1.m4a', 'content/dino/b1/audio-cast.json', 'content/dino/b3/book.json', 'src/a.cs'];
    assert.deepEqual(soundBooks(changed), ['b1', 'b2']);
});

// Slice 675 part C3: a content.lock change stands for the paths it moved.
test('content.lock is replaced by the clip paths it moved, so a missing track and record are found', () => {
    const moved = [{ status: 'added', path: 'content/dino/b1/audio/fa/c1.m4a' }, { status: 'deleted', path: 'content/dino/b1/audio/fa/old.m4a' }];
    const changed = withLockPaths(['content.lock'], () => moved);
    assert.deepEqual(changed, ['content/dino/b1/audio/fa/c1.m4a']);
    assert.equal(missingRecords(changed).length, 1);
});

test('content.lock with no earlier index (null) leaves nothing to compare, and a change without the lock is untouched', () => {
    assert.deepEqual(withLockPaths(['content.lock', 'src/a.cs'], () => null), ['src/a.cs']);
    const files = ['content/dino/b1/story.md'];
    assert.equal(withLockPaths(files, () => { throw new Error('must not read'); }), files);
});

// Slice 675 part C review #3: a failure to read the moved paths must not pass as "nothing changed".
test('readMovedPaths: exit 3 is the first pin (null), exit 0 is parsed, every other exit (no key, store down, crash, no process) throws', () => {
    const run = (status, stdout = '') => () => ({ status, stdout });
    assert.equal(readMovedPaths('base', run(3)), null);
    assert.deepEqual(readMovedPaths('base', run(0, 'added\tcontent/dino/b1/audio/fa/c1.m4a\n')), [{ status: 'added', path: 'content/dino/b1/audio/fa/c1.m4a' }]);
    for (const status of [1, 2, 137, null]) {
        assert.throws(() => readMovedPaths('base', run(status)), (error) => error instanceof LockUnreadableError && error.message.includes(`exited ${status}`));
    }
});

test('a pin change whose paths cannot be read fails the check (exit 1 with the reason) instead of passing', () => {
    const script = fileURLToPath(new URL('./check-audio-record.mjs', import.meta.url));
    const repo = mkdtempSync(join(tmpdir(), 'car-'));
    try {
        const git = (...args) => execFileSync('git', args, { cwd: repo, encoding: 'utf8', env: { ...process.env, GIT_AUTHOR_NAME: 't', GIT_AUTHOR_EMAIL: 't@example.invalid', GIT_COMMITTER_NAME: 't', GIT_COMMITTER_EMAIL: 't@example.invalid' } });
        git('init', '-q', '-b', 'main');
        writeFileSync(join(repo, 'content.lock'), 'a'.repeat(40) + '\n');
        git('add', '-A');
        git('commit', '-q', '-m', 'base');
        const base = git('rev-parse', 'HEAD').trim();
        writeFileSync(join(repo, 'content.lock'), 'b'.repeat(40) + '\n' + 'c'.repeat(64) + '\n');
        git('commit', '-q', '-a', '-m', 'pin');
        const env = { ...process.env, DINO_CONTENT_R2_ACCOUNT_ID: '', DINO_CONTENT_R2_READ_ACCESS_KEY_ID: '', DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY: '' };
        // The base lock has one line (the first pin): nothing to compare, the check passes with a notice.
        const first = spawnSync(process.execPath, [script, base, 'HEAD'], { cwd: repo, encoding: 'utf8', env });
        assert.equal(first.status, 0, first.stderr);
        assert.match(first.stdout, /no earlier two-line lock/);
        // The base lock has two lines and the key is missing: the paths cannot be read, so the check fails.
        git('commit', '-q', '--allow-empty', '-m', 'second pin base');
        const second = git('rev-parse', 'HEAD').trim();
        writeFileSync(join(repo, 'content.lock'), 'd'.repeat(40) + '\n' + 'e'.repeat(64) + '\n');
        git('commit', '-q', '-a', '-m', 'pin 2');
        const failed = spawnSync(process.execPath, [script, second, 'HEAD'], { cwd: repo, encoding: 'utf8', env });
        assert.equal(failed.status, 1);
        assert.match(failed.stderr, /::error::content\.lock changed but the clip paths it moved could not be read/);
    } finally {
        rmSync(repo, { recursive: true, force: true });
    }
});

test('Slice 546: deleted files are not counted, so removing an orphan clip needs no new track', () => {
    const args = diffArgs('base', 'HEAD');
    assert.ok(args.includes('--diff-filter=ACMR'));
    assert.deepEqual(args.slice(-2), ['base', 'HEAD']);
});

const clip = 'content/dino/goldilocks/audio/de/0001.m4a';
const track = 'content/dino/goldilocks/audio/de/listen-de-v3.m4a';
const record = 'content/dino/goldilocks/audio-cast.json';

test('Slice 409: a changed clip with its track and record in the same change is fine', () => {
    assert.deepEqual(missingRecords([clip, track, record]), []);
});

test('a changed clip without the track and the record names the book, the language and both files', () => {
    const [problem] = missingRecords([clip]);
    assert.deepEqual(problem, { book: 'goldilocks', language: 'de', missing: ['listen-de-v*.m4a', 'goldilocks/audio-cast.json'] });
    assert.match(describe(problem), /goldilocks \[de\].*build-listen-all goldilocks/);
});

test('another language\'s track does not cover the changed one, and the record alone is not enough', () => {
    assert.equal(missingRecords([clip, 'content/dino/goldilocks/audio/fr/listen-fr-v1.m4a', record]).length, 1);
    assert.deepEqual(missingRecords([clip, record])[0].missing, ['listen-de-v*.m4a']);
});

test('Slice 771 E3: a track with a take covers the changed clips like the take-less name', () => {
    assert.deepEqual(missingRecords([clip, 'content/dino/goldilocks/audio/de/listen-de-v3-t2.m4a', record]), []);
});

test('a change with no clips, or only a track and record, is not checked', () => {
    assert.deepEqual(missingRecords(['content/dino/goldilocks/story.md', track, record]), []);
    assert.deepEqual(missingRecords([]), []);
});
