import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 444 (B2): ios-sim-duo-unfold.sh, ios-sim-steady.sh, ios-sim-duo-orientation.sh, ios-sim-duo-shot.sh and ios-sim-duo-inner-shots.sh against pretend Mac programs, no Mac needed. They are real files
// first on PATH, because the scripts start them through perl.
// The pretend phone is a folder of small files: state (Booted, Shutdown), lit (yes, no), size (a picture's pixels), hub (Device Hub's process id), service (CoreSimulatorService's process id), calls (every call),
// turn (the orientation Maestro set last), data (the app's data folder, with the hook log). hang (how many clicks hang the screen service, so that every screenshot hits its limit until a boot), hung
// (it hangs now), dead (yes: a click does nothing), holds (a shutdown hangs: "service" until CoreSimulatorService is stopped, "always" for good).
const scripts = dirname(fileURLToPath(import.meta.url)).replace(/\\/g, '/');
const udid = 'AAAA-1111';

const programs = {
    // $PHONE/list and $PHONE/spawn hold one line per look at the device: "quiet" lists nothing, "slow" ends like a time limit (124), "error" is a definite failure.
    // $PHONE/shots: one line per picture, "slow" or "blank" (the size of a black LCD-1); without a line the picture is as big as the phone is lit.
    // $PHONE/broken, silent, dropped: a pattern of "<turn> <launch arguments>". The hook says it failed; it says nothing; the simulator service drops (once). moving=yes: no two pictures are the same.
    xcrun: `echo "xcrun $*" >> "$PHONE/calls"
take() { head -n 1 "$PHONE/$1"; tail -n +2 "$PHONE/$1" > "$PHONE/$1.next"; mv "$PHONE/$1.next" "$PHONE/$1"; }
hits() { [ -s "$PHONE/$1" ] && grep -qE -f "$PHONE/$1" <<<"$(cat "$PHONE/turn") $2"; }
case "$*" in
  "simctl get_app_container "*) echo "$PHONE/data" ;;
  "simctl privacy "*) ;;
  "simctl launch "*)
    [ "$(cat "$PHONE/state")" = "Booted" ] || exit 149
    last="\${!#}"
    shift 5
    if hits dropped "$*"; then : > "$PHONE/dropped"; echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit"; exit 149; fi
    if hits silent "$*"; then exit 0; fi
    if hits broken "$*"; then echo "HOOK $2 failed (pretend)" >> "$PHONE/data/Library/test-hook.log"; exit 0; fi
    case "$2" in
      set-language) said="ok $last" ;;
      import-test-book) said="ok $last" ;;
      open-book)
        said="opened page=$last of 14"
        # $PHONE/sound: how the Spanish sound run ends ("never": it says nothing).
        [ "$(cat "$PHONE/sound")" = "never" ] || echo "RTST-TEST: [AudioPack] shelf audio es: finished, 1 book(s) handled" >> "$PHONE/data/Library/test-hook.log" ;;
      open-record) said="opened $last" ;;
      enter-grown-up) said="entered" ;;
      *) said="ok" ;;
    esac
    echo "HOOK $2 $said" >> "$PHONE/data/Library/test-hook.log" ;;
  "simctl list devices") [ "$(take list)" = "quiet" ] || echo "    iPhone Duo (${udid}) ($(cat "$PHONE/state")) " ;;
  "simctl list devices"*) echo "    iPhone Duo (${udid}) ($(cat "$PHONE/state")) " ;;
  "simctl io "*)
    [ "$(cat "$PHONE/state")" = "Booted" ] || exit 149
    file="\${!#}"
    if [ -s "$PHONE/hung" ]; then echo half > "$file"; exit 124; fi
    case "$(take shots)" in slow) echo half > "$file"; exit 124 ;; blank) head -c 106123 /dev/zero > "$file"; exit 0 ;; esac
    if [ "$(cat "$PHONE/moving")" = "yes" ]; then head -c $((400000 + $(wc -l < "$PHONE/calls"))) /dev/zero > "$file"; elif [ "$(cat "$PHONE/lit")" = "yes" ]; then head -c 400000 /dev/zero > "$file"; else head -c 1000 /dev/zero > "$file"; fi ;;
  "simctl spawn "*)
    case "$(take spawn)" in slow) exit 124 ;; error) exit 149 ;; esac
    [ "$(cat "$PHONE/state")" = "Booted" ] ;;
  "simctl shutdown "*) [ -s "$PHONE/holds" ] && exit 124; echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit" ;;
  # A boot of a phone that is still up fails and leaves everything as it was.
  "simctl boot "*) [ "$(cat "$PHONE/state")" = "Booted" ] && exit 149; echo Booted > "$PHONE/state"; echo no > "$PHONE/lit"; : > "$PHONE/hung" ;;
esac`,
    // $PHONE/uploads: one line per upload, "fail"; without a line it works.
    gh: `echo "gh $*" >> "$PHONE/calls"
now="$(head -n 1 "$PHONE/uploads")"
tail -n +2 "$PHONE/uploads" > "$PHONE/uploads.next"
mv "$PHONE/uploads.next" "$PHONE/uploads"
[ "$now" != "fail" ]`,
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
    pkill: `echo "pkill $*" >> "$PHONE/calls"
case "$*" in *CoreSimulatorService*) if [ "$(cat "$PHONE/holds")" = "service" ]; then : > "$PHONE/holds"; echo Shutdown > "$PHONE/state"; echo no > "$PHONE/lit"; fi ;; esac
exit 1`,
    // $PHONE/trials: one line per flow, "lost" (Maestro's words in run 51678396453) or "fail"; without a line the phone gets the orientation of the flow's last line.
    maestro: `echo "maestro $3" >> "$PHONE/calls"
now="$(head -n 1 "$PHONE/trials")"
tail -n +2 "$PHONE/trials" > "$PHONE/trials.next"
mv "$PHONE/trials.next" "$PHONE/trials"
case "$now" in
  lost) echo "Caused by: maestro.utils.network.XCUITestServerError\\$Unreachable: Transport unreachable"; exit 124 ;;
  fail) echo "Unable to launch app"; exit 1 ;;
esac
tail -n 1 "\${!#}" | sed 's/^- setOrientation: //' > "$PHONE/turn"`,
    mouse: `echo "mouse $1" >> "$PHONE/calls"
if [ "$1" = "where" ]; then echo "TARGET 743 679"; exit 0; fi
left="$(cat "$PHONE/hang")"
if [ "\${left:-0}" -gt 0 ]; then echo $((left - 1)) > "$PHONE/hang"; echo yes > "$PHONE/hung"
elif [ ! -s "$PHONE/dead" ]; then echo yes > "$PHONE/lit"; fi`,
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

// Runs one of the scripts on a pretend phone and returns its exit code, its log, the calls and the phone's end state. It runs in a folder of its own: `keep` names the files read afterwards, `list` a folder whose .png names are given back.
function onPhone({ script, args = [], phone = {}, env = {}, reports = {}, keep = [], list = null }) {
    const root = mkdtempSync(join(tmpdir(), 'steady-'));
    try {
        for (const folder of ['bin', 'phone/data/Library', 'runner', 'reports']) mkdirSync(join(root, folder), { recursive: true });
        for (const [name, body] of Object.entries(programs)) writeFileSync(join(root, 'bin', name), `#!/usr/bin/env bash\n${body}\n`, { mode: 0o755 });
        writeFileSync(join(root, 'runner', 'duo-mouse'), `#!/usr/bin/env bash\n${programs.mouse}\n`, { mode: 0o755 });
        for (const [name, text] of Object.entries({ state: 'Booted', lit: 'no', hub: '', service: '100', size: '2853 2007', plan: '', list: '', spawn: '', shots: '', trials: '', turn: '', broken: '', silent: '', dropped: '', moving: '', sound: '', uploads: '', calls: '', hang: '', hung: '', dead: '', holds: '', ...phone })) {
            writeFileSync(join(root, 'phone', name), text ? `${text}\n` : '');
        }
        for (const [name, text] of Object.entries(reports)) writeFileSync(join(root, 'reports', name), text);
        const start = 'cd "$1"; export PATH="$PWD/bin:$PATH" PHONE="$PWD/phone" RUNNER_TEMP="$PWD/runner" STEADY_REPORTS="$PWD/reports" UNFOLD_MOUSE="$PWD/runner/duo-mouse"; shift; exec bash "$@"';
        const run = spawnSync('bash', ['-c', start, 'start', root.replace(/\\/g, '/'), `${scripts}/${script}`, ...args], { encoding: 'utf8', env: { ...process.env, ...env }, timeout: 300000 });
        const read = (name) => readFileSync(join(root, 'phone', name), 'utf8').trim();
        const calls = read('calls').split('\n');
        const files = Object.fromEntries(keep.map((name) => [name, existsSync(join(root, name)) ? readFileSync(join(root, name), 'utf8') : null]));
        const pictures = list ? readdirSync(join(root, list)).filter((name) => name.endsWith('.png')).sort() : [];
        return { status: run.status, log: run.stdout + run.stderr, files, pictures, calls, state: read('state'), lit: read('lit'), hub: read('hub'), count: (call) => calls.filter((c) => c.startsWith(call)).length };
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

// Short limits, so that a script that keeps clicking ends soon too.
const stuck = (phone) => unfold({ phone, env: { UNFOLD_BUDGET_SECONDS: '60', UNFOLD_LIGHT_SECONDS: '20', UNFOLD_CALM_SECONDS: '10' } });

test('unfold: a screen service that hangs after the click is restarted with a shutdown and a boot, and the phone opens', () => {
    const run = stuck({ hang: '1' });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /2 screenshots in a row hung after click 1: restart 1 of 2/);
    // Two shutdowns: the restart's own, and boot_again's, which finds the phone down already.
    assert.deepEqual([run.count('xcrun simctl shutdown '), run.count('xcrun simctl boot '), run.count('xcrun simctl erase ')], [2, 1, 0]);
    assert.equal(run.count(`pkill -9 -f simctl io ${udid}`), 1);
    assert.equal(run.count('pkill -9 -U '), 0);
    assert.equal(run.count('mouse click'), 2);
    assert.deepEqual([run.state, run.lit], ['Booted', 'yes']);
});

test('unfold: a screen service that hangs after every click ends with 1 after two restarts', () => {
    const run = stuck({ hang: '99' });

    assert.equal(run.status, 1, run.log);
    assert.equal(run.count('xcrun simctl boot '), 2);
    assert.equal(run.count('mouse click'), 3);
    assert.match(run.log, /no screenshot again after 2 restarts of the phone: no more clicks/);
    assert.match(run.log, /::error::the iPhone Duo simulator was not seen unfolded after 3 click\(s\)/);
});

test('unfold: a shutdown that hangs stops the simulator service of this user, then boots the phone', () => {
    const run = stuck({ hang: '1', holds: 'service' });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /::warning::simctl shutdown left the phone Booted: stopping CoreSimulatorService/);
    assert.equal(run.calls.filter((call) => /^pkill -9 -U \d+ -f com\.apple\.CoreSimulator\.CoreSimulatorService$/.test(call)).length, 1);
    assert.deepEqual([run.count('xcrun simctl boot '), run.count('mouse click'), run.state, run.lit], [1, 2, 'Booted', 'yes']);
});

test('unfold: a phone that never shuts down is not booted again, and the restart counts as failed', () => {
    const run = stuck({ hang: '1', holds: 'always' });

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /the phone is still Booted: not booted again/);
    assert.match(run.log, /::error::the iPhone Duo simulator was not seen unfolded after 1 click\(s\)/);
    assert.deepEqual([run.count('xcrun simctl boot '), run.count('mouse click')], [0, 1]);
});

