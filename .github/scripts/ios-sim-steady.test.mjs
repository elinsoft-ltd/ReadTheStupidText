import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 444 (B2): ios-sim-duo-unfold.sh, ios-sim-steady.sh, ios-sim-duo-orientation.sh and ios-sim-duo-shot.sh against pretend Mac programs, no Mac needed. They are real files first on PATH, because the
// scripts start them through perl.
// The pretend phone is a folder of small files: state (Booted, Shutdown), lit (yes, no), size (a picture's pixels), hub (Device Hub's process id), service (CoreSimulatorService's process id), calls (every call).
const scripts = dirname(fileURLToPath(import.meta.url)).replace(/\\/g, '/');
const udid = 'AAAA-1111';

const programs = {
    // $PHONE/list and $PHONE/spawn hold one line per look at the device: "quiet" lists nothing, "slow" ends like a time limit (124), "error" is a definite failure.
    // $PHONE/shots: one line per picture, "slow" or "blank" (the size of a black LCD-1); without a line the picture is as big as the phone is lit.
    xcrun: `echo "xcrun $*" >> "$PHONE/calls"
take() { head -n 1 "$PHONE/$1"; tail -n +2 "$PHONE/$1" > "$PHONE/$1.next"; mv "$PHONE/$1.next" "$PHONE/$1"; }
case "$*" in
  "simctl list devices") [ "$(take list)" = "quiet" ] || echo "    iPhone Duo (${udid}) ($(cat "$PHONE/state")) " ;;
  "simctl list devices"*) echo "    iPhone Duo (${udid}) ($(cat "$PHONE/state")) " ;;
  "simctl io "*)
    [ "$(cat "$PHONE/state")" = "Booted" ] || exit 149
    file="\${!#}"
    case "$(take shots)" in slow) echo half > "$file"; exit 124 ;; blank) head -c 106123 /dev/zero > "$file"; exit 0 ;; esac
    if [ "$(cat "$PHONE/lit")" = "yes" ]; then head -c 400000 /dev/zero > "$file"; else head -c 1000 /dev/zero > "$file"; fi ;;
  "simctl spawn "*)
    case "$(take spawn)" in slow) exit 124 ;; error) exit 149 ;; esac
    [ "$(cat "$PHONE/state")" = "Booted" ] ;;
  "simctl shutdown "*) echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit" ;;
  "simctl boot "*) echo Booted > "$PHONE/state"; echo no > "$PHONE/lit" ;;
esac`,
    open: `echo "open" >> "$PHONE/calls"
echo 4242 > "$PHONE/hub"`,
    // Closing Device Hub shuts the simulator down (run 51678396453).
    osascript: `case "$*" in *"to quit"*) ;; *) exit 0 ;; esac
echo "quit" >> "$PHONE/calls"
: > "$PHONE/hub"
echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit"`,
    pgrep: `case "$*" in
  "-x DeviceHub") pid="$(cat "$PHONE/hub")"; [ -n "$pid" ] || exit 1; echo "$pid" ;;
  *) cat "$PHONE/service" ;;
esac`,
    pkill: 'echo "pkill $*" >> "$PHONE/calls"; exit 1',
    // $PHONE/trials: one line per flow, "lost" (Maestro's words in run 51678396453) or "fail"; $PHONE/frames: one line per hierarchy, its corner frame or "lost".
    maestro: `echo "maestro $3" >> "$PHONE/calls"
take() { head -n 1 "$PHONE/$1"; tail -n +2 "$PHONE/$1" > "$PHONE/$1.next"; mv "$PHONE/$1.next" "$PHONE/$1"; }
if [ "$3" = "test" ]; then now="$(take trials)"; else now="$(take frames)"; fi
case "$now" in
  lost) echo "Caused by: maestro.utils.network.XCUITestServerError\\$Unreachable: Transport unreachable"; exit 124 ;;
  fail) echo "Unable to launch app"; exit 1 ;;
esac
if [ "$3" = "hierarchy" ]; then echo "  \\"bounds\\" : \\"$now\\","; fi`,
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
    sips: `read -r width height < "$PHONE/size"
case "$*" in "-g orientation "*) echo "  orientation: 6" ;; *) printf "  pixelWidth: $width\\n  pixelHeight: $height\\n" ;; esac`,
    'xcode-select': 'echo /Applications/Xcode.app/Contents/Developer',
    screencapture: 'exit 0',
    sysctl: 'case "$*" in *loadavg) echo "{ ${LOAD:-3.10} 4.00 5.00 }" ;; *) echo "vm.swapusage: total = 2048.00M" ;; esac',
    vm_stat: 'echo "Mach Virtual Memory Statistics:"',
    uptime: 'echo "load averages: 3.10 4.00 5.00"',
    sleep: 'exit 0',
};

