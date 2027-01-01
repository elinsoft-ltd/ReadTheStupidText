// Run: node --test .github/scripts/first-app-schemas.test.mjs (Slice 806 A5). Fakes only: no bucket is read or written, no workflow runs.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { FIRST_APPS_KEY, SEED, parseFirstApps, recordFirstApp, withFirstApp } from './first-app-schemas.mjs';
import { neededSchemas, planOf } from '../../worker/book-editions.ts';

function fakeLive(text) {
    const state = { text, writes: [] };
    return { state, readLive: () => state.text, writeLive: (next) => { state.writes.push(next); state.text = next; } };
}

test('a release that is not out writes nothing', () => {
    const live = fakeLive(null);
    assert.equal(recordFirstApp({ schema: 5, version: '1.160.0', released: false, ...live }), 'skipped');
    assert.deepEqual(live.state.writes, []);
});

test('a new schema is added with its version; an existing entry is never moved', () => {
    const live = fakeLive(JSON.stringify(SEED));
    assert.equal(recordFirstApp({ schema: 5, version: '1.160.0', released: true, ...live }), 'written');
    assert.deepEqual(JSON.parse(live.state.writes[0]), { ...SEED, 5: '1.160.0' });
    assert.equal(recordFirstApp({ schema: 4, version: '1.170.0', released: true, ...live }), 'unchanged');
    assert.equal(live.state.writes.length, 1, 'schema 4 keeps 1.152.6');
});

test('a missing file is created with the release\'s own entry; with --seed it holds the four of the slice too', () => {
    const one = fakeLive(null);
    assert.equal(recordFirstApp({ schema: 4, version: '1.152.6', released: true, ...one }), 'written');
    assert.deepEqual(JSON.parse(one.state.writes[0]), { 4: '1.152.6' });
    const seeded = fakeLive(null);
    recordFirstApp({ schema: 4, version: '1.153.0', released: true, seed: true, ...seeded });
    assert.deepEqual(JSON.parse(seeded.state.writes[0]), SEED);
});

test('an unreadable file or bucket is never overwritten from a guess (decision 13)', () => {
    const broken = fakeLive('{not json');
    assert.equal(recordFirstApp({ schema: 5, version: '1.160.0', released: true, ...broken }), 'unreadable');
    assert.deepEqual(broken.state.writes, []);
    const down = { readLive: () => { throw new Error('R2 down'); }, writeLive: () => assert.fail('must not write') };
    assert.equal(recordFirstApp({ schema: 5, version: '1.160.0', released: true, ...down }), 'unreadable');
    assert.equal(recordFirstApp({ schema: 5, version: 'soon', released: true, ...fakeLive(null) }), 'unreadable');
    assert.equal(parseFirstApps('[1,2]'), null);
    assert.deepEqual(parseFirstApps('{"1":"1.2.3","x":"1.0.0","2":"junk"}'), { 1: '1.2.3' });
});

test('the Worker reads what this writes: a missing or unreadable file keeps every older schema needed, the seeded one follows the minimums', () => {
    const minimums = ['1.140.4', '1.140.4', '1.149.0'];
    assert.deepEqual(neededSchemas(planOf(null, minimums)), [1, 2, 3, 4], 'no file');
    assert.deepEqual(neededSchemas(planOf(SEED, minimums)), [1, 2, 3, 4]);
    assert.deepEqual(neededSchemas(planOf(withFirstApp(SEED, 5, '1.160.0'), ['1.161.0', '1.161.0', '1.161.0'])), [5]);
    assert.equal(FIRST_APPS_KEY, JSON.parse(JSON.stringify({ k: FIRST_APPS_KEY })).k);
});

test('the release workflow runs it only after the release is published, and never with a flag that writes a seed', () => {
    const yml = readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
    const job = yml.slice(yml.indexOf('  record-reader-schema:'), yml.indexOf('  store-submit-dino:'));
    assert.match(job, /needs\.release-publish-dino\.outputs\.released == 'true'/);
    assert.match(job, /first-app-schemas\.mjs/);
    assert.doesNotMatch(job, /--seed/);
});
