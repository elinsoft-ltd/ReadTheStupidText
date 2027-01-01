#!/usr/bin/env node
/**
 * Slice 622 item 3: fills the cache `check-audio --live` reads with what the live store serves, so the check can compare the paid books too (their download answers 402 without a purchase).
 *
 * `node .github/scripts/fetch-live-audio-packs.mjs [<cache folder>] [--book <id>]...` reads the live store list (`/api/stories`, public) and, for every book in it (or the named ones), reads the book's text package and
 * the sound pack of every language from the downloads bucket with `wrangler r2 object get --remote` (it needs CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID, or a wrangler login on this PC). READ ONLY: it never puts or deletes
 * an object. The default folder is `dino-live-audio` in the system temp folder, the one `check-audio --live` uses, and each file is named after its download address by the same rule (`LiveAudioCheck.CacheName`).
 * A file already there is kept only when its size equals the list's `bytes`; a download goes to `<file>.part` and is renamed on success. Exit 1, naming each file, when one cannot be read in three tries.
 * Never point it into the repo: the packs and texts are private.
 */

import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, renameSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { isReusable, oneLine } from './fetch-shelf-packages.mjs';
import { BUCKET_NAME, wranglerCommand } from './r2-wrangler.mjs';

const DEFAULT_LIST_URL = 'https://dinoreader.sirous.uk/api/stories?schema=latest'; // Slice 806 A3: the newest books
const USER_AGENT = 'curl/8'; // the store's edge refuses an empty or library user agent
const CACHE_FOLDER = 'dino-live-audio';
const BOOK_FLAG = '--book';
const WRANGLER_TIMEOUT_MS = 4 * 60 * 1000;
const MAX_TRIES = 3;
const AT_ONCE = 6;

/** Pure: the cache file name of a download address, exactly as `LiveAudioCheck.CacheName` writes it (every character but a letter, digit, dot or dash becomes `_`). */
export function cacheName(url) {
    return url.replace(/[^\p{L}\p{Nd}.-]/gu, '_');
}

/** Pure: the text package and the sound packs of every book of the list (only `ids` when some are named), one `{ label, key, bytes, file }` each. Throws for a named book the list does not hold. */
export function filesToFetch(list, ids = []) {
    const stories = list.stories ?? [];
    const unknown = ids.filter((id) => !stories.some((story) => story.id === id));
    if (unknown.length > 0) throw new Error(`not in the live store list: ${unknown.join(', ')}`);
    return stories.filter((story) => ids.length === 0 || ids.includes(story.id)).flatMap(filesOf);
}

function filesOf(story) {
    const folder = `dinoreader/stories/${story.id}`;
    const text = { label: `${story.id} text v${story.version}`, key: `${folder}/story-v${story.version}.dino`, bytes: story.bytes, file: cacheName(story.downloadUrl) };
    const packs = Object.entries(story.audio ?? {}).map(([language, pack]) => (
        { label: `${story.id} ${language} v${pack.version}`, key: `${folder}/audio-${language}-v${pack.version}.zip`, bytes: pack.bytes, file: cacheName(pack.url) }));
    return [text, ...packs];
}

/** Pure: the wrangler arguments of one read. */
export function readArgs(key, target) {
    return ['r2', 'object', 'get', `${BUCKET_NAME}/${key}`, '--remote', '--file', target];
}

/** Runs one wrangler call; resolves to null when it worked, else to why not. */
function runWrangler(wranglerArguments) {
    const { command, args } = wranglerCommand(wranglerArguments);
    return new Promise((done) => {
        const child = spawn(command, args, { env: process.env, timeout: WRANGLER_TIMEOUT_MS, windowsHide: true });
        let output = '';
        child.stdout.on('data', (chunk) => { output += chunk; });
        child.stderr.on('data', (chunk) => { output += chunk; });
        child.on('error', (error) => done(error.message));
        child.on('close', (status, signal) => done(status === 0 ? null : `wrangler ended with ${status ?? signal}: ${oneLine(output)}`));
    });
}

