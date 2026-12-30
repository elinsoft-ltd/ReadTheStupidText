import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { deflateRawSync } from 'node:zlib';

import { orderParts, Outcome, parsePlist, readIpaVersion, uploadIpa, UploadState } from './testflight-upload-api.mjs';

// ---- Builders: a zip, an XML plist and a binary plist, each with only what the reader needs ----

function zipEntry(name, content, { deflate = true, offset }) {
    const data = deflate ? deflateRawSync(content) : content;
    const nameBytes = Buffer.from(name);
    const extra = Buffer.alloc(7); // only in the local header: the reader must not take its length from the central one
    const local = Buffer.alloc(30);
    local.writeUInt32LE(0x04034b50, 0);
    local.writeUInt16LE(nameBytes.length, 26);
    local.writeUInt16LE(extra.length, 28);
    const central = Buffer.alloc(46);
    central.writeUInt32LE(0x02014b50, 0);
    central.writeUInt16LE(deflate ? 8 : 0, 10);
    central.writeUInt32LE(data.length, 20);
    central.writeUInt32LE(content.length, 24);
    central.writeUInt16LE(nameBytes.length, 28);
    central.writeUInt32LE(offset, 42);
    return { local: Buffer.concat([local, nameBytes, extra, data]), central: Buffer.concat([central, nameBytes]) };
}

function zip(files, options = {}) {
    let offset = 0;
    const entries = Object.entries(files).map(([name, content]) => {
        const entry = zipEntry(name, Buffer.from(content), { ...options, offset });
        offset += entry.local.length;
        return entry;
    });
    const central = Buffer.concat(entries.map((entry) => entry.central));
    const end = Buffer.alloc(22);
    end.writeUInt32LE(0x06054b50, 0);
    end.writeUInt16LE(entries.length, 10);
    end.writeUInt32LE(central.length, 12);
    end.writeUInt32LE(offset, 16);
    return Buffer.concat([...entries.map((entry) => entry.local), central, end]);
}

const xmlPlist = (version, build, extra = '') => `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>${extra}
  <key>CFBundleShortVersionString</key>
  <string>${version}</string>
  <key>CFBundleVersion</key><string>${build}</string>
</dict></plist>`;

function plistString(text, utf16) {
    const count = text.length;
    const type = utf16 ? 0x60 : 0x50;
    const head = count < 15 ? [type | count] : [type | 0xf, 0x10, count];
    return Buffer.concat([Buffer.from(head), utf16 ? Buffer.from(text, 'utf16le').swap16() : Buffer.from(text, 'latin1')]);
}

/** A bplist00 whose top object, written last, is a dictionary of strings plus one `true` value. */
function binaryPlist(values, { utf16 = false } = {}) {
    const texts = [...Object.keys(values), 'UIRequiresFullScreen', ...Object.values(values)];
    const objects = [...texts.map((text) => plistString(text, utf16)), Buffer.from([0x09])];
    const count = Object.keys(values).length + 1;
    const refs = Array.from({ length: count * 2 }, (_, i) => i);
    objects.push(Buffer.from([0xd0 | count, ...refs]));
    const offsets = [];
    let at = 8;
    for (const object of objects) {
        offsets.push(at);
        at += object.length;
    }
    const table = Buffer.concat(offsets.map((offset) => Buffer.from([offset >> 8, offset & 0xff])));
    const trailer = Buffer.alloc(32);
    trailer.writeUInt8(2, 6);
    trailer.writeUInt8(1, 7);
    trailer.writeBigUInt64BE(BigInt(objects.length), 8);
    trailer.writeBigUInt64BE(BigInt(objects.length - 1), 16);
    trailer.writeBigUInt64BE(BigInt(at), 24);
    return Buffer.concat([Buffer.from('bplist00'), ...objects, table, trailer]);
}

const APP_PLIST = 'Payload/DinoReader.App.app/Info.plist';
const VERSIONS = { CFBundleShortVersionString: '1.149.13', CFBundleVersion: '20261224.134628' };
const EXPECTED = { version: '1.149.13', build: '20261224.134628' };

// ---- The ipa ----

test('the version and build number are read from an XML plist', () => {
    assert.deepEqual(readIpaVersion(zip({ [APP_PLIST]: xmlPlist('1.149.13', '20261224.134628') })), EXPECTED);
});

test('the version and build number are read from a binary plist, ASCII or UTF-16', () => {
    assert.deepEqual(readIpaVersion(zip({ [APP_PLIST]: binaryPlist(VERSIONS) })), EXPECTED);
    assert.deepEqual(readIpaVersion(zip({ [APP_PLIST]: binaryPlist(VERSIONS, { utf16: true }) })), EXPECTED);
});

