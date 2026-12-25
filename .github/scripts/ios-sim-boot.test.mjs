import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 504: ios-sim-boot.sh against a pretend xcrun (an exported shell function), no Mac needed.
const script = join(dirname(fileURLToPath(import.meta.url)), 'ios-sim-boot.sh').replace(/\\/g, '/');
const id = 'com.apple.CoreSimulator.SimRuntime.';
// Started from PowerShell, a plain `bash` on Windows is WSL's, which cannot open a `C:/` path: use Git's own.
const GIT_BASH = 'C:/Program Files/Git/bin/bash.exe';
const BASH = process.platform === 'win32' && existsSync(GIT_BASH) ? GIT_BASH : 'bash';

// The image's runtimes in `simctl list` order; `accepts` is the one runtime the device type can be created on.
function boot(accepts, env = '', deleted = '') {
    const runtimes = ['iOS-27-0', 'iOS-27-1', 'iOS-27-2', 'iOS-27-2-iPhone19-4'];
    const listed = runtimes.map((r) => `iOS 27 (27) - ${id}${r}`).join('\\n');
    const stub = `xcrun() {
  case "$*" in
    "simctl list runtimes available") printf '${listed}\\n' ;;
    "simctl list devicetypes") echo "iPhone Duo (com.apple.CoreSimulator.SimDeviceType.iPhone-Duo)" ;;
    "simctl create "*) [ "$5" = "${id}${accepts}" ] && echo "UDID-$5" || { echo "Incompatible device" >&2; return 1; } ;;
    "simctl list devices") printf '== iOS 27 ==\\n    shots-a (AAAAAAAA-1111-2222-3333-444444444444) (Booted)\\n' ;;
    "simctl delete "*) echo "deleted $3" >> "$DELETED_LOG" ;;
    *) return 0 ;;
  esac
}
export -f xcrun
SIM_DEVICE_NAME=shots-a ${env} DELETED_LOG='${deleted}' SIM_DEVICE_PATTERNS='iPhone Duo' GITHUB_ENV='' bash "${script}"`;
    return spawnSync(BASH, ['-c', stub], { encoding: 'utf8' });
}

test('a device the newest general runtime accepts is created there', () => {
    const run = boot('iOS-27-2');

    assert.equal(run.status, 0, run.stderr);
    assert.match(run.stdout, /udid=UDID-.*iOS-27-2\n$/);
    assert.doesNotMatch(run.stderr, /::warning::/);
});

test('a device the newest general runtime refuses is created on another runtime, newest first', () => {
    const run = boot('iOS-27-1');

    assert.equal(run.status, 0, run.stderr);
    assert.match(run.stdout, /udid=UDID-.*iOS-27-1\n$/);
    assert.match(run.stderr, /runtime: \S+iOS-27-2\n[\s\S]*runtime: \S+iOS-27-2-iPhone19-4\n[\s\S]*runtime: \S+iOS-27-1\n/);
    assert.match(run.stderr, /::warning::.*iOS-27-1 instead of \S+iOS-27-2\b/);
});

test('a device no runtime accepts fails the run', () => {
    const run = boot('iOS-99-0');

    assert.notEqual(run.status, 0);
    assert.doesNotMatch(run.stdout, /udid=/);
});

function deletions(env) {
    const log = join(mkdtempSync(join(tmpdir(), 'boot-')), 'deleted');
    writeFileSync(log, '');
    const run = boot('iOS-27-2', env, log.replace(/\\/g, '/'));
    assert.equal(run.status, 0, run.stderr);
    return readFileSync(log, 'utf8');
}

test('a first start, or a call outside retry.mjs, never deletes a simulator of its name (a booted pre-boot stays)', () => {
    assert.equal(deletions(''), '');
    assert.equal(deletions('RETRY_ATTEMPT=1'), '');
});

test('only a retry (RETRY_ATTEMPT 2 or later) deletes the leftover simulator of its name', () => {
    assert.match(deletions('RETRY_ATTEMPT=2'), /deleted AAAAAAAA-1111-2222-3333-444444444444/);
});