test('unfold: a blank display, or one screenshot that hangs, restarts nothing', () => {
    const blank = unfold({ phone: { dead: 'yes' }, env: { UNFOLD_BUDGET_SECONDS: '5', UNFOLD_LIGHT_SECONDS: '2' } });
    const once = stuck({ shots: 'blank\nslow' });

    assert.equal(blank.status, 1, blank.log);
    assert.equal(once.status, 0, once.log);
    for (const run of [blank, once]) assert.equal(run.count('xcrun simctl shutdown ') + run.count('xcrun simctl boot ') + run.count('pkill'), 0);
});

const orient = (name, phone = {}) =>
    onPhone({
        script: 'ios-sim-duo-orientation.sh',
        args: [udid, 'app.dino', name, 'runner/turn'],
        phone: { lit: 'yes', ...phone },
        keep: [`runner/turn/${name}/turn.yaml`, 'phone/turn'],
    });

test('orientation: the flow only turns the phone, from the other orientation to the wanted one', () => {
    for (const [name, other] of [['PORTRAIT', 'LANDSCAPE_LEFT'], ['LANDSCAPE_LEFT', 'PORTRAIT']]) {
        const run = orient(name);

        assert.equal(run.status, 0, run.log);
        assert.equal(run.files[`runner/turn/${name}/turn.yaml`].split('---\n')[1], `- setOrientation: ${other}\n- setOrientation: ${name}\n`);
        assert.equal(run.files['phone/turn'], `${name}\n`);
        assert.deepEqual(run.calls, ['maestro test']);
    }
});

