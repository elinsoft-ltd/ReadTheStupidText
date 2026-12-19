// Slice 675 part C: text in the bucket, the two-line lock, publish-text, pull --from-bucket with pointer stubs, changed,
// the read-only key names. A fake bucket and local scratch git repos only: no network, no real store.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { after, test } from 'node:test';

import { EXIT_NO_BASE, NoBaseError, runChanged } from './changed.mjs';
import { BUCKET_PLACED_RECORD, runPullFromBucket } from './frombucket.mjs';
import { EnvName, buildFilesList, buildLfsPointer, keyOf, parseLfsPointer, sha256Hex } from './layout.mjs';
import { parseLockFull, readLockFull, writeLock } from './lock.mjs';
import { runPublishText } from './publishtext.mjs';
import { runPull } from './pull.mjs';
import { runPush } from './push.mjs';
import { credentialsFromEnv } from './store.mjs';
import { buildTextIndex, loadTextIndex, publishText, readTextFilesAt } from './textindex.mjs';

Object.assign(process.env, {
    GIT_AUTHOR_NAME: 'test', GIT_AUTHOR_EMAIL: 'test@example.invalid', GIT_COMMITTER_NAME: 'test', GIT_COMMITTER_EMAIL: 'test@example.invalid',
});

const root = mkdtempSync(join(tmpdir(), 's675c-'));
after(() => rmSync(root, { recursive: true, force: true }));
let counter = 0;
const fresh = (name) => join(root, `${name}-${++counter}`);
const quiet = () => {};
const noSleep = async () => {};
const bytes = (text) => Buffer.from(text);
const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const contentTool = join(dirname(fileURLToPath(import.meta.url)), 'content.mjs');

function fakeBucket() {
    const objects = new Map();
    const calls = { get: [], put: [] };
    return {
        objects,
        calls,
        async head(key) { return objects.has(key) ? { size: objects.get(key).length } : null; },
        async put(key, body, options) {
            calls.put.push({ key, ifNoneMatch: options.ifNoneMatch });
            if (objects.has(key)) return 'exists';
            objects.set(key, body);
            return 'created';
        },
        async *list(prefix) { for (const [key, body] of objects) if (key.startsWith(prefix)) yield { key, size: body.length }; },
        async get(key) {
            calls.get.push(key);
            if (!objects.has(key)) throw new Error(`NoSuchKey ${key}`);
            return objects.get(key);
        },
    };
}

const entryOf = (path, body) => ({ path, sha256: sha256Hex(body), size: body.length });

/**
 * A scratch "private repo" work tree: rewrites it to hold exactly `books` (`{ book: { text: { rel: string }, bin: { rel: string } } }`),
 * puts the binaries in `bucket`, writes each book's files.json and commits. Returns the commit.
 */
function commitBooks(work, bucket, books) {
    mkdirSync(work, { recursive: true });
    if (!existsSync(join(work, '.git'))) git(root, 'init', '-q', '-b', 'main', work);
    for (const name of readdirSync(work).filter((n) => n !== '.git')) rmSync(join(work, name), { recursive: true, force: true });
    writeFileSync(join(work, '.gitignore'), '*\n!*/\n!*.json\n!*.md\n!.gitignore\n');
    for (const [book, { text = {}, bin = {} }] of Object.entries(books)) {
        for (const [rel, body] of Object.entries(text)) put(join(work, book, rel), body);
        for (const body of Object.values(bin)) bucket.objects.set(keyOf(sha256Hex(bytes(body))), bytes(body));
        put(join(work, book, 'files.json'), buildFilesList(Object.entries(bin).map(([rel, body]) => entryOf(rel, bytes(body)))));
    }
    git(work, 'add', '-A');
    git(work, 'commit', '-q', '--allow-empty', '-m', 'store');
    return git(work, 'rev-parse', 'HEAD');
}

function put(file, body) {
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, body);
}

const BOOKS = {
    a: { text: { 'story.json': '{"title":"one"}\n', 'notes.md': '# notes\n' }, bin: { 'pictures/p1.jpg': 'picture one', 'audio/en/c1.m4a': 'clip one' } },
    b: { text: { 'story.json': '{"title":"bee"}\n' }, bin: { 'pictures/b1.jpg': 'bee picture' } },
};

