// Slice 728 part A: the queue of iPhone simulator checks. No test reaches GitHub: `gh` is a fake, and git works on a
// temporary repository with a local bare "origin".
import assert from 'node:assert/strict';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, utimesSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { after, test } from 'node:test';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { MAX_FLOWS as FLOW_INPUT_MAX_FLOWS, runAloneReason } from '../../../.github/scripts/ios-sim-flows.mjs';
import {
    addFlow, batchesOf, entriesOfBranch, flowPathProblem, flowsPerRun, interrupt, judgeRun, main, MAX_FLOWS, openStore, ownBuildReason, parseLog, pickBatch, PLACE,
    placeOf, primaryOf, printStop, QueueError, removeEntry, runQueue, STATE, statusText, WORKFLOW,
} from './queue.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const REPO = join(HERE, '..', '..', '..');
const FLOWS = '.maestro/dino/';
const flow = (name) => `${FLOWS}${name}.yaml`;
const DEAD_PID = 999_999_999;
const folders = [];

after(() => { for (const folder of folders) rmSync(folder, { recursive: true, force: true, maxRetries: 5 }); });

function tempFolder() {
    const folder = realpathSync.native(mkdtempSync(join(tmpdir(), 'ios-queue-')));
    folders.push(folder);
    return folder;
}

const GIT_IDENTITY = { GIT_AUTHOR_NAME: 't', GIT_AUTHOR_EMAIL: 't@example.invalid', GIT_COMMITTER_NAME: 't', GIT_COMMITTER_EMAIL: 't@example.invalid', GIT_CONFIG_GLOBAL: '', GIT_CONFIG_NOSYSTEM: '1', GIT_TERMINAL_PROMPT: '0' };
const rawGit = (args, cwd) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: { ...process.env, ...GIT_IDENTITY } });

function commit(cwd, files, message) {
    for (const [name, text] of Object.entries(files)) {
        mkdirSync(dirname(join(cwd, name)), { recursive: true });
        writeFileSync(join(cwd, name), text);
    }
    rawGit(['add', '-A'], cwd);
    rawGit(['commit', '-m', message], cwd);
}

/** A repo with a bare origin: main holds the flows a, b and c, and `branches` ({name: files}) are pushed. */
function makeRepo(branches = {}) {
    const root = tempFolder();
    const primary = join(root, 'repo');
    const origin = join(root, 'origin.git');
    rawGit(['init', '--bare', '-b', 'main', origin], root);
    rawGit(['init', '-b', 'main', primary], root);
    rawGit(['remote', 'add', 'origin', origin], primary);
    commit(primary, { [flow('a')]: 'a', [flow('b')]: 'b', [flow('c')]: 'c', 'code.txt': 'main' }, 'main');
    rawGit(['push', 'origin', 'main'], primary);
    for (const [name, files] of Object.entries(branches)) {
        rawGit(['checkout', '-q', '-b', name, 'main'], primary);
        commit(primary, files, name);
        rawGit(['push', 'origin', name], primary);
        rawGit(['checkout', '-q', 'main'], primary);
    }
    return { root, primary, origin, queueFile: join(root, 'repo-worktrees', 'ios-queue.json') };
}

const logLine = (message, step = 'Run the flow') => `simulator\t${step}\t2026-12-24T01:27:52.9234330Z ${message}`;
const passLine = (name) => logLine(`FLOW PASS ${name} (31 s)`);
const runJson = (id, fields = {}) => ({
    databaseId: id, status: 'completed', conclusion: 'success', attempt: 1, headSha: 'f'.repeat(40), url: `https://github.com/o/r/actions/runs/${id}`, jobs: [{ conclusion: 'success', steps: [{ name: 'Run the flow', conclusion: 'success' }] }], ...fields,
});

/** A GitHub that answers each dispatch with `script(dispatch)`: `{ views, log, noUrl, error }`; `views` are the looks at the run, the last one repeated. */
function fakeGitHub(repo, script = () => ({})) {
    const hub = { dispatches: [], calls: [], runs: new Map(), nextRun: 100 };
    const viewsOf = (id) => hub.runs.get(id);
    const start = (args) => {
        const value = (name) => args.filter((arg, i) => args[i - 1] === '-f' && arg.startsWith(`${name}=`)).map((arg) => arg.slice(name.length + 1))[0];
        const ref = args[args.indexOf('--ref') + 1];
        const dispatch = { id: hub.nextRun, ref, flows: value('flows').split(' '), device: value('device_patterns') };
        dispatch.files = rawGit(['ls-tree', '-r', '--name-only', ref], repo.origin).trim().split('\n');
        hub.nextRun += 1;
        hub.dispatches.push(dispatch);
        const plan = script(dispatch, hub) ?? {};
        if (plan.error) throw Object.assign(new Error('gh failed'), { stderr: plan.error });
        hub.runs.set(dispatch.id, { views: plan.views ?? [{}], log: plan.log === undefined ? dispatch.flows.map(passLine).join('\n') : plan.log, looks: 0, ref });
        return plan.noUrl ? '' : `https://github.com/o/r/actions/runs/${dispatch.id}\n`;
    };
    const view = (args) => {
        const run = viewsOf(Number(args[2]));
        if (args.includes('--log')) {
            if (run.log === null) throw Object.assign(new Error('gh failed'), { stderr: 'log not found' });
            return run.log;
        }
        const fields = run.views[Math.min(run.looks, run.views.length - 1)];
        run.looks += 1;
        return JSON.stringify(runJson(Number(args[2]), fields));
    };
    hub.gh = (args) => {
        hub.calls.push(args);
        if (args[0] === 'workflow') return start(args);
        if (args[1] === 'view') return view(args);
        const ref = args[args.indexOf('--branch') + 1];
        return JSON.stringify([...hub.runs].filter(([, run]) => run.ref === ref).map(([id]) => ({ databaseId: id, createdAt: new Date(hub.clock.now).toISOString() })));
    };
    return hub;
}

function session(repo, hub, extra = {}) {
    const clock = hub.clock ??= { now: Date.parse('2026-12-24T12:00:00Z') };
    const lines = [];
    return {
        store: openStore(repo.queueFile),
        git: (args, cwd = repo.primary) => rawGit(args, cwd),
        gh: hub.gh,
        sleep: async (ms) => { clock.now += ms; },
        now: () => clock.now,
        log: (line) => lines.push(line),
        lines,
        alive: () => true,
        pid: process.pid,
        token: `session-${Math.random()}`,
        cwd: repo.primary,
        ...extra,
    };
}

const entriesOf = (repo) => openStore(repo.queueFile).read().entries;
const queueOf = (repo) => openStore(repo.queueFile).read();
const remoteBranches = (repo) => rawGit(['branch', '--format=%(refname:short)'], repo.origin).trim().split('\n').sort();

function assertNothingLeft(repo, branches) {
    assert.deepEqual(remoteBranches(repo), ['main', ...branches].sort());
    assert.equal(rawGit(['worktree', 'list', '--porcelain'], repo.primary).match(/^worktree /gm).length, 1);
    assert.deepEqual(readdirSync(dirname(repo.queueFile)), ['ios-queue.json']);
    assert.deepEqual(queueOf(repo).leftovers, []);
    assert.equal(queueOf(repo).batch, null);
}

// ---------------------------------------------------------------- what may be queued

test('a flow path is checked as the workflow checks it', () => {
    assert.equal(flowPathProblem(flow('ios-back-cover')), null);
    for (const bad of ['ios-back-cover', 'ios-back-cover.yaml', `${FLOWS}helpers/x.yaml`, `${FLOWS}..yaml/../x.yaml`, `${FLOWS}a..b.yaml`, `${flow('a')} ${flow('b')}`, `${flow('a')},${flow('b')}`, `${FLOWS}a.yml`]) {
        assert.notEqual(flowPathProblem(bad), null, bad);
    }
});

test('Duo store shots and Release stall runs are refused with the way to run them', () => {
    assert.match(ownBuildReason(flow('store-shot-ios-duo-1-picture')), /duo_store_shots/);
    assert.match(ownBuildReason(flow('ios-release-stall-spans')), /release_spans/);
    assert.equal(ownBuildReason(flow('ios-back-cover')), null);
});

