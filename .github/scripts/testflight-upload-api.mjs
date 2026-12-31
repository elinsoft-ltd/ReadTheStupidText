#!/usr/bin/env node
/**
 * Uploads an .ipa to App Store Connect without a Mac, through the "build uploads" resources of Apple's API (Slice 710).
 *
 * Usage: testflight-upload-api.mjs <rtst|dino> <path.ipa>
 * Needs ASC_API_KEY_P8_BASE64, ASC_API_KEY_ID, ASC_API_ISSUER_ID (the secrets asc-confirm-build.mjs uses).
 * Writes `version`, `build` and `outcome` (uploaded | already-there) to $GITHUB_OUTPUT; the first two as soon as the ipa is
 * read, so a later step has them without `plutil`.
 *
 * Flow (https://developer.apple.com/documentation/appstoreconnectapi/build-uploads): reserve the build, reserve its file, send
 * the parts Apple asked for, commit the file with its checksum, then read the build upload's state. A build already in App
 * Store Connect with that number is a success with nothing uploaded.
 *
 * The part URLs are presigned (whoever has one can write to it), so no message here ever holds a URL or a raw network error.
 */
import { createHash } from 'node:crypto';
import { appendFileSync, readFileSync } from 'node:fs';
import { basename } from 'node:path';
import { inflateRawSync } from 'node:zlib';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { findBuilds, waitForBuild } from './asc-confirm-build.mjs';
import { APPS, ascToken, createAscClient, isTransient } from './ios-review-cadence.mjs';

export const Outcome = { Uploaded: 'uploaded', AlreadyThere: 'already-there' };
export const Step = {
    ReadIpa: 'Read the ipa',
    FindBuild: 'Look for the build',
    ReserveBuild: 'Reserve the build upload',
    ReserveFile: 'Reserve the file',
    SendPart: 'Send part',
    CommitFile: 'Commit the file',
    ReadState: 'Read the build upload state',
};
/** `buildUploads.attributes.state.state` in Apple's API. */
export const UploadState = { AwaitingUpload: 'AWAITING_UPLOAD', Processing: 'PROCESSING', Failed: 'FAILED', Complete: 'COMPLETE' };
/** Apple has the file and works on it, or is done with it. */
const RECEIVED_STATES = [UploadState.Processing, UploadState.Complete];
const FINAL_STATES = [UploadState.Complete, UploadState.Failed];

const Resource = { Apps: 'apps', BuildUploads: 'buildUploads', BuildUploadFiles: 'buildUploadFiles' };
const PLATFORM_IOS = 'IOS';
const IPA_UTI = 'com.apple.ipa';
const ASSET_TYPE = 'ASSET';
const CHECKSUM_ALGORITHM = 'MD5';

const HTTP_UNAUTHORIZED = 401;
const HTTP_CONFLICT = 409;
const HTTP_TOO_MANY_REQUESTS = 429;
const ATTEMPTS = 4;
const RETRY_DELAY_SECONDS = 5;
const PART_TIMEOUT_MS = 5 * 60_000;
const STATE_WAIT_SECONDS = 20 * 60;
const STATE_POLL_SECONDS = 15;

/** A failure that names its step and, for an HTTP answer, the status (`isTransient` reads it; none means a network error). */
export class StepError extends Error {
    constructor(step, detail, status) {
        super(`${step} failed: ${detail}`);
        this.status = status;
    }
}

function pause(seconds) {
    return new Promise((resolve) => setTimeout(resolve, seconds * 1000));
}

// ---- The ipa: a zip whose app Info.plist holds the version and the build number ----

const Zip = { EndSignature: 0x06054b50, EntrySignature: 0x02014b50, EndSize: 22, MaxComment: 0xffff, Stored: 0, Deflated: 8, EncryptedFlag: 1, Zip64: 0xffffffff };
/** The app's own plist only: a framework's or plug-in's sits deeper and holds other versions. */
const APP_PLIST = /^Payload\/[^/]+\.app\/Info\.plist$/;
const VERSION_KEY = 'CFBundleShortVersionString';
const BUILD_KEY = 'CFBundleVersion';
/** Also keeps a newline out of $GITHUB_OUTPUT. */
const VERSION_FORMAT = /^\d+(\.\d+)*$/;

function findZipEnd(zip) {
    const lowest = Math.max(0, zip.length - Zip.EndSize - Zip.MaxComment);
    for (let at = zip.length - Zip.EndSize; at >= lowest; at--) {
        if (zip.readUInt32LE(at) === Zip.EndSignature) return at;
    }
    throw new StepError(Step.ReadIpa, 'not a zip file (no end record)');
}

