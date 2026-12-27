#!/usr/bin/env node
/**
 * Slice 733 part B: runs one command with tries, a wait between tries and a time limit per try that kills the whole process group.
 * Only for downloads and setup (never a build or a test, which must never write the outside-cause marker).
 *
 *   node .github/scripts/retry.mjs [--tries 3] [--wait 20] [--limit 300] [--label <name>] [--cause none|download|timeout|service:<url>]
 *                                  [--fallback '<shell command>'] -- <command> [args...]
 *   --tries     tries of the command (default 3; the release uploads pass 5)
 *   --wait      seconds; the wait after try n is n times this (default 20)
 *   --limit     seconds per try; 0 = none. On the limit the command and every child it started get KILL
 *   --cause     when the outside-cause marker is written after the last failure: `none` never (a best-effort call whose failure does not fail its step: `|| true`, `exit 0`),
 *               `download` always (the step only fetches a pinned tool),
 *               `service:<url>` when that URL then fails the reachability check (no answer, 5xx or 403), `timeout` (default) only when a try hit its limit
 *   --fallback  a second source: a shell command run once after the last failed try (same limit)
 * Each retry adds one line to $GITHUB_STEP_SUMMARY. The marker is `OUTSIDE_CAUSE=1` appended to $GITHUB_ENV: the workflow's `Outside cause` step runs on `env.OUTSIDE_CAUSE == '1'`.
 * Each try gets RETRY_ATTEMPT=<n> in its environment (the second source: tries + 1), so a script can clean up after an earlier try only when it is a retry.
 * After the last failed try it prints `::error::<label> failed after <n> tries`. The marker may only come from a failure that fails its step: a best-effort call passes `--cause none`.
 * Exit code: that of the last try (124 on a time limit).
 */
import { spawn } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const OUTSIDE_CAUSE_LINE = 'OUTSIDE_CAUSE=1';
export const TIMEOUT_EXIT = 124;
const DEFAULTS = { tries: 3, wait: 20, limit: 0, label: '', cause: 'timeout', fallback: '' };

/** Pure: `argv` (after the node and script names) to `{ ...options, command }`; throws on a missing command or a bad number. */
export function parseArgs(argv) {
    const options = { ...DEFAULTS };
    const split = argv.indexOf('--');
    if (split < 0 || split === argv.length - 1) throw new Error('usage: retry.mjs [options] -- <command> [args...]');
    const flags = argv.slice(0, split);
    for (let i = 0; i < flags.length; i += 2) {
        const name = flags[i].replace(/^--/, '');
        const value = flags[i + 1];
        if (!(name in DEFAULTS) || value === undefined) throw new Error(`unknown or incomplete option ${flags[i]}`);
        options[name] = typeof DEFAULTS[name] === 'number' ? Number(value) : value;
        if (typeof DEFAULTS[name] === 'number' && !(options[name] >= 0)) throw new Error(`${flags[i]} needs a number, got ${value}`);
    }
    if (options.tries < 1) throw new Error('--tries must be at least 1');
    if (!/^(none|download|timeout|service:\S+)$/.test(options.cause)) throw new Error(`--cause must be none, download, timeout or service:<url>, got ${options.cause}`);
    return { ...options, command: argv.slice(split + 1) };
}

/** Pure: the summary line for a failed try that will be tried again. */
export function retryLine(label, attempt, tries, outcome, waitSeconds) {
    return `- retry: ${label} try ${attempt} of ${tries} ${outcome}, trying again in ${waitSeconds} s`;
}

/** Pure: does a failed reachability check count as "the service is down" (no answer, a 5xx or a 403); any other answer is up. */
export function serviceIsDown(status) {
    return status === null || status === 403 || status >= 500;
}