test('the real flows get the place their header or the table gives them', () => {
    const place = (name) => placeOf(flow(name), readFileSync(join(REPO, flow(name)), 'utf8'));
    for (const name of ['ios-subscription-flip', 'ios-two-picture-sizes', 'ios-store-prices-retry', 'ios-store-payment-required', 'ios-reorder-big-shelf', 'ios-store-not-for-sale', 'ios-store-ownership-silent', 'ios-store-ownership-silent-earlier-plan', 'ios-store-payments-blocked', 'ios-store-purchase-finishing', 'ios-store-locked-shelf-buy', 'ios-store-thank-you', 'ios-preview-language']) assert.equal(place(name), PLACE.own, name);
    for (const name of ['ios-onboarding-phone','ios-reading-speed-row', 'ios-store-server-errors', 'ios-onboarding-skip']) assert.equal(place(name), PLACE.first, name);
    for (const name of ['ios-layout-walk', 'ios-shelf-fit']) assert.equal(place(name), PLACE.last, name);
    for (const name of ['ios-back-cover', 'ios-backup-restore-recordings', 'ios-shelf-audio-on-start', 'ios-landscape-gate']) assert.equal(place(name), PLACE.any, name);
});

let nextId = 1;
const entry = (name, place = PLACE.any, device = '') => ({ id: nextId++, flow: flow(name), place, device, branch: null });

test('a batch holds one device, at most 12 flows, one first flow at its start and one last flow at its end', () => {
    const last = entry('walk', PLACE.last);
    const secondLast = entry('fit', PLACE.last);
    const first = entry('picker', PLACE.first);
    const secondFirst = entry('onboarding', PLACE.first);
    const own = entry('flip', PLACE.own);
    const pad = entry('pad', PLACE.any, 'iPad.*');
    const plain = [entry('x'), entry('y'), entry('x')];
    const picked = pickBatch([last, secondLast, first, secondFirst, own, pad, ...plain], last);
    assert.deepEqual(picked, [first, ...plain, last]);
    assert.deepEqual(pickBatch([last, own, pad], pad), [pad]);
    const many = Array.from({ length: MAX_FLOWS + 3 }, (_, i) => entry(`many-${i}`));
    assert.equal(pickBatch(many, many.at(-1)).length, MAX_FLOWS);
    assert.ok(pickBatch(many, many.at(-1)).includes(many.at(-1)));
});

test('a flow that needs its own run shares it only with the same flow', () => {
    const own = entry('flip', PLACE.own);
    const twin = entry('flip', PLACE.own);
    assert.deepEqual(pickBatch([entry('x'), own, twin], own), [own, twin]);
});

// ---------------------------------------------------------------- reading a run

const step = (name, conclusion = 'failure') => ({ name, conclusion });
const failedRun = (...steps) => runJson(7, { conclusion: 'failure', jobs: [{ conclusion: 'failure', steps }] });

test('only the printed result lines count, not the echoed script', () => {
    const log = [
        logLine('\u001b[36;1m    echo "FLOW PASS $flow_file ($((SECONDS - started)) s)"\u001b[0m'),
        logLine('##[group]FLOW PASS .maestro/dino/b.yaml (1 s)'),
        `simulator\tRun the flow\t\uFEFF2026-12-24T01:27:52.9234330Z FLOW PASS ${flow('a')} (12 s)\r`,
        logLine(`FLOW FAIL ${flow('c')} (exit 1, 376 s)`),
        logLine('flow exit code: 1; crash-report check: 0'),
    ].join('\n');
    const { flows, crashed } = parseLog(log);
    assert.deepEqual([...flows], [[flow('a'), { result: 'PASS', detail: '12 s' }], [flow('c'), { result: 'FAIL', detail: 'exit 1, 376 s' }]]);
    assert.equal(crashed, false);
});

test('a flow with no line gets no answer, never a PASS', () => {
    const run = failedRun(step('Build the simulator app'));
    assert.match(judgeRun([flow('a')], run, '').get(flow('a')).noAnswer, /run 7 .*Build the simulator app/);
    const cut = judgeRun([flow('a'), flow('b')], failedRun(step('Run the flow', 'timed_out')), passLine(flow('a')));
    assert.equal(cut.get(flow('a')).result, 'PASS');
    assert.match(cut.get(flow('a')).problem, /ended as "failure"/);
    assert.ok(cut.get(flow('b')).noAnswer);
});

test('a crash report shows on every answer of the run although the flows passed', () => {
    const log = `${passLine(flow('a'))}\n${logLine('flow exit code: 0; crash-report check: 3')}`;
    const verdict = judgeRun([flow('a')], failedRun(step('Fail when the flow failed or the app crashed')), log).get(flow('a'));
    assert.equal(verdict.result, 'PASS');
    assert.match(verdict.problem, /crash report/);
});

test('the step that judges a flow after the run turns its PASS into a FAIL and leaves the others alone', () => {
    const backup = flow('ios-backup-restore-recordings');
    const verdicts = judgeRun([flow('a'), backup], failedRun(step('Backup restore result')), [flow('a'), backup].map(passLine).join('\n'));
    assert.equal(verdicts.get(backup).result, 'FAIL');
    assert.match(verdicts.get(backup).detail, /Backup restore result/);
    assert.deepEqual([verdicts.get(flow('a')).result, verdicts.get(flow('a')).problem], ['PASS', null]);
});

test('the step names the answers depend on are in the workflow', () => {
    const workflow = readFileSync(join(REPO, '.github', 'workflows', WORKFLOW), 'utf8');
    for (const name of ['Run the flow', 'Fail when the flow failed or the app crashed', 'Subscription flip verdict', 'Backup restore result', 'Reorder log lines', 'Check the pack clips played', 'Build the StoreKit 2 XCFramework', 'Build the simulator app', 'Cold-start the app without Maestro']) assert.ok(workflow.includes(`- name: ${name}\n`) || workflow.includes(`- name: ${name}\r\n`), name);
    assert.ok(workflow.includes('echo "FLOW PASS $flow_file (') && workflow.includes('echo "FLOW FAIL $flow_file ('));
    assert.ok(workflow.includes('; crash-report check: '));
    // Slice 633 item 8: the cap moved from the step's shell into .github/scripts/ios-sim-flows.mjs, which the step runs.
    assert.ok(workflow.includes('node .github/scripts/ios-sim-flows.mjs'));
    assert.equal(FLOW_INPUT_MAX_FLOWS, MAX_FLOWS);
});

// Slice 633 item 8: the queue's own-run rule and the `# run-alone:` marker the workflow's flow check reads say the same for every flow.
test('every iPhone flow the queue runs alone carries the run-alone marker, and no other does', () => {
    const folder = join(REPO, '.maestro', 'dino');
    const names = readdirSync(folder).filter((file) => file.startsWith('ios-') && file.endsWith('.yaml'));
    assert.ok(names.length > 20);
    for (const file of names) {
        const text = readFileSync(join(folder, file), 'utf8');
        const own = placeOf(flow(file.replace(/\.yaml$/, '')), text) === PLACE.own;
        assert.equal(runAloneReason(text) !== null, own, file);
    }
});

// ---------------------------------------------------------------- the queue file

test('the queue file sits beside the worktrees whichever worktree asks', () => {
    const repo = makeRepo();
    const other = join(repo.root, 'repo-worktrees', 'other');
    rawGit(['worktree', 'add', '-q', '--detach', other], repo.primary);
    const same = (path) => realpathSync.native(path).toLowerCase();
    assert.equal(same(primaryOf(other)), same(repo.primary));
    assert.equal(same(primaryOf(repo.primary)), same(repo.primary));
});

test('several processes writing at once lose nothing', async () => {
    const file = join(tempFolder(), 'queue.json');
    const script = `const { openStore } = await import(${JSON.stringify(pathToFileURL(join(HERE, 'queue.mjs')).href)});
        const store = openStore(process.argv[1]);
        for (let i = 0; i < 20; i += 1) store.update((queue) => { queue.nextId += 1; });`;
    const codes = await Promise.all(Array.from({ length: 4 }, () => new Promise((resolve) => {
        spawn(process.execPath, ['--input-type=module', '-e', script, file], { stdio: 'inherit' }).on('exit', resolve);
    })));
    assert.deepEqual(codes, [0, 0, 0, 0]);
    assert.equal(openStore(file).read().nextId, 81);
    assert.deepEqual(readdirSync(dirname(file)), ['queue.json']);
});

