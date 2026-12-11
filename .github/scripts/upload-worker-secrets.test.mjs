import assert from 'node:assert/strict';
import { test } from 'node:test';

import { PROBE_FAILED, WANTED, applyAll, describeFailure, expandPemNewlines, isInsideRoot, namesMissingFrom, paidDownloadUrl, parseEnv, parseMode, probePlayGate, putInOrder, resolveSecrets, shapeProblem } from './upload-worker-secrets.mjs';

const ROOT = '/store';
const PLAY_JSON = '{"client_email":"svc@x.iam","private_key":"k"}';
const PLAIN = { DINOREADER_PLAY_SERVICE_ACCOUNT_JSON: PLAY_JSON, APPLE_IAP_KEY_ID: 'K', APPLE_IAP_ISSUER_ID: 'I', MS_STORE_TENANT_ID: 'T', MS_STORE_CLIENT_ID: 'C', MS_STORE_CLIENT_SECRET: 'S', SONOS_PROOF_KEY: 'P', ALEXA_MEDIA_KEY: 'M' };

test('Slice 346 E5: parseEnv reads KEY=value lines and skips comments', () => {
    assert.deepEqual(parseEnv('# --- A ---\r\n# Purpose: x\r\nA=1\r\n\r\nB_FILE=dino/x.p8\r\n'), { A: '1', B_FILE: 'dino/x.p8' });
});

test('Slice 346 review (check2 #7): unquoted values are trimmed and lose a trailing " # comment"; quoted ones keep their inside', () => {
    assert.deepEqual(parseEnv('A=ABC123 \nB=xyz  # note\nC="a # b"\nD=x#y'), { A: 'ABC123', B: 'xyz', C: 'a # b', D: 'x#y' });
});

test('Slice 346 review pass 5 #3: a quoted value ends at its close quote and a trailing comment is ignored', () => {
    assert.deepEqual(parseEnv('A="abc" # note\nB=\'x y\'#z\nC="a#b"\nE=""'), { A: 'abc', B: 'x y', C: 'a#b', E: '' });
});

test('Slice 346 review check4 #2: a malformed line for a secret the script does not upload is ignored, as before', () => {
    assert.equal(parseEnv('OTHER_PASS=\'abc\nAPPLE_IAP_KEY_ID=K').APPLE_IAP_KEY_ID, 'K');
});

test('Slice 346 review pass 7 #7: an opening quote that never closes is an error naming the secret, not its value', () => {
    assert.throws(() => parseEnv('APPLE_IAP_KEY_ID="ABC123'), (error) => /APPLE_IAP_KEY_ID/.test(error.message) && !error.message.includes('ABC123'));
});

test('Slice 346 E5: the Apple key is read from its *_FILE entry, and the Play key from the DINOREADER_ name', () => {
    const reads = [];
    const { values, missing } = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8_FILE: 'dinoreader/key.p8' }, ROOT, (path) => { reads.push(path); return '-----BEGIN-----\n'; }, () => true);
    assert.deepEqual(missing, []);
    assert.equal(values.get('APPLE_IAP_KEY_P8'), '-----BEGIN-----');
    assert.equal(values.get('PLAY_SERVICE_ACCOUNT_JSON'), PLAY_JSON);
    assert.equal(values.size, WANTED.length);
    assert.equal(reads.length, 1);
});

test('Slice 346 E5: a missing entry, a missing file and a path out of the store are each named as missing', () => {
    assert.deepEqual(resolveSecrets(PLAIN, ROOT, () => '', () => true).missing.map((m) => m.name), ['APPLE_IAP_KEY_P8']);
    const noFile = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8_FILE: 'dinoreader/gone.p8' }, ROOT, () => 'x', () => false).missing;
    assert.match(noFile[0].why, /does not exist/);
    const outside = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8_FILE: '../etc/passwd' }, ROOT, () => 'x', () => true).missing;
    assert.match(outside[0].why, /outside the secrets store/);
    const empty = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8_FILE: 'dinoreader/e.p8' }, ROOT, () => '  \n', () => true).missing;
    assert.match(empty[0].why, /empty file/);
});

test('Slice 346 E5: isInsideRoot refuses a path that climbs out or is absolute', () => {
    assert.equal(isInsideRoot(ROOT, 'dinoreader/key.p8'), true);
    assert.equal(isInsideRoot(ROOT, '../key.p8'), false);
    assert.equal(isInsideRoot(ROOT, '/etc/key.p8'), false);
});

