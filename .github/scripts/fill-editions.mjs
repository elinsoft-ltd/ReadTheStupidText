#!/usr/bin/env node
// Slice 806 A6: the first editions of the books that are live now. Reads the live store list (`/api/stories`) and, for every book, works out the edition its live state is (the package
// version, each sound pack with its reader fields, the preview), and which allowed schema can read which language of it.
//
// **It writes nothing unless it is given `--apply`.** No workflow, script or package.json entry passes `--apply`; the live write is the owner's go (a PR comment names the dry-run
// command). Without it the command prints, per book, the edition it would write (`would write`), and every book / language / schema with no readable copy left (`no readable copy`):
// a language of the live edition that an allowed schema cannot read, for which no older edition is known here. Rebuilding an older edition from the files still held and the committed
// pack records (the second half of A6) is not done by this command; it lists those gaps so they can be planned one by one.
//
// Usage: node .github/scripts/fill-editions.mjs [--live-file <api json>] [--allowed 1,2,3,4] [--book <id>] [--apply]
//   --apply  writes `edition-<UTC time>.json` of each named book to the private bucket (a new file; needs CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID)
import { readFileSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { EDITION_FORMAT, editionUpload, STORE_API_URL } from './publish-store-books.mjs';
import { BUCKET_NAME, wranglerArgs, wranglerCommand } from './r2-wrangler.mjs';

const DEFAULT_ALLOWED = [1, 2, 3, 4];
const PACK_FIELDS = ['version', 'bytes', 'listenSeconds', 'listenTake', 'Schema-version', 'Compatibility-Schema-Versions'];

/** Pure: whether a pack's fields say the reader `schema` reads it (no fields: reader 1 only). */
export function packReadBy(pack, schema) {
    return (pack['Schema-version'] ?? 1) === schema || (pack['Compatibility-Schema-Versions'] ?? []).includes(schema);
}

/** Pure: the edition a live list item is (no hd or quick size: the list offers those only when held, and an edition keeps the sizes it names). */
export function editionOfListItem(item) {
    const audio = Object.fromEntries(Object.entries(item.audio ?? {}).map(([language, pack]) => [language, Object.fromEntries(PACK_FIELDS.filter((field) => pack[field] !== undefined).map((field) => [field, pack[field]]))]));
    const previewAudio = Object.fromEntries(Object.entries(item.previewAudio ?? {}).map(([language, sound]) => [language, sound.version]));
    return {
        editionFormat: EDITION_FORMAT, version: item.version, formatVersion: item.schemaVersion ?? 1, bytes: item.bytes ?? null, hdBytes: item.hdBytes ?? null, quickBytes: item.quickBytes ?? null,
        preview: item.previewUrl === undefined ? null : { version: item.version, audio: previewAudio }, audio,
    };
}

/** Pure: each `{ book, language, schema }` an allowed schema cannot read in this edition (every language of every book, so none is forgotten). */
export function unreadableCopies(id, edition, allowed) {
    return Object.entries(edition.audio).flatMap(([language, pack]) => allowed.filter((schema) => !packReadBy(pack, schema)).map((schema) => ({ book: id, language, schema })));
}

/** Pure: the plan of one run over the list body: the editions it would write and the copies no allowed schema... that no schema can read. */
export function planFill(body, allowed = DEFAULT_ALLOWED, only = null) {
    if (!body || !Array.isArray(body.stories)) throw new Error('The store list has no "stories" array.');
    const books = body.stories.filter((story) => only === null || story.id === only);
    return books.map((story) => {
        const edition = editionOfListItem(story);
        return { id: story.id, title: story.title, edition, unreadable: unreadableCopies(story.id, edition, allowed) };
    });
}

/** Pure: the report lines. */
export function reportLines(plan, apply) {
    const lines = plan.map(({ id, edition }) => `${apply ? 'writing' : 'would write'} ${id}: version ${edition.version}, languages ${Object.keys(edition.audio).sort().join(' ') || 'none'}, reader fields ${Object.entries(edition.audio).map(([language, pack]) => `${language}=${pack['Schema-version'] ?? 1}`).join(' ')}`);
    const gaps = plan.flatMap(({ unreadable }) => unreadable);
    lines.push(...gaps.map(({ book, language, schema }) => `no readable copy: book ${book} language ${language} schema ${schema}`));
    lines.push(`${plan.length} book(s), ${gaps.length} language(s) an allowed schema cannot read. ${apply ? '' : 'Dry run: nothing was written.'}`.trim());
    return lines;
}

/** Writes each planned edition as a new file, only when `apply` is true. `put(upload)` is the bucket write. Returns the names written. */
export function applyFill(plan, { apply, put, now = () => new Date().toISOString(), folder }) {
    if (apply !== true) return [];
    return plan.map(({ id, edition }) => {
        const upload = editionUpload({ id }, folder, now());
        writeFileSync(upload.path, `${JSON.stringify(edition, null, 2)}\n`);
        put(upload);
        return upload.key;
    });
}

function putToBucket(upload) {
    const { command, args } = wranglerCommand(wranglerArgs(upload));
    const result = spawnSync(command, args, { stdio: 'inherit', env: process.env });
    if (result.error || result.status !== 0) throw new Error(`Upload of ${upload.key} failed.`);
}

function valueOf(args, flag) {
    const at = args.indexOf(flag);
    return at === -1 ? null : args[at + 1];
}

async function main(args) {
    const apply = args.includes('--apply');
    const file = valueOf(args, '--live-file');
    const body = file === null ? await (await fetch(`${process.env.STORE_API_URL || STORE_API_URL}?schema=latest&t=${Date.now()}`, { signal: AbortSignal.timeout(60_000) })).json() : JSON.parse(readFileSync(file, 'utf8'));
    const allowed = (valueOf(args, '--allowed') ?? DEFAULT_ALLOWED.join(',')).split(',').map(Number).filter((n) => Number.isInteger(n) && n > 0);
    const plan = planFill(body, allowed, valueOf(args, '--book'));
    for (const line of reportLines(plan, apply)) console.log(line);
    if (!apply) return;
    if (!process.env.CLOUDFLARE_API_TOKEN || !process.env.CLOUDFLARE_ACCOUNT_ID) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are required to write.');
    const folder = mkdtempSync(join(tmpdir(), 'fill-editions-'));
    try {
        console.log(`wrote ${applyFill(plan, { apply, put: putToBucket, folder }).length} edition file(s) to ${BUCKET_NAME}`);
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

if (isEntryPoint(import.meta.url)) {
    main(process.argv.slice(2)).catch((error) => {
        console.error(`::error::${error instanceof Error ? error.message : String(error)}`);
        process.exitCode = 1;
    });
}
