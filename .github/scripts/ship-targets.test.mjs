import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { closeSync, existsSync, mkdirSync, mkdtempSync, openSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { SKIP_NOTICE, TEST_TRACK } from './play-upload.mjs';
import { jobState } from './test-map.mjs';
import { ANDROID_ONLY_APP_FILES, CONTENT_MARKDOWN, GROUPS, RELEASE_FILES, IGNORED_PATTERNS, JOB_GROUPS, PRODUCTS, bumpKind, changedFilesSince, groupCommands, groupOutputs, localChangedFiles, matchesPattern, newestAppTag, parseCommits, parseLocalArgs, pickGroups, planFor, plansFromEnv, productBump, releaseWorkflows, shipTargets, shipTargetsPerProduct, suiteOutputs } from './ship-targets.mjs';

// Slice 265: every book is store-only content (Slice 299: dino-starters.json is gone); the book stems are read from the real content folders, so a renamed book cannot leave these tests empty.
const CONTENT_DIR = fileURLToPath(new URL('../../content/dino/', import.meta.url));
// Slice 675 part C: content/dino leaves the public repo in part D, so these tests must not need it: with no folder (a checkout of the future, or the bucket-route job) fixed stems stand in.
const FALLBACK_STEMS = ['x-marks-the-treasure', 'three-little-pigs', 'lion-and-mouse'];
const REAL_STEMS = existsSync(CONTENT_DIR) ? readdirSync(CONTENT_DIR).filter((stem) => existsSync(join(CONTENT_DIR, stem, 'book.json'))) : [];
const BOOK_STEMS = REAL_STEMS.length > 0 ? REAL_STEMS : FALLBACK_STEMS;
const M = 'src/Rtst/ReadTheStupidText.Mobile';
const S = 'src/Shared/Sirous.Reading.Mobile.Shared';
const NONE = { windows: false, windowsstore: false, android: false, ios: false, dinoreader: false, dinoapp: false, dinoios: false, dinowin: false, dinostore: false };
// Core changes rebuild every app platform, Dino Reader's app included (its tests are separate).
const ALL3 = { windows: true, android: true, ios: true, dinoapp: true, dinoios: true, dinowin: true };
const EVERYTHING = { ...ALL3, dinoreader: true, windowsstore: true, dinostore: true };

function targetsOf(changedFiles, extra = {}) {
    return shipTargets({ changedFiles, bump: 'other', ...extra });
}

// Ported from path-filters.test.mjs (the build.yml `changes` job's cases).
const CASES = [
    ['Android platform only', [`${M}/Platforms/Android/AndroidSpeechReader.cs`], { android: true }],
    ['iOS platform only', [`${M}/Platforms/iOS/AppDelegate.cs`], { ios: true }],
    ['iOS signing script (release only: no app due, Slice 734 A2)', ['.github/scripts/ios-signing.sh'], { ios: true }],
    ['TestFlight upload script (release only, Slice 734 A2)', ['.github/scripts/testflight-upload.sh'], { ios: true }],
    ['TestFlight API upload script (release only, Dino only, Slice 710)', ['.github/scripts/testflight-upload-api.mjs'], {}],
    ['iOS bundle check script', ['.github/scripts/check-ios-bundle.sh'], { dinoios: true }],
    ['iOS icon check script (Slice 636; release only, Slice 734 A2)', ['.github/scripts/check-ios-icon.mjs'], {}],
    ['iOS Firebase plist check script (Slice 642; release only, Slice 734 A2)', ['.github/scripts/check-ios-firebase-plist.mjs'], {}],
    ['retry helper of the Mac jobs (Slice 733 B3)', ['.github/scripts/retry.mjs'], { dinoios: true }],
    ['old icon hashes (Slice 636; Dino tests only, Slice 734 A2)', ['tools/dino/icon/old-icon-hashes.txt'], { dinoreader: true }],
    ['old IPA icon digests (Slice 636; Dino tests only, Slice 734 A2)', ['tools/dino/icon/old-ipa-icon-digests.txt'], { dinoreader: true }],
    ['Android stage script (release only for Dino, Slice 734 A2)', ['.github/scripts/stage-android-package.sh'], { android: true }],
    ['Android natives check script', ['.github/scripts/check-android-natives.sh'], { android: true, dinoapp: true }],
    ['shared Mobile code', [`${M}/ReaderPage.xaml.cs`], { android: true, ios: true }],
    ['Mobile csproj', [`${M}/ReadTheStupidText.Mobile.csproj`], { android: true, ios: true }],
    ['Mobile resource', [`${M}/Resources/Images/a.png`], { android: true, ios: true }],
    ['Domain core', ['src/Shared/Sirous.Reading.Domain/PlaybackRate.cs'], ALL3],
    ['Application core (also selects the store job: LineReflow, Slice 302)', ['src/Shared/Sirous.Reading.Application/X.cs'], { ...ALL3, dinostore: true }],
    ['Documents (Slice 432): RTST everywhere and Dino Windows, not the Dino phone apps', ['src/Shared/Sirous.Reading.Documents/X.cs'], { windows: true, android: true, ios: true, dinowin: true }],
    ['unit tests build and ship nothing', ['tests/Rtst/ReadTheStupidText.Tests/X.cs'], {}],
    ['shared unit tests build and ship nothing', ['tests/Shared/Shared.Tests/X.cs'], {}],
    ['shared Windows unit tests build and ship nothing (Slice 615)', ['tests/Shared/Shared.Windows.Tests/X.cs'], {}],
    // Slice 316 item 8: no build or test job goes through the solution file (each builds its own csproj), so editing it, e.g. a Dino-only line, ships nothing.
    ['solution file builds and ships nothing', ['ReadTheStupidText.slnx'], {}],
    ['global.json', ['global.json'], ALL3],
    ['Directory.Build.props', ['Directory.Build.props'], ALL3],
    ['sherpa-onnx version props (Slice 245)', ['src/Shared/SherpaOnnxVersion.props'], ALL3],
    ['GitVersion.yml (no Dino build reads it: release files only, Slice 734 A2)', ['GitVersion.yml'], {}],
    ['GitVersion.dino.yml (Dino tests only, Slice 734 A2)', ['GitVersion.dino.yml'], { dinoreader: true }],
    ['.gitattributes', ['.gitattributes'], ALL3],
    ['shared release workflow (starts the release, makes no app due, Slice 734 A2)', ['.github/workflows/release-shared.yml'], {}],
    ['RTST release workflow rebuilds RTST only (Slice 369)', ['.github/workflows/release-rtst.yml'], { windows: true, android: true, ios: true }],
    ['Dino release workflow makes no app due (Slice 369; Slice 734 A5)', ['.github/workflows/release-dino.yml'], {}],
    ['find-release script (release only, Slice 734 A2)', ['.github/scripts/find-release.sh'], {}],
    ['Windows app only', ['src/Rtst/ReadTheStupidText.App/App.xaml.cs'], { windows: true, windowsstore: true }],
    ['Windows tray library only (no Dino target)', ['src/Rtst/ReadTheStupidText.Windows.Tray/Input/X.cs'], { windows: true, windowsstore: true }],
    ['Infrastructure only', ['src/Shared/Sirous.Reading.Infrastructure/X.cs'], { windows: true, windowsstore: true, dinowin: true }],
    ['store-submit workflow (RTST Windows only, Slice 734 A2)', ['.github/workflows/store-submit.yml'], { windows: true, windowsstore: true }],
    ['Dino Reader Windows workflow', ['.github/workflows/dinoreader-windows.yml'], { dinowin: true }],
    ['docs only', ['CLAUDE.md', 'docs/plan/decisions.md', 'plan.md'], {}],
    ['DinoReader only', ['src/Dino/DinoReader.Core/Parser.cs'], { dinoreader: true, dinoapp: true, dinoios: true, dinowin: true, dinostore: true }],
    // Slice 239: a store book (any folder that is not a starter) runs only publish-store: no suite, no app, no PR check.
    ['store book text', ['content/dino/x-marks-the-treasure/story.md'], { dinostore: true }],
    ['a high-res print picture selects the store upload only, never an app build (Slice 375 B)', ['content/dino/lion-and-mouse/high-res/5.jpg', 'content/dino/lion-and-mouse/high-res/cover.jpg'], { dinostore: true }],
    ['book art record is documentation', ['content/dino/x-marks-the-treasure/art.md'], {}],
    ['book builder', ['tools/dino/DinoReader.BookBuilder/Program.cs'], { dinoreader: true, dinostore: true }],
    ['store upload script', ['tools/dino/upload-store-story.ps1'], { dinostore: true }],
    ['store publish script', ['.github/scripts/publish-store-books.mjs'], { dinostore: true }],
    ['R2 wrangler helper', ['.github/scripts/r2-wrangler.mjs'], { dinostore: true }],
    ['DinoReader tests only', ['tests/Dino/DinoReader.Tests/ParserTests.cs'], { dinoreader: true }],
    ['Android + iOS platform files', [`${M}/Platforms/Android/a.cs`, `${M}/Platforms/iOS/b.cs`], { android: true, ios: true }],
    ['Windows + DinoReader', ['src/Rtst/ReadTheStupidText.App/a.cs', 'src/Dino/DinoReader.Core/b.cs'], { windows: true, windowsstore: true, dinoreader: true, dinoapp: true, dinoios: true, dinowin: true, dinostore: true }],
    // Slice 58: the shared MAUI library and the Dino Reader app.
    ['Dino Reader app only', ['src/Dino/DinoReader.App/MainPage.xaml.cs'], { dinoapp: true, dinoios: true, dinowin: true }],
    ['Dino Reader app csproj', ['src/Dino/DinoReader.App/DinoReader.App.csproj'], { dinoapp: true, dinoios: true, dinowin: true }],
    ['Dino Reader iOS workflow', ['.github/workflows/dinoreader-ios.yml'], { dinoios: true }],
    ['iOS sherpa packaging props', [`${S}/IosSherpaPackaging.props`], { android: true, ios: true, dinoapp: true, dinoios: true, dinowin: true }],
    ['Dino Reader Android workflow', ['.github/workflows/dinoreader-android.yml'], { dinoapp: true }],
    ['Mobile.Shared root', [`${S}/CompositeSpeechReader.cs`], { android: true, ios: true, dinoapp: true, dinoios: true, dinowin: true }],
    ['Mobile.Shared csproj', [`${S}/Sirous.Reading.Mobile.Shared.csproj`], { android: true, ios: true, dinoapp: true, dinoios: true, dinowin: true }],
    ['Mobile.Shared Android platform', [`${S}/Platforms/Android/AndroidSpeechReader.cs`], { android: true, dinoapp: true }],
    ['Mobile.Shared iOS platform', [`${S}/Platforms/iOS/AvSpeechReader.cs`], { ios: true, dinoios: true }],
    ['Mobile.Shared Windows platform', [`${S}/Platforms/Windows/WindowsPlatformServices.cs`], { dinowin: true }],
    ['Mobile.Shared unknown platform folder', [`${S}/Platforms/Tizen/x.cs`], {}],
    ['Android sherpa packaging props', ['src/Shared/AndroidSherpaPackaging.props'], { android: true }], // Slice 633 item 5: Dino links no engine on Android since Slice 305
    ['Android release props', ['src/Shared/AndroidRelease.props'], { android: true, dinoapp: true }],
    ['Android proguard keep rules', ['src/Shared/AndroidProguard.cfg'], { android: true, dinoapp: true }],
    ['RTST Mobile Android platform does not rebuild Dino Reader', [`${M}/Platforms/Android/MainActivity.cs`], { android: true }],
    ['RTST Mobile root does not rebuild Dino Reader', [`${M}/MauiProgram.cs`], { android: true, ios: true }],
    ['RTST Mobile iOS platform does not rebuild Dino Reader', [`${M}/Platforms/iOS/AppDelegate.cs`], { ios: true }],
    ['site and worker files', ['worker/downloads.ts', 'site/index.html'], {}],
];

for (const [name, files, expected] of CASES) {
    test(`maps: ${name}`, () => {
        assert.deepEqual(targetsOf(files), { ...NONE, ...expected });
    });
}

// Slice 699 part C4: which tests a change needs is decided by `.claude/test-map.json` (read by test-map.mjs `pick`), and tests.yml and dinoreader.yml run the jobs of the picked groups.
// These cases run the same program on the same list the workflows run. suiteOutputs names the job of each group (shared, sharedwindows, dinotests, dinocontent).
const jobsFor = (files) => suiteOutputs(pickGroups(files));
const NO_JOBS = { shared: false, sharedwindows: false, dinotests: false, dinocontent: false };

const SUITE_CASES = [
    ['a store-text-only change picks no group', ['docs/store-listings/dino/en-US.md', 'docs/store-listings/play/dino/en-GB/title.txt'], NO_JOBS],
    ['a content.lock-only change picks only the orphan-clip job (Slice 697), never the full suites', ['content.lock'], { ...NO_JOBS, dinocontent: true }],
    ['content.lock with a plan file still picks only that job', ['content.lock', 'docs/plan/slices/1-x.md'], { ...NO_JOBS, dinocontent: true }],
    ['a DinoReader.Core change picks dino-tests and both shared groups', ['src/Dino/DinoReader.Core/X.cs'], { shared: true, sharedwindows: true, dinotests: true, dinocontent: false }],
    ['Dino app code picks dino-tests and the shared groups (the guards scan it)', ['src/Dino/DinoReader.App/X.cs'], { shared: true, sharedwindows: true, dinotests: true, dinocontent: false }],
    // Slice 743: a Dino file picks dino-own and shared-own (Dino's and Shared.Tests' classes worked out from the file) and shared-guards; a wiring file no shared Windows job.
    ['a Dino app file starts the Dino and both shared jobs', ['src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs'], { shared: true, sharedwindows: true, dinotests: true, dinocontent: false }],
    ...[
        'src/Dino/DinoReader.App/Registration/PurchasesRegistration.cs',
        'src/Dino/DinoReader.App/MauiProgram.cs',
    ].map((file) => [`a startup file starts the Dino and shared jobs: ${file}`, [file], { shared: true, sharedwindows: false, dinotests: true, dinocontent: false }]),
    ['a change to the Dino tests alone picks dino-tests only', ['tests/Dino/DinoReader.Tests/ParserTests.cs'], { ...NO_JOBS, dinotests: true }],
    ['a change to the shared tests picks both shared groups', ['tests/Shared/Shared.Tests/X.cs'], { ...NO_JOBS, shared: true, sharedwindows: true }],
    ['a change to the shared Windows tests picks only shared-windows-tests', ['tests/Shared/Shared.Windows.Tests/X.cs'], { ...NO_JOBS, sharedwindows: true }],
    ['the pin checker picks the shared groups', ['.github/scripts/check-sherpa-pins.mjs'], { ...NO_JOBS, shared: true }],
    ['Markdown picks nothing', ['src/Shared/Sirous.Reading.Application/CLAUDE.md'], NO_JOBS],
    ['a git-ignored book file picks nothing (its line is optional, Slice 699 part C)', ['content/dino/a/audio/fa/x.m4a'], NO_JOBS],
];

for (const [name, files, expected] of SUITE_CASES) {
    test(`test list: ${name}`, () => {
        assert.deepEqual(jobsFor(files), expected);
    });
}

test('a file the list does not know stops the pick, named, and selects no group (fail closed: a red `select` job)', () => {
    const file = 'zzz-unknown-top-level-folder/x.cs';
    assert.throws(() => pickGroups([file]), (error) => {
        assert.equal(error.status, 1);
        const { unknown, groups } = JSON.parse(error.stdout);
        assert.deepEqual([unknown, groups], [[file], []]);
        return true;
    });
});

test('the desktop VM groups are manual: a Core file names them but no job starts them', () => {
    const file = 'src/Dino/DinoReader.Core/PlaybackSteps.cs';
    const picked = pickGroups([file]);
    assert.deepEqual(picked.groups.filter((entry) => entry.manual).map((entry) => entry.group), ['desktop-open-book', 'desktop-page-turn']);
    assert.deepEqual(Object.keys(jobsFor([file])).sort(), Object.keys(JOB_GROUPS).sort());
});

test('a content.lock-only change ships no app (Slice 697)', () => {
    assert.equal(targetsOf(['content.lock']).dinoapp, false);
});

test('--pick-outputs names the jobs of the groups a pick printed on standard input', () => {
    const pick = JSON.stringify(pickGroups(['tests/Shared/Shared.Windows.Tests/X.cs']));
    const out = execFileSync('node', [fileURLToPath(new URL('./ship-targets.mjs', import.meta.url)), '--pick-outputs'], { input: pick, encoding: 'utf8' });
    assert.equal(out.trim(), 'shared=false\nsharedwindows=true\ndinotests=false\ndinocontent=false\nshared_groups=\ndinotests_groups=');
});

// Slice 699 part F3: the groups each job runs, from the real list. An empty string means the job runs its whole project.
const GROUP_CASES = [
    ['a store file runs only its own tests (and the scanners inside them)', 'src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs', 'dino-own', 'shared-guards shared-own'],
    ['PurchasesRegistration.cs runs its own tests', 'src/Dino/DinoReader.App/Registration/PurchasesRegistration.cs', 'dino-own', 'shared-guards shared-own'],
    ['MauiProgram.cs runs its own tests', 'src/Dino/DinoReader.App/MauiProgram.cs', 'dino-own', 'shared-guards shared-own'],
    ['an unmatched app file runs its own tests, not the whole Dino suite', 'src/Dino/DinoReader.App/X.cs', 'dino-own', 'shared-guards shared-own'],
    ['a wide pull request is still one dino-own group, never the whole project (Slice 743)', 'src/Dino/DinoReader.App/A.cs,src/Dino/DinoReader.App/B.cs,src/Dino/DinoReader.App/Store/C.cs,src/Dino/DinoReader.Core/D.cs,src/Dino/DinoReader.Core/E.cs,src/Dino/DinoReader.Core/F.cs,src/Dino/DinoReader.Core/G.cs', 'dino-own', 'shared-guards shared-own'],
    ['a shared file runs its own tests in Dino and Shared, never a whole project (Slice 743 part B)', 'src/Shared/Sirous.Reading.Application/X.cs', 'dino-own', 'shared-guards shared-own'],
    ['a shared props file with no reader runs the scanners and the shared classes that read it', 'src/Shared/AndroidProguard.cfg', 'dino-own', 'shared-own'],
    ['a shared file under Mobile.Shared is also one dino-own group', 'src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs', 'dino-own', 'shared-guards shared-own'],
];

const sortedWords = (text) => text.split(' ').sort().join(' ');

for (const [name, file, dino, shared] of GROUP_CASES) {
    test(`test groups: ${name}`, () => {
        const outputs = groupOutputs(pickGroups(file.split(',')));
        assert.deepEqual([sortedWords(outputs.dinotests_groups), sortedWords(outputs.shared_groups)], [dino, shared]);
    });
}

test('a picked group runs the list\'s own command in Release', () => {
    const list = JSON.parse(readFileSync(fileURLToPath(new URL('../../.claude/test-map.json', import.meta.url)), 'utf8')).groups;
    assert.deepEqual(groupCommands('dinotests', ['dino-usage', 'dino-scanners']), [
        `${list['dino-usage'].command} --configuration Release`,
        `${list['dino-scanners'].command} --configuration Release`,
    ]);
    assert.equal(groupCommands('shared', ['shared-guards', 'shared-dino']).length, 2);
});

test('the groups whose classes come from the changed files run the program on the pull request\'s own files (Slice 743)', () => {
    assert.deepEqual(groupCommands('dinotests', ['dino-own']), ['node .github/scripts/dino-own-tests.mjs --run --scanners --base origin/main --configuration Release']);
    assert.deepEqual(groupCommands('shared', ['shared-own']), ['node .github/scripts/dino-own-tests.mjs --project shared --run --base origin/main --configuration Release']);
});

test('the own groups are refused in another job and when they chain a command (Slice 743)', () => {
    assert.throws(() => groupCommands('shared', ['dino-own']), /dino-own/);
    assert.throws(() => groupCommands('dinotests', ['shared-own']), /shared-own/);
    withList({ 'dino-own': 'node .github/scripts/dino-own-tests.mjs --run {changed} && echo done' }, (root) => {
        assert.throws(() => groupCommands('dinotests', ['dino-own'], root), /dino-own/);
    });
});

test('running groups fails rather than run less: no names, an unknown name or another job\'s group', () => {
    assert.throws(() => groupCommands('dinotests', []), /no test groups/);
    assert.throws(() => groupCommands('dinotests', ['dino-nothing']), /dino-nothing/);
    assert.throws(() => groupCommands('dinotests', ['shared-guards']), /shared-guards/);
    assert.throws(() => groupCommands('nojob', ['dino-usage']), /nojob/);
    const script = fileURLToPath(new URL('./ship-targets.mjs', import.meta.url));
    assert.throws(() => execFileSync('node', [script, '--run-groups', 'dinotests'], { env: { ...process.env, TEST_GROUPS: '' }, stdio: 'ignore' }));
});

/** Runs `use` on a throwaway repo root whose list holds only these commands. */
function withList(commands, use) {
    const root = mkdtempSync(join(tmpdir(), 'ship-targets-groups-'));
    try {
        mkdirSync(join(root, '.claude'));
        const groups = Object.fromEntries(Object.entries(commands).map(([name, command]) => [name, { command }]));
        writeFileSync(join(root, '.claude', 'test-map.json'), JSON.stringify({ groups }));
        return use(root);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
}

test('a failed group command fails the step, after every group has run (Slice 719)', () => {
    const script = fileURLToPath(new URL('./ship-targets.mjs', import.meta.url));
    withList({ 'dino-one': 'dotnet test no-such-one.csproj', 'dino-two': 'dotnet test no-such-two.csproj' }, (root) => {
        const run = spawnSync('node', [script, '--run-groups', 'dinotests', '--repo-root', root], { env: { ...process.env, TEST_GROUPS: 'dino-one dino-two' }, encoding: 'utf8' });
        assert.equal(run.status, 1, run.stderr);
        for (const name of ['one', 'two']) assert.ok(run.stdout.includes(`> dotnet test no-such-${name}.csproj --configuration Release`), run.stdout);
        assert.match(run.stderr, /ship-targets: 2 test command\(s\) failed:/);
    });
});

test('a group that chains a second command is refused, a quoted sign in a filter is not (Slice 719)', () => {
    const commands = { 'dino-and': 'dotnet test X.csproj && node a.mjs', 'dino-or': 'dotnet test X.csproj || exit 0', 'dino-then': 'dotnet test X.csproj; node a.mjs', 'dino-ok': 'dotnet test X.csproj --filter "A|B"' };
    withList(commands, (root) => {
        for (const name of ['dino-and', 'dino-or', 'dino-then']) assert.throws(() => groupCommands('dinotests', [name], root), new RegExp(name));
        assert.equal(groupCommands('dinotests', ['dino-ok'], root).length, 1);
    });
});

test('a change that picks more than five narrow groups runs the whole project instead (Slice 719)', () => {
    const picked = (count) => ({ groups: Array.from({ length: count }, (_, i) => ({ group: `dino-area${i}` })) });
    assert.equal(groupOutputs(picked(5)).dinotests_groups.split(' ').length, 5);
    assert.equal(groupOutputs(picked(6)).dinotests_groups, '');
});

test('the Debug-only hook group is not a group of the Release `shared` job, and Windows-only classes stay in the Windows job (Slice 743 part B)', () => {
    const jobs = suiteOutputs({ groups: [{ group: 'shared-debug-hooks' }, { group: 'shared-windows-tests' }] });
    assert.deepEqual([jobs.shared, jobs.sharedwindows], [false, true]);
    assert.equal(groupOutputs({ groups: [{ group: 'shared-own' }, { group: 'shared-debug-hooks' }] }).shared_groups, 'shared-own');
});

test('a later shared-windows area group goes to the Windows job, not the Linux one (Slice 719)', () => {
    const jobs = suiteOutputs({ groups: [{ group: 'shared-windows-clipboard' }] });
    assert.deepEqual([jobs.sharedwindows, jobs.shared], [true, false]);
});

test('a new shared area group is run by the shared job, and every dotnet test group of the list has a job', () => {
    const picked = { groups: [{ group: 'shared-guards' }, { group: 'shared-packs' }] };
    assert.equal(groupOutputs(picked).shared_groups, 'shared-guards shared-packs');
    const list = JSON.parse(readFileSync(fileURLToPath(new URL('../../.claude/test-map.json', import.meta.url)), 'utf8')).groups;
    const orphans = Object.entries(list)
        .filter(([, group]) => !group.manual && group.command.startsWith('dotnet test '))
        .filter(([name]) => name !== 'shared-debug-hooks') // its own workflow (shared-debug-hooks.yml) runs it, in Debug
        .filter(([name]) => !Object.values(JOB_GROUPS).some((startsJob) => startsJob(name)));
    assert.deepEqual(orphans.map(([name]) => name), []);
});

for (const [file, job] of [['tests.yml', 'shared'], ['dinoreader.yml', 'dinotests']]) {
    test(`${file}: the whole project runs unless a successful select named groups`, () => {
        const text = readFileSync(fileURLToPath(new URL(`../workflows/${file}`, import.meta.url)), 'utf8').replaceAll('\r\n', '\n');
        assert.ok(text.includes(`      ${job}_groups: \${{ steps.pick.outputs.${job}_groups }}\n`), 'select does not pass the groups on');
        assert.ok(text.includes(`if: needs.select.result != 'success' || needs.select.outputs.${job}_groups == ''\n`), 'no whole-project step');
        assert.ok(text.includes(`if: needs.select.result == 'success' && needs.select.outputs.${job}_groups != ''\n`), 'no picked-groups step');
        assert.ok(text.includes(`run: node .github/scripts/ship-targets.mjs --run-groups ${job}\n`), 'the picked groups do not run from the list');
    });
}

test('force_all, a major bump and a missing base tag submit to the Store', () => {
    assert.equal(targetsOf([], { forceAll: true }).windowsstore, true);
    assert.equal(targetsOf([], { bump: 'major' }).windowsstore, true);
    assert.equal(targetsOf(null).windowsstore, true);
});

test('a major bump builds every target', () => {
    assert.deepEqual(targetsOf(['docs/x.md'], { bump: 'major' }), EVERYTHING);
});

test('an unknown range (no base tag) builds every target', () => {
    assert.deepEqual(targetsOf(null), EVERYTHING);
});

test('forceAll (manual run) builds every target', () => {
    assert.deepEqual(targetsOf([], { forceAll: true }), EVERYTHING);
});

test('Slice 675 C3: a new pin (content.lock) selects the store upload only, like a content/dino change, and nothing else', () => {
    assert.deepEqual(targetsOf(['content.lock']), { ...NONE, dinostore: true });
    assert.deepEqual(targetsOf(['content.lock', 'content/dino/x-marks-the-treasure/pictures/1.jpg']), { ...NONE, dinostore: true });
    assert.equal(targetsOf(['content.lock'], { bump: 'major' }).dinoapp, true, 'a major bump still builds everything; only a token on a content-only commit is ignored');
    assert.deepEqual(releaseWorkflows(['content.lock']), { rtst: false, dino: false });
});

test('a store-book change cannot make a major bump rebuild the product (dinostore is content-only)', () => {
    const commits = [{ message: ['x', '+', 'semver: major'].join(''), files: ['tools/dino/upload-store-story.ps1'] }];
    assert.equal(productBump({ baseTag: 'dino-v1.0.0', version: '2.0.0', prefix: 'dino-v', commits, targets: PRODUCTS.dino.targets.filter((t) => t !== 'dinostore') }), 'other');
});

test('matchesPattern: folder, single-segment glob and exact file', () => {
    assert.equal(matchesPattern('a/b/c.cs', 'a/b/'), true);
    assert.equal(matchesPattern('x.slnx', '*.slnx'), true);
    assert.equal(matchesPattern('sub/x.slnx', '*.slnx'), false);
    assert.equal(matchesPattern('global.json', 'global.json'), true);
    assert.equal(matchesPattern('global.json.bak', 'global.json'), false);
});

test('newestAppTag sorts numerically and ignores non-app tags', () => {
    assert.equal(newestAppTag(['v1.0.9', 'v1.0.10', 'v1.0.2', 'packs-3', 'v1.0.11-rc', ''], 'v'), 'v1.0.10');
    assert.equal(newestAppTag(['packs-1'], 'v'), null);
    assert.equal(newestAppTag(['v2.0.0', 'v10.0.0', 'v9.9.9'], 'v'), 'v10.0.0');
});

test('bumpKind: higher major is major, same major is other, no tag is major', () => {
    assert.equal(bumpKind('rtst-v1.4.2', '2.0.0', PRODUCTS.rtst.prefix), 'major');
    assert.equal(bumpKind('rtst-v1.4.2', '1.4.3', PRODUCTS.rtst.prefix), 'other');
    assert.equal(bumpKind('rtst-v1.4.2', '1.5.0', PRODUCTS.rtst.prefix), 'other');
    assert.equal(bumpKind(null, '1.0.0', PRODUCTS.rtst.prefix), 'major');
});

test('newestAppTag and bumpKind only see their own product prefix (Slice 130)', () => {
    const tags = ['v1.52.0', 'rtst-v1.53.0', 'dino-v1.70.1', 'rtst-v1.9.0', 'dino-v1.9.0', 'packs-7'];
    assert.equal(newestAppTag(tags, PRODUCTS.rtst.prefix), 'rtst-v1.53.0');
    assert.equal(newestAppTag(tags, PRODUCTS.dino.prefix), 'dino-v1.70.1');
    assert.equal(newestAppTag(['v1.52.0', 'dino-v1.1.0'], PRODUCTS.rtst.prefix), null);
    assert.equal(bumpKind('dino-v1.70.1', '2.0.0', PRODUCTS.dino.prefix), 'major');
    assert.equal(bumpKind('v1.70.1', '1.70.2', PRODUCTS.dino.prefix), 'major', 'a legacy tag is not a dino base');
});

const NO_RTST = { windows: false, windowsstore: false, android: false, ios: false };
const NO_DINO = { dinoreader: false, dinoapp: false, dinoios: false, dinowin: false, dinostore: false, dinowinstore: false };
const plan = (rtstFiles, dinoFiles) => ({ rtst: { changedFiles: rtstFiles, bump: 'other' }, dino: { changedFiles: dinoFiles, bump: 'other' } });

test('per product: each product reads only the changes since its own tag', () => {
    const dinoOnly = ['src/Dino/DinoReader.App/App.xaml'];
    const rtstOnly = ['src/Rtst/ReadTheStupidText.App/App.xaml.cs'];
    // RTST was tagged after the Dino change, Dino after the RTST one: each sees only its own.
    assert.deepEqual(shipTargetsPerProduct({ plans: plan([], dinoOnly) }), { ...NO_RTST, ...NO_DINO, dinoapp: true, dinoios: true, dinowin: true, dinowinstore: true });
    assert.deepEqual(shipTargetsPerProduct({ plans: plan(rtstOnly, []) }), { ...NO_RTST, ...NO_DINO, windows: true, windowsstore: true });
});

test('per product: a core change cuts both, a Dino-only change leaves RTST untouched', () => {
    const core = ['src/Shared/Sirous.Reading.Application/X.cs'];
    const both = shipTargetsPerProduct({ plans: plan(core, core) });
    assert.deepEqual([both.windows, both.android, both.ios, both.dinoapp, both.dinoios, both.dinowin], [true, true, true, true, true, true]);
    const dino = shipTargetsPerProduct({ plans: plan([], ['src/Dino/DinoReader.Core/Parser.cs']) });
    assert.deepEqual([dino.windows, dino.android, dino.ios, dino.windowsstore], [false, false, false, false]);
});

test('per product: a major bump or force_all builds that product (or both) only', () => {
    const plans = plan([], []);
    plans.dino.bump = 'major';
    const majorDino = shipTargetsPerProduct({ plans });
    assert.deepEqual([majorDino.windows, majorDino.dinoapp, majorDino.dinoreader], [false, true, true]);
    assert.equal(shipTargetsPerProduct({ plans: plan([], []), forceAll: true }).windowsstore, true);
    assert.equal(Object.keys(shipTargetsPerProduct({ plans: plan([], []) })).length, 10);
});

// ---- pull_request.paths parity: each workflow mirrors its GROUPS rows ----

const WORKFLOWS_DIR = fileURLToPath(new URL('../workflows/', import.meta.url));

/**
 * Reads `on.pull_request.paths` from a workflow with a deliberately tiny
 * parser. It accepts exactly the shape these workflows use (2-space indent,
 * `branches: [main]`, the one `types:` line that adds ready_for_review, a
 * `paths:` list of single-quoted items) and throws on
 * anything else, so a reshaped workflow can't silently pass.
 */
function readPullRequestPaths(file) {
    const lines = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').split(/\r?\n/);
    const onAt = lines.findIndex((line) => line === 'on:');
    assert.notEqual(onAt, -1, `${file}: no top-level "on:" block`);
    const onBlock = [];
    for (const line of lines.slice(onAt + 1)) {
        if (/^\S/.test(line)) break;
        onBlock.push(line);
    }
    const prAt = onBlock.findIndex((line) => line === '  pull_request:');
    assert.notEqual(prAt, -1, `${file}: no "  pull_request:" trigger`);
    const paths = [];
    let sawPaths = false;
    for (const line of onBlock.slice(prAt + 1)) {
        if (/^ {0,2}\S/.test(line)) break;
        if (/^\s*(#.*)?$/.test(line)) continue;
        if (line === '    branches: [main]') continue;
        if (line === '    types: [opened, synchronize, reopened, ready_for_review]') continue; // Slice 728: dinoreader-ios.yml skips drafts
        if (line === '    paths:') { sawPaths = true; continue; }
        const item = /^ {6}- '([^']+)'\s*(#.*)?$/.exec(line);
        assert.ok(item && sawPaths, `${file}: unrecognised line in pull_request: ${JSON.stringify(line)}`);
        paths.push(item[1]);
    }
    assert.ok(sawPaths && paths.length > 0, `${file}: pull_request has no paths list`);
    return paths;
}

const globOf = (pattern) => (pattern.endsWith('/') ? `${pattern}**` : pattern);

/** The PR paths implied by a set of GROUPS: includes as globs, excludes negated. */
function derivedPaths(groupNames, keepExclude = () => true) {
    const wanted = new Set();
    for (const name of groupNames) {
        const { include, exclude = [] } = GROUPS[name];
        include.forEach((pattern) => wanted.add(globOf(pattern)));
        exclude.filter(keepExclude).forEach((pattern) => wanted.add(`!${globOf(pattern)}`));
    }
    return wanted;
}

// Slice 369: rtstrelease / dinorelease are release-rtst.yml / release-dino.yml; the shared half, release-shared.yml, is in `core`.
// Slice 507 (RTST maintenance mode): windows.yml, android.yml and ios.yml have no pull_request trigger any more (see RTST_HAND_RUN_ONLY below), and
// tests.yml no longer lists RTST-only paths (the RTST groups windows, android, ios, mobileshared, unittests and rtstrelease), so it is derived from the shared and Dino groups only.
const PR_TARGETS = {
    // Slice 734 A2/A4: no `dinorelease` (the release files make no app due); the Windows build alone also reads `dinowinpr` (its own version, the VM test package).
    'dinoreader-android.yml': ['core', 'dinoapp', 'sharedroot'],
    'dinoreader-ios.yml': ['core', 'dinoios', 'sharedroot'],
    'dinoreader-windows.yml': ['core', 'dinowin', 'sharedroot', 'dinowinpr'],
    // Slice 699 part C2: tests.yml and dinoreader.yml are not here: their paths are a coarse trigger checked against the test list (the test after this loop).
};

for (const file of Object.keys(PR_TARGETS)) {
    test(`${file}: GitVersion.yml is not on the pull_request paths (Slice 734 A2)`, () => {
        assert.equal(readPullRequestPaths(file).includes('GitVersion.yml'), false);
    });
}

test('GitVersion.yml is a release file, not a core path (Slice 734 A2)', () => {
    assert.equal(GROUPS.core.include.includes('GitVersion.yml'), false);
    assert.equal(RELEASE_FILES.includes('GitVersion.yml'), true);
});

for (const [file, groups] of Object.entries(PR_TARGETS)) {
    test(`${file}: pull_request.paths equals the paths derived from GROUPS (${groups.join(' + ')})`, () => {
        const actual = readPullRequestPaths(file);
        const own = `.github/workflows/${file}`;
        const expected = derivedPaths(groups);
        expected.add(own); // a workflow always re-runs on its own edits
        IGNORED_PATTERNS.forEach((pattern) => expected.add(`!${pattern}`));
        assert.equal(new Set(actual).size, actual.length, `${file}: duplicate path entries`);
        assert.deepEqual([...new Set(actual)].sort(), [...expected].sort());
    });
}

// Slice 699 part C2: the pull_request.paths of a workflow whose jobs read the test list are only a coarse trigger, but they must not be narrower than the list:
// a file the list sends to one of the workflow's groups must start the workflow, or its job never runs (the old derivation from GROUPS checked the same thing).
// `select` then asks the list which jobs run. Needs git (the tracked files); the paths are GitHub's (the last matching pattern decides).
// Each workflow with the rule that says which picked groups start one of its jobs (JOB_GROUPS, so area groups count too, Slice 699 part E).
const startsAny = (...jobs) => (group) => jobs.some((job) => JOB_GROUPS[job](group));
const LIST_WORKFLOWS = {
    'tests.yml': startsAny('shared', 'sharedwindows', 'dinocontent'),
    'dinoreader.yml': startsAny('dinotests'),
    'tools-selftests.yml': (group) => group.startsWith('tools-selftests-'),
    // Slice 734 part C: the workflows that are the GitHub job of a group start for every file the list sends to that group.
    'site-checks.yml': (group) => group === 'worker-node',
    'shared-debug-hooks.yml': (group) => group === 'shared-debug-hooks',
};
const LIST_REPO_ROOT = fileURLToPath(new URL('../..', import.meta.url));

function trackedFilesPicked() {
    const files = execFileSync('git', ['-C', LIST_REPO_ROOT, 'ls-files', '-z'], { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 }).split('\0').filter(Boolean);
    const dir = mkdtempSync(join(tmpdir(), 'testmap-'));
    try {
        writeFileSync(join(dir, 'files.txt'), files.join('\n'));
        // Output goes to a file, not a pipe: test-map.mjs ends with process.exit, which cuts a long piped stdout on Linux (CI saw it cut at 146176 characters).
        const out = join(dir, 'pick.json');
        const fd = openSync(out, 'w');
        try {
            execFileSync('node', [fileURLToPath(new URL('./test-map.mjs', import.meta.url)), 'pick', '--json', '--root', LIST_REPO_ROOT, '--files-from', join(dir, 'files.txt')], { stdio: ['ignore', fd, 'inherit'] });
        } finally {
            closeSync(fd);
        }
        return JSON.parse(readFileSync(out, 'utf8')).groups;
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

for (const [file, startsWorkflow] of Object.entries(LIST_WORKFLOWS)) {
    test(`${file}: pull_request.paths start the workflow for every file the test list sends to its jobs (Slice 699 C2)`, () => {
        const paths = readPullRequestPaths(file);
        const own = `.github/workflows/${file}`;
        const missed = new Set();
        for (const entry of trackedFilesPicked().filter((picked) => startsWorkflow(picked.group))) {
            // src/Rtst/** is on the list only for the repo-wide guards that scan src/; RTST is dropped (Slice 507, 616) and its pull requests start no workflow on purpose.
            for (const path of entry.files) if (path !== own && !path.startsWith('src/Rtst/') && !pushRuns(paths, path)) missed.add(path);
        }
        assert.deepEqual([...missed].sort(), [], `${file} would not start for these files although the list picks one of its jobs' groups for them: add a path to its pull_request.paths, or change their line in .claude/test-map.json`);
    });
}

// Slice 704 part D: the same for the test list and its picker, which tools/test-targets.ps1 reads and runs too.
for (const file of ['.github/scripts/ship-targets.mjs', '.github/scripts/test-map.mjs', '.claude/test-map.json']) {
    test(`a change of only ${file} picks the self-test group that runs test-test-targets.ps1, and tools-selftests starts for it (Slice 734 part C)`, () => {
        const list = JSON.parse(readFileSync(fileURLToPath(new URL('../../.claude/test-map.json', import.meta.url)), 'utf8')).groups;
        const picked = pickGroups([file]).groups.map((entry) => entry.group).filter((group) => group.startsWith('tools-selftests-'));
        // pwsh only on the PC (Slice 726 A2); on GitHub a picked self-test group starts both shells.
        assert.deepEqual(picked, ['tools-selftests-root-pwsh']);
        assert.match(list[picked[0]].command, /-Only test-test-targets\b/);
        assert.ok(pushRuns(readPullRequestPaths('tools-selftests.yml'), file));
    });
}

// Slice 507: the RTST workflows that no push or pull request starts any more. The parity tests below skip them; this one pins it.
const RTST_HAND_RUN_ONLY = ['windows.yml', 'android.yml', 'ios.yml', 'release-rtst.yml'];

test('Slice 507: the RTST build and release workflows have no push or pull_request trigger (hand-run only)', () => {
    for (const file of RTST_HAND_RUN_ONLY) {
        const lines = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').split(/\r?\n/);
        const onAt = lines.findIndex((line) => line === 'on:');
        assert.notEqual(onAt, -1, `${file}: no top-level "on:" block`);
        const onBlock = [];
        for (const line of lines.slice(onAt + 1)) {
            if (/^\S/.test(line)) break;
            onBlock.push(line);
        }
        assert.equal(onBlock.some((line) => /^ {2}(push|pull_request|schedule):/.test(line)), false, `${file}: RTST is in maintenance mode, no automatic trigger`);
        assert.equal(onBlock.some((line) => line === '  workflow_dispatch:'), true, `${file}: must stay startable by hand`);
    }
});

const MOBILE_ROOTS = ['src/Rtst/ReadTheStupidText.Mobile', 'src/Shared/Sirous.Reading.Mobile.Shared'];

test('a negated path follows its root glob and precedes the Platforms re-includes', () => {
    const roots = { 'tests.yml': [MOBILE_ROOTS[1]], 'dinoreader-android.yml': [MOBILE_ROOTS[1]], 'dinoreader-ios.yml': [MOBILE_ROOTS[1]], 'dinoreader-windows.yml': [MOBILE_ROOTS[1]] };
    for (const [file, folders] of Object.entries(roots)) {
        const paths = readPullRequestPaths(file);
        for (const root of folders) {
            const excluded = paths.indexOf(`!${root}/Platforms/**`);
            assert.ok(excluded > paths.indexOf(`${root}/**`) && paths.indexOf(`${root}/**`) >= 0, `${file}: ! must follow the ${root} glob`);
            const reincludes = paths.filter((p) => p.startsWith(`${root}/Platforms/`) && !p.startsWith('!'));
            assert.ok(reincludes.every((p) => paths.indexOf(p) > excluded), `${file}: ${root} Platforms re-includes must follow the !`);
        }
    }
});

test('every pull_request.paths list ends with the Markdown negation', () => {
    for (const file of [...Object.keys(PR_TARGETS), 'release-scripts.yml']) {
        const paths = readPullRequestPaths(file);
        const tail = paths.slice(-IGNORED_PATTERNS.length);
        assert.deepEqual(tail, IGNORED_PATTERNS.map((pattern) => `!${pattern}`), `${file}: ignore negations must be last`);
    }
});

test('a Markdown-only change set builds nothing', () => {
    const files = [
        'src/Rtst/ReadTheStupidText.App/a.md',
        'src/Shared/Sirous.Reading.Infrastructure/a.md',
        'src/Dino/DinoReader.App/a.md',
        'src/Dino/DinoReader.Core/a.md',
        'tests/Dino/DinoReader.Tests/a.md',
        `${M}/CLAUDE.md`,
        `${M}/Platforms/Android/a.md`,
        `${M}/Platforms/iOS/a.md`,
        `${S}/CLAUDE.md`,
        'src/Shared/Sirous.Reading.Application/a.md',
    ];
    assert.deepEqual(targetsOf(files), NONE);
});

test('the Markdown ignore is case-sensitive, like GitHub paths globs', () => {
    assert.deepEqual(targetsOf(['src/Shared/Sirous.Reading.Domain/README.MD']), { ...NONE, ...ALL3 });
});

test('Markdown mixed with code still builds the code targets', () => {
    assert.deepEqual(targetsOf([`${M}/CLAUDE.md`, `${M}/Platforms/iOS/AppDelegate.cs`]), { ...NONE, ios: true });
});

// ---- Slice 130: a major-bump token only bumps the product whose paths its commit touches ----

const MAJOR_MESSAGE = ['feat: x', '', '+' + 'semver: major'].join('\n');
const dinoCommit = { message: MAJOR_MESSAGE, files: ['src/Dino/DinoReader.App/App.xaml'] };
const coreCommit = { message: MAJOR_MESSAGE, files: ['src/Shared/Sirous.Reading.Domain/X.cs'] };
const bumpOf = (name, version, commits) => productBump({
    baseTag: `${PRODUCTS[name].prefix}1.0.0`, version, prefix: PRODUCTS[name].prefix, commits, targets: PRODUCTS[name].targets,
});

test('productBump: a major token on a Dino-only commit bumps Dino but not RTST', () => {
    assert.equal(bumpOf('dino', '2.0.0', [dinoCommit]), 'major');
    assert.equal(bumpOf('rtst', '2.0.0', [dinoCommit]), 'other');
});

test('productBump: a major token on a core commit bumps both products', () => {
    assert.equal(bumpOf('dino', '2.0.0', [coreCommit]), 'major');
    assert.equal(bumpOf('rtst', '2.0.0', [coreCommit]), 'major');
});

test('productBump: no major version move, or no token, is not a major', () => {
    assert.equal(bumpOf('dino', '1.0.1', [dinoCommit]), 'other');
    assert.equal(bumpOf('dino', '2.0.0', [{ message: 'fix: y', files: dinoCommit.files }]), 'other');
    assert.equal(productBump({ baseTag: null, version: '1.0.0', prefix: 'dino-v', commits: [], targets: PRODUCTS.dino.targets }), 'major');
});

test('parseCommits splits messages from their changed files', () => {
    const raw = '\u0001fix: a\n\u0002\n\nsrc/a.cs\nsrc/b.cs\n\u0001fix: b\n\u0002\n\nsrc/c.cs\n';
    const commits = parseCommits(raw);
    assert.deepEqual(commits.map((c) => c.files), [['src/a.cs', 'src/b.cs'], ['src/c.cs']]);
});

// Local mode (Slice 180).
test('parseLocalArgs reads --local, --base and --files, defaulting the base to origin/main', () => {
    const { repoRoot, ...plain } = parseLocalArgs(['--local']);
    assert.ok(repoRoot);
    assert.deepEqual(plain, { local: true, files: false, stdin: false, pickOutputs: false, runGroups: null, base: 'origin/main' });
    const { repoRoot: explicit, ...withFlags } = parseLocalArgs(['--local', '--base', 'main', '--files', '--repo-root', 'X']);
    assert.equal(explicit, 'X');
    assert.deepEqual(withFlags, { local: true, files: true, stdin: false, pickOutputs: false, runGroups: null, base: 'main' });
    assert.equal(parseLocalArgs(['--pick-outputs']).pickOutputs, true);
    assert.equal(parseLocalArgs(['--run-groups', 'shared']).runGroups, 'shared');
    assert.equal(parseLocalArgs([]).local, false);
});

test('localChangedFiles lists committed, uncommitted and untracked files since the merge base; an unknown base is null', () => {
    const dir = mkdtempSync(join(tmpdir(), 'ship-local-'));
    const run = (...args) => execFileSync('git', args, { cwd: dir, stdio: 'ignore' });
    try {
        run('init', '-b', 'main');
        run('config', 'user.email', 't@example.com');
        run('config', 'user.name', 't');
        writeFileSync(join(dir, 'a.txt'), 'a');
        run('add', '.');
        run('commit', '-m', 'base');
        run('checkout', '-b', 'topic');
        writeFileSync(join(dir, 'b.txt'), 'b');
        run('add', '.');
        run('commit', '-m', 'topic');
        writeFileSync(join(dir, 'a.txt'), 'a2');
        writeFileSync(join(dir, 'c.txt'), 'c');
        mkdirSync(join(dir, 'sub'));
        writeFileSync(join(dir, 'sub', 'd.txt'), 'd');
        // The repo is named explicitly, the caller's own directory (this checkout) is never read; a subfolder gives repo-root paths.
        assert.deepEqual(localChangedFiles('main', dir).sort(), ['a.txt', 'b.txt', 'c.txt', 'sub/d.txt']);
        assert.deepEqual(localChangedFiles('main', join(dir, 'sub')).sort(), ['a.txt', 'b.txt', 'c.txt', 'sub/d.txt']);
        assert.equal(localChangedFiles('no-such-branch', dir), null);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('localChangedFiles returns non-ASCII paths as they are, not quoted and octal-escaped', () => {
    const dir = mkdtempSync(join(tmpdir(), 'ship-local-'));
    const run = (...args) => execFileSync('git', args, { cwd: dir, stdio: 'ignore' });
    try {
        run('init', '-b', 'main');
        run('config', 'user.email', 't@example.com');
        run('config', 'user.name', 't');
        run('config', 'core.quotePath', 'true');
        writeFileSync(join(dir, 'a.txt'), 'a');
        run('add', '.');
        run('commit', '-m', 'base');
        mkdirSync(join(dir, 'content', 'dino', 'caf\u00e9'), { recursive: true });
        writeFileSync(join(dir, 'content', 'dino', 'caf\u00e9', 'story.md'), 'x');
        writeFileSync(join(dir, 'caf\u00e9.txt'), 'x');
        run('add', 'caf\u00e9.txt');
        assert.deepEqual(localChangedFiles('main', dir).sort(), ['caf\u00e9.txt', 'content/dino/caf\u00e9/story.md']);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('localChangedFiles returns an empty list for a clean tree', () => {
    const dir = mkdtempSync(join(tmpdir(), 'ship-local-'));
    const run = (...args) => execFileSync('git', args, { cwd: dir, stdio: 'ignore' });
    try {
        run('init', '-b', 'main');
        run('config', 'user.email', 't@example.com');
        run('config', 'user.name', 't');
        writeFileSync(join(dir, 'a.txt'), 'a');
        run('add', '.');
        run('commit', '-m', 'base');
        assert.deepEqual(localChangedFiles('main', dir), []);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('local mode: a Dino-only UI change touches the Dino targets and not the RTST ones; unknown changes build everything', () => {
    const dino = targetsOf(['src/Dino/DinoReader.App/Views/ReaderPage.xaml']);
    assert.deepEqual([dino.dinoapp, dino.dinowin, dino.android, dino.windows], [true, true, false, false]);
    assert.ok(Object.values(targetsOf(null)).every(Boolean));
});

test('Slice 218: a Windows change in a release the Store never got is submitted by the next core-only release', () => {
    const infra = 'src/Shared/Sirous.Reading.Infrastructure/Reading/SherpaEngineFactory.cs';
    const core = 'src/Shared/Sirous.Reading.Application/X.cs';
    // Last Store submission was before the Infrastructure change; the last release (the base of `changedFiles`) is a core-only one after it.
    const plans = plan([core], []);
    plans.rtst.storeChangedFiles = [infra, core];
    const next = shipTargetsPerProduct({ plans });
    assert.deepEqual([next.windows, next.windowsstore], [true, true]);
    // Without the Store base (the old behaviour) the same release is skipped.
    assert.equal(shipTargetsPerProduct({ plans: plan([core], []) }).windowsstore, false);
});

test('Slice 218: nothing Windows-specific since the last Store submission submits nothing; a Store-only backlog still builds the MSIX', () => {
    const core = 'src/Shared/Sirous.Reading.Application/X.cs';
    const plans = plan([core], []);
    plans.rtst.storeChangedFiles = [core];
    assert.equal(shipTargetsPerProduct({ plans }).windowsstore, false);
    // The release diff is empty (e.g. docs only) but a Windows change is still unsubmitted: the release must build and carry the MSIX.
    const backlog = plan([], []);
    backlog.rtst.storeChangedFiles = ['src/Rtst/ReadTheStupidText.App/App.xaml.cs'];
    const flags = shipTargetsPerProduct({ plans: backlog });
    assert.deepEqual([flags.windows, flags.windowsstore, flags.android], [true, true, false]);
});

test('Slice 218: the Store marker tag is not an rtst-v release tag', () => {
    assert.equal(newestAppTag(['rtst-store-v1.80.0', 'rtst-v1.76.1'], PRODUCTS.rtst.prefix), 'rtst-v1.76.1');
    assert.equal(newestAppTag(['rtst-store-v1.80.0', 'rtst-v1.76.1'], PRODUCTS.rtst.store.prefix), 'rtst-store-v1.80.0');
});

const INFRA = 'src/Shared/Sirous.Reading.Infrastructure/Reading/SherpaEngineFactory.cs';
const CORE = 'src/Shared/Sirous.Reading.Application/X.cs';

/** A throwaway repo; `commit(file, tag...)` adds a change under that path and tags it. */
function withRepo(body) {
    const dir = mkdtempSync(join(tmpdir(), 'ship-store-'));
    const run = (...args) => execFileSync('git', args, { cwd: dir, stdio: 'ignore' });
    let n = 0;
    const commit = (file, ...tags) => {
        mkdirSync(join(dir, file, '..'), { recursive: true });
        writeFileSync(join(dir, file), String(n++));
        run('add', '.');
        run('commit', '-m', `c${n}`);
        tags.forEach((tag) => run('tag', tag));
    };
    try {
        run('init', '-b', 'main');
        run('config', 'user.email', 't@example.com');
        run('config', 'user.name', 't');
        run('config', 'commit.gpgsign', 'false');
        run('config', 'tag.gpgsign', 'false');
        body(dir, commit);
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

function flagsFor(dir) {
    const plans = { rtst: planFor('rtst', 'RTST_VERSION_UNSET', dir), dino: planFor('dino', 'DINO_VERSION_UNSET', dir) };
    return { plans, flags: shipTargetsPerProduct({ plans }) };
}

test('Slice 218 (git): core, then Windows with a failed Store submission, then core, submits the Windows change', () => {
    withRepo((dir, commit) => {
        commit('README.txt', 'rtst-v1.0.0', 'rtst-store-v1.0.0', 'dino-v1.0.0');
        commit(CORE, 'rtst-v1.1.0');
        commit(INFRA, 'rtst-v1.2.0'); // released, but no rtst-store-v1.2.0: the submission was skipped or failed
        commit(CORE);
        const { plans, flags } = flagsFor(dir);
        assert.deepEqual(plans.rtst.changedFiles, [CORE]);
        assert.deepEqual(plans.rtst.storeChangedFiles.sort(), [CORE, INFRA]);
        assert.deepEqual([flags.windows, flags.windowsstore], [true, true]);
    });
});

test('Slice 218 (git): with the marker at the newest release, a core-only release submits nothing', () => {
    withRepo((dir, commit) => {
        commit(INFRA, 'rtst-v1.0.0', 'rtst-store-v1.0.0', 'dino-v1.0.0');
        commit(CORE);
        const { flags } = flagsFor(dir);
        assert.deepEqual([flags.windows, flags.windowsstore], [true, false]);
    });
});

test('Slice 218 (git): no marker tag falls back to the release diff, never to shipping everything', () => {
    withRepo((dir, commit) => {
        commit(INFRA, 'rtst-v1.0.0', 'dino-v1.0.0');
        commit(CORE);
        const { plans, flags } = flagsFor(dir);
        assert.equal(plans.rtst.storeChangedFiles, undefined);
        assert.deepEqual([flags.windows, flags.windowsstore, flags.android], [true, false, true]);
        assert.deepEqual([flags.dinoios, flags.dinostore], [true, true]); // an Application change selects the store job too (Slice 302)
    });
});

test('Slice 218 (git): an unreadable store diff is null, which leaves the plan on the release diff', () => {
    withRepo((dir, commit) => {
        commit(CORE, 'rtst-v1.0.0', 'dino-v1.0.0');
        assert.equal(changedFilesSince('rtst-store-v9.9.9', dir), null);
        const plans = plan([CORE], []);
        plans.rtst.storeChangedFiles = changedFilesSince('rtst-store-v9.9.9', dir) ?? undefined;
        assert.equal(shipTargetsPerProduct({ plans }).windowsstore, false);
    });
});

test('Slice 222: a Dino-only run with a pending Store change builds and submits the MSIX (the rtst version is always computed by GitVersion)', () => {
    const dinoOnly = plan([], ['src/Dino/DinoReader.Core/Parser.cs']);
    dinoOnly.rtst.storeChangedFiles = ['src/Rtst/ReadTheStupidText.App/App.xaml.cs'];
    const flags = shipTargetsPerProduct({ plans: dinoOnly });
    assert.deepEqual([flags.windows, flags.windowsstore, flags.dinoapp], [true, true, true]);
});

test('Slice 222: the newest Store marker wins whatever order the tags come in, so a marker for an older release never moves the base back', () => {
    const prefix = PRODUCTS.rtst.store.prefix;
    assert.equal(newestAppTag(['rtst-store-v1.77.0', 'rtst-store-v1.79.0', 'rtst-store-v1.78.3'], prefix), 'rtst-store-v1.79.0');
});

test('Slice 222: the marker job never moves or adds an older marker', () => {
    const job = readFileSync(`${WORKFLOWS_DIR}release-rtst.yml`, 'utf8').split('store-submit-mark:')[1].split('testflight-submit:')[0];
    assert.match(job, /existing" = "\$sha"/);
    assert.match(job, /\[ -n "\$existing" \].*exit 0/);
    assert.match(job, /not adding an older marker/);
    assert.doesNotMatch(job, /--force|-X PATCH/);
});

// ---- Slice 317 item 5: Dino's Microsoft Store marker (`dino-store-v<x.y.z>`), the twin of RTST's ----

const DINO_APP_FILE = 'src/Dino/DinoReader.App/App.xaml.cs';
process.env.DINOREADER_STORE_APP_ID = 'test-store-app-id'; // the Dino Store submit exists, so its markers count (the review-fix-6 test unsets it)

test('Slice 317: a Dino release whose Store submission failed is resubmitted by the next release that runs, even one that changes no Dino Windows file (release-dino starts only on a Dino or core path push or a dispatch)', () => {
    const next = plan([], []);
    next.dino.storeChangedFiles = [DINO_APP_FILE]; // the last dino-store-v marker is older than this change
    const flags = shipTargetsPerProduct({ plans: next });
    assert.deepEqual([flags.dinowinstore, flags.dinowin], [true, true]); // the pending submit is the submit flag; it also turns the MSIX build on (like RTST's windowsstore -> windows)
    const idle = shipTargetsPerProduct({ plans: plan([], []) });
    assert.deepEqual([idle.dinowinstore, idle.dinowin], [false, false]); // nothing changed in this release, nothing is submitted
});

test('Slice 317: nothing Dino-Windows since the last Dino Store submission submits nothing and builds no MSIX', () => {
    const plans = plan([], []);
    plans.dino.storeChangedFiles = ['content/dino/lion-and-mouse/story.md'];
    const flags = shipTargetsPerProduct({ plans });
    assert.deepEqual([flags.dinowinstore, flags.dinowin], [false, false]);
});

test('Slice 317 review fix 9: after a successful submit (marker at HEAD, empty diff) a later release builds the MSIX only for its own Dino Windows change', () => {
    const cleared = plan([], ['src/Dino/DinoReader.Core/Parser.cs']);
    cleared.dino.storeChangedFiles = [];
    const own = shipTargetsPerProduct({ plans: cleared });
    assert.deepEqual([own.dinowinstore, own.dinowin], [true, true]); // its own change builds and submits
    const rtstOnly = plan(['src/Rtst/ReadTheStupidText.App/X.cs'], []);
    rtstOnly.dino.storeChangedFiles = [];
    const flags = shipTargetsPerProduct({ plans: rtstOnly });
    assert.deepEqual([flags.dinowinstore, flags.dinowin], [false, false]); // a cleared marker no longer forces the MSIX build
});

test('Slice 317: the Dino marker tag is not a dino-v release tag, and the newest one wins', () => {
    assert.equal(newestAppTag(['dino-store-v1.90.0', 'dino-v1.88.2'], PRODUCTS.dino.prefix), 'dino-v1.88.2');
    assert.equal(newestAppTag(['dino-store-v1.88.0', 'dino-store-v1.90.0', 'dino-v1.88.2'], PRODUCTS.dino.store.prefix), 'dino-store-v1.90.0');
});

test('Slice 317 review fix 6 (git): with DINOREADER_STORE_APP_ID unset the Dino marker logic is off and the flag follows the release diff only', () => {
    withRepo((dir, commit) => {
        commit('README.txt', 'dino-v1.0.0', 'dino-store-v1.0.0', 'rtst-v1.0.0');
        commit(DINO_APP_FILE, 'dino-v1.1.0'); // no dino-store-v1.1.0 marker
        commit('content/dino/lion-and-mouse/story.md');
        const saved = process.env.DINOREADER_STORE_APP_ID;
        try {
            delete process.env.DINOREADER_STORE_APP_ID;
            assert.equal(planFor('dino', 'DINO_VERSION_UNSET', dir).storeChangedFiles, undefined);
            process.env.DINOREADER_STORE_APP_ID = 'abc';
            assert.ok(planFor('dino', 'DINO_VERSION_UNSET', dir).storeChangedFiles.includes(DINO_APP_FILE));
        } finally {
            if (saved === undefined) delete process.env.DINOREADER_STORE_APP_ID; else process.env.DINOREADER_STORE_APP_ID = saved;
        }
    });
});

test('Slice 317 (git): a Dino app change in a release with no marker is submitted by the next Dino release', () => {
    withRepo((dir, commit) => {
        commit('README.txt', 'dino-v1.0.0', 'dino-store-v1.0.0', 'rtst-v1.0.0');
        commit(DINO_APP_FILE, 'dino-v1.1.0'); // released, but no dino-store-v1.1.0: the submission failed
        commit('content/dino/lion-and-mouse/story.md');
        const { plans, flags } = flagsFor(dir);
        assert.deepEqual(plans.dino.changedFiles, ['content/dino/lion-and-mouse/story.md']);
        assert.deepEqual(plans.dino.storeChangedFiles.sort(), ['content/dino/lion-and-mouse/story.md', DINO_APP_FILE]);
        assert.equal(flags.dinowin, true);
    });
});

test('Slice 317: the Dino marker job mirrors the RTST one (never moves or adds an older marker)', () => {
    const job = readFileSync(`${WORKFLOWS_DIR}release-dino.yml`, 'utf8').split('store-submit-dino-mark:')[1].split('testflight-submit-dino:')[0];
    assert.match(job, /needs\.store-submit-dino\.result == 'success'/);
    assert.match(job, /MARKER_TAG: dino-store-v/);
    assert.match(job, /existing" = "\$sha"/);
    assert.match(job, /not adding an older marker/);
    assert.doesNotMatch(job, /--force|-X PATCH/);
});

test('Slice 599: only release-dino.yml play-test-dino runs play-upload.mjs; no workflow names the production track; play-submit.yml is dispatch-only', () => {
    for (const file of readdirSync(WORKFLOWS_DIR).filter((f) => /\.ya?ml$/.test(f))) {
        const text = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8');
        assert.doesNotMatch(text, /tracks\/production|track: *['"]?production|\btrack:\s*production/i, file);
        if (file === 'play-submit.yml') continue;
        if (file === 'release-dino.yml') {
            const outside = text.replace(/^\s*#.*$/gm, '').replace(/^ {2}play-test-dino:\r?\n(?:(?: {4}|\r?\n).*\r?\n?)*/m, '');
            assert.doesNotMatch(outside, /play-upload\.mjs|androidpublisher/, file);
            assert.match(text, /^ {2}play-test-dino:/m);
            assert.match(text, /node \.github\/scripts\/play-upload\.mjs uk\.sirous\.dinoreader/);
        } else {
            assert.doesNotMatch(text, /play-upload\.mjs|androidpublisher/, file);
        }
    }
    assert.equal(TEST_TRACK, 'internal');
    const script = readFileSync(fileURLToPath(new URL('./play-upload.mjs', import.meta.url)), 'utf8').replace(/^\s*\/\/.*$/gm, '');
    assert.doesNotMatch(script, /production|beta/i, 'play-upload.mjs must not name production, beta or Public beta');
    const catchUpScript = readFileSync(fileURLToPath(new URL('./play-alpha-catch-up.mjs', import.meta.url)), 'utf8').replace(/^\s*\/\/.*$/gm, '');
    assert.doesNotMatch(catchUpScript, /production|beta/i, 'play-alpha-catch-up.mjs must not name production, beta or Public beta');
    const catchUp = readFileSync(`${WORKFLOWS_DIR}play-alpha-catch-up.yml`, 'utf8');
    const catchUpOn = catchUp.split(/^on:\r?\n/m)[1].split(/^\S/m)[0];
    assert.deepEqual([...catchUpOn.matchAll(/^ {2}(\w+):/gm)].map((m) => m[1]), ['schedule', 'workflow_dispatch']);
    // Owner, 2026-12-26: closed testing (which Google reviews) is fed once a day: one cron, a fixed minute and hour.
    assert.deepEqual([...catchUpOn.matchAll(/cron:\s*'([^']+)'/g)].map((m) => m[1]), ['17 5 * * *']);
    assert.match(catchUp, /- name: Refuse any ref but main\r?\n\s+env:\r?\n\s+REF: \$\{\{ github\.ref \}\}\r?\n\s+run: \|[\s\S]*?if \[ "\$REF" != "refs\/heads\/main" \]; then [^\n]*exit 1; fi/);
    assert.match(catchUp, /timeout-minutes: \d+/);
    const play = readFileSync(`${WORKFLOWS_DIR}play-submit.yml`, 'utf8');
    const refusal =play.split(/- name: Refuse any ref but main\r?\n/)[1].split(/\r?\n\s*- name: /)[0];
    assert.match(refusal, /REF: \$\{\{ github\.ref \}\}/);
    assert.match(refusal, /run: \|[\s\S]*if \[ "\$REF" != "refs\/heads\/main" \]; then [^\n]*exit 1; fi/);
    const onBlock = play.split(/^on:\r?\n/m)[1].split(/^\S/m)[0];
    assert.deepEqual([...onBlock.matchAll(/^ {2}(\w+):/gm)].map((m) => m[1]), ['workflow_dispatch']);
});

test('Slice 521: the in-review text play-submit.yml greps for is part of the script SKIP_NOTICE', () => {
    const play = readFileSync(`${WORKFLOWS_DIR}play-submit.yml`, 'utf8');
    const grepped = play.match(/grep -q "([^"]+)" play-upload\.log/)[1];
    assert.ok(SKIP_NOTICE.includes(grepped), `workflow greps "${grepped}", script says "${SKIP_NOTICE}"`);
});

// ---- "Changed after merge" (Slice 239): the store upload is its own workflow, the release workflows ignore store-book folders ----
/** GitHub glob: `**` crosses folders (also a lone `**`), `*` stays inside one. (matchesPattern's `**` is for the narrower patterns of GROUPS.) */
function globMatches(file, pattern) {
    const body = pattern.replace(/[.+?^${}()|[\]\\]/g, '\\$&').replace(/\*\*/g, '@@').replace(/\*/g, '[^/]*').replace(/@@/g, '.*');
    return new RegExp(`^${body}$`).test(file);
}

/** GitHub `paths` semantics for one file: the last matching pattern decides (a `!` pattern excludes), no match = no run. */
function pushRuns(paths, file) {
    let runs = false;
    for (const pattern of paths) {
        const negated = pattern.startsWith('!');
        if (globMatches(file, negated ? pattern.slice(1) : pattern)) runs = !negated;
    }
    return runs;
}

function pushPathsOf(workflow) {
    const lines = readFileSync(`${WORKFLOWS_DIR}${workflow}`, 'utf8').split(/\r?\n/);
    const start = lines.findIndex((line) => line === '    paths:');
    assert.ok(start >= 0, `${workflow}: no push paths`);
    const out = [];
    for (const line of lines.slice(start + 1)) {
        const item = /^      - '(.+)'$/.exec(line);
        if (!item) break;
        out.push(item[1]);
    }
    return out;
}

for (const workflow of ['release-dino.yml']) { // Slice 507: release-rtst.yml has no push paths
    test(`${workflow} ignores every book folder, audio clips included (Slice 265)`, () => {
        const paths = pushPathsOf(workflow);
        assert.equal(pushRuns(paths, 'content/dino/x-marks-the-treasure/story.md'), false);
        assert.equal(pushRuns(paths, 'content/dino/x-marks-the-treasure/pictures/1.jpg'), false);
        assert.ok(BOOK_STEMS.length > 0, 'content/dino has no book folders');
        for (const stem of BOOK_STEMS) assert.equal(pushRuns(paths, `content/dino/${stem}/book.json`), false, stem);
        assert.equal(pushRuns(paths, 'content/dino/three-little-pigs/audio/fa/manifest.json'), false);
        assert.equal(pushRuns(paths, 'content/dino/three-little-pigs/audio/fa/0a1b2c3d4e5f6071-Hali-gemini-tts-6de2d2f6.m4a'), false);
    });
}

test('a mixed push (a book plus Dino code) still starts release-dino.yml; shared code starts both release workflows', () => {
    const mixed = ['content/dino/x-marks-the-treasure/story.md', 'src/Dino/DinoReader.Core/Parser.cs'];
    assert.equal(mixed.some((file) => pushRuns(pushPathsOf('release-dino.yml'), file)), true);
    for (const workflow of ['release-dino.yml']) { // Slice 507: release-rtst.yml has no push paths
        for (const file of ['src/Shared/Sirous.Reading.Domain/X.cs', '.github/workflows/release-shared.yml', 'GitVersion.yml']) assert.equal(pushRuns(pushPathsOf(workflow), file), true, `${workflow}: ${file}`);
    }
});

// Slice 369 (review): the release workflows' push paths are written by hand, so they are checked against GROUPS here.
// (release-dino.yml's list is already compared with GROUPS by the "release-dino.yml push paths equal ..." test above.)
// dino-store.yml is not in any GROUPS entry (it ships books, not an app) but only the store workflow reads it.
// The iOS simulator flow (Slice 244) is a dispatch-only test: no GROUPS entry reads its scripts or flows either.
// Slice 291: the same for the dispatch-only App Store screenshot run (store-screenshots.yml, its flows and ios-sim-store-shots.sh, which ios-sim-*.sh already covers).
// Slice 507: release-rtst.yml has no push trigger any more, so its push-paths tests (every RTST group runs it, no Dino-only path does) are gone;
// the "no automatic trigger" test above pins that. A docs-only change still plans nothing:
test('a docs-only change set plans no target (nothing a docs-only merge could use)', () => {
    assert.deepEqual(targetsOf(['docs/plan/slices/369-release-workflow-per-product.md', 'plan.md']), NONE);
});

test('dino-store.yml runs for every new book pin and workflow_dispatch, and has its own concurrency group', () => {
    const paths = pushPathsOf('dino-store.yml');
    // Slice 675 D-removal: the books are not in this repo, so a book change is a new content.lock and no path under content/dino names a trigger any more.
    assert.equal(pushRuns(paths, 'content.lock'), true);
    assert.equal(pushRuns(paths, 'content/dino/x-marks-the-treasure/story.md'), false);
    assert.doesNotMatch(readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8'), /only-route|git lfs|\.lfsconfig|steps\.manifests\.outputs\.route/);
    const text = readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8');
    assert.match(text, /group: dino-store\r?\n\s+cancel-in-progress: false/);
    assert.match(text, /workflow_dispatch:/);
    for (const workflow of ['release-rtst.yml', 'release-dino.yml', 'release-shared.yml']) assert.doesNotMatch(readFileSync(`${WORKFLOWS_DIR}${workflow}`, 'utf8'), /publish-store-books\.mjs --/);
    assert.match(text, /schedule:\r?\n\s+- cron: /);
    assert.match(text, /publish-store-books\.mjs --by-book --delist [^\n]*--bucket-state "\$RUNNER_TEMP\/live-store\.json" --audio-verdict "\$RUNNER_TEMP\/audio-verdict\.json"\r?\n/);
    assert.doesNotMatch(text, /content-changed/);
});

test('dino-store.yml publishes a new book without asking a store: no sale-product check, no store keys, and the closed list of sold books starts a run (Slice 793)', () => {
    assert.equal(pushRuns(pushPathsOf('dino-store.yml'), '.github/scripts/books-sold-one-by-one.mjs'), true);
    assert.doesNotMatch(readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8'), /REQUIRE_SALE_PRODUCTS|require-sale-products|PLAY_SERVICE_ACCOUNT|ASC_API_|MS_SUBMISSION_|MICROSOFT_ADDON_IDS/);
});

// Slice 711 B: the store books go up one by one, so the order of the steps and the time limit are what keep a run from losing or cutting work.
test('dino-store.yml checks audio and schema before the book loop, verifies and previews after it, and stops starting books well before the job limit', () => {
    const text = readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8').replaceAll('\r\n', '\n');
    const at = (needle) => {
        const index = text.indexOf(needle);
        assert.ok(index >= 0, `dino-store.yml lacks: ${needle}`);
        return index;
    };
    const order = ['JOB_STARTED=$(date +%s)', 'name: Check that every book\'s audio is complete', '--audio-behind', '-- check-schema', 'publish-store-books.mjs --by-book', 'publish-store-books.mjs --verify'].map(at);
    assert.doesNotMatch(text, /--preview-behind|--previews /, 'Slice 804 A: the previews are built inside the book loop, not in steps after it');
    assert.deepEqual(order, [...order].sort((a, b) => a - b));
    const limit = Number(/timeout-minutes: (\d+)/.exec(text)[1]);
    const stop = Number(/--stop-after-minutes (\d+)/.exec(text)[1]);
    assert.ok(stop <= limit - 45, `no new book may start after ${stop} of ${limit} minutes`);
    assert.match(text, /--started "\$JOB_STARTED"/);
    // Every failing step reads the book loop's outputs; a left or failed book ends the job red.
    for (const output of ['audio_failed', 'build_status', 'failed', 'left', 'built', 'ran']) assert.match(text, new RegExp(`steps\\.publish\\.outputs\\.${output}\\b`), output);
    assert.doesNotMatch(text, /steps\.(?:build|audio)\.outputs/);
});

// Slice 675: the books are not in the checkout, so a step that reads content/dino before the job's first fetch fails (2026-12-19: "Read the live store state" ran first and no book could reach the store).
const READS_BOOKS = /--run-groups dinotests|publish-store-books\.mjs|DinoReader\.BookBuilder|DinoReader\.Tests|store-products\.mjs|check-public-name\.mjs|compare-live-store\.mjs/;

const runStepsOf = (job) => job.split(/\n(?= {6}- )/).slice(1).map((step) => step.split('\n').filter((line) => !line.trim().startsWith('#')).join('\n'));

test('no workflow job reads the books before it has fetched them', () => {
    let checked = 0;
    for (const file of readdirSync(WORKFLOWS_DIR).filter((name) => name.endsWith('.yml'))) {
        const text = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').replaceAll('\r\n', '\n');
        for (const job of text.split(/\n(?= {2}[\w-]+:\n)/)) {
            const steps = runStepsOf(job);
            const fetched = steps.findIndex((step) => step.includes('uses: ./.github/actions/dino-content'));
            if (fetched < 0) {
                // Slice 726d: some Dino tests read a book's story.md, so a job that runs them must fetch.
                const unfetched = steps.find((step) => /dotnet test \S*DinoReader\.Tests/.test(step));
                assert.equal(unfetched, undefined, `${file}: this step runs the Dino tests in a job that never fetches the books:\n${unfetched}`);
                continue;
            }
            checked += 1;
            const early = steps.slice(0, fetched).find((step) => READS_BOOKS.test(step));
            assert.equal(early, undefined, `${file}: this step reads the books before the fetch:\n${early}`);
        }
    }
    assert.ok(checked >= 5, `only ${checked} jobs fetch the books`);
});

// Slice 675: these read each book's version on main with `content.mjs show`, which needs the read key in the step's own env (2026-12-19: the suite had none, and the first release run after the books left this repo failed).
const READS_MAIN_VERSIONS = /dotnet test \S*DinoReader\.Tests|--run-groups dinotests|DinoReader\.BookBuilder .*-- check$/m;

test('every step that reads the books as they are on main has the content store read key', () => {
    let checked = 0;
    for (const file of readdirSync(WORKFLOWS_DIR).filter((name) => name.endsWith('.yml'))) {
        for (const step of runStepsOf(readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').replaceAll('\r\n', '\n')).filter((text) => READS_MAIN_VERSIONS.test(text))) {
            checked += 1;
            for (const name of ['ACCOUNT_ID', 'READ_ACCESS_KEY_ID', 'READ_SECRET_ACCESS_KEY']) assert.match(step, new RegExp(`^ {10}DINO_CONTENT_R2_${name}: `, 'm'), `${file}: this step has no ${name}:\n${step}`);
        }
    }
    assert.ok(checked >= 4, `only ${checked} steps found`);
});

test('dino-store.yml: the steps that only build or check with .NET get none of the job\'s Cloudflare keys (Slice 719)', () => {
    const steps = runStepsOf(readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8').replaceAll('\r\n', '\n'));
    const dotnet = steps.filter((step) => /dotnet (?:run|build) .*tools\/dino\/DinoReader\.BookBuilder/.test(step));
    assert.equal(dotnet.length, 3, 'the audio check, the schema check and the build (Slice 804 A: the preview builds run from the book loop, whose builder has the keys removed by toolEnv)');
    for (const step of dotnet) {
        for (const name of ['CLOUDFLARE_API_TOKEN', 'CLOUDFLARE_ACCOUNT_ID', 'CLOUDFLARE_PURGE_TOKEN']) assert.match(step, new RegExp(`^ {10}${name}: ''$`, 'm'), step);
    }
});

test('a pull request that moves the book pin runs the clip test and the Farsi word check (Slice 719)', () => {
    const text = readFileSync(`${WORKFLOWS_DIR}tests.yml`, 'utf8').replaceAll('\r\n', '\n');
    const job = text.split(/\n(?= {2}[\w-]+:\n)/).find((part) => part.startsWith('  dino-content:\n'));
    const command = runStepsOf(job).find((step) => step.includes('dotnet test'));
    for (const name of ['AudioClipManifestTests', 'FarsiGlossaryTests', 'TranslationOnlyLanguageTests']) assert.ok(command.includes(`--filter-class "DinoReader.Tests.${name}"`), name);
});

test('dino-store.yml push paths cover every path of the dinostore group (one source of truth) plus its own extras', () => {
    const paths = pushPathsOf('dino-store.yml');
    const probe = (entry) => (entry.endsWith('/') ? `${entry}sub/file.x` : entry);
    // content/dino/ stays in the group for a diff of an old branch (and of the removal itself), but the workflow's trigger for a book change is the new content.lock (Slice 675).
    for (const entry of GROUPS.dinostore.include.filter((item) => item !== 'content/dino/')) assert.equal(pushRuns(paths, probe(entry)), true, `dinostore path not covered by dino-store.yml: ${entry}`);
    for (const extra of ['src/Dino/DinoReader.App/ShippedTitles.cs', '.github/workflows/dino-store.yml']) assert.equal(pushRuns(paths, extra), true, extra);
});

// Owner, 2026-12-07: "it is just pictures so no check should be running on them". Every PR still has a check to wait
// on: pr-gate.yml's `all-checks` runs on every PR with no path filter (Slice 456).
test('a picture-only pin change starts no tools-selftests check, but an audio or story change does (the scope job reads the moved paths)', () => {
    // Slice 675 D-removal: no path under content/dino starts the workflow (the folder is not in this repo); a new pin does, and its `scope` job drops the picture-only paths.
    assert.equal(pushRuns(readPullRequestPaths('tools-selftests.yml'), 'content/dino/x-marks-the-treasure/story.md'), false);
    const text = readFileSync(`${WORKFLOWS_DIR}tools-selftests.yml`, 'utf8');
    assert.match(text, /\(pictures\/\|high-res\/\|characters\/\|\[\^\/\]\*\\\.jpg\$\|art\\\.md\$\)/, 'the scope job keeps the picture-only rule');
    assert.doesNotMatch(text, /!content\/dino|Take content\/dino out of the checkout/);
});

// Slice 675 part C3: a new pin of the private book store starts what a content change starts (its scope job then reads the moved paths and a picture-only pin runs nothing), and nothing else.
test('content.lock starts tools-selftests and dino-store, never a release or the site checks', () => {
    assert.equal(pushRuns(readPullRequestPaths('tools-selftests.yml'), 'content.lock'), true);
    assert.equal(pushRuns(pushPathsOf('dino-store.yml'), 'content.lock'), true);
    assert.equal(pushRuns(pushPathsOf('release-dino.yml'), 'content.lock'), false);
    // Slice 734 part C: site-checks has a list of what it reads (no paths-ignore), and neither a pin nor a skill is on it.
    assert.equal(pushRuns(readPullRequestPaths('site-checks.yml'), 'content.lock'), false);
    assert.equal(pushRuns(readPullRequestPaths('site-checks.yml'), '.claude/skills/x/SKILL.md'), false);
    assert.doesNotMatch(readFileSync(`${WORKFLOWS_DIR}site-checks.yml`, 'utf8'), /paths-ignore/);
});

test('every workflow that reads the books uses the shared step, and none of them holds a secret job-wide', () => {
    for (const workflow of ['dino-store.yml', 'tools-selftests.yml', 'dinoreader.yml', 'public-name.yml']) {
        const text = readFileSync(`${WORKFLOWS_DIR}${workflow}`, 'utf8');
        assert.match(text, /uses: \.\/\.github\/actions\/dino-content/, workflow);
        assert.doesNotMatch(text, /pull_request_target/, workflow);
        // A content-store secret is only ever a `with:` input of the shared step or an `env:` of one step (8 or more spaces deep), never at workflow (0-2) or job level (4-6 spaces).
        const shallow = text.split(/\r?\n/).filter((line) => /^ {0,6}DINO_CONTENT_R2_\w+:/.test(line));
        assert.deepEqual(shallow, [], `${workflow}: a content-store secret at workflow or job level`);
    }
});

// Slice 648 E: six books' clips (one line each) went over the 128 KB Linux allows in one environment value, and the step did not start (run 50586006446).
test('the clips the previews need never travel as one environment value (Slice 804 A: the book loop pulls them as one --include argument each)', () => {
    const text = readFileSync(`${WORKFLOWS_DIR}dino-store.yml`, 'utf8');
    assert.doesNotMatch(text, /steps\.needs\.outputs\.includes|preview-clips\.txt/);
    const script = readFileSync(new URL('./publish-store-books.mjs', import.meta.url), 'utf8');
    assert.match(script, /clips\.flatMap\(\(clip\) => \['--include', clip\]\)/);
    const action = readFileSync(`${WORKFLOWS_DIR}../actions/dino-content/action.yml`, 'utf8');
    assert.match(action, /INCLUDE_FILE: \$\{\{ inputs\.include-file \}\}/);
    assert.match(action, /done < "\$INCLUDE_FILE"/);
});

test('pr-gate.yml runs on every pull request (no path filter), so a picture-only PR still has a check to wait on', () => {
    const text = readFileSync(`${WORKFLOWS_DIR}pr-gate.yml`, 'utf8');
    assert.doesNotMatch(text, /^\s+paths(-ignore)?:/m);
});

// ---- Slice 369: one release workflow per product ----
const BOTH = { rtst: true, dino: true };
const RELEASE_CASES = [
    ['a Dino-only change starts only the Dino workflow', ['src/Dino/DinoReader.App/MainPage.xaml.cs'], { rtst: false, dino: true }],
    ['a Dino Core change starts only the Dino workflow', ['src/Dino/DinoReader.Core/Parser.cs'], { rtst: false, dino: true }],
    ['a Dino test change starts only the Dino workflow (its suite)', ['tests/Dino/DinoReader.Tests/ParserTests.cs'], { rtst: false, dino: true }],
    ['a tray-only change starts only the RTST workflow', ['src/Rtst/ReadTheStupidText.Windows.Tray/Input/X.cs'], { rtst: true, dino: false }],
    ['the RTST phone app starts only the RTST workflow', [`${M}/ReaderPage.xaml.cs`], { rtst: true, dino: false }],
    ['a shared engine change starts both', ['src/Shared/Sirous.Reading.Application/Reading/X.cs'], BOTH],
    ['Infrastructure starts both (Dino reads with its Windows engines)', ['src/Shared/Sirous.Reading.Infrastructure/X.cs'], BOTH],
    ['the shared release workflow starts the Dino release (RTST is hand-run only)', ['.github/workflows/release-shared.yml'], { rtst: false, dino: true }],
    ['each product release workflow starts only its own product', ['.github/workflows/release-rtst.yml'], { rtst: true, dino: false }],
    ['docs only start neither', ['CLAUDE.md', 'plan.md', 'docs/plan/slices/1-x.md'], { rtst: false, dino: false }],
    ['a store book starts neither (dino-store.yml owns it)', ['content/dino/x-marks-the-treasure/story.md'], { rtst: false, dino: false }],
    ['a change in both products starts both', ['src/Dino/DinoReader.App/MainPage.xaml.cs', 'src/Rtst/ReadTheStupidText.Windows.Tray/Input/X.cs'], BOTH],
    ['an unknown range starts both', null, BOTH],
];

for (const [name, files, expected] of RELEASE_CASES) {
    test(`releaseWorkflows: ${name}`, () => {
        assert.deepEqual(releaseWorkflows(files), expected);
    });
}

/** Whether a workflow's push `paths` start it for at least one file. */
// Slice 507: an RTST workflow has no push trigger, so no file starts it (and its `paths` are not read).
const startsFor = (workflow, files) => !RTST_HAND_RUN_ONLY.includes(workflow) && files.some((file) => pushRuns(pushPathsOf(workflow), file));

test('push paths: every CASES change set starts the release workflow(s) releaseWorkflows names, and never the other product when it is not named', () => {
    for (const [name, files] of CASES) {
        const wanted = releaseWorkflows(files);
        if (wanted.dino) assert.equal(startsFor('release-dino.yml', files), true, `${name}: release-dino.yml must start`);
        // A Dino-only change must not start the RTST run, and an RTST-only one not the Dino run (docs/other files may start RTST: ship-targets then plans nothing).
        if (wanted.dino && !wanted.rtst) assert.equal(startsFor('release-rtst.yml', files), false, `${name}: release-rtst.yml must not start`);
        if (wanted.rtst && !wanted.dino) assert.equal(startsFor('release-dino.yml', files), false, `${name}: release-dino.yml must not start`);
    }
});

test('push paths: every path of every group starts the workflow(s) of the product(s) it ships (one source of truth, GROUPS)', () => {
    const probe = (entry) => (entry.includes('*') ? entry.replace(/\*/g, 'x') : entry.endsWith('/') ? `${entry}sub/file.x` : entry);
    for (const [group, { include, exclude = [] }] of Object.entries(GROUPS)) {
        for (const entry of include) {
            const file = probe(entry);
            if (exclude.some((pattern) => matchesPattern(file, pattern))) continue;
            const wanted = releaseWorkflows([file]);
            if (wanted.dino) assert.equal(startsFor('release-dino.yml', [file]), true, `${group}: ${file} must start release-dino.yml`);
            if (wanted.dino && !wanted.rtst) assert.equal(startsFor('release-rtst.yml', [file]), false, `${group}: ${file} is Dino-only and must not start release-rtst.yml`);
            if (wanted.rtst && !wanted.dino) assert.equal(startsFor('release-dino.yml', [file]), false, `${group}: ${file} is RTST-only and must not start release-dino.yml`);
        }
    }
});

test('release-dino.yml push paths equal the paths derived from GROUPS (core + every Dino group + sharedroot + dinorelease), like a Dino build workflow', () => {
    const actual = pushPathsOf('release-dino.yml');
    // Slice 734 A3: an app group's exclusion of another platform's app files is a rule of that app's build, not of the release: every one of those files is in some app group.
    const expected = derivedPaths(['core', 'dinoapp', 'dinoios', 'dinowin', 'dinoreader', 'sharedroot', 'dinorelease'], (pattern) => !pattern.startsWith('src/Dino/DinoReader.App/'));
    IGNORED_PATTERNS.forEach((pattern) => expected.add(`!${pattern}`));
    assert.equal(new Set(actual).size, actual.length, 'duplicate path entries');
    assert.deepEqual([...new Set(actual)].sort(), [...expected].sort());
    const excluded = actual.indexOf('!src/Shared/Sirous.Reading.Mobile.Shared/Platforms/**');
    assert.ok(excluded > actual.indexOf('src/Shared/Sirous.Reading.Mobile.Shared/**') && actual.indexOf('src/Shared/Sirous.Reading.Mobile.Shared/**') >= 0, '! must follow the Mobile.Shared glob');
    assert.ok(actual.filter((p) => p.startsWith('src/Shared/Sirous.Reading.Mobile.Shared/Platforms/')).every((p) => actual.indexOf(p) > excluded), 'Platforms re-includes must follow the !');
});

test('per product plan: PRODUCT=dino plans only Dino (the RTST tag is never read), PRODUCT=rtst only RTST, no PRODUCT both', () => {
    const asked = [];
    const plan = (name, versionEnv) => { asked.push([name, versionEnv]); return { changedFiles: [], bump: 'other' }; };
    assert.deepEqual(Object.keys(plansFromEnv({ PRODUCT: 'dino' }, plan)), ['dino']);
    assert.deepEqual(Object.keys(plansFromEnv({ PRODUCT: 'rtst' }, plan)), ['rtst']);
    assert.deepEqual(Object.keys(plansFromEnv({}, plan)).sort(), ['dino', 'rtst']);
    assert.deepEqual(asked, [['dino', 'VERSION'], ['rtst', 'VERSION'], ['rtst', 'RTST_VERSION'], ['dino', 'DINO_VERSION']]);
    assert.throws(() => plansFromEnv({ PRODUCT: 'other' }, plan), /unknown PRODUCT/);
});

test('per product plan: a Dino plan sets only the Dino targets, force_all and a major bump stay inside the product', () => {
    const dinoOnly = shipTargetsPerProduct({ plans: { dino: { changedFiles: ['src/Dino/DinoReader.App/X.cs'], bump: 'other' } } });
    assert.deepEqual(Object.keys(dinoOnly).sort(), [...PRODUCTS.dino.targets, PRODUCTS.dino.store.flag].sort()); // the targets plus the submit flag (Slice 317 item 5)
    assert.deepEqual([dinoOnly.dinoapp, dinoOnly.dinoios, dinoOnly.dinowin, dinoOnly.dinowinstore], [true, true, true, true]);
    const forced = shipTargetsPerProduct({ plans: { rtst: { changedFiles: [], bump: 'other' } }, forceAll: true });
    assert.deepEqual(Object.keys(forced).sort(), [...PRODUCTS.rtst.targets].sort());
    assert.deepEqual([forced.windows, forced.android, forced.ios, forced.windowsstore], [true, true, true, true]);
});

test('the release workflows: own concurrency group per product, a dispatch trigger each, no workflow_call mixed into a caller', () => {
    const groups = [];
    for (const [workflow, product] of [['release-rtst.yml', 'rtst'], ['release-dino.yml', 'dino']]) {
        const text = readFileSync(`${WORKFLOWS_DIR}${workflow}`, 'utf8');
        assert.match(text, /workflow_dispatch:/, workflow);
        assert.doesNotMatch(text, /workflow_call:/, workflow);
        assert.match(text, new RegExp(`product: ${product}\\r?\\n\\s+workflow_file: ${workflow.replace('.', '\\.')}`), workflow);
        const group = /^concurrency:\r?\n\s+group: (.+)\r?\n\s+cancel-in-progress: false/m.exec(text);
        assert.ok(group, `${workflow}: concurrency group with cancel-in-progress: false`);
        for (const prefix of [`release-${product}-dispatch-`, `release-${product}-fix-`, `release-${product}-{0}`]) assert.ok(group[1].includes(prefix), `${workflow}: group names ${prefix}`);
        groups.push(group[1]);
    }
    assert.ok(!groups[0].includes('release-dino') && !groups[1].includes('release-rtst'), 'a product group never names the other product');
    const shared = readFileSync(`${WORKFLOWS_DIR}release-shared.yml`, 'utf8');
    assert.doesNotMatch(shared, /^concurrency:/m, 'release-shared.yml has no group of its own (a group shared with its caller would cancel the caller)');
    assert.match(shared, /^on:\r?\n  workflow_call:/m);
    assert.doesNotMatch(shared, /^  (push|workflow_dispatch):/m);
});

// Slice 707 C review: DinoReader.Tests.NoBundledBooksTests reads every file under .github/ (except scripts/ and CLAUDE.md), so a workflow that starts dinoreader.yml must still run that class.
test('every workflow file that starts dinoreader.yml still starts the dino test job through a small group', () => {
    const workflows = readPullRequestPaths('dinoreader.yml').filter((path) => /^\.github\/workflows\/[^*]+\.yml$/.test(path) && path !== '.github/workflows/dinoreader.yml');
    assert.ok(workflows.length >= 7, 'the paths name the workflows');
    for (const file of workflows) {
        const picked = pickGroups([file]).groups;
        assert.ok(picked.some((entry) => entry.group === 'dino-no-test-books'), `${file} picks dino-no-test-books`);
        assert.equal(jobsFor([file]).dinotests, true, file);
        assert.ok(!picked.some((entry) => /^dino-tests-\d+$/.test(entry.group)), `${file} never runs the whole Dino project`);
    }
});

// ---- Slice 733 part A: the iPhone marker (`dino-ios-v<x.y.z>`) keeps iPhone changes due after a release without an .ipa ----

const DINO_IOS_FILE = 'src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosThing.cs';
const DINO_ANDROID_FILE = 'src/Shared/AndroidRelease.props';

test('Slice 733 A2: a release without an .ipa followed by an Android-only change still selects dinoios', () => {
    const plans = plan([], [DINO_ANDROID_FILE]);
    plans.dino.iosChangedFiles = [DINO_IOS_FILE, DINO_ANDROID_FILE]; // the iPhone change shipped in a release that has no .ipa, so the marker is older
    assert.equal(shipTargetsPerProduct({ plans }).dinoios, true);
    assert.equal(shipTargetsPerProduct({ plans: plan([], [DINO_ANDROID_FILE]) }).dinoios, false); // without the marker rule the iPhone change would be forgotten
});

test('Slice 733 A2: after a release with an .ipa (marker at HEAD) an Android-only change does not select dinoios', () => {
    const plans = plan([], [DINO_ANDROID_FILE]);
    plans.dino.iosChangedFiles = [];
    assert.equal(shipTargetsPerProduct({ plans }).dinoios, false);
    plans.dino.iosChangedFiles = [DINO_ANDROID_FILE];
    assert.equal(shipTargetsPerProduct({ plans }).dinoios, false);
});

test('Slice 733 A2: the iPhone marker tag is not a dino-v tag, and the newest one wins', () => {
    assert.equal(newestAppTag(['dino-ios-v1.90.0', 'dino-v1.88.2'], PRODUCTS.dino.prefix), 'dino-v1.88.2');
    assert.equal(newestAppTag(['dino-ios-v1.88.0', 'dino-ios-v1.90.0'], PRODUCTS.dino.ios.prefix), 'dino-ios-v1.90.0');
});

test('Slice 733 A2: planFor reads the iPhone marker; no marker follows the release diff', () => {
    withRepo((dir, commit) => {
        commit('README.txt', 'dino-v1.0.0', 'dino-ios-v1.0.0', 'rtst-v1.0.0');
        commit(DINO_IOS_FILE, 'dino-v1.1.0'); // released without an .ipa: no dino-ios-v1.1.0
        commit(DINO_ANDROID_FILE, 'dino-v1.2.0', 'dino-store-v1.2.0');
        assert.deepEqual(planFor('dino', 'DINO_VERSION_UNSET', dir).iosChangedFiles.sort(), [DINO_ANDROID_FILE, DINO_IOS_FILE]);
    });
});

// ---- Slice 734 part A: the right lists for the three app builds and the release ----
const DINO_APP_DIR = 'src/Dino/DinoReader.App/';
const ANDROID_PLATFORM_FILE = `${DINO_APP_DIR}Platforms/Android/MainActivity.cs`;
const IOS_PLATFORM_FILE = `${DINO_APP_DIR}Platforms/iOS/AppDelegate.cs`;
const WINDOWS_PLATFORM_FILE = `${DINO_APP_DIR}Platforms/Windows/DinoCursor.cs`;
const DINO_NONE = { dinoapp: false, dinoios: false, dinowin: false };
const dinoFlags = (files) => { const { dinoapp, dinoios, dinowin } = targetsOf(files); return { dinoapp, dinoios, dinowin }; };

test('Slice 734 A3: another platform\'s own app files make only their own platform due', () => {
    assert.deepEqual(dinoFlags([ANDROID_PLATFORM_FILE]), { ...DINO_NONE, dinoapp: true });
    assert.deepEqual(dinoFlags([IOS_PLATFORM_FILE]), { ...DINO_NONE, dinoios: true });
    assert.deepEqual(dinoFlags([WINDOWS_PLATFORM_FILE]), { ...DINO_NONE, dinowin: true });
    for (const name of ['AndroidCardScroll.cs', 'AndroidTextLineSource.cs', 'AndroidTextMeasurer.cs']) assert.deepEqual(dinoFlags([`${DINO_APP_DIR}${name}`]), { ...DINO_NONE, dinoapp: true }, name);
    // Files with only some platform code inside, and the rest of the app, still make all three due.
    for (const name of ['CardScroll.cs', 'TextLineSource.cs', 'IosUpdateTarget.cs', 'MainPage.xaml.cs']) assert.deepEqual(dinoFlags([`${DINO_APP_DIR}${name}`]), { dinoapp: true, dinoios: true, dinowin: true }, name);
    assert.deepEqual(dinoFlags([ANDROID_PLATFORM_FILE, WINDOWS_PLATFORM_FILE]), { ...DINO_NONE, dinoapp: true, dinowin: true });
});

test('Slice 734 A3: a file left out of the iPhone and Windows lists as wholly Android has no code outside #if ANDROID', () => {
    for (const file of ANDROID_ONLY_APP_FILES) {
        const lines = readFileSync(fileURLToPath(new URL(`../../${file}`, import.meta.url)), 'utf8').split(/\r?\n/);
        const code = lines.map((line) => line.trim()).filter((line) => line !== '');
        assert.equal(code[0], '#if ANDROID', `${file}: must start with #if ANDROID`);
        assert.equal(code.at(-1), '#endif', `${file}: must end with the #endif that closes it`);
        const depth = code.reduce((open, line) => { if (/^#if\b/.test(line)) return open + 1; if (/^#endif\b/.test(line)) return open - 1; return open; }, 0);
        assert.equal(depth, 0, `${file}: unbalanced #if`);
        const closedAtLine = code.findIndex((line, index) => index > 0 && code.slice(0, index + 1).reduce((open, text) => open + (/^#if\b/.test(text) ? 1 : /^#endif\b/.test(text) ? -1 : 0), 0) === 0);
        assert.equal(closedAtLine, code.length - 1, `${file}: the first #if ANDROID must stay open to the end, code outside it would build on another platform`);
    }
});

test('Slice 734 A2: the release files start the release but make no app due', () => {
    for (const file of RELEASE_FILES) {
        assert.deepEqual(dinoFlags([file]), DINO_NONE, file);
        assert.equal(releaseWorkflows([file]).dino, true, `${file} must start release-dino.yml`);
        assert.equal(pushRuns(pushPathsOf('release-dino.yml'), file), true, `${file}: release-dino.yml's push paths must start on it`);
        for (const workflow of ['dinoreader-android.yml', 'dinoreader-ios.yml', 'dinoreader-windows.yml']) {
            const startsPullRequest = pushRuns(readPullRequestPaths(workflow), file);
            const windowsOwn = workflow === 'dinoreader-windows.yml' && file === 'GitVersion.dino.yml';
            assert.equal(startsPullRequest, windowsOwn, `${workflow}: ${file}${windowsOwn ? ' must start the Windows pull request build (it computes its own version)' : ' must not start a pull request build'}`);
        }
    }
});

test('Slice 734 A4: compile-dino-test-package.sh starts only the Windows pull request build, never a release or another app', () => {
    const file = '.github/scripts/compile-dino-test-package.sh';
    assert.equal(pushRuns(readPullRequestPaths('dinoreader-windows.yml'), file), true);
    assert.equal(pushRuns(readPullRequestPaths('dinoreader-android.yml'), file), false);
    assert.equal(pushRuns(readPullRequestPaths('dinoreader-ios.yml'), file), false);
    assert.equal(pushRuns(pushPathsOf('release-dino.yml'), file), false);
    assert.deepEqual(dinoFlags([file]), DINO_NONE);
});

test('Slice 734 A3: the three pull request lists keep a platform\'s own files and drop the others\', as GitHub reads them (last match wins)', () => {
    const lists = { android: readPullRequestPaths('dinoreader-android.yml'), ios: readPullRequestPaths('dinoreader-ios.yml'), windows: readPullRequestPaths('dinoreader-windows.yml') };
    const expected = (file) => ({ android: dinoFlags([file]).dinoapp, ios: dinoFlags([file]).dinoios, windows: dinoFlags([file]).dinowin });
    for (const file of [ANDROID_PLATFORM_FILE, IOS_PLATFORM_FILE, WINDOWS_PLATFORM_FILE, `${DINO_APP_DIR}MainPage.xaml.cs`, `${DINO_APP_DIR}CardScroll.cs`, ...ANDROID_ONLY_APP_FILES]) {
        assert.deepEqual({ android: pushRuns(lists.android, file), ios: pushRuns(lists.ios, file), windows: pushRuns(lists.windows, file) }, expected(file), file);
    }
});

// The release: apps with a change not yet released stay due, whatever a release-script fix does (flags are measured from the last tag and the marker tags).
const RELEASE_SCRIPT = '.github/scripts/ios-signing.sh';
const dinoPlan = (changedFiles, extra = {}) => ({ dino: { changedFiles, bump: 'other', ...extra } });
const DUE = (flags) => { const all = shipTargetsPerProduct({ plans: dinoPlan(flags.files, flags.extra) }); return { dinoapp: all.dinoapp, dinoios: all.dinoios, dinowin: all.dinowin, dinowinstore: all.dinowinstore }; };
const NOTHING_DUE = { dinoapp: false, dinoios: false, dinowin: false, dinowinstore: false };

test('Slice 734 A5: a script-only change makes nothing due', () => {
    assert.deepEqual(DUE({ files: [RELEASE_SCRIPT, '.github/workflows/release-shared.yml', '.github/workflows/release-dino.yml'] }), NOTHING_DUE);
});

test('Slice 734 A5: a script fix with an app change still waiting leaves that app due', () => {
    assert.deepEqual(DUE({ files: [RELEASE_SCRIPT, ANDROID_PLATFORM_FILE] }), { ...NOTHING_DUE, dinoapp: true });
    assert.deepEqual(DUE({ files: [RELEASE_SCRIPT, WINDOWS_PLATFORM_FILE] }), { ...NOTHING_DUE, dinowin: true, dinowinstore: true });
    assert.deepEqual(DUE({ files: [RELEASE_SCRIPT, IOS_PLATFORM_FILE] }), { ...NOTHING_DUE, dinoios: true });
});

test('Slice 734 A5: an Android-only change makes Android due only', () => {
    assert.deepEqual(DUE({ files: [ANDROID_PLATFORM_FILE] }), { ...NOTHING_DUE, dinoapp: true });
    assert.deepEqual(DUE({ files: [`${DINO_APP_DIR}AndroidCardScroll.cs`] }), { ...NOTHING_DUE, dinoapp: true });
});

test('Slice 734 A5: a pending Microsoft Store submission after a script-only fix still builds Windows and submits', () => {
    // Since the last store marker a Windows change was never submitted; the new commit only changes a script.
    const plans = dinoPlan([RELEASE_SCRIPT]);
    plans.dino.storeChangedFiles = [WINDOWS_PLATFORM_FILE, RELEASE_SCRIPT];
    const flags = shipTargetsPerProduct({ plans });
    assert.equal(flags.dinowinstore, true);
    assert.equal(flags.dinowin, true, 'the pending submission turns the MSIX build on');
    assert.equal(flags.dinoapp, false);
    assert.equal(flags.dinoios, false);
    // The same pending list after only script fixes would submit nothing.
    plans.dino.storeChangedFiles = [RELEASE_SCRIPT];
    assert.equal(shipTargetsPerProduct({ plans }).dinowinstore, false);
});

test('Slice 734 A5: a pending iPhone change (no .ipa since the marker) stays due after a script-only fix', () => {
    const plans = dinoPlan([RELEASE_SCRIPT]);
    plans.dino.iosChangedFiles = [IOS_PLATFORM_FILE, RELEASE_SCRIPT];
    assert.equal(shipTargetsPerProduct({ plans }).dinoios, true);
    plans.dino.iosChangedFiles = [RELEASE_SCRIPT];
    assert.equal(shipTargetsPerProduct({ plans }).dinoios, false);
});

test('Slice 734 A5: with nothing due the release workflow still starts on a release file, and a release makes no version or tag then (release-shared.yml reads the flags)', () => {
    const shared = readFileSync(`${WORKFLOWS_DIR}release-shared.yml`, 'utf8').replaceAll('\r\n', '\n');
    // release-draft (the only job that makes a draft, which release-publish turns into the tag and release) needs a Dino app output.
    assert.match(shared, /inputs\.product == 'dino' && \(needs\.version\.outputs\.dinoapp == 'true' \|\| needs\.version\.outputs\.dinoios == 'true' \|\| needs\.version\.outputs\.dinowin == 'true'\)/);
});

// ---- Slice 734 part C: the same rule for every other check ----
// Which jobs each workflow asks changed-since-pass.mjs about, and which job of that workflow each name is. A name that is not a job of the workflow never has a pass, so the decision
// would be `everything` forever (safe, but the check is then never narrowed): the test keeps the names honest.
const SINCE_PASS_JOBS = {
    'dinoreader.yml': ['test', 'test-windows'],
    'tests.yml': ['shared', 'shared-windows', 'dino-content'],
    'tools-selftests.yml': ['reader-schema-selftest', 'audio-alignment', 'content-from-bucket', 'flow-lint', 'selftests', 'tool-tests'],
};
const topJobNames = (text) => [...text.matchAll(/^  ([a-z][a-z0-9-]*):\s*$/gm)].map((m) => m[1]).filter((name) => !['push', 'pull_request', 'workflow_dispatch', 'workflow_call', 'paths', 'branches', 'inputs'].includes(name));

test('part C: the select and scope jobs ask changed-since-pass.mjs about real jobs of their own workflow, with the list guard', () => {
    for (const [file, jobs] of Object.entries(SINCE_PASS_JOBS)) {
        const text = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8');
        const names = topJobNames(text.slice(text.indexOf('\njobs:')));
        for (const job of jobs) assert.ok(names.includes(job), `${file}: no job ${job}`);
        const calls = text.match(/changed-since-pass\.mjs [^\n]*/g) ?? [];
        assert.ok(calls.length >= 1, file);
        for (const call of calls) {
            assert.match(call, /--guard-lists/, `${file}: ${call}`);
            assert.ok(call.includes(`.github/workflows/${file}`), `${file}: the call names its own workflow`);
        }
        // `*` (everything) falls back to the whole pull request, never to nothing.
        assert.match(text, /= '\*' \]/, `${file}: the fallback for \`*\``);
    }
});

const DECIDED = {
    'shared-debug-hooks.yml': { job: 'debug-hooks', outputs: ['build'] },
    'site-checks.yml': { job: 'test-downloads', outputs: ['build'] },
    'public-name.yml': { job: 'public-name', outputs: ['build'] },
    'release-scripts.yml': { job: 'test', outputs: ['test', 'actionlint'] },
};

test('part C: a small `changed` job on pull requests only decides each job; a job skips only on an explicit `false`; hand runs and calls always run it', () => {
    for (const [file, { outputs }] of Object.entries(DECIDED)) {
        const text = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').replaceAll('\r\n', '\n'); // CRLF in a Windows checkout
        const changed = text.slice(text.indexOf('\n  changed:'), text.indexOf('\n  ', text.indexOf('\n  changed:') + 12 + text.slice(text.indexOf('\n  changed:') + 12).search(/\n  [a-z]/)));
        assert.match(changed, /\n    if: github\.event_name == 'pull_request'\n/, `${file}: changed runs on pull requests only`);
        assert.doesNotMatch(changed, /permissions:/, `${file}: changed asks for no permission of its own`);
        assert.match(changed, /runs-on: ubuntu-latest/, file);
        for (const output of outputs) {
            assert.match(text, new RegExp(`needs\\.changed\\.outputs\\.${output} != 'false'`), `${file}: the job reads ${output}`);
            assert.match(text, new RegExp(`--decide --guard-lists[^\\n]*`), file);
        }
        assert.equal((text.match(/--decide/g) ?? []).length, outputs.length, file);
        // Every job that reads `changed` also runs when changed was skipped (hand run, call): `!cancelled()` keeps a skipped need from skipping the job.
        for (const [, condition] of text.matchAll(/needs: changed\n    if: ([^\n]*)/g)) assert.match(condition, /^\$\{\{ !cancelled\(\) && needs\.changed\.outputs\.\w+ != 'false' \}\}$/, file);
    }
});

test('part C: a step that can decide "run nothing" is never itself a way for a job to end green without testing (no continue-on-error outside the decide steps)', () => {
    const files = [...Object.keys(DECIDED), ...Object.keys(SINCE_PASS_JOBS), 'dinoreader-android.yml', 'dinoreader-ios.yml', 'dinoreader-windows.yml'];
    for (const file of files) {
        const lines = readFileSync(`${WORKFLOWS_DIR}${file}`, 'utf8').split(/\r?\n/);
        const text = lines.join('\n');
        lines.forEach((line, i) => {
            if (!/continue-on-error:/.test(line)) return;
            const step = stepAround(lines, i);
            // a Mac job's setup retry try (Slice 733 C1): the step itself is a checkout or setup action, has an `id`, and a later step reads `steps.<id>.outcome`
            if (/^\s+uses: actions\/(?:checkout|setup-dotnet|setup-java|setup-node)@/m.test(step)) {
                const id = step.match(/^\s+id:\s*(\S+)/m)?.[1];
                assert.ok(id && text.includes(`steps.${id}.outcome`), `${file}:${i + 1}: a setup try with continue-on-error needs an id that a later step reads`);
                return;
            }
            // the other uses: saving a build cache (a failed save loses a cache, never a test), and the decide steps
            assert.match(step, /changed-since-pass\.mjs|uses: actions\/cache\/save/, `${file}:${i + 1}: continue-on-error outside a decide step`);
        });
    }
});

/** The text of the step (from its `- ` line to the next one) that holds line `i`. */
function stepAround(lines, i) {
    let start = i;
    while (start > 0 && !/^      - /.test(lines[start])) start -= 1;
    let end = i + 1;
    while (end < lines.length && !/^      - /.test(lines[end]) && !/^  \S/.test(lines[end])) end += 1;
    return lines.slice(start, end).join('\n');
}

test('part C: stepAround returns the step of a line, and a setup try with no id is refused by the guard', () => {
    const lines = ['      - name: A', '        uses: actions/checkout@v7', '        continue-on-error: true', '      - name: B', '        run: x'];
    assert.match(stepAround(lines, 2), /checkout/);
    assert.doesNotMatch(stepAround(lines, 2), /run: x/);
    assert.equal(stepAround(lines, 2).match(/^\s+id:\s*(\S+)/m), null);
});

test('part C: the lists of the other checks are what they read (the entries taken out cannot change a result; the wide guards keep their wide list)', () => {
    const debugHooks = readPullRequestPaths('shared-debug-hooks.yml');
    for (const gone of ['*.slnx', 'GitVersion.yml', 'GitVersion.dino.yml', 'tools/dino/icon/old-icon-hashes.txt', 'tools/dino/icon/old-ipa-icon-digests.txt', 'tools/dino/sound-words-test/requirements.txt']) assert.ok(!debugHooks.includes(gone), gone);
    for (const kept of ['src/**', 'tests/Shared/Shared.Tests/**', 'global.json', 'Directory.Build.props', '.gitattributes', '.claude/test-map.json']) assert.ok(debugHooks.includes(kept), kept);
    const siteChecks = readPullRequestPaths('site-checks.yml');
    for (const kept of ['worker/**', 'site/**', 'alexa/skill-package/**', 'tests/contracts/store/**', 'tools/crashes/pull-crashes.mjs', '.maestro/dino/report-problem-stub.mjs', 'package-lock.json', 'wrangler.jsonc']) assert.ok(siteChecks.includes(kept), kept);
    // A guard that reads all of src/ or every tracked file keeps its wide list.
    assert.ok(readPullRequestPaths('tests.yml').includes('src/Dino/DinoReader.App/**'));
    assert.ok(readPullRequestPaths('release-scripts.yml').includes('.github/scripts/**'));
    assert.ok(readPullRequestPaths('release-scripts.yml').includes('.github/workflows/**'));
    // Release files that no Dino or shared test reads are not on the lists of the two test workflows.
    for (const file of ['find-release.sh', 'ios-signing.sh', 'testflight-upload.sh', 'testflight-upload-api.mjs', 'stage-android-package.sh']) {
        assert.ok(!readPullRequestPaths('tests.yml').includes(`.github/scripts/${file}`), file);
        assert.ok(!readPullRequestPaths('dinoreader.yml').includes(`.github/scripts/${file}`), file);
    }
});

// test-map.mjs (the loader of the test picker) reads the jobs of the head commit: `jobState` reads a skipped job as `skipped`, never `success`. Only `githubStates` may count it, after an earlier pass on the same pull request (ClaudeSkills Slice 588).
test('part C: a GitHub job that was skipped on the head commit is not read as a pass by test-map.mjs', () => {
    const line = { workflow: '.github/workflows/tests.yml', job: 'shared' };
    const run = (conclusion) => [{ id: 7, path: line.workflow, event: 'pull_request', status: 'completed', run_attempt: 1, jobs: [{ name: 'shared', conclusion, status: 'completed', run_attempt: 1, html_url: 'u' }] }];
    assert.equal(jobState(run('success'), line).state, 'success');
    assert.equal(jobState(run('skipped'), line).state, 'skipped');
    assert.equal(jobState(run('cancelled'), line).state, 'cancelled');
    assert.equal(jobState(run('failure'), line).state, 'failed');
    assert.equal(jobState([], line).state, 'missing');
    // a skipped newest run does not hide an older success of the SAME commit's other event, but never turns into a pass by itself
    const both = [...run('skipped'), { ...run('success')[0], id: 6, event: 'push' }];
    assert.equal(jobState(both, line).state, 'success');
    assert.equal(jobState(run('skipped'), line).state === 'success', false);
});