test('a lock left by a dead process is taken over, and an unreadable queue is refused, not replaced', () => {
    const file = join(tempFolder(), 'queue.json');
    writeFileSync(`${file}.lock`, `${DEAD_PID} x`);
    writeFileSync(`${file}.lock.steal`, String(DEAD_PID));
    const old = new Date(Date.now() - 3_600_000);
    utimesSync(`${file}.lock`, old, old);
    openStore(file).update((queue) => { queue.nextId = 5; });
    assert.equal(openStore(file).read().nextId, 5);
    writeFileSync(file, '{ half');
    assert.throws(() => openStore(file).update(() => {}), /not readable JSON/);
    assert.equal(readFileSync(file, 'utf8'), '{ half');
    assert.equal(existsSync(`${file}.lock`), false);
});

// ---------------------------------------------------------------- add

test('add refuses a missing flow, a branch that is not on origin and a branch with book files', () => {
    const repo = makeRepo({ books: { 'content/dino/x/story.md': 'text' } });
    const deps = session(repo, fakeGitHub(repo));
    rawGit(['branch', 'unpushed'], repo.primary);
    assert.throws(() => addFlow(deps, flow('nope')), /no such flow file on origin\/main/);
    assert.throws(() => addFlow(deps, flow('a'), { branch: 'unpushed' }), /not on origin/);
    assert.throws(() => addFlow(deps, flow('a'), { branch: '-x' }), /not a branch name/);
    assert.throws(() => addFlow(deps, flow('a'), { branch: 'books' }), /content\/dino/);
    assert.throws(() => addFlow(deps, 'a.yaml'), QueueError);
    assert.deepEqual(entriesOf(repo), []);
});

test('add takes a flow that only the branch has, once, and says when local commits are not pushed', () => {
    const repo = makeRepo({ one: { [flow('new')]: 'n' } });
    const deps = session(repo, fakeGitHub(repo));
    assert.throws(() => addFlow(deps, flow('new')), /no such flow file/);
    addFlow(deps, flow('new'), { branch: 'one' });
    rawGit(['checkout', '-q', 'one'], repo.primary);
    commit(repo.primary, { 'later.txt': 'x' }, 'later');
    rawGit(['checkout', '-q', 'main'], repo.primary);
    addFlow(deps, flow('new'), { branch: 'one' });
    assert.equal(entriesOf(repo).length, 1);
    assert.match(deps.lines.join('\n'), /1 commit\(s\) that are not on origin/);
    assert.match(deps.lines.at(-2), /already waiting/);
});

// ---------------------------------------------------------------- run

test('merged code runs on main in one dispatch, with no branch made', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    for (const name of ['a', 'b', 'c']) addFlow(deps, flow(name), { branch: 'main' });
    assert.equal(await runQueue(deps), 0);
    assert.deepEqual(hub.dispatches.map(({ ref, flows, device }) => ({ ref, flows, device })), [{ ref: 'main', flows: ['a', 'b', 'c'].map(flow), device: undefined }]);
    assert.deepEqual(entriesOf(repo).map((one) => [one.state, one.answer.result, one.answer.runId]), Array(3).fill([STATE.answered, 'PASS', 100]));
    assertNothingLeft(repo, []);
    assert.match(deps.lines.at(-1), /^#1 .*PASS/);
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
});

test('unmerged branches go in on one throwaway branch, which is gone afterwards; the same flow runs once', async () => {
    const repo = makeRepo({ one: { [flow('new')]: 'n' }, two: { 'two.txt': '2' } });
    const hub = fakeGitHub(repo, ({ flows }) => ({ views: [{ status: 'queued', conclusion: '' }, { conclusion: 'failure', jobs: [{ conclusion: 'failure', steps: [step('Fail when the flow failed or the app crashed')] }] }], log: [passLine(flows[0]), logLine(`FLOW FAIL ${flow('a')} (exit 1, 9 s)`)].join('\n') }));
    const deps = session(repo, hub);
    addFlow(deps, flow('new'), { branch: 'one' });
    addFlow(deps, flow('a'), { branch: 'one' });
    addFlow(deps, flow('a'), { branch: 'two' });
    assert.equal(await runQueue(deps), 1);
    const [dispatch] = hub.dispatches;
    assert.match(dispatch.ref, /^ios-queue\/batch-/);
    assert.deepEqual(dispatch.flows, [flow('new'), flow('a')]);
    assert.ok(dispatch.files.includes('two.txt') && dispatch.files.includes(flow('new')));
    assert.deepEqual(entriesOf(repo).map((one) => one.answer.result), ['PASS', 'FAIL', 'FAIL']);
    assert.match(deps.lines.at(-2), /FAIL .*any of the branches in the batch can be the cause: one@\w{9}, two@\w{9}/);
    assertNothingLeft(repo, ['one', 'two']);
    assert.equal(rawGit(['rev-parse', '--abbrev-ref', 'HEAD'], repo.primary).trim(), 'main');
});

test('a branch that conflicts with main is left out by name and stays waiting; the rest runs', async () => {
    const repo = makeRepo({ clash: { 'code.txt': 'clash' }, fine: { 'fine.txt': 'f' } });
    commit(repo.primary, { 'code.txt': 'newer main' }, 'main moves');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'clash' });
    addFlow(deps, flow('b'), { branch: 'fine' });
    assert.equal(await runQueue(deps), 3);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('b')]]);
    const [clash, fine] = entriesOf(repo);
    assert.equal(clash.state, STATE.waiting);
    assert.match(clash.note, /clash conflicts with origin\/main in code\.txt/);
    assert.deepEqual(fine.answer.branches.map((one) => one.name), ['fine']);
    assertNothingLeft(repo, ['clash', 'fine']);
});

test('two branches that conflict only with each other run in two batches', async () => {
    const repo = makeRepo({ left: { 'code.txt': 'left' }, right: { 'code.txt': 'right' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'left' });
    addFlow(deps, flow('b'), { branch: 'right' });
    assert.equal(await runQueue(deps), 0);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('a')], [flow('b')]]);
    assert.match(deps.lines.join('\n'), /right conflicts with origin\/main \+ left in code\.txt/);
    assertNothingLeft(repo, ['left', 'right']);
});

test('a merged and deleted branch runs on main; one deleted without a merge is answered GONE', async () => {
    const repo = makeRepo({ done: { 'done.txt': 'd' }, dropped: { 'x.txt': 'x' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'done' });
    addFlow(deps, flow('b'), { branch: 'dropped' });
    rawGit(['merge', '-q', '--no-ff', '-m', 'merge', 'done'], repo.primary);
    rawGit(['push', 'origin', 'main', ':done', ':dropped'], repo.primary);
    assert.equal(await runQueue(deps), 1);
    assert.deepEqual(hub.dispatches.map(({ ref, flows }) => [ref, flows]), [['main', [flow('a')]]]);
    assert.deepEqual(entriesOf(repo).map((one) => one.answer.result), ['PASS', 'GONE']);
});

test('flows that need the simulator to themselves get a run each, one after the other', async () => {
    const repo = makeRepo();
    commit(repo.primary, { [flow('own')]: '# it needs its own run (a flow list of one).' }, 'own');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('own'));
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'), { device: 'iPad Pro.*' });
    assert.equal(await runQueue(deps), 0);
    assert.deepEqual(hub.dispatches.map(({ flows, device }) => [flows, device]), [[[flow('own')], undefined], [[flow('a')], undefined], [[flow('b')], 'iPad Pro.*']]);
});

test('a run without a flow line leaves the entry waiting with the run and the reason, and is not repeated at once', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: '', views: [{ conclusion: 'failure', jobs: [{ conclusion: 'failure', steps: [step('Boot an iPhone simulator')] }] }] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 3);
    assert.equal(hub.dispatches.length, 1);
    assert.match(entriesOf(repo)[0].note, /run 100 .*Boot an iPhone simulator/);
    assertNothingLeft(repo, []);
});

const NO_MAC = { conclusion: 'failure', jobs: [{ conclusion: 'cancelled', steps: [] }] };

