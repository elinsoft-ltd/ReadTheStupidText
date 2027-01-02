// Run: node --test .github/scripts/book-prices.test.mjs (Slice 786 E5: the daily price job). Fake clients only: nothing here calls a store or the Worker.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import {
    appleCountries, appleRows, countryEntry, euNotes, googleCountries, googleOfferMicros, main, microsOfMoney, microsOfText, microsoftMarket,
    planNormal, planOffers, planProduct, readApple, readGoogle, readMicrosoft, runAll, workerClient,
} from './book-prices.mjs';
import { twoLetterCountry } from './book-prices-countries.mjs';

const BOOK = 'uk.sirous.dinoreader.book.moon_fox';
const TODAY = '2027-01-10';
const row = (country, type, from, to, micros) => ({ product_id: BOOK, country_code: country, price_type: type, valid_from: from, valid_to: to, amount_micros: micros });
const silent = () => ({ note() {}, warning() {}, error() {}, flush() {} });
const recording = () => { const out = { notes: [], warnings: [], errors: [] }; return { out, note: (t) => out.notes.push(t), warning: (t) => out.warnings.push(t), error: (t) => out.errors.push(t), flush() {} }; };

// ---- E5: an offer with dates becomes one offer row beside the normal one ----

test('an Apple offer with dates becomes one offer row beside the normal row', () => {
    const rows = [
        { territory: 'GBR', currency: 'GBP', price: '0.99', start: null, end: null },
        { territory: 'GBR', currency: 'GBP', price: '0.49', start: '2027-01-05', end: '2027-01-20' },
    ];
    const { read } = appleCountries(rows, TODAY);
    const plan = planProduct(new Map([['GB', read.get('GB')]]), [], new Map(), TODAY);
    assert.deepEqual(plan.countries, [{ country_code: 'GB', currency_code: 'GBP' }]);
    assert.deepEqual(plan.prices, [
        { country_code: 'GB', price_type: 'normal', valid_from: TODAY, valid_to: null, amount_micros: 990000 },
        { country_code: 'GB', price_type: 'offer', valid_from: '2027-01-05', valid_to: '2027-01-20', amount_micros: 490000 },
    ]);
});

test('an offer that is not cheaper than the normal price is no offer row', () => {
    const rows = planOffers('GB', [{ from: '2027-01-05', to: '2027-01-20', micros: 990000 }], 990000, [], TODAY);
    assert.deepEqual(rows, []);
});

test('an offer that ended is no longer current: no row for it, and an open stored one is ended', () => {
    assert.deepEqual(planOffers('GB', [{ from: '2026-12-01', to: '2026-12-31', micros: 490000 }], 990000, [], TODAY), []);
    const stored = [row('GB', 'offer', '2027-01-05', null, 490000)];
    const ended = planOffers('GB', [], 990000, stored, TODAY);
    assert.equal(ended.length, 1);
    assert.equal(ended[0].valid_to, TODAY, 'gone from the store before its end: ended on that day');
    assert.equal(ended[0].amount_micros, 490000);
});

test('an unchanged offer keeps its row (nothing posted)', () => {
    const stored = [row('GB', 'offer', '2027-01-05', '2027-01-20', 490000)];
    assert.deepEqual(planOffers('GB', [{ from: '2027-01-05', to: '2027-01-20', micros: 490000 }], 990000, stored, TODAY), []);
});

test('an offer never overwrites a normal row, and normal read nothing (E3) leaves the stored normal as it is', () => {
    const stored = [row('GB', 'normal', '2026-12-31', null, 990000)];
    const read = new Map([['GB', { currency: 'GBP', normal: null, offers: [{ from: '2027-01-05', to: '2027-01-20', micros: 490000 }] }]]);
    const plan = planProduct(read, stored, new Map([['GB', 'GBP']]), TODAY);
    assert.deepEqual(plan.prices.map((p) => [p.price_type, p.amount_micros]), [['offer', 490000]], 'no normal row posted; the offer is compared with the stored normal');
});

test('an offer with no start day takes the open stored offer day, so the key does not change every day', () => {
    const stored = [row('GB', 'offer', '2027-01-03', null, 490000)];
    assert.deepEqual(planOffers('GB', [{ from: null, to: null, micros: 490000 }], 990000, stored, TODAY), []);
});

// ---- normal price history ----

