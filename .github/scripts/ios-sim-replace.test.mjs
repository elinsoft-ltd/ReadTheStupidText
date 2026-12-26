import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 748: ios-sim-replace.sh against a pretend xcrun (an exported shell function), no Mac needed.
const script = join(dirname(fileURLToPath(import.meta.url)), 'ios-sim-replace.sh').replace(/\\/g, '/');
const id = 'com.apple.CoreSimulator.SimRuntime.';
const GIT_BASH = 'C:/Program Files/Git/bin/bash.exe';
const BASH = process.platform === 'win32' && existsSync(GIT_BASH) ? GIT_BASH : 'bash';
const OLD = 'AAAAAAAA-1111-2222-3333-444444444444';

// `mode`: how the pretend simulator service behaves. booted = the old device is listed as booted; back-after-wait = same;
// dead = not booted, a new one can be made; refuses = not booted, `simctl create` refuses; hangs = bootstatus of the new one never ends.
function run(subcommand, mode, extraEnv = {}) {
    const dir = mkdtempSync(join(tmpdir(), 'replace-')).replace(/\\/g, '/');
    writeFileSync(join(dir, 'calls'), '');
    const bootedList = mode === 'booted' ? `    rtst-sim (${OLD}) (Booted)` : '    other (BBBBBBBB-0000-0000-0000-000000000000) (Booted)';
    const bootstatus = mode === 'hangs' ? 'trap "" TERM; while :; do sleep 1; done' : 'return 0';
    const create = mode === 'refuses' ? 'echo "Incompatible device" >&2; return 1' : 'echo UDID-NEW';
    const stub = `xcrun() {
  echo "$*" >> "${dir}/calls"
  case "$*" in
    "simctl list runtimes available") echo "iOS 27 (27) - ${id}iOS-27-2" ;;
    "simctl list devicetypes") echo "iPhone 17 (com.apple.CoreSimulator.SimDeviceType.iPhone-17)" ;;
    "simctl list devices booted") printf '== iOS 27 ==\\n${bootedList}\\n' ;;
    "simctl list devices") printf '== iOS 27 ==\\n    rtst-sim (${OLD}) (Shutdown)\\n' ;;
    "simctl create "*) ${create} ;;
    "simctl bootstatus "*) ${bootstatus} ;;
    "simctl spawn "*) echo "app log line [Marker] seen" ;;
    "simctl get_app_container "*) return 1 ;;
    *) return 0 ;;
  esac
}
export -f xcrun
RUNNER_TEMP='${dir}' PROCESS_NAME=DinoReader BUNDLE_ID=uk.test GITHUB_ENV='' SIM_SETTLE_SECONDS=0 bash "${script}" ${subcommand}`;
    const started = Date.now();
    const result = spawnSync(BASH, ['-c', stub], { encoding: 'utf8', env: { ...process.env, ...extraEnv } });
    return { ...result, seconds: (Date.now() - started) / 1000, calls: readFileSync(join(dir, 'calls'), 'utf8'), dir };
}

test('a simulator that is back is kept: no new one is made', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'booted');

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), `udid=${OLD}`);
    assert.doesNotMatch(r.calls, /simctl create|simctl install/);
});

test('a dead simulator is replaced: new one created and booted, app installed on it, its udid printed', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'dead');

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), 'udid=UDID-NEW');
    assert.match(r.calls, /simctl create rtst-sim \S+ \S+iOS-27-2/);
    assert.match(r.calls, /simctl boot UDID-NEW/);
    assert.match(r.calls, /simctl install UDID-NEW \/app\/Dino\.app/);
    assert.match(r.stderr, new RegExp(`REPLACEMENT SIM: ${OLD} -> UDID-NEW`));
    assert.match(r.stderr, /REPLACEMENT SIM: installing the app on UDID-NEW/);
    assert.match(r.stderr, /::warning::.*clean app state/);
});

test('the old simulator is deleted by the boot script (same name) before the new one is made', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'dead');

    assert.match(r.calls, new RegExp(`simctl delete ${OLD}`));
});

test('what is readable of the old simulator log is saved for the later log checks', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'dead');

    assert.match(readFileSync(join(r.dir, 'sim-lost-log.txt'), 'utf8'), /app log line \[Marker\] seen/);
});

test('a replacement that cannot be made fails with a warning and no udid', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'refuses');

    assert.equal(r.status, 1);
    assert.equal(r.stdout.trim(), '');
    assert.match(r.stderr, /::warning::the replacement simulator could not be made/);
    assert.doesNotMatch(r.calls, /simctl install/);
});

test('a boot that hangs and ignores TERM is cut off at the cap, KILL included', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'hangs', { SIM_REPLACE_BOOT_SECONDS: '1', SIM_KILL_GRACE_SECONDS: '1' });

    assert.equal(r.status, 1);
    assert.ok(r.seconds < 20, `took ${r.seconds} s`);
    assert.match(r.stderr, /did not finish in 1 s: stopping it/);
    assert.doesNotMatch(r.calls, /simctl install/);
});

test('wait-booted is really cut off at its cap when bootstatus ignores TERM, and is only a warning', () => {
    const r = run('wait-booted UDID-NEW', 'hangs', { SIM_BOOTSTATUS_SECONDS: '1', SIM_KILL_GRACE_SECONDS: '1' });

    assert.equal(r.status, 0, r.stderr);
    assert.ok(r.seconds < 20, `took ${r.seconds} s`);
    assert.match(r.stderr, /bootstatus UDID-NEW -b did not finish cleanly/);
});

test('force-loss deletes the simulator and says so with its udid', () => {
    const r = run(`force-loss ${OLD}`, 'booted');

    assert.equal(r.status, 0, r.stderr);
    assert.match(r.stderr, new RegExp(`FORCED SIM LOSS: deleting simulator ${OLD}`));
    assert.match(r.calls, new RegExp(`simctl delete ${OLD}`));
});
