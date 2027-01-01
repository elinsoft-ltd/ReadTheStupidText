// Slice 733 F2: a Duo flow's second try starts only when its limit fits in what is left of the step's limit.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { join } from 'node:path';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';

const SCRIPT = fileURLToPath(new URL('./ios-sim-duo-retry-fits.sh', import.meta.url));
// The checkout may be CRLF (core.autocrlf on Windows); the patterns below match LF.
const WORKFLOW = readFileSync(fileURLToPath(new URL('../workflows/dinoreader-ios-sim.yml', import.meta.url)), 'utf8').replace(/\r\n/g, '\n');
// Plain `bash` on a Windows PC can be the WSL launcher (733f #8); Git Bash lives beside git.
const BASH = process.platform === 'win32' ? join(execFileSync('git', ['--exec-path'], { encoding: 'utf8' }).trim(), '../../../bin/bash.exe') : 'bash';
const run = (...args) => spawnSync(BASH, [SCRIPT, ...args.map(String)], { encoding: 'utf8' });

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

test('flow 1 hung to its limit still gets its second try, and every later flow keeps its first try', () => {
    assert.equal(run(2400, HUNG_FLOW_1_USED, STEP, RESERVE, 6 * 1200).status, 0);
    assert.ok(HUNG_FLOW_1_USED + 2400 + 6 * 1200 + RESERVE <= STEP, `a second try that takes all of its limit leaves ${STEP} s room for flows 2-7`);
});

test('the worst case: every flow hanging to its limit never starves the last first try', () => {
    // Flow 1 hangs, then its second try takes all of its 2400 s; flows 2-6 (1200 s each) each fail try 1 and, when it fits, try 2; the footage flow must still start with its 1200 s.
    let used = HUNG_FLOW_1_USED;
    if (run(2400, used, STEP, RESERVE, 6 * 1200).status === 0) used += 2400;
    for (let i = 2; i <= 6; i++) {
        used += 1200;
        if (run(1200, used, STEP, RESERVE, (7 - i) * 1200).status === 0) used += 1200;
    }
    assert.ok(used + 1200 + RESERVE <= STEP, `the footage flow still fits (used ${used} s)`);
});

test('the outer Duo step: DUO_STEP_LIMIT_SECONDS is 60 x timeout-minutes', () => {
    assert.ok(STEP_MINUTES > 0 && STEP > 0, 'both values are read from the workflow');
    assert.equal(60 * STEP_MINUTES, STEP);
});

test('a failed try that left no maestro folder does not end the step', () => {
    // The step runs under bash -e with pipefail: the line that looks for the failure picture, run as written.
    const line = WORKFLOW.split('\n').find((l) => l.trimStart().startsWith('failpng='));
    const script = ['out=no-such-folder', line.trim(), 'echo "reached [$failpng]"'].join('\n'); // newlines: the line ends in a comment
    const r = spawnSync(BASH, ['-e', '-o', 'pipefail', '-c', script], { encoding: 'utf8' });
    assert.equal(r.status, 0, r.stderr);
    assert.match(r.stdout, /reached \[\]/);
});

// Slice 750 A7: a lost simulator is replaced before the second try, and the replacement's time counts with the flow's limit.
const REPLACE = 1120;

test('replacement: the replacement and the flow limit both fit', () => {
    assert.equal(run(1200, STEP - 1200 - REPLACE - RESERVE, STEP, RESERVE, 0, REPLACE).status, 0);
});

test('replacement: one second short means no second try, and the message names the replacement', () => {
    const r = run(1200, STEP - 1200 - REPLACE - RESERVE + 1, STEP, RESERVE, 0, REPLACE);
    assert.equal(r.status, 1);
    assert.match(r.stdout, /no second try: the simulator is lost, so a replacement \(1120 s\)/);
});

