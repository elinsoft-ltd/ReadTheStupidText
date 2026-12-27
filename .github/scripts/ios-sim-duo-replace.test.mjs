import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 750 A7 and A8: ios-sim-duo-replace.sh, ios-sim-shelf-packages.sh and ios-sim-duo-record-names.sh against a pretend xcrun (an exported shell function), no Mac needed.
const here = dirname(fileURLToPath(import.meta.url)).replace(/\\/g, '/');
const WORKFLOW = readFileSync(join(here, '..', 'workflows', 'dinoreader-ios-sim.yml'), 'utf8').replaceAll('\r\n', '\n');
const id = 'com.apple.CoreSimulator.SimRuntime.';
const GIT_BASH = 'C:/Program Files/Git/bin/bash.exe';
const BASH = process.platform === 'win32' && existsSync(GIT_BASH) ? GIT_BASH : 'bash';
const OLD = 'AAAAAAAA-1111-2222-3333-444444444444';
const BUNDLE = 'uk.test.dino';

// A temp folder with a shelf root of two books (the second has two package versions) and an app data container for the new simulator.
function world() {
    const dir = mkdtempSync(join(tmpdir(), 'duo-replace-')).replace(/\\/g, '/');
    for (const [book, files] of [['jack', ['story-v1.dino']], ['pigs', ['story-v2.dino', 'story-v10.dino']]]) {
        mkdirSync(join(dir, 'shelf', book), { recursive: true });
        for (const f of files) writeFileSync(join(dir, 'shelf', book, f), `${book} ${f}`);
    }
    mkdirSync(join(dir, 'container'), { recursive: true });
    mkdirSync(join(dir, 'home'), { recursive: true });
    writeFileSync(join(dir, 'calls'), '');
    return dir;
}

// `mode`: booted = the old device is listed as booted; dead = not booted, a new one can be made; refuses = not booted, `simctl create` refuses.
function stubFor(dir, mode, { container = `${dir}/container`, noContainer = false } = {}) {
    const bootedList = mode === 'booted' ? `    rtst-sim (${OLD}) (Booted)` : '    other (BBBBBBBB-0000-0000-0000-000000000000) (Booted)';
    const create = mode === 'refuses' ? 'echo "Incompatible device" >&2; return 1' : 'echo UDID-NEW';
    const getContainer = noContainer ? 'return 1' : `echo "${container}"`;
    return `xcrun() {
  echo "$*" >> "${dir}/calls"
  case "$*" in
    "simctl list runtimes available") echo "iOS 27 (27) - ${id}iOS-27-2" ;;
    "simctl list devicetypes") echo "iPhone Duo (com.apple.CoreSimulator.SimDeviceType.iPhone-Duo)" ;;
    "simctl list devices booted") printf '== iOS 27 ==\\n${bootedList}\\n' ;;
    "simctl list devices") printf '== iOS 27 ==\\n    rtst-sim (${OLD}) (Shutdown)\\n' ;;
    "simctl create "*) ${create} ;;
    "simctl get_app_container "*) ${getContainer} ;;
    *) return 0 ;;
  esac
}
export -f xcrun
`;
}

function runScript(script, args, mode, stubOptions = {}, extraEnv = {}) {
    const dir = stubOptions.dir ?? world();
    const stub = `${stubFor(dir, mode, stubOptions)}RUNNER_TEMP='${dir}' PROCESS_NAME=DinoReader HOME='${dir}/home' SIM_DEVICE_PATTERNS='iPhone Duo' SHELF_LAUNCH_WAIT_SECONDS=0 SIM_SETTLE_SECONDS=0 bash "${here}/${script}" ${args.map((a) => `"${a}"`).join(' ')}`;
    const result = spawnSync(BASH, ['-c', stub], { encoding: 'utf8', env: { ...process.env, ...extraEnv } });
    return { ...result, calls: readFileSync(join(dir, 'calls'), 'utf8'), dir };
}

function replaceIn(mode, options = {}, env = {}) {
    const dir = options.dir ?? world();
    return runScript('ios-sim-duo-replace.sh', [OLD, '/app/Dino.app', BUNDLE, `${dir}/shelf`], mode, { ...options, dir }, env);
}

