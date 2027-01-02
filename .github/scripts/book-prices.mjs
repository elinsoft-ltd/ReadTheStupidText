#!/usr/bin/env node
// Slice 786 part E: the daily price job. It reads what every store charges for each paid book, per country, and posts it to the Worker
// (POST <STORE_API_URL>/prices, the key BOOK_SYNC_TOKEN) so the tables `store_countries` and `product_prices` hold it. The product list
// comes from the Worker (never from content/dino). Toward the stores it sends only GET requests (the sign-in posts aside).
//   node .github/scripts/book-prices.mjs [--store apple|google|microsoft]
// Env: BOOK_SYNC_TOKEN; STORE_API_URL (optional); the store keys that dino-book-store-products.yml uses (ASC_API_*, DINOREADER_PLAY_SERVICE_ACCOUNT_JSON,
// MS_SUBMISSION_*, MICROSOFT_ADDON_IDS).
// A store is read completely first and posted only then. A failed store keeps its old rows, the other stores go on, and the run ends red naming it.
// UNVERIFIED shapes (no live offer existed on 2026-12-31, `E1, what came back` in the slice): Apple's dated rows, Google's offer fields (state, start and end
// time, relativeDiscount as a fraction, absoluteDiscount as the amount taken off) and Microsoft's Conditions dates. They are read defensively.

import { appendFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { APPS, getOrThrow } from './ios-review-cadence.mjs';
import { ALL_STORES, Store, appleClientFromEnv, applePagePath, googleToken, microsoftKnownIds, normalProductId, playRequest } from './store-products.mjs';
import { STORE_API_URL } from './publish-store-books.mjs';
import { ALL_COUNTRIES, EU_COUNTRIES, twoLetterCountry } from './book-prices-countries.mjs';

export const SYNC_KEY_HEADER = 'X-Book-Sync-Key';
export const PriceType = { Normal: 'normal', Offer: 'offer' };
const MICROS = 1_000_000;
const DAY_MS = 86_400_000;
const EU_RULE_DAYS = 30;
const OPEN_END_YEAR = 9000;
const NO_START_YEAR = 1800;
const MS_CATALOGUE = 'https://displaycatalog.mp.microsoft.com/v7.0/products';
const MS_PARALLEL = 8;
const MS_TRIES = 2;
const REQUEST_TIMEOUT_MS = 30_000;
const PLAY_BUY_OPTION = 'buy';
const PLAY_OFFER_PAGE = 1000;
const APPLE_PAGE = 200;
const HTTP_NO_CONTENT = 204;
const HTTP_NOT_FOUND = 404;
const HTTP_BAD_REQUEST = 400;

// ---- pure: money and dates ----

/** "0.99" -> 990000. Throws on anything else, so a strange answer fails the store rather than writing a wrong price. */
export function microsOfText(text) {
    const match = /^(\d+)(?:\.(\d{1,6}))?$/.exec(String(text).trim());
    if (!match) throw new Error(`not a price: ${JSON.stringify(String(text).slice(0, 20))}`);
    return Number(match[1]) * MICROS + Number((match[2] ?? '').padEnd(6, '0'));
}

/** Google's Money (`units` is text and absent below 1, `nanos` is a number) -> micros. */
export function microsOfMoney(money) {
    return Number(money?.units ?? 0) * MICROS + Math.round(Number(money?.nanos ?? 0) / 1000);
}

/** The day (YYYY-MM-DD) of a date or time text; null for none, for the year 1753 and below (no start) and for 9000 and above (no end). */
export function dayOf(text, { openYear = NO_START_YEAR, farYear = OPEN_END_YEAR } = {}) {
    if (typeof text !== 'string' || !/^\d{4}-\d{2}-\d{2}/.test(text)) return null;
    const year = Number(text.slice(0, 4));
    return year <= openYear || year >= farYear ? null : text.slice(0, 10);
}

export function addDays(day, count) {
    return new Date(Date.parse(`${day}T00:00:00Z`) + count * DAY_MS).toISOString().slice(0, 10);
}

function daysBetween(from, to) {
    return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / DAY_MS);
}

// ---- pure: what a store read gives, one shape for all three stores ----

