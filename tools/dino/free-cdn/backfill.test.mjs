// Slice 570 item 3: node --test tools/dino/free-cdn/backfill.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';

import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { r2Rest, readContentAccess, runBackfill as run, sameObject, wantedKeys } from './backfill.mjs';

const ACCOUNT = 'acct';
const ID_FREE = 'a'.repeat(32);
const ID_PAID = 'b'.repeat(32);
/** runBackfill with the content book.json map saying the free story is free, unless a test passes its own map. */
const runBackfill = (args) => run({ contentAccess: new Map([[ID_FREE, 'free'], [ID_PAID, 'paid']]), ...args });
const PRIVATE = 'readthestupidtext-downloads';
const PUBLIC = 'dino-free-files';
const key = (id, name) => `dinoreader/stories/${id}/${name}`;
const meta = (fields) => JSON.stringify(fields);

/** A fake R2 REST API holding `buckets` ({bucket: {key: {text|size, etag}}}); every write is recorded. */
function fakeR2(buckets, { failPut = [] } = {}) {
  const writes = [];
  const fetchFn = async (url, init = {}) => {
    if (init.method === 'PUT' && failPut.some((name) => decodeURIComponent(url).endsWith(name))) return new Response('{}', { status: 413 });
    const match = /\/r2\/buckets\/([^/]+)\/objects(?:\/(.+?))?(?:\?(.*))?$/.exec(url);
    const [, bucket, rawKey, query] = match;
    const objects = buckets[bucket];
    if (init.method === 'PUT') {
      writes.push({ bucket, key: decodeURIComponent(rawKey), type: init.headers['Content-Type'], size: init.body.length });
      objects[decodeURIComponent(rawKey)] = { size: init.body.length, etag: buckets[PRIVATE][decodeURIComponent(rawKey)].etag ?? 'e' }; // same bytes, same etag, as on R2
      return new Response('{}');
    }
    if (rawKey) {
      const object = objects[decodeURIComponent(rawKey)];
      return object ? new Response(object.text ?? 'x'.repeat(object.size), { headers: { 'content-type': object.type ?? 'application/octet-stream' } }) : new Response('', { status: 404 });
    }
    const prefix = decodeURIComponent(/prefix=([^&]*)/.exec(query)[1]);
    const all = Object.entries(objects).filter(([k]) => k.startsWith(prefix)).map(([k, o]) => ({ key: k, size: o.text?.length ?? o.size, etag: o.etag ?? 'e' }));
    const cursor = /cursor=([^&]*)/.exec(query)?.[1];
    const page = cursor ? all.slice(1) : all.slice(0, 1);
    return new Response(JSON.stringify({ result: page, result_info: cursor || all.length <= 1 ? {} : { cursor: 'next' } }));
  };
  return { writes, rest: r2Rest('token', ACCOUNT, fetchFn, async () => {}) };
}

function store(extraPublic = {}) {
  const freeMeta = meta({ version: 3, audio: { de: { version: 2 } } });
  return {
    [PRIVATE]: {
      [key(ID_FREE, 'meta.json')]: { text: freeMeta.replace('{', '{"access":"free",') },
      [key(ID_FREE, 'cover.jpg')]: { size: 10, etag: 'c', type: 'image/jpeg' },
      [key(ID_FREE, 'story-v3.dino')]: { size: 100, etag: 'p3' },
      [key(ID_FREE, 'story-v2.dino')]: { size: 90, etag: 'p2' },
      [key(ID_FREE, 'story-v1.dino')]: { size: 80, etag: 'p1' },
      [key(ID_FREE, 'audio-de-v2.zip')]: { size: 50, etag: 'a2' },
      [key(ID_FREE, 'audio-de-v1.zip')]: { size: 40, etag: 'a1' },
      [key(ID_FREE, 'listen-de-v2.m4a')]: { size: 30, etag: 'l2' },
      [key(ID_PAID, 'meta.json')]: { text: meta({ version: 1, access: 'paid' }) },
      [key(ID_PAID, 'story-v1.dino')]: { size: 70, etag: 'q1' },
    },
    [PUBLIC]: { ...extraPublic },
  };
}

test('a dry run lists and compares but writes nothing; the paid book and older versions are left out', async () => {
  const { rest, writes } = fakeR2(store());
  const lines = [];
  const result = await runBackfill({ rest, say: (line) => lines.push(line) });
  assert.deepEqual(writes, []);
  assert.equal(result.line, 'copied 5, skipped 0, failed 0, missing 4, books 1');
  assert.equal(lines.at(-1), 'copied 5, skipped 0, failed 0, missing 4, books 1');
  assert.match(lines[0], /dry run/);
});