/** A checkout-like repo (content.lock tracked, `content/dino` neither tracked nor present) and a published store at BOOKS. */
async function setup(books = BOOKS) {
    const bucket = fakeBucket();
    const work = fresh('work');
    const commit = commitBooks(work, bucket, books);
    const published = await publishText(bucket, work, commit, { write: quiet });
    const checkout = fresh('checkout');
    mkdirSync(checkout);
    git(root, 'init', '-q', '-b', 'main', checkout);
    writeFileSync(join(checkout, 'README.md'), 'x\n');
    writeLock(join(checkout, 'content.lock'), commit, published.textIndex);
    git(checkout, 'add', '-A');
    git(checkout, 'commit', '-q', '-m', 'checkout');
    const lock = join(checkout, 'content.lock');
    return { bucket, work, commit, published, checkout, lock, dir: join(checkout, 'content', 'dino') };
}

/** A clone of the scratch private repo, as `--dir` of publish-text needs one (origin is the work tree's path). */
function cloneOf(s) {
    const clone = fresh('clone');
    git(root, 'clone', '-q', s.work, clone);
    return clone;
}

const pullOptions = (s, extra = {}, flags = []) => ({ command: 'pull', flags: new Set(['from-bucket', ...flags]), values: { dir: s.dir, lock: s.lock, ...extra } });
const bucketPull = (s, extra, flags, deps = {}) => runPullFromBucket(pullOptions(s, extra, flags), { client: s.bucket, sleep: noSleep, ...deps }, quiet);
const lfsStub = (body) => `version https://git-lfs.github.com/spec/v1\noid sha256:${sha256Hex(bytes(body))}\nsize ${bytes(body).length}\n`;

test('content.lock: two lines parse, one line still parses without an index, anything else is refused', () => {
    const commit = '0be7eef90a4fd288be92d9a336c5deadf43949cc';
    const index = sha256Hex(bytes('index'));
    assert.deepEqual(parseLockFull(`${commit}\n${index}\n`), { commit, textIndex: index });
    assert.deepEqual(parseLockFull(`${commit}\r\n${index}\r\n`), { commit, textIndex: index });
    assert.deepEqual(parseLockFull(`${commit}\n`), { commit, textIndex: null });
    assert.throws(() => parseLockFull(`${commit}\n${index}\n${index}\n`), /3 lines/);
    assert.throws(() => parseLockFull(`${commit}\nnot-a-hash\n`), /SHA-256/);
    const file = join(fresh('lock'), 'content.lock');
    mkdirSync(dirname(file));
    writeLock(file, commit, index);
    assert.equal(readFileSync(file, 'utf8'), `${commit}\n${index}\n`);
    assert.deepEqual(readLockFull(file), { commit, textIndex: index });
});

test('publish-text stores every text file and the index under their fingerprints, never twice, and --dry-run stores nothing', async () => {
    const bucket = fakeBucket();
    const work = fresh('work');
    const commit = commitBooks(work, bucket, BOOKS);
    const before = bucket.objects.size;
    const dry = await publishText(null, work, commit, { dryRun: true });
    assert.equal(bucket.objects.size, before);
    const first = await publishText(bucket, work, commit, { write: quiet });
    assert.equal(first.textIndex, dry.textIndex);
    assert.equal(first.files, 5);
    assert.equal(first.counts.uploaded, 6);
    assert.ok(bucket.calls.put.every((call) => call.ifNoneMatch === '*'));
    const index = await loadTextIndex(bucket, first.textIndex, commit);
    assert.deepEqual(index.files.map((f) => f.path), ['a/files.json', 'a/notes.md', 'a/story.json', 'b/files.json', 'b/story.json']);
    for (const entry of index.files) assert.equal(sha256Hex(bucket.objects.get(keyOf(entry.sha256))), entry.sha256);
    const second = await publishText(bucket, work, commit, { write: quiet });
    assert.equal(second.counts.uploaded, 0);
    assert.equal(second.textIndex, first.textIndex);
});

test('the text index is sorted JSON with the commit, and the same commit always gives the same bytes', async () => {
    const bucket = fakeBucket();
    const work = fresh('work');
    const commit = commitBooks(work, bucket, BOOKS);
    const files = readTextFilesAt(work, commit).map(({ path, bytes: body }) => entryOf(path, body));
    const text = buildTextIndex(commit, [...files].reverse());
    assert.equal(text, buildTextIndex(commit, files));
    const parsed = JSON.parse(text);
    assert.equal(parsed.commit, commit);
    assert.deepEqual(parsed.files.map((f) => f.path), [...parsed.files.map((f) => f.path)].sort());
    assert.ok(text.endsWith('}\n') && !text.includes('\r'));
});