test('orientation: a lost driver is stopped and the flow runs once more, without a boot', () => {
    const run = orient('PORTRAIT', { trials: 'lost' });

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /Maestro lost its driver/);
    assert.equal(run.count('maestro test'), 2);
    assert.ok(run.count(`pkill -f xcodebuild.*${udid}`) > 0, run.calls.join('\n'));
    assert.equal(run.count('xcrun simctl boot '), 0);
});

test('orientation: a driver that is lost twice, or a flow that fails, ends with 1', () => {
    for (const [trials, tries] of [['lost\nlost', 2], ['fail', 1]]) {
        const run = orient('LANDSCAPE_LEFT', { trials });

        assert.equal(run.status, 1, run.log);
        assert.equal(run.count('maestro test'), tries);
    }
});

test('orientation: another name is a wrong call', () => {
    const run = orient('UPSIDE_DOWN');

    assert.equal(run.status, 2, run.log);
    assert.equal(run.count('maestro'), 0);
});

const innerShots = (phone = {}, env = {}) =>
    onPhone({ script: 'ios-sim-duo-inner-shots.sh', args: [udid, 'app.dino', '2007', '2853', 'runner/shots'], phone: { lit: 'yes', ...phone }, env: { INNER_HOOK_SECONDS: '6', INNER_SHELF_SECONDS: '6', INNER_SOUND_SECONDS: '6', ...env }, list: 'runner/shots' });