test('Slice 346 E5: the Worker list is checked by name, and one missing name is reported', () => {
    const all = JSON.stringify(WANTED.map(({ name }) => ({ name, type: 'secret_text' })));
    assert.deepEqual(namesMissingFrom(all), []);
    const withoutApple = JSON.stringify(WANTED.filter(({ name }) => name !== 'APPLE_IAP_KEY_P8').map(({ name }) => ({ name, type: 'secret_text' })));
    assert.deepEqual(namesMissingFrom(withoutApple), ['APPLE_IAP_KEY_P8']);
});

test('Slice 346 E5: a list that is not JSON, or not a list, fails loudly', () => {
    assert.throws(() => namesMissingFrom('<html>'), /did not answer JSON/);
    assert.throws(() => namesMissingFrom('{"errors":[]}'), /did not answer a list/);
});

test('Slice 346 E5: no flag is a dry run, and a typo is an error, never a real run', () => {
    assert.equal(parseMode([]), 'dry');
    assert.equal(parseMode(['--apply']), 'apply');
    assert.equal(parseMode(['--verify']), 'verify');
    assert.throws(() => parseMode(['--aply']), /Unknown arguments/);
});

test('Slice 346 review #5: a banner around the secret list does not hide it, and quoted env values lose their quotes', () => {
    const banner = ' wrangler 4.0\n-------\n[{"name":"APPLE_IAP_KEY_ID","type":"secret_text"}]\nUpdate available\n';
    assert.equal(namesMissingFrom(banner).includes('APPLE_IAP_KEY_ID'), false);
    assert.equal(namesMissingFrom(banner).length, WANTED.length - 1);
    assert.deepEqual(parseEnv('A="x y"\nB=\'z\'\nC=plain\nE={"k":1}'), { A: 'x y', B: 'z', C: 'plain', E: '{"k":1}' });
});

test('Slice 346 review #6: one missing source means no secret is put at all, and a file named ..foo is inside the root', () => {
    const puts = [];
    assert.equal(applyAll(new Map([['A', '1']]), [{ name: 'B', why: 'x' }], (values) => { puts.push(values); return false; }, () => false), true);
    assert.equal(puts.length, 0);
    assert.equal(applyAll(new Map([['A', '1']]), [], (values) => { puts.push(values); return false; }, () => false), false);
    assert.equal(puts.length, 1);
    let verified = false;
    assert.equal(applyAll(new Map([['A', '1']]), [], () => true, () => { verified = true; return false; }), true);
    assert.equal(verified, false); // check2 #5: a stopped put is not followed by an "all names present" line
    assert.equal(isInsideRoot(ROOT, 'dinoreader/..foo.p8'), true);
});

test('Slice 346 review #8: only the PEM secret gets real newlines from literal backslash-n; the Play JSON is uploaded byte for byte', () => {
    const oneLine = '-----BEGIN PRIVATE KEY-----\\nABC\\n-----END PRIVATE KEY-----';
    const playJson = '{"client_email":"svc@x.iam","private_key":"-----BEGIN PRIVATE KEY-----\\nABC\\n-----END PRIVATE KEY-----\\n"}';
    assert.equal(expandPemNewlines('APPLE_IAP_KEY_P8', oneLine), '-----BEGIN PRIVATE KEY-----\nABC\n-----END PRIVATE KEY-----');
    const { values } = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8: oneLine, DINOREADER_PLAY_SERVICE_ACCOUNT_JSON: playJson }, ROOT, () => '', () => false);
    assert.equal(values.get('APPLE_IAP_KEY_P8').split('\n').length, 3);
    assert.equal(values.get('PLAY_SERVICE_ACCOUNT_JSON'), playJson);
    assert.doesNotThrow(() => JSON.parse(values.get('PLAY_SERVICE_ACCOUNT_JSON')));
});

test('Slice 346 review #7: a failed put stops the run and names what was set and what was not', () => {
    const tried = [];
    const values = new Map([['A', '1'], ['B', '2'], ['C', '3']]);
    const result = putInOrder(values, (name) => { tried.push(name); return { ok: name !== 'B', err: 'exit code 1' }; });
    assert.deepEqual(tried, ['A', 'B']);
    assert.deepEqual({ failed: result.failed, set: result.set, notSet: result.notSet }, { failed: true, set: ['A'], notSet: ['B', 'C'] });
    assert.equal(putInOrder(values, () => ({ ok: true, err: '' })).failed, false);
});

