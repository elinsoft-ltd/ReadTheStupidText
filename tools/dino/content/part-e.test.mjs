// Slice 675 part E: the bundle of the private repo, the weekly backup, the bucket choice and the install check.
// Fakes and scratch git repos only: never a real bucket, never the real secrets file, never a real token. Nothing here writes to sha256/ of a real bucket.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, test } from 'node:test';

import { backupCredentials, bucketOf, verifiedTokenId } from './buckets.mjs';
import { compareLists, copyMissing, runBackup } from './backup.mjs';
import { assertBundleable, bundleEntryKey, buildBundleEntry, parseBundleEntry, runBundle, storeBundle } from './bundle.mjs';
import { COMMAND_OPTIONS, MODE_CONFLICTS, USAGE, commandNeedsStore, parseArgs, runVerify } from './content.mjs';
import { buildFilesList, keyOf, sha256Hex } from './layout.mjs';
import { parseLock } from './lock.mjs';
import { runPull } from './pull.mjs';
import { runPush } from './push.mjs';
import { INSTALL_COMMAND, assertStorePackages } from './store.mjs';
import { publishText } from './textindex.mjs';

Object.assign(process.env, {
    GIT_AUTHOR_NAME: 'test', GIT_AUTHOR_EMAIL: 'test@example.invalid', GIT_COMMITTER_NAME: 'test', GIT_COMMITTER_EMAIL: 'test@example.invalid',
});

const root = mkdtempSync(join(tmpdir(), 's675e-'));
after(() => rmSync(root, { recursive: true, force: true }));
let counter = 0;
const fresh = (name) => join(root, `${name}-${++counter}`);
const quiet = () => {};
const noSleep = async () => {};
const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const bytes = (text) => Buffer.from(text);
const BUNDLE_FIRST_BYTE = 0x23;

/** An in-memory bucket with the client interface of store.mjs. `failGet` keys throw when read; `failPut` returns true to make a put throw. */
function fakeBucket(initial = new Map(), { failGet = new Set(), failPut = () => false } = {}) {
    const objects = new Map(initial);
    const calls = { put: [], get: [] };
    return {
        objects,
        calls,
        async head(key) { return objects.has(key) ? { size: objects.get(key).length } : null; },
        async put(key, body, options) {
            if (failPut(key, body)) throw new Error('the bucket refused the write');
            calls.put.push({ key, ifNoneMatch: options.ifNoneMatch });
            if (objects.has(key)) return 'exists';
            objects.set(key, body);
            return 'created';
        },
        async *list(prefix) { for (const [key, body] of objects) if (key.startsWith(prefix)) yield { key, size: body.length }; },
        async get(key) {
            calls.get.push(key);
            if (failGet.has(key)) throw new Error('read failed');
            return objects.get(key);
        },
    };
}

/** Runs `task` with console.log and console.error captured; returns `{ result, error, out, err }` (the error is caught, not thrown). */
async function captured(task) {
    const out = [];
    const err = [];
    const [log, error] = [console.log, console.error];
    console.log = (line) => out.push(String(line));
    console.error = (line) => err.push(String(line));
    let result;
    let thrown = null;
    try {
        result = await task();
    } catch (caught) {
        thrown = caught;
    } finally {
        [console.log, console.error] = [log, error];
    }
    return { result, error: thrown, out: out.join('\n'), err: err.join('\n') };
}

/** A bare "private repo" `remote` with a book `b1` (text and an empty list) and two commits on `main`. */
function makeRemote() {
    const work = fresh('work');
    mkdirSync(join(work, 'b1'), { recursive: true });
    writeFileSync(join(work, 'b1', 'story.json'), '{"title":"one"}\n');
    writeFileSync(join(work, 'b1', 'files.json'), buildFilesList([]));
    git(root, 'init', '-q', '-b', 'main', work);
    git(work, 'add', '-A');
    git(work, 'commit', '-q', '-m', 'one');
    writeFileSync(join(work, 'b1', 'story.json'), '{"title":"two"}\n');
    git(work, 'commit', '-q', '-am', 'two');
    const remote = fresh('remote');
    git(root, 'clone', '-q', '--bare', work, remote);
    return { remote, work, commit: git(work, 'rev-parse', 'HEAD'), first: git(work, 'rev-parse', 'HEAD~1') };
}

