#!/usr/bin/env node
// Slice 839 part C: Sonos asks for `/api/stories/<id>/cover?sq=1` and must get a square picture. The Worker has no image service, so the book publish
// pipeline makes the square: this script cuts the centre square of every live book's cover with ImageMagick and uploads it as
// `dinoreader/stories/<id>/cover-square.jpg`, beside the cover. The Worker (worker/sonos-art.ts) serves that file for `cover?sq=1`, else the uncut cover.
//
// Input: only the live store list (STORE_API_URL, default the address the other scripts use). Output: at most one key per book, `cover-square.jpg`.
// It never removes anything and never writes another key. An upload happens only when the live `?sq=1` answer differs from the new square, so a second run
// uploads nothing and a replaced cover gets a new square. One failed book does not stop the others; the exit code is 1 at the end and names them.
//
// Usage: node .github/scripts/publish-square-covers.mjs [--dry-run]     (env: STORE_API_URL, CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID unless --dry-run)
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { STORY_ID_PATTERN, storySquareCoverKey } from '../../worker/download-keys.mjs';
import { STORE_API_URL } from './publish-store-books.mjs';
import { wranglerArgs, wranglerCommand } from './r2-wrangler.mjs';

export const FETCH_TIMEOUT_MS = 30_000;
export const MAX_COVER_BYTES = 8 * 1024 * 1024;
export const UPLOAD_TRIES = 3;
/** A tool (ImageMagick, wrangler) that runs longer than this is killed, so one hung call cannot hold the publish job (review 1 #2). */
export const TOOL_TIMEOUT_MS = 90_000;
export const SQUARE_CONTENT_TYPE = 'image/jpeg';
const JPEG_MAGIC = [0xff, 0xd8, 0xff];
const COVER_PATH = /^\/api\/stories\/([^/]+)\/cover$/;

/** Pure: whether the bytes start like a JPEG file. */
export function looksLikeJpeg(bytes) {
    return bytes.length > JPEG_MAGIC.length && JPEG_MAGIC.every((value, index) => bytes[index] === value);
}

/**
 * Pure: the cover address of one story of the list, or null when it is not a plain cover of that story on the list's own host.
 * The id must have the shape of a story id and be the id in the path; the address is never built from anything else.
 */
export function coverAddressOf(story, listUrl) {
    if (!story || typeof story.id !== 'string' || !STORY_ID_PATTERN.test(story.id) || typeof story.coverUrl !== 'string' || story.coverUrl === '') return null;
    let cover;
    try {
        cover = new URL(story.coverUrl, listUrl);
    } catch {
        return null; // no-fallback: an address that does not parse has no cover to cut
    }
    const base = new URL(listUrl);
    if (cover.origin !== base.origin || COVER_PATH.exec(cover.pathname.replace(/^\/dino(?=\/api\/)/, ''))?.[1] !== story.id) return null;
    return cover;
}

/** The same cover address asking for the square copy. */
export function squareAddressOf(cover) {
    const square = new URL(cover);
    square.searchParams.set('sq', '1');
    return square;
}

export function sameBytes(left, right) {
    return left.length === right.length && Buffer.compare(left, right) === 0;
}

