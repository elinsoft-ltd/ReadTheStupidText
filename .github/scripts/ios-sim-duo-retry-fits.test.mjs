// Slice 733 F2: a Duo flow's second try starts only when its limit fits in what is left of the step's limit.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const SCRIPT = fileURLToPath(new URL('./ios-sim-duo-retry-fits.sh', import.meta.url));
const WORKFLOW = readFileSync(fileURLToPath(new URL('../workflows/dinoreader-ios-sim.yml', import.meta.url)), 'utf8');
const run = (...args) => spawnSync('bash', [SCRIPT, ...args.map(String)], { encoding: 'utf8' });

// The outer Duo step's limit, as the workflow writes it: in minutes for GitHub and in seconds for the retry decision.
const STEP_MINUTES = Number(/timeout-minutes: \$\{\{ inputs\.duo_store_shots && \(inputs\.duo_display == 'inner' && \d+ \|\| (\d+)\)/.exec(WORKFLOW)?.[1]);
const STEP = Number(/DUO_STEP_LIMIT_SECONDS: \$\{\{ inputs\.duo_store_shots && '(\d+)'/.exec(WORKFLOW)?.[1]);
const RESERVE = 300;
// Flow 1 killed at its 2400 s limit, plus the kill, the hierarchy dump and the upload of its failure picture.
const HUNG_FLOW_1_USED = 2470;

test('the retry fits when the flow limit and the reserve are left', () => {
    const r = run(1200, 1000, STEP, RESERVE, 0);
    assert.equal(r.status, 0);
    assert.equal(r.stdout, '');
});

test('the retry fits exactly at the edge', () => {
    assert.equal(run(1200, STEP - 1500, STEP, RESERVE, 0).status, 0);
});

test('one second short: no retry, with the reason', () => {
    const r = run(1200, STEP - 1499, STEP, RESERVE, 0);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /no second try/);
    assert.match(r.stdout, /1199 s are free/);
});

test('time already over the limit reports 0 s free', () => {
    const r = run(2400, STEP + 1000, STEP, RESERVE, 0);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /only 0 s are free/);
});

test('the first tries of the flows after it are kept: review finding 1', () => {
    // Flow 6 of 7: one flow (the footage, 1200 s) still has to run its first try.
    assert.equal(run(1200, STEP - 2400, STEP, RESERVE, 1200).status, 1);
    assert.equal(run(1200, STEP - 2700, STEP, RESERVE, 1200).status, 0);
    const r = run(1200, STEP - 2699, STEP, RESERVE, 1200);
    assert.match(r.stdout, /1200 s kept for the first tries of the flows after it/);
});

test('flow 1 hung to its limit gets no second try with ten flows (Slice 750 A2), and every later flow keeps its first try', () => {
    assert.equal(run(2400, HUNG_FLOW_1_USED, STEP, RESERVE, 9 * 1200).status, 1);
    assert.ok(HUNG_FLOW_1_USED + 9 * 1200 + RESERVE <= STEP, `flows 2-10 keep their first tries in ${STEP} s`);
});

test('the worst case: every flow hanging to its limit never starves the last first try', () => {
    // Ten flows (Slice 750 A2). Flow 1 hangs; a second try starts only when it fits; flows 2-9 (1200 s each) each fail try 1 and, when it fits, try 2; the last flow must still start with its 1200 s.
    let used = HUNG_FLOW_1_USED;
    if (run(2400, used, STEP, RESERVE, 9 * 1200).status === 0) used += 2400;
    for (let i = 2; i <= 9; i++) {
        used += 1200;
        if (run(1200, used, STEP, RESERVE, (10 - i) * 1200).status === 0) used += 1200;
    }
    assert.ok(used + 1200 + RESERVE <= STEP, `the last flow still fits (used ${used} s)`);
});

test('the outer Duo step: DUO_STEP_LIMIT_SECONDS is 60 x timeout-minutes', () => {
    assert.ok(STEP_MINUTES > 0 && STEP > 0, 'both values are read from the workflow');
    assert.equal(60 * STEP_MINUTES, STEP);
});

test('a failed try that left no maestro folder does not end the step', () => {
    // The step runs under bash -e with pipefail: the line that looks for the failure picture, run as written.
    const line = WORKFLOW.split('\n').find((l) => l.trimStart().startsWith('failpng='));
    const script = ['out=no-such-folder', line.trim(), 'echo "reached [$failpng]"'].join('\n'); // newlines: the line ends in a comment
    const r = spawnSync('bash', ['-e', '-o', 'pipefail', '-c', script], { encoding: 'utf8' });
    assert.equal(r.status, 0, r.stderr);
    assert.match(r.stdout, /reached \[\]/);
});

test('bad arguments exit 2', () => {
    assert.equal(run(1, 2, 3, 4).status, 2);
    assert.equal(run('x', 1, 2, 3, 4).status, 2);
});

test('the workflow uses it, keeps flow 1 as the stop and keeps each try apart', () => {
    assert.match(WORKFLOW, /ios-sim-duo-retry-fits\.sh/);
    assert.match(WORKFLOW, /out-\$name-try\$try/);
    assert.match(WORKFLOW, /failed-\$name-try\$try\.png/);
    assert.match(WORKFLOW, /the flows after it need its shelf and are not run/);
});
