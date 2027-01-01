// Slice 134 part C1: `.claude/store-writes.json` is the list the owner's store guard (ClaudeSkills `skills/store-guard/`) judges this repo by.
// Two checks. (1) Always: the list has the right shape and names only files that exist. (2) When the guard's own checker
// (`store-writes-check.mjs`) can be found, its verdict on this repo must be empty apart from the reviewed exceptions below: a script that
// holds a store write and is not listed fails here, which is how a new store script gets onto the list. The checker lives in ClaudeSkills
// and CI has no copy of it, so (2) runs on a machine with the owner's skills installed (set CLAUDESKILLS_STORE_GUARD to its folder to point
// elsewhere) and is skipped, said so in the test output, in CI.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { homedir, tmpdir } from 'node:os';
import path from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const LIST = JSON.parse(readFileSync(path.join(REPO, '.claude', 'store-writes.json'), 'utf8'));

// The checker reads code with patterns: it follows imports (a script that only imports a module holding a write looks like a writer) and
// does not see a write built from a template (`${editUrl}:commit`) or one made by calling a listed script from a workflow. Each file it
// reports that needs no guarding is named here with the reason, after reading its code (2026-12-18).
const NOT_WRITERS = {
  '.github/scripts/asc-confirm-build.mjs': 'only lists builds (GET) through the shared App Store Connect client',
  '.github/scripts/book-prices.mjs': 'only reads prices from the stores (GET; the sign-in posts aside) and posts them to our own Worker; it imports the store clients of store-products.mjs but calls none of their writers (Slice 786 E2)',
  '.github/scripts/book-store-ready.mjs': 'read-only check that a new book can be bought',
  '.github/scripts/upload-worker-secrets.mjs': 'sends Worker secrets to Cloudflare, not to a store',
  'tools/dino/new-books-push/send.mjs': 'sends a push notification to our own users, not a store change',
  'tools/dino/offer-codes/create-ios.mjs': 'only creates offer codes in App Store Connect; submits nothing to review or production',
};
const WRITES_BY_CALL = {
  '.github/scripts/play-alpha-catch-up.mjs': 'commits a Play edit through a template URL (`${editUrl}:commit`) the pattern does not match',
  '.github/scripts/play-upload.mjs': 'commits a Play edit through a template URL (`${editUrl}:commit`) the pattern does not match',
  '.github/scripts/testflight-upload.sh': 'uploads the ipa with altool through a variable command line',
  '.github/workflows/appstore-submit.yml': 'runs ios-review-cadence.mjs appstore',
  '.github/workflows/partner-center-trailer.yml': 'runs partner-center-trailer.mjs, with --apply when asked',
  'tools/dino/partner-center-trailer.mjs': 'commits a Microsoft Store submission through a template URL the pattern does not match',
  '.github/workflows/play-alpha-catch-up.yml': 'runs play-alpha-catch-up.mjs',
  '.github/workflows/play-submit.yml': 'runs play-upload.mjs',
  '.github/workflows/release-dino.yml': 'calls store-submit.yml, testflight-upload-api.mjs (the TestFlight job) and play-upload.mjs',
  '.github/workflows/release-rtst.yml': 'calls store-submit.yml and testflight-upload.sh',
  '.github/workflows/testflight-external.yml': 'runs ios-review-cadence.mjs testflight',
};

const entryFile = (entry) => (typeof entry === 'string' ? entry : entry.path ?? entry.file);

test('the list names only files that exist', () => {
  for (const entry of LIST.scripts) assert.ok(existsSync(path.join(REPO, entryFile(entry))), `${entryFile(entry)} is listed but missing`);
  for (const entry of LIST.workflows) assert.ok(existsSync(path.join(REPO, '.github', 'workflows', entryFile(entry))), `${entryFile(entry)} is listed but missing`);
});

// GitHub keeps one pending run per concurrency group (names are case insensitive) and cancels the older one, so a trailer run in the
// release submit's group could cancel a release's waiting Store submission (Slice 480 C2).
test('the trailer workflow never shares the release Store submit concurrency group', () => {
  const group = (file) => {
    const found = /^\s*concurrency:\s*\n\s*group:\s*(.+?)\s*$/m.exec(readFileSync(path.join(REPO, '.github', 'workflows', file), 'utf8'));
    assert.ok(found, `${file} names no concurrency group`);
    return found[1].toLowerCase();
  };
  const submitPrefix = group('store-submit.yml').split('${{')[0];
  const trailer = group('partner-center-trailer.yml');
  assert.ok(submitPrefix && !trailer.startsWith(submitPrefix), `${trailer} is in store-submit.yml's group`);
});

test('the reviewed exceptions name files that exist', () => {
  for (const file of [...Object.keys(NOT_WRITERS), ...Object.keys(WRITES_BY_CALL)]) assert.ok(existsSync(path.join(REPO, file)), `${file} is excepted but missing`);
});

test('every script entry with write flags names flags that start with --', () => {
  for (const entry of LIST.scripts) for (const flag of entry.flags ?? []) assert.match(flag, /^--[a-z-]+$/, `${entry.path}: ${flag}`);
});

// The line shapes `store-writes-check.mjs` prints; any other stdout (or none) means it crashed or changed.
const CHECKER_LINE = /^(store-writes list matches|not on the list: .+? holds |listed but holds no store write: |listed but missing: )/;
const UNLISTED = /^not on the list: (.+?) holds /;
const NO_WRITE = /^listed but holds no store write: (.+)$/;

