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
    assert.match(publish, /needs\.build-dinoios\.result == 'success' \|\| github\.run_attempt >= 2/);
    assert.match(publish, /actions: read/);
    assert.match(publish, /node \.github\/scripts\/ios-no-runner\.mjs/);
    assert.match(publish, /isDraft/);
    const gated = publish.split("if: needs.build-dinoios.result != 'success'").slice(1);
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

// The evaluator shows what the yml does for a value, not which value GitHub sends a never-acquired job (not observed).
test('Slice 768: release-publish-dino starts at attempt 2+ whatever the iPhone result is; attempt 1 only after success', () => {
    const cond = ifOf(jobText(releaseYml(), 'release-publish-dino'));
    const starts = (ios, attempt, opts = {}) => evalIf(cond, { ctx: base(ios, attempt, opts.over), cancelled: opts.cancelled });
    for (const a of [1, 2, 3]) assert.equal(starts('success', a), true, `success attempt ${a}`);
    for (const ios of ['failure', 'skipped', 'cancelled', 'abandoned', 'some-new-word']) {
        assert.equal(starts(ios, 2), true, `${ios} attempt 2`);
        assert.equal(starts(ios, 3), true, `${ios} attempt 3`);
        assert.equal(starts(ios, 1), false, `${ios} attempt 1 publishes nothing`);
    }
    assert.equal(starts('abandoned', 2, { cancelled: true }), false, 'a cancelled run');
    assert.equal(starts('success', 2, { cancelled: true }), false, 'a cancelled run, iPhone success');
    assert.equal(starts('abandoned', 2, { over: { 'needs.build-dinoapp.result': 'failure' } }), false, 'failed Android build');
    assert.equal(starts('abandoned', 2, { over: { 'needs.build-dinowin.result': 'failure' } }), false, 'failed Windows build');
    assert.equal(starts('abandoned', 2, { over: { 'needs.build-dinowin.result': 'abandoned' } }), false, 'Windows build is not allowed to be no-runner');
    assert.equal(starts('skipped', 1, { over: { 'needs.shared.outputs.dinoios': 'false' } }), true, 'iOS not due');
    assert.equal(starts('failure', 1, { over: { 'needs.shared.outputs.ios_signed': 'false' } }), true, 'iOS not signed');
});

test('Slice 768: the step if:s run the no-runner script for every iPhone result but success, only when iOS was due and signed', () => {
    const text = jobText(releaseYml(), 'release-publish-dino');
    for (const name of ['Checkout (the no-runner script only)', 'The iPhone build got no Mac']) {
        const step = '- name: ' + name + text.split('- name: ' + name)[1].split('\n      - name:')[0];
        const cond = ifOf(step);
        const runs = (ios, over) => evalIf(cond, { ctx: base(ios, 2, over) });
        assert.equal(runs('success'), false, `${name}: success`);
        for (const ios of ['failure', 'skipped', 'cancelled', 'abandoned', 'some-new-word']) assert.equal(runs(ios), true, `${name}: ${ios}`);
        assert.equal(runs('abandoned', { 'needs.shared.outputs.dinoios': 'false' }), false, `${name}: iOS not due`);
        assert.equal(runs('abandoned', { 'needs.shared.outputs.ios_signed': 'false' }), false, `${name}: not signed`);
    }
    assert.match(text, /IOS_NO_RUNNER: \$\{\{ needs\.build-dinoios\.result != 'success' \}\}/);
});

