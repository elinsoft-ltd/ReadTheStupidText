#!/usr/bin/env node
/**
 * Slice 734 part B: no repeat of an app build that already passed.
 *
 *   node .github/scripts/changed-since-pass.mjs <workflow file> <job> [--decide]
 *
 * Finds the newest run of this pull request (same workflow file, this pull request's number, not the current run) in which
 * <job> reached a verdict. A skipped or cancelled job is passed over (a skipped job also ends its run green, so the run says
 * nothing). A passed job gives the commit it built; then it prints the pull request's OWN files that differ between that
 * commit and now, one per line. "Own" = the pull request's changes against its merge base with main, by content, deletions
 * included, so work merged in from main does not count (Decision 2) while a file both sides changed does.
 * It prints the single line `*` ("everything") with no earlier pass, when the newest verdict is a failure, when a commit is
 * unreadable (force-push) and on any API or git error. It never fails the job.
 *
 * --decide also matches the files with the workflow's own `on.pull_request.paths` (the last matching pattern decides) and
 * appends `build=true|false` to $GITHUB_OUTPUT and a line to $GITHUB_STEP_SUMMARY. Only an explicit `false` skips the build.
 *
 * Environment: GITHUB_TOKEN, GITHUB_REPOSITORY, GITHUB_RUN_ID, PR_NUMBER, PR_HEAD_SHA, BASE_REF (default origin/main),
 * GITHUB_API_URL (default https://api.github.com).
 */
