import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { Verdict, appleVerdict, bookLine, isFreeBook, isReady, linesFor, microsoftVerdict, playVerdict, microsoftReader, productIdOf, readinessOfProducts, readinessOrHeld } from './book-store-ready.mjs';

const SCRIPT = fileURLToPath(new URL('./book-store-ready.mjs', import.meta.url));
const ACTIVE = { purchaseOptions: [{ purchaseOptionId: 'buy', state: 'ACTIVE' }] };
const DRAFT = { purchaseOptions: [{ purchaseOptionId: 'buy', state: 'DRAFT' }] };

test('Play: only an active buy option is ready', () => {
    assert.equal(playVerdict(ACTIVE), Verdict.Ready);
    assert.equal(playVerdict(DRAFT), Verdict.Missing);
    assert.equal(playVerdict({}), Verdict.Missing);
    assert.equal(playVerdict(null), Verdict.Missing);
});

test('App Store: approved is ready, queued or in review is waiting, anything else is missing', () => {
    assert.equal(appleVerdict('APPROVED'), Verdict.Ready);
    assert.equal(appleVerdict('WAITING_FOR_REVIEW'), Verdict.Waiting);
    assert.equal(appleVerdict('IN_REVIEW'), Verdict.Waiting);
    for (const state of ['READY_TO_SUBMIT', 'MISSING_METADATA', 'REJECTED', undefined]) assert.equal(appleVerdict(state), Verdict.Missing, String(state));
});

test('Microsoft: a list answers present or missing; a refused list is unverified unless a live price is known', () => {
    const listed = Object.assign(new Map([['uk.sirous.dinoreader.book.a', 'X']]), { listUnavailable: false });
    assert.equal(microsoftVerdict('UK.Sirous.Dinoreader.Book.A', listed, undefined), Verdict.Ready);
    assert.equal(microsoftVerdict('uk.sirous.dinoreader.book.b', listed, undefined), Verdict.Missing);
    const refused = Object.assign(new Map(), { listUnavailable: true });
    assert.equal(microsoftVerdict('x', refused, undefined), Verdict.Unverified);
    assert.equal(microsoftVerdict('x', refused, { currency: 'USD', price: 0.99 }), Verdict.Ready);
    assert.equal(microsoftVerdict('x', refused, null), Verdict.Missing);
});

test('a book is ready when Play and the App Store are ready; Microsoft is information only', () => {
    const ok = { google: Verdict.Ready, apple: Verdict.Ready, microsoft: Verdict.Ready };
    assert.equal(isReady(ok), true);
    assert.equal(isReady({ ...ok, microsoft: Verdict.Unverified }), true, 'Microsoft is information only');
    assert.equal(isReady({ ...ok, microsoft: Verdict.Missing }), true);
    assert.equal(isReady({ ...ok, apple: Verdict.Waiting }), false);
    assert.equal(isReady({ ...ok, google: Verdict.Missing }), false);
});

test('the report has one line per store naming the product', () => {
    const lines = linesFor('p.id', { google: Verdict.Ready, apple: Verdict.Waiting, microsoft: Verdict.Missing });
    assert.deepEqual(lines, ['  Google Play: ready (p.id)', '  App Store: waiting for Apple review (p.id)', '  Microsoft: missing (p.id)']);
});

test('product id and free books follow store-products.mjs', () => {
    assert.equal(productIdOf('destination-seagull-island', null), 'uk.sirous.dinoreader.book.destination_seagull_island');
    assert.equal(productIdOf('goldilocks', { productId: ' own.id ' }), 'own.id');
    assert.equal(isFreeBook({ access: 'free' }), true);
    assert.equal(isFreeBook(null), false);
});

test('Slice 793: a book that is not on the closed list has no product, is said to be subscription only, and exits 0 without opening a store', () => {
    assert.equal(productIdOf('fox-and-crow', { productId: 'own.id' }), undefined);
    assert.equal(bookLine('fox-and-crow', null, undefined), 'fox-and-crow: subscription only, no product');
    assert.equal(bookLine('lion-and-mouse', { access: 'free' }, undefined), 'lion-and-mouse: free, no product needed');
    assert.equal(bookLine('goldilocks', null, { ready: true }), 'goldilocks: ready');
    assert.equal(bookLine('goldilocks', null, { ready: false }), 'goldilocks: NOT READY');
    const env = { PATH: process.env.PATH, SystemRoot: process.env.SystemRoot }; // no store keys: opening a store would fail the run
    const run = spawnSync(process.execPath, [SCRIPT, 'fox-and-crow', '--content', 'no-such-folder'], { env, encoding: 'utf8' });
    assert.equal(run.status, 0, run.stderr);
    assert.equal(run.stdout.trim(), 'fox-and-crow: subscription only, no product');
});

test('readiness: held and ready books, and a store that cannot be read counts as missing', async () => {
    const readers = {
        google: async (id) => { if (id === 'broken') throw new Error('HTTP 500'); return Verdict.Ready; },
        apple: async (id) => (id === 'held' ? Verdict.Waiting : Verdict.Ready),
        microsoft: async () => Verdict.Ready,
    };
    const result = await readinessOfProducts(['ok', 'held', 'broken'], readers);
    assert.equal(result.get('ok').ready, true);
    assert.equal(result.get('held').ready, false);
    assert.match(result.get('held').lines.join('\n'), /App Store: waiting for Apple review/);
    assert.equal(result.get('broken').ready, false);
    assert.match(result.get('broken').lines.join('\n'), /could not be read: HTTP 500/);
});

test('Slice 662: a Microsoft failure (token, list, add-on ids) is "unverified", opens once, and never holds a book', async () => {
    let opens = 0;
    const failing = microsoftReader({}, fetch, async () => { opens += 1; throw new Error('503'); });
    assert.equal(await failing('a'), Verdict.Unverified);
    assert.equal(await failing('b'), Verdict.Unverified);
    assert.equal(opens, 1);
    const listed = Object.assign(new Map([['uk.sirous.dinoreader.book.a', 'X']]), { listUnavailable: false });
    assert.equal(await microsoftReader({}, fetch, async () => ({ listed, known: new Map() }))('uk.sirous.dinoreader.book.a'), Verdict.Ready);
    const readers = { google: async () => Verdict.Ready, apple: async () => Verdict.Ready, microsoft: failing };
    assert.equal((await readinessOfProducts(['a'], readers)).get('a').ready, true);
});

test('Slice 662: a store that cannot be opened holds every product with the error, and never throws', async () => {
    const held = await readinessOrHeld(['a', 'b'], async () => { throw new Error('token outage'); });
    for (const id of ['a', 'b']) {
        assert.equal(held.get(id).ready, false);
        assert.match(held.get(id).lines.join('\n'), /could not be read, so the book is held: token outage/);
    }
    const readers = { google: async () => Verdict.Ready, apple: async () => Verdict.Ready, microsoft: async () => Verdict.Ready };
    assert.equal((await readinessOrHeld(['a'], async () => readers)).get('a').ready, true);
});
