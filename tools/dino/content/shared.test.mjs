// Slice 727: the shared books a worktree links to, against a fake bucket and scratch git repos. Never the real cache or shared folder.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import {
    copyFileSync, existsSync, lstatSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, renameSync, rmSync, statSync, unlinkSync, writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, test } from 'node:test';
import { fileURLToPath } from 'node:url';

import { assertWritesNoSharedBooks, parseArgs } from './content.mjs';
import { buildFilesList, keyOf, sha256Hex } from './layout.mjs';
import { runPull } from './pull.mjs';
import { runPush } from './push.mjs';
import { SHARED_FOLDER, isInShared, isWhole, kindOf, pruneShared, putLockBack, removeLeftover, runShared, versionsIn, worktreeTopOf } from './shared.mjs';

Object.assign(process.env, {
    GIT_AUTHOR_NAME: 'test', GIT_AUTHOR_EMAIL: 'test@example.invalid', GIT_COMMITTER_NAME: 'test', GIT_COMMITTER_EMAIL: 'test@example.invalid',
});

const MB = 1024 * 1024;
const DEAD_PID = 2 ** 30; // above every pid Windows, Linux and macOS hand out
const root = realpathSync.native(mkdtempSync(join(tmpdir(), 's727-')));
after(() => rmSync(root, { recursive: true, force: true }));
let counter = 0;
const fresh = (name) => join(root, `${name}-${++counter}`);
const quiet = () => {};
const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const cannotLink = () => { throw Object.assign(new Error('no right to do that'), { code: 'EPERM' }); };

/**
 * Why this process writes through a deny-write permission, or false when the permission holds: the skip reason of every
 * assertion that a write is refused. GitHub's windows runner writes through it (PR #2457), this PC does not. The probe sets its
 * own permission, so a `makeReadOnly` that stops working still fails wherever the permission holds.
 */
function denyIgnored() {
    if (process.platform !== 'win32') return false;
    const file = join(root, 'deny-probe');
    writeFileSync(file, '');
    execFileSync('icacls', [file, '/deny', '*S-1-1-0:(WD,AD)', '/q'], { stdio: 'pipe' });
    try {
        writeFileSync(file, 'x');
    } catch (error) {
        if (error.code === 'EPERM' || error.code === 'EACCES') return false;
        throw error;
    }
    const privileges = execFileSync(join(process.env.SystemRoot, 'System32', 'whoami.exe'), ['/priv'], { encoding: 'utf8' })
        .split(/\r?\n/).filter((line) => /^Se(Backup|Restore)Privilege/.test(line)).map((line) => line.trim().replace(/\s.*\s/, ' '));
    return `this process writes through a deny-write permission (${privileges.join(', ') || 'it holds no backup or restore privilege'})`;
}
const DENY_IGNORED = denyIgnored();

/** Runs `action` and returns `[result, everything it printed]`. */
async function printed(action) {
    const { log, error } = console;
    const lines = [];
    console.log = console.error = (line) => lines.push(line);
    try {
        return [await action(), lines.join('\n')];
    } finally {
        Object.assign(console, { log, error });
    }
}

function commitBooks(work, files, title) {
    mkdirSync(join(work, 'b1'), { recursive: true });
    writeFileSync(join(work, 'b1', 'story.json'), `{"title":"${title}"}\n`);
    writeFileSync(join(work, 'b1', 'files.json'), buildFilesList(Object.entries(files).map(([path, body]) => ({ path, sha256: sha256Hex(body), size: body.length }))));
    git(work, 'add', '-A');
    git(work, 'commit', '-q', '-m', title);
    return git(work, 'rev-parse', 'HEAD');
}

