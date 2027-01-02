#!/usr/bin/env node
/**
 * Puts Dino Reader's App Store listing (name, subtitle, keywords, promotional text, description, what's new and the captioned
 * iPhone 6.9 and iPad 13 screenshots) in every listed locale on the App Store version that is being prepared (Slice 732 item 4).
 * The texts are docs/store-listings/dino/<language>.md, the pictures are git blobs of the marketing repo at the commit named in
 * asc-listing.json. Without --apply it only reads and prints the plan. With --apply it writes and reads everything back.
 * It never submits for review, cancels a review or deletes a version; the only thing it deletes is a screenshot it replaces.
 * Keys come from the secrets store the way asc-resubmit.mjs reads them; no key, token or upload URL is printed.
 * Never import store-products*.mjs here, and keep the write methods literal: the store-publish guard reads this file and
 * its imports to tell which store a command writes to.
 *
 * Usage: node .github/scripts/asc-listing.mjs [--apply] [--marketing <dir>]
 */

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { chooseVersion, uploadParts } from './asc-duo-media.mjs';
import {
    APPS, EDITABLE_VERSION_STATES, ascToken, createAscClient, getOrThrow, isStoreReviewBusy, listAllPages, listBuilds, listStoreSubmissions,
    listVersions, writeOrThrow,
} from './ios-review-cadence.mjs';
import { APPLE_SECRETS, DEFAULT_SECRETS_ROOT, readEnvFile } from './store-env.mjs';

const LIST_FILE = new URL('./asc-listing.json', import.meta.url);
const REPO_ROOT = new URL('../../', import.meta.url);
const USAGE = 'Usage: asc-listing.mjs [--apply] [--marketing <dir>]';
const PAGE_SIZE = 200;
const SET_PAGE_SIZE = 50;
const POLL_DELAY_MS = 15_000;
const PROCESSING_POLLS = 40;
const MISMATCH_POLLS = 4;
const HTTP_CONFLICT = 409;
const GIT_MAX_BYTES = 64 * 1024 * 1024;
const PNG_MAGIC = Buffer.from([0x89, 0x50, 0x4e, 0x47]);
const ENGLISH = 'en';
const NEW_LANGUAGES_RELEASE = 'the new-languages release';
const DONE = 'COMPLETE';
const FAILED = 'FAILED';
const BASE_LOCALE = 'en-US';
const PLATFORM = 'IOS';
const RELEASE_TYPE = 'AFTER_APPROVAL';
/** Apple's limits: characters for the texts, bytes for the keywords. */
const LIMITS = { name: 30, subtitle: 30, promotionalText: 170, description: 4000, whatsNew: 4000 };
const KEYWORD_BYTES = 100;
const FIELD_LABELS = {
    name: ['Name', 'Title'],
    subtitle: ['Subtitle', 'App Store subtitle'],
    keywords: ['Keywords', 'App Store keywords'],
    promotionalText: ['Promotional text', 'App Store promotional text'],
};
const INFO_FIELDS = ['name', 'subtitle'];
const VERSION_FIELDS = ['description', 'keywords', 'promotionalText', 'whatsNew'];

/** A state of App Store Connect in which nothing may be written. A dry run reports it and succeeds; --apply fails. */
class Refusal extends Error {}

/** Duo's chooseVersion throws its own, unexported Refusal. */
const isRefusal = (error) => error instanceof Refusal || error?.constructor?.name === 'Refusal';

/** Pure: the options; anything unknown or incomplete is an error, so a typo never writes. */
export function parseArgs(argv, defaults = {}) {
    const options = { apply: false, marketing: defaults.marketing };
    for (let i = 0; i < argv.length; i++) {
        if (argv[i] === '--apply') options.apply = true;
        else if (argv[i] === '--marketing' && argv[i + 1] && !argv[i + 1].startsWith('--')) options.marketing = argv[++i];
        else throw new Error(`Unknown or incomplete argument "${argv[i]}". ${USAGE}`);
    }
    return options;
}

