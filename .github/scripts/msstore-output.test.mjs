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
  'AAAA tail with spaces ig=' + SIG,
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
