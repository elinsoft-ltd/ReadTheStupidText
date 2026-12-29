import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync as readRaw } from 'node:fs';
import { IOS_JOB_NAME, decideNoIpa } from './ios-no-runner.mjs';

const readFileSync = (path, enc) => readRaw(path, enc).replaceAll('\r\n', '\n');

const job = (name, conclusion, steps = []) => ({ name, status: 'completed', conclusion, steps });
const noRunner = job(IOS_JOB_NAME, 'cancelled');
const others = [job('shared / version', 'success', [{}]), job('build-dinowin / build', 'success', [{}])];
const decide = (over = {}) => decideNoIpa({ attempt: 2, jobs: [...others, noRunner], ...over });

test('Slice 733 A3: attempt 2 with a cancelled, step-less iPhone build publishes without the .ipa', () => {
    assert.equal(decide().publishWithoutIpa, true);
    assert.equal(decide({ attempt: 3 }).publishWithoutIpa, true);
});

test('Slice 733 A3: attempt 1 never does (the retry is not used up)', () => {
    assert.equal(decide({ attempt: 1 }).publishWithoutIpa, false);
});

test('Slice 733 A3: a cancelled run never publishes: the job needs !cancelled() and the step has no always()', () => {
    const yml = readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
    const publish = yml.split('release-publish-dino:')[1].split('schema-packs-gate:')[0];
    assert.match(publish.split('runs-on:')[0], /!cancelled\(\)/);
    const step = publish.split('- name: The iPhone build got no Mac')[1].split('- name: Publish')[0];
    assert.doesNotMatch(step, /always\(\)/);
    assert.doesNotMatch(step, /RUN_CANCELLED/);
});

test('Slice 733 A3: release-dino.yml uses no status function outside an if: line (actionlint rejects it)', () => {
    const yml = readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
    const lines = yml.split('\n');
    let inIf = false;
    const bad = [];
    lines.forEach((line, i) => {
        const code = line.replace(/^(\s*)#.*$/, '').replace(/\s#\s.*$/, '');
        if (/^\s*(-\s+)?if:/.test(code)) inIf = /if:\s*[>|][-+]?\s*$/.test(code) ? 'block' : 'line';
        else if (inIf === 'block' && !/^\s+\S/.test(code)) inIf = false;
        else if (inIf === 'line') inIf = false;
        const isIf = /^\s*(-\s+)?if:/.test(code) || inIf === 'block';
        if (!isIf && /\b(cancelled|success|failure|always)\(\)/.test(code)) bad.push(`${i + 1}: ${line.trim()}`);
    });
    assert.deepEqual(bad, []);
});

test('Slice 733 A3: a build that ran and failed, timed out or was cancelled after a step stops the release', () => {
    for (const build of [job(IOS_JOB_NAME, 'failure', [{}]), job(IOS_JOB_NAME, 'cancelled', [{}]), job(IOS_JOB_NAME, 'timed_out', [{}]), job(IOS_JOB_NAME, 'failure')]) {
        assert.equal(decide({ jobs: [...others, build] }).publishWithoutIpa, false, build.conclusion);
    }
});

test('Slice 733 A3: a missing or doubled iPhone build job never publishes without it', () => {
    assert.equal(decide({ jobs: others }).publishWithoutIpa, false);
    assert.equal(decide({ jobs: [...others, noRunner, noRunner] }).publishWithoutIpa, false);
    assert.equal(decide({ jobs: [...others, job('build-dinoios', 'cancelled')] }).publishWithoutIpa, false);
});

test('Slice 733 A3: a job with no steps list (still queued) is not a no-runner job', () => {
    assert.equal(decide({ jobs: [...others, { name: IOS_JOB_NAME, status: 'queued', conclusion: null }] }).publishWithoutIpa, false);
});

test('Slice 733 A3/A4/A5: release-dino.yml wires the decision, the draft guard and the TestFlight skip', () => {
    const yml = readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
    const publish = yml.split('release-publish-dino:')[1].split('schema-packs-gate:')[0];
    assert.match(publish, /needs\.build-dinoios\.result == 'cancelled' && github\.run_attempt >= 2/);
    assert.match(publish, /actions: read/);
    assert.match(publish, /node \.github\/scripts\/ios-no-runner\.mjs/);
    assert.match(publish, /isDraft/);
    const gated = publish.split("if: needs.build-dinoios.result == 'cancelled'").slice(1);
    assert.equal(gated.length, 2);
    for (const g of gated) assert.match(g.split('\n')[0], /^ && needs\.shared\.outputs\.dinoios == 'true' && needs\.shared\.outputs\.ios_signed == 'true'$/);
    const testflight = yml.split('testflight-submit-dino:')[1].split('steps:')[0];
    assert.match(testflight, /release-publish-dino\.outputs\.ipa == 'true'/);
});

// Slice 710: the TestFlight upload goes through the API from ubuntu; the Mac upload is only a fallback that runs when the first job failed.
test('Slice 710: testflight-submit-dino runs on ubuntu-latest and the Mac fallback starts only when it failed', () => {
    const yml = readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
    const job = (name) => yml.split(`\n  ${name}:\n`)[1].split(/\n  [a-z][\w-]*:\n/)[0].split('\n').filter((line) => !/^\s*#/.test(line)).join('\n');
    const first = job('testflight-submit-dino');
    assert.match(first, /\n    runs-on: ubuntu-latest\n/);
    assert.doesNotMatch(first, /macos|plutil|testflight-upload\.sh/);
    assert.match(first, /node \.github\/scripts\/testflight-upload-api\.mjs dino /);
    assert.match(first, /\.github\/scripts\n\s+tools\/dino\/music/);
    assert.match(first, /asc-confirm-build\.mjs dino "\$UPLOADED_VERSION" "\$BUILD_NUMBER"/);
    assert.match(first, /\n    timeout-minutes: (\d+)\n/);
    assert.ok(Number(/\n    timeout-minutes: (\d+)\n/.exec(first)[1]) >= 20 + 40, 'the job limit must cover the upload and the confirm step');

    const mac = job('testflight-submit-dino-mac');
    assert.match(mac, /\n    runs-on: macos-26\n/);
    assert.match(mac, /needs: \[[^\]]*testflight-submit-dino\]/);
    const condition = /\n    if: >-\n((?:      .*\n)+)/.exec(mac + '\n')[1];
    assert.match(condition, /^      !cancelled\(\)$/m, 'a job that needs a failed job starts only with a status function');
    assert.match(condition, /needs\.testflight-submit-dino\.result == 'failure'/);
    assert.deepEqual(condition.match(/needs\.testflight-submit-dino\.result[^\n]*/g), ["needs.testflight-submit-dino.result == 'failure'"]);
    assert.doesNotMatch(condition, /always\(\)/);
    // The same ipa and secrets conditions as the first job.
    const rest = (text) => [...text.matchAll(/&& (needs\.[\w.-]+ == '[^']+')/g)].map((m) => m[1]).filter((c) => !c.includes('testflight-submit-dino'));
    assert.deepEqual(rest(condition), rest(/\n    if: >-\n((?:      .*\n)+)/.exec(first + '\n')[1]));
    assert.match(mac, /testflight-upload\.sh/);
    assert.match(mac, /plutil/);
    assert.match(mac, /if: steps\.there\.outputs\.present != 'true'/);
});
