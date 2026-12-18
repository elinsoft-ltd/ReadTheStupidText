#!/usr/bin/env node
/**
 * Slice 675 part A: the private Dino content store.
 *
 *   node tools/dino/content/content.mjs import --from-ref <ref> [--from-ref <ref2>] [--book <stem>]...
 *        [--dry-run [--out <folder>]] [--repo-dir <clone of elinsoft-ltd/dino-content>] [--no-fetch]
 *   node tools/dino/content/content.mjs verify [--deep] --dir <folder holding <book>/files.json>
 *
 * `import` takes the tracked `content/dino` tree of this repo at a ref into the store: every binary file is uploaded
 * under its SHA-256 (one already in the bucket is never uploaded again, an LFS pointer is refused), each book gets a
 * `files.json`, and text plus lists are committed on a branch of the private repo and pushed.
 * `--dry-run` hashes everything and writes the text tree and the lists into `--out`; it uploads and pushes nothing.
 * `verify` checks every listed fingerprint is in the bucket with the listed size; `--deep` also hashes the bytes.
 *
 * Credentials come only from the environment (DINO_CONTENT_R2_ACCESS_KEY_ID, DINO_CONTENT_R2_SECRET_ACCESS_KEY,
 * DINO_CONTENT_R2_ACCOUNT_ID). Exit 1 on any problem.
 */

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync, realpathSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

import {
    booksOf, buildBookLists, collectTree, summarise, uploadBinaries, verifyLists, writeStoreTree,
} from './importer.mjs';
import { FILES_LIST_NAME, PRIVATE_REPO, parseFilesList } from './layout.mjs';
import { fetchLfs, gitCommonDir, listTree, readEntry, resolveCommit } from './source.mjs';
import { createR2Client } from './store.mjs';

const DEFAULT_DRY_RUN_OUT = 'tmp/dino-content-dry-run';
const BRANCH_PREFIX = 'import/';
const MAX_DIRTY_SHOWN = 5;
const REPEATABLE = new Set(['from-ref', 'book']);
const FLAGS = new Set(['dry-run', 'deep', 'no-fetch']);

export function parseArgs(argv) {
    const [command, ...rest] = argv;
    const options = { command, flags: new Set(), values: {} };
    for (let i = 0; i < rest.length; i++) {
        if (!rest[i].startsWith('--')) throw new Error(`unexpected argument: ${rest[i]}`);
        const name = rest[i].slice(2);
        if (FLAGS.has(name)) options.flags.add(name);
        else if (REPEATABLE.has(name)) (options.values[name] ??= []).push(takeValue(rest, ++i, name));
        else options.values[name] = takeValue(rest, ++i, name);
    }
    return options;
}

function takeValue(args, index, name) {
    if (index >= args.length) throw new Error(`--${name} needs a value`);
    return args[index];
}

function git(cwd, args) {
    return execFileSync('git', args, { cwd, stdio: ['ignore', 'inherit', 'inherit'] });
}

function branchNameOf(ref, commit) {
    return `${BRANCH_PREFIX}${ref.replace(/[^A-Za-z0-9._-]+/g, '-')}-${commit.slice(0, 8)}`;
}

function describe(summary, label) {
    console.log(`${label}: ${summary.files} files in ${summary.books} books; ${summary.textFiles} text (${summary.textBytes} bytes), ${summary.binaryFiles} binary (${summary.binaryBytes} bytes, ${summary.distinctFingerprints} distinct fingerprints)`);
}

async function importRef(ref, options, client) {
    const cwd = process.cwd();
    const books = options.values.book ?? [];
    const commit = resolveCommit(cwd, ref);
    console.error(`[import] ${ref} is ${commit}`);
    const tree = listTree(cwd, ref, books);
    if (!options.flags.has('no-fetch')) fetchLfs(cwd, ref, books);
    const commonDir = gitCommonDir(cwd);
    const read = (entry) => readEntry(cwd, commonDir, entry);
    const { text, binary } = collectTree(tree, read);
    const lists = buildBookLists(binary, text);
    describe(summarise(text, binary), options.flags.has('dry-run') ? 'dry run' : 'import');
    if (client) await uploadAndReport(client, binary, read, lists);
    return { text, lists, commit, ref };
}

async function uploadAndReport(client, binary, read, lists) {
    const counts = await uploadBinaries(client, binary, read);
    console.log(`uploaded ${counts.uploaded} (${counts.bytesUploaded} bytes), already there ${counts.present}`);
    const result = await verifyLists(client, parsedLists(lists));
    if (result.problems.length > 0) throw new Error(`after the upload:\n${result.problems.join('\n')}`);
    console.log(`checked ${result.listed} listed fingerprints in the bucket`);
}

