// Slice 732 item 4: the App Store listing push, against a fake App Store Connect that keeps its state (no network, no key, no marketing checkout).
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

import {
    chooseAppInfo, describeAllShots, diffFields, listingProblems, loadListings, parseArgs, parseListing, pickShots, planSet, run,
} from './asc-listing.mjs';

const LIST = JSON.parse(readFileSync(new URL('./asc-listing.json', import.meta.url), 'utf8'));
const LISTINGS = fileURLToPath(new URL('../../docs/store-listings/dino/', import.meta.url));
const LOCALES = Object.keys(LIST.locales);
const KEYS = LIST.pictureKeys;
const BUILD = '1.152.3';
const EDITABLE = { id: 'v-edit', state: 'PREPARE_FOR_SUBMISSION', versionString: '1.152.3' };
const LIVE = { id: 'v-live', state: 'READY_FOR_DISTRIBUTION', versionString: '1.150.6' };

const ok = (json) => ({ status: 200, ok: true, json });
const silent = () => {};

// ---------------------------------------------------------------- the fake marketing repo

/** Seven files per language and display, numbered in a different order than the store order. */
function fakeFiles() {
    const reads = [];
    const names = (token) => KEYS.map((key, i) => `store-dino-${token}-${(i * 3) % 7 + 1}-${key}.png`);
    return {
        reads,
        verify: () => {},
        list: (folder) => names(LIST.displays.find((d) => folder.includes(`/${d.folder}/`)).token),
        read: (path) => {
            reads.push(path);
            return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47]), Buffer.from(`picture ${path}`)]);
        },
    };
}

// ---------------------------------------------------------------- the fake App Store Connect

class FakeApple {
    constructor({ versions = [EDITABLE], infos = [{ id: 'info-1', state: 'PREPARE_FOR_SUBMISSION' }], submissions = [], build = BUILD } = {}) {
        Object.assign(this, { versions, infos, submissions, build });
        this.infoLocs = [];
        this.versionLocs = [];
        this.sets = [];
        this.shots = [];
        this.writes = [];
        this.polls = new Map();
        this.ignoreText = new Set();
        /** Type -> what appears in the store after the script's last read and just before its POST of that type. */
        this.race = new Map();
        this.makesVersionLoc = true;
        this.n = 1;
        this.get = async (path) => ok(this.read(path));
        this.post = async (path, body) => this.create(path, body);
        this.patch = async (path, body) => ok(this.change(path, body));
        this.delete = async (path) => ok(this.remove(path));
    }

    id(prefix) {
        return `${prefix}-${this.n++}`;
    }

    read(path) {
        const [route] = path.split('?');
        const parts = route.split('/').slice(2);
        if (parts[0] === 'reviewSubmissions') return { data: this.submissions.map((s) => ({ id: s.id, attributes: { state: s.state } })) };
        if (parts[0] === 'builds') return this.readBuilds();
        if (parts[2] === 'appStoreVersions') return { data: this.versions.map((v) => ({ id: v.id, attributes: { versionString: v.versionString, appVersionState: v.state } })) };
        if (parts[2] === 'appInfos') return { data: this.infos.map((i) => ({ id: i.id, attributes: { appStoreState: i.state } })) };
        if (parts[2] === 'appInfoLocalizations') return { data: this.infoLocs.filter((l) => l.parent === parts[1]).map((l) => ({ id: l.id, attributes: l.attributes })) };
        if (parts[2] === 'appStoreVersionLocalizations') return { data: this.versionLocs.filter((l) => l.parent === parts[1] && !this.isLagging(l)).map((l) => ({ id: l.id, attributes: l.attributes })) };
        if (parts[2] === 'appScreenshotSets') return { data: this.sets.filter((s) => s.parent === parts[1]).map((s) => ({ id: s.id, attributes: { screenshotDisplayType: s.type } })) };
        if (parts[2] === 'appScreenshots') return this.readShots(parts[1]);
        return assert.fail(`GET ${path}`);
    }

    readBuilds() {
        return {
            data: [{ id: 'b1', attributes: { version: '8', processingState: 'VALID' }, relationships: { preReleaseVersion: { data: { id: 'p1' } } } }],
            included: [{ type: 'preReleaseVersions', id: 'p1', attributes: { version: this.build } }],
        };
    }

    /** A committed file is still processing for its first read. */
    readShots(setId) {
        const data = this.shots.filter((s) => s.parent === setId).map((s) => {
            const polls = (this.polls.get(s.id) ?? 0) + 1;
            this.polls.set(s.id, polls);
            if (polls > 1 && s.state === 'UPLOAD_COMPLETE') s.state = 'COMPLETE';
            return { id: s.id, attributes: { fileName: s.fileName, sourceFileChecksum: s.checksum, assetDeliveryState: { state: s.state } } };
        });
        return { data };
    }

    /** A row Apple's list leaves out for its first `lagReads` reads. */
    isLagging(row) {
        return (row.lagReads ?? 0) > 0 && row.lagReads-- > 0;
    }

