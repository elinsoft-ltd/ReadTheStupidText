/**
 * Slice 727: the shared, read-only books a worktree links to instead of holding its own 3.8 GB copy.
 *
 * `<git common dir>/dino-content-shared/<commit>/` is a clone of the private repo at that commit with every listed binary
 * as a hard link to the machine cache, so another version costs its text only. `content/dino` of a worktree is a true
 * folder symlink to the version its `content.lock` names. Never a junction: `git worktree remove --force` empties the
 * folder behind a junction, so it would delete the books of every worktree (probe of 2026-12-24 in the slice file).
 *
 * A version is built under a `building-<pid>-` name and renamed when it is whole. Publishing a version, moving a link to it
 * and choosing the versions to delete happen under one lock file, so no version goes between "it is there" and "it is linked".
 */

import { execFileSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import {
    chmodSync, existsSync, linkSync, lstatSync, mkdirSync, readFileSync, readdirSync, readlinkSync, realpathSync, renameSync, rmSync, rmdirSync, statSync,
    symlinkSync, unlinkSync, writeFileSync,
} from 'node:fs';
import { basename, dirname, join, relative, resolve } from 'node:path';

import { assertNotTrackedAround, bucketReader, fetchCommit, moveTo, nearestExisting, placeFiles, planPull, readBookLists, selectFiles, writeAtomic } from './pull.mjs';
import { gitOut, gitSucceeds, normalizeFolderPath } from './repo.mjs';
import { gitCommonDir } from './source.mjs';

export const SHARED_FOLDER = 'dino-content-shared';
export const LINK_PLACE = ['content', 'dino'];
const VERSION_NAME = /^[0-9a-f]{40}$/;
const WORKING_NAME = /^(?:building|deleting|probe)-(\d+)-[0-9a-f]+$/;
const LOCK_FILE = '.lock';
const LOCK_POLL_MS = 200;
const LOCK_WAIT_MS = 120_000;
const LOCK_STALE_MS = 600_000;
const RENAME_TRIES = 10;
const MAX_LINK_ROUNDS = 3;
const BYTES_PER_MB = 1024 * 1024;
const EVERYONE_SID = '*S-1-1-0';

/** The link cannot be made on this machine or in this place; the pull then makes an own copy and prints the message. */
export class CannotLinkError extends Error {}

const wait = (ms) => new Promise((done) => setTimeout(done, ms));
const workingName = (kind) => `${kind}-${process.pid}-${randomBytes(4).toString('hex')}`;
const inMb = (bytes) => `${(bytes / BYTES_PER_MB).toFixed(1)} MB`;

function lstatOrNull(path) {
    try {
        return lstatSync(path);
    } catch (error) {
        if (error.code === 'ENOENT' || error.code === 'ENOTDIR') return null;
        throw error; // not "missing": a prune must never take an unreadable link for an unused version
    }
}

/** What is at `dir`: 'missing', 'link' (a symlink, also one that points nowhere), 'empty' or 'filled'. */
export function kindOf(dir) {
    const stat = lstatOrNull(dir);
    if (!stat) return 'missing';
    if (stat.isSymbolicLink()) return 'link';
    return stat.isDirectory() && readdirSync(dir).length === 0 ? 'empty' : 'filled';
}

/** Where a link leads, in one comparable form; a link that points nowhere still names its target. */
function targetOf(link) {
    try {
        return normalizeFolderPath(realpathSync.native(link));
    } catch {
        return normalizeFolderPath(resolve(dirname(link), readlinkSync(link))); // no-fallback: a dangling link has no real path, its text is the answer
    }
}

/** True when `path` is, or leads into, a folder of the shared books. */
export function isInShared(path) {
    const existing = nearestExisting(path);
    return normalizeFolderPath(realpathSync.native(existing)).split('/').includes(SHARED_FOLDER);
}

/** Refuses a command that writes book files into the shared books. */
export function assertNotShared(dir, command) {
    if (isInShared(dir)) throw new Error(`${command}: ${dir} is linked to the shared, read-only books, so nothing was changed; first run: node tools/dino/content/content.mjs pull --own --dir ${dir}`);
}

/** The top folder of the git worktree whose `content/dino` is `dir`, else null (a prune only sees links in that place). */
export function worktreeTopOf(dir) {
    const parent = nearestExisting(dirname(dir));
    if (!gitSucceeds(parent, ['rev-parse', '--show-toplevel'])) return null;
    const top = gitOut(parent, ['rev-parse', '--show-toplevel']);
    const place = join(realpathSync.native(parent), relative(parent, resolve(dir)));
    return normalizeFolderPath(place) === normalizeFolderPath(join(realpathSync.native(top), ...LINK_PLACE)) ? top : null;
}

function makeLink(target, path, symlink = symlinkSync) {
    try {
        symlink(target, path, 'dir');
    } catch (error) {
        throw new CannotLinkError(`a folder symlink cannot be made here (${error.code ?? error.message}${process.platform === 'win32' ? '; Windows allows it with Developer Mode on or in an elevated shell' : ''})`);
    }
}

/** Tries a symlink before anything is built, so a machine that cannot make one does not build a shared version first. */
function assertCanLink(root, symlink) {
    const probe = join(root, workingName('probe'));
    makeLink(root, probe, symlink);
    unlinkSync(probe);
}

function isAlive(pid) {
    try {
        process.kill(pid, 0);
        return true;
    } catch (error) {
        return error.code === 'EPERM';
    }
}

/** Puts a lock that was taken aside by mistake back, as a hard link: it fails when a newer lock already stands there, so it never replaces one. */
export function putLockBack(aside, file) {
    try {
        linkSync(aside, file);
    } catch (error) {
        if (error.code !== 'EEXIST') throw error; // a newer holder took the lock in between: theirs stays
    }
}

/** Removes a lock whose process is gone (or that is far older than any holder needs). The rename makes sure only the lock that was read goes. */
function clearDeadLock(file) {
    try {
        const holder = readFileSync(file, 'utf8');
        const tooOld = Date.now() - statSync(file).mtimeMs > LOCK_STALE_MS;
        if (!tooOld && (holder === '' || isAlive(Number(holder)))) return;
        const aside = `${file}-${randomBytes(4).toString('hex')}`;
        renameSync(file, aside);
        if (readFileSync(aside, 'utf8') !== holder) putLockBack(aside, file);
        unlinkSync(aside);
    } catch (error) {
        if (error.code !== 'ENOENT' && error.code !== 'EPERM') throw error; // released, or taken over by another process, in between
    }
}

async function takeLock(file) {
    for (let waited = 0; ; waited += LOCK_POLL_MS) {
        try {
            return writeFileSync(file, String(process.pid), { flag: 'wx' });
        } catch (error) {
            if (error.code !== 'EEXIST' && error.code !== 'EPERM') throw error; // Windows says EPERM while a deleted file is still going away
        }
        if (waited >= LOCK_WAIT_MS) throw new Error(`${file} is held by another pull for over ${LOCK_WAIT_MS / 1000} seconds; try again when it has finished`);
        if (waited === 0) console.error('[shared] waiting for another pull to finish its link ...');
        clearDeadLock(file);
        await wait(LOCK_POLL_MS);
    }
}

async function withLock(root, action) {
    const file = join(root, LOCK_FILE);
    await takeLock(file);
    try {
        return await action();
    } finally {
        rmSync(file, { force: true });
    }
}

/** A rename that waits out a virus scanner or indexer holding a fresh file open. */
async function renameSoon(from, to) {
    for (let attempt = 1; ; attempt++) {
        try {
            return renameSync(from, to);
        } catch (error) {
            if (attempt >= RENAME_TRIES) throw new Error(`${from} cannot be renamed, a program may have a file in it open: ${error.message}`);
            await wait(LOCK_POLL_MS);
        }
    }
}

/** Deletes a working folder of the shared root (never a version by its own name). */
function removeWorking(folder) {
    if (!WORKING_NAME.test(basename(folder))) throw new Error(`refusing to delete ${folder}: not a working folder`);
    makeWritable(folder);
    rmSync(folder, { recursive: true, force: true });
}

/** Deletes a leftover working folder; one that cannot be deleted only warns, so it never fails a link that worked or hides the error that came first. */
export function removeLeftover(folder) {
    try {
        removeWorking(folder);
    } catch (error) {
        console.error(`[shared] ${folder} could not be deleted, the next prune will try again: ${error.message}`);
    }
}

/** Every folder below `folder` (the folder itself first), `.git` left out; symlinks are never followed. */
function foldersBelow(folder) {
    const below = readdirSync(folder, { withFileTypes: true }).filter((entry) => entry.isDirectory() && entry.name !== '.git');
    return [folder, ...below.flatMap((entry) => foldersBelow(join(folder, entry.name)))];
}

/** Gives the folders of a version back their write permission (POSIX only), so the version can be deleted; a missing folder is fine. */
function makeWritable(folder) {
    if (process.platform === 'win32') return;
    try {
        foldersBelow(folder).forEach((path) => chmodSync(path, 0o755));
    } catch (error) {
        if (error.code !== 'ENOENT') throw error;
    }
}

/** Every file below `folder`, `.git` included when asked: `[{ file, stat }]`. */
function filesBelow(folder, withGit) {
    return readdirSync(folder, { withFileTypes: true }).filter((entry) => withGit || entry.name !== '.git').flatMap((entry) => {
        const path = join(folder, entry.name);
        return entry.isDirectory() ? filesBelow(path, true) : [{ file: path, stat: lstatSync(path) }];
    });
}

/** Files 0444 and folders 0555 (`.git` stays writable): a writer that renames over a file or adds one needs a writable folder, so it is stopped too. */
function makeReadOnlyPosix(folder) {
    filesBelow(folder, false).forEach(({ file }) => chmodSync(file, 0o444));
    foldersBelow(folder).reverse().forEach((path) => chmodSync(path, 0o555));
}

/**
 * Nobody can write into the books of `folder` or add a file to them; `.git` stays writable (tools fetch into it). On Windows
 * this is a deny-write permission, not the read-only attribute: a copied file takes that attribute along (.NET `File.Copy`), so the
 * tests and tools that copy a book file and then change or delete the copy would fail, and `Copy-Item -Force` writes through it.
 * Deleting stays allowed, so a version needs no step before it is deleted.
 *
 * A permission belongs to the file, not to the name, and a shared version's binaries are the cache files themselves: the deny
 * lands on the cache file, is never lifted from it and stays after the version is pruned. A cache file is therefore never
 * written in place; it is only replaced by a rename over it (`writeAtomic`) or deleted.
 *
 * It does not stop every process: on GitHub's windows runner writes go through it (PR #2457). Likely cause: Node opens files with
 * backup semantics, so a token holding the backup and restore privileges passes every permission. No elevated shell on a PC was tried.
 */
export function makeReadOnly(folder) {
    if (process.platform !== 'win32') return makeReadOnlyPosix(folder);
    const deny = (path, rights) => execFileSync('icacls', [path, '/deny', `${EVERYONE_SID}:${rights}`, '/q'], { stdio: ['ignore', 'pipe', 'pipe'] });
    try {
        for (const entry of readdirSync(folder, { withFileTypes: true })) {
            if (entry.name !== '.git') deny(join(folder, entry.name), entry.isDirectory() ? '(OI)(CI)(WD,AD)' : '(WD,AD)');
        }
        deny(folder, '(WD,AD)');
    } catch (error) {
        throw new CannotLinkError(`the shared books cannot be made read-only (${String(error.stderr ?? error.message).trim()})`);
    }
}

/** Places one binary as a hard link to its cache file, or as a copy when no link can be made (another drive, too many links). */
function hardLinker(state, link = linkSync) {
    return (target, bytes, cached) => {
        mkdirSync(dirname(target), { recursive: true });
        try {
            link(cached, target);
        } catch (error) {
            state.copied += 1;
            state.why ??= error.code ?? error.message;
            writeAtomic(target, bytes);
        }
    };
}

/** True when the version is whole: at its commit, its text unchanged, every listed file there with its size. */
export function isWhole(folder, commit) {
    try {
        if (gitOut(folder, ['rev-parse', 'HEAD']) !== commit || gitOut(folder, ['status', '--porcelain']) !== '') return false;
        return selectFiles(readBookLists(folder)).every((entry) => statSync(join(folder, entry.book, entry.rel)).size === entry.size);
    } catch {
        return false; // no-fallback: missing or damaged, so it is built again
    }
}

/** Builds the whole version under a working name; returns that folder and the download counts. */
async function buildVersion(request, deps, write) {
    const folder = join(request.root, workingName('building'));
    console.error(`[shared] building the shared books of ${request.commit.slice(0, 12)}`);
    try {
        fetchCommit(folder, request.repoUrl, request.commit, 'clone');
        moveTo(folder, request.commit);
        const { needed } = planPull(selectFiles(readBookLists(folder)), folder, new Map(), write);
        const state = { copied: 0, why: null };
        const counts = await placeFiles(needed, request.cacheDir, bucketReader(deps), { write, sleep: deps.sleep, put: hardLinker(state, deps.link) });
        if (state.copied > 0) console.error(`[shared] ${state.copied} files are copies, a hard link to the cache could not be made (${state.why})`);
        makeReadOnly(folder);
        return { folder, counts };
    } catch (error) {
        removeLeftover(folder);
        throw error;
    }
}

function pointLink(dir, version, symlink) {
    const kind = kindOf(dir);
    if (kind === 'filled') throw new Error(`refusing: ${dir} was filled by something else while this pull ran`);
    if (kind === 'link') {
        const old = targetOf(dir);
        if (old === normalizeFolderPath(realpathSync.native(version))) return;
        console.error(`[shared] ${dir} pointed at ${old}`);
        unlinkSync(dir);
    }
    if (kind === 'empty') rmdirSync(dir);
    mkdirSync(dirname(dir), { recursive: true });
    makeLink(version, dir, symlink);
}

/** Under the lock: gives a built version its name and points the link at it. False when the version went away since it was looked at. */
async function publishAndLink(dir, request, built, symlink, trash) {
    const version = join(request.root, request.commit);
    if (built && isWhole(version, request.commit)) trash.push(built.folder); // another pull was first
    else if (built) {
        if (existsSync(version)) {
            const aside = join(request.root, workingName('deleting'));
            await renameSoon(version, aside);
            trash.push(aside);
        }
        await renameSoon(built.folder, version);
    } else if (!existsSync(version)) return false;
    pointLink(dir, version, symlink);
    return true;
}

async function linkVersion(dir, request, deps, write) {
    const version = join(request.root, request.commit);
    for (let round = 1; round <= MAX_LINK_ROUNDS; round++) {
        const built = isWhole(version, request.commit) ? null : await buildVersion(request, deps, write);
        const trash = [];
        try {
            if (await withLock(request.root, () => publishAndLink(dir, request, built, deps.symlink, trash))) return { version, counts: built?.counts };
        } finally {
            trash.forEach(removeLeftover);
        }
    }
    throw new Error(`${version} was deleted ${MAX_LINK_ROUNDS} times while it was being linked; run the pull again`);
}

function assertLinkable(dir, kind) {
    const top = worktreeTopOf(dir);
    if (!top) throw new CannotLinkError(`only ${LINK_PLACE.join('/')} of a worktree is linked, ${dir} is not one`);
    if (kind !== 'link') assertNotTrackedAround(dir);
    return top;
}

/**
 * The plain pull: links `dir` to the shared version of `commit`. Returns null when the pull must work on an own copy instead: a folder
 * that holds files stays the worktree's own, and a place or machine where no link can be made gets one (the reason is printed).
 */
export async function runLinkedPull(dir, { commit, repoUrl, cacheDir, filtered }, deps, write) {
    const kind = kindOf(dir);
    if (kind === 'filled') return null;
    try {
        const top = assertLinkable(dir, kind);
        if (!VERSION_NAME.test(commit)) throw new Error(`a linked pull needs the full 40-character commit id, found "${commit}"`);
        if (filtered) console.error('[shared] a linked folder is always complete, so --include, --book and --overwrite change nothing');
        const root = join(gitCommonDir(top), SHARED_FOLDER);
        mkdirSync(root, { recursive: true });
        assertCanLink(root, deps.symlink);
        const { version, counts } = await linkVersion(dir, { root, commit, repoUrl, cacheDir }, deps, write);
        console.log(`linked ${dir} to the shared books of ${commit} (${counts ? `built: ${counts.fromCache} from the cache, ${counts.downloaded} downloaded, ${counts.bytesDownloaded} bytes` : 'already there, nothing downloaded'}); they are read-only, a worktree that changes books runs pull --own first`);
        await pruneAfterPull(root, top);
        return { linked: true, version, built: Boolean(counts), downloaded: counts?.downloaded ?? 0, fromCache: counts?.fromCache ?? 0 };
    } catch (error) {
        if (!(error instanceof CannotLinkError)) throw error;
        console.error(`[pull] making an own copy instead of a link: ${error.message}`);
        return null;
    }
}

/** The link itself is right by now, so a prune that fails only warns; the next pull prunes again. */
async function pruneAfterPull(root, top) {
    try {
        await pruneShared(root, top);
    } catch (error) {
        console.error(`[shared] the unused versions were not deleted: ${error.message}`);
    }
}

/** Takes the link away (never what it points at) so an own copy can be made; returns a function that puts it back when nothing took its place. */
export function detachLink(dir) {
    if (kindOf(dir) !== 'link') return () => {};
    const target = readlinkSync(dir);
    unlinkSync(dir);
    return () => {
        const kind = kindOf(dir);
        if (kind === 'link') return;
        if (kind !== 'missing') rmSync(dir, { recursive: true, force: true }); // the link stood here, so what is here now is the half copy of this pull
        makeLink(target, dir);
    };
}

/** `Map<version folder, worktree paths>`: where the `content/dino` link of every worktree of the repo around `cwd` leads. */
function linksOf(cwd) {
    const users = new Map();
    const lines = gitOut(cwd, ['worktree', 'list', '--porcelain', '-z']).split('\0');
    for (const top of lines.filter((line) => line.startsWith('worktree ')).map((line) => line.slice('worktree '.length))) {
        const link = join(top, ...LINK_PLACE);
        if (!lstatOrNull(link)?.isSymbolicLink()) continue;
        const target = targetOf(link);
        users.set(target, [...(users.get(target) ?? []), top]);
    }
    return users;
}

/** The finished versions in the shared root with the worktrees that link to each. */
export function versionsIn(root, cwd) {
    if (!existsSync(root)) return [];
    const users = linksOf(cwd);
    return readdirSync(root).filter((name) => VERSION_NAME.test(name)).map((commit) => {
        const folder = join(root, commit);
        return { commit, folder, worktrees: users.get(normalizeFolderPath(realpathSync.native(folder))) ?? [] };
    });
}

/** Working folders whose process is gone: a pull that was killed. One of a running process is left alone. */
function abandoned(root) {
    return readdirSync(root).filter((name) => WORKING_NAME.test(name) && !isAlive(Number(WORKING_NAME.exec(name)[1]))).map((name) => join(root, name));
}

/** Renames an unused version so no pull can link to it any more; null when a program still has a file in it open. */
function setAside(root, version) {
    const aside = join(root, workingName('deleting'));
    try {
        renameSync(version.folder, aside);
        return aside;
    } catch (error) {
        console.error(`[shared] kept the unused version ${version.commit}: it is still in use (${error.code ?? error.message})`);
        return null;
    }
}

/** Deletes every version no worktree links to, and what a killed pull left behind. Returns the deleted versions' commits. */
export async function pruneShared(root, cwd) {
    if (!existsSync(root)) return [];
    const deleted = [];
    const trash = await withLock(root, () => {
        const folders = abandoned(root);
        for (const version of versionsIn(root, cwd).filter((v) => v.worktrees.length === 0)) {
            const aside = setAside(root, version);
            if (aside) {
                folders.push(aside);
                deleted.push(version.commit);
            }
        }
        return folders;
    });
    trash.forEach(removeLeftover);
    if (deleted.length > 0) console.log(`deleted ${deleted.length} shared versions no worktree links to: ${deleted.join(', ')}`);
    return deleted;
}

/** Bytes only this folder holds, and bytes that are hard links (to the cache, so they cost nothing more). */
export function sizeOf(folder) {
    const size = { own: 0, linked: 0 };
    for (const { stat } of filesBelow(folder, true)) size[stat.nlink > 1 ? 'linked' : 'own'] += stat.size;
    return size;
}

/** `content.mjs shared [--prune]`: lists the versions, their size and their worktrees; `--prune` deletes the unused ones first. `deps.cwd` is for tests. */
export async function runShared(options, deps = {}) {
    const cwd = deps.cwd ?? process.cwd();
    const root = join(gitCommonDir(cwd), SHARED_FOLDER);
    if (options.flags.has('prune')) await pruneShared(root, cwd);
    const versions = versionsIn(root, cwd).map((version) => ({ ...version, size: sizeOf(version.folder) }));
    console.log(`${versions.length} shared versions in ${root}`);
    for (const { commit, size, worktrees } of versions) {
        console.log(`${commit}  ${inMb(size.own)} of its own, ${inMb(size.linked)} shared with the cache  used by: ${worktrees.join(', ') || 'no worktree'}`);
    }
    return versions;
}