/** The entries of the zip's central directory. */
function listZipEntries(zip) {
    const end = findZipEnd(zip);
    const count = zip.readUInt16LE(end + 10);
    const entries = [];
    for (let i = 0, at = zip.readUInt32LE(end + 16); i < count; i++) {
        if (at + 46 > zip.length || zip.readUInt32LE(at) !== Zip.EntrySignature) throw new StepError(Step.ReadIpa, 'broken or zip64 file list');
        const nameLength = zip.readUInt16LE(at + 28);
        entries.push({
            name: zip.toString('utf8', at + 46, at + 46 + nameLength),
            flags: zip.readUInt16LE(at + 8),
            method: zip.readUInt16LE(at + 10),
            compressedSize: zip.readUInt32LE(at + 20),
            headerOffset: zip.readUInt32LE(at + 42),
        });
        at += 46 + nameLength + zip.readUInt16LE(at + 30) + zip.readUInt16LE(at + 32);
    }
    return entries;
}

function readZipEntry(zip, { name, flags, method, compressedSize, headerOffset }) {
    if (flags & Zip.EncryptedFlag) throw new StepError(Step.ReadIpa, `${name} is encrypted`);
    if (compressedSize === Zip.Zip64 || headerOffset === Zip.Zip64) throw new StepError(Step.ReadIpa, `${name} uses zip64`);
    // The local header repeats the name and has its own extra field, whose length can differ from the central one.
    const start = headerOffset + 30 + zip.readUInt16LE(headerOffset + 26) + zip.readUInt16LE(headerOffset + 28);
    const data = zip.subarray(start, start + compressedSize);
    if (method === Zip.Stored) return data;
    if (method === Zip.Deflated) return inflateRawSync(data);
    throw new StepError(Step.ReadIpa, `${name} uses zip method ${method}`);
}

const BINARY_PLIST_MAGIC = 'bplist00';
const BINARY_PLIST_TRAILER = 32;
const PlistType = { Ascii: 0x5, Utf16: 0x6, Dict: 0xd };

function readUint(buffer, at, size) {
    let value = 0;
    for (let i = 0; i < size; i++) value = value * 256 + buffer.readUInt8(at + i);
    return value;
}

/** An object's type and count, and where its content starts. A low nibble of 15 means the count follows as an integer. */
function readPlistMarker(plist, at) {
    const marker = plist.readUInt8(at);
    const type = marker >> 4;
    const low = marker & 0xf;
    if (low !== 0xf) return { type, count: low, start: at + 1 };
    const size = 2 ** (plist.readUInt8(at + 1) & 0xf);
    return { type, count: readUint(plist, at + 2, size), start: at + 2 + size };
}

/** The text of the string object at `at`, or null when the object is not a string. */
function readPlistString(plist, at) {
    const { type, count, start } = readPlistMarker(plist, at);
    if (type === PlistType.Ascii) return plist.toString('latin1', start, start + count);
    if (type === PlistType.Utf16) return Buffer.from(plist.subarray(start, start + count * 2)).swap16().toString('utf16le');
    return null;
}

/** The string values of a binary plist's top dictionary. */
function parseBinaryPlist(plist) {
    const trailer = plist.length - BINARY_PLIST_TRAILER;
    const offsetSize = plist.readUInt8(trailer + 6);
    const refSize = plist.readUInt8(trailer + 7);
    const table = readUint(plist, trailer + 24, 8);
    const offsetOf = (ref) => readUint(plist, table + ref * offsetSize, offsetSize);
    const { type, count, start } = readPlistMarker(plist, offsetOf(readUint(plist, trailer + 16, 8)));
    if (type !== PlistType.Dict) throw new StepError(Step.ReadIpa, 'Info.plist does not hold a dictionary');
    const stringAt = (index) => readPlistString(plist, offsetOf(readUint(plist, start + index * refSize, refSize)));
    return Object.fromEntries(Array.from({ length: count }, (_, i) => [stringAt(i), stringAt(count + i)]));
}

