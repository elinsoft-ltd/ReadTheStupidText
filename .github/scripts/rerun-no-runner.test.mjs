// Slice 633 item 18. Run: node --test ".github/scripts/rerun-no-runner.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { hasOutsideCause, isNoRunner, OUTSIDE_WAIT_SECONDS, planOutsideRerun, planRerun, rerunNoRunner, splitJobs } from './rerun-no-runner.mjs';

const WORKFLOWS = fileURLToPath(new URL('../workflows/', import.meta.url));
const readWorkflow = (file) => readFileSync(join(WORKFLOWS, file), 'utf8').replaceAll('\r\n', '\n');
const RERUN_WORKFLOW = readWorkflow('rerun-no-runner.yml');

// macOS workflows that are not watched on purpose: ios.yml is Read The Stupid Text only and run by hand (owner, 2026-12-24).
const NOT_WATCHED = ['ios'];
const WATCHED = ['release-rtst', 'release-dino', 'dinoreader-ios', 'dinoreader-ios-sim', 'store-screenshots'];

const job = (id, name, conclusion, stepCount) => ({ id, name, conclusion, steps: Array.from({ length: stepCount }, (_, i) => ({ number: i + 1 })) });

// Shapes read from the jobs API on 2026-12-24 (run 50827198687, the one the item names, answers 404 by now).
// Run 51476343002, dinoreader-ios-sim, conclusion failure: no Mac came.
const SIMULATOR_RUN = 51476343002;
const SIMULATOR_JOBS = [job(159077840781, 'simulator', 'cancelled', 0), job(159077840782, 'duo-probe', 'skipped', 0)];
// Run 51594320165 attempt 2, release-dino, conclusion failure: only the TestFlight job got no Mac.
const RELEASE_RUN = 51594320165;
const RELEASE_JOBS = [
    job(159477893241, 'shared / version', 'success', 15),
    job(159477894405, 'build-dinoios / build', 'success', 18),
    job(159481000310, 'name-cancelled-builds-dino', 'skipped', 0),
    job(159481297206, 'testflight-submit-dino', 'cancelled', 0),
    job(159481297367, 'play-test-dino', 'success', 8),
];
const REAL_FAILURE = job(7, 'build-dinowin / build (x64)', 'failure', 12);
const PERSON_CANCELLED = job(8, 'build-dinoapp / build', 'cancelled', 5);

test('a no-runner job is cancelled with no step; one cancelled mid-run, failed or skipped is not', () => {
    assert.deepEqual(SIMULATOR_JOBS.map(isNoRunner), [true, false]);
    assert.deepEqual(RELEASE_JOBS.filter(isNoRunner).map((j) => j.name), ['testflight-submit-dino']);
    assert.equal(isNoRunner(PERSON_CANCELLED), false);
    assert.equal(isNoRunner(REAL_FAILURE), false);
});

test('the other non-success jobs are the failed ones and those cancelled mid-run, not the skipped or unfinished ones', () => {
    const { others } = splitJobs([...RELEASE_JOBS, REAL_FAILURE, PERSON_CANCELLED, job(9, 'unfinished', null, 1)]);
    assert.deepEqual(others.map((j) => j.id), [7, 8]);
});

test('only no-runner jobs did not succeed: --failed', () => {
    assert.deepEqual(planRerun(SIMULATOR_RUN, SIMULATOR_JOBS).args, ['run', 'rerun', '51476343002', '--failed']);
    const release = planRerun(RELEASE_RUN, RELEASE_JOBS);
    assert.deepEqual(release.args, ['run', 'rerun', '51594320165', '--failed']);
    assert.equal(release.warning, undefined);
    assert.match(release.before, /159481297206/);
});

test('a job that failed for a real reason is not repeated: --job with the first no-runner job, the others named', () => {
    const plan = planRerun(RELEASE_RUN, [REAL_FAILURE, ...RELEASE_JOBS, job(10, 'second', 'cancelled', 0)]);
    assert.deepEqual(plan.args, ['run', 'rerun', '51594320165', '--job', '159481297206']);
    assert.match(plan.warning, /other non-success jobs \(7\)/);
    assert.match(plan.warning, /Other no-runner jobs: 10$/);
});

