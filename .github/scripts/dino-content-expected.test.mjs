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

// Review finding (Slice 769 A4): the skip is allowed everywhere DINO_CONTENT_EXPECTED is not 1, so a job that runs the Dino tests without the action would pass by skipping.
// Every job of every workflow that starts DinoReader.Tests (a dotnet test line, or the group runner) must use the action.
test('every workflow job that runs DinoReader.Tests fetches the books with the dino-content action', async () => {
  const { readdirSync } = await import('node:fs');
  const dir = new URL('../workflows/', import.meta.url);
  const missing = [];
  for (const file of readdirSync(dir).filter((f) => f.endsWith('.yml'))) {
    const text = readFileSync(new URL(file, dir), 'utf8');
    const jobsAt = text.indexOf('\njobs:');
    if (jobsAt < 0) continue;
    for (const job of text.slice(jobsAt).split(/\n(?=  [A-Za-z0-9_-]+:\s*(?:#.*)?\n)/).slice(1)) {
      const runsDinoTests = /dotnet test[^\n]*DinoReader\.Tests|--run-groups dinotests/.test(job) || /dotnet test\s*\n(?:[^\n]*\n)*?[^\n]*tests\/Dino\/DinoReader\.Tests/.test(job);
      if (runsDinoTests && !job.includes('./.github/actions/dino-content')) missing.push(`${file}: ${job.split('\n')[0].trim()}`);
    }
  }
  assert.deepEqual(missing, []);
});

test('the action step comes after the checks that stop a fork or Dependabot run, and the pull command exists', () => {
  assert.ok(action.indexOf('node tools/dino/content/content.mjs pull') >= 0, 'the pull command was reworded: update this test');
  assert.ok(action.indexOf('DINO_CONTENT_EXPECTED=1') > action.indexOf('Stop on a fork pull request'));
});