/** `read` of one product: Map country -> { currency, normal: { micros, from } | null, offers: [{ from, to, micros }] }. Two currencies for one country throw. */
export function countryEntry(read, country, currency) {
    const held = read.get(country);
    if (held && held.currency !== currency) throw new Error(`country ${country} came with two currencies (${held.currency} and ${currency})`);
    if (held) return held;
    const fresh = { currency, normal: null, offers: [] };
    read.set(country, fresh);
    return fresh;
}

// ---- pure: the plan (what to post for one product) ----

const keyOf = (row) => `${row.price_type}|${row.valid_from}`;
const sameRow = (a, b) => a.valid_to === b.valid_to && a.amount_micros === b.amount_micros;

function currentOpen(rows, type) {
    return rows.filter((row) => row.price_type === type && row.valid_to === null).sort((a, b) => a.valid_from.localeCompare(b.valid_from)).at(-1) ?? null;
}

/** Normal rows. A changed price closes the old row and opens a new one; the same price keeps its row; nothing read (E3) leaves the stored row. */
export function planNormal(country, normal, stored, today) {
    if (normal === null) return [];
    const current = currentOpen(stored, PriceType.Normal);
    if (current === null) return [rowOf(country, PriceType.Normal, normal.from ?? today, null, normal.micros)];
    if (current.amount_micros === normal.micros) return [];
    const from = normal.from !== null && normal.from > current.valid_from ? normal.from : today;
    if (from <= current.valid_from) return [{ ...current, amount_micros: normal.micros }];
    return [{ ...current, valid_to: from }, rowOf(country, PriceType.Normal, from, null, normal.micros)];
}

function rowOf(country, type, from, to, micros) {
    return { country_code: country, price_type: type, valid_from: from, valid_to: to, amount_micros: micros };
}

/** The start day of an offer the store gave no start for: the open stored offer's own day when the amount is the same, else today (so the key does not change daily). */
function offerFrom(offer, stored, today) {
    if (offer.from !== null) return offer.from;
    const open = stored.find((row) => row.price_type === PriceType.Offer && row.valid_to === null && row.amount_micros === offer.micros);
    return open ? open.valid_from : today;
}

/** Offer rows: only cheaper than the normal price, only not ended; one gone from the store before its end is ended today. Never touches a normal row. */
export function planOffers(country, offers, normalMicros, stored, today) {
    if (normalMicros === null) return [];
    const wanted = offers.filter((offer) => (offer.to === null || offer.to >= today) && offer.micros < normalMicros)
        .map((offer) => ({ ...offer, from: offerFrom(offer, stored, today) })).filter((offer) => offer.to === null || offer.to >= offer.from);
    const storedOffers = stored.filter((row) => row.price_type === PriceType.Offer);
    const fresh = wanted.map((offer) => rowOf(country, PriceType.Offer, offer.from, offer.to, offer.micros))
        .filter((row) => !storedOffers.some((old) => keyOf(old) === keyOf(row) && sameRow(old, row)));
    const gone = storedOffers.filter((row) => (row.valid_to === null || row.valid_to >= today) && !wanted.some((offer) => offer.from === row.valid_from))
        .map((row) => ({ ...row, valid_to: today < row.valid_from ? row.valid_from : today })).filter((row) => row.valid_to !== null);
    return [...fresh, ...gone.filter((row) => !storedOffers.some((old) => keyOf(old) === keyOf(row) && sameRow(old, row)))];
}

/**
 * What to post for one product: its countries and the changed rows only. A country whose stored currency differs from the read one (a country that
 * changed its currency) is skipped and named in `skipped`, never mixed and never failing the whole store.
 */
export function planProduct(read, storedRows, storedCountries, today) {
    const countries = [];
    const prices = [];
    const skipped = [];
    for (const [country, entry] of read) {
        const held = storedCountries.get(country);
        if (held !== undefined && held !== entry.currency) {
            skipped.push(`country ${country} is stored in ${held} but the store gave ${entry.currency}: left as it is`);
            continue;
        }
        const own = storedRows.filter((row) => row.country_code === country);
        const normalRows = planNormal(country, entry.normal, own, today);
        const normalNow = entry.normal?.micros ?? currentOpen(own, PriceType.Normal)?.amount_micros ?? null;
        const offerRows = planOffers(country, entry.offers, normalNow, own, today);
        if (normalRows.length + offerRows.length > 0) {
            countries.push({ country_code: country, currency_code: entry.currency });
            prices.push(...normalRows, ...offerRows);
        }
    }
    return { countries, prices, skipped };
}

