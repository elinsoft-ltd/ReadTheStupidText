#!/usr/bin/env node
/**
 * Puts Dino Reader's iPhone Duo screenshots and previews on the App Store version that is being prepared (Slice 444 B7a).
 * The exact files are listed in asc-duo-media.json. Without --apply it only reads and prints the plan.
 * It creates a version when none is editable, uploads each file once, places and orders the files per locale, and reads every
 * locale back. It never submits for review, cancels, renames or deletes anything, and can be run again without duplicates.
 * Keys come from the secrets store the way asc-resubmit.mjs reads them; no key, token or upload URL is printed.
 * Never import store-products*.mjs here, and keep the write methods literal: the store-publish guard reads this file and
 * its imports to tell which store a command writes to.
 *
 * Usage: node .github/scripts/asc-duo-media.mjs [--apply] [--marketing <dir>] [--previews <dir>]
 */

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { basename, join } from 'node:path';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import {
    APPS, EDITABLE_VERSION_STATES, ascToken, createAscClient, getOrThrow, isTransient, listAllPages, listBuilds, listStoreSubmissions,
    listVersions, pickNewestBuild, writeOrThrow,
} from './ios-review-cadence.mjs';
import { APPLE_SECRETS, DEFAULT_SECRETS_ROOT, readEnvFile } from './store-env.mjs';

const LIST_FILE = new URL('./asc-duo-media.json', import.meta.url);
const USAGE = 'Usage: asc-duo-media.mjs [--apply] [--marketing <dir>] [--previews <dir>]';
const VALUE_FLAGS = { '--marketing': 'marketing', '--previews': 'previews' };
const FETCH_HINT = 'fetch the pictures first: git fetch origin main chore/s444-inner';
const GROUP = 'IPHONE_DUO_PROFILE';
const CATEGORY = 'APP_SCREENSHOTS_AND_PREVIEWS';
const PREVIEW_FRAME = '00:00:05:00';
const PAGE_SIZE = 200;
const PLACEMENT_PAGE_SIZE = 50;
const GIT_MAX_BYTES = 64 * 1024 * 1024;
const UPLOAD_TIMEOUT_MS = 10 * 60_000;
const UPLOAD_ATTEMPTS = 3;
const POLL_DELAY_MS = 15_000;
/** How often one asset or one locale is asked again: 20 minutes while Apple processes, 1 minute for a read that lags behind a write. */
const PROCESSING_POLLS = 80;
const MISMATCH_POLLS = 4;
/** States of a version that is live or was replaced by a newer one: these alone leave room for a new version. */
const SETTLED_VERSION_STATES = ['READY_FOR_DISTRIBUTION', 'READY_FOR_SALE', 'REPLACED_WITH_NEW_VERSION'];
const AssetState = { AwaitingUpload: 'AWAITING_UPLOAD', UploadComplete: 'UPLOAD_COMPLETE', Failed: 'FAILED' };
const PLACEMENT_PROCESSING = 'ASSET_PROCESSING';
const PLACEMENT_FAILED = /FAILED/;

const Kind = {
    Picture: { type: 'appAssetLibraryImages', relationship: 'image', placementType: 'APP_SCREENSHOT', attributes: {} },
    Preview: { type: 'appAssetLibraryVideos', relationship: 'video', placementType: 'APP_PREVIEW', attributes: { previewFrameTimeCode: PREVIEW_FRAME } },
};

/** A state of App Store Connect in which nothing may be written. A dry run reports it and succeeds; --apply fails. */
class Refusal extends Error {}

/** Pure: the options; anything unknown or incomplete is an error, so a typo never writes. */
export function parseArgs(argv, defaults = {}) {
    const options = { apply: false, marketing: defaults.marketing, previews: defaults.previews };
    for (let i = 0; i < argv.length; i++) {
        if (argv[i] === '--apply') options.apply = true;
        else if (Object.hasOwn(VALUE_FLAGS, argv[i]) && argv[i + 1] && !argv[i + 1].startsWith('--')) options[VALUE_FLAGS[argv[i]]] = argv[++i];
        else throw new Error(`Unknown or incomplete argument "${argv[i]}". ${USAGE}`);
    }
    return options;
}