// The checker reads every script with its imports: 25 s on this repo (measured 2026-12-27), so the limit leaves room for a busy PC.
const CHECKER_TIMEOUT_MS = 5 * 60_000;

function runChecker(checker, timeout = CHECKER_TIMEOUT_MS) {
  const run = spawnSync(process.execPath, [checker, REPO], { encoding: 'utf8', timeout });
  assert.notEqual(run.error?.code, 'ETIMEDOUT', `the checker timed out after ${timeout / 1000} s and was stopped; it gave no verdict`);
  assert.equal(run.error, undefined, `the checker did not start: ${run.error}`);
  assert.notEqual(run.status, null, `the checker was stopped by signal ${run.signal}`);
  return run;
}

// Splits the checker's stdout: lines of an unknown shape, problems no exception covers, and exceptions the checker no longer reports.
function readVerdict(stdout, notWriters, writesByCall) {
  const lines = (stdout ?? '').split('\n').filter(Boolean);
  const unlisted = lines.map((line) => UNLISTED.exec(line)?.[1]);
  const noWrite = lines.map((line) => NO_WRITE.exec(line)?.[1]);
  const excepted = (i) => Object.hasOwn(notWriters, unlisted[i] ?? '') || Object.hasOwn(writesByCall, noWrite[i] ?? '');
  return {
    lines,
    unknown: lines.filter((line) => !CHECKER_LINE.test(line)),
    open: lines.filter((line, i) => !line.startsWith('store-writes list matches') && !excepted(i)),
    expired: [
      ...Object.keys(notWriters).filter((file) => !unlisted.includes(file)).map((file) => `NOT_WRITERS: ${file}`),
      ...Object.keys(writesByCall).filter((file) => !noWrite.includes(file)).map((file) => `WRITES_BY_CALL: ${file}`),
    ],
  };
}

function checkerPath() {
  const folders = [process.env.CLAUDESKILLS_STORE_GUARD, path.join(homedir(), '.claude', 'skills', 'store-guard'), 'D:\\ClaudeSkills\\skills\\store-guard'];
  return folders.filter(Boolean).map((folder) => path.join(folder, 'store-writes-check.mjs')).find(existsSync) ?? null;
}

test('the guard checker finds no unlisted store writer', (t) => {
  const checker = checkerPath();
  if (!checker) return t.skip('store-writes-check.mjs not found (ClaudeSkills is not installed here); run it where it is');
  const run = runChecker(checker);
  const { lines, unknown, open, expired } = readVerdict(run.stdout, NOT_WRITERS, WRITES_BY_CALL);
  assert.ok(lines.length > 0 && unknown.length === 0, `the checker crashed or changed its output (exit ${run.status}); unrecognised lines: ${unknown.join(' | ')}\nstderr: ${run.stderr}`);
  assert.deepEqual(open, [], `put each unlisted file on .claude/store-writes.json, take each missing one off it, or (after reading its code) name it in the exceptions of this test:\n${open.join('\n')}`);
  assert.deepEqual(expired, [], `the checker no longer reports these; remove each from its exception map in this test:\n${expired.join('\n')}`);
});

test('a checker that never ends is reported as timed out', (t) => {
  const folder = mkdtempSync(path.join(tmpdir(), 'store-writes-list-'));
  t.after(() => rmSync(folder, { recursive: true, force: true }));
  const checker = path.join(folder, 'store-writes-check.mjs');
  writeFileSync(checker, 'setInterval(() => {}, 1000);\n');
  assert.throws(() => runChecker(checker, 300), /the checker timed out after 0\.3 s/);
});

test('a listed but missing file is an open problem, not a crash', () => {
  const line = 'listed but missing: .github/scripts/gone.mjs';
  const exceptions = { '.github/scripts/gone.mjs': 'an exception never covers a missing file' };
  const verdict = readVerdict(`${line}\n`, exceptions, exceptions);
  assert.deepEqual(verdict.unknown, []);
  assert.deepEqual(verdict.open, [line]);
});

test('an unlisted writer whose path holds a space is an open problem, not a crash', () => {
  const line = 'not on the list: tools/my store/send it.mjs holds a Play edit commit';
  assert.deepEqual(readVerdict(`${line}\n`, {}, {}), { lines: [line], unknown: [], open: [line], expired: [] });
  assert.deepEqual(readVerdict(`${line}\n`, { 'tools/my store/send it.mjs': 'reads' }, {}).open, []);
});

test('an exception covers only its own kind of line', () => {
  const lines = ['not on the list: a.mjs holds a write', 'listed but holds no store write: b.yml'];
  const stdout = `${lines.join('\n')}\n`;
  assert.deepEqual(readVerdict(stdout, { 'a.mjs': 'reads' }, { 'b.yml': 'runs b' }), { lines, unknown: [], open: [], expired: [] });
  const swapped = readVerdict(stdout, { 'b.yml': 'reads' }, { 'a.mjs': 'runs a' });
  assert.deepEqual(swapped.open, lines);
  assert.deepEqual(swapped.expired, ['NOT_WRITERS: b.yml', 'WRITES_BY_CALL: a.mjs']);
});

test('an exception the checker no longer reports is expired', () => {
  assert.deepEqual(readVerdict('store-writes list matches the code\n', { 'a.mjs': 'reads' }, { 'b.yml': 'runs b' }).expired, ['NOT_WRITERS: a.mjs', 'WRITES_BY_CALL: b.yml']);
});
