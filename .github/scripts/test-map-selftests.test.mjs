// Slice 699 part E: the self-tests of tools-selftests.yml run as several groups of .claude/test-map.json (one group passed test-map.mjs's 10-minute cap).
// Together the groups must run every step the single run did, in every shell of the matrix.
// Slice 726 part A: the lines pick the pwsh groups only; the powershell groups run by name or on GitHub.
// Slice 726 part B: a line picks only the groups whose tests read its files, and the table READERS below names the reader of each.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { matches as pathMatches, pick, trackedFiles } from './test-map.mjs';

const read = (path) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8').replace(/\r\n/g, '\n');
const list = JSON.parse(read('.claude/test-map.json'));
const workflow = read('.github/workflows/tools-selftests.yml');

const PREFIX = 'tools-selftests-';
const COMMAND = /^pwsh -NoProfile -File tools\/run-selftests-ci-form\.ps1 -Shell (pwsh|powershell) -Only (\S+)$/;
// The steps run-selftests-ci-form.ps1 cannot reproduce (Get-StepSkipReason). A new one must be added here on purpose: no group runs it.
const NOT_REPRODUCED = ['Install ffmpeg', 'Cloud .NET SDK hook self-tests', 'Dino content store self-tests'];

const job = workflow.slice(workflow.indexOf('\n  selftests:\n'));
const shells = job.match(/shell: \[([^\]]+)\]/)[1].split(',').map((s) => s.trim());
// Slice 761: the one `if:` of a self-test step (the form tools/run-selftests-ci-form.ps1 accepts): the step runs when `scope` picked its group.
const GROUP_IF = /^\$\{\{ contains\(needs\.scope\.outputs\.(selftestgroups|slowgroups|toolgroups), ' ([a-z0-9-]+) '\) \}\}$/;
const stepsOf = (text) =>
    text
        .split(/^ {6}- /m)
        .slice(1)
        .map((part) => {
            const ifValue = part.match(/^ {8}if: (.*)$/m)?.[1];
            return {
                exempt: /^ {8}(env|shell|working-directory):/m.test(part) || /^(?: {8})?run: [|>]/m.test(part),
                name: part.match(/^name: (.*)$/m)?.[1] ?? '',
                run: part.match(/^(?: {8})?run: (.*)$/m)?.[1],
                ifValue,
                skipped: /^ {8}(env|shell|working-directory):/m.test(part) || /^(?: {8})?run: [|>]/m.test(part) || (ifValue !== undefined && !GROUP_IF.test(ifValue)),
            };
        })
        .filter((step) => step.run !== undefined);
const steps = stepsOf(job);

// A group's command is one run of the script, or several joined with && (all in one shell).
const groups = Object.entries(list.groups)
    .filter(([name]) => name.startsWith(PREFIX))
    .map(([name, def]) => {
        const runs = def.command.split(' && ').map((part) => part.match(COMMAND));
        assert.ok(runs.every(Boolean), `${name}: every part of the command must be run-selftests-ci-form.ps1 with -Shell and -Only`);
        assert.equal(new Set(runs.map((run) => run[1])).size, 1, `${name}: one shell per group`);
        return { name, shell: runs[0][1], onlys: runs.map((run) => run[2]) };
    });
// The same substring rule as the script's -Only (command or step name).
const selects = (only, step) => step.run.includes(only) || step.name.includes(only);
const matches = (group, step) => group.onlys.some((only) => selects(only, step));

test('every self-test step runs in exactly one group for each shell of the workflow', () => {
    const wrong = [];
    for (const step of steps.filter((s) => !s.skipped)) {
        for (const shell of shells) {
            // One entry per run of the script that selects the step, so a step picked twice inside one chain shows too.
            const covering = groups.filter((g) => g.shell === shell).flatMap((g) => g.onlys.filter((only) => selects(only, step)).map(() => g.name));
            if (covering.length !== 1) wrong.push(`${step.run} [${shell}]: ${covering.join(', ') || 'no group'}`);
        }
    }
    assert.deepEqual(wrong, []);
});

test('every run of the script in a group selects at least one step', () => {
    // The script exits 2 when nothing matches.
    const empty = groups.flatMap((g) => g.onlys.filter((only) => !steps.some((s) => !s.skipped && selects(only, s))).map((only) => `${g.name}: ${only}`));
    assert.deepEqual(empty, []);
});

test('only the known steps are left out of the local run', () => {
    assert.deepEqual(steps.filter((s) => s.skipped).map((s) => s.name), NOT_REPRODUCED);
});

const selfTestGroupsOf = (line) => (line.run ?? line.add ?? line.only ?? []).filter((g) => g.startsWith(PREFIX)).sort();
const namesOfShell = (shell) => groups.filter((g) => g.shell === shell).map((g) => g.name).sort();
// Slice 726 A2: the one line that names the powershell groups, so `check` finds each of them used. Its path is no file, so nothing ever picks them.
const namesPowershell = (line) => selfTestGroupsOf(line).some((g) => g.endsWith('-powershell'));
const pickingLines = list.rules.filter((line) => selfTestGroupsOf(line).length && !namesPowershell(line));