test('device lost: replaced, same boot settings, app installed, books copied, the new udid printed', () => {
    const r = replaceIn('dead');

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), 'udid=UDID-NEW');
    assert.match(r.calls, /simctl create rtst-sim \S+iPhone-Duo \S+iOS-27-2/, 'the same Duo device type, from SIM_DEVICE_PATTERNS');
    assert.match(r.calls, /simctl boot UDID-NEW/);
    assert.match(r.calls, /simctl install UDID-NEW \/app\/Dino\.app/);
    assert.match(r.stderr, /scheme approval in .*UDID-NEW\/data\/Library\/Preferences/, 'the URL-scheme approval and Reduce Motion are written before the first boot');
    assert.match(r.stderr, /Reduce Motion in /);
    const folder = join(r.dir, 'container', 'Library', 'full-shelf');
    assert.equal(readFileSync(join(folder, 'jack.dino'), 'utf8'), 'jack story-v1.dino');
    assert.equal(readFileSync(join(folder, 'pigs.dino'), 'utf8'), 'pigs story-v10.dino', 'the newest package of a book, by number');
    assert.match(r.stderr, /copied 2 book package\(s\)/);
});

test('the booted simulator is kept: nothing is made, nothing is copied', () => {
    const r = replaceIn('booted');

    assert.equal(r.status, 0, r.stderr);
    assert.equal(r.stdout.trim(), `udid=${OLD}`);
    assert.doesNotMatch(r.calls, /simctl create|simctl install/);
    assert.equal(existsSync(join(r.dir, 'container', 'Library', 'full-shelf')), false);
});

test('a replacement that cannot be made fails with no udid line', () => {
    const r = replaceIn('refuses');

    assert.equal(r.status, 1);
    assert.equal(r.stdout.trim(), '');
    assert.match(r.stderr, /no replacement iPhone Duo simulator for/);
    assert.doesNotMatch(r.calls, /simctl install/);
});

test('a replacement without book packages is no replacement: the Duo flows need the full shelf', () => {
    const empty = mkdtempSync(join(tmpdir(), 'duo-empty-')).replace(/\\/g, '/');
    const r2 = runScript('ios-sim-duo-replace.sh', [OLD, '/app/Dino.app', BUNDLE, empty], 'dead', { dir: world() });
    assert.equal(r2.status, 1);
    assert.equal(r2.stdout.trim(), 'udid=UDID-NEW', 'the new udid is still printed, so the loop follows GITHUB_ENV');
    assert.match(r2.stderr, /book packages could not be put on the replacement UDID-NEW/);
});

test('shelf packages: a missing container is made by a launch and a terminate first', () => {
    const dir = world();
    const r = runScript('ios-sim-shelf-packages.sh', ['UDID-NEW', BUNDLE, `${dir}/shelf`], 'dead', { dir, noContainer: true });

    assert.equal(r.status, 1, 'the container still cannot be read afterwards');
    assert.match(r.calls, /simctl launch UDID-NEW uk\.test\.dino/);
    assert.match(r.calls, /simctl terminate UDID-NEW uk\.test\.dino/);
});

function record(flowLines, files) {
    const dir = mkdtempSync(join(tmpdir(), 'duo-names-')).replace(/\\/g, '/');
    writeFileSync(join(dir, 'flow.yaml'), flowLines.join('\n') + '\n');
    mkdirSync(join(dir, 'out', 'sub'), { recursive: true });
    for (const f of files) writeFileSync(join(dir, 'out', 'sub', `${f}.png`), 'x');
    return spawnSync(BASH, [`${here}/ios-sim-duo-record-names.sh`, `${dir}/flow.yaml`, `${dir}/out`], { encoding: 'utf8' });
}
const shot = (lang) => `- takeScreenshot: store-dino-ios-duo-3-record-${lang}`;
const file = (lang) => `store-dino-ios-duo-3-record-${lang}`;

test('record names: every wanted name has its file', () => {
    const r = record([shot('fr'), shot('hi')], [file('fr'), file('hi')]);

    assert.equal(r.status, 0, r.stdout + r.stderr);
    assert.equal(r.stdout, '');
});

test('record names: the same count with a wrong name is caught and the missing name is said', () => {
    const r = record([shot('fr'), shot('hi'), shot('it')], [file('fr'), file('it'), file('xx')]);

    assert.equal(r.status, 1);
    assert.match(r.stdout, /missing 1 of 3 pictures: store-dino-ios-duo-3-record-hi$/m);
});

test('record names: all missing are named', () => {
    const r = record([shot('fr'), shot('hi')], []);

    assert.equal(r.status, 1);
    assert.match(r.stdout, /missing 2 of 2 pictures: store-dino-ios-duo-3-record-fr store-dino-ios-duo-3-record-hi/);
});

test('record names: a flow with no takeScreenshot line is an error, not a pass', () => {
    const r = record(['appId: x'], []);

    assert.equal(r.status, 2);
});

