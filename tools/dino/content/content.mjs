#!/usr/bin/env node
/**
 * Slice 675 part A: the private Dino content store.
 *
 *   node tools/dino/content/content.mjs import --from-ref <ref> [--from-ref <ref2>] [--book <stem>]...
 *        [--dry-run [--out <folder>]] [--repo-dir <clone of elinsoft-ltd/dino-content>] [--no-fetch]
 *   node tools/dino/content/content.mjs verify [--deep] --dir <folder holding <book>/files.json>
 *   node tools/dino/content/content.mjs pull --dir <folder> [--include <glob>]...   (part B: see pull.mjs)
 *   node tools/dino/content/content.mjs push --dir <pulled folder> [--no-pr] [--dry-run]   (part B: see push.mjs)
 *
 * `import` takes the tracked `content/dino` tree of this repo at a ref into the store: every binary file is uploaded
 * under its SHA-256 (one already in the bucket is never uploaded again, an LFS pointer is refused), each book gets a
 * `files.json`, and text plus lists are committed on a branch of the private repo and pushed.
 * `--dry-run` hashes everything and writes the text tree and the lists into `--out`; it uploads and pushes nothing.
 * `verify` checks every listed fingerprint is in the bucket with the listed size; `--deep` also hashes the bytes.
 *
 * Credentials come from the environment (DINO_CONTENT_R2_ACCESS_KEY_ID, DINO_CONTENT_R2_SECRET_ACCESS_KEY,
 * DINO_CONTENT_R2_ACCOUNT_ID); a name missing there is read from the secrets store file on this PC (DINO_CONTENT_SECRETS_FILE, default
 * D:/secrets/dinoreader/secrets.env, only when it exists, only these names, never printed; Slice 675 part D). `pull`, `verify` and `changed` fall back to the read-only pair (DINO_CONTENT_R2_READ_ACCESS_KEY_ID,
 * DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY, same account id). Exit 1 on any problem; `changed` exits 3 when its base has no usable lock.
 *
 * Part C: `pull --from-bucket` (CI, no git access), `publish-text`, `changed --base <ref>`: see the usage text below.
 */

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

import {
    booksOf, buildBookLists, collectTree, summarise, uploadBinaries, verifyLists, writeStoreTree,
} from './importer.mjs';
import { FILES_LIST_NAME, PRIVATE_REPO, parseFilesList } from './layout.mjs';
import { fetchLfs, gitCommonDir, listTree, readEntry, resolveCommit } from './source.mjs';
import { runChanged } from './changed.mjs';
import { runPullFromBucket } from './frombucket.mjs';
import { runPublishText } from './publishtext.mjs';
import { runShow } from './show.mjs';
import { runPull } from './pull.mjs';
import { runPush } from './push.mjs';
import { gitOut, gitSucceeds, isSameFolder, normalizeFolderPath, repoNameOfUrl } from './repo.mjs';
import { createR2Client } from './store.mjs';

const DEFAULT_DRY_RUN_OUT = 'tmp/dino-content-dry-run';
const BRANCH_PREFIX = 'import/';
const MAX_DIRTY_SHOWN = 5;
const REPEATABLE = new Set(['from-ref', 'book', 'include']);
const FLAGS = new Set(['dry-run', 'deep', 'no-fetch', 'overwrite', 'no-pr', 'from-bucket', 'books']);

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

export { isSameFolder, normalizeFolderPath, repoNameOfUrl };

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
    const result = await verifyLists(await createR2Client(process.env, undefined, { readOnly: true }), lists, { deep: options.flags.has('deep') });
    console.log(`${lists.size} books, ${result.listed} fingerprints listed, ${result.inBucket} in the bucket, ${result.unlisted} in the bucket and not listed`);
    for (const problem of result.problems) console.error(`PROBLEM ${problem}`);
    if (result.problems.length > 0) throw new Error(`${result.problems.length} problems`);
    console.log(options.flags.has('deep') ? 'verify --deep: every listed fingerprint is in the bucket and its bytes hash to it' : 'verify: every listed fingerprint is in the bucket with the listed size');
}

