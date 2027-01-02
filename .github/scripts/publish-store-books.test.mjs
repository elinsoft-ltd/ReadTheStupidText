import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { existsSync, mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath, pathToFileURL } from 'node:url';

import { publishedStateFrom } from './r2-wrangler.mjs';
import { delistGone, withdrawnMetaText } from './publish-store-books.mjs';
import { md5FromEtag, audioBehindLines, listenLanguages, audioEntry, bucketAudioFromState, completeAudioIds, judgedAudioIds, mayChangeOnR2, refusalMessage, completeIdsOf, onlyCompleteBooks, refuseAudioGaps, audioPackIsLive, audioUploadExists, withBucketListen, pruneUnbuiltAudio, audioPacksBehind, validPackVersions, audioUploadsFor, bytesFromMeta, hdBytesFromMeta, MAX_DELETIONS, MAX_VERSION_BUMPS, Outcome, checkDeletionLimit, delistKey, hashFromMeta, highestPackage, liveFromApi, liveStateOf, metaDiffers, planDeletions, planStoreUploads, runDeletions, readBuilt, runMetaRefresh, runUploads, stillBehind, summaryText, uploadsFor, quickPackageName, INSIDE_FILES, insideFilesIn, insidePictureLive, liveInsideChecker } from './publish-store-books.mjs';

import { addedEntry, applyAddedAtToBuiltMetas, normalisedTime, resolveAddedAt, withAddedAt } from './publish-store-books.mjs';
import { accessOf, applyAccessToBuiltMetas, refuseSharedProductIds, withAccess, paidSwitchOn, storeSafeOf } from './publish-store-books.mjs';

import { FREE_BUCKET_NAME, accessOfMeta, builtMetaOf, lazyFreeBucketApi,deleteBeforeDelisting, deletePaidPublicFiles, deletePublicBook, planPaidCleanup, knownPublicKeys, knownStateOfMeta, freeBucketApi, freeWranglerArgs, isPublicCopy, nextCursorOf, storyIdOfKey, withPublicCopy } from './publish-store-books.mjs';

import { booksSoldOneByOne, isSoldOneByOne } from './books-sold-one-by-one.mjs';
import { AUTHOR_NAME_LANGUAGES, gatePlan, refuseUnnamedWriters, unnamedWriters, unnamedWritersMessage, writerNamesFromApi } from './publish-store-books.mjs';
import { LANGUAGES as AUTHOR_TOOL_LANGUAGES } from '../../tools/dino/authors/author-names.mjs';
import { PUT_TRIES, putWithRetries } from './publish-store-books.mjs';
import { manifestOfPack, raisedInfo, readerVerdictFrom, readerVerdictOf, readersSummary, refreshReaders, sameStoryClips, withReaders, withVerdictReaders } from './publish-store-books.mjs';
import { PLAIN_INCLUDES, bookBuilderRunner, bookOrder,buildAudioPacks, byBookOutputs, deadlineOf, hideBuilderText, includesFor, parseBehind, publishBook, publishBuiltBook, runByBook, takeReadKeys, toolEnv } from './publish-store-books.mjs';

// Slice 793: only the books on the closed list have a store product; every other book is Dino Plus only (or free) and is published without one.
const LIVE_PRODUCT_NAMES = [
    'bremen_town_musicians', 'fisherman_and_jinni', 'ali_cogia', 'destination_seagull_island', 'ali_baba', 'gingerbread_man', 'three_little_pigs', 'lion_and_mouse', 'gol_baghali_cat',
    'happy_birthday_seagull', 'love_from_seagull_island', 'freddy_and_the_slipper', 'x_marks_the_treasure', 'good_enough', 'tortoise_and_hare', 'goldilocks', 'jack_and_the_beanstalk',
    'red_riding_hood', 'elves_and_shoemaker', 'little_red_hen', 'billy_goats_gruff', 'town_mouse_country_mouse', 'ugly_duckling',
];
const PLUS_ONLY = ['ant-and-grasshopper', 'fox-and-crow', 'north-wind-and-sun', 'emperors-new-clothes', 'man-boy-and-donkey', 'crow-and-pitcher', 'boy-who-cried-wolf', 'fisherman-and-his-wife'];

test('Slice 793: the closed list is exactly the 23 books that were live with a product, in either spelling; the eight new books are not on it', () => {
    assert.deepEqual(booksSoldOneByOne().map((stem) => stem.replaceAll('-', '_')).sort(), [...LIVE_PRODUCT_NAMES].sort());
    for (const name of LIVE_PRODUCT_NAMES) {
        assert.equal(isSoldOneByOne(name), true, name);
        assert.equal(isSoldOneByOne(name.replaceAll('_', '-')), true, name);
        assert.equal(accessOf({}, name.replaceAll('_', '-'), { storeSafe: true }).productId, `uk.sirous.dinoreader.book.${name}`);
    }
    for (const stem of PLUS_ONLY) {
        assert.equal(isSoldOneByOne(stem), false, stem);
        assert.deepEqual(accessOf({}, stem, { storeSafe: true }), { access: 'paid' });
    }
});

test('Slice 793: a book that is not on the list has only its access, whatever its book.json says', () => {
    assert.deepEqual(accessOf({ productId: 'uk.sirous.dinoreader.book.fox_and_crow', priceGroup: 'long' }, 'fox-and-crow', { storeSafe: true }), { access: 'paid' });
    assert.deepEqual(accessOf({ access: 'free', productId: 'own.id' }, 'fox-and-crow'), { access: 'free' });
});

