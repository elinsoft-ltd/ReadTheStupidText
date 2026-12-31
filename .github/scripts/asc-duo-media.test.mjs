// Slice 444 B7a: the iPhone Duo push, against a fake App Store Connect that keeps its state (no network, no real files).
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

import { assetsByLanguage, chooseVersion, compareVersions, matchLibrary, parseArgs, run, uploadParts } from './asc-duo-media.mjs';

const REAL_LIST = JSON.parse(readFileSync(new URL('./asc-duo-media.json', import.meta.url), 'utf8'));
const GROUP = 'IPHONE_DUO_PROFILE';
const PICTURES = 10;
const LOCALES = Object.keys(REAL_LIST.locales);

/** The real list with small fake contents: the same languages, keys and blobs, sizes and hashes of the fake bytes. */
const previewBytes = (file) => Buffer.from(`preview ${file}`);
const pictureBytes = (blob) => Buffer.from(`picture ${blob}`);
const LIST = {
    ...REAL_LIST,
    previewsParked: false,
    pictures: REAL_LIST.pictures.map((p) => ({ ...p, bytes: pictureBytes(p.blob).length })),
    videos: REAL_LIST.videos.map((v) => ({ ...v, bytes: previewBytes(v.file).length, sha256: createHash('sha256').update(previewBytes(v.file)).digest('hex') })),
};
const FILES = { picture: pictureBytes, preview: previewBytes };

const LIVE = { id: 'v-live', state: 'READY_FOR_DISTRIBUTION', versionString: '1.149.1' };
const WAITING = { id: 'v-wait', state: 'WAITING_FOR_REVIEW', versionString: '1.150.6' };
const EDITABLE = { id: 'v-edit', state: 'PREPARE_FOR_SUBMISSION', versionString: '1.151.0' };

const ok = (json) => ({ status: 200, ok: true, json });

/** A fake App Store Connect with the shapes the script reads and writes. `writes` holds every non-GET call. */
class FakeApple {
    constructor({ versions, build = '1.152.3', locales = LOCALES }) {
        this.versions = versions;
        this.build = build;
        this.locales = locales;
        this.assets = [];
        this.placements = [];
        this.writes = [];
        this.reads = [];
        this.next = 1;
        this.polls = new Map();
        this.get = async (path) => ok(this.read(path));
        this.post = async (path, body) => ok(this.create(path, body));
        this.patch = async (path, body) => ok(this.commit(path, body));
        this.delete = async (path) => assert.fail(`DELETE ${path}`);
    }

    read(path) {
        this.reads.push(path);
        const [route, query = ''] = path.split('?');
        const parts = route.split('/').slice(2);
        if (parts[0] === 'reviewSubmissions') return { data: [{ id: 's1', attributes: { state: 'WAITING_FOR_REVIEW' } }] };
        if (parts[0] === 'builds') return this.readBuilds();
        if (parts[2] === 'appStoreVersions') return { data: this.versions.map((v) => ({ id: v.id, attributes: { versionString: v.versionString, appVersionState: v.state } })) };
        if (parts[2] === 'assetLibrary') return { data: { type: 'appAssetLibraries', id: 'library' } };
        if (parts[0] === 'appAssetLibraries') return this.readLibrary(parts, query);
        if (parts[2] === 'appStoreVersionLocalizations') return { data: this.locales.map((locale) => ({ id: `${parts[1]}|${locale}`, attributes: { locale } })) };
        if (parts[2] === 'placements') return this.readPlacements(parts[1], query);
        if (parts[0].startsWith('appAssetLibrary')) return this.readAsset(parts);
        return assert.fail(`GET ${path}`);
    }

    readBuilds() {
        return {
            data: [
                { id: 'b2', attributes: { version: '9', processingState: 'PROCESSING' }, relationships: { preReleaseVersion: { data: { id: 'p2' } } } },
                { id: 'b1', attributes: { version: '8', processingState: 'VALID' }, relationships: { preReleaseVersion: { data: { id: 'p1' } } } },
            ],
            included: [{ type: 'preReleaseVersions', id: 'p2', attributes: { version: '9.9.9' } }, { type: 'preReleaseVersions', id: 'p1', attributes: { version: this.build } }],
        };
    }

