// Run: node --test .github/scripts/older-editions.test.mjs (Slice 806 A6: older editions for the fill). Made-up books only; the content repo is a small git repo the tests make.
// Nothing here writes to a bucket: the "bucket" is a fake, and the fill command is only run without --apply.
import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { fakeBucket, filledTables, quietly, sqliteD1 } from '../../worker/book-list-support.mjs';
import { serveObject } from '../../worker/downloads.ts';
import { handleStories } from '../../worker/stories.ts';
import { applyFill, planFill, reportLines } from './fill-editions.mjs';
import { groupListing, heldFromJson, heldOfListing, listHeldFromBucket, olderIds, planOlderEditions, readStates, stateOf, stemsById } from './older-editions.mjs';

const ID = 'a'.repeat(32);
const NOW = '2027-01-01T12:00:00.000Z';
const SCRIPT = fileURLToPath(new URL('./fill-editions.mjs', import.meta.url));
const ALLOWED = [1, 2, 3, 4];

const newPack = (version, schema, older) => ({ version, bytes: 10 + version, 'Schema-version': schema, 'Compatibility-Schema-Versions': older });
const oldPack = (version) => ({ version, bytes: 10 + version, 'Schema-version': 1, 'Compatibility-Schema-Versions': [] });
/** Today's book: version 3; schema 1 reads neither language, schema 2 only English, 3 and 4 both. */
const LIVE_META = { schemaVersion: 1, title: 'Moon Fox', language: 'en', version: 3, pageCount: 8, minutes: 4, added: '2020-01-10', addedAt: '2020-01-10T10:00:00.000Z', access: 'free', bytes: 1000, audio: { en: newPack(3, 4, [2, 3]), fa: newPack(3, 4, [3]) } };
const LIVE_ITEM = { id: ID, title: 'Moon Fox', version: 3, schemaVersion: 1, access: 'free', bytes: 1000, audio: LIVE_META.audio };
const HELD = (names) => heldOfListing(names.map((name) => ({ name, size: 500 })));
const ALL_FILES = ['story-v1.dino', 'story-v3.dino', 'audio-en-v1.zip', 'audio-en-v3.zip', 'audio-fa-v1.zip', 'audio-fa-v3.zip'];

function git(repo, args, time) {
  const env = { ...process.env, GIT_AUTHOR_NAME: 't', GIT_AUTHOR_EMAIL: 't@x.test', GIT_COMMITTER_NAME: 't', GIT_COMMITTER_EMAIL: 't@x.test', ...(time ? { GIT_AUTHOR_DATE: time, GIT_COMMITTER_DATE: time } : {}) };
  const run = spawnSync('git', ['-C', repo, ...args], { encoding: 'utf8', env });
  assert.equal(run.status, 0, run.stderr);
}

/** A content repo: `moon/book.json` and `moon/audio-cast.json` at two commits: version 1 with reader-1 packs (no `schema` field), then version 3 with reader-4 packs. */
function contentRepo() {
  const repo = mkdtempSync(join(tmpdir(), 'older-editions-'));
  git(repo, ['init', '-q', '-b', 'main']);
  mkdirSync(join(repo, 'moon'));
  const commit = (version, packs, time) => {
    writeFileSync(join(repo, 'moon', 'book.json'), JSON.stringify({ id: ID, version }));
    writeFileSync(join(repo, 'moon', 'audio-cast.json'), JSON.stringify({ audioPacks: packs }));
    git(repo, ['add', '-A']);
    git(repo, ['commit', '-q', '-m', `v${version}`], time);
  };
  commit(1, { en: { version: 1, hash: 'h', bytes: 11 }, fa: { version: 1, hash: 'h', bytes: 11 } }, '2026-11-01T10:00:00Z');
  commit(3, { en: { version: 3, hash: 'h', bytes: 13, schema: { 'Schema-version': 4, 'Compatibility-Schema-Versions': [2, 3] } }, fa: { version: 3, hash: 'h', bytes: 13, schema: { 'Schema-version': 4, 'Compatibility-Schema-Versions': [3] } } }, '2026-12-15T10:00:00Z');
  return repo;
}

function withRepo(fn) {
  const repo = contentRepo();
  try {
    return fn(repo);
  } finally {
    rmSync(repo, { recursive: true, force: true });
  }
}