// ---- pure: the EU rule (E4) ----

function mergedRows(stored, planned) {
    const byKey = new Map(stored.map((row) => [keyOf(row), row]));
    for (const row of planned) byKey.set(keyOf(row), row);
    return [...byKey.values()];
}

function priceOn(rows, type, day) {
    return rows.find((row) => row.price_type === type && row.valid_from <= day && (row.valid_to === null || row.valid_to > day)) ?? null;
}

/** Directive 98/6/EC art. 6a: the crossed-out price must be the lowest of the 30 days before the offer. Returns the sentence to show, or null. */
export function euRuleNote(productId, country, offer, rows, today) {
    const from = offer.valid_from;
    const normals = rows.filter((row) => row.price_type === PriceType.Normal);
    const earliest = normals.map((row) => row.valid_from).sort()[0];
    const label = `${productId} ${country} offer from ${from}`;
    if (earliest === undefined || earliest > addDays(from, -EU_RULE_DAYS)) {
        const held = earliest === undefined ? 0 : Math.max(0, daysBetween(earliest, from));
        return `${label}: only ${held} days of price history are held (30 needed), so the EU rule cannot be checked yet`;
    }
    const crossedOut = (priceOn(rows, PriceType.Normal, from) ?? currentOpen(normals, PriceType.Normal))?.amount_micros;
    const windowStart = addDays(from, -EU_RULE_DAYS);
    const inWindow = rows.filter((row) => row.valid_from < from && (row.valid_to === null || row.valid_to > windowStart));
    const lowest = Math.min(...inWindow.map((row) => row.amount_micros));
    if (crossedOut === undefined || inWindow.length === 0 || crossedOut <= lowest) return null;
    return `${label}: the crossed-out price ${crossedOut / MICROS} is above the lowest price ${lowest / MICROS} of the 30 days before it (EU rule, Directive 98/6/EC art. 6a)`;
}

/** The EU notes for the offers a plan posts (a new or changed offer row), in EU countries only. */
export function euNotes(productId, plan, storedRows, today) {
    const notes = [];
    for (const row of plan.prices.filter((price) => price.price_type === PriceType.Offer && EU_COUNTRIES.has(price.country_code))) {
        const own = mergedRows(storedRows.filter((stored) => stored.country_code === row.country_code), plan.prices.filter((price) => price.country_code === row.country_code));
        const note = euRuleNote(productId, row.country_code, row, own, today);
        if (note !== null) notes.push(note);
    }
    return notes;
}

// ---- Apple ----

/** Pure: Apple's price rows of one schedule list (JSON:API with included territories and price points) as plain rows. */
export function appleRows(pages) {
    const included = pages.flatMap((page) => page.included ?? []);
    const territories = new Map(included.filter((item) => item.type === 'territories').map((item) => [item.id, item.attributes?.currency]));
    const points = new Map(included.filter((item) => item.type === 'inAppPurchasePricePoints').map((item) => [item.id, item.attributes?.customerPrice]));
    return pages.flatMap((page) => page.data ?? []).map((item) => {
        const territory = item.relationships?.territory?.data?.id;
        const point = item.relationships?.inAppPurchasePricePoint?.data?.id;
        return { territory, currency: territories.get(territory), price: points.get(point), start: dayOf(item.attributes?.startDate), end: dayOf(item.attributes?.endDate) };
    });
}

/** Pure: per country the normal price (an open-ended row already in force, the latest start) and the dated rows as offers. Unknown territories are returned apart. */
export function appleCountries(rows, today) {
    const read = new Map();
    const unknown = new Set();
    const seen = new Set();
    for (const row of rows) {
        const country = twoLetterCountry(row.territory);
        const key = `${row.territory}|${row.start}|${row.end}`;
        if (country === null) { unknown.add(row.territory); continue; }
        if (seen.has(key) || !row.currency || row.price === undefined) continue;
        seen.add(key);
        const entry = countryEntry(read, country, row.currency);
        const micros = microsOfText(row.price);
        if (row.end !== null) entry.offers.push({ from: row.start, to: row.end, micros });
        else if ((row.start === null || row.start <= today) && (entry.normal === null || (entry.normal.from ?? '') <= (row.start ?? ''))) entry.normal = { micros, from: row.start };
    }
    return { read, unknown };
}