const bundleTemps = () => readdirSync(tmpdir()).filter((name) => name.startsWith('dino-content-bundle-')).sort();

// ---- the install check ----

test('a missing install is one line that names the command; an installed package passes', () => {
    assert.throws(() => assertStorePackages(() => { throw new Error('Cannot find package'); }), (error) => {
        assert.ok(error.message.includes(`\`${INSTALL_COMMAND}\``), error.message);
        assert.equal(INSTALL_COMMAND, 'npm ci --prefix tools/dino/content --ignore-scripts');
        assert.ok(!error.message.includes('\n'));
        return true;
    });
    assertStorePackages(() => 'file:///x');
});

test('every command that talks to a bucket checks the install first; a dry run of a writing command does not; changed and show check later, themselves', () => {
    const needs = (argv) => commandNeedsStore(parseArgs(argv));
    for (const command of ['verify', 'pull', 'backup']) assert.equal(needs([command]), true, command);
    for (const command of ['changed', 'show']) assert.equal(needs([command]), false, command);
    for (const command of ['import', 'push', 'publish-text', 'bundle']) assert.deepEqual([needs([command]), needs([command, '--dry-run'])], [true, false], command);
});

/** A copy of the tool's own .mjs files in a folder with no node_modules (nothing above the temp folder holds the packages). */
function copyToolWithoutPackages() {
    const here = fileURLToPath(new URL('.', import.meta.url));
    const folder = fresh('tool');
    mkdirSync(folder);
    for (const name of readdirSync(here)) if (name.endsWith('.mjs') && !name.endsWith('.test.mjs')) copyFileSync(join(here, name), join(folder, name));
    return join(folder, 'content.mjs');
}

/** The real CLI in `cwd`; returns `{ code, err }`. */
function runCli(script, cwd, args) {
    const result = spawnSync(process.execPath, [script, ...args], { cwd, encoding: 'utf8' });
    return { code: result.status, err: result.stderr };
}

test('changed and show with no packages installed: a base with no two-line lock exits 3, a usable base exits 1 with the install message', () => {
    const script = copyToolWithoutPackages();
    const repo = fresh('cli');
    mkdirSync(repo);
    git(repo, 'init', '-q', '-b', 'main');
    writeFileSync(join(repo, 'x.txt'), 'x\n');
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'no lock');
    const commit = 'a'.repeat(40);
    const fingerprint = 'b'.repeat(64);
    const twoLines = `${commit}\n${fingerprint}\n`;
    writeFileSync(join(repo, 'content.lock'), `${commit}\n`);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'one-line lock');
    const oneLine = git(repo, 'rev-parse', 'HEAD');
    writeFileSync(join(repo, 'content.lock'), twoLines);
    git(repo, 'commit', '-q', '-am', 'two-line lock');
    const usable = git(repo, 'rev-parse', 'HEAD');
    const noLock = git(repo, 'rev-parse', 'HEAD~2');
    const commands = (base) => [['changed', '--base', base], ['show', '--base', base, '--path', 'b1/book.json']];
    for (const base of [noLock, oneLine]) for (const args of commands(base)) assert.equal(runCli(script, repo, args).code, 3, args.join(' '));
    for (const args of commands(usable)) {
        const { code, err } = runCli(script, repo, args);
        assert.equal(code, 1, `${args.join(' ')}: ${err}`);
        assert.ok(err.includes(`\`${INSTALL_COMMAND}\``), err);
    }
});

// ---- the bucket choice and the backup token ----

test('--bucket takes the source (default) or the backup bucket and nothing else, also for verify and pull --from-bucket', async () => {
    const choice = (value) => bucketOf({ values: value === undefined ? {} : { bucket: value } });
    assert.equal(choice(), 'dino-content-source');
    assert.equal(choice('dino-content-backup'), 'dino-content-backup');
    for (const bad of ['readthestupidtext-downloads', 'dino-content-source/', '']) assert.throws(() => choice(bad), /--bucket must be dino-content-source or dino-content-backup/, bad);
    await assert.rejects(runVerify({ flags: new Set(), values: { dir: root, bucket: 'other' } }, { client: fakeBucket() }), /--bucket must be/);
    const { runPullFromBucket } = await import('./frombucket.mjs');
    await assert.rejects(runPullFromBucket({ flags: new Set(), values: { dir: fresh('x'), bucket: 'other' } }, { client: fakeBucket() }, quiet), /--bucket must be/);
});

