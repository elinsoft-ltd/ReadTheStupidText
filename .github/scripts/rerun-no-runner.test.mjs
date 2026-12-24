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

// A job no runner took ends about 15 minutes after it is created.
const NO_RUNNER_MINUTES = 15;
const at = (minutes) => new Date(Date.UTC(2026, 11, 24, 13, 0) + minutes * 60_000).toISOString();
const job = (id, name, conclusion, stepCount, minutes = NO_RUNNER_MINUTES) => ({
    id, name, conclusion, created_at: at(0), completed_at: at(minutes),
    steps: Array.from({ length: stepCount }, (_, i) => ({ number: i + 1 })),
});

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

test('a job with no step that ended before 14 minutes was displaced, not left without a runner', () => {
    const waited = (minutes) => isNoRunner(job(1, 'testflight-submit-dino', 'cancelled', 0, minutes));
    assert.deepEqual([9 + 55 / 60, 12, 13.99, 14, 15].map(waited), [false, false, false, true, true]);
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
    id: runNumber * 100, run_number: runNumber, workflow_id: 9, name: 'release-dino', head_branch: 'feat/a+b', event: 'push',
    status: 'completed', head_sha: `sha${runNumber}`, head_commit: { message: 'Merge pull request #1 from o/feat/x' }, ...changes,
});

/** Runs `rerunNoRunner` for run 5 against a fake `gh`; `newerJobs` holds the jobs of the listed runs by run id. */
function fakeRun(pages, { run = workflowRun(5), listed = [], newerJobs = {}, records = [], attempt = '2' } = {}) {
    const calls = [];
    const logs = [];
    const summaries = [];
    const answer = (url) => {
        if (url.includes('/attempts/')) return pages;
        if (url.endsWith('/jobs?filter=all')) return [{ jobs: records }];
        if (url.includes('/workflows/')) return { workflow_runs: listed };
        const newer = url.match(/runs\/(\d+)\/jobs$/);
        return newer ? [{ jobs: newerJobs[newer[1]] ?? [] }] : run;
    };
    const gh = (args) => {
        calls.push(args);
        return args[0] === 'api' ? JSON.stringify(answer(args.at(-1))) : '';
    };
    rerunNoRunner({ repo: 'o/r', runId: '5', attempt }, { gh, log: (l) => logs.push(l), summary: (l) => summaries.push(l) });
    const reruns = calls.filter((args) => args[0] === 'run');
    const jobsRead = calls.map((args) => args.at(-1).match(/runs\/(\d+)\/jobs$/)?.[1]).filter(Boolean);
    return { calls, logs, summaries, reruns, jobsRead };
}

const RERUN_FAILED = [['run', 'rerun', '5', '--failed']];
const MISSED_UPLOAD = job(1, 'testflight-submit-dino', 'cancelled', 0);
const PUBLISHED = job(2, 'release-publish-dino', 'success', 3);
const PUBLISHED_RUN_JOBS = [{ jobs: [PUBLISHED, MISSED_UPLOAD] }];
const MISSED_BUILD = job(3, 'build-dinoios / build', 'cancelled', 0);
const UNPUBLISHED_RUN_JOBS = [{ jobs: [MISSED_BUILD, job(4, 'release-publish-dino', 'skipped', 0)] }];
const BUILT = job(5, 'build-dinoios / build', 'success', 18);
const UPLOADED = job(6, 'testflight-submit-dino', 'success', 10);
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

test('a push or dispatch run of a workflow that releases nothing is never superseded', () => {
    for (const [name, event] of [['dinoreader-ios-sim', DISPATCH], ['store-screenshots', DISPATCH], ['dinoreader-ios', 'push']]) {
        const run = workflowRun(5, { name, event });
        const { reruns } = fakeRun([{ jobs: SIMULATOR_JOBS }], { run, listed: [{ ...run, run_number: 6, status: 'pending' }] });
        assert.deepEqual(reruns, RERUN_FAILED, name);
    }
});

const PUSHED = {};
const DISPATCHED = { event: DISPATCH };
const FIX_MERGED = { head_commit: { message: 'Merge pull request #2 from o/Fix/crash' } };

