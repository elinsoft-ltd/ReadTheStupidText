import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 444 (B2): ios-sim-duo-unfold.sh and ios-sim-steady.sh against pretend Mac programs, no Mac needed. They are real files first on PATH, because the scripts start them through perl.
// The pretend phone is a folder of small files: state (Booted, Shutdown), lit (yes, no), hub (Device Hub's process id), service (CoreSimulatorService's process id), calls (every call).
const scripts = dirname(fileURLToPath(import.meta.url)).replace(/\\/g, '/');
const udid = 'AAAA-1111';

const programs = {
    xcrun: `echo "xcrun $*" >> "$PHONE/calls"
case "$*" in
  "simctl list devices"*) echo "    iPhone Duo (${udid}) ($(cat "$PHONE/state")) " ;;
  "simctl io "*)
    [ "$(cat "$PHONE/state")" = "Booted" ] || exit 149
    file="\${!#}"
    if [ "$(cat "$PHONE/lit")" = "yes" ]; then head -c 400000 /dev/zero > "$file"; else head -c 1000 /dev/zero > "$file"; fi ;;
  "simctl spawn "*) [ "$(cat "$PHONE/state")" = "Booted" ] ;;
  "simctl shutdown "*) echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit" ;;
  "simctl boot "*) echo Booted > "$PHONE/state"; echo no > "$PHONE/lit" ;;
esac`,
    open: `echo "open" >> "$PHONE/calls"
if [ "\${HUB_IS_REAL:-}" = "yes" ]; then /usr/bin/env -i /bin/sleep 60 > /dev/null 2>&1 & echo $! > "$PHONE/hub"; else echo 4242 > "$PHONE/hub"; fi`,
    osascript: `case "$*" in *"to quit"*) ;; *) exit 0 ;; esac
echo "quit" >> "$PHONE/calls"
[ "\${HUB_IS_REAL:-}" = "yes" ] && exit 1
: > "$PHONE/hub"
if [ "\${AFTER_QUIT:-}" = "dark" ]; then echo no > "$PHONE/lit"; fi
if [ "\${AFTER_QUIT:-}" = "shutdown" ]; then echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit"; fi`,
    pgrep: `case "$*" in
  "-x DeviceHub") pid="$(cat "$PHONE/hub")"; [ -n "$pid" ] || exit 1; if [ "\${HUB_IS_REAL:-}" = "yes" ]; then kill -0 "$pid" 2> /dev/null || exit 1; fi; echo "$pid" ;;
  *) cat "$PHONE/service" ;;
esac`,
    mouse: `echo "mouse $1" >> "$PHONE/calls"
if [ "$1" = "where" ]; then echo "TARGET 743 679"; else echo yes > "$PHONE/lit"; fi`,
    // The step's program: takes the next line of $PHONE/plan. "drop" is what run 51661529978 showed: code 53, the device gone, a new service process.
    work: `echo "work $*" >> "$PHONE/calls"
now="$(head -n 1 "$PHONE/plan")"
tail -n +2 "$PHONE/plan" > "$PHONE/plan.next"
mv "$PHONE/plan.next" "$PHONE/plan"
case "$now" in
  drop|silent-drop)
    echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit"; echo "9$RANDOM" > "$PHONE/service"
    [ "$now" = "silent-drop" ] && exit 1
    echo "An error was encountered processing the command (domain=NSPOSIXErrorDomain, code=53):" >&2
    echo "Error returned in reply from CoreSimulatorService: Connection interrupted" >&2
    exit 53 ;;
  words) echo "(domain=com.apple.CoreSimulator.SimError, code=405):" >&2; exit 149 ;;
  error) echo "some other error" >&2; exit 7 ;;
esac
echo "work done"`,
    sips: 'printf "  pixelWidth: 2853\\n  pixelHeight: 2007\\n"',
    'xcode-select': 'echo /Applications/Xcode.app/Contents/Developer',
    screencapture: 'exit 0',
    sysctl: 'case "$*" in *loadavg) echo "{ ${LOAD:-3.10} 4.00 5.00 }" ;; *) echo "vm.swapusage: total = 2048.00M" ;; esac',
    vm_stat: 'echo "Mach Virtual Memory Statistics:"',
    uptime: 'echo "load averages: 3.10 4.00 5.00"',
    sleep: 'exit 0',
};

// Runs one of the scripts on a pretend phone and returns its exit code, its log, the calls and the phone's end state.
function onPhone({ script, args = [], phone = {}, env = {}, reports = {} }) {
    const root = mkdtempSync(join(tmpdir(), 'steady-'));
    try {
        for (const folder of ['bin', 'phone', 'runner', 'reports']) mkdirSync(join(root, folder));
        for (const [name, body] of Object.entries(programs)) writeFileSync(join(root, 'bin', name), `#!/usr/bin/env bash\n${body}\n`, { mode: 0o755 });
        writeFileSync(join(root, 'runner', 'duo-mouse'), `#!/usr/bin/env bash\n${programs.mouse}\n`, { mode: 0o755 });
        for (const [name, text] of Object.entries({ state: 'Booted', lit: 'no', hub: '', service: '100', plan: '', calls: '', ...phone })) {
            writeFileSync(join(root, 'phone', name), text ? `${text}\n` : '');
        }
        for (const [name, text] of Object.entries(reports)) writeFileSync(join(root, 'reports', name), text);
        const start = 'cd "$1"; export PATH="$PWD/bin:$PATH" PHONE="$PWD/phone" RUNNER_TEMP="$PWD/runner" STEADY_REPORTS="$PWD/reports" UNFOLD_MOUSE="$PWD/runner/duo-mouse"; shift; exec bash "$@"';
        const run = spawnSync('bash', ['-c', start, 'start', root.replace(/\\/g, '/'), `${scripts}/${script}`, ...args], { encoding: 'utf8', env: { ...process.env, ...env }, timeout: 120000 });
        const read = (name) => readFileSync(join(root, 'phone', name), 'utf8').trim();
        const calls = read('calls').split('\n');
        return { status: run.status, log: run.stdout + run.stderr, calls, state: read('state'), lit: read('lit'), hub: read('hub'), count: (call) => calls.filter((c) => c.startsWith(call)).length };
    } finally {
        rmSync(root, { recursive: true, force: true, maxRetries: 5 });
    }
}