const EVERY_FOLDER = ['desktop-vm', 'emulator-build', 'emulator-lint', 'emulator-lintselftest', 'emulator-nobuild', 'emulator-rest', 'phone', 'phonerun', 'root', 'scan'];
const inPwsh = (folders) => folders.map((folder) => `${PREFIX}${folder}-pwsh`).sort();
const everyGroup = (reader) => Object.fromEntries(EVERY_FOLDER.map((folder) => [folder, reader]));

const SCAN = 'tools/test-switch-param-assign.ps1:69'; // reads every script under tools/
const RUNNER = 'tools/run-selftests-ci-form.ps1:28'; // the script every self-test group's command runs
const LINT = { 'emulator-lint': 'tools/emulator/lint-flows.ps1:30', 'emulator-lintselftest': 'tools/emulator/test-lint-flows.ps1:176' }; // read every flow
const DINO_FLOW = { ...LINT, 'emulator-rest': 'tools/emulator/test-contact-sheet.ps1:50' };
const PLANNED_ON_PHONE = 'tools/phone/test-run-flows.ps1:203';
// Not a reader but the owner's rule (Slice 726 B5): build-cache.ps1 keeps every emulator family, also the ones that load it from nowhere.
const B5_RULE = 'docs/plan/slices/726-changed-tools-file-runs-only-tests-that-read-it.md:1';

