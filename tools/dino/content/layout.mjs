/**
 * Slice 675 part A: the pure rules of the private content store (no network, no git).
 *
 *   - which files are text (private repo) and which are binary (private bucket, under a fingerprint),
 *   - the bucket key of a fingerprint,
 *   - the per-book `files.json` list format,
 *   - the Git LFS pointer check (a pointer must never be uploaded as if it were the file).
 */

import { createHash } from 'node:crypto';

export const CONTENT_ROOT = 'content/dino';
export const FILES_LIST_NAME = 'files.json';
export const FILES_LIST_VERSION = 1;
export const KEY_PREFIX = 'sha256/';
export const BUCKET_NAME = 'dino-content-source';
/** Slice 675 part E: the weekly second copy, and the bundle of the private repo kept beside the fingerprints. */
export const BACKUP_BUCKET_NAME = 'dino-content-backup';
export const BUNDLE_PREFIX = 'bundle/';
export const BACKUP_TOKEN_VARIABLE = 'DINO_CONTENT_BACKUP_TOKEN';
export const PRIVATE_REPO = 'elinsoft-ltd/dino-content';
// Slice 694 part E: `.jsonl` (the picture logs) stays text: rows are diffable in the private repo and reviewed there. Any push moves the private
// repo's commit, so the app's pin only stays put when a log-only push is run with `--lock <a scratch copy of content.lock>` (the picture-log
// docs say so); a book change pushes with the real `content.lock`.
export const TEXT_EXTENSIONS = new Set(['.json', '.md', '.jsonl']);
export const LFS_POINTER_HEADER = 'version https://git-lfs.github.com/spec/v1';
export const LFS_POINTER_MAX_BYTES = 1024;

const SHA256_PATTERN = /^[0-9a-f]{64}$/;
const LFS_OID_PREFIX = 'oid sha256:';
const LFS_SIZE_PREFIX = 'size ';

/** Environment variable names for the S3 credentials of the bucket (never values in the repo). */
export const EnvName = {
    AccessKeyId: 'DINO_CONTENT_R2_ACCESS_KEY_ID',
    SecretAccessKey: 'DINO_CONTENT_R2_SECRET_ACCESS_KEY',
    AccountId: 'DINO_CONTENT_R2_ACCOUNT_ID',
    /** The read-only key pair of the Actions secrets; `pull`, `verify` and `changed` fall back to it (Slice 675 part C). */
    ReadAccessKeyId: 'DINO_CONTENT_R2_READ_ACCESS_KEY_ID',
    ReadSecretAccessKey: 'DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY',
};

export function sha256Hex(buffer) {
    return createHash('sha256').update(buffer).digest('hex');
}

export function assertSha256(sha256) {
    if (!SHA256_PATTERN.test(sha256)) throw new Error(`not a lower-case SHA-256: ${sha256}`);
    return sha256;
}

/** `sha256/<first two hex>/<sha256>` */
export function keyOf(sha256) {
    assertSha256(sha256);
    return `${KEY_PREFIX}${sha256.slice(0, 2)}/${sha256}`;
}

export function sha256FromKey(key) {
    const sha256 = key.slice(key.lastIndexOf('/') + 1);
    return SHA256_PATTERN.test(sha256) && key === keyOf(sha256) ? sha256 : null;
}

export function isTextPath(path) {
    const dot = path.lastIndexOf('.');
    return dot >= 0 && TEXT_EXTENSIONS.has(path.slice(dot).toLowerCase());
}

/**
 * The private repo's `.gitignore` is case-sensitive, so a text file must have an exactly lower-case extension to be
 * staged; a path like `Notes.MD` is refused by name instead of being dropped silently.
 */
export function assertLowerCaseExtension(path) {
    const name = path.slice(path.lastIndexOf('/') + 1);
    const dot = name.lastIndexOf('.');
    if (dot >= 0 && name.slice(dot) !== name.slice(dot).toLowerCase()) throw new Error(`${path}: the file extension must be lower-case`);
}

/** `content/dino/<book>/<rest>` to `{ book, rel }`; a file outside a book folder throws. */
export function splitBookPath(path) {
    const prefix = `${CONTENT_ROOT}/`;
    if (!path.startsWith(prefix)) throw new Error(`not under ${CONTENT_ROOT}: ${path}`);
    const parts = path.slice(prefix.length).split('/');
    if (parts.length < 2 || parts.some((part) => part === '')) throw new Error(`a file must sit inside a book folder: ${path}`);
    return { book: parts[0], rel: parts.slice(1).join('/') };
}

/** `{ oid, size }` when the bytes are a Git LFS pointer, else null. */
export function parseLfsPointer(buffer) {
    if (buffer.length > LFS_POINTER_MAX_BYTES) return null;
    const lines = buffer.toString('utf8').split('\n');
    if (lines[0].trim() !== LFS_POINTER_HEADER) return null;
    const oid = lines.find((line) => line.startsWith(LFS_OID_PREFIX));
    const size = lines.find((line) => line.startsWith(LFS_SIZE_PREFIX));
    if (!oid || !size) return null;
    return { oid: assertSha256(oid.slice(LFS_OID_PREFIX.length).trim()), size: Number(size.slice(LFS_SIZE_PREFIX.length)) };
}

/**
 * The exact bytes Git LFS writes for a file it did not download: version, oid and size lines, LF, a final newline.
 * `parseLfsPointer` reads them back.
 */
export function buildLfsPointer(sha256, size) {
    return Buffer.from(`${LFS_POINTER_HEADER}\n${LFS_OID_PREFIX}${assertSha256(sha256)}\n${LFS_SIZE_PREFIX}${size}\n`);
}

export function compareOrdinal(a, b) {
    return a < b ? -1 : a > b ? 1 : 0;
}

/** The text of one book's `files.json`: sorted by path, two-space JSON, LF, final newline. */
export function buildFilesList(entries) {
    const files = [...entries]
        .sort((a, b) => compareOrdinal(a.path, b.path))
        .map(({ path, sha256, size }) => ({ path, sha256: assertSha256(sha256), size }));
    for (let i = 1; i < files.length; i++) {
        if (files[i].path === files[i - 1].path) throw new Error(`duplicate path in a list: ${files[i].path}`);
    }
    return `${JSON.stringify({ version: FILES_LIST_VERSION, files }, null, 2)}\n`;
}

export function parseFilesList(text) {
    const list = JSON.parse(text);
    if (list.version !== FILES_LIST_VERSION || !Array.isArray(list.files)) throw new Error(`unsupported ${FILES_LIST_NAME}`);
    return list.files.map(({ path, sha256, size }) => ({ path, sha256: assertSha256(sha256), size }));
}

/** `Map<book, entries[]>` with each entry's path made relative to its book folder. */
export function groupByBook(entries) {
    const books = new Map();
    for (const entry of entries) {
        const { book, rel } = splitBookPath(entry.path);
        if (!books.has(book)) books.set(book, []);
        books.get(book).push({ path: rel, sha256: entry.sha256, size: entry.size });
    }
    return books;
}