test('Slice 768: the no-Mac step prints the raw result from env, never pasted into the script, and nothing after it can publish on its failure', () => {
    const text = jobText(releaseYml(), 'release-publish-dino');
    const step = text.split('- name: The iPhone build got no Mac')[1].split('\n      - name:')[0];
    assert.match(step, /IOS_BUILD_RESULT: \$\{\{ needs\.build-dinoios\.result \}\}/);
    const run = step.split('run: |')[1];
    assert.doesNotMatch(run, /\$\{\{/);
    assert.match(run, /echo ".*\$\{IOS_BUILD_RESULT\}.*"\n/);
    assert.match(run, /\$\{IOS_BUILD_RESULT\}[^\n]*>> "\$GITHUB_STEP_SUMMARY"/);
    assert.match(run, /node \.github\/scripts\/ios-no-runner\.mjs\s*$/);
    const yml = releaseYml();
    const code = yml.split('\n').filter((l) => !/^\s*#/.test(l)).join('\n');
    assert.doesNotMatch(code, /\balways\(\)/);
    // Slice 769 B1: no condition inside the publish job reads failure() (the TestFlight Mac fallback's own failure() is in another job), and its Publish step has no `if:` of its own
    // and no step in the job has `if: always()`: the job's `needs` and the two gated steps decide, nothing else can start a publish.
    const publishJob = jobText(code, 'release-publish-dino');
    assert.doesNotMatch(publishJob, /failure\(\)/);
    const publishStep = publishJob.split('- name: Publish dino-v')[1].split('\n      - name:')[0];
    assert.doesNotMatch(publishStep, /^ {8}if:/m, 'the Publish step has no if:');
    assert.doesNotMatch(publishJob, /^ {8}if: .*always\(\)/m, 'no step of the publish job runs on always()');
    // Everything after the publish job starts only when its output `released` is true, which only its Publish step sets. A renamed or removed job fails here, it is not passed over.
    for (const j of ['store-submit-dino', 'play-test-dino', 'testflight-submit-dino', 'testflight-submit-dino-mac']) {
        assert.ok(code.includes(`\n  ${j}:\n`), `${j} is missing from release-dino.yml (renamed or removed?)`);
        assert.match(jobText(code, j), /release-publish-dino\.outputs\.released == 'true'/, j);
    }
});

test('Slice 768: ios-no-runner.mjs refuses a failed build with steps, a timeout, a skipped build, a cancelled build after a step, and attempt 1', () => {
    const refused = (build, attempt = 2) => decide({ attempt, jobs: [...others, build] }).publishWithoutIpa === false;
    assert.ok(refused(job(IOS_JOB_NAME, 'failure', [{ name: 'Build' }])), 'failed with steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'failure')), 'failed without steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'timed_out', [{ name: 'Build' }])), 'timed out with steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'timed_out')), 'timed out without steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'skipped')), 'skipped, no steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'skipped', [{ name: 'x' }])), 'skipped with steps');
    assert.ok(refused(job(IOS_JOB_NAME, 'cancelled', [{ name: 'Build' }])), 'cancelled after a step');
    assert.ok(refused(job(IOS_JOB_NAME, 'success', [{ name: 'Build' }])), 'success needs no exception');
    assert.ok(refused(job(IOS_JOB_NAME, 'failure', [{ name: 'Build' }]), 1), 'attempt 1');
    assert.ok(refused(noRunner, 1), 'attempt 1 even for a no-runner job');
    assert.equal(decide().publishWithoutIpa, true, 'only a cancelled build with no steps at attempt 2');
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
    assert.match(text, /jq -r 'to_entries\[\] \| "- \\\(\.key\): \\\(\.value\.result\)"' <<< "\$NEEDS" >> "\$GITHUB_STEP_SUMMARY"/);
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

// Slice 769 B1 (Slice 710 finding #1): the upload step has its own limit below the job's, so a hung upload fails the step (the job fails, the Mac fallback runs) instead of cancelling the job.
test('Slice 769: the API upload step has its own timeout-minutes, and setup + upload + confirm fit in the job limit', () => {
    const text = jobText(releaseYml(), 'testflight-submit-dino');
    const minutes = (step) => Number(/timeout-minutes: (\d+)/.exec(step)?.[1]);
    const step = (name) => '- name: ' + text.split('- name: ' + name)[1].split('\n      - name:')[0];
    const job = Number(/^ {4}timeout-minutes: (\d+)/m.exec(text)[1]);
    const upload = minutes(step('Upload to TestFlight through the App Store Connect API'));
    const confirm = minutes(step('Confirm App Store Connect received the build'));
    assert.ok(upload > 0, 'the upload step has no timeout-minutes of its own');
    assert.ok(upload >= 20, 'the upload waits up to 20 minutes for Apple to take the file');
    assert.ok(upload + confirm + 5 <= job, `5 + ${upload} + ${confirm} must fit in the job's ${job}`);
});