// ---------------------------------------------------------------- the listing texts

const characters = (text) => [...text].length;
const normalise = (text) => (text ?? '').replace(/\r\n/g, '\n').trim();

/** Pure: the file's `## ` sections; the lines before the first heading are the section with the heading `''`. */
function splitSections(markdown) {
    const sections = [{ heading: '', lines: [] }];
    for (const line of markdown.split(/\r?\n/)) {
        if (line.startsWith('## ')) sections.push({ heading: line.slice(3), lines: [] });
        else sections.at(-1).lines.push(line);
    }
    return sections;
}

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/** Pure: `Label (note): value`, with the value on the same line or, when that is empty, on the next non-empty one. */
function labelledValue(lines, labels) {
    const pattern = new RegExp(`^(?:${labels.map(escapeRegExp).join('|')})\\s*\\([^)]*\\)\\s*:\\s*(.*)$`);
    const index = lines.findIndex((line) => pattern.test(line));
    if (index < 0) return null;
    const inline = lines[index].match(pattern)[1].trim();
    return inline || lines.slice(index + 1).find((line) => line.trim() !== '')?.trim() || null;
}

const dropFirstParagraph = (lines) => {
    const start = lines.findIndex((line) => line.trim() !== '');
    if (start < 0) return [];
    const end = lines.findIndex((line, i) => i > start && line.trim() === '');
    return end < 0 ? [] : lines.slice(end);
};

const joinText = (lines) => lines.join('\n').trim() || null;

/** Pure: the description of the layout where a `Description (` line is followed by the text, up to a `(Basis:` line when there is one. */
function describedAfterLabel(lines) {
    const start = lines.findIndex((line) => line.startsWith('Description ('));
    if (start < 0) return null;
    const rest = lines.slice(start + 1);
    const end = rest.findIndex((line) => line.startsWith('(Basis:'));
    return joinText(end < 0 ? rest : rest.slice(0, end));
}

const findSection = (sections, test) => sections.find((section) => test(section.heading));

/** Pure: which of the three layouts a listing file uses, and the sections and lines its fields are read from. */
function listingSource(lang, sections) {
    if (lang === ENGLISH) {
        const lines = sections.filter((s) => /^[12]\./.test(s.heading)).flatMap((s) => s.lines);
        return { fieldLines: lines, description: describedAfterLabel(lines) };
    }
    const store = findSection(sections, (heading) => heading === 'App Store (iOS)');
    if (store) return { fieldLines: store.lines, description: describedAfterLabel(store.lines) };
    const described = findSection(sections, (heading) => heading.startsWith('App Store description'));
    return { fieldLines: sections[0].lines, description: described ? joinText(dropFirstParagraph(described.lines)) : null };
}

function whatsNewOf(sections) {
    const section = findSection(sections, (heading) => heading.startsWith("What's new (App Store, Play") && heading.includes(NEW_LANGUAGES_RELEASE));
    return section ? joinText(dropFirstParagraph(section.lines)) : null;
}

/** Pure: every field of one listing file, `null` for a field it does not have. */
export function parseListing(lang, markdown) {
    const sections = splitSections(markdown);
    const { fieldLines, description } = listingSource(lang, sections);
    const field = (name) => labelledValue(fieldLines, FIELD_LABELS[name]);
    return {
        name: field('name'),
        subtitle: field('subtitle'),
        keywords: field('keywords'),
        promotionalText: field('promotionalText'),
        description,
        whatsNew: whatsNewOf(sections),
    };
}

/** Pure: what keeps the fields from being sent, named by file and field. */
export function listingProblems(file, fields) {
    const missing = Object.entries(fields).filter(([, value]) => !value).map(([name]) => `${file}: ${name} is missing`);
    const over = Object.entries(LIMITS)
        .filter(([name]) => fields[name] && characters(fields[name]) > LIMITS[name])
        .map(([name]) => `${file}: ${name} has ${characters(fields[name])} characters, the limit is ${LIMITS[name]}`);
    const bytes = fields.keywords ? Buffer.byteLength(fields.keywords, 'utf8') : 0;
    return [...missing, ...over, ...(bytes > KEYWORD_BYTES ? [`${file}: keywords are ${bytes} bytes, the limit is ${KEYWORD_BYTES}`] : [])];
}

