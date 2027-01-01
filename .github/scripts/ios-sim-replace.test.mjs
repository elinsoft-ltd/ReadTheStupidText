import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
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
// dead = not booted, a new one can be made; refuses = not booted, `simctl create` refuses; hangs = bootstatus of the new one never ends;
// log-hangs = `log show` of the old one never ends; list-hangs = `list devices booted` never ends; install-fails = `simctl install` fails.
// A hung call ignores TERM and ends by itself after 40 s, so a missing cap fails a test instead of leaving a process behind.
const HANG = 'trap "" TERM; for _ in $(seq 1 40); do sleep 1; done';

const madeFolders = [];   // Slice 798: every folder `run` makes, removed by the `after` hook below
after(() => { for (const dir of madeFolders) rmSync(dir, { recursive: true, force: true, maxRetries: 5 }); });

function run(subcommand, mode, extraEnv = {}) {
    const dir = mkdtempSync(join(tmpdir(), 'replace-')).replace(/\\/g, '/');
    madeFolders.push(dir);
    writeFileSync(join(dir, 'calls'), '');
    writeFileSync(join(dir, 'github_env'), '');
    const bootedList = mode === 'booted' ? `    rtst-sim (${OLD}) (Booted)` : '    other (BBBBBBBB-0000-0000-0000-000000000000) (Booted)';
    const listBooted = mode === 'list-hangs' ? HANG : `printf '== iOS 27 ==\\n${bootedList}\\n'`;
    const bootstatus = mode === 'hangs' ? HANG : 'return 0';
    const create = mode === 'refuses' ? 'echo "Incompatible device" >&2; return 1' : 'echo UDID-NEW';
    const spawn = mode === 'log-hangs' ? HANG : 'echo "app log line [Marker] seen"';
    const install = mode === 'install-fails' ? 'return 1' : 'return 0';
    const stub = `xcrun() {
  echo "$*" >> "${dir}/calls"
  case "$*" in
    "simctl list runtimes available") echo "iOS 27 (27) - ${id}iOS-27-2" ;;
    "simctl list devicetypes") echo "iPhone 17 (com.apple.CoreSimulator.SimDeviceType.iPhone-17)" ;;
    "simctl list devices booted") ${listBooted} ;;
    "simctl list devices") printf '== iOS 27 ==\\n    rtst-sim (${OLD}) (Shutdown)\\n' ;;
    "simctl create "*) ${create} ;;
    "simctl bootstatus "*) ${bootstatus} ;;
    "simctl spawn "*) ${spawn} ;;
    "simctl get_app_container "*) return 1 ;;
    "simctl install "*) ${install} ;;
    *) return 0 ;;
  esac
}
export -f xcrun
RUNNER_TEMP='${dir}' PROCESS_NAME=DinoReader BUNDLE_ID=uk.test GITHUB_ENV='${dir}/github_env' SIM_SETTLE_SECONDS=0 bash "${script}" ${subcommand}`;
    const started = Date.now();
    const result = spawnSync(BASH, ['-c', stub], { encoding: 'utf8', env: { ...process.env, TMPDIR: dir, SIM_REPLACE_WARM_SECONDS: '0', ...extraEnv } });   // TMPDIR: the script's mktemp files go in this run's own folder
    const read = (name) => readFileSync(join(dir, name), 'utf8');
    return { ...result, seconds: (Date.now() - started) / 1000, calls: read('calls'), githubEnv: read('github_env'), dir };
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

test('Slice 780: the replacement warms up the Maestro driver unless the caller sets SIM_REPLACE_WARM_SECONDS=0, and a failed warm-up never fails the replacement', () => {
    const off = run(`replace ${OLD} /app/Dino.app`, 'dead', { SIM_REPLACE_WARM_SECONDS: '0' });
    assert.doesNotMatch(off.stderr, /warming up the Maestro driver/);

    const on = run(`replace ${OLD} /app/Dino.app`, 'dead', { SIM_REPLACE_WARM_SECONDS: '5' });
    assert.equal(on.status, 0, on.stderr);
    assert.equal(on.stdout.trim(), 'udid=UDID-NEW');
    assert.match(on.stderr, /REPLACEMENT SIM: warming up the Maestro driver on UDID-NEW/);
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

const SHORT_CAPS = { SIM_BOOTED_SECONDS: '1', SIM_LOG_SECONDS: '1', SIM_KILL_GRACE_SECONDS: '1' };

test('a `log show` that hangs on the lost simulator is cut off and the replacement still happens', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'log-hangs', SHORT_CAPS);

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), 'udid=UDID-NEW');
    assert.ok(r.seconds < 30, `took ${r.seconds} s`);
    assert.match(r.stderr, /did not finish in 1 s: stopping it/);
});

test('a `list devices booted` that hangs counts as not booted and the replacement still happens', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'list-hangs', SHORT_CAPS);

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), 'udid=UDID-NEW');
    assert.ok(r.seconds < 30, `took ${r.seconds} s`);
    assert.match(r.stderr, /did not finish in 1 s: stopping it/);
});

test('is-booted answers by exit code, and a hung list is cut off and is not booted', () => {
    assert.equal(run(`is-booted ${OLD}`, 'booted', SHORT_CAPS).status, 0);
    assert.equal(run(`is-booted ${OLD}`, 'dead', SHORT_CAPS).status, 1);
    const hung = run(`is-booted ${OLD}`, 'list-hangs', SHORT_CAPS);
    assert.equal(hung.status, 1, hung.stderr);
    assert.ok(hung.seconds < 30, `took ${hung.seconds} s`);
});

test('the new udid reaches $GITHUB_ENV once, after the app is installed', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'dead');

    assert.equal(r.githubEnv, 'SIM_UDID=UDID-NEW\n');
});

test('a failed install exits 1 and leaves $GITHUB_ENV without the new simulator', () => {
    const r = run(`replace ${OLD} /app/Dino.app`, 'install-fails');

    assert.equal(r.status, 1);
    assert.equal(r.stdout.trim(), '');
    assert.match(r.stderr, /could not be installed on the replacement UDID-NEW/);
    assert.equal(r.githubEnv, '');
});
