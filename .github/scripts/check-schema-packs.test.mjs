// Slice 718 item 1: the release gate for sound packs. No network: the list is passed in.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { check, problems, supports, versionIn } from './check-schema-packs.mjs';

const pack = (version, compatible) => ({ version: 3, ...(version ? { 'Schema-version': version } : {}), ...(compatible ? { 'Compatibility-Schema-Versions': compatible } : {}) });
const list = (audio) => ({ stories: [{ id: 'book-a', audio }] });

test('the version is read from the source', () => {
  assert.equal(versionIn('public const int Version = 2;'), 2);
  assert.equal(versionIn('nothing'), null);
});

test('a schema with no packs fails', () => {
  assert.match(problems({ stories: [{ id: 'a' }, { id: 'b', audio: null }] }, 3)[0], /no sound pack/);
});

test('an unpublished pack fails and is named; passes once published', () => {
  const before = problems(list({ en: pack(2), fa: pack(3) }), 3);
  assert.equal(before.length, 1);
  assert.match(before[0], /book-a\/en/);
  assert.doesNotMatch(before[0], /book-a\/fa/);
  assert.deepEqual(problems(list({ en: pack(3), fa: pack(3) }), 3), []);
});

test('the compatibility list counts', () => {
  assert.deepEqual(problems(list({ en: pack(2, [3]) }), 3), []);
  assert.equal(problems(list({ en: pack(2, [1]) }), 3).length, 1);
});

test('missing fields mean version 1', () => {
  assert.equal(supports({ version: 1 }, 1), true);
  assert.equal(supports({ version: 1 }, 2), false);
  assert.equal(supports(undefined, 2), false);
});

test('an empty or malformed list fails', () => {
  assert.equal(problems({ stories: [] }, 2).length, 1);
  assert.equal(problems({}, 2).length, 1);
  assert.equal(problems(null, 2).length, 1);
  assert.equal(problems(list({ en: pack(2) }), null).length, 1);
});

test('a failed or malformed read fails', async () => {
  const source = 'public const int Version = 2;';
  assert.match((await check({ source, read: async () => { throw new Error('HTTP 503'); } }))[0], /could not be read: HTTP 503/);
  assert.equal((await check({ source, read: async () => 'junk' })).length, 1);
  assert.deepEqual(await check({ source, read: async () => list({ en: pack(2) }) }), []);
});