import { spawnSync } from 'node:child_process';
import { appendFileSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const EVERYTHING = '*';
const PASSED = 'success';
const FAILED = 'failure';
const FAILED_CONCLUSIONS = new Set(['failure', 'timed_out']);
const RUN_LIMIT = 30;
const GIT_MAX_BUFFER = 256 * 1024 * 1024;
const NONE = '';
const WORKFLOW_DIR = '.github/workflows/';

/** Pure: the verdict of job `name` in a run's jobs: 'success', 'failure' or null (never ran, skipped or cancelled). A matrix job is every `name (leg)`. */
export function jobVerdict(jobs, name) {
    const legs = jobs.filter((job) => job.name === name || job.name.startsWith(`${name} (`));
    const verdicts = legs.map((job) => (job.conclusion === 'success' ? PASSED : FAILED_CONCLUSIONS.has(job.conclusion) ? FAILED : null));
    if (verdicts.length === 0 || verdicts.includes(FAILED)) return verdicts.includes(FAILED) ? FAILED : null;
    return verdicts.every((v) => v === PASSED) ? PASSED : null;
}

/** Pure: of `runs` (newest first by run_number), those of this pull request, never the current run. */
export function runsOfPullRequest(runs, prNumber, currentRunId) {
    return runs
        .filter((run) => String(run.id) !== String(currentRunId) && (run.pull_requests ?? []).some((pr) => pr.number === Number(prNumber)))
        .sort((a, b) => b.run_number - a.run_number)
        .slice(0, RUN_LIMIT);
}

/** The commit of the newest run in which `job` passed: { sha, runId }, or null when there is none or the newest verdict is a failure. */
export async function findPassedRun(runs, jobsOf, job) {
    for (const run of runs) {
        const verdict = jobVerdict(await jobsOf(run), job);
        if (verdict === PASSED) return { sha: run.head_sha, runId: run.id };
        if (verdict === FAILED) return null;
    }
    return null;
}

/** git(args) -> trimmed stdout, throws on a non-zero exit. */
export function makeGit(cwd) {
    return (args) => {
        const result = spawnSync('git', args, { cwd, encoding: 'utf8', maxBuffer: GIT_MAX_BUFFER });
        if (result.status !== 0) throw new Error(`git ${args.join(' ')}: ${result.stderr}`);
        return result.stdout;
    };
}

const splitNul = (text) => text.split(String.fromCharCode(0)).filter(Boolean);

/** The pull request's own files at `commit`: changed against the merge base with `base`, deletions included. */
export function ownFiles(git, base, commit) {
    const mergeBase = git(['merge-base', base, commit]).trim();
    return splitNul(git(['diff', '--name-only', '-z', '--no-renames', mergeBase, commit]));
}

/** A file's own state at `commit`: its blob, '' for a deletion, null when the file is not one of the pull request's own. */
function ownState(git, commit, own, file) {
    if (!own.has(file)) return null;
    try { return git(['rev-parse', `${commit}:${file}`]).trim(); } catch { return NONE; }
}

/** The own files whose content differs between `then` and `now` (a file own on one side only counts). */
export function changedOwnFiles(git, base, then, now) {
    const ownThen = new Set(ownFiles(git, base, then));
    const ownNow = new Set(ownFiles(git, base, now));
    return [...new Set([...ownThen, ...ownNow])]
        .filter((file) => ownState(git, then, ownThen, file) !== ownState(git, now, ownNow, file))
        .sort();
}

function globToRegExp(pattern) {
    let source = '';
    for (let i = 0; i < pattern.length; i++) {
        const c = pattern[i];
        if (c === '*' && pattern[i + 1] === '*') {
            if (pattern[i + 2] === '/') { source += '(?:.*/)?'; i += 2; } else { source += '.*'; i += 1; }
        } else if (c === '*') source += '[^/]*';
        else if (c === '?') source += '[^/]';
        else source += c.replace(/[.+^${}()|[\]\\]/g, '\\$&');
    }
    return new RegExp(`^${source}$`);
}

/** Pure: GitHub `paths` semantics for one file: the last matching pattern decides, `!` excludes, no match = no run. */
export function pathsRun(paths, file) {
    let run = false;
    for (const pattern of paths) {
        const negated = pattern.startsWith('!');
        if (globToRegExp(negated ? pattern.slice(1) : pattern).test(file)) run = !negated;
    }
    return run;
}

/** Pure: the `on.pull_request.paths` list of a workflow (single-quoted items under the 4-space `paths:` key; blank and comment lines are skipped like the parity test; any other unreadable line gives []). */
export function readPullRequestPaths(text) {
    const lines = text.split(/\r?\n/);
    const start = lines.findIndex((line) => line === '    paths:');
    if (start < 0) return [];
    const paths = [];
    for (const line of lines.slice(start + 1)) {
        if (/^\s*(#.*)?$/.test(line)) continue;
        if (/^ {0,5}\S/.test(line)) break; // the next key: the list is over
        const item = /^ {6}- '([^']+)'\s*(#.*)?$/.exec(line);
        if (!item) return []; // a line we cannot read inside the list: no list, so the build runs (never a partial list)
        paths.push(item[1]);
    }
    return paths;
}

/** Pure: true only when files are a real list and none of them starts the app's workflow. */
export function canSkip(files, paths) {
    return files.length > 0 ? files.every((file) => file !== EVERYTHING && !pathsRun(paths, file)) : true;
}

async function api(path, env) {
    const response = await fetch(`${env.GITHUB_API_URL ?? 'https://api.github.com'}/${path}`, {
        headers: { Authorization: `Bearer ${env.GITHUB_TOKEN}`, Accept: 'application/vnd.github+json' },
    });
    if (!response.ok) throw new Error(`${path}: HTTP ${response.status}`);
    return response.json();
}

/** Resolves to { files, reason, runId }: files is a list or [EVERYTHING]. Never throws. */
export async function filesSincePass({ workflow, job, env, git, apiGet = (path) => api(path, env) }) {
    try {
        const repo = env.GITHUB_REPOSITORY;
        const file = workflow.split('/').pop();
        const runs = (await apiGet(`repos/${repo}/actions/workflows/${file}/runs?event=pull_request&per_page=100`)).workflow_runs;
        const jobsOf = async (run) => (await apiGet(`repos/${repo}/actions/runs/${run.id}/jobs?filter=latest&per_page=100`)).jobs;
        const found = await findPassedRun(runsOfPullRequest(runs, env.PR_NUMBER, env.GITHUB_RUN_ID), jobsOf, job);
        if (!found) return { files: [EVERYTHING], reason: 'no earlier run of this pull request passed this job (or the newest one failed)' };
        git(['cat-file', '-e', `${found.sha}^{commit}`]);
        const files = changedOwnFiles(git, env.BASE_REF ?? 'origin/main', found.sha, env.PR_HEAD_SHA);
        return { files, runId: found.runId, sha: found.sha, reason: `the pull request's own files changed since run ${found.runId} (${found.sha.slice(0, 9)}) passed` };
    } catch (error) {
        return { files: [EVERYTHING], reason: `could not tell (${String(error.message).split('\n')[0]})` };
    }
}

function report(decision, env) {
    const line = decision.build
        ? `Build runs: ${decision.reason}.`
        : `Build skipped: ${decision.reason}; none of the ${decision.runId ? `files changed since run ${decision.runId}` : 'files'} is on this app's list.`;
    console.log(line);
    if (env.GITHUB_OUTPUT) appendFileSync(env.GITHUB_OUTPUT, `build=${decision.build}\n`);
    if (env.GITHUB_STEP_SUMMARY) appendFileSync(env.GITHUB_STEP_SUMMARY, `${line}\n`);
}

async function main(argv, env) {
    const [workflow, job] = argv.filter((arg) => !arg.startsWith('--'));
    const since = await filesSincePass({ workflow, job, env, git: makeGit(process.cwd()) });
    if (!argv.includes('--decide')) { console.log(since.files.join('\n')); return; }
    let paths = [];
    try { paths = readPullRequestPaths(readFileSync(workflow.includes('/') ? workflow : WORKFLOW_DIR + workflow, 'utf8')); } catch { /* no-fallback: no list means the build runs */ }
    const skip = since.files[0] !== EVERYTHING && paths.length > 0 && canSkip(since.files, paths);
    report({ build: !skip, reason: since.reason, runId: since.runId }, env);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    main(process.argv.slice(2), process.env).catch((error) => { console.log(`${EVERYTHING}\n${error.message}`); process.exit(0); });
}