    /** What already exists (a locale of the same parent, a set of the same display type) is refused the way Apple does. */
    create(path, body) {
        this.writes.push({ method: 'POST', path, body });
        const { type, attributes, relationships } = body.data;
        const parent = Object.values(relationships ?? {})[0]?.data.id;
        this.race.get(type)?.(parent, attributes);
        const taken = this.takenBy(type, parent, attributes);
        if (taken) return { status: 409, ok: false, json: { errors: [{ detail: `Entity with ${taken} already exists. Try updating.` }] } };
        return ok(this.insert(type, parent, attributes));
    }

    takenBy(type, parent, { locale, screenshotDisplayType }) {
        const rows = { appInfoLocalizations: this.infoLocs, appStoreVersionLocalizations: this.versionLocs }[type] ?? [];
        if (rows.some((l) => l.parent === parent && l.attributes.locale === locale)) return `locale: ${locale}`;
        return type === 'appScreenshotSets' && this.sets.some((s) => s.parent === parent && s.type === screenshotDisplayType) ? `display type: ${screenshotDisplayType}` : null;
    }

    insert(type, parent, attributes) {
        const id = this.id(type);
        if (type === 'appStoreVersions') return this.createVersion(id, attributes);
        if (type === 'appInfoLocalizations') this.createInfoLoc(id, parent, attributes);
        if (type === 'appStoreVersionLocalizations') this.versionLocs.push({ id, parent, attributes: { ...attributes } });
        if (type === 'appScreenshotSets') this.sets.push({ id, parent, type: attributes.screenshotDisplayType });
        if (type === 'appScreenshots') return this.createShot(id, parent, attributes);
        return { data: { id } };
    }

    /** Apple makes the empty version localization of a new app-info locale by itself (seen live 2027-01-02). */
    createInfoLoc(id, parent, attributes) {
        this.infoLocs.push({ id, parent, attributes: { ...attributes } });
        const version = this.versions.find((v) => v.state === 'PREPARE_FOR_SUBMISSION');
        if (this.makesVersionLoc && !this.versionLocOf(attributes.locale)) this.addEmptyVersionLoc(version.id, attributes.locale);
    }

    addEmptyVersionLoc(parent, locale, lagReads = 0) {
        this.versionLocs.push({ id: this.id('appStoreVersionLocalizations'), parent, lagReads, attributes: { locale, description: '', whatsNew: '' } });
    }

    addSet(parent, type, checksums) {
        const id = this.id('appScreenshotSets');
        this.sets.push({ id, parent, type });
        for (const checksum of checksums) this.shots.push({ id: this.id('appScreenshots'), parent: id, fileName: `${checksum}.png`, checksum, state: 'COMPLETE' });
    }

    /** Takes one locale out of the version: its texts, sets and screenshots. */
    dropVersionLoc(locale) {
        const row = this.versionLocOf(locale);
        const sets = this.sets.filter((s) => s.parent === row.id).map((s) => s.id);
        this.shots = this.shots.filter((s) => !sets.includes(s.parent));
        this.sets = this.sets.filter((s) => s.parent !== row.id);
        this.versionLocs = this.versionLocs.filter((l) => l !== row);
    }

    createVersion(id, attributes) {
        this.versions.push({ id, state: 'PREPARE_FOR_SUBMISSION', versionString: attributes.versionString });
        this.infos.push({ id: this.id('info'), state: 'PREPARE_FOR_SUBMISSION' });
        return { data: { id } };
    }

    createShot(id, parent, attributes) {
        assert.ok(this.shots.filter((s) => s.parent === parent).length < 10, 'Apple allows 10 screenshots per set');
        this.shots.push({ id, parent, fileName: attributes.fileName, checksum: null, state: 'AWAITING_UPLOAD' });
        return { data: { id, attributes: { uploadOperations: [{ method: 'PUT', url: 'https://upload.invalid/part', offset: 0, length: attributes.fileSize, requestHeaders: [] }] } } };
    }

    change(path, body) {
        this.writes.push({ method: 'PATCH', path, body });
        const parts = path.split('/').slice(2);
        const { attributes } = body.data;
        if (parts[0] === 'appInfoLocalizations') this.edit(this.infoLocs, parts[1], attributes);
        if (parts[0] === 'appStoreVersionLocalizations') this.edit(this.versionLocs, parts[1], attributes);
        if (parts[0] === 'appScreenshots') Object.assign(this.shots.find((s) => s.id === parts[1]), { checksum: attributes.sourceFileChecksum, state: 'UPLOAD_COMPLETE' });
        if (parts[0] === 'appScreenshotSets') this.reorder(parts[1], body.data);
        return { data: {} };
    }

    edit(rows, id, attributes) {
        const row = rows.find((r) => r.id === id);
        if (!this.ignoreText.has(row.attributes.locale)) Object.assign(row.attributes, attributes);
    }

    reorder(setId, ids) {
        const mine = this.shots.filter((s) => s.parent === setId);
        const ordered = ids.map(({ id }) => mine.find((s) => s.id === id));
        this.shots = [...this.shots.filter((s) => s.parent !== setId), ...ordered];
    }

    remove(path) {
        this.writes.push({ method: 'DELETE', path });
        const id = path.split('/').at(-1);
        this.shots = this.shots.filter((s) => s.id !== id);
        return {};
    }

    versionLocOf(locale) {
        return this.versionLocs.find((l) => l.attributes.locale === locale);
    }