test('an uncompressed plist is read too', () => {
    assert.deepEqual(readIpaVersion(zip({ [APP_PLIST]: binaryPlist(VERSIONS) }, { deflate: false })), EXPECTED);
});

test('the plist of a framework, a plug-in or a folder above the app is never read', () => {
    const other = xmlPlist('9.9.9', '99');
    const ipa = zip({
        'Payload/DinoReader.App.app/Frameworks/Firebase.framework/Info.plist': other,
        'Payload/DinoReader.App.app/PlugIns/Widget.appex/Info.plist': other,
        'Payload/DinoReader.App.app/GoogleService-Info.plist': other,
        'Payload/Info.plist': other,
        [APP_PLIST]: binaryPlist(VERSIONS),
    });
    assert.deepEqual(readIpaVersion(ipa), EXPECTED);
});

test('a key inside a nested dictionary or a comment of the XML plist is not the app\'s', () => {
    const nested = '<key>Inner</key><array><dict><key>CFBundleVersion</key><string>5</string></dict></array><!-- <key>CFBundleVersion</key><string>6</string> --><key>Flag</key><true/>';
    assert.equal(parsePlist(Buffer.from(xmlPlist('1.2.3', '7', nested))).CFBundleVersion, '7');
    const trailing = xmlPlist('1.2.3', '7').replace('</dict></plist>', '<key>Inner</key><dict><key>CFBundleVersion</key><string>5</string></dict></dict></plist>');
    assert.equal(parsePlist(Buffer.from(trailing)).CFBundleVersion, '7');
});

test('an ipa without one app plist, without a version or that is no zip fails and says why', () => {
    assert.throws(() => readIpaVersion(zip({ 'Payload/readme.txt': 'x' })), /found 0/);
    assert.throws(() => readIpaVersion(zip({ 'Payload/A.app/Info.plist': 'x', 'Payload/B.app/Info.plist': 'x' })), /found 2/);
    assert.throws(() => readIpaVersion(zip({ [APP_PLIST]: xmlPlist('1.2.3', '7\noutcome=x') })), /CFBundleVersion is missing or not a version/);
    assert.throws(() => readIpaVersion(Buffer.from('not a zip, only a sentence')), /not a zip/);
});

// ---- The upload ----

const IPA = Buffer.from('0123456789');
const URL_SECRET = 'https://storage.example/part?signature=SECRET';
const part = (offset, length, partNumber) => ({
    method: 'PUT', url: `${URL_SECRET}${partNumber}`, offset, length, partNumber,
    requestHeaders: [{ name: 'Content-Type', value: 'application/octet-stream' }],
});
const ok = (json, status = 200) => ({ ok: true, status, json });
const refused = (status, errors) => ({ ok: false, status, json: { errors } });
const state = (value, extra = {}) => ok({ data: { attributes: { state: { state: value, ...extra } } } });

/** An App Store Connect client that answers the happy path; `overrides` replaces one answer: (attempt, body) => response. */
function fakeAsc(overrides = {}) {
    const answers = {
        findBuild: () => ok({ data: [] }),
        reserveBuild: () => ok({ data: { id: 'up1' } }, 201),
        reserveFile: () => ok({ data: { id: 'file1', attributes: { uploadOperations: [part(4, 6, 2), part(0, 4, 1)] } } }, 201),
        commit: () => ok({ data: { id: 'file1' } }),
        state: () => state(UploadState.Complete),
        ...overrides,
    };
    const calls = [];
    const answer = async (name, path, body) => {
        calls.push({ name, path, body });
        return answers[name](calls.filter((call) => call.name === name).length, body);
    };
    return {
        calls,
        names: () => calls.map((call) => call.name),
        body: (name) => calls.find((call) => call.name === name).body,
        get: (path) => answer(path.startsWith('/v1/builds?') ? 'findBuild' : 'state', path),
        post: (path, body) => answer(path === '/v1/buildUploads' ? 'reserveBuild' : 'reserveFile', path, body),
        patch: (path, body) => answer('commit', path, body),
    };
}

/** The storage: `answers` holds the status (or the error to throw) of each request in turn, 200 when used up. */
function fakeStorage(answers = []) {
    const sent = [];
    const fetchImpl = async (url, { method, headers, body }) => {
        sent.push({ url, method, headers, body: body.toString() });
        const next = answers.shift() ?? 200;
        if (next instanceof Error) throw next;
        return { ok: next < 300, status: next, text: async () => `<Error><Code>SlowDown</Code><Resource>${URL_SECRET}</Resource></Error>` };
    };
    return { sent, fetchImpl };
}

