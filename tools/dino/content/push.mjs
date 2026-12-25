/**
 * Slice 675 part B: `content.mjs push`.
 *
 * Takes the changes made in a pulled folder (a clone of the private repo plus its binaries) into the store: every
 * binary file is hashed, new fingerprints are uploaded (an existing one never is), each book's `files.json` is
 * rewritten, the text and lists are committed on a new branch of the private repo, the branch is pushed, a pull request
 * is opened, and the new commit is written to `content.lock`.
 *
 * It refuses to run when a file listed in a `files.json` is missing on disk, so a partial folder (an `--include`
 * pull) can never drop files from a list. To drop a file on purpose, delete the file and its entry in the `files.json`.
 */

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';

import { storeBundle } from './bundle.mjs';
import { createProgress, uploadBinaries, verifyLists } from './importer.mjs';
import { CONTENT_ROOT, FILES_LIST_NAME, PRIVATE_REPO, assertLowerCaseExtension, buildFilesList, groupByBook, isTextPath, parseFilesList, parseLfsPointer, sha256Hex } from './layout.mjs';
import { lockFileOf, writeLock } from './lock.mjs';
import { PRIVATE_REPO_URL, placedOf } from './pull.mjs';
import { PLACED_RECORD, PUSH_RECORD, assertCloneOf, clearRecord, gitOut, gitShow, gitSucceeds, readRecord, unfinishedBranch, writeRecord } from './repo.mjs';
import { assertNotShared } from './shared.mjs';
import { createR2Client } from './store.mjs';
import { closeOlderOfSlice, ensureSliceLine, realGh, resolveSliceId, sliceLine } from './supersede.mjs';
import { publishText } from './textindex.mjs';

const MAX_SHOWN = 5;
/** The binary types the store really holds (the `files.json` lists of the private repo at the pin); any other new type is refused before an upload. */
export const BINARY_EXTENSIONS = new Set(['.m4a', '.jpg']);
const SCRATCH_NAMES = new Set(['batch-state.json', 'thumbs.db', 'desktop.ini']);
const SCRATCH_SUFFIXES = ['.tmp', '.bak', '.wav', '.small.jpg', '.line70.png'];
const SCRATCH_FOLDERS = new Set(['variants']);

/** True for a working file that never belongs in the store: the public `.gitignore` content patterns, a pull's `.tmp` file, OS litter, any dot entry. */
export function isScratchPath(rel) {
    const parts = rel.split('/');
    const name = parts[parts.length - 1].toLowerCase();
    return parts.some((part) => part.startsWith('.')) || parts.slice(0, -1).some((part) => SCRATCH_FOLDERS.has(part))
        || SCRATCH_NAMES.has(name) || SCRATCH_SUFFIXES.some((suffix) => name.endsWith(suffix));
}

function isBookFolder(dir, name) {
    const folder = join(dir, name);
    if (existsSync(join(folder, FILES_LIST_NAME)) || gitOut(dir, ['ls-files', '--', name]) !== '') return true;
    return readdirSync(folder, { withFileTypes: true }).some((entry) => entry.isFile() && isTextPath(entry.name));
}

/**
 * Every file under each book folder of `dir`: `Map<book, [{ rel, file }]>`. A dot folder, a folder that is no book
 * and every scratch file are left out and named in `skipped` (`<book>/<rel>` or `<folder>/`).
 */
export function scanBooks(dir, skipped = []) {
    const books = new Map();
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
        if (!entry.isDirectory() || entry.name.startsWith('.')) continue;
        if (isBookFolder(dir, entry.name)) books.set(entry.name, walk(join(dir, entry.name), '', entry.name, skipped));
        else skipped.push(`${entry.name}/`);
    }
    return books;
}

function walk(folder, relative, book, skipped) {
    const files = [];
    for (const entry of readdirSync(folder, { withFileTypes: true })) {
        const rel = relative ? `${relative}/${entry.name}` : entry.name;
        if (isScratchPath(rel)) skipped.push(`${book}/${rel}`);
        else if (entry.isDirectory()) files.push(...walk(join(folder, entry.name), rel, book, skipped));
        else files.push({ rel, file: join(folder, entry.name) });
    }
    return files;
}