const everyOption = () => [...new Set(Object.values(COMMAND_OPTIONS).flatMap((o) => [...o.flags, ...o.values]))];
const argvOf = (command, name) => (COMMAND_OPTIONS[command].flags.includes(name) ? [command, `--${name}`] : [command, `--${name}`, 'v']);

test('every command takes exactly the options of its table row: each other option is refused naming the command, each listed one is accepted', () => {
    for (const [command, row] of Object.entries(COMMAND_OPTIONS)) {
        for (const name of everyOption()) {
            const listed = row.flags.includes(name) || row.values.includes(name);
            if (!listed) assert.throws(() => parseArgs(argvOf(command, name).length === 2 ? [command, `--${name}`] : [command, `--${name}`, 'v']), new RegExp(`${command} does not take --${name}`), `${command} --${name}`);
            else {
                const modeFlag = MODE_CONFLICTS.find((r) => r.command === command && r.without && r.refuses.includes(name))?.without[0]; // an option that needs its mode flag
                assert.doesNotThrow(() => parseArgs([...argvOf(command, name), ...(modeFlag ? [`--${modeFlag}`] : [])]), `${command} --${name}`);
            }
        }
    }
    assert.doesNotThrow(() => parseArgs(['pull', '--from-bucket', '--bucket', 'dino-content-backup']));
    assert.throws(() => parseArgs(['pull', '--bucket', 'dino-content-backup']), /pull: --bucket cannot be used without --from-bucket/);
    for (const argv of [['pull', '--dry-run'], ['verify', '--dry-run'], ['changed', '--dry-run'], ['show', '--dry-run'], ['push', '--bucket', 'x'], ['bundle', '--bucket', 'x']]) assert.throws(() => parseArgs(argv), /does not take/, argv.join(' '));
});

const argvFor = (names, command) => names.flatMap((name) => (COMMAND_OPTIONS[command].flags.includes(name) ? [`--${name}`] : [`--${name}`, 'v']));

test('mode conflicts, table-driven: every refused option is refused in its mode and accepted when the mode is absent', () => {
    for (const rule of MODE_CONFLICTS) {
        const row = COMMAND_OPTIONS[rule.command];
        for (const name of [...(rule.when ?? []), ...(rule.without ?? []), ...rule.refuses]) assert.ok(row.flags.includes(name) || row.values.includes(name), `${rule.command} --${name} is in the row`);
        for (const refused of rule.refuses) {
            assert.throws(() => parseArgs([rule.command, ...argvFor(rule.when ?? [], rule.command), ...argvFor([refused], rule.command)]), new RegExp(`${rule.command}: --${refused} cannot be used`), `${rule.command} ${refused}`);
            if (rule.without) continue; // the accepted side of these is in the literal cases below
            for (const absent of rule.when) {
                const others = rule.when.filter((n) => n !== absent);
                assert.doesNotThrow(() => parseArgs([rule.command, ...argvFor(others, rule.command), ...argvFor([refused], rule.command)]), `${rule.command} --${refused} without --${absent}`);
            }
        }
    }
});

