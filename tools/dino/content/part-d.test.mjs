// Slice 675 part D (D-prep): the secrets-file fallback and `show`. Fakes and temp folders only: never the real bucket, never the real secrets file.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { after, test } from 'node:test';

import { EXIT_NOT_IN_BASE, NotInBaseError, runShow } from './show.mjs';
import { EnvName, buildFilesList, keyOf, sha256Hex } from './layout.mjs';
import { writeLock } from './lock.mjs';
import { credentialsFromEnv, parseSecretsFile, withSecretsFile } from './store.mjs';
import { publishText } from './textindex.mjs';

Object.assign(process.env, {
    GIT_AUTHOR_NAME: 'test', GIT_AUTHOR_EMAIL: 'test@example.invalid', GIT_COMMITTER_NAME: 'test', GIT_COMMITTER_EMAIL: 'test@example.invalid',
});

const root = mkdtempSync(join(tmpdir(), 's675d-'));
after(() => rmSync(root, { recursive: true, force: true }));
let counter = 0;
const fresh = (name) => join(root, `${name}-${++counter}`);
const quiet = () => {};
const noSleep = async () => {};
const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
const contentTool = join(dirname(fileURLToPath(import.meta.url)), 'content.mjs');

// ---- the secrets file ----

const SECRETS = [
    '# a comment',
    'OTHER_SECRET=must-never-be-kept',
    `${EnvName.AccountId}=acc`,
    `export ${EnvName.AccessKeyId}="wk"`,
    `${EnvName.SecretAccessKey}='ws'`,
    `${EnvName.ReadAccessKeyId}=rk`,
    `${EnvName.ReadSecretAccessKey}=rs   `,
    'broken line',
].join('\r\n');

function secretsFile(text) {
    const file = fresh('secrets') + '.env';
    writeFileSync(file, text);
    return file;
}

test('the secrets file gives only the five content names, unquoted, and keeps nothing else', () => {
    assert.deepEqual(parseSecretsFile(SECRETS), {
        [EnvName.AccountId]: 'acc',
        [EnvName.AccessKeyId]: 'wk',
        [EnvName.SecretAccessKey]: 'ws',
        [EnvName.ReadAccessKeyId]: 'rk',
        [EnvName.ReadSecretAccessKey]: 'rs',
    });
});

test('a pair with any name in the environment is never completed from the file; the account id may come from it', () => {
    const file = secretsFile(SECRETS);
    const merged = withSecretsFile({ DINO_CONTENT_SECRETS_FILE: file, [EnvName.AccessKeyId]: 'from-env', [EnvName.SecretAccessKey]: '' });
    assert.equal(merged[EnvName.AccessKeyId], 'from-env');
    assert.ok(!merged[EnvName.SecretAccessKey]);
    assert.equal(merged[EnvName.AccountId], 'acc');
    assert.equal(merged.OTHER_SECRET, undefined);
    assert.throws(() => credentialsFromEnv(merged), (error) => /DINO_CONTENT_R2_SECRET_ACCESS_KEY/.test(error.message) && !/\bws\b|\bwk\b/.test(error.message));
});

test('an untouched write pair comes from the file whole', () => {
    const file = secretsFile(SECRETS);
    assert.deepEqual(credentialsFromEnv(withSecretsFile({ DINO_CONTENT_SECRETS_FILE: file })), { accessKeyId: 'wk', secretAccessKey: 'ws', accountId: 'acc' });
});

