// Slice 728 B2: the "Start the simulator boot (background)" and "Boot an iPhone simulator" (wait) steps of dinoreader-ios-sim.yml,
// run for real in bash with stub node/bash boot scripts, and a check that the Duo and release_spans path keeps today's order.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { macJobSteps } from './setup-retry.test.mjs';

const text = readFileSync(fileURLToPath(new URL('../workflows/dinoreader-ios-sim.yml', import.meta.url)), 'utf8');
const steps = macJobSteps(text, 'simulator');
const GIT_BASH = 'C:/Program Files/Git/bin/bash.exe';
const BASH = process.platform === 'win32' && existsSync(GIT_BASH) ? GIT_BASH : 'bash';
const nameOf = (s) => s.match(/- name: (.*)/)?.[1];
const index = (pred) => steps.findIndex((s) => pred(nameOf(s) ?? '', s));

function runBlock(step) {
    const lines = step.split('\n');
    const at = lines.findIndex((l) => /^\s+run: \|\s*$/.test(l));
    assert.ok(at >= 0, 'step has a run block');
    return lines.slice(at + 1).map((l) => l.slice(10)).join('\n');
}

const startStep = steps[index((n) => n.startsWith('Start the simulator boot'))];
const waitStep = steps[index((n, s) => n === 'Boot an iPhone simulator' && /BG_BOOT == 'yes'/.test(s))];
const oldStep = steps[index((n, s) => n === 'Boot an iPhone simulator' && /BG_BOOT == 'no'/.test(s))];

// Runs start then wait in one temp dir. `boot` is the body of the stub ios-sim-boot.sh; retry.mjs is replaced by a stub that just runs its command after `--`.
function run(boot, { startOnly = false } = {}) {
    const root = mkdtempSync(join(tmpdir(), 'bgboot-'));
    const repo = join(root, 'repo');
    const scripts = join(repo, '.github', 'scripts');
    mkdirSync(scripts, { recursive: true });
    mkdirSync(join(root, 'tmp'));
    writeFileSync(join(scripts, 'retry.mjs'), `const i = process.argv.indexOf('--');
import { spawnSync } from 'node:child_process';
const r = spawnSync(process.argv[i + 1], process.argv.slice(i + 2), { stdio: 'inherit' });
if (process.env.GITHUB_STEP_SUMMARY) (await import('node:fs')).appendFileSync(process.env.GITHUB_STEP_SUMMARY, '- retry: stub line\\n');
process.exit(r.status ?? 1);
`);
    writeFileSync(join(scripts, 'ios-sim-boot.sh'), boot);
    const realEnv = join(root, 'GITHUB_ENV');
    const realSummary = join(root, 'GITHUB_STEP_SUMMARY');
    writeFileSync(realEnv, '');
    writeFileSync(realSummary, '');
    const env = { ...process.env, RUNNER_TEMP: join(root, 'tmp').replace(/\\/g, '/'), GITHUB_ENV: realEnv.replace(/\\/g, '/'), GITHUB_STEP_SUMMARY: realSummary.replace(/\\/g, '/') };
    const sh = (block) => spawnSync(BASH, ['-c', block], { cwd: repo, env, encoding: 'utf8' });
    const started = sh(runBlock(startStep));
    const waited = startOnly ? null : sh(runBlock(waitStep));
    return { started, waited, env: readFileSync(realEnv, 'utf8'), summary: readFileSync(realSummary, 'utf8') };
}

test('the start step ends at once and leaves the real env and summary alone', () => {
    const r = run('sleep 3\necho "SIM_UDID=X" >> "$GITHUB_ENV"\n', { startOnly: true });
    assert.equal(r.started.status, 0, r.started.stderr);
    assert.match(r.started.stdout, /started in the background/);
    assert.equal(r.env, '');
    assert.equal(r.summary, '');
});

test('a good boot: the wait prints the log and hands SIM_UDID and the summary lines to the real files', () => {
    const r = run('echo "booting now"\necho "SIM_UDID=ABC-123" >> "$GITHUB_ENV"\necho "udid=ABC-123"\n');
    assert.equal(r.started.status, 0, r.started.stderr);
    assert.equal(r.waited.status, 0, r.waited.stdout + r.waited.stderr);
    assert.match(r.waited.stdout, /booting now/);
    assert.match(r.waited.stdout, /load average after boot/);
    assert.match(r.env, /^SIM_UDID=ABC-123$/m);
    assert.match(r.summary, /retry: stub line/);
});

test('a failed boot fails the wait with its exit code and still hands over OUTSIDE_CAUSE', () => {
    const r = run('echo "no runtime"\necho "OUTSIDE_CAUSE=1" >> "$GITHUB_ENV"\nexit 7\n');
    assert.equal(r.waited.status, 1);
    assert.match(r.waited.stdout, /no runtime/);
    assert.match(r.waited.stdout, /exit 7/);
    assert.match(r.env, /^OUTSIDE_CAUSE=1$/m);
    assert.doesNotMatch(r.env, /SIM_UDID/);
});

test('a background process that died without an exit code is noticed', () => {
    const r = run('echo "about to die"\nkill -9 $PPID\nsleep 1\n');
    assert.equal(r.waited.status, 1, r.waited.stdout);
    assert.match(r.waited.stdout, /about to die|ended without an exit code/);
    assert.match(r.waited.stdout, /ended without an exit code|failed/);
});

test('Duo and release_spans keep the old boot step; normal runs wait for the background one', () => {
    assert.match(text, /BG_BOOT: \$\{\{ \(inputs\.duo_store_shots \|\| inputs\.release_spans\) && 'no' \|\| 'yes' \}\}/);
    const i = (pred) => steps.findIndex(pred);
    const start = i((s) => nameOf(s)?.startsWith('Start the simulator boot'));
    const xcode = i((s) => nameOf(s) === 'Select Xcode 27.2');
    const maestro = i((s) => nameOf(s) === 'Install Maestro');
    const java = i((s) => nameOf(s) === 'setup-java fallback or fail');
    const build = i((s) => nameOf(s) === 'Build the simulator app');
    const wait = steps.indexOf(waitStep);
    const old = steps.indexOf(oldStep);
    const install = i((s) => nameOf(s) === 'Install the app');
    assert.ok(xcode < start && start < build, 'the boot starts after Xcode is selected, before the build');
    assert.ok(java < maestro && maestro < wait, 'Maestro installs after Java and before the wait');
    assert.ok(build < wait && wait < install && old < install, 'the boot is waited for before the app is installed');
    assert.match(oldStep, /DUO" = "yes"/, 'the old step keeps the Duo prefs path');
    assert.match(oldStep, /SIM_SETTLE_SECONDS=20/);
    assert.match(waitStep, /timeout-minutes: 22/);
    assert.match(startStep, /--label "simulator boot" --tries 2 --limit 600/);
    assert.match(startStep, /SIM_SETTLE_SECONDS=20/);
    assert.match(startStep, /if: \$\{\{ env\.BG_BOOT == 'yes' \}\}/);
    assert.doesNotMatch(text, /Show the booted device type/);
});
