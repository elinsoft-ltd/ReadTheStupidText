import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, existsSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs, retry, retryLine, runOnce, serviceIsDown, OUTSIDE_CAUSE_LINE } from './retry.mjs';

const noSleep = () => Promise.resolve();
function harness(results, extra = {}) {
    const calls = [], lines = [], marks = [], waits = [];
    const run = async (command) => { calls.push(command); return results.shift(); };
    return { calls, lines, marks, waits, deps: { run, sleep: async (s) => { waits.push(s); }, summary: (l) => lines.push(l), mark: () => marks.push(1), log: () => {}, ...extra } };
}
const base = { tries: 3, wait: 10, limit: 5, label: 'x', cause: 'timeout', fallback: '', command: ['cmd'] };

test('parseArgs reads options and the command after --', () => {
    const o = parseArgs(['--tries', '5', '--limit', '60', '--cause', 'download', '--', 'gh', 'release', 'upload']);
    assert.equal(o.tries, 5); assert.equal(o.limit, 60); assert.equal(o.cause, 'download'); assert.equal(o.wait, 20);
    assert.deepEqual(o.command, ['gh', 'release', 'upload']);
});
test('parseArgs refuses a missing command, a bad option and a bad cause', () => {
    assert.throws(() => parseArgs(['--tries', '3']));
    assert.throws(() => parseArgs(['--nope', '1', '--', 'x']));
    assert.throws(() => parseArgs(['--tries', 'abc', '--', 'x']));
    assert.throws(() => parseArgs(['--cause', 'guess', '--', 'x']));
    assert.equal(parseArgs(['--cause', 'none', '--', 'x']).cause, 'none');
    assert.throws(() => parseArgs(['--tries', '0', '--', 'x']));
});
test('a first-try success runs once and writes nothing', async () => {
    const h = harness([{ code: 0 }]);
    assert.equal(await retry(base, h.deps), 0);
    assert.equal(h.calls.length, 1); assert.equal(h.lines.length, 0); assert.equal(h.marks.length, 0);
});
test('a success on try 3 writes one line per retry and waits n times the wait', async () => {
    const h = harness([{ code: 1 }, { code: 1 }, { code: 0 }]);
    assert.equal(await retry(base, h.deps), 0);
    assert.equal(h.calls.length, 3); assert.equal(h.lines.length, 2); assert.deepEqual(h.waits, [10, 20]);
    assert.equal(h.lines[0], retryLine('x', 1, 3, 'failed (exit 1)', 10)); assert.equal(h.marks.length, 0);
});
test('a plain failure with cause timeout writes no marker and returns the last exit code', async () => {
    const h = harness([{ code: 1 }, { code: 1 }, { code: 7 }]);
    assert.equal(await retry(base, h.deps), 7);
    assert.equal(h.marks.length, 0);
});
test('a try that hit its limit writes the marker after the last failure', async () => {
    const h = harness([{ code: 124, timedOut: true }, { code: 1 }, { code: 1 }]);
    assert.equal(await retry(base, h.deps), 1);
    assert.equal(h.marks.length, 1); assert.match(h.lines[0], /hit its 5 s limit/);
});
test('cause download always marks', async () => {
    const h = harness([{ code: 1 }, { code: 1 }, { code: 1 }]);
    await retry({ ...base, cause: 'download' }, h.deps);
    assert.equal(h.marks.length, 1);
});
test('cause service marks only when the service is down', async () => {
    const down = harness([{ code: 1 }, { code: 1 }, { code: 1 }], { probe: async () => 503 });
    await retry({ ...base, cause: 'service:https://x' }, down.deps);
    assert.equal(down.marks.length, 1);
    const up = harness([{ code: 1 }, { code: 1 }, { code: 1 }], { probe: async () => 404 });
    await retry({ ...base, cause: 'service:https://x' }, up.deps);
    assert.equal(up.marks.length, 0);
});
test('serviceIsDown: no answer, 5xx and 403 only', () => {
    assert.ok(serviceIsDown(null)); assert.ok(serviceIsDown(500)); assert.ok(serviceIsDown(403));
    assert.ok(!serviceIsDown(200)); assert.ok(!serviceIsDown(404)); assert.ok(!serviceIsDown(401));
});
test('the second source runs after the last failed try, and its success ends the run', async () => {
    const h = harness([{ code: 1 }, { code: 1 }, { code: 1 }, { code: 0 }]);
    assert.equal(await retry({ ...base, fallback: 'echo second' }, h.deps), 0);
    assert.deepEqual(h.calls[3], ['bash', '-c', 'echo second']); assert.equal(h.marks.length, 0);
});
test('a failed second source still marks when the cause says so', async () => {
    const h = harness([{ code: 1 }, { code: 1 }, { code: 1 }, { code: 1 }]);
    assert.equal(await retry({ ...base, cause: 'download', fallback: 'false' }, h.deps), 1);
    assert.equal(h.marks.length, 1);
});
test('tries 1 never waits', async () => {
    const h = harness([{ code: 3 }]);
    assert.equal(await retry({ ...base, tries: 1 }, h.deps), 3);
    assert.deepEqual(h.waits, []);
});
test('runOnce: exit codes pass through', async () => {
    assert.equal((await runOnce([process.execPath, '-e', 'process.exit(0)'], 0)).code, 0);
    assert.equal((await runOnce([process.execPath, '-e', 'process.exit(4)'], 0)).code, 4);
    assert.equal((await runOnce(['/no/such/command'], 0)).code, 127);
});
test('runOnce: the limit kills the whole process group, a grandchild too', { skip: process.platform === 'win32' }, async () => {
    const dir = mkdtempSync(join(tmpdir(), 'retry-'));
    const mark = join(dir, 'late');
    const child = `setTimeout(()=>require('fs').writeFileSync(${JSON.stringify(mark)},'x'),1500)`;
    const parent = `require('child_process').spawn(process.execPath,['-e',${JSON.stringify(child)}],{stdio:'inherit'});setTimeout(()=>{},10000)`;
    const result = await runOnce([process.execPath, '-e', parent], 0.4);
    assert.equal(result.code, 124); assert.ok(result.timedOut);
    await new Promise((r) => setTimeout(r, 2000));
    assert.ok(!existsSync(mark), 'the grandchild must have been killed');
});
test('the marker line is the one the workflows read', () => {
    assert.equal(OUTSIDE_CAUSE_LINE, 'OUTSIDE_CAUSE=1');
});

