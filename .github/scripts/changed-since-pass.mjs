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
 * Slice 734 part C (the same rule for the other checks), options:
 *   <job> may be several jobs, comma separated: the files are the union of what changed since EACH job last passed, and `*` when any of them has no pass.
 *   --guard-lists  prints `*` (nothing may be narrowed on the strength of the older pass) when the list itself changed between that pass and now: .claude/test-map.json,
 *                  ship-targets.mjs, changed-since-pass.mjs, test-map.mjs, the workflow file and anything under .github/actions/. Whole-tree, not only the pull request's own files.
 *                  It also (1) ends the search for a pass at a run that says something against the job (not completed, cancelled, failed, unknown; see `speaksAgainst`), and (2) adds every file resolved by hand in a merge of main (`handResolvedSince`),
 *                  both as the merge check (`test-map.mjs verify`) does; any doubt prints `*`.
 *   --match <glob> (repeatable, with --decide) matches the files against these globs instead of the workflow's own `on.pull_request.paths` (a job whose list is narrower than its workflow's).
 *   --output <name> (with --decide) writes `<name>=true|false` instead of `build=`: one `changed` job can decide for several jobs of one workflow, each from its own pass.
 *
 * ClaudeSkills Slice 601 item 5: a run newer than this one (a higher run_number than GITHUB_RUN_NUMBER) is not looked at, and a run cancelled with no job at all (a pending run a newer push replaced;
 * `cancel-in-progress` is false for pull requests, the three app builds and the gate aside) says nothing. A cancelled run with jobs still counts against the job, as before.
 *
 * Environment: GITHUB_TOKEN, GITHUB_REPOSITORY, GITHUB_RUN_ID, GITHUB_RUN_NUMBER, PR_NUMBER, PR_HEAD_SHA, BASE_REF (default origin/main),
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

/**
 * Pure: of `runs` (newest first by run_number), those of this pull request, never the current run and, when `currentRunNumber` is given,
 * never a newer one (a later push's run says nothing about what this run must test; ClaudeSkills Slice 601 item 5).
 */
export function runsOfPullRequest(runs, prNumber, currentRunId, currentRunNumber = null) {
    const number = Number(currentRunNumber);
    const newer = (run) => currentRunNumber !== null && currentRunNumber !== undefined && currentRunNumber !== '' && Number.isFinite(number) && run.run_number > number;
    return runs
        .filter((run) => String(run.id) !== String(currentRunId) && !newer(run) && (run.pull_requests ?? []).some((pr) => pr.number === Number(prNumber)))
        .sort((a, b) => b.run_number - a.run_number)
        .slice(0, RUN_LIMIT);
}

/** The commit of the newest run in which `job` passed: { sha, runId }, or null when there is none or the newest verdict is a failure. */
export async function findPassedRun(runs, jobsOf, job, strict = false) {
    for (const run of runs) {
        const jobs = await jobsOf(run);
        if (strict && speaksAgainst(run, jobs, job)) return null;
        const verdict = jobVerdict(latestAttempts(jobs), job);
        if (verdict === PASSED) return { sha: run.head_sha, runId: run.id };
        if (verdict === FAILED) return null;
    }
    return null;
}

const CALM_JOBS = ['success', 'skipped']; // what a job may say and still be passed over (test-map.mjs: QUIET)
const CALM_RUNS = [...CALM_JOBS, 'neutral']; // test-map.mjs: CALM_RUNS
const COMPLETED = 'completed';

/**
 * Pure: a run that was cancelled before any job of it existed (a pending run a newer push replaced under `cancel-in-progress: false`) never tested anything, so it says nothing
 * about any job. A cancelled run with even one job still counts against, as before (ClaudeSkills Slice 601 item 5).
 */
export const neverStarted = (run, jobs) => run.status === COMPLETED && run.conclusion === 'cancelled' && jobs.length === 0;