test('no no-runner job: nothing is rerun', () => {
    assert.equal(planRerun(1, [REAL_FAILURE, PERSON_CANCELLED]).args, null);
    assert.equal(planRerun(1, []).args, null);
});

const workflowRun = (runNumber, changes = {}) => ({
    id: runNumber * 100, run_number: runNumber, workflow_id: 9, name: 'release-dino', head_branch: 'feat/a+b', event: 'push', ...changes,
});

/** Runs `rerunNoRunner` for run 5 against a fake `gh`. */
function fakeRun(pages, { run = workflowRun(5), listed = [], attempt = '2' } = {}) {
    const calls = [];
    const logs = [];
    const summaries = [];
    const answer = (url) => {
        if (url.endsWith('/jobs')) return pages;
        return url.includes('/workflows/') ? { workflow_runs: listed } : run;
    };
    const gh = (args) => {
        calls.push(args);
        return args[0] === 'api' ? JSON.stringify(answer(args.at(-1))) : '';
    };
    rerunNoRunner({ repo: 'o/r', runId: '5', attempt }, { gh, log: (l) => logs.push(l), summary: (l) => summaries.push(l) });
    const reruns = calls.filter((args) => args[0] === 'run');
    return { calls, logs, summaries, reruns };
}

const RERUN_FAILED = [['run', 'rerun', '5', '--failed']];
const DISPATCH = 'workflow_dispatch';

test('a pull request run is superseded by the newest later pull request run of its workflow and branch', () => {
    const run = workflowRun(5, { name: 'dinoreader-ios', event: 'pull_request' });
    const later = (n) => ({ ...run, id: n * 100, run_number: n });
    const { reruns, summaries, calls } = fakeRun([{ jobs: SIMULATOR_JOBS }], { run, listed: [later(6), later(7), run] });
    assert.deepEqual(reruns, []);
    assert.equal(calls.at(-1).at(-1), 'repos/o/r/actions/workflows/9/runs?branch=feat%2Fa%2Bb&event=pull_request&per_page=20');
    assert.match(summaries.at(-1), /newer run 700 \(number 7, pull_request on feat\/a\+b\) supersedes it/);
});

test('a pull request run is rerun when the only later runs are of another workflow, branch or event', () => {
    const run = workflowRun(5, { name: 'dinoreader-ios', event: 'pull_request' });
    const listed = [{ workflow_id: 8 }, { head_branch: 'main' }, { event: DISPATCH }].map((change) => ({ ...run, run_number: 6, ...change }));
    const { reruns } = fakeRun([{ jobs: SIMULATOR_JOBS }], { run, listed: [...listed, workflowRun(4), run] });
    assert.deepEqual(reruns, RERUN_FAILED);
});

test('a push or dispatch run, release or not, is never checked against newer runs', () => {
    const cases = [['release-dino', 'push'], ['release-rtst', DISPATCH], ['dinoreader-ios-sim', DISPATCH], ['store-screenshots', DISPATCH]];
    for (const [name, event] of cases) {
        const run = workflowRun(5, { name, event });
        const { reruns, calls } = fakeRun([{ jobs: SIMULATOR_JOBS }], { run, listed: [{ ...run, run_number: 6 }] });
        assert.deepEqual(reruns, RERUN_FAILED, name);
        assert.ok(calls.every((args) => !args.at(-1).includes('/workflows/')), name);
    }
});

// GitHub's `startsWith` ignores case.
const startsWith = (text, start) => text.toLowerCase().startsWith(start.toLowerCase());

const conditionPasses = (name, conclusion, attempt) => {
    const expression = RERUN_WORKFLOW.match(/^ {4}if: \$\{\{ (.+) \}\}$/m)[1];
    const github = { event: { workflow_run: { name, conclusion, run_attempt: attempt } } };
    return new Function('github', 'startsWith', `return ${expression};`)(github, startsWith);
};