test('apply copies the cover, the current and one-behind package and audio pack under the same keys, never meta.json, a listening track, an older version or a paid book', async () => {
  const { rest, writes } = fakeR2(store());
  const result = await runBackfill({ rest, apply: true });
  assert.deepEqual(writes.map((write) => write.key).sort(), [
    key(ID_FREE, 'audio-de-v1.zip'), key(ID_FREE, 'audio-de-v2.zip'), key(ID_FREE, 'cover.jpg'), key(ID_FREE, 'story-v2.dino'), key(ID_FREE, 'story-v3.dino'),
  ]);
  assert.ok(writes.every((write) => write.bucket === PUBLIC));
  assert.equal(writes.find((write) => write.key.endsWith('cover.jpg')).type, 'image/jpeg');
  assert.equal(result.copied, writes.length);
});

test('objects already present with the same size and etag are skipped, a different size is copied again', async () => {
  const present = {
    [key(ID_FREE, 'cover.jpg')]: { size: 10, etag: 'c' },
    [key(ID_FREE, 'story-v3.dino')]: { size: 100, etag: 'p3' },
    [key(ID_FREE, 'story-v2.dino')]: { size: 1, etag: 'p2' },
  };
  const { rest, writes } = fakeR2(store(present));
  const result = await runBackfill({ rest, apply: true });
  assert.equal(result.skipped, 2);
  assert.ok(writes.some((write) => write.key.endsWith('story-v2.dino')));
  assert.ok(!writes.some((write) => write.key.endsWith('story-v3.dino')));
});

test('a second run copies nothing', async () => {
  const { rest } = fakeR2(store());
  await runBackfill({ rest, apply: true });
  const second = await runBackfill({ rest, apply: true });
  assert.equal(second.copied, 0);
  assert.equal(second.line, `copied 0, skipped ${second.skipped}, failed 0, missing 4, books 1`);
});

test('the shared rule decides free: "Paid", "PAID", "premium", true, 1 and "Free" are skipped; null and a missing access are free', async () => {
  for (const access of ['Paid', 'PAID', 'premium', true, 1, 'Free']) {
    const data = store();
    data[PRIVATE][key(ID_FREE, 'meta.json')] = { text: meta({ version: 3, access }) };
    const { rest, writes } = fakeR2(data);
    const result = await runBackfill({ rest, apply: true });
    assert.deepEqual(writes, [], `access ${JSON.stringify(access)}`);
    assert.equal(result.books, 0);
  }
  for (const access of [null, undefined]) {
    const data = store();
    data[PRIVATE][key(ID_FREE, 'meta.json')] = { text: meta({ version: 3, access }) };
    const { rest, writes } = fakeR2(data);
    const result = await runBackfill({ rest, apply: true });
    assert.equal(result.books, 1, `access ${JSON.stringify(access)}`);
    assert.ok(writes.length > 0);
  }
});

