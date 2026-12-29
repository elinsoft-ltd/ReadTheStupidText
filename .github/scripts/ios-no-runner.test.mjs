import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync as readRaw } from 'node:fs';
import { spawnSync } from 'node:child_process';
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
    assert.match(publish, /needs\.build-dinoios\.result != 'failure' && needs\.build-dinoios\.result != 'skipped' && github\.run_attempt >= 2/);
    assert.match(publish, /actions: read/);
    assert.match(publish, /node \.github\/scripts\/ios-no-runner\.mjs/);
    assert.match(publish, /isDraft/);
    const gated = publish.split("if: needs.build-dinoios.result != 'success' && needs.build-dinoios.result != 'failure' && needs.build-dinoios.result != 'skipped'").slice(1);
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

// Slice 768: "no runner" is any result other than success, failure and skipped (a never-acquired job was not seen as `cancelled`).
const releaseYml = () => readFileSync(new URL('../workflows/release-dino.yml', import.meta.url), 'utf8');
const jobText = (yml, name) => yml.split(`\n  ${name}:\n`)[1].split(/\n  [a-z][\w-]*:\n/)[0];
const ifOf = (text) => {
    const lines = text.split('\n');
    const i = lines.findIndex((l) => /^\s*(-\s+)?if:/.test(l));
    assert.ok(i >= 0, 'no if: found');
    const first = lines[i].replace(/^\s*(-\s+)?if:\s*/, '');
    if (!/^[>|][-+]?$/.test(first)) return first.replace(/\s+#\s.*$/, '');
    const indent = /^\s*/.exec(lines[i + 1])[0].length;
    const body = [];
    for (let j = i + 1; j < lines.length && /^\s*/.exec(lines[j])[0].length >= indent && lines[j].trim() !== ''; j++) body.push(lines[j].trim());
    return body.join(' ');
};
const evalIf = (expr, { ctx, cancelled = false }) => {
    const js = expr
        .replace(/^\$\{\{\s*|\s*\}\}$/g, '')
        .replace(/!cancelled\(\)/g, cancelled ? 'false' : 'true')
        .replace(/\b(needs|github)\.[\w.-]+/g, (m) => `C(${JSON.stringify(m)})`)
        .replace(/(?<![=!<>])==(?!=)/g, '===').replace(/!=(?!=)/g, '!==');
    return new Function('C', `return Boolean(${js});`)((key) => {
        assert.ok(key in ctx, `the test gives no value for ${key}`);
        return ctx[key];
    });
};
const base = (ios, attempt = 2, over = {}) => ({
    'needs.shared.outputs.proceed': 'true', 'needs.shared.outputs.dinowin': 'true', 'needs.shared.outputs.dinoapp': 'true',
    'needs.shared.outputs.android_signed': 'true', 'needs.shared.outputs.dinoios': 'true', 'needs.shared.outputs.ios_signed': 'true',
    'needs.shared.result': 'success', 'needs.build-dinowin.result': 'success', 'needs.build-dinoapp.result': 'success',
    'needs.build-dinoios.result': ios, 'github.run_attempt': attempt, ...over,
});

test('Slice 768: release-publish-dino publishes without the iPhone build for any result but success, failure, skipped (attempt 2+)', () => {
    const cond = ifOf(jobText(releaseYml(), 'release-publish-dino'));
    const publishes = (ios, attempt, opts = {}) => evalIf(cond, { ctx: base(ios, attempt, opts.over), cancelled: opts.cancelled });
    for (const ios of ['success']) for (const a of [1, 2]) assert.equal(publishes(ios, a), true, `${ios} attempt ${a}`);
    for (const ios of ['cancelled', 'abandoned', 'some-new-word']) {
        assert.equal(publishes(ios, 2), true, `${ios} attempt 2`);
        assert.equal(publishes(ios, 3), true, `${ios} attempt 3`);
        assert.equal(publishes(ios, 1), false, `${ios} attempt 1 publishes nothing`);
    }
    for (const ios of ['failure', 'skipped']) for (const a of [1, 2]) assert.equal(publishes(ios, a), false, `${ios} attempt ${a}`);
    assert.equal(publishes('abandoned', 2, { cancelled: true }), false, 'a cancelled run');
    assert.equal(publishes('abandoned', 2, { over: { 'needs.build-dinoapp.result': 'failure' } }), false, 'failed Android build');
    assert.equal(publishes('abandoned', 2, { over: { 'needs.build-dinowin.result': 'failure' } }), false, 'failed Windows build');
    assert.equal(publishes('abandoned', 2, { over: { 'needs.build-dinowin.result': 'abandoned' } }), false, 'Windows build is not allowed to be no-runner');
    // iOS not due: the iPhone result (skipped) does not matter.
    assert.equal(publishes('skipped', 1, { over: { 'needs.shared.outputs.dinoios': 'false' } }), true, 'iOS not due');
});

test('Slice 768: the two step if:s run the no-runner script for the same results, only when iOS was due and signed', () => {
    const text = jobText(releaseYml(), 'release-publish-dino');
    for (const name of ['Checkout (the no-runner script only)', 'The iPhone build got no Mac']) {
        const step = '- name: ' + name + text.split('- name: ' + name)[1].split('\n      - name:')[0];
        const cond = ifOf(step);
        const runs = (ios, over) => evalIf(cond, { ctx: base(ios, 2, over) });
        for (const ios of ['success', 'failure', 'skipped']) assert.equal(runs(ios), false, `${name}: ${ios}`);
        for (const ios of ['cancelled', 'abandoned', 'some-new-word']) assert.equal(runs(ios), true, `${name}: ${ios}`);
        assert.equal(runs('abandoned', { 'needs.shared.outputs.dinoios': 'false' }), false, `${name}: iOS not due`);
        assert.equal(runs('abandoned', { 'needs.shared.outputs.ios_signed': 'false' }), false, `${name}: not signed`);
    }
    assert.match(text, /IOS_NO_RUNNER: \$\{\{ needs\.build-dinoios\.result != 'success' \}\}/);
});

test('Slice 768: name-cancelled-builds-dino starts for the same results, never when all are success, failure or skipped, and its jq agrees', () => {
    const text = jobText(releaseYml(), 'name-cancelled-builds-dino');
    const cond = ifOf(text);
    const jobs = ['shared', 'build-dinowin', 'build-dinoapp', 'build-dinoios'];
    const starts = (results, cancelled = false) => evalIf(cond, { ctx: Object.fromEntries(jobs.map((j, i) => [`needs.${j}.result`, results[i]])), cancelled });
    for (const r of ['success', 'failure', 'skipped']) assert.equal(starts([r, r, r, r]), false, r);
    assert.equal(starts(['success', 'failure', 'skipped', 'success']), false);
    for (const word of ['cancelled', 'abandoned', 'some-new-word']) {
        for (let i = 0; i < 4; i++) {
            const results = ['success', 'success', 'success', 'success'];
            results[i] = word;
            assert.equal(starts(results), true, `${jobs[i]} ${word}`);
            assert.equal(starts(results, true), false, `${jobs[i]} ${word} in a cancelled run`);
        }
    }
    assert.match(text, /GITHUB_STEP_SUMMARY/);
    assert.match(text, /\.value\.result\)"\) <<< "\$NEEDS" >> "\$GITHUB_STEP_SUMMARY"|"- \\\(\.key\): \\\(\.value\.result\)"/);
});

test('Slice 768: the real jq filter of name-cancelled-builds-dino names an abandoned job and no finished one', (t) => {
    const probe = spawnSync('jq', ['--version']);
    if (probe.status !== 0) return t.skip('jq is not installed');
    const text = jobText(releaseYml(), 'name-cancelled-builds-dino');
    const filter = /jq -r '(to_entries\[\] \| select[^']*)'/.exec(text)[1];
    const needs = { shared: { result: 'success' }, 'build-dinowin': { result: 'success' }, 'build-dinoapp': { result: 'failure' }, 'build-dinoios': { result: 'abandoned' }, other: { result: 'skipped' } };
    const out = spawnSync('jq', ['-r', filter], { input: JSON.stringify(needs), encoding: 'utf8' });
    assert.equal(out.stdout.trim(), 'build-dinoios');
});
