// Slice 675 part B: pull and push against a fake bucket and local scratch git repos. No network, no live store.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, test } from 'node:test';

import { buildFilesList, keyOf, sha256Hex } from './layout.mjs';
import { parseLock } from './lock.mjs';
import { assertPullTarget, assertSafeRelPath, cacheFileOf, globToRegExp, matchesInclude, removeUnfinishedClone, runPull } from './pull.mjs';
import { runPush } from './push.mjs';
import { parseArgs } from './content.mjs';

Object.assign(process.env, {
    GIT_AUTHOR_NAME: 'test', GIT_AUTHOR_EMAIL: 'test@example.invalid', GIT_COMMITTER_NAME: 'test', GIT_COMMITTER_EMAIL: 'test@example.invalid',
});

const root = mkdtempSync(join(tmpdir(), 's675b-'));
after(() => rmSync(root, { recursive: true, force: true }));
let counter = 0;
const fresh = (name) => join(root, `${name}-${++counter}`);
const quiet = () => {};
const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const bytes = (text) => Buffer.from(text);
const entryOf = (path, body) => ({ path, sha256: sha256Hex(body), size: body.length });

function fakeBucket(initial = new Map()) {
    const objects = new Map(initial);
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
        async get(key) { calls.get.push(key); return objects.get(key); },
    };
}

/** The puts of binary files: since part C `push` also stores the commit's text files (JSON, starting with `{`) and the text index. */
/** Part E: `push` also stores the private repo's git bundle (its first byte is `#`, as in "# v2 git bundle"). */
const binaryPuts = (store) => store.bucket.calls.put.filter((call) => ![0x7b, 0x23].includes(store.bucket.objects.get(call.key)[0]));

/** A bare "private repo" with book `b1` (text, files.json for two pictures and one clip) and a bucket holding the binaries. */
function makeStore() {
    const files = { 'pictures/p1.jpg': bytes('picture one'), 'pictures/p2.jpg': bytes('picture two'), 'audio/en/c1.m4a': bytes('clip one') };
    const bucket = fakeBucket(new Map(Object.values(files).map((body) => [keyOf(sha256Hex(body)), body])));
    const work = fresh('work');
    mkdirSync(join(work, 'b1'), { recursive: true });
    writeFileSync(join(work, 'b1', 'story.json'), '{"title":"one"}\n');
    writeFileSync(join(work, 'b1', 'files.json'), buildFilesList(Object.entries(files).map(([path, body]) => entryOf(path, body))));
    writeFileSync(join(work, '.gitignore'), '*\n!*/\n!*.json\n!*.md\n!.gitignore\n');
    git(root, 'init', '-q', '-b', 'main', work);
    git(work, 'add', '-A');
    git(work, 'commit', '-q', '-m', 'one');
    const remote = fresh('remote');
    git(root, 'clone', '-q', '--bare', work, remote);
    return { files, bucket, remote, work, commit: git(work, 'rev-parse', 'HEAD'), cacheDir: fresh('cache') };
}

/** A second commit in the store: `files` replaces the listed binaries (already put in the bucket), `texts` rewrites text files. */
function advanceStore(store, files, texts = {}) {
    for (const body of Object.values(files)) store.bucket.objects.set(keyOf(sha256Hex(body)), body);
    writeFileSync(join(store.work, 'b1', 'files.json'), buildFilesList(Object.entries(files).map(([path, body]) => entryOf(path, body))));
    for (const [path, text] of Object.entries(texts)) writeFileSync(join(store.work, 'b1', path), text);
    git(store.work, 'add', '-A');
    git(store.work, 'commit', '-q', '-m', 'two');
    const commit = git(store.work, 'rev-parse', 'HEAD');
    git(store.work, 'push', '-q', store.remote, 'HEAD:main');
    return commit;
}

const pullOptions = (store, dir, extra = {}, flags = []) => ({
    command: 'pull', flags: new Set(flags), values: { dir, 'repo-url': store.remote, commit: store.commit, ...extra },
});
const pull = (store, dir, extra, flags, deps = {}) => runPull(pullOptions(store, dir, extra, flags), { client: store.bucket, cacheDir: store.cacheDir, ...deps }, quiet);

test('include globs: * stays in a folder, ** crosses folders, the old content/dino/ prefix is accepted', () => {
    assert.ok(globToRegExp('b1/pictures/*.jpg').test('b1/pictures/p1.jpg'));
    assert.ok(!globToRegExp('b1/*.jpg').test('b1/pictures/p1.jpg'));
    assert.ok(globToRegExp('b1/**/*.m4a').test('b1/audio/en/c1.m4a'));
    assert.ok(globToRegExp('**/*.m4a').test('b1/c1.m4a'));
    assert.ok(!globToRegExp('b1/p?.jpg').test('b1/p12.jpg'));
    assert.ok(matchesInclude('b1/audio/en/c1.m4a', ['content/dino/b1/audio/**']));
    assert.ok(matchesInclude('anything', []));
    assert.ok(!matchesInclude('b2/x.jpg', ['b1/**']));
});

test('a listed path that leaves its book folder is refused', () => {
    for (const bad of ['../x', 'a/../b', '/etc/x', 'C:/x', 'a\\b', 'a//b', '']) assert.throws(() => assertSafeRelPath(bad), /unsafe path/, bad);
    assertSafeRelPath('pictures/p1.jpg');
});