// Runs one of the scripts on a pretend phone and returns its exit code, its log, the calls and the phone's end state. It runs in a folder of its own: `given` files are put there first, and `file` reads one afterwards.
function onPhone({ script, args = [], phone = {}, env = {}, reports = {}, given = {}, keep = [] }) {
    const root = mkdtempSync(join(tmpdir(), 'steady-'));
    try {
        for (const folder of ['bin', 'phone', 'runner', 'reports']) mkdirSync(join(root, folder));
        for (const [name, body] of Object.entries(programs)) writeFileSync(join(root, 'bin', name), `#!/usr/bin/env bash\n${body}\n`, { mode: 0o755 });
        writeFileSync(join(root, 'runner', 'duo-mouse'), `#!/usr/bin/env bash\n${programs.mouse}\n`, { mode: 0o755 });
        for (const [name, text] of Object.entries({ state: 'Booted', lit: 'no', hub: '', service: '100', size: '2853 2007', plan: '', list: '', spawn: '', shots: '', trials: '', frames: '', calls: '', ...phone })) {
            writeFileSync(join(root, 'phone', name), text ? `${text}\n` : '');
        }
        for (const [name, text] of Object.entries(reports)) writeFileSync(join(root, 'reports', name), text);
        for (const [name, text] of Object.entries(given)) writeFileSync(join(root, name), text);
        const start = 'cd "$1"; export PATH="$PWD/bin:$PATH" PHONE="$PWD/phone" RUNNER_TEMP="$PWD/runner" STEADY_REPORTS="$PWD/reports" UNFOLD_MOUSE="$PWD/runner/duo-mouse"; shift; exec bash "$@"';
        const run = spawnSync('bash', ['-c', start, 'start', root.replace(/\\/g, '/'), `${scripts}/${script}`, ...args], { encoding: 'utf8', env: { ...process.env, ...env }, timeout: 120000 });
        const read = (name) => readFileSync(join(root, 'phone', name), 'utf8').trim();
        const calls = read('calls').split('\n');
        const files = Object.fromEntries(keep.map((name) => [name, existsSync(join(root, name)) ? readFileSync(join(root, name), 'utf8') : null]));
        return { status: run.status, log: run.stdout + run.stderr, out: run.stdout, files, calls, state: read('state'), lit: read('lit'), hub: read('hub'), count: (call) => calls.filter((c) => c.startsWith(call)).length };
    } finally {
        rmSync(root, { recursive: true, force: true, maxRetries: 5 });
    }
}

const unfold = (options = {}) => onPhone({ script: 'ios-sim-duo-unfold.sh', args: [udid], ...options });
const steady = (plan, options = {}) =>
    onPhone({ script: 'ios-sim-steady.sh', args: ['run', udid, '--', 'work', 'a book', 'x'], ...options, phone: { lit: 'yes', plan: plan.join('\n'), ...options.phone } });

test('unfold: one click opens the phone, and Device Hub is never closed', () => {
    const run = unfold();

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /UNFOLDED \(cgevent\)/);
    assert.equal(run.count('mouse click'), 1);
    assert.equal(run.count('quit'), 0);
    assert.deepEqual([run.state, run.lit, run.hub], ['Booted', 'yes', '4242']);
});

test('unfold: a phone that is open already gets no click and no Device Hub', () => {
    const run = unfold({ phone: { lit: 'yes' } });

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('mouse click') + run.count('open'), 0);
});

const upright = '[0,0][669,951]';
const sideways = '[0,0][466,678]';
const orient = (phone) =>
    onPhone({
        script: 'ios-sim-duo-orientation.sh',
        args: [udid, 'app.dino', '2007', '2853', 'runner/turn'],
        phone: { lit: 'yes', ...phone },
        keep: ['runner/turn/orientation.yaml', 'runner/turn/LANDSCAPE_LEFT/trial.yaml', 'runner/turn/LANDSCAPE_LEFT/duo-orientation-LANDSCAPE_LEFT.png'],
    });