test('mode conflicts, literal cases of the check pass', () => {
    const refused = (argv, text) => assert.throws(() => parseArgs(argv), text, argv.join(' '));
    refused(['pull', '--from-bucket', '--repo-url', 'file:///x', '--dir', 'd'], /pull: --repo-url cannot be used with --from-bucket/);
    refused(['pull', '--from-bucket', '--commit', 'abc', '--dir', 'd'], /pull: --commit cannot be used with --from-bucket/);
    refused(['pull', '--dir', 'd', '--bucket', 'dino-content-backup'], /pull: --bucket cannot be used without --from-bucket/);
    refused(['pull', '--dir', 'd', '--commit', 'abc', '--lock', 'l'], /pull: --lock cannot be used with --commit and without --from-bucket/);
    refused(['import', '--from-ref', 'main', '--dry-run', '--repo-dir', 'clone'], /import: --repo-dir cannot be used with --dry-run/);
    refused(['import', '--from-ref', 'main', '--repo-dir', 'clone', '--out', 'o'], /import: --out cannot be used without --dry-run/);
    for (const extra of [['--lock', 'l'], ['--branch', 'b'], ['--title', 't'], ['--no-pr']]) refused(['push', '--dir', 'd', '--dry-run', ...extra], new RegExp(`push: ${extra[0]} cannot be used with --dry-run`));
    refused(['backup', '--dry-run', '--summary', 's'], /backup: --summary cannot be used with --dry-run/);
    refused(['publish-text', '--dry-run', '--commit', 'abc', '--lock', 'l'], /publish-text: --lock cannot be used with --dry-run and --commit/);
    for (const argv of [['pull', '--dir', 'd', '--commit', 'abc'], ['pull', '--from-bucket', '--bucket', 'dino-content-backup', '--lock', 'l', '--dir', 'd'], ['import', '--from-ref', 'main', '--dry-run', '--out', 'o'], ['import', '--from-ref', 'main', '--repo-dir', 'c'], ['push', '--dir', 'd', '--branch', 'b', '--lock', 'l', '--no-pr'], ['push', '--dir', 'd', '--dry-run', '--repo-url', 'u'], ['backup', '--summary', 's', '--lock', 'l'], ['backup', '--dry-run', '--lock', 'l'], ['publish-text', '--commit', 'abc', '--lock', 'l'], ['publish-text', '--dry-run', '--lock', 'l'], ['bundle', '--commit', 'abc', '--lock', 'l'], ['verify', '--deep', '--bucket', 'b', '--dir', 'd'], ['changed', '--books', '--base', 'main', '--lock', 'l'], ['show', '--base', 'main', '--path', 'a/b']]) {
        assert.doesNotThrow(() => parseArgs(argv), argv.join(' '));
    }
});

test('the options on each command line of the usage text are exactly the table row', () => {
    const found = {};
    for (const line of USAGE.split('\n').filter((l) => /^(usage: |\s+)content\.mjs /.test(l))) {
        const command = /content\.mjs ([a-z-]+)/.exec(line)[1];
        for (const [, name] of line.matchAll(/--([a-z][a-z-]*)/g)) (found[command] ??= new Set()).add(name);
    }
    assert.deepEqual(Object.keys(found).sort(), Object.keys(COMMAND_OPTIONS).sort());
    for (const [command, row] of Object.entries(COMMAND_OPTIONS)) assert.deepEqual([...found[command]].sort(), [...row.flags, ...row.values].sort(), command);
});

test('parseArgs refuses the = form, a mistyped option, a value that starts with -, a repeated option; --bucket works before and after others', () => {
    assert.throws(() => parseArgs(['verify', '--bucket=x', '--deep']), /write --bucket value, not --bucket=x/);
    assert.throws(() => parseArgs(['push', '--dry-run=1']), /--dry-run takes no value/);
    assert.throws(() => parseArgs(['push', '--dryrun']), /push does not take --dryrun/);
    assert.throws(() => parseArgs(['verify', '--dir', '--deep']), /--dir needs a value/);
    assert.throws(() => parseArgs(['verify', '--dir', '-x']), /--dir needs a value/);
    assert.throws(() => parseArgs(['verify', '--dir']), /--dir needs a value/);
    assert.throws(() => parseArgs(['verify', '--dir', 'a', '--dir', 'b']), /--dir is given twice/);
    assert.throws(() => parseArgs(['push', '--dry-run', '--dry-run']), /--dry-run is given twice/);
    assert.deepEqual(parseArgs(['pull', '--include', 'a', '--include', 'b']).values.include, ['a', 'b']);
    assert.equal(parseArgs(['nonsense', '--anything']).command, 'nonsense');
    const before = parseArgs(['verify', '--bucket', 'dino-content-backup', '--deep', '--dir', 'd']);
    const after = parseArgs(['verify', '--dir', 'd', '--deep', '--bucket', 'dino-content-backup']);
    for (const o of [before, after]) assert.deepEqual([o.values.bucket, o.values.dir, o.flags.has('deep')], ['dino-content-backup', 'd', true]);
    assert.equal(parseArgs(['pull', '--from-bucket', '--bucket', 'dino-content-backup', '--dir', 'd']).values.bucket, 'dino-content-backup');
});

