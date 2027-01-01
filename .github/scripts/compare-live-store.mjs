#!/usr/bin/env node
/**
 * Slice 675 part C5: a read-only compare of the book folders on disk with the live store, so the bucket-route proof names the books whose text
 * differs from what is live (the pin is older than `main`, or the folder was pulled wrongly). It only reads: the public list the app reads
 * (`/api/stories`, id and version per book) and each `content/dino/<book>/book.json`. It never writes to any store and needs no key.
 *
 * Per store book it reports `missing` (not in the live list) or `version` (book.json says N, live says M). Printed as `::warning::` lines
 * and a summary; the exit code is 0 unless `--strict` is given (a book published above its book.json version, which build --live does on
 * purpose, would otherwise keep the proof red forever).
 *
 * Usage: node .github/scripts/compare-live-store.mjs [--strict] [--root content/dino] [--live-file <api json>]
 */

import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { STORE_API_URL, liveFromApi } from './publish-store-books.mjs';

const BOOK_FILE = 'book.json';
const STORE_KIND = 'store';
const FETCH_TIMEOUT_MS = 30_000;

export const Difference = { Missing: 'missing', Version: 'version' };

/** Pure: `[{ stem, id, kind: 'missing'|'version', local, live }]` for the store books whose live entry is absent or has another version. */
export function differingBooks(books, live) {
    const liveById = new Map(live.map((story) => [story.id, story]));
    return books.filter((book) => book.kind === STORE_KIND).flatMap((book) => {
        const entry = liveById.get(book.id);
        if (!entry) return [{ stem: book.stem, id: book.id, kind: Difference.Missing, local: book.version, live: null }];
        return entry.version === book.version ? [] : [{ stem: book.stem, id: book.id, kind: Difference.Version, local: book.version, live: entry.version }];
    });
}

/** `{ stem, id, kind, version }` of every folder under `root` that has a book.json. */
export function readBooks(root) {
    return readdirSync(root, { withFileTypes: true }).filter((entry) => entry.isDirectory() && existsSync(join(root, entry.name, BOOK_FILE))).map((entry) => {
        const info = JSON.parse(readFileSync(join(root, entry.name, BOOK_FILE), 'utf8'));
        return { stem: entry.name, id: info.id, kind: String(info.kind ?? '').toLowerCase(), version: info.version };
    });
}

export function describeDifference(item) {
    return item.kind === Difference.Missing
        ? `${item.stem}: not in the live store list (book.json version ${item.local})`
        : `${item.stem}: book.json says version ${item.local}, the live store says ${item.live}`;
}

async function fetchLive(url) {
    const response = await fetch(`${url}${url.includes('?') ? '&' : '?'}t=${Date.now()}`, { headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (!response.ok) throw new Error(`GET ${url} answered ${response.status}`);
    return liveFromApi(await response.json());
}

async function main(argv) {
    const value = (flag, fallback) => (argv.includes(flag) ? argv[argv.indexOf(flag) + 1] : fallback);
    const books = readBooks(value('--root', 'content/dino'));
    const liveFile = value('--live-file', null);
    const live = liveFile ? liveFromApi(JSON.parse(readFileSync(liveFile, 'utf8'))) : await fetchLive(`${process.env.STORE_API_URL || STORE_API_URL}?schema=latest`) // Slice 806 A3: the newest books;
    const differing = differingBooks(books, live);
    differing.forEach((item) => console.log(`::warning::${describeDifference(item)}`));
    console.log(`compare-live-store: ${books.filter((book) => book.kind === STORE_KIND).length} store books on disk, ${differing.length} differ from the live store`);
    return differing.length > 0 && argv.includes('--strict') ? 1 : 0;
}

if (isEntryPoint(import.meta.url)) process.exitCode = await main(process.argv.slice(2));