/** A private repo with two versions of book `b1` (the second changes one picture), its bucket, and a public repo with one worktree. */
function makeWorld() {
    const one = { 'pictures/p1.jpg': Buffer.alloc(2 * MB, 1), 'pictures/p2.jpg': Buffer.from('picture two'), 'audio/en/c1.m4a': Buffer.from('clip one') };
    const two = { ...one, 'pictures/p2.jpg': Buffer.from('picture two, drawn again') };
    const objects = new Map([...Object.values(one), ...Object.values(two)].map((body) => [keyOf(sha256Hex(body)), body]));
    const gets = [];
    const bucket = { gets, async get(key) { gets.push(key); return objects.get(key); } };
    const work = fresh('work');
    git(root, 'init', '-q', '-b', 'main', work);
    writeFileSync(join(work, '.gitignore'), '*\n!*/\n!*.json\n!.gitignore\n');
    const commits = [commitBooks(work, one, 'one'), commitBooks(work, two, 'two')];
    const remote = fresh('remote');
    git(root, 'clone', '-q', '--bare', work, remote);
    const main = fresh('public');
    git(root, 'init', '-q', '-b', 'main', main);
    writeFileSync(join(main, '.gitignore'), readFileSync(new URL('../../../.gitignore', import.meta.url)));
    git(main, 'add', '-A');
    git(main, 'commit', '-q', '-m', 'public');
    return { bucket, commits, remote, main, cacheDir: join(main, '.git', 'dino-content-cache'), shared: join(main, '.git', SHARED_FOLDER) };
}

function addWorktree(world) {
    const top = fresh('wt');
    git(world.main, 'worktree', 'add', '-q', '--detach', top);
    return { top, books: join(top, 'content', 'dino') };
}

function pull(world, dir, { commit = world.commits[0], flags = [], values = {}, deps = {} } = {}) {
    const options = { command: 'pull', flags: new Set(flags), values: { dir, 'repo-url': world.remote, commit, ...values } };
    return runPull(options, { client: world.bucket, cacheDir: world.cacheDir, sleep: async () => {}, ...deps }, quiet);
}

const picture = (dir, name = 'p1') => join(dir, 'b1', 'pictures', `${name}.jpg`);
const linkedTo = (dir) => (lstatSync(dir).isSymbolicLink() ? realpathSync.native(dir) : null);

function bytesOnDisk(folder) {
    const seen = new Set();
    const walk = (dir) => readdirSync(dir, { withFileTypes: true }).reduce((sum, entry) => {
        const path = join(dir, entry.name);
        if (entry.isDirectory()) return sum + walk(path);
        const stat = lstatSync(path, { bigint: true });
        if (seen.has(stat.ino)) return sum;
        seen.add(stat.ino);
        return sum + Number(stat.size);
    }, 0);
    return walk(folder);
}

test('the plain pull links content/dino to the shared version of the pin; a second worktree downloads nothing and adds under 1 MB', async () => {
    const world = makeWorld();
    const [a, b] = [addWorktree(world), addWorktree(world)];
    const first = await pull(world, a.books);
    assert.deepEqual([first.linked, first.built, first.downloaded], [true, true, 3]);
    assert.equal(linkedTo(a.books), join(world.shared, world.commits[0]));
    assert.equal(readFileSync(join(a.books, 'b1', 'story.json'), 'utf8'), '{"title":"one"}\n');
    assert.equal(statSync(picture(a.books)).size, 2 * MB);
    assert.equal(statSync(picture(a.books)).nlink, 2, 'a hard link to the cache');
    assert.equal(git(a.top, 'status', '--porcelain'), '', 'the link is ignored by the public repo');
    assert.equal(git(a.books, 'rev-parse', 'HEAD'), world.commits[0]);

    const [gets, size] = [world.bucket.gets.length, bytesOnDisk(world.main)];
    mkdirSync(b.books, { recursive: true }); // an empty folder is linked too
    const second = await pull(world, b.books);
    assert.deepEqual([second.linked, second.built, second.downloaded, world.bucket.gets.length], [true, false, 0, gets]);
    assert.equal(linkedTo(b.books), linkedTo(a.books));
    assert.ok(bytesOnDisk(world.main) - size < MB);
});

test('a changed pin moves the link; the other version downloads only what is new and the old one goes when nobody uses it', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    const moved = await pull(world, books, { commit: world.commits[1] });
    assert.equal(moved.downloaded, 1);
    assert.equal(linkedTo(books), join(world.shared, world.commits[1]));
    assert.equal(readFileSync(picture(books, 'p2'), 'utf8'), 'picture two, drawn again');
    assert.deepEqual(readdirSync(world.shared), [world.commits[1]]);
});