/**
 * Pure (--guard-lists): true when this run says something against the job, so the search for an older pass ends. Same rule as `runVerdict` / `skippedInBadRun` in test-map.mjs
 * (the merge check): a run not completed, a job (or a leg) that ended in anything but success or skipped, a skipped job in a run that did not end well, or no such job in a run that did not end well.
 * Any conclusion not known counts against the job.
 */
export function speaksAgainst(run, jobs, name) {
    if (run.status !== COMPLETED) return true;
    if (neverStarted(run, jobs)) return false;
    // GitHub lists a skipped matrix job without its leg (`selftests` for `selftests (pwsh)`), as `jobsAbout` in test-map.mjs does.
    const plain = /^(.+) \([^()]*\)$/.exec(name)?.[1];
    const legs = jobs.filter((job) => [name, plain].includes(job.name) || job.name.startsWith(`${name} (`));
    if (legs.length === 0) return !CALM_JOBS.includes(run.conclusion);
    // Every attempt, the newest first, up to the one that holds the job's success (`runVerdict` in test-map.mjs); jobs with no `run_attempt` are one attempt.
    for (const attempt of [...new Set(legs.map((job) => job.run_attempt ?? 0))].sort((a, b) => b - a)) {
        const own = legs.filter((job) => (job.run_attempt ?? 0) === attempt);
        if (!own.every((job) => CALM_JOBS.includes(job.conclusion))) return true;
        if (own.some((job) => job.conclusion === 'skipped') && !CALM_RUNS.includes(run.conclusion)) return true;
        if (own.some((job) => job.conclusion === PASSED)) return false;
    }
    return false;
}

/** Pure: the newest attempt of each job name (the API's `filter=latest`, which `filter=all` does not give). */
export function latestAttempts(jobs) {
    const newest = new Map();
    for (const job of jobs) if (!newest.has(job.name) || (job.run_attempt ?? 0) > (newest.get(job.name).run_attempt ?? 0)) newest.set(job.name, job);
    return [...newest.values()];
}

/** git(args) -> trimmed stdout, throws on a non-zero exit. */
export function makeGit(cwd) {
    const git = (args) => {
        const result = git.run(args);
        if (result.status !== 0) throw new Error(`git ${args.join(' ')}: ${result.stderr}`);
        return result.stdout;
    };
    git.run = (args) => spawnSync('git', args, { cwd, encoding: 'utf8', maxBuffer: GIT_MAX_BUFFER }); // { status, stdout, stderr }: a non-zero exit is not an error here
    return git;
}

/** The files whose change makes every older pass worthless: the list (test-map), the programs that read it and the picker. The workflow file itself is added per call. */
export const LIST_FILES = ['.claude/test-map.json', '.github/scripts/ship-targets.mjs', '.github/scripts/changed-since-pass.mjs', '.github/scripts/test-map.mjs'];
export const LIST_DIRS = ['.github/actions/'];