function parsedLists(lists) {
    return new Map([...lists].map(([book, text]) => [book, parseFilesList(text)]));
}

function gitOut(cwd, args) {
    return execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
}

function gitSucceeds(cwd, args) {
    try {
        gitOut(cwd, args);
        return true;
    } catch {
        return false;
    }
}

/** `owner/repo` of a git remote URL (https, ssh or scp form), lower-cased, or null. */
export function repoNameOfUrl(url) {
    const parts = url.trim().replace(/\.git$/, '').split(/[/:\\]/).filter(Boolean);
    return parts.length >= 2 ? parts.slice(-2).join('/').toLowerCase() : null;
}

/** A folder path in one comparable form: forward slashes, no trailing slash, lower-cased on Windows. */
export function normalizeFolderPath(path, platform = process.platform) {
    const slashed = resolve(path).replace(/\\/g, '/').replace(/(.)\/+$/, '$1');
    return platform === 'win32' ? slashed.toLowerCase() : slashed;
}

/** True when both paths name the same folder (8.3 names, junctions, drive-letter case and slash form all match). */
export function isSameFolder(a, b, platform = process.platform) {
    const canonical = (path) => {
        try {
            return realpathSync.native(path);
        } catch {
            return path;
        }
    };
    return normalizeFolderPath(canonical(a), platform) === normalizeFolderPath(canonical(b), platform);
}

/** The clone must exist, be a clean git work tree and have `origin` = the private repo; throws before anything is written. */
export function assertPrivateRepoDir(repoDir, expectedRepo = PRIVATE_REPO) {
    if (!existsSync(repoDir)) throw new Error(`--repo-dir ${repoDir} does not exist`);
    if (!gitSucceeds(repoDir, ['rev-parse', '--is-inside-work-tree'])) throw new Error(`--repo-dir ${repoDir} is not a git work tree`);
    if (!isSameFolder(gitOut(repoDir, ['rev-parse', '--show-toplevel']), repoDir)) throw new Error(`--repo-dir ${repoDir} is not the top folder of a clone`);
    const origin = gitSucceeds(repoDir, ['remote', 'get-url', 'origin']) ? gitOut(repoDir, ['remote', 'get-url', 'origin']) : '';
    if (repoNameOfUrl(origin) !== expectedRepo.toLowerCase()) throw new Error(`--repo-dir ${repoDir} is not a clone of ${expectedRepo} (origin is "${origin}")`);
    const dirty = gitOut(repoDir, ['status', '--porcelain', '--ignored', '--untracked-files=all']).split('\n').filter(Boolean);
    if (dirty.length > 0) throw new Error(`--repo-dir ${repoDir} holds changes, untracked or ignored files (use a clean clone): ${dirty.slice(0, MAX_DIRTY_SHOWN).join(', ')}${dirty.length > MAX_DIRTY_SHOWN ? ', ...' : ''}`);
}

/** A failed fetch stops the import (before any write): a stale clone must never lead to an unrelated orphan history. */
function fetchOrigin(repoDir) {
    try {
        gitOut(repoDir, ['fetch', 'origin']);
    } catch (error) {
        throw new Error(`git fetch origin failed in ${repoDir}: ${String(error.stderr ?? error.message).trim()}`);
    }
}

/** Switches to the import branch: the existing one (a re-run), else a new one from the default branch, else an orphan. */
function checkoutImportBranch(repoDir, branch) {
    fetchOrigin(repoDir);
    if (gitSucceeds(repoDir, ['rev-parse', '--verify', '-q', `refs/heads/${branch}`])) return git(repoDir, ['checkout', branch]);
    const base = ['origin/HEAD', 'origin/main'].find((name) => gitSucceeds(repoDir, ['rev-parse', '--verify', '-q', `refs/remotes/${name}`]));
    if (base) return git(repoDir, ['checkout', '-b', branch, `refs/remotes/${base}`]);
    const heads = gitOut(repoDir, ['ls-remote', '--heads', 'origin']).split('\n').filter((line) => line && !line.includes(`\trefs/heads/${BRANCH_PREFIX}`));
    if (heads.length > 0) throw new Error(`origin has branches but no origin/HEAD or origin/main in ${repoDir}; run "git remote set-head origin -a"`);
    git(repoDir, ['checkout', '--orphan', branch]);
    gitSucceeds(repoDir, ['rm', '-r', '-f', '-q', '--ignore-unmatch', '--', '.']);
}

function stageStoreTree(repoDir, imported) {
    git(repoDir, ['add', '-f', '--', '.gitignore', '.gitattributes']);
    for (const book of booksOf(imported.text, imported.lists)) git(repoDir, ['add', '-A', '--', book]);
}

