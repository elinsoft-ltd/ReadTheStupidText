// Slice 675 part A: list format, key layout, "an existing fingerprint is never uploaded again", verify. No network.
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, readdirSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';

import { buildBookLists, collectTree, uploadBinaries, verifyLists, writeStoreTree } from './importer.mjs';
import {
    LFS_POINTER_HEADER, buildFilesList, groupByBook, isTextPath, keyOf, parseFilesList, parseLfsPointer, sha256FromKey, sha256Hex, splitBookPath,
} from './layout.mjs';
import { Outcome, credentialsFromEnv, ensureUploaded, listFingerprints } from './store.mjs';

const quiet = () => {};

/** An in-memory bucket with the lock's behaviour: a put on an existing key answers 'exists' and keeps the old bytes. */
function fakeBucket(initial = {}) {
    const objects = new Map(Object.entries(initial));
    const calls = { put: [], get: [], head: [] };
    return {
        objects,
        calls,
        async head(key) { calls.head.push(key); return objects.has(key) ? { size: objects.get(key).length } : null; },
        async put(key, body, options) {
            calls.put.push({ key, ifNoneMatch: options.ifNoneMatch });
            if (objects.has(key)) return 'exists';
            objects.set(key, body);
            return 'created';
        },
        async *list(prefix) { for (const [key, body] of objects) if (key.startsWith(prefix)) yield { key, size: body.length }; },
        async get(key) { calls.get.push(key); return objects.get(key); },
    };
}

const bytes = (text) => Buffer.from(text);
const entryOf = (path, body) => ({ path, sha256: sha256Hex(body), size: body.length });

test('key layout is sha256/<first two hex>/<sha256>', () => {
    const sha = sha256Hex(bytes('abc'));
    assert.equal(sha, 'ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');
    assert.equal(keyOf(sha), `sha256/ba/${sha}`);
    assert.equal(sha256FromKey(keyOf(sha)), sha);
    assert.equal(sha256FromKey('sha256/zz/not-a-key'), null);
    assert.throws(() => keyOf('ABC'), /SHA-256/);
});

test('text is .json, .md and .jsonl (Slice 694 part C), everything else is binary', () => {
    assert.ok(isTextPath('content/dino/a/story.md'));
    assert.ok(isTextPath('content/dino/a/picture-log.jsonl'));
    assert.ok(isTextPath('content/dino/a/audio/en/manifest.json'));
    assert.ok(!isTextPath('content/dino/a/pictures/p1.jpg'));
    assert.ok(!isTextPath('content/dino/a/audio/en/clip.m4a'));
});

test('a book path splits into book and rest; a file outside a book is refused', () => {
    assert.deepEqual(splitBookPath('content/dino/ali-baba/pictures/p1.jpg'), { book: 'ali-baba', rel: 'pictures/p1.jpg' });
    assert.throws(() => splitBookPath('content/dino/readme.md'), /inside a book folder/);
    assert.throws(() => splitBookPath('docs/x.md'), /not under/);
});