const listingFile = (lang) => (lang === ENGLISH ? 'appstore.md' : `${lang}.md`);

/** The texts of every language the list maps, read from `dir`; the problems stop the run before any write. */
export function loadListings(dir, list) {
    const texts = new Map();
    const problems = [];
    for (const lang of new Set(Object.values(list.locales))) {
        const file = listingFile(lang);
        let markdown;
        try {
            markdown = readFileSync(join(dir, file), 'utf8');
        } catch {
            problems.push(`${file}: the listing file is missing`);
            continue;
        }
        const fields = parseListing(lang, markdown);
        problems.push(...listingProblems(file, fields));
        texts.set(lang, fields);
    }
    return { texts, problems };
}

// ---------------------------------------------------------------- the pictures

/** Pure: the file of each key, in store order. `names` are the files of one language's folder. */
export function pickShots(names, keys, label) {
    return keys.map((key) => {
        const pattern = new RegExp(`-\\d+-${escapeRegExp(key)}\\.png$`);
        const found = names.filter((name) => pattern.test(name));
        if (found.length !== 1) throw new Error(`${label}: ${found.length} files for "${key}", expected one`);
        return { key, name: found[0] };
    });
}

/** Reads the marketing repo at one commit, through git. */
export function createGitFiles({ marketing, commit }) {
    const git = (args) => execFileSync('git', ['-C', marketing, ...args], { maxBuffer: GIT_MAX_BYTES, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] });
    return {
        verify: () => git(['cat-file', '-e', `${commit}^{commit}`]),
        list: (folder) => git(['ls-tree', '--name-only', commit, `${folder}/`]).toString('utf8').split('\n').filter(Boolean).map((path) => path.split('/').at(-1)),
        read: (path) => git(['cat-file', 'blob', `${commit}:${path}`]),
    };
}

function describeShot(files, folder, { key, name }) {
    const path = `${folder}/${name}`;
    const bytes = files.read(path);
    if (bytes.length === 0 || !bytes.subarray(0, PNG_MAGIC.length).equals(PNG_MAGIC)) throw new Error(`${path}: not a PNG file`);
    return { key, fileName: name, path, size: bytes.length, md5: createHash('md5').update(bytes).digest('hex') };
}

/** Reads every wanted picture once, before any write: language -> display type -> the 7 files with size and MD5. A wrong count is an error. */
export function describeAllShots(files, list, languages) {
    try {
        files.verify?.();
    } catch {
        throw new Error(`the marketing repo has no commit ${list.commit}; fetch it first`);
    }
    const shots = new Map();
    for (const lang of languages) {
        const perDisplay = new Map();
        for (const display of list.displays) {
            const folder = `${list.pictureFolder}/${display.folder}/${lang}`;
            const picked = pickShots(files.list(folder), list.pictureKeys, `${folder} (${display.token})`);
            perDisplay.set(display.type, picked.map((entry) => describeShot(files, folder, entry)));
        }
        shots.set(lang, perDisplay);
    }
    return shots;
}

// ---------------------------------------------------------------- reading the store

const pause = (milliseconds) => new Promise((resolve) => setTimeout(resolve, milliseconds));
const attributesOf = (row, names) => Object.fromEntries(names.map((name) => [name, row.attributes?.[name] ?? null]));

async function readInfos(asc, appId) {
    const rows = await listAllPages(asc, `/v1/apps/${appId}/appInfos?limit=${PAGE_SIZE}`);
    return rows.map((row) => ({ id: row.id, state: row.attributes?.appStoreState ?? row.attributes?.state }));
}