// ---------------------------------------------------------------- the files

function pictureAsset(picture) {
    const [display, number] = picture.key.split('-');
    const name = `duo-${picture.lang}-${display}-${number}-${picture.blob.slice(0, 8)}`;
    return { ...picture, kind: Kind.Picture, name, fileName: basename(picture.path) };
}

function previewAsset(video) {
    return { ...video, kind: Kind.Preview, name: `duo-${video.lang}-preview-${video.sha256.slice(0, 8)}`, fileName: video.file };
}

/** Pure: per language the pictures in store order, then the preview unless the list parks them. The reference name carries the content, so a changed file gets a new one. */
export function assetsByLanguage(list) {
    const languages = [...new Set(Object.values(list.locales))];
    return new Map(languages.map((lang) => {
        const pictures = list.pictureOrder.map((key) => onlyOne(list.pictures.filter((p) => p.lang === lang && p.key === key), `picture ${lang} ${key}`));
        if (list.previewsParked) return [lang, pictures.map(pictureAsset)];
        const preview = onlyOne(list.videos.filter((v) => v.lang === lang), `preview ${lang}`);
        return [lang, [...pictures.map(pictureAsset), previewAsset(preview)]];
    }));
}

function onlyOne(entries, label) {
    if (entries.length !== 1) throw new Error(`the file list holds ${entries.length} entries for ${label}, expected one`);
    return entries[0];
}

/** Reads the listed files: a picture is a git blob of the marketing checkout, a preview a file of the previews folder. */
function createFileReader({ marketing, previews }) {
    return {
        picture: (blob) => execFileSync('git', ['-C', marketing, 'cat-file', 'blob', blob], { maxBuffer: GIT_MAX_BYTES, windowsHide: true, stdio: ['ignore', 'pipe', 'ignore'] }),
        preview: (file) => readFileSync(join(previews, file)),
    };
}

/** The bytes of one listed file; throws when it is missing or is not the listed content. */
function readAsset(files, asset) {
    const isPicture = asset.kind === Kind.Picture;
    let bytes;
    try {
        bytes = isPicture ? files.picture(asset.blob) : files.preview(asset.file);
    } catch {
        throw new Error(isPicture ? `${asset.path}: blob ${asset.blob} is missing, ${FETCH_HINT}` : `${asset.file}: missing in the previews folder`);
    }
    if (bytes.length !== asset.bytes) throw new Error(`${asset.fileName} (${asset.lang}): ${bytes.length} bytes, expected ${asset.bytes}`);
    if (!isPicture && createHash('sha256').update(bytes).digest('hex') !== asset.sha256) throw new Error(`${asset.fileName}: the sha256 differs from the list`);
    return bytes;
}

function localProblems(files, assets) {
    return assets.flatMap((asset) => {
        try {
            readAsset(files, asset);
            return [];
        } catch (error) {
            return [error.message];
        }
    });
}

// ---------------------------------------------------------------- the version

/** Pure: compares two version numbers part by part, as numbers. */
export function compareVersions(a, b) {
    const [left, right] = [a, b].map((text) => text.split('.').map(Number));
    for (let i = 0; i < Math.max(left.length, right.length); i++) {
        const difference = (left[i] ?? 0) - (right[i] ?? 0);
        if (difference !== 0) return difference;
    }
    return 0;
}

const newestVersion = (versions) => [...versions].sort((a, b) => compareVersions(b.versionString, a.versionString))[0] ?? null;

