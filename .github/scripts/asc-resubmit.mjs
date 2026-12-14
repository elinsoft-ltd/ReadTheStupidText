#!/usr/bin/env node
/**
 * Sends a rejected App Store submission back to review, and places a creative asset on a version's localisations (Slice 640 item 64).
 * Keys come from the secrets store the way store-products-local.mjs reads them; no value is printed.
 * Never import store-products*.mjs here, and keep the write methods literal: the store-publish guard reads this file and
 * its imports to tell which store a command writes to.
 *
 * Usage (without --apply both only read and print the plan):
 *   node .github/scripts/asc-resubmit.mjs resubmit --app dino [--apply]
 *   node .github/scripts/asc-resubmit.mjs place --app dino --type PRODUCT_PAGE_HEADER_ASSET --image <asset id> [--locale en-US] [--group DEFAULT_PROFILE] [--apply]
 *
 * resubmit: in the app's UNRESOLVED_ISSUES submission, PATCH each REJECTED item `resolved: true`, then PATCH the submission
 * `submitted: true`. That submission refuses new items (409), so new subscription versions go in a second submission.
 * place: one image per placement type per localisation, so the old placement is deleted first and put back if the new one is refused.
 */

import { fileURLToPath } from 'node:url';

import { APPS, EDITABLE_VERSION_STATES, ascToken, createAscClient, listAllPages, writeOrThrow } from './ios-review-cadence.mjs';
import { APPLE_SECRETS, DEFAULT_SECRETS_ROOT, readEnvFile } from './store-env.mjs';

const UNRESOLVED = 'UNRESOLVED_ISSUES';
const REJECTED = 'REJECTED';
const PAGE_SIZE = 200;
const IMAGE_TYPE = 'appAssetLibraryImages';
const PLACEMENTS = 'appAssetLibraryPlacements';
const DEFAULT_GROUP = 'DEFAULT_PROFILE';
const SECOND_SUBMISSION = 'New items (subscriptions) cannot join this submission (409). Send them in a second one: node .github/scripts/store-products-local.mjs --apply --submit --store apple';
const USAGE = 'Usage: asc-resubmit.mjs resubmit --app <dino|rtst> [--apply] | place --app <dino|rtst> --type <placement type> --image <asset id> [--locale <locale>] [--group <group>] [--apply]';
const VALUE_FLAGS = { '--app': 'app', '--type': 'type', '--image': 'image', '--locale': 'locale', '--group': 'group' };

/** Pure: the mode and its options; anything unknown or missing is an error, so a typo never writes. */
export function parseArgs(argv) {
    const [mode, ...rest] = argv;
    const options = { mode, apply: false, locale: null, group: DEFAULT_GROUP };
    for (let i = 0; i < rest.length; i++) {
        if (rest[i] === '--apply') options.apply = true;
        else if (VALUE_FLAGS[rest[i]] && rest[i + 1] && !rest[i + 1].startsWith('--')) options[VALUE_FLAGS[rest[i]]] = rest[++i];
        else throw new Error(`Unknown or incomplete argument "${rest[i]}". ${USAGE}`);
    }
    if (!['resubmit', 'place'].includes(mode) || !APPS[options.app]) throw new Error(USAGE);
    if (mode === 'place' && !(options.type && options.image)) throw new Error(`place needs --type and --image. ${USAGE}`);
    return options;
}

const submissionsPath = (appId) => `/v1/reviewSubmissions?filter[app]=${appId}&filter[state]=${UNRESOLVED}&filter[platform]=IOS&limit=${PAGE_SIZE}`;

/** Resolves the rejected items of the one unresolved submission and submits it again. */
export async function resubmit(asc, appId, { apply, log = console.log }) {
    const submissions = await listAllPages(asc, submissionsPath(appId));
    if (submissions.length !== 1) throw new Error(`expected one ${UNRESOLVED} review submission, found ${submissions.length}: nothing to resubmit`);
    const [{ id }] = submissions;
    const items = await listAllPages(asc, `/v1/reviewSubmissions/${id}/items?limit=${PAGE_SIZE}`);
    const rejected = items.filter((item) => item.attributes?.state === REJECTED);
    log(`submission ${id}: ${items.length} item(s), ${rejected.length} rejected${apply ? '' : ' (dry run, add --apply)'}`);
    if (apply) {
        for (const item of rejected) await resolveItem(asc, item.id, log);
        await writeOrThrow(asc, 'PATCH', `/v1/reviewSubmissions/${id}`, { data: { type: 'reviewSubmissions', id, attributes: { submitted: true } } });
        log(`submission ${id}: submitted`);
    }
    log(SECOND_SUBMISSION);
    return { id, rejected: rejected.map((item) => item.id) };
}

