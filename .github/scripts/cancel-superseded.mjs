#!/usr/bin/env node
/**
 * ClaudeSkills Slice 601 item 5, problem B: a push to a pull request used to cancel every running run of it (`cancel-in-progress`), and a cancelled run is no pass, so a notes
 * commit or an empty commit pushed while the tests ran made everything run again. The pull request workflows no longer cancel (`cancel-in-progress: false`; the gate and
 * the three app builds dinoreader-android, -ios and -windows.yml still do): the newer run waits, then skips what the older one passed (changed-since-pass.mjs). This script, run by cancel-superseded.yml on every push, cancels an older run only when the push changed
 * something that run tests, because its result would be thrown away anyway:
 *
 *   node .github/scripts/cancel-superseded.mjs
 *
 * For each run of this pull request that is not completed, on an older head than the new one, it asks whether
 *   - one of the pull request's OWN files changed between that head and the new one (by content, deletions included; work merged in from main does not count) or was resolved by hand
 *     in a merge in between (`changedOwnFiles`, `handResolvedSince`) and the workflow's own `on.pull_request.paths` start on it (a workflow with no list starts on any file), or
 *   - a list file of changed-since-pass.mjs (`LIST_FILES`, `.github/actions/`) or the workflow file itself changed (`listChanged`).
 * Only then does it cancel the run. Never `pr-gate` and never itself. On any doubt (a git or API error, an unreadable `paths` list, a head git cannot read, a fork's token) it cancels
 * nothing: that costs time, never a wrong result, because the newer run asks changed-since-pass.mjs what to test and a cancelled or unfinished run is never a pass for it.
 * It never fails the job: `all-checks` (pr-gate.yml) waits for this check like any other.
 *
 * Environment: GITHUB_TOKEN, GITHUB_REPOSITORY, GITHUB_RUN_ID, PR_NUMBER, PR_HEAD_SHA, BASE_REF (default origin/main), GITHUB_API_URL (default https://api.github.com),
 * GITHUB_STEP_SUMMARY.
 */
import { appendFileSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { changedOwnFiles, handResolvedSince, listChanged, makeGit, pathsRun, readPullRequestPaths } from './changed-since-pass.mjs';

/** Workflows this script never cancels: the gate (a cancelled gate is a merge without it) and this workflow itself. */
export const PROTECTED_WORKFLOWS = ['.github/workflows/pr-gate.yml', '.github/workflows/cancel-superseded.yml'];
/** The `status` values of a run that is not completed (a pending run waits on a concurrency group). */
export const OPEN_STATUSES = ['queued', 'in_progress', 'waiting', 'pending', 'requested'];
const PAGE_SIZE = 100;
const PATHS_KEY = /^ {4}paths:\s*$/m;
/** A workflow whose own concurrency group cancels a pull request's running run when a newer one starts (the three app builds). */
const CANCELS_ITSELF = /^ {2}cancel-in-progress:\s*(?:true|\$\{\{\s*github\.event_name\s*==\s*'pull_request'\s*\}\})\s*(?:#.*)?$/m;

/** Pure: a run's workflow file, `.github/workflows/x.yml` (the API appends `@refs/...` for a run of a branch or a pull request). */
export const workflowPath = (run) => String(run.path ?? '').split('@')[0];

/** Pure: the open pull_request runs of this pull request on an older head, never a protected workflow or this run; each once. */
export function olderOpenRuns(runs, { prNumber, headSha, ownRunId }) {
    const seen = new Set();
    return runs.filter((run) => {
        if (seen.has(run.id)) return false;
        seen.add(run.id);
        return run.event === 'pull_request' && OPEN_STATUSES.includes(run.status) && run.head_sha && run.head_sha !== headSha
            && String(run.id) !== String(ownRunId) && !PROTECTED_WORKFLOWS.includes(workflowPath(run))
            && (run.pull_requests ?? []).some((pr) => pr.number === Number(prNumber));
    });
}

/**
 * Pure: whether the push changed something the workflow tests. true / false, or null when it cannot tell (no workflow text, or a `paths:` list that cannot be read).
 * A changed list file or workflow file counts whatever the files are; a workflow with no `paths:` list starts on any file.
 */
export function pushChangesWhatItTests({ files, listsChanged, workflowText }) {
    if (listsChanged) return true;
    if (typeof workflowText !== 'string') return null;
    if (!PATHS_KEY.test(workflowText)) return files.length > 0;
    const paths = readPullRequestPaths(workflowText);
    if (paths.length === 0) return null;
    return files.some((file) => pathsRun(paths, file));
}

/** The files a push changed for one run: the pull request's own files between the run's head and the new one, plus every file resolved by hand in a merge in between. Throws on any git error. */
export function pushedFiles(git, base, then, now) {
    git(['cat-file', '-e', `${then}^{commit}`]);
    // Only a run of an OLDER head of this branch is superseded: a late job for an older push must never cancel the run of a newer head (review finding 1, s601-high.md).
    if (git.run(['merge-base', '--is-ancestor', then, now]).status !== 0) throw new Error(`${then.slice(0, 9)} is not an older commit of ${now.slice(0, 9)}`);
    return [...new Set([...changedOwnFiles(git, base, then, now), ...handResolvedSince(git, base, now, then)])].sort();
}

/** One run's verdict: { cancel: boolean, why }. Never throws: any error is a doubt, which cancels nothing. */
export function judgeRun(run, { git, base, headSha, readWorkflow }) {
    const workflow = workflowPath(run);
    try {
        const files = pushedFiles(git, base, run.head_sha, headSha);
        const listsChanged = listChanged(git, run.head_sha, headSha, workflow);
        const workflowText = readWorkflow(workflow);
        const verdict = pushChangesWhatItTests({ files, listsChanged, workflowText });
        if (verdict === null) return { cancel: false, why: `${workflow}: cannot tell which files start it` };
        if (verdict) return { cancel: true, why: `the push changed what ${workflow} tests (${listsChanged ? 'its list or the workflow itself' : files.slice(0, 3).join(', ')})` };
        const outcome = CANCELS_ITSELF.test(workflowText)
            ? 'this script leaves it, but GitHub cancels it when the newer run starts (its own cancel-in-progress)'
            : 'it keeps running and the newer run skips what it passes';
        return { cancel: false, why: `the push changed nothing ${workflow} tests: ${outcome}` };
    } catch (error) {
        return { cancel: false, why: `${workflow}: could not tell (${String(error.message).split('\n')[0]})` };
    }
}

/** Resolves to the decisions for the open runs of the pull request: [{ run, cancel, why }]. `readWorkflow(path)` gives the workflow's text or null. */
export function decideAll(runs, context) {
    return olderOpenRuns(runs, context).map((run) => ({ run, ...judgeRun(run, context) }));
}

function apiOf(env) {
    const base = env.GITHUB_API_URL ?? 'https://api.github.com';
    return async (method, path) => {
        const response = await fetch(`${base}/${path}`, { method, headers: { Authorization: `Bearer ${env.GITHUB_TOKEN}`, Accept: 'application/vnd.github+json' } });
        if (!response.ok) throw new Error(`${method} ${path}: HTTP ${response.status}`);
        return method === 'GET' ? response.json() : null;
    };
}

/** The not-completed pull_request runs of the repository, one query per open status (the API takes one status at a time). */
export async function listOpenRuns(api, repo) {
    const pages = await Promise.all(OPEN_STATUSES.map((status) => api('GET', `repos/${repo}/actions/runs?event=pull_request&status=${status}&per_page=${PAGE_SIZE}`)));
    return pages.flatMap((page) => page.workflow_runs ?? []);
}

/** True only when the pull request's head right now is `headSha`; an API error or a different head is false (cancel nothing). */
export async function isCurrentHead(api, repo, prNumber, headSha) {
    try {
        const pull = await api('GET', `repos/${repo}/pulls/${prNumber}`);
        return Boolean(headSha) && pull?.head?.sha === headSha;
    } catch {
        return false; // no-fallback: an unreadable head is a doubt, which cancels nothing
    }
}

/** Cancels each decided run; one failed cancel (a fork's read-only token) is reported and does not stop the others. Returns the lines to print. */
export async function cancelDecided(decisions, api, repo) {
    const lines = [];
    for (const { run, cancel, why } of decisions) {
        const name = `${run.name} (run ${run.id}, ${String(run.head_sha).slice(0, 9)})`;
        if (!cancel) { lines.push(`kept ${name}: ${why}`); continue; }
        try {
            await api('POST', `repos/${repo}/actions/runs/${run.id}/cancel`);
            lines.push(`cancelled ${name}: ${why}`);
        } catch (error) {
            lines.push(`kept ${name}: could not cancel it (${String(error.message).split('\n')[0]})`);
        }
    }
    return lines;
}

async function main(env) {
    const api = apiOf(env);
    const git = makeGit(process.cwd());
    const repo = env.GITHUB_REPOSITORY;
    if (!(await isCurrentHead(api, repo, env.PR_NUMBER, env.PR_HEAD_SHA))) {
        console.log('cancelled nothing: a newer push has already replaced this head (its own job decides)');
        return;
    }
    const runs = await listOpenRuns(api, repo);
    const readWorkflow = (path) => { try { return readFileSync(path, 'utf8'); } catch { return null; } }; // no-fallback: no text means a doubt, which cancels nothing
    const context = { prNumber: env.PR_NUMBER, headSha: env.PR_HEAD_SHA, ownRunId: env.GITHUB_RUN_ID, git, base: env.BASE_REF ?? 'origin/main', readWorkflow };
    const lines = await cancelDecided(decideAll(runs, context), api, repo);
    const text = lines.length ? lines.join('\n') : 'no older run of this pull request is still open';
    console.log(text);
    if (env.GITHUB_STEP_SUMMARY) appendFileSync(env.GITHUB_STEP_SUMMARY, `${text}\n`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    main(process.env).catch((error) => { console.log(`cancelled nothing: ${String(error.message).split('\n')[0]}`); }).finally(() => process.exit(0));
}