    shotsOf(locale, type) {
        const set = this.sets.find((s) => s.parent === this.versionLocOf(locale).id && s.type === type);
        return this.shots.filter((s) => s.parent === set.id);
    }
}

async function go(fake, options = {}) {
    const files = options.files ?? fakeFiles();
    const logs = [];
    const uploads = [];
    const upload = options.upload ?? (async (operations) => { uploads.push(operations); });
    const code = await run({
        asc: fake, list: LIST, files, listingsDir: options.listingsDir ?? LISTINGS, apply: options.apply ?? false,
        upload, sleep: async () => {}, log: (line) => logs.push(line), appId: 'app-1',
    });
    return { code, logs, files, uploads, written: fake.writes.length };
}

const writesOf = (fake, method) => fake.writes.filter((w) => w.method === method);

/** A fake that already holds the whole listing, made by one real run. */
async function filled() {
    const fake = new FakeApple();
    const first = await go(fake, { apply: true });
    assert.equal(first.code, 0, first.logs.join('\n'));
    fake.writes.length = 0;
    return fake;
}

// ---------------------------------------------------------------- the texts

const LAYOUT_B = `# Store listing: German

## App Store (iOS)

Name (<= 30): Dino: Kinderbuch
Subtitle (<= 30): Gute Nacht

Keywords (<= 100 bytes, no spaces after commas): a,b,c

Promotional text (<= 170): Promo text

Description (<= 4,000), live since 2026-11-15:

First line.

Second line.

## What's new 1.133.1 (App Store, pushed)

Old text.

## What's new (App Store, Play "Novità", Microsoft release notes), the new-languages release

Note line, not pushed to any store.

New 22 languages.

- one
`;

const LAYOUT_C = `# Store listing: Arabic

Title (<= 30): الاسم
Play short description (<= 80): not this
App Store subtitle (<= 30): العنوان
App Store keywords (<= 100 bytes): كلمة,أخرى
App Store promotional text (<= 170): ترويج

## App Store description (live since 2026-11-15, locale ar-SA)

Includes the subscription paragraph, the purchase bullet.

Described here.

Privacy: https://example.test

## What's new (App Store, Play, Microsoft release notes), the new-languages release

Slice 664 H1. Not pushed to any store.

Neu in 22.
`;

const LAYOUT_A = `# App Store listing

## 1. appInfoLocalization (en-US)

Name (<= 30, 26 chars): Dino: Kids Books
Subtitle (<= 30, 27 chars): Bedtime Tales

## 2. appStoreVersionLocalization (en-US)

Promotional text (<= 170, 164 chars; editable any time):
Stories read aloud.

Keywords (<= 100 bytes, 100 bytes, no spaces):
storybook,storytime

Support URL: https://elinsoft.co.uk/dino

Description (<= 4,000):

Bedtime stories.

PICK YOUR STORIES

(Basis: \`site/dino/index.html\`.)

## 3. Version and app fields

Not this.

## What's new (App Store, Play, Microsoft release notes), the new-languages release

Slice 664 H1. Not pushed to any store.

Dino now speaks 22 languages.
`;

test('parseListing reads the four layouts (English, App Store section, top-of-file lines, quoted word in the heading)', () => {
    assert.deepEqual(parseListing('en', LAYOUT_A), {
        name: 'Dino: Kids Books', subtitle: 'Bedtime Tales', keywords: 'storybook,storytime', promotionalText: 'Stories read aloud.',
        description: 'Bedtime stories.\n\nPICK YOUR STORIES', whatsNew: 'Dino now speaks 22 languages.',
    });
    assert.deepEqual(parseListing('de', LAYOUT_B), {
        name: 'Dino: Kinderbuch', subtitle: 'Gute Nacht', keywords: 'a,b,c', promotionalText: 'Promo text',
        description: 'First line.\n\nSecond line.', whatsNew: 'New 22 languages.\n\n- one',
    });
    assert.deepEqual(parseListing('ar', LAYOUT_C), {
        name: 'الاسم', subtitle: 'العنوان', keywords: 'كلمة,أخرى', promotionalText: 'ترويج',
        description: 'Described here.\n\nPrivacy: https://example.test', whatsNew: 'Neu in 22.',
    });
});