function hasKnownExtension(rel) {
    const dot = rel.lastIndexOf('.');
    return dot >= 0 && BINARY_EXTENSIONS.has(rel.slice(dot));
}

/** Throws, before any hash or upload, naming each new binary file whose type the store does not hold. */
export function assertKnownBinaryTypes(scanned, listed) {
    const unknown = [];
    for (const [book, files] of scanned) {
        for (const { rel } of files) if (!isTextPath(rel) && !hasKnownExtension(rel) && !listed.has(`${book}/${rel}`)) unknown.push(`${book}/${rel}`);
    }
    if (unknown.length > 0) {
        throw new Error(`${unknown.length} files are not a type the store holds (${[...BINARY_EXTENSIONS].join(', ')}), so nothing was uploaded; delete them or move them out of the folder: ${unknown.slice(0, MAX_SHOWN).join(', ')}${unknown.length > MAX_SHOWN ? ', ...' : ''}`);
    }
}

/**
 * Refuses, before any hash or upload, a binary file that a pull placed from an older pin (its placed fingerprint P differs
 * from the current list L), edited or not, and an unlisted file a pull placed (a leftover). A file with no P entry is the
 * user's own and is never refused here.
 */
export function assertNotStale(dir, scanned) {
    const record = readRecord(dir, PLACED_RECORD);
    if (!record) return;
    const stale = [];
    for (const [book, files] of scanned) {
        const listed = new Map(listOf(dir, book).map((entry) => [entry.path, entry.sha256]));
        for (const { rel } of files) {
            const placed = record.placed[`${book}/${rel}`];
            if (!isTextPath(rel) && placed !== undefined && listed.get(rel) !== placed) stale.push(`${book}/${rel}`);
        }
    }
    if (stale.length > 0) {
        throw new Error(`${stale.length} files come from an older pin (or are leftovers a pull no longer lists), so nothing was pushed; run a full pull with the same --dir first: ${stale.slice(0, MAX_SHOWN).join(', ')}${stale.length > MAX_SHOWN ? ', ...' : ''}`);
    }
}

/** Once the lists are rewritten, the files of the pushed books count as placed: their fingerprints are now the list. */
function recordPushed(dir, scanned, binary) {
    const placed = placedOf(dir, 'update');
    for (const path of [...placed.keys()]) if (scanned.has(path.slice(0, path.indexOf('/')))) placed.delete(path);
    for (const entry of binary) placed.set(entry.path.slice(CONTENT_ROOT.length + 1), entry.sha256);
    writeRecord(dir, PLACED_RECORD, { placed: Object.fromEntries(placed) });
}

function listedPaths(dir, scanned) {
    return new Set([...scanned.keys()].flatMap((book) => listOf(dir, book).map((entry) => `${book}/${entry.path}`)));
}

function listOf(dir, book) {
    const file = join(dir, book, FILES_LIST_NAME);
    return existsSync(file) ? parseFilesList(readFileSync(file, 'utf8')) : [];
}

/** Listed files that are not on disk (`<book>/<rest>`); any one stops the push. */
export function missingListed(dir, scanned) {
    const missing = [];
    for (const [book, files] of scanned) {
        const onDisk = new Set(files.map((f) => f.rel));
        for (const entry of listOf(dir, book)) if (!onDisk.has(entry.path)) missing.push(`${book}/${entry.path}`);
    }
    return missing;
}

/**
 * Slice 633 item 19 (b): a book some of whose listed files were never pulled (a pull with --include) and whose files on disk all match the list is not touched by the push, so it
 * is taken out of `scanned` (its list is not rebuilt and the missing files are not asked for). A listed file the pull placed and that is gone now is a deletion: the book stays and
 * `missingListed` refuses it. Returns the names of the books left alone.
 */
