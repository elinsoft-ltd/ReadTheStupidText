#!/usr/bin/env node
// Slice 456: the one always-run check that `main` requires. Every other PR workflow is path-filtered, so a required
// check on any of them would block PRs that never start it. This waits until every other check run and commit status on
// the PR's head commit has finished, then passes only when none failed. Auto-merge (dependabot-auto-merge.yml) waits on it.
//
// Usage: node pr-gate.mjs <owner/repo> <sha> <own check name> <own run id>   (needs GH_TOKEN; gh on PATH)
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';

const execFileAsync = promisify(execFile);

const OK_CONCLUSIONS = new Set(['success', 'neutral', 'skipped']);
const OK_STATES = new Set(['success']);
const PENDING_STATES = new Set(['pending']);
const POLL_SECONDS = 30;
const SETTLE_SECONDS = 90;        // other workflows' check runs may not exist yet in the first minute
const STABLE_POLLS = 2;           // "all finished" must hold on two polls in a row before passing
const MAX_MINUTES = 170;          // the job's timeout-minutes is 180; the slowest PR build (Dino iOS) takes about 50
const FAIL_STANDS_MINUTES = 10;   // a failure with nothing running must stand this long before the gate fails (time to re-run the red job)
const OUTSIDE_CAUSE_STANDS_MINUTES = 45; // Slice 733 part E: rerun-no-runner reruns a marked job once after 30 minutes, and the rerun needs time to finish
const OUTSIDE_CAUSE_STEP = 'Outside cause';
const RELEASE_PREFIX = 'release-';  // a release run is never rerun for an outside cause
// The workflows rerun-no-runner.mjs reruns for an outside cause (its OUTSIDE_RERUN_WORKFLOWS), and only once: a run on attempt 2 is not rerun again.
const OUTSIDE_RERUN_WORKFLOWS = ['dinoreader-ios', 'dinoreader-ios-sim', 'store-screenshots'];
const READ_TRIES = 5;             // a failed `gh api` read is retried before it fails the gate
const READ_RETRY_SECONDS = 15;

export const Verdict = Object.freeze({ Pending: 'pending', Pass: 'pass', Fail: 'fail' });

const NOTHING_CHECKED = new Set(['skipped', 'cancelled']);

/**
 * Whether a cancelled `pull_request` run has a newer one of the same workflow and branch on the head commit that was
 * neither skipped nor cancelled (still running counts; a re-run keeps its number). A failed, green, skipped or
 * unfinished run is never superseded. Runs of any other event all count: two hand runs can check different things.
 */
const isSuperseded = (wf, workflowRuns) => wf.conclusion === 'cancelled' && wf.event === 'pull_request'
  && wf.workflow_id != null
  && workflowRuns.some((other) => other.workflow_id === wf.workflow_id && other.event === wf.event
    && other.head_branch === wf.head_branch && other.run_number > wf.run_number
    && !NOTHING_CHECKED.has(other.conclusion));

/**
 * Pure: drops the superseded cancelled runs of one head commit and their check runs (Slice 728). Marking a draft ready
 * starts a second run on the same commit and cancels the first, and the API's `filter=latest` is per check suite, so
 * the cancelled check runs stay listed. A check run that no superseded run owns (Cloudflare, other apps) is kept.
 */
export function withoutSuperseded(checkRuns, workflowRuns) {
  const superseded = new Set(workflowRuns.filter((wf) => isSuperseded(wf, workflowRuns)));
  const suites = new Set([...superseded].map((wf) => wf.check_suite_id).filter((id) => id != null));
  return {
    checkRuns: checkRuns.filter((run) => !suites.has(run.check_suite?.id)),
    workflowRuns: workflowRuns.filter((wf) => !superseded.has(wf)),
  };
}

/**
 * Pure: the gate's verdict from the head commit's check runs, statuses and workflow runs, leaving out its own check
 * run, its own workflow run and superseded runs. A workflow run that has not completed counts as still waiting even
 * before it has created any check run. `counted` is the number of check runs the verdict looked at.
 */