test('a missing field and a missing what\'s-new section are reported by file and field', () => {
    const fields = parseListing('de', LAYOUT_B.replace(/Keywords[^\n]*\n/, '').replace(/## What's new \(App Store, Play[\s\S]*/, ''));
    assert.deepEqual(listingProblems('de.md', fields), ['de.md: keywords is missing', 'de.md: whatsNew is missing']);
});

test('every length limit is checked, keywords in UTF-8 bytes', () => {
    const fields = { name: 'n'.repeat(31), subtitle: 's'.repeat(31), keywords: 'ä'.repeat(51), promotionalText: 'p'.repeat(171), description: 'd'.repeat(4001), whatsNew: 'w'.repeat(4001) };
    const problems = listingProblems('x.md', fields);
    assert.equal(problems.length, 6);
    for (const name of ['name', 'subtitle', 'promotionalText', 'description', 'whatsNew']) assert.ok(problems.some((p) => p.includes(` ${name} has`)), name);
    assert.ok(problems.some((p) => p.includes('keywords are 102 bytes')));
    assert.deepEqual(listingProblems('x.md', { ...fields, name: 'n'.repeat(30), subtitle: 'あ'.repeat(30), keywords: 'ä'.repeat(50), promotionalText: 'p'.repeat(170), description: 'd'.repeat(4000), whatsNew: 'w'.repeat(4000) }), []);
});

test('the real listing files of all 21 languages parse, hold every field and stay inside every limit', () => {
    const { texts, problems } = loadListings(LISTINGS, LIST);
    assert.deepEqual(problems, []);
    assert.equal(texts.size, 21);
    for (const [lang, fields] of texts) {
        for (const [name, value] of Object.entries(fields)) assert.ok(value && value.length > 0, `${lang} ${name}`);
        assert.ok(!fields.description.startsWith('Includes the subscription'), `${lang} description starts with the note`);
        assert.ok(/22/.test(fields.whatsNew), `${lang} what's new names 22`);
        assert.ok(!/not pushed to any store/i.test(fields.whatsNew), `${lang} what's new keeps its note line`);
    }
    assert.equal(LOCALES.length, 23);
    assert.ok(!texts.has('fa'));
});

test('a listing file that is missing or over a limit stops the run before any write', async () => {
    const dir = mkdtempSync(join(tmpdir(), 'asc-listing-'));
    cpSync(LISTINGS, dir, { recursive: true });
    const german = readFileSync(join(dir, 'de.md'), 'utf8').replace(/^Subtitle \(<= 30\): .*$/m, `Subtitle (<= 30): ${'x'.repeat(31)}`);
    writeFileSync(join(dir, 'de.md'), german);
    writeFileSync(join(dir, 'pl.md'), '# empty');
    const fake = new FakeApple();
    const result = await go(fake, { apply: true, listingsDir: dir });
    assert.equal(result.code, 1);
    assert.ok(result.logs.some((l) => l.startsWith('de.md: subtitle has 31 characters')));
    assert.ok(result.logs.some((l) => l.startsWith('pl.md: name is missing')));
    assert.equal(fake.writes.length, 0);
});

// ---------------------------------------------------------------- the pictures

test('pickShots finds each key by name, whatever its number, and refuses a wrong count', () => {
    const names = ['store-dino-iphone-6.9-5-ages.png', 'store-dino-iphone-6.9-2-language-ja.png', 'store-dino-iphone-6.9-1-language.png'];
    const picked = pickShots(names, ['language', 'language-ja', 'ages'], 'x');
    assert.deepEqual(picked.map((p) => p.name), [names[2], names[1], names[0]]);
    assert.throws(() => pickShots(names, ['voices'], 'folder'), /folder: 0 files for "voices"/);
    assert.throws(() => pickShots([...names, 'store-dino-iphone-6.9-9-ages.png'], ['ages'], 'folder'), /2 files for "ages"/);
});

test('describeAllShots reads 7 files per language and display with size and MD5, and refuses a missing commit or a wrong count', () => {
    const shots = describeAllShots(fakeFiles(), LIST, ['en', 'de']);
    const iphone = shots.get('en').get('APP_IPHONE_67');
    assert.equal(iphone.length, 7);
    assert.deepEqual(iphone.map((s) => s.key), KEYS);
    assert.match(iphone[0].md5, /^[0-9a-f]{32}$/);
    assert.ok(shots.get('de').has('APP_IPAD_PRO_3GEN_129'));
    assert.throws(() => describeAllShots({ ...fakeFiles(), verify: () => { throw new Error('no'); } }, LIST, ['en']), new RegExp(`no commit ${LIST.commit.slice(0, 8)}`));
    assert.throws(() => describeAllShots({ ...fakeFiles(), list: () => ['store-dino-iphone-6.9-1-picture.png'] }, LIST, ['en']), /0 files for "voices"/);
    const notPng = { ...fakeFiles(), read: () => Buffer.from('nope') };
    assert.throws(() => describeAllShots(notPng, LIST, ['en']), /not a PNG/);
});

test('a missing picture stops the run before any write', async () => {
    const fake = new FakeApple();
    const files = { ...fakeFiles(), list: (folder) => fakeFiles().list(folder).slice(1) };
    const result = await go(fake, { apply: true, files });
    assert.equal(result.code, 1);
    assert.equal(fake.writes.length, 0);
});

// ---------------------------------------------------------------- the plan

test('diffFields: create, update with only the changed fields, same (line ends and outer spaces do not count)', () => {
    assert.deepEqual(diffFields(null, { a: '1' }), { kind: 'create', attributes: { a: '1' } });
    assert.deepEqual(diffFields({ id: 'x', a: '1', b: '2' }, { a: '1', b: '3' }), { kind: 'update', id: 'x', attributes: { b: '3' } });
    assert.deepEqual(diffFields({ id: 'x', a: 'one\r\ntwo\n' }, { a: 'one\ntwo' }), { kind: 'same', id: 'x' });
});

test('planSet keeps what matches, removes the rest and adds the missing, in the wanted order', () => {
    const wanted = ['a', 'b', 'c'].map((md5) => ({ md5 }));
    const row = (id, checksum, state = 'COMPLETE') => ({ id, checksum, state });
    assert.equal(planSet([row(1, 'a'), row(2, 'b'), row(3, 'c')], wanted).kind, 'same');
    assert.equal(planSet([row(2, 'b'), row(1, 'a'), row(3, 'c')], wanted).kind, 'change');
    const plan = planSet([row(1, 'a'), row(2, 'old'), row(3, 'c'), row(4, 'a'), row(5, 'x', 'FAILED')], wanted);
    assert.deepEqual(plan.remove.map((r) => r.id), [2, 4, 5]);
    assert.deepEqual(plan.add, [{ md5: 'b' }]);
});

test('chooseAppInfo wants exactly one editable app info', () => {
    assert.throws(() => chooseAppInfo([{ id: 'a', state: 'READY_FOR_DISTRIBUTION' }]), /no editable app info/);
    assert.throws(() => chooseAppInfo([{ id: 'a', state: 'PREPARE_FOR_SUBMISSION' }, { id: 'b', state: 'REJECTED' }]), /more than one/);
    assert.equal(chooseAppInfo([{ id: 'a', state: 'READY_FOR_DISTRIBUTION' }, { id: 'b', state: 'PREPARE_FOR_SUBMISSION' }]).id, 'b');
    assert.equal(chooseAppInfo([{ id: 'a', state: 'READY_FOR_DISTRIBUTION' }], true).id, 'a');
});

test('parseArgs takes --apply and --marketing and refuses anything else', () => {
    assert.deepEqual(parseArgs([], { marketing: 'D:/m' }), { apply: false, marketing: 'D:/m' });
    assert.deepEqual(parseArgs(['--apply', '--marketing', '/x'], { marketing: 'D:/m' }), { apply: true, marketing: '/x' });
    assert.throws(() => parseArgs(['--aply']), /Unknown or incomplete/);
    assert.throws(() => parseArgs(['--marketing']), /Unknown or incomplete/);
});

// ---------------------------------------------------------------- the run

test('a dry run reads, prints the plan per locale and sends no write (the client has no write method)', async () => {
    const fake = new FakeApple();
    const result = await go(fake);
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.equal(fake.writes.length, 0);
    assert.ok(result.logs.includes('ready to apply'));
    for (const locale of LOCALES) assert.ok(result.logs.some((l) => l.startsWith(`${locale}: app info create [name, subtitle, privacyPolicyUrl], version texts create [`)), locale);
    assert.equal(result.uploads.length, 0);
});

test('--apply writes every locale (app info and version created), uploads 14 pictures per language, orders them and reads back', async () => {
    const fake = new FakeApple();
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.equal(fake.infoLocs.length, 23);
    assert.equal(fake.versionLocs.length, 23);
    assert.equal(fake.sets.length, 46);
    assert.equal(fake.shots.length, 23 * 14);
    assert.equal(result.uploads.length, 23 * 14);
    const italian = fake.versionLocOf('it').attributes;
    assert.equal(italian.supportUrl, LIST.supportUrl);
    assert.match(italian.whatsNew, /italiano/);
    const order = fake.shotsOf('it', 'APP_IPHONE_67').map((s) => s.fileName.replace(/^store-dino-iphone-6\.9-\d+-/, '').replace('.png', ''));
    assert.deepEqual(order, KEYS);
    assert.ok(result.logs.at(-1).endsWith('nothing submitted for review'));
});

test('a second run writes nothing', async () => {
    const fake = await filled();
    const files = fakeFiles();
    const result = await go(fake, { apply: true, files });
    assert.equal(result.code, 0);
    assert.equal(fake.writes.length, 0);
    assert.equal(result.uploads.length, 0);
});

test('a dry run on a filled store says the screenshots and texts are unchanged', async () => {
    const fake = await filled();
    const result = await go(fake);
    assert.ok(result.logs.some((l) => l === 'it: app info same, version texts same, iphone-6.9 same, ipad-13 same'));
});

test('a text that differs is patched alone, nothing else is touched', async () => {
    const fake = await filled();
    fake.versionLocOf('fr-FR').attributes.promotionalText = 'old';
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0);
    assert.equal(fake.writes.length, 1);
    assert.deepEqual(fake.writes[0].body.data.attributes, { promotionalText: fake.versionLocOf('fr-FR').attributes.promotionalText });
});

test('replaced screenshots are deleted only after every new file was read, and each set keeps at most 10', async () => {
    const fake = await filled();
    fake.shotsOf('ja', 'APP_IPAD_PRO_3GEN_129')[2].checksum = 'old';
    fake.shotsOf('ja', 'APP_IPAD_PRO_3GEN_129')[3].checksum = 'old2';
    const files = fakeFiles();
    const reads = files.reads;
    const result = await go(fake, { apply: true, files });
    assert.equal(result.code, 0, result.logs.join('\n'));
    const deletes = writesOf(fake, 'DELETE');
    assert.equal(deletes.length, 2);
    assert.equal(writesOf(fake, 'POST').filter((w) => w.path === '/v1/appScreenshots').length, 2);
    assert.equal(result.uploads.length, 2);
    const firstDelete = fake.writes.findIndex((w) => w.method === 'DELETE');
    assert.ok(firstDelete >= 0);
    assert.ok(reads.length >= 21 * 14, 'every new file was read before the first write');
    assert.ok(fake.writes.slice(0, firstDelete).every((w) => w.method !== 'POST'), 'nothing is uploaded before the old ones are gone');
    assert.ok(fake.shots.every((s) => fake.shots.filter((o) => o.parent === s.parent).length <= 10));
});

test('files that are all there in the wrong order are only reordered', async () => {
    const fake = await filled();
    const set = fake.sets.find((s) => s.parent === fake.versionLocOf('de-DE').id && s.type === 'APP_IPHONE_67');
    const mine = fake.shots.filter((s) => s.parent === set.id);
    fake.shots = [...fake.shots.filter((s) => s.parent !== set.id), ...mine.reverse()];
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0);
    assert.equal(fake.writes.length, 1);
    assert.equal(fake.writes[0].method, 'PATCH');
    assert.ok(fake.writes[0].path.endsWith(`/appScreenshotSets/${set.id}/relationships/appScreenshots`));
    assert.equal(fake.writes[0].body.data.length, 7);
});

