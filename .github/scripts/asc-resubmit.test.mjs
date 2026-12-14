// Slice 640 item 64: the resubmit and place-creative modes, against a fake App Store Connect client (no network).
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

import { parseArgs, place, resubmit } from './asc-resubmit.mjs';

const ok = (data) => ({ status: 200, ok: true, json: { data } });
const conflict = { status: 409, ok: false, json: { errors: [{ detail: 'not allowed' }] } };

/** A client that answers GETs from `reads` (by path prefix), records writes and refuses the writes `refuse` picks. */
function fakeAsc(reads, refuse = () => false) {
    const writes = [];
    const write = (method) => async (path, body) => {
        writes.push([method, path, body]);
        return refuse(method, path, body) ? conflict : ok({});
    };
    return {
        writes,
        get: async (path) => ok(reads.find(([prefix]) => path.startsWith(prefix))?.[1] ?? []),
        post: write('POST'),
        patch: write('PATCH'),
        delete: write('DELETE'),
    };
}

const SUBMISSION = [
    ['/v1/reviewSubmissions?', [{ id: 's1' }]],
    ['/v1/reviewSubmissions/s1/items', [{ id: 'i1', attributes: { state: 'REJECTED' } }, { id: 'i2', attributes: { state: 'ACCEPTED' } }]],
];
const quiet = () => {};

test('resubmit resolves the rejected items, then submits the same submission', async () => {
    const asc = fakeAsc(SUBMISSION);
    await resubmit(asc, 'app', { apply: true, log: quiet });
    assert.deepEqual(asc.writes.map(([method, path]) => `${method} ${path}`), ['PATCH /v1/reviewSubmissionItems/i1', 'PATCH /v1/reviewSubmissions/s1']);
    assert.equal(asc.writes[0][2].data.attributes.resolved, true);
    assert.equal(asc.writes[1][2].data.attributes.submitted, true);
});

test('a dry run writes nothing and says new items need a second submission', async () => {
    const asc = fakeAsc(SUBMISSION);
    const lines = [];
    await resubmit(asc, 'app', { apply: false, log: (line) => lines.push(line) });
    assert.equal(asc.writes.length, 0);
    assert.match(lines.join('\n'), /second one/);
});

const placement = (id, image) => ({ id, attributes: { placementType: 'T', placementGroup: 'DEFAULT_PROFILE' }, relationships: { image: { data: { id: image } } } });
const VERSION = [
    ['/v1/apps/app/appStoreVersions', [{ id: 'v1', attributes: { appStoreState: 'REJECTED' } }]],
    ['/v1/appStoreVersions/v1/appStoreVersionLocalizations', [{ id: 'l1', attributes: { locale: 'en-US' } }]],
    ['/v1/appStoreVersionLocalizations/l1/placements', [placement('p1', 'old')]],
];
const OPTIONS = { type: 'T', group: 'DEFAULT_PROFILE', image: 'new', locale: null, apply: true };

test('place deletes the old placement, then posts the new image', async () => {
    const asc = fakeAsc(VERSION);
    await place(asc, 'app', OPTIONS, quiet);
    assert.deepEqual(asc.writes.map(([method, path]) => `${method} ${path}`), ['DELETE /v1/appAssetLibraryPlacements/p1', 'POST /v1/appAssetLibraryPlacements']);
    assert.equal(asc.writes[1][2].data.relationships.image.data.id, 'new');
});

test('a refused new placement puts the old image back and fails', async () => {
    const asc = fakeAsc(VERSION, (method, _path, body) => method === 'POST' && body.data.relationships.image.data.id === 'new');
    await assert.rejects(place(asc, 'app', OPTIONS, quiet), /old image was put back/);
    assert.equal(asc.writes.at(-1)[2].data.relationships.image.data.id, 'old');
});

test('a restore that also fails names the localisation, both failures and the old image', async () => {
    const asc = fakeAsc(VERSION, (method) => method === 'POST');
    await assert.rejects(place(asc, 'app', OPTIONS, quiet), /en-US: .*not allowed.*old image old back also failed: .*not allowed/);
});

test('a type that holds several images is refused before anything is deleted', async () => {
    const several = [...VERSION.slice(0, 2), ['/v1/appStoreVersionLocalizations/l1/placements', [placement('p1', 'old'), placement('p2', 'other')]]];
    for (const apply of [true, false]) {
        const asc = fakeAsc(several);
        await assert.rejects(place(asc, 'app', { ...OPTIONS, apply }, quiet), /holds 2 images \(old,other\)/);
        assert.equal(asc.writes.length, 0);
    }
});

// The store-publish guard reads a script with its imports: store-products.mjs would make this read as a Microsoft write.
test('the guard can tell this is an Apple script: no store-products import, literal write methods', () => {
    const source = readFileSync(new URL('./asc-resubmit.mjs', import.meta.url), 'utf8');
    assert.doesNotMatch(source, /from '\.\/store-products/);
    assert.match(source, /writeOrThrow\(asc, 'PATCH', `\/v1\/reviewSubmissions\//);
});

test('an unknown flag or a missing value never runs', () => {
    assert.throws(() => parseArgs(['resubmit', '--app', 'dino', '--yes']), /Unknown or incomplete/);
    assert.throws(() => parseArgs(['place', '--app', 'dino']), /needs --type and --image/);
    assert.equal(parseArgs(['resubmit', '--app', 'dino']).apply, false);
});
