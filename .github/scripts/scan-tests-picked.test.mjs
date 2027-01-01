// ClaudeSkills Slice 601 item 5, problem A: a test that LISTS folders of this repo (readdir, EnumerateFiles, GetFiles, git ls-files) fails on a file nobody
// thought of, so a change to a file in such a folder must pick a group that runs the test (.claude/test-map.json) and, when that group has a GitHub job,
// start that job's workflow (its on.pull_request.paths). PR #2553 merged with check-reader-schema.test.mjs never run: the map picked no `scripts-node`
// for src/Dino/DinoReader.Core and release-scripts.yml did not list the folder.
//
// LISTS holds, per test file, the paths it lists as probes (a path that need not exist: only its folder counts). The test fails when
//   (1) a node or C# test file that lists repo folders is in neither LISTS nor NOT_REPO (with the reason it lists no repo folder), or an entry names a file that is gone,
//   (2) a probe makes `pick` choose no group that runs the test, or
//   (3) a picked group that runs it has a `github` workflow whose pull_request paths do not start on the probe.
// It runs on every pull request (pr-gate.yml, job `test-map-check`) and first in a local `test-map.mjs run` (the map's `checks`).
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { pathsRun, readPullRequestPaths } from './changed-since-pass.mjs';
import { LIST_PATH, matches, pick, readList } from './test-map.mjs';
import { everyLineScanners, ownTests } from './dino-own-tests.mjs';
import { PROJECTS, classesIn, filterOf, testClasses, workingFiles } from './test-map-areas.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const SELF = '.github/scripts/scan-tests-picked.test.mjs';
const DINO = 'tests/Dino/DinoReader.Tests/';
const SHARED = 'tests/Shared/Shared.Tests/';