/** The string values of an XML plist's top dictionary; a key inside a nested dictionary or array is not one of them. */
function parseXmlPlist(text) {
    const values = {};
    let depth = 0;
    let key = null;
    for (const [, close, tag, empty, content] of text.replace(/<!--[\s\S]*?-->/g, '').matchAll(/<(\/?)(\w+)[^>]*?(\/?)>([^<]*)/g)) {
        if (tag === 'dict' || tag === 'array') {
            if (!empty) depth += close ? -1 : 1;
            key = null;
        } else if (depth === 1 && !close && tag === 'key') {
            key = content.trim();
        } else if (depth === 1 && !close && tag !== 'plist') {
            if (tag === 'string' && key !== null) values[key] = content.trim();
            key = null;
        }
    }
    return values;
}

export function parsePlist(plist) {
    const isBinary = plist.toString('latin1', 0, BINARY_PLIST_MAGIC.length) === BINARY_PLIST_MAGIC;
    return isBinary ? parseBinaryPlist(plist) : parseXmlPlist(plist.toString('utf8'));
}

/** `{ version, build }` of the app in the ipa: CFBundleShortVersionString and CFBundleVersion of its own Info.plist. */
export function readIpaVersion(ipa) {
    const plists = listZipEntries(ipa).filter((entry) => APP_PLIST.test(entry.name));
    if (plists.length !== 1) throw new StepError(Step.ReadIpa, `expected one Payload/<name>.app/Info.plist, found ${plists.length}`);
    const values = parsePlist(readZipEntry(ipa, plists[0]));
    for (const key of [VERSION_KEY, BUILD_KEY]) {
        if (!VERSION_FORMAT.test(values[key] ?? '')) throw new StepError(Step.ReadIpa, `${key} is missing or not a version number`);
    }
    return { version: values[VERSION_KEY], build: values[BUILD_KEY] };
}

// ---- App Store Connect ----

/** Apple's own words for a refusal: `CODE: title: detail` for each error. */
function describeErrors(json) {
    const errors = (json?.errors ?? []).map(({ code, title, detail }) => [code, title, detail].filter(Boolean).join(': '));
    return errors.length > 0 ? errors.join('; ') : 'no error details';
}

/** A network error by its code only: its message can hold the address, which for a part is a secret. */
function networkError(step, error) {
    return new StepError(step, `network error ${error.cause?.code ?? error.name}`);
}

/** The answer of one API call, or a StepError with the status and Apple's errors. */
async function callApi(step, call) {
    let response;
    try {
        response = await call();
    } catch (error) {
        throw networkError(step, error);
    }
    if (!response.ok) throw new StepError(step, `HTTP ${response.status}; ${describeErrors(response.json)}`, response.status);
    return response;
}

/** Slice 769 B1: a part the storage refused as too slow (408, or its 400 `RequestTimeout`) is a lost connection, not a refusal of the part: it is sent again. */
const isSlowPart = (error) => error.status === 408 || /RequestTimeout/.test(error.message ?? '');

async function withRetry(run, sleep, retryable = isTransient) {
    for (let attempt = 1; ; attempt++) {
        try {
            return await run();
        } catch (error) {
            if (attempt === ATTEMPTS || !retryable(error)) throw error;
            console.log(`${error.message}; trying again (${attempt} of ${ATTEMPTS - 1})`);
            await sleep(RETRY_DELAY_SECONDS * attempt);
        }
    }
}

async function findExistingBuild({ asc, appId, build, sleep }) {
    const reader = { get: (path) => callApi(Step.FindBuild, () => asc.get(path)) };
    const [existing] = await withRetry(() => findBuilds(reader, appId, build), sleep);
    return existing ?? null;
}

async function reserveBuild({ asc, appId, version, build }) {
    const body = {
        data: {
            type: Resource.BuildUploads,
            attributes: { [toAttribute(VERSION_KEY)]: version, [toAttribute(BUILD_KEY)]: build, platform: PLATFORM_IOS },
            relationships: { app: { data: { type: Resource.Apps, id: appId } } },
        },
    };
    const { json } = await callApi(Step.ReserveBuild, () => asc.post(`/v1/${Resource.BuildUploads}`, body));
    return json.data.id;
}

/** `CFBundleVersion` is `cfBundleVersion` in the API. */
function toAttribute(plistKey) {
    return plistKey.replace(/^CF/, 'cf');
}

async function reserveFile({ asc, uploadId, fileName, fileSize }) {
    const body = {
        data: {
            type: Resource.BuildUploadFiles,
            attributes: { assetType: ASSET_TYPE, fileName, fileSize, uti: IPA_UTI },
            relationships: { buildUpload: { data: { type: Resource.BuildUploads, id: uploadId } } },
        },
    };
    const { json } = await callApi(Step.ReserveFile, () => asc.post(`/v1/${Resource.BuildUploadFiles}`, body));
    return { fileId: json.data.id, operations: json.data.attributes?.uploadOperations ?? [] };
}

