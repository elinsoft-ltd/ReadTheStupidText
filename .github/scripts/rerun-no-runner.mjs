// Slice 354 items 4 and 7, Slice 633 item 18: reruns the jobs of a failed run that no hosted runner ever took.
// A pull request run is left alone when a newer pull request run of the same workflow and branch exists: its rerun would take
// the concurrency slot and cancel the newer one, which covers the same changes. No other run is checked against newer runs.
// How many attempts a run gets (release-* once) is the workflow's `if`, not this script.
// Slice 733 part E: the same script also reruns, once, a failed job of dinoreader-ios, dinoreader-ios-sim or store-screenshots
// whose `Outside cause` step ran (a download or service outside our control), after a 30-minute wait. Never for a release-* run.
// Run by rerun-no-runner.yml with RUN_ID, RUN_ATTEMPT, GH_REPO and GH_TOKEN; prints and writes what it did to the step summary.
import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const CANCELLED = 'cancelled';
const FINE_CONCLUSIONS = ['success', 'skipped', null];
const PULL_REQUEST = 'pull_request';
const GH_MAX_BUFFER_BYTES = 1 << 26;
export const OUTSIDE_CAUSE_STEP = 'Outside cause';
export const OUTSIDE_WAIT_SECONDS = 30 * 60;
/** The only workflows that get the outside-cause rerun; a release-* run (a release or a store upload) never does. */
export const OUTSIDE_RERUN_WORKFLOWS = ['dinoreader-ios', 'dinoreader-ios-sim', 'store-screenshots'];

/** A job that ended `cancelled` with no step run never got a runner. */
export const isNoRunner = (job) => job.conclusion === CANCELLED && job.steps.length === 0;

/** The no-runner jobs, and the other jobs that did not succeed (failed, or cancelled after running a step). */
export function splitJobs(jobs) {
    return {
        noRunner: jobs.filter(isNoRunner),
        others: jobs.filter((job) => !FINE_CONCLUSIONS.includes(job.conclusion) && !isNoRunner(job)),
    };
}

/** A failed job whose `Outside cause` step ran. A step that did not run is listed `skipped` and does not count. */
export const hasOutsideCause = (job) => job.conclusion === 'failure'
    && (job.steps ?? []).some((step) => step.name === OUTSIDE_CAUSE_STEP && step.conclusion === 'success');

const ids = (jobs) => jobs.map((job) => job.id).join(' ');

/**
 * What to do for one run: `args` for the single `gh` call (null: nothing to rerun), an optional `warning`, and the
 * summary lines before and after the call. One call per run, so a second never clashes with the attempt the first started.
 */
export function planRerun(runId, jobs) {
    const { noRunner, others } = splitJobs(jobs);
    if (noRunner.length === 0) return { args: null, before: 'No job was cancelled without running a step: not rerunning.' };
    const before = `Jobs cancelled with no step run (no runner took them): ${ids(noRunner)}`;
    if (others.length === 0) {
        return { args: ['run', 'rerun', String(runId), '--failed'], before, after: `Reran the no-runner jobs of run ${runId} (--failed).` };
    }
    // `--failed` would also repeat a job that failed for a real reason. The jobs API id is what `--job` takes.
    const first = noRunner[0].id;
    return {
        args: ['run', 'rerun', String(runId), '--job', String(first)],
        warning: `Run ${runId} also has other non-success jobs (${ids(others)}); rerunning only the first no-runner job ${first}. Other no-runner jobs: ${ids(noRunner.slice(1)) || 'none'}`,
        before,
        after: `Reran only no-runner job ${first} of run ${runId}.`,
    };
}

/**
 * The one outside-cause rerun: `args` (null: none), `before` and `after` summary lines. Only for a watched workflow, only when
 * no earlier attempt of the run had a marker job, and only the first marked job (`--job`: a failed preflight job brings the Mac
 * job that needed it; other failed jobs are not repeated).
 */
export function planOutsideRerun(runId, workflowName, jobs, readEarlierJobs) {
    if (!OUTSIDE_RERUN_WORKFLOWS.includes(workflowName)) return { args: null, before: `${workflowName}: no outside-cause rerun for this workflow.` };
    const marked = jobs.filter(hasOutsideCause);
    if (marked.length === 0) return { args: null, before: 'No failed job ran the Outside cause step: not rerunning.' };
    if (readEarlierJobs().some(hasOutsideCause)) return { args: null, before: 'An earlier attempt already had an outside cause and was rerun once: not rerunning again.' };
    const first = marked[0].id;
    return {
        args: ['run', 'rerun', String(runId), '--job', String(first)],
        before: `Jobs that marked an outside cause: ${ids(marked)}; rerunning ${first} after ${OUTSIDE_WAIT_SECONDS / 60} minutes.`,
        after: `Reran outside-cause job ${first} of run ${runId}.`,
    };
}