/** Runs the upload with its log captured. Returns the outcome or the error, and the log. */
async function upload(asc, storage = fakeStorage()) {
    const lines = [];
    const log = console.log;
    console.log = (line) => lines.push(line);
    try {
        const outcome = await uploadIpa({ asc, appId: '123', ipa: IPA, fileName: 'Dino.ipa', ...EXPECTED, fetchImpl: storage.fetchImpl, sleep: async () => { } });
        return { outcome, log: lines.join('\n') };
    } catch (error) {
        return { error, log: lines.join('\n') };
    } finally {
        console.log = log;
    }
}

test('an upload reserves the build and the file with the shapes Apple documents', async () => {
    const asc = fakeAsc();
    assert.equal((await upload(asc)).outcome, Outcome.Uploaded);
    assert.deepEqual(asc.names(), ['findBuild', 'reserveBuild', 'reserveFile', 'commit', 'state']);
    assert.deepEqual(asc.body('reserveBuild'), {
        data: {
            type: 'buildUploads',
            attributes: { cfBundleShortVersionString: '1.149.13', cfBundleVersion: '20261224.134628', platform: 'IOS' },
            relationships: { app: { data: { type: 'apps', id: '123' } } },
        },
    });
    assert.deepEqual(asc.body('reserveFile'), {
        data: {
            type: 'buildUploadFiles',
            attributes: { assetType: 'ASSET', fileName: 'Dino.ipa', fileSize: 10, uti: 'com.apple.ipa' },
            relationships: { buildUpload: { data: { type: 'buildUploads', id: 'up1' } } },
        },
    });
});

test('each part goes out in file order with its own method, address, headers and bytes, and no API token', async () => {
    const storage = fakeStorage();
    await upload(fakeAsc(), storage);
    const headers = { 'Content-Type': 'application/octet-stream' };
    assert.deepEqual(storage.sent, [
        { url: `${URL_SECRET}1`, method: 'PUT', headers, body: '0123' },
        { url: `${URL_SECRET}2`, method: 'PUT', headers, body: '456789' },
    ]);
});

test('the commit marks the file uploaded with the MD5 of the whole file', async () => {
    const asc = fakeAsc();
    await upload(asc);
    const hash = createHash('md5').update(IPA).digest('hex');
    assert.equal(asc.calls.find((call) => call.name === 'commit').path, '/v1/buildUploadFiles/file1');
    assert.deepEqual(asc.body('commit'), {
        data: { type: 'buildUploadFiles', id: 'file1', attributes: { uploaded: true, sourceFileChecksums: { file: { hash, algorithm: 'MD5' } } } },
    });
});

test('a build already in App Store Connect is a success with nothing uploaded', async () => {
    const asc = fakeAsc({ findBuild: () => ok({ data: [{ attributes: { version: EXPECTED.build, processingState: 'VALID' } }] }) });
    const storage = fakeStorage();
    const { outcome, log } = await upload(asc, storage);
    assert.equal(outcome, Outcome.AlreadyThere);
    assert.deepEqual(asc.names(), ['findBuild']);
    assert.equal(storage.sent.length, 0);
    assert.match(log, /already has build 20261224\.134628 \(VALID\): nothing uploaded/);
});

test('a refusal names the step, the status and Apple\'s code, title and detail, and is not retried', async () => {
    const error = { code: 'FORBIDDEN_ERROR', title: 'Not allowed', detail: 'The key lacks the role.' };
    for (const [answer, step] of [['findBuild', 'Look for the build'], ['reserveBuild', 'Reserve the build upload'], ['reserveFile', 'Reserve the file']]) {
        const asc = fakeAsc({ [answer]: () => refused(403, [error]) });
        const result = await upload(asc);
        assert.equal(result.error?.message, `${step} failed: HTTP 403; FORBIDDEN_ERROR: Not allowed: The key lacks the role.`);
        assert.equal(asc.names().at(-1), answer);
        assert.equal(asc.names().filter((name) => name === answer).length, 1);
    }
});

test('looking for the build is asked again after a 5xx; reserving is not, so no second reservation is made', async () => {
    const flaky = fakeAsc({ findBuild: (attempt) => (attempt === 1 ? refused(503) : ok({ data: [] })) });
    assert.equal((await upload(flaky)).outcome, Outcome.Uploaded);
    const down = fakeAsc({ reserveBuild: () => refused(500) });
    assert.match((await upload(down)).error.message, /Reserve the build upload failed: HTTP 500; no error details/);
    assert.equal(down.names().filter((name) => name === 'reserveBuild').length, 1);
});