/** Pure: the editable app info; refuses when there is none or more than one. With `lenient`, any app info serves as the reference. */
export function chooseAppInfo(infos, lenient = false) {
    const editable = infos.filter((info) => EDITABLE_VERSION_STATES.includes(info.state));
    if (editable.length === 1) return editable[0];
    if (lenient && infos.length > 0) return infos[0];
    throw new Refusal(editable.length === 0 ? 'the app has no editable app info' : `more than one editable app info: ${editable.map((i) => i.id).join(', ')}`);
}

async function readInfoLocalizations(asc, infoId) {
    const rows = await listAllPages(asc, `/v1/appInfos/${infoId}/appInfoLocalizations?limit=${PAGE_SIZE}`);
    return new Map(rows.map((row) => [row.attributes.locale, { id: row.id, ...attributesOf(row, INFO_FIELDS) }]));
}

async function readVersionLocalizations(asc, versionId) {
    const rows = await listAllPages(asc, `/v1/appStoreVersions/${versionId}/appStoreVersionLocalizations?limit=${PAGE_SIZE}`);
    const names = [...VERSION_FIELDS, 'supportUrl', 'marketingUrl'];
    return new Map(rows.map((row) => [row.attributes.locale, { id: row.id, ...attributesOf(row, names) }]));
}

/** The screenshots of one set in the order Apple shows them. */
async function readShots(asc, setId) {
    const rows = await listAllPages(asc, `/v1/appScreenshotSets/${setId}/appScreenshots?limit=${SET_PAGE_SIZE}`);
    return rows.map((row) => ({ id: row.id, checksum: row.attributes?.sourceFileChecksum ?? null, state: row.attributes?.assetDeliveryState?.state ?? null }));
}

async function readSets(asc, versionLocalizationId, displays) {
    if (!versionLocalizationId) return new Map();
    const rows = await listAllPages(asc, `/v1/appStoreVersionLocalizations/${versionLocalizationId}/appScreenshotSets?limit=${SET_PAGE_SIZE}`);
    const sets = new Map();
    for (const display of displays) {
        const row = rows.find((candidate) => candidate.attributes?.screenshotDisplayType === display.type);
        sets.set(display.type, row ? { id: row.id, shots: await readShots(asc, row.id) } : null);
    }
    return sets;
}

// ---------------------------------------------------------------- the plan

/** Pure: `create` when nothing is there, `update` with only the changed attributes, else `same`. */
export function diffFields(existing, wanted) {
    if (!existing) return { kind: 'create', attributes: wanted };
    const changed = Object.keys(wanted).filter((name) => normalise(existing[name]) !== normalise(wanted[name]));
    if (changed.length === 0) return { kind: 'same', id: existing.id };
    return { kind: 'update', id: existing.id, attributes: Object.fromEntries(changed.map((name) => [name, wanted[name]])) };
}

const sameList = (a, b) => a.length === b.length && a.every((item, i) => item === b[i]);

/** Pure: which existing screenshots stay, which go and which wanted files must be uploaded. */
export function planSet(existing, wanted) {
    const used = new Set();
    const add = [];
    for (const shot of wanted) {
        const found = existing.find((row) => !used.has(row.id) && row.state !== FAILED && row.checksum === shot.md5);
        if (found) used.add(found.id);
        else add.push(shot);
    }
    const remove = existing.filter((row) => !used.has(row.id));
    const settled = existing.every((row) => row.state === DONE);
    const inOrder = sameList(existing.map((row) => row.checksum), wanted.map((shot) => shot.md5));
    const same = remove.length === 0 && add.length === 0 && settled && inOrder;
    return { kind: same ? 'same' : 'change', remove, add };
}

function planDisplay(display, sets, wantedShots) {
    const set = sets.get(display.type) ?? null;
    return { display, setId: set?.id ?? null, wanted: wantedShots, ...planSet(set?.shots ?? [], wantedShots) };
}