/** The attempts a run that never gets a runner is rerun from, one `rerunNoRunner` call each. */
function rerunAttempts(name) {
    const attempts = [];
    for (let attempt = 1; attempt <= 20 && conditionPasses(name, 'failure', attempt); attempt += 1) {
        const run = workflowRun(5, { name, event: DISPATCH });
        assert.deepEqual(fakeRun([{ jobs: SIMULATOR_JOBS }], { run, attempt: String(attempt) }).reruns, RERUN_FAILED);
        attempts.push(attempt);
    }
    return attempts;
}

test('a shortage that never ends: a release run is rerun once, the other watched runs three times', () => {
    for (const name of WATCHED) {
        assert.deepEqual(rerunAttempts(name), name.startsWith('release-') ? [1] : [1, 2, 3], name);
        assert.equal(conditionPasses(name, 'failure', 5), false, name);
    }
});

test('a run somebody cancelled is never rerun, at any attempt', () => {
    for (const name of WATCHED) {
        assert.deepEqual([1, 2, 3, 4, 5].filter((attempt) => conditionPasses(name, 'cancelled', attempt)), [], name);
    }
});

test('the jobs of the attempt that just ended are read, all pages, and one rerun call is made', () => {
    const run = workflowRun(5, { name: 'store-screenshots', event: DISPATCH });
    const { calls, logs, summaries } = fakeRun([{ jobs: [REAL_FAILURE] }, { jobs: SIMULATOR_JOBS }], { run });
    assert.equal(calls[0].at(-1), 'repos/o/r/actions/runs/5/attempts/2/jobs');
    assert.deepEqual(calls.filter((args) => args[0] === 'run'), [['run', 'rerun', '5', '--job', '159077840781']]);
    assert.match(logs[0], /^::warning::/);
    assert.equal(summaries.length, 2);
});

test('nothing to rerun: only the jobs are read, and the summary says so', () => {
    const { calls, summaries } = fakeRun([{ jobs: [REAL_FAILURE] }]);
    assert.equal(calls.length, 1);
    assert.match(summaries[0], /not rerunning/);
});

const watchedNames = () => RERUN_WORKFLOW.match(/^ {4}workflows: \[(.+)\]$/m)[1].split(',').map((name) => name.trim());

test('the workflow watches the five workflows with a macOS job', () => {
    assert.deepEqual(watchedNames().sort(), [...WATCHED].sort());
});

test('the workflow passes the attempt, and its sparse checkout holds every folder the script imports from', () => {
    assert.match(RERUN_WORKFLOW, /RUN_ATTEMPT: \$\{\{ github\.event\.workflow_run\.run_attempt \}\}/);
    assert.match(RERUN_WORKFLOW, /^ +run: node \.github\/scripts\/rerun-no-runner\.mjs$/m);
    const sparse = RERUN_WORKFLOW.match(/sparse-checkout: \|\n((?: {12}.+\n)+)/)[1].trim().split(/\s+/);
    assert.deepEqual(sparse, ['.github/scripts', 'tools/dino/music']);
    const source = readFileSync(new URL('./rerun-no-runner.mjs', import.meta.url), 'utf8');
    const imported = [...source.matchAll(/from '\.\.\/\.\.\/(.+)\/[^/]+'/g)].map((m) => m[1]);
    assert.ok(imported.every((folder) => sparse.includes(folder)), imported.join(' '));
});

test('every workflow with a macOS runner is watched or a named exception', () => {
    const macOs = readdirSync(WORKFLOWS)
        .filter((file) => /\.ya?ml$/.test(file))
        .map(readWorkflow)
        .filter((text) => /^\s+runs-on:.*\b(?:xcode|macos)-/m.test(text))
        .map((text) => text.match(/^name: (.+)$/m)[1].trim());
    assert.deepEqual(macOs.sort(), [...watchedNames(), ...NOT_WATCHED].sort());
});

