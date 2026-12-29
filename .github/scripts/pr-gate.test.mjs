import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { verdict, Verdict, hasOutsideCause, failedActionsRuns, failStandsMinutes, rerunnableRuns, standMinutesFor, failureHasStood, readJobCached } from './pr-gate.mjs';

const OWN = 'all-checks';
const run = (name, status, conclusion = null) => ({ name, status, conclusion });

test('passes when every other check finished green, skipped or neutral', () => {
  const runs = [run(OWN, 'in_progress'), run('test', 'completed', 'success'),
    run('ios', 'completed', 'skipped'), run('lint', 'completed', 'neutral')];
  assert.equal(verdict(runs, [{ context: 'Workers Builds', state: 'success' }], OWN).verdict, Verdict.Pass);
});

test('ignores its own check run', () => {
  assert.equal(verdict([run(OWN, 'in_progress')], [], OWN).verdict, Verdict.Pass);
});

test('waits while a check run is queued or running, or a status is pending', () => {
  assert.equal(verdict([run('android', 'queued')], [], OWN).verdict, Verdict.Pending);
  assert.deepEqual(verdict([], [{ context: 'cf', state: 'pending' }], OWN).waiting, ['cf']);
});

test('fails on a failed, cancelled or timed-out check run, even while others still run', () => {
  for (const conclusion of ['failure', 'cancelled', 'timed_out', 'action_required']) {
    const result = verdict([run('windows', 'completed', conclusion), run('ios', 'in_progress')], [], OWN);
    assert.equal(result.verdict, Verdict.Fail, conclusion);
    assert.deepEqual(result.failed, [`windows: ${conclusion}`]);
  }
});

test('waits on a workflow run that has not completed, but not on its own run', () => {
  const workflowRuns = [{ id: 7, name: 'pr-gate', status: 'in_progress' }, { id: 8, name: 'android', status: 'queued' }];
  const result = verdict([], [], OWN, workflowRuns, '7');
  assert.equal(result.verdict, Verdict.Pending);
  assert.deepEqual(result.waiting, ['android (workflow run)']);
  assert.equal(verdict([], [], OWN, [{ id: 7, name: 'pr-gate', status: 'in_progress' }], '7').verdict, Verdict.Pass);
  assert.equal(verdict([], [], OWN, [{ id: 8, name: 'x', status: 'completed', conclusion: 'success' }], '7').verdict, Verdict.Pass);
});

// ClaudeSkills Slice 601 item 5: pull request workflows no longer cancel the running run, so the newest push's run sits `pending` in its concurrency group (no job, no check run yet) until the older one ends.
test('a run of the head that waits in its concurrency group (pending, no check run yet) holds the gate; the gate passes only once it has run', () => {
  const waiting = [{ id: 8, name: 'dinoreader', status: 'pending', event: 'pull_request', workflow_id: 3, head_branch: 'b', run_number: 5 }];
  const result = verdict([run('suite', 'completed', 'success')], [], OWN, waiting, '7');
  assert.equal(result.verdict, Verdict.Pending);
  assert.deepEqual(result.waiting, ['dinoreader (workflow run)']);
  for (const status of ['queued', 'waiting', 'requested', 'in_progress']) assert.equal(verdict([], [], OWN, [{ ...waiting[0], status }], '7').verdict, Verdict.Pending, status);
  const done = [{ ...waiting[0], status: 'completed', conclusion: 'success', check_suite_id: 4 }];
  assert.equal(verdict([{ ...run('suite', 'completed', 'success'), check_suite: { id: 4 } }], [], OWN, done, '7').verdict, Verdict.Pass);
});

test('a pending run is not "superseded" by a cancelled older run, and a cancelled run that never started does not hold the gate once a newer one ran', () => {
  const base = { name: 'dinoreader', event: 'pull_request', workflow_id: 3, head_branch: 'b' };
  const replaced = { ...base, id: 1, run_number: 4, status: 'completed', conclusion: 'cancelled', check_suite_id: 10 };
  const pending = { ...base, id: 2, run_number: 5, status: 'pending' };
  assert.equal(verdict([], [], OWN, [replaced, pending], '7').verdict, Verdict.Pending, 'the newer run still waits');
  assert.equal(verdict([], [], OWN, [replaced, { ...pending, status: 'completed', conclusion: 'success' }], '7').verdict, Verdict.Pass, 'the newer run finished green');
});

test('a failure with something still running reports the waiting list', () => {
  const result = verdict([run('windows', 'completed', 'failure')], [], OWN, [{ id: 8, name: 'ios', status: 'queued' }], '7');
  assert.equal(result.verdict, Verdict.Fail);
  assert.deepEqual(result.waiting, ['ios (workflow run)']);
});