const VERSION_TEXTS = ['description', 'keywords', 'promotionalText', 'whatsNew'];
const VERSION_LOC_PATH = '/v1/appStoreVersionLocalizations';
const postsOfType = (fake, type) => writesOf(fake, 'POST').filter((w) => w.body.data.type === type);
const versionPatches = (fake) => writesOf(fake, 'PATCH').filter((w) => w.path.startsWith(`${VERSION_LOC_PATH}/`));

/** A filled store in which one locale is in neither the app info nor the version. */
async function filledWithout(locale) {
    const fake = await filled();
    fake.infoLocs = fake.infoLocs.filter((l) => l.attributes.locale !== locale);
    fake.dropVersionLoc(locale);
    return fake;
}

test('a locale missing in both: the version texts Apple made with the app info are patched, not posted', async () => {
    const fake = await filledWithout('hi');
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.equal(postsOfType(fake, 'appInfoLocalizations').length, 1);
    assert.equal(postsOfType(fake, 'appStoreVersionLocalizations').length, 0);
    assert.equal(postsOfType(fake, 'appScreenshots').length, 14);
    assert.equal(versionPatches(fake).length, 1);
    assert.deepEqual(Object.keys(versionPatches(fake)[0].body.data.attributes).sort(), [...VERSION_TEXTS, 'supportUrl', 'marketingUrl'].sort());
    assert.equal(fake.versionLocOf('hi').attributes.supportUrl, LIST.supportUrl);
    assert.equal(fake.infoLocs.find((l) => l.attributes.locale === 'hi').attributes.name, 'Dino: बच्चों की कहानियाँ');
});