test('the files a folder holds are read from its listing, a saved file and the bucket API (GET only, every page)', async () => {
  const held = heldOfListing([{ name: 'story-v2.dino', size: 7 }, { name: 'audio-fa-v2.zip' }, { name: 'preview-v2.dino' }, { name: 'preview-audio-fa-v2.zip' }, { name: 'edition-20270101T100000Z.json' }, { name: 'meta.json' }]);
  assert.equal(held.packages.get(2), 7);
  assert.deepEqual([...held.audio.fa], [2]);
  assert.deepEqual(held.editions, ['20270101T100000Z']);
  assert.throws(() => heldFromJson([]), /object/);
  assert.throws(() => heldFromJson({ [ID]: [{ size: 1 }] }), /not a list/);
  const calls = [];
  const fetchFn = async (url, init) => {
    calls.push({ url, method: init?.method ?? 'GET' });
    const second = url.includes('cursor=next');
    return { ok: true, status: 200, json: async () => ({ result: second ? [{ key: `dinoreader/stories/${ID}/audio-en-v1.zip`, size: 5 }] : [{ key: `dinoreader/stories/${ID}/story-v1.dino`, size: 9 }, { key: 'dinoreader/reader-schemas/first-apps.json', size: 1 }], result_info: { cursor: second ? '' : 'next' } }) };
  };
  const listing = await listHeldFromBucket({ CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'acc' }, fetchFn);
  assert.deepEqual(listing, { [ID]: [{ name: 'story-v1.dino', size: 9 }, { name: 'audio-en-v1.zip', size: 5 }] });
  assert.deepEqual(calls.map((call) => call.method), ['GET', 'GET']);
  assert.match(calls[0].url, /readthestupidtext-downloads/);
  await assert.rejects(listHeldFromBucket({ CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'acc' }, async () => ({ ok: false, status: 500 })), /answered 500/);
  await assert.rejects(listHeldFromBucket({}, fetchFn), /CLOUDFLARE_API_TOKEN/);
  assert.deepEqual(groupListing([{ key: 'x/y', size: 1 }]), {});
});

test('the committed records of the content repo history give the states, a record with no schema is reader 1', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  assert.deepEqual(states.map((state) => state.version), [3, 1]);
  assert.deepEqual(states[1].audio.en, { version: 1, bytes: 11, 'Schema-version': 1, 'Compatibility-Schema-Versions': [] });
  assert.deepEqual(states[0].audio.fa['Compatibility-Schema-Versions'], [3]);
  assert.deepEqual(stemsById(repo), { [ID]: 'moon' });
  assert.deepEqual(readStates(repo, 'no-such-book'), []);
  assert.equal(stateOf({ sha: 's', time: 't' }, '{"version":1}', 'not json'), null);
}));

test('an older state every file of which is held becomes an older edition that only schema 1 is given; today\'s edition is kept for the others', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  const plan = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: HELD(ALL_FILES) }, stems: { [ID]: 'moon' }, states: () => states });
  assert.equal(plan[0].older.length, 1);
  const [one] = plan[0].older;
  assert.equal(one.edition.version, 1);
  assert.deepEqual(Object.keys(one.edition.audio), ['en', 'fa']);
  assert.equal(one.edition.bytes, 500);
  assert.ok(one.id < '20270101T120000Z', 'older than today\'s edition');
  assert.equal(one.id, '20261101T100000Z');
  assert.deepEqual(plan[0].unreadable.map(({ language, schema, why }) => [language, schema, why]), [['fa', 2, 'no older record reads it']]);
}));

test('files that are not all held: nothing is planned, and the list of what is left says which file', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  const held = HELD(ALL_FILES.filter((name) => name !== 'audio-fa-v1.zip'));
  const [book] = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: held }, stems: { [ID]: 'moon' }, states: () => states });
  assert.deepEqual(book.older, []);
  const schemaOne = book.unreadable.filter(({ schema }) => schema === 1);
  assert.deepEqual(schemaOne.map(({ language }) => language), ['en', 'fa']);
  assert.ok(schemaOne.every(({ why }) => why === 'files not held: audio-fa-v1.zip'));
}));

test('a paid book needs its preview files too: a state without them is never planned', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  const paid = { ...LIVE_ITEM, access: 'paid', previewUrl: '/p', previewAudio: { en: { version: 3 }, fa: { version: 3 } } };
  const base = { now: NOW, stems: { [ID]: 'moon' }, states: () => states };
  const without = planFill({ stories: [paid] }, ALLOWED, null, { ...base, held: { [ID]: HELD(ALL_FILES) } })[0];
  assert.deepEqual(without.older, []);
  assert.match(without.unreadable.find(({ schema }) => schema === 1).why, /preview-v1\.dino/);
  const preview = ['preview-v1.dino', 'preview-audio-en-v1.zip', 'preview-audio-fa-v1.zip'];
  const whole = planFill({ stories: [paid] }, ALLOWED, null, { ...base, held: { [ID]: HELD([...ALL_FILES, ...preview]) } })[0];
  assert.deepEqual(whole.older[0].edition.preview, { version: 1, audio: { en: 1, fa: 1 } });
}));