test('a read-only call prefers the file read pair, then the file write pair, and only when the environment holds no pair', () => {
    const file = secretsFile(SECRETS);
    const readOnly = { readOnly: true };
    const base = { DINO_CONTENT_SECRETS_FILE: file };
    assert.deepEqual(credentialsFromEnv(withSecretsFile(base, readOnly), readOnly), { accessKeyId: 'rk', secretAccessKey: 'rs', accountId: 'acc' });
    const writeOnlyFile = secretsFile([`${EnvName.AccessKeyId}=wk`, `${EnvName.SecretAccessKey}=ws`, `${EnvName.AccountId}=acc`].join('\n'));
    assert.deepEqual(credentialsFromEnv(withSecretsFile({ DINO_CONTENT_SECRETS_FILE: writeOnlyFile }, readOnly), readOnly), { accessKeyId: 'wk', secretAccessKey: 'ws', accountId: 'acc' });
    // an environment write pair alone still serves a read, and the file's read pair does not replace it
    const envWrite = { ...base, [EnvName.AccessKeyId]: 'ew', [EnvName.SecretAccessKey]: 'es', [EnvName.AccountId]: 'eacc' };
    assert.deepEqual(credentialsFromEnv(withSecretsFile(envWrite, readOnly), readOnly), { accessKeyId: 'ew', secretAccessKey: 'es', accountId: 'eacc' });
    // a half-set environment read pair is not completed from the file, nor replaced by the file's write pair
    const halfRead = { ...base, [EnvName.ReadAccessKeyId]: 'er' };
    assert.throws(() => credentialsFromEnv(withSecretsFile(halfRead, readOnly), readOnly), /DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY/);
});

test('a half-set write pair in the environment does not block a read-only call when the file has a whole read pair', () => {
    const file = secretsFile(SECRETS);
    const readOnly = { readOnly: true };
    const halfWrite = { DINO_CONTENT_SECRETS_FILE: file, [EnvName.AccessKeyId]: 'ew' };
    assert.deepEqual(credentialsFromEnv(withSecretsFile(halfWrite, readOnly), readOnly), { accessKeyId: 'rk', secretAccessKey: 'rs', accountId: 'acc' });
    assert.equal(withSecretsFile(halfWrite, readOnly)[EnvName.AccessKeyId], 'ew');
    // a write call still refuses the half pair, and a file with no whole read pair never lends its write pair to complete it
    assert.throws(() => credentialsFromEnv(withSecretsFile(halfWrite), undefined), /DINO_CONTENT_R2_SECRET_ACCESS_KEY/);
    const writeOnlyFile = secretsFile([`${EnvName.AccessKeyId}=wk`, `${EnvName.SecretAccessKey}=ws`, `${EnvName.AccountId}=acc`].join('\n'));
    const merged = withSecretsFile({ ...halfWrite, DINO_CONTENT_SECRETS_FILE: writeOnlyFile }, readOnly);
    assert.ok(!merged[EnvName.SecretAccessKey]);
    assert.throws(() => credentialsFromEnv(merged, readOnly), /missing environment variables/);
});

test('with no secrets file nothing changes (CI): the same env object comes back', () => {
    const env = { DINO_CONTENT_SECRETS_FILE: join(root, 'no-such-file.env'), [EnvName.ReadAccessKeyId]: 'r' };
    assert.equal(withSecretsFile(env), env);
});

test('an unreadable secrets file names the path and never a value', () => {
    const folder = fresh('folder');
    mkdirSync(folder);
    assert.throws(() => withSecretsFile({ DINO_CONTENT_SECRETS_FILE: folder }), (error) => error.message.includes(folder) && !error.message.includes('acc'));
});

test('content.mjs run with the secrets file only (no key in the environment) gets as far as the bucket client, not a missing-variable error', () => {
    const file = secretsFile(SECRETS);
    const env = { ...process.env, DINO_CONTENT_SECRETS_FILE: file };
    for (const name of Object.values(EnvName)) delete env[name];
    const lockDir = fresh('lists');
    mkdirSync(join(lockDir, 'a'), { recursive: true });
    writeFileSync(join(lockDir, 'a', 'files.json'), buildFilesList([{ path: 'x.jpg', sha256: sha256Hex(Buffer.from('x')), size: 1 }]));
    const run = spawnSync(process.execPath, [contentTool, 'verify', '--dir', lockDir], { encoding: 'utf8', env });
    assert.notEqual(run.status, 0);
    assert.doesNotMatch(run.stderr, /missing environment variables/);
    assert.doesNotMatch(run.stderr + run.stdout, /\bwk\b|\bws\b|\brk\b|\brs\b/);
});

// ---- show ----