test('fails on a completed workflow run that failed without any check run, but not one that has check runs', () => {
  const broken = { id: 9, name: 'android', status: 'completed', conclusion: 'startup_failure', check_suite_id: 90 };
  assert.deepEqual(verdict([], [], OWN, [broken], '7').failed, ['android (workflow run): startup_failure']);
  const withRun = { ...run('build', 'completed', 'success'), check_suite: { id: 90 } };
  const rerunGreen = { ...broken, conclusion: 'failure' };
  assert.equal(verdict([withRun], [], OWN, [rerunGreen], '7').verdict, Verdict.Pass);
  assert.equal(verdict([], [], OWN, [{ ...broken, conclusion: 'cancelled' }], '7').verdict, Verdict.Pass);
  const noSuiteId = { id: 9, name: 'android', status: 'completed', conclusion: 'failure' };
  assert.equal(verdict([run('build', 'completed', 'success')], [], OWN, [noSuiteId], '7').verdict, Verdict.Fail);
});

// ---- Slice 728 C: marking a draft ready starts a second run of the same workflow on the same commit ----
const PR_RUN = { workflow_id: 1, name: 'ios', event: 'pull_request', head_branch: 'feat/x', status: 'completed' };
const older = { ...PR_RUN, id: 10, run_number: 5, check_suite_id: 100, conclusion: 'cancelled' };
const newer = { ...PR_RUN, id: 11, run_number: 6, check_suite_id: 101, conclusion: 'success' };
const inSuite = (id, status, conclusion) => ({ ...run('build', status, conclusion), check_suite: { id } });
const gate = (checkRuns, workflowRuns) => verdict(checkRuns, [], OWN, workflowRuns, '7');

test('a cancelled run superseded by a newer run of the same workflow, event and branch is ignored', () => {
  const runs = [inSuite(100, 'completed', 'cancelled'), inSuite(101, 'completed', 'success')];
  const result = gate(runs, [newer, older]);
  assert.equal(result.verdict, Verdict.Pass);
  assert.equal(result.counted, 1);
});

test('a cancelled run stays pending while the newer run has not finished', () => {
  const running = { ...newer, status: 'in_progress', conclusion: null };
  const result = gate([inSuite(100, 'completed', 'cancelled')], [older, running]);
  assert.equal(result.verdict, Verdict.Pending);
  assert.equal(result.counted, 0);
});

test('a newer skipped or cancelled run does not hide an older cancelled one', () => {
  const oldCheck = inSuite(100, 'completed', 'cancelled');
  const skipped = { ...newer, conclusion: 'skipped' };
  assert.deepEqual(gate([oldCheck, inSuite(101, 'completed', 'skipped')], [older, skipped]).failed, ['build: cancelled']);
  assert.deepEqual(gate([oldCheck], [older, { ...newer, conclusion: 'cancelled' }]).failed, ['build: cancelled']);
});

test('an older failed run still fails beside a newer green or check-less cancelled run', () => {
  const failedRun = { ...older, conclusion: 'failure' };
  const oldCheck = inSuite(100, 'completed', 'failure');
  assert.deepEqual(gate([oldCheck, inSuite(101, 'completed', 'success')], [failedRun, newer]).failed, ['build: failure']);
  assert.deepEqual(gate([oldCheck], [failedRun, { ...newer, conclusion: 'cancelled' }]).failed, ['build: failure']);
});

test('an unfinished older run is not ignored', () => {
  const unfinished = { ...older, status: 'in_progress', conclusion: null };
  assert.equal(gate([inSuite(101, 'completed', 'success')], [newer, unfinished]).verdict, Verdict.Pending);
});

test('a newer run of another branch does not supersede', () => {
  const runs = [inSuite(100, 'completed', 'cancelled'), inSuite(101, 'completed', 'success')];
  assert.deepEqual(gate(runs, [older, { ...newer, head_branch: 'feat/y' }]).failed, ['build: cancelled']);
});

test('an older skipped or green run does not hide the newer run failing, cancelled or still running', () => {
  for (const conclusion of ['skipped', 'success']) {
    const old = { ...older, conclusion };
    const oldCheck = inSuite(100, 'completed', conclusion);
    for (const bad of ['failure', 'cancelled']) {
      const result = gate([oldCheck, inSuite(101, 'completed', bad)], [old, { ...newer, conclusion: bad }]);
      assert.deepEqual(result.failed, [`build: ${bad}`]);
    }
    const running = { ...newer, status: 'in_progress', conclusion: null };
    assert.equal(gate([oldCheck, inSuite(101, 'in_progress')], [old, running]).verdict, Verdict.Pending);
    assert.equal(gate([oldCheck], [old, { ...running, status: 'queued' }]).verdict, Verdict.Pending);
  }
});