/** Pure: the editable version, or the number of the one to create. Throws a Refusal while neither is possible. */
export function chooseVersion(versions, builds) {
    const editable = versions.filter((version) => EDITABLE_VERSION_STATES.includes(version.state));
    if (editable.length > 1) throw new Refusal(`more than one editable version: ${editable.map((v) => v.versionString).join(', ')}`);
    if (editable.length === 1) return { version: editable[0] };
    const busy = versions.filter((version) => !SETTLED_VERSION_STATES.includes(version.state));
    if (busy.length > 0) throw new Refusal(busy.map((v) => `${v.versionString} ${v.state}`).join(', '));
    const number = pickNewestBuild(builds)?.marketingVersion;
    if (!number) throw new Refusal('no valid build with a version number to name a new version after');
    const newest = newestVersion(versions);
    if (newest && compareVersions(number, newest.versionString) <= 0) throw new Refusal(`the newest valid build is ${number}, not higher than the existing version ${newest.versionString}`);
    return { create: number, base: newest };
}

async function createVersion(asc, appId, versionString) {
    const json = await writeOrThrow(asc, 'POST', '/v1/appStoreVersions', {
        data: { type: 'appStoreVersions', attributes: { platform: 'IOS', versionString }, relationships: { app: { data: { type: 'apps', id: appId } } } },
    });
    return { id: json.data.id, versionString };
}

// ---------------------------------------------------------------- locales and placements

/** The version's localizations by locale; refuses when a listed locale has none, and reports the ones the list does not map. */
async function readLocalizations(asc, versionId, locales, log) {
    const rows = await listAllPages(asc, `/v1/appStoreVersions/${versionId}/appStoreVersionLocalizations?limit=${PAGE_SIZE}`);
    const byLocale = new Map(rows.map((row) => [row.attributes.locale, row.id]));
    const missing = Object.keys(locales).filter((locale) => !byLocale.has(locale));
    if (missing.length > 0) throw new Refusal(`the version has no localization for ${missing.join(', ')}`);
    const unmapped = [...byLocale.keys()].filter((locale) => !Object.hasOwn(locales, locale));
    if (unmapped.length > 0) log(`not in the file list, left alone: ${unmapped.join(', ')}`);
    return byLocale;
}

/** The locale's Duo placements in display order, as `{id, name, state, assetId, isPicture}`. */
async function readPlacements(asc, localizationId) {
    const query = `filter[placementGroup]=${GROUP}&include=image,video&sort=placementGroupPosition&limit=${PLACEMENT_PAGE_SIZE}`;
    const json = await getOrThrow(asc, `/v1/appStoreVersionLocalizations/${localizationId}/placements?${query}`);
    if (json.links?.next) throw new Error(`localization ${localizationId} has more than ${PLACEMENT_PAGE_SIZE} ${GROUP} placements; refusing to work from a cut list`);
    const names = new Map((json.included ?? []).map((asset) => [`${asset.type}:${asset.id}`, asset.attributes?.referenceName]));
    return (json.data ?? []).map((row) => {
        const asset = row.relationships?.image?.data ?? row.relationships?.video?.data;
        const isPicture = row.attributes?.placementType === Kind.Picture.placementType;
        const type = isPicture ? Kind.Picture.type : Kind.Preview.type;
        return { id: row.id, name: names.get(`${type}:${asset?.id}`) ?? null, state: row.attributes?.state, assetId: asset?.id, isPicture };
    });
}

/** Pure: what is on the locale already and must not be there. Nothing is ever deleted, so each of these needs a person. */
function placementProblems(locale, placements, wanted) {
    const names = wanted.map((asset) => asset.name);
    const label = (p) => `${locale} placement ${p.id} (${p.name ?? `asset ${p.assetId}`})`;
    return placements.flatMap((placement, index) => {
        if (!names.includes(placement.name)) return [`${label(placement)} is not from this file list`];
        if (PLACEMENT_FAILED.test(placement.state)) return [`${label(placement)} is ${placement.state}`];
        if (placements.findIndex((p) => p.name === placement.name) !== index) return [`${label(placement)} is there twice`];
        return [];
    });
}

