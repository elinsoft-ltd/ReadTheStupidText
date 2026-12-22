// Slice 699 part E: the self-tests of tools-selftests.yml run as several groups of .claude/test-map.json (one group passed test-map.mjs's 10-minute cap).
// Together the groups must run every step the single run did, in every shell of the matrix, and every rule that picks one of them picks them all.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

const read = (path) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8').replace(/\r\n/g, '\n');
const list = JSON.parse(read('.claude/test-map.json'));
const workflow = read('.github/workflows/tools-selftests.yml');

const PREFIX = 'tools-selftests-';
const COMMAND = /^pwsh -NoProfile -File tools\/run-selftests-ci-form\.ps1 -Shell (pwsh|powershell) -Only (\S+)$/;
// The steps run-selftests-ci-form.ps1 cannot reproduce (Get-StepSkipReason). A new one must be added here on purpose: no group runs it.
const NOT_REPRODUCED = ['Cloud .NET SDK hook self-tests', 'Dino content store self-tests', 'PowerShell lint (${{ matrix.shell }})'];

const job = workflow.slice(workflow.indexOf('\n  selftests:\n'));
const shells = job.match(/shell: \[([^\]]+)\]/)[1].split(',').map((s) => s.trim());
const steps = job
    .split(/^ {6}- /m)
    .slice(1)
    .map((text) => ({
        name: text.match(/^name: (.*)$/m)?.[1] ?? '',
        run: text.match(/^(?: {8})?run: (.*)$/m)?.[1],
        skipped: /^ {8}(if|env|shell|working-directory):/m.test(text) || /^(?: {8})?run: [|>]/m.test(text),
    }))
    .filter((step) => step.run !== undefined);

// A group's command is one run of the script, or several joined with && (all in one shell).
const groups = Object.entries(list.groups)
    .filter(([name]) => name.startsWith(PREFIX))
    .map(([name, def]) => {
        const runs = def.command.split(' && ').map((part) => part.match(COMMAND));
        assert.ok(runs.every(Boolean), `${name}: every part of the command must be run-selftests-ci-form.ps1 with -Shell and -Only`);
        assert.equal(new Set(runs.map((run) => run[1])).size, 1, `${name}: one shell per group`);
        return { name, shell: runs[0][1], onlys: runs.map((run) => run[2]) };
    });
// The same substring rule as the script's -Only (command or step name).
const selects = (only, step) => step.run.includes(only) || step.name.includes(only);
const matches = (group, step) => group.onlys.some((only) => selects(only, step));

test('every self-test step runs in exactly one group for each shell of the workflow', () => {
    const wrong = [];
    for (const step of steps.filter((s) => !s.skipped)) {
        for (const shell of shells) {
            // One entry per run of the script that selects the step, so a step picked twice inside one chain shows too.
            const covering = groups.filter((g) => g.shell === shell).flatMap((g) => g.onlys.filter((only) => selects(only, step)).map(() => g.name));
            if (covering.length !== 1) wrong.push(`${step.run} [${shell}]: ${covering.join(', ') || 'no group'}`);
        }
    }
    assert.deepEqual(wrong, []);
});

test('every run of the script in a group selects at least one step', () => {
    // The script exits 2 when nothing matches.
    const empty = groups.flatMap((g) => g.onlys.filter((only) => !steps.some((s) => !s.skipped && selects(only, s))).map((only) => `${g.name}: ${only}`));
    assert.deepEqual(empty, []);
});

test('only the known steps are left out of the local run', () => {
    assert.deepEqual(steps.filter((s) => s.skipped).map((s) => s.name), NOT_REPRODUCED);
});

test('a line that picks a self-test group picks all of them', () => {
    const all = groups.map((g) => g.name).sort();
    const picking = list.rules.filter((line) => (line.run ?? line.add ?? line.only ?? []).some((g) => g.startsWith(PREFIX)));
    assert.ok(picking.length > 0);
    for (const line of picking) {
        const picked = (line.run ?? line.add ?? line.only).filter((g) => g.startsWith(PREFIX)).sort();
        assert.deepEqual(picked, all, line.path);
    }
});