/** Pure: the support and marketing URL a version row still needs: none once it has a description, else those it lacks. */
function missingUrls(row, english, list) {
    if (row?.description) return {};
    const urls = { supportUrl: english?.supportUrl || list.supportUrl, marketingUrl: english?.marketingUrl || list.marketingUrl };
    return Object.fromEntries(Object.entries(urls).filter(([name]) => !row?.[name]));
}

/** One entry per locale: what to write for its app info, its version texts and each of its screenshot sets. */
function planLocale({ locale, lang }, remote, list, texts, shots) {
    const text = texts.get(lang);
    const versionRow = remote.versionLocs.get(locale) ?? null;
    const urls = missingUrls(versionRow, remote.versionLocs.get(BASE_LOCALE), list);
    const version = diffFields(versionRow, { ...Object.fromEntries(VERSION_FIELDS.map((name) => [name, text[name]])), ...urls });
    return {
        locale,
        lang,
        info: diffFields(remote.infoLocs.get(locale) ?? null, Object.fromEntries(INFO_FIELDS.map((name) => [name, text[name]]))),
        version,
        sets: list.displays.map((display) => planDisplay(display, remote.setsByLocale.get(locale), shots.get(lang).get(display.type))),
    };
}

const planIsSame = (plan) => plan.info.kind === 'same' && plan.version.kind === 'same' && plan.sets.every((set) => set.kind === 'same');

async function readRemote(asc, { infoId, versionId, list }) {
    const infoLocs = await readInfoLocalizations(asc, infoId);
    const versionLocs = await readVersionLocalizations(asc, versionId);
    const setsByLocale = new Map();
    for (const locale of Object.keys(list.locales)) setsByLocale.set(locale, await readSets(asc, versionLocs.get(locale)?.id, list.displays));
    return { infoLocs, versionLocs, setsByLocale };
}

function planAll(remote, list, texts, shots) {
    return Object.entries(list.locales).map(([locale, lang]) => planLocale({ locale, lang }, remote, list, texts, shots));
}

// ---------------------------------------------------------------- the version

async function createVersion(asc, appId, versionString) {
    const json = await writeOrThrow(asc, 'POST', '/v1/appStoreVersions', {
        data: {
            type: 'appStoreVersions',
            attributes: { platform: PLATFORM, versionString, releaseType: RELEASE_TYPE },
            relationships: { app: { data: { type: 'apps', id: appId } } },
        },
    });
    return { id: json.data.id, versionString };
}

/** The version to write to (created when none is editable and `apply` is set) and the version and app info to read from. */
async function chooseTarget({ asc, appId, apply, log }) {
    const versions = await listVersions(asc, appId);
    const submissions = await listStoreSubmissions(asc, appId);
    const builds = await listBuilds(asc, appId);
    log(`versions: ${versions.filter((v) => v.state !== 'REPLACED_WITH_NEW_VERSION').map((v) => `${v.versionString} ${v.state}`).join(', ') || 'none'}`);
    log(`review submissions: ${submissions.filter((s) => s.state !== 'COMPLETE').map((s) => `${s.id} ${s.state}`).join(', ') || 'none open'}`);
    if (isStoreReviewBusy(submissions)) throw new Refusal('a review is open; nothing is written while it runs');
    let choice;
    try {
        choice = chooseVersion(versions, builds);
    } catch (error) {
        throw isRefusal(error) ? new Refusal(error.message) : error;
    }
    const target = choice.version ?? (apply ? await createVersion(asc, appId, choice.create) : null);
    log(target ? `version ${target.versionString} ${target.id}${choice.create ? ' (created)' : ''}` : `version ${choice.create} would be created (release type after approval)`);
    return { target, reference: target ?? choice.base };
}

/** A new version makes its editable app info a moment later, so a missing one is read again a few times. */
async function readEditableInfo(asc, appId, sleep, lenient) {
    for (let attempt = 1; ; attempt++) {
        try {
            return chooseAppInfo(await readInfos(asc, appId), lenient);
        } catch (error) {
            if (!isRefusal(error) || attempt >= MISMATCH_POLLS) throw error;
            await sleep(POLL_DELAY_MS);
        }
    }
}