test('version texts are posted when Apple made no row for the new locale', async () => {
    const fake = await filledWithout('hi');
    fake.makesVersionLoc = false;
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.equal(postsOfType(fake, 'appStoreVersionLocalizations').length, 1);
    assert.equal(versionPatches(fake).length, 0);
});

for (const lagReads of [0, 2]) {
    test(`a version row that appears just before the POST (409, listed after ${lagReads} more reads) is patched`, async () => {
        const fake = await filledWithout('hi');
        fake.makesVersionLoc = false;
        fake.race.set('appStoreVersionLocalizations', (parent, { locale }) => fake.addEmptyVersionLoc(parent, locale, lagReads));
        const result = await go(fake, { apply: true });
        assert.equal(result.code, 0, result.logs.join('\n'));
        assert.equal(postsOfType(fake, 'appStoreVersionLocalizations').length, 1);
        assert.equal(versionPatches(fake).length, 1);
        assert.ok(!('locale' in versionPatches(fake)[0].body.data.attributes));
        assert.equal(fake.versionLocs.filter((l) => l.attributes.locale === 'hi').length, 1);
    });
}

test('a 409 for another reason (no such row ever appears) still stops the run with Apple\'s words', async () => {
    const fake = await filledWithout('hi');
    fake.makesVersionLoc = false;
    const { post } = fake;
    fake.post = async (path, body) => (path === VERSION_LOC_PATH ? { status: 409, ok: false, json: { errors: [{ detail: 'The version is locked.' }] } } : post(path, body));
    await assert.rejects(go(fake, { apply: true }), /409.*The version is locked/);
});

test('an app-info row that appears just before its POST is patched', async () => {
    const fake = await filled();
    fake.infoLocs = fake.infoLocs.filter((l) => l.attributes.locale !== 'hi');
    fake.race.set('appInfoLocalizations', (parent, { locale }) => fake.infoLocs.push({ id: 'late-info', parent, attributes: { locale } }));
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.deepEqual(fake.writes.map((w) => w.method), ['POST', 'PATCH']);
    assert.equal(fake.infoLocs.filter((l) => l.attributes.locale === 'hi').length, 1);
});