test('publish-text writes the two-line lock, from a clone given with --dir', async () => {
    const s = await setup();
    const lockFile = fresh('lockdir');
    mkdirSync(lockFile);
    const target = join(lockFile, 'content.lock');
    writeFileSync(target, `${s.commit}\n`);
    const result = await runPublishText({ command: 'publish-text', flags: new Set(), values: { dir: cloneOf(s), 'repo-url': s.work, lock: target } }, { client: fakeBucket() }, quiet);
    assert.deepEqual(readLockFull(target), { commit: s.commit, textIndex: result.textIndex });
    assert.equal(result.textIndex, s.published.textIndex);
});

test('publish-text --dry-run leaves the lock and the bucket alone', async () => {
    const s = await setup();
    const target = fresh('lockfile');
    writeFileSync(target, `${s.commit}\n`);
    const client = fakeBucket();
    await runPublishText({ command: 'publish-text', flags: new Set(['dry-run']), values: { dir: cloneOf(s), 'repo-url': s.work, lock: target } }, { client }, quiet);
    assert.equal(readFileSync(target, 'utf8'), `${s.commit}\n`);
    assert.equal(client.calls.put.length, 0);
});

test('pull --from-bucket writes the text, the matching binaries and byte-exact LFS pointer files for the rest', async () => {
    const s = await setup();
    const result = await bucketPull(s, { include: ['a/pictures/**'] });
    assert.deepEqual([result.text, result.wanted, result.stubs], [5, 1, 2]);
    for (const [book, { text }] of Object.entries(BOOKS)) for (const [rel, body] of Object.entries(text)) assert.equal(readFileSync(join(s.dir, book, rel), 'utf8'), body);
    assert.equal(readFileSync(join(s.dir, 'a', 'pictures', 'p1.jpg'), 'utf8'), 'picture one');
    assert.equal(readFileSync(join(s.dir, 'a', 'audio', 'en', 'c1.m4a'), 'utf8'), lfsStub('clip one'));
    assert.equal(readFileSync(join(s.dir, 'b', 'pictures', 'b1.jpg'), 'utf8'), lfsStub('bee picture'));
    assert.equal(readFileSync(join(s.dir, 'a', 'files.json'), 'utf8'), buildFilesList(Object.entries(BOOKS.a.bin).map(([rel, body]) => entryOf(rel, bytes(body)))));
    assert.ok(!existsSync(join(s.dir, '.git')));
    assert.ok(existsSync(join(s.dir, BUCKET_PLACED_RECORD)));
});

test('pull --from-bucket: an --include that matches only text files is matched (no real binary), one that matches nothing is refused', async () => {
    const s = await setup();
    const result = await bucketPull(s, { include: ['content/dino/*/notes.md'] });
    assert.deepEqual([result.wanted, result.downloaded], [0, 0]);
    assert.equal(readFileSync(join(s.dir, 'a', 'notes.md'), 'utf8'), '# notes\n');
    assert.equal(readFileSync(join(s.dir, 'a', 'pictures', 'p1.jpg'), 'utf8'), lfsStub('picture one'));
    await assert.rejects(bucketPull(s, { include: ['content/dino/*/nothing.md'] }), /match no listed file and no text file/);
    await assert.rejects(bucketPull(s, { include: ['content/dino/*/notes.md'], book: ['b'] }), /match no listed file and no text file/);
});

test('the stub is exactly what Git LFS writes: three LF lines, final newline, and the parser reads it back', () => {
    const sha = sha256Hex(bytes('clip one'));
    const stub = buildLfsPointer(sha, 8);
    assert.equal(stub.toString('utf8'), `version https://git-lfs.github.com/spec/v1\noid sha256:${sha}\nsize 8\n`);
    assert.ok(!stub.includes(13));
    assert.deepEqual(parseLfsPointer(stub), { oid: sha, size: 8 });
});

test('pull --from-bucket without --include makes every binary real, and a second pull downloads nothing', async () => {
    const s = await setup();
    const first = await bucketPull(s);
    assert.deepEqual([first.wanted, first.stubs, first.downloaded], [3, 0, 3]);
    assert.equal(readFileSync(join(s.dir, 'b', 'pictures', 'b1.jpg'), 'utf8'), 'bee picture');
    const gets = s.bucket.calls.get.length;
    const second = await bucketPull(s);
    assert.deepEqual([second.downloaded, second.inPlace], [0, 8]);
    assert.ok(s.bucket.calls.get.length > gets, 'the index and the text are read again, binaries are not');
    assert.equal(s.bucket.calls.get.slice(gets).filter((key) => key === keyOf(sha256Hex(bytes('picture one')))).length, 0);
});