    /** Two pages, so the reader has to follow `links.next`. */
    readLibrary(parts, query) {
        assert.equal(parts[1], 'library');
        const type = parts[2] === 'images' ? 'appAssetLibraryImages' : 'appAssetLibraryVideos';
        const rows = this.assets.filter((a) => a.type === type);
        if (query.includes('cursor')) return { data: rows.slice(3) };
        return { data: rows.slice(0, 3), links: { next: `https://api.appstoreconnect.apple.com/v1/appAssetLibraries/library/${parts[2]}?cursor=2` } };
    }

    /** The first read after a commit is still processing. */
    readAsset([type, id]) {
        const asset = this.assets.find((a) => a.type === type && a.id === id);
        const polls = (this.polls.get(id) ?? 0) + 1;
        this.polls.set(id, polls);
        if (polls > 1 && asset.attributes.state === 'UPLOAD_COMPLETE') asset.attributes.state = 'COMPLETE';
        return { data: asset };
    }

    readPlacements(localization, query) {
        assert.ok(query.includes(`filter[placementGroup]=${GROUP}`) && query.includes('sort=placementGroupPosition'));
        const data = this.placements.filter((p) => p.localization === localization);
        const included = data.map((p) => this.assets.find((a) => a.id === (p.relationships.image ?? p.relationships.video).data.id)).filter(Boolean);
        return { data, included };
    }

    id(prefix) {
        return `${prefix}${this.next++}`;
    }

    create(path, body) {
        this.writes.push(['POST', path, body]);
        const { type, attributes, relationships } = body.data;
        assert.equal(path, `/v1/${type}`);
        if (type === 'appStoreVersions') return this.createVersion(attributes);
        if (type === 'appAssetLibraryPlacements') return this.createPlacement(attributes, relationships);
        if (type === 'appAssetLibraryPlacementOrderingRequests') return this.order(relationships);
        assert.ok(type === 'appAssetLibraryImages' || type === 'appAssetLibraryVideos', `POST ${path}`);
        const uploadOperations = [{ method: 'PUT', url: 'https://upload.example/signed', offset: 0, length: attributes.fileSize, requestHeaders: [] }];
        const asset = { type, id: this.id('a'), attributes: { ...attributes, state: 'AWAITING_UPLOAD', uploadOperations } };
        this.assets.push(asset);
        return { data: structuredClone(asset) };
    }

    createVersion(attributes) {
        const version = { id: 'v-new', state: 'PREPARE_FOR_SUBMISSION', versionString: attributes.versionString };
        this.versions.unshift(version);
        return { data: { id: version.id } };
    }

    createPlacement(attributes, relationships) {
        const asset = this.assets.find((a) => a.id === (relationships.image ?? relationships.video).data.id);
        assert.equal(asset.attributes.state, 'COMPLETE', 'placed before Apple finished processing');
        const placement = { type: 'appAssetLibraryPlacements', id: this.id('p'), attributes: { ...attributes, state: 'PARENT_PREPARE_FOR_SUBMISSION' }, relationships, localization: relationships.appStoreVersionLocalization.data.id };
        this.placements.push(placement);
        return { data: { id: placement.id } };
    }

    order(relationships) {
        const ids = relationships.orderedPlacements.data.map((p) => p.id);
        const rank = (p) => (ids.includes(p.id) ? ids.indexOf(p.id) : ids.length);
        this.placements = [...this.placements].sort((a, b) => rank(a) - rank(b));
        return { data: { id: 'o' } };
    }

    commit(path, body) {
        this.writes.push(['PATCH', path, body]);
        assert.deepEqual(body.data.attributes, { uploaded: true });
        const asset = this.assets.find((a) => path === `/v1/${a.type}/${a.id}`);
        asset.attributes.state = 'UPLOAD_COMPLETE';
        return { data: asset };
    }

    posts(type) {
        return this.writes.filter(([method, path]) => method === 'POST' && path === `/v1/${type}`).map(([, , body]) => body.data);
    }
}