test('a rerun after a stop half way (app info there, version row empty) sends only what is missing and sets the URLs', async () => {
    const fake = await filled();
    fake.dropVersionLoc('it');
    fake.addEmptyVersionLoc(EDITABLE.id, 'it');
    const dry = await go(fake);
    assert.ok(dry.logs.some((l) => l.startsWith('it: app info same, version texts update [description, keywords, promotionalText, whatsNew, supportUrl, marketingUrl]')), dry.logs.join('\n'));
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.deepEqual(writesOf(fake, 'POST').map((w) => w.path).filter((p) => p !== '/v1/appScreenshots'), ['/v1/appScreenshotSets', '/v1/appScreenshotSets']);
    assert.equal(postsOfType(fake, 'appScreenshots').length, 14);
    assert.deepEqual(versionPatches(fake).map((w) => w.path), [`${VERSION_LOC_PATH}/${fake.versionLocOf('it').id}`]);
    assert.equal(fake.versionLocOf('it').attributes.supportUrl, LIST.supportUrl);
    assert.equal(fake.versionLocOf('it').attributes.marketingUrl, LIST.marketingUrl);
});

test('a locale that has its description stays as it is without URLs; an empty one keeps the URL it has', async () => {
    const fake = await filled();
    fake.versionLocOf('fr-FR').attributes.supportUrl = null;
    Object.assign(fake.versionLocOf('it').attributes, { description: '', supportUrl: 'https://own.test', marketingUrl: null });
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 1, result.logs.join('\n'));
    assert.ok(result.logs.includes('problem: fr-FR: version texts lack supportUrl, which Apple requires for review'), result.logs.join('\n'));
    assert.deepEqual(fake.writes.map((w) => Object.keys(w.body.data.attributes)), [['description', 'marketingUrl']]);
    assert.equal(fake.versionLocOf('it').attributes.supportUrl, 'https://own.test');
});

test('screenshot sets that appeared since the plan (before the read, or just before the POST) are adopted and planned again', async () => {
    const fake = await filled();
    const wanted = fake.shotsOf('it', 'APP_IPHONE_67').map((s) => s.checksum);
    fake.dropVersionLoc('it');
    fake.addEmptyVersionLoc(EDITABLE.id, 'it');
    const old = (type) => [...Array.from({ length: 8 }, (_, i) => `old-${type}-${i}`), ...(type === 'APP_IPHONE_67' ? [wanted[3]] : [])];
    const { patch } = fake;
    fake.patch = async (path, body) => {
        if (path.startsWith(`${VERSION_LOC_PATH}/`)) fake.addSet(path.split('/').at(-1), 'APP_IPHONE_67', old('APP_IPHONE_67'));
        return patch(path, body);
    };
    fake.race.set('appScreenshotSets', (parent, { screenshotDisplayType }) => fake.addSet(parent, screenshotDisplayType, old(screenshotDisplayType)));
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.deepEqual(postsOfType(fake, 'appScreenshotSets').map((w) => w.body.data.attributes.screenshotDisplayType), ['APP_IPAD_PRO_3GEN_129']);
    assert.equal(writesOf(fake, 'DELETE').length, 16);
    assert.equal(postsOfType(fake, 'appScreenshots').length, 6 + 7);
    assert.deepEqual(fake.shotsOf('it', 'APP_IPHONE_67').map((s) => s.checksum), wanted);
    assert.equal(fake.shotsOf('it', 'APP_IPAD_PRO_3GEN_129').length, 7);});

test('when no version is editable one is created with the newest build, release type after approval; a dry run only says so', async () => {
    const dry = new FakeApple({ versions: [LIVE], infos: [{ id: 'info-live', state: 'READY_FOR_DISTRIBUTION' }] });
    const dryResult = await go(dry);
    assert.equal(dryResult.code, 0, dryResult.logs.join('\n'));
    assert.equal(dry.writes.length, 0);
    assert.ok(dryResult.logs.some((l) => l.startsWith('version 1.152.3 would be created')));
    const fake = new FakeApple({ versions: [LIVE], infos: [{ id: 'info-live', state: 'READY_FOR_DISTRIBUTION' }] });
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    const created = writesOf(fake, 'POST').find((w) => w.path === '/v1/appStoreVersions');
    assert.deepEqual(created.body.data.attributes, { platform: 'IOS', versionString: '1.152.3', releaseType: 'AFTER_APPROVAL' });
    assert.equal(writesOf(fake, 'POST').filter((w) => w.path === '/v1/appStoreVersions').length, 1);
});

test('an editable version is reused: no version is created', async () => {
    const fake = new FakeApple({ versions: [LIVE, EDITABLE] });
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0);
    assert.equal(writesOf(fake, 'POST').filter((w) => w.path === '/v1/appStoreVersions').length, 0);
});

test('a review that is open refuses --apply and writes nothing; a dry run reports it and succeeds', async () => {
    const waiting = { versions: [LIVE, { ...EDITABLE, state: 'WAITING_FOR_REVIEW' }], submissions: [{ id: 's1', state: 'WAITING_FOR_REVIEW' }] };
    const fake = new FakeApple(waiting);
    const applied = await go(fake, { apply: true });
    assert.equal(applied.code, 1);
    assert.ok(applied.logs.some((l) => l.startsWith('refused: a review is open')));
    assert.equal(fake.writes.length, 0);
    assert.equal((await go(new FakeApple(waiting))).code, 0);
});

test('a read-back difference fails the run', async () => {
    const fake = new FakeApple();
    fake.ignoreText.add('de-DE');
    fake.infoLocs.push({ id: 'old-de', parent: 'info-1', attributes: { locale: 'de-DE', name: 'Alt', subtitle: 'Alt' } });
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 1);
    assert.ok(result.logs.some((l) => l.startsWith('problem: de-DE: still differs after writing')));
});