async function applePages(asc, firstPath) {
    const pages = [];
    for (let path = firstPath, count = 0; path !== null && count < 50; count += 1) {
        const page = await getOrThrow(asc, path);
        pages.push(page);
        path = applePagePath(page.links?.next);
    }
    return pages;
}

async function appleProductIds(asc) {
    const pages = await applePages(asc, `/v1/apps/${APPS.dino.id}/inAppPurchasesV2?limit=${APPLE_PAGE}`);
    return new Map(pages.flatMap((page) => page.data ?? []).map((item) => [item.attributes?.productId, item.id]));
}

/** Reads every product's prices from Apple (GET only). `asc` is the App Store Connect client. */
export async function readApple(asc, products, today) {
    const ids = await appleProductIds(asc);
    const result = new Map();
    const notes = [];
    for (const product of products) {
        const iap = ids.get(product);
        if (iap === undefined) { notes.push(`apple: ${product} is not in the store yet`); continue; }
        const rows = [];
        for (const kind of ['manualPrices', 'automaticPrices']) {
            rows.push(...appleRows(await applePages(asc, `/v1/inAppPurchasePriceSchedules/${iap}/${kind}?include=inAppPurchasePricePoint,territory&limit=${APPLE_PAGE}`)));
        }
        const { read, unknown } = appleCountries(rows, today);
        if (unknown.size > 0) notes.push(`apple: territories not in the country table: ${[...unknown].join(' ')}`);
        result.set(product, read);
    }
    return { read: result, notes };
}

// ---- Google ----

/** Pure: the day of an offer's start and end, wherever the answer keeps them (UNVERIFIED shape). */
export function googleOfferDates(offer) {
    const holders = [offer, offer?.discountedOffer, offer?.oneTimeProductDiscountedOffer].filter(Boolean);
    const pick = (field) => holders.map((holder) => dayOf(holder[field])).find((day) => day !== null) ?? null;
    return { from: pick('startTime'), to: pick('endTime') };
}

/** Pure: an offer's price in one region worked out from the normal one. Null when the region has no discount, or it is free. */
export function googleOfferMicros(config, normalMicros) {
    if (config?.noOverride !== undefined && config.relativeDiscount === undefined && config.absoluteDiscount === undefined) return null;
    let micros = null;
    if (typeof config?.relativeDiscount === 'number') micros = Math.round(normalMicros * (1 - config.relativeDiscount));
    else if (config?.absoluteDiscount) micros = normalMicros - microsOfMoney(config.absoluteDiscount);
    return micros !== null && micros > 0 && micros < normalMicros ? micros : null;
}

/** Pure: one Google product (and its active offers) as a country map. */
export function googleCountries(product, offers) {
    const read = new Map();
    const option = (product?.purchaseOptions ?? []).find((item) => item?.purchaseOptionId === PLAY_BUY_OPTION) ?? product?.purchaseOptions?.[0];
    for (const config of option?.regionalPricingAndAvailabilityConfigs ?? []) {
        if (!config?.price?.currencyCode || typeof config.regionCode !== 'string') continue;
        countryEntry(read, config.regionCode, config.price.currencyCode).normal = { micros: microsOfMoney(config.price), from: null };
    }
    for (const offer of offers.filter((item) => item?.state === 'ACTIVE' && (item.purchaseOptionId === undefined || item.purchaseOptionId === option?.purchaseOptionId))) {
        const dates = googleOfferDates(offer);
        for (const config of offer.regionalPricingAndAvailabilityConfigs ?? []) {
            const entry = read.get(config?.regionCode);
            const micros = entry?.normal ? googleOfferMicros(config, entry.normal.micros) : null;
            if (micros !== null) entry.offers.push({ from: dates.from, to: dates.to, micros });
        }
    }
    return read;
}

async function playGet(request, token, path, what) {
    const response = await request(token, 'GET', path);
    if (response.status === HTTP_NOT_FOUND) return null;
    if (response.status === HTTP_NO_CONTENT || (response.ok && response.empty)) return {};
    if (!response.ok || response.nonJson) throw new Error(`${what}: HTTP ${response.status}`);
    return response.json ?? {};
}