test('Slice 793: gatePlan publishes a new paid book with no product: its built meta.json has no productId key and it is uploaded at once', () => {
    const root = mkdtempSync(join(tmpdir(), 'plus-only-'));
    const id = 'c'.repeat(32);
    try {
        mkdirSync(join(root, id));
        writeFileSync(join(root, id, 'meta.json'), '{"version":1,"productId":"uk.sirous.dinoreader.book.fox-and-crow","priceGroup":"long"}');
        const contentById = new Map([[id, { stem: 'fox-and-crow', info: { id, kind: 'Store', productId: 'own.id' } }]]);
        const plan = gatePlan(root, [{ id, version: 1 }], { live: [], contentById, storeSafe: true, state: null, complete: null });
        assert.deepEqual(plan.map((item) => item.outcome), [Outcome.Upload]);
        assert.deepEqual(JSON.parse(readFileSync(join(root, id, 'meta.json'), 'utf8')), { version: 1, access: 'paid' });
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 793: books without a product never count as sharing one', () => {
    assert.doesNotThrow(() => refuseSharedProductIds([{ stem: 'fox-and-crow', info: {} }, { stem: 'crow-and-pitcher', info: {} }, { stem: 'new-book', info: { productId: 'uk.sirous.dinoreader.book.goldilocks' } }, { stem: 'goldilocks', info: {} }]));
});

// Slice 570: the public copy of a free book's files, and the delete when a book turns paid or is delisted.
const ID570 = 'a'.repeat(32);
const upload570 = (name, folder = '/b') => ({ name, key: `dinoreader/stories/${ID570}/${name}`, path: `${folder}/${name}`, contentType: 'application/octet-stream' });
const copyHarness = (metaText) => {
    const events = [];
    const put = withPublicCopy((upload) => events.push(`private:${upload.name}`), {
        putFree: (upload) => events.push(`public:${upload.name}`),
        readMeta: () => metaText,
        warn: (line) => events.push(`warn:${line.slice(0, 30)}`),
    });
    return { events, put };
};

test('Slice 570: access is read as the Worker reads it (free only when absent, null or exactly "free"), unreadable is null', () => {
    for (const wrong of ['"Paid"', '"premium"', 'true', '1', '"Free"']) assert.equal(accessOfMeta(`{"access":${wrong}}`), 'paid', wrong);
    assert.equal(accessOfMeta('{"access":null}'), 'free');
    assert.equal(accessOfMeta('{"access":"paid"}'), 'paid');
    assert.equal(accessOfMeta('{"access":"free"}'), 'free');
    assert.equal(accessOfMeta('{}'), 'free');
    assert.equal(accessOfMeta('not json'), null);
    assert.equal(accessOfMeta('[1]'), null);
});

test('Slice 570: the cover, package, quick, high-res and audio packs are copied; meta.json and a listening track never', () => {
    for (const name of ['cover.jpg', 'story-v3.dino', 'story-v3.hd.dino', 'story-v3.quick.dino', 'audio-en-v2.zip', 'audio-pt-br-v1.zip']) assert.equal(isPublicCopy({ name }), true, name);
    for (const name of ['meta.json', 'listen-en-v2.m4a']) assert.equal(isPublicCopy({ name }), false, name);
});

test('Slice 570: a free file is copied to the public bucket right after the private put, under the same key', () => {
    const { events, put } = copyHarness('{"access":"free"}');
    for (const name of ['audio-en-v1.zip', 'cover.jpg', 'story-v1.dino', 'meta.json']) put(upload570(name));
    assert.deepEqual(events, ['private:audio-en-v1.zip', 'public:audio-en-v1.zip', 'private:cover.jpg', 'public:cover.jpg', 'private:story-v1.dino', 'public:story-v1.dino', 'private:meta.json']);
    assert.deepEqual(freeWranglerArgs(upload570('story-v1.dino')), ['r2', 'object', 'put', `${FREE_BUCKET_NAME}/dinoreader/stories/${ID570}/story-v1.dino`, '--file', '/b/story-v1.dino', '--remote', '--content-type', 'application/octet-stream']);
});

test('Slice 570: a paid book copies nothing to the public bucket', () => {
    const { events, put } = copyHarness('{"access":"paid"}');
    put(upload570('story-v1.dino'));
    put(upload570('meta.json'));
    assert.deepEqual(events, ['private:story-v1.dino', 'private:meta.json']);
});

test('Slice 570: a book whose meta cannot be read is neither copied nor deleted; a failed copy is a warning, not a failure', () => {
    const unreadable = copyHarness('???');
    unreadable.put(upload570('story-v1.dino'));
    unreadable.put(upload570('meta.json'));
    assert.deepEqual(unreadable.events, ['private:story-v1.dino', 'private:meta.json']);
    const warnings = [];
    const put = withPublicCopy(() => {}, { putFree: () => { throw new Error('no such bucket'); }, readMeta: () => '{"access":"free"}', warn: (line) => warnings.push(line) });
    put(upload570('story-v1.dino'));
    assert.equal(warnings.length, 1);
    assert.match(warnings[0], /no such bucket/);
});

test('Slice 570 check #1: a delisted book whose public files cannot be deleted stays out of the removal (so it is planned again next run); the others go on', async () => {
    const other = 'b'.repeat(32);
    const api = { list: async (prefix) => { if (prefix.includes(ID570)) throw new Error('listing answered 403'); return []; }, remove: async () => {}, purge: async () => {} };
    const { removable, errors } = await deleteBeforeDelisting([{ id: ID570 }, { id: other }], api);
    assert.deepEqual(removable.map((story) => story.id), [other]);
    assert.equal(errors.length, 1);
    assert.match(errors[0].message, /not delisted/);
    assert.equal(storyIdOfKey('crashes/x'), null);
});

const fakeApi = (pages, calls) => async (url, init = {}) => {
    calls.push(`${init.method ?? 'GET'} ${url}`);
    if (url.includes('/objects?')) {
        const page = pages.shift();
        return { status: page.status ?? 200, ok: (page.status ?? 200) < 400, json: async () => page.body };
    }
    if (url.includes('/zones?name=')) return { status: 200, ok: true, json: async () => ({ result: [{ id: 'zone1' }] }) };
    return { status: 200, ok: true, json: async () => ({ success: true }) };
};

test('Slice 570: deleting a book lists every page of its prefix, deletes each key and purges the CDN copies', async () => {
    const calls = [];
    const pages = [
        { body: { result: [{ key: `dinoreader/stories/${ID570}/a.dino` }], result_info: { cursor: 'next' } } },
        { body: { result: [{ key: `dinoreader/stories/${ID570}/b.zip` }], result_info: {} } },
    ];
    const api = freeBucketApi({ CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'acct' }, fakeApi(pages, calls));
    const keys = await deletePublicBook(ID570, api);
    assert.equal(keys.length, 2);
    assert.equal(calls.filter((call) => call.startsWith('DELETE ')).length, 2);
    assert.ok(calls.some((call) => call.includes('cursor=next')));
    assert.ok(calls.some((call) => call.startsWith('POST ') && call.endsWith('/zones/zone1/purge_cache')));
    assert.equal(nextCursorOf({ result_info: { cursor: '' } }), null);
});

const credentials570 = { CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'acct' };

test('the CDN purge (zone lookup and purge) uses CLOUDFLARE_PURGE_TOKEN when set; the bucket calls keep CLOUDFLARE_API_TOKEN', async () => {
    const seen = [];
    const fetchFn = async (url, init = {}) => {
        seen.push(`${init.method ?? 'GET'} ${url.includes('/zones') ? 'zone' : 'bucket'} ${init.headers.Authorization}`);
        if (url.includes('/objects?')) return { status: 200, ok: true, json: async () => ({ result: [{ key: 'k' }], result_info: {} }) };
        if (url.includes('/zones?name=')) return { status: 200, ok: true, json: async () => ({ result: [{ id: 'zone1' }] }) };
        return { status: 200, ok: true, json: async () => ({ success: true }) };
    };
    await deletePublicBook(ID570, freeBucketApi({ ...credentials570, CLOUDFLARE_PURGE_TOKEN: 'p' }, fetchFn));
    assert.ok(seen.filter((line) => line.includes(' zone ')).length >= 2);
    assert.ok(seen.filter((line) => line.includes(' zone ')).every((line) => line.endsWith('Bearer p')));
    assert.ok(seen.filter((line) => line.includes(' bucket ')).every((line) => line.endsWith('Bearer t')));
    seen.length = 0;
    await freeBucketApi(credentials570, fetchFn).purge(['k']);
    assert.ok(seen.every((line) => line.endsWith('Bearer t')));
});

test('Slice 570 review #2: a 404 or any other error on list throws (never "empty"), and the API needs a token and an account id', async () => {
    for (const status of [404, 403, 500]) {
        await assert.rejects(() => freeBucketApi(credentials570, fakeApi([{ status, body: null }], [])).list('p'), new RegExp(`answered ${status}`));
    }
    assert.throws(() => freeBucketApi({ CLOUDFLARE_API_TOKEN: 't' }), /both needed/);
    assert.throws(() => freeBucketApi({ CLOUDFLARE_ACCOUNT_ID: 'a' }), /both needed/);
});

test('Slice 570 review #3: a failed purge fails the delete; a partial delete purges what it deleted, then throws', async () => {
    const noPermission = { list: async () => ['k'], remove: async () => {}, purge: async () => { throw new Error('no permission'); } };
    await assert.rejects(() => deletePublicBook(ID570, noPermission), /no permission/);
    const purged = [];
    const partial = { list: async () => ['a', 'b', 'c'], remove: async (key) => { if (key === 'b') throw new Error('delete b failed'); }, purge: async (keys) => { purged.push(...keys); } };
    await assert.rejects(() => deletePublicBook(ID570, partial), /delete b failed/);
    assert.deepEqual(purged, ['a']);
});

test('Slice 570 review #1: the paid cleanup runs for every paid id, a failing one is blocked and reported, the others go on', async () => {
    const other = 'b'.repeat(32);
    const api = { list: async (prefix) => { if (prefix.includes(ID570)) throw new Error('listing answered 403'); return []; }, remove: async () => {}, purge: async () => {} };
    const { blocked, errors } = await deletePaidPublicFiles([ID570, other], api);
    assert.deepEqual([...blocked], [ID570]);
    assert.equal(errors.length, 1);
    assert.match(errors[0].message, /listing answered 403/);
    const root = mkdtempSync(join(tmpdir(), 'paid570-'));
    for (const [id, access] of [[ID570, 'paid'], [other, 'free']]) {
        mkdirSync(join(root, id));
        writeFileSync(join(root, id, 'meta.json'), JSON.stringify({ access }));
    }
    assert.deepEqual([...planPaidCleanup(root, [{ id: ID570 }, { id: other }]).targets.keys()], [ID570]);
    rmSync(root, { recursive: true, force: true });
});

const FINAL_OTHER = 'b'.repeat(32);
const finalRoot = (files) => {
    const root = mkdtempSync(join(tmpdir(), 'paid570c-'));
    for (const [id, text] of Object.entries(files)) {
        mkdirSync(join(root, id));
        if (text !== null) writeFileSync(join(root, id, 'meta.json'), text);
    }
    return root;
};
const storeContent = (id, access, kind = 'store') => [id, { stem: `stem-${id.slice(0, 2)}`, info: { id, kind, access } }];

test('Slice 570 final #2/#3/#4: an unreadable or unparsable meta.json is warned and skipped, or blocked when published, and never aborts the plan for the other books', () => {
    const missing = 'c'.repeat(32);
    const garbled = 'd'.repeat(32);
    const root = finalRoot({ [ID570]: '{"access":"paid","version":2}', [missing]: null, [garbled]: '{"access":"pa' });
    const warnings = [];
    const built = [ID570, missing, garbled].map((id) => ({ id }));
    const skipped = planPaidCleanup(root, built, { warn: (line) => warnings.push(line) });
    assert.deepEqual([...skipped.targets.keys()], [ID570]);
    assert.equal(warnings.length, 2);
    assert.equal(skipped.errors.length, 0);
    const published = planPaidCleanup(root, built, { publishing: new Set([garbled, missing]), warn: () => {} });
    assert.deepEqual([...published.targets.keys()], [ID570]);
    assert.deepEqual([...published.blocked].sort(), [missing, garbled].sort());
    assert.equal(published.errors.length, 2);
    rmSync(root, { recursive: true, force: true });
});

test('Slice 570 final #2: a store book that book.json makes paid is cleaned although it is not built this run; free, non-store and built-free books are not', () => {
    const root = finalRoot({ [FINAL_OTHER]: '{"access":"free"}' });
    const contentById = new Map([storeContent(ID570, 'paid'), storeContent('c'.repeat(32), 'free'), storeContent('d'.repeat(32), 'paid', 'ad'), storeContent(FINAL_OTHER, 'free')]);
    const live = [{ id: ID570, version: 3, audio: { en: { version: 2 } } }];
    const { targets } = planPaidCleanup(root, [{ id: FINAL_OTHER }], { contentById, live });
    assert.deepEqual([...targets.keys()], [ID570]);
    assert.ok(targets.get(ID570).includes(`dinoreader/stories/${ID570}/story-v3.dino`));
    assert.ok(targets.get(ID570).includes(`dinoreader/stories/${ID570}/audio-en-v2.zip`));
    rmSync(root, { recursive: true, force: true });
});

test('Slice 719: a paid starter that is not built this run is cleaned too; a free starter is not', () => {
    const root = finalRoot({});
    const contentById = new Map([storeContent(ID570, 'paid', 'starter'), storeContent(FINAL_OTHER, 'free', 'starter')]);
    const { targets } = planPaidCleanup(root, [], { contentById, live: [{ id: ID570, version: 3 }] });
    assert.deepEqual([...targets.keys()], [ID570]);
    assert.ok(targets.get(ID570).includes(`dinoreader/stories/${ID570}/story-v3.dino`));
    rmSync(root, { recursive: true, force: true });
});

test('Slice 570 final #2: a built folder with a broken meta.json is still cleaned when book.json says paid', () => {
    const root = finalRoot({ [ID570]: 'oops' });
    const { targets } = planPaidCleanup(root, [{ id: ID570 }], { contentById: new Map([storeContent(ID570, 'paid')]), warn: () => {} });
    assert.deepEqual([...targets.keys()], [ID570]);
    rmSync(root, { recursive: true, force: true });
});

test('Slice 570 final #1: known keys are purged even when the list is empty (a purge that failed last run is redone); nothing known and nothing listed purges nothing', async () => {
    const purged = [];
    const api = { list: async () => [], remove: async () => {}, purge: async (keys) => { purged.push(...keys); } };
    const known = knownPublicKeys(ID570, knownStateOfMeta('{"version":2,"audio":{"fa":{"version":4}}}'));
    await deletePublicBook(ID570, api, known);
    assert.deepEqual(purged.sort(), known.sort());
    assert.ok(known.includes(`dinoreader/stories/${ID570}/story-v2.dino`) && known.includes(`dinoreader/stories/${ID570}/story-v1.quick.dino`) && known.includes(`dinoreader/stories/${ID570}/audio-fa-v4.zip`) && known.includes(`dinoreader/stories/${ID570}/cover.jpg`));
    purged.length = 0;
    await deletePublicBook(ID570, api, []);
    assert.deepEqual(purged, []);
    assert.deepEqual(knownStateOfMeta('not json'), {});
});

test('Slice 570 final #1: a purge that failed last run is retried by the next run for a paid book and for a delisted one', async () => {
    const purged = [];
    const api = { list: async () => [], remove: async () => {}, purge: async (keys) => { purged.push(...keys); } };
    const { errors } = await deletePaidPublicFiles([ID570], api, undefined, (id) => knownPublicKeys(id, { version: 1 }));
    assert.equal(errors.length, 0);
    assert.ok(purged.includes(`dinoreader/stories/${ID570}/story-v1.dino`));
    purged.length = 0;
    const { removable } = await deleteBeforeDelisting([{ id: ID570, version: 5 }], api);
    assert.equal(removable.length, 1);
    assert.ok(purged.includes(`dinoreader/stories/${ID570}/story-v5.dino`));
});

const configAnswer = (body, ok = true) => async () => ({ ok, status: ok ? 200 : 503, json: async () => body });
const noWait = async () => {};

test('Slice 346 check3 #1: storeSafe is derived from the live app-config on every run, strictly paidBooks.enabled === true', async () => {
    assert.equal(await paidSwitchOn({}, configAnswer({ paidBooks: { enabled: true } }), noWait), true);
    for (const body of [{ paidBooks: { enabled: 'true' } }, { paidBooks: { enabled: 1 } }, { paidBooks: {} }, {}]) {
        assert.equal(await paidSwitchOn({}, configAnswer(body), noWait), false);
    }
});

test('Slice 346 check3: an unreadable config fails the run after 3 tries, it never counts as off', async () => {
    let calls = 0;
    const down = async () => { calls++; throw new Error('offline'); };
    await assert.rejects(() => paidSwitchOn({}, down, noWait), /could not be read after 3 tries \(offline\)/);
    assert.equal(calls, 3);
    await assert.rejects(() => paidSwitchOn({}, configAnswer({}, false), noWait), /answered 503/);
    for (const body of [null, 'x', [1]]) await assert.rejects(() => paidSwitchOn({}, configAnswer(body), noWait), /not a JSON object/);
    await assert.rejects(() => paidSwitchOn({}, async () => ({ ok: true, json: async () => { throw new Error('bad json'); } }), noWait), /bad json/);
});

test('Slice 346 check3: a read that fails twice then succeeds decides on the success', async () => {
    let calls = 0;
    const flaky = async () => { if (++calls < 3) throw new Error('blip'); return { ok: true, json: async () => ({ paidBooks: { enabled: true } }) }; };
    assert.equal(await paidSwitchOn({}, flaky, noWait), true);
    assert.equal(calls, 3);
});

test('Slice 346 check3 #1/#2: two runs read the same live config and write the same ids; only the local flag can force on', async () => {
    const on = configAnswer({ paidBooks: { enabled: true } });
    assert.equal(await storeSafeOf([], {}, on, noWait), true);
    assert.equal(await storeSafeOf(['--verify'], {}, on, noWait), true);
    assert.equal(await storeSafeOf([], {}, configAnswer({ paidBooks: { enabled: false } }), noWait), false);
    assert.equal(await storeSafeOf(['--force-paid-switch-on'], {}, configAnswer({ paidBooks: { enabled: false } }), noWait), true);
    assert.equal(await storeSafeOf([], { PAID_SWITCH_ON: 'true' }, configAnswer({}), noWait), false);
});

const A = 'a'.repeat(32);
const B = 'b'.repeat(32);

test('Slice 346: a book is paid unless book.json says free, and its product id defaults from the folder name', () => {
    assert.deepEqual(accessOf({ access: 'free' }, 'lion-and-mouse'), { access: 'free', productId: 'uk.sirous.dinoreader.book.lion-and-mouse' });
    assert.deepEqual(accessOf({ access: 'free' }, 'lion-and-mouse', { storeSafe: true }), { access: 'free', productId: 'uk.sirous.dinoreader.book.lion_and_mouse' });
    assert.equal(accessOf({}, 'billy-goats-gruff', { storeSafe: true }).productId, 'uk.sirous.dinoreader.book.billy_goats_gruff');
    assert.deepEqual(accessOf({}, 'goldilocks'), { access: 'paid', productId: 'uk.sirous.dinoreader.book.goldilocks' });
    assert.deepEqual(accessOf({ access: 'FREE', productId: ' x.y.z ' }, 'goldilocks'), { access: 'paid', productId: 'x.y.z' });
});

test('Slice 346: access and productId reach meta.json, and an unchanged meta is returned as it was', () => {
    const fields = { access: 'paid', productId: 'uk.sirous.dinoreader.book.g' };
    const written = withAccess('{"version":2}', fields);
    assert.deepEqual(JSON.parse(written), { version: 2, ...fields });
    assert.equal(withAccess(written, fields), written);
    assert.equal(withAccess('not json', fields), 'not json');
});

test("Slice 647a: a book.json's own price group reaches meta.json; with none the meta carries no priceGroup", () => {
    const grouped = accessOf({ priceGroup: ' long ' }, 'goldilocks');
    assert.equal(grouped.priceGroup, 'long');
    const written = withAccess('{"version":2}', grouped);
    assert.equal(JSON.parse(written).priceGroup, 'long');
    assert.equal(withAccess(written, grouped), written);
    assert.equal('priceGroup' in JSON.parse(withAccess(written, accessOf({}, 'goldilocks'))), false);
});

test('Slice 346: built metas are rewritten from the content folder found by id; a book with no folder is left alone', () => {
    const root = mkdtempSync(join(tmpdir(), 'access-'));
    try {
        for (const id of [A, B]) {
            mkdirSync(join(root, id));
            writeFileSync(join(root, id, 'meta.json'), '{"version":1}');
        }
        applyAccessToBuiltMetas(root, [{ id: A }, { id: B }], new Map([[A, { stem: 'goldilocks', info: { access: 'free' } }]]));
        assert.deepEqual(JSON.parse(readFileSync(join(root, A, 'meta.json'), 'utf8')), { version: 1, access: 'free', productId: 'uk.sirous.dinoreader.book.goldilocks' });
        assert.equal(readFileSync(join(root, B, 'meta.json'), 'utf8'), '{"version":1}');
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

// check2 #1/#2 golden test: main's logic, copied here as the expectation (access from book.json, productId its own or prefix + stem, nothing refused, nothing underscored).
function mainBuiltMeta(text, info, stem) {
    const own = typeof info?.productId === 'string' && info.productId.trim() !== '' ? info.productId.trim() : `uk.sirous.dinoreader.book.${stem}`;
    const meta = JSON.parse(text);
    const access = info?.access === 'free' ? 'free' : 'paid';
    if (meta.access === access && meta.productId === own) return text;
    return `${JSON.stringify({ ...meta, access, productId: own }, null, 2)}\n`;
}

test('Slice 346 check2 #1/#2 golden: with the switch-on flag off the built metas are byte-identical to main\'s, and two colliding stems throw nothing', () => {
    const root = mkdtempSync(join(tmpdir(), 'access-golden-'));
    try {
        const stems = [['ali-baba', {}], ['ali_baba', {}], ['lion-and-mouse', { access: 'free' }], ['good-enough', { productId: ' own.id ' }], ['goldilocks', {}]];
        const metas = ['{"version":1}', '{"version":1}', '{"version":3,"productId":"uk.sirous.dinoreader.book.lion-and-mouse"}', '{"version":2,"access":"paid","productId":"own.id"}', '{"version":4,"access":"paid","productId":"uk.sirous.dinoreader.book.goldilocks"}'];
        const ids = stems.map((_, i) => String(i).repeat(32));
        const content = new Map(stems.map(([stem, info], i) => [ids[i], { stem, info }]));
        ids.forEach((id, i) => {
            mkdirSync(join(root, id));
            writeFileSync(join(root, id, 'meta.json'), metas[i]);
        });
        assert.doesNotThrow(() => applyAccessToBuiltMetas(root, ids.map((id) => ({ id })), content));
        ids.forEach((id, i) => assert.equal(readFileSync(join(root, id, 'meta.json'), 'utf8'), mainBuiltMeta(metas[i], stems[i][1], stems[i][0])));
        assert.throws(() => applyAccessToBuiltMetas(root, [], content, { storeSafe: true }), /ali_baba/);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 346 medium #5 (decided): with the switch-on flag a built meta carrying an old hyphenated id is rewritten to the underscore id; book.json\'s own productId still wins', () => {
    const root = mkdtempSync(join(tmpdir(), 'access-live-'));
    try {
        for (const id of [A, B]) {
            mkdirSync(join(root, id));
            writeFileSync(join(root, id, 'meta.json'), '{"version":1,"productId":"uk.sirous.dinoreader.book.lion-and-mouse"}');
        }
        const content = new Map([[A, { stem: 'lion-and-mouse', info: {} }], [B, { stem: 'goldilocks', info: { productId: 'own.id' } }]]);
        applyAccessToBuiltMetas(root, [{ id: A }, { id: B }], content, { storeSafe: true });
        assert.equal(JSON.parse(readFileSync(join(root, A, 'meta.json'), 'utf8')).productId, 'uk.sirous.dinoreader.book.lion_and_mouse');
        assert.equal(JSON.parse(readFileSync(join(root, B, 'meta.json'), 'utf8')).productId, 'own.id');
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 346 check8 #10: two paid stems that map to one product id are refused; a free one or an explicit id is fine', () => {
    assert.throws(() => refuseSharedProductIds([{ stem: 'ali-baba', info: {} }, { stem: 'ali_baba', info: {} }]), /ali_baba.*ali-baba, ali_baba/);
    assert.doesNotThrow(() => refuseSharedProductIds([{ stem: 'ali-baba', info: {} }, { stem: 'ali_baba', info: { access: 'free' } }]));
    assert.doesNotThrow(() => refuseSharedProductIds([{ stem: 'ali-baba', info: {} }, { stem: 'ali_baba', info: { productId: 'own.id' } }]));
});

const outcomeOf = (built, live) => planStoreUploads(built, live).map((item) => item.outcome);

test('a book that is not live yet is uploaded', () => {
    assert.deepEqual(outcomeOf([{ id: A, version: 1 }], []), [Outcome.Upload]);
});

test('a book behind the live one is uploaded, an equal one is not', () => {
    assert.deepEqual(outcomeOf([{ id: A, version: 6 }, { id: B, version: 2 }], [{ id: A, version: 1 }, { id: B, version: 2 }]), [Outcome.Upload, Outcome.UpToDate]);
});

test('a built version lower than live is never uploaded', () => {
    assert.deepEqual(outcomeOf([{ id: A, version: 3 }], [{ id: A, version: 5 }]), [Outcome.LiveNewer]);
});

test('bad meta (no version, a string, zero, a bad id) is invalid and never uploaded', () => {
    assert.deepEqual(outcomeOf([{ id: A, version: null }, { id: A, version: '4' }, { id: A, version: 0 }, { id: 'nope', version: 2 }], []), Array(4).fill(Outcome.Invalid));
});

test('uploads go cover, package, then meta.json last', () => {
    const names = uploadsFor({ id: A, version: 6 }, '/s/a', true).map((upload) => upload.name);
    assert.deepEqual(names, ['cover.jpg', 'story-v6.dino', 'meta.json']);
    assert.deepEqual(uploadsFor({ id: A, version: 6 }, '/s/a', false).map((upload) => upload.name), ['story-v6.dino', 'meta.json']);
    assert.equal(uploadsFor({ id: A, version: 6 }, '/s/a', true)[2].key, `dinoreader/stories/${A}/meta.json`);
});

test('Slice 648 A3: the inside pictures go up after the cover and before the package and meta.json', () => {
    const names = uploadsFor({ id: A, version: 6 }, '/s/a', true, false, false, INSIDE_FILES).map((upload) => upload.name);
    assert.deepEqual(names, ['cover.jpg', 'inside-1.jpg', 'inside-2.jpg', 'inside-3.jpg', 'story-v6.dino', 'meta.json']);
    assert.equal(uploadsFor({ id: A, version: 6 }, '/s/a', true, false, false, INSIDE_FILES)[2].key, `dinoreader/stories/${A}/inside-2.jpg`);
    assert.equal(uploadsFor({ id: A, version: 6 }, '/s/a', true, false, false, INSIDE_FILES)[1].contentType, 'image/jpeg');
});

test('Slice 648 A3: insideFilesIn lists only the inside pictures the folder holds, and a same-version meta refresh uploads them before meta.json', () => {
    const root = mkdtempSync(join(tmpdir(), 'inside-'));
    try {
        const folder = join(root, A);
        mkdirSync(folder);
        writeFileSync(join(folder, 'meta.json'), '{"version":3,"blurbs":{"en":"x"}}');
        assert.deepEqual(insideFilesIn(folder), []);
        INSIDE_FILES.forEach((name) => writeFileSync(join(folder, name), 'jpg'));
        assert.deepEqual(insideFilesIn(folder), INSIDE_FILES);
        const puts = [];
        runMetaRefresh([{ id: A, version: 3, outcome: Outcome.UpToDate }], root, { put: (upload) => puts.push(upload.name), liveMeta: () => '{"version":3}', insideExists: () => false });
        assert.deepEqual(puts, ['inside-1.jpg', 'inside-2.jpg', 'inside-3.jpg', 'meta.json']);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 693 A3: an unchanged-meta same-version book gains the inside pictures the bucket lacks, and never re-sends ones that are there', () => {
    const root = mkdtempSync(join(tmpdir(), 'inside-'));
    try {
        const folder = join(root, A);
        mkdirSync(folder);
        writeFileSync(join(folder, 'meta.json'), '{"version":3}');
        INSIDE_FILES.forEach((name) => writeFileSync(join(folder, name), 'jpg'));
        const plan = [{ id: A, version: 3, outcome: Outcome.UpToDate }];
        const puts = [];
        const there = new Set([`dinoreader/stories/${A}/inside-2.jpg`]);
        const done = runMetaRefresh(plan, root, { put: (upload) => puts.push(upload.name), liveMeta: () => '{"version":3}', insideExists: (upload) => there.has(upload.key) });
        assert.deepEqual(puts, ['inside-1.jpg', 'inside-3.jpg']);
        assert.deepEqual(done, []);
        const again = [];
        runMetaRefresh(plan, root, { put: (upload) => again.push(upload.name), liveMeta: () => '{"version":3}', insideExists: () => true });
        assert.deepEqual(again, []);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

function insideBook(meta, version = 3) {
    const root = mkdtempSync(join(tmpdir(), 'inside-'));
    const folder = join(root, A);
    mkdirSync(folder);
    writeFileSync(join(folder, 'meta.json'), meta);
    INSIDE_FILES.forEach((name) => writeFileSync(join(folder, name), 'jpg'));
    return { root, plan: [{ id: A, version, outcome: Outcome.UpToDate }] };
}

test('Slice 693 A3: a failing picture put does not skip the changed meta.json, and still fails the run naming the book and the reason', () => {
    const { root, plan } = insideBook('{"version":3,"x":2}');
    try {
        const puts = [];
        const put = (upload) => { if (upload.name === 'inside-2.jpg') throw new Error('wrangler broke'); puts.push(upload.name); };
        assert.throws(() => runMetaRefresh(plan, root, { put, liveMeta: () => '{"version":3,"x":1}', insideExists: () => false }), (error) => {
            assert.match(error.message, new RegExp(`${A}: inside pictures: inside-2.jpg: wrangler broke`));
            assert.deepEqual(error.done, [A]);
            return true;
        });
        assert.deepEqual(puts, ['inside-1.jpg', 'inside-3.jpg', 'meta.json']); // the other pictures are still tried; meta.json still goes
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 704 B2: two failing picture puts are both tried and both named', () => {
    const { root, plan } = insideBook('{"version":3}');
    try {
        const put = (upload) => { throw new Error(`no ${upload.name}`); };
        assert.throws(() => runMetaRefresh(plan, root, { put, liveMeta: () => '{"version":3}', insideExists: () => false }), /inside-1\.jpg: no inside-1\.jpg, inside-2\.jpg: no inside-2\.jpg, inside-3\.jpg: no inside-3\.jpg/);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 704 B2: without an inside check no picture is sent, even for a book whose package is not there', () => {
    const { root, plan } = insideBook('{"version":3}');
    try {
        const puts = [];
        runMetaRefresh(plan, root, { put: (upload) => puts.push(upload.name), liveMeta: () => '{"version":3}', packageExists: () => false });
        assert.deepEqual(puts, []);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 704 B2: a store that answers no inside request with 200 or 404 is reported as an error', async () => {
    const { root, plan } = insideBook('{"version":3}');
    const warn = console.warn;
    console.warn = () => {};
    try {
        for (const status of [401, 403, 429, 500]) {
            const refused = await liveInsideChecker(plan, root, 'https://x.example/stories', { fetchFn: async () => ({ status }), warn: () => {} });
            assert.match(refused.error.message, /3 of the 3 inside picture requests with neither 200 nor 404/, `status ${status}`);
        }
        const offline = await liveInsideChecker(plan, root, 'https://x.example/stories', { fetchFn: async () => { throw new Error('offline'); }, warn: () => {} });
        assert.match(offline.error.message, /3 of the 3 inside picture requests with neither 200 nor 404/);
        for (const status of [200, 404]) {
            const answered = await liveInsideChecker(plan, root, 'https://x.example/stories', { fetchFn: async () => ({ status }), warn: () => {} });
            assert.equal(answered.error, null, `status ${status}`);
        }
        const nothingAsked = await liveInsideChecker([], root, 'https://x.example/stories');
        assert.equal(nothingAsked.error, null);
    } finally {
        console.warn = warn;
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 704 B2: a dry run makes no request to the store (no HEAD, no put)', () => {
    const root = mkdtempSync(join(tmpdir(), 'dry-run-'));
    try {
        const folder = join(root, 'store', A);
        mkdirSync(folder, { recursive: true });
        writeFileSync(join(folder, 'meta.json'), '{"version":3}');
        INSIDE_FILES.forEach((name) => writeFileSync(join(folder, name), 'jpg'));
        mkdirSync(join(root, 'content', 'dino', 'a-book'), { recursive: true });
        writeFileSync(join(root, 'content', 'dino', 'a-book', 'book.json'), JSON.stringify({ id: A, access: 'free' }));
        writeFileSync(join(root, 'live.json'), JSON.stringify({ stories: [{ id: A, version: 3, title: 'A' }] }));
        writeFileSync(join(root, 'preload.mjs'), "globalThis.fetch = async (url) => { console.log(`FETCH ${url}`); return { status: 404, ok: false }; };\n");
        const script = fileURLToPath(new URL('./publish-store-books.mjs', import.meta.url));
        const run = spawnSync(process.execPath, ['--import', pathToFileURL(join(root, 'preload.mjs')).href, script, '--dry-run', '--root', join(root, 'store'), '--live-file', join(root, 'live.json'), '--force-paid-switch-on'],
            { cwd: root, encoding: 'utf8', env: { ...process.env, CLOUDFLARE_API_TOKEN: '', CLOUDFLARE_ACCOUNT_ID: '' } });
        assert.equal(run.status, 0, run.stderr);
        assert.match(run.stdout, new RegExp(`${Outcome.UpToDate}: ${A}`));
        assert.doesNotMatch(run.stdout, /FETCH /);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 704 B2: a change under a book\'s inside/ folder is picture-only for tools-selftests', () => {
    const yml = readFileSync(new URL('../workflows/tools-selftests.yml', import.meta.url), 'utf8');
    const line = yml.split('\n').find((text) => text.includes("{ grep -vE '^content/dino/"));
    const exempt = [...line.matchAll(/grep -vE '([^']+)'/g)].map((match) => new RegExp(match[1]));
    const moved = (path) => !exempt.some((pattern) => pattern.test(path));
    assert.equal(moved('content/dino/a-book/inside/inside-1.jpg'), false);
    assert.equal(moved('content/dino/a-book/inside/prompt.md'), false);
    assert.equal(moved('content/dino/a-book/story.md'), true);
});

test('Slice 704 B3: the privacy page says which notification count depends on the answer', () => {
    const page = readFileSync(new URL('../../site/dino/privacy.html', import.meta.url), 'utf8');
    assert.match(page, /this step count is the same whatever the answer; the answer itself is the separate count described below/);
});

test('Slice 693 A3: a changed-meta book that also lacks pictures sends the pictures first, then meta.json', () => {
    const { root, plan } = insideBook('{"version":3,"x":2}');
    try {
        const puts = [];
        const done = runMetaRefresh(plan, root, { put: (upload) => puts.push(upload.name), liveMeta: () => '{"version":3,"x":1}', insideExists: () => false });
        assert.deepEqual(puts, ['inside-1.jpg', 'inside-2.jpg', 'inside-3.jpg', 'meta.json']);
        assert.deepEqual(done, [A]);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 693 A3: version guard: no picture and no meta.json goes up when the bucket holds another version', () => {
    const { root, plan } = insideBook('{"version":3,"x":2}');
    const warn = console.warn;
    console.warn = () => {};
    try {
        const puts = [];
        const done = runMetaRefresh(plan, root, { put: (upload) => puts.push(upload.name), liveMeta: () => '{"version":4}', insideExists: () => false });
        assert.deepEqual(puts, []);
        assert.deepEqual(done, []);
    } finally {
        console.warn = warn;
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 693 A3: the live check maps 200 to present, 404 to missing, any other status or a network error to present with a warning', async () => {
    const warnings = [];
    const answer = (status) => insidePictureLive('https://s/api/stories', A, 'inside-1.jpg', { fetchFn: async () => ({ status }), warn: (text) => warnings.push(text) });
    assert.equal(await answer(200), true);
    assert.equal(await answer(404), false);
    assert.deepEqual(warnings, []);
    assert.equal(await answer(503), true);
    assert.equal(await insidePictureLive('https://s/api/stories', A, 'inside-1.jpg', { fetchFn: async () => { throw new Error('offline'); }, warn: (text) => warnings.push(text) }), true);
    assert.equal(warnings.length, 2);
    assert.match(warnings[1], /offline/);
});

test('Slice 693 A3: liveInsideChecker asks only up-to-date books that hold pictures, at the picture address with HEAD, and unasked pictures count as present', async () => {
    const { root, plan } = insideBook('{"version":3}');
    try {
        const calls = [];
        const fetchFn = async (url, init) => { calls.push(`${init.method} ${url.split('?')[0]}`); return { status: url.includes('inside-2') ? 404 : 200 }; };
        const exists = await liveInsideChecker([...plan, { id: B, version: 1, outcome: Outcome.Upload }], root, 'https://s/api/stories', { fetchFn });
        assert.deepEqual(calls.sort(), [1, 2, 3].map((n) => `HEAD https://s/api/stories/${A}/inside-${n}`));
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-2.jpg` }), false);
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-1.jpg` }), true);
        assert.equal(exists({ key: `dinoreader/stories/${B}/inside-2.jpg` }), true);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 750 L2: one refused inside picture request fails the run at its end, naming the picture, and the other pictures still count', async () => {
    const { root, plan } = insideBook('{"version":3}');
    try {
        const fetchFn = async (url) => ({ status: url.includes('inside-2') ? 503 : url.includes('inside-3') ? 404 : 200 });
        const exists = await liveInsideChecker(plan, root, 'https://s/api/stories', { fetchFn, warn: () => {} });
        assert.match(exists.error.message, new RegExp(`1 of the 3 inside picture requests with neither 200 nor 404.*${A}/inside-2\\.jpg \\(503\\)`));
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-3.jpg` }), false);
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-2.jpg` }), true);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 750 L2: md5FromEtag reads the quoted MD5 hex, with or without W/, and nothing else', () => {
    const hex = 'D41D8CD98F00B204E9800998ECF8427E';
    assert.equal(md5FromEtag(`"${hex}"`), hex.toLowerCase());
    assert.equal(md5FromEtag(`W/"${hex}"`), hex.toLowerCase());
    assert.equal(md5FromEtag(hex.toLowerCase()), hex.toLowerCase());
    for (const bad of [null, undefined, '', '"abc"', '"d41d8cd98f00b204e9800998ecf8427e-3"']) assert.equal(md5FromEtag(bad), null);
});

test('Slice 750 L2: a live inside picture whose ETag differs from the built file is sent again; a matching or unusable ETag is not', async () => {
    const { root, plan } = insideBook('{"version":3}');
    try {
        const built = (n) => createHash('md5').update(readFileSync(join(root, A, `inside-${n}.jpg`))).digest('hex');
        const etags = { 1: `"${built(1)}"`, 2: `W/"${'0'.repeat(32)}"`, 3: null };
        const warnings = [];
        const fetchFn = async (url) => ({ status: 200, headers: { get: () => etags[/inside-(\d)/.exec(url)[1]] } });
        const exists = await liveInsideChecker(plan, root, 'https://s/api/stories', { fetchFn, warn: (text) => warnings.push(text) });
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-1.jpg` }), true);
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-2.jpg` }), false);
        assert.equal(exists({ key: `dinoreader/stories/${A}/inside-3.jpg` }), true);
        assert.equal(exists.error, null);
        assert.equal(warnings.length, 1);
        assert.match(warnings[0], /inside-3.*no usable ETag/);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 375 B: a book with a high-res package uploads cover, package, high-res package, then meta.json last', () => {
    const names = uploadsFor({ id: A, version: 6 }, '/s/a', true, true).map((upload) => upload.name);
    assert.deepEqual(names, ['cover.jpg', 'story-v6.dino', 'story-v6.hd.dino', 'meta.json']);
    assert.deepEqual(uploadsFor({ id: A, version: 6 }, '/s/a', true, false).map((upload) => upload.name), ['cover.jpg', 'story-v6.dino', 'meta.json']);
    assert.equal(uploadsFor({ id: A, version: 6 }, '/s/a', true, true)[2].key, `dinoreader/stories/${A}/story-v6.hd.dino`);
});

test('Slice 375 B: the high-res package goes up after the standard one and before meta.json, and a book without one sends none', () => {
    withStore([{ id: A, version: 6, hd: true }, { id: B, version: 3 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        runUploads(plan, root, { put: (upload) => sent.push(upload.key), packageExists: () => false });
        assert.deepEqual(sent.filter((key) => key.includes(A)), [`dinoreader/stories/${A}/cover.jpg`, `dinoreader/stories/${A}/story-v6.dino`, `dinoreader/stories/${A}/story-v6.hd.dino`, `dinoreader/stories/${A}/meta.json`]);
        assert.equal(sent.filter((key) => key.includes(B)).some((key) => key.endsWith('.hd.dino')), false);
    });
});

test('Slice 375 B: an existing high-res package is never overwritten, even when the standard one is new', () => {
    withStore([{ id: A, version: 6, hd: true }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 5 }]);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: ({ key }) => key.endsWith('.hd.dino') });
        assert.deepEqual(sent, ['cover.jpg', 'story-v6.dino', 'meta.json']);
    });
});

test('Slice 375 B review #7: an existing high-res package in the bucket sets meta.json hdBytes to the bucket object size', () => {
    withStore([{ id: A, version: 6, hd: true }], (root) => {
        let metaText = '';
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 5 }]);
        runUploads(plan, root, { put: (upload) => { if (upload.name === 'meta.json') metaText = readFileSync(upload.path, 'utf8'); }, packageExists: ({ key }) => key.endsWith('.hd.dino'), packageSize: () => 123456 });
        assert.equal(JSON.parse(metaText).hdBytes, 123456);
    });
});

test('Slice 375 B: a hashed book moved up to a free version takes its high-res package along', () => {
    withStore([{ id: A, version: 6, hash: 'h', hd: true }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        const done = runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: ({ key }) => key.endsWith('story-v6.dino') });
        assert.deepEqual(done, [{ id: A, version: 7 }]);
        assert.deepEqual(sent, ['cover.jpg', 'story-v7.dino', 'story-v7.hd.dino', 'meta.json']);
        assert.ok(existsSync(join(root, A, 'story-v7.hd.dino')) && !existsSync(join(root, A, 'story-v6.hd.dino')));
    });
});

test('Slice 463: a book with a quick package uploads cover, package, high-res, quick, then meta.json last', () => {
    const names = (hd, quick) => uploadsFor({ id: A, version: 6 }, '/s/a', true, hd, quick).map((upload) => upload.name);
    assert.deepEqual(names(true, true), ['cover.jpg', 'story-v6.dino', 'story-v6.hd.dino', 'story-v6.quick.dino', 'meta.json']);
    assert.deepEqual(names(false, true), ['cover.jpg', 'story-v6.dino', 'story-v6.quick.dino', 'meta.json']);
    assert.deepEqual(names(true, false), ['cover.jpg', 'story-v6.dino', 'story-v6.hd.dino', 'meta.json']);
    assert.equal(uploadsFor({ id: A, version: 6 }, '/s/a', true, false, true)[2].key, `dinoreader/stories/${A}/story-v6.quick.dino`);
});

test('Slice 463: the quick package goes up after the standard and high-res ones, and a book without one sends none', () => {
    withStore([{ id: A, version: 6, hd: true, quick: true }, { id: B, version: 3 }], (root) => {
        const sent = [];
        runUploads(planStoreUploads(readBuilt(root), []), root, { put: (upload) => sent.push(upload.key), packageExists: () => false });
        assert.deepEqual(sent.filter((key) => key.includes(A)).map((key) => key.split('/').pop()), ['cover.jpg', 'story-v6.dino', 'story-v6.hd.dino', 'story-v6.quick.dino', 'meta.json']);
        assert.equal(sent.filter((key) => key.includes(B)).some((key) => key.includes('.quick.')), false);
    });
});

test('Slice 463: an existing quick package is never overwritten, and meta.json then lists the bucket object size as quickBytes', () => {
    withStore([{ id: A, version: 6, quick: true }], (root) => {
        const sent = [];
        let metaText = '';
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 5 }]);
        runUploads(plan, root, {
            put: (upload) => { sent.push(upload.name); if (upload.name === 'meta.json') metaText = readFileSync(upload.path, 'utf8'); },
            packageExists: ({ key }) => key.endsWith('.quick.dino'),
            packageSize: () => 424242,
        });
        assert.deepEqual(sent, ['cover.jpg', 'story-v6.dino', 'meta.json']);
        assert.equal(JSON.parse(metaText).quickBytes, 424242);
    });
});