test('a run of another event or workflow, or one without a workflow id, is never superseded', () => {
  const runs = [inSuite(100, 'completed', 'cancelled'), inSuite(101, 'completed', 'success')];
  for (const other of [{ event: 'workflow_dispatch' }, { workflow_id: 2 }, { workflow_id: undefined }]) {
    assert.equal(gate(runs, [{ ...older, ...other }, newer]).verdict, Verdict.Fail, JSON.stringify(other));
  }
});

test('an older failed hand run still fails beside a newer green hand run of the same workflow', () => {
  const byHand = { event: 'workflow_dispatch' };
  const runs = [inSuite(100, 'completed', 'failure'), inSuite(101, 'completed', 'success')];
  const result = gate(runs, [{ ...older, ...byHand, conclusion: 'failure' }, { ...newer, ...byHand }]);
  assert.deepEqual(result.failed, ['build: failure']);
});

test('a check run with no check suite, or of a suite no workflow run owns, still counts beside a superseded run', () => {
  for (const foreign of [run('Workers Builds', 'completed', 'failure'),
    { ...run('Workers Builds', 'completed', 'failure'), check_suite: { id: 999 } }]) {
    const { check_suite_id: _dropped, ...noSuite } = older;
    assert.deepEqual(gate([foreign], [older, newer]).failed, ['Workers Builds: failure']);
    assert.deepEqual(gate([foreign], [noSuite, newer]).failed, ['Workers Builds: failure']);
  }
});

test('the skipped iOS job of a draft passes', () => {
  assert.equal(gate([inSuite(100, 'completed', 'skipped')], [{ ...older, conclusion: 'skipped' }]).verdict, Verdict.Pass);
});