test('pull into an empty folder clones the text and places every listed file; a second pull downloads nothing', async () => {
    const store = makeStore();
    const dir = fresh('target');
    const first = await pull(store, dir);
    assert.deepEqual([first.wanted, first.downloaded, first.fromCache, first.inPlace], [3, 3, 0, 0]);
    assert.equal(readFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'utf8'), 'picture one');
    assert.equal(readFileSync(join(dir, 'b1', 'story.json'), 'utf8'), '{"title":"one"}\n');
    assert.equal(git(dir, 'rev-parse', 'HEAD'), store.commit);
    const getsAfterFirst = store.bucket.calls.get.length;
    const second = await pull(store, dir);
    assert.deepEqual([second.downloaded, second.fromCache, second.inPlace], [0, 0, 3]);
    assert.equal(store.bucket.calls.get.length, getsAfterFirst);
});

test('a second folder is filled from the machine cache without the bucket', async () => {
    const store = makeStore();
    await pull(store, fresh('target'));
    const gets = store.bucket.calls.get.length;
    const again = await pull(store, fresh('target'), {}, [], { client: undefined });
    assert.deepEqual([again.downloaded, again.fromCache], [0, 3]);
    assert.equal(store.bucket.calls.get.length, gets);
    assert.ok(existsSync(cacheFileOf(store.cacheDir, sha256Hex(bytes('picture one')))));
});

test('--include and --book place only the matching binaries', async () => {
    const store = makeStore();
    const dir = fresh('target');
    const result = await pull(store, dir, { include: ['b1/pictures/**'] });
    assert.equal(result.wanted, 2);
    assert.ok(existsSync(join(dir, 'b1', 'pictures', 'p2.jpg')));
    assert.ok(!existsSync(join(dir, 'b1', 'audio', 'en', 'c1.m4a')));
    await assert.rejects(pull(store, fresh('target'), { book: ['nope'] }), /--book nope/);
    await assert.rejects(pull(store, fresh('target'), { include: ['zzz/**'] }), /match no listed file/);
});

test('pull refuses a folder with files tracked by another repo, and a non-empty folder that is not a clone', () => {
    const store = makeStore();
    const outer = fresh('outer');
    mkdirSync(join(outer, 'content', 'dino', 'old'), { recursive: true });
    writeFileSync(join(outer, 'content', 'dino', 'old', 'a.json'), '{}');
    git(root, 'init', '-q', '-b', 'main', outer);
    git(outer, 'add', '-A');
    git(outer, 'commit', '-q', '-m', 'tracked');
    assert.throws(() => assertPullTarget(join(outer, 'content', 'dino'), store.remote), /tracked by the repo around it/);
    assert.throws(() => assertPullTarget(join(outer, 'content', 'dino', 'old'), store.remote), /tracked by the repo around it/);
    assert.equal(assertPullTarget(join(outer, 'content', 'other'), store.remote), 'clone');
    const loose = fresh('loose');
    mkdirSync(loose);
    writeFileSync(join(loose, 'x.txt'), 'x');
    assert.throws(() => assertPullTarget(loose, store.remote), /not empty and not a clone/);
    assert.equal(assertPullTarget(fresh('missing'), store.remote), 'clone');
});

test('pull needs --dir and never touches a tracked folder (its files stay byte for byte)', async () => {
    const store = makeStore();
    await assert.rejects(runPull({ command: 'pull', flags: new Set(), values: {} }, {}, quiet), /needs --dir/);
    const outer = fresh('outer');
    mkdirSync(join(outer, 'content', 'dino'), { recursive: true });
    writeFileSync(join(outer, 'content', 'dino', 'a.json'), '{"keep":1}');
    git(root, 'init', '-q', '-b', 'main', outer);
    git(outer, 'add', '-A');
    git(outer, 'commit', '-q', '-m', 'tracked');
    await assert.rejects(pull(store, join(outer, 'content', 'dino')), /tracked/);
    assert.equal(readFileSync(join(outer, 'content', 'dino', 'a.json'), 'utf8'), '{"keep":1}');
    assert.ok(!existsSync(join(outer, 'content', 'dino', '.git')));
});

test('a pulled folder with uncommitted text changes is not moved', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    writeFileSync(join(dir, 'b1', 'story.json'), '{"title":"edited"}\n');
    await assert.rejects(pull(store, dir), /uncommitted changes/);
});

test('a file on disk that differs from the list is refused (nothing written) unless --overwrite', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    const file = join(dir, 'b1', 'pictures', 'p1.jpg');
    writeFileSync(file, 'my local edit');
    await assert.rejects(pull(store, dir), /differ from the list/);
    assert.equal(readFileSync(file, 'utf8'), 'my local edit');
    const result = await pull(store, dir, {}, ['overwrite']);
    assert.equal(result.fromCache, 1);
    assert.equal(readFileSync(file, 'utf8'), 'picture one');
});

test('bytes from the bucket that do not hash to the fingerprint are refused and never cached or placed', async () => {
    const store = makeStore();
    store.bucket.objects.set(keyOf(sha256Hex(bytes('picture one'))), bytes('picture XXX'));
    const dir = fresh('target');
    await assert.rejects(pull(store, dir, {}, [], { sleep: async () => {} }), /do not match/);
    assert.ok(!existsSync(join(dir, 'b1', 'pictures', 'p1.jpg')));
    assert.ok(!existsSync(cacheFileOf(store.cacheDir, sha256Hex(bytes('picture one')))));
});

test('a download that fails is tried three times, then reported', async () => {
    const store = makeStore();
    let tries = 0;
    const client = { ...store.bucket, get: async () => { tries += 1; throw new Error('boom'); } };
    await assert.rejects(pull(store, fresh('target'), {}, [], { client, sleep: async () => {} }), /failed after 3 tries/);
    assert.ok(tries >= 3);
});