// Slice 675 part C review #1: with no injected sleep (every real run) a failed GET must be retried, not end in "sleep is not a function".
test('a download that fails once is retried with the real sleep (none injected) and the pull succeeds', async () => {
    const s = await setup();
    const key = keyOf(sha256Hex(bytes('picture one')));
    const realGet = s.bucket.get.bind(s.bucket);
    let failed = 0;
    s.bucket.get = async (k) => {
        if (k === key && failed++ === 0) throw new Error('503 slow down');
        return realGet(k);
    };
    const result = await bucketPull(s, {}, [], { sleep: undefined });
    assert.equal(failed, 2, 'the same key was asked again after the failure');
    assert.equal(result.downloaded, 3);
    assert.equal(readFileSync(join(s.dir, 'a', 'pictures', 'p1.jpg'), 'utf8'), 'picture one');
});

test('a download that keeps failing ends with the key, the number of tries and the real error', async () => {
    const s = await setup();
    const key = keyOf(sha256Hex(bytes('picture one')));
    const realGet = s.bucket.get.bind(s.bucket);
    s.bucket.get = async (k) => {
        if (k === key) throw new Error('503 slow down');
        return realGet(k);
    };
    await assert.rejects(bucketPull(s), (error) => error.message.includes(key) && /failed after 3 tries: 503 slow down/.test(error.message));
});

test('a later pull with a wider --include replaces the stub it wrote; a narrower one writes the stub back', async () => {
    const s = await setup();
    await bucketPull(s, { include: ['a/pictures/**'] });
    await bucketPull(s, { include: ['a/**'] });
    assert.equal(readFileSync(join(s.dir, 'a', 'audio', 'en', 'c1.m4a'), 'utf8'), 'clip one');
    await bucketPull(s, { include: ['b/**'] });
    assert.equal(readFileSync(join(s.dir, 'a', 'audio', 'en', 'c1.m4a'), 'utf8'), lfsStub('clip one'));
});

test('--book narrows the real binaries to one book, and an unknown book is refused', async () => {
    const s = await setup();
    await bucketPull(s, { book: ['b'] });
    assert.equal(readFileSync(join(s.dir, 'b', 'pictures', 'b1.jpg'), 'utf8'), 'bee picture');
    assert.equal(readFileSync(join(s.dir, 'a', 'pictures', 'p1.jpg'), 'utf8'), lfsStub('picture one'));
    await assert.rejects(bucketPull({ ...s, dir: fresh('x') }, { book: ['nope'] }), /--book nope/);
});

test('the bucket route needs no clone and no access to the private repo: an unreachable repo url changes nothing', async () => {
    const s = await setup();
    const result = await bucketPull(s, { 'repo-url': 'https://invalid.invalid/none/none.git', include: ['a/pictures/**'] });
    assert.equal(result.wanted, 1);
});

test('a folder tracked by the repo around it, a clone, an unknown non-empty folder and a one-line lock are refused', async () => {
    const s = await setup();
    mkdirSync(s.dir, { recursive: true });
    writeFileSync(join(s.dir, 'tracked.json'), '{}');
    git(s.checkout, 'add', '-f', '-A');
    git(s.checkout, 'commit', '-q', '-m', 'tracks it');
    await assert.rejects(bucketPull(s), /tracked by the repo around it/);
    const clone = fresh('clone');
    git(root, 'clone', '-q', s.work, clone);
    await assert.rejects(bucketPull({ ...s, dir: clone }), /is a git clone/);
    const loose = fresh('loose');
    mkdirSync(loose);
    writeFileSync(join(loose, 'mine.txt'), 'x');
    await assert.rejects(bucketPull({ ...s, dir: loose }), /not empty and was not filled/);
    const oneLine = fresh('oneline');
    writeFileSync(oneLine, `${s.commit}\n`);
    await assert.rejects(bucketPull({ ...s, dir: fresh('y'), lock: oneLine }), /holds only a commit.*publish-text/);
    await assert.rejects(runPullFromBucket({ command: 'pull', flags: new Set(['from-bucket']), values: { lock: s.lock } }, {}, quiet), /needs --dir/);
    await assert.rejects(bucketPull({ ...s, dir: fresh('z') }, { commit: s.commit }), /--commit is not supported/);
});