test('cause none never marks, not even after a time limit, a download or a down service', async () => {
    const h = harness([{ code: 124, timedOut: true }, { code: 1 }, { code: 1 }], { probe: async () => 503 });
    assert.equal(await retry({ ...base, cause: 'none' }, h.deps), 1);
    assert.equal(h.marks.length, 0);
});
test('the last failure prints one ::error:: line with the label and the number of tries', async () => {
    const logged = [];
    const h = harness([{ code: 1 }, { code: 1 }, { code: 1 }], { log: (l) => logged.push(l) });
    await retry({ ...base, label: 'shot upload' }, h.deps);
    assert.ok(logged.includes('::error::shot upload failed after 3 tries'), logged.join('\n'));
    const ok = [];
    await retry(base, harness([{ code: 0 }], { log: (l) => ok.push(l) }).deps);
    assert.equal(ok.some((l) => l.startsWith('::error::')), false);
});
test('each try gets RETRY_ATTEMPT, the second source tries + 1', async () => {
    const envs = [];
    const h = harness([{ code: 1 }, { code: 1 }, { code: 1 }, { code: 0 }], { run: async (c, l, env) => { envs.push(env.RETRY_ATTEMPT); return h.results.shift(); } });
    h.results = [{ code: 1 }, { code: 1 }, { code: 1 }, { code: 0 }];
    assert.equal(await retry({ ...base, fallback: 'true' }, h.deps), 0);
    assert.deepEqual(envs, ['1', '2', '3', '4']);
});
test('runOnce passes its extra environment to the command', async () => {
    const result = await runOnce([process.execPath, '-e', 'process.exit(process.env.RETRY_ATTEMPT === "2" ? 0 : 9)'], 0, { RETRY_ATTEMPT: '2' });
    assert.equal(result.code, 0);
});