test('Slice 463: a hashed book moved up to a free version takes its quick package along', () => {
    withStore([{ id: A, version: 6, hash: 'h', quick: true }], (root) => {
        const sent = [];
        const done = runUploads(planStoreUploads(readBuilt(root), []), root, { put: (upload) => sent.push(upload.name), packageExists: ({ key }) => key.endsWith('story-v6.dino') });
        assert.deepEqual(done, [{ id: A, version: 7 }]);
        assert.deepEqual(sent, ['cover.jpg', 'story-v7.dino', 'story-v7.quick.dino', 'meta.json']);
        assert.ok(existsSync(join(root, A, 'story-v7.quick.dino')) && !existsSync(join(root, A, 'story-v6.quick.dino')));
    });
});

test('Slice 463 item 6: the quick package has no audio variant, so a quick audio zip in the folder is never uploaded and never live', () => {
    const audio = { en: { version: 3, bytes: 9, quickBytes: 4 } };
    const folder = '/s/a';
    const there = new Set([join(folder, 'audio-en-v3.zip'), join(folder, 'audio-en-v3.quick.zip')]);
    const all = audioUploadsFor({ id: A }, folder, JSON.stringify({ audio }), (path) => there.has(path));
    assert.deepEqual(all.map((upload) => upload.name), ['audio-en-v3.zip']);
    assert.equal(audioPackIsLive([{ id: A, audio: { en: { version: 3 } } }], { key: `dinoreader/stories/${A}/audio-en-v3.quick.zip` }), false);
    assert.equal(audioPackIsLive([{ id: A, audio: { en: { version: 3 } } }], { key: `dinoreader/stories/${A}/audio-en-v3.zip` }), true);
});

test('Slice 375 B: the live state carries the live hdBytes when the live meta lists a high-res package, and no key otherwise', () => {
    const metas = { [A]: JSON.stringify({ version: 3, contentHash: 'abc', bytes: 4096, hdBytes: 16384 }), [B]: JSON.stringify({ version: 2, contentHash: 'x', hdBytes: 'big' }) };
    const state = liveStateOf([{ id: A, version: 3 }, { id: B, version: 2 }], (id) => metas[id] ?? null);
    assert.equal(state[A].hdBytes, 16384);
    assert.equal('hdBytes' in state[B], false);
    assert.equal(hdBytesFromMeta(JSON.stringify({ hdBytes: 0 })), null);
});

test('liveFromApi reads the stories list and rejects anything else', () => {
    assert.deepEqual(liveFromApi({ schemaVersion: 1, stories: [{ id: A, version: 3, title: 'x' }] }), [{ id: A, version: 3, title: 'x', audio: null }]);
    assert.deepEqual(liveFromApi({ stories: [{ id: A, version: 3, audio: { fa: { version: 1 } } }] })[0].audio, { fa: { version: 1 } });
    assert.throws(() => liveFromApi({}), /stories/);
});

const C = 'c'.repeat(32);

test('Slice 239: the live state carries each live meta hash, null for a book published before the hash existed', () => {
    const metas = { [A]: JSON.stringify({ version: 3, contentHash: 'abc' }), [B]: JSON.stringify({ version: 2 }) };
    assert.deepEqual(liveStateOf([{ id: A, version: 3 }, { id: B, version: 2 }, { id: C, version: 1 }], (id) => metas[id] ?? null), {
        [A]: { version: 3, contentHash: 'abc', maxPackage: 0 }, [B]: { version: 2, contentHash: null, maxPackage: 0 }, [C]: { version: 1, contentHash: null, maxPackage: 0 },
    });
    assert.equal(hashFromMeta('not json'), null);
    assert.equal(hashFromMeta(JSON.stringify({ contentHash: '' })), null);
});

test('Slice 260: the live state carries the live meta bytes (the live package size) when there is one, and no key otherwise', () => {
    const metas = { [A]: JSON.stringify({ version: 3, contentHash: 'abc', bytes: 4096 }), [B]: JSON.stringify({ version: 2, contentHash: 'x', bytes: 'big' }) };
    const state = liveStateOf([{ id: A, version: 3 }, { id: B, version: 2 }], (id) => metas[id] ?? null);
    assert.equal(state[A].bytes, 4096);
    assert.equal('bytes' in state[B], false);
    assert.equal(bytesFromMeta(JSON.stringify({ bytes: 0 })), null);
});

test('Slice 239: the live state carries the highest package in the bucket, probed from live + 1 (from 1 for a store book that is not live)', () => {
    const D = 'd'.repeat(32);
    const calls = [];
    const state = liveStateOf([{ id: A, version: 4 }], () => null, (id, from) => { calls.push([id, from]); return id === A ? 5 : 2; }, [A, D]);
    assert.deepEqual(calls, [[A, 5], [D, 1]]);
    assert.deepEqual(state, { [A]: { version: 4, contentHash: null, maxPackage: 5 }, [D]: { version: 0, contentHash: null, maxPackage: 2 } });
});

test('Slice 239: package probing climbs past a gap smaller than the window and stops after a run of absent versions', () => {
    assert.equal(highestPackage((v) => [5, 6, 8].includes(v), 5), 8);
    assert.equal(highestPackage((v) => v === 9, 5), 0);
    assert.equal(highestPackage(() => false, 1), 0);
});

test('Slice 239: a live story with no built folder is planned for delisting, never one that is built', () => {
    const deletions = planDeletions([{ id: A, version: 1 }], [{ id: A, version: 1 }, { id: B, version: 4, title: 'Gone' }]);
    assert.deepEqual(deletions.map((d) => d.id), [B]);
});

test('Slice 806 B2: a book with no content folder is withdrawn (its meta.json is rewritten), logged first, and each id is reported', () => {
    const withdrawn = [];
    assert.deepEqual(runDeletions([{ id: B, version: 4, title: 'Gone' }], { withdraw: (id) => withdrawn.push(id) }), [B]);
    assert.deepEqual(withdrawn, [B]);
    assert.equal(delistKey(B), `dinoreader/stories/${B}/meta.json`);
});

test('Slice 806 B2: a failed withdrawal is reported after the others ran', () => {
    const withdrawn = [];
    assert.throws(() => runDeletions([{ id: A }, { id: B }], { withdraw: (id) => { if (id === A) throw new Error('boom'); withdrawn.push(id); } }), (error) => error.done.length === 1 && /boom/.test(error.message) && /withdrawal\(s\) failed/.test(error.message));
    assert.deepEqual(withdrawn, [B]);
});

test('Slice 806 B2: the withdrawn meta.json is the live one with `withdrawn` and the time; anything else is refused', () => {
    const live = JSON.stringify({ schemaVersion: 1, title: 'T', language: 'en', version: 4, access: 'paid', contentHash: 'h' });
    const out = JSON.parse(withdrawnMetaText(live, new Date('2027-01-02T04:00:00Z')));
    assert.deepEqual(out, { schemaVersion: 1, title: 'T', language: 'en', version: 4, access: 'paid', contentHash: 'h', withdrawn: true, withdrawnAt: '2027-01-02T04:00:00.000Z' });
    assert.equal(withdrawnMetaText(live).endsWith('\n'), true);
    for (const bad of ['not json', '[]', 'null', '7']) assert.throws(() => withdrawnMetaText(bad));
});

test('Slice 806 B2: a book that is not live any more (withdrawn) is planned as an ordinary upload, so it is listed again by a normal publish', () => {
    const planned = planStoreUploads([{ id: B, version: 5 }], []);
    assert.equal(planned[0].outcome, 'upload');
});

test('Slice 806 B2 (review #1): the withdrawal comes first and a failing public cleanup cannot keep the book open', async () => {
    const order = [];
    const api = { list: async () => { order.push('list'); throw new Error('listing answered 403'); }, remove: async () => {}, purge: async () => { throw new Error('no purge token'); } };
    const result = await delistGone([{ id: A }, { id: B }], { api, withdraw: (id) => order.push(`withdraw ${id}`) });
    assert.deepEqual(result.delisted, [A, B]);
    assert.deepEqual(order.slice(0, 2), [`withdraw ${A}`, `withdraw ${B}`], 'both books are withdrawn before any public cleanup is tried');
    assert.equal(result.errors.length, 2, 'the cleanup errors are still reported');
});

test('Slice 806 B2 (review #1): a book whose withdrawal failed is not cleaned and the error is kept', async () => {
    const listed = [];
    const api = { list: async (prefix) => { listed.push(prefix); return []; }, remove: async () => {}, purge: async () => {} };
    const result = await delistGone([{ id: A }, { id: B }], { api, withdraw: (id) => { if (id === A) throw new Error('boom'); } });
    assert.deepEqual(result.delisted, [B]);
    assert.ok(result.errors.some((error) => /boom/.test(error.message)));
    assert.equal(listed.length, 1);
    assert.ok(listed[0].includes(B));
});

test('Slice 239: too many delistings at once (a broken checkout) is refused', () => {
    const live = Array.from({ length: 10 }, (_, i) => ({ id: String(i).repeat(32) }));
    assert.doesNotThrow(() => checkDeletionLimit([], live));
    assert.doesNotThrow(() => checkDeletionLimit(live.slice(0, 1), live));
    assert.throws(() => checkDeletionLimit(live.slice(0, MAX_DELETIONS + 1), live), /Refusing/);
    assert.throws(() => checkDeletionLimit(live.slice(0, 2), live.slice(0, 3)), /Refusing/);
});

function storeFolder(books) {
    const root = mkdtempSync(join(tmpdir(), 'store-books-'));
    for (const { id, version, withPackage = true, cover = true, hash, audio, zips = [], hd = false, quick = false } of books) {
        mkdirSync(join(root, id));
        writeFileSync(join(root, id, 'meta.json'), JSON.stringify({ version, ...(hash ? { contentHash: hash } : {}), ...(audio ? { audio } : {}), ...(hd ? { hdBytes: 20 } : {}), ...(quick ? { quickBytes: 5 } : {}) }));
        if (hd) writeFileSync(join(root, id, `story-v${version}.hd.dino`), 'h');
        if (quick) writeFileSync(join(root, id, quickPackageName(version)), 'q');
        zips.forEach((zip) => writeFileSync(join(root, id, zip), 'z'));
        if (withPackage) writeFileSync(join(root, id, `story-v${version}.dino`), 'x');
        if (cover) writeFileSync(join(root, id, 'cover.jpg'), 'x');
    }
    return root;
}

function withStore(books, body) {
    const root = storeFolder(books);
    try {
        body(root);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
}

test('runUploads sends only what is behind, in order, and reports it', () => {
    withStore([{ id: A, version: 6 }, { id: B, version: 2 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 1 }, { id: B, version: 2 }]);
        const done = runUploads(plan, root, { put: (upload) => sent.push(upload.key), packageExists: () => false });
        assert.deepEqual(sent, [`dinoreader/stories/${A}/cover.jpg`, `dinoreader/stories/${A}/story-v6.dino`, `dinoreader/stories/${A}/meta.json`]);
        assert.deepEqual(done, [{ id: A, version: 6 }]);
    });
});

// Slice 804 A1: the preview step runs in the book's own upload, before its meta.json (and before the package), at the settled version.
test('Slice 804 A1: a new story version sends its preview first, at the settled version, and a failed preview sends no meta.json while the next book still goes', () => {
    withStore([{ id: A, version: 6 }, { id: B, version: 2 }], (root) => {
        const events = [];
        const plan = planStoreUploads(readBuilt(root), []);
        const preview = (id, version) => { events.push(`preview ${id === A ? 'A' : 'B'} v${version}`); if (id === A) throw new Error('cut failed'); };
        assert.throws(() => runUploads(plan, root, { put: (upload) => events.push(`${upload.key.includes(A) ? 'A' : 'B'} ${upload.name}`), packageExists: () => false, preview }), /1 store book\(s\) failed to upload: .*cut failed/);
        assert.deepEqual(events, ['preview A v6', 'preview B v2', 'B cover.jpg', 'B story-v2.dino', 'B meta.json'], 'the first book sent nothing at all, the second went with its preview first');
    });
});

test('Slice 804 A1: a package version already in the bucket moves the book up and its preview is asked for at the new version', () => {
    withStore([{ id: A, version: 6, hash: 'abc' }], (root) => {
        const versions = [];
        const plan = planStoreUploads(readBuilt(root), []);
        runUploads(plan, root, { put: () => {}, packageExists: ({ key }) => key.endsWith('story-v6.dino'), preview: (_id, version) => versions.push(version) });
        assert.deepEqual(versions.length, 1);
        assert.ok(versions[0] >= 6);
    });
});

test('Slice 804 A1: only real clip paths of the book reach the pull as patterns', () => {
    const out = ['content/dino/bee/audio/fa/1.mp3', 'preview bee: 2 pages', 'content/dino/other/audio/fa/1.mp3', 'content/dino/bee/audio/../x.mp3', 'content/dino/bee/audio/*/manifest.json', '  content/dino/bee/audio/de/2.mp3  '].join('\n');
    assert.deepEqual(clipLinesOf('bee', out), ['content/dino/bee/audio/fa/1.mp3', 'content/dino/bee/audio/de/2.mp3']);
});

test('Slice 804 A1: a live book that is otherwise up to date still gets its missing preview before its meta.json is refreshed', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const events = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 6 }]);
        runMetaRefresh(plan, root, { put: (upload) => events.push(upload.name), liveMeta: () => JSON.stringify({ version: 6, stale: true }), preview: (id, version) => events.push(`preview v${version}`) });
        assert.deepEqual(events.slice(0, 2), ['preview v6', 'meta.json']);
    });
});

// Slice 747: a failed put is tried again a few times before the book fails.
const noRetryWait = { wait: () => {}, log: () => {} };

test('Slice 747: a put that fails once then succeeds publishes the book, order kept, meta.json last', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const logs = [];
        const failed = new Set();
        const put = (upload) => putWithRetries(upload.key, () => {
            sent.push(upload.name);
            if (upload.name === 'story-v6.dino' && !failed.has(upload.key)) { failed.add(upload.key); throw new Error('502'); }
        }, { wait: () => {}, log: (line) => logs.push(line) });
        const done = runUploads(planStoreUploads(readBuilt(root), []), root, { put, packageExists: () => false });
        assert.deepEqual(done, [{ id: A, version: 6 }]);
        assert.deepEqual(sent, ['cover.jpg', 'story-v6.dino', 'story-v6.dino', 'meta.json']);
        assert.equal(logs.length, 1);
        assert.match(logs[0], /story-v6\.dino/);
        assert.match(logs[0], /try 1 of 3/);
    });
});

test('Slice 747: a put that always fails is tried PUT_TRIES times, fails that book only, and its meta.json is never sent', () => {
    withStore([{ id: A, version: 6 }, { id: B, version: 3 }], (root) => {
        const sent = [];
        const waits = [];
        const put = (upload) => putWithRetries(upload.key, () => {
            sent.push(upload.key);
            if (upload.key.includes(A) && upload.name === 'story-v6.dino') throw new Error('wrangler upload exited with status 1.');
        }, { wait: (seconds) => waits.push(seconds), log: () => {} });
        assert.throws(() => runUploads(planStoreUploads(readBuilt(root), []), root, { put, packageExists: () => false }), (error) => {
            assert.match(error.message, /1 store book\(s\) failed/);
            assert.deepEqual(error.done, [{ id: B, version: 3 }]);
            return true;
        });
        assert.equal(sent.filter((key) => key.endsWith(`${A}/story-v6.dino`)).length, PUT_TRIES);
        assert.equal(sent.includes(`dinoreader/stories/${A}/meta.json`), false);
        assert.equal(sent.includes(`dinoreader/stories/${B}/meta.json`), true);
        assert.equal(waits.length, PUT_TRIES - 1);
        assert.ok(waits[1] > waits[0]);
    });
});