async function runOn(apple, options = {}) {
    const lines = [];
    const uploads = [];
    const upload = async (operations, bytes) => uploads.push(bytes.toString());
    const code = await run({ asc: apple, list: LIST, files: FILES, apply: false, upload, sleep: async () => {}, log: (line) => lines.push(line), appId: 'app', ...options });
    return { code, lines, uploads, last: lines.at(-1) };
}

test('unknown and incomplete arguments are errors', () => {
    assert.deepEqual(parseArgs(['--apply', '--previews', 'x'], { marketing: 'm', previews: 'p' }), { apply: true, marketing: 'm', previews: 'x' });
    for (const argv of [['--aply'], ['apply'], ['--marketing'], ['--previews', '--apply'], ['toString']]) assert.throws(() => parseArgs(argv), /Unknown or incomplete argument/);
});

test('the committed list holds 14 languages of 10 pictures and a preview, each with its own reference name', () => {
    const assets = assetsByLanguage({ ...REAL_LIST, previewsParked: false });
    assert.equal(assets.size, 14);
    for (const files of assets.values()) assert.equal(files.length, PICTURES + 1);
    const names = [...assets.values()].flat().map((a) => a.name);
    assert.equal(new Set(names).size, 154);
    assert.ok(names.includes('duo-en-outer-1-442d6322') && names.includes('duo-en-preview-cb7f9387'));
});

test('a list without one language\'s picture is an error', () => {
    assert.throws(() => assetsByLanguage({ ...REAL_LIST, pictures: REAL_LIST.pictures.slice(1) }), /0 entries for picture en outer-1-picture/);
});

test('version numbers compare part by part as numbers', () => {
    assert.ok(compareVersions('1.150.6', '1.99.10') > 0);
    assert.ok(compareVersions('1.9', '1.10') < 0);
    assert.equal(compareVersions('1.2', '1.2.0'), 0);
});

test('a dry run only reads and ends with ready to apply', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    const { code, last, lines, uploads } = await runOn(apple);
    assert.deepEqual([code, last, apple.writes.length, uploads.length], [0, 'ready to apply', 0, 0]);
    assert.equal(lines.filter((l) => l.startsWith('  upload ')).length, 154);
    assert.equal(lines.filter((l) => l.startsWith('  place ')).length, 176);
});

test('a dry run plans for the version that would be created', async () => {
    const apple = new FakeApple({ versions: [LIVE] });
    const { code, last, lines } = await runOn(apple);
    assert.deepEqual([code, last, apple.writes.length], [0, 'ready to apply', 0]);
    assert.ok(lines.includes('version 1.152.3 would be created'));
});

test('refused while 1.150.6 waits for review, also with --apply', async () => {
    for (const [apply, expected] of [[false, 0], [true, 1]]) {
        const apple = new FakeApple({ versions: [WAITING, LIVE] });
        const { code, last, uploads } = await runOn(apple, { apply });
        assert.deepEqual([code, last, apple.writes.length, uploads.length], [expected, 'refused: 1.150.6 WAITING_FOR_REVIEW', 0, 0]);
    }
});

test('any state that is not editable, live or replaced blocks a new version', () => {
    const builds = [{ processingState: 'VALID', expired: false, marketingVersion: '2.0.0' }];
    for (const state of ['IN_REVIEW', 'PENDING_APPLE_RELEASE', 'PENDING_DEVELOPER_RELEASE', 'ACCEPTED', 'PROCESSING_FOR_DISTRIBUTION', 'READY_FOR_REVIEW', 'SOMETHING_NEW', undefined]) {
        assert.throws(() => chooseVersion([{ ...WAITING, state }, LIVE], builds), /1\.150\.6/);
    }
    assert.equal(chooseVersion([{ ...WAITING, state: 'REPLACED_WITH_NEW_VERSION' }, LIVE], builds).create, '2.0.0');
});

test('a build that is not newer than every version creates nothing', async () => {
    const apple = new FakeApple({ versions: [LIVE], build: '1.149.1' });
    const { code, last } = await runOn(apple, { apply: true });
    assert.equal(code, 1);
    assert.match(last, /^refused: the newest valid build is 1\.149\.1/);
    assert.equal(apple.writes.length, 0);
});