test('Slice 346 review #9: a failed wrangler run prints its exit code and one redacted line, never the stderr verbatim', () => {
    const leaked = 'Invalid value MIIEvQIBADANBgkqhkiG9w0BAQEFAASC for secret\nsecond line with more MIIEvQIBADANBgkqhkiG9w0BAQEFAASC';
    const text = describeFailure(1, leaked);
    assert.match(text, /^exit code 1: /);
    assert.ok(!text.includes('MIIEvQ'));
    assert.equal(describeFailure(7, ''), 'exit code 7');
});

test('Slice 346 review pass 6 #8: every shown stderr line has the secret values of any length removed', () => {
    const text = describeFailure(1, 'bad value S3cr3t here\nline two: abc and K\nline three\nline four tail', ['S3cr3t', 'abc\nK']);
    assert.ok(!text.includes('S3cr3t') && !text.includes('abc') && !/\bK\b/.test(text));
    assert.ok(text.includes('line three') && !text.includes('line four'));
});

const PATH_PLAY = (value) => ({ ...PLAIN, APPLE_IAP_KEY_P8: '-----BEGIN-----', DINOREADER_PLAY_SERVICE_ACCOUNT_JSON: value });
const playResult = (value, read, exists) => resolveSecrets(PATH_PLAY(value), ROOT, read, exists);

test('Slice 603: a path-valued Play entry (the 2026-12-10 case) resolves to the JSON of the file it names', () => {
    const asked = [];
    const { values, missing } = playResult('readthestupidtext/play.json', (path) => `${PLAY_JSON}\n`, (path) => { asked.push(path); const normalized = path.replaceAll('\\', '/'); return normalized.endsWith('readthestupidtext/play.json') && !normalized.includes('dinoreader'); });
    assert.deepEqual(missing, []);
    assert.equal(values.get('PLAY_SERVICE_ACCOUNT_JSON'), PLAY_JSON);
    assert.equal(asked.length >= 1, true);
});

test('Slice 603: a Play path under the dinoreader folder is tried first', () => {
    const { values } = playResult('play.json', () => PLAY_JSON, (path) => path.includes('dinoreader'));
    assert.equal(values.get('PLAY_SERVICE_ACCOUNT_JSON'), PLAY_JSON);
});

test('Slice 603: a Play path to a missing file, outside the root, or a value that is neither JSON nor a file is a missing source naming the secret', () => {
    for (const [value, exists, why] of [['gone.json', () => false, /neither JSON nor a file/], ['../../etc/passwd', () => true, /outside the secrets store/], ['not json at all', () => false, /neither JSON nor a file/]]) {
        const { values, missing } = playResult(value, () => PLAY_JSON, exists);
        assert.equal(values.has('PLAY_SERVICE_ACCOUNT_JSON'), false);
        assert.equal(missing.length, 1);
        assert.equal(missing[0].name, 'PLAY_SERVICE_ACCOUNT_JSON');
        assert.match(missing[0].why, why);
    }
});

test('Slice 603: a Play JSON without private_key, or a file holding one, is a missing source and its value is never in the reason', () => {
    const noKey = '{"client_email":"svc@x.iam"}';
    const inline = playResult(noKey, () => '', () => false).missing[0];
    assert.equal(inline.why, 'not a service account JSON');
    const fromFile = playResult('play.json', () => noKey, () => true).missing[0];
    assert.equal(fromFile.why, 'not a service account JSON');
    assert.ok(!fromFile.why.includes('svc@x.iam'));
});

test('Slice 603: shapeProblem has one rule per wanted secret and names no value', () => {
    assert.equal(shapeProblem('PLAY_SERVICE_ACCOUNT_JSON', PLAY_JSON), null);
    assert.equal(shapeProblem('PLAY_SERVICE_ACCOUNT_JSON', 'D:/secrets/key.json'), 'not a service account JSON');
    assert.equal(shapeProblem('APPLE_IAP_KEY_P8', '-----BEGIN PRIVATE KEY-----\nx'), null);
    assert.equal(shapeProblem('APPLE_IAP_KEY_P8', 'a path.p8'), 'not a PEM key');
    assert.equal(shapeProblem('SONOS_PROOF_KEY', 'abc'), null);
    assert.equal(shapeProblem('SONOS_PROOF_KEY', '  '), 'empty');
    assert.deepEqual(WANTED.filter(({ name }) => shapeProblem(name, 'x') === null).length > 0, true);
});