test('a release run is not rerun over a newer run waiting in its own concurrency group', () => {
    for (const change of [PUSHED, DISPATCHED]) {
        const listed = [workflowRun(6, { ...change, status: 'pending' })];
        for (const pages of [PUBLISHED_RUN_JOBS, UNPUBLISHED_RUN_JOBS]) {
            const { reruns, summaries, jobsRead } = fakeRun(pages, { run: workflowRun(5, change), listed });
            assert.deepEqual(reruns, []);
            assert.deepEqual(jobsRead, []);
            assert.match(summaries.at(-1), /newer run 600 .*waiting in the concurrency group/);
        }
    }
});

test('a newer run waiting in another concurrency group does not stop a published release getting its upload', () => {
    const pairs = [[PUSHED, DISPATCHED], [DISPATCHED, PUSHED], [PUSHED, FIX_MERGED], [FIX_MERGED, PUSHED], [FIX_MERGED, FIX_MERGED]];
    for (const [ours, theirs] of pairs) {
        const listed = [workflowRun(6, { ...theirs, status: 'pending' })];
        const { reruns } = fakeRun(PUBLISHED_RUN_JOBS, { run: workflowRun(5, ours), listed });
        assert.deepEqual(reruns, RERUN_FAILED, JSON.stringify([ours, theirs]));
    }
});

const TWO_MISSED_RUN_JOBS = [{ jobs: [PUBLISHED, MISSED_UPLOAD, job(10, 'play-test-dino', 'cancelled', 0)] }];
const PLAYED = job(11, 'play-test-dino', 'success', 8);

test('a release run that missed two jobs is rerun while the newer runs succeeded in only one of them', () => {
    const { reruns } = fakeRun(TWO_MISSED_RUN_JOBS, { listed: [workflowRun(6)], newerJobs: { 600: [PUBLISHED, PLAYED] } });
    assert.deepEqual(reruns, RERUN_FAILED);
});

test('a release run that missed two jobs is not rerun once newer runs succeeded in both between them', () => {
    const listed = [workflowRun(7), workflowRun(6)];
    const { reruns, summaries } = fakeRun(TWO_MISSED_RUN_JOBS, { listed, newerJobs: { 700: [PLAYED], 600: [UPLOADED] } });
    assert.deepEqual(reruns, []);
    assert.match(summaries.at(-1), /down to 600 .*already succeeded in testflight-submit-dino, play-test-dino/);
});

test('a published release still gets its missed upload while a newer run is queued or running and has shipped nothing', () => {
    for (const status of ['queued', 'in_progress']) {
        const listed = [workflowRun(6, { status })];
        const { reruns } = fakeRun(PUBLISHED_RUN_JOBS, { listed, newerJobs: { 600: [job(7, 'testflight-submit-dino', null, 0)] } });
        assert.deepEqual(reruns, RERUN_FAILED, status);
    }
});

test('a published release is retried past a newer run that published without that job, and past a cancelled one', () => {
    const listed = [workflowRun(7, { event: DISPATCH }), workflowRun(6)];
    const { reruns, jobsRead } = fakeRun(PUBLISHED_RUN_JOBS, { listed, newerJobs: { 700: [PUBLISHED] } });
    assert.deepEqual(reruns, RERUN_FAILED);
    assert.deepEqual(jobsRead, ['700', '600']);
});

test('a release run is not rerun once a newer run of any event succeeded in the same job; no further run is read', () => {
    const listed = [workflowRun(7, { event: DISPATCH }), workflowRun(6)];
    const { reruns, summaries, jobsRead } = fakeRun(PUBLISHED_RUN_JOBS, { listed, newerJobs: { 700: [PUBLISHED, UPLOADED] } });
    assert.deepEqual(reruns, []);
    assert.deepEqual(jobsRead, ['700']);
    assert.match(summaries.at(-1), /down to 700 .*already succeeded in testflight-submit-dino/);
});