const screens = ['1-picture', '2-voices', '3-record', '4-language', '5-shelf', '6-ages'];
const shot = (screen, turn) => `store-dino-iphone-duo-inner-${screen}-${turn}.png`;
const shotsOf = (names) => names.flatMap((screen) => [shot(screen, 'landscape-left'), shot(screen, 'portrait')]);
// Two screens are enough for what goes wrong, and keep these tests short.
const few = (...names) => ({ INNER_SCREENS: names.join(' '), INNER_SETTLE_LOOKS: '2' });
const launches = (run) => run.calls.filter((call) => call.startsWith('xcrun simctl launch ')).map((call) => call.replace(`xcrun simctl launch --terminate-running-process ${udid} app.dino `, ''));

test('inner shots: the shelf once, then every screen with its own launch arguments in both orientations', () => {
    const run = innerShots();
    const book = '-cmd open-book -id three-little-pigs -page';
    const set = [`${book} 1`, `${book} 6`, '-cmd open-record -id three-little-pigs', '-cmd set-language -lang es', `${book} 6`, '-cmd set-language -lang en', '-cmd enter-grown-up -tab books -mode hide'];

    assert.equal(run.status, 0, run.log);
    assert.deepEqual(run.pictures, shotsOf(screens));
    assert.deepEqual(launches(run), ['-cmd skip-first-run -lang en', '-cmd import-test-book -id all', '-cmd full-shelf', '-cmd set-language -lang en', ...set, ...set]);
    assert.equal(run.count(`xcrun simctl privacy ${udid} grant microphone app.dino`), 1);
    assert.deepEqual([run.count('maestro test'), run.count('maestro')], [2, 2]);
    assert.ok(run.calls.filter((call) => call.startsWith('xcrun simctl io ')).every((call) => call.includes('--display=LCD-1')));
});