test('the version is created from the newest valid build and filled once', async () => {
    const apple = new FakeApple({ versions: [LIVE] });
    const { code, uploads } = await runOn(apple, { apply: true });
    assert.equal(code, 0);
    assert.deepEqual(apple.posts('appStoreVersions'), [
        { type: 'appStoreVersions', attributes: { platform: 'IOS', versionString: '1.152.3' }, relationships: { app: { data: { type: 'apps', id: 'app' } } } },
    ]);
    assert.equal(apple.posts('appAssetLibraryImages').length, 140);
    assert.equal(apple.posts('appAssetLibraryVideos').length, 14);
    assert.equal(uploads.length, 154);
    const placed = apple.posts('appAssetLibraryPlacements');
    assert.equal(placed.filter((p) => p.attributes.placementType === 'APP_SCREENSHOT' && p.relationships.image && !p.relationships.video).length, 160);
    assert.equal(placed.filter((p) => p.attributes.placementType === 'APP_PREVIEW' && p.relationships.video && !p.relationships.image).length, 16);
    assert.ok(placed.every((p) => p.attributes.placementGroup === GROUP && p.relationships.appStoreVersionLocalization.data.id.startsWith('v-new|')));
});

test('parked previews are never read, uploaded or placed, and the pictures read back ok', async () => {
    const apple = new FakeApple({ versions: [LIVE] });
    const files = { picture: pictureBytes, preview: () => assert.fail('a parked preview was read') };
    const { code, uploads } = await runOn(apple, { apply: true, list: { ...LIST, previewsParked: true }, files });
    assert.equal(code, 0);
    assert.equal(uploads.length, 140);
    assert.equal(apple.posts('appAssetLibraryVideos').length, 0);
    const placed = apple.posts('appAssetLibraryPlacements');
    assert.equal(placed.length, 160);
    assert.ok(placed.every((p) => p.attributes.placementType === 'APP_SCREENSHOT'));
});

test('the uploads carry the documented attributes and no checksum', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    await runOn(apple, { apply: true });
    const relationships = { assetLibrary: { data: { type: 'appAssetLibraries', id: 'library' } } };
    const [image] = apple.posts('appAssetLibraryImages');
    assert.deepEqual(image, {
        type: 'appAssetLibraryImages', relationships,
        attributes: { category: 'APP_SCREENSHOTS_AND_PREVIEWS', fileName: 'store-dino-iphone-duo-outer-1-picture.png', fileSize: LIST.pictures[0].bytes, referenceName: 'duo-en-outer-1-442d6322' },
    });
    const [video] = apple.posts('appAssetLibraryVideos');
    assert.equal(video.attributes.previewFrameTimeCode, '00:00:05:00');
    assert.equal(video.attributes.fileName, 'duo-en.mp4');
});

test('an editable version is reused, and a second run writes nothing', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    assert.equal((await runOn(apple, { apply: true })).code, 0);
    assert.equal(apple.posts('appStoreVersions').length, 0);
    apple.writes.length = 0;
    const again = await runOn(apple, { apply: true });
    assert.deepEqual([again.code, apple.writes.length, again.uploads.length], [0, 0, 0]);
    assert.equal((await runOn(apple)).last, 'ready to apply');
});

test('no run sends a submission request or touches another endpoint', async () => {
    const apple = new FakeApple({ versions: [LIVE] });
    await runOn(apple, { apply: true });
    const allowed = /^(POST \/v1\/(appStoreVersions|appAssetLibraryImages|appAssetLibraryVideos|appAssetLibraryPlacements|appAssetLibraryPlacementOrderingRequests)|PATCH \/v1\/appAssetLibrary(Images|Videos)\/a\d+)$/;
    for (const [method, path] of apple.writes) assert.match(`${method} ${path}`, allowed);
});