// A listing call in a node test, or in a C# test together with a repo folder name (a test that lists only a temp folder names none).
const NODE_LISTING = /\b(?:readdirSync|readdir|globSync|opendirSync)\s*\(|ls-files/;
const CS_LISTING = /\b(?:EnumerateFiles|GetFiles|EnumerateDirectories|GetDirectories)\(/;
const CS_REPO_FOLDER = /RepoRoot|"(?:src|\.github|\.maestro|worker|docs|site|tools|content|alexa)"/;

const APP = 'src/Dino/DinoReader.App/';
const APP_CS = `${APP}ZzNewFile.cs`;
const CORE_RULES = 'src/Dino/DinoReader.Core/ZzNewRules.cs';
const WORKFLOW = '.github/workflows/zz-new.yml';
const EVENTS = 'worker/events/zz-new.ts';

/** test file -> probes. A C# helper with no test of its own names `usedBy`: the test classes that mention it run when it lists a changed folder. */
const LISTS = {
  '.github/scripts/check-reader-schema.test.mjs': [CORE_RULES],
  '.github/scripts/cancel-superseded.test.mjs': [WORKFLOW],
  '.github/scripts/dino-content-expected.test.mjs': [WORKFLOW],   // Slice 769 A4: lists the workflows to find jobs that run DinoReader.Tests
  '.github/scripts/play-upload.test.mjs': [WORKFLOW],
  '.github/scripts/rerun-no-runner.test.mjs': [WORKFLOW],
  '.github/scripts/ship-targets.test.mjs': [WORKFLOW, '.github/scripts/zz-new.mjs'],
  '.github/scripts/test-picker-jobs.test.mjs': [WORKFLOW, '.github/scripts/zz-new.mjs'],
  'tests/skill-size.test.mjs': ['.claude/skills/zz-new/SKILL.md'],
  'worker/sonos-art.test.mjs': ['site/dino/sonos-art/lang-zz.png'],
  'worker/stories-catalogue.test.mjs': ['worker/zz-new.ts'],
  'tools/dino/content/part-e.test.mjs': ['tools/dino/content/zz-new.mjs'],
  'tools/dino/content/shared.test.mjs': ['tools/dino/content/zz-new.mjs'],
  'tools/dino/google-batch-only.test.mjs': ['tools/dino/zz-new.mjs', 'tools/dino/premade-audio/zz-new.py', 'tools/dino/zz-new.ps1'],
  [`${DINO}StoreListChangeGuardTests.cs`]: [APP_CS],
  [`${DINO}DinoIconFilesTests.cs`]: ['site/dino/icon.png', 'alexa/skill-package/assets/zz-new.png', 'src/Dino/Branding/zz-new.png', 'tools/dino/promo/store/assets/images/dino-icon.png'], // pictures elsewhere select no test by type (ClaudeSkills Slice 564), so only the named ones are probed
  [`${DINO}NotifyAskWaitCountTests.cs`]: [`${APP}Resources/Strings/Features/NewBooksPushZz.resx`],
  [`${DINO}NoBundledBooksTests.cs`]: [WORKFLOW, '.github/actions/zz-new/action.yml', APP_CS],
  [`${DINO}WindowsOnlyTestsGuardTests.cs`]: [`${DINO}ZzNewTests.cs`, '.github/workflows/dinoreader.yml'],
  [`${DINO}LocalizedUiTests.cs`]: [`${APP}ZzNewPage.xaml`, `${APP}Resources/Strings/Features/Zz.resx`],
  [`${DINO}UiUsageLockWiringTests.cs`]: [APP_CS, `${APP}Resources/Strings/Features/Zz.resx`, `${APP}ZzNew.xaml`],
  [`${DINO}StartPicturePlanTests.cs`]: [`${APP}Platforms/Windows/Assets/SplashScreen.scale-zz.png`], // Slice 764: every shipped SplashScreen file is one the start picture tries
  [`${DINO}ShopStoryLanguageTests.cs`]: [`${APP}Store/StorePage.Zz.cs`], // Slice 794: scans every StorePage.*.cs part
  [`${DINO}DinoPlusWiringTests.cs`]: [`${APP}Store/StorePage.Zz.cs`, `${APP}StorePage.Zz.cs`], // Slice 777: every resource a StorePage*.cs part looks up is in the page's XAML
  [`${DINO}PurchasesHookPlanTests.cs`]: ['.maestro/dino/ios-zz-new.yaml', `${APP}Testing/ZzNew.cs`],
  [`${DINO}ReadingMomentsTests.cs`]: [`${APP}Reading/ZzNew.cs`],
  [`${DINO}SilentButtonGuardTests.cs`]: [APP_CS],
  [`${DINO}UiUsageTests.cs`]: [APP_CS],
  [`${DINO}TourUsageAndRemovalTests.cs`]: [APP_CS],
  [`${DINO}OnboardingSampleTests.cs`]: [`${APP}Resources/Raw/onboarding-sample/zz-new.json`],
  [`${DINO}NoSpeechEngineTests.cs`]: [APP_CS],
  [`${DINO}UsagePlaybackTests.cs`]: [APP_CS],
  [`${DINO}NewBooksPushTests.cs`]: [APP_CS],
  [`${DINO}NoHardCodedUiTextTests.cs`]: [APP_CS],
  [`${DINO}AnimalSoundClipTests.cs`]: [`${APP}Resources/Raw/animal-sounds/zz-new.m4a`],
  [`${DINO}AndroidResourceShrinkTests.cs`]: [`${APP}MauiProgram.cs`, 'src/Shared/Sirous.Reading.Mobile.Shared/PackStatusText.cs'], // real files: the picker reads a .cs before it looks at SCANNER_READS
  [`${DINO}ClientLabelTests.cs`]: [`${APP}StoreClient.cs`,'src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs', 'src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashSender.cs'], // Slice 786 F: it lists the app, Usage and Crashes folders
  [`${DINO}FullShelfPlanTests.cs`]: ['.maestro/dino/store-shot-ios-zz-new.yaml', '.maestro/dino/needs-file/store-shot-zz-new.yaml'],
  [`${DINO}PreviewShelfGuardTests.cs`]: [APP_CS],
  [`${DINO}PushedPageBackArrowSourceGuardTests.cs`]: [APP_CS],
  [`${DINO}IosAppLanguagesTests.cs`]: [`${APP}Resources/Strings/AppResources.zz.resx`],
  [`${DINO}LifecycleSubscriptionTests.cs`]: [APP_CS],
  [`${DINO}AutomationIdAssignmentTests.cs`]: [APP_CS],
  [`${DINO}CoveredViewGuardTests.cs`]: [APP_CS, CORE_RULES],   // Slice 769 B1: every *.cs under src/Dino
  [`${DINO}WorkerEventsSource.cs`]: [EVENTS],
  [`${SHARED}WorkerEventsSource.cs`]: [EVENTS],
  [`${SHARED}Crashes/UncleanFollowUpTests.cs`]: [APP_CS],
  [`${SHARED}Crashes/LogUserTextTests.cs`]: [APP_CS],
  [`${SHARED}AsyncGuardTests.cs`]: [APP_CS],
  [`${SHARED}FallbackGuardTests.cs`]: [APP_CS],
};

/** Files that match the listing words but list no folder of the repo (a temp folder, a pulled folder the map cannot pick, a fake file system), each with why. */
const NOT_REPO = {
  '.claude/skills/create-dino-story/picture-files.test.mjs': 'lists a temp folder it made',
  '.claude/skills/create-dino-story/picture-log.test.mjs': 'lists a temp folder it made',
  '.claude/skills/create-dino-story/save-guard-and-lineup.test.mjs': 'lists a temp folder it made',
  '.github/scripts/fetch-live-audio-packs.test.mjs': 'lists a temp folder it made',
  '.github/scripts/ios-sim-steady.test.mjs': 'lists a temp repo it made',
  '.github/scripts/store-products.test.mjs': 'a fake file system',
  'tools/dino/content/bucket-route.test.mjs': 'lists a temp folder it made',
  'tools/dino/content/content.test.mjs': 'lists a temp folder it made',
  'tools/dino/content/pull-push.test.mjs': 'lists a temp folder it made',
  'tools/dino/ios-queue/queue.test.mjs': 'lists a temp folder it made',
  'tools/dino/onboarding-sample/build-sample.test.mjs': 'lists a temp folder it made',
  [`${DINO}ContentStoreRouteTests.cs`]: 'lists a temp folder it made; the content/dino strings are test data',
  [`${DINO}PremadeAudioTests.cs`]: 'lists content/dino, which is pulled from the private store and not tracked (a change there is a content.lock change, run by dino-content)',
  [`${DINO}StoreFilterTests.cs`]: 'lists content/dino, pulled from the private store and not tracked',
  [`${DINO}AudioClipManifestTests.cs`]: 'lists content/dino, pulled from the private store and not tracked (group dino-content)',
};

const tracked = workingFiles(ROOT); // with a file not committed yet, without one just deleted
const readText = (file) => readFileSync(join(ROOT, file), 'utf8');
const list = readList(join(ROOT, LIST_PATH));

const isNodeTest = (file) => file.endsWith('.test.mjs') && file !== SELF;
const isCsTest = (file) => file.endsWith('.cs') && /^tests\/(Dino|Shared)\//.test(file) && !/\/(bin|obj)\//.test(file);

/** Pure: the tracked test files that match the listing words. */
export function listingTests(files, read) {
  return files.filter((file) => {
    if (isNodeTest(file)) return NODE_LISTING.test(read(file));
    if (!isCsTest(file)) return false;
    const text = read(file);
    return CS_LISTING.test(text) && CS_REPO_FOLDER.test(text);
  }).sort();
}

const csFiles = tracked.filter(isCsTest);
const classes = new Map([
  ...testClasses(csFiles, readText, PROJECTS.dino),
  ...testClasses(csFiles, readText, PROJECTS.shared),
]);

/** The simple class names declared in a C# file (helpers included). */
const declaredIn = (file) => [...readText(file).matchAll(/\b(?:class|record)\s+([A-Z]\w*)/g)].map((m) => m[1]);

/** The full names of the test classes a test file stands for: its own, or for a helper with no test the test classes that mention it. */
function classesOf(file) {
  const project = file.startsWith(DINO) ? PROJECTS.dino : PROJECTS.shared;
  const own = declaredIn(file);
  const fullNames = [...classes].filter(([, c]) => c.project === project).map(([name]) => name);
  const direct = fullNames.filter((name) => own.includes(name.split('.').at(-1)));
  if (direct.length > 0) return direct;
  return fullNames.filter((name) => own.some((helper) => new RegExp(`\\b${helper}\\b`).test(classes.get(name).raw)));
}

/** True when the group's command runs the node test file. */
function nodeGroupRuns(command, file) {
  if (!/\bnode --test\b/.test(command)) return false;
  const words = command.replace(/^.*?\bnode --test\b/, '').match(/"[^"]+"|\S+/g) ?? [];
  return words.map((word) => word.replaceAll('"', '')).some((word) => word === file || matches(word, file));
}

/** Slice 743: the groups whose classes come from the changed file (dino-own-tests.mjs): what the program prints for the probe, with the every-line scanners when asked. */
function ownGroupRuns(command, names, probe) {
  const read = (f) => readText(f);
  const picked = ownTests({ changed: [probe], files: tracked, read });
  const project = command.includes('--project shared') ? picked.shared : picked.dino;
  const scanners = command.includes('--scanners') && probe.startsWith('src/Dino/') ? everyLineScanners(ROOT, tracked, read, list) : [];
  return [...project, ...scanners].some((name) => names.includes(name));
}

/** True when the group's command runs at least one of the C# classes. */
function csGroupRuns(command, file, names, probe) {
  if (/dino-own-tests\.mjs/.test(command)) return ownGroupRuns(command, names, probe);
  const project = file.startsWith(DINO) ? PROJECTS.dino : PROJECTS.shared;
  if (!command.includes(`dotnet test ${project}`)) return false;
  const filter = filterOf(command);
  return filter ? classesIn(filter, classes).some((name) => names.includes(name)) : true;
}

/** Pure: true when the workflow's pull_request trigger starts on `file` (no `paths:` list = every change; a list that cannot be read = false). */
export function workflowStarts(text, file) {
  if (!/^ {4}paths:\s*$/m.test(text)) return /^ {2}pull_request:/m.test(text);
  const paths = readPullRequestPaths(text);
  return paths.length > 0 && pathsRun(paths, file);
}

function groupsRunning(testFile, probe) {
  const picked = pick(list, [probe]);
  assert.deepEqual(picked.unknown, [], `${probe} is unknown to the list: add a line to ${LIST_PATH}`);
  const names = testFile.endsWith('.cs') ? classesOf(testFile) : [];
  if (testFile.endsWith('.cs')) assert.ok(names.length > 0, `${testFile}: no test class of it found`);
  return picked.groups.map((g) => g.group).filter((name) => {
    const command = list.groups[name].command ?? '';
    return testFile.endsWith('.cs') ? csGroupRuns(command, testFile, names, probe) : nodeGroupRuns(command, testFile);
  });
}

test('every test that lists folders of the repo is in LISTS (or in NOT_REPO with a reason)', () => {
  const found = listingTests(tracked, readText);
  assert.ok(found.includes('.github/scripts/check-reader-schema.test.mjs') && found.includes(`${DINO}NoBundledBooksTests.cs`), 'the scan found the known tests');
  const unlisted = found.filter((file) => !(file in LISTS) && !(file in NOT_REPO));
  assert.deepEqual(unlisted, [], 'add each to LISTS (its probes: paths in the folders it lists) or to NOT_REPO with the reason');
  assert.deepEqual(Object.keys(LISTS).filter((file) => file in NOT_REPO), [], 'both listed and exempt');
  const gone = [...Object.keys(LISTS), ...Object.keys(NOT_REPO)].filter((file) => !tracked.includes(file));
  assert.deepEqual(gone, [], 'entries for files that are gone');
  const quiet = [...Object.keys(LISTS)].filter((file) => !found.includes(file) && !file.endsWith('WorkerEventsSource.cs'));
  assert.deepEqual(quiet, [], 'entries for files that no longer list a folder: drop them');
});

test('a changed file in a folder a test lists picks a group that runs the test', () => {
  const missing = [];
  for (const [file, probes] of Object.entries(LISTS)) {
    for (const probe of probes) {
      if (groupsRunning(file, probe).length === 0) missing.push(`${probe} picks no group that runs ${file}`);
    }
  }
  assert.deepEqual(missing, [], `add \`add\` lines for them to ${LIST_PATH}`);
});

test('the GitHub job of every group that runs the test starts on a change in the folder', () => {
  const silent = [];
  for (const [file, probes] of Object.entries(LISTS)) {
    for (const probe of probes) {
      for (const name of groupsRunning(file, probe)) {
        const workflow = list.groups[name].github?.workflow;
        if (!workflow) continue;
        const path = workflow.replace(/^\.\//, '');
        if (!existsSync(join(ROOT, path))) silent.push(`${name}: ${path} is gone`);
        else if (!workflowStarts(readText(path), probe)) silent.push(`${probe} does not start ${path} (group ${name}, test ${file})`);
      }
    }
  }
  assert.deepEqual(silent, [], 'add the folder to the workflow\'s on.pull_request.paths');
});

test('this test runs on every pull request and first in a local run, whatever changed', () => {
  const gate = readText('.github/workflows/pr-gate.yml').replace(/\r\n/g, '\n');
  const job = gate.match(/^ {2}test-map-check:\n(?:(?: {4}.*)?\n)+/m)?.[0] ?? '';
  assert.match(job, new RegExp(`^ +run: node --test ${SELF.replaceAll('.', '\\.')}$`, 'm'), 'pr-gate.yml test-map-check runs it');
  const [checkout, checks] = job.split(/^ +- name: Check that every tracked file.*$/m); // Slice 760 item 10: only the checkout's further tries have a condition
  assert.doesNotMatch(checkout.replace(/^ +if: (?:\$\{\{ steps\.co[123]\.outcome == 'failure' \}\}|env\.TEST_PICKER_FORK == 'true')$/gm, ''),/^ +(?:-\s+)?if:/m, 'the job is not conditional');
  // ClaudeSkills Slice 601 part C: only a fork's pull request skips the checks (it gets no test picker), and each check says so itself.
  const skippedOnAFork = /^ +if: env\.TEST_PICKER_FORK != 'true'$/gm;
  assert.equal((`${checks}`.match(skippedOnAFork) ?? []).length, 3, 'each check runs unless it is a fork');
  assert.doesNotMatch((checks ?? 'if:').replace(skippedOnAFork, ''), /^ *(?:-\s+)?if:/m, 'no step that checks has another condition');
  assert.doesNotMatch(gate, /^ {4}paths(?:-ignore)?:/m, 'pr-gate.yml starts on every pull request');
  assert.ok((list.checks ?? []).some((c) => c.command === `node --test ${SELF}`), `${LIST_PATH} "checks" runs it`);
});

test('workflowStarts: a paths list decides, no list starts on every change, an unreadable list never starts', () => {
  const withPaths = "on:\n  pull_request:\n    branches: [main]\n    paths:\n      - 'src/**'\n      - '!**/*.md'\n  workflow_dispatch:\n";
  assert.equal(workflowStarts(withPaths, 'src/a.cs'), true);
  assert.equal(workflowStarts(withPaths, 'docs/a.cs'), false);
  assert.equal(workflowStarts("on:\n  pull_request:\n    branches: [main]\n", 'docs/a.cs'), true);
  assert.equal(workflowStarts("on:\n  pull_request:\n    paths:\n    - bad\n", 'src/a.cs'), false);
  assert.equal(workflowStarts("on:\n  workflow_dispatch:\n", 'src/a.cs'), false);
});

test('listingTests: a node listing call, or a C# listing call with a repo folder, counts; a temp-folder test does not', () => {
  const files = { 'a.test.mjs': 'readdirSync(x)', 'b.test.mjs': 'nothing', 'tests/Dino/x/C.cs': 'Directory.GetFiles(Path.Combine(root, "src"))', 'tests/Dino/x/D.cs': 'Directory.GetFiles(tmp)' };
  assert.deepEqual(listingTests(Object.keys(files), (file) => files[file]), ['a.test.mjs', 'tests/Dino/x/C.cs']);
});