test('a run no Mac took is waited for through its automatic reruns, and has no log when all fail', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, ({ flows }) => (flows[0] === flow('a')
        ? { views: [NO_MAC, NO_MAC, { status: 'in_progress', conclusion: '', attempt: 2, jobs: [] }, { attempt: 2 }] }
        : { views: [{ ...NO_MAC, attempt: 4 }], log: null }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    addFlow(deps, flow('b'));
    assert.equal(await runQueue(deps), 3);
    assert.match(entriesOf(repo)[1].note, /no Mac took the job/);
});

// The job list of run 51813818747 (attempt 4): the preflight job succeeded, the Mac job got no runner, and `gh run view --log` said "log not found".
const PREFLIGHT_OK_NO_MAC = { conclusion: 'failure', attempt: 4, jobs: [
    { name: 'simulator', conclusion: 'cancelled', steps: [] },
    { name: 'preflight', conclusion: 'success', steps: [
        { name: 'Set up job', conclusion: 'success' },
        { name: 'Run actions/checkout@v7', conclusion: 'success' },
        { name: 'Run node .github/scripts/mac-preflight.mjs sim', conclusion: 'success' },
        { name: 'Outside cause', conclusion: 'skipped' },
        { name: 'Post Run actions/checkout@v7', conclusion: 'success' },
        { name: 'Complete job', conclusion: 'success' },
    ] },
] };

test('a run whose preflight passed and whose Mac job got no runner is settled, and the batch behind it runs', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, ({ device }) => (device ? {} : { views: [PREFLIGHT_OK_NO_MAC], log: null }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'), { device: 'iPad' });
    assert.equal(await runQueue(deps), 3);
    const [stuck, behind] = entriesOf(repo);
    assert.equal(stuck.state, STATE.waiting);
    assert.match(stuck.note, /run 100 gave no answer: no Mac took the job/);
    assert.equal(behind.answer?.result, 'PASS');
    assert.equal(queueOf(repo).batch, null);
});

test('a run whose jobs all succeeded keeps its batch when the log cannot be read', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: null, views: [{ jobs: [PREFLIGHT_OK_NO_MAC.jobs[1]] }] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    await assert.rejects(runQueue(deps), /run 100: its log could not be read/);
    assert.equal(entriesOf(repo)[0].state, STATE.running);
});

const JOBLESS = { conclusion: 'failure', jobs: [] }; // what GitHub answers while it creates the next attempt
const IN_PROGRESS = { status: 'in_progress', conclusion: '', jobs: [] };

test('a failed run with no job listed is waited for through its next attempt', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ views: [JOBLESS, { ...IN_PROGRESS, attempt: 2 }, { attempt: 2 }] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(entriesOf(repo)[0].answer.problem, null);
});

test('a run with no job listed that is not over keeps its batch when the log cannot be read', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: null, views: [{ ...JOBLESS, attempt: 4 }, IN_PROGRESS, {}] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    await assert.rejects(runQueue(deps), /run 100: its log could not be read/);
    assert.equal(entriesOf(repo)[0].state, STATE.running);
    hub.runs.get(100).log = passLine(flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
});

test('a run that stays without a job ends after the grace period with its entries waiting', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: null, views: [JOBLESS] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    const started = deps.now();
    assert.equal(await runQueue(deps), 3);
    assert.ok(deps.now() - started >= 10 * 60_000);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assert.equal(queueOf(repo).batch, null);
});

test('a dispatch that fails puts the entries back and removes the throwaway branch', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const deps = session(repo, fakeGitHub(repo, () => ({ error: 'HTTP 500: server error' })));
    addFlow(deps, flow('a'), { branch: 'one' });
    await assert.rejects(runQueue(deps), /could not be started: HTTP 500/);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assertNothingLeft(repo, ['one']);
});

test('a push that fails puts the entries back and removes the worktree', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'one' });
    const { git } = deps;
    deps.git = (args, cwd) => {
        if (args[0] === 'push' && !args.includes('--delete')) throw Object.assign(new Error('x'), { stderr: 'could not reach origin' });
        return git(args, cwd);
    };
    await assert.rejects(runQueue(deps));
    assert.match(entriesOf(repo)[0].note, /could not reach origin/);
    assert.equal(hub.dispatches.length, 0);
    assertNothingLeft(repo, ['one']);
});

test('without a printed address the run is found by its throwaway branch, never by being the newest', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    hub.runs.set(999, { views: [{}], log: '', looks: 0, ref: 'main' });
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'one' });
    assert.equal(await runQueue(deps), 0);
    assert.equal(entriesOf(repo)[0].answer.runId, 100);
});

test('run with an id gives the answer another run wrote, exits by it and runs nothing', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: logLine(`FLOW FAIL ${flow('a')} (exit 1, 9 s)`), views: [{ conclusion: 'failure', jobs: [{ conclusion: 'failure', steps: [step('Fail when the flow failed or the app crashed')] }] }] }));
    const mine = session(repo, hub);
    addFlow(mine, flow('a'));
    assert.equal(await runQueue(session(repo, hub)), 1);
    addFlow(mine, flow('b'));
    assert.equal(await main(['run', '1'], () => mine), 1);
    assert.match(mine.lines.at(-2), /^#1 .*a\.yaml.*FAIL/);
    assert.equal(mine.lines.at(-1), `failed: #1 ${flow('a')} (main)`);
    assert.equal(hub.dispatches.length, 1);
    await assert.rejects(main(['run', '9'], () => mine), /no such entry in the queue: #9/);
});

// ClaudeSkills Slice 587: a wave or night end quotes only the last line of `run`.
test('the last line of a run that did not pass names every failed and still waiting entry', async () => {
    const repo = makeRepo({ clash: { 'code.txt': 'clash' } });
    commit(repo.primary, { 'code.txt': 'newer main' }, 'main moves');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const hub = fakeGitHub(repo, () => ({ log: [logLine(`FLOW FAIL ${flow('a')} (exit 1, 9 s)`), passLine(flow('c'))].join('\n') }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'), { branch: 'clash' });
    addFlow(deps, flow('c'));
    assert.equal(await runQueue(deps), 1);
    assert.equal(deps.lines.at(-1), `failed: #1 ${flow('a')} (main); still waiting: #2 ${flow('b')} (clash)`);
    addFlow(deps, flow('c'));
    assert.equal(await runQueue(deps), 3);
    assert.equal(deps.lines.at(-1), `still waiting: #2 ${flow('b')} (clash)`);
});

// ClaudeSkills `wave-end.mjs` keeps the last 4000 characters of the output.
test('the last line of a run with a long list names the first entries and counts the rest', async () => {
    const names = Array.from({ length: 45 }, (_, i) => `a-rather-long-name-for-one-flow-of-the-app-${i}`);
    const repo = makeRepo();
    commit(repo.primary, Object.fromEntries(names.map((name) => [flow(name), name])), 'flows');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const hub = fakeGitHub(repo, (dispatch) => ({ log: dispatch.flows.map((name, i) => (i % 2 ? logLine('nothing') : logLine(`FLOW FAIL ${name} (exit 1, 9 s)`))).join('\n') }));
    const deps = session(repo, hub);
    for (const name of names) addFlow(deps, flow(name));
    assert.equal(await runQueue(deps), 1);
    const last = deps.lines.at(-1);
    assert.match(last, /^failed: #1 .* and 8 more; still waiting: #2 .* and 7 more$/);
    assert.ok(last.length < 4000, `${last.length} characters`);
});

/** The real command, run from a copy of the script in `repo`: what it prints, stdout before stderr. */
function runCommandLine(repo, args) {
    for (const file of ['tools/dino/ios-queue/queue.mjs', 'tools/dino/music/music-lib.mjs', '.github/scripts/rerun-no-runner.mjs']) {
        mkdirSync(dirname(join(repo.primary, file)), { recursive: true });
        writeFileSync(join(repo.primary, file), readFileSync(join(REPO, file)));
    }
    const script = join(repo.primary, 'tools/dino/ios-queue/queue.mjs');
    const done = spawnSync(process.execPath, [script, ...args], { cwd: repo.primary, encoding: 'utf8', env: { ...process.env, ...GIT_IDENTITY }, timeout: 60_000 });
    return { status: done.status, output: `${done.stdout}\n${done.stderr}` };
}

const lastLineOf = (output) => output.split(/\r?\n/).map((line) => line.trim()).filter(Boolean).at(-1);

test('the command ends a run that stopped on an error with one line naming the error and the entries left open', () => {
    const repo = makeRepo();
    const deps = session(repo, fakeGitHub(repo));
    addFlow(deps, flow('a'), { device: 'iPad' });
    addFlow(deps, flow('b'));
    deps.store.update((queue) => Object.assign(queue.entries[0], { state: STATE.answered, answer: { result: 'FAIL', detail: null, problem: null, runId: 100, url: null, branches: [], at: new Date(deps.now()).toISOString() } }));
    rawGit(['remote', 'set-url', 'origin', join(repo.root, 'no-such-origin.git')], repo.primary);
    const { status, output } = runCommandLine(repo, ['run', '1', '2']);
    assert.equal(status, 2, output);
    const last = lastLineOf(output);
    assert.match(last, /^stopped: .*ls-remote.*no-such-origin/);
    assert.ok(last.endsWith(`; failed: #1 ${flow('a')} (main, iPad); still waiting: #2 ${flow('b')} (main)`), last);
    assert.ok(last.length < 4000, `${last.length} characters`);
});

test('a dispatch that fails ends with its message and the entries left open on the last printed line', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, (dispatch) => (dispatch.id === 100 ? { log: logLine(`FLOW FAIL ${flow('a')} (exit 1, 9 s)`) } : { error: 'HTTP 500' }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { device: 'iPad' });
    addFlow(deps, flow('b'));
    const error = await runQueue(deps).then(() => assert.fail('the run did not stop'), (thrown) => thrown);
    printStop(error, deps.log);
    assert.equal(deps.lines.at(-1), `stopped: the run could not be started: HTTP 500; failed: #1 ${flow('a')} (main, iPad); still waiting: #2 ${flow('b')} (main)`);
});

test('a run with a problem names its passed entries as failed on the last line', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: [passLine(flow('a')), passLine(flow('b')), logLine('flow exit code: 0; crash-report check: 3')].join('\n') }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'));
    assert.equal(await runQueue(deps), 1);
    assert.equal(deps.lines.at(-1), `failed: #1 ${flow('a')} (main), #2 ${flow('b')} (main)`);
});