export function leaveUnpulledBooks(dir, scanned) {
    const placed = placedOf(dir, 'update');
    const left = [];
    for (const [book, files] of scanned) {
        const listed = listOf(dir, book);
        const onDisk = new Set(files.map((f) => f.rel));
        const absent = listed.filter((entry) => !onDisk.has(entry.path));
        if (absent.length === 0 || absent.some((entry) => placed.get(`${book}/${entry.path}`) !== undefined)) continue;
        if (!binaryMatchesList(files, listed)) continue;
        left.push(book);
    }
    for (const book of left) scanned.delete(book);
    return left;
}

/** True when every binary file on disk is listed with the bytes it has now (nothing new, nothing edited). */
function binaryMatchesList(files, listed) {
    const sha = new Map(listed.map((entry) => [entry.path, entry.sha256]));
    return files.every(({ rel, file }) => isTextPath(rel) || sha.get(rel) === sha256Hex(readFileSync(file)));
}

/** Hashes every binary file: `{ path: 'content/dino/<book>/<rest>', sha256, size, source: { file } }`. */
export function hashBinaries(scanned, write) {
    const all = [...scanned].flatMap(([book, files]) => files.map((f) => ({ ...f, book })));
    const tick = createProgress('hash', all.length, write);
    const binary = [];
    for (const { book, rel, file } of all) {
        assertLowerCaseExtension(`${book}/${rel}`);
        if (!isTextPath(rel)) {
            const bytes = readFileSync(file);
            if (parseLfsPointer(bytes)) throw new Error(`${book}/${rel} is a Git LFS pointer stub, not the file (a pull --from-bucket writes one for every file it did not download): nothing was pushed; pull the whole folder with a normal pull`);
            binary.push({ path: `${CONTENT_ROOT}/${book}/${rel}`, sha256: sha256Hex(bytes), size: bytes.length, source: { file } });
        }
        tick(`${book}/${rel}`);
    }
    return binary;
}

/** `Map<book, files.json text>` for the books whose list differs from the one on disk (a book with no binary and no list is skipped). */
export function changedLists(dir, binary) {
    const changed = new Map();
    for (const [book, entries] of groupByBook(binary)) {
        const text = buildFilesList(entries);
        const file = join(dir, book, FILES_LIST_NAME);
        if (!existsSync(file) || readFileSync(file, 'utf8') !== text) changed.set(book, text);
    }
    return changed;
}

function openPullRequest({ branch, title, body }) {
    const existing = execFileSync('gh', ['pr', 'list', '--repo', PRIVATE_REPO, '--head', branch, '--state', 'open', '--json', 'url', '--jq', '.[0].url // ""'], { encoding: 'utf8' }).trim();
    if (existing) return existing;
    return execFileSync('gh', ['pr', 'create', '--repo', PRIVATE_REPO, '--base', 'main', '--head', branch, '--title', title, '--body', body], { encoding: 'utf8' }).trim();
}

function defaultBranch() {
    return `content/${new Date().toISOString().replace(/[-:]/g, '').replace(/\..*/, '').replace('T', '-')}`;
}

const PROTECTED_BRANCHES = new Set(['main', 'master']);

function assertNotProtected(branch) {
    if (PROTECTED_BRANCHES.has(branch)) throw new Error(`push never pushes ${branch}: use a content/<name> branch and a pull request`);
}

/** Every top folder tracked at HEAD, so a deleted book folder is staged as a deletion too. */
function trackedFolders(dir) {
    const files = gitOut(dir, ['ls-tree', '-r', '--name-only', 'HEAD']);
    return files === '' ? [] : files.split('\n').filter((path) => path.includes('/')).map((path) => path.slice(0, path.indexOf('/')));
}

function stageBooks(dir, books, skipped) {
    for (const book of new Set([...books, ...trackedFolders(dir)])) gitOut(dir, ['add', '-A', '--', book]);
    for (const path of skipped) gitSucceeds(dir, ['reset', '-q', '--', path]);
}

/**
 * Slice 633 item 19 (a, c): the branch the clone is on when it holds commits its remote branch lacks (a merge made by hand, with no pending-push record), else null. A branch never
 * pushed is compared with origin/main. Such a branch is pushed as it is, and a change made on top of it is committed on it, never on a new branch.
 */