test('a changed normal price closes the old row and opens a new one; an unchanged one keeps its row', () => {
    const stored = [row('GB', 'normal', '2026-12-31', null, 990000)];
    assert.deepEqual(planNormal('GB', { micros: 990000, from: null }, stored, TODAY), []);
    const changed = planNormal('GB', { micros: 1190000, from: null }, stored, TODAY);
    assert.equal(changed.length, 2);
    assert.equal(changed[0].valid_to, TODAY);
    assert.equal(changed[0].valid_from, '2026-12-31');
    assert.deepEqual([changed[1].valid_from, changed[1].valid_to, changed[1].amount_micros], [TODAY, null, 1190000]);
});

test('a second change on the same day updates the row in place instead of making a zero-length one', () => {
    const stored = [row('GB', 'normal', TODAY, null, 990000)];
    assert.deepEqual(planNormal('GB', { micros: 1190000, from: null }, stored, TODAY).map((r) => [r.valid_from, r.valid_to, r.amount_micros]), [[TODAY, null, 1190000]]);
});

test('the first read of a normal price starts the day the store says, else today', () => {
    assert.equal(planNormal('GB', { micros: 1, from: '2026-11-01' }, [], TODAY)[0].valid_from, '2026-11-01');
    assert.equal(planNormal('GB', { micros: 1, from: null }, [], TODAY)[0].valid_from, TODAY);
});

// ---- countries and currencies ----

test("Apple's three-letter countries are stored as two letters", () => {
    assert.equal(twoLetterCountry('GBR'), 'GB');
    assert.equal(twoLetterCountry('DEU'), 'DE');
    assert.equal(twoLetterCountry('USA'), 'US');
    assert.equal(twoLetterCountry('ZZZ'), null);
    const { read, unknown } = appleCountries([
        { territory: 'DEU', currency: 'EUR', price: '0.99', start: null, end: null },
        { territory: 'ZZZ', currency: 'EUR', price: '0.99', start: null, end: null },
    ], TODAY);
    assert.deepEqual([...read.keys()], ['DE']);
    assert.deepEqual([...unknown], ['ZZZ']);
});

test('Apple rows are read from the included territories and price points', () => {
    const page = {
        data: [{ type: 'inAppPurchasePrices', attributes: { startDate: null, endDate: null }, relationships: { territory: { data: { id: 'JPN' } }, inAppPurchasePricePoint: { data: { id: 'pp1' } } } }],
        included: [{ type: 'territories', id: 'JPN', attributes: { currency: 'JPY' } }, { type: 'inAppPurchasePricePoints', id: 'pp1', attributes: { customerPrice: '150' } }],
    };
    assert.deepEqual(appleRows([page]), [{ territory: 'JPN', currency: 'JPY', price: '150', start: null, end: null }]);
    assert.equal(microsOfText('150'), 150_000_000);
    assert.throws(() => microsOfText('free'));
});

test('two currencies never mix: one country with two currencies throws, and so does a stored currency that differs', () => {
    const read = new Map();
    countryEntry(read, 'GB', 'GBP');
    assert.throws(() => countryEntry(read, 'GB', 'EUR'), /two currencies/);
    const fresh = new Map([['GB', { currency: 'EUR', normal: { micros: 1, from: null }, offers: [] }]]);
    const plan = planProduct(fresh, [], new Map([['GB', 'GBP']]), TODAY);
    assert.deepEqual(plan.prices, [], 'nothing is written for that country');
    assert.match(plan.skipped[0], /stored in GBP/);
});

test('a country that changed its currency is skipped with a warning; the other countries and the store still go through', async () => {
    const worker = { posts: [], get: async () => ({ products: [BOOK], prices: [], countries: [{ country_code: 'BG', currency_code: 'BGN' }] }), post: async (body) => { worker.posts.push(body); return {}; } };
    const reader = async () => ({ read: new Map([[BOOK, new Map([
        ['BG', { currency: 'EUR', normal: { micros: 1, from: null }, offers: [] }],
        ['GB', { currency: 'GBP', normal: { micros: 890000, from: null }, offers: [] }],
    ])]]), notes: [] });
    const log = recording();
    const { failed } = await runAll({ stores: ['google'], readers: { google: reader }, worker, today: TODAY, log });
    assert.deepEqual(failed, []);
    assert.deepEqual(worker.posts[0].countries, [{ country_code: 'GB', currency_code: 'GBP' }]);
    assert.match(log.out.warnings[0], /country BG is stored in BGN but the store gave EUR/);
});