const stoppedAt = (name) => () => ({ log: '', views: [{ conclusion: 'failure', jobs: [{ conclusion: 'failure', steps: [step(name), step('Fail when the flow failed or the app crashed')] }] }] });

test('a branch that does not build or start is answered FAIL and is not merged into a later batch', async () => {
    for (const name of ['Build the simulator app', 'Cold-start the app without Maestro']) {
        const repo = makeRepo({ broken: { 'broken.txt': 'x' } });
        const hub = fakeGitHub(repo, (dispatch) => (dispatch.files.includes('broken.txt') ? stoppedAt(name)() : {}));
        const deps = session(repo, hub);
        addFlow(deps, flow('a'), { branch: 'broken' });
        addFlow(deps, flow('b'));
        assert.equal(await runQueue(deps), 1);
        const [broken, onMain] = entriesOf(repo);
        assert.deepEqual([broken.state, broken.answer?.result, onMain.state], [STATE.answered, 'FAIL', STATE.waiting]);
        assert.match(statusText(queueOf(repo), deps), new RegExp(`${name}.*any of the branches in the batch can be the cause: broken@`));
        assert.deepEqual(flowsPerRun(entriesOf(repo), deps.now()), { runs: 0, mean: 0 });
        assert.equal(await runQueue(deps), 0);
        assert.deepEqual(hub.dispatches.map((one) => one.ref === 'main'), [false, true]);
        assertNothingLeft(repo, ['broken']);
    }
});

test('a setup step that fails blames no branch: the entries stay waiting', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const deps = session(repo, fakeGitHub(repo, stoppedAt('Set up Java 17')));
    addFlow(deps, flow('a'), { branch: 'one' });
    assert.equal(await runQueue(deps), 3);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assert.match(entriesOf(repo)[0].note, /Set up Java 17/);
});

test('a flow deleted from main is answered GONE, not left waiting', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    rawGit(['rm', '-q', flow('a')], repo.primary);
    rawGit(['commit', '-q', '-m', 'drop a'], repo.primary);
    rawGit(['push', 'origin', 'main'], repo.primary);
    assert.equal(await runQueue(deps), 1);
    assert.equal(entriesOf(repo)[0].answer?.result, 'GONE');
    assert.equal(hub.dispatches.length, 0);
});

test('a finished run whose log cannot be read is kept, and the next run reads it', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: null }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    await assert.rejects(runQueue(deps), /run 100: its log could not be read \(log not found\)/);
    assert.equal(entriesOf(repo)[0].state, STATE.running);
    hub.runs.get(100).log = passLine(flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
});

// ---------------------------------------------------------------- several sessions, and sessions that end

/** Stops the session at its first wait, as a killed process would: nothing after it runs. */
async function runUntilKilled(deps) {
    const killed = new Promise((resolve) => {
        deps.sleep = () => { resolve(); return new Promise(() => {}); };
    });
    await Promise.race([runQueue(deps), killed]);
}

const RUNNING_THEN_DONE = { views: [{ status: 'in_progress', conclusion: '' }, {}] };

test('the next run reads the run of a killed session and does not start it again', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const dead = session(repo, hub, { pid: DEAD_PID });
    addFlow(dead, flow('a'), { branch: 'one' });
    await runUntilKilled(dead);
    assert.equal(remoteBranches(repo).length, 3);
    const next = session(repo, hub, { alive: (pid) => pid !== DEAD_PID });
    assert.match(statusText(next.store.read(), next), /the session that started it ended/);
    assert.equal(await runQueue(next), 0);
    assert.equal(hub.dispatches.length, 1);
    assert.equal(entriesOf(repo)[0].answer.result, 'PASS');
    assertNothingLeft(repo, ['one']);
});

test('an entry taken by a session that died before the dispatch is run again', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub, { alive: (pid) => pid !== DEAD_PID });
    addFlow(deps, flow('a'));
    deps.store.update((queue) => {
        Object.assign(queue.entries[0], { state: STATE.running, batchId: 'dead' });
        queue.batch = { id: 'dead', owner: { token: 'x', pid: DEAD_PID, beatAt: new Date(deps.now()).toISOString() }, device: '', flows: [flow('a')], branches: [], ref: null, dispatchedAt: null, runId: null };
    });
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
});

// ---------------------------------------------------------------- two batches at once (Slice 612i I3)

const BRANCHES = { one: { 'one.txt': '1' }, two: { 'two.txt': '2' } };
const deadAlive = (pid) => pid !== DEAD_PID;

test('a second run starts its own batch while the first is on GitHub, and a third waits until a place is free', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const first = session(repo, hub, { pid: DEAD_PID });
    const second = session(repo, hub, { pid: DEAD_PID });
    addFlow(first, flow('a'));
    await runUntilKilled(first);
    assert.equal('extraBatches' in queueOf(repo), false, 'one batch out leaves the file in the old shape');
    addFlow(second, flow('b'));
    await runUntilKilled(second);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('a')], [flow('b')]]);
    assert.equal(batchesOf(queueOf(repo)).length, 2);
    const third = session(repo, hub);
    addFlow(third, flow('c'));
    third.alive = () => true;
    const dispatchesAtWait = [];
    third.sleep = async () => { dispatchesAtWait.push(hub.dispatches.length); third.alive = deadAlive; };
    assert.equal(await runQueue(third, [3]), 0);
    assert.equal(dispatchesAtWait[0], 2, 'no third GitHub run while two batches are out');
    assert.match(third.lines.join('\n'), /another run is working on batch/);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('a')], [flow('b')], [flow('c')]]);
    assert.deepEqual(entriesOf(repo).map((entry) => entry.state), ['answered', 'running', 'answered']);
    assert.equal(batchesOf(queueOf(repo)).length, 1, 'the second session\'s batch is still its own');
});