test('wrongly ordered pictures get one ordering request with the 10 picture placements', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    await runOn(apple, { apply: true });
    assert.equal(apple.posts('appAssetLibraryPlacementOrderingRequests').length, 0, 'Apple appended them in order already');
    apple.placements.reverse();
    apple.writes.length = 0;
    assert.equal((await runOn(apple, { apply: true })).code, 0);
    assert.equal(apple.writes.length, LOCALES.length);
    const [request] = apple.posts('appAssetLibraryPlacementOrderingRequests');
    assert.equal(request.attributes.placementGroup, GROUP);
    const names = request.relationships.orderedPlacements.data.map(({ id }) => {
        const placement = apple.placements.find((p) => p.id === id);
        return apple.assets.find((a) => a.id === placement.relationships.image.data.id).attributes.referenceName.split('-').slice(2, 4).join('-');
    });
    assert.deepEqual(names, ['outer-1', 'outer-2', 'outer-3', 'outer-4', 'outer-5', 'outer-6', 'inner-1', 'inner-2', 'inner-3', 'inner-5']);
});

test('a missing picture is placed again and moved to its place', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    await runOn(apple, { apply: true });
    apple.placements.shift();
    apple.writes.length = 0;
    assert.equal((await runOn(apple, { apply: true })).code, 0);
    assert.deepEqual(apple.writes.map(([, path]) => path), ['/v1/appAssetLibraryPlacements', '/v1/appAssetLibraryPlacementOrderingRequests']);
});

test('a Duo placement that is not in the list stops the run and is named', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    apple.assets.push({ type: 'appAssetLibraryImages', id: 'x1', attributes: { referenceName: 'by hand', state: 'COMPLETE' } });
    apple.placements.push({ id: 'px', attributes: { placementType: 'APP_SCREENSHOT', placementGroup: GROUP, state: 'PARENT_PREPARE_FOR_SUBMISSION' }, relationships: { image: { data: { id: 'x1' } } }, localization: 'v-edit|de-DE' });
    for (const [apply, expected] of [[false, 0], [true, 1]]) {
        const { code, last } = await runOn(apple, { apply });
        assert.deepEqual([code, last, apple.writes.length], [expected, 'refused: de-DE placement px (by hand) is not from this file list', 0]);
    }
});

test('a missing locale stops before anything is created or uploaded; an extra one is reported', async () => {
    for (const versions of [[EDITABLE, LIVE], [LIVE]]) {
        const apple = new FakeApple({ versions: [...versions], locales: ['it', ...LOCALES.filter((l) => l !== 'fi')] });
        const { code, last } = await runOn(apple, { apply: true });
        assert.deepEqual([code, last, apple.writes.length], [1, 'refused: the version has no localization for fi', 0]);
    }
    const extra = await runOn(new FakeApple({ versions: [EDITABLE], locales: ['it', ...LOCALES] }));
    assert.ok(extra.lines.includes('not in the file list, left alone: it'));
});

test('every bad local file is listed and nothing is asked or written', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    const [first, second] = LIST.pictures;
    const picture = (blob) => {
        if (blob === first.blob) throw new Error('git');
        return blob === second.blob ? Buffer.from('short') : pictureBytes(blob);
    };
    const preview = (file) => (file === 'duo-de.mp4' ? Buffer.from('preview duo-xx.mp4') : previewBytes(file));
    const { code, lines } = await runOn(apple, { apply: true, files: { picture, preview } });
    assert.equal(code, 1);
    assert.equal(lines.length, 4);
    assert.match(lines[0], /git fetch origin main chore\/s444-inner/);
    assert.match(lines[1], /5 bytes, expected/);
    assert.match(lines[2], /duo-de\.mp4: the sha256 differs/);
    assert.deepEqual([apple.reads.length, apple.writes.length], [0, 0]);
});

test('the library match reuses processed files, waits for sent ones and never reuses an unfinished or failed one', () => {
    const assets = assetsByLanguage(LIST).get('en').slice(0, 4);
    const row = (index, id, state) => ({ type: 'appAssetLibraryImages', id, attributes: { referenceName: assets[index].name, state } });
    const match = matchLibrary(assets, [row(0, 'stuck', 'AWAITING_UPLOAD'), row(0, 'done', 'READY_FOR_REVIEW'), row(1, 'sent', 'UPLOAD_COMPLETE'), row(2, 'bad', 'FAILED')]);
    assert.deepEqual([...match.ids.values()], ['done', 'sent']);
    assert.deepEqual(match.processing, [assets[1]]);
    assert.deepEqual(match.toUpload, [assets[2], assets[3]]);
    assert.deepEqual(match.stale.map((s) => s.id), ['stuck', 'bad']);
});