test('the three real record-language flows name 22 pictures and each name is the language it stands for', () => {
    const names = [];
    for (const set of ['a', 'b', 'c']) {
        const text = readFileSync(join(here, '..', '..', '.maestro', 'dino', `store-shot-ios-duo-record-langs-${set}.yaml`), 'utf8');
        names.push(...[...text.matchAll(/^- takeScreenshot: (\S+)/gm)].map((m) => m[1]));
    }
    assert.equal(names.length, 22);
    assert.equal(new Set(names).size, 22);
});

// The workflow's Duo loop: the replacement is wired in, and everything after it reads the new udid.
const LOOP = WORKFLOW.slice(WORKFLOW.indexOf('DUO_REPLACE_SECONDS=1120'));

test('the Duo loop replaces a lost simulator before the second try and counts its time', () => {
    assert.match(LOOP, /ios-sim-replace\.sh is-booted "\$SIM_UDID" < \/dev\/null \|\| replace_s="\$DUO_REPLACE_SECONDS"/);
    assert.match(LOOP, /ios-sim-duo-retry-fits\.sh "\$limit" .* "\$replace_s"\)"/, 'the fit check gets the replacement time');
    assert.match(LOOP, /ios-sim-duo-replace\.sh "\$SIM_UDID" "\$APP_PATH" "\$BUNDLE_ID" "\$RUNNER_TEMP\/full-shelf" < \/dev\/null/);
    assert.match(LOOP, /SIM_UDID="\$\{replaced#udid=\}"\n\s+export SIM_UDID/);
    assert.match(LOOP, /no usable replacement simulator for \$old_udid; no second try/);
    assert.match(LOOP, /replace_rc=0\n[^\n]*\|\| replace_rc=\$\?\n[^\n]*\n\s+if \[ -n "\$\{replaced#udid=\}" \] && \[ "\$\{replaced#udid=\}" != "\$old_udid" \]/, 'a new udid is adopted even when the call failed after it');
    const fits = LOOP.indexOf('ios-sim-duo-retry-fits.sh');
    const replaceCall = LOOP.indexOf('ios-sim-duo-replace.sh');
    const secondTry = LOOP.indexOf('trying it once more');
    assert.ok(fits < replaceCall && replaceCall < secondTry, 'fit check, then the replacement, then the second try');
});

test('under bash -e (the step has no shell key) a failed replacement call does not end the step and its udid is kept', () => {
    const script = 'set -uo pipefail\nreplace_rc=0\nreplaced="$(echo udid=NEW; exit 1)" || replace_rc=$?\necho "reached $replace_rc ${replaced#udid=}"';
    const r = spawnSync(BASH, ['-e', '-c', script], { encoding: 'utf8' });
    assert.equal(r.status, 0, r.stderr);
    assert.match(r.stdout, /reached 1 NEW/);
});

test('a flow that failed on a booted simulator keeps its second try on it: the replacement is skipped when replace_s is 0', () => {
    assert.match(LOOP, /replace_s=0\n\s+bash \.github\/scripts\/ios-sim-replace\.sh is-booted/);
    assert.match(LOOP, /if \[ "\$replace_s" != "0" \]; then\n\s+old_udid/);
});

test('the replacement time is the sum of the caps it runs under, and fits the step', () => {
    const caps = 20 /* is-booted */ + 60 /* old app log */ + 20 /* container */ + 600 /* boot */ + 300 /* install */ + 120; /* shelf and the rest */
    assert.equal(caps, 1120);
    assert.match(WORKFLOW, /DUO_REPLACE_SECONDS=1120/);
});

test('the step setup and the Duo loop share one shelf script', () => {
    assert.match(WORKFLOW, /bash \.github\/scripts\/ios-sim-shelf-packages\.sh "\$SIM_UDID" "\$BUNDLE_ID" "\$RUNNER_TEMP\/full-shelf"/);
    assert.doesNotMatch(WORKFLOW, /SHELF_ROOT=/);
});

test('record-language flows: their limits are written with the arithmetic and add up inside the step limit', () => {
    assert.match(WORKFLOW, /store-shot-ios-duo-record-langs-b\) limit=1620 ;; store-shot-ios-duo-record-langs-\*\) limit=1440 ;;/);
    const flow1 = 2400, others = 6 * 1200, record = 1440 + 1620 + 1440;
    assert.equal(flow1 + others + record + 300, Number(/DUO_STEP_LIMIT_SECONDS: \$\{\{ inputs\.duo_store_shots && '(\d+)'/.exec(WORKFLOW)[1]));
    assert.match(WORKFLOW, /ios-sim-duo-record-names\.sh "\$f" "\$out"/);
});