test('the command line exits 1 on a refused option before the package check or any work; an unknown command prints the usage', () => {
    const script = join(import.meta.dirname, 'content.mjs');
    const run = (args) => { try { execFileSync(process.execPath, [script, ...args], { stdio: 'pipe' }); return { code: 0, err: '' }; } catch (e) { return { code: e.status, err: String(e.stderr) }; } };
    for (const [args, message] of [[['pull', '--dir', 'x', '--bucket', 'dino-content-backup'], /pull: --bucket cannot be used without --from-bucket/], [['backup', '--bucket', 'dino-content-backup'], /backup does not take --bucket/], [['bundle', '--dry-run', '--bucket=x'], /bundle does not take --bucket/], [['pull', '--dir', 'x', '--dry-run'], /pull does not take --dry-run/]]) {
        const result = run(args);
        assert.equal(result.code, 1, args.join(' '));
        assert.match(result.err, message, args.join(' '));
    }
    const unknown = run(['nonsense']);
    assert.equal(unknown.code, 1);
    assert.match(unknown.err, /^usage: content\.mjs import/);
});

test('the backup token becomes the S3 pair (id from the verify answer, secret = SHA-256 of the token) and is never in an error or a request address', async () => {
    const token = 'tok-SECRET-value-1234';
    const urls = [];
    const answer = (status, id) => async (url, init) => {
        urls.push({ url, auth: init.headers.Authorization });
        return { ok: status === 200, json: async () => ({ success: status === 200, result: status === 200 ? { id, status: 'active' } : null }) };
    };
    const env = { DINO_CONTENT_BACKUP_TOKEN: token, DINO_CONTENT_R2_ACCOUNT_ID: 'acct1', DINO_CONTENT_SECRETS_FILE: join(root, 'no-such-secrets.env') };
    const pair = await backupCredentials(env, answer(200, 'token-id-1'));
    assert.deepEqual(pair, { accessKeyId: 'token-id-1', secretAccessKey: createHash('sha256').update(token).digest('hex'), accountId: 'acct1' });
    assert.ok(urls[0].url.endsWith('/accounts/acct1/tokens/verify') && urls[0].auth === `Bearer ${token}`);
    urls.length = 0;
    await assert.rejects(backupCredentials(env, answer(403)), (error) => !error.message.includes(token) && /not an active Cloudflare token/.test(error.message));
    assert.deepEqual(urls.map((u) => u.url.replace(/^.*\/v4/, '')), ['/accounts/acct1/tokens/verify', '/user/tokens/verify']);
    assert.ok(urls.every((u) => !u.url.includes(token)));
    await assert.rejects(verifiedTokenId(token, 'acct1', async () => { throw new Error(`down ${token}`); }), (error) => !error.message.includes(token));
    await assert.rejects(backupCredentials({ ...env, DINO_CONTENT_BACKUP_TOKEN: '' }, answer(200, 'x')), /DINO_CONTENT_BACKUP_TOKEN is not set/);
});

// ---- the bundle ----

test('bundle: one verified bundle of every ref goes in under its fingerprint with an entry; it holds the commit', async () => {
    const { remote, commit } = makeRemote();
    const bucket = fakeBucket();
    const temps = bundleTemps();
    const outcome = await storeBundle(bucket, { repoUrl: remote, commit });
    assert.equal(outcome.made, true);
    const entry = parseBundleEntry(bucket.objects.get(bundleEntryKey(commit)).toString('utf8'));
    const body = bucket.objects.get(keyOf(entry.sha256));
    assert.deepEqual([entry.commit, entry.size, sha256Hex(body)], [commit, body.length, entry.sha256]);
    assert.equal(entry.textIndex, (await publishText(null, remote, commit, { dryRun: true })).textIndex);
    assert.ok(bucket.calls.put.every((call) => call.ifNoneMatch === '*'));
    const file = join(root, 'restored.bundle');
    writeFileSync(file, body);
    const restored = fresh('restored');
    git(root, 'clone', '-q', file, restored);
    assert.equal(git(restored, 'rev-parse', 'HEAD'), commit);
    assert.deepEqual(bundleTemps(), temps, 'the temporary folder is removed');
});