/** A pulled folder plus the lock file and the push options for it. */
async function pulledForPush() {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    const lock = join(root, `content-${++counter}.lock`);
    writeFileSync(lock, `${store.commit}\n`);
    const options = (extra = {}, flags = []) => ({ command: 'push', flags: new Set(flags), values: { dir, 'repo-url': store.remote, lock, branch: 'content/test', ...extra } });
    return { store, dir, lock, options };
}

test('push refuses to run when a listed file is missing on disk', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    rmSync(join(dir, 'b1', 'pictures', 'p2.jpg'));
    await assert.rejects(runPush(options(), { client: store.bucket }, quiet), /1 listed files are missing/);
    assert.equal(store.bucket.calls.put.length, 0);
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
});

test('push --dry-run hashes and reports; it uploads, commits and writes nothing', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const result = await runPush(options({}, ['dry-run']), {}, quiet);
    assert.deepEqual([result.binary, result.changedBooks, result.pushed], [4, 1, false]);
    assert.equal(store.bucket.calls.put.length, 0);
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
});

test('push uploads only new fingerprints with If-None-Match, lists them, pushes a branch, opens a PR and writes the lock', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    writeFileSync(join(dir, 'b1', 'story.json'), '{"title":"two"}\n');
    const prs = [];
    const result = await runPush(options(), { client: store.bucket, openPr: (pr) => { prs.push(pr); return 'https://example.invalid/pr/1'; } }, quiet);
    assert.equal(result.pushed, true);
    assert.deepEqual(binaryPuts(store), [{ key: keyOf(sha256Hex(bytes('picture three'))), ifNoneMatch: '*' }]);
    assert.ok(store.bucket.calls.put.every((call) => call.ifNoneMatch === '*'));
    const list = JSON.parse(git(store.remote, 'show', 'content/test:b1/files.json'));
    assert.deepEqual(list.files.map((f) => f.path), ['audio/en/c1.m4a', 'pictures/p1.jpg', 'pictures/p2.jpg', 'pictures/p3.jpg']);
    assert.equal(git(store.remote, 'show', 'content/test:b1/story.json'), '{"title":"two"}');
    assert.equal(parseLock(readFileSync(lock, 'utf8')), result.commit);
    assert.equal(git(store.remote, 'rev-parse', 'content/test'), result.commit);
    assert.equal(prs.length, 1);
    assert.equal(prs[0].branch, 'content/test');
});

test('push puts the Slice line in the PR body, closes the older pull request of that slice only, and a failed close still writes the lock (Slice 696)', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const open = [{ number: 7, url: 'https://x.invalid/pull/7', body: 'Slice: 664e' }, { number: 8, url: 'https://x.invalid/pull/8', body: 'Slice: 664f' }];
    const calls = [];
    const gh = (args) => {
        calls.push(args);
        if (args[1] === 'list') return JSON.stringify(open);
        if (args[1] === 'view') return JSON.stringify({ body: 'Slice: 664e' });
        throw new Error('close denied');
    };
    const prs = [];
    const result = await runPush(options({ slice: '664e' }), { client: store.bucket, gh, openPr: (pr) => { prs.push(pr); return 'https://x.invalid/pull/9'; } }, quiet);
    assert.equal(result.pushed, true);
    assert.match(prs[0].body, /^Slice: 664e$/m);
    assert.deepEqual(calls.filter((c) => c[1] === 'close').map((c) => c[2]), ['7']);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), result.commit);
});

test('push with no slice id (other branch) has no Slice line and calls no gh; --no-pr closes nothing (Slice 696)', async () => {
    const { store, dir, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const gh = () => assert.fail('gh must not be called');
    const prs = [];
    await runPush(options({}), { client: store.bucket, gh, publicBranch: 'main', openPr: (pr) => { prs.push(pr); return 'https://x.invalid/pull/9'; } }, quiet);
    assert.doesNotMatch(prs[0].body, /Slice:/);
    writeFileSync(join(dir, 'b1', 'pictures', 'p4.jpg'), 'picture four');
    await runPush(options({ slice: '1a', branch: 'content/two' }, ['no-pr']), { client: store.bucket, gh, openPr: () => assert.fail('no PR') }, quiet);
});

test('a malformed --slice is refused before the client, the branch or the lock is touched (Slice 696 #1)', async () => {
    const { store, lock, options } = await pulledForPush();
    for (const bad of ['664E', 'x y', '']) {
        await assert.rejects(runPush(options({ slice: bad }), { client: store.bucket, openPr: () => assert.fail('no PR') }, quiet), /--slice must be a slice id/);
    }
    assert.equal(store.bucket.calls.put.length, 0);
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
});

test('a reused open PR without the Slice line gets it added, the body kept byte for byte; another slice line is never replaced and closes nothing (Slice 696 #2)', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const edits = [];
    const closes = [];
    const old = 'Pushed with content.mjs push.\r\n\r\nCommit abc.';
    const ghFor = (body, editFails = false) => (args) => {
        if (args[1] === 'list') return JSON.stringify([{ number: 7, url: 'https://x.invalid/pull/7', body: 'Slice: 664e' }]);
        if (args[1] === 'view') return JSON.stringify({ body });
        if (args[1] === 'edit') { if (editFails) throw new Error('edit denied'); edits.push(args[args.indexOf('--body') + 1]); return ''; }
        closes.push(args[2]);
        return '';
    };
    const openPr = () => 'https://x.invalid/pull/9';
    const result = await runPush(options({ slice: '664e' }), { client: store.bucket, gh: ghFor(old), openPr }, quiet);
    assert.deepEqual(edits, [`${old}\n\nSlice: 664e\n`]);
    assert.deepEqual(closes, ['7']);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), result.commit);

    writeFileSync(join(dir, 'b1', 'pictures', 'p4.jpg'), 'picture four');
    edits.length = 0; closes.length = 0;
    await runPush(options({ slice: '664e', branch: 'content/two' }), { client: store.bucket, gh: ghFor('Slice: 664f\nrest'), openPr }, quiet);
    assert.deepEqual([edits, closes], [[], []]);

    writeFileSync(join(dir, 'b1', 'pictures', 'p5.jpg'), 'picture five');
    const failed = await runPush(options({ slice: '664e', branch: 'content/three' }), { client: store.bucket, gh: ghFor(old, true), openPr }, quiet);
    assert.deepEqual(closes, []);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), failed.commit);
});