// Slice 733 part E: the one later run for an outside cause.
const step = (name, conclusion) => ({ name, conclusion });
const markedJob = (id, name = 'build', marker = 'success') => ({ id, name, conclusion: 'failure', steps: [step('Build', 'failure'), step('Outside cause', marker)] });
const OUTSIDE_DISPATCH = (name) => workflowRun(5, { name, event: DISPATCH });

/** Runs `rerunNoRunner` for run 5 attempt `attempt`; `byAttempt[n]` are the jobs of attempt n. */
function outsideRun(byAttempt, { name = 'dinoreader-ios-sim', attempt = 2, run = OUTSIDE_DISPATCH(name), listed = [], current } = {}) {
    const calls = [];
    const summaries = [];
    const waits = [];
    const gh = (args) => {
        calls.push(args);
        if (args[0] !== 'api') return '';
        const url = args.at(-1);
        const jobs = url.match(/attempts\/(\d+)\/jobs$/);
        if (jobs) return JSON.stringify([{ jobs: byAttempt[Number(jobs[1])] ?? [] }]);
        return JSON.stringify(url.includes('/workflows/') ? { workflow_runs: listed } : (current ?? run));
    };
    rerunNoRunner({ repo: 'o/r', runId: '5', attempt: String(attempt), name }, {
        gh, log: () => {}, summary: (l) => summaries.push(l), sleep: (seconds) => waits.push(seconds),
    });
    return { calls, summaries, waits, reruns: calls.filter((args) => args[0] === 'run') };
}

test('the marker counts only when the Outside cause step ran: a skipped step and a job that did not fail do not', () => {
    assert.equal(hasOutsideCause(markedJob(1)), true);
    assert.equal(hasOutsideCause(markedJob(1, 'build', 'skipped')), false);
    assert.equal(hasOutsideCause({ ...markedJob(1), conclusion: 'success' }), false);
    assert.equal(hasOutsideCause(job(1, 'x', 'failure', 3)), false);
});

test('a failed job with the marker is rerun once, after the 30-minute wait, with --job', () => {
    const { reruns, waits } = outsideRun({ 1: [markedJob(11)], 2: [markedJob(11)] }, { attempt: 1 });
    assert.deepEqual(reruns, [['run', 'rerun', '5', '--job', '11']]);
    assert.deepEqual(waits, [OUTSIDE_WAIT_SECONDS]);
    assert.equal(OUTSIDE_WAIT_SECONDS, 1800);
});

test('a failed preflight job with the marker is the job that is rerun, so the Mac job it blocked comes with it', () => {
    const preflight = markedJob(21, 'preflight');
    const mac = job(22, 'simulator', 'skipped', 0);
    assert.deepEqual(outsideRun({ 1: [preflight, mac] }, { attempt: 1 }).reruns, [['run', 'rerun', '5', '--job', '21']]);
});

test('other failed jobs of the run are not repeated: only the first marked job is named', () => {
    const { reruns } = outsideRun({ 1: [REAL_FAILURE, markedJob(31), markedJob(32)] }, { attempt: 1 });
    assert.deepEqual(reruns, [['run', 'rerun', '5', '--job', '31']]);
});

test('once per run: an earlier attempt with the marker means no more, and no wait', () => {
    const { reruns, waits, summaries } = outsideRun({ 1: [markedJob(11)], 2: [markedJob(12)] }, { attempt: 2 });
    assert.deepEqual(reruns, []);
    assert.deepEqual(waits, []);
    assert.match(summaries.at(-1), /earlier attempt/);
});

test('a partial rerun list (the one job of attempt 2) still shows the marker of attempt 1: no third try (Slice 750 part O)', () => {
    const { reruns, waits } = outsideRun({ 1: [markedJob(11), { id: 12, name: 'preflight', conclusion: 'success', steps: [step('Build', 'success')] }], 2: [markedJob(13)] }, { attempt: 3 });
    assert.deepEqual([reruns, waits], [[], []]);
    const partial = outsideRun({ 1: [{ id: 12, name: 'preflight', conclusion: 'success', steps: [step('Build', 'success')] }], 2: [markedJob(13)] }, { attempt: 2 });
    assert.deepEqual(partial.reruns, [['run', 'rerun', '5', '--job', '13']]);
});