test('inner shots: a screen that fails in one orientation is evidence there, and the run passes with the other', () => {
    const run = innerShots({ broken: '^PORTRAIT .*open-record' }, few('3-record', '6-ages'));

    assert.equal(run.status, 0, run.log);
    assert.deepEqual(run.pictures, [`failed-${shot('3-record', 'portrait')}`, shot('3-record', 'landscape-left'), ...shotsOf(['6-ages'])]);
});

test('inner shots: a screen that is never ready is evidence in both orientations, and the run fails after the others are taken', () => {
    const run = innerShots({ silent: 'open-record' }, few('3-record', '6-ages'));

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /no 'HOOK open-record opened three-little-pigs' after/);
    assert.match(run.log, /::error::3-record has no shot in any orientation/);
    assert.deepEqual(run.pictures, [...shotsOf(['3-record']).map((name) => `failed-${name}`), ...shotsOf(['6-ages'])]);
});

test('inner shots: an orientation the phone does not turn to is left out, and the other one is taken', () => {
    const run = innerShots({ trials: 'fail' }, few('1-picture'));

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /::warning::the phone was not turned to PORTRAIT/);
    assert.deepEqual(run.pictures, [shot('1-picture', 'landscape-left')]);
});

test('inner shots: without the full shelf nothing is taken', () => {
    const run = innerShots({ broken: 'full-shelf' });

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /::error::the full shelf was not installed/);
    assert.deepEqual(run.pictures, ['failed-full-shelf.png']);
    assert.equal(run.count('maestro'), 0);
});

test('inner shots: the full shelf waits for the test books, and without them nothing is taken', () => {
    const run = innerShots({ broken: 'import-test-book' });

    assert.equal(run.status, 1, run.log);
    assert.deepEqual(launches(run), ['-cmd skip-first-run -lang en', '-cmd import-test-book -id all']);
});

// Uploads to a pretend release: the gh calls, with the orientation turns between them.
const uploading = (phone, ...names) => innerShots(phone, { ...few(...names), INNER_RELEASE_TAG: 'tag', GITHUB_REPOSITORY: 'o/r' });
const upload = (name) => `gh release upload tag runner/shots/${name} --clobber --repo o/r`;
const uploadsAndTurns = (run) => run.calls.filter((call) => call.startsWith('gh ') || call === 'maestro test');

test('inner shots: each picture, evidence too, is uploaded as soon as it is taken', () => {
    const run = uploading({ broken: '^LANDSCAPE_LEFT .*-page 1' }, '1-picture');

    assert.equal(run.status, 0, run.log);
    assert.deepEqual(uploadsAndTurns(run), ['maestro test', upload(shot('1-picture', 'portrait')), 'maestro test', upload(`failed-${shot('1-picture', 'landscape-left')}`)]);
    const workflow = readFileSync(join(scripts, '../workflows/dinoreader-ios-sim.yml'), 'utf8');
    assert.match(workflow, /INNER_RELEASE_TAG="\$TAG" bash \.github\/scripts\/ios-sim-duo-inner-shots\.sh/);
});