test('a book, or a state, that is missing is never guessed: each copy is listed with its reason', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  const none = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: {}, stems: { [ID]: 'moon' }, states: () => states })[0];
  assert.ok(none.unreadable.length > 0 && none.unreadable.every(({ why }) => /no folder/.test(why)));
  const noBook = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: HELD(ALL_FILES) }, stems: {}, states: () => states })[0];
  assert.ok(noBook.unreadable.every(({ why }) => /no book with this id/.test(why)));
  const noRecord = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: HELD(ALL_FILES) }, stems: { [ID]: 'moon' }, states: () => [] })[0];
  assert.ok(noRecord.unreadable.every(({ why }) => /no record/.test(why)));
  const fine = planFill({ stories: [{ ...LIVE_ITEM, audio: { en: newPack(3, 4, [1, 2, 3]) } }] }, ALLOWED, null, { now: NOW, held: {}, stems: {}, states: () => [] })[0];
  assert.deepEqual(fine.unreadable, [], 'every schema reads it: nothing is asked of the folder');
}));

test('an older edition\'s id sorts older than today\'s and than every edition the folder already holds, one second apart', () => {
  assert.deepEqual(olderIds(['2026-12-15T10:00:00Z', '2026-11-01T10:00:00Z'], '2027-01-01T12:00:00.000Z'), ['20261215T100000Z', '20261101T100000Z']);
  assert.deepEqual(olderIds(['2027-02-01T00:00:00Z', '2027-02-01T00:00:00Z'], '2027-01-01T12:00:00.000Z'), ['20270101T115959Z', '20270101T115958Z']);
  assert.deepEqual(olderIds(['2026-12-15T10:00:00Z'], '2026-10-01T00:00:00.000Z'), ['20260930T235959Z'], 'older than an edition already in the folder');
});

test('planOlderEditions never writes an older edition no allowed schema would be given', () => {
  const live = { editionFormat: 1, version: 3, formatVersion: 1, bytes: null, hdBytes: null, quickBytes: null, preview: null, audio: { en: newPack(3, 4, [1, 2, 3]) } };
  const states = [{ sha: 's', time: '2026-11-01T10:00:00Z', version: 1, audio: { en: oldPack(1) } }];
  const { write } = planOlderEditions({ id: ID, live, liveId: '20270101T120000Z', paid: false, states, held: HELD(['story-v1.dino', 'audio-en-v1.zip']), allowed: ALLOWED, now: NOW });
  assert.deepEqual(write, [], 'today\'s edition is readable by every schema');
});

test('through the real book update and list: schema 1 gets the older edition, every other schema and "latest" keep today\'s', async () => {
  await withRepoAsync(async (repo) => {
    const names = [...ALL_FILES, 'story-v1.dino'];
    const plan = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: HELD(names) }, stems: { [ID]: 'moon' }, states: () => readStates(repo, 'moon') });
    const written = new Map();
    const folder = mkdtempSync(join(tmpdir(), 'older-editions-out-'));
    try {
      const keys = applyFill(plan, { apply: true, put: (upload) => written.set(upload.name, readFileSync(upload.path, 'utf8')), now: () => NOW, folder });
      assert.equal(keys.length, 2, 'the older edition and today\'s');
    } finally {
      rmSync(folder, { recursive: true, force: true });
    }
    const bucket = fakeBucket(new Map([[ID, LIVE_META]]), () => [...names, ...written.keys()]);
    for (const [name, body] of written) bucket.objects.set(`dinoreader/stories/${ID}/${name}`, body);
    const db = await filledTables(bucket, sqliteD1(), new Date('2027-01-01T13:00:00.000Z'));
    const env = { DOWNLOADS: bucket, STATS: db };
    const story = async (path) => {
      const { value } = await quietly(async () => (await handleStories(new Request(`https://x.test${path}`), env, '', serveObject)).json());
      return value.stories.find((one) => one.id === ID);
    };
    const one = await story('/api/stories?schema=1');
    assert.equal(one.version, 1);
    assert.equal(one.audio.fa.version, 1);
    assert.equal(one.audio.en.version, 1);
    for (const path of ['/api/stories?schema=2', '/api/stories?schema=3', '/api/stories?schema=4', '/api/stories?schema=latest']) {
      const other = await story(path);
      assert.equal(other.version, 3, `${path} keeps today's edition`);
    }
  });
});