test('a product read in no country is a note, and a trailing slash on the Worker address is dropped', async () => {
    const worker = { get: async () => ({ products: [BOOK], prices: [], countries: [] }), post: async () => ({}) };
    const log = recording();
    await runAll({ stores: ['microsoft'], readers: { microsoft: async () => ({ read: new Map([[BOOK, new Map()]]), notes: [] }) }, worker, today: TODAY, log });
    assert.ok(log.out.notes.some((line) => line.includes('read in no country')));
    const seen = [];
    await workerClient('https://w.test/api/stories/', 'k', async (url) => { seen.push(url); return { status: 200, json: async () => ({}) }; }).get('apple');
    assert.equal(seen[0], 'https://w.test/api/stories/prices?store=apple');
});

// ---- Google ----

test('Google prices without units (below 1) read as micros, and a region with a price becomes a normal row', () => {
    assert.equal(microsOfMoney({ currencyCode: 'GBP', nanos: 890000000 }), 890000);
    assert.equal(microsOfMoney({ currencyCode: 'USD', units: '1', nanos: 990000000 }), 1_990_000);
    const product = { purchaseOptions: [{ purchaseOptionId: 'buy', regionalPricingAndAvailabilityConfigs: [
        { regionCode: 'GB', price: { currencyCode: 'GBP', nanos: 890000000 } },
        { regionCode: 'JP', price: { currencyCode: 'JPY', units: '170' } },
    ] }] };
    const read = googleCountries(product, []);
    assert.deepEqual(read.get('GB'), { currency: 'GBP', normal: { micros: 890000, from: null }, offers: [] });
    assert.equal(read.get('JP').normal.micros, 170_000_000);
});

test('a Google offer is worked out from the normal price; no override and a free offer make no row', () => {
    assert.equal(googleOfferMicros({ relativeDiscount: 0.5 }, 890000), 445000);
    assert.equal(googleOfferMicros({ absoluteDiscount: { currencyCode: 'GBP', nanos: 400000000 } }, 890000), 490000);
    assert.equal(googleOfferMicros({ noOverride: {} }, 890000), null);
    assert.equal(googleOfferMicros({ relativeDiscount: 1 }, 890000), null, 'free');
    const product = { purchaseOptions: [{ purchaseOptionId: 'buy', regionalPricingAndAvailabilityConfigs: [{ regionCode: 'GB', price: { currencyCode: 'GBP', nanos: 890000000 } }, { regionCode: 'DE', price: { currencyCode: 'EUR', units: '1', nanos: 90000000 } }] }] };
    const offer = { state: 'ACTIVE', purchaseOptionId: 'buy', startTime: '2027-01-05T00:00:00Z', endTime: '2027-01-20T00:00:00Z', regionalPricingAndAvailabilityConfigs: [{ regionCode: 'GB', relativeDiscount: 0.5 }, { regionCode: 'DE', noOverride: {} }] };
    const read = googleCountries(product, [offer, { ...offer, state: 'DRAFT' }]);
    assert.deepEqual(read.get('GB').offers, [{ from: '2027-01-05', to: '2027-01-20', micros: 445000 }]);
    assert.deepEqual(read.get('DE').offers, []);
});

test('an empty 204 answer from the offers list means no offers', async () => {
    const calls = [];
    const product = { purchaseOptions: [{ purchaseOptionId: 'buy', regionalPricingAndAvailabilityConfigs: [{ regionCode: 'GB', price: { currencyCode: 'GBP', nanos: 890000000 } }] }] };
    const request = async (_token, method, path) => {
        calls.push([method, path]);
        if (path.includes('/offers')) return { status: 204, ok: true, empty: true, nonJson: false, json: null };
        if (path.endsWith('book.gone')) return { status: 404, ok: false, empty: false, json: null };
        return { status: 200, ok: true, empty: false, nonJson: false, json: product };
    };
    const { read, notes } = await readGoogle('token', [BOOK, 'uk.sirous.dinoreader.book.gone'], request);
    assert.deepEqual(read.get(BOOK).get('GB').offers, []);
    assert.equal(read.get(BOOK).get('GB').normal.micros, 890000);
    assert.equal(notes.length, 1, 'a product Google does not have is a note');
    assert.ok(calls.every(([method]) => method === 'GET'));
    const failing = async () => ({ status: 500, ok: false, empty: false, nonJson: false, json: null });
    await assert.rejects(readGoogle('token', [BOOK], failing), /HTTP 500/);
});

// ---- Microsoft ----

