// Slice 354 items 4 and 7, Slice 633 item 18: reruns the jobs of a failed run that no hosted runner ever took.
// A run that newer runs replace is left alone ("newer": same workflow and branch, higher run number):
// - a pull_request run when any newer pull_request run exists;
// - a release-* run (any event, a newer run of any event) when a newer run waits in this run's concurrency group (the rerun
//   would cancel it), or newer runs already succeeded in every job this run got no runner for, or this run has published
//   nothing and a newer run is unfinished or has published. A published release whose upload got no runner is still retried
//   while the newer runs have not shipped it.
// Every other run is never skipped.
// Run by rerun-no-runner.yml with RUN_ID, RUN_ATTEMPT, GH_REPO and GH_TOKEN; prints and writes what it did to the step summary.
import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const CANCELLED = 'cancelled';
const SUCCESS = 'success';
const FINE_CONCLUSIONS = [SUCCESS, 'skipped', null];
const PULL_REQUEST = 'pull_request';
const RELEASE_WORKFLOW_PREFIX = 'release-';
const PUBLISH_JOB_PREFIX = 'release-publish';
const PENDING = 'pending';
const COMPLETED = 'completed';
const DISPATCH = 'workflow_dispatch';
const FIX_MERGE_MARK = '/fix/';
const GH_MAX_BUFFER_BYTES = 1 << 26;

/** GitHub cancels a job no runner took after about 15 minutes; one displaced by a newer job ends sooner. */
const MIN_NO_RUNNER_WAIT_MS = 14 * 60 * 1000;

const endedWithoutAStep = (job) => job.conclusion === CANCELLED && job.steps.length === 0;

/** A job that ended `cancelled` with no step run, after waiting as long as a job no runner takes. */
export const isNoRunner = (job) => endedWithoutAStep(job)
    && Date.parse(job.completed_at) - Date.parse(job.created_at) >= MIN_NO_RUNNER_WAIT_MS;

/** The no-runner jobs, and the other jobs that did not succeed (failed, or cancelled after running a step). */
export function splitJobs(jobs) {
    return {
        noRunner: jobs.filter(isNoRunner),
        others: jobs.filter((job) => !FINE_CONCLUSIONS.includes(job.conclusion) && !isNoRunner(job)),
    };
}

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

const readJobPages = (gh, path) => JSON.parse(gh(['api', '--paginate', '--slurp', path])).flatMap((page) => page.jobs);

// A job a rerun did not repeat keeps its `completed_at` but gets the new attempt's `created_at`.
const isCarriedOver = (job) => endedWithoutAStep(job) && Date.parse(job.completed_at) < Date.parse(job.created_at);

const firstCreatedAt = (job, records) => records
    .filter((record) => record.name === job.name && record.completed_at === job.completed_at)
    .map((record) => record.created_at)
    .sort()[0] ?? job.created_at;

/** The jobs of the attempt that just finished; a carried-over one gets the `created_at` of the attempt it ran in. */
export function readJobs({ repo, runId, attempt }, gh) {
    const jobs = readJobPages(gh, `repos/${repo}/actions/runs/${runId}/attempts/${attempt}/jobs`);
    if (!jobs.some(isCarriedOver)) return jobs;
    const records = readJobPages(gh, `repos/${repo}/actions/runs/${runId}/jobs?filter=all`);
    return jobs.map((job) => (isCarriedOver(job) ? { ...job, created_at: firstCreatedAt(job, records) } : job));
}

/** The `candidates` of the same workflow and branch as `run` with a higher run number, newest first. */
function newerRuns(run, candidates) {
    return candidates
        .filter((other) => other.workflow_id === run.workflow_id
            && other.head_branch === run.head_branch
            && other.run_number > run.run_number)
        .sort((a, b) => b.run_number - a.run_number);
}

const describeRun = (run) => `${run.id} (number ${run.run_number}, ${run.event} on ${run.head_branch})`;

