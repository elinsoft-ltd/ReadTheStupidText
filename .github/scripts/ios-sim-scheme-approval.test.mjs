import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 760 items 1 and 3: every simulator run, also a replacement one, gets the URL-scheme approval; the cold start has bounded simctl calls.
const here = dirname(fileURLToPath(import.meta.url));
const read = (name) => readFileSync(join(here, name), 'utf8').replace(/\r\n/g, '\n');
const workflow = read('../workflows/dinoreader-ios-sim.yml');

test('the plain boot step writes the scheme approval, without Reduce Motion', () => {
    assert.match(workflow, /STORE_PREFS_SCHEME_ONLY=1 SIM_BEFORE_BOOT_SCRIPT=/);
});

test('the prefs script stops after the scheme approval when asked', () => {
    const prefs = read('ios-sim-store-prefs.sh');
    assert.ok(prefs.indexOf('STORE_PREFS_SCHEME_ONLY') < prefs.indexOf('ReduceMotionEnabled integer 1'));
});

test('a replacement simulator is booted with the scheme approval unless the caller chose a boot script', () => {
    const replace = read('ios-sim-replace.sh');
    assert.match(replace, /use_scheme_approval "\$app"\n/);
    assert.match(replace, /\[ -z "\$\{SIM_BEFORE_BOOT_SCRIPT:-\}" \] \|\| return 0/);
});

test('the cold start bounds the launch and the launchctl call', () => {
    const step = workflow.split('name: Cold-start the app without Maestro')[1].split('- name:')[0];
    assert.match(step, /retry\.mjs --label "cold-start launch"/);
    assert.match(step, /retry\.mjs --label "cold-start launchctl list"/);
});

// Slice 840 part E: the dinoreader:// scheme is approved like dino-test://, and the driver warm-up reads the running app once.
test('both URL schemes are approved in the prefs script, before the scheme-only exit', () => {
    const prefs = read('ios-sim-store-prefs.sh');
    assert.match(prefs, /CoreSimulatorBridge-->dino-test"/);
    assert.match(prefs, /CoreSimulatorBridge-->dinoreader"/);
    assert.ok(prefs.indexOf('"$SCHEME_KEY_APP" string') < prefs.indexOf('STORE_PREFS_SCHEME_ONLY:-}" = "1"'));
    assert.match(prefs, /dinoreader URL scheme approval did not take/);
});

test('the plain warm-up step passes the bundle id, the Duo inner path does not', () => {
    const step = workflow.split('name: Warm the Maestro driver')[1].split('- name:')[0];
    assert.match(step, /DRIVER_READY_APP_ID="\$BUNDLE_ID" DRIVER_READY_BUDGET_SECONDS=1080 bash \.github\/scripts\/ios-sim-driver-ready\.sh/);
    assert.doesNotMatch(step.split('exit 0')[0], /DRIVER_READY_APP_ID/);
});

const bash = spawnSync('bash', ['-c', 'true']).status === 0;

// Runs ios-sim-driver-ready.sh with a stub maestro and xcrun that log their calls; returns { status, out, calls }.
function runDriverReady(env, readOfAppFails = false) {
    const dir = mkdtempSync(join(tmpdir(), 'driver-ready-'));
    const log = join(dir, 'calls.log');
    const launched = join(dir, 'launched');
    const failRead = readOfAppFails ? `[ -f "${launched}" ] && exit 1\n` : '';
    writeFileSync(join(dir, 'maestro'), `#!/usr/bin/env bash\necho "maestro $*" >> "${log}"\n${failRead}exit 0\n`, { mode: 0o755 });
    writeFileSync(join(dir, 'xcrun'), `#!/usr/bin/env bash\necho "xcrun $*" >> "${log}"\n[ "$2" = launch ] && touch "${launched}"\nexit 0\n`, { mode: 0o755 });
    try {
        const run = spawnSync('bash', [join(here, 'ios-sim-driver-ready.sh'), 'UDID1'], { env: { ...process.env, PATH: `${dir}:${process.env.PATH}`, DRIVER_READY_PAUSE_SECONDS: '0', DRIVER_READY_ATTEMPTS: '1', ...env }, encoding: 'utf8' });
        let calls = '';
        try { calls = readFileSync(log, 'utf8'); } catch { /* no call was made */ }
        return { status: run.status, out: run.stdout + run.stderr, calls };
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

test('with an app id the driver warm-up launches the app, reads it once and stops it', { skip: !bash }, () => {
    const run = runDriverReady({ DRIVER_READY_APP_ID: 'uk.sirous.dinoreader' });
    assert.equal(run.status, 0);
    assert.deepEqual(run.calls.trim().split('\n'), [
        'maestro --device UDID1 hierarchy',
        'xcrun simctl launch UDID1 uk.sirous.dinoreader',
        'maestro --device UDID1 hierarchy',
        'xcrun simctl terminate UDID1 uk.sirous.dinoreader',
    ]);
});

test('without an app id the warm-up reads the driver only', { skip: !bash }, () => {
    const run = runDriverReady({});
    assert.equal(run.status, 0);
    assert.deepEqual(run.calls.trim().split('\n'), ['maestro --device UDID1 hierarchy']);
});

test('a failed read of the running app only warns: exit 0, the app is still stopped', { skip: !bash }, () => {
    const run = runDriverReady({ DRIVER_READY_APP_ID: 'uk.sirous.dinoreader' }, true);
    assert.equal(run.status, 0);
    assert.match(run.out, /::warning::app warm-up: the first read of uk\.sirous\.dinoreader/);
    assert.match(run.calls, /xcrun simctl terminate UDID1 uk\.sirous\.dinoreader/);
});