/** One entry per listed locale: its localization, the files it should show and what it shows now. */
async function readSurfaces(asc, localizations, list, assets, isNew) {
    const surfaces = [];
    for (const [locale, lang] of Object.entries(list.locales)) {
        const localizationId = localizations.get(locale);
        const placements = isNew ? [] : await readPlacements(asc, localizationId);
        surfaces.push({ locale, localizationId, wanted: assets.get(lang), placements });
    }
    const problems = surfaces.flatMap((s) => placementProblems(s.locale, s.placements, s.wanted));
    if (problems.length > 0) throw new Refusal(problems.join('; '));
    return surfaces;
}

const missingAssets = ({ wanted, placements }) => wanted.filter((asset) => !placements.some((p) => p.name === asset.name));
const pictureNames = (assets) => assets.filter((asset) => asset.kind === Kind.Picture).map((asset) => asset.name);
const shownPictures = (placements) => placements.filter((p) => p.isPicture).map((p) => p.name);
const sameOrder = (a, b) => a.length === b.length && a.every((name, i) => name === b[i]);

// ---------------------------------------------------------------- the asset library

async function readLibrary(asc, appId) {
    const { data } = await getOrThrow(asc, `/v1/apps/${appId}/assetLibrary`);
    const images = await listAllPages(asc, `/v1/appAssetLibraries/${data.id}/images?limit=${PAGE_SIZE}`);
    const videos = await listAllPages(asc, `/v1/appAssetLibraries/${data.id}/videos?limit=${PAGE_SIZE}`);
    return { id: data.id, rows: [...images, ...videos] };
}

const isStale = (state) => !state || state === AssetState.AwaitingUpload || state === AssetState.Failed;
const isProcessed = (state) => !isStale(state) && state !== AssetState.UploadComplete;

/** Pure: which library file stands for each asset. A processed one wins over one still processing; an unfinished or failed one is never reused. */
export function matchLibrary(assets, rows) {
    const matches = assets.map((asset) => {
        const same = rows.filter((row) => row.type === asset.kind.type && row.attributes?.referenceName === asset.name);
        const usable = same.find((row) => isProcessed(row.attributes.state)) ?? same.find((row) => !isStale(row.attributes.state));
        return { asset, id: usable?.id ?? null, processed: isProcessed(usable?.attributes.state), stale: same.filter((row) => isStale(row.attributes.state)) };
    });
    return {
        ids: new Map(matches.filter((m) => m.id).map((m) => [m.asset.name, m.id])),
        processing: matches.filter((m) => m.id && !m.processed).map((m) => m.asset),
        toUpload: matches.filter((m) => !m.id).map((m) => m.asset),
        stale: matches.flatMap((m) => m.stale.map((row) => ({ name: m.asset.name, id: row.id, state: row.attributes.state }))),
    };
}

/** Sends one part. An error never carries the URL, which is signed. */
async function uploadPart(operation, bytes, fetchImpl) {
    let response;
    try {
        response = await fetchImpl(operation.url, {
            method: operation.method,
            headers: Object.fromEntries((operation.requestHeaders ?? []).map(({ name, value }) => [name, value])),
            body: bytes.subarray(operation.offset, operation.offset + operation.length),
            signal: AbortSignal.timeout(UPLOAD_TIMEOUT_MS),
        });
    } catch (error) {
        throw new Error(`the part at ${operation.offset} was not sent (${error.name})`);
    }
    if (!response.ok) throw Object.assign(new Error(`the part at ${operation.offset} was refused (${response.status})`), { status: response.status });
}

/** Sends the byte ranges Apple asked for, each with its own headers. The same bytes to the same place are safe to repeat. */
export async function uploadParts(operations, bytes, { fetchImpl = fetch, sleep = pause } = {}) {
    for (const operation of operations) {
        for (let attempt = 1; ; attempt++) {
            try {
                await uploadPart(operation, bytes, fetchImpl);
                break;
            } catch (error) {
                if (attempt >= UPLOAD_ATTEMPTS || !isTransient(error)) throw error;
                await sleep(POLL_DELAY_MS);
            }
        }
    }
}