const hasPublished = (jobs) => jobs.some((job) => job.conclusion === SUCCESS && job.name.startsWith(PUBLISH_JOB_PREFIX));

// Mirrors the release workflows' `concurrency.group` (one branch is assumed; `contains` there ignores case).
function concurrencyGroup(run) {
    if (run.event === DISPATCH) return DISPATCH;
    return run.head_commit.message.toLowerCase().includes(FIX_MERGE_MARK) ? `fix-${run.head_sha}` : 'push';
}

/** Why release `run` is not rerun, or null. `newer` is newest first; their jobs are read only until one settles it. */
function releaseSkipReason(run, jobs, newer, readRunJobs) {
    const group = concurrencyGroup(run);
    const pending = newer.find((other) => other.status === PENDING && concurrencyGroup(other) === group);
    if (pending) return `the newer run ${describeRun(pending)} is waiting in the concurrency group and a rerun would cancel it`;
    const unpublished = !hasPublished(jobs);
    const unfinished = unpublished && newer.find((other) => other.status !== COMPLETED);
    if (unfinished) return `this run has published nothing and the newer run ${describeRun(unfinished)} is not completed`;
    const missed = splitJobs(jobs).noRunner.map((job) => job.name);
    const uncovered = new Set(missed);
    for (const other of newer) {
        const newerJobs = readRunJobs(other);
        newerJobs.filter((job) => job.conclusion === SUCCESS).forEach((job) => uncovered.delete(job.name));
        if (uncovered.size === 0) return `newer runs, down to ${describeRun(other)}, already succeeded in ${missed.join(', ')}`;
        if (unpublished && hasPublished(newerJobs)) return `this run has published nothing and the newer run ${describeRun(other)} has published`;
    }
    return null;
}

/** Reads the run and the newer runs that can replace it; why it is not rerun, or null. */
function readSkipReason({ repo, runId }, jobs, gh) {
    const run = JSON.parse(gh(['api', `repos/${repo}/actions/runs/${runId}`]));
    const isRelease = run.name.startsWith(RELEASE_WORKFLOW_PREFIX);
    if (!isRelease && run.event !== PULL_REQUEST) return null;
    const filter = isRelease ? { per_page: '100' } : { event: run.event, per_page: '20' };
    const query = new URLSearchParams({ branch: run.head_branch, ...filter });
    const listed = JSON.parse(gh(['api', `repos/${repo}/actions/workflows/${run.workflow_id}/runs?${query}`]));
    const newer = newerRuns(run, listed.workflow_runs);
    if (isRelease) return releaseSkipReason(run, jobs, newer, (other) => readJobPages(gh, `repos/${repo}/actions/runs/${other.id}/jobs`));
    const superseding = newer.find((other) => other.event === run.event);
    return superseding ? `the newer run ${describeRun(superseding)} supersedes it` : null;
}

/** Reads the jobs, writes the summary and makes the one rerun call when there is one to make. */
export function rerunNoRunner(run, { gh, log, summary }) {
    const jobs = readJobs(run, gh);
    const plan = planRerun(run.runId, jobs);
    summary(plan.before);
    if (plan.args === null) return;
    const skipReason = readSkipReason(run, jobs, gh);
    if (skipReason) {
        summary(`Not rerunning run ${run.runId}: ${skipReason}.`);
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
    const run = { repo: required('GH_REPO'), runId: required('RUN_ID'), attempt: required('RUN_ATTEMPT') };
    const summaryFile = process.env.GITHUB_STEP_SUMMARY;
    rerunNoRunner(run, {
        gh: (args) => execFileSync('gh', args, { encoding: 'utf8', maxBuffer: GH_MAX_BUFFER_BYTES }),
        log: console.log,
        summary: (line) => {
            console.log(line);
            if (summaryFile) appendFileSync(summaryFile, `${line}\n`);
        },
    });
}

if (isEntryPoint(import.meta.url)) main();