test('review 1 #1: a rerun after the fill writes nothing, and --apply without a held-files source is refused', () => withRepo((repo) => {
  const states = readStates(repo, 'moon');
  const held = HELD([...ALL_FILES, 'edition-20270101T120000Z.json', 'edition-20261101T100000Z.json']);
  const plan = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: held }, stems: { [ID]: 'moon' }, states: () => states });
  assert.deepEqual(plan[0].older, []);
  assert.equal(plan[0].haveEditions, true);
  const puts = [];
  const folder = mkdtempSync(join(tmpdir(), 'older-editions-rerun-'));
  try {
    assert.deepEqual(applyFill(plan, { apply: true, put: (upload) => puts.push(upload), now: () => NOW, folder }), []);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
  assert.deepEqual(puts, []);
  const lines = reportLines(plan, false);
  assert.match(lines[0], /^skip a+: the folder already holds edition files/);
  const readable = { ...LIVE_ITEM, audio: { en: newPack(3, 4, [1, 2, 3]) } };
  const sources = (stems) => ({ now: NOW, held: { [ID]: held }, stems, states: () => states });
  for (const stems of [{ [ID]: 'moon' }, {}]) {
    const [book] = planFill({ stories: [readable] }, ALLOWED, null, sources(stems));
    assert.equal(book.haveEditions, true, 'a fully readable book, or one with no stem, is skipped too');
    const sent = [];
    const out = mkdtempSync(join(tmpdir(), 'older-editions-early-'));
    try {
      assert.deepEqual(applyFill([book], { apply: true, put: (upload) => sent.push(upload), now: () => NOW, folder: out }), []);
    } finally {
      rmSync(out, { recursive: true, force: true });
    }
  }
  const fresh = planFill({ stories: [LIVE_ITEM] }, ALLOWED, null, { now: NOW, held: { [ID]: HELD(ALL_FILES) }, stems: { [ID]: 'moon' }, states: () => states });
  const order = [];
  const tmp = mkdtempSync(join(tmpdir(), 'older-editions-order-'));
  try {
    applyFill(fresh, { apply: true, put: (upload) => order.push(upload.name), now: () => NOW, folder: tmp });
  } finally {
    rmSync(tmp, { recursive: true, force: true });
  }
  assert.deepEqual(order, ['edition-20270101T120000Z.json', 'edition-20261101T100000Z.json'], 'today\'s edition goes first');
  const dir = mkdtempSync(join(tmpdir(), 'older-editions-apply-'));
  try {
    writeFileSync(join(dir, 'list.json'), JSON.stringify({ stories: [LIVE_ITEM] }));
    const run = spawnSync(process.execPath, [SCRIPT, '--live-file', join(dir, 'list.json'), '--apply'], { encoding: 'utf8', env: { ...process.env, CLOUDFLARE_API_TOKEN: 't', CLOUDFLARE_ACCOUNT_ID: 'a' } });
    assert.equal(run.status, 1);
    assert.match(run.stderr, /--apply needs --content-repo/);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}));

test('the command without --apply prints the older editions and the list of what is left, writes the report file and needs no token', () => withRepo((repo) => {
  const folder = mkdtempSync(join(tmpdir(), 'older-editions-cli-'));
  try {
    writeFileSync(join(folder, 'list.json'), JSON.stringify({ stories: [LIVE_ITEM] }));
    writeFileSync(join(folder, 'held.json'), JSON.stringify({ [ID]: ALL_FILES.map((name) => ({ name, size: 5 })) }));
    const report = join(folder, 'report.txt');
    const env = { ...process.env, CLOUDFLARE_API_TOKEN: '', CLOUDFLARE_ACCOUNT_ID: '' };
    const args = [SCRIPT, '--live-file', join(folder, 'list.json'), '--content-repo', repo, '--held-file', join(folder, 'held.json'), '--report', report];
    const run = spawnSync(process.execPath, args, { encoding: 'utf8', env });
    assert.equal(run.status, 0, run.stderr);
    assert.match(run.stdout, /would write older edition a+ edition-20261101T100000Z\.json: version 1, languages en fa/);
    assert.match(run.stdout, /no readable copy: book a+ language fa schema 2 \(no older record reads it\)/);
    assert.match(run.stdout, /Dry run: nothing was written/);
    assert.equal(readFileSync(report, 'utf8'), run.stdout);
    const noSource = spawnSync(process.execPath, [SCRIPT, '--live-file', join(folder, 'list.json'), '--content-repo', repo], { encoding: 'utf8', env });
    assert.equal(noSource.status, 1);
    assert.match(noSource.stderr, /--held-file/);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}));

async function withRepoAsync(fn) {
  const repo = contentRepo();
  try {
    await fn(repo);
  } finally {
    rmSync(repo, { recursive: true, force: true });
  }
}