test('pr-gate and dinoreader-ios run again on ready_for_review, and the iOS job skips a draft', () => {
  const workflow = (file) => readFileSync(new URL(`../workflows/${file}`, import.meta.url), 'utf8');
  const types = /^ {2}pull_request:\r?\n {4}branches: \[main\]\r?\n {4}types: \[opened, synchronize, reopened, ready_for_review\]\r?$/m;
  assert.match(workflow('pr-gate.yml'), types);
  assert.match(workflow('dinoreader-ios.yml'), types);
  // Slice 733 D1 + 734 B3: `preflight` waits for `changed`, and `build` asks for a Mac only after a passed `preflight`.
  assert.match(workflow('dinoreader-ios.yml'),
    /^ {2}preflight:\r?\n {4}needs: changed\r?\n(?: {4}#.*\r?\n)* {4}if: \$\{\{ !cancelled\(\) && needs\.changed\.outputs\.build != 'false' && \(github\.event_name != 'pull_request' \|\| !github\.event\.pull_request\.draft\) \}\}\r?$/m);
  assert.match(workflow('dinoreader-ios.yml'),
    /^ {2}build:\r?\n {4}needs: \[changed, preflight\]\r?\n(?: {4}#.*\r?\n)* {4}if: \$\{\{ !cancelled\(\) && needs\.preflight\.result == 'success' && needs\.changed\.outputs\.build != 'false' && \(github\.event_name != 'pull_request' \|\| !github\.event\.pull_request\.draft\) \}\}\r?$/m);
});

test('fails on a failed or errored commit status', () => {
  assert.equal(verdict([], [{ context: 'cf', state: 'failure' }], OWN).verdict, Verdict.Fail);
  assert.equal(verdict([], [{ context: 'cf', state: 'error' }], OWN).verdict, Verdict.Fail);
});

// Slice 733 part E: a failure with an outside-cause marker stands 45 minutes, not 10.
const actionsRun = (id, suite, conclusion = 'failure') => ({ id, name: `job ${id}`, status: 'completed', conclusion, app: { slug: 'github-actions' }, check_suite: { id: suite } });
const markedFailure = { conclusion: 'failure', steps: [{ name: 'Build', conclusion: 'failure' }, { name: 'Outside cause', conclusion: 'success' }] };

test('the marker counts only when its step ran in a failed job', () => {
  assert.equal(hasOutsideCause(markedFailure), true);
  assert.equal(hasOutsideCause({ ...markedFailure, steps: [{ name: 'Outside cause', conclusion: 'skipped' }] }), false);
  assert.equal(hasOutsideCause({ ...markedFailure, conclusion: 'success' }), false);
  assert.equal(hasOutsideCause({ conclusion: 'failure' }), false);
});

test('a failed job with the marker makes the failure stand 45 minutes; no marker, 10', () => {
  assert.equal(failStandsMinutes([markedFailure]), 45);
  assert.equal(failStandsMinutes([{ conclusion: 'failure', steps: [] }, markedFailure]), 45);
  assert.equal(failStandsMinutes([{ conclusion: 'failure', steps: [] }]), 10);
  assert.equal(failStandsMinutes([]), 10);
});

test('only failed Actions check runs of a run that may be rerun are read: not a release, not green, not another app', () => {
  const runs = [actionsRun(1, 10), actionsRun(2, 20), actionsRun(3, 10, 'success'), { ...actionsRun(4, 10), app: { slug: 'cloudflare' } }];
  const workflowRuns = [{ id: 1, name: 'dinoreader-ios', check_suite_id: 10, status: 'completed', conclusion: 'failure' },
    { id: 2, name: 'release-dino', check_suite_id: 20, status: 'completed', conclusion: 'failure' }];
  assert.deepEqual(failedActionsRuns(runs, workflowRuns, 'all-checks').map((run) => run.id), [1]);
});

// Slice 750 part O (733e findings 1, 2, 4): only a run the rerun script will rerun stands 45 minutes, and main's wiring is tested.
const wfRun = (name, suite, attempt = 1) => ({ id: suite, name, check_suite_id: suite, run_attempt: attempt, status: 'completed', conclusion: 'failure' });
const failingResult = { verdict: Verdict.Fail, failed: ['x: failure'], waiting: [], counted: 1 };

test('rerunnableRuns keeps only a watched workflow on its first attempt', () => {
  const runs = [actionsRun(1, 10), actionsRun(2, 20), actionsRun(3, 30), actionsRun(4, 40)];
  const workflowRuns = [wfRun('dinoreader-ios-sim', 10), wfRun('tests', 20), wfRun('store-screenshots', 30, 2), wfRun('dinoreader-ios', 40, 1)];
  assert.deepEqual(rerunnableRuns(runs, workflowRuns).map((r) => r.id), [1, 4]);
});

test('a marked job in an unwatched workflow or after the one rerun stands only 10 minutes, and no job is read', async () => {
  let reads = 0;
  const readJobs = async () => { reads += 1; return [markedFailure]; };
  for (const wf of [wfRun('tests', 10), wfRun('dinoreader-ios-sim', 10, 2)]) {
    assert.equal(await standMinutesFor([actionsRun(1, 10)], [wf], 'all-checks', failingResult, readJobs), 10);
  }
  assert.equal(reads, 0);
});

test('a marked job of a watched first attempt stands 45 minutes; the jobs are read only while failing with nothing running', async () => {
  const readJobs = async () => [markedFailure];
  const runs = [actionsRun(1, 10)];
  const workflowRuns = [wfRun('dinoreader-ios-sim', 10)];
  assert.equal(await standMinutesFor(runs, workflowRuns, 'all-checks', failingResult, readJobs), 45);
  const readFails = async () => { throw new Error('must not read'); };
  assert.equal(await standMinutesFor(runs, workflowRuns, 'all-checks', { ...failingResult, waiting: ['y'] }, readFails), 10);
  assert.equal(await standMinutesFor(runs, workflowRuns, 'all-checks', { verdict: Verdict.Pending, failed: [], waiting: ['y'] }, readFails), 10);
});

test('failureHasStood: the 45 against 10 minutes decides when the same failure has stood', (t) => {
  t.mock.timers.enable({ apis: ['Date'], now: 0 });
  const state = { key: null, since: 0 };
  assert.equal(failureHasStood(state, failingResult, 10), false);
  t.mock.timers.tick(11 * 60000);
  assert.equal(failureHasStood(state, failingResult, 45), false);
  assert.equal(failureHasStood(state, failingResult, 10), true);
  t.mock.timers.tick(35 * 60000);
  assert.equal(failureHasStood(state, failingResult, 45), true);
  assert.equal(failureHasStood(state, { ...failingResult, waiting: ['y'] }, 10), false);
  assert.equal(state.key, null);
});

test('readJobCached reads a job once, and does not remember a failed read', async () => {
  const cache = new Map();
  let calls = 0;
  const ok = async () => { calls += 1; return markedFailure; };
  assert.equal(await readJobCached(cache, { id: 5 }, ok), markedFailure);
  assert.equal(await readJobCached(cache, { id: 5 }, ok), markedFailure);
  assert.equal(calls, 1);
  const bad = async () => { throw new Error('boom'); };
  assert.deepEqual(await readJobCached(cache, { id: 6 }, bad), { conclusion: 'failure', steps: [] });
  assert.equal(cache.has(6), false);
});