test('--include and --book are accepted and say that a linked folder is complete', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    const [, output] = await printed(() => pull(world, books, { values: { include: ['b1/audio/**'] } }));
    assert.match(output, /linked folder is always complete/);
    assert.ok(existsSync(picture(books)));
    await assert.rejects(pull(world, books, { commit: 'abc123' }), /full 40-character commit id/);
});

test('a hard link that cannot be made falls back to a copy inside the shared folder', async (t) => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    const [result, output] = await printed(() => pull(world, books, { deps: { link: cannotLink } }));
    assert.equal(result.linked, true);
    assert.match(output, /3 files are copies.*EPERM/);
    assert.equal(statSync(picture(books)).nlink, 1);
    await t.test('the copy is read-only', { skip: DENY_IGNORED }, () => assert.throws(() => writeFileSync(picture(books), 'x')));
});

test('two pulls at once leave one whole version and no working folder', async () => {
    const world = makeWorld();
    const trees = [addWorktree(world), addWorktree(world), addWorktree(world)];
    await Promise.all(trees.map(({ books }) => pull(world, books)));
    for (const { books } of trees) assert.equal(linkedTo(books), join(world.shared, world.commits[0]));
    assert.deepEqual(readdirSync(world.shared), [world.commits[0]]);
    assert.ok(isWhole(join(world.shared, world.commits[0]), world.commits[0]));
});

test('a build that fails leaves no half version, and the old link stays', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    const client = { get: async () => { throw new Error('no network'); } };
    await assert.rejects(pull(world, books, { commit: world.commits[1], deps: { client } }), /no network/);
    assert.equal(linkedTo(books), join(world.shared, world.commits[0]));
    assert.deepEqual(readdirSync(world.shared), [world.commits[0]]);
});

test('a damaged version is built again under the same name', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    unlinkSync(picture(books, 'p2'));
    assert.equal((await pull(world, books)).built, true);
    assert.equal(readFileSync(picture(books, 'p2'), 'utf8'), 'picture two');
});

test('the shared books are read-only (change, new file), a copy of one is an ordinary file, and .git stays writable', async (t) => {
    const world = makeWorld();
    const { books, top } = addWorktree(world);
    await pull(world, books);
    await t.test('a change and a new file are refused', { skip: DENY_IGNORED }, () => {
        for (const file of [picture(books), join(books, 'b1', 'story.json')]) assert.throws(() => writeFileSync(file, 'changed'), /EPERM|EACCES/, file);
        if (process.platform !== 'win32') return;
        assert.throws(() => writeFileSync(picture(books, 'new'), 'x'), /EPERM|EACCES/);
        assert.throws(() => mkdirSync(join(books, 'b2')), /EPERM|EACCES/);
    });
    if (process.platform === 'win32') {
        const copy = join(top, 'copy.jpg');
        copyFileSync(picture(books), copy);
        writeFileSync(copy, 'mine'); // a tool that copies a book file and changes the copy keeps working
    }
    git(books, 'fetch', '-q', 'origin');
    assert.equal(statSync(picture(books)).size, 2 * MB);
});

test('pull --own replaces the link by a real, writable folder and never touches what it pointed at; a plain pull keeps it', async () => {
    const world = makeWorld();
    const [a, b] = [addWorktree(world), addWorktree(world)];
    await pull(world, a.books);
    await pull(world, b.books);
    const own = await pull(world, a.books, { flags: ['own'] });
    assert.equal(own.wanted, 3);
    assert.equal(linkedTo(a.books), null);
    writeFileSync(picture(a.books, 'p2'), 'my new picture');
    assert.equal(readFileSync(picture(b.books, 'p2'), 'utf8'), 'picture two');
    await assert.rejects(pull(world, a.books), /differ from the list/); // today's behaviour of a real folder
    await pull(world, a.books, { flags: ['overwrite'] });
    assert.equal(linkedTo(a.books), null);
});

test('a pull --own that fails puts the link back', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    await assert.rejects(pull(world, books, { flags: ['own'], values: { 'repo-url': join(root, 'no-such-repo') } }));
    assert.equal(linkedTo(books), join(world.shared, world.commits[0]));
});