test('an earlier attempt that only had no runner does not use up the one outside-cause rerun', () => {
    const { reruns } = outsideRun({ 1: SIMULATOR_JOBS, 2: [markedJob(12)] }, { attempt: 2 });
    assert.deepEqual(reruns, [['run', 'rerun', '5', '--job', '12']]);
});

test('a failed job that ran a skipped Outside cause step (a real failure) is not rerun and nothing waits', () => {
    const { reruns, waits } = outsideRun({ 1: [markedJob(11, 'build', 'skipped')] }, { attempt: 1 });
    assert.deepEqual([reruns, waits], [[], []]);
});

test('every release run and any unwatched workflow gets no outside-cause rerun', () => {
    for (const name of ['release-dino', 'release-rtst', 'windows']) {
        const { reruns, waits } = outsideRun({ 1: [markedJob(11)] }, { name, attempt: 1 });
        assert.deepEqual([reruns, waits], [[], []], name);
    }
    assert.equal(planOutsideRerun(5, 'release-dino', [markedJob(11)], () => []).args, null);
});

test('the newer-run check is made after the wait, not before', () => {
    const run = workflowRun(5, { name: 'dinoreader-ios', event: 'pull_request' });
    const calls = [];
    let waited = false;
    const gh = (args) => {
        calls.push(waited ? 'after' : 'before');
        if (args[0] !== 'api') return '';
        const url = args.at(-1);
        if (url.endsWith('/jobs')) return JSON.stringify([{ jobs: [markedJob(11)] }]);
        return JSON.stringify(url.includes('/workflows/') ? { workflow_runs: [{ ...run, run_number: 6, id: 600 }, run] } : run);
    };
    const reruns = [];
    rerunNoRunner({ repo: 'o/r', runId: '5', attempt: '1', name: 'dinoreader-ios' }, {
        gh: (args) => { if (args[0] === 'run') reruns.push(args); return gh(args); }, log: () => {}, summary: () => {}, sleep: () => { waited = true; },
    });
    assert.deepEqual(reruns, []);
    const searched = calls.findIndex((c) => c === 'after');
    assert.ok(searched > 0 && calls.slice(searched).length >= 2, calls.join());
});

test('a run a person already reran during the wait is not rerun again', () => {
    const { reruns, summaries } = outsideRun({ 1: [markedJob(11)] }, { attempt: 1, current: { ...OUTSIDE_DISPATCH('dinoreader-ios-sim'), run_attempt: 2 } });
    assert.deepEqual(reruns, []);
    assert.match(summaries.at(-1), /already on attempt 2/);
});

test('the no-runner rerun is unchanged and does not wait or read earlier attempts', () => {
    const { reruns, waits, calls } = outsideRun({ 2: SIMULATOR_JOBS }, { attempt: 2 });
    assert.deepEqual(reruns, RERUN_FAILED);
    assert.deepEqual(waits, []);
    assert.equal(calls.filter((args) => args.at(-1).endsWith('/attempts/1/jobs')).length, 0);
});

test('the workflow gives the job time for the 30-minute wait and passes the workflow name', () => {
    const minutes = Number(RERUN_WORKFLOW.match(/timeout-minutes: (\d+)/)[1]);
    assert.ok(minutes >= OUTSIDE_WAIT_SECONDS / 60 + 10, String(minutes));
    assert.match(RERUN_WORKFLOW, /RUN_NAME: \$\{\{ github\.event\.workflow_run\.name \}\}/);
});

test('Slice 710: a Mac fallback upload that got no runner after the API upload failed is rerun once, alone', () => {
    const failedApiUpload = job(20, 'testflight-submit-dino', 'failure', 6);
    const noMac = job(21, 'testflight-submit-dino-mac', 'cancelled', 0);
    assert.deepEqual(RELEASE_JOBS.length > 0 && planRerun(RELEASE_RUN, [failedApiUpload, noMac]).args, ['run', 'rerun', '51594320165', '--job', '21']);
});
