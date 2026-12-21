#!/usr/bin/env node
// Slice 675 part D (review #2): the Dino books live in the private content store, never in this repo. A tracked file under
// content/dino means books reached this repo outside the store, so the pin (content.lock) may be stale: a build from the pin would
// delist or roll back live books. This check fails when `git ls-files -- content/dino` is not empty.
// Slice 694: it also fails on a tracked file under a moved marketing folder (MOVED_MARKETING_PATHS) and under docs/books (the book notes).
//
// Usage: node check-no-tracked-books.mjs [<repo dir>]   (default: the current folder)
// Exit 0 when nothing is tracked, 1 (message and the first files) when something is, 2 on a git error.
import { execFileSync } from 'node:child_process';
import { pathToFileURL } from 'node:url';

export const BOOKS_FOLDER = 'content/dino';
const MAX_SHOWN = 5;

export const TRACKED_BOOKS_MESSAGE = 'The books live in the private content store, not in this repository: push them with `node tools/dino/content/content.mjs push --dir content/dino` and change content.lock, and take content/dino out of this change.';

/** The tracked paths under content/dino of the repository in `cwd`. */
export function trackedBookFiles(cwd = process.cwd()) {
    const out = execFileSync('git', ['ls-files', '-z', '--', BOOKS_FOLDER], { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
    return out.split('\0').filter(Boolean);
}

/** The lines the check prints for a list of tracked paths (empty list: no lines). */
export function reportLines(files, folder = BOOKS_FOLDER, message = TRACKED_BOOKS_MESSAGE) {
    if (files.length === 0) return [];
    const shown = files.slice(0, MAX_SHOWN).map((file) => `  ${file}`);
    const more = files.length > MAX_SHOWN ? [`  ... and ${files.length - MAX_SHOWN} more`] : [];
    return [`${files.length} file(s) under ${folder} are tracked by git. ${message}`, ...shown, ...more];
}

// Slice 694 part A: the marketing material lives in the private repo elinsoft-ltd/dino-marketing (D:\DinoMarketing), not here.
export const MOVED_MARKETING_PATHS = [
    'docs/marketing', 'docs/design/marketing', 'unused',
    'tools/dino/promo/reels', 'tools/dino/promo/recordings', 'tools/dino/promo/linkedin',
    '.claude/skills/ad-builder', '.claude/skills/dino-reel', '.claude/skills/summary-of-the-day',
    // Slice 694 part B: the store pictures and header art, and the store-landscape trailer project.
    'docs/store-listings/screenshots', 'docs/store-listings/creative', 'tools/dino/promo/store-landscape',
    // Slice 694 part B5: the YouTube read-aloud tool is retired (owner, 2026-12-21); the marketing repo keeps a copy.
    'tools/dino/promo/youtube',
];
/**
 * Files that stay here although they sit in a moved folder: the three dino-icon.png files the icon tools write (make-icons.mjs, icon-files.json),
 * and (part B) the Play feature graphic the release pipeline reads, plus the caption text and the two frame-info.json files.
 */
export const MOVED_MARKETING_ALLOWED = new RegExp('^(?:'
    + 'tools/dino/promo/linkedin/(?:a-deleted-feature|b-bedtime|c-five-weeks)/assets/images/dino-icon\\.png'
    + '|docs/store-listings/screenshots/dino/play-feature-graphic\\.png'
    + '|docs/store-listings/screenshots/captions\\.json'
    + '|docs/store-listings/screenshots/dino/(?:phone|tablet)/frame-info\\.json'
    + ')$');
export const MOVED_MARKETING_MESSAGE = 'Marketing material lives in the private repo elinsoft-ltd/dino-marketing (checked out at D:\\DinoMarketing), not in this repository: add it there and take it out of this change.';

/** The tracked paths under a moved marketing folder, except the allowed icon files. */
export function trackedMarketingFiles(cwd = process.cwd()) {
    const out = execFileSync('git', ['ls-files', '-z', '--', ...MOVED_MARKETING_PATHS], { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
    return out.split('\0').filter((file) => file && !MOVED_MARKETING_ALLOWED.test(file));
}

// Slice 694 part C: a book's picture log, source text and notes live in its folder of the private content store (content/dino/<stem>/).
export const MOVED_BOOK_NOTES_FOLDER = 'docs/books';
export const MOVED_BOOK_NOTES_MESSAGE = 'Book notes and picture logs live in the private content store (content/dino/<stem>/, pushed with `node tools/dino/content/content.mjs push --dir content/dino`), not in docs/books of this repository; the Farsi rule files are in .claude/skills/create-dino-story/.';

/** The tracked paths under docs/books of the repository in `cwd`. */
export function trackedBookNoteFiles(cwd = process.cwd()) {
    const out = execFileSync('git', ['ls-files', '-z', '--', MOVED_BOOK_NOTES_FOLDER], { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
    return out.split('\0').filter(Boolean);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    try {
        const dir = process.argv[2] ?? process.cwd();
        const lines = [
            ...reportLines(trackedBookFiles(dir)),
            ...reportLines(trackedMarketingFiles(dir), 'a moved marketing folder', MOVED_MARKETING_MESSAGE),
            ...reportLines(trackedBookNoteFiles(dir), MOVED_BOOK_NOTES_FOLDER, MOVED_BOOK_NOTES_MESSAGE),
        ];
        if (lines.length > 0) process.stdout.write(`${lines.map((line) => (line.startsWith('  ') ? line : `::error::${line}`)).join('\n')}\n`);
        process.exit(lines.length > 0 ? 1 : 0);
    } catch (error) {
        process.stderr.write(`check-no-tracked-books: ${error.message}\n`);
        process.exit(2);
    }
}