const BOOK_JSON_ONE = '{\n  "version": 3\n}\n';
const BOOK_JSON_TWO = '{\n  "version": 4\n}\n';

function fakeBucket() {
    const objects = new Map();
    return {
        objects,
        async head(key) { return objects.has(key) ? { size: objects.get(key).length } : null; },
        async put(key, body) { if (objects.has(key)) return 'exists'; objects.set(key, body); return 'created'; },
        async *list(prefix) { for (const [key, body] of objects) if (key.startsWith(prefix)) yield { key, size: body.length }; },
        async get(key) { if (!objects.has(key)) throw new Error(`NoSuchKey ${key}`); return objects.get(key); },
    };
}

async function commitBook(work, bucket, bookJson) {
    mkdirSync(join(work, 'a'), { recursive: true });
    writeFileSync(join(work, '.gitignore'), '*\n!*/\n!*.json\n!*.md\n!.gitignore\n');
    writeFileSync(join(work, 'a', 'book.json'), bookJson);
    writeFileSync(join(work, 'a', 'files.json'), buildFilesList([]));
    git(work, 'add', '-A');
    git(work, 'commit', '-q', '-m', 'book');
    return git(work, 'rev-parse', 'HEAD');
}

async function showSetup() {
    const bucket = fakeBucket();
    const work = fresh('work');
    mkdirSync(work);
    git(root, 'init', '-q', '-b', 'main', work);
    const repo = fresh('public');
    mkdirSync(repo);
    git(root, 'init', '-q', '-b', 'main', repo);
    const lock = join(repo, 'content.lock');
    writeFileSync(join(repo, 'README.md'), 'x\n');
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'no lock');
    const refs = { none: git(repo, 'rev-parse', 'HEAD') };
    const one = await commitBook(work, bucket, BOOK_JSON_ONE);
    writeLock(lock, one, (await publishText(bucket, work, one, { write: quiet })).textIndex);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'lock one');
    refs.base = git(repo, 'rev-parse', 'HEAD');
    const two = await commitBook(work, bucket, BOOK_JSON_TWO);
    writeLock(lock, two, (await publishText(bucket, work, two, { write: quiet })).textIndex);
    git(repo, 'add', '-A');
    git(repo, 'commit', '-q', '-m', 'lock two');
    return { bucket, repo, refs };
}

const showRun = async (s, base, path) => {
    const chunks = [];
    await runShow({ command: 'show', flags: new Set(), values: { base, path } }, { client: s.bucket, cwd: s.repo, out: (data) => chunks.push(data), sleep: noSleep });
    return Buffer.concat(chunks).toString('utf8');
};

test('show prints book.json as the content at the base ref had it, not the head', async () => {
    const s = await showSetup();
    assert.equal(await showRun(s, s.refs.base, 'a/book.json'), BOOK_JSON_ONE);
    assert.equal(await showRun(s, 'HEAD', 'a/book.json'), BOOK_JSON_TWO);
});

test('show: a book the base commit does not have is exit 4; a base without a usable lock is exit 3; an unsafe path is refused', async () => {
    const s = await showSetup();
    await assert.rejects(showRun(s, s.refs.base, 'new-book/book.json'), (error) => error instanceof NotInBaseError && error.exitCode === EXIT_NOT_IN_BASE);
    await assert.rejects(showRun(s, s.refs.none, 'a/book.json'), (error) => error.exitCode === 3);
    await assert.rejects(showRun(s, s.refs.base, '../a/book.json'));
    await assert.rejects(runShow({ command: 'show', flags: new Set(), values: {} }), /needs --base/);
});

test('show reads the bucket object by its fingerprint only (one index, one file)', async () => {
    const s = await showSetup();
    const reads = [];
    const original = s.bucket.get;
    s.bucket.get = async (key) => { reads.push(key); return original(key); };
    await showRun(s, s.refs.base, 'a/book.json');
    assert.equal(reads.length, 2);
    assert.ok(reads.includes(keyOf(sha256Hex(Buffer.from(BOOK_JSON_ONE)))));
});
