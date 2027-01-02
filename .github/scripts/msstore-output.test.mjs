import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { cleanOutput, publishReason, redactUrls, WITHHELD } from './msstore-output.mjs';

const SCRIPT = fileURLToPath(new URL('./msstore-output.mjs', import.meta.url));
const SIG = 'AbCdEf0123456789SIGNATUREmadeup';
// A made-up upload address, wrapped over three lines the way the CLI's verbose output wraps it.
const WRAPPED = [
  'Uploading to https://madeup.blob.core.windows.net/container/pkg.msixupload?sv=2099-01-01&se=2099-01-01T00%3A00%3A00Z&sp=rwl&',
  `sr=b&sig=${SIG}%3D&extra=1234567890abcdefghijklmnopqrstuvwxyz`,
  'AAAAtail&ig=' + SIG,
  '',
  'Upload finished',
].join('\n');

function runCli(args) {
  return spawnSync(process.execPath, [SCRIPT, ...args], { encoding: 'utf8' });
}

test('an address wrapped over several lines is removed from the whole text', () => {
  const out = cleanOutput(WRAPPED);
  for (const leak of ['madeup.blob', SIG, 'sv=2099', 'extra=1234', 'AAAA', 'pkg.msixupload']) assert.ok(!out.includes(leak), leak);
  assert.match(out, /Upload finished/);
  assert.match(out, /Uploading to \[link removed\]/);
});

test('an address cut inside its scheme is still removed', () => {
  const out = redactUrls(`Uploading to https://\nmadeup.example/p?sig=${SIG}\n\nAll done now`);
  assert.ok(!out.includes(SIG));
  assert.match(out, /All done now/);
});

test('the submission JSON of a successful update loses FileUploadUrl', () => {
  const json = JSON.stringify({ Id: '1', FileUploadUrl: `https://madeup.blob.core.windows.net/c/p.zip?sig=${SIG}`, Status: 'PendingCommit' }, null, 2);
  const out = cleanOutput(json);
  assert.ok(!out.includes(SIG) && !out.includes('madeup.blob'));
  assert.match(out, /PendingCommit/);
});

test('the same JSON in one long line, and a FileUploadUrl that is not an address, are cleaned', () => {
  const oneLine = `{"FileUploadUrl":"https://madeup.example/a?sig=${SIG}","Id":"7"}`;
  assert.ok(!cleanOutput(oneLine).includes(SIG));
  assert.ok(!cleanOutput(`"FileUploadUrl": "madeup-opaque-${SIG}"`).includes(SIG));
});

test('bearer tokens, web tokens and secret-like pairs are removed, colours too', () => {
  const jwt = 'eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJtYWRldXAifQ.c2lnbmF0dXJl';
  const out = cleanOutput(`\u001b[31mAuthorization: Bearer ${jwt}\u001b[0m\nclient_secret=${SIG} token: "${SIG}"`);
  assert.ok(!out.includes(jwt) && !out.includes(SIG) && !out.includes('\u001b'));
});

