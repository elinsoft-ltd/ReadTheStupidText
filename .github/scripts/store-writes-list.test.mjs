// Slice 134 part C1: `.claude/store-writes.json` is the list the owner's store guard (ClaudeSkills `skills/store-guard/`) judges this repo by.
// Two checks. (1) Always: the list has the right shape and names only files that exist. (2) When the guard's own checker
// (`store-writes-check.mjs`) can be found, its verdict on this repo must be empty apart from the reviewed exceptions below: a script that
// holds a store write and is not listed fails here, which is how a new store script gets onto the list. The checker lives in ClaudeSkills
// and CI has no copy of it, so (2) runs on a machine with the owner's skills installed (set CLAUDESKILLS_STORE_GUARD to its folder to point
// elsewhere) and is skipped, said so in the test output, in CI.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { homedir } from 'node:os';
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
  '.github/scripts/book-store-ready.mjs': 'read-only check that a new book can be bought',
  '.github/scripts/publish-store-books.mjs': 'uploads free story packs to the downloads R2 bucket, not to a store',
  '.github/scripts/upload-worker-secrets.mjs': 'sends Worker secrets to Cloudflare, not to a store',
  'tools/dino/new-books-push/send.mjs': 'sends a push notification to our own users, not a store change',
  'tools/dino/offer-codes/create-ios.mjs': 'only creates offer codes in App Store Connect; submits nothing to review or production',
};
const WRITES_BY_CALL = {
  '.github/scripts/play-alpha-catch-up.mjs': 'commits a Play edit through a template URL (`${editUrl}:commit`) the pattern does not match',
  '.github/scripts/play-upload.mjs': 'commits a Play edit through a template URL (`${editUrl}:commit`) the pattern does not match',
  '.github/scripts/testflight-upload.sh': 'uploads the ipa with altool through a variable command line',
  '.github/workflows/appstore-submit.yml': 'runs ios-review-cadence.mjs appstore',
  '.github/workflows/dino-book-store-products.yml': 'runs store-products.mjs --apply (in-app products, no-ask)',
  '.github/workflows/play-alpha-catch-up.yml': 'runs play-alpha-catch-up.mjs',
  '.github/workflows/play-submit.yml': 'runs play-upload.mjs',
  '.github/workflows/release-dino.yml': 'calls store-submit.yml, testflight-upload.sh and play-upload.mjs',
  '.github/workflows/release-rtst.yml': 'calls store-submit.yml and testflight-upload.sh',
  '.github/workflows/testflight-external.yml': 'runs ios-review-cadence.mjs testflight',
  '.github/workflows/testflight-probe.yml': 'runs testflight-upload-api.mjs (temporary, Slice 710)',
};

const entryFile = (entry) => (typeof entry === 'string' ? entry : entry.path ?? entry.file);

test('the list names only files that exist', () => {
  for (const entry of LIST.scripts) assert.ok(existsSync(path.join(REPO, entryFile(entry))), `${entryFile(entry)} is listed but missing`);
  for (const entry of LIST.workflows) assert.ok(existsSync(path.join(REPO, '.github', 'workflows', entryFile(entry))), `${entryFile(entry)} is listed but missing`);
});

test('the reviewed exceptions name files that exist', () => {
  for (const file of [...Object.keys(NOT_WRITERS), ...Object.keys(WRITES_BY_CALL)]) assert.ok(existsSync(path.join(REPO, file)), `${file} is excepted but missing`);
});

test('every script entry with write flags names flags that start with --', () => {
  for (const entry of LIST.scripts) for (const flag of entry.flags ?? []) assert.match(flag, /^--[a-z-]+$/, `${entry.path}: ${flag}`);
});

// The three line shapes `store-writes-check.mjs` prints; any other stdout (or none) means it crashed or changed.
const CHECKER_LINE = /^(store-writes list matches|not on the list: \S+ holds |listed but holds no store write: )/;

function checkerPath() {
  const folders = [process.env.CLAUDESKILLS_STORE_GUARD, path.join(homedir(), '.claude', 'skills', 'store-guard'), 'D:\\ClaudeSkills\\skills\\store-guard'];
  return folders.filter(Boolean).map((folder) => path.join(folder, 'store-writes-check.mjs')).find(existsSync) ?? null;
}

test('the guard checker finds no unlisted store writer', (t) => {
  const checker = checkerPath();
  if (!checker) return t.skip('store-writes-check.mjs not found (ClaudeSkills is not installed here); run it where it is');
  const run = spawnSync(process.execPath, [checker, REPO], { encoding: 'utf8' });
  assert.equal(run.error, undefined, `the checker did not start: ${run.error}`);
  assert.notEqual(run.status, null, `the checker was stopped by signal ${run.signal}`);
  const lines = (run.stdout ?? '').split('\n').filter(Boolean);
  const unknown = lines.filter((line) => !CHECKER_LINE.test(line));
  assert.ok(lines.length > 0 && unknown.length === 0, `the checker crashed or changed its output (exit ${run.status}); unrecognised lines: ${unknown.join(' | ')}\nstderr: ${run.stderr}`);
  const open = lines.filter((line) => {
    if (line.startsWith('store-writes list matches')) return false;
    const file = line.replace(/^not on the list: (\S+) holds .*$/, '$1').replace(/^listed but holds no store write: /, '');
    return !(file in NOT_WRITERS && line.startsWith('not on the list')) && !(file in WRITES_BY_CALL && line.startsWith('listed but'));
  });
  assert.deepEqual(open, [], `put each file on .claude/store-writes.json, or (after reading its code) in the exceptions of this test:\n${open.join('\n')}`);
});