const pause = (milliseconds) => new Promise((resolve) => setTimeout(resolve, milliseconds));

/** Reserves the file in the library, sends its bytes and commits it. Returns the library id. */
async function uploadAsset({ asc, files, upload, sleep }, libraryId, asset) {
    const { type, attributes } = asset.kind;
    const bytes = readAsset(files, asset);
    const { data } = await writeOrThrow(asc, 'POST', `/v1/${type}`, {
        data: {
            type,
            attributes: { category: CATEGORY, fileName: asset.fileName, fileSize: asset.bytes, referenceName: asset.name, ...attributes },
            relationships: { assetLibrary: { data: { type: 'appAssetLibraries', id: libraryId } } },
        },
    });
    const operations = data.attributes?.uploadOperations ?? [];
    if (operations.length === 0) throw new Error(`${asset.name}: Apple gave no upload address (${data.id})`);
    try {
        await upload(operations, bytes, { sleep });
    } catch (error) {
        throw new Error(`${asset.name} (${data.id}): ${error.message}`);
    }
    await writeOrThrow(asc, 'PATCH', `/v1/${type}/${data.id}`, { data: { type, id: data.id, attributes: { uploaded: true } } });
    return data.id;
}

async function waitProcessed({ asc, sleep }, asset, id) {
    for (let poll = 1; ; poll++) {
        const { data } = await getOrThrow(asc, `/v1/${asset.kind.type}/${id}`);
        const state = data.attributes?.state;
        if (state === AssetState.Failed) throw new Error(`${asset.name} (${id}): Apple could not process the file (${state})`);
        if (isProcessed(state)) return;
        if (poll >= PROCESSING_POLLS) throw new Error(`${asset.name} (${id}) is still ${state}; run the script again later, it goes on from here`);
        await sleep(POLL_DELAY_MS);
    }
}

/** Uploads what the library lacks, then waits until every file that was not ready is. */
async function fillLibrary(context, libraryId, library) {
    for (const [index, asset] of library.toUpload.entries()) {
        const id = await uploadAsset(context, libraryId, asset);
        library.ids.set(asset.name, id);
        context.log(`uploaded ${index + 1}/${library.toUpload.length}: ${asset.name} ${id}`);
    }
    for (const asset of [...library.processing, ...library.toUpload]) await waitProcessed(context, asset, library.ids.get(asset.name));
}

// ---------------------------------------------------------------- placing and reading back

async function placeAsset(asc, localizationId, asset, assetId) {
    const { type, relationship, placementType } = asset.kind;
    const json = await writeOrThrow(asc, 'POST', '/v1/appAssetLibraryPlacements', {
        data: {
            type: 'appAssetLibraryPlacements',
            attributes: { placementType, placementGroup: GROUP },
            relationships: {
                [relationship]: { data: { type, id: assetId } },
                appStoreVersionLocalization: { data: { type: 'appStoreVersionLocalizations', id: localizationId } },
            },
        },
    });
    return json.data.id;
}

async function orderPictures(asc, localizationId, placementIds) {
    await writeOrThrow(asc, 'POST', '/v1/appAssetLibraryPlacementOrderingRequests', {
        data: {
            type: 'appAssetLibraryPlacementOrderingRequests',
            attributes: { placementGroup: GROUP },
            relationships: {
                orderedPlacements: { data: placementIds.map((id) => ({ type: 'appAssetLibraryPlacements', id })) },
                appStoreVersionLocalization: { data: { type: 'appStoreVersionLocalizations', id: localizationId } },
            },
        },
    });
}