// ---------------------------------------------------------------- writing

/** Reads a row Apple says exists; its lists can lag, so a few times. `null` when it never shows, so the 409 had another reason. */
async function findAfterConflict(find, sleep) {
    for (let poll = 1; ; poll++) {
        const row = await find();
        if (row || poll >= MISMATCH_POLLS) return row ?? null;
        await sleep(POLL_DELAY_MS);
    }
}

/**
 * `found`: the row that is there since the plan was made; else `created`: the answer of the POST that made it. Apple makes some rows by itself (a new app-info
 * locale brings an empty version localization), at once or a moment later, so a 409 on the POST is answered by reading again.
 */
async function findOrCreate({ sleep, log }, label, find, create) {
    let row = await find();
    if (!row) {
        try {
            return { created: await create() };
        } catch (error) {
            row = error.status === HTTP_CONFLICT ? await findAfterConflict(find, sleep) : null;
            if (!row) throw error;
        }
    }
    log(`${label}: already made by Apple, updated instead of created`);
    return { found: row };
}

async function writeInfo(context, plan, infoId) {
    const { asc } = context;
    const { kind, attributes } = plan.info;
    if (kind === 'same') return;
    let { id } = plan.info;
    if (kind === 'create') {
        const { found } = await findOrCreate(context, `${plan.locale} app info`, async () => (await readInfoLocalizations(asc, infoId)).get(plan.locale), () => writeOrThrow(asc, 'POST', '/v1/appInfoLocalizations', {
            data: { type: 'appInfoLocalizations', attributes: { locale: plan.locale, ...attributes }, relationships: { appInfo: { data: { type: 'appInfos', id: infoId } } } },
        }));
        if (!found) return;
        id = found.id;
    }
    await writeOrThrow(asc, 'PATCH', `/v1/appInfoLocalizations/${id}`, { data: { type: 'appInfoLocalizations', id, attributes } });
}

async function writeVersionTexts(context, plan, versionId) {
    const { asc } = context;
    const { kind, attributes } = plan.version;
    let { id } = plan.version;
    if (kind === 'same') return id;
    if (kind === 'create') {
        const { found, created } = await findOrCreate(context, `${plan.locale} version texts`, async () => (await readVersionLocalizations(asc, versionId)).get(plan.locale), () => writeOrThrow(asc, 'POST', '/v1/appStoreVersionLocalizations', {
            data: {
                type: 'appStoreVersionLocalizations',
                attributes: { locale: plan.locale, ...attributes },
                relationships: { appStoreVersion: { data: { type: 'appStoreVersions', id: versionId } } },
            },
        }));
        if (!found) return created.data.id;
        id = found.id;
    }
    await writeOrThrow(asc, 'PATCH', `/v1/appStoreVersionLocalizations/${id}`, { data: { type: 'appStoreVersionLocalizations', id, attributes } });
    return id;
}

/** Makes the planned set; one that is there by now is planned again from its own screenshots, so nothing is uploaded twice. */
async function createSet(context, localizationId, set) {
    const { asc } = context;
    const { type, token } = set.display;
    const { found, created } = await findOrCreate(context, `${token} set`, async () => (await readSets(asc, localizationId, [set.display])).get(type), () => writeOrThrow(asc, 'POST', '/v1/appScreenshotSets', {
        data: {
            type: 'appScreenshotSets',
            attributes: { screenshotDisplayType: type },
            relationships: { appStoreVersionLocalization: { data: { type: 'appStoreVersionLocalizations', id: localizationId } } },
        },
    }));
    return found ? { setId: found.id, ...planSet(found.shots, set.wanted) } : { ...set, setId: created.data.id };
}

