// Slice 718 item 1: the release gate for sound packs. No network: the list is passed in.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { RETRY_TRIES, RETRY_WAIT_MS, check, checkWithRetry, problems, supports, versionIn } from './check-schema-packs.mjs';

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

// Slice 800 B2: the gate asks again once a minute for up to 30 minutes.
test('the gate asks a list that becomes complete again, and stops as soon as it is complete', async () => {
  const source = 'public const int Version = 2;';
  const answers = [list({ en: pack(1), fa: pack(2) }), list({ en: pack(1), fa: pack(2) }), list({ en: pack(2), fa: pack(2) })];
  const waits = [];
  const seen = [];
  const found = await checkWithRetry({ source, read: async () => answers.shift(), sleep: async (ms) => waits.push(ms), progress: (attempt, now) => seen.push([attempt, now.length]) });
  assert.deepEqual(found, []);
  assert.deepEqual(waits, [RETRY_WAIT_MS, RETRY_WAIT_MS], 'two failed asks, two waits of a minute');
  assert.deepEqual(seen, [[1, 1], [2, 1]]);
  assert.equal(answers.length, 0);
});

test('the gate fails after 30 minutes of asking and names the packs still missing', async () => {
  const source = 'public const int Version = 2;';
  let asks = 0;
  let waited = 0;
  const found = await checkWithRetry({ source, read: async () => { asks += 1; return list({ en: pack(1), fa: pack(2) }); }, sleep: async (ms) => { waited += ms; } });
  assert.equal(found.length, 1);
  assert.match(found[0], /book-a\/en/);
  assert.doesNotMatch(found[0], /book-a\/fa/);
  assert.equal(asks, RETRY_TRIES);
  assert.equal(waited, 30 * 60_000, 'a minute between each of the 31 asks: 30 minutes in all');
});

test('a list that cannot be read is asked again too, and the failure says so when it never can', async () => {
  const source = 'public const int Version = 2;';
  let asks = 0;
  const flaky = await checkWithRetry({ source, read: async () => { asks += 1; if (asks < 3) throw new Error('HTTP 503'); return list({ en: pack(2) }); }, sleep: async () => {} });
  assert.deepEqual(flaky, []);
  const never = await checkWithRetry({ source, tries: 4, read: async () => { throw new Error('HTTP 503'); }, sleep: async () => {} });
  assert.match(never[0], /could not be read: HTTP 503/);
});

test('a list that is complete at once is asked once and never waited for', async () => {
  let waited = false;
  assert.deepEqual(await checkWithRetry({ source: 'public const int Version = 2;', read: async () => list({ en: pack(2) }), sleep: async () => { waited = true; } }), []);
  assert.equal(waited, false);
});

test('a failed or malformed read fails', async () => {
  const source = 'public const int Version = 2;';
  assert.match((await check({ source, read: async () => { throw new Error('HTTP 503'); } }))[0], /could not be read: HTTP 503/);
  assert.equal((await check({ source, read: async () => 'junk' })).length, 1);
  assert.deepEqual(await check({ source, read: async () => list({ en: pack(2) }) }), []);
});