/** Apple's parts in file order. Fails when they do not cover the file exactly once, before anything is sent. */
export function orderParts(operations, fileSize) {
    const parts = [...operations].sort((a, b) => a.offset - b.offset);
    let covered = 0;
    for (const { offset, length } of parts) {
        if (offset !== covered || !(length > 0)) throw new StepError(Step.ReserveFile, `the parts leave a gap or overlap at byte ${covered}`);
        covered += length;
    }
    if (covered !== fileSize) throw new StepError(Step.ReserveFile, `the parts cover ${covered} of ${fileSize} bytes`);
    return parts;
}

/** Sends one part the way Apple asked. The URL carries its own permission, so the API token is not sent. */
async function sendPart({ step, part, ipa, fetchImpl }) {
    let response;
    let text;
    try {
        response = await fetchImpl(part.url, {
            method: part.method,
            headers: Object.fromEntries((part.requestHeaders ?? []).map(({ name, value }) => [name, value])),
            body: ipa.subarray(part.offset, part.offset + part.length),
            signal: AbortSignal.timeout(PART_TIMEOUT_MS),
        });
        text = await response.text();
    } catch (error) {
        throw networkError(step, error);
    }
    // Only the storage's error code: the rest of its answer can repeat the signed request.
    if (!response.ok) throw new StepError(step, `HTTP ${response.status}; ${/<Code>(\w+)<\/Code>/.exec(text)?.[1] ?? 'no error code'}`, response.status);
}

async function sendParts({ parts, ipa, fetchImpl, sleep }) {
    for (const [index, part] of parts.entries()) {
        const step = `${Step.SendPart} ${index + 1} of ${parts.length}`;
        await withRetry(() => sendPart({ step, part, ipa, fetchImpl }), sleep, (error) => isTransient(error) || isSlowPart(error));
        console.log(`${step}: ${part.length} bytes from ${part.offset}, sent.`);
    }
}

async function readState({ asc, uploadId }) {
    const { json } = await callApi(Step.ReadState, () => asc.get(`/v1/${Resource.BuildUploads}/${uploadId}`));
    return json?.data?.attributes?.state ?? {};
}

/** A refusal of the request itself (not the key, not the rate limit): sending it again unchanged cannot help, a changed one can. */
function isClientRefusal(error) {
    return error.status >= 400 && error.status < 500 && error.status !== HTTP_UNAUTHORIZED && error.status !== HTTP_TOO_MANY_REQUESTS;
}

/**
 * Commits the file with its checksum. Apple's reference does not say how the hash is written, and the checksum is optional: when
 * Apple refuses the commit with a client error, it is sent once more without it (said in the log); a second refusal fails with Apple's text.
 */
async function sendCommit({ asc, fileId, ipa }) {
    const hash = createHash(CHECKSUM_ALGORITHM).update(ipa).digest('hex');
    const commit = (attributes) => callApi(Step.CommitFile, () => asc.patch(`/v1/${Resource.BuildUploadFiles}/${fileId}`, { data: { type: Resource.BuildUploadFiles, id: fileId, attributes } }));
    try {
        await commit({ uploaded: true, sourceFileChecksums: { file: { hash, algorithm: CHECKSUM_ALGORITHM } } });
    } catch (error) {
        if (!isClientRefusal(error)) throw error;
        console.log(`${error.message}; sending the commit again without the checksum (Apple's reference marks it optional).`);
        await commit({ uploaded: true });
    }
}

async function commitFile({ asc, uploadId, fileId, ipa, sleep }) {
    for (let attempt = 1; ; attempt++) {
        try {
            await sendCommit({ asc, fileId, ipa });
            return;
        } catch (error) {
            // Slice 780: a 409 on a commit that was sent again means the first one was applied and only its answer was lost, so it reads the state too; it is never sent a third time. (sendCommit treats a 409 as a client refusal too, so by the time a 409 reaches this catch it has already sent its second commit, without the checksum.)
            const conflict = error.status === HTTP_CONFLICT;
            if (!isTransient(error) && !conflict) throw error;
            // A 5xx or a lost answer can hide a commit that worked: the upload's state tells.
            const { state } = await readState({ asc, uploadId }).catch(() => ({}));
            if (RECEIVED_STATES.includes(state)) {
                console.log(`${error.message}; the upload is ${state}, so Apple has the file.`);
                return;
            }
            if (conflict) throw error;
            // Slice 769 B1: Apple did not apply it (a 429 or a 5xx before the commit took): the commit is sent again, as the parts are; it only marks the file uploaded.
            if (attempt === ATTEMPTS) throw error;
            console.log(`${error.message}; the upload is ${state ?? 'unreadable'}, sending the commit again (${attempt} of ${ATTEMPTS - 1})`);
            await sleep(RETRY_DELAY_SECONDS * attempt);
        }
    }
}