test('an upper-case scheme, camel-case secret names and a JSON brace are handled', () => {
  const out = cleanOutput(`HTTPS://madeup.example/a?sig=${SIG}\n\nclientSecret=${SIG} accessToken=${SIG} X-Amz-Signature=${SIG}\n"sv": {`);
  assert.ok(!out.includes(SIG));
  assert.match(out, /"sv": \{/);
});

test('plain lines and the word Keywords stay', () => {
  assert.equal(cleanOutput('Keywords: dino, reader\nError! something'), 'Keywords: dino, reader\nError! something');
});

test('publishReason names the reason lines and the submission ids, without any address', () => {
  const raw = `Deleting existing Submission\nIngestion API said: can only update one in-progress submission\nsee https://madeup.example/x?sig=${SIG}\nABCDEFGHIJKL/submissions/42\n\nException: boom`;
  const r = publishReason(raw);
  assert.match(r.reason, /can only update/);
  assert.match(r.reason, /Exception: boom/);
  assert.equal(r.links, 'ABCDEFGHIJKL/submissions/42');
  assert.ok(!r.reason.includes(SIG));
  assert.deepEqual(publishReason('nothing here'), { reason: 'no error line in the CLI output', links: 'none printed' });
});

test('the reason is found after a wrapped address and leaks none of its pieces', () => {
  const raw = `Request: PUT https://madeup.example/a?sv=1&\nsig=${SIG} tail words\nse=2099&sp=rw&${SIG}XYZ\nIngestion API said: can only update one submission\nException: boom`;
  const r = publishReason(raw);
  assert.match(r.reason, /can only update one submission/);
  assert.match(r.reason, /Exception: boom/);
  assert.ok(!r.reason.includes(SIG) && !r.reason.includes('madeup'));
});

// Both ways out of the script: the cleaned log and the annotation's reason.
const bothOutputs = (raw) => [cleanOutput(raw), publishReason(raw).reason];
const SAID = 'Ingestion API said: can only update one submission';

test('a wrapped tail that shares its line with "error" or "failed" reaches neither output', () => {
  const cases = [
    'PUT https://madeup.example/a?sv=1&sig=Zq7Lm2\nRt9Kp4Wx failed with error',
    'PUT https://madeup.example/a?sv=1&s\nig=Zq7Lm2Rt9Kp4Wx error',
    'Uploading https://madeup.example/c/p?sv=1&se=2&s\nig=Zq7Lm2Rt9Kp4Wx%3D&sp=rw failed',
  ];
  for (const out of cases.flatMap(bothOutputs)) {
    assert.ok(!/madeup|Zq7Lm2|Rt9Kp4/.test(out), out);
    assert.match(out, /error|failed/);
  }
});

test('a reason line with a GUID or a submission path keeps its words', () => {
  const guid = `${SAID}. CorrelationId: 12345678-1234-1234-1234-123456789012`;
  for (const out of bothOutputs(guid)) assert.equal(out, guid);
  for (const out of bothOutputs(`${SAID}: ABCDEFGHIJKL/submissions/1234567890123456789`)) assert.equal(out, `${SAID}: [removed]`);
});

test('a reason line with a link or a query pair keeps its message', () => {
  const json = '{"code":"InvalidParameterValue","message":"Image is invalid. See https://aka.ms/abc"}';
  for (const out of bothOutputs(json)) assert.match(out, /Image is invalid\. See \[link removed\]"\}/);
  for (const out of bothOutputs('Error: bad call /v1/x?skip=1 was refused')) assert.equal(out, 'Error: bad call [removed] was refused');
});

test('a reason on the line right after a wrapped tail, with no blank line, is found', () => {
  const raw = `Request: PUT https://madeup.example/a?sv=1&\nsig=Zq7Lm2Rt9Kp4Wx\n${SAID}`;
  for (const out of bothOutputs(raw)) {
    assert.match(out, /can only update one submission/);
    assert.ok(!/madeup|Zq7Lm2/.test(out), out);
  }
});

test('a reason line that lost its first word after an address is still found', () => {
  assert.match(publishReason('See https://madeup.example/a\nIngestion API said: Image is invalid').reason, /API said: Image is invalid/);
});

test('longer secret names and bracket-led values are removed, a bracket alone stays', () => {
  const out = cleanOutput('MSSTORE_CLIENT_SECRET=madeupS3cret clientSecret: "madeupS3cret"\npassword={madeupS3cret sig=[madeupS3cret token=ab{madeupS3cret\n"sv": {');
  assert.ok(!out.includes('madeupS3cret'), out);
  assert.match(out, /"sv": \{$/);
});

test('wherever a long upload address is wrapped, no piece of its signature or host comes out', () => {
  const host = 'zzmadeuphost.blob.core.windows.net';
  const sig = 'Zq7Lm2Rt9Kp4Wx8Bn3Vc6Hj1Dg5Fs0%3D';
  const put = `PUT https://${host}/ingest/pkg.msixupload?sv=2099-01-01&sr=b&sp=rwl&sig=${sig} failed with error`;
  const pieces = [host, sig].flatMap((s) => Array.from({ length: s.length - 5 }, (_, i) => s.slice(i, i + 6)));
  const atEveryPosition = Array.from({ length: put.length - 1 }, (_, i) => `${put.slice(0, i + 1)}\n${put.slice(i + 1)}`);
  const atEveryWidth = Array.from({ length: 101 }, (_, i) => put.match(new RegExp(`.{1,${i + 20}}`, 'g')).join('\n'));
  for (const wrapped of [...atEveryPosition, ...atEveryWidth]) {
    const raw = `${wrapped}\n${SAID}`;
    for (const out of bothOutputs(raw)) assert.deepEqual(pieces.filter((p) => out.includes(p)), [], raw);
    assert.match(publishReason(raw).reason, /can only update/, raw);
  }
});

test('the CLI prints the cleaned log, and the reason in two lines', () => {
  const file = join(mkdtempSync(join(tmpdir(), 'msout-')), 'log.txt');
  writeFileSync(file, `${WRAPPED}\nError! boom\n`);
  const clean = runCli(['clean', '--file', file]);
  assert.equal(clean.status, 0);
  assert.ok(!clean.stdout.includes(SIG));
  const reason = runCli(['reason', '--file', file]).stdout.split('\n');
  assert.match(reason[0], /Error! boom/);
  assert.equal(reason[1], 'none printed');
});

test('a failing cleaner prints nothing raw', () => {
  const missing = runCli(['clean', '--file', join(tmpdir(), 'no-such-msstore-log.txt')]);
  assert.equal(missing.status, 0);
  assert.equal(missing.stdout.trim(), WITHHELD);
  const bad = runCli(['clean']);
  assert.equal(bad.stdout.trim(), WITHHELD);
  assert.equal(runCli(['reason', '--file', join(tmpdir(), 'no-such-msstore-log.txt')]).stdout.trim(), `${WITHHELD}\nnone printed`);
});

test('a secret in backslash-escaped JSON, a lone carriage return and a line ending in HTTP', () => {
  const escaped = cleanOutput('{\\"clientSecret\\":\\"hunter2madeup\\"}');
  assert.ok(!escaped.includes('hunter2madeup'));
  assert.equal(cleanOutput('first\rsecond'), 'first\nsecond');
  assert.equal(cleanOutput('Failed over HTTP\nError! boom'), 'Failed over HTTP\nError! boom');
});

// ---- Slice 839 E: a failed read of the application keeps its HTTP status line ----

const headers = (ms, status) => `Received HTTP response headers after ${ms}ms - ${status}`;

test('publishReason keeps a 4xx/5xx "Received HTTP response headers" line and "Could not retrieve your application"', () => {
  const raw = ['Starting', headers(1234, 504), 'Could not retrieve your application', 'done'].join('\n');
  const { reason } = publishReason(raw);
  assert.match(reason, /Received HTTP response headers after 1234ms - 504/);
  assert.match(reason, /Could not retrieve your application/);
});

test('publishReason keeps a 404 line and leaves a 2xx line out', () => {
  assert.match(publishReason(headers(80, 404)).reason, /- 404/);
  for (const ok of [200, 201, 204, 302]) assert.equal(publishReason(headers(80, ok)).reason, 'no error line in the CLI output', String(ok));
});

test('publishReason: many 4xx lines never push out the API said or Ingestion API line; the key lines stay at six', () => {
  const lines = Array.from({ length: 10 }, (_, i) => headers(100 + i, 503));
  const raw = [...lines, 'Ingestion API said: Image is invalid', 'API said: conflict'].join('\n');
  const { reason } = publishReason(raw);
  assert.match(reason, /Ingestion API said: Image is invalid/);
  assert.match(reason, /API said: conflict/);
  assert.ok(reason.split(' | ').filter((part) => /HTTP response headers/.test(part)).length <= 2);
  const fullKeys = Array.from({ length: 7 }, (_, i) => `API said: problem ${i}`);
  assert.equal(publishReason([...lines, ...fullKeys].join('\n')).reason.split(' | ').length, 6);
});

test('publishReason keeps the status line when an address ends the line above it (the cleaner takes that line\'s first word)', () => {
  const raw = `Sending HTTP request GET https://madeup.example/apps/123\n${headers(1234, 504)}\nCould not retrieve your application`;
  const { reason } = publishReason(raw);
  assert.match(reason, /HTTP response headers after 1234ms - 504/);
  assert.doesNotMatch(reason, /madeup|https?:/);
});

test('publishReason keeps the HTTP status line cleaned of addresses', () => {
  const raw = `${headers(5, 500)} from https://madeup.example/path?sig=${SIG}\nCould not retrieve your application at https://madeup.example/x`;
  const { reason } = publishReason(raw);
  assert.doesNotMatch(reason, /madeup|https?:|sig=/);
  assert.match(reason, /- 500/);
});