const msAnswer = (id, list, msrp, end = null) => ({ Products: [{ ProductId: id, DisplaySkuAvailabilities: [{ Availabilities: [{ Actions: ['Details', 'Purchase'], Conditions: { StartDate: '2027-01-05T00:00:00Z', EndDate: end ?? '9998-12-31T00:00:00Z' }, OrderManagementData: { Price: { ListPrice: list, MSRP: msrp, CurrencyCode: 'GBP' } } }] }] }] });

test('Microsoft: ListPrice below MSRP with an end date is an offer beside the MSRP; no end date means no offer row', () => {
    const offer = microsoftMarket(msAnswer('9ABC', 0.79, 0.99, '2027-01-20T00:00:00Z'), 'GB').get('9ABC');
    assert.deepEqual(offer.normal, { micros: 990000, from: null });
    assert.deepEqual(offer.offers, [{ from: '2027-01-05', to: '2027-01-20', micros: 790000 }]);
    const open = microsoftMarket(msAnswer('9ABC', 0.79, 0.99), 'GB').get('9ABC');
    assert.deepEqual(open.offers, []);
    assert.equal(open.normal.micros, 990000, 'the normal price is the MSRP whenever it is above the list price (Slice 839 D), even with no end date');
    const same = microsoftMarket(msAnswer('9ABC', 0.99, 0.99), 'GB').get('9ABC');
    assert.equal(same.normal.micros, 990000);
    assert.deepEqual(same.offers, []);
    const above = microsoftMarket(msAnswer('9ABC', 1.29, 0.99), 'GB').get('9ABC');
    assert.equal(above.normal.micros, 1290000, 'an MSRP below the list price is not the normal price');
    assert.deepEqual(above.offers, []);
});

test('Microsoft: one call per market, a market that is not sold gives no row, and a failing market fails the store', async () => {
    const urls = [];
    const fetchImpl = async (url) => {
        urls.push(url);
        if (url.includes('market=XX')) return { status: 400, ok: false, json: async () => ({}) };
        return { status: 200, ok: true, json: async () => msAnswer('9ABC', 0.99, 0.99) };
    };
    const { read } = await readMicrosoft(new Map([[BOOK, '9abc']]), [BOOK], fetchImpl, ['GB', 'XX']);
    assert.deepEqual([...read.get(BOOK).keys()], ['GB']);
    assert.equal(urls.length, 2);
    const broken = async () => ({ status: 503, ok: false, json: async () => ({}) });
    await assert.rejects(readMicrosoft(new Map([[BOOK, '9abc']]), [BOOK], broken, ['GB']), /Microsoft catalogue GB/);
});

// ---- Apple end to end with a fake client (GET only) ----

test('Apple is read with GET only and a product the store does not have is a note, not a failure', async () => {
    const paths = [];
    const asc = { get: async (path) => {
        paths.push(path);
        if (path.includes('/inAppPurchasesV2')) return { ok: true, status: 200, json: { data: [{ id: 'iap1', attributes: { productId: BOOK } }] } };
        return { ok: true, status: 200, json: { data: [], included: [] } };
    }, post: () => { throw new Error('no writes'); }, patch: () => { throw new Error('no writes'); }, delete: () => { throw new Error('no writes'); } };
    const { read, notes } = await readApple(asc, [BOOK, 'uk.sirous.dinoreader.book.other'], TODAY);
    assert.ok(read.has(BOOK));
    assert.equal(notes.length, 1);
    assert.ok(paths.every((p) => p.startsWith('/v1/')));
});

// ---- the run: a failed store changes nothing and is named ----

function fakeWorker() {
    const posts = [];
    return { posts, get: async () => ({ products: [BOOK], prices: [], countries: [] }), post: async (body) => { posts.push(body); return { written: body.prices.length }; } };
}
const readerOf = (country, micros) => async () => ({ read: new Map([[BOOK, new Map([[country, { currency: 'GBP', normal: { micros, from: null }, offers: [] }]])]]), notes: [] });

test('a failed store posts nothing for itself, the other stores are still posted, and the failed one is named', async () => {
    const worker = fakeWorker();
    const log = recording();
    const readers = { apple: async () => { throw new Error('Apple said 500'); }, google: readerOf('GB', 890000), microsoft: readerOf('GB', 990000) };
    const { failed, posted } = await runAll({ stores: ['apple', 'google', 'microsoft'], readers, worker, today: TODAY, log });
    assert.deepEqual(failed, [{ store: 'apple', reason: 'Apple said 500' }]);
    assert.deepEqual(worker.posts.map((p) => p.store), ['google', 'microsoft']);
    assert.equal(posted.apple, undefined);
    assert.match(log.out.errors[0], /^apple: Apple said 500/);
});