test('add prints the id and the exact command its caller runs, also for an entry that already waits', () => {
    const repo = makeRepo();
    const deps = session(repo, fakeGitHub(repo));
    addFlow(deps, flow('a'));
    addFlow(deps, flow('a'));
    assert.match(deps.lines[0], /^queued: #1 /);
    assert.equal(deps.lines[1].endsWith(': node tools/dino/ios-queue/queue.mjs run 1'), true, deps.lines[1]);
    assert.match(deps.lines[2], /^already waiting: #1 /);
    assert.equal(deps.lines[3].endsWith(': node tools/dino/ios-queue/queue.mjs run 1'), true, deps.lines[3]);
});

test('add from the command line prints the run command and runs nothing', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    assert.equal(await main(['add', flow('b')], () => deps), 0);
    assert.match(deps.lines.join('\n'), /run 1$/);
    assert.equal(hub.dispatches.length, 0);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
});

test('a batch carries only the ids its run asked for, also beside another batch', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const first = session(repo, hub, { pid: DEAD_PID });
    addFlow(first, flow('a'));
    await runUntilKilled(first);
    const second = session(repo, hub);
    addFlow(second, flow('b'));
    addFlow(second, flow('c'));
    assert.equal(await runQueue(second, [2]), 0);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('a')], [flow('b')]]);
    assert.equal(entriesOf(repo).find((entry) => entry.id === 3).state, STATE.waiting);
});

test('an old-shape queue file (only batch and leftovers) is read as before, and the older script sees the first batch', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const old = session(repo, hub, { pid: DEAD_PID });
    addFlow(old, flow('a'));
    await runUntilKilled(old);
    const shape = queueOf(repo);
    assert.deepEqual(Object.keys(shape).sort(), ['batch', 'entries', 'leftovers', 'nextId', 'version']);
    assert.notEqual(shape.batch, null);
    assert.match(statusText(shape, old), /batch \w+, run 100/);
    const next = session(repo, hub);
    addFlow(next, flow('b'));
    assert.equal(await runQueue(next, [2]), 0);
    assert.equal(queueOf(repo).batch.id, shape.batch.id, 'the first batch stays in `batch`');
    assert.equal(queueOf(repo).batch.runId, 100);
});

test('the older script, which cleans every leftover when `batch` is null, cannot reach a live further batch', async () => {
    const repo = makeRepo(BRANCHES);
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const first = session(repo, hub, { pid: DEAD_PID });
    const second = session(repo, hub);
    addFlow(first, flow('a'), { branch: 'one' });
    await runUntilKilled(first);
    addFlow(second, flow('b'), { branch: 'two' });
    await runUntilKilled(second);
    const queue = queueOf(repo);
    const [front, further] = [queue.batch, queue.extraBatches[0]];
    assert.equal(queue.leftovers.length, 1);
    assert.equal(queue.leftovers[0].id, front.id);
    assert.equal(queue.leftovers.some((one) => one.id === further.id), false, 'a further batch never writes into `leftovers`');
    assert.ok(existsSync(further.leftover.worktree));
    assert.equal(further.leftover.branch, `ios-queue/batch-${further.id}`);
    // the older script finishes its own batch: `batch` null, every item of `leftovers` removed
    const afterOld = openStore(repo.queueFile).update((one) => { one.batch = null; const cleaned = one.leftovers; one.leftovers = []; return cleaned; });
    assert.deepEqual(afterOld.map((one) => one.id), [front.id]);
    assert.ok(existsSync(further.leftover.worktree));
    assert.ok(remoteBranches(repo).includes(`ios-queue/batch-${further.id}`));
    assert.equal(queueOf(repo).extraBatches[0].leftover.worktree, further.leftover.worktree);
});

test('when the first batch ends the further one moves up into `batch`, so an older script still sees a batch at work', async () => {
    const repo = makeRepo(BRANCHES);
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const first = session(repo, hub, { pid: DEAD_PID });
    const second = session(repo, hub);
    addFlow(first, flow('a'), { branch: 'one' });
    await runUntilKilled(first);
    addFlow(second, flow('b'), { branch: 'two' });
    await runUntilKilled(second);
    const before = queueOf(repo);
    const third = session(repo, hub, { alive: deadAlive });
    assert.equal(await runQueue(third, [1]), 0);
    const after = queueOf(repo);
    assert.equal(after.batch.id, before.extraBatches[0].id);
    assert.deepEqual(after.extraBatches, []);
    assert.deepEqual(after.leftovers.map((one) => one.id), [after.batch.id]);
    assert.equal('leftover' in after.batch, false);
    assert.equal(entriesOf(repo).find((entry) => entry.id === 2).state, STATE.running);
    assert.ok(remoteBranches(repo).includes(`ios-queue/batch-${after.batch.id}`));
    assert.equal(remoteBranches(repo).includes(`ios-queue/batch-${before.batch.id}`), false);
});

test('a dead session\'s batch is taken over by the run that needs its entry, even with a place free', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const dead = session(repo, hub, { pid: DEAD_PID });
    addFlow(dead, flow('a'));
    await runUntilKilled(dead);
    const next = session(repo, hub, { alive: deadAlive });
    assert.equal(await runQueue(next, [1]), 0);
    assert.equal(hub.dispatches.length, 1);
    assert.equal(entriesOf(repo)[0].answer.runId, 100);
});

test('two batches whose dispatch printed no run address never adopt each other\'s run', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, (dispatch) => ({ noUrl: dispatch.id === 100 }));
    const first = session(repo, hub);
    const second = session(repo, hub);
    addFlow(first, flow('a'));
    addFlow(second, flow('b'));
    const done = [runQueue(first, [1]), runQueue(second, [2])];
    assert.deepEqual(await Promise.all(done), [0, 0]);
    const runs = entriesOf(repo).map((entry) => entry.answer.runId);
    assert.deepEqual(runs, [100, 101], 'one run each: the one with an address keeps its own, the other finds the one that is left');
});

test('two batches that both lack the run address adopt nothing: no entry is answered with a run that may be the other\'s', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    const first = session(repo, hub);
    const second = session(repo, hub);
    addFlow(first, flow('a'));
    addFlow(second, flow('b'));
    const settled = await Promise.allSettled([runQueue(first, [1]), runQueue(second, [2])]);
    assert.deepEqual(settled.map((one) => one.status), ['rejected', 'rejected']);
    assert.ok(settled.every((one) => /could not be started/.test(one.reason.message)));
    assert.deepEqual(entriesOf(repo).map((entry) => [entry.state, entry.answer]), [[STATE.waiting, null], [STATE.waiting, null]]);
    assert.deepEqual(batchesOf(queueOf(repo)), []);
});

test('a dead session\'s batch dispatched long ago, with no run id, does not stop a later batch from finding its run', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    const deps = session(repo, hub);
    deps.store.update((queue) => {
        queue.batch = { id: 'old', owner: null, device: '', flows: [], branches: [], ref: 'main', dispatchedAt: new Date(deps.now() - 3_600_000).toISOString(), runId: null };
    });
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(entriesOf(repo)[0].answer.runId, 100);
});

/** A queue holding another session's batch on main, dispatched `agoMs` ago with no run id yet; this session's dispatches print no run address. */
function besideRival(agoMs, { live = false, onList = () => {} } = {}) {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    const deps = session(repo, hub);
    const owner = live ? { pid: process.pid, token: 'other', beatAt: new Date(deps.now()).toISOString() } : null;
    deps.store.update((queue) => {
        queue.batch = { id: 'rival', owner, device: '', flows: [], branches: [], ref: 'main', dispatchedAt: new Date(deps.now() - agoMs).toISOString(), runId: null };
    });
    let looks = 0;
    deps.gh = (args) => {
        if (args[1] === 'list') onList(deps, looks += 1);
        return hub.gh(args);
    };
    addFlow(deps, flow('a'));
    return { repo, deps };
}

async function assertNothingAdopted({ repo, deps }) {
    await assert.rejects(runQueue(deps), /the run could not be started/);
    assert.deepEqual(entriesOf(repo).map((entry) => [entry.state, entry.answer]), [[STATE.waiting, null]]);
}

test('a batch dispatched seconds before with no run id, its session dead or live, stops the adoption of a run', async () => {
    await assertNothingAdopted(besideRival(30_000));
    await assertNothingAdopted(besideRival(30_000, { live: true }));
});