const WORKFLOWS = ['dinoreader-ios', 'dinoreader-ios-sim', 'store-screenshots'].map((name) => [name, readFileSync(new URL(`../workflows/${name}.yml`, import.meta.url), 'utf8')]);
for (const [name, text] of WORKFLOWS) {
    test(`${name}.yml: the Outside cause step is the last step of the job, after every step that can call the helper`, () => {
        const steps = [...text.matchAll(/^      - name: (.+)$/gm)];
        assert.equal(steps.at(-1)[1], 'Outside cause');
        const body = text.slice(steps.at(-1).index);
        assert.match(body, /if: \$\{\{ failure\(\) && env\.OUTSIDE_CAUSE == '1' \}\}/);
        assert.equal((text.match(/name: Outside cause/g) ?? []).length, 1);
    });
    test(`${name}.yml: a best-effort helper call (|| true, || { ... exit 0 } or a warning only) never writes the marker`, () => {
        for (const line of text.split('\n').filter((l) => l.includes('retry.mjs --label'))) {
            const bestEffort = /\|\| true\s*$/.test(line) || /\|\| \{[^}]*(exit 0|rc=1)/.test(line);
            if (bestEffort) assert.match(line, /--cause none/, line.trim().slice(0, 100));
        }
    });
}

test('a best-effort call (cause none) leaves a warning, not an error annotation, after its last try', async () => {
    const logged = [];
    await retry({ ...base, cause: 'none', label: 'shots upload' }, harness([{ code: 1 }, { code: 1 }, { code: 1 }], { log: (l) => logged.push(l) }).deps);
    assert.ok(logged.includes('::warning::shots upload failed after 3 tries'), logged.join('\n'));
    assert.equal(logged.some((l) => l.startsWith('::error::')), false);
});

const HERE = dirname(fileURLToPath(import.meta.url));

test('a cancelled job stops the child group too: SIGTERM to the helper reaches the command and its grandchild, and no try follows', { skip: process.platform === 'win32' }, async () => {
    const dir = mkdtempSync(join(tmpdir(), 'retry-signal-'));
    const pids = join(dir, 'pids');
    const child = join(dir, 'child.mjs');
    writeFileSync(child, `import { spawn } from 'node:child_process';
import { appendFileSync } from 'node:fs';
const grand = spawn(process.execPath, ['-e', 'setInterval(() => {}, 1000)'], { stdio: 'ignore' });
appendFileSync(${JSON.stringify(pids)}, process.pid + ' ' + grand.pid + '\\n');
setInterval(() => {}, 1000);
`);
    const helper = spawn(process.execPath, [join(HERE, 'retry.mjs'), '--tries', '3', '--wait', '1', '--cause', 'none', '--', process.execPath, child], { stdio: 'ignore' });
    const exited = new Promise((resolve) => helper.on('close', (code, signal) => resolve({ code, signal })));
    for (let i = 0; i < 100 && !existsSync(pids); i += 1) await new Promise((r) => setTimeout(r, 100));
    assert.ok(existsSync(pids), 'the command did not start');
    await new Promise((r) => setTimeout(r, 300));
    helper.kill('SIGTERM');
    const { code } = await exited;
    assert.equal(code, 143);
    const lines = readFileSync(pids, 'utf8').trim().split('\n');
    assert.equal(lines.length, 1, 'a cancelled job must not start another try');
    for (const pid of lines[0].split(' ').map(Number)) {
        let alive = true;
        for (let i = 0; i < 30 && alive; i += 1) {
            try { process.kill(pid, 0); await new Promise((r) => setTimeout(r, 100)); } catch { alive = false; }
        }
        assert.equal(alive, false, `process ${pid} is still running`);
    }
});

test('the Duo shot upload in dinoreader-ios-sim.yml fails its try, so it names the service and is not best-effort', () => {
    const workflow = readFileSync(join(HERE, '..', 'workflows', 'dinoreader-ios-sim.yml'), 'utf8');
    const line = workflow.split('\n').find((l) => l.includes('--label "shot upload"'));
    assert.ok(line, 'the shot upload call is gone');
    assert.match(line, /--cause service:https:\/\/api\.github\.com\//);
    assert.doesNotMatch(line, /--cause none/);
});