test('a store that is read completely but cannot be posted ends as failed too', async () => {
    const worker = fakeWorker();
    worker.post = async () => { throw new Error('the Worker answered 409'); };
    const { failed } = await runAll({ stores: ['google'], readers: { google: readerOf('GB', 890000) }, worker, today: TODAY, log: silent() });
    assert.equal(failed[0].store, 'google');
});

test('main ends with 1 and names the failed store, and 0 when every store worked', async () => {
    const env = { BOOK_SYNC_TOKEN: 'k' };
    const errors = [];
    const original = console.error;
    console.error = (line) => errors.push(String(line));
    try {
        const worker = fakeWorker();
        assert.equal(await main(['--store', 'apple'], env, { worker, readers: { apple: async () => { throw new Error('no'); } } }), 1);
        assert.ok(errors.some((line) => line.includes('failed for: apple')));
        assert.equal(await main(['--store', 'google'], env, { worker: fakeWorker(), readers: { google: readerOf('GB', 1) } }), 0);
    } finally {
        console.error = original;
    }
    await assert.rejects(main([], {}, {}), /BOOK_SYNC_TOKEN/);
});

test('the Worker client sends the key header and never puts the key in an error', async () => {
    const seen = [];
    const fetchImpl = async (url, init) => { seen.push([url, init.headers['X-Book-Sync-Key']]); return { status: 401, json: async () => ({}) }; };
    const client = workerClient('https://w.test/api/stories', 'secret-key', fetchImpl);
    await assert.rejects(client.get('apple'), (error) => !error.message.includes('secret-key') && /401/.test(error.message));
    assert.deepEqual(seen[0], ['https://w.test/api/stories/prices?store=apple', 'secret-key']);
});

// ---- E4: the EU rule ----

function history(days, normal = 990000) {
    return [row('DE', 'normal', addDaysText('2027-02-01', -days), null, normal)];
}
function addDaysText(day, count) { return new Date(Date.parse(`${day}T00:00:00Z`) + count * 86_400_000).toISOString().slice(0, 10); }
const offerPlan = (micros) => ({ countries: [], prices: [row('DE', 'offer', '2027-02-01', '2027-02-10', micros)].map(({ product_id, ...rest }) => rest) });

test('the EU warning stays quiet when the crossed-out price is the lowest of the 30 days', () => {
    assert.deepEqual(euNotes(BOOK, offerPlan(490000), history(60), '2027-02-01'), []);
});

test('the EU warning fires when the price was lower in the 30 days before the offer', () => {
    const stored = [
        row('DE', 'normal', '2026-11-01', '2027-01-20', 790000),
        row('DE', 'normal', '2027-01-20', null, 990000),
    ];
    const notes = euNotes(BOOK, offerPlan(490000), stored, '2027-02-01');
    assert.equal(notes.length, 1);
    assert.match(notes[0], /crossed-out price 0\.99 is above the lowest price 0\.79/);
});

test('with under 30 days of history the note says so instead of passing', () => {
    const notes = euNotes(BOOK, offerPlan(490000), history(10), '2027-02-01');
    assert.equal(notes.length, 1);
    assert.match(notes[0], /only 10 days of price history/);
});

test('the EU rule is checked in EU countries only', () => {
    const plan = { countries: [], prices: [{ country_code: 'GB', price_type: 'offer', valid_from: '2027-02-01', valid_to: null, amount_micros: 1 }] };
    assert.deepEqual(euNotes(BOOK, plan, [], '2027-02-01'), []);
});

test('the workflow runs once a day and by hand, reads only, and uses the secrets the store-products workflow uses', () => {
    const text = readFileSync(new URL('../workflows/dino-book-prices.yml', import.meta.url), 'utf8');
    assert.match(text, /schedule:/);
    assert.match(text, /workflow_dispatch:/);
    assert.match(text, /runs-on: ubuntu-latest/);
    assert.match(text, /permissions:\s*\n\s*contents: read/);
    assert.match(text, /concurrency:/);
    for (const name of ['BOOK_SYNC_TOKEN', 'ASC_API_KEY_P8_BASE64', 'DINOREADER_PLAY_SERVICE_ACCOUNT_JSON', 'MICROSOFT_ADDON_IDS']) assert.ok(text.includes(name), name);
    assert.ok(!/upload-artifact/.test(text));
});