/** The jobs of the attempt that just finished, from every page of the jobs API. */
export function readJobs({ repo, runId, attempt }, gh) {
    const pages = JSON.parse(gh(['api', '--paginate', '--slurp', `repos/${repo}/actions/runs/${runId}/attempts/${attempt}/jobs`]));
    return pages.flatMap((page) => page.jobs);
}

/** The newest of `candidates` that replaces the pull request `run` (same workflow, branch and event, higher run number), or null. */
function findSuperseding(run, candidates) {
    const newer = candidates.filter((other) => other.workflow_id === run.workflow_id
        && other.head_branch === run.head_branch
        && other.event === run.event
        && other.run_number > run.run_number);
    return newer.sort((a, b) => b.run_number - a.run_number)[0] ?? null;
}

/** The run, as the API gives it. */
const readRun = ({ repo, runId }, gh) => JSON.parse(gh(['api', `repos/${repo}/actions/runs/${runId}`]));

/** For a pull request run, the newest run like it that replaces it; else null. */
function readSuperseding({ repo }, run, gh) {
    if (run.event !== PULL_REQUEST) return null;
    const query = new URLSearchParams({ branch: run.head_branch, event: run.event, per_page: '20' });
    const listed = JSON.parse(gh(['api', `repos/${repo}/actions/workflows/${run.workflow_id}/runs?${query}`]));
    return findSuperseding(run, listed.workflow_runs);
}

/** The jobs of every attempt before this one. */
function readEarlierJobs(run, gh) {
    const last = Number(run.attempt) - 1;
    return Array.from({ length: Math.max(last, 0) }, (_, i) => readJobs({ ...run, attempt: i + 1 }, gh)).flat();
}

/** Why the planned rerun must not go ahead now (a newer run, or a person already reran the run), or null. */
function blockedReason(run, gh) {
    const current = readRun(run, gh);
    if (current.run_attempt !== undefined && String(current.run_attempt) !== String(run.attempt)) {
        return `Not rerunning run ${run.runId}: it is already on attempt ${current.run_attempt}.`;
    }
    const newer = readSuperseding(run, current, gh);
    if (!newer) return null;
    return `Not rerunning run ${run.runId}: the newer run ${newer.id} (number ${newer.run_number}, ${newer.event} on ${newer.head_branch}) supersedes it.`;
}

/** The plan for the run: the no-runner rerun first; else, when `run.name` allows it, the one outside-cause rerun (with a wait). */
function choosePlan(run, jobs, gh) {
    const plan = planRerun(run.runId, jobs);
    if (plan.args !== null) return { ...plan, waitSeconds: 0 };
    const outside = planOutsideRerun(run.runId, run.name ?? '', jobs, () => readEarlierJobs(run, gh));
    return { ...outside, before: `${plan.before} ${outside.before}`, waitSeconds: outside.args ? OUTSIDE_WAIT_SECONDS : 0 };
}

/** Reads the jobs, writes the summary and makes the one rerun call when there is one to make. The newer-run check is made after any wait. */
export function rerunNoRunner(run, { gh, log, summary, sleep = () => {} }) {
    const plan = choosePlan(run, readJobs(run, gh), gh);
    summary(plan.before);
    if (plan.args === null) return;
    if (plan.waitSeconds > 0) sleep(plan.waitSeconds);
    const blocked = blockedReason(run, gh);
    if (blocked) {
        summary(blocked);
        return;
    }
    if (plan.warning) log(`::warning::${plan.warning}`);
    gh(plan.args);
    summary(plan.after);
}

function required(name) {
    const value = process.env[name];
    if (!value) throw new Error(`${name} is not set`);
    return value;
}

function main() {
    const run = { repo: required('GH_REPO'), runId: required('RUN_ID'), attempt: required('RUN_ATTEMPT'), name: process.env.RUN_NAME ?? '' };
    const summaryFile = process.env.GITHUB_STEP_SUMMARY;
    rerunNoRunner(run, {
        gh: (args) => execFileSync('gh', args, { encoding: 'utf8', maxBuffer: GH_MAX_BUFFER_BYTES }),
        log: console.log,
        sleep: (seconds) => execFileSync('sleep', [String(seconds)]),
        summary: (line) => {
            console.log(line);
            if (summaryFile) appendFileSync(summaryFile, `${line}\n`);
        },
    });
}

if (isEntryPoint(import.meta.url)) main();