const chosen = (run) => run.files['runner/turn/orientation.yaml'];

test('orientation: the name whose hierarchy has the portrait frame wins, and no trial asks Maestro for a picture', () => {
    const run = orient({ frames: `${sideways}\n${upright}` });

    assert.equal(run.status, 0, run.log);
    assert.equal(chosen(run), '- setOrientation: PORTRAIT\n- setOrientation: LANDSCAPE_RIGHT\n');
    assert.match(run.log, /ORIENTATION LANDSCAPE_LEFT: picture 2853 x 2007, usable: yes; frames at the corner: \[0,0\]\[466,678\]/);
    assert.equal(run.count('maestro test'), 2);
    assert.doesNotMatch(run.files['runner/turn/LANDSCAPE_LEFT/trial.yaml'], /takeScreenshot/);
    assert.ok(run.files['runner/turn/LANDSCAPE_LEFT/duo-orientation-LANDSCAPE_LEFT.png']);
});

test('orientation: no portrait frame goes on with the first name that gave a picture, with a warning', () => {
    const run = orient({ trials: 'fail', frames: `${sideways}\n${sideways}` });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /::warning::in no orientation does the app have the frame/);
    assert.equal(chosen(run), '- setOrientation: PORTRAIT\n- setOrientation: LANDSCAPE_RIGHT\n');
});

test('orientation: three failed trials fail', () => {
    const run = orient({ trials: 'fail\nfail\nfail' });

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /::error::no orientation trial gave a picture/);
    assert.equal(run.count('maestro test'), 3);
    assert.equal(chosen(run), null);
});

test('orientation: only blank pictures fail', () => {
    const run = orient({ shots: Array(9).fill('blank').join('\n') });

    assert.equal(run.status, 1, run.log);
    assert.equal(chosen(run), null);
});

test('orientation: a lost driver is stopped and the trial runs once more, without a boot', () => {
    const run = orient({ trials: 'lost', frames: upright });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /Maestro lost its driver/);
    assert.equal(run.count('maestro test'), 2);
    assert.ok(run.count(`pkill -f xcodebuild.*${udid}`) > 0, run.calls.join('\n'));
    assert.equal(run.count('xcrun simctl boot '), 0);
    assert.match(chosen(run), /LANDSCAPE_LEFT/);
});

test('orientation: a driver that is lost twice ends that trial, and the next name is tried', () => {
    const run = orient({ trials: 'lost\nlost', frames: upright });

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('maestro test'), 3);
    assert.match(chosen(run), /LANDSCAPE_RIGHT/);
});

const takeShot = (phone) => onPhone({ script: 'ios-sim-duo-shot.sh', args: ['take', udid, '2007', '2853', 'runner/shot.png'], phone: { lit: 'yes', ...phone }, keep: ['runner/shot.png'] });

test('shot: upright and lying on its side are both taken, from the inner display', () => {
    for (const size of ['2007 2853', '2853 2007']) {
        const run = takeShot({ size });

        assert.equal(run.status, 0, run.log);
        assert.match(run.log, /EXIF orientation 6, 400000 bytes/);
        assert.equal(run.count(`xcrun simctl io ${udid} screenshot --display=LCD-1 `), 1);
    }
});

test('shot: the outer display\'s size is refused', () => {
    const run = takeShot({ size: '1398 2034' });

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /shot\.png is 1398 x 2034, not the Duo's inner display/);
});

test('shot: a blank picture is refused after three tries', () => {
    const run = takeShot({ shots: 'blank\nblank\nblank' });

    assert.equal(run.status, 1, run.log);
    assert.equal(run.count('xcrun simctl io '), 3);
    assert.match(run.log, /a blank picture in try 3 of 3: 106123 bytes/);
});

test('shot: a slow simctl is asked again, and its half file is never used', () => {
    const saved = takeShot({ shots: 'slow' });
    const never = takeShot({ shots: 'slow\nslow\nslow' });

    assert.equal(saved.status, 0, saved.log);
    assert.equal(saved.count('xcrun simctl io '), 2);
    assert.equal(never.status, 1, never.log);
    assert.equal(never.files['runner/shot.png'], null);
});