test('JSON from gh that is not a list only warns; the lock is still written (Slice 696 #3)', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const gh = (args) => (args[1] === 'view' ? JSON.stringify({ body: 'Slice: 664e' }) : 'null');
    const result = await runPush(options({ slice: '664e' }), { client: store.bucket, gh, openPr: () => 'https://x.invalid/pull/9' }, quiet);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), result.commit);
});

test('the slice id comes from the branch of the worktree holding content.lock, not the process cwd; a detached head gives none (Slice 696 #4)', async () => {
    const { store, dir, options } = await pulledForPush();
    const wt = fresh('public');
    mkdirSync(wt);
    git(wt, 'init', '-q', '-b', 'feat/s777');
    git(wt, 'commit', '-q', '--allow-empty', '-m', 'init');
    const lock = join(wt, 'content.lock');
    writeFileSync(lock, `${store.commit}\n`);
    writeFileSync(join(dir, 'b1', 'pictures', 'p3.jpg'), 'picture three');
    const prs = [];
    const gh = (args) => (args[1] === 'list' ? '[]' : JSON.stringify({ body: 'Slice: 777' }));
    await runPush(options({ lock }), { client: store.bucket, gh, openPr: (pr) => { prs.push(pr); return 'https://x.invalid/pull/9'; } }, quiet);
    assert.match(prs[0].body, /^Slice: 777$/m);

    git(wt, 'checkout', '-q', '--detach');
    writeFileSync(join(dir, 'b1', 'pictures', 'p4.jpg'), 'picture four');
    await runPush(options({ lock, branch: 'content/two' }), { client: store.bucket, gh: () => assert.fail('no gh'), openPr: (pr) => { prs.push(pr); return 'https://x.invalid/pull/10'; } }, quiet);
    assert.doesNotMatch(prs[1].body, /Slice:/);
});

test('push with nothing changed makes no commit, no PR and leaves the lock alone', async () => {
    const { store, lock, options } = await pulledForPush();
    const prs = [];
    const result = await runPush(options(), { client: store.bucket, openPr: (pr) => prs.push(pr) }, quiet);
    assert.equal(result.pushed, false);
    assert.equal(prs.length, 0);
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
});

test('push refuses a folder that is not a clone of the private repo', async () => {
    const { store, lock } = await pulledForPush();
    const loose = fresh('loose');
    mkdirSync(loose);
    await assert.rejects(runPush({ command: 'push', flags: new Set(), values: { dir: loose, 'repo-url': store.remote, lock } }, { client: store.bucket }, quiet), /not a git work tree|not the top folder|not a clone/);
});

const writeAt = (dir, rel, body) => {
    mkdirSync(join(dir, rel, '..'), { recursive: true });
    writeFileSync(join(dir, rel), body);
};

test('push never uploads or commits a scratch file, a dot folder or a folder that is no book, and names them', async () => {
    const { store, dir, options } = await pulledForPush();
    const scratch = ['b1/audio/en/batch-state.json', 'b1/audio/en/variants/v.m4a', 'b1/audio/en/a.wav', 'b1/audio/en/manifest.json.bak', 'b1/pictures/p1.small.jpg',
        'b1/pictures/x.line70.png', 'b1/Thumbs.db', 'b1/pictures/p9.jpg.123.tmp', 'scrapfolder/z.m4a', '.cache/x.json'];
    for (const rel of scratch) writeAt(dir, rel, `scratch ${rel}`);
    writeAt(dir, 'b1/pictures/p3.jpg', 'picture three');
    const lines = [];
    const log = console.log;
    console.log = (line) => lines.push(line);
    let result;
    try {
        result = await runPush(options(), { client: store.bucket, openPr: () => 'https://example.invalid/pr/1' }, quiet);
    } finally {
        console.log = log;
    }
    assert.equal(result.pushed, true);
    assert.deepEqual(binaryPuts(store).map((call) => call.key), [keyOf(sha256Hex(bytes('picture three')))]);
    const tree = git(store.remote, 'ls-tree', '-r', '--name-only', 'content/test').split('\n');
    assert.deepEqual(tree.filter((path) => /batch-state|\.bak|\.tmp|\.cache|scrapfolder|variants/.test(path)), []);
    assert.ok(lines.some((line) => /skipped 9 scratch/.test(line) && /batch-state\.json/.test(line)), lines.join('|'));
});

test('push refuses a new file of a type the store does not hold before any upload, even with --dry-run', async () => {
    const { store, dir, options } = await pulledForPush();
    writeAt(dir, 'b1/pictures/p9.png', 'a new type');
    writeAt(dir, 'b1/pictures/p3.jpg', 'picture three');
    await assert.rejects(runPush(options(), { client: store.bucket }, quiet), /not a type the store holds.*b1\/pictures\/p9\.png/);
    await assert.rejects(runPush(options({}, ['dry-run']), {}, quiet), /b1\/pictures\/p9\.png/);
    assert.equal(store.bucket.calls.put.length, 0);
});