test('the workflow makes the Duo draft release before any build, and the flow step only reads its tag', () => {
    const workflow = readFileSync(join(scripts, '../workflows/dinoreader-ios-sim.yml'), 'utf8');
    const draft = workflow.indexOf('- name: Create the draft release (Duo store shots)');

    assert.ok(draft > 0 && draft < workflow.indexOf('- name: Set up .NET'), 'the draft step comes before the build steps');
    const step = workflow.slice(draft, workflow.indexOf('- name: Check the flow input'));
    assert.match(step, /gh release create "\$1" --draft/);
    assert.match(step, /echo "DUO_TAG=\$TAG" >> "\$GITHUB_ENV"/);
    assert.doesNotMatch(step, /--target/);
    const flow = workflow.slice(workflow.indexOf('- name: Run the flow'), workflow.indexOf('- name: Keep the flow screenshots'));
    assert.match(flow, /TAG="\$DUO_TAG"/);
    assert.doesNotMatch(flow, /gh release create/);
});

test('inner shots: a failed upload is tried again at the end, and a shot that stays missing fails the run', () => {
    const portrait = upload(shot('1-picture', 'portrait'));
    const once = uploading({ uploads: 'fail' }, '1-picture');
    const twice = uploading({ uploads: 'fail\n\nfail' }, '1-picture');

    assert.equal(once.status, 0, once.log);
    assert.match(once.log, /::warning::could not upload .*tried again at the end/);
    assert.deepEqual([once.count(portrait), uploadsAndTurns(once).at(-1)], [2, portrait]);
    assert.equal(twice.status, 1, twice.log);
    assert.match(twice.log, /::error::could not upload store-dino-iphone-duo-inner-1-picture-portrait\.png/);
});

test('inner shots: the Spanish page is shot only after its sound run ended, and never with it running', () => {
    const done = innerShots({}, few('4-language'));
    const never = innerShots({ sound: 'never' }, few('4-language'));

    assert.equal(done.status, 0, done.log);
    assert.match(done.log, /sound es: ready after/);
    assert.equal(never.status, 1, never.log);
    assert.match(never.log, /sound es: the download did not end/);
    assert.deepEqual(never.pictures, shotsOf(['4-language']).map((name) => `failed-${name}`));
});

test('inner shots: an unknown screen name fails', () => {
    const run = innerShots({}, few('9-nothing'));

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /unknown screen 9-nothing/);
    assert.match(run.log, /::error::9-nothing has no shot in any orientation/);
});

test('inner shots: the output says that a person checks the ages picture for a price', () => {
    const run = innerShots({}, few('6-ages'));

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /6-ages: a person must check this picture for a price/);
});

test('inner shots: after a simulator drop the phone is booted and turned again, and the screen is taken once more', () => {
    const run = innerShots({ dropped: '^LANDSCAPE_LEFT .*-page 1' }, few('1-picture'));

    assert.equal(run.status, 0, run.log);
    assert.equal(run.count('xcrun simctl boot '), 1);
    assert.equal(run.count('maestro test'), 3);
    assert.deepEqual(run.pictures, shotsOf(['1-picture']));
});

test('inner shots: a screen that keeps moving is taken with a warning', () => {
    const run = innerShots({ moving: 'yes' }, few('1-picture'));

    assert.equal(run.status, 0, run.log);
    assert.match(run.log, /::warning::the screen still changes/);
    assert.deepEqual(run.pictures, shotsOf(['1-picture']));
});

test('inner shots: with no time left no screen is started, and the run fails', () => {
    const run = innerShots({}, { INNER_BUDGET_SECONDS: '200' });

    assert.equal(run.status, 1, run.log);
    assert.match(run.log, /1-picture in PORTRAIT and the screens after it are not taken/);
    assert.deepEqual(run.pictures, []);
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