/** Writes the store tree into the validated clone, commits it (nothing to commit is fine) and pushes the branch. */
export function storeInRepo(repoDir, imported, expectedRepo = PRIVATE_REPO) {
    assertPrivateRepoDir(repoDir, expectedRepo);
    const branch = branchNameOf(imported.ref, imported.commit);
    checkoutImportBranch(repoDir, branch);
    writeStoreTree(repoDir, imported.text, imported.lists);
    stageStoreTree(repoDir, imported);
    if (gitSucceeds(repoDir, ['diff', '--cached', '--quiet'])) console.log(`nothing to commit on ${branch}`);
    else git(repoDir, ['commit', '-m', `Import content/dino from ${imported.ref} (${imported.commit})`]);
    git(repoDir, ['push', '-u', 'origin', branch]);
    console.log(`pushed ${branch}`);
}

export async function runImport(options) {
    const refs = options.values['from-ref'];
    if (!refs?.length) throw new Error('import needs --from-ref <ref>');
    const dry = options.flags.has('dry-run');
    const outDir = resolve(dry ? (options.values.out ?? DEFAULT_DRY_RUN_OUT) : requireRepoDir(options));
    if (!dry) assertPrivateRepoDir(outDir);
    const client = dry ? null : await createR2Client();
    for (const ref of refs) {
        const imported = await importRef(ref, options, client);
        if (dry) {
            writeStoreTree(outDir, imported.text, imported.lists);
            console.log(`wrote the text tree and lists to ${outDir}`);
        } else storeInRepo(outDir, imported);
    }
}

function requireRepoDir(options) {
    if (!options.values['repo-dir']) throw new Error('import needs --repo-dir <clone of the private repo> (or --dry-run)');
    return options.values['repo-dir'];
}

/** Every book's `files.json` under `dir`; a missing folder, no book or no fingerprint at all is an error (nothing would be checked). */
export function readLists(dir) {
    if (!existsSync(dir)) throw new Error(`verify --dir ${dir} does not exist`);
    const lists = new Map();
    for (const book of readdirSync(dir, { withFileTypes: true }).filter((d) => d.isDirectory() && d.name !== '.git')) {
        const file = join(dir, book.name, FILES_LIST_NAME);
        if (existsSync(file)) lists.set(book.name, parseFilesList(readFileSync(file, 'utf8')));
    }
    if (lists.size === 0) throw new Error(`verify --dir ${dir} holds no <book>/${FILES_LIST_NAME}`);
    if ([...lists.values()].every((entries) => entries.length === 0)) throw new Error(`verify --dir ${dir} lists no fingerprint`);
    return lists;
}

export async function runVerify(options) {
    if (!options.values.dir) throw new Error('verify needs --dir <folder holding <book>/files.json>');
    const lists = readLists(resolve(options.values.dir));
    const result = await verifyLists(await createR2Client(), lists, { deep: options.flags.has('deep') });
    console.log(`${lists.size} books, ${result.listed} fingerprints listed, ${result.inBucket} in the bucket, ${result.unlisted} in the bucket and not listed`);
    for (const problem of result.problems) console.error(`PROBLEM ${problem}`);
    if (result.problems.length > 0) throw new Error(`${result.problems.length} problems`);
    console.log(options.flags.has('deep') ? 'verify --deep: every listed fingerprint is in the bucket and its bytes hash to it' : 'verify: every listed fingerprint is in the bucket with the listed size');
}

export const USAGE = `usage: content.mjs import --from-ref <ref> [--from-ref <ref2>] [--book <stem>]... (--dry-run [--out <folder>] | --repo-dir <clean clone of ${PRIVATE_REPO}>) [--no-fetch]
       content.mjs verify [--deep] --dir <folder holding <book>/files.json>
several --from-ref values: each ref gets its own branch import/<ref>-<commit>, created from the private repo's default branch
(an orphan when the repo is empty), never on top of the previous ref's branch; the branches are pushed, not merged.
a re-run of the same ref reuses its branch: nothing to commit is success and the push still runs.`;

async function main(argv) {
    if (argv.length === 0 || ['--help', '-h', 'help'].includes(argv[0])) return console.log(USAGE);
    const options = parseArgs(argv);
    if (options.command === 'import') await runImport(options);
    else if (options.command === 'verify') await runVerify(options);
    else throw new Error(USAGE);
}

function isEntryScript() {
    return process.argv[1] && resolve(process.argv[1]) === resolve(fileURLToPath(import.meta.url));
}

if (isEntryScript()) {
    main(process.argv.slice(2)).catch((error) => {
        console.error(error.message);
        process.exitCode = 1;
    });
}