test('a re-run after a failed PR creation opens the PR and writes the lock instead of "nothing to commit"', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeAt(dir, 'b1/pictures/p3.jpg', 'picture three');
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => { throw new Error('gh is down'); } }, quiet), /gh is down/);
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
    const prs = [];
    const again = await runPush(options({ branch: 'content/other' }), { client: store.bucket, openPr: (pr) => { prs.push(pr); return 'https://example.invalid/pr/2'; } }, quiet);
    assert.equal(again.pushed, true);
    assert.equal(again.branch, 'content/test');
    assert.equal(prs.length, 1);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), again.commit);
    assert.equal(git(store.remote, 'rev-parse', 'content/test'), again.commit);
});

test('a re-run after a failed git push pushes the unpushed commit and writes the lock', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeAt(dir, 'b1/pictures/p3.jpg', 'picture three');
    git(dir, 'remote', 'set-url', '--push', 'origin', join(root, 'no-such-remote'));
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet));
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
    git(dir, 'remote', 'set-url', '--push', 'origin', store.remote);
    const again = await runPush(options(), { client: store.bucket, openPr: () => 'https://example.invalid/pr/3' }, quiet);
    assert.equal(again.pushed, true);
    assert.equal(git(store.remote, 'rev-parse', 'content/test'), again.commit);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), again.commit);
});

test('push stages a deleted book folder as a deletion', async () => {
    const { store, dir, options } = await pulledForPush();
    writeAt(dir, 'b2/story.json', '{"title":"two"}\n');
    await runPush(options({ branch: 'content/add-b2' }), { client: store.bucket, openPr: () => 'x' }, quiet);
    rmSync(join(dir, 'b2'), { recursive: true });
    const result = await runPush(options({ branch: 'content/drop-b2' }), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(result.pushed, true);
    assert.ok(!git(store.remote, 'ls-tree', '-r', '--name-only', 'content/drop-b2').includes('b2/story.json'));
});

test('a hand-made clone on main with no lock never pushes main', async () => {
    const { store, dir, options } = await pulledForPush();
    git(dir, 'checkout', '-q', 'main');
    writeAt(dir, 'b1/story.json', '{"title":"edited on main"}\n');
    const mainBefore = git(store.remote, 'rev-parse', 'main');
    await assert.rejects(runPush(options({ branch: 'main', lock: join(root, 'no-such.lock') }), { client: store.bucket, openPr: () => 'x' }, quiet), /never pushes main/);
    assert.equal(git(store.remote, 'rev-parse', 'main'), mainBefore);
    const result = await runPush(options({ lock: join(root, `fresh-${++counter}.lock`) }), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(result.branch, 'content/test');
    assert.equal(git(store.remote, 'rev-parse', 'main'), mainBefore);
    assert.equal(git(dir, 'rev-parse', 'main'), mainBefore);
});

test('a finished, merged branch is not re-pushed by the next push', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeAt(dir, 'b1/story.json', '{"title":"two"}\n');
    await runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet);
    writeFileSync(lock, `${store.commit}\n`);
    const idle = await runPush(options({ branch: 'content/again' }), { client: store.bucket, openPr: () => assert.fail('no PR') }, quiet);
    assert.equal(idle.pushed, false);
    writeAt(dir, 'b1/story.json', '{"title":"three"}\n');
    const next = await runPush(options({ branch: 'content/again' }), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(next.branch, 'content/again');
});

test('a download that fails after HEAD moved blocks push; the next pull finishes and removes the dropped file', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    const renamed = { 'pictures/p1.jpg': store.files['pictures/p1.jpg'], 'pictures/p02.jpg': bytes('picture two v2'), 'audio/en/c1.m4a': store.files['audio/en/c1.m4a'] };
    const second = advanceStore(store, renamed);
    const broken = { ...store.bucket, get: async () => { throw new Error('boom'); } };
    await assert.rejects(pull(store, dir, { commit: second }, [], { client: broken, sleep: async () => {} }), /failed after 3 tries/);
    assert.equal(git(dir, 'rev-parse', 'HEAD'), second);
    const lock = join(root, `content-${++counter}.lock`);
    writeFileSync(lock, `${store.commit}\n`);
    await assert.rejects(runPush({ command: 'push', flags: new Set(), values: { dir, 'repo-url': store.remote, lock, branch: 'content/x' } }, { client: store.bucket }, quiet), /older pin.*b1\/pictures\/p2\.jpg/);
    const done = await pull(store, dir, { commit: second });
    assert.equal(done.removed, 1);
    assert.ok(!existsSync(join(dir, 'b1', 'pictures', 'p2.jpg')));
    assert.equal(readFileSync(join(dir, 'b1', 'pictures', 'p02.jpg'), 'utf8'), 'picture two v2');
    assert.equal(git(dir, 'status', '--porcelain'), '');
    const result = await runPush({ command: 'push', flags: new Set(['dry-run']), values: { dir, 'repo-url': store.remote } }, {}, quiet);
    assert.equal(result.binary, 3);
});

test('a filtered pull to a new pin leaves stale files that push refuses; a full pull fixes them; a real edit then pushes alone', async () => {
    const { store, dir, options } = await pulledForPush();
    const v2 = { ...store.files, 'pictures/p2.jpg': bytes('picture two v2') };
    const second = advanceStore(store, v2, { 'story.json': '{"title":"upstream"}\n' });
    await pull(store, dir, { commit: second, include: ['b1/pictures/p1.jpg'] });
    assert.equal(git(dir, 'rev-parse', 'HEAD'), second);
    const stale = join(dir, 'b1', 'pictures', 'p2.jpg');
    assert.equal(readFileSync(stale, 'utf8'), 'picture two');
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet), /older pin.*b1\/pictures\/p2\.jpg/);
    writeFileSync(stale, 'my edit of a stale file');
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet), /older pin/);
    assert.equal(store.bucket.calls.put.length, 0);
    await assert.rejects(pull(store, dir, { commit: second }), /differ from the list/);
    writeFileSync(stale, 'picture two');
    await pull(store, dir, { commit: second });
    assert.equal(readFileSync(stale, 'utf8'), 'picture two v2');
    writeFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'my real edit of p1');
    const result = await runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(result.pushed, true);
    assert.deepEqual(binaryPuts(store).map((call) => call.key), [keyOf(sha256Hex(bytes('my real edit of p1')))]);
    const list = JSON.parse(git(store.remote, 'show', 'content/test:b1/files.json'));
    assert.equal(list.files.find((f) => f.path === 'pictures/p2.jpg').sha256, sha256Hex(bytes('picture two v2')));
    assert.equal(git(store.remote, 'show', 'content/test:b1/story.json'), '{"title":"upstream"}');
});

