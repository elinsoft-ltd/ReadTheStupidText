// Slice 354 items 4 and 7, Slice 633 item 18: reruns the jobs of a failed run that no hosted runner ever took.
// A pull request run is left alone when a newer pull request run of the same workflow and branch exists: its rerun would take
// the concurrency slot and cancel the newer one, which covers the same changes. No other run is checked against newer runs.
// How many attempts a run gets (release-* once) is the workflow's `if`, not this script.
// Run by rerun-no-runner.yml with RUN_ID, RUN_ATTEMPT, GH_REPO and GH_TOKEN; prints and writes what it did to the step summary.
import { execFileSync } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const CANCELLED = 'cancelled';
const FINE_CONCLUSIONS = ['success', 'skipped', null];
const PULL_REQUEST = 'pull_request';
const GH_MAX_BUFFER_BYTES = 1 << 26;

/** A job that ended `cancelled` with no step run never got a runner. */
export const isNoRunner = (job) => job.conclusion === CANCELLED && job.steps.length === 0;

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

/** Reads the run and, for a pull request run, the newest runs like it; the run that supersedes it, or null. */
function readSuperseding({ repo, runId }, gh) {
    const run = JSON.parse(gh(['api', `repos/${repo}/actions/runs/${runId}`]));
    if (run.event !== PULL_REQUEST) return null;
    const query = new URLSearchParams({ branch: run.head_branch, event: run.event, per_page: '20' });
    const listed = JSON.parse(gh(['api', `repos/${repo}/actions/workflows/${run.workflow_id}/runs?${query}`]));
    return findSuperseding(run, listed.workflow_runs);
}

/** Reads the jobs, writes the summary and makes the one rerun call when there is one to make. */
export function rerunNoRunner(run, { gh, log, summary }) {
    const plan = planRerun(run.runId, readJobs(run, gh));
    summary(plan.before);
    if (plan.args === null) return;
    const newer = readSuperseding(run, gh);
    if (newer) {
        summary(`Not rerunning run ${run.runId}: the newer run ${newer.id} (number ${newer.run_number}, ${newer.event} on ${newer.head_branch}) supersedes it.`);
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