test('readContentAccess skips a malformed or id-less book.json with a printed reason and goes on', () => {
  const root = mkdtempSync(join(tmpdir(), 'bk-'));
  try {
    const write = (name, text) => { mkdirSync(join(root, name)); writeFileSync(join(root, name, 'book.json'), text); };
    write('good', '{"id":"AbC","access":"paid"}');
    write('bad', '{not json');
    write('noid', '{"access":"free"}');
    const said = [];
    const { access, skipped } = readContentAccess(root, (line) => said.push(line));
    assert.deepEqual([...access], [['abc', 'paid']]);
    assert.equal(skipped, 2);
    assert.equal(said.length, 2);
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test('a book.json that says paid (or anything but free) beats a meta.json that says free; a book.json that says free copies', async () => {
  for (const content of ['paid', 'Free', 'premium']) {
    const { rest, writes } = fakeR2(store());
    const result = await runBackfill({ rest, apply: true, contentAccess: new Map([[ID_FREE, content]]) });
    assert.deepEqual(writes, [], content);
    assert.equal(result.books, 0);
  }
  const { rest, writes } = fakeR2(store());
  await runBackfill({ rest, apply: true, contentAccess: new Map([[ID_FREE, 'free']]) });
  assert.equal(writes.length, 5);
});

test('readContentAccess uses CI accessOf: a book.json with no access (or access null) is paid, only an explicit free is free; a paid duplicate id wins either order', () => {
  const root = mkdtempSync(join(tmpdir(), 'bk-'));
  try {
    const write = (name, text) => { mkdirSync(join(root, name)); writeFileSync(join(root, name, 'book.json'), text); };
    write('noaccess', '{"id":"AA"}');
    write('nullaccess', '{"id":"BB","access":null}');
    write('free', '{"id":"CC","access":"free"}');
    write('dup1', '{"id":"DD","access":"free"}');
    write('dup2', '{"id":"dd","access":"paid"}');
    write('dup3', '{"id":"EE","access":"paid"}');
    write('dup4', '{"id":"ee","access":"free"}');
    const { access } = readContentAccess(root);
    assert.deepEqual([...access].sort(), [['aa', 'paid'], ['bb', 'paid'], ['cc', 'free'], ['dd', 'paid'], ['ee', 'paid']]);
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test('a free-looking meta.json with no book.json entry is skipped and counted, never copied', async () => {
  const lines = [];
  for (const dry of [true, false]) {
    const { rest, writes } = fakeR2(store());
    const result = await runBackfill({ rest, apply: !dry, contentAccess: new Map(), say: (line) => lines.push(line) });
    assert.deepEqual(writes, []);
    assert.equal(result.books, 0);
    assert.equal(result.skipped, 2); // both stories (free-looking and paid) have no entry
  }
  assert.ok(lines.some((line) => line.includes(ID_FREE) && /no content book\.json/.test(line)));
});

test('a book that turns paid between the first read and its copies is left alone', async () => {
  const data = store();
  const { rest, writes } = fakeR2(data);
  let reads = 0;
  const flipping = { ...rest, get: async (bucket, objectKey) => {
    if (objectKey.endsWith('meta.json') && objectKey.includes(ID_FREE) && ++reads === 2) data[PRIVATE][objectKey] = { text: meta({ access: 'paid' }) };
    return rest.get(bucket, objectKey);
  } };
  const result = await runBackfill({ rest: flipping, apply: true });
  assert.deepEqual(writes, []);
  assert.equal(result.books, 1);
});

test('one failing object is counted and reported, the run goes on to the other objects and the summary line still prints', async () => {
  const fake = fakeR2(store(), { failPut: ['story-v3.dino'] });
  const lines = [];
  const result = await runBackfill({ rest: fake.rest, apply: true, say: (line) => lines.push(line) });
  assert.equal(result.failed, 1);
  assert.equal(result.copied, 4);
  assert.equal(lines.at(-1), 'copied 4, skipped 0, failed 1, missing 4, books 1');
  assert.ok(lines.some((line) => /failed .*story-v3\.dino.*413/.test(line)));
});

test('the object key is one encoded path segment', async () => {
  const seen = [];
  const rest = r2Rest('token', ACCOUNT, async (url) => { seen.push(url); return new Response('x'); }, async () => {});
  await rest.get(PRIVATE, 'dinoreader/stories/x/cover.jpg');
  assert.match(seen[0], /\/objects\/dinoreader%2Fstories%2Fx%2Fcover\.jpg$/);
});

test('missing keys are counted in the summary line', async () => {
  const data = store();
  delete data[PRIVATE][key(ID_FREE, 'story-v2.dino')];
  const { rest } = fakeR2(data);
  const result = await runBackfill({ rest });
  assert.equal(result.missing, 5);
  assert.match(result.line, /missing 5,/);
});

test('429 and 5xx answers are tried 3 times with a backoff, then the status is reported', async () => {
  const sleeps = [];
  let calls = 0;
  const flaky = r2Rest('token', ACCOUNT, async () => (++calls < 3 ? new Response('', { status: 429 }) : new Response('{"result":[]}')), async (ms) => sleeps.push(ms));
  assert.deepEqual(await flaky.list(PRIVATE, 'p'), []);
  assert.equal(calls, 3);
  assert.equal(sleeps.length, 2);
  calls = 0;
  const dead = r2Rest('token', ACCOUNT, async () => { calls++; return new Response('', { status: 503 }); }, async () => {});
  await assert.rejects(dead.list(PRIVATE, 'p'), /answered 503/);
  assert.equal(calls, 3);
});

test('wantedKeys and sameObject: audio one behind, no listen track, multipart etags compare by size', () => {
  const keys = wantedKeys(ID_FREE, meta({ version: 1, audio: { de: { version: 1, listenSeconds: 5 } } }));
  assert.ok(keys.includes(key(ID_FREE, 'audio-de-v1.zip')));
  assert.ok(!keys.some((k) => k.includes('listen-') || k.endsWith('meta.json') || k.includes('v0')));
  assert.equal(sameObject({ size: 5, etag: 'a-2' }, { size: 5, etag: 'b' }), true);
  assert.equal(sameObject({ size: 5, etag: 'a' }, { size: 5, etag: 'b' }), false);
  assert.equal(sameObject({ size: 5, etag: 'a' }, undefined), false);
});

test('an API error stops the run with the status', async () => {
  const rest = r2Rest('token', ACCOUNT, async () => new Response('{}', { status: 403 }), async () => {});
  await assert.rejects(runBackfill({ rest }), /listing readthestupidtext-downloads answered 403/);
});
