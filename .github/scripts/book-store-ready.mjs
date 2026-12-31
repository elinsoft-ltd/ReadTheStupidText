#!/usr/bin/env node
/**
 * Slice 662: is a paid Dino book's sale product really buyable in every store? Read-only: it never creates, changes or submits anything.
 *
 *   node .github/scripts/book-store-ready.mjs <stem> [<stem> ...] [--content <folder>]
 *
 * One line per store and book: `ready`, `missing` or `waiting for Apple review`; exit 1 when a book is not ready.
 * Slice 793: a book that is not on the closed list of books-sold-one-by-one.mjs has no product (`subscription only, no product`); it is never asked for in a store and never makes the run fail.
 *   Google Play: the one-time product has an ACTIVE buy option.   App Store: the in-app purchase is APPROVED (waiting for review / in review is "waiting for Apple review").
 *   Microsoft: the add-on is in Partner Center's list. Partner Center refuses that list once a subscription add-on exists (Slice 492); then the add-on is `unverified`. Microsoft's line is information only: it never holds a book back (Play and the App Store decide)
 *   (an unfinished add-on makes the book's store-products.mjs run fail instead; set MICROSOFT_ADDON_IDS and the public catalog price is read here).
 * Env (as store-products.mjs): DINOREADER_PLAY_SERVICE_ACCOUNT_JSON, ASC_API_KEY_P8_BASE64, ASC_API_KEY_ID, ASC_API_ISSUER_ID, MS_SUBMISSION_TENANT_ID, MS_SUBMISSION_CLIENT_ID, MS_SUBMISSION_CLIENT_SECRET.
 * The new-books push uses `readinessOrHeld`.
 */

import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

import { APPS } from './ios-review-cadence.mjs';
import { accessOf } from './publish-store-books.mjs';
import {
    NO_PRODUCT, PlayStage, appleClientFromEnv, googleToken, isEntryScript, microsoftAddOnMap, microsoftKnownIds, microsoftLivePrice, microsoftRequest, microsoftToken, normalProductId, playProductStage, playRequest,
} from './store-products.mjs';

export const Verdict = { Ready: 'ready', Missing: 'missing', Waiting: 'waiting for Apple review', Unverified: 'unverified' };
export const StoreName = { Google: 'Google Play', Apple: 'App Store', Microsoft: 'Microsoft' };
const APPLE_APPROVED = 'APPROVED';
const APPLE_WAITING = new Set(['WAITING_FOR_REVIEW', 'IN_REVIEW']);
const DEFAULT_CONTENT_ROOT = 'content/dino';
const MS_CATALOG = 'https://displaycatalog.mp.microsoft.com/v7.0/products';

/** Pure: Play's verdict from the product's GET answer (`null` = no such product). */
export function playVerdict(product) {
    return product !== null && playProductStage(product) === PlayStage.Active ? Verdict.Ready : Verdict.Missing;
}

/** Pure: Apple's verdict from the in-app purchase's state (`undefined` = no such product): approved is ready, queued for or in review is waiting, anything else (not submitted yet, rejected) is missing. */
export function appleVerdict(state) {
    if (state === APPLE_APPROVED) return Verdict.Ready;
    return APPLE_WAITING.has(state) ? Verdict.Waiting : Verdict.Missing;
}

/** Pure: Microsoft's verdict. `listed` is the add-on map (with `listUnavailable` when Partner Center refused the list); `livePrice` is the public catalog price when a Store id is known, else undefined. */
export function microsoftVerdict(productId, listed, livePrice) {
    if (listed.listUnavailable !== true) return listed.has(normalProductId(productId)) ? Verdict.Ready : Verdict.Missing;
    if (livePrice === undefined) return Verdict.Unverified;
    return livePrice === null ? Verdict.Missing : Verdict.Ready;
}

/** Pure: a book is held back unless Play and the App Store are ready. Microsoft's verdict is printed for information only (an unfinished add-on fails its book's products run instead, Slice 662). */
export function isReady(verdicts) {
    return verdicts.google === Verdict.Ready && verdicts.apple === Verdict.Ready;
}

/** Pure: the report lines of one product, one per store, naming what is missing. */
export function linesFor(productId, verdicts) {
    const store = { google: StoreName.Google, apple: StoreName.Apple, microsoft: StoreName.Microsoft };
    return Object.entries(store).map(([key, name]) => `  ${name}: ${verdicts[key]} (${productId})`);
}

/** Pure: the product id a stem is sold under, as store-products.mjs derives it (`info` is the book.json, null for a book with none); undefined for a book with no product (Slice 793). */
export function productIdOf(stem, info) {
    return accessOf(info, stem, { storeSafe: true }).productId;
}

/** Pure: whether a book.json makes the book free (a free book needs no product). */
export function isFreeBook(info) {
    return info?.access === 'free';
}

/** Pure: the report's first line of one book; `entry` is its readiness, undefined for a book with no product to ask for. */
export function bookLine(stem, info, entry) {
    if (isFreeBook(info)) return `${stem}: free, no product needed`;
    if (entry === undefined) return `${stem}: ${NO_PRODUCT}`;
    return `${stem}: ${entry.ready ? 'ready' : 'NOT READY'}`;
}