export function verdict(allCheckRuns, statuses, ownName, allWorkflowRuns = [], ownRunId = '') {
  const { checkRuns, workflowRuns } = withoutSuperseded(allCheckRuns, allWorkflowRuns);
  const others = checkRuns.filter((run) => run.name !== ownName);
  const failed = [
    ...others.filter((run) => run.status === 'completed' && !OK_CONCLUSIONS.has(run.conclusion))
      .map((run) => `${run.name}: ${run.conclusion}`),
    ...statuses.filter((s) => !OK_STATES.has(s.state) && !PENDING_STATES.has(s.state))
      .map((s) => `${s.context}: ${s.state}`),
    // A workflow run can fail with no check run at all (a broken workflow file, startup_failure, action_required).
    // A cancelled run is left out: concurrency cancels superseded runs, and its jobs' check runs carry any real failure.
    ...workflowRuns.filter((wf) => wf.status === 'completed' && String(wf.id) !== String(ownRunId)
      && !OK_CONCLUSIONS.has(wf.conclusion) && wf.conclusion !== 'cancelled'
      && !checkRuns.some((run) => wf.check_suite_id != null && run.check_suite?.id === wf.check_suite_id))
      .map((wf) => `${wf.name} (workflow run): ${wf.conclusion}`),
  ];
  const waiting = [
    ...others.filter((run) => run.status !== 'completed').map((run) => run.name),
    ...statuses.filter((s) => PENDING_STATES.has(s.state)).map((s) => s.context),
    ...workflowRuns.filter((wf) => wf.status !== 'completed' && String(wf.id) !== String(ownRunId))
      .map((wf) => `${wf.name} (workflow run)`),
  ];
  const counted = others.length;
  if (failed.length > 0) return { verdict: Verdict.Fail, failed, waiting, counted };
  return { verdict: waiting.length > 0 ? Verdict.Pending : Verdict.Pass, failed: [], waiting, counted };
}

/** Pure: a failed job whose `Outside cause` step ran (a skipped step does not count). */
export const hasOutsideCause = (job) => job.conclusion === 'failure'
  && (job.steps ?? []).some((step) => step.name === OUTSIDE_CAUSE_STEP && step.conclusion === 'success');

/** Pure: the failed GitHub Actions check runs of the head commit that a rerun may repeat (not a release-* run's, not superseded ones). */
export function failedActionsRuns(allCheckRuns, allWorkflowRuns, ownName) {
  const { checkRuns, workflowRuns } = withoutSuperseded(allCheckRuns, allWorkflowRuns);
  const releaseSuites = new Set(workflowRuns.filter((wf) => String(wf.name).startsWith(RELEASE_PREFIX)).map((wf) => wf.check_suite_id));
  return checkRuns.filter((run) => run.name !== ownName && run.status === 'completed' && !OK_CONCLUSIONS.has(run.conclusion)
    && run.app?.slug === 'github-actions' && !releaseSuites.has(run.check_suite?.id));
}

/** Pure: the failed check runs whose workflow run is still due its one outside-cause rerun (a watched workflow, on attempt 1). */
export function rerunnableRuns(failedRuns, workflowRuns) {
  const dueSuites = new Set(workflowRuns
    .filter((wf) => OUTSIDE_RERUN_WORKFLOWS.includes(wf.name) && Number(wf.run_attempt ?? 1) < 2)
    .map((wf) => wf.check_suite_id));
  return failedRuns.filter((run) => dueSuites.has(run.check_suite?.id));
}

/** Pure: how long a failure must stand: 45 minutes when a failed job marked an outside cause, else 10. */
export const failStandsMinutes = (failedJobs) => (failedJobs.some(hasOutsideCause) ? OUTSIDE_CAUSE_STANDS_MINUTES : FAIL_STANDS_MINUTES);

const sleep = (seconds) => new Promise((resolve) => setTimeout(resolve, seconds * 1000));