// `gh workflow run` may take 10 minutes, so the rival's run can be younger than this batch's dispatch.
test('a live batch dispatched minutes ago with no run id stops the adoption; a dead one, or one past the command limit, does not', async () => {
    await assertNothingAdopted(besideRival(5 * 60_000, { live: true }));
    for (const { repo, deps } of [besideRival(5 * 60_000), besideRival(20 * 60_000, { live: true })]) {
        assert.equal(await runQueue(deps), 0);
        assert.equal(entriesOf(repo)[0].answer.runId, 100);
    }
});

test('a batch that gave up or left the queue between two looks, with no run id, still stops the adoption', async () => {
    const gaveUp = (queue) => { queue.batch.dispatchedAt = null; };
    const left = (queue) => { queue.batch = queue.extraBatches.shift(); };
    for (const change of [gaveUp, left]) {
        await assertNothingAdopted(besideRival(30_000, { live: true, onList: (deps, look) => { if (look === 2) deps.store.update(change); } }));
    }
});

/** A dispatch with no printed address, whose looks at GitHub's list find the runs `looks[0]`, `looks[1]`, ...: `{ id: seconds after the dispatch }`. Answers the run id taken. */
async function runWithLooks(looks) {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    let look = 0;
    deps.gh = (args) => {
        if (args[1] !== 'list') return hub.gh(args);
        const dispatchedAt = Date.parse(batchesOf(queueOf(repo))[0].dispatchedAt);
        const listed = Object.entries(looks[Math.min(look, looks.length - 1)]).map(([id, seconds]) => ({ databaseId: Number(id), createdAt: new Date(dispatchedAt + seconds * 1000).toISOString() }));
        look += 1;
        for (const { databaseId } of listed) if (!hub.runs.has(databaseId)) hub.runs.set(databaseId, { ...hub.runs.get(100), looks: 0 });
        return JSON.stringify(listed);
    };
    assert.equal(await runQueue(deps), 0);
    return entriesOf(repo)[0].answer.runId;
}

test('an older run that no batch holds is not taken while the new run may not be listed yet; only when none shows up is the closest one', async () => {
    assert.equal(await runWithLooks([{ 50: -30 }, { 50: -30, 100: 2 }]), 100);
    assert.equal(await runWithLooks([{ 50: -50, 51: -5 }]), 51, 'GitHub\'s clock runs behind');
    assert.equal(await runWithLooks([{ 50: -30, 100: 2, 101: 4 }]), 100, 'the first one after the dispatch');
});

test('a run another batch already answered is never taken for a new batch\'s run', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, (dispatch) => ({ noUrl: dispatch.id === 101 }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    addFlow(deps, flow('b'));
    assert.equal(await runQueue(deps), 0);
    assert.deepEqual(entriesOf(repo).map((entry) => entry.answer.runId), [100, 101]);
});

test('a run whose batch was taken over while it slept stops and changes nothing', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const slept = session(repo, hub);
    addFlow(slept, flow('a'));
    slept.sleep = async () => { hub.clock.now += 24 * 3_600_000; await runQueue(session(repo, hub)); };
    await assert.rejects(runQueue(slept), /taken over by another run/);
    assert.equal(hub.dispatches.length, 1);
    assert.equal(entriesOf(repo)[0].answer.result, 'PASS');
});

test('Ctrl-C removes the throwaway branch at once and keeps the run for the next session', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'), { branch: 'one' });
    await runUntilKilled(deps);
    interrupt(deps);
    assert.deepEqual(remoteBranches(repo), ['main', 'one']);
    assert.equal(rawGit(['worktree', 'list', '--porcelain'], repo.primary).match(/^worktree /gm).length, 1);
    assert.equal(await runQueue(session(repo, hub)), 0);
    assert.equal(hub.dispatches.length, 1);
    assertNothingLeft(repo, ['one']);
});

// ---------------------------------------------------------------- status and the command line

test('status shows waiting, running and answered entries and the flows per run', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'));
    await runQueue(deps);
    addFlow(deps, flow('c'));
    assert.equal(await main(['status'], () => deps), 0);
    const text = deps.lines.at(-1);
    assert.match(text, /waiting \(1\)\n {2}#3 .*c\.yaml \(main\): waiting\nrunning \(0\)\nanswered \(2\)\n {2}#1 .*PASS \(31 s\).*runs\/100/);
    assert.match(text, /2\.00 over 1 run\(s\) \(1\.26 before the queue\)/);
    assert.deepEqual(flowsPerRun(entriesOf(repo), deps.now() + 8 * 24 * 3_600_000), { runs: 0, mean: 0 });
});

test('a wrong command line is refused before anything is read', async () => {
    const never = () => assert.fail('no command should run');
    for (const argv of [[], ['add'], ['run', 'x'], ['run', '--branch', 'x'], ['go'], ['add', flow('a'), flow('b')]]) await assert.rejects(main(argv, never), /usage:/);
});

// ---------------------------------------------------------------- Slice 750 part N1: leftovers of the review of Slice 728

const sessionWith = (repo, hub, wrap) => {
    const deps = session(repo, hub);
    const { git } = deps;
    deps.git = (args, cwd) => wrap(args, () => git(args, cwd));
    return deps;
};

test('a worktree that cannot be removed does not keep the throwaway branch on origin, and is removed with the force twice', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const removes = [];
    let held = true;
    const deps = sessionWith(repo, fakeGitHub(repo), (args, run) => {
        if (args[0] === 'worktree' && args[1] === 'remove') {
            removes.push(args);
            if (held) throw Object.assign(new Error('x'), { stderr: 'error: failed to delete: Permission denied' });
        }
        return run();
    });
    addFlow(deps, flow('a'), { branch: 'one' });
    assert.equal(await runQueue(deps), 0);
    assert.deepEqual(remoteBranches(repo), ['main', 'one']);
    assert.equal(queueOf(repo).leftovers.length, 1);
    assert.equal(queueOf(repo).leftovers[0].branch, null);
    assert.ok(removes.length > 0 && removes.every((args) => args.filter((arg) => arg === '--force').length === 2), 'a locked worktree needs --force twice');
    held = false;
    assert.equal(await runQueue(deps), 0);
    assertNothingLeft(repo, ['one']);
});

test('a flow whose header says one store flow per iOS run runs alone', () => {
    assert.equal(placeOf(flow('x'), '# iOS only. One store flow per iOS run, and one free book stays unsold.'), PLACE.own);
});

const gone404 = (hub, gone) => (args) => {
    if (args[1] === 'view' && gone.has(Number(args[2]))) throw Object.assign(new Error('gh failed'), { stderr: `HTTP 404: Not Found (https://api.github.com/repos/o/r/actions/runs/${args[2]})` });
    return hub.gh(args);
};

test('a dispatched batch whose run was deleted goes back to waiting and is run again', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const dead = session(repo, hub, { pid: DEAD_PID });
    addFlow(dead, flow('a'));
    await runUntilKilled(dead);
    const next = session(repo, hub, { alive: (pid) => pid !== DEAD_PID, gh: gone404(hub, new Set([100])) });
    assert.equal(await runQueue(next), 3);
    assert.equal(queueOf(repo).batch, null);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assert.match(entriesOf(repo)[0].note, /run 100 no longer exists/);
    assert.equal(await runQueue(next), 0);
    assert.equal(hub.dispatches.length, 2);
});

const flaky404 = (hub, times) => {
    let left = times;
    return (args) => {
        if (args[1] === 'view' && args.includes('--json') && left > 0) {
            left -= 1;
            throw Object.assign(new Error('gh failed'), { stderr: 'HTTP 404: Not Found' });
        }
        return hub.gh(args);
    };
};

test('a first HTTP 404 on a run just dispatched is read again, not given up (Slice 794)', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => RUNNING_THEN_DONE);
    const deps = session(repo, hub, { gh: flaky404(hub, 2) });
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
    assert.doesNotMatch(String(entriesOf(repo)[0].note ?? ''), /no longer exists/);
});

test('on main a dispatch with no printed run address is found by its start time, not by waiting for every main run', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ noUrl: true }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(hub.dispatches.length, 1);
    assert.equal(entriesOf(repo)[0].answer.runId, 100);
});