test('an unpublished release run is not rerun while a newer run is unfinished', () => {
    const { reruns, summaries, jobsRead } = fakeRun(UNPUBLISHED_RUN_JOBS, { listed: [workflowRun(6, { status: 'in_progress' })] });
    assert.deepEqual(reruns, []);
    assert.deepEqual(jobsRead, []);
    assert.match(summaries.at(-1), /published nothing and the newer run 600 .*is not completed/);
});

test('an unpublished release run is not rerun once a newer run published or built the same job', () => {
    const cases = [[[PUBLISHED], /published nothing and the newer run 600 .*has published/], [[BUILT], /already succeeded in build-dinoios/]];
    for (const [jobs, reason] of cases) {
        const { reruns, summaries } = fakeRun(UNPUBLISHED_RUN_JOBS, { listed: [workflowRun(6, { event: DISPATCH })], newerJobs: { 600: jobs } });
        assert.deepEqual(reruns, []);
        assert.match(summaries.at(-1), reason);
    }
});

test('an unpublished release run is rerun when every newer run ended without publishing', () => {
    const newerJobs = { 600: [job(8, 'release-publish-dino', 'skipped', 0)] };
    const { reruns } = fakeRun(UNPUBLISHED_RUN_JOBS, { listed: [workflowRun(6), workflowRun(5), workflowRun(4)], newerJobs });
    assert.deepEqual(reruns, RERUN_FAILED);
});

test('a job carried over from an earlier attempt is timed by the attempt it ran in', () => {
    const carried = { ...MISSED_BUILD, created_at: at(40) };
    const records = [carried, MISSED_BUILD].map((record) => ({ ...record }));
    const { reruns } = fakeRun([{ jobs: [PUBLISHED, carried] }], { records });
    assert.deepEqual(reruns, RERUN_FAILED);
    const displaced = job(9, 'build-dinoios / build', 'cancelled', 0, 10);
    assert.deepEqual(fakeRun([{ jobs: [{ ...displaced, created_at: at(40) }] }], { records: [displaced] }).reruns, []);
});

const conditionPasses = (conclusion, attempt) => {
    const expression = RERUN_WORKFLOW.match(/^ {4}if: \$\{\{ (.+) \}\}$/m)[1];
    return new Function('github', `return ${expression};`)({ event: { workflow_run: { conclusion, run_attempt: attempt } } });
};

test('a shortage that never ends is rerun three times in all: never from attempt 4', () => {
    const rerunFrom = [];
    for (let attempt = 1; attempt <= 20 && conditionPasses('failure', attempt); attempt += 1) {
        const { reruns } = fakeRun([{ jobs: SIMULATOR_JOBS }], { run: workflowRun(5, { name: 'dinoreader-ios-sim' }), attempt: String(attempt) });
        assert.deepEqual(reruns, RERUN_FAILED);
        rerunFrom.push(attempt);
    }
    assert.deepEqual(rerunFrom, [1, 2, 3]);
    assert.equal(conditionPasses('failure', 5), false);
});

test('a run somebody cancelled is never rerun, at any attempt', () => {
    assert.deepEqual([1, 2, 3, 4, 5].filter((attempt) => conditionPasses('cancelled', attempt)), []);
});

test('the jobs of the attempt that just ended are read, all pages, and one rerun call is made', () => {
    const run = workflowRun(5, { name: 'store-screenshots', event: DISPATCH });
    const { calls, logs, summaries } = fakeRun([{ jobs: [REAL_FAILURE] }, { jobs: SIMULATOR_JOBS }], { run });
    assert.equal(calls[0].at(-1), 'repos/o/r/actions/runs/5/attempts/2/jobs');
    assert.deepEqual(calls.filter((args) => args[0] === 'run'), [['run', 'rerun', '5', '--job', '159077840781']]);
    assert.match(logs[0], /^::warning::/);
    assert.equal(summaries.length, 2);
});

test('a release push run that is still the newest is rerun', () => {
    const { reruns } = fakeRun([{ jobs: SIMULATOR_JOBS }], { listed: [workflowRun(5), workflowRun(4)] });
    assert.deepEqual(reruns, RERUN_FAILED);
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