async function ghJson(path) {
  for (let attempt = 1; ; attempt += 1) {
    try {
      const { stdout } = await execFileAsync('gh', ['api', '--paginate', '--slurp', path],
        { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
      return JSON.parse(stdout);
    } catch (error) {
      if (attempt >= READ_TRIES) throw error;
      console.log(`gh api ${path} failed (try ${attempt} of ${READ_TRIES}): ${error.message.split('\n')[0]}`);
      await sleep(READ_RETRY_SECONDS);
    }
  }
}

async function readChecks(repo, sha) {
  const runs = (await ghJson(`repos/${repo}/commits/${sha}/check-runs?filter=latest&per_page=100`))
    .flatMap((page) => page.check_runs);
  const statuses = (await ghJson(`repos/${repo}/commits/${sha}/status?per_page=100`))
    .flatMap((page) => page.statuses);
  const workflowRuns = (await ghJson(`repos/${repo}/actions/runs?head_sha=${sha}&per_page=100`))
    .flatMap((page) => page.workflow_runs);
  return { runs, statuses, workflowRuns };
}

/** One job read through `fetchJob`, remembered by check run id: a finished job never changes and a rerun is a new job id. A failed read counts as no marker and is not remembered. */
export async function readJobCached(cache, run, fetchJob) {
  if (cache.has(run.id)) return cache.get(run.id);
  try {
    const job = await fetchJob(run.id);
    cache.set(run.id, job);
    return job;
  } catch (error) {
    console.log(`gh api job ${run.id} failed: ${error.message.split('\n')[0]}`);
    return { conclusion: 'failure', steps: [] };
  }
}

/** A check run of GitHub Actions is the job with the same id; its steps say whether the marker ran. */
const readFailedJobs = (repo, runs, cache) => Promise.all(runs.map((run) => readJobCached(cache, run, async (id) => {
  const { stdout } = await execFileAsync('gh', ['api', `repos/${repo}/actions/jobs/${id}`], { encoding: 'utf8' });
  return JSON.parse(stdout);
})));

/** Tracks how long the same failure has stood with nothing running; true once it has stood `minutes` long. */
export function failureHasStood(state, result, minutes = FAIL_STANDS_MINUTES) {
  if (result.verdict !== Verdict.Fail || result.waiting.length > 0) {
    state.key = null;
    return false;
  }
  const key = result.failed.join('\n');
  if (key !== state.key) {
    state.key = key;
    state.since = Date.now();
  }
  return (Date.now() - state.since) / 60000 >= minutes;
}

/** 45 minutes when a failed job marked an outside cause (it is rerun once after 30), else 10; reads jobs only while the gate is failing with nothing running. */
export async function standMinutesFor(runs, workflowRuns, ownName, result, readJobs) {
  if (result.verdict !== Verdict.Fail || result.waiting.length > 0) return FAIL_STANDS_MINUTES;
  const due = rerunnableRuns(failedActionsRuns(runs, workflowRuns, ownName), workflowRuns);
  return due.length === 0 ? FAIL_STANDS_MINUTES : failStandsMinutes(await readJobs(due));
}

async function main([repo, sha, ownName, ownRunId]) {
  if (!repo || !sha || !ownName || !ownRunId) {
    throw new Error('usage: pr-gate.mjs <owner/repo> <sha> <own check name> <own run id>');
  }
  const started = Date.now();
  const failure = { key: null, since: 0 };
  const jobCache = new Map();
  const readJobs = (due) => readFailedJobs(repo, due, jobCache);
  let stable = 0;
  while ((Date.now() - started) / 60000 < MAX_MINUTES) {
    const { runs, statuses, workflowRuns } = await readChecks(repo, sha);
    const result = verdict(runs, statuses, ownName, workflowRuns, ownRunId);
    const standMinutes = await standMinutesFor(runs, workflowRuns, ownName, result, readJobs);
    if (failureHasStood(failure, result, standMinutes)) {
      console.log(`Failed checks (stood ${standMinutes} minutes, nothing running):\n  ${result.failed.join('\n  ')}`);
      process.exit(1);
    }
    if (result.verdict === Verdict.Fail) {
      console.log(`Failing, waiting for a re-run or the rest:\n  ${result.failed.join('\n  ')}`);
      await sleep(POLL_SECONDS);
      continue;
    }
    const settled = (Date.now() - started) / 1000 >= SETTLE_SECONDS;
    stable = result.verdict === Verdict.Pass && settled ? stable + 1 : 0;
    if (stable >= STABLE_POLLS) {
      console.log(`All ${result.counted} other check runs and ${statuses.length} statuses passed.`);
      return;
    }
    console.log(`Waiting on: ${result.waiting.join(', ') || '(settling)'}`);
    await sleep(POLL_SECONDS);
  }
  console.log(`Gave up after ${MAX_MINUTES} minutes with checks still running.`);
  process.exit(1);
}

if (process.argv[1]?.endsWith('pr-gate.mjs')) {
  main(process.argv.slice(2)).catch((error) => { console.error(error.message); process.exit(1); });
}