/** Places what the locale lacks, then orders its pictures unless Apple already shows them in order. */
async function fillLocale({ asc, log }, surface, ids) {
    const { locale, localizationId, wanted, placements } = surface;
    const missing = missingAssets(surface);
    const placementIds = new Map(placements.map((p) => [p.name, p.id]));
    for (const asset of missing) placementIds.set(asset.name, await placeAsset(asc, localizationId, asset, ids.get(asset.name)));
    const shown = missing.length > 0 ? await readPlacements(asc, localizationId) : placements;
    const order = pictureNames(wanted);
    const ordered = sameOrder(shownPictures(shown), order);
    if (!ordered) await orderPictures(asc, localizationId, order.map((name) => placementIds.get(name)));
    log(`${locale}: placed ${missing.length}, ${ordered ? 'order already right' : 'order sent'}`);
}

/** Pure: what a read-back of one locale shows that differs from the file list. */
function readBackProblems(placements, wanted) {
    const order = pictureNames(wanted);
    const pictures = shownPictures(placements);
    const previews = placements.filter((p) => !p.isPicture).map((p) => p.name);
    const expected = wanted.filter((asset) => asset.kind === Kind.Preview).map((asset) => asset.name);
    return [
        ...(sameOrder(pictures, order) ? [] : [`pictures are [${pictures.join(', ')}], expected [${order.join(', ')}]`]),
        ...(sameOrder(previews, expected) ? [] : [`previews are [${previews.join(', ')}], expected [${expected.join(', ')}]`]),
        ...placements.filter((p) => PLACEMENT_FAILED.test(p.state) || p.state === PLACEMENT_PROCESSING).map((p) => `placement ${p.id} (${p.name}) is ${p.state}`),
    ];
}

/** Reads one locale until it matches, a placement failed or the limit is reached. Returns its problems. */
async function readBack({ asc, sleep, log }, { locale, localizationId, wanted }) {
    for (let poll = 1; ; poll++) {
        const placements = await readPlacements(asc, localizationId);
        const problems = readBackProblems(placements, wanted);
        const limit = placements.some((p) => p.state === PLACEMENT_PROCESSING) ? PROCESSING_POLLS : MISMATCH_POLLS;
        if (problems.length === 0 || poll >= limit || placements.some((p) => PLACEMENT_FAILED.test(p.state))) {
            log(`${locale}: ${problems.length === 0 ? 'ok' : 'MISMATCH'}, localization ${localizationId}`);
            for (const p of placements) log(`  ${p.name} asset ${p.assetId} placement ${p.id} ${p.state}`);
            return problems.map((problem) => `${locale}: ${problem}`);
        }
        await sleep(POLL_DELAY_MS);
    }
}

// ---------------------------------------------------------------- the run

function printLiveState(log, versions, submissions, builds) {
    const build = pickNewestBuild(builds);
    log(`versions: ${versions.filter((v) => v.state !== 'REPLACED_WITH_NEW_VERSION').map((v) => `${v.versionString} ${v.state}`).join(', ') || 'none'}`);
    log(`review submissions: ${submissions.filter((s) => s.state !== 'COMPLETE').map((s) => `${s.id} ${s.state}`).join(', ') || 'none open'}`);
    log(`newest valid build: ${build ? `${build.marketingVersion} (${build.buildNumber})` : 'none'}`);
}

function printPlan(log, library, surfaces) {
    for (const { name, id, state } of library.stale) log(`stale, not reused: ${name} ${id} ${state}`);
    log(`library: ${library.ids.size} already there (${library.processing.length} still processing), ${library.toUpload.length} to upload`);
    for (const asset of library.toUpload) log(`  upload ${asset.name} (${asset.fileName}, ${asset.bytes} bytes)`);
    for (const surface of surfaces) {
        const missing = missingAssets(surface);
        const inOrder = sameOrder(shownPictures(surface.placements), pictureNames(surface.wanted));
        const order = missing.length > 0 ? 'set after placing' : inOrder ? 'already right' : 'to be set';
        log(`${surface.locale}: ${surface.placements.length} placed, ${missing.length} to place, picture order ${order}`);
        for (const asset of missing) log(`  place ${asset.name}`);
    }
}