test('a part is sent again after a 5xx or a network error', async () => {
    const storage = fakeStorage([500, Object.assign(new TypeError(`fetch failed ${URL_SECRET}`), { cause: { code: 'ECONNRESET' } })]);
    const { outcome, log } = await upload(fakeAsc(), storage);
    assert.equal(outcome, Outcome.Uploaded);
    assert.deepEqual(storage.sent.map((request) => request.body), ['0123', '0123', '0123', '456789']);
    assert.match(log, /HTTP 500; SlowDown/);
    assert.match(log, /network error ECONNRESET/);
    assert.doesNotMatch(log, /SECRET/);
});

test('a part that keeps failing or is refused ends the upload before the commit, without its address', async () => {
    for (const [answers, sends] of [[[503, 503, 503, 503], 4], [[403], 1]]) {
        const status = answers[0];
        const asc = fakeAsc();
        const storage = fakeStorage(answers);
        const { error, log } = await upload(asc, storage);
        assert.equal(error.message, `Send part 1 of 2 failed: HTTP ${status}; SlowDown`);
        assert.equal(storage.sent.length, sends);
        assert.ok(!asc.names().includes('commit'));
        assert.doesNotMatch(`${error.message}${log}`, /SECRET/);
    }
});

test('parts that leave a gap, overlap or miss the end are refused before anything is sent', async () => {
    assert.throws(() => orderParts([part(0, 4, 1), part(5, 5, 2)], 10), /gap or overlap at byte 4/);
    assert.throws(() => orderParts([part(0, 4, 1), part(3, 7, 2)], 10), /gap or overlap at byte 4/);
    assert.throws(() => orderParts([part(0, 4, 1)], 10), /cover 4 of 10/);
    const storage = fakeStorage();
    const { error } = await upload(fakeAsc({ reserveFile: () => ok({ data: { id: 'file1', attributes: {} } }) }), storage);
    assert.match(error.message, /cover 0 of 10/);
    assert.equal(storage.sent.length, 0);
});

test('a commit answered with a 5xx counts when the upload is already processing, and fails when it is not', async () => {
    const received = fakeAsc({ commit: () => refused(500) });
    assert.equal((await upload(received)).outcome, Outcome.Uploaded);
    const lost = fakeAsc({ commit: () => refused(500), state: () => state(UploadState.AwaitingUpload) });
    assert.match((await upload(lost)).error.message, /Commit the file failed: HTTP 500/);
    const unreadable = fakeAsc({ commit: () => refused(500), state: () => refused(503) });
    assert.match((await upload(unreadable)).error.message, /Commit the file failed: HTTP 500/);
});

test('a commit sent again that meets a 409 counts when the upload is already received, and fails when it is not (Slice 780)', async () => {
    const applied = fakeAsc({ commit: (attempt) => (attempt === 1 ? refused(503) : refused(409)), state: (...args) => (args.length >= 0 && applied.names().filter((n) => n === 'commit').length >= 2 ? state(UploadState.Complete) : state(UploadState.AwaitingUpload)) });
    assert.equal((await upload(applied)).outcome, Outcome.Uploaded);
    const lost = fakeAsc({ commit: () => refused(409), state: () => state(UploadState.AwaitingUpload) });
    assert.match((await upload(lost)).error.message, /Commit the file failed: HTTP 409/);
    assert.equal(lost.names().filter((name) => name === 'commit').length, 2, 'a 409 sends the checksum-less commit once and nothing more');
});

test('a commit Apple did not apply (429, then 5xx, the upload still waiting) is sent again, and gives up after the same tries as a part (Slice 769 B1)', async () => {
    const waiting = (attempt) => (attempt <= 2 ? state(UploadState.AwaitingUpload) : state(UploadState.Complete));
    const asc = fakeAsc({ commit: (attempt) => (attempt === 1 ? refused(429) : attempt === 2 ? refused(503) : ok({ data: { id: 'file1' } })), state: waiting });
    const { outcome, log } = await upload(asc);
    assert.equal(outcome, Outcome.Uploaded);
    assert.equal(asc.names().filter((name) => name === 'commit').length, 3);
    assert.match(log, /sending the commit again \(1 of 3\)/);
    const never = fakeAsc({ commit: () => refused(503), state: () => state(UploadState.AwaitingUpload) });
    assert.match((await upload(never)).error.message, /Commit the file failed: HTTP 503/);
    assert.equal(never.names().filter((name) => name === 'commit').length, 4);
});