async function googleOffers(request, token) {
    const offers = [];
    for (let page = '', count = 0; count < 50; count += 1) {
        const answer = await playGet(request, token, `oneTimeProducts/-/purchaseOptions/-/offers?pageSize=${PLAY_OFFER_PAGE}${page ? `&pageToken=${encodeURIComponent(page)}` : ''}`, 'list offers');
        offers.push(...(answer?.oneTimeProductOffers ?? []));
        page = answer?.nextPageToken ?? '';
        if (!page) break;
    }
    return offers;
}

/** Reads every product's prices from Google Play (GET only). `token` is a Play access token. */
export async function readGoogle(token, products, request = playRequest) {
    const offers = await googleOffers(request, token);
    const result = new Map();
    const notes = [];
    for (const product of products) {
        const answer = await playGet(request, token, `oneTimeProducts/${encodeURIComponent(product)}`, `read ${product}`);
        if (answer === null) { notes.push(`google: ${product} is not in the store yet`); continue; }
        result.set(product, googleCountries(answer, offers.filter((offer) => offer?.productId === product)));
    }
    return { read: result, notes };
}

// ---- Microsoft ----

/** Pure: the catalogue's answer for one market as entries by product id (bigId, upper case). */
export function microsoftMarket(answer, market) {
    const found = new Map();
    for (const product of answer?.Products ?? []) {
        const availability = (product.DisplaySkuAvailabilities ?? []).flatMap((sku) => sku.Availabilities ?? []).find((item) => (item.Actions ?? []).includes('Purchase'));
        const price = availability?.OrderManagementData?.Price;
        if (!price || typeof price.ListPrice !== 'number' || typeof price.CurrencyCode !== 'string') continue;
        const list = Math.round(price.ListPrice * MICROS);
        const msrp = typeof price.MSRP === 'number' ? Math.round(price.MSRP * MICROS) : list;
        const end = dayOf(availability.Conditions?.EndDate);
        const offer = list < msrp && end !== null;
        found.set(String(product.ProductId).toUpperCase(), {
            country: market, currency: price.CurrencyCode,
            normal: { micros: Math.max(list, msrp), from: null }, // Slice 839 D: MSRP is the normal price whenever it is above ListPrice, with or without an end date
            offers: offer ? [{ from: dayOf(availability.Conditions?.StartDate), to: end, micros: list }] : [],
        });
    }
    return found;
}