/** The live state, checked and compared with the file list. Creates the version only when `apply` is set; everything else is reading. */
async function prepare({ asc, appId, list, assets, apply, log }) {
    const versions = await listVersions(asc, appId);
    const submissions = await listStoreSubmissions(asc, appId);
    const builds = await listBuilds(asc, appId);
    printLiveState(log, versions, submissions, builds);
    const { version, create, base } = chooseVersion(versions, builds);
    // A new version copies the localizations of the newest one, so a locale missing there is refused before anything is created.
    const baseLocalizations = base ? await readLocalizations(asc, base.id, list.locales, log) : new Map();
    const target = version ?? (apply ? await createVersion(asc, appId, create) : null);
    log(target ? `version ${target.versionString} ${target.id}${create ? ' (created)' : ''}` : `version ${create} would be created`);
    const localizations = target ? await readLocalizations(asc, target.id, list.locales, log) : baseLocalizations;
    const surfaces = await readSurfaces(asc, localizations, list, assets, !target);
    const { id: libraryId, rows } = await readLibrary(asc, appId);
    const library = matchLibrary([...assets.values()].flat(), rows);
    printPlan(log, library, surfaces);
    return { target, surfaces, libraryId, library };
}

async function push(context, { target, surfaces, libraryId, library }) {
    await fillLibrary(context, libraryId, library);
    for (const surface of surfaces) await fillLocale(context, surface, library.ids);
    const problems = [];
    for (const surface of surfaces) problems.push(...await readBack(context, surface));
    for (const problem of problems) context.log(`problem: ${problem}`);
    context.log(`version ${target.versionString} ${target.id}: ${problems.length === 0 ? `${surfaces.length} locales read back ok, nothing submitted for review` : `${problems.length} problem(s)`}`);
    return problems.length === 0 ? 0 : 1;
}

/** The whole run; returns the exit code. A dry run gets a client that can only read. */
export async function run({ asc, list, files, apply, upload = uploadParts, sleep = pause, log = console.log, appId = APPS.dino.id }) {
    const assets = assetsByLanguage(list);
    const problems = localProblems(files, [...assets.values()].flat());
    if (problems.length > 0) {
        for (const problem of problems) log(problem);
        log(`refused: ${problems.length} local file problem(s)`);
        return 1;
    }
    const context = { asc: apply ? asc : { get: asc.get }, appId, list, assets, files, apply, upload, sleep, log };
    try {
        const plan = await prepare(context);
        if (apply) return await push(context, plan);
        log('ready to apply');
        return 0;
    } catch (error) {
        if (!(error instanceof Refusal)) throw error;
        log(`refused: ${error.message}`);
        return apply ? 1 : 0;
    }
}

function clientFromSecrets() {
    const env = readEnvFile(process.env.SECRETS_ROOT ?? DEFAULT_SECRETS_ROOT, APPLE_SECRETS);
    const privateKeyPem = Buffer.from(env.ASC_API_KEY_P8_BASE64 ?? '', 'base64').toString('utf8');
    return createAscClient({ token: () => ascToken({ keyId: env.ASC_API_KEY_ID, issuerId: env.ASC_API_ISSUER_ID, privateKeyPem, nowSeconds: Math.floor(Date.now() / 1000) }) });
}

async function main() {
    const list = JSON.parse(readFileSync(LIST_FILE, 'utf8'));
    const options = parseArgs(process.argv.slice(2), list);
    process.exitCode = await run({ asc: clientFromSecrets(), list, files: createFileReader(options), apply: options.apply });
}

if (isEntryPoint(import.meta.url)) {
    main().catch((error) => {
        console.error(`asc-duo-media: ${error.message}`);
        process.exitCode = 1;
    });
}