function aheadBranch(dir) {
    if (!gitSucceeds(dir, ['symbolic-ref', '-q', 'HEAD'])) return null;
    const branch = gitOut(dir, ['symbolic-ref', '--short', 'HEAD']);
    if (PROTECTED_BRANCHES.has(branch)) return null;
    const base = [`origin/${branch}`, 'origin/main'].find((ref) => gitSucceeds(dir, ['rev-parse', '-q', '--verify', `refs/remotes/${ref}`]));
    return base && Number(gitOut(dir, ['rev-list', '--count', `${base}..HEAD`])) > 0 ? branch : null;
}

/**
 * Commits `books` (and any book folder deleted from the disk) on a new branch of the clone and pushes it. When an earlier
 * push left a branch unfinished (HEAD on a branch other than the lock's commit) it commits on that branch and pushes it
 * again. Returns `{ commit, branch }`; null when nothing changed and nothing was left unfinished.
 */
export function commitAndPush(dir, books, branch, message, { skipped = [] } = {}) {
    const resumed = unfinishedBranch(dir) ?? aheadBranch(dir);
    assertNotProtected(resumed ?? branch);
    stageBooks(dir, books, skipped);
    const staged = !gitSucceeds(dir, ['diff', '--cached', '--quiet']);
    if (!staged && !resumed) return null;
    if (staged && !resumed) gitOut(dir, ['checkout', '-q', '-b', branch]);
    const target = resumed ?? branch;
    writeRecord(dir, PUSH_RECORD, { branch: target });
    if (staged) gitOut(dir, ['commit', '-q', '-m', message]);
    gitShow(dir, ['push', '-u', 'origin', target]);
    return { commit: gitOut(dir, ['rev-parse', 'HEAD']), branch: target };
}

/** `deps.client` and `deps.openPr` are for tests; the real run builds the bucket client and calls `gh pr create`. */
export async function runPush(options, deps = {}, write) {
    if (!options.values.dir) throw new Error('push needs --dir <the pulled folder>');
    if (options.values.slice !== undefined) resolveSliceId(options.values.slice, null); // a malformed --slice is refused before anything is uploaded, committed or pushed
    const dir = resolve(options.values.dir);
    assertNotShared(dir, 'push');
    assertCloneOf(dir, options.values['repo-url'] ?? PRIVATE_REPO_URL);
    const lockFile = options.flags.has('dry-run') ? null : lockFileOf(options);
    const skipped = [];
    const scanned = scanBooks(dir, skipped);
    if (skipped.length > 0) console.log(`skipped ${skipped.length} scratch or non-book entries (never uploaded or committed): ${skipped.slice(0, MAX_SHOWN).join(', ')}${skipped.length > MAX_SHOWN ? ', ...' : ''}`);
    assertKnownBinaryTypes(scanned, listedPaths(dir, scanned));
    assertNotStale(dir, scanned);
    const left = leaveUnpulledBooks(dir, scanned);
    if (left.length > 0) console.log(`left alone ${left.length} books with listed files that were never pulled and nothing changed: ${left.slice(0, MAX_SHOWN).join(', ')}${left.length > MAX_SHOWN ? ', ...' : ''}`);
    const missing = missingListed(dir, scanned);
    if (missing.length > 0) {
        throw new Error(`${missing.length} listed files are missing on disk, so nothing was pushed (pull the whole folder; to drop a file on purpose, delete it and its entry in files.json): ${missing.slice(0, MAX_SHOWN).join(', ')}${missing.length > MAX_SHOWN ? ', ...' : ''}`);
    }
    const binary = hashBinaries(scanned, write);
    const lists = changedLists(dir, binary);
    console.log(`${binary.length} binary files in ${scanned.size} books; ${lists.size} books have a changed ${FILES_LIST_NAME}`);
    if (options.flags.has('dry-run')) return { binary: binary.length, changedBooks: lists.size, pushed: false };
    const client = deps.client ?? await createR2Client(process.env);
    const counts = await uploadBinaries(client, binary, (source) => readFileSync(source.file), write);
    console.log(`uploaded ${counts.uploaded} (${counts.bytesUploaded} bytes), already there ${counts.present}`);
    const checked = await verifyLists(client, groupByBook(binary), { write });
    if (checked.problems.length > 0) throw new Error(`after the upload:\n${checked.problems.join('\n')}`);
    for (const [book, text] of lists) writeFileSync(join(dir, book, FILES_LIST_NAME), text);
    recordPushed(dir, scanned, binary);
    return finishPush(dir, scanned, skipped, options, { ...deps, client }, lockFile, write);
}