/** True when any list file differs (by content, deleted or new counts) between `then` and `now`. Throws on a git error, which the caller reads as "everything". */
export function listChanged(git, then, now, workflowFile) {
    const blob = (commit, file) => { try { return git(['rev-parse', `${commit}:${file}`]).trim(); } catch { return NONE; } };
    if ([...LIST_FILES, workflowFile].some((file) => blob(then, file) !== blob(now, file))) return true;
    return LIST_DIRS.some((dir) => git(['diff', '--name-only', '-z', '--no-renames', then, now, '--', dir]).length > 0);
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

/**
 * Files whose content in `merge` differs from what git makes of its two parents by itself, conflicted files included.
 * Same rule as `handResolved` in test-map.mjs (the merge check). Throws when git cannot redo the merge; the caller prints `*`.
 */
export function handResolvedFiles(git, merge, first, second) {
    const r = git.run(['merge-tree', '--write-tree', '--name-only', '--no-messages', '-z', first, second]);
    const [tree, ...conflicted] = (r.stdout ?? '').split(String.fromCharCode(0)).filter(Boolean);
    // Exit 1 is a conflict; with no file named (a directory rename) there is no telling what was resolved.
    if (!tree || !(r.status === 0 || (r.status === 1 && conflicted.length))) throw new Error(`git merge-tree can't redo the merge ${merge.slice(0, 7)}: ${String(r.stderr ?? '').trim()}`);
    return [...new Set([...conflicted, ...splitNul(git(['diff', '--name-only', '--no-renames', '-z', tree, merge]))])];
}

/**
 * Every file resolved by hand in a merge between `base` and `head` (before and after any pass). Throws on a merge with three parents,
 * a second parent that is not on `base`, or any git error: the caller prints `*`.
 */
export function handResolvedSince(git, base, head, from = base) {
    const files = new Set();
    for (const line of git(['rev-list', '--merges', '--parents', `${from}..${head}`]).split('\n').filter(Boolean)) {
        const [merge, first, second, third] = line.split(' ');
        if (third || !second) throw new Error(`merge ${merge.slice(0, 7)} does not have exactly two parents`);
        const onBase = git.run(['merge-base', '--is-ancestor', second, base]).status;
        if (onBase === 1) throw new Error(`merge ${merge.slice(0, 7)} brings in a commit that is not on ${base}`);
        if (onBase !== 0) throw new Error(`git merge-base --is-ancestor failed for merge ${merge.slice(0, 7)}`);
        for (const file of handResolvedFiles(git, merge, first, second)) files.add(file);
    }
    return [...files].sort();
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
    const all = text.split(/\r?\n/);
    // Only inside the `pull_request:` trigger (2-space key): a `push:` block's `paths:` above it is not read.
    const trigger = all.findIndex((line) => /^ {2}pull_request:\s*(#.*)?$/.test(line));
    if (trigger < 0) return [];
    const after = all.slice(trigger + 1);
    const end = after.findIndex((line) => /^ {0,2}\S/.test(line) && !/^\s*#/.test(line));
    const lines = end < 0 ? after : after.slice(0, end);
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

/** Every job record of a run: a run with more than one page of them (all attempts) would otherwise lose the newest attempt. */
async function allJobsOf(apiGet, path) {
    const jobs = [];
    for (let page = 1; page <= MAX_JOB_PAGES; page++) {
        const body = await apiGet(`${path}&page=${page}`);
        jobs.push(...body.jobs);
        if (body.jobs.length === 0 || !(body.total_count > jobs.length)) break;
    }
    return jobs;
}

const MAX_JOB_PAGES = 10;
const apiCache = new Map();

/** Resolves to { files, reason, runId }: files is a list or [EVERYTHING]. Never throws. `guard`: also everything when the list changed since the pass. */
export async function filesSincePass({ workflow, job, env, git, guard = false, apiGet = (path) => cached(path, env) }) {
    try {
        const repo = env.GITHUB_REPOSITORY;
        const file = workflow.split('/').pop();
        const runs = (await apiGet(`repos/${repo}/actions/workflows/${file}/runs?event=pull_request&per_page=100`)).workflow_runs;
        const jobsOf = (run) => allJobsOf(apiGet, `repos/${repo}/actions/runs/${run.id}/jobs?filter=${guard ? 'all' : 'latest'}&per_page=100`);
        const found = await findPassedRun(runsOfPullRequest(runs, env.PR_NUMBER, env.GITHUB_RUN_ID, env.GITHUB_RUN_NUMBER ?? null), jobsOf, job, guard);
        if (!found) return { files: [EVERYTHING], reason: `no earlier run of this pull request passed ${job} (or the newest one failed${guard ? ', was cancelled or is still running' : ''})` };
        git(['cat-file', '-e', `${found.sha}^{commit}`]);
        if (guard && listChanged(git, found.sha, env.PR_HEAD_SHA, workflow.replace(/^\.\//, ''))) {
            return { files: [EVERYTHING], reason: `the list of checks changed since run ${found.runId} passed ${job}` };
        }
        const base = env.BASE_REF ?? 'origin/main';
        // --guard-lists: a file resolved by hand in a merge of main counts as changed, whether the merge came before or after the pass (the merge check asks for it again on every later commit).
        const own = changedOwnFiles(git, base, found.sha, env.PR_HEAD_SHA);
        const files = guard ? [...new Set([...own, ...handResolvedSince(git, base, env.PR_HEAD_SHA)])].sort() : own;
        return { files, runId: found.runId, sha: found.sha, reason: `the pull request's own files changed since run ${found.runId} (${found.sha.slice(0, 9)}) passed ${job}` };
    } catch (error) {
        return { files: [EVERYTHING], reason: `could not tell (${String(error.message).split('\n')[0]})` };
    }
}

function cached(path, env) {
    if (!apiCache.has(path)) apiCache.set(path, api(path, env));
    return apiCache.get(path);
}

/** The union over several jobs (comma separated): everything as soon as one of them has no pass. Never throws. */
export async function filesSincePassOfJobs({ jobs, ...rest }) {
    const results = [];
    for (const job of jobs.split(',').map((name) => name.trim()).filter(Boolean)) results.push(await filesSincePass({ ...rest, job }));
    if (results.length === 0) return { files: [EVERYTHING], reason: 'no job named' };
    const everything = results.find((r) => r.files[0] === EVERYTHING);
    if (everything) return everything;
    const [first] = results;
    return { files: [...new Set(results.flatMap((r) => r.files))].sort(), runId: first.runId, sha: first.sha, reason: results.map((r) => r.reason).join('; ') };
}

function report(decision, env, output = 'build') {
    const line = decision.build
        ? `Build runs: ${decision.reason}.`
        : `Build skipped: ${decision.reason}; none of the ${decision.runId ? `files changed since run ${decision.runId}` : 'files'} is on this check's list.`;
    console.log(line);
    if (env.GITHUB_OUTPUT) appendFileSync(env.GITHUB_OUTPUT, `${output}=${decision.build}\n`);
    if (env.GITHUB_STEP_SUMMARY) appendFileSync(env.GITHUB_STEP_SUMMARY, `${line}\n`);
}

const VALUE_OPTIONS = new Set(['--match', '--output']);

/** Pure: { positional, flags, matches, output } from argv (`--match` repeats). */
export function parseArgs(argv) {
    const parsed = { positional: [], flags: new Set(), matches: [], output: 'build' };
    for (let i = 0; i < argv.length; i++) {
        const arg = argv[i];
        if (arg === '--match') parsed.matches.push(argv[++i] ?? '');
        else if (arg === '--output') parsed.output = argv[++i] ?? 'build';
        else if (arg.startsWith('--') && !VALUE_OPTIONS.has(arg)) parsed.flags.add(arg);
        else parsed.positional.push(arg);
    }
    return parsed;
}

/** Pure: skip only on an explicit, readable "none of these files is on the list". */
export function decideSkip(files, paths) {
    return files[0] !== EVERYTHING && paths.length > 0 && canSkip(files, paths);
}

async function main(argv, env) {
    const { positional: [workflow, jobs], flags, matches, output } = parseArgs(argv);
    const since = await filesSincePassOfJobs({ workflow, jobs, env, git: makeGit(process.cwd()), guard: flags.has('--guard-lists') });
    if (!flags.has('--decide')) {
        console.log(since.files.join('\n'));
        console.error(`${since.files[0] === EVERYTHING ? 'everything' : `${since.files.length} file(s)`}: ${since.reason}`);
        if (env.GITHUB_STEP_SUMMARY) appendFileSync(env.GITHUB_STEP_SUMMARY, `${jobs}: ${since.files[0] === EVERYTHING ? 'everything' : `${since.files.length} file(s)`} (${since.reason}).\n`);
        return;
    }
    let paths = matches;
    if (paths.length === 0) {
        try { paths = readPullRequestPaths(readFileSync(workflow.includes('/') ? workflow : WORKFLOW_DIR + workflow, 'utf8')); } catch { /* no-fallback: no list means the build runs */ }
    }
    report({ build: !decideSkip(since.files, paths), reason: since.reason, runId: since.runId }, env, output);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    main(process.argv.slice(2), process.env).catch((error) => { console.log(`${EVERYTHING}\n${error.message}`); process.exit(0); });
}