test('a file Apple cannot process stops the run before any placement', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    apple.readAsset = ([type, id]) => ({ data: { type, id, attributes: { state: 'FAILED' } } });
    await assert.rejects(runOn(apple, { apply: true }), /duo-en-outer-1-442d6322 \(a1\): Apple could not process/);
    assert.equal(apple.posts('appAssetLibraryPlacements').length, 0);
});

test('waiting for a file has a limit', async () => {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    apple.readAsset = ([type, id]) => ({ data: { type, id, attributes: { state: 'UPLOAD_COMPLETE' } } });
    await assert.rejects(runOn(apple, { apply: true }), /is still UPLOAD_COMPLETE; run the script again later/);
});

/** A filled version whose placements then read back changed by `spoil`. */
async function readBackWith(spoil) {
    const apple = new FakeApple({ versions: [EDITABLE, LIVE] });
    const original = apple.createPlacement.bind(apple);
    apple.createPlacement = (...args) => {
        const created = original(...args);
        spoil(apple.placements.at(-1), apple);
        return created;
    };
    return runOn(apple, { apply: true });
}

test('a read-back that differs fails and names the locale', async () => {
    const failed = await readBackWith((placement) => {
        if (placement.id === 'p155') placement.attributes.state = 'ASSET_FAILED';
    });
    assert.equal(failed.code, 1);
    assert.ok(failed.lines.some((l) => l.startsWith('problem: en-US: placement p155')));
    const processing = await readBackWith((placement) => {
        if (placement.id === 'p155') placement.attributes.state = 'ASSET_PROCESSING';
    });
    assert.equal(processing.code, 1);
    const lost = await readBackWith((placement, apple) => {
        if (placement.attributes.placementType === 'APP_PREVIEW') apple.placements.pop();
    });
    assert.equal(lost.code, 1);
    assert.equal(lost.lines.filter((l) => /^problem: \S+: previews are \[\]/.test(l)).length, LOCALES.length);
});

test('each part is sent with its own slice, method and headers, without an authorization header', async () => {
    const calls = [];
    const fetchImpl = async (url, init) => {
        calls.push([url, init.method, Buffer.from(init.body).toString(), init.headers]);
        return { ok: true, status: 200 };
    };
    await uploadParts([
        { method: 'PUT', url: 'https://a', offset: 0, length: 4, requestHeaders: [{ name: 'Content-Type', value: 'image/png' }] },
        { method: 'PUT', url: 'https://b', offset: 4, length: 3, requestHeaders: [{ name: 'X-Part', value: '2' }] },
    ], Buffer.from('abcdefg'), { fetchImpl });
    assert.deepEqual(calls, [['https://a', 'PUT', 'abcd', { 'Content-Type': 'image/png' }], ['https://b', 'PUT', 'efg', { 'X-Part': '2' }]]);
});

test('a part is tried again on a passing failure only, and an error never shows the signed address', async () => {
    const operation = { method: 'PUT', url: 'https://store/secret-signature', offset: 0, length: 1, requestHeaders: [] };
    const attempts = async (answer) => {
        let count = 0;
        const fetchImpl = async (url) => answer(++count, url);
        const error = await uploadParts([operation], Buffer.from('a'), { fetchImpl, sleep: async () => {} }).then(() => null, (e) => e);
        return { count, error };
    };
    const recovered = await attempts((n) => (n === 1 ? { ok: false, status: 503 } : { ok: true, status: 200 }));
    assert.deepEqual([recovered.count, recovered.error], [2, null]);
    const refused = await attempts(() => ({ ok: false, status: 403 }));
    assert.equal(refused.count, 1);
    const broken = await attempts((_, url) => { throw new TypeError(`cannot reach ${url}`); });
    assert.equal(broken.count, 3);
    for (const { error } of [refused, broken]) assert.doesNotMatch(error.message, /secret-signature/);
});