/** Slice 675 part E: the bundle of the private repo is stored before `content.lock` moves; a failure leaves the lock as it is and says how to finish. */
async function bundleStep(client, request, lockFile) {
    try {
        await storeBundle(client, request);
    } catch (error) {
        const tool = 'node tools/dino/content/content.mjs';
        throw new Error(`${error.message}\nThe branch and the text are stored but the bundle is not, so ${lockFile} was NOT changed. To finish, run the same push again (it resumes this branch), or run: ${tool} bundle --commit ${request.commit} and then ${tool} publish-text --commit ${request.commit}`);
    }
}

/** The branch of the public worktree that holds `content.lock` (not the process cwd); null with no checkout, a detached head or no branch. */
function publicBranch(lockFile) {
    try {
        const branch = execFileSync('git', ['-C', dirname(lockFile), 'symbolic-ref', '--short', '-q', 'HEAD'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
        return branch === '' ? null : branch;
    } catch {
        return null; // no-fallback: no checkout or a detached head means no slice id, so nothing is closed
    }
}

/** Slice 696: opens the pull request (body carries `Slice: <id>`), then closes the older open ones of that slice; a gh failure only warns. */
function openAndSupersede(options, deps, { branch, title, commit }, lockFile) {
    const sliceOption = options.values.slice;
    const id = resolveSliceId(sliceOption, sliceOption === undefined ? (deps.publicBranch !== undefined ? deps.publicBranch : publicBranch(lockFile)) : null);
    const body = `Pushed with content.mjs push.\n\n${id ? `${sliceLine(id)}\n\n` : ''}Commit ${commit}.`;
    const url = (deps.openPr ?? openPullRequest)({ branch, title, body });
    console.log(`pull request: ${url}`);
    const gh = deps.gh ?? (deps.openPr ? null : realGh); // an injected openPr with no injected gh never reaches the real one
    if (!id || !gh) return;
    console.log(`slice ${id} (from ${sliceOption === undefined ? `the branch of ${dirname(lockFile)}` : '--slice'})`);
    if (!ensureSliceLine({ gh, id, url })) return;
    const closed = closeOlderOfSlice({ gh, id, newUrl: url });
    if (closed.length > 0) console.log(`closed ${closed.length} older pull requests of slice ${id}: ${closed.join(', ')}`);
}

async function finishPush(dir, scanned, skipped, options, deps, lockFile, write) {
    const wantedBranch = options.values.branch ?? defaultBranch();
    const result = commitAndPush(dir, [...scanned.keys()], wantedBranch, options.values.title ?? `Content update ${wantedBranch}`, { skipped });
    if (!result) {
        console.log('nothing to commit: the text and lists are unchanged, content.lock is unchanged');
        return { pushed: false };
    }
    const { commit, branch } = result;
    const title = options.values.title ?? `Content update ${branch}`;
    console.log(`pushed ${branch} (${commit})`);
    const text = await publishText(deps.client, dir, commit, { write });
    console.log(`text of ${commit} in the bucket: ${text.files} files, index ${text.textIndex} (uploaded ${text.counts.uploaded}, already there ${text.counts.present})`);
    await bundleStep(deps.client, { repoUrl: options.values['repo-url'] ?? PRIVATE_REPO_URL, commit, textIndex: text.textIndex }, lockFile);
    if (!options.flags.has('no-pr')) openAndSupersede(options, deps, { branch, title, commit }, lockFile);
    writeLock(lockFile, commit, text.textIndex);
    clearRecord(dir, PUSH_RECORD);
    console.log(`${lockFile} now names ${commit}`);
    return { pushed: true, commit, branch };
}
