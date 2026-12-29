// Slice 769 A4: a Dino test that needs content/dino skips when the folder is missing, except in a job that fetched it. The only thing that tells the tests so is the
// dino-content action writing DINO_CONTENT_EXPECTED=1 into the job's environment, so this fails when that line goes (every such job would then turn green by skipping).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const action = readFileSync(new URL('../actions/dino-content/action.yml', import.meta.url), 'utf8');
const skipSource = readFileSync(new URL('../../tests/Dino/DinoReader.Tests/ContentSkip.cs', import.meta.url), 'utf8');

test('the dino-content action sets DINO_CONTENT_EXPECTED=1 for the rest of the job', () => {
  assert.match(action, /echo "DINO_CONTENT_EXPECTED=1" >> "\$GITHUB_ENV"/);
});

test('the action sets it before the pull, so a pull that leaves no books still fails and never skips', () => {
  assert.ok(action.indexOf('DINO_CONTENT_EXPECTED=1') < action.indexOf('node tools/dino/content/content.mjs pull'));
});

test('the tests read the same variable name', () => {
  assert.match(skipSource, /ExpectedVariable = "DINO_CONTENT_EXPECTED"/);
});
