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
    const r = run(1200, 1000, 12000, 300);
    assert.equal(r.status, 0);
    assert.equal(r.stdout, '');
});

test('the retry fits exactly at the edge', () => {
    assert.equal(run(1200, 10500, 12000, 300).status, 0);
});

test('one second short: no retry, with the reason', () => {
    const r = run(1200, 10501, 12000, 300);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /no second try/);
    assert.match(r.stdout, /1199 s are left/);
});

test('time already over the limit reports 0 s left', () => {
    const r = run(2400, 13000, 12000, 300);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /only 0 s are left/);
});

test('bad arguments exit 2', () => {
    assert.equal(run(1, 2, 3).status, 2);
    assert.equal(run('x', 1, 2, 3).status, 2);
});

test('the workflow uses it, keeps flow 1 as the stop and keeps each try apart', () => {
    assert.match(WORKFLOW, /ios-sim-duo-retry-fits\.sh/);
    assert.match(WORKFLOW, /out-\$name-try\$try/);
    assert.match(WORKFLOW, /failed-\$name-try\$try\.png/);
    assert.match(WORKFLOW, /the flows after it need its shelf and are not run/);
});
