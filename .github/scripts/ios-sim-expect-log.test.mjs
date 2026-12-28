import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { chmodSync, mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { delimiter, dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 750 M1: the step "Check the expect-log markers" of dinoreader-ios-sim.yml, run under bash on Linux with a pretend `xcrun` (no Mac needed).
// The script is cut out of the workflow file, so the test always runs what the job runs.
const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
// The checkout may be CRLF (core.autocrlf on Windows); the patterns below match LF.
const workflow = readFileSync(join(root, '.github/workflows/dinoreader-ios-sim.yml'), 'utf8').replace(/\r\n/g, '\n');

function stepScript() {
    const start = workflow.indexOf('      - name: Check the expect-log markers');
    const runAt = workflow.indexOf('        run: |\n', start) + '        run: |\n'.length;
    const end = workflow.indexOf('\n      - name:', runAt);
    return workflow.slice(runAt, end).split('\n').map((line) => line.slice(10)).join('\n');
}

// logShow: what `log show` prints; rc: its exit code; hook: the text of Library/test-hook.log, or null.
function runStep({ flows, logShow = '', rc = 0, hook = null }) {
    const dir = mkdtempSync(join(tmpdir(), 'expect-log-'));
    try {
        // Forward slashes and the platform's PATH separator, so the test also runs under Git Bash on the PC (as ios-sim-steady.test.mjs does).
        const slashed = (p) => p.replace(/\\/g, '/');
        const bin = join(dir, 'bin');
        mkdirSync(bin);
        const data = slashed(join(dir, 'data'));
        mkdirSync(join(data, 'Library'), { recursive: true });
        if (hook !== null) writeFileSync(join(data, 'Library', 'test-hook.log'), hook);
        writeFileSync(join(dir, 'logshow.txt'), logShow);
        writeFileSync(join(bin, 'xcrun'), `#!/bin/bash
case "$*" in
  "simctl get_app_container "*) echo "${data}" ;;
  "simctl spawn "*) cat "${slashed(dir)}/logshow.txt"; exit ${rc} ;;
esac
`);
        chmodSync(join(bin, 'xcrun'), 0o755);
        const list = [];
        for (const [name, text] of Object.entries(flows)) {
            writeFileSync(join(dir, name), text);
            list.push(join(dir, name));
        }
        writeFileSync(join(dir, 'flows.txt'), list.join('\n') + '\n');
        writeFileSync(join(dir, 'summary.md'), '');
        writeFileSync(join(dir, 'step.sh'), stepScript());
        const run = spawnSync('bash', [join(dir, 'step.sh')], {
            encoding: 'utf8',
            env: { ...process.env, PATH: `${slashed(bin)}${delimiter}${process.env.PATH}`, RUNNER_TEMP: slashed(dir), SIM_UDID: 'U', PROCESS_NAME: 'Dino', BUNDLE_ID: 'b', GITHUB_STEP_SUMMARY: slashed(join(dir, 'summary.md')) },
        });
        return { code: run.status, out: run.stdout + run.stderr, summary: readFileSync(join(dir, 'summary.md'), 'utf8') };
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

const header = 'Filtering the log data using "process == \\"Dino\\""\nTimestamp               Ty Process[PID:TID]\n';
const flow = (expect, forbid) => [...expect.map((m) => `# expect-log: ${m}`), ...forbid.map((m) => `# expect-no-log: ${m}`), 'appId: x', '---'].join('\n') + '\n';

test('passes when the expected line is there and no forbidden line is', () => {
    const r = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['BAD thing']) }, logShow: `${header}t I Dino[1:2] HOOK ok\n` });
    assert.equal(r.code, 0, r.out);
    assert.match(r.summary, /forbidden found: 0/);
    assert.doesNotMatch(r.summary, /NOT checked/);
});