test('replacement 0 or left out behaves as before', () => {
    assert.equal(run(1200, STEP - 1500, STEP, RESERVE, 0, 0).status, 0);
    assert.equal(run(1200, STEP - 1499, STEP, RESERVE, 0, 0).status, 1);
    assert.match(run(1200, STEP - 1499, STEP, RESERVE, 0, 0).stdout, /^no second try: the flow's limit is 1200 s/);
});

test('bad arguments exit 2', () => {
    assert.equal(run(1, 2, 3, 4, 5, 'x').status, 2);
    assert.equal(run(1, 2, 3, 4, 5, 6, 7).status, 2);
    assert.equal(run(1, 2, 3, 4).status, 2);
    assert.equal(run('x', 1, 2, 3, 4).status, 2);
});

test('the workflow uses it, keeps flow 1 as the stop and keeps each try apart', () => {
    assert.match(WORKFLOW, /ios-sim-duo-retry-fits\.sh/);
    assert.match(WORKFLOW, /out-\$name-try\$try/);
    assert.match(WORKFLOW, /failed-\$name-try\$try\.png/);
    assert.match(WORKFLOW, /the flows after it need its shelf and are not run/);
});

// Slice 750 part O (Slice 733 part F leftovers).
const SHOTS = readFileSync(fileURLToPath(new URL('./ios-sim-store-shots.sh', import.meta.url)), 'utf8').replace(/\r/g, '');
const FIT_CALL = WORKFLOW.split('\n').find((l) => l.includes('bash .github/scripts/ios-sim-duo-retry-fits.sh'));

test('the fit call passes five or six arguments: the later first tries (DUO_RETRY_KEEP less flow_index, times the flow limit) and the replacement', () => {
    assert.match(FIT_CALL, /"\$limit" "\$\(\(SECONDS - DUO_STEP_START\)\)" "\$DUO_STEP_LIMIT_SECONDS" 300 "\$\(\( \(DUO_RETRY_KEEP > flow_index \? DUO_RETRY_KEEP - flow_index : 0\) \* 1200 \)\)" "\$replace_s"/);
    assert.match(WORKFLOW, /flow_index=\$\(\(flow_index \+ 1\)\)/);
});

test('DUO_RETRY_KEEP and the 1200 s are the flow glob and the flow limit: 733f #7', () => {
    const loop = WORKFLOW.match(/for f in (.*); do\n\s+flow_index=\$\(\(flow_index \+ 1\)\)/)[1];
    const recordSets = loop.match(/\{([a-z,]+)\}/)[1].split(',').length;
    const numbered = Number(loop.match(/duo-\[1-(\d)\]/)[1]);
    const footage = (loop.match(/store-shot-ios-duo-video-1-reading\.yaml/g) ?? []).length;
    const keep = Number(WORKFLOW.match(/DUO_RETRY_KEEP=(\d+)/)[1]);
    assert.equal(keep, numbered + footage, 'the first flows keep room; the record-language flows come last');
    assert.ok(recordSets > 0);
    assert.match(WORKFLOW, /limit=1200\n/, 'the default flow limit the fit call multiplies by');
});

test('the step start counts the step setup: DUO_STEP_START is 0, as bash SECONDS counts from the step shell start (733f #3)', () => {
    assert.match(WORKFLOW, /DUO_STEP_START=0 /);
    assert.doesNotMatch(WORKFLOW, /DUO_STEP_START="\$SECONDS"/);
});

test('a failed upload does not fail the try (the flow is not run again) but does fail the step (733f #2)', () => {
    const upload = WORKFLOW.split('\n').find((l) => l.includes('could not upload $(basename "$1")'));
    assert.match(upload, /UPLOAD_FAILED=1/);
    assert.doesNotMatch(upload, /TRY_RC=1/);
    assert.match(WORKFLOW, /\[ "\$UPLOAD_FAILED" = "0" \] \|\| rc=1\n\s+echo "flow exit code/);
});

test('the footage video is uploaded only inside the branch that found its commands.json (733f #6)', () => {
    const block = WORKFLOW.slice(WORKFLOW.indexOf('cmds="$(find "$out" -name \'commands*.json\''));
    const videoUpload = block.indexOf('duo_upload "$vtarget"');
    assert.ok(videoUpload > 0);
    assert.ok(block.indexOf('if [ -n "$cmds" ]; then') < videoUpload);
    assert.ok(videoUpload < block.indexOf('else'));
    const before = WORKFLOW.slice(0, WORKFLOW.indexOf('cmds="$(find'));
    assert.ok(!before.slice(before.indexOf('DUO footage')).includes('duo_upload "$vtarget"'));
});

function shotsFn(name) {
    return new RegExp(`^${name}\\(\\) \\{\\n[\\s\\S]*?^\\}$`, 'm').exec(SHOTS)[0];
}

test('shot 1 (the full-shelf fill) failing stops the rest of the device with one error line; another unit or index does not (733f #5)', () => {
    const dir = mkdtempSync(join(tmpdir(), 'first-shot-'));
    try {
        writeFileSync(join(dir, 'fill.yaml'), '- openLink: dino-test://full-shelf\n');
        writeFileSync(join(dir, 'plain.yaml'), '- tapOn: x\n');
        const call = (unit, index) => spawnSync(BASH, ['-c', `${shotsFn('stop_when_first_shot_failed')}\nSHELF_PREP_FAILED=no\nstop_when_first_shot_failed iphone '${dir.replace(/\\/g, '/')}/${unit}' ${index}\necho "flag=$SHELF_PREP_FAILED"`], { encoding: 'utf8' }).stdout;
        assert.match(call('fill.yaml', 1), /::error::iphone: fill \(the shot that fills the shelf\) failed or was not run[^\n]*\nflag=yes/);
        assert.equal(call('fill.yaml', 2), 'flag=no\n');
        assert.equal(call('plain.yaml', 1), 'flag=no\n');
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
});

test('a device where every attempted shot and clip failed ends with one error line (733f #4)', () => {
    assert.match(SHOTS, /\[ "\$got" -eq 0 \] && \[ "\$vgot" -eq 0 \][\s\S]{0,120}every attempted shot and clip failed/);
    assert.match(SHOTS, /run_units[\s\S]*stop_when_first_shot_failed "\$label" "\$unit" "\$index"/);
});