test('a part the storage refused as too slow (408) is sent again, a 403 is not (Slice 769 B1)', async () => {
    const storage = fakeStorage([408]);
    const { outcome } = await upload(fakeAsc(), storage);
    assert.equal(outcome, Outcome.Uploaded);
    assert.deepEqual(storage.sent.map((request) => request.body), ['0123', '0123', '456789']);
});

test('a failed state ends the upload with Apple\'s errors', async () => {
    const errors = [{ code: '90062', description: 'The version is too low.' }, { code: '90161' }];
    const asc = fakeAsc({ state: (attempt) => (attempt === 1 ? state(UploadState.Processing) : state(UploadState.Failed, { errors })) });
    const { error, log } = await upload(asc);
    assert.match(error.message, /Apple refused the build; 90062: The version is too low\.; 90161$/);
    assert.match(log, /state: PROCESSING\nBuild upload state: FAILED/);
});

test('an upload still processing at the end is left to the confirm step; one Apple never took fails', async () => {
    assert.equal((await upload(fakeAsc({ state: () => state(UploadState.Processing) }))).outcome, Outcome.Uploaded);
    assert.match((await upload(fakeAsc({ state: () => state(UploadState.AwaitingUpload) }))).error.message, /the upload is AWAITING_UPLOAD after/);
    assert.match((await upload(fakeAsc({ state: () => refused(500) }))).error.message, /the upload is unreadable after/);
});

const COMMIT_ERROR = { code: 'ENTITY_ERROR.ATTRIBUTE.INVALID', title: 'Invalid attribute', detail: 'sourceFileChecksums is not valid.' };

test('a commit Apple refuses with a client error is sent once more without the checksum, and the log says so', async () => {
    const asc = fakeAsc({ commit: (attempt) => (attempt === 1 ? refused(409, [COMMIT_ERROR]) : ok({ data: { id: 'file1' } })) });
    const { outcome, log } = await upload(asc);
    assert.equal(outcome, Outcome.Uploaded);
    const commits = asc.calls.filter((call) => call.name === 'commit');
    assert.equal(commits.length, 2);
    assert.ok('sourceFileChecksums' in commits[0].body.data.attributes);
    assert.deepEqual(commits[1].body, { data: { type: 'buildUploadFiles', id: 'file1', attributes: { uploaded: true } } });
    assert.match(log, /HTTP 409; ENTITY_ERROR\.ATTRIBUTE\.INVALID: Invalid attribute: sourceFileChecksums is not valid\.; sending the commit again without the checksum/);
});

test('a second refusal of the commit fails with Apple\'s own text, after exactly two commits', async () => {
    const asc = fakeAsc({ commit: () => refused(403, [COMMIT_ERROR]) });
    const { error } = await upload(asc);
    assert.equal(error.message, 'Commit the file failed: HTTP 403; ENTITY_ERROR.ATTRIBUTE.INVALID: Invalid attribute: sourceFileChecksums is not valid.');
    assert.equal(asc.names().filter((name) => name === 'commit').length, 2);
    assert.ok(!asc.names().includes('state'));
});

test('a refused key (401) or a rate limit (429) is not answered by dropping the checksum', async () => {
    const unauthorized = fakeAsc({ commit: () => refused(401, [COMMIT_ERROR]) });
    assert.match((await upload(unauthorized)).error.message, /Commit the file failed: HTTP 401/);
    assert.equal(unauthorized.names().filter((name) => name === 'commit').length, 1);
    const limited = fakeAsc({ commit: () => refused(429), state: () => state(UploadState.AwaitingUpload) });
    assert.match((await upload(limited)).error.message, /Commit the file failed: HTTP 429/);
    assert.equal(limited.names().filter((name) => name === 'commit').length, 4); // Slice 769 B1: the same commit (with its checksum) is sent again 3 times, never without the checksum
    assert.ok(limited.calls.filter((call) => call.name === 'commit').every((call) => 'sourceFileChecksums' in call.body.data.attributes));
});

test('neither the key, the token nor a part address reaches the log or the error of a failed upload', async () => {
    const asc = fakeAsc({ commit: () => refused(403, [COMMIT_ERROR]) });
    const { error, log } = await upload(asc, fakeStorage([500]));
    assert.doesNotMatch(`${error.message}\n${log}`, /SECRET|signature|Bearer|PRIVATE KEY/);
});