test('a file edited by hand is never overwritten without --overwrite; an untouched one is replaced when the pin moves', async () => {
    const s = await setup();
    await bucketPull(s);
    writeFileSync(join(s.dir, 'a', 'story.json'), '{"title":"my edit"}\n');
    const moved = commitBooks(s.work, s.bucket, { ...BOOKS, a: { ...BOOKS.a, text: { ...BOOKS.a.text, 'story.json': '{"title":"two"}\n' } } });
    const published = await publishText(s.bucket, s.work, moved, { write: quiet });
    writeLock(s.lock, moved, published.textIndex);
    await assert.rejects(bucketPull(s), /differ from the list and were not written by a pull.*a\/story\.json/);
    assert.equal(readFileSync(join(s.dir, 'a', 'story.json'), 'utf8'), '{"title":"my edit"}\n');
    await bucketPull(s, {}, ['overwrite']);
    assert.equal(readFileSync(join(s.dir, 'a', 'story.json'), 'utf8'), '{"title":"two"}\n');
});

test('a dropped file is removed only when its bytes are still what the pull wrote, and a changed one is refused by name', async () => {
    const s = await setup();
    await bucketPull(s);
    const smaller = { a: BOOKS.a };
    const moved = commitBooks(s.work, s.bucket, smaller);
    writeLock(s.lock, moved, (await publishText(s.bucket, s.work, moved, { write: quiet })).textIndex);
    writeFileSync(join(s.dir, 'b', 'story.json'), '{"edited":true}\n');
    await assert.rejects(bucketPull(s), /dropped were changed locally.*b\/story\.json/);
    assert.ok(existsSync(join(s.dir, 'b', 'pictures', 'b1.jpg')));
    rmSync(join(s.dir, 'b', 'story.json'));
    const result = await bucketPull(s);
    assert.equal(result.removed, 2);
    assert.ok(!existsSync(join(s.dir, 'b')));
});

test('bytes that do not hash to their fingerprint, an index of another commit and an unsafe path are all refused', async () => {
    const s = await setup();
    const storyKey = keyOf(sha256Hex(bytes(BOOKS.a.text['story.json'])));
    const original = s.bucket.objects.get(storyKey);
    s.bucket.objects.set(storyKey, bytes('tampered text!!!'));
    await assert.rejects(bucketPull(s), /do not match/);
    s.bucket.objects.set(storyKey, original);
    const indexKey = keyOf(s.published.textIndex);
    const index = s.bucket.objects.get(indexKey);
    s.bucket.objects.set(indexKey, bytes('{}'));
    await assert.rejects(bucketPull({ ...s, dir: fresh('t1') }), /does not match its fingerprint/);
    s.bucket.objects.set(indexKey, index);
    const otherCommit = 'b'.repeat(40);
    const wrongLock = fresh('wronglock');
    writeLock(wrongLock, otherCommit, s.published.textIndex);
    await assert.rejects(bucketPull({ ...s, dir: fresh('t2'), lock: wrongLock }), /is for commit/);
    const evil = bytes(buildTextIndex(s.commit, [entryOf('../evil.json', bytes('{}')), entryOf('a/files.json', bytes('{}'))]));
    s.bucket.objects.set(keyOf(sha256Hex(evil)), evil);
    const evilLock = fresh('evillock');
    writeLock(evilLock, s.commit, sha256Hex(evil));
    await assert.rejects(bucketPull({ ...s, dir: fresh('t3'), lock: evilLock }), /unsafe path/);
});

test('every command prints counts and names, never file contents', async () => {
    const s = await setup();
    const lines = [];
    const log = console.log;
    const error = console.error;
    console.log = (line) => lines.push(String(line));
    console.error = (line) => lines.push(String(line));
    try {
        await bucketPull(s, { include: ['a/pictures/**'] });
    } finally {
        console.log = log;
        console.error = error;
    }
    assert.ok(lines.some((line) => /^pulled from the bucket/.test(line)));
    assert.ok(!lines.some((line) => line.includes('"title"') || line.includes('picture one')));
});

