// Slice 733 F2: a Duo flow's second try starts only when its limit fits in what is left of the step's limit.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const SCRIPT = fileURLToPath(new URL('./ios-sim-duo-retry-fits.sh', import.meta.url));
const WORKFLOW = readFileSync(fileURLToPath(new URL('../workflows/dinoreader-ios-sim.yml', import.meta.url)), 'utf8');
const run = (...args) => spawnSync('bash', [SCRIPT, ...args.map(String)], { encoding: 'utf8' });

test('the retry fits when the flow limit and the reserve are left', () => {
    const r = run(1200, 1000, 12000, 300, 0);
    assert.equal(r.status, 0);
    assert.equal(r.stdout, '');
});

test('the retry fits exactly at the edge', () => {
    assert.equal(run(1200, 10500, 12000, 300, 0).status, 0);
});

test('one second short: no retry, with the reason', () => {
    const r = run(1200, 10501, 12000, 300, 0);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /no second try/);
    assert.match(r.stdout, /1199 s are free/);
});

test('time already over the limit reports 0 s free', () => {
    const r = run(2400, 13000, 12000, 300, 0);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /only 0 s are free/);
});

test('the first tries of the flows after it are kept: review finding 1', () => {
    // Flow 6 of 7 failing at 9600 s: one flow (the footage, 1200 s) still has to run its first try.
    assert.equal(run(1200, 9600, 12000, 300, 1200).status, 1);
    assert.equal(run(1200, 9300, 12000, 300, 1200).status, 0);
    const r = run(1200, 9601, 12000, 300, 1200);
    assert.match(r.stdout, /1200 s kept for the first tries of the flows after it/);
});

test('the worst case: every flow hanging to its limit never starves the last first try', () => {
    // Flow 1 (2400 s) fails twice, then flows 2-6 (1200 s each) each fail try 1 and, when it fits, try 2; the footage flow must still start with its 1200 s.
    const STEP = 12000, RESERVE = 300;
    let used = 2400; // flow 1 try 1
    if (run(2400, used, STEP, RESERVE, 6 * 1200).status === 0) used += 2400;
    for (let i = 2; i <= 6; i++) {
        used += 1200;
        if (run(1200, used, STEP, RESERVE, (7 - i) * 1200).status === 0) used += 1200;
    }
    assert.ok(used + 1200 + RESERVE <= STEP, `the footage flow still fits (used ${used} s)`);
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