async function catalogueMarket(ids, market, fetchImpl) {
    const url = `${MS_CATALOGUE}?bigIds=${ids.join(',')}&market=${market}&languages=en-GB`;
    for (let attempt = 1; ; attempt += 1) {
        try {
            const response = await fetchImpl(url, { signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
            if (response.status === HTTP_BAD_REQUEST || response.status === HTTP_NOT_FOUND) return {};
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            return await response.json();
        } catch (error) {
            if (attempt >= MS_TRIES) throw new Error(`Microsoft catalogue ${market}: ${error.message}`);
        }
    }
}

async function inBatches(items, size, work) {
    const out = [];
    for (let at = 0; at < items.length; at += size) out.push(...(await Promise.all(items.slice(at, at + size).map(work))));
    return out;
}

/** Reads every product's prices from the public Microsoft catalogue, one call per market (GET, no key). `knownIds` maps product id -> Store id. */
export async function readMicrosoft(knownIds, products, fetchImpl = fetch, markets = ALL_COUNTRIES) {
    const byBig = new Map();
    const notes = [];
    for (const product of products) {
        const id = knownIds.get(normalProductId(product));
        if (id === undefined) notes.push(`microsoft: ${product} has no Store id in MICROSOFT_ADDON_IDS`);
        else byBig.set(id.toUpperCase(), product);
    }
    const result = new Map([...byBig.values()].map((product) => [product, new Map()]));
    if (byBig.size === 0) return { read: result, notes };
    const answers = await inBatches(markets, MS_PARALLEL, async (market) => microsoftMarket(await catalogueMarket([...byBig.keys()], market, fetchImpl), market));
    for (const found of answers) {
        for (const [big, entry] of found) {
            const product = byBig.get(big);
            if (product === undefined) continue;
            const target = countryEntry(result.get(product), entry.country, entry.currency);
            target.normal = entry.normal;
            target.offers = entry.offers;
        }
    }
    return { read: result, notes };
}

// ---- the Worker ----

/** The Worker's price route, one object with get(store) and post(body). Throws a line with the status, never the key. */
export function workerClient(baseUrl, key, fetchImpl = fetch) {
    const address = `${baseUrl.replace(/\/+$/, '')}/prices`;
    const call = async (url, init) => {
        const response = await fetchImpl(url, { ...init, headers: { [SYNC_KEY_HEADER]: key, 'content-type': 'application/json' }, signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
        if (response.status !== 200) throw new Error(`the Worker answered ${response.status} (401 = wrong or missing BOOK_SYNC_TOKEN on the Worker)`);
        return response.json();
    };
    return { get: (store) => call(`${address}?store=${store}`), post: (body) => call(address, { method: 'POST', body: JSON.stringify(body) }) };
}

// ---- the run ----

async function runStore(store, reader, worker, today, log) {
    const stored = await worker.get(store);
    const { read, notes } = await reader(stored.products);
    notes.forEach((note) => log.note(note));
    const countries = new Map(stored.countries.map((row) => [row.country_code, row.currency_code]));
    const plans = [];
    for (const [product, countryMap] of read) {
        const rows = stored.prices.filter((row) => row.product_id === product);
        const plan = planProduct(countryMap, rows, countries, today);
        plans.push({ product, plan, notes: [...plan.skipped.map((line) => `${product}: ${line}`), ...euNotes(product, plan, rows, today)] });
        if (countryMap.size === 0) log.note(`${store}: ${product} was read in no country`);
    }
    for (const { product, plan, notes: warnings } of plans) {
        warnings.forEach((warning) => log.warning(warning));
        if (plan.prices.length > 0) await worker.post({ store, product_id: product, countries: plan.countries, prices: plan.prices });
    }
    return plans.reduce((sum, item) => sum + item.plan.prices.length, 0);
}

/**
 * Runs the stores one by one. A store that fails (read, check or post) is named and the others go on. Returns { failed: [{store, reason}], posted: {store: rows} }.
 * `readers` maps a store to `async (productIds) => { read: Map product -> Map country -> entry, notes: [] }`.
 */
export async function runAll({ stores, readers, worker, today, log }) {
    const failed = [];
    const posted = {};
    for (const store of stores) {
        try {
            posted[store] = await runStore(store, readers[store], worker, today, log);
            log.note(`${store}: ${posted[store]} price rows written`);
        } catch (error) {
            failed.push({ store, reason: error.message });
            log.error(`${store}: ${error.message}`);
        }
    }
    return { failed, posted };
}

export function consoleLog(summaryPath = process.env.GITHUB_STEP_SUMMARY) {
    const lines = [];
    const emit = (prefix, text) => { console.log(`${prefix}${text}`); lines.push(`- ${text}`); };
    return {
        note: (text) => emit('', text), warning: (text) => emit('::warning::', text), error: (text) => emit('::error::', text),
        flush: () => { if (summaryPath) appendFileSync(summaryPath, `### Book prices\n${lines.join('\n')}\n`); },
    };
}

function readersFromEnv(env) {
    return {
        [Store.Apple]: async (products) => readApple(appleClientFromEnv(), products, todayOf()),
        [Store.Google]: async (products) => readGoogle(await googleToken(), products),
        [Store.Microsoft]: async (products) => readMicrosoft(microsoftKnownIds(env), products),
    };
}

export const todayOf = (now = new Date()) => now.toISOString().slice(0, 10);

export function storesOf(argv) {
    const at = argv.indexOf('--store');
    if (at === -1) return ALL_STORES;
    const store = argv[at + 1];
    if (!ALL_STORES.includes(store)) throw new Error(`--store must be one of ${ALL_STORES.join(', ')}`);
    return [store];
}

export async function main(argv = process.argv.slice(2), env = process.env, deps = {}) {
    const key = env.BOOK_SYNC_TOKEN;
    if (!key) throw new Error('BOOK_SYNC_TOKEN is not set for this step.');
    const log = consoleLog();
    const worker = deps.worker ?? workerClient(env.STORE_API_URL ?? STORE_API_URL, key);
    const { failed } = await runAll({ stores: storesOf(argv), readers: deps.readers ?? readersFromEnv(env), worker, today: todayOf(), log });
    log.flush();
    if (failed.length > 0) {
        console.error(`::error::book prices failed for: ${failed.map((item) => item.store).join(', ')}`);
        return 1;
    }
    return 0;
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    main().then((code) => { process.exitCode = code; }, (error) => { console.error(`::error::${error.message}`); process.exitCode = 1; });
}