export const USAGE = `usage: content.mjs import --from-ref <ref> [--from-ref <ref2>] [--book <stem>]... (--dry-run [--out <folder>] | --repo-dir <clean clone of ${PRIVATE_REPO}>) [--no-fetch]
       content.mjs verify [--deep] --dir <folder holding <book>/files.json>
       content.mjs pull --dir <folder> [--include <glob>]... [--book <stem>]... [--commit <sha>] [--lock <file>] [--overwrite]
       content.mjs pull --from-bucket --dir <folder> [--include <glob>]... [--book <stem>]... [--lock <file>] [--overwrite]
       content.mjs push --dir <pulled folder> [--branch <name>] [--title <text>] [--lock <file>] [--no-pr] [--dry-run]
       content.mjs publish-text [--commit <sha>] [--dir <clone>] [--lock <file>] [--dry-run]
       content.mjs changed --base <ref> [--lock <file>] [--books]
       content.mjs show --base <ref> --path <book>/<file>
pull: clones the private repo into an empty (or an already pulled, clean) folder at the commit in content.lock, then places every
listed binary beside the text from the machine cache or the bucket; --include globs are <book>/<path> (all text always comes).
It refuses a folder that holds tracked files of another repo (the content/dino of an old branch) and never deletes a file.
An --include that matches only text files is fine (they always come); one that matches nothing at all is refused.
push: hashes the binaries, uploads new fingerprints, rewrites files.json, pushes a branch of the private repo with a pull
request and writes the new commit to content.lock; it refuses when a listed file is missing on disk. It also stores the commit's
text files and their text index in the bucket first, and content.lock gets a second line: the text index's fingerprint.
pull --from-bucket: no clone, no git access to the private repo (CI): reads the text index named on line 2 of content.lock from the
bucket (read-only key), writes every text file, places the binaries matching --include/--book and a Git LFS pointer file for every
other listed binary. The folder must be empty or an earlier --from-bucket folder and not tracked by the repo around it.
publish-text: stores the text and text index of a commit already in the private repo (default: the commit in content.lock), then
writes both lines of content.lock. Run by the coordinator on the real store; --dry-run prints the index fingerprint only.
changed: prints "<added|changed|deleted><TAB>content/dino/<book>/<path>" between the lock at <ref> and the lock on disk (--books:
only the book folders). Exit 3 when <ref> has no content.lock or only one line: treat everything as changed.
show: prints one text file (a book.json) of the content that content.lock names at <ref>, read from the bucket with the read-only key (a job
with no clone of the private repo). Exit 3: <ref> has no lock with a text index; exit 4: the commit has no such file (a new book).
several --from-ref values: each ref gets its own branch import/<ref>-<commit>, created from the private repo's default branch
(an orphan when the repo is empty), never on top of the previous ref's branch; the branches are pushed, not merged.
a re-run of the same ref reuses its branch: nothing to commit is success and the push still runs.`;

async function main(argv) {
    if (argv.length === 0 || ['--help', '-h', 'help'].includes(argv[0])) return console.log(USAGE);
    const options = parseArgs(argv);
    if (options.command === 'import') await runImport(options);
    else if (options.command === 'verify') await runVerify(options);
    else if (options.command === 'pull') await (options.flags.has('from-bucket') ? runPullFromBucket : runPull)(options, {}, undefined);
    else if (options.command === 'push') await runPush(options, {}, undefined);
    else if (options.command === 'publish-text') await runPublishText(options, {}, undefined);
    else if (options.command === 'changed') await runChanged(options);
    else if (options.command === 'show') await runShow(options);
    else throw new Error(USAGE);
}

function isEntryScript() {
    return process.argv[1] && resolve(process.argv[1]) === resolve(fileURLToPath(import.meta.url));
}

if (isEntryScript()) {
    main(process.argv.slice(2)).catch((error) => {
        console.error(error.message);
        process.exitCode = error.exitCode ?? 1;
    });
}