// Slice 726 B4: every line that picks a self-test group -> each group it must name, with the reader (file:line) that needs it.
// Adding a group to a line means naming its reader here; a group with no reader does not belong on the line.
const READERS = {
    'PSScriptAnalyzerSettings.psd1': { phone: 'tools/phone/test-phone-leftovers.ps1:661' },
    '.github/workflows/tools-selftests.yml': { root: 'tools/test-run-selftests-ci-form.ps1:81', scan: 'tools/test-switch-param-assign.ps1:87' },
    '.github/scripts/ship-targets.mjs': { root: 'tools/test-targets.ps1:75' },
    '.github/scripts/test-map.mjs': { root: 'tools/test-targets.ps1:167' },
    '.claude/test-map.json': { root: 'tools/test-test-targets.ps1:39' },

    'tools/run-selftests-ci-form.ps1': everyGroup(RUNNER),
    'tools/detached-process.ps1': everyGroup('tools/emulator/speed.ps1:2'),
    'tools/lease-common.ps1': {
        'emulator-build': 'tools/emulator/common.ps1:4',
        'emulator-lint': 'tools/emulator/common.ps1:4',
        'emulator-lintselftest': 'tools/emulator/common.ps1:4',
        'emulator-nobuild': 'tools/emulator/common.ps1:4',
        'emulator-rest': 'tools/emulator/common.ps1:4',
        phone: 'tools/phone/common.ps1:289',
        phonerun: 'tools/phone/common.ps1:289',
        root: 'tools/emulator/common.ps1:4',
        scan: SCAN,
    },
    'tools/path-length.ps1': {
        'emulator-build': 'tools/emulator/build-cache.ps1:6',
        'emulator-nobuild': 'tools/emulator/build-cache.ps1:6',
        phone: 'tools/phone/common.ps1:836',
        phonerun: 'tools/phone/run-checks.ps1:68',
        scan: SCAN,
    },
    'tools/rtst-maintenance.ps1': {
        'emulator-nobuild': 'tools/emulator/install-debug.ps1:21',
        'emulator-rest': 'tools/emulator/store-captions.ps1:28',
        phone: 'tools/phone/test-phone-leftovers.ps1:479',
        phonerun: 'tools/phone/run-checks.ps1:64',
        scan: SCAN,
    },
    'tools/recording-lock.ps1': { root: 'tools/test-recording-lock.ps1:21', scan: SCAN },
    'tools/pc-lock-check.ps1': { ...everyGroup('tools/emulator/activity.ps1:9'), 'desktop-vm': 'tools/desktop-vm/_common.ps1:6', scan: SCAN },
    'tools/test-targets.ps1': { root: 'tools/test-test-targets.ps1:8', scan: SCAN },
    'tools/test-*.ps1': { root: 'tools/test-test-targets.ps1:8', scan: SCAN },
    'tools/test-switch-param-assign.ps1': { scan: SCAN },

    'tools/desktop-vm/**': {
        'desktop-vm': 'tools/desktop-vm/test-check-dryrun.ps1:58',
        root: 'tools/test-recording-lock.ps1:124',
        'emulator-rest': 'tools/emulator/test-worktree-mark.ps1:47',
        phone: 'tools/phone/test-phone-leftovers.ps1:642',
        scan: SCAN,
    },
    'tools/desktop-vm/checks/**': { 'desktop-vm': 'tools/desktop-vm/test-check-dryrun.ps1:58', root: 'tools/test-recording-lock.ps1:135', scan: SCAN },
    'tools/phone/**': {
        phone: 'tools/phone/test-phone-lib.ps1:293',
        phonerun: 'tools/phone/test-run-checks.ps1:8',
        'emulator-rest': 'tools/emulator/test-jdk-pick.ps1:96',
        scan: SCAN,
    },
    'tools/phone/fixtures/*.txt': { phone: 'tools/phone/test-timing.ps1:14', phonerun: 'tools/phone/test-run-checks.ps1:304' },
    'src/Dino/DinoReader.App/Resources/Raw/testbooks/*.dino': { phonerun: 'tools/phone/test-run-checks.ps1:696' },
    'tools/rtst/**': { scan: SCAN },
    'tools/crashes/*.ps1': { scan: SCAN },
    'tools/crashes/stub-server.mjs': { 'emulator-rest': 'tools/emulator/test-need-stubs.ps1:42' },
    'tools/dino/**/*.ps1': { scan: SCAN },
    'tools/dino/picture-log.ps1': { scan: SCAN },
    'tools/dino/picture-review-copy.ps1': { scan: SCAN },

    'tools/emulator/common.ps1': {
        'emulator-build': 'tools/emulator/test-build-prune.ps1:8',
        'emulator-lint': 'tools/emulator/lint-flows.ps1:39',
        'emulator-lintselftest': 'tools/emulator/test-lint-flows.ps1:7',
        'emulator-nobuild': 'tools/emulator/test-no-build.ps1:8',
        'emulator-rest': 'tools/emulator/test-speed.ps1:7',
        phonerun: 'tools/phone/test-run-flows.ps1:8',
        root: 'tools/test-pc-lock-check.ps1:19',
        scan: 'tools/emulator/test-build-key.ps1:9',
    },
    'tools/emulator/build-cache.ps1': {
        'emulator-build': 'tools/emulator/test-build-prune.ps1:9',
        'emulator-lint': B5_RULE,
        'emulator-lintselftest': B5_RULE,
        'emulator-nobuild': 'tools/emulator/test-no-build.ps1:9',
        'emulator-rest': B5_RULE,
        phonerun: 'tools/phone/run-checks.ps1:68',
        scan: 'tools/emulator/test-build-key.ps1:10',
    },
    'tools/emulator/activity.ps1': {
        'emulator-build': 'tools/emulator/common.ps1:2',
        'emulator-lint': 'tools/emulator/common.ps1:2',
        'emulator-lintselftest': 'tools/emulator/common.ps1:2',
        'emulator-nobuild': 'tools/emulator/common.ps1:2',
        'emulator-rest': 'tools/emulator/common.ps1:2',
        phone: 'tools/phone/common.ps1:267',
        phonerun: 'tools/phone/common.ps1:267',
        root: 'tools/recording-lock.ps1:6',
        scan: SCAN,
    },
    'tools/emulator/start-warm.ps1': { root: 'tools/test-pc-lock-check.ps1:160', scan: SCAN },   // Slice 750 part B: the self-test parses it and runs two of its functions and its last two statements
    'tools/emulator/speed.ps1': everyGroup(RUNNER),
    'tools/emulator/dialog-guard.ps1': everyGroup('tools/emulator/speed.ps1:3'),
    'tools/emulator/run-flows.ps1': {
        'emulator-nobuild': 'tools/emulator/test-no-build.ps1:46',
        'emulator-rest': 'tools/emulator/test-activity.ps1:144',
        phonerun: 'tools/phone/test-run-flows.ps1:285',
        scan: 'tools/emulator/test-build-key.ps1:252',
    },
    'tools/emulator/install-debug.ps1': {
        'emulator-nobuild': 'tools/emulator/test-no-build.ps1:56',
        phone: 'tools/phone/test-phone-leftovers.ps1:641',
        scan: 'tools/emulator/test-build-key.ps1:250',
    },
    'tools/emulator/lint-flows.ps1': {
        'emulator-lint': '.github/workflows/tools-selftests.yml:649',
        'emulator-lintselftest': 'tools/emulator/test-lint-flows.ps1:8',
        'emulator-nobuild': 'tools/emulator/run-flows.ps1:101',
        scan: SCAN,
    },
    'tools/emulator/auto-apps.ps1': { 'emulator-nobuild': 'tools/emulator/run-flows.ps1:74', 'emulator-rest': 'tools/emulator/test-auto-apps.ps1:7', scan: SCAN },
    'tools/emulator/run-budget.ps1': { 'emulator-nobuild': 'tools/emulator/run-flows.ps1:71', 'emulator-rest': 'tools/emulator/test-budget.ps1:11', scan: SCAN },
    'tools/emulator/budget-watchdog.ps1': { 'emulator-rest': 'tools/emulator/test-budget.ps1:187', scan: SCAN },
    'tools/emulator/need-stubs.ps1': { 'emulator-nobuild': 'tools/emulator/run-flows.ps1:76', 'emulator-rest': 'tools/emulator/test-need-stubs.ps1:8', scan: SCAN },
    'tools/emulator/layout-check.lib.ps1': { 'emulator-nobuild': 'tools/emulator/run-flows.ps1:77', 'emulator-rest': 'tools/emulator/test-layout-check.ps1:6', scan: SCAN },
    'tools/emulator/layout-check.ps1': { 'emulator-rest': 'tools/emulator/test-layout-check.ps1:90', scan: SCAN },
    'tools/emulator/contact-sheet.ps1': { 'emulator-rest': 'tools/emulator/test-contact-sheet.ps1:6', scan: SCAN },
    'tools/emulator/store-captions.ps1': { 'emulator-rest': 'tools/emulator/test-store-captions.ps1:6', scan: SCAN },
    'tools/emulator/store-frames.ps1': { 'emulator-rest': 'tools/emulator/store-captions.ps1:51', scan: SCAN },
    'tools/emulator/store-screenshots.ps1': { 'emulator-rest': 'tools/emulator/test-store-screenshots.ps1:6', scan: SCAN },
    'tools/emulator/store-size-check.ps1': { 'emulator-rest': 'tools/emulator/test-store-size-check.ps1:6', scan: SCAN },
    'tools/emulator/reset-dino-language.ps1': { 'emulator-rest': 'tools/emulator/test-reset-dino-language.ps1:6', scan: SCAN },
    'tools/emulator/*.ps1': { scan: SCAN },
    'tools/emulator/test-*.ps1': { 'emulator-rest': 'tools/emulator/test-speed.ps1:7', scan: SCAN },
    'tools/emulator/test-build-prune.ps1': { 'emulator-build': 'tools/emulator/test-build-prune.ps1:8', scan: SCAN },
    'tools/emulator/test-lint-flows.ps1': { 'emulator-lintselftest': 'tools/emulator/test-lint-flows.ps1:7', scan: SCAN },
    'tools/emulator/test-no-build.ps1': { 'emulator-nobuild': 'tools/emulator/test-no-build.ps1:8', scan: SCAN },
    'tools/emulator/test-build-key.ps1': { scan: SCAN },
    'tools/emulator/test-download-hold.ps1': { scan: SCAN },
    'tools/emulator/screenshot-frames.json': {
        'emulator-lint': 'tools/emulator/lint-flows.ps1:32',
        'emulator-lintselftest': 'tools/emulator/lint-flows.ps1:32',
        'emulator-rest': 'tools/emulator/test-contact-sheet.ps1:43',
    },
    'tools/emulator/fixtures/**': { 'emulator-lintselftest': 'tools/emulator/test-lint-flows.ps1:9' },
    'tools/emulator/fixtures/*.txt': { 'emulator-rest': 'tools/emulator/test-speed.ps1:104' },

    '.maestro/dino/*.yaml': DINO_FLOW,
    '.maestro/dino/store-shot-ios-*video*.yaml': DINO_FLOW,
    '.maestro/dino/paid-books.yaml': { ...DINO_FLOW, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/store-payment-required.yaml': { ...DINO_FLOW, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/store-restore.yaml': { ...DINO_FLOW, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/subscription.yaml': { ...DINO_FLOW, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/helpers/*.yaml': LINT,
    '.maestro/dino/helpers/ios-hook.yaml': { ...LINT, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/helpers/ios-text-card-language.yaml': { ...LINT, 'emulator-rest': 'tools/emulator/test-contact-sheet.ps1:50' },
    '.maestro/dino/helpers/open-store-book.yaml': { ...LINT, phonerun: PLANNED_ON_PHONE },
    '.maestro/dino/needs-file/*.yaml': LINT,
    '.maestro/dino/needs-file/store-shot-*.yaml': { ...LINT, 'emulator-rest': 'tools/emulator/test-store-screenshots.ps1:33' },
    '.maestro/dino/report-problem-stub.mjs': { 'emulator-rest': 'tools/emulator/test-need-stubs.ps1:42' },
    '.maestro/rtst/*.yaml': { ...LINT, phonerun: 'tools/phone/test-run-flows.ps1:136' },
    '.maestro/rtst/needs-file/*.yaml': LINT,
};
const REPO_ROOT = fileURLToPath(new URL('../../', import.meta.url));

test('Slice 726 B4: a line names exactly the self-test groups the READERS table justifies', () => {
    assert.deepEqual(pickingLines.map((line) => line.path).sort(), Object.keys(READERS).sort(), 'the lines that pick a self-test group and the rows of READERS');
    const wrong = [];
    for (const line of pickingLines) {
        const named = selfTestGroupsOf(line);
        const justified = inPwsh(Object.keys(READERS[line.path]));
        for (const group of named.filter((g) => !justified.includes(g))) wrong.push(`${line.path}: ${group} has no reader in READERS`);
        for (const group of justified.filter((g) => !named.includes(g))) wrong.push(`${line.path}: ${group} is missing`);
    }
    assert.deepEqual(wrong, []);
});

test('Slice 726 B4: every reader named in READERS is a line of a file that exists', () => {
    const readers = new Set(Object.values(READERS).flatMap((row) => Object.values(row)));
    const stale = [...readers].filter((reader) => {
        const [, file, number] = reader.match(/^(.+):(\d+)$/) ?? [];
        return !file || !existsSync(`${REPO_ROOT}${file}`) || !read(file).split('\n')[number - 1]?.trim();
    });
    assert.deepEqual(stale, []);
});

// Slice 750 K2: a cited line must still refer to the file it is cited for. Three ways it may:
//  - it names the file (its name, or the folder or glob's literal start), compared without punctuation and case ("shipTargets" for ship-targets.mjs);
//  - the reader walks a folder: the cited file lies in the folder of a `/**` or `*` path and the line reads `$PSScriptRoot` or `Get-ChildItem`;
//  - the citation is one of the SHARED lines (a reader of every script or every flow) or an INDIRECT one, each with its reason.
const squash = (text) => text.toLowerCase().replace(/[^a-z0-9]/g, '');
const SHARED = {
    [SCAN]: /Get-ChildItem \$toolsRoot -Recurse/,
    [RUNNER]: /Join-Path \$PSScriptRoot '/,
    [LINT['emulator-lint']]: /\.maestro/,
    [LINT['emulator-lintselftest']]: /\.maestro/,
    [DINO_FLOW['emulator-rest']]: /\.maestro\\dino/,
    [PLANNED_ON_PHONE]: /store-restore/,
    [B5_RULE]: /Slice 726/,
};
const INDIRECT = {
    'tools/phone/run-checks.ps1:68': 'loads build-cache.ps1, which loads path-length.ps1 (build-cache.ps1:6)',
    'tools/emulator/test-need-stubs.ps1:42': 'checks the script each `# needs:` value names in need-stubs.ps1:8-9 (report-problem-stub.mjs, stub-server.mjs)',
};
function citedLineRefersTo(path, reader, line) {
    if (SHARED[reader]) return SHARED[reader].test(line);
    if (INDIRECT[reader]) return true;
    const parts = path.split('/');
    const base = parts.pop();
    const folder = (parts.at(-1) ?? '').replace(/s$/, '');
    const [, citedFile] = reader.match(/^(.+):\d+$/);
    if (citedFile === path) return true; // a self-test cites its own line
    if (path.includes('*')) {
        const literal = base.split('*')[0];
        if (citedFile.startsWith(`${parts.join('/')}/`) || citedFile.split('/').pop().startsWith(literal) && literal.length > 3) {
            if (/\$PSScriptRoot|Get-ChildItem/.test(line)) return true;
        }
    }
    const tokens = [base.replace(/\.[^.]+$/, ''), base.split('*')[0].replace(/\.[^.]+$/, ''), folder].map(squash).filter((token) => token.length >= 4);
    return tokens.some((token) => squash(line).includes(token));
}

test('Slice 750 K2: every reader line still names the file it is cited for, or is a shared or indirect reader', () => {
    const wrong = [];
    for (const [path, row] of Object.entries(READERS)) {
        for (const [group, reader] of Object.entries(row)) {
            const [, file, number] = reader.match(/^(.+):(\d+)$/);
            const line = read(file).split('\n')[number - 1];
            if (!citedLineRefersTo(path, reader, line)) wrong.push(`${path} [${group}] ${reader}: ${line.trim().slice(0, 80)}`);
        }
    }
    assert.deepEqual(wrong, []);
    // The check can fail: a line that names nothing of the file is refused.
    assert.equal(citedLineRefersTo('tools/emulator/run-budget.ps1', 'tools/emulator/run-flows.ps1:60', '# Past the budget every error is the watchdog'), false);
});

test('Slice 726 C4: a file in a new folder under tools/ or .maestro/ selects no group, and pick exits 1 naming it', () => {
    assert.deepEqual(list.rules.filter((line) => ['tools/**', '.maestro/**'].includes(line.path)), [], 'a catch-all line is back');
    const files = ['tools/newfolder/x.ps1', '.maestro/newfolder/a.yaml', '.maestro/dino/newfolder/a.yaml'];
    const run = spawnSync(process.execPath, ['.github/scripts/test-map.mjs', 'pick', '--json', '--files', files.join(',')], { cwd: REPO_ROOT, encoding: 'utf8' });
    assert.equal(run.status, 1, run.stderr);
    const { unknown, groups: selected } = JSON.parse(run.stdout);
    assert.deepEqual({ unknown, selected }, { unknown: files, selected: [] });
});

// `base.sha` can lag the tip the merge commit was built on, so the diff also lists files main deleted since; without
// `--base` `pick` judges "deleted" from origin/main, calls such a file unknown and fails a pull request that never touched it.
test('Slice 726 C3: both pick calls of the scope step judge a deleted file against the base of their diff', () => {
    const scope = workflow.slice(workflow.indexOf('\n        id: scope\n'), workflow.indexOf('\n  reader-schema-selftest:'));
    assert.ok(scope.includes('changed="$(git diff --name-only --no-renames "$BASE" "$GITHUB_SHA")"'), 'the diff of the scope step');
    const picks = scope.match(/test-map\.mjs pick [^\n|>]*/g) ?? [];
    assert.equal(picks.length, 2, 'the pick calls of the scope step');
    assert.deepEqual(picks.filter((call) => !call.includes(' --base "$BASE" ')), []);
});

test('Slice 726 B4: the self-tests that read a whole folder run for every script in it', () => {
    const folders = [
        [/^tools\/.*\.ps1$/, 'scan'],
        [/^tools\/phone\/.*\.ps1$/, 'emulator-rest'],
        [/^tools\/desktop-vm\/checks\/.*\.ps1$/, 'desktop-vm'],
        [/^\.maestro\/.*\.yaml$/, 'emulator-lint'],
        [/^\.maestro\/.*\.yaml$/, 'emulator-lintselftest'],
    ];
    const tracked = trackedFiles(REPO_ROOT);
    for (const [pattern, folder] of folders) {
        const files = tracked.filter((file) => pattern.test(file));
        assert.ok(files.length, String(pattern));
        assert.deepEqual(files.filter((file) => !picked(file).includes(inPwsh([folder])[0])), [], folder);
    }
});

test('Slice 726 A1: the three self-tests that read every script under tools/ are the whole scan group', () => {
    for (const shell of shells) {
        const scan = groups.find((g) => g.name === `${PREFIX}scan-${shell}`);
        assert.ok(scan, `no scan group for ${shell}`);
        const run = steps.filter((s) => !s.skipped && scan.onlys.some((only) => selects(only, s))).map((s) => s.run.match(/test-[\w-]+(?=\.ps1)/)?.[0]);
        assert.deepEqual(run.sort(), ['test-build-key', 'test-duplicate-functions', 'test-switch-param-assign']);
    }
});

test('Slice 726 A2: only one line names the powershell groups, all of them, and it matches no file', () => {
    const naming = list.rules.filter(namesPowershell);
    assert.equal(naming.length, 1, `lines naming a powershell self-test group: ${naming.map((line) => line.path).join(', ')}`);
    const [line] = naming;
    assert.equal(line.optional, true);
    assert.deepEqual([...line.run].sort(), namesOfShell('powershell'));
    const tracked = trackedFiles(fileURLToPath(new URL('../../', import.meta.url)));
    assert.ok(tracked.includes('.claude/test-map.json'));
    assert.deepEqual(tracked.filter((file) => pathMatches(line.path, file)), []);
});

test('Slice 726 A3: a pick of the pwsh groups still starts both shells on GitHub', () => {
    const wanted = workflow.match(/if grep -q '([^']+)' "\$picked_file"(?: \|\| grep -qE '[^']+' "[^"]+")?; then echo "tooling=true"/)?.[1];
    assert.ok(wanted, 'the scope job no longer greps the pick for a self-test group');
    assert.match(job, /^ {4}if: needs\.scope\.outputs\.tooling == 'true'$/m);
    assert.deepEqual([...shells].sort(), ['powershell', 'pwsh']);
    // The scope job greps this same text: `pick --json` prints the result with two spaces of indent.
    const json = (files) => JSON.stringify(pick(list, files), null, 2);
    assert.ok(json(['tools/phone/run-checks.ps1']).includes(wanted));
    assert.deepEqual(picked('tools/phone/run-checks.ps1'), inPwsh(['emulator-rest', 'phone', 'phonerun', 'scan']));
    // (Slice 750 K2: a loop over every picking line stood here; it took only files where the line won and skipped the rest, so it could not fail.)
});

test('Slice 750 L1: the tooling flag ignores the groups that belong to selftests-slow', () => {
    const slow = workflow.match(/slow_groups='([^']+)'/)?.[1];
    assert.ok(slow, 'scope no longer names the slow groups once');
    assert.match(workflow, /grep -vE "\$slow_groups" "\$RUNNER_TEMP\/picked-selftests\.json" > "\$RUNNER_TEMP\/picked-selftests-fast\.json"/);
    assert.match(workflow, /picked_file="\$RUNNER_TEMP\/picked-selftests-fast\.json"/);
    assert.match(workflow, /grep -qE "\$slow_groups" "\$RUNNER_TEMP\/picked-selftests-slow\.json"/);
    // The slow names are exactly the groups the list sends to selftests-slow.
    const names = new RegExp(slow.replace(/^"group": "/, '"').replace(/-$/, '-'));
    assert.ok(names.test('"tools-selftests-scan-pwsh"') && !names.test('"tools-selftests-phone-pwsh"'));
});

test('Slice 750 L1: the Sonos logo script and its test pick tools-node, keeping the Dino suites, and the group runs that test', () => {
    for (const file of ['tools/dino/icon/sonos-logos.test.mjs', 'tools/dino/icon/make-sonos-logos.mjs']) {
        const groups = pick(list, [file]).groups.map((g) => g.group);
        assert.ok(groups.includes('tools-node'), `${file} picks ${groups.join(', ')}`);
        assert.ok(groups.includes('dino-tests-1'), `${file} lost its Dino groups`);
    }
    // The group's command globs tools/**/*.test.mjs, which holds the test.
    assert.match(list.groups['tools-node'].command, /"tools\/\*\*\/\*\.test\.mjs"/);
    assert.ok(existsSync(fileURLToPath(new URL('../../tools/dino/icon/sonos-logos.test.mjs', import.meta.url))));
});

test('Slice 750 L2: a change to the privacy page picks scripts-node (keeping worker-node) and starts release-scripts.yml', () => {
    const groups = pick(list, ['site/dino/privacy.html']).groups.map((g) => g.group);
    assert.ok(groups.includes('scripts-node') && groups.includes('worker-node'), groups.join(', '));
    const releaseScripts = readFileSync(fileURLToPath(new URL('../workflows/release-scripts.yml', import.meta.url)), 'utf8');
    assert.match(releaseScripts, /^ {6}- 'site\/dino\/privacy\.html'$/m);
    // A change to the list alone runs the node tests that read it (Slice 750 L2 item 7).
    assert.ok(pick(list, ['.claude/test-map.json']).groups.some((g) => g.group === 'scripts-node'));
});

// Slice 708: what each changed flow picks, as folders of the groups ('emulator-lint' stands for its pwsh group).
const EVERY_FLOW = ['emulator-lint', 'emulator-lintselftest'];
const everyPicked = (file) => pick(list, [file]).groups.map((g) => g.group).sort();
const picked = (file) => everyPicked(file).filter((g) => g.startsWith(PREFIX));

for (const [file, folders] of [
    ['.maestro/dino/ios-release-stall-spans.yaml', [...EVERY_FLOW, 'emulator-rest']],
    ['.maestro/dino/needs-file/store-shot-phone.yaml', [...EVERY_FLOW, 'emulator-rest']],
    ['.maestro/dino/subscription.yaml', [...EVERY_FLOW, 'emulator-rest', 'phonerun']],
    ['.maestro/dino/helpers/ios-hook.yaml', [...EVERY_FLOW, 'phonerun']],
    ['.maestro/dino/helpers/fold-state.yaml', EVERY_FLOW],
    ['.maestro/rtst/first-run.yaml', [...EVERY_FLOW, 'phonerun']],
]) {
    test(`a change of ${file} picks the self-test groups that read it`, () => {
        assert.deepEqual(picked(file), inPwsh(folders));
    });
}

// Slice 719: the flows come from the files that name them, so a new one that no line sends to its self-test fails here.
const flowFile = (name) => ['', 'needs-file/'].map((folder) => `.maestro/dino/${folder}${name}.yaml`).find((file) => existsSync(`${REPO_ROOT}${file}`));
const notPicking = (names, folder) => names.map((name) => flowFile(name) ?? name).filter((file) => !picked(file).includes(inPwsh([folder])[0]));

test('every flow the screenshot list names picks the self-test that reads that list (Slice 719)', () => {
    const flows = [...new Set(JSON.parse(read('tools/emulator/screenshot-frames.json')).map((shot) => shot.flow))];
    assert.ok(flows.length > 1);
    assert.deepEqual(notPicking(flows, 'emulator-rest'), []);
});

test('every flow the phone self-test plans in its dry run picks that self-test (Slice 719)', () => {
    const flows = read('tools/phone/test-run-flows.ps1').match(/^\$flows = '([^']+)'$/m)?.[1].split(',') ?? [];
    assert.ok(flows.length > 1);
    assert.deepEqual(notPicking(flows, 'phonerun'), []);
});

// Slice 726 part B: every group a changed file picks, not only the self-tests.
for (const [file, groupsPicked] of [
    ['tools/desktop-vm/checks/dino-store.ps1', inPwsh(['desktop-vm', 'root', 'scan'])],
    ['tools/phone/test-run-checks.ps1', inPwsh(['emulator-rest', 'phone', 'phonerun', 'scan'])],
    ['tools/dino/icon/expected-sizes.txt', ['dino-tests-1', 'dino-tests-2', 'dino-tests-3']],
    ['tools/dino/iap-review-screenshot.png', ['scripts-node']],
    ['tools/dino/sound-words-test/requirements.txt', ['shared-sherpa-pins', 'tools-python']],
    ['tools/dino/icon/old-ipa-icon-digests.txt', []],
    ['tools/dino/picture-review-copy.ps1', ['tools-node', ...inPwsh(['scan'])]],
]) {
    test(`Slice 726 B: a change of ${file} picks ${groupsPicked.length} groups`, () => {
        assert.deepEqual(everyPicked(file), groupsPicked);
    });
}

// Slice 633 item 21: tools/dino/premade-audio/test_premade_audio.py reads the real `content/dino/<book>/audio-cast.json` files (PR #2532 merged with that test failing).
// A pin (content.lock) is replaced by the book paths it moved in the scope job, so the audio-cast path is what must pick tools-python; a pin that moves only pictures still runs nothing.
test('Slice 633 item 21: a change of a book\'s audio-cast.json picks tools-python, a picture or a story text does not', () => {
    assert.ok(everyPicked('content/dino/three-little-pigs/audio-cast.json').includes('tools-python'));
    assert.ok(everyPicked('content/dino/a-new-book/audio-cast.json').includes('tools-python'));
    assert.ok(everyPicked('content.lock').includes('tools-python'));
    for (const file of ['content/dino/three-little-pigs/pictures/1.jpg', 'content/dino/three-little-pigs/story.md']) {
        assert.ok(!everyPicked(file).includes('tools-python'), file);
    }
});

test('Slice 633 item 21: the scope job keeps the audio-cast path a pin moved and drops the picture ones', () => {
    const filter = workflow.match(/grep -vE '(\^content\/dino\/\[\^\/\]\+\/\(pictures\/[^']*)' "\$RUNNER_TEMP\/content-lock-paths\.txt"/)?.[1];
    assert.ok(filter, 'the picture filter of the scope step');
    const dropped = new RegExp(filter);
    assert.equal(dropped.test('content/dino/three-little-pigs/audio-cast.json'), false);
    assert.equal(dropped.test('content/dino/three-little-pigs/pictures/1.jpg'), true);
    const moved = ['content/dino/three-little-pigs/audio-cast.json'].filter((file) => !dropped.test(file));
    assert.ok(moved.flatMap(everyPicked).includes('tools-python'));
    assert.ok(moved.length > 0 && !['content/dino/three-little-pigs/pictures/1.jpg'].filter((file) => !dropped.test(file)).length);
});

// Slice 750 K1, K2: files that tests read pick the group that holds those tests.
test('Slice 750: the Alexa package and the store contract fixtures pick worker-node, keeping the groups they had; the flip flow picks the group of IosFlipBaselineGuardTests', () => {
    const groupsOf = (file) => pick(list, [file]).groups.map((g) => g.group);
    assert.ok(groupsOf('alexa/skill-package/interactionModels/custom/en-GB.json').includes('worker-node'));
    assert.ok(groupsOf('alexa/skill-package/skill.json').includes('worker-node'));
    assert.deepEqual(groupsOf('alexa/skill-package/assets/icon.png').filter((g) => g.startsWith('dino-tests')).length, 3, 'the icon keeps the Dino suite');
    assert.ok(groupsOf('alexa/skill-package/assets/icon.png').includes('worker-node'));
    assert.ok(groupsOf('tests/contracts/store/x.json').includes('worker-node'));
    assert.equal(groupsOf('tests/contracts/store/x.json').filter((g) => g.startsWith('dino-tests')).length, 3, 'the fixtures keep the Dino suite');
    assert.ok(groupsOf('.maestro/dino/ios-subscription-flip.yaml').includes('dino-scanners'));
    assert.ok(list.groups['dino-scanners'].command.includes('IosFlipBaseline'), 'the group that holds the class');
    assert.ok(groupsOf('.maestro/dino/notify-ask-unlock.yaml').includes('dino-file-readers'), 'TourUsageAndRemovalTests reads this flow');
    assert.ok(list.groups['dino-file-readers'].command.includes('TourUsageAndRemovalTests'), 'the group that holds the class');
    // Already so before this slice: a change to the list alone, and dinoreader.yml alone, run the guards that read them.
    assert.ok(groupsOf('.claude/test-map.json').includes('scripts-node'));
    assert.ok(groupsOf('.github/workflows/dinoreader.yml').includes('dino-scanners'));
});

// ---- Slice 761 item 5: every self-test step is picked by exactly one group of the list ----
const jobText = (text, name, next) => {
    const from = text.indexOf(`\n  ${name}:\n`);
    return text.slice(from, next ? text.indexOf(`\n  ${next}:\n`) : undefined);
};
const SELFTEST_JOBS = [['selftests', 'selftestgroups', 'selftests-slow'], ['selftests-slow', 'slowgroups', null]];

// The problems of a workflow text: a self-test step with no group, with more than one, with an unknown one, or with one whose command does not select it.
function groupProblems(text) {
    const problems = [];
    for (const [name, output, next] of SELFTEST_JOBS) {
        for (const step of stepsOf(jobText(text, name, next))) {
            if (step.exempt) continue;
            const label = `${name}: ${step.name}`;
            if (step.ifValue === undefined) { problems.push(`${label}: no group`); continue; }
            if ((step.ifValue.match(/contains\(/g) ?? []).length !== 1) { problems.push(`${label}: not exactly one group`); continue; }
            const named = step.ifValue.match(GROUP_IF);
            if (!named) { problems.push(`${label}: condition is not the group form`); continue; }
            if (named[1] !== output) { problems.push(`${label}: reads ${named[1]}, not the ${name} job's ${output}`); continue; }
            const group = groups.find((g) => g.name === `${named[2]}-pwsh`);
            if (!group || !list.groups[`${named[2]}-powershell`]) { problems.push(`${label}: unknown group ${named[2]}`); continue; }
            if (!matches(group, step)) problems.push(`${label}: group ${named[2]} does not run it`);
            const others = groups.filter((g) => g.shell === 'pwsh' && g.name !== group.name && matches(g, step)).map((g) => g.name);
            if (others.length) problems.push(`${label}: also run by ${others.join(', ')}`);
        }
    }
    return problems;
}

test('Slice 761: every self-test step names exactly one existing group of the list, the one that runs it', () => {
    assert.deepEqual(groupProblems(workflow), []);
});

// The check must be able to fail: each mutation of the real workflow trips it for the reason named.
const firstGroupIf = /^( {6}- name: Lint the Maestro flows \(\$\{\{ matrix\.shell \}\}\)\n)( {8}if: \$\{\{ contains\(needs\.scope\.outputs\.)(selftestgroups)(, ' )([a-z0-9-]+)( '\) \}\}\n)/m;
const mutate = (change) => workflow.replace(firstGroupIf, (all, name, head, output, mid, group, tail) => change({ name, head, output, mid, group, tail }));
test('Slice 761: a self-test step with no group fails the check', () => {
    const mutated = mutate((p) => p.name);
    assert.notEqual(mutated, workflow);
    assert.match(groupProblems(mutated).join('\n'), /Lint the Maestro flows.*no group/);
});
test('Slice 761: a self-test step with two groups fails the check', () => {
    const mutated = mutate((p) => `${p.name}${p.head}${p.output}${p.mid}${p.group} ') || contains(needs.scope.outputs.selftestgroups, ' tools-selftests-root${p.tail}`);
    assert.notEqual(mutated, workflow);
    assert.match(groupProblems(mutated).join('\n'), /not exactly one group/);
});
test('Slice 761: a self-test step with an unknown group fails the check', () => {
    const mutated = mutate((p) => `${p.name}${p.head}${p.output}${p.mid}tools-selftests-nosuchgroup${p.tail}`);
    assert.match(groupProblems(mutated).join('\n'), /unknown group tools-selftests-nosuchgroup/);
});
test('Slice 761: a self-test step under a group that does not run it fails the check', () => {
    const mutated = mutate((p) => `${p.name}${p.head}${p.output}${p.mid}tools-selftests-root${p.tail}`);
    assert.match(groupProblems(mutated).join('\n'), /does not run it/);
});
test('Slice 761: a self-test step reading another job\'s output fails the check', () => {
    const mutated = mutate((p) => `${p.name}${p.head}slowgroups${p.mid}${p.group}${p.tail}`);
    assert.match(groupProblems(mutated).join('\n'), /reads slowgroups/);
});