async function fetchBytes(fetchImpl, url) {
    const response = await fetchImpl(url.toString(), { headers: { 'Cache-Control': 'no-cache' }, redirect: 'error', signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (response.status !== 200) throw new Error(`${url.pathname} answered ${response.status}`);
    const bytes = Buffer.from(await response.arrayBuffer());
    if (bytes.length > MAX_COVER_BYTES) throw new Error(`${url.pathname} is over ${MAX_COVER_BYTES} bytes`);
    return bytes;
}

/** One book: the uncut cover, the square cut of it, the live `?sq=1` answer; uploads only when they differ. Returns 'uploaded', 'same' or 'dry'. */
export async function squareOneBook(story, { listUrl, fetchImpl, cut, upload, dryRun }) {
    const cover = coverAddressOf(story, listUrl);
    if (cover === null) return 'skipped';
    const uncut = await fetchBytes(fetchImpl, cover);
    if (!looksLikeJpeg(uncut)) throw new Error('the cover is not a JPEG file');
    const square = await cut(uncut);
    if (!looksLikeJpeg(square)) throw new Error('the cut square is not a JPEG file');
    const live = await fetchBytes(fetchImpl, squareAddressOf(cover));
    if (sameBytes(live, square)) return 'same';
    if (dryRun) return 'dry';
    await upload(storySquareCoverKey(story.id), square);
    return 'uploaded';
}

/** Every story of the list with a `coverUrl`. One failed book is recorded and the others go on. */
export async function publishSquareCovers({ listUrl, fetchImpl, cut, upload, dryRun = false, log = console.log }) {
    const response = await fetchImpl(`${listUrl}?schema=latest&t=${Date.now()}`, { headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (response.status !== 200) throw new Error(`The store list answered ${response.status}.`);
    const body = await response.json();
    if (!body || !Array.isArray(body.stories)) throw new Error('The store list has no "stories" array.');
    const result = { uploaded: [], same: [], dry: [], skipped: [], failed: [] };
    for (const story of body.stories) {
        const id = typeof story?.id === 'string' && STORY_ID_PATTERN.test(story.id) ? story.id : 'invalid-id';
        if (!story?.coverUrl) continue;
        try {
            const outcome = await squareOneBook(story, { listUrl, fetchImpl, cut, upload, dryRun });
            result[outcome === 'uploaded' ? 'uploaded' : outcome].push(id);
            log(`${id}: ${outcome}`);
        } catch (error) {
            result.failed.push({ id, reason: error instanceof Error ? error.message : String(error) });
            log(`::error::${id}: no square cover (${error instanceof Error ? error.message : String(error)})`);
        }
    }
    return result;
}

// ---- The real tools: ImageMagick for the cut, wrangler for the upload ----

function run(command, args, options = {}) {
    return spawnSync(command, args, { encoding: 'buffer', maxBuffer: 64 * 1024 * 1024, timeout: TOOL_TIMEOUT_MS, killSignal: 'SIGKILL', ...options });
}

/** The ImageMagick commands present: `magick` (version 7) or `convert` and `identify` (version 6). */
export function imageMagickCommands(probe = (command) => run(command, ['-version']).status === 0) {
    if (probe('magick')) return { convert: ['magick'], identify: ['magick', 'identify'] };
    if (probe('convert') && probe('identify')) return { convert: ['convert'], identify: ['identify'] };
    throw new Error('ImageMagick (magick, or convert and identify) is not installed.');
}

/** Pure: the convert arguments that cut the centre `side` x `side` square and strip every profile and comment, so the same input gives the same bytes. */
export function cutArguments(input, output, side) {
    return [input, '-gravity', 'center', '-crop', `${side}x${side}+0+0`, '+repage', '-strip', '-quality', '90', `jpeg:${output}`];
}

/** Pure: the side of the centre square of a picture whose `identify -format "%w %h"` said `text`. */
export function squareSideOf(text) {
    const [width, height] = text.trim().split(/\s+/).map(Number);
    if (!Number.isInteger(width) || !Number.isInteger(height) || width < 1 || height < 1) throw new Error(`unreadable picture size "${text.trim().slice(0, 40)}"`);
    return Math.min(width, height);
}

/** The cutter: temp files with fixed names inside a fresh temp folder (never named from a story id or address). */
export function imageMagickCutter(commands = imageMagickCommands(), folder = mkdtempSync(join(tmpdir(), 'square-covers-'))) {
    const input = join(folder, 'in.jpg');
    const output = join(folder, 'out.jpg');
    const cutter = async (bytes) => {
        writeFileSync(input, bytes);
        const [identify, ...identifyHead] = commands.identify;
        const size = run(identify, [...identifyHead, '-format', '%w %h', `${input}[0]`]);
        if (size.status !== 0) throw new Error(`identify failed: ${String(size.stderr).slice(0, 200)}`);
        const [convert, ...convertHead] = commands.convert;
        const cut = run(convert, [...convertHead, ...cutArguments(`${input}[0]`, output, squareSideOf(String(size.stdout)))]);
        if (cut.status !== 0) throw new Error(`convert failed: ${String(cut.stderr).slice(0, 200)}`);
        return readFileSync(output);
    };
    cutter.folder = folder;
    return cutter;
}

/** The uploader: one `wrangler r2 object put` of the bytes under the key, tried UPLOAD_TRIES times. Wrangler's output stays out of the log (it may name the account). */
export function wranglerUploader(folder, spawn = spawnSync, commandOf = wranglerCommand) {
    const path = join(folder, 'upload.jpg');
    return async (key, bytes) => {
        writeFileSync(path, bytes);
        const { command, args } = commandOf(wranglerArgs({ key, path, contentType: SQUARE_CONTENT_TYPE }));
        let status = null;
        for (let attempt = 1; attempt <= UPLOAD_TRIES; attempt++) {
            status = spawn(command, args, { encoding: 'utf8', env: process.env, maxBuffer: 1024 * 1024, timeout: TOOL_TIMEOUT_MS, killSignal: 'SIGKILL' }).status;
            if (status === 0) return;
        }
        throw new Error(`the upload of ${key} failed after ${UPLOAD_TRIES} tries (wrangler exited ${status})`);
    };
}

/** Pure: the closing line and the exit code of a run. */
export function summaryOf(result, dryRun) {
    const counts = `${result.uploaded.length} uploaded, ${result.dry.length} would be uploaded, ${result.same.length} already the same, ${result.skipped.length} skipped, ${result.failed.length} failed`;
    const names = result.failed.map((entry) => entry.id).join(', ');
    return { line: `Square covers${dryRun ? ' (dry run)' : ''}: ${counts}${names === '' ? '' : `. Failed: ${names}`}`, exitCode: result.failed.length === 0 ? 0 : 1 };
}

async function main(args, env) {
    const dryRun = args.includes('--dry-run');
    if (!dryRun && (!env.CLOUDFLARE_API_TOKEN || !env.CLOUDFLARE_ACCOUNT_ID)) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are required, so no square cover was made.');
    const cut = imageMagickCutter();
    try {
        const listUrl = (env.STORE_API_URL || STORE_API_URL).replace(/\/+$/, '');
        const result = await publishSquareCovers({ listUrl, fetchImpl: fetch, cut, upload: wranglerUploader(cut.folder), dryRun });
        const summary = summaryOf(result, dryRun);
        console.log(summary.line);
        return summary.exitCode;
    } finally {
        rmSync(cut.folder, { recursive: true, force: true });
    }
}

if (isEntryPoint(import.meta.url)) {
    try {
        process.exitCode = await main(process.argv.slice(2), process.env);
    } catch (error) {
        console.error(`::error::${error instanceof Error ? error.message : String(error)}`);
        process.exitCode = 1;
    }
}