async function playProduct(token, productId, request) {
    const answer = await request(token, 'GET', `oneTimeProducts/${encodeURIComponent(productId)}`);
    if (answer.status === 404) return null;
    if (!answer.ok || answer.nonJson === true) throw new Error(`Google Play look up ${productId}: HTTP ${answer.status}`);
    return answer.json;
}

async function appleState(asc, productId) {
    const response = await asc.get(`/v1/apps/${APPS.dino.id}/inAppPurchasesV2?filter[productId]=${encodeURIComponent(productId)}`);
    if (!response.ok) throw new Error(`App Store look up ${productId}: HTTP ${response.status}`);
    return (response.json?.data ?? [])[0]?.attributes?.state;
}

async function microsoftPrice(storeId, fetchFn) {
    const response = await fetchFn(`${MS_CATALOG}/${encodeURIComponent(storeId)}?market=US&languages=en-us`);
    if (!response.ok) return null;
    return microsoftLivePrice(await response.json());
}

/** Opens the three read-only clients once. */
export async function openReaders(env = process.env, fetchFn = fetch) {
    const google = await googleToken();
    const asc = appleClientFromEnv();
    return {
        google: (id) => playProduct(google, id, playRequest).then(playVerdict),
        apple: (id) => appleState(asc, id).then(appleVerdict),
        microsoft: microsoftReader(env, fetchFn),
    };
}

/** Microsoft is information only (Slice 662): it opens on first use, once, and any failure (token, add-on list, MICROSOFT_ADDON_IDS) is `unverified`, never a thrown error. `open` is injected for tests. */
export function microsoftReader(env, fetchFn, open = async () => ({ listed: await microsoftAddOnMap(await microsoftToken(), microsoftRequest), known: microsoftKnownIds(env) })) {
    let opened;
    return async (id) => {
        try {
            opened ??= open();
            const { listed, known } = await opened;
            return microsoftVerdict(id, listed, known.has(normalProductId(id)) ? await microsoftPrice(known.get(normalProductId(id)), fetchFn) : undefined);
        } catch {
            // no-fallback: Microsoft never holds a book; the verdict says it could not be checked
            return Verdict.Unverified;
        }
    };
}

/** `Map<productId, { ready, verdicts, lines }>`; a store that cannot be read counts as `missing` with the error in its line, so a failed read never lists a book. `readers` is injected for tests. */
export async function readinessOfProducts(productIds, readers) {
    const result = new Map();
    for (const id of productIds) {
        const verdicts = {};
        for (const key of ['google', 'apple', 'microsoft']) verdicts[key] = await readers[key](id).catch((error) => `${Verdict.Missing}, could not be read: ${error.message}`);
        result.set(id, { ready: isReady(verdicts), verdicts, lines: linesFor(id, verdicts) });
    }
    return result;
}

/**
 * Like `readinessOfProducts`, but a store that cannot be opened (a missing secret, a token outage, a Partner Center error) never throws: every product is then not ready, with the error in its lines,
 * so the callers hold the new paid books and go on with the rest (Slice 662). `open` is injected for tests.
 */
export async function readinessOrHeld(productIds, open = openReaders) {
    try {
        return await readinessOfProducts(productIds, await open());
    } catch (error) {
        const lines = [`  the stores could not be read, so the book is held: ${error.message}`];
        return new Map(productIds.map((id) => [id, { ready: false, verdicts: {}, lines }]));
    }
}

function readBookJson(root, stem) {
    const path = join(root, stem, 'book.json');
    return existsSync(path) ? JSON.parse(readFileSync(path, 'utf8')) : null;
}

async function main() {
    const args = process.argv.slice(2);
    const rootAt = args.indexOf('--content');
    const root = rootAt === -1 ? DEFAULT_CONTENT_ROOT : args[rootAt + 1];
    const stems = args.filter((arg, i) => !arg.startsWith('--') && (rootAt === -1 || i !== rootAt + 1));
    if (stems.length === 0) throw new Error('usage: book-store-ready.mjs <stem> [<stem> ...] [--content <folder>]');
    const infos = new Map(stems.map((stem) => [stem, readBookJson(root, stem)]));
    const ids = new Map(stems.filter((stem) => !isFreeBook(infos.get(stem))).map((stem) => [stem, productIdOf(stem, infos.get(stem))]).filter(([, id]) => id !== undefined));
    const readiness = ids.size === 0 ? new Map() : await readinessOfProducts([...ids.values()], await openReaders());
    let notReady = false;
    for (const stem of stems) {
        const entry = readiness.get(ids.get(stem));
        console.log(bookLine(stem, infos.get(stem), entry));
        if (entry !== undefined) entry.lines.forEach((line) => console.log(line));
        notReady ||= entry !== undefined && !entry.ready;
    }
    if (notReady) process.exitCode = 1;
}

if (isEntryScript(import.meta.url)) {
    main().catch((error) => {
        console.error(`book-store-ready: ${error.message}`);
        process.exitCode = 1;
    });
}