/** Whether `path` holds the whole object the list names. */
function isWhole(path, bytes) {
    return existsSync(path) && isReusable(statSync(path).size, bytes);
}

/** Reads one object into `folder` in at most three tries. Resolves to `kept`, `fetched`, or the reason of the last failure. `run` is the wrangler call, replaced in the tests. */
export async function fetchOne(item, folder, run = runWrangler) {
    const target = join(folder, item.file);
    if (isWhole(target, item.bytes)) return { item, state: 'kept' };
    const partial = `${target}.part`;
    let why = null;
    for (let attempt = 1; attempt <= MAX_TRIES; attempt++) {
        rmSync(partial, { force: true });
        why = await run(readArgs(item.key, partial));
        // Slice 769 B1: a list entry with no byte count (null) cannot be compared: a file wrangler finished with exit 0 and that is not empty counts, it is never reused later (isWhole stays strict).
        const complete = Number.isInteger(item.bytes) && item.bytes > 0 ? isWhole(partial, item.bytes) : existsSync(partial) && statSync(partial).size > 0;
        if (why === null && complete) {
            rmSync(target, { force: true });
            renameSync(partial, target);
            return { item, state: 'fetched' };
        }
        why ??= `its size is not the ${item.bytes} bytes the live list names`;
    }
    rmSync(partial, { force: true });
    return { item, state: 'failed', why };
}

/** Runs `work` over `items`, at most `limit` at once, and resolves to the results in the items' order. */
export async function inParallel(items, limit, work) {
    const results = new Array(items.length);
    let next = 0;
    const worker = async () => {
        while (next < items.length) {
            const index = next++;
            results[index] = await work(items[index]);
        }
    };
    await Promise.all(Array.from({ length: Math.min(limit, items.length) }, worker));
    return results;
}

/** Pure: the cache folder and the book ids of the command line. */
export function optionsOf(argv, temp = tmpdir()) {
    // Slice 769 B1: a mistyped option or a --book with no id must not fetch every book (or take the option for the folder).
    const unknown = argv.find((value, index) => value.startsWith('--') && value !== BOOK_FLAG && argv[index - 1] !== BOOK_FLAG);
    if (unknown) throw new Error(`unknown option ${unknown} (only ${BOOK_FLAG} <id> and one folder are known)`);
    if (argv.some((value, index) => value === BOOK_FLAG && (argv[index + 1] === undefined || argv[index + 1].startsWith('--')))) throw new Error(`${BOOK_FLAG} needs a book id`);
    const ids = argv.filter((_, index) => argv[index - 1] === BOOK_FLAG);
    const folder = argv.find((value, index) => !value.startsWith('--') && argv[index - 1] !== BOOK_FLAG);
    return { ids, folder: folder ? resolve(folder) : join(temp, CACHE_FOLDER) };
}

async function main() {
    const { ids, folder } = optionsOf(process.argv.slice(2));
    const response = await fetch(process.env.DINO_STORIES_URL ?? DEFAULT_LIST_URL, { headers: { 'user-agent': USER_AGENT } });
    if (!response.ok) throw new Error(`the live store list answered ${response.status}`);
    const files = filesToFetch(await response.json(), ids);
    mkdirSync(folder, { recursive: true });
    let done = 0;
    const results = await inParallel(files, AT_ONCE, async (item) => {
        const result = await fetchOne(item, folder);
        console.log(`${++done}/${files.length} ${result.state} ${item.label}`);
        return result;
    });
    const failed = results.filter((result) => result.state === 'failed');
    failed.forEach(({ item, why }) => console.error(`::error::${item.label} (${item.key}) could not be read: ${oneLine(why)}`));
    console.log(`${files.length - failed.length} of ${files.length} file(s) ready in ${folder}`);
    if (failed.length > 0) process.exitCode = 1;
}

if (isEntryPoint(import.meta.url)) {
    main().catch((error) => {
        console.error(`::error::${oneLine(error.message)}`);
        process.exitCode = 1;
    });
}