test('Slice 603: a wrong-shaped Apple key stops the run as a missing source', () => {
    const { missing } = resolveSecrets({ ...PLAIN, APPLE_IAP_KEY_P8: 'oops' }, ROOT, () => '', () => false);
    assert.deepEqual(missing.map((m) => [m.name, m.why]), [['APPLE_IAP_KEY_P8', 'not a PEM key']]);
});

const answer = (status, body = {}) => ({ status, ok: status >= 200 && status < 300, json: async () => body });

test('Slice 603: a stories list that is not OK or not JSON is not conclusive and does not fail', async () => {
    const limited = await probePlayGate(async () => answer(429), 'https://x.test/api/stories');
    assert.deepEqual([limited.ok, limited.text], [true, 'probe not conclusive (stories list 429)']);
    const html = await probePlayGate(async () => ({ status: 200, ok: true, json: async () => { throw new SyntaxError('<html'); } }), 'https://x.test/api/stories');
    assert.deepEqual([html.ok, html.text], [true, 'probe not conclusive (stories list 200)']);
});

test('Slice 603: a Play path that is a directory or unreadable is a missing source, never a thrown error', () => {
    const { missing } = playResult('readthestupidtext/play.json', () => { throw Object.assign(new Error('EISDIR'), { code: 'EISDIR' }); }, () => true);
    assert.deepEqual(missing.map((m) => m.name), ['PLAY_SERVICE_ACCOUNT_JSON']);
    assert.match(missing[0].why, /cannot be read/);
});
const STORIES = { stories: [{ access: 'free', downloadUrl: '/free' }, { access: 'paid', downloadUrl: '/api/stories/abc/download?v=2' }] };

test('Slice 603: paidDownloadUrl picks the first paid book', () => {
    assert.equal(paidDownloadUrl(STORIES), '/api/stories/abc/download?v=2');
    assert.equal(paidDownloadUrl({ stories: [] }), null);
    assert.equal(paidDownloadUrl(null), null);
});

test('Slice 603: the probe passes on 403 and fails on 503 with "the Worker cannot ask Google"', async () => {
    const calls = [];
    const make = (status) => async (url, init) => { calls.push({ url: String(url), init }); return url.includes('/api/stories/abc') ? answer(status) : answer(200, STORIES); };
    assert.equal((await probePlayGate(make(403), 'https://x.test/api/stories')).ok, true);
    assert.match(calls.at(-1).init.headers['X-Purchase-Proof'], /^android:uk\.sirous\.dinoreader\.sub:/);
    const failed = await probePlayGate(make(503), 'https://x.test/api/stories');
    assert.deepEqual([failed.ok, failed.text], [false, PROBE_FAILED]);
    assert.equal((await probePlayGate(make(200), 'https://x.test/api/stories')).ok, false);
    assert.equal((await probePlayGate(async () => { throw new TypeError('down'); }, 'https://x.test/api/stories')).ok, false);
    const noPaid = await probePlayGate(async () => answer(200, { stories: [] }), 'https://x.test/api/stories');
    assert.deepEqual([noPaid.ok, noPaid.text], [true, 'probe skipped: no paid book listed']);
    const limited = await probePlayGate(make(429), 'https://x.test/api/stories');
    assert.deepEqual([limited.ok, limited.text], [true, 'probe not conclusive (429)']);
    const failed200 = await probePlayGate(make(200), 'https://x.test/api/stories');
    assert.match(failed200.text, /200/);
    const timedOut = await probePlayGate(async () => { throw new DOMException('t', 'TimeoutError'); }, 'https://x.test/api/stories');
    assert.deepEqual([timedOut.ok, timedOut.text], [true, 'probe not conclusive (timeout)']);
    const signals = [];
    await probePlayGate(async (url, init) => { signals.push(init?.signal); return String(url).includes('/api/stories/abc') ? answer(403) : answer(200, STORIES); }, 'https://x.test/api/stories');
    assert.ok(signals.length === 2 && signals.every((signal) => signal instanceof AbortSignal));
});