const unfold = (options = {}) => onPhone({ script: 'ios-sim-duo-unfold.sh', args: [udid], ...options });
const steady = (plan, options = {}) =>
    onPhone({ script: 'ios-sim-steady.sh', args: ['run', udid, '--', 'work', 'a book', 'x'], ...options, phone: { lit: 'yes', plan: plan.join('\n'), ...options.phone } });

test('unfold: Device Hub is closed again and the phone stays unfolded', () => {
    const run = unfold();

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /STILL UNFOLDED with Device Hub closed/);
    assert.equal(run.hub, '');
    assert.equal(run.lit, 'yes');
});

test('unfold: a Device Hub that does not quit is stopped by its process id', () => {
    const run = unfold({ env: { HUB_IS_REAL: 'yes' } });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /Device Hub (stopped|killed) by its process id/);
    assert.match(run.log, /STILL UNFOLDED/);
});

test('unfold: dark after closing Device Hub opens it again, unfolds again and leaves it open', () => {
    const run = unfold({ env: { AFTER_QUIT: 'dark' } });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /after closing Device Hub: LCD-1 is still blank/);
    assert.equal(run.count('mouse click'), 2);
    assert.equal(run.count('quit'), 1);
    assert.equal(run.hub, '4242');
    assert.equal(run.lit, 'yes');
});

test('unfold: a device that shuts down with Device Hub is booted and unfolded again', () => {
    const run = unfold({ env: { AFTER_QUIT: 'shutdown' } });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /the device is Shutdown/);
    assert.equal(run.count('xcrun simctl boot '), 1);
    assert.deepEqual([run.state, run.lit, run.hub], ['Booted', 'yes', '4242']);
});

test('unfold: a Device Hub that ran before is not closed', () => {
    const run = unfold({ phone: { hub: '77' } });

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('quit'), 0);
});

test('steady: no drop runs the program once, with its own words', () => {
    const run = steady([]);

    assert.equal(run.status, 0, run.log);
    assert.deepEqual(run.calls.filter((c) => c.startsWith('work')), ['work a book x']);
    assert.equal(run.count('open'), 0);
});

test('steady: one drop prints evidence, boots and unfolds the phone, and the second try passes', () => {
    const report = '{"captureTime" : "2026-12-24"}\n"exception" : {"type":"EXC_CRASH"},\nnoise\n';
    const run = steady(['drop'], { reports: { 'launchd_sim-1.ips': report, 'Safari-1.ips': report } });

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('work'), 2);
    assert.match(run.log, /process id CHANGED from 100 to 9/);
    assert.match(run.log, /crash reports of the simulator's processes: 1\n/);
    assert.match(run.log, /\| {3}"exception" : \{"type":"EXC_CRASH"\}/);
    assert.doesNotMatch(run.log, /Safari|noise/);
    assert.deepEqual([run.state, run.lit], ['Booted', 'yes']);
});

test('steady: a drop that only its words show does not boot a phone that is up', () => {
    const run = steady(['words']);

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('work'), 2);
    assert.equal(run.count('xcrun simctl boot '), 0);
});

test('steady: a program that hides the reason still counts as a drop when the service is a new process', () => {
    const run = steady(['silent-drop']);

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /process id went from 100 to 9/);
});

test('steady: three drops fail with the program\'s own exit code', () => {
    const run = steady(['drop', 'drop', 'drop']);

    assert.equal(run.status, 53, run.log);
    assert.equal(run.count('work'), 3);
    assert.match(run.log, /dropped 3 times: giving up/);
});

test('steady: another error fails at once, unchanged', () => {
    const run = steady(['error']);

    assert.equal(run.status, 7, run.log);
    assert.equal(run.count('work'), 1);
    assert.equal(run.count('open'), 0);
    assert.doesNotMatch(run.log, /evidence/);
});

test('steady: a high load is only said, after a bounded wait', () => {
    const run = steady([], { env: { LOAD: '540.00', STEADY_CALM_SECONDS: '1' } });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /not calm after \d+ s .*load: 540\.00/);
});

test('steady ready: a phone that is shut down is booted and unfolded', () => {
    const run = onPhone({ script: 'ios-sim-steady.sh', args: ['ready', udid], phone: { state: 'Shutdown' } });

    assert.equal(run.status, 0, run.log);
    assert.deepEqual([run.state, run.lit], ['Booted', 'yes']);
});

test('steady recover: 0 after a drop, 1 for a failure of its own', () => {
    const args = ['recover', udid, '1'];
    const dropped = onPhone({ script: 'ios-sim-steady.sh', args, phone: { state: 'Shutdown' } });
    const own = onPhone({ script: 'ios-sim-steady.sh', args, phone: { lit: 'yes' } });

    assert.equal(dropped.status, 0, dropped.log);
    assert.deepEqual([dropped.state, dropped.lit], ['Booted', 'yes']);
    assert.equal(own.status, 1, own.log);
    assert.equal(own.count('open'), 0);
});
