// Slice 633 item 18. Run: node --test ".github/scripts/rerun-no-runner.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isNoRunner, planRerun, rerunNoRunner, splitJobs } from './rerun-no-runner.mjs';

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