test('Slice 747: the same helper covers the free-bucket copy, and a failed public copy still only warns', () => {
    const upload = { key: `dinoreader/stories/${A}/story-v6.dino`, path: '/s/a/story-v6.dino', name: 'story-v6.dino' };
    let tries = 0;
    const putFree = (item) => putWithRetries(item.key, () => { tries++; if (tries < 2) throw new Error('502'); }, noRetryWait);
    const warnings = [];
    const copy = withPublicCopy(() => {}, { putFree, readMeta: () => JSON.stringify({ access: 'free' }), warn: (line) => warnings.push(line) });
    copy(upload);
    assert.equal(tries, 2);
    assert.deepEqual(warnings, []);
    const failing = withPublicCopy(() => {}, { putFree: (item) => putWithRetries(item.key, () => { throw new Error('502'); }, noRetryWait), readMeta: () => JSON.stringify({ access: 'free' }), warn: (line) => warnings.push(line) });
    failing(upload);
    assert.equal(warnings.length, 1);
});

test('Slice 747: a spawn error is thrown as it is after the tries', () => {
    let tries = 0;
    assert.throws(() => putWithRetries('k', () => { tries++; throw new Error('spawn ENOENT'); }, noRetryWait), /spawn ENOENT/);
    assert.equal(tries, PUT_TRIES);
});

test('Slice 265: the audio packs built in this run go up first, before the cover, package and meta.json', () => {
    const audio = { fa: { version: 2 }, de: { version: 1 } };
    withStore([{ id: A, version: 6, audio, zips: ['audio-fa-v2.zip'] }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 1 }]);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => false });
        assert.deepEqual(sent, ['audio-fa-v2.zip', 'cover.jpg', 'story-v6.dino', 'meta.json']); // audio-de-v1.zip was not built here, so it is already live
    });
});

test('Slice 265: audioPackIsLive reads the live list, not the bucket', () => {
    const live = [{ id: A, version: 1, audio: { fa: { version: 2 } } }];
    assert.equal(audioPackIsLive(live, { key: `dinoreader/stories/${A}/audio-fa-v2.zip` }), true);
    assert.equal(audioPackIsLive(live, { key: `dinoreader/stories/${A}/audio-fa-v3.zip` }), false);
    assert.equal(audioPackIsLive(live, { key: `dinoreader/stories/${A}/audio-de-v2.zip` }), false);
    assert.equal(audioPackIsLive(live, { key: `dinoreader/stories/${B}/audio-fa-v2.zip` }), false);
});

test('Slice 265: pruneUnbuiltAudio drops packs that are neither live nor built here', () => {
    const meta = JSON.stringify({ version: 3, audio: { fa: { version: 2 }, de: { version: 1 }, no: { version: 1 } } });
    const { text, removed } = pruneUnbuiltAudio(meta, '/s/a', { de: { version: 1 } }, (path) => path.endsWith('audio-fa-v2.zip'));
    assert.deepEqual(removed, ['no']);
    assert.deepEqual(Object.keys(JSON.parse(text).audio), ['fa', 'de']);
    const none = pruneUnbuiltAudio(meta, '/s/a', {}, () => false);
    assert.equal(none.removed.length, 3);
    assert.equal('audio' in JSON.parse(none.text), false);
    assert.equal(pruneUnbuiltAudio('{"version":1}', '/s/a', {}, () => false).text, '{"version":1}');
});

test('Slice 265: pruneUnbuiltAudio keeps a pack when the live version is higher', () => {
    const meta = JSON.stringify({ version: 3, audio: { fa: { version: 2 } } });
    assert.deepEqual(pruneUnbuiltAudio(meta, '/s/a', { fa: { version: 3 } }, () => false).removed, []);
});

test('Slice 265: validPackVersions drops missing or malformed versions', () => {
    assert.deepEqual(validPackVersions({ fa: { version: 2 }, de: {}, no: { version: 'x' }, sv: { version: 0 } }), { fa: 2 });
});

test('Slice 265: an audio pack already in the bucket is not overwritten', () => {
    withStore([{ id: A, version: 6, audio: { fa: { version: 2 } }, zips: ['audio-fa-v2.zip'] }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 1 }]);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: (upload) => upload.name === 'audio-fa-v2.zip' });
        assert.deepEqual(sent, ['cover.jpg', 'story-v6.dino', 'meta.json']);
    });
});

test('Slice 265: a same-version book with a newly built pack sends the pack, then its changed meta, and an unchanged meta still sends the pack', () => {
    const audio = { fa: { version: 2 } };
    withStore([{ id: A, version: 3, audio, zips: ['audio-fa-v2.zip'] }], (root) => {
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 3 }]);
        const changed = [];
        runMetaRefresh(plan, root, { put: (upload) => changed.push(upload.name), liveMeta: () => '{"version":3}', packageExists: () => false });
        assert.deepEqual(changed, ['audio-fa-v2.zip', 'meta.json']);
        const same = [];
        runMetaRefresh(plan, root, { put: (upload) => same.push(upload.name), liveMeta: () => JSON.stringify({ version: 3, audio }), packageExists: () => false });
        assert.deepEqual(same, ['audio-fa-v2.zip']);
    });
});

test('Slice 265: audioUploadsFor ignores a meta with no audio, a broken meta and an odd language', () => {
    const exists = () => true;
    assert.deepEqual(audioUploadsFor({ id: A }, '/s', '{"version":1}', exists), []);
    assert.deepEqual(audioUploadsFor({ id: A }, '/s', 'not json', exists), []);
    assert.deepEqual(audioUploadsFor({ id: A }, '/s', '{"audio":{"../x":{"version":1}}}', exists), []);
    assert.deepEqual(audioUploadsFor({ id: A }, '/s', '{"audio":{"fa":{"version":3}}}', exists).map((u) => u.key), [`dinoreader/stories/${A}/audio-fa-v3.zip`]);
});

test('Slice 265: a language is behind when the live store lacks its pack or lists a lower version, never when it is equal or higher', () => {
    const books = [{ stem: 'pigs', id: A, packs: { de: 1, fa: 2, ja: 1 } }, { stem: 'hen', id: B, packs: { fa: 1 } }, { stem: 'done', id: 'c'.repeat(32), packs: { fa: 1 } }];
    const live = [{ id: A, audio: { de: { version: 1, listenSeconds: 60 }, fa: { version: 1, listenSeconds: 60 }, ja: { version: 5 } } }, { id: B, audio: null }, { id: 'c'.repeat(32), audio: { fa: { version: 1, listenSeconds: 60 } } }];
    assert.deepEqual(audioPacksBehind(books, live), [{ stem: 'pigs', languages: ['fa'] }, { stem: 'hen', languages: ['fa'] }]);
    assert.deepEqual(audioPacksBehind([{ stem: 'new', id: A, packs: { fa: 1 } }], []), [{ stem: 'new', languages: ['fa'] }]); // a book that is not live at all needs every pack
});

test('Slice 281: a pack that is live at the same version without its listening track is behind too, so the track is built', () => {
    const books = [{ stem: 'pigs', id: A, packs: { de: 1, fa: 2 } }];
    const live = [{ id: A, audio: { de: { version: 1 }, fa: { version: 2, listenSeconds: 90 } } }];
    assert.deepEqual(audioPacksBehind(books, live), [{ stem: 'pigs', languages: ['de'] }]);
});

test('Slice 409: audioBehindLines marks a live pack that lacks only its track, and a book with no committed track is never behind for it', () => {
    const books = [{ stem: 'pigs', id: A, packs: { de: 1, fa: 2, ja: 1 }, listen: ['de', 'fa'] }];
    const live = [{ id: A, audio: { de: { version: 1 }, fa: { version: 1, listenSeconds: 60 }, ja: { version: 1 } } }];
    // de: pack live, track committed and not live -> track only; fa: pack lower -> full line; ja: pack live, no committed track -> nothing
    assert.deepEqual(audioBehindLines(books, live), ['pigs de track', 'pigs fa']);
    assert.deepEqual(audioBehindLines([{ stem: 'new', id: B, packs: { fa: 1 }, listen: ['fa'] }], []), ['new fa']);
    assert.deepEqual(audioBehindLines([{ stem: 'pigs', id: A, packs: { de: 1 }, listen: ['de'] }], [{ id: A, audio: { de: { version: 1, listenSeconds: 40 } } }]), []);
});

test('Slice 409: listenLanguages lists the committed records that carry a track length', () => {
    assert.deepEqual(listenLanguages({ fa: { version: 1, listenSeconds: 90 }, de: { version: 1 }, ar: { version: 2, listenSeconds: 0 }, en: { version: 1, listenSeconds: 5 } }), ['en', 'fa']);
    assert.deepEqual(listenLanguages(undefined), []);
});

test('Slice 281: audioUploadsFor adds the listening track of a pack after the packs, only for a listed length and a built file', () => {
    const exists = (path) => path.endsWith('.zip') || path.endsWith('listen-fa-v3.m4a');
    const meta = JSON.stringify({ audio: { fa: { version: 3, listenSeconds: 90 }, de: { version: 1, listenSeconds: 80 }, no: { version: 2 } } });
    const uploads = audioUploadsFor({ id: A }, '/s', meta, exists);
    assert.deepEqual(uploads.map((u) => u.name), ['audio-de-v1.zip', 'audio-fa-v3.zip', 'audio-no-v2.zip', 'listen-fa-v3.m4a']);
    assert.equal(uploads.at(-1).contentType, 'audio/mp4');
    assert.equal(uploads.at(-1).key, `dinoreader/stories/${A}/listen-fa-v3.m4a`);
});

test('Slice 281: a track is live only when the bucket meta.json lists it at that version (never the Worker list, no request); a zip is asked of the list', () => {
    const live = [{ id: A, audio: { fa: { version: 3, listenSeconds: 90 } } }];
    const bucket = (id) => (id === A ? { fa: { version: 3, listenSeconds: 90 }, de: { version: 1 } } : null);
    const track = (language, version, id = A) => ({ key: `dinoreader/stories/${id}/listen-${language}-v${version}.m4a` });
    assert.equal(audioUploadExists(live, track('fa', 3), bucket), true);
    assert.equal(audioUploadExists([], track('fa', 3), bucket), true); // an old Worker's list without the length changes nothing
    assert.equal(audioUploadExists(live, track('fa', 2), bucket), false); // another version's track is not this one
    assert.equal(audioUploadExists(live, track('de', 1), bucket), false); // the pack is listed but no length: the track is not live
    assert.equal(audioUploadExists(live, track('fa', 3, B), bucket), false);
    const lookalike = (key) => audioUploadExists(live, { key: `dinoreader/stories/${A}/${key}` }, (id) => (id === A ? { fa: { version: 3, listenSeconds: 90 } } : null));
    assert.equal(lookalike('listen-fa-v3.m4a'), true);
    assert.equal(lookalike('listen-FA-v3.m4a'), false); // not a language code of the track-file pattern
    assert.equal(audioUploadExists(live, { key: `dinoreader/stories/${A}/audio-fa-v3.zip` }, () => assert.fail('a zip is not asked of the bucket')), true);
});

test('Slice 281: the live state carries each story\'s listed packs and track lengths, from one meta read per story', () => {
    const metas = { [A]: JSON.stringify({ version: 3, audio: { fa: { version: 3, bytes: 5, listenSeconds: 90 }, de: { version: 1 } } }), [B]: JSON.stringify({ version: 2, audio: 'x' }) };
    let reads = 0;
    const state = liveStateOf([{ id: A, version: 3 }, { id: B, version: 2 }, { id: C, version: 1 }], (id) => { reads++; return metas[id] ?? null; });
    assert.equal(reads, 3);
    assert.deepEqual(state[A].audio, { fa: { version: 3, listenSeconds: 90 }, de: { version: 1 } });
    assert.equal('audio' in state[B], false);
    assert.equal('audio' in state[C], false);
    assert.deepEqual(audioEntry('not json'), {});
    assert.deepEqual(bucketAudioFromState(state)(A).fa, { version: 3, listenSeconds: 90 });
    assert.equal(bucketAudioFromState(state)(C), null);
});

test('Slice 281: an error reading a meta.json is an error, never "no meta": nothing is delisted and no track is skipped as absent', () => {
    const failing = (id) => { throw new Error(`wrangler exited 1 reading ${id}`); };
    assert.throws(() => liveStateOf([{ id: A, version: 3 }], failing), /wrangler exited 1/);
    // an absent meta (publishedStateFrom said "not found") is null and lists nothing; the two are not the same thing
    assert.doesNotThrow(() => liveStateOf([{ id: A, version: 3 }], () => null));
    assert.throws(() => publishedStateFrom({ status: 1, output: 'Authentication error [code: 10000]' }), /Could not tell/);
    assert.equal(publishedStateFrom({ status: 1, output: 'The specified key does not exist. (10007)' }), false);
    // and a listed length is never dropped because the state has nothing for a story: reconcile keeps a track the state lists
    const meta = JSON.stringify({ version: 3, audio: { fa: { version: 2, listenSeconds: 90 } } });
    assert.deepEqual(JSON.parse(pruneUnbuiltAudio(meta, '/s/a', { fa: { version: 2, listenSeconds: 90 } }, () => false).text).audio.fa.listenSeconds, 90);
});

test('Slice 281: a track the bucket lists is neither built nor uploaded; an unlisted one is built, uploaded, and meta.json goes last', () => {
    const books = [{ stem: 'pigs', id: A, packs: { fa: 2, de: 1 } }];
    const live = [{ id: A, audio: { fa: { version: 2 }, de: { version: 1 } } }];
    const bucket = (id) => (id === A ? { fa: { version: 2, listenSeconds: 90 }, de: { version: 1 } } : null);
    assert.deepEqual(audioPacksBehind(books, live, bucket), [{ stem: 'pigs', languages: ['de'] }]); // fa is listed: not built; de is not: built
    const audio = { fa: { version: 2, listenSeconds: 90 }, de: { version: 1, listenSeconds: 40 } };
    withStore([{ id: A, version: 6, audio, zips: ['audio-fa-v2.zip', 'audio-de-v1.zip', 'listen-fa-v2.m4a', 'listen-de-v1.m4a'] }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 1 }]);
        const audioExists = (upload) => audioUploadExists(live, upload, bucket);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => false, audioExists });
        // both zips are live (not sent); fa's track is listed in the bucket (not sent); de's track is unlisted: uploaded, before the cover, package and meta.json
        assert.deepEqual(sent, ['listen-de-v1.m4a', 'cover.jpg', 'story-v6.dino', 'meta.json']);
    });
});

test('Slice 281: a built track whose length differs from the one the bucket lists keeps the listed length (meta and file stay the same bytes)', () => {
    const meta = JSON.stringify({ version: 3, audio: { fa: { version: 2, listenSeconds: 120 } } });
    const text = pruneUnbuiltAudio(meta, '/s/a', { fa: { version: 2, listenSeconds: 90 } }, (path) => path.endsWith('listen-fa-v2.m4a')).text;
    assert.equal(JSON.parse(text).audio.fa.listenSeconds, 90);
});

test('Slice 281: a track length listed in the bucket meta.json counts as live even when the Worker list omits it', () => {
    const live = [{ id: A, audio: { fa: { version: 3 }, de: { version: 1 } } }, { id: B, audio: { fa: { version: 1 } } }];
    const bucket = (id) => (id === A ? { fa: { version: 3, listenSeconds: 90 }, de: { version: 2, listenSeconds: 40 } } : assert.fail('only the asked ids are read'));
    const merged = withBucketListen(live, [A], bucket);
    assert.deepEqual(merged[0].audio, { fa: { version: 3, listenSeconds: 90 }, de: { version: 1 } }); // a different version's length is not taken
    assert.equal(merged[1], live[1]);
    const books = [{ stem: 'pigs', id: A, packs: { fa: 3, de: 1 } }];
    assert.deepEqual(audioPacksBehind(books, live, bucket), [{ stem: 'pigs', languages: ['de'] }]); // fa has its track in the bucket, de does not
});

test('Slice 281: pruneUnbuiltAudio drops a track length whose track is neither live nor built, and keeps a live track a committed record does not know', () => {
    const meta = JSON.stringify({ version: 3, audio: { fa: { version: 2, listenSeconds: 90 }, de: { version: 1 }, no: { version: 1, listenSeconds: 70 } } });
    const live = { fa: { version: 2 }, de: { version: 1, listenSeconds: 55 }, no: { version: 1, listenSeconds: 70 } };
    const { text, removed } = pruneUnbuiltAudio(meta, '/s/a', live, () => false);
    assert.deepEqual(removed, []);
    assert.deepEqual(JSON.parse(text).audio, { fa: { version: 2 }, de: { version: 1, listenSeconds: 55 }, no: { version: 1, listenSeconds: 70 } });
    const built = pruneUnbuiltAudio(meta, '/s/a', { fa: { version: 2 } }, (path) => path.endsWith('listen-fa-v2.m4a'));
    assert.equal(JSON.parse(built.text).audio.fa.listenSeconds, 90);
    assert.deepEqual(built.removed, ['de', 'no']);
});

test('an existing package is never overwritten, but the meta still goes up', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 5 }]);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => true });
        assert.deepEqual(sent, ['cover.jpg', 'meta.json']);
    });
});

test('Slice 239: a hashed book never reuses a package version: it moves up until a free one, then package and meta go up under it', () => {
    withStore([{ id: A, version: 6, hash: 'h' }], (root) => {
        const sent = [];
        const asked = [];
        const plan = planStoreUploads(readBuilt(root), []);
        const packageExists = ({ key }) => { asked.push(key); return key.endsWith('story-v6.dino') || key.endsWith('story-v7.dino'); };
        const done = runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists });
        assert.deepEqual(done, [{ id: A, version: 8 }]);
        assert.deepEqual(sent, ['cover.jpg', 'story-v8.dino', 'meta.json']);
        assert.equal(asked.length, 3);
        assert.equal(JSON.parse(readFileSync(join(root, A, 'meta.json'), 'utf8')).version, 8);
        assert.ok(existsSync(join(root, A, 'story-v8.dino')) && !existsSync(join(root, A, 'story-v6.dino')));
    });
});

test('Slice 239: a hashed book whose versions are all taken fails and sends nothing, not even the meta', () => {
    withStore([{ id: A, version: 6, hash: 'h' }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        assert.throws(() => runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => true }), new RegExp(`${MAX_VERSION_BUMPS} package versions`));
        assert.deepEqual(sent, []);
    });
});

test('Slice 239: a story is delisted only when this pipeline manages it (live hash) and no content folder has its id', () => {
    const live = [{ id: A, version: 1 }, { id: B, version: 4 }, { id: C, version: 2 }];
    const managed = (id) => id !== B;
    assert.deepEqual(planDeletions([], live, { contentIds: new Set([A]), isManaged: managed }).map((d) => d.id), [C]);
});

test('a meta that names a missing package stops the run before anything is sent', () => {
    withStore([{ id: A, version: 6, withPackage: false }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        assert.throws(() => runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => false }), /missing/);
        assert.deepEqual(sent, []);
    });
});

test('a failing upload stops the run so the meta is never sent', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        const put = (upload) => { if (upload.isPackage) throw new Error('boom'); sent.push(upload.name); };
        assert.throws(() => runUploads(plan, root, { put, packageExists: () => false }), /boom/);
        assert.deepEqual(sent, ['cover.jpg']);
    });
});

test('one failing book does not stop the others, and the failure lists it', () => {
    withStore([{ id: A, version: 6, withPackage: false }, { id: B, version: 2 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        let error;
        try { runUploads(plan, root, { put: (upload) => sent.push(upload.key), packageExists: () => false }); } catch (e) { error = e; }
        assert.match(error.message, new RegExp(A));
        assert.deepEqual(error.done, [{ id: B, version: 2 }]);
        assert.ok(sent.some((key) => key.includes(B) && key.endsWith('meta.json')));
    });
});

test('readBuilt gives a folder with unreadable meta the version null', () => {
    withStore([{ id: A, version: 2 }], (root) => {
        mkdirSync(join(root, B));
        assert.deepEqual(readBuilt(root), [{ id: A, version: 2 }, { id: B, version: null }]);
    });
});

test('stillBehind lists a lagging book, not an up-to-date one', () => {
    const behind = stillBehind([{ id: A, version: 3 }, { id: B, version: 1 }], [{ id: A, version: 2 }, { id: B, version: 1 }]);
    assert.deepEqual(behind.map((item) => item.id), [A]);
});

test('the summary names what was uploaded and what was skipped', () => {
    const plan = planStoreUploads([{ id: A, version: 6 }, { id: B, version: 1 }], [{ id: A, version: 1 }, { id: B, version: 4 }]);
    const text = summaryText(plan, [{ id: A, version: 6 }]);
    assert.match(text, /1 uploaded/);
    assert.match(text, new RegExp(`uploaded ${A} v6`));
    assert.match(text, /warning/);
});

test('readBuilt ignores folders that are not story ids and throws when no book is built', () => {
    withStore([{ id: A, version: 2 }], (root) => {
        mkdirSync(join(root, 'stray-folder'));
        assert.deepEqual(readBuilt(root).map((book) => book.id), [A]);
    });
    assert.throws(() => readBuilt(join(tmpdir(), 'no-such-store-folder-s158')), /No built store books/);
});

test('metaDiffers compares content, not key order or whitespace, and treats a missing live meta as different', () => {
    assert.equal(metaDiffers('{"a":1,"b":{"x":2,"y":3}}', '{ "b": {"y":3,"x":2}, "a": 1 }'), false);
    assert.equal(metaDiffers('{"a":1,"creditsByLanguage":{"fa":"x"}}', '{"a":1}'), true);
    assert.equal(metaDiffers('{"a":1}', null), true);
    assert.equal(metaDiffers('{"a":1}', 'not json'), true);
});

test('a same-version book with changed meta gets meta.json alone re-uploaded, never a package', () => {
    withStore([{ id: A, version: 3 }, { id: B, version: 2 }], (root) => {
        const plan = planStoreUploads([{ id: A, version: 3 }, { id: B, version: 2 }], [{ id: A, version: 3 }, { id: B, version: 2 }]);
        const sent = [];
        const liveMeta = (upload) => (upload.key.includes(A) ? '{"version":3}' : '{"version":2,"credits":"old"}');
        const done = runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.name), liveMeta });
        assert.deepEqual(done, [B]);
        assert.deepEqual(sent, ['meta.json']);
    });
});