test('when no symlink can be made the pull makes an own copy and says why, also over an old link', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    const [result, output] = await printed(() => pull(world, books, { deps: { symlink: cannotLink } }));
    assert.equal(result.wanted, 3);
    assert.match(output, /own copy instead of a link.*symlink cannot be made.*EPERM/);
    assert.equal(kindOf(books), 'filled');
    const other = addWorktree(world);
    await pull(world, other.books);
    await pull(world, other.books, { deps: { symlink: cannotLink } });
    assert.equal(linkedTo(other.books), null);
    writeFileSync(picture(other.books), 'mine');
});

test('a folder that is not content/dino of a worktree gets an own copy, since a prune could not see its link', async () => {
    const world = makeWorld();
    const { top, books } = addWorktree(world);
    const dir = join(top, 'tmp', 'books');
    const [, output] = await printed(() => pull(world, dir));
    assert.match(output, /only content\/dino of a worktree is linked/);
    assert.equal(linkedTo(dir), null);
    assert.ok(worktreeTopOf(books));
    assert.equal(worktreeTopOf(dir), null);
});

test('push and every other command that writes books refuse a linked folder and name pull --own', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    assert.ok(isInShared(books));
    for (const flags of [[], ['dry-run']]) {
        await assert.rejects(runPush({ command: 'push', flags: new Set(flags), values: { dir: books, 'repo-url': world.remote } }, {}, quiet), /push: .*read-only books.*pull --own --dir/);
    }
    assert.throws(() => assertWritesNoSharedBooks(parseArgs(['pull', '--from-bucket', '--dir', books])), /pull --own/);
    assert.throws(() => assertWritesNoSharedBooks(parseArgs(['import', '--from-ref', 'main', '--repo-dir', books])), /pull --own/);
    await pull(world, books, { flags: ['own'] });
    const dry = await runPush({ command: 'push', flags: new Set(['dry-run']), values: { dir: books, 'repo-url': world.remote } }, {}, quiet);
    assert.equal(dry.binary, 3);
});

test('a pull --own that fails while placing files takes its half copy away and puts the link back', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    const client = { get: async () => { throw new Error('no network'); } };
    await assert.rejects(pull(world, books, { flags: ['own'], deps: { client, cacheDir: fresh('empty-cache') } }), /no network/);
    assert.equal(linkedTo(books), join(world.shared, world.commits[0]));
});

test('a pull --own that fails on a folder of the worktree\'s own deletes none of its files', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books, { flags: ['own'] });
    writeFileSync(join(books, 'mine.txt'), 'my own file');
    const client = { get: async () => { throw new Error('no network'); } };
    await assert.rejects(pull(world, books, { commit: world.commits[1], flags: ['own'], deps: { client, cacheDir: fresh('empty-cache') } }), /no network/);
    assert.equal(readFileSync(join(books, 'mine.txt'), 'utf8'), 'my own file');
    assert.equal(linkedTo(books), null);
});

test('the shared folders are read-only too on Linux and macOS (.git stays writable), and the version still deletes', { skip: process.platform === 'win32' }, async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    const version = join(world.shared, world.commits[0]);
    for (const folder of [version, join(version, 'b1'), join(version, 'b1', 'pictures')]) assert.equal(statSync(folder).mode & 0o222, 0, folder);
    assert.notEqual(statSync(join(version, '.git')).mode & 0o200, 0);
    unlinkSync(books);
    assert.deepEqual(await pruneShared(world.shared, world.main), [world.commits[0]]);
    assert.equal(existsSync(version), false);
});

test('putLockBack never replaces a lock that is already there', () => {
    const dir = fresh('lock');
    mkdirSync(dir);
    const [lock, aside] = [join(dir, '.lock'), join(dir, '.lock-aside')];
    writeFileSync(aside, '111');
    putLockBack(aside, lock);
    assert.equal(readFileSync(lock, 'utf8'), '111');
    unlinkSync(aside); // a hard link shares its bytes with the lock: write a new file
    writeFileSync(aside, '222');
    putLockBack(aside, lock);
    assert.equal(readFileSync(lock, 'utf8'), '111', 'the newer holder keeps its lock');
});