test('an interrupted run can be run again: no duplicates, and the end state reads back equal', async () => {
    const fake = new FakeApple();
    let sent = 0;
    const flaky = async () => {
        if (++sent === 40) throw new Error('the part at 0 was not sent (TypeError)');
    };
    await assert.rejects(go(fake, { apply: true, upload: flaky }), /was not sent/);
    const second = await go(fake, { apply: true });
    assert.equal(second.code, 0, second.logs.join('\n'));
    assert.equal(fake.shots.length, 23 * 14);
    const checksums = fake.shots.map((s) => `${s.parent}:${s.checksum}`);
    assert.equal(new Set(checksums).size, checksums.length);
    fake.writes.length = 0;
    const third = await go(fake, { apply: true });
    assert.equal(third.code, 0);
    assert.equal(fake.writes.length, 0);
});

test('it never submits for review, cancels a review or deletes a version', async () => {
    const fake = new FakeApple({ versions: [LIVE], infos: [{ id: 'info-live', state: 'READY_FOR_DISTRIBUTION' }] });
    await go(fake, { apply: true });
    assert.ok(fake.writes.every((w) => !/reviewSubmission|appStoreVersionSubmissions|submit/i.test(w.path)));
    assert.ok(writesOf(fake, 'DELETE').every((w) => w.path.startsWith('/v1/appScreenshots/')));
    const source = readFileSync(new URL('./asc-listing.mjs', import.meta.url), 'utf8');
    assert.ok(!/'(POST|PATCH|DELETE)', '\/v1\/(reviewSubmissions|appStoreVersions\/)/.test(source));
});

test('the store-write list names this script with --apply for Apple', () => {
    const list = JSON.parse(readFileSync(new URL('../../.claude/store-writes.json', import.meta.url), 'utf8'));
    const entry = list.scripts.find((e) => e.path === '.github/scripts/asc-listing.mjs');
    assert.deepEqual(entry, { path: '.github/scripts/asc-listing.mjs', flags: ['--apply'], stores: ['apple'] });
});

test('a dry run on an app with no version at all is refused, not a TypeError', async () => {
    const fake = new FakeApple({ versions: [] });
    const result = await go(fake);
    assert.ok(result.logs.some((l) => l.startsWith('refused:') && l.includes('no version at all')), result.logs.join('\n'));
});

// ---------------------------------------------------------------- the privacy policy link and the fields Apple requires

const infoOf = (fake, locale) => fake.infoLocs.find((l) => l.attributes.locale === locale).attributes;

test('every language, new or existing, ends with the privacy policy link of the list', async () => {
    const fake = await filled();
    assert.ok(LIST.privacyPolicyUrl, 'asc-listing.json has no privacyPolicyUrl');
    for (const locale of LOCALES) assert.equal(infoOf(fake, locale).privacyPolicyUrl, LIST.privacyPolicyUrl, locale);
});

test('an existing language that lacks the link or holds another one is updated, and nothing else is written', async () => {
    const fake = await filled();
    infoOf(fake, 'hi').privacyPolicyUrl = null;
    infoOf(fake, 'de-DE').privacyPolicyUrl = 'https://elsewhere.test/privacy';
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.deepEqual(fake.writes.map((w) => w.body.data.attributes), [{ privacyPolicyUrl: LIST.privacyPolicyUrl }, { privacyPolicyUrl: LIST.privacyPolicyUrl }]);
});

test('the read-back never says ok while a page lacks something Apple requires, listed locale or not', async () => {
    const fake = await filled();
    fake.infoLocs.push({ id: 'extra-info', parent: 'info-1', attributes: { locale: 'el', name: 'Dino', privacyPolicyUrl: null } });
    fake.versionLocs.push({ id: 'extra-version', parent: EDITABLE.id, attributes: { locale: 'el', description: 'd', keywords: '', supportUrl: 'https://s.test', whatsNew: null } });
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 1);
    assert.ok(result.logs.includes('problem: el: app info lacks privacyPolicyUrl, which Apple requires for review'), result.logs.join('\n'));
    assert.ok(result.logs.includes('problem: el: version texts lack keywords, whatsNew, which Apple requires for review'), result.logs.join('\n'));
    assert.ok(!result.logs.some((l) => l.includes('read back ok')));
});

test('the live app info is never read for its languages nor written', async () => {
    const fake = new FakeApple({ infos: [{ id: 'info-live', state: 'READY_FOR_SALE' }, { id: 'info-1', state: 'PREPARE_FOR_SUBMISSION' }] });
    fake.infoLocs.push({ id: 'live-en', parent: 'info-live', attributes: { locale: 'en-US', name: 'Old', privacyPolicyUrl: null } });
    const reads = [];
    const get = fake.get;
    fake.get = (path) => (reads.push(path), get(path));
    const result = await go(fake, { apply: true });
    assert.equal(result.code, 0, result.logs.join('\n'));
    assert.ok(!reads.some((path) => path.startsWith('/v1/appInfos/info-live/')));
    assert.ok(!fake.writes.some((w) => w.path.endsWith('/live-en') || JSON.stringify(w.body ?? {}).includes('info-live')));
});
