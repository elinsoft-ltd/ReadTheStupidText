/**
 * Slice 675 part A: reads a tracked `content/dino` tree of this repo at a git ref, LFS files included.
 *
 * An LFS file is a pointer in git; its real bytes come from the machine's LFS cache (`<git common dir>/lfs/objects`)
 * after `git lfs fetch`. A file whose real bytes are not in the cache is reported, never handed on as the pointer.
 */

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

import { CONTENT_ROOT, parseLfsPointer, sha256Hex } from './layout.mjs';

const MAX_BLOB_BYTES = 1024 * 1024 * 1024;
const LS_TREE_FIELDS = /^(\d+) (\w+) ([0-9a-f]+)\s+(\d+|-)$/;
const REGULAR_FILE_MODES = new Set(['100644', '100755']);

function git(cwd, args, options = {}) {
    return execFileSync('git', args, { cwd, maxBuffer: MAX_BLOB_BYTES, ...options });
}

export function gitCommonDir(cwd) {
    return resolve(cwd, git(cwd, ['rev-parse', '--git-common-dir']).toString().trim());
}

/** `[{ path, blob }]` for every file of `content/dino` at `ref`, optionally only the given books. */
export function listTree(cwd, ref, books = []) {
    const roots = books.length > 0 ? books.map((book) => `${CONTENT_ROOT}/${book}`) : [CONTENT_ROOT];
    const out = git(cwd, ['ls-tree', '-r', '-z', '--long', ref, '--', ...roots]).toString('utf8');
    return assertTree(parseTreeOutput(out), ref, books);
}

/** Parses `git ls-tree -r -z --long` output. */
export function parseTreeOutput(out) {
    return out.split('\0').filter(Boolean).map(parseTreeLine);
}

function parseTreeLine(line) {
    const tab = line.indexOf('\t');
    const match = LS_TREE_FIELDS.exec(line.slice(0, tab));
    if (!match) throw new Error(`cannot read the tree line: ${line}`);
    return { path: line.slice(tab + 1), blob: match[3], kind: match[2], mode: match[1] };
}

/** Only regular files (100644, 100755) are imported; an empty tree or a book with no file is an error, before any upload. */
export function assertTree(tree, ref, books = []) {
    for (const entry of tree) {
        if (!REGULAR_FILE_MODES.has(entry.mode)) throw new Error(`${entry.path}: tree entry mode ${entry.mode} (a symlink or submodule) is not a regular file`);
    }
    if (tree.length === 0) throw new Error(`no files under ${CONTENT_ROOT} at ${ref}`);
    for (const book of books) {
        if (!tree.some((entry) => entry.path.startsWith(`${CONTENT_ROOT}/${book}/`))) throw new Error(`--book ${book} matches no file under ${CONTENT_ROOT} at ${ref}`);
    }
    return tree;
}

/** Downloads the LFS objects of the given books at `ref` into the machine cache (progress is git-lfs's own). */
export function fetchLfs(cwd, ref, books = []) {
    const include = (books.length > 0 ? books.map((book) => `${CONTENT_ROOT}/${book}/**`) : [`${CONTENT_ROOT}/**`]).join(',');
    git(cwd, ['lfs', 'fetch', 'origin', ref, '--include', include, '--exclude', ''], { stdio: 'inherit' });
}

export function lfsObjectPath(commonDir, oid) {
    return join(commonDir, 'lfs', 'objects', oid.slice(0, 2), oid.slice(2, 4), oid);
}

/** The real bytes of one tree entry: the blob, or the cached LFS object a pointer names. */
export function readEntry(cwd, commonDir, entry) {
    const blob = git(cwd, ['cat-file', 'blob', entry.blob]);
    const pointer = parseLfsPointer(blob);
    if (!pointer) return blob;
    const file = lfsObjectPath(commonDir, pointer.oid);
    if (!existsSync(file)) throw new Error(`${entry.path} is still a Git LFS pointer (object ${pointer.oid} is not in ${commonDir}/lfs/objects)`);
    return readVerifiedLfs(file, pointer, entry.path);
}

function readVerifiedLfs(file, pointer, path) {
    const bytes = readFileSync(file);
    if (bytes.length !== pointer.size || sha256Hex(bytes) !== pointer.oid) throw new Error(`${path}: the cached LFS object does not match its pointer`);
    return bytes;
}

/** The git commit a ref names, for the commit message. */
export function resolveCommit(cwd, ref) {
    return git(cwd, ['rev-parse', '--verify', `${ref}^{commit}`]).toString().trim();
}