test('bundle: an entry already there is left alone before any bundle is made (no second, different bundle under sha256/)', async () => {
    const { remote, commit } = makeRemote();
    const bucket = fakeBucket();
    await storeBundle(bucket, { repoUrl: remote, commit });
    const puts = bucket.calls.put.length;
    const objects = bucket.objects.size;
    const second = await captured(() => storeBundle(bucket, { repoUrl: join(root, 'no-such-remote'), commit }));
    assert.equal(second.error, null);
    assert.deepEqual([second.result.made, bucket.calls.put.length, bucket.objects.size], [false, puts, objects]);
    assert.match(second.out, /already in the bucket: no bundle made/);
});

test('bundle: an entry that appears meanwhile is left alone; a dry run makes and verifies the bundle and touches no bucket', async () => {
    const { remote, commit } = makeRemote();
    const racing = fakeBucket();
    racing.head = async () => null;
    racing.objects.set(bundleEntryKey(commit), bytes('{"someone":"else"}'));
    const raced = await captured(() => storeBundle(racing, { repoUrl: remote, commit }));
    assert.match(raced.out, /appeared meanwhile and was left alone/);
    assert.equal(racing.objects.get(bundleEntryKey(commit)).toString(), '{"someone":"else"}');
    const dry = await captured(() => storeBundle(null, { repoUrl: remote, commit, dryRun: true }));
    assert.equal(dry.error, null);
    assert.match(dry.out, /dry run: bundle of the private repo: \d+ bytes, fingerprint [0-9a-f]{64}/);
});

test('bundle: a shallow clone and a commit that is not in the repo are refused, nothing is stored, the temporary folder is gone', async () => {
    const { remote, commit, first } = makeRemote();
    const shallow = fresh('shallow');
    git(root, 'clone', '-q', '--depth', '1', `file:///${remote.replace(/\\/g, '/')}`, shallow);
    assert.throws(() => assertBundleable(shallow, commit), /shallow/);
    const bucket = fakeBucket();
    const temps = bundleTemps();
    await assert.rejects(storeBundle(bucket, { repoUrl: remote, commit: 'a'.repeat(40) }), /is not in the private repo/);
    await assert.rejects(storeBundle(bucket, { repoUrl: remote, commit: 'not-a-commit' }), /40-character/);
    assert.equal(bucket.objects.size, 0);
    assert.deepEqual(bundleTemps(), temps);
    assert.ok(first.length === 40);
});

test('bundle command: --commit with no lock file works; with a lock it takes the commit and the text index from it', async () => {
    const { remote, commit } = makeRemote();
    const bucket = fakeBucket();
    const missingLock = join(root, 'absent.lock');
    await captured(() => runBundle({ flags: new Set(), values: { commit, lock: missingLock, 'repo-url': remote } }, { client: bucket }));
    assert.ok(bucket.objects.has(bundleEntryKey(commit)));
    const other = makeRemote();
    const textIndex = (await publishText(null, other.remote, other.commit, { dryRun: true })).textIndex;
    const lock = join(root, `lock-${++counter}`);
    writeFileSync(lock, `${other.commit}\n${textIndex}\n`);
    const second = fakeBucket();
    await captured(() => runBundle({ flags: new Set(), values: { lock, 'repo-url': other.remote } }, { client: second }));
    assert.equal(parseBundleEntry(second.objects.get(bundleEntryKey(other.commit)).toString('utf8')).textIndex, textIndex);
});

// ---- push and the bundle ----