test('read-only key names: the write pair wins, the read pair is the fallback for reads only, a fork gets a clear message', () => {
    const write = { [EnvName.AccessKeyId]: 'w', [EnvName.SecretAccessKey]: 'ws', [EnvName.AccountId]: 'acc' };
    const read = { [EnvName.ReadAccessKeyId]: 'r', [EnvName.ReadSecretAccessKey]: 'rs', [EnvName.AccountId]: 'acc' };
    assert.deepEqual(credentialsFromEnv({ ...write, ...read }, { readOnly: true }), { accessKeyId: 'w', secretAccessKey: 'ws', accountId: 'acc' });
    assert.deepEqual(credentialsFromEnv(read, { readOnly: true }), { accessKeyId: 'r', secretAccessKey: 'rs', accountId: 'acc' });
    assert.throws(() => credentialsFromEnv(read), /DINO_CONTENT_R2_ACCESS_KEY_ID/);
    assert.throws(() => credentialsFromEnv({ [EnvName.ReadAccessKeyId]: 'r', [EnvName.AccountId]: 'acc' }, { readOnly: true }), /DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY.*forks/);
});

test('push refuses a folder that holds a pointer stub, before any upload (also with --dry-run)', async () => {
    const s = await setup();
    const clone = fresh('clone');
    const store = { remote: s.work };
    await runPull({ command: 'pull', flags: new Set(), values: { dir: clone, 'repo-url': store.remote, commit: s.commit } }, { client: s.bucket, cacheDir: fresh('cache'), sleep: noSleep }, quiet);
    writeFileSync(join(clone, 'a', 'pictures', 'p1.jpg'), lfsStub('picture one'));
    const puts = s.bucket.calls.put.length;
    for (const flags of [[], ['dry-run']]) {
        await assert.rejects(runPush({ command: 'push', flags: new Set(['no-pr', ...flags]), values: { dir: clone, 'repo-url': store.remote, lock: s.lock, branch: 'content/x' } }, { client: s.bucket }, quiet), /pointer stub/);
    }
    assert.equal(s.bucket.calls.put.length, puts);
});

test('push stores the new commit\'s text and index before it writes the two-line lock', async () => {
    const s = await setup();
    const clone = fresh('clone');
    await runPull({ command: 'pull', flags: new Set(), values: { dir: clone, 'repo-url': s.work, commit: s.commit } }, { client: s.bucket, cacheDir: fresh('cache'), sleep: noSleep }, quiet);
    writeFileSync(join(clone, 'a', 'story.json'), '{"title":"pushed"}\n');
    const options = { command: 'push', flags: new Set(['no-pr']), values: { dir: clone, 'repo-url': s.work, lock: s.lock, branch: 'content/test' } };
    const result = await runPush(options, { client: s.bucket }, quiet);
    const lock = readLockFull(s.lock);
    assert.equal(lock.commit, result.commit);
    assert.ok(lock.textIndex);
    const index = await loadTextIndex(s.bucket, lock.textIndex, result.commit);
    const story = index.files.find((f) => f.path === 'a/story.json');
    assert.equal(s.bucket.objects.get(keyOf(story.sha256)).toString('utf8'), '{"title":"pushed"}\n');
});

// ---- changed ----

const STATE_ONE = {
    a: { text: { 'story.json': '{"v":1}\n' }, bin: { 'pictures/p1.jpg': 'p1' } },
    b: { text: { 'x.md': 'x\n' }, bin: { 'pictures/b1.jpg': 'b1' } },
    d: { text: { 'd.json': '{"d":1}\n' }, bin: { 'pictures/d1.jpg': 'd1' } },
};
const STATE_TWO = {
    a: { text: { 'story.json': '{"v":2}\n' }, bin: { 'pictures/p1.jpg': 'p1 new', 'pictures/p2.jpg': 'p2' } },
    c: { text: { 'c.json': '{"c":1}\n' }, bin: { 'pictures/cc.jpg': 'cc' } },
    d: STATE_ONE.d,
};