test('files.json is sorted by path, two-space JSON, LF, final newline, and round-trips', () => {
    const text = buildFilesList([entryOf('b.jpg', bytes('2')), entryOf('a/z.m4a', bytes('1'))]);
    assert.ok(text.endsWith('}\n') && !text.includes('\r'));
    const parsed = parseFilesList(text);
    assert.deepEqual(parsed.map((e) => e.path), ['a/z.m4a', 'b.jpg']);
    assert.deepEqual(Object.keys(parsed[0]), ['path', 'sha256', 'size']);
    assert.equal(buildFilesList(parsed), text);
    assert.match(text, /^\{\n {2}"version": 1,\n {2}"files": \[\n {4}\{\n {6}"path"/);
});

test('a duplicate path or a bad fingerprint in a list is refused', () => {
    const one = entryOf('a.jpg', bytes('1'));
    assert.throws(() => buildFilesList([one, one]), /duplicate/);
    assert.throws(() => buildFilesList([{ path: 'a', sha256: 'xyz', size: 1 }]), /SHA-256/);
    assert.throws(() => parseFilesList('{"version":2,"files":[]}'), /unsupported/);
});

test('entries are grouped per book with book-relative paths', () => {
    const grouped = groupByBook([entryOf('content/dino/a/x.jpg', bytes('1')), entryOf('content/dino/b/y/z.jpg', bytes('2'))]);
    assert.deepEqual([...grouped.keys()], ['a', 'b']);
    assert.equal(grouped.get('b')[0].path, 'y/z.jpg');
});

test('an LFS pointer is recognised and a normal file is not', () => {
    const oid = sha256Hex(bytes('real'));
    const pointer = bytes(`${LFS_POINTER_HEADER}\noid sha256:${oid}\nsize 4\n`);
    assert.deepEqual(parseLfsPointer(pointer), { oid, size: 4 });
    assert.equal(parseLfsPointer(bytes('real')), null);
});

test('an existing fingerprint is never uploaded again', async () => {
    const body = bytes('picture one');
    const entry = entryOf('p.jpg', body);
    const bucket = fakeBucket({ [keyOf(entry.sha256)]: body });
    const known = await listFingerprints(bucket);
    const outcome = await ensureUploaded(bucket, entry, () => { throw new Error('must not read the file'); }, known);
    assert.equal(outcome, Outcome.Present);
    assert.equal(bucket.calls.put.length, 0);
});

test('a new fingerprint is uploaded once, with If-None-Match: *', async () => {
    const body = bytes('picture two');
    const bucket = fakeBucket();
    const outcome = await ensureUploaded(bucket, entryOf('p.jpg', body), () => body);
    assert.equal(outcome, Outcome.Uploaded);
    assert.deepEqual(bucket.calls.put, [{ key: keyOf(sha256Hex(body)), ifNoneMatch: '*' }]);
});

test('a lost race (the bucket says it exists) counts as present when the size matches, and fails when it does not', async () => {
    const body = bytes('raced');
    const entry = entryOf('p.jpg', body);
    const same = fakeBucket({ [keyOf(entry.sha256)]: body });
    assert.equal(await ensureUploaded(same, entry, () => body), Outcome.Present);
    const other = fakeBucket({ [keyOf(entry.sha256)]: bytes('different length!') });
    await assert.rejects(ensureUploaded(other, entry, () => body), /never map to two contents/);
});

test('a size mismatch against the listing fails instead of overwriting', async () => {
    const body = bytes('abc');
    const entry = entryOf('p.jpg', body);
    const bucket = fakeBucket({ [keyOf(entry.sha256)]: bytes('abcd') });
    await assert.rejects(ensureUploaded(bucket, entry, () => body, await listFingerprints(bucket)), /bytes, expected 3/);
    assert.equal(bucket.calls.put.length, 0);
});

test('a file that is still an LFS pointer is never uploaded', async () => {
    const pointer = bytes(`${LFS_POINTER_HEADER}\noid sha256:${sha256Hex(bytes('real'))}\nsize 4\n`);
    const bucket = fakeBucket();
    await assert.rejects(ensureUploaded(bucket, entryOf('a.m4a', pointer), () => pointer), /LFS pointer/);
    assert.equal(bucket.calls.put.length, 0);
});

test('bytes that do not hash to the listed fingerprint are never uploaded', async () => {
    const bucket = fakeBucket();
    const entry = entryOf('p.jpg', bytes('abc'));
    await assert.rejects(ensureUploaded(bucket, entry, () => bytes('xyz')), /hash|read/);
    assert.equal(bucket.calls.put.length, 0);
});

function sampleTree() {
    const files = {
        'content/dino/a/story.md': 'story',
        'content/dino/a/audio/en/manifest.json': '{}',
        'content/dino/a/pictures/p1.jpg': 'jpg-1',
        'content/dino/b/pictures/p1.jpg': 'jpg-1',
        'content/dino/b/audio/en/c1.m4a': 'audio-1',
    };
    const tree = Object.keys(files).map((path) => ({ path, blob: path }));
    return { tree, read: (entry) => bytes(files[entry.path]) };
}

test('import step: text is kept, binaries are listed per book, identical content is uploaded once', async () => {
    const { tree, read } = sampleTree();
    const { text, binary } = collectTree(tree, read, quiet);
    assert.deepEqual([...text.keys()].sort(), ['content/dino/a/audio/en/manifest.json', 'content/dino/a/story.md']);
    assert.equal(binary.length, 3);
    const bucket = fakeBucket();
    const counts = await uploadBinaries(bucket, binary, read, quiet);
    assert.deepEqual([counts.uploaded, counts.present], [2, 1]);
    assert.equal(bucket.calls.put.length, 2);
    const again = await uploadBinaries(bucket, binary, read, quiet);
    assert.deepEqual([again.uploaded, again.present], [0, 3]);
    assert.equal(bucket.calls.put.length, 2);
});

test('a source file named files.json is refused', () => {
    const text = new Map([['content/dino/a/files.json', bytes('{}')]]);
    assert.throws(() => buildBookLists([], text), /collides/);
});

test('the store tree holds text at the book paths, one files.json per book, and a .gitignore', () => {
    const { tree, read } = sampleTree();
    const { text, binary } = collectTree(tree, read, quiet);
    const lists = buildBookLists(binary, text);
    const dir = mkdtempSync(join(tmpdir(), 'dino-content-test-'));
    try {
        writeStoreTree(dir, text, lists, quiet);
        assert.deepEqual(readdirSync(dir).sort(), ['.gitattributes', '.gitignore', 'a', 'b']);
        assert.equal(readFileSync(join(dir, 'a', 'story.md'), 'utf8'), 'story');
        assert.equal(parseFilesList(readFileSync(join(dir, 'a', 'files.json'), 'utf8')).length, 1);
        assert.equal(parseFilesList(readFileSync(join(dir, 'b', 'files.json'), 'utf8')).length, 2);
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
});

test('verify finds a missing object, a wrong size and (deep) wrong bytes', async () => {
    const good = bytes('good');
    const lists = new Map([['a', [entryOf('g.jpg', good), entryOf('m.jpg', bytes('missing'))]]]);
    const bucket = fakeBucket({ [keyOf(sha256Hex(good))]: good });
    const shallow = await verifyLists(bucket, lists, { write: quiet });
    assert.equal(shallow.problems.length, 1);
    assert.match(shallow.problems[0], /not in the bucket/);
    const ok = new Map([['a', [entryOf('g.jpg', good)]]]);
    assert.deepEqual((await verifyLists(bucket, ok, { deep: true, write: quiet })).problems, []);
    bucket.objects.set(keyOf(sha256Hex(good)), bytes('evil'));
    const deep = await verifyLists(bucket, ok, { deep: true, write: quiet });
    assert.match(deep.problems[0], /do not hash/);
    const wrongSize = await verifyLists(fakeBucket({ [keyOf(sha256Hex(good))]: bytes('longer than four') }), ok, { write: quiet });
    assert.match(wrongSize.problems[0], /bytes, listed 4/);
});

test('credentials come from the environment and a missing one is named without a value', () => {
    assert.throws(() => credentialsFromEnv({}), /DINO_CONTENT_R2_ACCESS_KEY_ID.*DINO_CONTENT_R2_ACCOUNT_ID/);
    const env = { DINO_CONTENT_R2_ACCESS_KEY_ID: 'k', DINO_CONTENT_R2_SECRET_ACCESS_KEY: 's', DINO_CONTENT_R2_ACCOUNT_ID: 'acc' };
    assert.deepEqual(credentialsFromEnv(env), { accessKeyId: 'k', secretAccessKey: 's', accountId: 'acc' });
});

// Review fixes (findings 1-6 of reviews/s675a-high.md).
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { PRIVATE_GITATTRIBUTES } from './importer.mjs';
import { assertPrivateRepoDir, isSameFolder, normalizeFolderPath, readLists, repoNameOfUrl, storeInRepo } from './content.mjs';
import { assertTree, parseTreeOutput } from './source.mjs';

const sh = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const scratch = () => mkdtempSync(join(tmpdir(), 'dino-content-fix-'));

/** An origin at <root>/elinsoft-ltd/dino-content.git, and a clone of it at <root>/clone. */
function makeStore(root, { withMain = false } = {}) {
    const origin = join(root, 'elinsoft-ltd', 'dino-content.git');
    mkdirSync(origin, { recursive: true });
    sh(origin, 'init', '--bare', '-b', 'main');
    const clone = join(root, 'clone');
    if (withMain) {
        const seed = join(root, 'seed');
        mkdirSync(seed);
        sh(seed, 'init', '-b', 'main');
        sh(seed, 'config', 'user.name', 't'); sh(seed, 'config', 'user.email', 't@t');
        writeFileSync(join(seed, 'README.md'), 'seed');
        sh(seed, 'add', '.'); sh(seed, 'commit', '-m', 'seed'); sh(seed, 'push', origin, 'main');
    }
    sh(root, 'clone', origin, clone);
    sh(clone, 'config', 'user.name', 't'); sh(clone, 'config', 'user.email', 't@t');
    return { origin, clone };
}

function importedFor(ref, commit, story = 'story') {
    const files = { 'content/dino/a/story.md': story, 'content/dino/a/pictures/p1.jpg': 'jpg' };
    const tree = Object.keys(files).map((path) => ({ path, blob: path }));
    const read = (entry) => bytes(files[entry.path]);
    const { text, binary } = collectTree(tree, read, quiet);
    return { ref, commit, text, lists: buildBookLists(binary, text) };
}

test('finding 1: verify refuses a missing, empty or fingerprint-less folder', () => {
    const dir = scratch();
    try {
        assert.throws(() => readLists(join(dir, 'nope')), /does not exist/);
        assert.throws(() => readLists(dir), /holds no <book>\/files.json/);
        mkdirSync(join(dir, 'a'));
        writeFileSync(join(dir, 'a', 'files.json'), buildFilesList([]));
        assert.throws(() => readLists(dir), /lists no fingerprint/);
        writeFileSync(join(dir, 'a', 'files.json'), buildFilesList([entryOf('x.jpg', bytes('1'))]));
        assert.equal(readLists(dir).size, 1);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('finding 1: two entries with one fingerprint and different sizes are an error', async () => {
    const body = bytes('same');
    const sha = sha256Hex(body);
    const lists = new Map([['a', [{ path: 'x.jpg', sha256: sha, size: 4 }]], ['b', [{ path: 'y.jpg', sha256: sha, size: 9 }]]]);
    const result = await verifyLists(fakeBucket({ [keyOf(sha)]: body }), lists, { write: quiet });
    assert.ok(result.problems.some((p) => /b\/y.jpg/.test(p)), result.problems.join('\n'));
});

test('finding 2: a file with a non lower-case extension is refused by name', () => {
    const tree = [{ path: 'content/dino/a/Notes.MD', blob: 'x' }];
    assert.throws(() => collectTree(tree, () => bytes('n'), quiet), /Notes\.MD.*lower-case/);
    assert.doesNotThrow(() => collectTree([{ path: 'content/dino/a/Dir.X/notes.md', blob: 'x' }], () => bytes('n'), quiet));
});

test('finding 3: --repo-dir is validated (exists, work tree, clean, origin) before anything is written', () => {
    const root = scratch();
    try {
        assert.throws(() => assertPrivateRepoDir(join(root, 'missing')), /does not exist/);
        const plain = join(root, 'plain');
        mkdirSync(plain);
        assert.throws(() => assertPrivateRepoDir(plain), /not a git work tree/);
        const other = join(root, 'other');
        mkdirSync(other);
        sh(other, 'init', '-b', 'main');
        sh(other, 'remote', 'add', 'origin', 'https://github.com/elinsoft-ltd/ReadTheStupidText.git');
        assert.throws(() => assertPrivateRepoDir(other), /not a clone of elinsoft-ltd\/dino-content/);
        assert.throws(() => storeInRepo(other, importedFor('r', 'abcdef123456')), /not a clone/);
        assert.equal(existsSync(join(other, '.gitignore')), false);
        const { clone } = makeStore(root);
        assertPrivateRepoDir(clone);
        writeFileSync(join(clone, 'dirty.txt'), 'x');
        assert.throws(() => assertPrivateRepoDir(clone), /dirty\.txt/);
        for (const url of ['https://github.com/elinsoft-ltd/dino-content', 'git@github.com:elinsoft-ltd/dino-content.git', 'ssh://git@github.com/elinsoft-ltd/dino-content.git']) {
            assert.equal(repoNameOfUrl(url), 'elinsoft-ltd/dino-content');
        }
    } finally { rmSync(root, { recursive: true, force: true }); }
});

test('finding 4: an empty tree, an unknown --book, a symlink and a submodule are errors', () => {
    const line = (mode, type, path) => `${mode} ${type} ${'a'.repeat(40)}      12\t${path}\0`;
    const regular = parseTreeOutput(line('100644', 'blob', 'content/dino/a/x.jpg') + line('100755', 'blob', 'content/dino/a/y.jpg'));
    assert.equal(assertTree(regular, 'r', ['a']).length, 2);
    assert.throws(() => assertTree([], 'r'), /no files under/);
    assert.throws(() => assertTree(regular, 'r', ['Ali-Baba']), /--book Ali-Baba matches no file/);
    assert.throws(() => assertTree(parseTreeOutput(line('120000', 'blob', 'content/dino/a/link')), 'r'), /content\/dino\/a\/link.*120000/);
    assert.throws(() => assertTree(parseTreeOutput(line('160000', 'commit', 'content/dino/a/sub')), 'r'), /content\/dino\/a\/sub.*160000/);
});

test('finding 5: a re-run with nothing to commit still pushes; refs branch from the default branch, only book files are staged', () => {
    const root = scratch();
    try {
        const { origin, clone } = makeStore(root, { withMain: true });
        const first = importedFor('origin/main', 'aaaaaaaa1111');
        storeInRepo(clone, first);
        sh(origin, 'branch', '-D', 'import/origin-main-aaaaaaaa');
        storeInRepo(clone, first);
        assert.match(sh(origin, 'branch', '--list', 'import/origin-main-aaaaaaaa'), /import\/origin-main-aaaaaaaa/);
        storeInRepo(clone, importedFor('v2', 'bbbbbbbb2222', 'other'));
        assert.equal(sh(origin, 'rev-list', '--count', 'main..import/v2-bbbbbbbb'), '1');
        writeFileSync(join(clone, 'stray.txt'), 'x');
        writeFileSync(join(clone, '.git', 'info', 'exclude'), 'stray.txt\n');
        assert.equal(sh(origin, 'ls-tree', '-r', '--name-only', 'import/v2-bbbbbbbb').split('\n').includes('stray.txt'), false);
    } finally { rmSync(root, { recursive: true, force: true }); }
});

test('finding 5: on an empty store each ref starts its own orphan branch', () => {
    const root = scratch();
    try {
        const { origin, clone } = makeStore(root);
        storeInRepo(clone, importedFor('r1', '11111111aaaa'));
        storeInRepo(clone, importedFor('r2', '22222222bbbb', 'second'));
        assert.equal(sh(origin, 'rev-list', '--count', 'import/r2-22222222'), '1');
    } finally { rmSync(root, { recursive: true, force: true }); }
});

test('finding 6: the store tree carries .gitattributes with * -text, committed with the tree', () => {
    const root = scratch();
    try {
        const { origin, clone } = makeStore(root);
        storeInRepo(clone, importedFor('r1', '11111111aaaa'));
        assert.equal(readFileSync(join(clone, '.gitattributes'), 'utf8'), PRIVATE_GITATTRIBUTES);
        assert.equal(PRIVATE_GITATTRIBUTES, '* -text\n');
        assert.ok(sh(origin, 'ls-tree', '-r', '--name-only', 'import/r1-11111111').split('\n').includes('.gitattributes'));
    } finally { rmSync(root, { recursive: true, force: true }); }
});

// Check-pass fixes (reviews/s675a-medium.md findings 1 and 4).
test('medium 1: an ignored or untracked file in the clone makes the check refuse, naming the path', () => {
    const root = scratch();
    try {
        const { clone } = makeStore(root, { withMain: true });
        storeInRepo(clone, importedFor('r1', '11111111aaaa'));
        mkdirSync(join(clone, 'a', 'audio'), { recursive: true });
        writeFileSync(join(clone, 'a', 'audio', 'clip.m4a'), 'binary');
        assert.throws(() => assertPrivateRepoDir(clone), /a\/audio\/clip\.m4a/);
        assert.throws(() => storeInRepo(clone, importedFor('r2', '22222222bbbb')), /ignored files/);
        assert.equal(readFileSync(join(clone, 'a', 'audio', 'clip.m4a'), 'utf8'), 'binary');
    } finally { rmSync(root, { recursive: true, force: true }); }
});

test('medium 1: writeStoreTree removes only stale text files and keeps every other file', () => {
    const dir = scratch();
    try {
        mkdirSync(join(dir, 'a', 'audio'), { recursive: true });
        writeFileSync(join(dir, 'a', 'audio', 'clip.m4a'), 'binary');
        writeFileSync(join(dir, 'a', 'old.md'), 'gone');
        writeFileSync(join(dir, 'a', 'story.md'), 'old story');
        const { tree, read } = sampleTree();
        const { text, binary } = collectTree(tree, read, quiet);
        writeStoreTree(dir, text, buildBookLists(binary, text), quiet);
        assert.equal(readFileSync(join(dir, 'a', 'audio', 'clip.m4a'), 'utf8'), 'binary');
        assert.equal(existsSync(join(dir, 'a', 'old.md')), false);
        assert.equal(readFileSync(join(dir, 'a', 'story.md'), 'utf8'), 'story');
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('medium 4: a failed fetch stops the import before anything is written and never falls to an orphan', () => {
    const root = scratch();
    try {
        const { origin, clone } = makeStore(root, { withMain: true });
        rmSync(origin, { recursive: true, force: true });
        assert.throws(() => storeInRepo(clone, importedFor('r1', '11111111aaaa')), /git fetch origin failed/);
        assert.equal(existsSync(join(clone, '.gitignore')), false);
        assert.equal(sh(clone, 'branch', '--list', 'import/*'), '');
    } finally { rmSync(root, { recursive: true, force: true }); }
});

test('isSameFolder matches the same folder written with other case, slashes or a trailing slash (win32)', () => {
    assert.equal(normalizeFolderPath('/Tmp/Foo/', 'win32'), normalizeFolderPath('/tmp/foo', 'win32'));
    assert.match(normalizeFolderPath('/Tmp/Foo/', 'win32'), /\/tmp\/foo$/);
    assert.equal(isSameFolder('/Tmp\\Foo/', '/tmp/foo', 'win32'), true);
    assert.equal(isSameFolder('/tmp/foo', '/tmp/foo/bar', 'win32'), false);
});

test('isSameFolder is case-sensitive off Windows, and equal for the real folder through a real path', () => {
    assert.equal(isSameFolder('/Tmp/foo', '/tmp/foo', 'linux'), false);
    assert.equal(isSameFolder(tmpdir(), join(tmpdir(), '.'), process.platform), true);
});