/** Reserves the file, sends its bytes in the parts Apple asked for and commits it with its MD5. */
async function uploadShot({ asc, files, upload, sleep }, setId, shot) {
    const bytes = files.read(shot.path);
    if (createHash('md5').update(bytes).digest('hex') !== shot.md5) throw new Error(`${shot.path}: the file changed since it was read`);
    const { data } = await writeOrThrow(asc, 'POST', '/v1/appScreenshots', {
        data: {
            type: 'appScreenshots',
            attributes: { fileName: shot.fileName, fileSize: shot.size },
            relationships: { appScreenshotSet: { data: { type: 'appScreenshotSets', id: setId } } },
        },
    });
    const operations = data.attributes?.uploadOperations ?? [];
    if (operations.length === 0) throw new Error(`${shot.fileName}: Apple gave no upload address (${data.id})`);
    try {
        await upload(operations, bytes, { sleep });
    } catch (error) {
        throw new Error(`${shot.fileName} (${data.id}): ${error.message}`);
    }
    await writeOrThrow(asc, 'PATCH', `/v1/appScreenshots/${data.id}`, { data: { type: 'appScreenshots', id: data.id, attributes: { uploaded: true, sourceFileChecksum: shot.md5 } } });
}

/** Reads the set until every wanted file is there and processed; a failed one stops the run. */
async function waitForShots({ asc, sleep }, setId, wanted) {
    for (let poll = 1; ; poll++) {
        const shots = await readShots(asc, setId);
        const failed = shots.find((shot) => shot.state === FAILED);
        if (failed) throw new Error(`screenshot ${failed.id} could not be processed by Apple (${FAILED})`);
        const ready = wanted.every((w) => shots.some((shot) => shot.checksum === w.md5 && shot.state === DONE));
        if (ready) return shots;
        if (poll >= PROCESSING_POLLS) throw new Error(`set ${setId} still has unfinished screenshots; run the script again later, it goes on from here`);
        await sleep(POLL_DELAY_MS);
    }
}

async function orderShots(asc, setId, shots, wanted) {
    const byChecksum = new Map(shots.map((shot) => [shot.checksum, shot.id]));
    const ordered = wanted.map((w) => byChecksum.get(w.md5));
    if (sameList(shots.map((shot) => shot.id), ordered)) return false;
    await writeOrThrow(asc, 'PATCH', `/v1/appScreenshotSets/${setId}/relationships/appScreenshots`, {
        data: ordered.map((id) => ({ type: 'appScreenshots', id })),
    });
    return true;
}

/** Old screenshots go only after every new file was read and checked (describeAllShots ran before the first write); Apple allows 10 per set. */
async function writeSet(context, localizationId, set) {
    const { asc } = context;
    if (set.kind === 'same') return;
    const { setId, remove, add } = set.setId ? set : await createSet(context, localizationId, set);
    for (const row of remove) await writeOrThrow(asc, 'DELETE', `/v1/appScreenshots/${row.id}`);
    for (const shot of add)await uploadShot(context, setId, shot);
    const shots = await waitForShots(context, setId, set.wanted);
    await orderShots(asc, setId, shots, set.wanted);
}

async function writeLocale(context, plan, { infoId, versionId }) {
    const { log } = context;
    await writeInfo(context, plan, infoId);
    const localizationId = await writeVersionTexts(context, plan, versionId);
    for (const set of plan.sets) {
        if (set.kind !== 'same') log(`${plan.locale}: ${set.display.token} ${set.kind} (delete ${set.remove.length}, upload ${set.add.length}; Apple processes the pictures, this can take minutes)`);
        await writeSet(context, localizationId, set);
    }
    log(`${plan.locale}: written (app info ${plan.info.kind}, version ${plan.version.kind}, ${plan.sets.map((s) => `${s.display.token} ${s.kind}`).join(', ')})`);
}

// ---------------------------------------------------------------- the run

/** The names of the fields a planned write sets, for the dry run's line (never their text). */
const fieldsOf = (change) => (change.attributes ? ` [${Object.keys(change.attributes).join(', ')}]` : '');