/** Runs the command once in its own process group; resolves `{ code, timedOut }`. On the limit the whole group gets KILL. */
export function runOnce(command, limitSeconds, extraEnv = {}) {
    return new Promise((resolve) => {
        const child = spawn(command[0], command.slice(1), { stdio: 'inherit', detached: true, env: { ...process.env, ...extraEnv } });
        let timedOut = false;
        let cancelledBy = null;
        // The child runs in its own group, so a cancelled job's SIGTERM/SIGINT would stop only this helper: pass it on to the whole group.
        const forward = (signal) => {
            cancelledBy = signal;
            try { process.kill(-child.pid, signal); } catch { /* the group is already gone */ }
        };
        const onTerm = () => forward('SIGTERM');
        const onInt = () => forward('SIGINT');
        process.on('SIGTERM', onTerm);
        process.on('SIGINT', onInt);
        const timer = limitSeconds > 0 ? setTimeout(() => {
            timedOut = true;
            try { process.kill(-child.pid, 'SIGKILL'); } catch { /* the group is already gone */ }
        }, limitSeconds * 1000) : null;
        const done = (code) => {
            if (timer) clearTimeout(timer);
            process.off('SIGTERM', onTerm);
            process.off('SIGINT', onInt);
            resolve({ code: timedOut ? TIMEOUT_EXIT : (code ?? 1), timedOut, cancelledBy });
        };
        child.on('error', (error) => { console.error(`::error::could not start ${command[0]}: ${error.message}`); done(127); });
        child.on('close', done);
    });
}

async function probe(url) {
    try {
        return (await fetch(url, { method: 'HEAD', signal: AbortSignal.timeout(15000) })).status;
    } catch { // no-fallback: a failed probe is the answer "no answer"
        return null;
    }
}

/** The whole run. `deps` is replaced in the tests: `run`, `sleep`, `probe`, `summary(line)`, `mark()`, `log(line)`. Returns the exit code. */
export async function retry(options, deps = {}) {
    const run = deps.run ?? runOnce;
    const sleep = deps.sleep ?? ((seconds) => new Promise((r) => setTimeout(r, seconds * 1000)));
    const summary = deps.summary ?? writeSummary;
    const mark = deps.mark ?? writeMarker;
    const log = deps.log ?? console.log;
    const label = options.label || options.command.join(' ').slice(0, 60);
    let result = { code: 1, timedOut: false };
    let anyTimeout = false;
    for (let attempt = 1; attempt <= options.tries; attempt++) {
        result = await run(options.command, options.limit, { RETRY_ATTEMPT: String(attempt) });
        if (result.code === 0) return 0;
        if (result.cancelledBy) return cancelledExit(result.cancelledBy);
        anyTimeout ||= result.timedOut;
        if (attempt >= options.tries) break;
        const line = retryLine(label, attempt, options.tries, result.timedOut ? `hit its ${options.limit} s limit` : `failed (exit ${result.code})`, options.wait * attempt);
        log(`::warning::${line.slice(2)}`);
        summary(line);
        await sleep(options.wait * attempt);
    }
    if (options.fallback) {
        const line = `- retry: ${label} failed ${options.tries} times, trying its second source`;
        log(`::warning::${line.slice(2)}`);
        summary(line);
        result = await run(['bash', '-c', options.fallback], options.limit, { RETRY_ATTEMPT: String(options.tries + 1) });
        if (result.code === 0) return 0;
        if (result.cancelledBy) return cancelledExit(result.cancelledBy);
        anyTimeout ||= result.timedOut;
    }
    summary(`- retry: ${label} failed after its last try (exit ${result.code})`);
    // A best-effort call (`--cause none`) is turned into `exit 0` by its caller: an error annotation would stay red on a green job.
    log(`${options.cause === 'none' ? '::warning::' : '::error::'}${label} failed after ${options.tries + (options.fallback ? 1 : 0)} tries`);
    if (await outsideCause(options.cause, anyTimeout, deps.probe ?? probe)) {
        mark();
        log(`${label}: marked an outside cause`);
    }
    return result.code;
}

/** A cancelled job is neither retried nor marked: 128 + the signal number, as a shell reports it. */
const cancelledExit = (signal) => (signal === 'SIGINT' ? 130 : 143);

async function outsideCause(cause, anyTimeout, probeUrl) {
    if (cause === 'none') return false;
    if (anyTimeout || cause === 'download') return true;
    if (cause.startsWith('service:')) return serviceIsDown(await probeUrl(cause.slice('service:'.length)));
    return false;
}

function writeSummary(line) {
    if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, `${line}\n`);
}

function writeMarker() {
    if (process.env.GITHUB_ENV) appendFileSync(process.env.GITHUB_ENV, `${OUTSIDE_CAUSE_LINE}\n`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    let options;
    try {
        options = parseArgs(process.argv.slice(2));
    } catch (error) {
        console.error(`::error::${error.message}`);
        process.exit(2);
    }
    retry(options).then((code) => process.exit(code));
}