test('a bucket meta.json of a different (newer) version is never overwritten by the refresh', () => {
    withStore([{ id: A, version: 1 }], (root) => {
        const plan = planStoreUploads([{ id: A, version: 1 }], [{ id: A, version: 1 }]);
        const sent = [];
        assert.deepEqual(runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.name), liveMeta: () => '{"version":2,"credits":"new"}' }), []);
        assert.deepEqual(sent, []);
    });
});

test('a book that is being uploaded or is behind live is not touched by the meta refresh', () => {
    withStore([{ id: A, version: 4 }, { id: B, version: 1 }], (root) => {
        const plan = planStoreUploads([{ id: A, version: 4 }, { id: B, version: 1 }], [{ id: A, version: 3 }, { id: B, version: 2 }]);
        const sent = [];
        assert.deepEqual(runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.name), liveMeta: () => null }), []);
        assert.deepEqual(sent, []);
    });
});

test('a failed meta refresh is reported after the others ran', () => {
    withStore([{ id: A, version: 3 }, { id: B, version: 3 }], (root) => {
        const plan = planStoreUploads([{ id: A, version: 3 }, { id: B, version: 3 }], [{ id: A, version: 3 }, { id: B, version: 3 }]);
        const sent = [];
        const put = (upload) => { if (upload.key.includes(A)) throw new Error('boom'); sent.push(upload.key); };
        assert.throws(() => runMetaRefresh(plan, root, { put, liveMeta: () => null }), (error) => /boom/.test(error.message) && error.done.length === 1);
        assert.equal(sent.length, 1);
    });
});

test('the summary names a refreshed meta.json', () => {
    const plan = planStoreUploads([{ id: A, version: 3 }], [{ id: A, version: 3 }]);
    assert.match(summaryText(plan, [], [A]), new RegExp(`refreshed meta.json of ${A}`));
});

test('Slice 277: a book with incomplete audio uploads nothing, not even its meta.json, while the other books go', () => {
    withStore([{ id: A, version: 6 }, { id: B, version: 4 }], (root) => {
        const sent = [];
        const plan = refuseAudioGaps(planStoreUploads(readBuilt(root), [{ id: A, version: 1 }, { id: B, version: 1 }]), new Set([B]));
        assert.deepEqual(plan.map((item) => item.outcome), [Outcome.AudioGap, Outcome.Upload]);
        const done = runUploads(plan, root, { put: (upload) => sent.push(upload.key), packageExists: () => false });
        runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.key), liveMeta: () => null });
        assert.deepEqual(done, [{ id: B, version: 4 }]);
        assert.ok(sent.length > 0 && sent.every((key) => !key.includes(A)), `nothing of ${A} may be sent: ${sent}`);
    });
});

test('Slice 277: a book without a complete verdict changes nothing on R2 whatever its outcome, and the summary names it', () => {
    const upToDate = refuseAudioGaps(planStoreUploads([{ id: A, version: 3 }], [{ id: A, version: 3 }]), new Set());
    assert.equal(upToDate[0].outcome, Outcome.AudioGap);
    const plan = refuseAudioGaps(planStoreUploads([{ id: A, version: 3 }], [{ id: A, version: 1 }]), new Set());
    assert.equal(plan[0].outcome, Outcome.AudioGap);
    assert.match(summaryText(plan, []), new RegExp(`${A} not uploaded: its audio is incomplete`));
    assert.equal(mayChangeOnR2(A, new Set()), false);
    assert.equal(mayChangeOnR2(A, new Set([A])), true);
});

test('Slice 277: an up-to-date gap book gets no meta.json refresh and no audio pack; its complete sibling is refreshed', () => {
    withStore([{ id: A, version: 3 }, { id: B, version: 3 }], (root) => {
        const sent = [];
        const plan = refuseAudioGaps(planStoreUploads(readBuilt(root), [{ id: A, version: 3 }, { id: B, version: 3 }]), new Set([B]));
        const refreshed = runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.key), liveMeta: () => '{"id":"stale","version":3}' });
        assert.deepEqual(refreshed, [B]);
        assert.ok(sent.length > 0 && sent.every((key) => !key.includes(A)), `nothing of ${A} may be sent: ${sent}`);
    });
});

test('Slice 277: the refusal message tells an incomplete book from an id the verdict never saw', () => {
    const judged = judgedAudioIds(verdictText({ stem: 'a', id: A, complete: false, gaps: ['x'] }));
    const message = refusalMessage([A, B], judged);
    assert.match(message, new RegExp(`${A}: its audio is incomplete`));
    assert.match(message, new RegExp(`${B}: the verdict file has no entry`));
});

const verdictText = (...books) => JSON.stringify({ books });
const complete = (id) => ({ stem: id, id, complete: true, gaps: [] });

test('Slice 277: only books with a complete verdict are complete; a gap, a tool error or a shared incomplete id is not', () => {
    const text = verdictText(complete(A), { stem: 'b', id: B, complete: false, gaps: ['x'] }, { stem: 'c', id: 'c'.repeat(32), complete: true, gaps: [], toolError: 'boom' }, complete('d'.repeat(32)), { stem: 'd2', id: 'd'.repeat(32), complete: false, gaps: ['y'] });
    assert.deepEqual([...completeAudioIds(text)], [A]);
});

test('Slice 277: story ids are compared case-insensitively between the verdict and the built folders', () => {
    const upper = A.toUpperCase();
    const complete = completeAudioIds(verdictText({ stem: 'x', id: upper, complete: true, gaps: [] }));
    assert.equal(mayChangeOnR2(A, complete), true);
    assert.equal(mayChangeOnR2(upper, complete), true);
    assert.deepEqual(refuseAudioGaps(planStoreUploads([{ id: A, version: 3 }], [{ id: A, version: 1 }]), complete).map((item) => item.outcome), [Outcome.Upload]);
    assert.doesNotMatch(refusalMessage([A], judgedAudioIds(verdictText({ id: upper }))), /no entry/);
});

test('Slice 277: a missing, unreadable or malformed verdict completes no book (fail closed)', () => {
    for (const text of ['', 'not json', '{}', '{"books":{}}', '{"books":[null,5,"x"]}', '{"books":[{"id":"a","complete":"yes","gaps":[]}]}']) assert.equal(completeAudioIds(text).size, 0, text);
    assert.equal(completeIdsOf(['--audio-verdict', 'nope.json'], true, () => { throw new Error('ENOENT'); }).size, 0);
});

test('Slice 277: the verdict flag is mandatory for an uploading run and optional only for a dry run', () => {
    assert.throws(() => completeIdsOf(['--delist'], true), /--audio-verdict/);
    assert.throws(() => completeIdsOf(['--audio-verdict'], true), /--audio-verdict/);
    assert.equal(completeIdsOf(['--dry-run'], false), null);
    assert.deepEqual([...completeIdsOf(['--audio-verdict', 'v.json'], true, () => verdictText(complete(A)))], [A]);
});

test('Slice 277: a built book the check never judged is refused, and no pack is built for a book that is not complete', () => {
    const plan = refuseAudioGaps(planStoreUploads([{ id: A, version: 3 }, { id: B, version: 3 }], [{ id: A, version: 1 }, { id: B, version: 1 }]), completeAudioIds(verdictText(complete(A))));
    assert.deepEqual(plan.map((item) => item.outcome), [Outcome.Upload, Outcome.AudioGap]);
    const books = [{ stem: 'goldilocks', id: A }, { stem: 'peter-rabbit', id: B }];
    assert.deepEqual(onlyCompleteBooks(books, new Set([B])).map((book) => book.stem), ['peter-rabbit']);
});