/** A public-repo-like history: c0 (no lock), c1 (one-line lock), c2 (lock of STATE_ONE), c3 (lock of STATE_TWO, the head). */
async function changedSetup() {
    const bucket = fakeBucket();
    const work = fresh('work');
    const repo = fresh('public');
    mkdirSync(repo);
    git(root, 'init', '-q', '-b', 'main', repo);
    const lock = join(repo, 'content.lock');
    const refs = {};
    writeFileSync(join(repo, 'README.md'), 'x\n');
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'c0');
    refs.none = git(repo, 'rev-parse', 'HEAD');
    const one = commitBooks(work, bucket, STATE_ONE);
    writeFileSync(lock, `${one}\n`);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'c1');
    refs.oneLine = git(repo, 'rev-parse', 'HEAD');
    writeLock(lock, one, (await publishText(bucket, work, one, { write: quiet })).textIndex);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'c2');
    refs.base = git(repo, 'rev-parse', 'HEAD');
    const two = commitBooks(work, bucket, STATE_TWO);
    writeLock(lock, two, (await publishText(bucket, work, two, { write: quiet })).textIndex);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'c3');
    return { bucket, repo, lock, refs };
}

const changedRun = async (c, base, flags = [], extra = {}) => {
    const out = [];
    const changes = await runChanged({ command: 'changed', flags: new Set(flags), values: { base, lock: c.lock } }, { client: c.bucket, cwd: c.repo, out: (line) => out.push(line), sleep: noSleep, ...extra });
    return { out, changes };
};

test('changed lists added, changed and deleted paths: a new book, a removed book, changed text, a changed and a new binary', async () => {
    const c = await changedSetup();
    const { out } = await changedRun(c, c.refs.base);
    assert.deepEqual(out, [
        'changed\tcontent/dino/a/pictures/p1.jpg',
        'added\tcontent/dino/a/pictures/p2.jpg',
        'changed\tcontent/dino/a/story.json',
        'deleted\tcontent/dino/b/pictures/b1.jpg',
        'deleted\tcontent/dino/b/x.md',
        'added\tcontent/dino/c/c.json',
        'added\tcontent/dino/c/pictures/cc.jpg',
    ]);
    assert.ok(!out.some((line) => line.includes('files.json') || line.includes('/d/')));
});

test('changed reads only the lists of the books whose list differs, and never prints content', async () => {
    const c = await changedSetup();
    c.bucket.calls.get.length = 0;
    await changedRun(c, c.refs.base);
    const dList = keyOf(sha256Hex(bytes(buildFilesList(Object.entries(STATE_ONE.d.bin).map(([rel, body]) => entryOf(rel, bytes(body)))))));
    assert.ok(!c.bucket.calls.get.includes(dList));
});

test('changed --books prints the changed book folders once each', async () => {
    const c = await changedSetup();
    const { out } = await changedRun(c, c.refs.base, ['books']);
    assert.deepEqual(out, ['content/dino/a', 'content/dino/b', 'content/dino/c']);
});

test('changed with an identical lock prints nothing and reads nothing from the bucket', async () => {
    const c = await changedSetup();
    c.bucket.calls.get.length = 0;
    const { out } = await changedRun(c, 'HEAD');
    assert.deepEqual(out, []);
    assert.equal(c.bucket.calls.get.length, 0);
});

test('changed: a base without content.lock, or with only a commit, is a NoBaseError with exit code 3; a wrong ref is a plain error', async () => {
    const c = await changedSetup();
    for (const base of [c.refs.none, c.refs.oneLine]) {
        await assert.rejects(changedRun(c, base), (error) => error instanceof NoBaseError && error.exitCode === EXIT_NO_BASE);
    }
    assert.equal(EXIT_NO_BASE, 3);
    await assert.rejects(changedRun(c, 'no-such-ref'), (error) => !(error instanceof NoBaseError) && /not a commit/.test(error.message));
    writeFileSync(c.lock, `${'a'.repeat(40)}\n`);
    await assert.rejects(changedRun(c, c.refs.base), /holds only a commit/);
});

test('content.mjs changed exits 3 for a base without a usable lock (no key needed) and 1 for a bad ref', async () => {
    const c = await changedSetup();
    const run = (base) => spawnSync(process.execPath, [contentTool, 'changed', '--base', base, '--lock', c.lock], { cwd: c.repo, encoding: 'utf8', env: { ...process.env, [EnvName.AccessKeyId]: '', [EnvName.SecretAccessKey]: '' } });
    const noLock = run(c.refs.none);
    assert.equal(noLock.status, EXIT_NO_BASE);
    assert.match(noLock.stderr, /treat every content path as changed/);
    assert.equal(run(c.refs.oneLine).status, EXIT_NO_BASE);
    assert.equal(run('no-such-ref').status, 1);
    assert.equal(spawnSync(process.execPath, [contentTool, 'changed'], { cwd: c.repo, encoding: 'utf8' }).status, 1);
});