test('a finished run whose log never comes is given up after three runs: the entries wait again and the queue goes on', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ log: null }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    for (let round = 0; round < 2; round += 1) {
        await assert.rejects(runQueue(deps), /its log could not be read/);
        assert.equal(entriesOf(repo)[0].state, STATE.running);
    }
    assert.equal(await runQueue(deps), 3);
    assert.equal(queueOf(repo).batch, null);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assert.match(entriesOf(repo)[0].note, /could not be read in 3 runs/);
    assert.equal(hub.dispatches.length, 1);
});

test('a broken branch with more entries than one batch holds is merged once in a run, and all its entries wait', async () => {
    const files = { 'code.txt': 'branch' };
    for (let i = 0; i < MAX_FLOWS + 1; i += 1) files[flow(`n${i}`)] = 'x';
    const repo = makeRepo({ broken: files });
    commit(repo.primary, { 'code.txt': 'main moved' }, 'main moves');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const merges = [];
    const deps = sessionWith(repo, fakeGitHub(repo), (args, run) => {
        if (args[0] === 'merge' && args[1] === '--no-ff') merges.push(args);
        return run();
    });
    for (let i = 0; i < MAX_FLOWS + 1; i += 1) addFlow(deps, flow(`n${i}`), { branch: 'broken' });
    assert.equal(await runQueue(deps), 3);
    assert.equal(merges.length, 1);
    assert.ok(entriesOf(repo).every((one) => one.state === STATE.waiting && /conflicts/.test(one.note)));
    assertNothingLeft(repo, ['broken']);
});

test('run <id> returns when that entry has its answer, not when the whole queue is done', async () => {
    const repo = makeRepo();
    commit(repo.primary, { [flow('own')]: '# it needs its own run (a flow list of one).' }, 'own');
    rawGit(['push', 'origin', 'main'], repo.primary);
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('own'));
    const [first] = entriesOf(repo);
    assert.equal(await runQueue(deps, [first.id]), 0);
    assert.equal(hub.dispatches.length, 1);
    assert.deepEqual(entriesOf(repo).map((one) => one.state), [STATE.answered, STATE.waiting]);
});

test('a build that failed with the Outside cause step run blames no branch: the entries stay waiting', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const views = [{ conclusion: 'failure', jobs: [{ conclusion: 'failure', steps: [step('Build the simulator app'), step('Outside cause', 'success')] }] }];
    const deps = session(repo, fakeGitHub(repo, () => ({ log: '', views })));
    addFlow(deps, flow('a'), { branch: 'one' });
    assert.equal(await runQueue(deps), 3);
    assert.equal(entriesOf(repo)[0].state, STATE.waiting);
    assert.match(entriesOf(repo)[0].note, /Build the simulator app.* outside our code/);
});

test('a flow deleted from main is answered GONE also when its batch merges a branch', async () => {
    const repo = makeRepo({ one: { 'one.txt': '1' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'), { branch: 'one' });
    rawGit(['rm', '-q', flow('a')], repo.primary);
    rawGit(['commit', '-q', '-m', 'drop a'], repo.primary);
    rawGit(['push', 'origin', 'main'], repo.primary);
    assert.equal(await runQueue(deps), 1);
    assert.equal(entriesOf(repo)[0].answer?.result, 'GONE');
    assert.deepEqual(hub.dispatches.map(({ flows }) => flows), [[flow('b')]]);
});

test('a jobless view that already says attempt 4 is waited on until the attempt shows its jobs', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo, () => ({ views: [{ ...JOBLESS, attempt: 4 }, { ...IN_PROGRESS, attempt: 4 }, { attempt: 4 }] }));
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(entriesOf(repo)[0].answer.problem, null);
});

test('a later attempt that finished while the log was read is judged, not read as giving no answer', async () => {
    const repo = makeRepo();
    const noMac3 = { ...NO_MAC, attempt: 3 };
    const hub = fakeGitHub(repo, () => ({ log: null, views: [...Array.from({ length: 11 }, () => noMac3), { attempt: 4 }] }));
    let logCalls = 0;
    const deps = session(repo, hub, {
        gh: (args) => {
            if (args.includes('--log') && (logCalls += 1) > 3) hub.runs.get(100).log = passLine(flow('a'));
            return hub.gh(args);
        },
    });
    addFlow(deps, flow('a'));
    assert.equal(await runQueue(deps), 0);
    assert.equal(entriesOf(repo)[0].answer.result, 'PASS');
    assert.equal(hub.dispatches.length, 1);
});

// Slice 760 item 18: remove, run with ids starts only those ids, a plain run covers only the current branch, --all covers everything.
test('remove takes a waiting entry out, refuses a running one and an unknown id', () => {
    const repo = makeRepo();
    const deps = session(repo, fakeGitHub(repo));
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'));
    removeEntry(deps, 1);
    assert.deepEqual(entriesOf(repo).map((one) => one.id), [2]);
    deps.store.update((queue) => { queue.entries[0].state = STATE.running; });
    assert.throws(() => removeEntry(deps, 2), /running batch/);
    assert.throws(() => removeEntry(deps, 9), /no such entry in the queue: #9/);
});

test('run with an id starts only that id, never another waiting entry beside it', async () => {
    const repo = makeRepo();
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('b'));
    assert.equal(await main(['run', '2'], () => deps), 0);
    assert.deepEqual(hub.dispatches.map((one) => one.flows), [[flow('b')]]);
    assert.deepEqual(entriesOf(repo).map((one) => [one.id, one.state]), [[1, STATE.waiting], [2, STATE.answered]]);
});

test('a plain run covers the entries of the branch it is started on; --all covers every branch', async () => {
    const repo = makeRepo({ 'feat/x': { [flow('d')]: 'd' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('a'));
    addFlow(deps, flow('d'), { branch: 'feat/x' });
    assert.equal(await main(['run'], () => deps), 0);
    assert.deepEqual(entriesOf(repo).map((one) => [one.id, one.state]), [[1, STATE.answered], [2, STATE.waiting]]);
    assert.equal(await main(['run', '--all'], () => deps), 0);
    assert.deepEqual(entriesOf(repo).map((one) => one.state), [STATE.answered, STATE.answered]);
});

test('a plain run with nothing of its own branch lists what other branches wait for and exits 3, never 0', async () => {
    const repo = makeRepo({ 'feat/x': { [flow('d')]: 'd' } });
    const hub = fakeGitHub(repo);
    const deps = session(repo, hub);
    addFlow(deps, flow('d'), { branch: 'feat/x' });
    assert.equal(await main(['run'], () => deps), 3);
    assert.deepEqual(hub.dispatches, []);
    assert.deepEqual(entriesOf(repo).map((one) => one.state), [STATE.waiting]);
    const said = deps.lines.join('\n');
    assert.match(said, /#1 /);
    assert.match(said, /run <id>.*run --all/);
    assert.doesNotMatch(said, /nothing is waiting/);
});

test('a plain run on an empty queue says nothing is waiting and exits 0', async () => {
    const repo = makeRepo();
    const deps = session(repo, fakeGitHub(repo));
    assert.equal(await main(['run'], () => deps), 0);
    assert.match(deps.lines.join('\n'), /nothing is waiting/);
});

test('entriesOfBranch: main\'s code belongs to main, a named branch to itself, --all to everyone', () => {
    const list = [{ id: 1, branch: null }, { id: 2, branch: 'feat/x' }];
    assert.deepEqual(entriesOfBranch(list, 'main').map((one) => one.id), [1]);
    assert.deepEqual(entriesOfBranch(list, 'feat/x').map((one) => one.id), [2]);
    assert.deepEqual(entriesOfBranch(list, 'feat/x', true).map((one) => one.id), [1, 2]);
});

test('the arguments: remove needs one numeric id, --all takes no ids, a plain run on a detached HEAD is refused', async () => {
    const repo = makeRepo();
    const deps = session(repo, fakeGitHub(repo), { git: (args, cwd = repo.primary) => (args[0] === 'rev-parse' && args[1] === '--abbrev-ref' ? 'HEAD\n' : rawGit(args, cwd)) });
    await assert.rejects(main(['remove'], () => deps), /usage/);
    await assert.rejects(main(['remove', 'x'], () => deps), /usage/);
    await assert.rejects(main(['run', '--all', '1'], () => deps), /usage/);
    await assert.rejects(main(['run'], () => deps), /detached HEAD/);
});