/** A private repo with one book, a pulled folder of it and a lock file naming its commit, as the push tests of part B do. */
async function pulledStore() {
    const { remote, work, commit } = makeRemote();
    const photo = bytes('picture one');
    writeFileSync(join(work, 'b1', 'files.json'), buildFilesList([{ path: 'pictures/p1.jpg', sha256: sha256Hex(photo), size: photo.length }]));
    git(work, 'commit', '-q', '-am', 'list');
    git(work, 'push', '-q', remote, 'HEAD:main');
    const head = git(work, 'rev-parse', 'HEAD');
    const bucket = fakeBucket(new Map([[keyOf(sha256Hex(photo)), photo]]), { failPut: (_key, body) => failBundles.on && body[0] === BUNDLE_FIRST_BYTE });
    const dir = fresh('target');
    await runPull({ command: 'pull', flags: new Set(), values: { dir, 'repo-url': remote, commit: head } }, { client: bucket, cacheDir: fresh('cache') }, quiet);
    const lock = join(root, `content-${++counter}.lock`);
    writeFileSync(lock, `${head}\n`);
    writeFileSync(join(dir, 'b1', 'story.json'), '{"title":"three"}\n');
    const options = { command: 'push', flags: new Set(), values: { dir, 'repo-url': remote, lock, branch: 'content/part-e' } };
    return { bucket, options, lock, head, commit };
}
const failBundles = { on: false };

test('push stores the bundle before it writes content.lock; a failed bundle leaves the lock alone and says how to finish, and the same push finishes it', async () => {
    const { bucket, options, lock, head } = await pulledStore();
    failBundles.on = true;
    const failed = await captured(() => runPush(options, { client: bucket, openPr: () => 'https://example.invalid/pr/1' }, quiet));
    assert.match(failed.error.message, /was NOT changed/);
    assert.match(failed.error.message, /same push again/);
    assert.match(failed.error.message, /content\.mjs bundle --commit [0-9a-f]{40} and then .*publish-text --commit/);
    assert.equal(readFileSync(lock, 'utf8').trim(), head);
    failBundles.on = false;
    const done = await runPush(options, { client: bucket, openPr: () => 'https://example.invalid/pr/1' }, quiet);
    assert.equal(done.pushed, true);
    assert.equal(parseLock(readFileSync(lock, 'utf8')), done.commit);
    const entry = parseBundleEntry(bucket.objects.get(bundleEntryKey(done.commit)).toString('utf8'));
    assert.equal(entry.commit, done.commit);
    assert.ok(bucket.objects.has(keyOf(entry.sha256)));
});

test('push --dry-run makes no bundle', async () => {
    const { bucket, options } = await pulledStore();
    await runPush({ ...options, flags: new Set(['dry-run']) }, { client: bucket }, quiet);
    assert.equal(bucket.calls.put.length, 0);
});

// ---- the weekly backup ----

const COMMIT = 'c'.repeat(40);

/** The source objects of a small store: three files, a bundle and the bundle's entry for COMMIT. Returns the map and the keys. */
function sourceObjects(commit = COMMIT, { withEntry = true } = {}) {
    const map = new Map();
    const keys = ['one', 'two', 'three'].map((text) => {
        const body = bytes(`file ${text}`);
        map.set(keyOf(sha256Hex(body)), body);
        return keyOf(sha256Hex(body));
    });
    const bundle = bytes('# v2 git bundle\nfake bundle bytes');
    map.set(keyOf(sha256Hex(bundle)), bundle);
    if (withEntry) map.set(bundleEntryKey(commit), bytes(buildBundleEntry({ commit, textIndex: sha256Hex('index'), sha256: sha256Hex(bundle), size: bundle.length })));
    return { map, keys, bundleKey: keyOf(sha256Hex(bundle)) };
}

function backupRun({ source, backup, commit = COMMIT, flags = [], summary } = {}) {
    const lock = join(root, `backup-${++counter}.lock`);
    writeFileSync(lock, `${commit}\n`);
    const options = { command: 'backup', flags: new Set(flags), values: { lock, ...(summary ? { summary } : {}) } };
    return captured(() => runBackup(options, { source, backup, sleep: noSleep }, quiet));
}