test('a leftover that cannot be deleted only warns', async () => {
    const [, lines] = await printed(() => removeLeftover(join(root, 'not-a-working-folder')));
    assert.match(lines, /could not be deleted/);
});

test('prune deletes the versions no worktree links to and a killed pull\'s leftovers, never a folder being built', async (t) => {
    const world = makeWorld();
    const [a, b] = [addWorktree(world), addWorktree(world)];
    await pull(world, a.books);
    await pull(world, b.books, { commit: world.commits[1] });
    assert.deepEqual(readdirSync(world.shared).sort(), [...world.commits].sort());
    const building = `building-${process.pid}-0a`;
    for (const name of [building, `building-${DEAD_PID}-0b`]) mkdirSync(join(world.shared, name));
    writeFileSync(join(world.shared, '.lock'), String(DEAD_PID)); // a killed pull's lock is taken over
    unlinkSync(b.books);
    assert.deepEqual(await pruneShared(world.shared, world.main), [world.commits[1]]);
    assert.deepEqual(readdirSync(world.shared).sort(), [world.commits[0], building].sort());
    await t.test('the kept version stays read-only', { skip: DENY_IGNORED }, () => assert.throws(() => writeFileSync(picture(a.books), 'x'), /EPERM|EACCES/));
});

test('content.mjs shared lists the versions, their size and the worktrees that use each; --prune deletes the unused ones', async () => {
    const world = makeWorld();
    const { top, books } = addWorktree(world);
    await pull(world, books);
    const [versions, output] = await printed(() => runShared(parseArgs(['shared']), { cwd: top }));
    assert.equal(versions.length, 1);
    assert.ok(versions[0].size.linked >= 2 * MB + 'picture two'.length + 'clip one'.length); // more: git hard-links the objects of a clone from a local folder
    assert.ok(versions[0].size.own < MB);
    assert.match(output, new RegExp(`${world.commits[0]} .*2\\.0 MB shared with the cache .*wt-`));
    unlinkSync(books);
    assert.equal((await runShared(parseArgs(['shared']), { cwd: top })).length, 1, 'listing deletes nothing');
    assert.equal((await runShared(parseArgs(['shared', '--prune']), { cwd: top })).length, 0);
    assert.deepEqual(versionsIn(world.shared, top), []);
});

const REMOVALS = {
    'git worktree remove --force': ({ world, top }) => git(world.main, 'worktree', 'remove', '--force', top),
    'rmSync recursive, force': ({ top }) => rmSync(top, { recursive: true, force: true }),
    'git clean -fdx': ({ top }) => git(top, 'clean', '-fdx'),
};

for (const [name, remove] of Object.entries(REMOVALS)) {
    test(`${name} of a linked worktree takes the link and leaves every shared file`, async () => {
        const world = makeWorld();
        const { top, books } = addWorktree(world);
        await pull(world, books);
        remove({ world, top });
        assert.equal(kindOf(books), 'missing');
        const version = join(world.shared, world.commits[0]);
        assert.ok(isWhole(version, world.commits[0]));
        assert.equal(statSync(picture(version)).size, 2 * MB);
    });
}

test('a link that points nowhere (its version was deleted by hand) is made right by the next pull', async () => {
    const world = makeWorld();
    const { books } = addWorktree(world);
    await pull(world, books);
    const version = join(world.shared, world.commits[0]);
    renameSync(version, join(world.shared, `deleting-${DEAD_PID}-0c`));
    assert.equal(kindOf(books), 'link');
    assert.equal((await pull(world, books)).built, true);
    assert.deepEqual(readdirSync(world.shared), [world.commits[0]]);
});

test('no content tool ever makes a junction: git worktree remove through one deletes the shared books', () => {
    const folder = fileURLToPath(new URL('.', import.meta.url));
    const word = ['junc', 'tion'].join('');
    const quoted = new RegExp(`(['"\`])${word}\\1|mklink`, 'i');
    assert.ok(quoted.test(`symlinkSync(a, b, '${word}')`));
    const guilty = readdirSync(folder).filter((name) => name.endsWith('.mjs') && name !== 'shared.test.mjs' && quoted.test(readFileSync(join(folder, name), 'utf8')));
    assert.deepEqual(guilty, []);
});