function printPlan(log, plans) {
    for (const plan of plans) {
        const sets = plan.sets.map((set) => `${set.display.token} ${set.kind}${set.kind === 'same' ? '' : ` (delete ${set.remove.length}, upload ${set.add.length})`}`);
        log(`${plan.locale}: app info ${plan.info.kind}${fieldsOf(plan.info)}, version texts ${plan.version.kind}${fieldsOf(plan.version)}, ${sets.join(', ')}`);
    }
}

function problemsOf(plans) {
    return plans.filter((plan) => !planIsSame(plan)).map((plan) => `${plan.locale}: still differs after writing (app info ${plan.info.kind}, texts ${plan.version.kind}, ${plan.sets.map((s) => `${s.display.token} ${s.kind}`).join(', ')})`);
}

/** Reads every locale again and compares it with the file list; Apple's lists can lag a write, so a difference is read again a few times. */
async function readBack(context, ids, texts, shots) {
    const { asc, list, sleep, log } = context;
    for (let poll = 1; ; poll++) {
        const plans = planAll(await readRemote(asc, { ...ids, list }), list, texts, shots);
        const problems = problemsOf(plans);
        if (problems.length === 0 || poll >= MISMATCH_POLLS) {
            for (const problem of problems) log(`problem: ${problem}`);
            return problems;
        }
        await sleep(POLL_DELAY_MS);
    }
}

async function push(context, { target, infoId }, plans, texts, shots) {
    const ids = { infoId, versionId: target.id };
    for (const plan of plans) await writeLocale(context, plan, ids);
    const problems = await readBack(context, ids, texts, shots);
    context.log(`version ${target.versionString} ${target.id}: ${problems.length === 0 ? `${plans.length} locales read back ok, nothing submitted for review` : `${problems.length} problem(s)`}`);
    return problems.length === 0 ? 0 : 1;
}

async function prepare(context, texts, shots) {
    const { asc, appId, list, apply, sleep } = context;
    const chosen = await chooseTarget(context);
    if (!chosen.reference) throw new Refusal('the app has no version at all; create one in App Store Connect first');
    const info = await readEditableInfo(asc, appId, sleep, !chosen.target);
    const ids = { infoId: info.id, versionId: chosen.reference.id };
    const plans = planAll(await readRemote(asc, { ...ids, list }), list, texts, shots);
    printPlan(context.log, plans);
    return { target: chosen.target, infoId: info.id, plans, apply };
}

function checkLocal({ list, files, listingsDir, log }) {
    const { texts, problems } = loadListings(listingsDir, list);
    if (problems.length > 0) return { problems, texts };
    try {
        return { problems: [], texts, shots: describeAllShots(files, list, new Set(Object.values(list.locales))) };
    } catch (error) {
        log(error.message);
        return { problems: [error.message], texts };
    }
}

/** The whole run; returns the exit code. A dry run gets a client that can only read. */
export async function run({ asc, list, files, listingsDir, apply, upload = uploadParts, sleep = pause, log = console.log, appId = APPS.dino.id }) {
    const local = checkLocal({ list, files, listingsDir, log });
    if (local.problems.length > 0) {
        for (const problem of local.problems) log(problem);
        log(`refused: ${local.problems.length} local problem(s)`);
        return 1;
    }
    const context = { asc: apply ? asc : { get: asc.get }, appId, list, files, apply, upload, sleep, log };
    try {
        const plan = await prepare(context, local.texts, local.shots);
        if (apply) return await push(context, plan, plan.plans, local.texts, local.shots);
        log('ready to apply');
        return 0;
    } catch (error) {
        if (!isRefusal(error)) throw error;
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
    const files = createGitFiles({ marketing: options.marketing, commit: list.commit });
    const listingsDir = join(fileURLToPath(REPO_ROOT), list.listingsDir);
    process.exitCode = await run({ asc: clientFromSecrets(), list, files, listingsDir, apply: options.apply });
}

if (isEntryPoint(import.meta.url)) {
    main().catch((error) => {
        console.error(`asc-listing: ${error.message}`);
        process.exitCode = 1;
    });
}