test('fails on a forbidden line, but only after the [Record] and [Shelf] dumps', () => {
    const r = runStep({
        flows: { 'a.yaml': flow(['HOOK ok'], ['BAD thing']) },
        logShow: `${header}t I Dino[1:2] HOOK ok\nt I Dino[1:2] BAD thing\n`,
        hook: '[Record] intro busy=no\n[Shelf] tabs=2\n',
    });
    assert.equal(r.code, 1, r.out);
    assert.match(r.out, /LOG MARKER FORBIDDEN BUT FOUND: BAD thing/);
    assert.match(r.out, /\[Record\] intro busy=no/);
    assert.match(r.out, /\[Shelf\] tabs=2/);
});

test('an unreadable log is not read as "forbidden found: 0"', () => {
    const r = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['BAD thing']) }, logShow: 'error: could not open\n', rc: 1 });
    assert.equal(r.code, 0, r.out);
    assert.match(r.out, /::warning::forbidden markers NOT checked: log show failed/);
    assert.match(r.summary, /NOT checked/);
});

test('an empty log, or one holding only error text and headers, is not checked either', () => {
    const empty = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['BAD thing']) }, logShow: '' });
    assert.match(empty.out, /NOT checked: the app log is empty/);
    const headers = runStep({ flows: { 'a.yaml': flow([], ['BAD thing']) }, logShow: header });
    assert.match(headers.out, /NOT checked: the app log is empty/);
});

test('the macOS "Skipping info and debug messages" header is not an app line', () => {
    const macHeader = `${header}Skipping info and debug messages, pass --info and/or --debug to include.\n`;
    const r = runStep({ flows: { 'a.yaml': flow([], ['BAD thing']) }, logShow: macHeader });
    assert.match(r.out, /NOT checked: the app log is empty/);
});

test('no expect-log line found in a non-empty log: forbidden markers not checked', () => {
    const r = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['BAD thing']) }, logShow: `${header}t I Dino[1:2] something else\n` });
    assert.match(r.out, /NOT checked: no expect-log line was found/);
    assert.match(r.summary, /NOT checked/);
});

test('a forbidden marker ending in = matches a value after it', () => {
    const r = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['passes=']) }, logShow: `${header}t I Dino[1:2] HOOK ok\nt I Dino[1:2] done passes=1280\n` });
    assert.equal(r.code, 1, r.out);
    assert.match(r.out, /FORBIDDEN BUT FOUND: passes=/);
});

test('a forbidden marker without = still ends at a word boundary', () => {
    const r = runStep({ flows: { 'a.yaml': flow(['HOOK ok'], ['BAD']) }, logShow: `${header}t I Dino[1:2] HOOK ok\nt I Dino[1:2] BADLY\n` });
    assert.equal(r.code, 0, r.out);
});

test('the skip uses the matcher: unclean exit is inside "unclean exit: session", counted, and warned', () => {
    const r = runStep({
        flows: {
            'close.yaml': flow(['HOOK ok'], ['CRASH_REPORT unclean exit']),
            'first.yaml': flow(['CRASH_REPORT unclean exit: session'], []),
        },
        logShow: `${header}t I Dino[1:2] HOOK ok\nt I Dino[1:2] CRASH_REPORT unclean exit: session\n`,
    });
    assert.equal(r.code, 0, r.out);
    assert.match(r.out, /::warning::forbidden marker also expected by a flow of the list, not judged for any flow: CRASH_REPORT unclean exit/);
    assert.match(r.summary, /forbidden skipped \(also expected by a flow of the list\): 1/);
});

test('a forbidden marker no flow expects is still judged next to a skipped one', () => {
    const r = runStep({
        flows: { 'a.yaml': flow(['CRASH_REPORT unclean exit: session'], ['CRASH_REPORT unclean exit', 'BAD thing']) },
        logShow: `${header}t I Dino[1:2] CRASH_REPORT unclean exit: session\nt I Dino[1:2] BAD thing\n`,
    });
    assert.equal(r.code, 1, r.out);
    assert.match(r.summary, /forbidden found: 1/);
    assert.match(r.summary, /skipped \(also expected by a flow of the list\): 1/);
});