async function resolveItem(asc, id, log) {
    await writeOrThrow(asc, 'PATCH', `/v1/reviewSubmissionItems/${id}`, { data: { type: 'reviewSubmissionItems', id, attributes: { resolved: true } } });
    log(`item ${id}: resolved`);
}

/** The localisations of the app's one editable iOS version (all, or the one asked for). */
async function editableLocalisations(asc, appId, locale) {
    const versions = await listAllPages(asc, `/v1/apps/${appId}/appStoreVersions?filter[platform]=IOS&limit=${PAGE_SIZE}`);
    const editable = versions.filter((v) => EDITABLE_VERSION_STATES.includes(v.attributes?.appStoreState));
    if (editable.length !== 1) throw new Error(`expected one editable iOS version, found ${editable.length}`);
    const all = await listAllPages(asc, `/v1/appStoreVersions/${editable[0].id}/appStoreVersionLocalizations?limit=${PAGE_SIZE}`);
    const chosen = locale === null ? all : all.filter((l) => l.attributes.locale === locale);
    if (chosen.length === 0) throw new Error(`the version has no localisation ${locale}`);
    return chosen;
}

const placementBody = ({ type, group, image }, localisationId) => ({
    data: {
        type: PLACEMENTS,
        attributes: { placementType: type, placementGroup: group },
        relationships: {
            image: { data: { type: IMAGE_TYPE, id: image } },
            appStoreVersionLocalization: { data: { type: 'appStoreVersionLocalizations', id: localisationId } },
        },
    },
});

const imageOf = (placement) => placement.relationships?.image?.data?.id;

/** Puts `image` on one localisation, replacing what that type and group held; the old image goes back if Apple refuses the new one. */
async function placeOne(asc, localisation, options, log) {
    const locale = localisation.attributes.locale;
    const held = await listAllPages(asc, `/v1/appStoreVersionLocalizations/${localisation.id}/placements?include=image&limit=${PAGE_SIZE}`);
    const old = held.filter((p) => p.attributes.placementType === options.type && p.attributes.placementGroup === options.group);
    if (old.some((p) => imageOf(p) === options.image)) return log(`${locale}: already placed`);
    // Only one can be put back, so a type that holds several images is refused before anything is deleted.
    if (old.length > 1) throw new Error(`${locale}: ${options.type} holds ${old.length} images (${old.map(imageOf).join(',')}); place replaces a single one only, nothing was changed`);
    if (!options.apply) return log(`${locale}: would replace ${old.map(imageOf).join(',') || 'nothing'} (dry run, add --apply)`);
    for (const placement of old) await writeOrThrow(asc, 'DELETE', `/v1/${PLACEMENTS}/${placement.id}`);
    try {
        await writeOrThrow(asc, 'POST', `/v1/${PLACEMENTS}`, placementBody(options, localisation.id));
    } catch (error) {
        const previous = old.map(imageOf).find(Boolean);
        if (!previous) throw new Error(`${locale}: ${error.message}`);
        await restore(asc, { ...options, image: previous }, localisation, error);
        throw new Error(`${locale}: ${error.message} (the old image was put back)`);
    }
    return log(`${locale}: placed`);
}

/** Puts the old image back; when that fails too, the error names the localisation, both failures and the old image id. */
async function restore(asc, options, localisation, cause) {
    try {
        await writeOrThrow(asc, 'POST', `/v1/${PLACEMENTS}`, placementBody(options, localisation.id));
    } catch (error) {
        const locale = localisation.attributes.locale;
        throw new Error(`${locale}: ${cause.message}; putting the old image ${options.image} back also failed: ${error.message}. Check this localisation: it may have no ${options.type} image`);
    }
}

export async function place(asc, appId, options, log = console.log) {
    for (const localisation of await editableLocalisations(asc, appId, options.locale)) await placeOne(asc, localisation, options, log);
}

function clientFromSecrets() {
    const env = readEnvFile(process.env.SECRETS_ROOT ?? DEFAULT_SECRETS_ROOT, APPLE_SECRETS);
    const privateKeyPem = Buffer.from(env.ASC_API_KEY_P8_BASE64 ?? '', 'base64').toString('utf8');
    return createAscClient({ token: () => ascToken({ keyId: env.ASC_API_KEY_ID, issuerId: env.ASC_API_ISSUER_ID, privateKeyPem, nowSeconds: Math.floor(Date.now() / 1000) }) });
}

async function main() {
    const options = parseArgs(process.argv.slice(2));
    const asc = clientFromSecrets();
    const appId = APPS[options.app].id;
    if (options.mode === 'resubmit') await resubmit(asc, appId, options);
    else await place(asc, appId, options);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    main().catch((error) => {
        console.error(`asc-resubmit: ${error.message}`);
        process.exitCode = 1;
    });
}