// Slice 350: the print-size pictures (content/dino/<book>/high-res/, Git LFS) never reach the standard package. Since Slice 375 B the builder packs a complete set into story-v<n>.hd.dino
// (tests/Dino/DinoReader.Tests/HighResPackTests.cs); the upload script still reads only a book's book.json and audio-cast.json from content/ (checked below) and uploads the built folder's files.
test('the upload script reads only named files inside a book folder, so high-res/ cannot reach the store', () => {
    const publish = readFileSync(new URL('./publish-store-books.mjs', import.meta.url), 'utf8');
    const contentReads = publish.split(/\r?\n/).filter((line) => /join\(CONTENT_ROOT/.test(line));
    assert.ok(contentReads.length > 0);
    for (const line of contentReads) assert.match(line, /BOOK_FILE|AUDIO_CAST_FILE|PACK_MANIFEST|entry\.name/, `unexpected content read: ${line}`); // PACK_MANIFEST (Slice 801): a pack's manifest.json, compared with the live one and never uploaded
});

// Slice 470: addedAt, the exact UTC time a book first went live.
const NOW = '2026-12-09T10:00:00.000Z';

test('Slice 470: a book not live yet gets now; a live one keeps its addedAt; a live one without it is backfilled from its date at 00:00 UTC', () => {
    assert.equal(resolveAddedAt({ liveEntry: null, builtAdded: '2026-12-01', now: NOW }), NOW);
    assert.equal(resolveAddedAt({ liveEntry: { version: 0 }, builtAdded: null, now: NOW }), NOW);
    assert.equal(resolveAddedAt({ liveEntry: { version: 3, addedAt: '2026-11-02T05:06:07Z', added: '2026-11-01' }, builtAdded: '2026-12-01', now: NOW }), '2026-11-02T05:06:07.000Z');
    assert.equal(resolveAddedAt({ liveEntry: { version: 3, added: '2026-11-01' }, builtAdded: '2026-12-01', now: NOW }), '2026-11-01T00:00:00.000Z');
    assert.equal(resolveAddedAt({ liveEntry: { version: 3 }, builtAdded: '2026-10-05', now: NOW }), '2026-10-05T00:00:00.000Z');
});

test('Slice 470: a live book with no addedAt and no date gets none (never new), and a bad live addedAt is ignored', () => {
    assert.equal(resolveAddedAt({ liveEntry: { version: 3 }, builtAdded: null, now: NOW }), null);
    assert.equal(resolveAddedAt({ liveEntry: { version: 3, addedAt: 'soon', added: '2026-11-01' }, builtAdded: null, now: NOW }), '2026-11-01T00:00:00.000Z');
});

test('Slice 470 review #6: only an ISO 8601 timestamp counts as a time; a lenient Date parse such as "12" or "Dec 1" is refused', () => {
    assert.equal(normalisedTime('2026-12-01T10:30:00+01:00'), '2026-12-01T09:30:00.000Z');
    assert.equal(normalisedTime('2026-12-01T10:30Z'), '2026-12-01T10:30:00.000Z');
    for (const bad of ['12', 'Dec 1', 'Dec 1 2026', '2026-12-01', '2026-12-01T10:30:00', '12/01/2026 10:00', '', 7, null]) assert.equal(normalisedTime(bad), null, String(bad));
});

test('Slice 470 review #2: a new book is stamped when its meta.json goes up, after the big uploads; a live book keeps its time', () => {
    withStore([{ id: A, version: 6 }, { id: B, version: 3 }], (root) => {
        const events = [];
        const metaOf = (id) => JSON.parse(readFileSync(join(root, id, 'meta.json'), 'utf8'));
        applyAddedAtToBuiltMetas(root, [{ id: A }, { id: B }], { [B]: { version: 2, addedAt: '2026-11-02T05:06:07.000Z' } }, NOW); // the run's start
        let clock = 0;
        const put = (upload) => events.push(upload.name === 'meta.json' ? `meta ${upload.key.includes(A) ? 'A' : 'B'} ${JSON.parse(readFileSync(upload.path, 'utf8')).addedAt}` : upload.name);
        const plan = planStoreUploads(readBuilt(root), [{ id: B, version: 2 }]);
        runUploads(plan, root, { put, packageExists: () => false, now: () => `2026-12-09T10:${String(++clock * 10).padStart(2, '0')}:00.000Z` });
        assert.equal(metaOf(A).addedAt, '2026-12-09T10:10:00.000Z'); // not NOW (10:00, the run start)
        assert.equal(metaOf(B).addedAt, '2026-11-02T05:06:07.000Z');
        assert.ok(events.includes('meta A 2026-12-09T10:10:00.000Z'));
        assert.ok(events.includes('meta B 2026-11-02T05:06:07.000Z'));
    });
});

test('Slice 470: withAddedAt writes the field once, leaves an unreadable or already-equal meta alone, and never writes null', () => {
    const text = JSON.stringify({ version: 2, title: 'x' });
    const next = withAddedAt(text, NOW);
    assert.equal(JSON.parse(next).addedAt, NOW);
    assert.equal(withAddedAt(next, NOW), next);
    assert.equal(withAddedAt(text, null), text);
    assert.equal(withAddedAt('not json', NOW), 'not json');
    assert.equal(JSON.parse(withAddedAt(next, '2027-01-01T00:00:00.000Z')).addedAt, '2027-01-01T00:00:00.000Z');
});

test('Slice 470: the live state carries addedAt and added from the live meta, and no key when the meta has none', () => {
    const metas = { [A]: JSON.stringify({ version: 3, addedAt: '2026-11-02T05:06:07Z', added: '2026-11-01' }), [B]: JSON.stringify({ version: 2, added: 'yesterday' }) };
    const state = liveStateOf([{ id: A, version: 3 }, { id: B, version: 2 }], (id) => metas[id] ?? null);
    assert.equal(state[A].addedAt, '2026-11-02T05:06:07.000Z');
    assert.equal(state[A].added, '2026-11-01');
    assert.equal('addedAt' in state[B], false);
    assert.equal('added' in state[B], false);
    assert.deepEqual(addedEntry(null), {});
});

test('Slice 470: applyAddedAtToBuiltMetas stamps a new book with now and keeps a live book at its live time, whatever the clock says later', () => {
    const root = mkdtempSync(join(tmpdir(), 'added-at-'));
    try {
        for (const id of [A, B]) {
            mkdirSync(join(root, id));
            writeFileSync(join(root, id, 'meta.json'), JSON.stringify({ version: 2, added: '2026-12-01' }));
        }
        const state = { [B]: { version: 2, addedAt: '2026-11-02T05:06:07.000Z' } };
        applyAddedAtToBuiltMetas(root, [{ id: A }, { id: B }], state, NOW);
        const read = (id) => JSON.parse(readFileSync(join(root, id, 'meta.json'), 'utf8')).addedAt;
        assert.equal(read(A), NOW);
        assert.equal(read(B), '2026-11-02T05:06:07.000Z');
        applyAddedAtToBuiltMetas(root, [{ id: B }], state, '2027-01-01T00:00:00.000Z');
        assert.equal(read(B), '2026-11-02T05:06:07.000Z');
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 570: the free bucket API is built on first use, so a run with nothing to clean up needs no Cloudflare variables', async () => {
    const api = lazyFreeBucketApi({});
    assert.equal(typeof api.list, 'function');
    await assert.rejects(() => api.list('p/'), /CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID/);
    assert.deepEqual(await deletePaidPublicFiles([], lazyFreeBucketApi({})), { blocked: new Set(), errors: [] });
});

test('Slice 570: a missing meta.json beside the uploaded file means access unknown (no public copy, no throw); other read errors still throw', () => {
    const missing = () => { throw Object.assign(new Error('gone'), { code: 'ENOENT' }); };
    assert.equal(builtMetaOf({ path: '/x/story.dino' }, missing), '');
    const events = [];
    const put = withPublicCopy(() => events.push('private'), { putFree: () => events.push('public'), readMeta: (upload) => builtMetaOf(upload, missing) });
    put(upload570('story-v1.dino'));
    assert.deepEqual(events, ['private']);
    assert.throws(() => builtMetaOf({ path: '/x/a' }, () => { throw Object.assign(new Error('denied'), { code: 'EACCES' }); }), /denied/);
});

// ---- Slice 648 E2: the free preview ----
import { checkedNeedsOf, clipLinesOf, ensurePreview, packsArgOf, PREVIEW_PACKAGE_MIN_BYTES, previewFilesOf, previewKeysOf, previewPreparer, previewSizeOfLive, previewWanted } from './publish-store-books.mjs';

// Slice 804 A1: a paid book's preview goes up in the book's own step, before its meta.json.
const paidMeta = (extra = {}) => ({ access: 'paid', audio: { fa: { version: 2 }, de: { version: 1 } }, ...extra });

test('Slice 804 A1: a paid meta wants the package at the story version and one sound per listed pack version; a free book wants none', () => {
    assert.deepEqual(previewWanted(paidMeta(), 4), { package: 'preview-v4.dino', audio: { fa: 2, de: 1 } });
    assert.equal(previewWanted({ ...paidMeta(), access: 'free' }, 4), null);
    assert.equal(previewWanted(paidMeta(), null), null);
    assert.deepEqual(previewFilesOf(previewWanted(paidMeta(), 4)).map((file) => file.name), ['preview-v4.dino', 'preview-audio-de-v1.zip', 'preview-audio-fa-v2.zip']);
    assert.equal(packsArgOf({ fa: 2, de: 1 }), 'de:1,fa:2');
    assert.equal(packsArgOf({}), '-');
});

const previewRun = ({ inBucket = [], builtNames = null, prepareError = null, putError = null } = {}) => {
    const events = [];
    const built = builtNames ? new Set(builtNames) : null;
    const result = { events };
    result.call = (meta = paidMeta(), version = 4) => ensurePreview({ id: B, version, meta }, {
        exists: ({ key }) => inBucket.some((name) => key.endsWith(`/${name}`)),
        prepare: (need) => { events.push(['prepare', need]); if (prepareError) throw new Error(prepareError); },
        put: (upload) => { if (putError && upload.name === putError) throw new Error('wrangler exited 1'); events.push(['put', upload.name, upload.isPreview, upload.key]); },
        folderOf: () => '/out/b',
        fileExists: (path) => built === null || built.has(path.split(/[\\/]/).pop()),
    });
    return result;
};

test('Slice 804 A1: a new story version and a new pack version each send their preview first, only the missing files, private only', () => {
    const fresh = previewRun();
    assert.deepEqual(fresh.call(), ['preview-v4.dino', 'preview-audio-de-v1.zip', 'preview-audio-fa-v2.zip']);
    assert.deepEqual(fresh.events[0], ['prepare', { id: B, version: 4, needPackage: true, audio: { de: 1, fa: 2 } }]);
    assert.deepEqual(fresh.events[1], ['put', 'preview-v4.dino', true, `dinoreader/stories/${B}/preview-v4.dino`]);
    const newPack = previewRun({ inBucket: ['preview-v4.dino', 'preview-audio-de-v1.zip'] });
    assert.deepEqual(newPack.call(paidMeta({ audio: { fa: { version: 3 }, de: { version: 1 } } })), ['preview-audio-fa-v3.zip']);
    assert.deepEqual(newPack.events[0], ['prepare', { id: B, version: 4, needPackage: false, audio: { fa: 3 } }]);
});

test('Slice 804 A1: a book whose preview is complete in the bucket builds and sends nothing; a free book is left alone', () => {
    const done = previewRun({ inBucket: ['preview-v4.dino', 'preview-audio-de-v1.zip', 'preview-audio-fa-v2.zip'] });
    assert.deepEqual(done.call(), []);
    assert.deepEqual(done.events, []);
    const free = previewRun();
    assert.deepEqual(free.call({ access: 'free', audio: { fa: { version: 2 } } }), []);
    assert.deepEqual(free.events, []);
});

test('Slice 804 A1: a preview that cannot be built or is not built completely throws before any file is sent; a failed send throws too', () => {
    const broken = previewRun({ prepareError: 'cut failed' });
    assert.throws(() => broken.call(), /could not be built.*preview-v4\.dino.*cut failed/);
    assert.equal(broken.events.some(([kind]) => kind === 'put'), false);
    const partial = previewRun({ builtNames: ['preview-v4.dino', 'preview-audio-de-v1.zip'] });
    assert.throws(() => partial.call(), /not built: preview-audio-fa-v2\.zip/);
    assert.equal(partial.events.some(([kind]) => kind === 'put'), false, 'nothing is sent when one file is missing');
    assert.throws(() => previewRun({ putError: 'preview-v4.dino' }).call(), /wrangler exited 1/);
});

test('Slice 804 A1: the preparer proves the cut, pulls only the clips it names, builds with the package flag only when needed, and throws on any failure', () => {
    const calls = [];
    const make = (needs, build = () => 0) => previewPreparer({ needs: (stem, packs) => { calls.push(['needs', stem, packs]); return needs; }, pullClips: (stem, clips) => calls.push(['pull', stem, clips]), build: (args) => { calls.push(['build', args]); return build(); }, outRoot: '/o' });
    make({ status: 0, clips: ['content/dino/bee/audio/fa/1.mp3'] })('bee', { version: 4, needPackage: true, audio: { fa: 2 } });
    assert.deepEqual(calls, [['needs', 'bee', 'fa:2'], ['pull', 'bee', ['content/dino/bee/audio/fa/1.mp3']], ['build', ['build-preview', 'bee', '--version', '4', '--package', '--packs', 'fa:2', '--out', '/o']]]);
    calls.length = 0;
    make({ status: 0, clips: [] })('bee', { version: 4, needPackage: false, audio: {} });
    assert.deepEqual(calls, [['needs', 'bee', '-'], ['build', ['build-preview', 'bee', '--version', '4', '--packs', '-', '--out', '/o']]], 'no clips means no pull, and no --package');
    assert.throws(() => make({ status: 3, clips: [] })('bee', { version: 4, needPackage: true, audio: {} }), /exit 3/);
    assert.throws(() => make({ status: 0, clips: [] }, () => 1)('bee', { version: 4, needPackage: true, audio: {} }), /build-preview of bee exited 1/);
});

test('Slice 648 E2: the preview keys of a book; Slice 806 B2: withdrawing it removes no preview file', () => {
    const story = { id: B, version: 4, previewUrl: `/api/stories/${B}/preview?v=4`, previewAudio: { fa: { version: 2, url: 'x' } } };
    assert.deepEqual(previewKeysOf(story), [`dinoreader/stories/${B}/preview-v4.dino`, `dinoreader/stories/${B}/preview-audio-fa-v2.zip`]);
    const removed = [];
    assert.deepEqual(runDeletions([story], { withdraw: (id) => removed.push(id), remove: (key) => removed.push(key) }), [B]);
    assert.deepEqual(removed, [B]);
    assert.deepEqual(previewKeysOf({ id: A, version: 1 }), []);
    assert.deepEqual(previewKeysOf({ id: A, previewUrl: 'nonsense', previewAudio: { fa: {}, 'X!': { version: 1 } } }), []);
});

test('Slice 648 E2: the public-copy clean-up never targets a preview, and a preview is never copied to the public bucket', () => {
    const keys = knownPublicKeys(B, { version: 4, audio: { fa: { version: 2 } } });
    assert.equal(keys.some((key) => key.includes('preview')), false, 'the paid-files-are-public clean-up knows no preview key');
    const events = [];
    const put = withPublicCopy(() => events.push('private'), { putFree: () => events.push('public'), readMeta: () => '{"access":"free"}' });
    for (const name of ['preview-v4.dino', 'preview-audio-fa-v2.zip']) put({ name, key: `dinoreader/stories/${B}/${name}`, path: `/x/${name}`, isPreview: true });
    assert.deepEqual(events, ['private', 'private'], 'even a meta that says free never copies a preview to the public bucket');
    assert.equal(isPublicCopy({ name: 'audio-fa-v2.zip' }), true);
});

test('Slice 804 A2: the per-run limit and the rotation are gone, and the separate preview commands with them', async () => {
    const module = await import('./publish-store-books.mjs');
    for (const name of ['PREVIEW_BOOKS_PER_RUN', 'previewsBehind', 'rotatedTake', 'runPreviewUploads', 'parsePreviewPlan']) assert.equal(module[name], undefined, name);
    const source = readFileSync(new URL('./publish-store-books.mjs', import.meta.url), 'utf8');
    assert.doesNotMatch(source, /args\.includes\('--preview-behind'\)|args\.includes\('--previews'\)/);
});

test('Slice 804 A2: thirteen books with no preview are all prepared in one run, and one that fails is named while the next still goes', () => {
    const ids = Array.from({ length: 13 }, (_, n) => n.toString(16).padStart(32, '0'));
    const prepared = [];
    const failures = [];
    for (const id of ids) {
        try {
            ensurePreview({ id, version: 1, meta: { access: 'paid', audio: {} } }, {
                exists: () => false,
                prepare: () => { if (id === ids[3]) throw new Error('cut failed'); prepared.push(id); },
                put: () => {},
                folderOf: () => '/o',
                fileExists: () => true,
            });
        } catch (error) {
            failures.push(error.message);
        }
    }
    assert.equal(prepared.length, 12);
    assert.equal(failures.length, 1);
    assert.match(failures[0], new RegExp(ids[3]));
});

test('Slice 804 A3: the hand upload sends or checks a paid book\'s preview before the cover, package and meta.json, and refuses with nothing sent when a file is in neither place', () => {
    const script = readFileSync(fileURLToPath(new URL('../../tools/dino/upload-store-story.ps1', import.meta.url)), 'utf8').replace(/\r\n/g, '\n');
    const at = (needle) => {
        const index = script.indexOf(needle);
        assert.ok(index >= 0, `upload-store-story.ps1 lacks: ${needle}`);
        return index;
    };
    const order = [at('\nConfirm-Preview\n'), at('if ($meta.access -eq \'paid\') { Remove-PublicBook }'), at('Send-Object \'cover.jpg\''), at('Send-Object \'meta.json\'')];
    assert.deepEqual(order, [...order].sort((a, b) => a - b), 'the preview check comes before any public file is deleted or anything else is sent');
    assert.match(script, /preview-v\$version\.dino/);
    assert.match(script, /preview-audio-\$\(\$language\.Name\)-v\$\(\$language\.Value\.version\)\.zip/);
    assert.match(script, /is in neither \$folder nor the bucket .*nothing was sent/);
    assert.match(script, /if \(\$meta\.access -ne 'paid'\) \{ return \}/, 'a free book needs no preview');
    assert.doesNotMatch(script, /[^\x00-\x7f]/, 'tools scripts stay ASCII');
});

test('Slice 804 A3: -CheckOnly checks a paid book\'s preview files and never sends or deletes anything', () => {
    const script = readFileSync(fileURLToPath(new URL('../../tools/dino/upload-store-story.ps1', import.meta.url)), 'utf8').replace(/\r\n/g, '\n');
    const start = script.indexOf('\nif ($CheckOnly) {');
    const end = script.indexOf('\n  return\n}', start);
    assert.ok(start > 0 && end > start, 'the -CheckOnly block ends with return');
    assert.match(script.slice(start, end), /\n\s*Show-PreviewCheck\n/, '-CheckOnly runs the preview check');
    for (const name of ['Get-PreviewFiles', 'Test-PreviewInBucket', 'Find-Preview', 'Show-PreviewCheck']) {
        const at = script.search(new RegExp(`\\nfunction ${name}[ (]`));
        assert.ok(at > 0 && at < start, `${name} is defined before the -CheckOnly block`);
    }
    // Everything the dry run can call: the functions above the block and the block itself (comment lines aside).
    const dryRun = script.slice(script.indexOf('\nfunction '), end).split('\n').filter((line) => !line.trim().startsWith('#')).join('\n');
    assert.doesNotMatch(dryRun, /Send-Object|Sync-PublicCopy|Remove-PublicBook|Confirm-Preview|r2 object (put|delete)|-Method (Post|Put|Delete)/);
    assert.match(script, /is a free book: it needs no preview/);
});

// ---- Slice 711 part B: book by book ----

const behindOf = (stem, ...languages) => new Map([[stem, languages.map((language) => ({ language, trackOnly: false }))]]);
const books = (...stems) => stems.map((stem) => ({ stem, id: stem }));

test('Slice 711 B: the --audio-behind lines group by book, and books with audio behind go first', () => {
    const behind = parseBehind('zebra en\nzebra fa track\n\nlion ar\n');
    assert.deepEqual(behind.get('zebra'), [{ language: 'en', trackOnly: false }, { language: 'fa', trackOnly: true }]);
    assert.deepEqual(bookOrder(books('ant', 'zebra', 'bear', 'lion'), behind).map((book) => book.stem), ['lion', 'zebra', 'ant', 'bear']);
});

test('Slice 711 B: one book pull asks for its high-res and its behind clips only, and keeps the plain files of every book like the shared action', () => {
    const includes = includesFor('lion', [{ language: 'en', trackOnly: false }, { language: 'fa', trackOnly: true }]);
    assert.ok(includes.includes('content/dino/lion/high-res/**'));
    assert.ok(includes.includes('content/dino/lion/audio/en/**'));
    assert.ok(includes.includes('content/dino/lion/audio/en/listen-en-v*.m4a'));
    assert.ok(includes.includes('content/dino/lion/audio/fa/listen-fa-v*.m4a'));
    assert.ok(!includes.includes('content/dino/lion/audio/fa/**'), 'a track-only language fetches no clips');
    assert.ok(includes.includes('content/dino/*/audio/*/manifest.json'));
    const action = readFileSync(new URL('../actions/dino-content/action.yml', import.meta.url), 'utf8');
    const listed = /for pattern in (.*); do/.exec(action)[1].split(/\s+/).map((pattern) => pattern.replaceAll("'", ''));
    assert.deepEqual(PLAIN_INCLUDES, listed);
    for (const pattern of PLAIN_INCLUDES) assert.ok(includes.includes(pattern), pattern);
});

test('Slice 711 B: the pull and the .NET commands get no secret, and the read key leaves the environment', () => {
    const env = { PATH: 'p', CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_PURGE_TOKEN: 't', DINOREADER_PLAY_SERVICE_ACCOUNT_JSON: 'j', ASC_API_KEY_ID: 'a', MS_SUBMISSION_CLIENT_SECRET: 's', DINO_CONTENT_R2_ACCOUNT_ID: 'i', DINO_CONTENT_R2_READ_ACCESS_KEY_ID: 'k', DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY: 'x' };
    assert.deepEqual(toolEnv(env), { PATH: 'p' });
    assert.deepEqual(takeReadKeys(env), { DINO_CONTENT_R2_ACCOUNT_ID: 'i', DINO_CONTENT_R2_READ_ACCESS_KEY_ID: 'k', DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY: 'x' });
    assert.ok(!Object.keys(env).some((name) => name.startsWith('DINO_CONTENT_R2_')));
});

/** A content folder with one book's committed record, and a fake BookBuilder that writes a file into its --out folder; `fail` names the command that exits 1, `rewrite` makes build-audio change the record. */
function withPackBuild({ fail = null, rewrite = false }, body) {
    const dir = mkdtempSync(join(tmpdir(), 'book-packs-'));
    try {
        const contentRoot = join(dir, 'content');
        mkdirSync(join(contentRoot, 'lion'), { recursive: true });
        const record = join(contentRoot, 'lion', 'audio-cast.json');
        writeFileSync(record, 'committed');
        const commands = [];
        const bookBuilder = (args) => {
            commands.push(args[0]);
            const out = args[args.indexOf('--out') + 1];
            mkdirSync(out, { recursive: true });
            writeFileSync(join(out, `${args[0]}-${args[args.indexOf('--lang') + 1]}.txt`), 'z');
            if (args[0] === 'build-audio' && rewrite) writeFileSync(record, 'rewritten');
            return `${args[0]} ${args[args.indexOf('--lang') + 1]}` === fail ? 1 : 0;
        };
        const storeRoot = join(dir, 'store');
        const run = (pairs) => buildAudioPacks('lion', pairs, { bookBuilder, stageRoot: join(dir, 'stage'), storeRoot, contentRoot });
        body({ run, commands, storeRoot, record });
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

const PAIRS = [{ language: 'en', trackOnly: false }, { language: 'fa', trackOnly: true }, { language: 'sv', trackOnly: false }];

test('Slice 711 B: all packs of a book built and its tracks staged, then copied into the store folder', () => {
    withPackBuild({}, ({ run, commands, storeRoot }) => {
        assert.equal(run(PAIRS), null);
        assert.deepEqual(commands, ['build-audio', 'build-audio', 'stage-listen']);
        assert.ok(existsSync(join(storeRoot, 'build-audio-en.txt')) && existsSync(join(storeRoot, 'build-audio-sv.txt')));
    });
});

test('Slice 711 B: a book with one failing pack, a changed record or missing tracks copies nothing and keeps its committed record', () => {
    for (const [options, expected] of [[{ fail: 'build-audio sv', rewrite: true }, 'lion/sv'], [{ rewrite: true }, 'lion/record'], [{ fail: 'stage-listen en,fa,sv' }, 'lion/listen']]) {
        withPackBuild(options, ({ run, storeRoot, record }) => {
            assert.equal(run(PAIRS), expected);
            assert.equal(existsSync(storeRoot), false, expected);
            assert.equal(readFileSync(record, 'utf8'), 'committed', expected);
        });
    }
});

/** publishOne built from publishBook with fake steps that log what happens; `audioFail`, `invalid` and `broken` name the book a step fails for. */
function fakeSteps(events, { audioFail, invalid, broken } = {}) {
    return {
        fetch: (stem) => events.push(`fetch ${stem}`),
        packs: (stem) => (stem === audioFail ? `${stem}/en` : null),
        build: (stem) => {
            events.push(`build ${stem}`);
            if (stem === broken) return 1;
            return stem === invalid ? 2 : 0;
        },
        publish: async (book) => {
            events.push(`upload ${book.stem}`);
            return { uploaded: [{ id: book.id, version: 1 }] };
        },
        discard: (book) => events.push(`discard ${book.stem}`),
    };
}

const runFake = (list, options = {}, outOfTime = () => false, events = []) =>
    runByBook(list, behindOf('ant', 'en'), { publishOne: (book, pairs) => publishBook(book, pairs, fakeSteps(events, options)), outOfTime });

test('Slice 711 B1: each book is uploaded before the next one is fetched', async () => {
    const events = [];
    const result = await runFake(books('ant', 'bear'), {}, () => false, events);
    assert.deepEqual(events, ['fetch ant', 'build ant', 'upload ant', 'fetch bear', 'build bear', 'upload bear']);
    assert.deepEqual([result.built, result.buildStatus, result.failed, result.left], [2, 0, [], []]);
});

test('Slice 711 B1: a book with a failed pack, an invalid or a broken one is not uploaded and the others still are', async () => {
    const events = [];
    const result = await runFake(books('ant', 'bear', 'cat', 'dog'), { audioFail: 'ant', invalid: 'bear', broken: 'cat' }, () => false, events);
    assert.deepEqual(events.filter((event) => event.startsWith('upload')), ['upload dog']);
    assert.ok(!events.includes('build ant'), 'a failed pack means no build');
    assert.deepEqual(events.filter((event) => event.startsWith('discard')), ['discard ant', 'discard bear', 'discard cat']);
    assert.deepEqual([result.built, result.audioFailed, result.buildStatus], [1, ['ant/en'], 1]);
    assert.deepEqual(result.failed, ['bear', 'cat'], 'an invalid or crashed build is named at the end');
    assert.match(byBookOutputs(result), /^failed=bear cat$/m);
    assert.equal((await runFake(books('bear'), { invalid: 'bear' })).buildStatus, 2);
});

test('Slice 711 B: --by-book refuses --dry-run before anything is read or written', () => {
    const script = fileURLToPath(new URL('./publish-store-books.mjs', import.meta.url));
    // No --started: without the refusal the run would stop there, never at a live store.
    const run = spawnSync(process.execPath, [script, '--by-book', '--delist', '--dry-run'], { encoding: 'utf8', env: { ...process.env, CLOUDFLARE_API_TOKEN: 'fake', CLOUDFLARE_ACCOUNT_ID: 'fake' } });
    assert.equal(run.status, 1);
    assert.match(run.stderr, /--dry-run is not supported with --by-book/);
});

test('Slice 711 B: the BookBuilder output reaches the public log and the errors file without any book sentence, the book and positions stay', () => {
    const dir = mkdtempSync(join(tmpdir(), 'builder-log-'));
    try {
        const errorsFile = join(dir, 'errors.txt');
        const sentence = 'The purple teapot sang to the moon';
        const stderr = [
            `::error::store book lion is invalid and was skipped (not built, not uploaded): lion en: 1 of 9 sentence(s) have no clip (first: position 4 "${sentence}"); lion en: the title line "${sentence}": no clip`,
            `lion fa: 2 clip(s) are for text that no longer exists (first: position 7 "${sentence}; ${sentence}")`,
            `${sentence}`,
            '',
        ].join('\r\n');
        const written = { out: '', err: '' };
        const runner = bookBuilderRunner(errorsFile, {
            spawn: () => ({ status: 2, stdout: `built lion audio en v2 (123 bytes)\nbuilt lion v3\n${sentence}\n`, stderr }),
            out: { write: (text) => { written.out += text; } },
            err: { write: (text) => { written.err += text; } },
        });
        assert.equal(runner(['build', 'lion']), 2);
        const kept = readFileSync(errorsFile, 'utf8');
        for (const text of [written.out, written.err, kept]) assert.ok(!text.includes('teapot'), text);
        assert.match(written.out, /^built lion audio en v2 \(123 bytes\)\nbuilt lion v3\n/);
        assert.match(kept, /^::error::store book lion is invalid .*lion en: 1 of 9 sentence\(s\) have no clip \(first: position 4 /);
        assert.match(kept, /lion fa: 2 clip\(s\) are for text that no longer exists \(first: position 7 /);
        assert.equal(written.err, kept);
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
});

const TEAPOT = 'The purple teapot sang to the moon';
const SKIPPED = '::error::store book lion is invalid and was skipped (not built, not uploaded): ';
const REASON_CASES = [
    ['fixed reasons stay whole, the others go', `${SKIPPED}lion/book.json needs an English blurb (blurbs.en); lion has 9 pages; ${TEAPOT}`, `${SKIPPED}lion/book.json needs an English blurb (blurbs.en); lion has 9 pages; <text hidden>`],
    ['a build failure keeps its head', `${SKIPPED}lion does not build: ${TEAPOT}`, `${SKIPPED}lion does not build: <text hidden>`],
    ['a book that validates and then fails to build keeps its head', `${SKIPPED}lion did not build: ${TEAPOT}`, `${SKIPPED}lion did not build: <text hidden>`],
    ...[
        'lion/book.json needs one or two themes (bedtime, animals, funny, fairy-tales)',
        'lion has no titles.json (its title in every other language, so the app needs no row for it)',
        'lion has 9 pages; a store book has 10 to 18',
        'lion/book.json has 3 themes; a store book has at most 2',
        'lion/book.json blurbs.fa is blank; the store drops it (write the blurb or remove the key)',
        'lion/book.json blurbs.pt-br is 300 characters; the store keeps at most 200',
        'lion/book.json blurbs.de is language number 31; the store keeps at most 30 languages and drops the rest',
    ].map((reason) => [`stays whole: ${reason}`, `${SKIPPED}${reason}; lion has no story.md`, `${SKIPPED}${reason}; lion has no story.md`]),
    ...[
        'lion has an invalid id ',
        'lion/book.json has an unknown theme ',
        'lion/book.json blurbs has the language key ',
        'lion/titles.json needs a title for exactly the other languages ',
    ].map((head) => [`keeps its head only: ${head.trim()}`, `${SKIPPED}${head}${TEAPOT}`, `${SKIPPED}${head}<text hidden>`]),
    ...[
        'lion/inside has none of the 3 small page pictures; make them with: pwsh tools/dino/prepare-story-pictures.ps1 content/dino/lion/pictures content/dino/lion 3 -Inside',
        'lion/inside has 2 of the 3 small page pictures; publish all of them or none',
        'lion/inside/2.jpg is not a JPEG with a readable size',
        'lion/inside/2.jpg is 300x400, not 288x384',
        'lion/high-res/4.jpg is not a readable JPEG',
        'lion has a complete high-res/ folder but its pictures are pointers, not the files (run: node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/lion/high-res/**"); not built, so no book is published without its high-res pack',
        'the books lion, tiger share the id 0123abcd-ef',
    ].map((reason) => [`Slice 750 F: a picture or id reason stays whole: ${reason.slice(0, 40)}`, `${SKIPPED}${reason}; lion has no story.md`, `${SKIPPED}${reason}; lion has no story.md`]),
    ['Slice 750 F: a high-res read failure keeps its head and hides the message', `${SKIPPED}lion: the high-res pictures could not be read (${TEAPOT})`, `${SKIPPED}lion: the high-res pictures could not be read <text hidden>`],
    ['Slice 750 F: a picture reason with a book sentence in a file name part is still hidden', `${SKIPPED}lion/inside/${TEAPOT}.jpg is not a JPEG with a readable size`, `${SKIPPED}<text hidden>`],
    ['a pack failure keeps the book, the language and the exception type', `::error::The audio pack of lion [pt-br] could not be built: IOException: ${TEAPOT}`, '::error::The audio pack of lion [pt-br] could not be built: IOException: <text hidden>'],
    ['a staging failure has no exception type', `::error::The listening track of lion [fa] could not be staged: ${TEAPOT}`, '::error::The listening track of lion [fa] could not be staged: <text hidden>'],
    ['a crash keeps the exception type', `Unhandled exception. System.ArgumentNullException: ${TEAPOT}`, 'Unhandled exception. System.ArgumentNullException: <text hidden>'],
    ['a caught exception keeps its type', `JsonException: ${TEAPOT}`, 'JsonException: <text hidden>'],
    ['a sentence after a stem stays hidden', `lion has 9 pages of ${TEAPOT}`, '<line hidden: not a known check message>'],
];
for (const [name, line, shown] of REASON_CASES) {
    test(`Slice 719: the public log says why a book failed, never its words: ${name}`, () => assert.equal(hideBuilderText(line), shown));
}

test('Slice 711 B1: a book whose upload or pull throws is named and the next one goes on', async () => {
    const result = await runByBook(books('ant', 'bear'), new Map(), {
        publishOne: async (book) => {
            if (book.stem === 'ant') throw new Error('pull failed');
            return { status: 0, errors: [] };
        },
        outOfTime: () => false,
    });
    assert.deepEqual([result.failed, result.built], [['ant'], 1]);
});

test('Slice 711 B3: no book starts after the time limit and what is left is named', async () => {
    let started = 0;
    const events = [];
    const result = await runFake(books('ant', 'bear', 'cat'), {}, () => ++started > 1, events);
    assert.deepEqual(result.left, ['bear', 'cat']);
    assert.ok(!events.some((event) => event.endsWith('bear')));
    assert.match(byBookOutputs(result), /^left=bear cat$/m);
    const end = deadlineOf('1000', '180', () => (1000 + 180 * 60) * 1000);
    assert.equal(end(), true);
    assert.equal(deadlineOf('1000', '180', () => 1000 * 1000)(), false);
    assert.throws(() => deadlineOf('', '180'));
    assert.throws(() => deadlineOf('1000', 'soon'));
});

/** A built store folder and a fake bucket that records every write; `content` marks the book free. */
async function withBuiltBook(audio, body) {
    const root = storeFolder([{ id: A, version: 2, hash: 'h', audio, zips: Object.keys(audio ?? {}).filter((language) => language === 'en').map(() => 'audio-en-v2.zip') }]);
    try {
        const writes = [];
        const io = {
            api: { list: async () => [], remove: async () => {}, purge: async () => {} },
            put: (upload) => writes.push(upload.key),
            remove: (key) => writes.push(key),
            packageExists: () => false,
            packageSize: () => null,
            liveMeta: () => null,
            insideChecker: async () => () => true,
        };
        const live = [{ id: A, version: 1, audio: { sv: { version: 1 } } }, { id: B, version: 1, audio: { en: { version: 1 } } }];
        const contentById = new Map([[A, { stem: 'lion', info: { id: A, kind: 'store', access: 'free' } }], [B, { stem: 'bear', info: { id: B, kind: 'store', access: 'free' } }]]);
        const ctx = { args: [], live, bucketAudio: () => null, contentById, storeSafe: false, state: {}, complete: new Set([A, B]) };
        await body({ publish: () => publishBuiltBook(A, root, ctx, io), writes, io });
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
}

test('Slice 711 B2: a built book is written with its packs first and meta.json last, and no other book is touched', async () => {
    await withBuiltBook({ en: { version: 2 } }, async ({ publish, writes }) => {
        const outcome = await publish();
        assert.deepEqual(outcome.errors, []);
        assert.equal(writes[0], `dinoreader/stories/${A}/audio-en-v2.zip`);
        assert.equal(writes.at(-1), `dinoreader/stories/${A}/meta.json`);
        assert.ok(writes.every((key) => key.includes(A)), writes.join(' '));
    });
});

test('Slice 704 B2: an inside check the store never answered is reported as the book\'s error, and the book still goes up', async () => {
    await withBuiltBook({ en: { version: 2 } }, async ({ publish, writes, io }) => {
        io.insideChecker = async () => Object.assign(() => true, { error: new Error('the live store answered none') });
        const outcome = await publish();
        assert.deepEqual(outcome.errors.map((error) => error.message), ['the live store answered none']);
        assert.equal(writes.at(-1), `dinoreader/stories/${A}/meta.json`);
    });
});

test('Slice 711 B2: a meta.json listing a pack neither live nor built here (the sound would leave the store) writes nothing at all', async () => {
    await withBuiltBook({ en: { version: 2 }, sv: { version: 2 } }, async ({ publish, writes }) => {
        await assert.rejects(publish(), /neither live nor built in this run, so nothing of it was published/);
        assert.deepEqual(writes, []);
    });
});

// Slice 771 E3: a rebuilt listening track has a take: listen-<lang>-v<n>-t<k>.m4a. No take is today's name and behaviour.
import { listenFileName, listenTakes, listenUploadsFor, reconcileListen } from './publish-store-books.mjs';

test('Slice 771 E3: the track file name adds -t<k> only for a take', () => {
    assert.equal(listenFileName('fa', 3, 2), 'listen-fa-v3-t2.m4a');
    assert.equal(listenFileName('fa', 3, undefined), 'listen-fa-v3.m4a');
    assert.equal(listenFileName('fa', 3, 0), 'listen-fa-v3.m4a');
});

test('Slice 771 E3: the upload list names the take file, and an entry with no take names the old file', () => {
    const audio = { fa: { version: 3, listenSeconds: 90, listenTake: 2 }, de: { version: 1, listenSeconds: 60 } };
    const held = () => true;
    assert.deepEqual(listenUploadsFor({ id: 'x' }, '/f', audio, held).map((u) => u.name), ['listen-de-v1.m4a', 'listen-fa-v3-t2.m4a']);
    assert.deepEqual(listenUploadsFor({ id: 'x' }, '/f', audio, (path) => !path.endsWith('-t2.m4a')).map((u) => u.name), ['listen-de-v1.m4a'], 'a take whose file was not staged is not listed');
});

test('Slice 771 E3: a track of a new take is not live, so it is uploaded; the same take is live', () => {
    const key = (name) => ({ key: `dinoreader/stories/${'a'.repeat(32)}/${name}` });
    const bucket = () => ({ fa: { version: 3, listenSeconds: 90, listenTake: 2 }, de: { version: 1, listenSeconds: 60 } });
    assert.equal(audioUploadExists([], key('listen-fa-v3-t2.m4a'), bucket), true);
    assert.equal(audioUploadExists([], key('listen-fa-v3-t3.m4a'), bucket), false, 'a newer take is a new file');
    assert.equal(audioUploadExists([], key('listen-fa-v3.m4a'), bucket), false, 'the old name is not the listed take');
    assert.equal(audioUploadExists([], key('listen-de-v1.m4a'), bucket), true, 'an entry with no take behaves as before');
    assert.equal(audioUploadExists([], key('listen-de-v1-t1.m4a'), bucket), false);
});

test('Slice 771 E3: reconcileListen keeps the live length only for the same take, and a new take takes the length just built', () => {
    const built = { version: 3, bytes: 5, listenSeconds: 100, listenTake: 3 };
    const liveOld = { version: 3, listenSeconds: 90, listenTake: 2 };
    assert.equal(reconcileListen('fa', built, liveOld, '/f', () => true), built, 'the new take file is there: its own length stays');
    assert.deepEqual(reconcileListen('fa', built, liveOld, '/f', () => false), { version: 3, bytes: 5 }, 'the new take file is not there: no track is listed');
    assert.deepEqual(reconcileListen('fa', { ...built, listenTake: 2 }, liveOld, '/f', () => false), { version: 3, bytes: 5, listenSeconds: 90, listenTake: 2 }, 'the same take is live: never rewritten');
    const noTake = { version: 1, bytes: 5, listenSeconds: 60 };
    assert.equal(reconcileListen('de', noTake, { version: 1, listenSeconds: 60 }, '/f', () => false), noTake, 'no take: as before');
});

test('Slice 771 E3: withBucketListen carries the live take with the live length', () => {
    const live = [{ id: 'a'.repeat(32), audio: { fa: { version: 3 } } }];
    const merged = withBucketListen(live, ['a'.repeat(32)], () => ({ fa: { version: 3, listenSeconds: 90, listenTake: 2 } }));
    assert.deepEqual(merged[0].audio.fa, { version: 3, listenSeconds: 90, listenTake: 2 });
});

test('Slice 771 E3 (review finding 1): a Worker-shaped live entry (length, no take) gets the bucket take, so a later publish keeps the live track', () => {
    const A = 'a'.repeat(32);
    const live = [{ id: A, audio: { fa: { version: 3, bytes: 5, listenSeconds: 90 } } }];
    const merged = withBucketListen(live, [A], () => ({ fa: { version: 3, listenSeconds: 90, listenTake: 1 } }));
    assert.deepEqual(merged[0].audio.fa, { version: 3, bytes: 5, listenSeconds: 90, listenTake: 1 });
    const built = { version: 3, bytes: 5, listenSeconds: 90, listenTake: 1 };
    assert.equal(reconcileListen('fa', built, merged[0].audio.fa, '/f', () => false), built, 'the live take-1 track is kept though its file is not in the folder');
    const noTake = withBucketListen(live, [A], () => ({ fa: { version: 3, listenSeconds: 90 } }));
    assert.deepEqual(noTake[0].audio.fa, live[0].audio.fa, 'a bucket with no take changes nothing');
});

test('Slice 771 E3: audioEntry keeps the take beside a length; listenTakes lists the committed takes', () => {
    const meta = JSON.stringify({ audio: { fa: { version: 3, listenSeconds: 90, listenTake: 2 }, de: { version: 1, listenTake: 5 } } });
    assert.deepEqual(audioEntry(meta), { audio: { fa: { version: 3, listenSeconds: 90, listenTake: 2 }, de: { version: 1 } } });
    assert.deepEqual(listenTakes({ fa: { listenSeconds: 90, listenTake: 2 }, de: { listenSeconds: 60 }, ar: { listenTake: 4 } }), { fa: 2 });
});

test('Slice 771 E3: a committed take the bucket does not list puts the track behind, with the pack live', () => {
    const A = 'a'.repeat(32);
    const books = [{ stem: 'b', id: A, packs: { fa: 3, de: 1 }, listen: ['fa', 'de'], takes: { fa: 2 } }];
    const live = [{ id: A, audio: { fa: { version: 3, listenSeconds: 90 }, de: { version: 1, listenSeconds: 60 } } }];
    const bucket = (id) => (id === A ? { fa: { version: 3, listenSeconds: 90, listenTake: 1 }, de: { version: 1, listenSeconds: 60 } } : null);
    assert.deepEqual(audioBehindLines(books, live, bucket), ['b fa track']);
    const caught = (id) => (id === A ? { fa: { version: 3, listenSeconds: 100, listenTake: 2 }, de: { version: 1, listenSeconds: 60 } } : null);
    assert.deepEqual(audioBehindLines(books, live, caught), []);
});

// ---- Slice 786 A4: the call that asks the Worker to update its book tables ----
import { syncBookTables, syncUrlOf } from './publish-store-books.mjs';

test('sync tables: posts to <list address>/sync with the key, and 200 is success', async () => {
    const seen = [];
    const fetcher = async (url, init) => { seen.push({ url, init }); return { status: 200 }; };
    await syncBookTables({ BOOK_SYNC_TOKEN: 'k1' }, fetcher);
    assert.equal(seen[0].url, 'https://dinoreader.sirous.uk/api/stories/sync');
    assert.equal(seen[0].init.method, 'POST');
    assert.equal(seen[0].init.headers['X-Book-Sync-Key'], 'k1');
    assert.equal(syncUrlOf({ STORE_API_URL: 'https://x.test/api/stories' }), 'https://x.test/api/stories/sync');
});

test('sync tables: a missing key, a refusal and a failed call each fail with one clear line that never holds the key', async () => {
    await assert.rejects(() => syncBookTables({}, async () => ({ status: 200 })), /BOOK_SYNC_TOKEN is not set/);
    await assert.rejects(() => syncBookTables({ BOOK_SYNC_TOKEN: 'secret-key' }, async () => ({ status: 401 })), (error) => /answered 401/.test(error.message) && !error.message.includes('secret-key'));
    await assert.rejects(() => syncBookTables({ BOOK_SYNC_TOKEN: 'secret-key' }, async () => ({ status: 500 })), /answered 500/);
    await assert.rejects(() => syncBookTables({ BOOK_SYNC_TOKEN: 'secret-key' }, async () => { throw new Error('network secret-key'); }), (error) => /call to the Worker failed/.test(error.message) && !error.message.includes('secret-key'));
});

test('sync tables: dino-store.yml calls it in its own step, after publish and before verify, with the key on that step only', () => {
    const text = readFileSync(fileURLToPath(new URL('../workflows/dino-store.yml', import.meta.url)), 'utf8');
    const step = text.indexOf('name: Tell the Worker to update its book tables');
    assert.ok(step > text.indexOf('id: publish') && step < text.indexOf('name: Check that no built book is still behind'));
    assert.equal(text.split('secrets.BOOK_SYNC_TOKEN').length - 1, 2, 'the key is read on the two update steps only (Slice 804 A: the previews go up inside the book loop, so the one update after it follows them)');
    assert.doesNotMatch(text, /update its book tables again after the previews|name: Upload the previews/);
    const block = text.slice(step, text.indexOf('- name:', step + 10));
    assert.match(block, /if: always\(\) && steps\.publish\.outputs\.ran == 'true'/);
    assert.match(block, /--sync-tables/);
    const verify = text.slice(text.indexOf('name: Check that no built book is still behind'));
    assert.match(verify.slice(0, verify.indexOf('run:')), /if: always\(\) && steps\.publish\.outputs\.built != ''/, 'a failed table update does not switch the verify step off');
});

// Slice 801 A: the store list names every older app that reads the whole story of a pack.
const READ_ID = '0123456789abcdef0123456789abcdef';
const packInfo = (version, own, older, bytes = 10) => ({ version, bytes, listenSeconds: 5, 'Schema-version': own, 'Compatibility-Schema-Versions': older });
const judgedPack = (language, version, readers, bytes = 10) => ({ stem: 'bear', id: READ_ID, language, version, bytes, readers });
const verdictOf = (...packs) => readerVerdictFrom(JSON.stringify({ packs }));
const storyManifest = (clips, language = 'de', ending = 'e') => ({ version: 3, language, entries: clips.map((clip, index) => ({ index, hash: `h${clip}`, clip: `${clip}.m4a` })), spoken: { ending: { hash: ending, clip: `${ending}.m4a` } } });

/** A zip as BookBuilder writes it: the manifest first, stored, its size in its own header (the central directory is not read). */
function packZip(text, { name = 'manifest.json', method = 0 } = {}) {
    const header = Buffer.alloc(30);
    header.writeUInt32LE(0x04034b50, 0);
    header.writeUInt16LE(method, 8);
    header.writeUInt32LE(Buffer.byteLength(text), 18);
    header.writeUInt16LE(Buffer.byteLength(name), 26);
    return Buffer.concat([header, Buffer.from(name), Buffer.from(text), Buffer.from('the clips')]);
}

test('Slice 801: readers are added to a pack in order, never one as new as the pack or newer, and never one twice', () => {
    assert.deepEqual(withReaders(packInfo(5, 4, [3]), [1, 2, 3]), packInfo(5, 4, [1, 2, 3]));
    assert.deepEqual(withReaders(packInfo(4, 3, []), [1, 2, 3]), packInfo(4, 3, [1, 2]));
    const full = packInfo(5, 4, [1, 2, 3]);
    assert.equal(withReaders(full, [2, 3]), full, 'a reader that is listed already stays, also when the verdict does not name it');
    const noFields = { version: 1, bytes: 1 };
    assert.equal(withReaders(noFields, [1, 2]), noFields);
});

test('Slice 801: a broken or empty reader verdict stops the run, and an uploading run without the flag is refused', () => {
    assert.throws(() => readerVerdictFrom('{"packs":[]}'), /names no pack/);
    assert.throws(() => readerVerdictFrom('{'));
    assert.throws(() => verdictOf({ ...judgedPack('de', 5, [1]), readers: ['1'] }), /cannot be read/);
    assert.throws(() => readerVerdictOf([], true), /--reader-verdict <file> is required/);
    assert.equal(readerVerdictOf([], false), null);
});

test('Slice 801: a full publish writes the same lists, and refuses a book with a pack the verdict does not hold', () => {
    const root = mkdtempSync(join(tmpdir(), 'readers-'));
    try {
        mkdirSync(join(root, READ_ID));
        const path = join(root, READ_ID, 'meta.json');
        const plan = (audio) => {
            writeFileSync(path, JSON.stringify({ version: 2, audio }));
            gatePlan(root, [{ id: READ_ID, version: 2 }], { live: [{ id: READ_ID, version: 2, audio: { de: { version: 5 }, fr: { version: 1 } } }], contentById: new Map([[READ_ID, { stem: 'bear', info: { id: READ_ID, kind: 'store', access: 'free' } }]]), storeSafe: false, state: null, complete: null, writerNames: null, readers: verdictOf(judgedPack('de', 5, [1, 2, 3])) });
            return JSON.parse(readFileSync(path, 'utf8')).audio.de['Compatibility-Schema-Versions'];
        };
        assert.deepEqual(plan({ de: packInfo(5, 4, [3]) }), [1, 2, 3]);
        assert.throws(() => plan({ de: packInfo(6, 4, [3]) }), /does not hold sound pack de v6/);
        assert.throws(() => plan({ de: packInfo(5, 4, [3]), fr: packInfo(1, 4, [3]) }), /does not hold sound pack fr v1/);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 801: the refresh re-sends only the lists: the committed pack at once, another live pack only with the same story clips, and everything else of meta.json stays', async () => {
    const meta = { version: 9, title: 'Bear', contentHash: 'c', audio: { de: packInfo(5, 4, [3]), fr: packInfo(4, 3, []), it: packInfo(4, 3, []), pl: packInfo(5, 4, [3]), en: packInfo(5, 4, [1, 2, 3]) } };
    const verdict = verdictOf(judgedPack('de', 5, [1, 2, 3]), judgedPack('fr', 5, [1, 2, 3]), judgedPack('it', 5, [1, 2, 3]), judgedPack('pl', 5, [3]), judgedPack('en', 5, [1, 2, 3]));
    const asked = [];
    const written = [];
    const result = await refreshReaders([{ id: READ_ID, version: 9 }], verdict, {
        liveMeta: () => JSON.stringify(meta),
        sameClips: async (_id, language) => { asked.push(language); return language === 'fr'; },
        putMeta: (id, text) => written.push([id, JSON.parse(text)]),
    });
    assert.deepEqual(asked.sort(), ['fr', 'it'], 'a zip is read only for a pack that lacks a reader and is not the committed one');
    assert.deepEqual(written, [[READ_ID, { ...meta, audio: { ...meta.audio, de: packInfo(5, 4, [1, 2, 3]), fr: packInfo(4, 3, [1, 2]) } }]]);
    assert.deepEqual([result.books, result.errors], [[READ_ID], []]);
    const summary = readersSummary(result, [1, 2, 3]);
    assert.match(summary, /reader 2: 2 pack\(s\) added, 2 of 5 still not listed: 1 its story clips are not the committed ones \(it\); 1 the reader misses a story sentence or has not the language \(pl\)/);
    assert.match(summary, /reader 3: 0 pack\(s\) added, 0 of 5 still not listed$/m);
});

test('Slice 801: the same pack version with another size is not taken for the committed pack', async () => {
    const asked = [];
    const result = await refreshReaders([{ id: READ_ID }], verdictOf(judgedPack('de', 5, [1], 11)), {
        liveMeta: () => JSON.stringify({ audio: { de: packInfo(5, 4, [3]) } }), sameClips: async () => { asked.push('de'); return false; }, putMeta: () => assert.fail('nothing to write'),
    });
    assert.deepEqual([asked, result.books], [['de'], []]);
});

test('Slice 801: a second refresh writes nothing; a pack or a book that cannot be read keeps its list, is named, and the others go on', async () => {
    const other = 'f'.repeat(32);
    const verdict = verdictOf(judgedPack('de', 5, [1, 2, 3]), judgedPack('fr', 5, [1, 2, 3]), { ...judgedPack('de', 5, [1, 2, 3]), id: other });
    const metas = { [READ_ID]: { audio: { de: packInfo(5, 4, [3]), fr: packInfo(4, 3, []) } }, [other]: null };
    const written = [];
    const io = {
        liveMeta: ({ id }) => (metas[id] === null ? null : JSON.stringify(metas[id])), sameClips: async () => { throw new Error('no zip'); },
        putMeta: (id, text) => { written.push(id); metas[id] = JSON.parse(text); },
    };
    const first = await refreshReaders([{ id: other }, { id: READ_ID }], verdict, io);
    assert.deepEqual(written, [READ_ID]);
    assert.deepEqual(metas[READ_ID].audio.fr, packInfo(4, 3, []));
    assert.deepEqual(first.errors, [`${other}: its meta.json is not in the bucket`, `${READ_ID} fr: no zip`]);
    await refreshReaders([{ id: READ_ID }], verdict, io);
    assert.deepEqual(written, [READ_ID]);
});

// Slice 800 B1: an unchanged pack (live version and size are the committed record's) gets the record's reader fields, and nothing else of the pack changes.
const recordOf = (version, own, older, bytes = 10) => ({ version, hash: `h+${own}`, bytes, listenSeconds: 5, schema: { 'Schema-version': own, 'Compatibility-Schema-Versions': older } });
const refreshIo = (meta, records, extra = {}) => {
    const written = [];
    return { written, io: { liveMeta: () => JSON.stringify(meta), sameClips: async () => false, putMeta: (id, text) => written.push([id, JSON.parse(text)]), committedRecord: (_stem, language) => records[language] ?? null, complete: new Set([READ_ID]), ...extra } };
};

test('Slice 800 B1: an unchanged pack lists the new app number, its older readers and nothing else changes', async () => {
    const meta = { version: 9, title: 'Bear', audio: { de: packInfo(5, 4, [3, 2]), fr: packInfo(5, 4, [3, 2]) } };
    const verdict = verdictOf(judgedPack('de', 5, [2, 3, 4]), judgedPack('fr', 5, [2, 3, 4]));
    const { written, io } = refreshIo(meta, { de: recordOf(5, 5, [4, 3, 2]), fr: recordOf(5, 5, [4, 3, 2]) });
    const result = await refreshReaders([{ id: READ_ID, version: 9 }], verdict, io);
    assert.deepEqual(result.errors, []);
    assert.deepEqual(written, [[READ_ID, { ...meta, audio: { de: packInfo(5, 5, [4, 3, 2]), fr: packInfo(5, 5, [4, 3, 2]) } }]]);
    const { version, bytes, listenSeconds } = written[0][1].audio.de;
    assert.deepEqual([version, bytes, listenSeconds], [5, 10, 5], 'version, size and listening track stay');
});

test('Slice 800 B1: a changed, unpublished, unverified or unreadable pack gets no raised number, and nothing is lowered or removed', async () => {
    const meta = { audio: { de: packInfo(6, 4, [3]), fr: packInfo(5, 4, [3], 99), it: packInfo(5, 6, [5, 4, 3]), pl: packInfo(5, 4, [3]), es: packInfo(5, 4, [3]), nl: packInfo(5, 4, [3, 1]) } };
    const verdict = verdictOf(...['de', 'fr', 'it', 'pl', 'es', 'nl'].map((language) => judgedPack(language, language === 'de' ? 6 : 5, [3])));
    const records = { de: recordOf(7, 5, [4, 3]), fr: recordOf(5, 5, [4, 3]), it: recordOf(5, 5, [4, 3]), pl: null, nl: recordOf(5, 5, [4, 3]) };
    const { written, io } = refreshIo(meta, records, { committedRecord: (_stem, language) => { if (language === 'es') throw new Error('audio-cast.json is unreadable'); return records[language] ?? null; } });
    const result = await refreshReaders([{ id: READ_ID }], verdict, io);
    assert.deepEqual(result.errors, []);
    assert.equal(written.length, 1, 'only the nl pack, whose record is the live one, is written');
    const audio = written[0][1].audio;
    assert.deepEqual(audio.de, meta.audio.de, 'the record is a newer version than the live pack: a changed pack');
    assert.deepEqual(audio.fr, meta.audio.fr, 'the live size is not the record size');
    assert.deepEqual(audio.it, meta.audio.it, 'a live number above the record is never lowered');
    assert.deepEqual(audio.pl, meta.audio.pl, 'no record: unpublished');
    assert.deepEqual(audio.es, meta.audio.es, 'an unreadable record raises nothing');
    assert.deepEqual(audio.nl, packInfo(5, 5, [1, 3, 4]), 'the number is raised and an older reader the live list has stays');
});

test('Slice 800 B1: a book that is not complete in the audio verdict, or with no audio verdict, raises nothing, yet its older readers are still listed', async () => {
    const meta = { audio: { de: packInfo(5, 4, [3]) } };
    const verdict = verdictOf(judgedPack('de', 5, [1, 3]));
    for (const complete of [new Set(), null]) {
        const { written, io } = refreshIo(meta, { de: recordOf(5, 5, [4, 3, 1]) }, { complete });
        await refreshReaders([{ id: READ_ID }], verdict, io);
        assert.deepEqual(written, [[READ_ID, { audio: { de: packInfo(5, 4, [1, 3]) } }]], 'the number stays 4; reader 1 is still added');
    }
});

test('Slice 800 B1: a second refresh writes nothing, and a full run leaves the refreshed listing as it is', async () => {
    const meta = { version: 9, audio: { de: packInfo(5, 4, [3]) } };
    const verdict = verdictOf(judgedPack('de', 5, [2, 3, 4]));
    const record = recordOf(5, 5, [4, 3, 2]);
    const { written, io } = refreshIo(meta, { de: record });
    await refreshReaders([{ id: READ_ID }], verdict, io);
    const refreshed = JSON.stringify(written[0][1]);
    const built = JSON.stringify({ version: 9, audio: { de: { version: 5, bytes: 10, listenSeconds: 5, 'Schema-version': 5, 'Compatibility-Schema-Versions': [4, 3, 2] } } });
    assert.equal(metaDiffers(withVerdictReaders(built, READ_ID, verdict), refreshed), false, 'the meta.json a full run writes is the refreshed one');
    const again = refreshIo(JSON.parse(refreshed), { de: record });
    await refreshReaders([{ id: READ_ID }], verdict, again.io);
    assert.deepEqual(again.written, []);
});

test('Slice 800 B1: raisedInfo changes only the two reader fields and returns the same object when nothing changes', () => {
    const info = packInfo(5, 4, [3]);
    assert.equal(raisedInfo(info, recordOf(5, 4, [3])), info);
    assert.equal(raisedInfo(info, { version: 5, bytes: 10 }), info, 'a record with no schema');
    assert.equal(raisedInfo(info, null), info);
    assert.deepEqual(raisedInfo(info, recordOf(5, 5, [4, 3])), packInfo(5, 5, [4, 3]));
});

test('Slice 801: two manifests have the same story clips whatever their reader fields and spoken lines say, and not when a sentence or clip differs', () => {
    const committed = storyManifest(['a', 'b']);
    assert.equal(sameStoryClips({ 'Schema-version': 3, ...storyManifest(['a', 'b'], 'de', 'other') }, committed), true);
    assert.equal(sameStoryClips(storyManifest(['a', 'c']), committed), false);
    assert.equal(sameStoryClips(storyManifest(['a']), committed), false);
    assert.equal(sameStoryClips(storyManifest(['b', 'a']), committed), false);
    assert.equal(sameStoryClips(storyManifest(['a', 'b'], 'fr'), committed), false);
    assert.equal(sameStoryClips(storyManifest([]), storyManifest([])), false, 'nothing proves nothing');
});

test('Slice 801: the manifest is read from the front of a pack zip, and any other zip is refused', () => {
    assert.deepEqual(manifestOfPack(packZip('{"language":"de","ü":1}')), { language: 'de', ü: 1 });
    assert.throws(() => manifestOfPack(packZip('{}', { name: 'a.m4a' })), /does not start with a stored manifest/);
    assert.throws(() => manifestOfPack(packZip('{}', { method: 8 })), /does not start with a stored manifest/);
    assert.throws(() => manifestOfPack(Buffer.from('not a zip')), /does not start with a stored manifest/);
});

test('Slice 801: dino-store.yml lists the live packs for the older apps before the book loop, never holds the books back for it, and ends red when it failed', () => {
    const text = readFileSync(fileURLToPath(new URL('../workflows/dino-store.yml', import.meta.url)), 'utf8').replaceAll('\r\n', '\n');
    const order = ['-- check-schema --verdict "$RUNNER_TEMP/reader-verdict.json"', '--refresh-readers --reader-verdict "$RUNNER_TEMP/reader-verdict.json"', 'name: Tell the Worker about the lists for the older apps', '--by-book --delist'].map((needle) => text.indexOf(needle));
    assert.ok(order.every((at) => at > 0));
    assert.deepEqual(order, [...order].sort((a, b) => a - b));
    assert.match(text, /--by-book [^\n]*--reader-verdict "\$RUNNER_TEMP\/reader-verdict\.json"/);
    for (const id of ['readers', 'readertables']) {
        const at = text.indexOf(`id: ${id}\n`);
        assert.match(text.slice(at, text.indexOf('- name:', at)), /continue-on-error: true/, id);
    }
    assert.match(text, /if: always\(\) && \(steps\.readers\.outcome == 'failure' \|\| steps\.readertables\.outcome == 'failure'\)/);
});

// Slice 776 A1: a book whose writer has no names in author_names is not published.
const ALL22 = ['en', 'ar', 'da', 'de', 'es', 'fa', 'fi', 'fr', 'hi', 'it', 'ja', 'ko', 'nb', 'nl', 'pl', 'pt', 'ro', 'ru', 'sv', 'tr', 'uk', 'zh'];
const namedLive = (writer, languages = ALL22) => [{ id: 'x', version: 1, authorNames: { [writer]: Object.fromEntries(languages.map((language) => [language, `${writer} ${language}`])) } }];

test('Slice 776: liveFromApi keeps each writer\'s names for the check', () => {
    const live = liveFromApi({ stories: [{ id: 'a', version: 1, authorNames: { 'Ann Writer': { en: 'Ann' } } }, { id: 'b', version: 1 }] });
    assert.deepEqual(live[0].authorNames, { 'Ann Writer': { en: 'Ann' } });
    assert.equal('authorNames' in live[1], false);
});

test('Slice 776: a writer with no names misses every language; one with some misses the rest; "Traditional" is never checked', () => {
    assert.deepEqual(unnamedWriters({ authors: ['Ann Writer'] }, [])[0], { writer: 'Ann Writer', missing: ALL22 });
    assert.deepEqual(unnamedWriters({ author: 'Ann Writer' }, namedLive('Ann Writer', ['en', 'fa']))[0].missing, ALL22.filter((language) => language !== 'en' && language !== 'fa'));
    assert.deepEqual(unnamedWriters({ author: 'ann writer' }, namedLive('Ann Writer')), []);
    assert.deepEqual(unnamedWriters({ author: 'Traditional' }, []), []);
    assert.deepEqual(unnamedWriters({ author: 'Ann Writer & Bo Writer' }, namedLive('Ann Writer')).map((entry) => entry.writer), ['Bo Writer']);
});

test('Slice 776: only a book about to upload is refused, with the writer, the missing languages and the skill named', () => {
    const plan = [{ id: 'a', outcome: Outcome.Upload }, { id: 'b', outcome: Outcome.UpToDate }, { id: 'c', outcome: Outcome.Upload }];
    const metas = { a: { author: 'Ann Writer' }, b: { author: 'Ann Writer' }, c: { author: 'Traditional' } };
    const result = refuseUnnamedWriters(plan, [], (id) => metas[id], {});
    assert.deepEqual(result.map((item) => item.outcome), [Outcome.NoAuthorNames, Outcome.UpToDate, Outcome.Upload]);
    const message = unnamedWritersMessage('a', result[0].unnamed);
    assert.match(message, /Ann Writer/);
    assert.match(message, /missing en ar da/);
    assert.match(message, /author-names/);
    assert.match(message, /--new-writer/);
    assert.deepEqual(refuseUnnamedWriters(plan.slice(0, 1), namedLive('Ann Writer'), (id) => metas[id], {}).map((item) => item.outcome), [Outcome.Upload]);
});

test('Slice 776: a new writer\'s first book passes on the names in writerNames and is refused without them', () => {
    const plan = [{ id: 'a', outcome: Outcome.Upload }];
    const metaOf = () => ({ author: 'Di Writer' });
    const writerNames = writerNamesFromApi({ stories: [], writerNames: { 'Di Writer': namedLive('Di Writer')[0].authorNames['Di Writer'] } });
    assert.deepEqual(refuseUnnamedWriters(plan, [], metaOf, writerNames).map((item) => item.outcome), [Outcome.Upload]);
    assert.deepEqual(refuseUnnamedWriters(plan, [], metaOf, writerNamesFromApi({ stories: [], writerNames: {} })).map((item) => item.outcome), [Outcome.NoAuthorNames]);
});

test('Slice 776: a list from a Worker older than the names cannot be checked: the book goes on with a warning', () => {
    const warnings = [];
    const result = refuseUnnamedWriters([{ id: 'a', outcome: Outcome.Upload }], [], () => ({ author: 'Di Writer' }), writerNamesFromApi({ stories: [] }), (line) => warnings.push(line));
    assert.deepEqual(result.map((item) => item.outcome), [Outcome.Upload]);
    assert.match(warnings[0], /^::warning::a: .*Di Writer/);
    assert.equal(warnings.length, 1);
});

test('Slice 776: gatePlan holds back a new book whose writer has no names', () => {
    const root = mkdtempSync(join(tmpdir(), 'unnamed-'));
    const id = 'd'.repeat(32);
    try {
        mkdirSync(join(root, id));
        writeFileSync(join(root, id, 'meta.json'), '{"version":1,"author":"Ann Writer"}');
        const ctx = (live) => ({ live, writerNames: {}, contentById: new Map(), storeSafe: true, state: null, complete: null });
        assert.deepEqual(gatePlan(root, [{ id, version: 1 }], ctx([])).map((item) => item.outcome), [Outcome.NoAuthorNames]);
        assert.deepEqual(gatePlan(root, [{ id, version: 1 }], ctx(namedLive('Ann Writer'))).map((item) => item.outcome), [Outcome.Upload]);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});

test('Slice 776: the publish check and the author-names tool name the same 22 languages', () => {
    assert.deepEqual(AUTHOR_NAME_LANGUAGES, AUTHOR_TOOL_LANGUAGES);
});

// ---- Slice 808: a free preview always has its pictures ----
const GOOD_PACKAGE_BYTES = 457_002; // the smallest live good preview package
const BROKEN_PACKAGE_BYTES = 7_788; // the live one whose pictures were pointer texts

test('Slice 808 A: the page pictures and the cover the builder names reach the pull, and nothing else outside the book\'s own folders does', () => {
    const out = ['content/dino/bee/pictures/page-1.jpg', 'content/dino/bee/pictures/page-2.jpg', 'content/dino/bee/cover.jpg', 'content/dino/bee/audio/fa/1.mp3', 'preview bee: 2 pages'].join('\n');
    assert.deepEqual(clipLinesOf('bee', out), ['content/dino/bee/pictures/page-1.jpg', 'content/dino/bee/pictures/page-2.jpg', 'content/dino/bee/cover.jpg', 'content/dino/bee/audio/fa/1.mp3']);
    assert.deepEqual(clipLinesOf('bee', ['content/dino/other/pictures/page-1.jpg', 'content/dino/bee/pictures/a/b.jpg', 'content/dino/bee/pictures/../x.jpg', 'content/dino/bee/cover.jpg.bak', 'content/dino/bee/book.json'].join('\n')), []);
});

test('Slice 808 A: a path the builder names that the pull would not take fails the step, so a needed picture can never become a stub', () => {
    assert.deepEqual(checkedNeedsOf('bee', 'content/dino/bee/pictures/page-1.jpg\nstray message\n'), ['content/dino/bee/pictures/page-1.jpg']);
    assert.throws(() => checkedNeedsOf('bee', 'content/dino/bee/pictures/page-1.jpg\ncontent/dino/bee/pictures/*.jpg\n'), /named 1 path\(s\) the pull would not take/);
    assert.throws(() => checkedNeedsOf('bee', 'content/dino/bee/inside/1.jpg\n'), /named 1 path/);
});

test('Slice 808 A: the preparer pulls the pictures together with the clips, in one pull, before the build', () => {
    const calls = [];
    const needs = { status: 0, clips: ['content/dino/bee/pictures/page-1.jpg', 'content/dino/bee/cover.jpg', 'content/dino/bee/audio/fa/1.mp3'] };
    previewPreparer({ needs: () => needs, pullClips: (stem, files) => calls.push(['pull', files]), build: () => { calls.push(['build']); return 0; }, outRoot: '/o' })('bee', { version: 4, needPackage: true, audio: { fa: 2 } });
    assert.deepEqual(calls, [['pull', needs.clips], ['build']]);
});

test('Slice 808 C: a preview package under the minimum is built again under the same name; a good one and every sound zip are left alone', () => {
    const allThere = ['preview-v4.dino', 'preview-audio-de-v1.zip', 'preview-audio-fa-v2.zip'];
    const broken = previewRun({ inBucket: allThere });
    const asked = [];
    const sizeOf = (bytes) => (upload) => { asked.push(upload.name); return bytes; };
    const run = (result, bytes) => ensurePreview({ id: B, version: 4, meta: paidMeta() }, {
        exists: ({ key }) => allThere.some((name) => key.endsWith(`/${name}`)), prepare: (need) => result.events.push(['prepare', need]),
        put: (upload) => result.events.push(['put', upload.name, upload.isPreview]), folderOf: () => '/out/b', fileExists: () => true, size: sizeOf(bytes),
    });
    assert.deepEqual(run(broken, BROKEN_PACKAGE_BYTES), ['preview-v4.dino']);
    assert.deepEqual(broken.events, [['prepare', { id: B, version: 4, needPackage: true, audio: {} }], ['put', 'preview-v4.dino', true]]);
    assert.deepEqual(asked, ['preview-v4.dino'], 'only the package is measured, never a sound zip');
    const good = previewRun();
    assert.deepEqual(run(good, GOOD_PACKAGE_BYTES), []);
    assert.deepEqual(good.events, []);
    assert.ok(GOOD_PACKAGE_BYTES > 4 * PREVIEW_PACKAGE_MIN_BYTES && BROKEN_PACKAGE_BYTES < PREVIEW_PACKAGE_MIN_BYTES / 10, 'the minimum sits far from both the good and the broken size');
});

test('Slice 808 C: a size that cannot be read never rebuilds anything', () => {
    for (const bytes of [null, undefined, Number.NaN, -1, '7788']) {
        const events = [];
        const sent = ensurePreview({ id: B, version: 4, meta: paidMeta() }, { exists: () => true, prepare: () => events.push('prepare'), put: () => events.push('put'), folderOf: () => '/o', size: () => bytes });
        assert.deepEqual([sent, events], [[], []], String(bytes));
    }
    const events = [];
    ensurePreview({ id: B, version: 4, meta: paidMeta() }, { exists: () => true, prepare: () => events.push('prepare'), put: () => events.push('put'), folderOf: () => '/o', size: () => { throw new Error('offline'); } });
    assert.deepEqual(events, []);
    assert.deepEqual(ensurePreview({ id: B, version: 4, meta: paidMeta() }, { exists: () => true, prepare: () => events.push('prepare'), put: () => events.push('put'), folderOf: () => '/o' }), [], 'no size function: as before');
});

test('Slice 808 C: a broken package whose rebuild fails leaves the book as it is (throws before any send)', () => {
    const events = [];
    assert.throws(() => ensurePreview({ id: B, version: 4, meta: paidMeta() }, { exists: () => true, prepare: () => { throw new Error('stub picture'); }, put: () => events.push('put'), folderOf: () => '/o', size: () => BROKEN_PACKAGE_BYTES }), /could not be built.*preview-v4\.dino.*stub picture/);
    assert.deepEqual(events, []);
});

test('Slice 808 C: the live size is one HEAD request to the public route, and anything unreadable is null', () => {
    const fake = (stdout, status = 0) => { const seen = []; return { seen, run: (...args) => { seen.push(args); return { status, stdout }; } }; };
    const good = fake('7788\n');
    assert.equal(previewSizeOfLive({ id: B, version: 4 }, { run: good.run, base: 'https://x.test/api/stories' }), 7788);
    assert.ok(good.seen[0][1].includes(`https://x.test/api/stories/${B}/preview?v=4`));
    assert.equal(previewSizeOfLive({ id: B, version: 4 }, { run: fake('').run }), null);
    assert.equal(previewSizeOfLive({ id: B, version: 4 }, { run: fake('12', 1).run }), null);
    assert.equal(previewSizeOfLive({ id: B, version: 4 }, { run: fake('abc').run }), null);
    assert.equal(previewSizeOfLive({ id: B, version: Number.NaN }, { run: fake('5').run }), null);
});

// ---- Slice 806 A1: editions ----
import { editionOf, editionStamp, editionUpload, filesDiffer, putEdition } from './publish-store-books.mjs';

const EDITION_META = { version: 3, schemaVersion: 1, access: 'free', bytes: 10, hdBytes: 30, audio: { en: { version: 2, bytes: 5, 'Schema-version': 4, 'Compatibility-Schema-Versions': [2, 3], listenSeconds: 9 }, fa: { version: 1, bytes: 6 } } };

test('Slice 806 A1: the edition name is the UTC time and sorts by time; the edition holds the versions, sounds and reader fields of meta.json', () => {
    assert.equal(editionStamp('2027-01-01T21:13:30.123Z'), '20270101T211330Z');
    assert.ok(editionStamp('2027-01-01T21:13:30Z') < editionStamp('2027-01-02T00:00:00Z'));
    const edition = editionOf(JSON.stringify({ ...EDITION_META, title: 'never copied' }));
    assert.deepEqual(edition, { editionFormat: 1, version: 3, formatVersion: 1, bytes: 10, hdBytes: 30, quickBytes: null, preview: null, audio: EDITION_META.audio });
    assert.equal(editionOf('{"title":"no version"}'), null);
});

test('Slice 806 A1: a paid book\'s edition names its preview package and one preview sound per pack', () => {
    const edition = editionOf(JSON.stringify({ ...EDITION_META, access: 'paid' }));
    assert.deepEqual(edition.preview, { version: 3, audio: { en: 2, fa: 1 } });
});

test('Slice 806 A1: a new edition goes up before meta.json in every upload, and is a new file each time (nothing is overwritten)', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), []);
        runUploads(plan, root, { put: (upload) => sent.push(upload.name), packageExists: () => false, now: () => '2027-01-01T21:13:30.000Z', editions: true });
        const without = [];
        withStore([{ id: B, version: 2 }], (other) => {
            runUploads(planStoreUploads(readBuilt(other), []), other, { put: (upload) => without.push(upload.name), packageExists: () => false });
        });
        assert.equal(without.some((name) => name.startsWith('edition-')), false, 'off unless the pipeline asks for it');
        assert.deepEqual(sent, ['cover.jpg', 'story-v6.dino', 'edition-20270101T211330Z.json', 'meta.json']);
        assert.equal(JSON.parse(readFileSync(join(root, A, 'edition-20270101T211330Z.json'), 'utf8')).version, 6);
    });
});

test('Slice 806 A1: a failure writing the edition never stops the publish: meta.json still goes up, one warning says so', () => {
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const warnings = [];
        const put = (upload) => { if (upload.name.startsWith('edition-')) throw new Error('bucket said no'); sent.push(upload.name); };
        const result = putEdition({ id: A }, join(root, A), { put, warn: (line) => warnings.push(line) });
        assert.equal(result, null);
        assert.match(warnings[0], /edition of a+ not written/);
        runUploads(planStoreUploads(readBuilt(root), []), root, { put: (upload) => { if (upload.name.startsWith('edition-')) throw new Error('no'); sent.push(upload.name); }, packageExists: () => false, editions: true });
        assert.equal(sent.at(-1), 'meta.json');
    });
});

test('Slice 806 A1: a refresh of credits or titles adds no edition; a new sound pack or reader field does', () => {
    const live = JSON.stringify(EDITION_META);
    assert.equal(filesDiffer(JSON.stringify({ ...EDITION_META, credits: 'new credit line', title: 'other' }), live), false);
    assert.equal(filesDiffer(JSON.stringify({ ...EDITION_META, audio: { ...EDITION_META.audio, de: { version: 1, bytes: 3 } } }), live), true);
    assert.equal(filesDiffer(JSON.stringify({ ...EDITION_META, audio: { ...EDITION_META.audio, fa: { version: 1, bytes: 6, 'Schema-version': 4, 'Compatibility-Schema-Versions': [3] } } }), live), true);
    assert.equal(filesDiffer(JSON.stringify(EDITION_META), null), true);
    withStore([{ id: A, version: 6 }], (root) => {
        const sent = [];
        const plan = planStoreUploads(readBuilt(root), [{ id: A, version: 6 }]);
        const liveMeta = () => '{"version":6,"title":"an older title"}';
        runMetaRefresh(plan, root, { put: (upload) => sent.push(upload.name), liveMeta, editions: true });
        assert.equal(sent.some((name) => name.startsWith('edition-')), false, 'only a listing change: no edition');
    });
});

test('Slice 806 A1: an edition is never copied to the public bucket', () => {
    assert.equal(isPublicCopy({ name: 'edition-20270101T211330Z.json' }), false);
    assert.equal(isPublicCopy({ name: 'story-v1.dino' }), true);
});

test('Slice 806 A1: the edition path is a file in the book folder, in the same key space as meta.json', () => {
    assert.equal(editionUpload({ id: A }, '/s/a', '2027-01-01T21:13:30Z').key, `dinoreader/stories/${A}/edition-20270101T211330Z.json`);
});