test('a local edit on a current file pushes; the next push after it is not refused as stale', async () => {
    const { store, dir, options } = await pulledForPush();
    writeFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'edited');
    const first = await runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(first.pushed, true);
    writeFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'edited again');
    const second = await runPush(options({ branch: 'content/test2' }), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(second.pushed, true);
});

test('pull is refused while a push is unfinished; after push finishes, pull works', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    writeAt(dir, 'b1/story.json', '{"title":"mine"}\n');
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => { throw new Error('gh is down'); } }, quiet), /gh is down/);
    const second = advanceStore(store, store.files, { 'story.json': '{"title":"upstream"}\n' });
    const head = git(dir, 'rev-parse', 'HEAD');
    await assert.rejects(pull(store, dir, { commit: second }, ['overwrite']), /push of branch content\/test that did not finish/);
    assert.equal(git(dir, 'rev-parse', 'HEAD'), head);
    assert.equal(readFileSync(join(dir, 'b1', 'story.json'), 'utf8'), '{"title":"mine"}\n');
    assert.equal(readFileSync(lock, 'utf8').trim(), store.commit);
    const done = await runPush(options(), { client: store.bucket, openPr: () => 'x' }, quiet);
    assert.equal(done.pushed, true);
    await pull(store, dir, { commit: second });
    assert.equal(git(dir, 'rev-parse', 'HEAD'), second);
});

test('a push record whose branch is no longer checked out does not block pull, and the pushed edit stays on its branch', async () => {
    const { store, dir, options } = await pulledForPush();
    writeAt(dir, 'b1/story.json', '{"title":"mine"}\n');
    await assert.rejects(runPush(options(), { client: store.bucket, openPr: () => { throw new Error('gh is down'); } }, quiet), /gh is down/);
    const second = advanceStore(store, store.files, { 'story.json': '{"title":"upstream"}\n' });
    git(dir, 'checkout', '-q', '--detach', store.commit);
    await pull(store, dir, { commit: second });
    assert.equal(git(dir, 'rev-parse', 'HEAD'), second);
    assert.equal(git(dir, 'show', 'content/test:b1/story.json'), '{"title":"mine"}');
});

test('a refused pull leaves HEAD and every file as they were', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    const second = advanceStore(store, { 'pictures/p1.jpg': bytes('picture one v2'), 'pictures/p2.jpg': bytes('picture two'), 'audio/en/c1.m4a': bytes('clip one') }, { 'story.json': '{"title":"v2"}\n' });
    writeFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'my local edit');
    await assert.rejects(pull(store, dir, { commit: second }), /differ from the list.*HEAD stays/);
    assert.equal(git(dir, 'rev-parse', 'HEAD'), store.commit);
    assert.equal(readFileSync(join(dir, 'b1', 'story.json'), 'utf8'), '{"title":"one"}\n');
    assert.equal(readFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'utf8'), 'my local edit');
});

test('a pin move removes a dropped file only when its bytes match the old list, and never an unlisted file', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir);
    writeAt(dir, 'b1/notes.txt', 'never listed');
    const renamed = { 'pictures/p1.jpg': store.files['pictures/p1.jpg'], 'pictures/p02.jpg': store.files['pictures/p2.jpg'], 'audio/en/c1.m4a': store.files['audio/en/c1.m4a'] };
    const second = advanceStore(store, renamed);
    const edited = join(dir, 'b1', 'pictures', 'p2.jpg');
    writeFileSync(edited, 'locally changed');
    await assert.rejects(pull(store, dir, { commit: second }), /dropped were changed locally.*b1\/pictures\/p2\.jpg/);
    assert.equal(git(dir, 'rev-parse', 'HEAD'), store.commit);
    assert.ok(existsSync(edited));
    writeFileSync(edited, store.files['pictures/p2.jpg']);
    const result = await pull(store, dir, { commit: second });
    assert.equal(result.removed, 1);
    assert.ok(!existsSync(edited));
    assert.equal(readFileSync(join(dir, 'b1', 'pictures', 'p02.jpg'), 'utf8'), 'picture two');
    assert.equal(readFileSync(join(dir, 'b1', 'notes.txt'), 'utf8'), 'never listed');
});

test('pull and push flags parse: repeatable --include, --overwrite, --no-pr', () => {
    const options = parseArgs(['pull', '--dir', 'x', '--include', 'a/**', '--include', 'b/**', '--overwrite']);
    assert.deepEqual(options.values.include, ['a/**', 'b/**']);
    assert.ok(options.flags.has('overwrite'));
    assert.ok(parseArgs(['pull', '--dir', 'x', '--own']).flags.has('own'));
    assert.throws(() => parseArgs(['pull', '--from-bucket', '--dir', 'x', '--own']), /--own cannot be used with --from-bucket/);
    assert.ok(parseArgs(['push', '--dir', 'x', '--no-pr']).flags.has('no-pr'));
});