function describeStateErrors(errors) {
    const lines = (errors ?? []).map(({ code, description }) => [code, description].filter(Boolean).join(': '));
    return lines.length > 0 ? lines.join('; ') : 'no error details';
}

/** Waits until Apple finished with the upload. One still processing at the end is no failure: the confirm step decides. */
async function waitForState({ asc, uploadId, sleep }) {
    let last = {};
    const list = async () => {
        last = await readState({ asc, uploadId });
        console.log(`Build upload state: ${last.state}`);
        return FINAL_STATES.includes(last.state) ? [last] : [];
    };
    await waitForBuild({ list, waitSeconds: STATE_WAIT_SECONDS, pollSeconds: STATE_POLL_SECONDS, sleep });
    if (last.state === UploadState.Failed) throw new StepError(Step.ReadState, `Apple refused the build; ${describeStateErrors(last.errors)}`);
    if (!RECEIVED_STATES.includes(last.state)) throw new StepError(Step.ReadState, `the upload is ${last.state ?? 'unreadable'} after ${STATE_WAIT_SECONDS} s`);
    if (last.warnings?.length > 0) console.log(`Apple's warnings: ${describeStateErrors(last.warnings)}`);
    return last.state;
}

/** Uploads the ipa unless App Store Connect already has its build number. Returns the Outcome. */
export async function uploadIpa({ asc, appId, ipa, fileName, version, build, fetchImpl = fetch, sleep = pause }) {
    const existing = await findExistingBuild({ asc, appId, build, sleep });
    if (existing) {
        console.log(`App Store Connect already has build ${build} (${existing.processingState}): nothing uploaded.`);
        return Outcome.AlreadyThere;
    }
    const uploadId = await reserveBuild({ asc, appId, version, build });
    const { fileId, operations } = await reserveFile({ asc, uploadId, fileName, fileSize: ipa.length });
    await sendParts({ parts: orderParts(operations, ipa.length), ipa, fetchImpl, sleep });
    await commitFile({ asc, uploadId, fileId, ipa, sleep });
    const state = await waitForState({ asc, uploadId, sleep });
    console.log(`Uploaded ${version} (build ${build}); the build upload is ${state}.`);
    return Outcome.Uploaded;
}

function requireEnv(name) {
    const value = process.env[name];
    if (!value) throw new Error(`${name} is not set.`);
    return value;
}

export function createClientFromEnv() {
    const privateKeyPem = Buffer.from(requireEnv('ASC_API_KEY_P8_BASE64'), 'base64').toString('utf8');
    const keyId = requireEnv('ASC_API_KEY_ID');
    const issuerId = requireEnv('ASC_API_ISSUER_ID');
    return createAscClient({ token: () => ascToken({ keyId, issuerId, privateKeyPem, nowSeconds: Math.floor(Date.now() / 1000) }) });
}

function writeOutputs(values) {
    if (!process.env.GITHUB_OUTPUT) return;
    appendFileSync(process.env.GITHUB_OUTPUT, Object.entries(values).map(([name, value]) => `${name}=${value}\n`).join(''));
}

async function main() {
    const [key, path] = process.argv.slice(2);
    const app = APPS[key];
    if (!app || !path) throw new Error(`Usage: testflight-upload-api.mjs <${Object.keys(APPS).join('|')}> <path.ipa>`);
    const ipa = readFileSync(path);
    const { version, build } = readIpaVersion(ipa);
    writeOutputs({ version, build });
    console.log(`${app.name} ${version} (build ${build}), ${ipa.length} bytes.`);
    const outcome = await uploadIpa({ asc: createClientFromEnv(), appId: app.id, ipa, fileName: basename(path), version, build });
    writeOutputs({ outcome });
}

if (isEntryPoint(import.meta.url)) {
    main().catch((error) => {
        console.error(`::error::${error.message}`);
        process.exitCode = 1;
    });
}