const cut = (flow) => onPhone({ script: 'ios-sim-duo-shot.sh', args: ['cut', 'runner/flow.yaml'], given: { 'runner/flow.yaml': flow }, keep: ['runner/flow.yaml'] });

test('shot: every store picture flow is cut just before its takeScreenshot line', () => {
    const folder = join(scripts, '../../.maestro/dino');
    const flows = readdirSync(folder).filter((name) => /^store-shot-ios-duo-[1-6]-.*\.yaml$/.test(name));
    assert.equal(flows.length, 6);
    for (const name of flows) {
        const flow = readFileSync(join(folder, name), 'utf8').replace(/\r\n/g, '\n');
        const run = cut(flow);

        assert.equal(run.status, 0, run.log);
        assert.equal(run.out.trim(), name.replace('store-shot-ios-duo-', 'store-dino-ios-duo-').replace('.yaml', ''));
        assert.equal(run.files['runner/flow.yaml'], flow.slice(0, flow.indexOf('- takeScreenshot:')));
    }
});

test('shot: a flow without exactly one takeScreenshot line of its own is refused, unchanged', () => {
    const nested = '- runFlow:\n    commands:\n      - takeScreenshot: a\n';
    for (const steps of ['- launchApp\n', '- takeScreenshot: a\n- back\n- takeScreenshot: b\n', nested]) {
        const flow = `appId: x\n---\n${steps}`;
        const run = cut(flow);

        assert.equal(run.status, 1, run.log);
        assert.match(run.log, /::error::flow\.yaml must have exactly one line/);
        assert.equal(run.files['runner/flow.yaml'], flow);
    }
});

test('shot driver-lost: only Maestro\'s own words for it count, and then its driver is stopped', () => {
    const asked = (output) => onPhone({ script: 'ios-sim-duo-shot.sh', args: ['driver-lost', udid, 'runner/out.txt'], given: { 'runner/out.txt': output } });
    const lost = asked('java.net.ConnectException: Connection refused (connect failed)\n');
    const other = asked('Assertion is false: id: StoryTile is visible\n');

    assert.equal(lost.status, 0, lost.log);
    assert.equal(lost.count(`pkill -f xcodebuild.*${udid}`), 1);
    assert.equal(other.status, 1, other.log);
    assert.equal(other.count('pkill'), 0);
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
    assert.equal(run.count('xcrun simctl boot '), 1);
    assert.deepEqual([run.state, run.lit], ['Booted', 'yes']);
});

const readyLit = (phone) => onPhone({ script: 'ios-sim-steady.sh', args: ['ready', udid], phone: { lit: 'yes', ...phone } });

test('steady ready: one slow look, then an answer, boots nothing', () => {
    for (const phone of [{ spawn: 'slow' }, { list: 'quiet\nquiet' }]) {
        const run = readyLit(phone);

        assert.equal(run.status, 0, run.log);
        assert.match(run.log, /the look at the device is slow/);
        assert.equal(run.count('xcrun simctl shutdown '), 0);
        assert.equal(run.count('xcrun simctl boot '), 0);
    }
});

test('steady ready: a device that stays slow is not booted again, and the unfold looks at its screen', () => {
    const run = readyLit({ spawn: 'slow\nslow\nslow' });

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('xcrun simctl spawn '), 3);
    assert.equal(run.count('xcrun simctl boot '), 0);
    assert.match(run.log, /only slow .*not booted again/);
    assert.ok(run.count(`xcrun simctl io `) > 0, run.log);
});

test('steady ready: a definite error of the started program boots the device again', () => {
    const run = readyLit({ spawn: 'error' });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /not up \(a program started in it ended with exit code 149\)/);
    assert.equal(run.count('xcrun simctl boot '), 1);
});

test('steady recover:0 after a drop, 1 for a failure of its own', () => {
    const args = ['recover', udid, '1'];
    const dropped = onPhone({ script: 'ios-sim-steady.sh', args, phone: { state: 'Shutdown' } });
    const own = onPhone({ script: 'ios-sim-steady.sh', args, phone: { lit: 'yes' } });

    assert.equal(dropped.status, 0, dropped.log);
    assert.deepEqual([dropped.state, dropped.lit], ['Booted', 'yes']);
    assert.equal(own.status, 1, own.log);
    assert.equal(own.count('open'), 0);
});
