// Slice 699 part E: the self-tests of tools-selftests.yml run as several groups of .claude/test-map.json (one group passed test-map.mjs's 10-minute cap).
// Together the groups must run every step the single run did, in every shell of the matrix, and every rule that picks one of them picks them all.
// Slice 726 part A: the lines pick the pwsh groups only; the powershell groups run by name or on GitHub.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { matches as pathMatches, pick, trackedFiles } from './test-map.mjs';

const read = (path) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8').replace(/\r\n/g, '\n');
const list = JSON.parse(read('.claude/test-map.json'));
const workflow = read('.github/workflows/tools-selftests.yml');

const PREFIX = 'tools-selftests-';
const COMMAND = /^pwsh -NoProfile -File tools\/run-selftests-ci-form\.ps1 -Shell (pwsh|powershell) -Only (\S+)$/;
// The steps run-selftests-ci-form.ps1 cannot reproduce (Get-StepSkipReason). A new one must be added here on purpose: no group runs it.
const NOT_REPRODUCED = ['Install ffmpeg', 'Cloud .NET SDK hook self-tests','Dino content store self-tests', 'PowerShell lint (${{ matrix.shell }})'];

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

// Slice 708: a `.maestro/<folder>/...` line names only the groups whose scripts read that flow; the catch-all `.maestro/**` still names all.
const isNarrowFlowLine = (line) => line.path.startsWith('.maestro/') && line.path !== '.maestro/**';
// Slice 707 C1: the workflow and tools/test-targets.ps1 run only the self-tests that read them: the root ones, and the scanners (one reads the workflow, all read every script under tools/).
const ROOT_AND_SCAN_LINES = ['.github/workflows/tools-selftests.yml', 'tools/test-targets.ps1'];
const isRootAndScanLine = (line) => ROOT_AND_SCAN_LINES.includes(line.path);

const selfTestGroupsOf = (line) => (line.run ?? line.add ?? line.only ?? []).filter((g) => g.startsWith(PREFIX)).sort();
const namesOfShell = (shell) => groups.filter((g) => g.shell === shell).map((g) => g.name).sort();
// Slice 726 A2: the one line that names the powershell groups, so `check` finds each of them used. Its path is no file, so nothing ever picks them.
const namesPowershell = (line) => selfTestGroupsOf(line).some((g) => g.endsWith('-powershell'));
const pickingLines = list.rules.filter((line) => selfTestGroupsOf(line).length && !namesPowershell(line));

test('a line that picks a self-test group picks all of them, except the lines of single flows', () => {
    const picking = pickingLines.filter((line) => !isNarrowFlowLine(line) && !isRootAndScanLine(line));
    assert.ok(picking.some((line) => line.path === '.maestro/**'));
    for (const line of picking) assert.deepEqual(selfTestGroupsOf(line), namesOfShell('pwsh'), line.path);
});

test('Slice 726 A1: the three self-tests that read every script under tools/ are the whole scan group', () => {
    for (const shell of shells) {
        const scan = groups.find((g) => g.name === `${PREFIX}scan-${shell}`);
        assert.ok(scan, `no scan group for ${shell}`);
        const run = steps.filter((s) => !s.skipped && scan.onlys.some((only) => selects(only, s))).map((s) => s.run.match(/test-[\w-]+(?=\.ps1)/)?.[0]);
        assert.deepEqual(run.sort(), ['test-build-key', 'test-duplicate-functions', 'test-switch-param-assign']);
    }
});

test('Slice 726 A2: only one line names the powershell groups, all of them, and it matches no file', () => {
    const naming = list.rules.filter(namesPowershell);
    assert.equal(naming.length, 1, `lines naming a powershell self-test group: ${naming.map((line) => line.path).join(', ')}`);
    const [line] = naming;
    assert.equal(line.optional, true);
    assert.deepEqual([...line.run].sort(), namesOfShell('powershell'));
    const tracked = trackedFiles(fileURLToPath(new URL('../../', import.meta.url)));
    assert.ok(tracked.includes('.claude/test-map.json'));
    assert.deepEqual(tracked.filter((file) => pathMatches(line.path, file)), []);
});

test('Slice 726 A3: a pick of the pwsh groups still starts both shells on GitHub', () => {
    const wanted = workflow.match(/if grep -q '([^']+)' "\$picked_file"; then echo "tooling=true"/)?.[1];
    assert.ok(wanted, 'the scope job no longer greps the pick for a self-test group');
    assert.match(job, /^ {4}if: needs\.scope\.outputs\.tooling == 'true'$/m);
    assert.deepEqual([...shells].sort(), ['powershell', 'pwsh']);
    // The scope job greps this same text: `pick --json` prints the result with two spaces of indent.
    const json = (files) => JSON.stringify(pick(list, files), null, 2);
    assert.ok(json(['tools/phone/run-checks.ps1']).includes(wanted));
    assert.deepEqual(picked('tools/phone/run-checks.ps1'), namesOfShell('pwsh'));
    const tracked = trackedFiles(fileURLToPath(new URL('../../', import.meta.url)));
    for (const line of pickingLines) {
        const file = tracked.find((f) => pathMatches(line.path, f) && pick(list, [f]).groups.some((g) => g.lines.some((l) => l.path === line.path)));
        if (file) assert.ok(json([file]).includes(wanted), `${line.path}: ${file}`);
    }
});

// Slice 708: what each changed flow picks, as folders of the groups ('emulator-lint' stands for its pwsh group).
const EVERY_FLOW = ['emulator-build', 'emulator-lint', 'emulator-lintselftest', 'emulator-nobuild'];
const EVERY_FOLDER = ['desktop-vm', ...EVERY_FLOW, 'emulator-rest', 'phone', 'phonerun', 'root', 'scan'];
const picked = (file) => pick(list, [file]).groups.map((g) => g.group).filter((g) => g.startsWith(PREFIX)).sort();
const inPwsh = (folders) => folders.map((folder) => `${PREFIX}${folder}-pwsh`).sort();

for (const [file, folders] of [
    ['.maestro/dino/ios-release-stall-spans.yaml', [...EVERY_FLOW, 'emulator-rest']],
    ['.maestro/dino/needs-file/store-shot-phone.yaml', [...EVERY_FLOW, 'emulator-rest']],
    ['.maestro/dino/needs-file/themed-icon-s21.yaml', [...EVERY_FLOW, 'emulator-rest']],
    ['.maestro/dino/subscription.yaml', [...EVERY_FLOW, 'emulator-rest', 'phonerun']],
    ['.maestro/dino/helpers/ios-hook.yaml', [...EVERY_FLOW, 'phonerun']],
    ['.maestro/dino/helpers/fold-state.yaml', EVERY_FLOW],
    ['.maestro/rtst/first-run.yaml', [...EVERY_FLOW, 'phonerun']],
    ['.maestro/new-folder/a.yaml', EVERY_FOLDER],
    ['.maestro/dino/new-folder/a.yaml', EVERY_FOLDER],
]) {
    test(`a change of ${file} picks the self-test groups that read it`, () => {
        assert.deepEqual(picked(file), inPwsh(folders));
    });
}

test('Slice 707 C1: the workflow and test-targets.ps1 pick only the root and scan self-test groups', () => {
    const lines = list.rules.filter(isRootAndScanLine);
    assert.equal(lines.length, ROOT_AND_SCAN_LINES.length);
    for (const line of lines) assert.deepEqual(selfTestGroupsOf(line), inPwsh(['root', 'scan']), line.path);
});