test('content.lock holds one full commit id', () => {
    assert.equal(parseLock('0be7eef90a4fd288be92d9a336c5deadf43949cc\n'), '0be7eef90a4fd288be92d9a336c5deadf43949cc');
    assert.throws(() => parseLock('0be7eef\n'), /40-character/);
    assert.throws(() => parseLock(''), /40-character/);
});

// Review #6 (part D-removal): a half clone that holds a commit on a detached HEAD, a stash or a ref the remote lacks is work, never removed.
test('a half clone with a detached-HEAD commit, a stash or a local-only ref is never removed', async () => {
    const store = makeStore();
    const makeHalf = () => {
        const half = fresh('half-work');
        git(root, 'clone', '-q', '--no-checkout', store.remote, half);
        return half;
    };
    const commitOf = (dir) => git(dir, 'commit-tree', '-p', 'HEAD', '-m', 'mine', 'HEAD^{tree}');
    const detached = makeHalf();
    git(detached, 'update-ref', '--no-deref', 'HEAD', commitOf(detached));
    assert.equal(removeUnfinishedClone(detached, store.remote), false);
    const stashed = makeHalf();
    git(stashed, 'update-ref', 'refs/stash', commitOf(stashed));
    assert.equal(removeUnfinishedClone(stashed, store.remote), false);
    const tagged = makeHalf();
    git(tagged, 'update-ref', 'refs/custom/mine', commitOf(tagged));
    assert.equal(removeUnfinishedClone(tagged, store.remote), false);
    assert.ok(existsSync(join(detached, '.git')) && existsSync(join(stashed, '.git')) && existsSync(join(tagged, '.git')));
    const plain = makeHalf();
    assert.equal(removeUnfinishedClone(plain, store.remote), true);
});

// Slice 675 part D-removal: the manifest-only include and the half clone it used to leave behind.
test('an --include that matches only text files is matched: the text comes, no binary is placed', async () => {
    const store = makeStore();
    const dir = fresh('target');
    const result = await pull(store, dir, { include: ['content/dino/*/story.json'] });
    assert.deepEqual([result.wanted, result.downloaded], [0, 0]);
    assert.equal(readFileSync(join(dir, 'b1', 'story.json'), 'utf8'), '{"title":"one"}\n');
    assert.equal(git(dir, 'rev-parse', 'HEAD'), store.commit);
    assert.ok(!existsSync(join(dir, 'b1', 'pictures', 'p1.jpg')));
    await assert.rejects(pull(store, fresh('target'), { include: ['b1/nothing.json'] }), /match no listed file and no text file/);
    await assert.rejects(pull(store, fresh('target'), { include: ['content/dino/*/story.json'], book: ['nope'] }), /--book nope/);
});

test('a first clone that fails before the checkout leaves nothing behind, so the next pull just works', async () => {
    const store = makeStore();
    const missing = fresh('missing');
    await assert.rejects(pull(store, missing, { include: ['zzz/**'] }), /match no listed file/);
    assert.ok(!existsSync(missing));
    assert.equal((await pull(store, missing)).wanted, 3);

    const emptyDir = fresh('empty');
    mkdirSync(emptyDir);
    await assert.rejects(pull(store, emptyDir, { include: ['zzz/**'] }), /match no listed file/);
    assert.deepEqual(readdirSync(emptyDir), []);
    assert.equal((await pull(store, emptyDir)).wanted, 3);
});

test('a half clone (a .git, nothing checked out) from an earlier failed pull is cloned again; one with anything else in it is not touched', async () => {
    const store = makeStore();
    const half = fresh('half');
    git(root, 'clone', '-q', '--no-checkout', store.remote, half);
    assert.equal((await pull(store, half)).wanted, 3);
    assert.equal(readFileSync(join(half, 'b1', 'story.json'), 'utf8'), '{"title":"one"}\n');

    const mixed = fresh('mixed');
    git(root, 'clone', '-q', '--no-checkout', store.remote, mixed);
    writeFileSync(join(mixed, 'mine.txt'), 'mine');
    assert.equal(removeUnfinishedClone(mixed, store.remote), false);
    await assert.rejects(pull(store, mixed), /uncommitted changes/);
    assert.equal(readFileSync(join(mixed, 'mine.txt'), 'utf8'), 'mine');

    await pull(store, fresh('pulled'));
    const pulled = fresh('pulled2');
    await pull(store, pulled);
    rmSync(join(pulled, 'b1'), { recursive: true });
    assert.equal(removeUnfinishedClone(pulled, store.remote), false);
});

// Slice 633 item 19: a push finishes work that is already committed.
test('(a) a commit made by hand on a branch, with no pending-push record, is pushed, gets its pull request and moves the lock', async () => {
    const { store, dir, lock, options } = await pulledForPush();
    git(dir, 'checkout', '-q', '-b', 'content/by-hand');
    writeAt(dir, 'b1/story.json', '{"title":"merged by hand"}\n');
    git(dir, 'add', '-A');
    git(dir, '-c', 'user.name=t', '-c', 'user.email=t@t', 'commit', '-q', '-m', 'by hand');
    const prs = [];
    const result = await runPush(options({ branch: 'content/other' }), { client: store.bucket, openPr: (pr) => { prs.push(pr); return 'https://example.invalid/pr/7'; } }, quiet);
    assert.equal(result.pushed, true);
    assert.equal(result.branch, 'content/by-hand');
    assert.equal(git(store.remote, 'rev-parse', 'content/by-hand'), git(dir, 'rev-parse', 'HEAD'));
    assert.equal(prs.length, 1);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), result.commit);
    const again = await runPush(options({ branch: 'content/other' }), { client: store.bucket, openPr: () => assert.fail('no PR') }, quiet);
    assert.equal(again.pushed, false);
});

