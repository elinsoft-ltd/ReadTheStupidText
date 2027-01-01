// Slice 728 part A: one queue for the iPhone simulator checks, so one GitHub Mac job answers many of them.
//   node tools/dino/ios-queue/queue.mjs add <flow> [--branch <b>] [--device <pattern>]
//   node tools/dino/ios-queue/queue.mjs run        dispatches dinoreader-ios-sim.yml for the waiting entries of the CURRENT branch (main's code when on main), waits, writes each answer (Slice 760 item 18)
//   node tools/dino/ios-queue/queue.mjs run --all  the same for everything waiting, of every branch (the end of a wave or night: `.claude/wave-end.json`)
//   node tools/dino/ios-queue/queue.mjs run <id>.. the answers of these entries (`add` prints the id); runs the queue only if one has no answer yet, and then ONLY these ids (never another entry beside them)
//   node tools/dino/ios-queue/queue.mjs remove <id> takes a waiting (or answered) entry out of the queue; an entry in a running batch is refused
//   node tools/dino/ios-queue/queue.mjs status
// <flow> is the full path .maestro/dino/<name>.yaml. Without --branch the flow runs on main's code. --device is the workflow's device_patterns.
// The queue is one JSON file beside the worktrees (<primary>-worktrees/ios-queue.json), shared by every session on this PC, never in git.
// `run` exits 0 when everything passed, 1 when something failed, 3 when something got no answer (it stays waiting; also a plain `run` with nothing of its own branch while others wait), 2 on a refusal or an error.
// "Everything" is the ids named; without ids, what was waiting when it started.
// Up to MAX_BATCHES batches are out at once (Slice 612i I3): the first in `batch`, the others in `extraBatches`. Each entry is in exactly one batch and every claim and change goes through the store's lock.
// Older checkouts run the old script on the same file: it knows only `batch` and `leftovers`, keeps other keys, and with `batch === null` removes EVERY item of `leftovers`.
// So the first batch stays in `batch` (an old `run` sees it busy), a further batch's worktree and branch are written on the batch itself, never in `leftovers`, while it lives.
// A device tester only does `add` (its limit is 10 minutes, a run takes hours): `add` prints the command its caller runs, `run <id>`.
import { execFileSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { hasOutsideCause, isNoRunner, splitJobs } from '../../../.github/scripts/rerun-no-runner.mjs';
import { isEntryPoint } from '../music/music-lib.mjs';

export const WORKFLOW = 'dinoreader-ios-sim.yml';
export const MAX_FLOWS = 12; // the workflow's "Check the flow input" step refuses more
export const MAX_BATCHES = 2; // GitHub Free allows 5 macOS jobs at once on the account and the release workflows need room (Slice 612i)
const FLOW_FOLDER = '.maestro/dino/';
const TRUNK = 'main';
const BOOK_FOLDER = 'content/dino';
const QUEUE_NAME = 'ios-queue.json';
const THROWAWAY_PREFIX = 'ios-queue/batch-';

const SECOND = 1000;
const MINUTE = 60 * SECOND;
const HOUR = 60 * MINUTE;
const POLL_MS = MINUTE;
const RUN_WAIT_MAX_MS = 12 * HOUR; // a shortage of free Macs lasts hours, with up to 4 attempts
const OWNER_STALE_MS = 30 * MINUTE; // longer than any one command below may take
const COMMAND_TIMEOUT_MS = 10 * MINUTE;
const RERUN_GRACE_MS = 10 * MINUTE; // rerun-no-runner.yml needs this long at most to start the next attempt
const MAX_ATTEMPTS = 4; // rerun-no-runner.yml: run_attempt < 4
const GH_TRIES = 10;
const LOG_TRIES = 3;
const LOG_GIVE_UP_RUNS = 3; // `run`s that read the same finished run and could not get its log; then the entries go back to waiting
const RUN_GONE = /HTTP 404|could not find any workflow run/i;
const LOCATE_TRIES = 3;
const LOCATE_PAUSE_MS = 5 * SECOND;
const CLOCK_SKEW_MS = MINUTE;
const MAX_BUFFER_BYTES = 1 << 28;
const LOCK_WAIT_MS = 30 * SECOND;
const LOCK_STALE_MS = MINUTE;
const LOCK_PAUSE_MS = 25;
const FILE_TRIES = 40;
const ANSWERED_KEPT = 500;
const ANSWERED_SHOWN = 20;
const NAMED_MAX = 15; // entries named in each list of a run's last line
const STOP_MESSAGE_MAX = 500; // characters of the error on that line, so the line stays inside the 4000 a report keeps
const WEEK_MS = 7 * 24 * HOUR;
const FLOWS_PER_RUN_BEFORE = 1.26; // Slice 728: 107 runs, 11 to 22 December 2026

const EXIT = { ok: 0, failed: 1, error: 2, noAnswer: 3, interrupted: 130 };
export const STATE = { waiting: 'waiting', running: 'running', answered: 'answered' };
export const RESULT = { pass: 'PASS', fail: 'FAIL', gone: 'GONE' };
export const PLACE = { own: 'own', first: 'first', any: 'any', last: 'last' };

/** A refusal or an expected failure: its message is printed without a stack. */
export class QueueError extends Error {}
/** Another `run` took this one's batch over (this process slept for more than OWNER_STALE_MS). */
class LostBatchError extends QueueError {}
/** The batch's run was deleted on GitHub: it can never be read. */
class RunGoneError extends QueueError {}
/** The run read again is another attempt (or other jobs) than the one whose log failed: it has to be judged afresh. */
class RunMovedError extends QueueError {}
/** The log of a finished run could not be read in LOG_GIVE_UP_RUNS runs. */
class LogLostError extends QueueError {}

// ---------------------------------------------------------------- the queue file

const pauseSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
const BUSY_CODES = new Set(['EPERM', 'EACCES', 'EBUSY']); // Windows: another process has the file open for a moment

function retryBusy(action) {
    for (let left = FILE_TRIES; ; left -= 1) {
        try {
            return action();
        } catch (error) {
            if (left <= 1 || !BUSY_CODES.has(error.code)) throw error;
            pauseSync(LOCK_PAUSE_MS);
        }
    }
}

export function isAlive(pid) {
    try {
        process.kill(pid, 0);
        return true;
    } catch (error) {
        return error.code !== 'ESRCH';
    }
}

function tryCreate(file, content) {
    try {
        writeFileSync(file, content, { flag: 'wx' });
        return true;
    } catch (error) {
        if (error.code === 'EEXIST' || BUSY_CODES.has(error.code)) return false;
        throw error;
    }
}

function isStaleLock(lock) {
    try {
        const pid = Number.parseInt(readFileSync(lock, 'utf8'), 10);
        return (pid > 0 && !isAlive(pid)) || Date.now() - statSync(lock).mtimeMs > LOCK_STALE_MS;
    } catch {
        return false; // gone, or being written: the next try decides
    }
}

/** Removes a dead process's lock. Only one process at a time may do it, or the second would remove the first one's new lock. */
function dropStaleLock(lock) {
    if (!isStaleLock(lock)) return;
    const guard = `${lock}.steal`;
    if (!tryCreate(guard, String(process.pid))) {
        if (isStaleLock(guard)) rmSync(guard, { force: true });
        return;
    }
    try {
        if (isStaleLock(lock)) rmSync(lock, { force: true });
    } finally {
        rmSync(guard, { force: true });
    }
}

function acquireLock(lock) {
    const token = `${process.pid} ${randomUUID()}`;
    const until = Date.now() + LOCK_WAIT_MS;
    while (!tryCreate(lock, token)) {
        if (Date.now() > until) throw new QueueError(`the queue stayed locked for ${LOCK_WAIT_MS / SECOND} s: ${lock}`);
        dropStaleLock(lock);
        pauseSync(LOCK_PAUSE_MS);
    }
    return token;
}

// ---------------------------------------------------------------- the batches of the queue

/** The batches out now: the first one (`batch`, the only one an older script knows), then `extraBatches`. */
export const batchesOf = (queue) => [...(queue.batch ? [queue.batch] : []), ...(queue.extraBatches ?? [])];
const findBatch = (queue, id) => batchesOf(queue).find((batch) => batch.id === id);
const extrasOf = (queue) => (queue.extraBatches ??= []);

/** A new batch takes `batch` when it is free, else the next place in `extraBatches`; null when MAX_BATCHES are out. */
function placeBatch(queue, batch) {
    if (batchesOf(queue).length >= MAX_BATCHES) return null;
    if (queue.batch === null || queue.batch === undefined) queue.batch = batch;
    else extrasOf(queue).push(batch);
    return batch;
}

/**
 * Takes a batch out of the queue. Its leftover (worktree, throwaway branch) stays written down in `leftovers` until it is removed. A further batch moves up into
 * `batch` when that is free, so an older script keeps seeing a batch at work.
 */
function dropBatch(queue, id) {
    const gone = findBatch(queue, id);
    if (!gone) return;
    if (queue.batch?.id === id) queue.batch = null;
    else queue.extraBatches = extrasOf(queue).filter((batch) => batch.id !== id);
    if (gone.leftover) queue.leftovers.push(gone.leftover);
    delete gone.leftover;
    if (queue.batch === null && extrasOf(queue).length > 0) {
        queue.batch = queue.extraBatches.shift();
        if (queue.batch.leftover) queue.leftovers.push(queue.batch.leftover);
        delete queue.batch.leftover;
    }
}

/** The worktree and branch written down for a batch id, wherever they are (`leftovers`, or on a live further batch). */
function leftoverRefs(queue, id) {
    const onBatch = findBatch(queue, id)?.leftover;
    return [...queue.leftovers.filter((one) => one.id === id), ...(onBatch ? [onBatch] : [])];
}

/** Leftovers of no live batch: what a dead run left behind. The leftover of a live batch is never one of them. */
const orphanLeftovers = (queue) => queue.leftovers.filter((one) => !findBatch(queue, one.id));

const holdsLock = (lock, token) => existsSync(lock) && retryBusy(() => readFileSync(lock, 'utf8')) === token;

const emptyQueue = () => ({ version: 1, nextId: 1, entries: [], batch: null, leftovers: [] });

/** The queue file: `read()`, and `update(change)`, which runs `change(queue)` under the lock and replaces the file in one step. */
export function openStore(file) {
    const lock = `${file}.lock`;
    const read = () => {
        if (!existsSync(file)) return emptyQueue();
        const text = retryBusy(() => readFileSync(file, 'utf8'));
        try {
            return JSON.parse(text);
        } catch (error) {
            throw new QueueError(`${file} is not readable JSON (${error.message}); it was left as it is`);
        }
    };
    const replace = (queue, token) => {
        const next = `${file}.${process.pid}.tmp`;
        writeFileSync(next, `${JSON.stringify(queue, null, 2)}\n`);
        if (!holdsLock(lock, token)) throw new QueueError('the queue lock was lost before the write; nothing was written');
        retryBusy(() => renameSync(next, file));
    };
    const update = (change) => {
        mkdirSync(dirname(file), { recursive: true });
        const token = acquireLock(lock);
        try {
            const queue = read();
            const result = change(queue);
            replace(queue, token);
            return result;
        } finally {
            if (holdsLock(lock, token)) retryBusy(() => rmSync(lock, { force: true }));
        }
    };
    return { file, read, update };
}

// ---------------------------------------------------------------- what may be queued

/** The same rule as the workflow's "Check the flow input" step; returns the reason of a refusal, or null. */
export function flowPathProblem(flow) {
    if (/[\s,]/.test(flow)) return `one flow per add, with no space or comma: ${flow}`;
    if (!flow.startsWith(FLOW_FOLDER) || !flow.endsWith('.yaml')) return `flow must be a .yaml directly under ${FLOW_FOLDER}, got: ${flow}`;
    const name = flow.slice(FLOW_FOLDER.length);
    if (name.includes('/') || name.includes('..')) return `flow must not contain a further path or '..': ${flow}`;
    return null;
}

const stemOf = (flow) => flow.slice(FLOW_FOLDER.length, -'.yaml'.length);

/** The flows that need a build of their own never go in the queue (Slice 728 item A4). */
export function ownBuildReason(flow) {
    const stem = stemOf(flow);
    if (stem.startsWith('store-shot-')) return `${stem} is a store shot: dispatch ${WORKFLOW} with duo_store_shots (iPhone Duo) or store-screenshots.yml, not the queue`;
    if (stem.includes('release-stall')) return `${stem} measures stalls on a Release build: dispatch ${WORKFLOW} with release_spans and this flow alone, not the queue`;
    return null;
}

// The simulator gets one fresh install per run, so some flows cannot share it freely. A flow says so in its header; these are the ones whose header does not.
const PLACE_BY_STEM = {
    'ios-reorder-big-shelf': PLACE.own, // needs the first-run page, and the workflow reads its log lines after the last flow
    'ios-store-not-for-sale': PLACE.own, // needs the first-run page and no saved prices (Slice 689 #1)
    'ios-store-server-errors': PLACE.first, // passes in a batch only as the first flow (run 49069087802)
    'ios-onboarding-skip': PLACE.first, // needs an unfinished first run
    'ios-layout-walk': PLACE.last, // the workflow prints layout-trace.log after the last flow, and every launch empties it
    'ios-shelf-fit': PLACE.last, // the same for shelf-fit.log
};
const OWN_RUN_HEADER = /^#.*(flow list of one|run it alone|one store flow per iOS run)/im;
const FIRST_HEADER = /^#.*(must run first|runs first (in a batch|on a fresh simulator))/im;

export function placeOf(flow, text) {
    const known = PLACE_BY_STEM[stemOf(flow)];
    if (known) return known;
    if (OWN_RUN_HEADER.test(text)) return PLACE.own;
    return FIRST_HEADER.test(text) ? PLACE.first : PLACE.any;
}

/** Up to MAX_FLOWS different flows for one run, with the first `seed` entry's device; the entries come back in the order their flows run. */
export function pickBatch(candidates, seed) {
    const alike = candidates.filter((entry) => entry.device === seed.device);
    const sameFlow = alike.filter((entry) => entry.flow === seed.flow);
    if (seed.place === PLACE.own) return sameFlow;
    const flows = new Map([[seed.flow, seed.place]]);
    for (const { flow, place } of alike) {
        const taken = place !== PLACE.any && [...flows.values()].includes(place);
        if (place !== PLACE.own && !taken && !flows.has(flow) && flows.size < MAX_FLOWS) flows.set(flow, place);
    }
    const order = [PLACE.first, PLACE.any, PLACE.last];
    return alike.filter((entry) => flows.has(entry.flow) && entry.place !== PLACE.own)
        .sort((a, b) => order.indexOf(a.place) - order.indexOf(b.place) || a.id - b.id);
}

const flowsOf = (entries) => [...new Set(entries.map((entry) => entry.flow))];

// ---------------------------------------------------------------- reading a finished run

const LOG_PREFIX = /^\uFEFF?\d{4}-\d\d-\d\dT[\d:.]+Z /;
const FLOW_LINE = /^FLOW (PASS|FAIL) (\S+) \((.*)\)$/;
const CRASH_LINE = /^flow exit code: .*; crash-report check: (.*)$/;
const UMBRELLA_STEPS = new Set(['Run the flow', 'Fail when the flow failed or the app crashed']);
const BAD_CONCLUSIONS = new Set(['failure', 'timed_out', 'cancelled']);
// Workflow steps that build or start the batch's own code before any flow: a run that fails there was stopped by that code. An earlier setup step that fails is an outside failure.
const CODE_STEPS = new Set(['Build the StoreKit 2 XCFramework', 'Build the simulator app', 'Cold-start the app without Maestro']);
// Workflow steps that judge one flow after all flows ran: Maestro's PASS does not count when the step failed.
const JUDGING_STEPS = {
    'Subscription flip verdict': /subscription-flip/,
    'Backup restore result': /ios-backup-restore-recordings/,
    'Reorder log lines': /ios-reorder-big-shelf/,
    'Check the pack clips played': /ios-read-audio/,
};

/** The message of one `gh run view --log` line (`job<TAB>step<TAB>time message`). The echoed script lines start with a colour code, so they never match. */
const messageOf = (line) => line.slice(line.lastIndexOf('\t') + 1).replace(LOG_PREFIX, '').trimEnd();

export function parseLog(log) {
    const flows = new Map();
    let crash = null;
    for (const message of log.split('\n').map(messageOf)) {
        const flow = FLOW_LINE.exec(message);
        if (flow && flows.get(flow[2])?.result !== RESULT.fail) flows.set(flow[2], { result: flow[1], detail: flow[3] });
        const check = CRASH_LINE.exec(message);
        if (check) crash = check[1];
    }
    return { flows, crashed: crash !== null && crash !== '0' && crash !== 'not run' };
}

const badSteps = (run) => run.jobs.flatMap((job) => job.steps ?? []).filter((step) => BAD_CONCLUSIONS.has(step.conclusion)).map((step) => step.name);

// A job whose `Outside cause` step ran failed for a cause outside our code (a download or service): the batch's code is not to blame.
const hasOutsideFailure = (run) => run.jobs.some((job) => hasOutsideCause({ ...job, steps: job.steps ?? [] }));

const failedCodeStep = (run) => hasOutsideFailure(run) ? null : run.jobs.flatMap((job) => job.steps ?? []).find((step) => CODE_STEPS.has(step.name) && step.conclusion === 'failure')?.name ?? null;

/** What went wrong in the run that no single flow explains, or null. */
function runProblem(run, { flows, crashed }, blamed) {
    const reasons = badSteps(run).filter((step) => !UMBRELLA_STEPS.has(step) && !blamed.has(step)).map((step) => `the step "${step}" failed`);
    if (crashed) reasons.push('the app left a crash report (the log does not say in which flow)');
    const explained = blamed.size > 0 || [...flows.values()].some((flow) => flow.result === RESULT.fail);
    if (reasons.length === 0 && !explained && run.conclusion !== 'success') reasons.push(`the run ended as "${run.conclusion}"`);
    return reasons.length > 0 ? reasons.join('; ') : null;
}

function noAnswerReason(run) {
    if (run.jobs.some((job) => isNoRunner({ conclusion: job.conclusion, steps: job.steps ?? [] }))) return 'no Mac took the job';
    const steps = badSteps(run);
    if (steps.length > 0) return `it stopped at "${steps[0]}"${hasOutsideFailure(run) ? ' for a cause outside our code' : ''}`;
    return `it ended as "${run.conclusion}"`;
}

/** Per flow of the batch: `{ result, detail, problem }`, or `{ noAnswer }` when the run printed no line for it (never a PASS). */
export function judgeRun(flowList, run, log) {
    const parsed = parseLog(log);
    const failedJudges = badSteps(run).filter((step) => JUDGING_STEPS[step] && flowList.some((flow) => JUDGING_STEPS[step].test(flow)));
    const problem = runProblem(run, parsed, new Set(failedJudges));
    return new Map(flowList.map((flow) => {
        const line = parsed.flows.get(flow);
        if (!line) return [flow, { noAnswer: `run ${run.databaseId} gave no answer: ${noAnswerReason(run)}` }];
        const judge = failedJudges.find((step) => JUDGING_STEPS[step].test(flow));
        if (judge) return [flow, { result: RESULT.fail, detail: `${line.detail}; the step "${judge}" failed`, problem }];
        return [flow, { ...line, problem }];
    }));
}

// ---------------------------------------------------------------- git

const firstLine = (text) => String(text ?? '').trim().split('\n')[0];
const gitError = (error) => firstLine(error.stderr) || firstLine(error.stdout) || error.message;

function gitSays(git, args, cwd) {
    try {
        git(args, cwd);
        return true;
    } catch {
        return false;
    }
}

/**
 * Fetches a branch as it is on origin; its commit, or null when origin has no such branch. A network failure throws.
 * No ref is written: sessions on this PC fetch all the time, and two at once fail on the ref's lock.
 */
function fetchBranch(git, branch) {
    const ref = `refs/heads/${branch}`;
    const listed = git(['ls-remote', '--heads', 'origin', ref]).split('\n').map((line) => line.trim().split('\t'));
    const sha = listed.find(([, name]) => name === ref)?.[0] ?? null;
    if (sha !== null) git(['fetch', '--no-tags', '--no-write-fetch-head', '--refmap=', 'origin', ref]);
    return sha;
}

const isMerged = (git, sha, trunkSha) => gitSays(git, ['merge-base', '--is-ancestor', sha, trunkSha]);

/** Why a branch must not go into a pushed merge, or null. Branches from before 2026-12-19 still hold the erased book files (Slice 675). */
function unsafeReason(git, branch, sha, trunkSha) {
    const old = git(['log', '-1', '--format=%h', `${trunkSha}..${sha}`, '--', BOOK_FOLDER]).trim();
    return old ? `${branch} carries commits under ${BOOK_FOLDER} (${old}), which must not be pushed again: move the work to a branch from origin/main` : null;
}

/** The branches of the entries, each with its commit on origin: `gone` (not there, never merged), `merged` (main has it) or to merge. */
function resolveBranches(git, entries, trunkSha) {
    const branches = [...new Set(entries.map((entry) => entry.branch).filter(Boolean))];
    return branches.map((name) => {
        const sha = fetchBranch(git, name);
        const known = sha ?? entries.filter((entry) => entry.branch === name).at(-1).branchSha;
        const merged = isMerged(git, known, trunkSha);
        return { name, sha: known, merged, gone: sha === null && !merged };
    });
}

/** Merges one branch in the batch's worktree; null when it went in, else why it was left out. */
function mergeOne(git, worktree, branch, trunkSha, mergedNames) {
    const unsafe = unsafeReason(git, branch.name, branch.sha, trunkSha);
    if (unsafe) return { reason: unsafe, again: false };
    try {
        git(['merge', '--no-ff', '-m', `ios-queue: ${branch.name}`, branch.sha], worktree);
        return null;
    } catch (error) {
        if (!gitSays(git, ['rev-parse', '-q', '--verify', 'MERGE_HEAD'], worktree)) return { reason: `${branch.name} could not be merged: ${gitError(error)}`, again: false };
        const files = git(['diff', '--name-only', '--diff-filter=U'], worktree).trim().split('\n').join(', ');
        git(['merge', '--abort'], worktree);
        const against = [`origin/${TRUNK}`, ...mergedNames].join(' + ');
        return { reason: `${branch.name} conflicts with ${against} in ${files}`, again: mergedNames.length > 0 };
    }
}

// ---------------------------------------------------------------- add

function checkBranch({ git, log }, branch, trunkSha) {
    if (branch.startsWith('-') || !gitSays(git, ['check-ref-format', '--branch', branch])) throw new QueueError(`not a branch name: ${branch}`);
    const sha = fetchBranch(git, branch);
    if (sha === null) throw new QueueError(`${branch} is not on origin. The queue only runs what is already pushed (the repo is public): push the branch first.`);
    const unsafe = unsafeReason(git, branch, sha, trunkSha);
    if (unsafe) throw new QueueError(unsafe);
    if (gitSays(git, ['rev-parse', '-q', '--verify', `refs/heads/${branch}`])) {
        const ahead = Number(git(['rev-list', '--count', `${sha}..refs/heads/${branch}`]).trim());
        if (ahead > 0) log(`note: your ${branch} has ${ahead} commit(s) that are not on origin; the run takes origin/${branch} as it is when the batch starts, so push them first.`);
    }
    return sha;
}

function flowText(git, sha, flow, where) {
    if (!gitSays(git, ['cat-file', '-e', `${sha}:${flow}`])) throw new QueueError(`no such flow file on ${where}: ${flow}`);
    return git(['show', `${sha}:${flow}`]);
}

function insertEntry(queue, fields) {
    const same = queue.entries.find((entry) => entry.state === STATE.waiting && entry.flow === fields.flow && entry.branch === fields.branch && entry.device === fields.device);
    if (same) return { entry: Object.assign(same, fields, { note: null }), isNew: false };
    const entry = { id: queue.nextId, state: STATE.waiting, note: null, batchId: null, answer: null, ...fields };
    queue.nextId += 1;
    queue.entries.push(entry);
    return { entry, isNew: true };
}

const describe = (entry) => `#${entry.id} ${entry.flow} (${entry.branch ?? TRUNK}${entry.device ? `, ${entry.device}` : ''})`;

/** The exact command that answers an entry: a device tester only adds, its caller runs this (Slice 612i I4). */
export const runCommand = (entry) => `node tools/dino/ios-queue/queue.mjs run ${entry.id}`;

/** Checks one flow and puts it in the queue. */
export function addFlow(deps, flow, { branch, device = '' } = {}) {
    const problem = flowPathProblem(flow) ?? ownBuildReason(flow);
    if (problem) throw new QueueError(problem);
    if (/[\r\n]/.test(device)) throw new QueueError('--device must be one line');
    const { git, store, log, now } = deps;
    const trunkSha = fetchBranch(git, TRUNK);
    const named = branch && branch !== TRUNK ? branch : null;
    const branchSha = named ? checkBranch(deps, named, trunkSha) : null;
    const text = flowText(git, branchSha ?? trunkSha, flow, `origin/${named ?? TRUNK}`);
    const fields = { flow, branch: named, branchSha, device, place: placeOf(flow, text), addedAt: new Date(now()).toISOString() };
    const { entry, isNew } = store.update((queue) => insertEntry(queue, fields));
    log(`${isNew ? 'queued' : 'already waiting'}: ${describe(entry)}`);
    log(`to get the answer run (a device tester only adds, its caller runs; a run takes hours): ${runCommand(entry)}`);
    return entry;
}

// ---------------------------------------------------------------- run: taking a batch

const ownerIsAlive = (owner, deps) => owner !== null && deps.alive(owner.pid) && deps.now() - Date.parse(owner.beatAt) < OWNER_STALE_MS;
const newOwner = (deps) => ({ token: deps.token, pid: deps.pid, beatAt: new Date(deps.now()).toISOString() });
const isOpen = (entry) => entry.state !== STATE.answered;

function takeNew(queue, deps, mine, tried) {
    // Slice 760 item 18: only the entries this `run` was asked for join its batch; a waiting entry of another branch or id is left for its own `run`.
    const candidates = queue.entries.filter((entry) => entry.state === STATE.waiting && !tried.has(entry.id) && mine.has(entry.id));
    const seed = candidates.find((entry) => mine.has(entry.id));
    if (!seed) return { kind: 'done' };
    const picked = pickBatch(candidates, seed);
    const id = randomUUID().slice(0, 8);
    const batch = placeBatch(queue, { id, owner: newOwner(deps), device: seed.device, flows: flowsOf(picked), branches: [], ref: null, dispatchedAt: null, runId: null });
    for (const entry of picked) Object.assign(entry, { state: STATE.running, batchId: id });
    return { kind: 'work', batch, isNew: true };
}

const takeOver = (batch, deps) => {
    batch.owner = newOwner(deps);
    return { kind: 'work', batch, isNew: false };
};

/** An entry marked running whose batch is gone (nothing in the queue holds it) waits again. */
function releaseStrandedEntries(queue) {
    for (const entry of queue.entries.filter((one) => one.state === STATE.running && !findBatch(queue, one.batchId))) {
        Object.assign(entry, { state: STATE.waiting, batchId: null });
    }
}

/**
 * One step of `run` under the lock: a dead session's batch that holds one of these entries, a new batch while fewer than MAX_BATCHES are out, a dead session's
 * batch when none is free, `busy` (the live batch to wait for) or `done`.
 */
export function claimBatch(queue, deps, mine, tried) {
    releaseStrandedEntries(queue);
    const open = queue.entries.filter((entry) => mine.has(entry.id) && isOpen(entry) && !tried.has(entry.id));
    if (open.length === 0) return { kind: 'done' };
    const batches = batchesOf(queue);
    const holdsMine = (batch) => open.some((entry) => entry.batchId === batch.id);
    const dead = batches.filter((batch) => !ownerIsAlive(batch.owner, deps));
    const ofMine = dead.find(holdsMine);
    if (ofMine) return takeOver(ofMine, deps);
    const hasWaiting = open.some((entry) => entry.state === STATE.waiting);
    if (hasWaiting && batches.length < MAX_BATCHES) return takeNew(queue, deps, mine, tried);
    if (hasWaiting && dead.length > 0) return takeOver(dead[0], deps);
    return { kind: 'busy', batch: batches.find(holdsMine) ?? batches[0] };
}

/** Changes this run's own batch; refuses when another run took it over meanwhile. */
function updateBatch(deps, batch, change) {
    return deps.store.update((queue) => {
        const live = findBatch(queue, batch.id);
        if (live?.owner?.token !== deps.token) throw new LostBatchError(`batch ${batch.id} was taken over by another run; this one stops`);
        live.owner.beatAt = new Date(deps.now()).toISOString();
        const result = change(queue, live);
        const after = findBatch(queue, batch.id);
        if (after) Object.assign(batch, after);
        return result;
    });
}

const batchEntries = (queue, batch) => queue.entries.filter((entry) => entry.batchId === batch.id && entry.state === STATE.running);

/** Puts entries back in the line with the reason. */
function putBack(entries, note) {
    for (const entry of entries) Object.assign(entry, { state: STATE.waiting, batchId: null, note: note ?? entry.note });
}

function trimAnswered(queue) {
    const old = queue.entries.filter((entry) => !isOpen(entry)).slice(0, -ANSWERED_KEPT);
    queue.entries = queue.entries.filter((entry) => !old.includes(entry));
}

const answer = (deps, fields) => ({ detail: null, problem: null, runId: null, url: null, branches: [], at: new Date(deps.now()).toISOString(), ...fields });

// ---------------------------------------------------------------- run: the code of a batch

/** Leaves entries out of the batch: back to waiting (`tried` keeps them out of this `run` too), or answered GONE. */
function leaveOut(deps, batch, tried, matches, { reason, again = false, gone = false }) {
    updateBatch(deps, batch, (queue) => {
        const out = batchEntries(queue, batch).filter(matches);
        if (gone) for (const entry of out) Object.assign(entry, { state: STATE.answered, answer: answer(deps, { result: RESULT.gone, detail: reason }) });
        else putBack(out, reason);
        for (const entry of out) {
            if (!again) tried.add(entry.id);
            deps.log(`left out: ${describe(entry)}: ${reason}`);
        }
    });
}

/** The branch's entries that did not fit in this batch go no further in this `run` either: the next batch would merge the same broken branch again. */
function keepBranchOut(deps, name, reason, tried) {
    deps.store.update((queue) => {
        for (const entry of queue.entries.filter((one) => one.branch === name && one.state === STATE.waiting && !tried.has(one.id))) {
            tried.add(entry.id);
            entry.note = reason;
            deps.log(`left out: ${describe(entry)}: ${reason}`);
        }
    });
}

function mergeAll(deps, batch, tried, branches, worktree, trunkSha) {
    const merged = [];
    for (const branch of branches) {
        const failure = mergeOne(deps.git, worktree, branch, trunkSha, merged.map((one) => one.name));
        if (failure) {
            leaveOut(deps, batch, tried, (entry) => entry.branch === branch.name, failure);
            if (!failure.again) keepBranchOut(deps, branch.name, failure.reason, tried);
        } else merged.push({ name: branch.name, sha: branch.sha });
    }
    return merged;
}

/** Writes the worktree and branch down before they exist, so a killed run's leftovers are found and removed by the next one. */
function makeWorktree(deps, batch, trunkSha) {
    const leftover = { id: batch.id, worktree: join(dirname(deps.store.file), `ios-queue-${batch.id}`), branch: null };
    // The first batch's leftover is in `leftovers` as before; a further batch's is on the batch, where an older script's clean-up cannot reach it.
    updateBatch(deps, batch, (queue, live) => {
        if (queue.batch?.id === live.id) queue.leftovers.push(leftover);
        else live.leftover = leftover;
    });
    deps.git(['worktree', 'add', '--detach', leftover.worktree, trunkSha]);
    return leftover.worktree;
}

function pushThrowaway(deps, batch, worktree) {
    const branch = `${THROWAWAY_PREFIX}${batch.id}`;
    updateBatch(deps, batch, (queue) => { leftoverRefs(queue, batch.id)[0].branch = branch; });
    deps.git(['push', 'origin', `HEAD:refs/heads/${branch}`], worktree);
    return branch;
}

/** The ref to dispatch on: main, or a throwaway branch of origin/main plus every unmerged branch that goes in. */
function prepareCode(deps, batch, tried) {
    const { git, store } = deps;
    const trunkSha = fetchBranch(git, TRUNK);
    const resolved = resolveBranches(git, batchEntries(store.read(), batch), trunkSha);
    for (const { name } of resolved.filter((branch) => branch.gone)) {
        leaveOut(deps, batch, tried, (entry) => entry.branch === name, { reason: `${name} is no longer on origin and was never merged`, gone: true });
    }
    const toMerge = resolved.filter((branch) => !branch.gone && !branch.merged);
    if (toMerge.length === 0) return { ref: TRUNK, sha: trunkSha, trunkSha, branches: [] };
    const worktree = makeWorktree(deps, batch, trunkSha);
    const branches = mergeAll(deps, batch, tried, toMerge, worktree, trunkSha);
    if (branches.length === 0) return { ref: TRUNK, sha: trunkSha, trunkSha, branches };
    return { ref: null, worktree, trunkSha, sha: git(['rev-parse', 'HEAD'], worktree).trim(), branches };
}

/** Leaves out flows the batch's code does not hold (the workflow would refuse the whole list), then keeps the flows that are left. */
function keepExistingFlows(deps, batch, tried, code) {
    for (const flow of batch.flows) {
        if (gitSays(deps.git, ['cat-file', '-e', `${code.sha}:${flow}`])) continue;
        // An entry with no branch asks for main's flow: when main (with or without merged branches) has lost it, waiting would not bring it back. An entry with a branch waits for its branch.
        const reason = `${flow} is not in the code of this batch`;
        const gone = !gitSays(deps.git, ['cat-file', '-e', `${code.trunkSha}:${flow}`]);
        leaveOut(deps, batch, tried, (entry) => entry.flow === flow && !entry.branch, { reason, gone });
        leaveOut(deps, batch, tried, (entry) => entry.flow === flow && Boolean(entry.branch), { reason, gone: code.ref === TRUNK && gone });
    }
    return updateBatch(deps, batch, (queue, live) => {
        const flows = new Set(batchEntries(queue, batch).map((entry) => entry.flow));
        live.flows = live.flows.filter((flow) => flows.has(flow));
        live.branches = code.branches;
        return live.flows;
    });
}

/** Runs a git command that may fail only with a message that says the thing is already gone. */
function allowGone({ git }, pattern, args) {
    try {
        git(args);
    } catch (error) {
        if (!pattern.test(`${error.stderr ?? ''}${error.message}`)) throw error;
    }
}

/**
 * Removes the worktree and the throwaway branch, each on its own: a file held open in the worktree must not keep the branch on origin.
 * A worktree locked by a killed `git worktree add` needs the force twice. Returns the first failure, or null.
 */
function removeLeftover(deps, leftover) {
    let failure = null;
    try {
        allowGone(deps, /is not a working tree/, ['worktree', 'remove', '--force', '--force', leftover.worktree]);
        allowGone(deps, /./, ['worktree', 'prune']);
    } catch (error) {
        failure = error;
    }
    if (leftover.branch) {
        try {
            allowGone(deps, /remote ref does not exist/, ['push', 'origin', '--delete', `refs/heads/${leftover.branch}`]);
            deps.store.update((queue) => { for (const one of leftoverRefs(queue, leftover.id)) one.branch = null; });
            leftover.branch = null;
        } catch (error) {
            failure ??= error;
        }
    }
    return failure;
}

/** Removes throwaway branches and worktrees; what cannot be removed stays written down for the next run. */
function cleanUp(deps, leftovers) {
    for (const leftover of leftovers) {
        const failure = removeLeftover(deps, leftover);
        if (failure) {
            deps.log(`could not remove ${leftover.branch ?? leftover.worktree} yet (${gitError(failure)}); the next run tries again`);
        } else {
            deps.store.update((queue) => {
                queue.leftovers = queue.leftovers.filter((one) => one.id !== leftover.id);
                const live = findBatch(queue, leftover.id);
                if (live) delete live.leftover;
            });
        }
    }
}

const leftoversOf = (deps, batch) => leftoverRefs(deps.store.read(), batch.id).map((one) => ({ ...one }));
const otherLeftovers = (deps) => orphanLeftovers(deps.store.read()).map((one) => ({ ...one }));

/** Everything written down that no live batch owns is a leftover of a dead run; the leftover of a batch another run has out is never touched. */
function cleanUpWhenIdle(deps) {
    cleanUp(deps, otherLeftovers(deps));
}

// ---------------------------------------------------------------- run: GitHub

/** Runs a read-only gh command, again after a pause when the network failed. */
async function readGh(deps, args) {
    for (let left = GH_TRIES; ; left -= 1) {
        try {
            return deps.gh(args);
        } catch (error) {
            // Slice 794: GitHub can answer 404 for a run it has only just made, so a 404 is read again after a pause and counts as gone only when every try said it.
            if (left > 1 && args[0] === 'run' && args[1] === 'view' && RUN_GONE.test(`${error.stderr ?? ''}${error.message}`)) { await deps.sleep(POLL_MS); continue; }
            if (args[0] === 'run' && args[1] === 'view' && RUN_GONE.test(`${error.stderr ?? ''}${error.message}`)) throw new RunGoneError(`run ${args[2]} no longer exists on GitHub (${gitError(error)})`);
            if (left <= 1) throw new QueueError(`gh ${args.slice(0, 3).join(' ')} failed ${GH_TRIES} times: ${gitError(error)}`);
            await deps.sleep(POLL_MS);
        }
    }
}

const readRun = async (deps, runId) => JSON.parse(await readGh(deps, ['run', 'view', String(runId), '--json', 'databaseId,status,conclusion,attempt,headSha,url,jobs']));

/** No Mac took the run: of the jobs that did not succeed (a preflight job does), every one had no runner. True with no job listed. */
function gotNoMac(run) {
    if (run.jobs.length === 0) return true;
    const { noRunner, others } = splitJobs(run.jobs.map((job) => ({ ...job, steps: job.steps ?? [] })));
    return noRunner.length > 0 && others.length === 0;
}

/**
 * The log of a finished run; empty when no Mac ever took the job (there is none) and the run is still over. Any other log that cannot be read throws,
 * so the batch is kept and the next `run` reads the same run; after LOG_GIVE_UP_RUNS of those the entries go back to waiting (LogLostError).
 */
async function readLog(deps, batch, run) {
    let failure = '';
    for (let left = LOG_TRIES; left > 0; left -= 1) {
        try {
            return deps.gh(['run', 'view', String(run.databaseId), '--log']);
        } catch (error) {
            failure = gitError(error);
            deps.log(`run ${run.databaseId}: its log could not be read yet: ${failure}`);
            await deps.sleep(POLL_MS);
        }
    }
    if (gotNoMac(run)) {
        const again = await readRun(deps, run.databaseId);
        if (again.status === 'completed') {
            if (again.attempt === run.attempt && jobsKey(again) === jobsKey(run)) return '';
            throw new RunMovedError(`run ${run.databaseId}: another attempt finished while its log was read`);
        }
    }
    const failures = updateBatch(deps, batch, (_, live) => { live.logFailures = (live.logFailures ?? 0) + 1; return live.logFailures; });
    const message = `run ${run.databaseId}: its log could not be read (${failure}); the next \`run\` reads it`;
    if (failures >= LOG_GIVE_UP_RUNS) throw new LogLostError(`run ${run.databaseId} finished, but its log could not be read in ${failures} runs (${failure})`);
    throw new QueueError(message);
}

const jobsKey = (run) => run.jobs.map((job) => `${job.conclusion}:${(job.steps ?? []).length}`).join(',');

/** GitHub had no free Mac and rerun-no-runner.yml starts the next attempt within minutes; while GitHub creates it, no job is listed. */
const mayBeRerun = (run) => run.conclusion === 'failure'
    && (run.jobs.length === 0 || run.attempt < MAX_ATTEMPTS && run.jobs.some((job) => isNoRunner({ conclusion: job.conclusion, steps: job.steps ?? [] })));

/** Waits until a run is over, its automatic reruns included. `beat` runs at every look. */
async function waitForRun(deps, runId, beat) {
    const until = deps.now() + RUN_WAIT_MAX_MS;
    let endedAt = null;
    let shown = null;
    for (;;) {
        beat();
        const run = await readRun(deps, runId);
        const state = `run ${runId}: ${run.status}${run.attempt > 1 ? `, attempt ${run.attempt}` : ''}`;
        if (state !== shown) deps.log(`${state} ${run.url}`);
        shown = state;
        if (run.status !== 'completed') endedAt = null;
        else if (!mayBeRerun(run)) return run;
        else endedAt ??= deps.now();
        if (endedAt !== null && deps.now() - endedAt >= RERUN_GRACE_MS) return run;
        if (deps.now() > until) throw new QueueError(`run ${runId} was not over after ${RUN_WAIT_MAX_MS / HOUR} hours; the next \`run\` reads its answer`);
        await deps.sleep(POLL_MS);
    }
}

const otherBatches = (queue, batch) => batchesOf(queue).filter((one) => one.id !== batch.id);

/** The run ids that are not this batch's: those of the other batches and of the answered entries. */
function takenRuns(queue, batch) {
    return new Set([...otherBatches(queue, batch).map((one) => one.runId), ...queue.entries.map((entry) => entry.answer?.runId)].filter(Boolean));
}

/**
 * Batches on the same ref dispatched with no run id yet, whose run could pass this batch's `since` cut-off. A live session's `gh workflow run` may take up to
 * COMMAND_TIMEOUT_MS to create its run, so a live rival counts that much longer. A dead session's batch from long before has a run that is older than the cut-off,
 * so it never blocks this one (Slice 612i review finding 1).
 */
function pendingRivals(deps, queue, batch) {
    const earliest = Date.parse(batch.dispatchedAt) - CLOCK_SKEW_MS;
    const lastStart = (one) => Date.parse(one.dispatchedAt) + (ownerIsAlive(one.owner, deps) ? COMMAND_TIMEOUT_MS : 0);
    return otherBatches(queue, batch).filter((one) => one.ref === batch.ref && one.dispatchedAt !== null && !one.runId && lastStart(one) >= earliest);
}

/** True when a rival seen pending ended with no run id of its own: its run is on GitHub and cannot be told from this batch's. */
function rivalVanished(queue, seen) {
    const answeredRun = (id) => queue.entries.some((entry) => entry.batchId === id && entry.answer?.runId);
    return [...seen].some((id) => {
        const one = findBatch(queue, id);
        return one ? !one.runId && one.dispatchedAt === null : !answeredRun(id);
    });
}

/** Writes the first of `ids` that no other batch holds as this batch's run id, in one step under the lock (two batches never get one run); null when none is left. */
function claimRunId(deps, batch, ids) {
    return updateBatch(deps, batch, (queue, live) => {
        const taken = takenRuns(queue, live);
        const id = ids.find((one) => !taken.has(one)) ?? null;
        if (id !== null) live.runId = id;
        return id;
    });
}

/**
 * This batch's run when its id was not written down: a throwaway branch has only that run. On main up to MAX_BATCHES batches can be out, so a run another batch holds
 * (or answered) is never this one's, and while another batch on main was dispatched with no run id yet the two cannot be told apart: nothing is adopted then.
 * When `gh workflow run` itself succeeded (`dispatched`) the first free run started after it is this one; when it failed or the session died, those runs are only waited for.
 * GitHub may list a new run seconds late, so a free run from before the dispatch (GitHub's clock may run behind) is taken only when no later one shows up in any look.
 */
async function locateRun(deps, batch, dispatched = false) {
    const since = Date.parse(batch.dispatchedAt) - CLOCK_SKEW_MS;
    const args = ['run', 'list', '--workflow', WORKFLOW, '--branch', batch.ref, '--event', 'workflow_dispatch', '--json', 'databaseId,createdAt'];
    const dispatchSecond = Math.floor(Date.parse(batch.dispatchedAt) / SECOND) * SECOND; // `createdAt` has whole seconds
    const isLater = (run) => Date.parse(run.createdAt) >= dispatchSecond;
    let free = [];
    let ambiguous = false;
    const seen = new Set(); // rivals seen dispatched with no run id: one that ends with none left a run that nobody holds, and it cannot be told from this batch's
    for (let left = LOCATE_TRIES; left > 0; left -= 1) {
        await deps.sleep(LOCATE_PAUSE_MS);
        const listed = JSON.parse(await readGh(deps, args)).filter((run) => Date.parse(run.createdAt) >= since);
        const queue = deps.store.read();
        const pending = pendingRivals(deps, queue, batch);
        for (const one of pending) seen.add(one.id);
        ambiguous = pending.length > 0 || rivalVanished(queue, seen);
        const taken = takenRuns(queue, batch);
        free = listed.filter((run) => batch.ref !== TRUNK || !taken.has(run.databaseId));
        if (batch.ref !== TRUNK || !dispatched ? free.length > 0 : !ambiguous && free.some(isLater)) break;
    }
    if (batch.ref !== TRUNK) return free[0]?.databaseId ?? null;
    if (dispatched) {
        if (free.length === 0 || ambiguous) return null;
        const oldestFirst = [...free].sort((a, b) => Date.parse(a.createdAt) - Date.parse(b.createdAt));
        const earlier = oldestFirst.filter((run) => !isLater(run)).reverse(); // the closest to the dispatch first
        return claimRunId(deps, batch, [...oldestFirst.filter(isLater), ...earlier].map((run) => run.databaseId));
    }
    for (const run of free) await waitForRun(deps, run.databaseId, () => updateBatch(deps, batch, () => {}));
    return null;
}

async function dispatch(deps, batch) {
    updateBatch(deps, batch, (_, live) => { live.dispatchedAt = new Date(deps.now()).toISOString(); });
    const inputs = ['-f', `flows=${batch.flows.join(' ')}`, ...(batch.device ? ['-f', `device_patterns=${batch.device}`] : [])];
    let output = '';
    let failure = null;
    try {
        output = deps.gh(['workflow', 'run', WORKFLOW, '--ref', batch.ref, ...inputs]);
    } catch (error) {
        failure = gitError(error);
    }
    const runId = Number(/\/actions\/runs\/(\d+)/.exec(output)?.[1]) || await locateRun(deps, batch, failure === null);
    if (!runId) {
        updateBatch(deps, batch, (_, live) => { live.dispatchedAt = null; });
        throw new QueueError(`the run could not be started: ${failure ?? 'gh printed no run address'}`);
    }
    updateBatch(deps, batch, (_, live) => { live.runId = runId; });
    deps.log(`dispatched run ${runId} on ${batch.ref}: ${batch.flows.length} flow(s)${batch.branches.length ? `, branches ${batch.branches.map((one) => one.name).join(', ')}` : ''}`);
}

/**
 * Writes every entry's answer; an entry with no line in the log goes back to waiting. When the batch's code did not build or start,
 * the entries of its branches are answered FAIL instead: left waiting, the same branch would stop every later batch.
 */
function settle(deps, batch, tried, run, log) {
    const verdicts = judgeRun(batch.flows, run, log);
    const codeStep = failedCodeStep(run);
    const stopped = codeStep && { result: RESULT.fail, detail: `the step "${codeStep}" failed before any flow`, stopped: true };
    const merged = new Set(batch.branches.map((one) => one.name));
    updateBatch(deps, batch, (queue) => {
        for (const entry of batchEntries(queue, batch)) {
            const judged = verdicts.get(entry.flow);
            const { noAnswer, ...verdict } = judged.noAnswer && stopped && merged.has(entry.branch) ? stopped : judged;
            tried.add(entry.id);
            if (noAnswer) putBack([entry], noAnswer);
            else Object.assign(entry, { state: STATE.answered, note: null, answer: answer(deps, { ...verdict, runId: run.databaseId, url: run.url, sha: run.headSha, branches: batch.branches }) });
        }
        dropBatch(queue, batch.id);
        trimAnswered(queue);
    });
}

/** Ends a batch that has no run of its own, or none that can be read: its entries go back to waiting (and stay out of this `run`). */
function giveUp(deps, batch, tried = new Set(), note = null) {
    updateBatch(deps, batch, (queue) => {
        const entries = batchEntries(queue, batch);
        putBack(entries, note);
        for (const entry of entries) tried.add(entry.id);
        dropBatch(queue, batch.id);
    });
}

// ---------------------------------------------------------------- run: the whole of it

/** Gets a new batch onto GitHub; false when nothing of it was left to run. */
async function startBatch(deps, batch, tried) {
    const code = prepareCode(deps, batch, tried);
    if (keepExistingFlows(deps, batch, tried, code).length === 0) return false;
    const ref = code.ref ?? pushThrowaway(deps, batch, code.worktree);
    updateBatch(deps, batch, (_, live) => { live.ref = ref; });
    await dispatch(deps, batch);
    return true;
}

/** A dead session's batch: true when its run is known and only has to be read. */
async function recoverBatch(deps, batch) {
    deps.log(`batch ${batch.id} was left by a session that ended${batch.runId ? `; reading its run ${batch.runId}` : ''}`);
    if (batch.runId !== null) return true;
    const runId = batch.dispatchedAt === null ? null : await locateRun(deps, batch);
    if (runId === null) return false;
    updateBatch(deps, batch, (_, live) => { live.runId = runId; });
    return true;
}

/** The finished run of the batch and its log; looks again when the log read showed that another attempt had finished meanwhile. */
async function finishedRun(deps, batch) {
    for (let round = 0; round <= MAX_ATTEMPTS; round += 1) {
        const run = await waitForRun(deps, batch.runId, () => updateBatch(deps, batch, () => {}));
        try {
            return { run, log: await readLog(deps, batch, run) };
        } catch (error) {
            if (!(error instanceof RunMovedError)) throw error;
            deps.log(error.message);
        }
    }
    throw new QueueError(`run ${batch.runId} kept changing while its log was read; the next \`run\` reads it`);
}

async function workBatch(deps, { batch, isNew }, tried) {
    try {
        cleanUp(deps, otherLeftovers(deps));
        const hasRun = isNew ? await startBatch(deps, batch, tried) : await recoverBatch(deps, batch);
        if (!hasRun) return giveUp(deps, batch);
        const { run, log } = await finishedRun(deps, batch);
        settle(deps, batch, tried, run, log);
    } catch (error) {
        if (error instanceof RunGoneError || error instanceof LogLostError) {
            deps.log(error.message);
            giveUp(deps, batch, tried, error.message);
            return;
        }
        if (!(error instanceof LostBatchError)) stopBatch(deps, `the last try stopped: ${gitError(error)}`);
        throw error;
    } finally {
        cleanUp(deps, leftoversOf(deps, batch));
    }
}

/** Lets go of this process's batch: one that was (or may have been) dispatched stays for the next `run` to read, any other goes back to waiting. */
function stopBatch(deps, note) {
    deps.store.update((queue) => {
        for (const batch of batchesOf(queue).filter((one) => one.owner?.token === deps.token)) {
            batch.owner = null;
            if (batch.dispatchedAt !== null) continue;
            putBack(batchEntries(queue, batch), note);
            dropBatch(queue, batch.id);
        }
    });
}

const hasFailed = (entry) => Boolean(entry.answer && (entry.answer.result !== RESULT.pass || entry.answer.problem));

function exitCodeOf(entries) {
    if (entries.some(hasFailed)) return EXIT.failed;
    return entries.some(isOpen) ? EXIT.noAnswer : EXIT.ok;
}

/** The last line of a run that did not pass: a wave or night report quotes only that one, and of its output only the last 4000 characters, so a long list is cut. */
function notPassedLine(entries) {
    const more = (list) => (list.length > NAMED_MAX ? ` and ${list.length - NAMED_MAX} more` : '');
    const named = (title, list) => (list.length === 0 ? [] : [`${title}: ${list.slice(0, NAMED_MAX).map(describe).join(', ')}${more(list)}`]);
    return [...named('failed', entries.filter(hasFailed)), ...named('still waiting', entries.filter(isOpen))].join('; ');
}

/** Pure: the entries a `run` without ids covers: all of them with `--all`, else those of `currentBranch` (an entry with no branch is main's code). */
export function entriesOfBranch(entries, currentBranch, all = false) {
    return all ? entries : entries.filter((entry) => (entry.branch ?? TRUNK) === currentBranch);
}

/** Takes one entry out of the queue. A running one is refused: its batch is on GitHub or being prepared. */
export function removeEntry(deps, id) {
    const removed = deps.store.update((queue) => {
        const at = queue.entries.findIndex((entry) => entry.id === id);
        if (at < 0) throw new QueueError(`no such entry in the queue: #${id}`);
        if (queue.entries[at].state === STATE.running) throw new QueueError(`#${id} is in a running batch: wait for its answer, or stop that run first`);
        return queue.entries.splice(at, 1)[0];
    });
    deps.log(`removed: ${describe(removed)}`);
    return removed;
}

/** A plain `run` with nothing of its own branch while other branches wait: lists them and never exits ok. */
function reportElsewhere(deps, entries) {
    deps.log(`nothing of this branch is waiting, but these are:\n${entries.map(entryLine).join('\n')}\nanswer them with \`run <id>\` or \`run --all\``);
    return EXIT.noAnswer;
}

/** Works batch after batch until every entry of `mine` was tried or answered, by this run or another. */
async function workAll(deps, mine) {
    const tried = new Set();
    let waitingFor = null;
    for (;;) {
        const claim = deps.store.update((queue) => claimBatch(queue, deps, mine, tried));
        if (claim.kind === 'done') return;
        if (claim.kind === 'work') {
            await workBatch(deps, claim, tried);
            continue;
        }
        if (waitingFor !== claim.batch.id) deps.log(`another run is working on batch ${claim.batch.id}${claim.batch.runId ? ` (run ${claim.batch.runId})` : ''}; waiting for it`);
        waitingFor = claim.batch.id;
        await deps.sleep(POLL_MS);
    }
}

/** The failed and waiting entries of a run that stopped on an error, as `notPassedLine` names them; '' when there are none. */
function leftOpenLine(deps, asked) {
    let entries;
    try { entries = deps.store.read().entries.filter((entry) => asked.has(entry.id)); } catch { return ''; } // no-fallback: the error that stopped the run is the one to report
    return exitCodeOf(entries) === EXIT.ok ? '' : notPassedLine(entries);
}

/** Writes why the command stopped. A wave or night report quotes only the last line, so a run that left entries open ends with one line holding the error and them. */
export function printStop(error, print = console.error) {
    print(error instanceof QueueError || error.code?.startsWith('ERR_PARSE_ARGS') ? error.message : error);
    if (error.leftOpen) print(`stopped: ${error.message.replace(/\s*[\r\n]+\s*/g, ' ').slice(0, STOP_MESSAGE_MAX)}; ${error.leftOpen}`);
}

/**
 * Runs the entries that wait now (a plain run: those of the current branch; `scope.all`: everything), then prints those answers. With `ids`, prints and judges
 * those entries only, answered by whichever run; nothing is run when they all have an answer.
 */
export async function runQueue(deps, ids = [], scope = {}) {
    const { entries: known } = deps.store.read();
    const unknown = ids.filter((id) => !known.some((entry) => entry.id === id));
    if (unknown.length > 0) throw new QueueError(`no such entry in the queue: ${unknown.map((id) => `#${id}`).join(', ')}`);
    const open = ids.length === 0 && scope.currentBranch ? entriesOfBranch(known.filter(isOpen), scope.currentBranch, scope.all) : known.filter(isOpen);
    const needsRun = ids.length === 0 || open.some((entry) => ids.includes(entry.id));
    const mine = new Set(needsRun ? open.filter((entry) => ids.length === 0 || ids.includes(entry.id)).map((entry) => entry.id) : []);
    const asked = ids.length === 0 ? mine : new Set(ids);
    try {
        await workAll(deps, mine);
    } catch (error) {
        error.leftOpen = leftOpenLine(deps, asked);
        throw error;
    }
    cleanUpWhenIdle(deps);
    const entries = deps.store.read().entries.filter((entry) => asked.has(entry.id));
    const isPlain = ids.length === 0 && !scope.all;
    const elsewhere = isPlain && entries.length === 0 ? deps.store.read().entries.filter(isOpen) : [];
    if (elsewhere.length > 0) return reportElsewhere(deps, elsewhere);
    deps.log(entries.length === 0 ? 'nothing is waiting' : entries.map(entryLine).join('\n'));
    const exit = exitCodeOf(entries);
    if (exit !== EXIT.ok) deps.log(notPassedLine(entries));
    return exit;
}

/** Ctrl-C or a closed console: gives the batch back and removes the throwaway branch at once. A run already on GitHub goes on; the next `run` reads it. */
export function interrupt(deps) {
    const batch = batchesOf(deps.store.read()).find((one) => one.owner?.token === deps.token);
    if (!batch) return;
    stopBatch(deps, 'the last try was interrupted');
    cleanUp(deps, leftoversOf(deps, batch));
}

// ---------------------------------------------------------------- status

function answerText({ result, detail, problem, url, branches }) {
    const parts = [detail ? `${result} (${detail})` : result];
    if (problem) parts.push(`BUT the run has a problem: ${problem}`);
    if (branches.length > 0) parts.push(`${result === RESULT.fail || problem ? 'any of the branches in the batch can be the cause' : 'branches in the batch'}: ${branches.map((one) => `${one.name}@${one.sha.slice(0, 9)}`).join(', ')}`);
    if (url) parts.push(url);
    return parts.join('; ');
}

function entryLine(entry) {
    if (entry.answer) return `${describe(entry)}: ${answerText(entry.answer)}`;
    return `${describe(entry)}: ${entry.state}${entry.note ? `; ${entry.note}` : ''}`;
}

/** Mean number of different flows per run over the last week, for Slice 728's before and after. */
export function flowsPerRun(entries, now) {
    const ran = entries.filter((entry) => entry.answer?.runId && !entry.answer.stopped && now - Date.parse(entry.answer.at) < WEEK_MS);
    const pairs = ran.map((entry) => [entry.answer.runId, entry.flow]);
    const runs = new Set(pairs.map(([run]) => run)).size;
    return { runs, mean: runs === 0 ? 0 : new Set(pairs.map((pair) => pair.join(' '))).size / runs };
}

export function statusText(queue, deps) {
    const inState = (state) => queue.entries.filter((entry) => entry.state === state);
    const section = (title, entries) => [`${title} (${entries.length})`, ...entries.map((entry) => `  ${entryLine(entry)}`)];
    const lines = [...section('waiting', inState(STATE.waiting)), ...section('running', inState(STATE.running))];
    for (const batch of batchesOf(queue)) {
        lines.push(`  batch ${batch.id}, ${batch.runId ? `run ${batch.runId}` : 'not on GitHub yet'}`);
        if (!ownerIsAlive(batch.owner, deps)) lines.push('  the session that started it ended: the next `run` takes it over');
    }
    const answered = inState(STATE.answered);
    lines.push(...section('answered', answered.slice(-ANSWERED_SHOWN)));
    const { runs, mean } = flowsPerRun(answered, deps.now());
    lines.push(`flows per run, last 7 days: ${runs === 0 ? 'no run yet' : `${mean.toFixed(2)} over ${runs} run(s)`} (${FLOWS_PER_RUN_BEFORE} before the queue)`);
    return lines.join('\n');
}

// ---------------------------------------------------------------- command line

// No sign-in prompt can hang a run, and the throwaway worktree keeps the LFS voice models as pointers (nothing is built here).
const COMMAND_ENV = { GIT_TERMINAL_PROMPT: '0', GIT_LFS_SKIP_SMUDGE: '1' };
const execText = (command, args, cwd) => execFileSync(command, args, {
    cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: MAX_BUFFER_BYTES, timeout: COMMAND_TIMEOUT_MS, windowsHide: true, env: { ...process.env, ...COMMAND_ENV },
});

/** The primary checkout of the repo that holds `folder`, from any of its worktrees. */
export function primaryOf(folder) {
    return dirname(execText('git', ['rev-parse', '--path-format=absolute', '--git-common-dir'], folder).trim());
}

/** Everything outside this file. Commands run from the primary checkout (its files are never touched), so a removed worktree does not stop a run. */
export function realDeps(folder = dirname(fileURLToPath(import.meta.url))) {
    const primary = primaryOf(folder);
    return {
        store: openStore(join(`${primary}-worktrees`, QUEUE_NAME)),
        git: (args, cwd = primary) => execText('git', args, cwd),
        gh: (args) => execText('gh', args, primary),
        sleep: (ms) => new Promise((resolve) => { setTimeout(resolve, ms); }),
        now: Date.now,
        cwd: process.cwd(), // the checkout `run` was started from: its branch is the one a plain `run` covers
        log: (line) => console.log(line),
        alive: isAlive,
        pid: process.pid,
        token: randomUUID(),
    };
}

function stopOnSignals(deps) {
    for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP', 'SIGBREAK']) {
        process.on(signal, () => {
            deps.log(`${signal}: stopping`);
            try {
                interrupt(deps);
            } finally {
                process.exit(EXIT.interrupted);
            }
        });
    }
}

const USAGE = 'usage: queue.mjs add <.maestro/dino/name.yaml> [--branch <b>] [--device <pattern>] | run [<id>...|--all] | remove <id> | status';

function currentBranchOf(deps) {
    const name = deps.git(['rev-parse', '--abbrev-ref', 'HEAD'], deps.cwd).trim();
    if (!name || name === 'HEAD') throw new QueueError('a detached HEAD has no branch: name the ids (run <id>...) or pass --all');
    return name;
}

export async function main(argv, makeDeps = realDeps) {
    const { values, positionals: [command, ...rest] } = parseArgs({ args: argv, allowPositionals: true, options: { branch: { type: 'string' }, device: { type: 'string' }, all: { type: 'boolean' } } });
    const { all = false, ...addOptions } = values;
    const isAdd = command === 'add' && rest.length === 1 && !all;
    const isRun = command === 'run' && rest.every((id) => /^\d+$/.test(id)) && Object.keys(addOptions).length === 0 && !(all && rest.length > 0);
    const isOther = (command === 'status' && rest.length === 0) || (command === 'remove' && rest.length === 1 && /^\d+$/.test(rest[0]));
    if (!isAdd && !isRun && !(isOther && Object.keys(values).length === 0)) throw new QueueError(USAGE);
    const deps = makeDeps();
    if (isAdd) addFlow(deps, rest[0], addOptions);
    if (command === 'status') deps.log(statusText(deps.store.read(), deps));
    if (command === 'remove') removeEntry(deps, Number(rest[0]));
    if (command !== 'run') return EXIT.ok;
    stopOnSignals(deps);
    const ids = rest.map(Number);
    return runQueue(deps, ids, ids.length === 0 && !all ? { currentBranch: currentBranchOf(deps) } : { all: true });
}

if (isEntryPoint(import.meta.url)) {
    try {
        process.exitCode = await main(process.argv.slice(2));
    } catch (error) {
        printStop(error);
        process.exitCode = EXIT.error;
    }
}