test('backup copies only what the backup lacks, with If-None-Match, then both counts agree and the summary names them', async () => {
    const { map, keys } = sourceObjects();
    const source = fakeBucket(map);
    const backup = fakeBucket(new Map([[keys[0], map.get(keys[0])]]));
    const summary = join(root, 'summary.md');
    const run = await backupRun({ source, backup, summary });
    assert.equal(run.error, null, run.err);
    assert.deepEqual(backup.calls.put.map((call) => call.key).sort(), [...map.keys()].filter((key) => key !== keys[0]).sort());
    assert.ok(backup.calls.put.every((call) => call.ifNoneMatch === '*'));
    assert.deepEqual([...backup.objects.keys()].sort(), [...map.keys()].sort());
    assert.deepEqual(run.result, { source: map.size, backup: map.size, copied: map.size - 1 });
    assert.match(readFileSync(summary, 'utf8'), new RegExp(`dino-content-backup \\| ${map.size} objects`));
    assert.equal(source.calls.put.length, 0, 'the source is never written');
});

test('backup: bytes that do not match their key are not copied; the others are, and the run fails naming the key', async () => {
    const { map, keys } = sourceObjects();
    map.set(keys[1], bytes('tampered bytes'));
    const source = fakeBucket(map);
    const backup = fakeBucket();
    const run = await backupRun({ source, backup });
    assert.match(run.error.message, /problems/);
    assert.match(run.err, new RegExp(`PROBLEM ${keys[1]}: the bytes do not hash to the key`));
    assert.ok(!backup.objects.has(keys[1]));
    assert.ok(backup.objects.has(keys[0]) && backup.objects.has(keys[2]));
});

test('backup: one object that cannot be read does not stop the others; the run still fails and names it', async () => {
    const { map, keys } = sourceObjects();
    const source = fakeBucket(map, { failGet: new Set([keys[2]]) });
    const backup = fakeBucket();
    const run = await backupRun({ source, backup });
    assert.match(run.err, new RegExp(`PROBLEM ${keys[2]}: .*download failed`));
    assert.ok(run.error);
    assert.deepEqual([...backup.objects.keys()].filter((key) => key !== keys[2]).sort(), [...map.keys()].filter((key) => key !== keys[2]).sort());
});

test('backup: a count difference, a size difference, an empty source and a missing bundle entry all fail', async () => {
    const { map, keys } = sourceObjects();
    const extra = fakeBucket(new Map([...map, [keyOf(sha256Hex(bytes('only in backup'))), bytes('only in backup')]]));
    const counts = await backupRun({ source: fakeBucket(map), backup: extra });
    assert.match(counts.err, /the object counts differ: source 5, backup 6/);
    assert.ok(counts.error);
    assert.match(compareLists(new Map([['k', 3]]), new Map([['k', 4]])).join('|'), /k has 4 bytes in the backup, 3 in the source/);
    const empty = await backupRun({ source: fakeBucket(), backup: fakeBucket() });
    assert.match(empty.error.message, /lists 0 objects/);
    const noEntry = await backupRun({ source: fakeBucket(map), backup: fakeBucket(), commit: 'd'.repeat(40) });
    assert.match(noEntry.err, new RegExp(`the backup has no ${bundleEntryKey('d'.repeat(40))}`));
    const noBundle = sourceObjects(COMMIT);
    noBundle.map.delete(noBundle.bundleKey);
    const orphan = await backupRun({ source: fakeBucket(noBundle.map), backup: fakeBucket() });
    assert.match(orphan.err, /does not hold the bundle/);
    assert.ok(keys.length === 3);
});

test('backup --dry-run lists and copies nothing; the backup never deletes (the fake has no delete)', async () => {
    const { map } = sourceObjects();
    const backup = fakeBucket();
    const run = await backupRun({ source: fakeBucket(map), backup, flags: ['dry-run'] });
    assert.equal(run.error, null);
    assert.match(run.out, /dry run: source 5 objects, backup 0, 5 to copy/);
    assert.equal(backup.calls.put.length, 0);
    assert.equal(typeof backup.delete, 'undefined');
});

test('copyMissing reports a failing object and counts the rest', async () => {
    const good = bytes('good');
    const goodKey = keyOf(sha256Hex(good));
    const source = fakeBucket(new Map([[goodKey, good]]));
    const out = await copyMissing(source, fakeBucket(), [[goodKey, good.length], [keyOf(sha256Hex(bytes('absent'))), 6]], { write: quiet, sleep: noSleep });
    assert.equal(out.copied, 1);
    assert.equal(out.failures.length, 1);
    assert.match(out.failures[0], /^sha256\//);
});