test('(c) a change made on a branch the clone is on, with unpushed commits, goes on that branch, not a new one', async () => {
    const { store, dir, options } = await pulledForPush();
    git(dir, 'checkout', '-q', '-b', 'content/by-hand');
    writeAt(dir, 'b1/story.json', '{"title":"first"}\n');
    git(dir, 'add', '-A');
    git(dir, '-c', 'user.name=t', '-c', 'user.email=t@t', 'commit', '-q', '-m', 'by hand');
    writeAt(dir, 'b1/story.json', '{"title":"second"}\n');
    const result = await runPush(options({ branch: 'content/other' }), { client: store.bucket, openPr: () => 'https://example.invalid/pr/8' }, quiet);
    assert.equal(result.branch, 'content/by-hand');
    assert.equal(git(store.remote, 'rev-parse', 'content/by-hand'), result.commit);
    assert.equal(git(store.remote, 'branch', '--list', 'content/other'), '');
});

test('(b) a book whose other files were never pulled is left alone; a deleted pulled file still stops the push', async () => {
    const store = makeStore();
    const dir = fresh('target');
    await pull(store, dir, { include: ['b1/pictures/**'] });
    const lock = join(root, `content-${++counter}.lock`);
    writeFileSync(lock, `${store.commit}\n`);
    const options = (extra = {}) => ({ command: 'push', flags: new Set(), values: { dir, 'repo-url': store.remote, lock, branch: 'content/test', ...extra } });
    writeAt(dir, 'b2/story.json', '{"title":"two"}\n');
    writeAt(dir, 'b2/pictures/x.jpg', 'picture of b2');
    const listBefore = git(dir, 'show', 'HEAD:b1/files.json');
    rmSync(join(dir, 'b1', 'pictures', 'p2.jpg'));
    await assert.rejects(runPush(options(), { client: store.bucket }, quiet), /listed files are missing.*b1\/pictures\/p2\.jpg/);
    writeAt(dir, 'b1/pictures/p2.jpg', 'picture two');
    const result = await runPush(options(), { client: store.bucket, openPr: () => 'https://example.invalid/pr/9' }, quiet);
    assert.equal(result.pushed, true);
    assert.equal(git(store.remote, 'show', 'content/test:b1/files.json'), listBefore);
    assert.ok(git(store.remote, 'show', 'content/test:b2/files.json').includes('pictures/x.jpg'));
});

// Slice 799: the default cache folder comes from the repo that holds the script, not from the folder a pull is started in.
const TOOL_FILES = () => readdirSync(new URL('.', import.meta.url)).filter((name) => name.endsWith('.mjs') && !name.endsWith('.test.mjs'));
const CACHE_NAME = 'dino-content-cache';

/** The store package is git-ignored, so each checkout (a worktree too) gets a stand-in folder; the asserts only look that it resolves. */
function addStubStorePackage(repo) {
    const folder = join(repo, 'node_modules', '@aws-sdk', 'client-s3');
    mkdirSync(folder, { recursive: true });
    writeFileSync(join(folder, 'package.json'), '{"name":"@aws-sdk/client-s3","version":"0.0.0","main":"index.js"}\n');
    writeFileSync(join(folder, 'index.js'), 'module.exports = {};\n');
}

/** A temporary repo holding its own copy of the tool, a stand-in store package (no install needed) and a cache that already holds the files. */
function makeToolRepo(store) {
    const repo = fresh('toolrepo');
    const tool = join(repo, 'tools', 'dino', 'content');
    addStubStorePackage(repo);
    mkdirSync(tool, { recursive: true });
    for (const name of [...TOOL_FILES(), 'package.json']) writeFileSync(join(tool, name), readFileSync(new URL(name, import.meta.url)));
    writeFileSync(join(repo, '.gitignore'), 'node_modules\n');
    git(root, 'init', '-q', '-b', 'main', repo);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'tool');
    const cache = join(repo, '.git', CACHE_NAME);
    for (const body of Object.values(store.files)) {
        const file = cacheFileOf(cache, sha256Hex(body));
        mkdirSync(join(file, '..'), { recursive: true });
        writeFileSync(file, body);
    }
    return repo;
}

test('Slice 799: a pull started from an unrelated repo takes the files from the tool repo\'s cache, from the main copy and from a worktree', () => {
    const store = makeStore();
    const toolRepo = makeToolRepo(store);
    const worktree = fresh('toolwt');
    git(toolRepo, 'worktree', 'add', '-q', '--detach', worktree);
    addStubStorePackage(worktree);
    const other = fresh('other');
    git(root, 'init', '-q', '-b', 'main', other);
    for (const copy of [toolRepo, worktree]) {
        const dir = fresh('target');
        const out = execFileSync(process.execPath, [join(copy, 'tools', 'dino', 'content', 'content.mjs'), 'pull', '--own', '--dir', dir, '--repo-url', store.remote, '--commit', store.commit],
            { cwd: other, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: { ...process.env, DINO_CONTENT_SECRETS_FILE: join(root, 'no-such-secrets.env') } });
        assert.match(out, /3 from the cache, 0 downloaded/, out);
        assert.equal(readFileSync(join(dir, 'b1', 'pictures', 'p1.jpg'), 'utf8'), 'picture one');
    }
    const found = existsSync(join(other, '.git', CACHE_NAME)) ? readdirSync(join(other, '.git', CACHE_NAME), { recursive: true }).length : 0;
    assert.equal(existsSync(join(other, '.git', CACHE_NAME)), false, `the unrelated repo's .git got a ${CACHE_NAME} with ${found} entries`);
});
