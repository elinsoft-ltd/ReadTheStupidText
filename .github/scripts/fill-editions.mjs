#!/usr/bin/env node
// Slice 806 A6: the first editions of the books that are live now. Reads the live store list (`/api/stories`) and, for every book, works out the edition its live state is (the package
// version, each sound pack with its reader fields, the preview), and which allowed schema can read which language of it.
//
// **It writes nothing unless it is given `--apply`.** No workflow, script or package.json entry passes `--apply`; the live write is the owner's go (a PR comment names the dry-run
// command). Without it the command prints, per book, the edition it would write (`would write`), and every book / language / schema with no readable copy left (`no readable copy`):
// a language of the live edition that an allowed schema cannot read and no older edition reads either, with why.
// With `--content-repo <dir>` and a held-files source (`--held-file <json>` or `--held-from-bucket`) it also plans OLDER editions (older-editions.mjs): the newest earlier state of a book,
// from the committed pack records in the content repo's history, that a schema reads and whose every file is still held (`would write older edition`).
//
// Usage: node .github/scripts/fill-editions.mjs [--live-file <api json>] [--allowed 1,2,3,4] [--book <id>] [--content-repo <dir>] [--held-file <json> | --held-from-bucket] [--report <file>] [--apply]
//   --held-from-bucket  lists the private downloads bucket, read-only (CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID); --held-file repeats a run from a saved listing
//   --report <file>     also writes the printed lines to that file
//   --apply  writes `edition-<UTC time>.json` of each named book to the private bucket (a new file; needs CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID)
import { readFileSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { heldFromJson, isoOfStamp, listHeldFromBucket, planOlderEditions, readStates, stemsById } from './older-editions.mjs';
import { EDITION_FORMAT, editionStamp, editionUpload, STORE_API_URL } from './publish-store-books.mjs';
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
export function planFill(body, allowed = DEFAULT_ALLOWED, only = null, older = null) {
    if (!body || !Array.isArray(body.stories)) throw new Error('The store list has no "stories" array.');
    const books = body.stories.filter((story) => only === null || story.id === only);
    return books.map((story) => {
        const edition = editionOfListItem(story);
        const base = { id: story.id, title: story.title, edition };
        return older === null ? { ...base, older: [], unreadable: unreadableCopies(story.id, edition, allowed) } : withOlder(base, story, allowed, older);
    });
}

/** Pure: the book's plan with its older editions (A6) and the copies no edition reads. `older` is `{ now, held: { id: held }, stems: { id: stem }, states(stem) }`: a book with no held listing or no stem has none. */
function withOlder(base, story, allowed, older) {
    const id = String(story.id).toLowerCase();
    const held = older.held[id];
    const stem = older.stems[id];
    const haveEditions = held !== undefined && held.editions.length > 0;
    const unreadable = unreadableCopies(story.id, base.edition, allowed);
    if (unreadable.length === 0) return { ...base, haveEditions, older: [], unreadable };
    const why = held === undefined ? 'the bucket listing has no folder for this book' : stem === undefined ? 'the content repo has no book with this id' : null;
    if (why !== null) return { ...base, haveEditions, older: [], unreadable: unreadable.map((gap) => ({ ...gap, why })) };
    const plan = planOlderEditions({ id: story.id, live: base.edition, liveId: editionStamp(older.now), paid: story.access === 'paid', states: older.states(stem), held, allowed, now: older.now });
    return { ...base, haveEditions, older: plan.write, unreadable: plan.left };
}

/** Pure: the report lines. */
export function reportLines(plan, apply) {
    const lines = plan.map(({ id, edition, haveEditions }) => haveEditions ? `skip ${id}: the folder already holds edition files, nothing is written (a rerun never adds a second set)` : `${apply ? 'writing' : 'would write'} ${id}: version ${edition.version}, languages ${Object.keys(edition.audio).sort().join(' ') || 'none'}, reader fields ${Object.entries(edition.audio).map(([language, pack]) => `${language}=${pack['Schema-version'] ?? 1}`).join(' ')}`);
    const olderLines = plan.flatMap(({ id, older }) => older.map(({ id: editionId, edition, from }) => `${apply ? 'writing' : 'would write'} older edition ${id} edition-${editionId}.json: version ${edition.version}, languages ${Object.keys(edition.audio).sort().join(' ')}, sound versions ${Object.entries(edition.audio).map(([language, pack]) => `${language}=${pack.version}`).join(' ')}, from content commit ${from}`));
    lines.push(...olderLines);
    const gaps = plan.flatMap(({ unreadable }) => unreadable);
    lines.push(...gaps.map(({ book, language, schema, why }) => `no readable copy: book ${book} language ${language} schema ${schema}${why ? ` (${why})` : ''}`));
    lines.push(`${plan.length} book(s), ${olderLines.length} older edition(s), ${gaps.length} language(s) an allowed schema still cannot read. ${apply ? '' : 'Dry run: nothing was written.'}`.trim());
    return lines;
}

/** Writes each planned edition as a new file, only when `apply` is true. `put(upload)` is the bucket write. Returns the names written. */
export function applyFill(plan, { apply, put, now = () => new Date().toISOString(), folder }) {
    if (apply !== true) return [];
    const send = (id, edition, time) => {
        const upload = editionUpload({ id }, folder, time);
        writeFileSync(upload.path, `${JSON.stringify(edition, null, 2)}\n`);
        put(upload);
        return upload.key;
    };
    // today's edition first (a failure between the two never leaves a book with older editions and no live one, which a rerun would skip for good), then the older ones, each named by its own older id
    const todays = plan.filter(({ haveEditions }) => !haveEditions).map(({ id, edition }) => send(id, edition, now()));
    return [...todays, ...plan.flatMap(({ id, older }) => older.map((one) => send(id, one.edition, isoOfStamp(one.id))))];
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

/** The sources of the older editions (A6), or null when `--content-repo` is not given. A source that cannot be read throws: nothing is planned on a guess. */
async function olderSources(args) {
    const repo = valueOf(args, '--content-repo');
    if (repo === null) return null;
    const heldFile = valueOf(args, '--held-file');
    if (heldFile === null && !args.includes('--held-from-bucket')) throw new Error('--content-repo needs --held-file <json> or --held-from-bucket.');
    const held = heldFile === null ? heldFromJson(await listHeldFromBucket(process.env)) : heldFromJson(JSON.parse(readFileSync(heldFile, 'utf8')));
    const cache = new Map();
    const states = (stem) => (cache.has(stem) ? cache.get(stem) : cache.set(stem, readStates(repo, stem)).get(stem));
    return { now: new Date().toISOString(), held, stems: stemsById(repo), states };
}

async function main(args) {
    const apply = args.includes('--apply');
    const file = valueOf(args, '--live-file');
    const body = file === null ? await (await fetch(`${process.env.STORE_API_URL || STORE_API_URL}?schema=latest&t=${Date.now()}`, { signal: AbortSignal.timeout(60_000) })).json() : JSON.parse(readFileSync(file, 'utf8'));
    const allowed = (valueOf(args, '--allowed') ?? DEFAULT_ALLOWED.join(',')).split(',').map(Number).filter((n) => Number.isInteger(n) && n > 0);
    const older = await olderSources(args);
    if (apply && older === null) throw new Error('--apply needs --content-repo and a held-files source (--held-file or --held-from-bucket), so a book that already has editions is never written twice.');
    const plan = planFill(body, allowed, valueOf(args, '--book'), older);
    const lines = reportLines(plan, apply);
    for (const line of lines) console.log(line);
    if (valueOf(args, '--report') !== null) writeFileSync(valueOf(args, '--report'), `${lines.join('\n')}\n`);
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
