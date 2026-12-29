#!/usr/bin/env node
/**
 * Decides which targets a push to main builds (Slice 70, replaces build.yml's
 * `changes` job and its dorny/paths-filter block).
 *
 * The mapping is exactly the one Slices 44/48 settled (Decision 69):
 *   - core (Domain/Application/solution/pipeline)                 -> windows + android + ios
 *   - Documents (Slice 432: PDF/Word; Dino's phone apps no longer reference it) -> windows + android + ios + dinowin
 *   - tests/Rtst/ReadTheStupidText.Tests, tests/Shared/Shared.Tests           -> nothing (tests.yml runs them on PRs; `.claude/test-map.json` says which suite a change needs, Slice 699 part C)
 *   - App / Windows.Tray / Infrastructure / store-submit.yml / windows.yml -> windows + windowsstore (the Store submission)
 *   - Windows.Tray (Slice 128, tray-only code) maps to no dino* target: only App references it
 *   - Mobile/Platforms/Android/**                                 -> android
 *   - Mobile/Platforms/iOS/**                                     -> ios
 *   - the rest of Mobile/** (the RTST app's MAUI root)            -> android + ios
 *   - Mobile.Shared/Platforms/Android/**                          -> android + dinoapp
 *   - Mobile.Shared/Platforms/iOS/**                              -> ios + dinoios
 *   - Mobile.Shared/Platforms/Windows/**                          -> dinowin (Slice 67)
 *   - (Infrastructure/** also -> dinowin: Dino Reader on Windows reads with its engines)
 *   - DinoReader.App/**, DinoReader.Core/**                       -> also dinoios (Slice 67, ships only with its own iOS secrets) and dinowin (unsigned MSIX, needs no secrets)
 *   - the rest of Mobile.Shared/** (platform code both apps use)  -> android + ios + dinoapp
 *   - DinoReader.App/**, DinoReader.Core/**                       -> dinoapp (Slice 58/60; ships only with its own signing secrets)
 *   - DinoReader.Core / tests/Dino/DinoReader.Tests                    -> dinoreader (its tests; Core also rebuilds dinoapp)
 *   - store books (Slice 158, Slice 157): Core, content/dino/** (every book's text, voices, pictures and translations), the book builder, the upload scripts -> dinostore (dino-store.yml only; never ships an app)
 *   - Slice 239, 265: a change under content/dino/<book>/** (a new, changed or deleted folder; its text, pictures, translations and its audio clips; since Slice 675 this is a diff of an old branch or of the removal itself, a book change is a new content.lock) maps to dinostore ONLY: no Dino suite,
 *     no app, no PR check workflow. There is no starter exception (Slice 261 moves the starters out of the app); a book's rebuilt .dino in the app is under DinoReader.App/** and ships the apps
 *   - Slice 375 B: content/dino/<book>/high-res/** (print-size pictures) -> dinostore only (packed into the store book's high-res package; never an app, never a Dino suite)
 *   - Markdown anywhere (IGNORED_PATTERNS, case-sensitive like GitHub's `paths`) -> nothing (ignored before matching), except a book's text (CONTENT_MARKDOWN: content/dino/<stem>/story.md)
 *   - docs and anything else                                      -> nothing
 * `windowsstore` is true only for the Windows group's own paths (a core-only change sets `windows`,
 * so the MSIX is rebuilt for the GitHub release, but is not submitted to the Store). Slice 218: that flag
 * is measured from the newest marker tag `rtst-store-v<x.y.z>` that release-rtst.yml pushes after a successful submission, not from the last release; so an unsubmitted
 * Windows change is submitted by the next release even when that release is core-only, docs-only or
 * Android-only, and a pending submission also turns `windows` on (the MSIX must be built). With no marker
 * tag, or when the diff against it fails, the flag follows the release diff.
 * A major version bump builds every target (windowsstore included), and so does a missing base tag
 * or a force_all run.
 *
 * Changes are measured per product (Slice 130, Decision 137) from the newest published tag of that
 * product merged into HEAD (rtst-v<x.y.z> for the RTST targets, dino-v<x.y.z> for the Dino ones;
 * the old shared v<x.y.z> tags are history and ignored), not from the push's own `before`: a failed
 * run, or a pending run dropped by the concurrency queue, is still built next time. Failing safe
 * means building more, never less. A product with no tag builds everything (release-shared.yml's version
 * job creates the baseline tags first, so this only happens if that is skipped).
 *
 * Local mode (Slice 180): `node .github/scripts/ship-targets.mjs --local [--base origin/main] [--files]` prints the same flags for
 * the working tree (committed and uncommitted changes, untracked files included) against the merge base with `--base`, so a
 * device test run can skip the apps a change does not touch. `--files` prints the changed files instead; `--stdin` takes the file list from standard input (one per line, `*` = unknown). An unknown base
 * means every target (fail safe: test more, never less).
 *
 * Known gap: changes to worker/download-keys.mjs don't map to any target, so they trigger no re-publish.
 *
 * Each platform workflow's own `pull_request.paths` mirrors its rows below (plus a
 * trailing "not Markdown" negation, the Markdown rule above);
 * ship-targets.test.mjs parses the workflows and fails on any drift.
 */

import { execFileSync, spawnSync } from 'node:child_process';
import { appendFileSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const MOBILE = 'src/Rtst/ReadTheStupidText.Mobile/';
const SHARED = 'src/Shared/Sirous.Reading.Mobile.Shared/';
const MAJOR_BUMP = 'major';
/** The branch a local run compares against (Slice 180). */
const DEFAULT_LOCAL_BASE = 'origin/main';
/** Node's default 1 MB would fail an 18k-path diff with ENOBUFS (ClaudeSkills #166 raised it the same way; Slice 269). */
const GIT_MAX_BUFFER = 256 * 1024 * 1024;
const LINE_BREAK = String.fromCharCode(10);
const NUL = String.fromCharCode(0);
/** The repo this script lives in (.github/scripts/..): local mode reads this tree, not the caller's current directory. */
const DEFAULT_REPO_ROOT = fileURLToPath(new URL('../..', import.meta.url));
/** Dino Reader's GitVersion config (the twin of the core GitVersion.yml): a path of every Dino target. */
const DINO_VERSION_CONFIG = 'GitVersion.dino.yml';

/**
 * Marker tag release-rtst.yml pushes after a Microsoft Store submission succeeds (Slice 218); the literal in release-rtst.yml's
 * `store-submit-mark` job must match. Not an `rtst-v` tag (so GitVersion and the release scan ignore
 * it); the store flag is measured from the newest one.
 */
export const STORE_TAG_PREFIX = 'rtst-store-v';
/** Slice 317 item 5: Dino Reader's twin, pushed by release-dino.yml's `store-submit-dino-mark` job after a successful Microsoft Store submission. Not a `dino-v` tag. */
export const DINO_STORE_TAG_PREFIX = 'dino-store-v';
/**
 * Slice 733 part A: the iPhone marker, pushed by release-dino.yml's `release-publish-dino` job after it publishes a release that carries its own
 * `DinoReader-<v>.ipa`. `dinoios` is also measured from the newest one, so a release published without the iPhone build (no Mac came) leaves its iPhone changes due.
 * Not a `dino-v` tag. No marker yet: the flag follows the release diff.
 */
export const DINO_IOS_TAG_PREFIX = 'dino-ios-v';

/**
 * Each product's tag prefix (also its GitVersion tag-prefix) and the targets its release carries.
 * `store` (both products since Slice 317): the marker-tag prefix, the flag measured from it and the flag a pending submission switches on. `configuredEnv` (optional): the variable that must be set
 * for the product's Store submit to exist at all; when it is empty nothing ever creates a marker, so the marker logic is off and the flag follows the release diff only (Slice 317 review fix 6).
 */
export const PRODUCTS = {
    rtst: { prefix: 'rtst-v', targets: ['windows', 'windowsstore', 'android', 'ios'], store: { prefix: STORE_TAG_PREFIX, flag: 'windowsstore', buildFlag: 'windows' } },
    // Slice 317 item 5 (design changed after review check 1, two strikes): the same build/submit split as RTST. `dinowinstore` (not a release-diff target: shipTargetsPerProduct adds it) is the submit flag, `dinowin` the
    // build flag; `measure` names the shipTargets flag whose release-diff value `dinowinstore` starts from. A pending submission turns the build on, and the marker tag the successful submit pushes ends it.
    dino: { prefix: 'dino-v', targets: ['dinoreader', 'dinoapp', 'dinoios', 'dinowin', 'dinostore'], store: { prefix: DINO_STORE_TAG_PREFIX, flag: 'dinowinstore', buildFlag: 'dinowin', measure: 'dinowin', configuredEnv: 'DINOREADER_STORE_APP_ID' },
            ios: { prefix: DINO_IOS_TAG_PREFIX, flag: 'dinoios' } },
};

/** Targets that publish content and never cut a release, so a major-bump token on their files must not rebuild the product (Slice 158). */
const CONTENT_ONLY_TARGETS = ['dinostore'];

/** Changed files matching any of these never trigger a build (mirrored as trailing `!` entries in each workflow's `paths`). */
export const IGNORED_PATTERNS = ['**/*.md'];
/** Markdown that is content, not documentation (Slice 157): a book's text. Not ignored; the workflows re-include it after the Markdown negation. */
export const CONTENT_MARKDOWN = ['content/dino/*/story.md'];

/** Changes that rebuild every app platform (Windows, Android, iOS and Dino Reader). */
export const CORE_PATHS = [
    'src/Shared/Sirous.Reading.Domain/',
    'src/Shared/Sirous.Reading.Application/',
    'global.json',
    'Directory.Build.props',
    'src/Shared/SherpaOnnxVersion.props',
    '.gitattributes',
    // Slice 734 A2: release-shared.yml, tests.yml, find-release.sh and ship-targets.mjs are no longer here: they never go into an app and cannot break its build,
    // so they are in RELEASE_FILES (they start release-dino.yml, they make no app due).
];

const DINO_APP = 'src/Dino/DinoReader.App/';
/** Slice 734 A3: the Dino app files that are wholly Android (`#if ANDROID` around the whole file, checked by ship-targets.test.mjs). */
export const ANDROID_ONLY_APP_FILES = ['AndroidCardScroll.cs', 'AndroidTextLineSource.cs', 'AndroidTextMeasurer.cs'].map((name) => `${DINO_APP}${name}`);
/** Slice 734 A3: another platform's own app folders; the three app groups exclude the ones that are not theirs. */
const appPlatformFolder = (platform) => `${DINO_APP}Platforms/${platform}/`;

/**
 * Slice 734 A2/A5: files that start `release-dino.yml` (a fix to one must be able to finish a release that failed) but make no app due:
 * none of them goes into an app or can break its build. `dinorelease` carries them; `shipTargets` never reads that group.
 */
export const RELEASE_FILES = [
    '.github/workflows/release-dino.yml',
    '.github/workflows/release-shared.yml',
    '.github/workflows/tests.yml',
    '.github/workflows/store-submit.yml',
    '.github/scripts/find-release.sh',
    '.github/scripts/ship-targets.mjs',
    DINO_VERSION_CONFIG,
    'GitVersion.yml',
    '.github/scripts/stage-android-package.sh',
    '.github/scripts/ios-signing.sh',
    '.github/scripts/testflight-upload.sh',
    '.github/scripts/testflight-upload-api.mjs', // only the Dino TestFlight job runs it (Slice 710)
    '.github/scripts/check-ios-icon.mjs',
    '.github/scripts/check-ios-firebase-plist.mjs',
    'tools/dino/icon/old-icon-hashes.txt',
    'tools/dino/icon/old-ipa-icon-digests.txt',
];

/**
 * A pattern ending in `/` matches everything under that folder; one with `*`
 * matches within a single path segment; anything else is an exact file.
 */
export const GROUPS = {
    core: { include: CORE_PATHS },
    // Slice 699 part C: which tests a change needs is no longer decided here: the groups that only picked test suites (unittests, sharedtests, dinocontentlock, sherpapins,
    // infrastructure) are gone; `.claude/test-map.json` is the one list, read by `test-map.mjs pick` (see suiteOutputs below).
    // Slice 432: PDF and Word reading. RTST on every platform reads with it; Dino's phone apps do not reference it (only Dino Windows, through Infrastructure, so `dinowin` lists it too).
    documents: { include: ['src/Shared/Sirous.Reading.Documents/'] },
    windows: {
        include: [
            'src/Rtst/ReadTheStupidText.App/',
            'src/Rtst/ReadTheStupidText.Windows.Tray/',
            'src/Shared/Sirous.Reading.Infrastructure/',
            '.github/workflows/store-submit.yml',
            '.github/workflows/windows.yml',
        ],
    },
    android: {
        include: [
            `${MOBILE}Platforms/Android/`,
            `${SHARED}Platforms/Android/`,
            'src/Shared/AndroidSherpaPackaging.props',
            'src/Shared/AndroidRelease.props',
            'src/Shared/AndroidProguard.cfg',
            '.github/scripts/stage-android-package.sh',
            '.github/scripts/check-android-natives.sh',
            '.github/workflows/android.yml',
        ],
    },
    dinoapp: {
        include: [
            DINO_APP,
            'src/Dino/DinoReader.Core/',
            `${SHARED}Platforms/Android/`,
            'src/Shared/AndroidRelease.props',
            'src/Shared/AndroidProguard.cfg',
            '.github/scripts/check-android-natives.sh',
            '.github/workflows/dinoreader-android.yml',
        ],
        exclude: [appPlatformFolder('iOS'), appPlatformFolder('Windows')], // Slice 734 A3
    },
    // Dino Reader on iOS (Slice 67): its app and Core, the iOS platform code it shares with RTST,
    // and the iOS signing/upload scripts. Like dinoapp it ships only
    // with its own signing secrets.
    // Slice 734 A2: the signing, upload and icon-check scripts and the icon hash files run only in the signed release build, so they are in RELEASE_FILES, not here.
    dinoios: {
        include: [
            DINO_APP,
            'src/Dino/DinoReader.Core/',
            `${SHARED}Platforms/iOS/`,
            '.github/scripts/check-ios-bundle.sh',
            '.github/scripts/retry.mjs', // Slice 733 B3
            '.github/workflows/dinoreader-ios.yml',
        ],
        exclude: [appPlatformFolder('Android'), appPlatformFolder('Windows'), ...ANDROID_ONLY_APP_FILES], // Slice 734 A3
    },
    // Dino Reader on Windows (Slice 67): its app and Core, its Windows platform code, and
    // Infrastructure, whose Windows speech engines it reads with. The MSIX is unsigned, so unlike
    // dinoapp/dinoios it needs no secrets; the Store submission is gated on DINOREADER_STORE_APP_ID.
    dinowin: {
        include: [
            DINO_APP,
            'src/Dino/DinoReader.Core/',
            `${SHARED}Platforms/Windows/`,
            'src/Shared/Sirous.Reading.Infrastructure/',
            'src/Shared/Sirous.Reading.Documents/', // Slice 432: Infrastructure needs it on Windows
            '.github/workflows/dinoreader-windows.yml',
        ],
        exclude: [appPlatformFolder('Android'), appPlatformFolder('iOS'), ...ANDROID_ONLY_APP_FILES], // Slice 734 A3
    },
    // Slice 734 A2/A4: what only the Windows pull request build reads and no release flag follows: that build computes its own version (GitVersion.dino.yml, which the release
    // passes in instead) and compiles the VM test package. `shipTargets` never reads this group; the Windows workflow's pull_request.paths do (PR_TARGETS in the test).
    dinowinpr: { include: [DINO_VERSION_CONFIG, '.github/scripts/compile-dino-test-package.sh'] },
    ios: {
        include: [
            `${MOBILE}Platforms/iOS/`,
            `${SHARED}Platforms/iOS/`,
            '.github/scripts/ios-signing.sh',
            '.github/scripts/testflight-upload.sh',
            '.github/workflows/ios.yml',
        ],
    },
    mobileshared: { include: [MOBILE], exclude: [`${MOBILE}Platforms/`] },
    // Mobile.Shared's platform-neutral root: used by RTST on both OSes and by Dino Reader.
    sharedroot: { include: [SHARED], exclude: [`${SHARED}Platforms/`] },
    // Free store books (Slice 158, Decision 163): the texts, voices, pictures, translations, builders, the .dino format
    // and the upload scripts. dino-store.yml's push paths must cover this list (a node test checks it); never cuts an app release by itself.
    dinostore: {
        include: [
            'src/Dino/DinoReader.Core/',
            'src/Shared/Sirous.Reading.Application/', // LineReflow, used by the book builder (Slice 302)
            'content/dino/',
            'content.lock', // Slice 675 part C3: the pin of the private book store (the books are not in this repo since Slice 675 D-removal); a new pin is a store-book change, nothing more
            'tools/dino/DinoReader.BookBuilder/',
            'tools/dino/upload-store-story.ps1',
            '.github/scripts/publish-store-books.mjs',
            '.github/scripts/r2-wrangler.mjs',
        ],
        // Slice 375 B: the print-size pictures never enter an app build, but they are packed into the high-res package of a store book, so a change there selects the store upload group.
    },
    dinoreader: {
        include: [DINO_VERSION_CONFIG, 'src/Dino/DinoReader.Core/', 'tests/Dino/DinoReader.Tests/', 'tests/contracts/', 'tools/dino/DinoReader.BookBuilder/', '.github/workflows/dinoreader.yml',
            // Slice 498: Dino's suite (DinoIconFilesTests) checks the icon copies outside the app against the one source
            // picture, so an edit to the source, the generator or one of these copies runs it (app-side icons are in dinoapp).
            'src/Dino/Branding/', 'tools/dino/icon/', 'site/dino/icon.png', 'alexa/skill-package/assets/','tools/dino/promo/store/assets/images/dino-icon.png', 'tools/dino/promo/linkedin/*/assets/images/dino-icon.png',
            'docs/store-listings/screenshots/dino/play-feature-graphic.png',
            // Slice 643: a contract test (StoreContractTests) reads the Worker's wire name of Kids' favourite from this file.
            'worker/store-tags.ts'],
    },
    // Slice 369: each product's own release workflow. Editing one rebuilds that product's targets only (the shared half,
    // release-shared.yml, is in `core` and rebuilds both). release-<product>.yml's push paths and the PR paths of the
    // product's build workflows are derived from these groups.
    rtstrelease: { include: ['.github/workflows/release-rtst.yml'] },
    // Slice 734 A5: starts release-dino.yml, makes no app due (shipTargets does not read it): a fix to a release script finishes a release that failed, and the apps still due stay due.
    dinorelease: { include: RELEASE_FILES },
};

function patternToRegExp(pattern) {
    const escaped = pattern.replace(/[.+?^${}()|[\]\\]/g, '\\$&');
    const body = escaped.split('**/').map((part) => part.replace(/\*/g, '[^/]*')).join('(?:.*/)?');
    return new RegExp(`^${body}$`);
}

export function matchesPattern(file, pattern) {
    if (pattern.endsWith('/')) return file.startsWith(pattern);
    if (pattern.includes('*')) return patternToRegExp(pattern).test(file);
    return file === pattern;
}

function groupTouched(changedFiles, { include, exclude = [] }) {
    const hit = (file, patterns) => patterns.some((pattern) => matchesPattern(file, pattern));
    return changedFiles.some((file) => hit(file, include) && !hit(file, exclude));
}

function isIgnored(file) {
    return IGNORED_PATTERNS.some((pattern) => matchesPattern(file, pattern)) && !CONTENT_MARKDOWN.some((pattern) => matchesPattern(file, pattern));
}

function touchedGroups(changedFiles) {
    const relevant = changedFiles.filter((file) => !isIgnored(file));
    return Object.fromEntries(Object.entries(GROUPS).map(([name, group]) => [name, groupTouched(relevant, group)]));
}

/**
 * `changedFiles` is everything since the last release tag (`null`: unknown,
 * which builds everything). `bump` is the pending SemVer bump kind.
 * Returns one boolean per target. Whether anything ships is release-shared.yml's call
 * (windows || android || dinowin || signed ios || signed dinoapp || signed dinoios); dinoreader alone never ships.
 */
export function shipTargets({ changedFiles, bump, forceAll = false }) {
    const everything = forceAll || bump === MAJOR_BUMP || changedFiles === null;
    const g = everything ? null : touchedGroups(changedFiles);
    const windows = everything || g.core || g.documents || g.windows || g.rtstrelease;
    const android = everything || g.core || g.documents || g.android || g.mobileshared || g.sharedroot || g.rtstrelease;
    const ios = everything || g.core || g.documents || g.ios || g.mobileshared || g.sharedroot || g.rtstrelease;
    const dinoreader = everything || g.dinoreader;
    const dinoapp = everything || g.core || g.dinoapp || g.sharedroot;
    const dinoios = everything || g.core || g.dinoios || g.sharedroot;
    const dinowin = everything || g.core || g.dinowin || g.sharedroot;
    const dinostore = everything || g.dinostore;
    // The Microsoft Store only gets a submission for Windows-specific changes: a core-only change
    // rebuilds the MSIX (windows) for the GitHub release but is not worth a Store review.
    const windowsstore = everything || g.windows;
    return { windows, windowsstore, android, ios, dinoreader, dinoapp, dinoios, dinowin, dinostore };
}

/**
 * Slice 699 part C: which workflow job a test group of `.claude/test-map.json` starts. The list decides what a change needs (`test-map.mjs pick --json`);
 * this only names the job for each group. A file the list does not know picks every group, so every job runs (fail closed). Slice 697: content.lock picks
 * only `dino-content` (the orphan-clip test), never the full suites.
 *
 * Slice 699 part E: a change to Dino code picks area groups (`dino-store`, `dino-scanners`, ...) in place of the whole projects.
 * Part F: the jobs run those groups' own commands (see groupOutputs and `--run-groups`). The list names the shared group each area needs
 * (`shared-guards`), so an area group starts no shared job by itself.
 */
// Slice 718: the whole Dino project is split in three groups (`dino-tests-1`, `-2`, `-3`) to stay under the 600 s cap of one group on the PC.
const isWholeDinoGroup = (group) => /^dino-tests-\d+$/.test(group);
const isDinoArea = (group) => group.startsWith('dino-') && !isWholeDinoGroup(group) && group !== 'dino-content';
const isWindowsGroup = (group) => group.startsWith('shared-windows-');

export const JOB_GROUPS = {
    // By prefix, so an area group added to the list later is run, never silently dropped.
    // Slice 743 part B: `shared-debug-hooks` is its own workflow (shared-debug-hooks.yml, a Debug build); the `shared` job builds Release, where its two classes do not exist and a run would find no test.
    shared: (group) => group.startsWith('shared-') && !isWindowsGroup(group) && group !== 'shared-debug-hooks',
    sharedwindows: isWindowsGroup,
    dinotests: (group) => isWholeDinoGroup(group) || isDinoArea(group),
    dinocontent: (group) => group === 'dino-content',
};

// The group that is its job's whole test project: when it is picked, the job runs the whole project and no narrower group.
const WHOLE_GROUPS = { shared: (group) => group === 'shared-tests', dinotests: isWholeDinoGroup };

const pickedGroupNames = (pickResult) => (pickResult?.groups ?? []).map((entry) => entry.group);

/** One boolean per job of tests.yml and dinoreader.yml, from the JSON `test-map.mjs pick --json` printed. */
export function suiteOutputs(pickResult) {
    const picked = pickedGroupNames(pickResult);
    return Object.fromEntries(Object.entries(JOB_GROUPS).map(([job, startsJob]) => [job, picked.some(startsJob)]));
}

/** Each narrow group is its own `dotnet test` start, one after the other: past this many, one run of the whole project is the shorter job. */
const MAX_NARROW_GROUPS = 5;

/** `shared_groups` and `dinotests_groups`: the narrow groups the job runs, space separated. Empty means the job runs its whole project. */
export function groupOutputs(pickResult) {
    const picked = pickedGroupNames(pickResult);
    return Object.fromEntries(Object.entries(WHOLE_GROUPS).map(([job, isWhole]) => {
        const narrow = picked.filter(JOB_GROUPS[job]);
        return [`${job}_groups`, picked.some(isWhole) || narrow.length > MAX_NARROW_GROUPS ? '' : narrow.join(' ')];
    }));
}

// The workflows test a Release build; the commands of the list name no configuration.
const CI_CONFIGURATION = '--configuration Release';

/** A second command after the first one of a group: outside quotes, a `&`, a `|` or a `;`. test-map-areas.mjs refuses it on every pull request. */
export const CHAINS_COMMANDS = /^(?:[^"&|;]|"[^"]*")*[&|;]/;

/** Slice 743: the groups whose test classes depend on the changed files (Dino's and Shared.Tests'), and the program that works them out. */
const OWN_GROUPS = ['dino-own', 'shared-own'];
const OWN_COMMAND = 'node .github/scripts/dino-own-tests.mjs ';

/** The command CI runs for each named group of one job: the list's own, plus the CI configuration. Throws rather than run less than asked. */
export function groupCommands(job, names, repoRoot = DEFAULT_REPO_ROOT) {
    if (!WHOLE_GROUPS[job] || names.length === 0) throw new Error(`ship-targets: no test groups to run for job '${job}'`);
    const { groups } = JSON.parse(readFileSync(join(repoRoot, '.claude', 'test-map.json'), 'utf8'));
    return names.map((name) => {
        const command = groups[name]?.command;
        // Slice 743: the group whose classes are worked out from the changed files; CI hands it the pull request's own files (--base), the PC the list's {changed}.
        if (OWN_GROUPS.includes(name) && command?.startsWith(OWN_COMMAND) && JOB_GROUPS[job](name) && !CHAINS_COMMANDS.test(command)) {
            return `${command.replaceAll('{changed}', '--base origin/main')} ${CI_CONFIGURATION}`;
        }
        // A chain would get the configuration on its last part only, and `||` or `;` could hide a failure.
        if (!JOB_GROUPS[job](name) || !command?.startsWith('dotnet test ') || CHAINS_COMMANDS.test(command)) {
            throw new Error(`ship-targets: '${name}' is not a single 'dotnet test' group of job '${job}'`);
        }
        return `${command} ${CI_CONFIGURATION}`;
    });
}

/** The picked groups for a file list, from the repo's own list and program (what the workflows run, so tests read the same answer). */
export function pickGroups(files, repoRoot = DEFAULT_REPO_ROOT) {
    const program = fileURLToPath(new URL('./test-map.mjs', import.meta.url));
    const json = execFileSync('node', [program, 'pick', '--json', '--root', repoRoot, '--files', files.join(',')], { encoding: 'utf8', maxBuffer: GIT_MAX_BUFFER });
    return JSON.parse(json);
}

const appTagPattern = (prefix) => new RegExp(`^${prefix}(\\d+)\\.(\\d+)\\.(\\d+)$`);

/** The newest strict <prefix><x.y.z> tag in a list (null when none). */
export function newestAppTag(tags, prefix) {
    const pattern = appTagPattern(prefix);
    const parse = (tag) => pattern.exec(tag)?.slice(1).map(Number);
    const valid = tags.filter((tag) => parse(tag));
    valid.sort((a, b) => {
        const [pa, pb] = [parse(a), parse(b)];
        return pa[0] - pb[0] || pa[1] - pb[1] || pa[2] - pb[2];
    });
    return valid.at(-1) ?? null;
}

/**
 * 'major' when the version GitVersion computed has a higher major than the
 * base tag, else 'other'. No base tag (null) is treated as major: the first
 * release builds everything.
 */
export function bumpKind(baseTag, newVersion, prefix) {
    const base = appTagPattern(prefix).exec(baseTag ?? '');
    if (!base) return MAJOR_BUMP;
    const next = /^(\d+)\./.exec(newVersion ?? '');
    return next && Number(next[1]) > Number(base[1]) ? MAJOR_BUMP : 'other';
}

function git(args, cwd) {
    return execFileSync('git', args, { encoding: 'utf8', cwd, stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: GIT_MAX_BUFFER }).trim();
}

/** Like `git`, but the output is returned as it is (no trimming), for NUL-separated lists. */
function gitRaw(args, cwd) {
    return execFileSync('git', args, { encoding: 'utf8', cwd, stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: GIT_MAX_BUFFER });
}

/** The newest published tag of a product merged into HEAD (HEAD's own tag included). */
export function previousReleaseTag(prefix, cwd) {
    try {
        return newestAppTag(git(['tag', '--merged', 'HEAD', '--list', `${prefix}*`], cwd).split('\n'), prefix);
    } catch {
        return null;
    }
}

/** Files changed since `base`; `--no-renames` lists both sides of a move. */
export function changedFilesSince(base, cwd) {
    if (!base) return null;
    try {
        const output = git(['diff', '--no-renames', '--name-only', base, 'HEAD'], cwd);
        return output ? output.split('\n') : [];
    } catch {
        return null;
    }
}

/** GitVersion's major-bump commit token, assembled so this file never contains it literally. */
const MAJOR_TOKEN = new RegExp(String.raw`\+` + String.raw`semver:\s?(breaking|major)`, 'i');
const COMMIT_START = '\u0001';
const MESSAGE_END = '\u0002';

/** Commits in `base..HEAD` as `{ message, files }`. */
export function commitsSince(base, cwd) {
    if (!base) return [];
    try {
        const raw = git(['log', '--no-renames', '--name-only', `--format=${COMMIT_START}%B${MESSAGE_END}`, `${base}..HEAD`], cwd);
        return parseCommits(raw);
    } catch {
        return [];
    }
}

export function parseCommits(raw) {
    return raw.split(COMMIT_START).filter((chunk) => chunk.includes(MESSAGE_END)).map((chunk) => {
        const [message, rest] = chunk.split(MESSAGE_END);
        return { message, files: rest.split('\n').map((f) => f.trim()).filter(Boolean) };
    });
}

/**
 * 'major' for a product only when the version moved up a major AND a commit carrying the major token
 * touched one of that product's own targets; a token on the other product's commit does not count.
 * No base tag is always major (first release builds everything).
 */
export function productBump({ baseTag, version, prefix, commits, targets }) {
    if (bumpKind(baseTag, version, prefix) !== MAJOR_BUMP) return 'other';
    if (!baseTag) return MAJOR_BUMP;
    const ownsToken = commits.some((commit) => {
        if (!MAJOR_TOKEN.test(commit.message)) return false;
        const hit = shipTargets({ changedFiles: commit.files, bump: 'other' });
        return targets.some((target) => hit[target]);
    });
    return ownsToken ? MAJOR_BUMP : 'other';
}

function writeOutputs(targets) {
    const lines = Object.entries(targets).map(([key, value]) => `${key}=${value}`);
    console.log(lines.join('\n'));
    if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `${lines.join('\n')}\n`);
}

/**
 * Slice 218: the store flag is measured from the last tag a store submission succeeded for
 * (`plan.storeChangedFiles`), not from the last release, so a change in a release whose
 * submission was skipped, failed or cancelled is submitted by the next release. A pending RTST Store
 * submission also needs the MSIX built and released, so it turns `windows` on.
 */
function applySinceLastStore(merged, plan, forceAll, { flag, buildFlag, measure = flag }) {
    const sinceStore = shipTargets({ changedFiles: plan.storeChangedFiles, bump: plan.bump, forceAll });
    merged[flag] = merged[flag] || sinceStore[measure];
    if (buildFlag) merged[buildFlag] = merged[buildFlag] || merged[flag];
}

/**
 * Combines each product's own plan (`plans.rtst` / `plans.dino`, each `{ changedFiles, bump }`) into one
 * flag set: a product's flags come only from the changes since its own last tag.
 */
export function shipTargetsPerProduct({ plans, forceAll = false }) {
    const merged = {};
    // Slice 369: a release workflow plans only its own product, so a product with no plan is left out (its targets stay unset).
    for (const [name, product] of Object.entries(PRODUCTS).filter(([name]) => plans[name])) {
        const all = shipTargets({ ...plans[name], forceAll });
        product.targets.forEach((target) => { merged[target] = all[target]; });
        if (product.store?.measure) merged[product.store.flag] = all[product.store.measure];   // a submit flag that is not a release-diff target starts from the build flag's diff value
        if (product.store && plans[name].storeChangedFiles) applySinceLastStore(merged, plans[name], forceAll, product.store);
        if (product.ios && plans[name].iosChangedFiles) merged[product.ios.flag] = merged[product.ios.flag] || shipTargets({ ...plans[name], changedFiles: plans[name].iosChangedFiles, forceAll })[product.ios.flag];
    }
    return merged;
}

/**
 * Slice 369: which release workflows a change set starts work in: `rtst` (release-rtst.yml) when an RTST platform target
 * builds, `dino` (release-dino.yml) when a Dino target does (`dinoreader` alone runs Dino's suite and never ships, but
 * the workflow still starts). `dinostore` is not a release: dino-store.yml publishes books on its own. Unknown (`null`) is both.
 * A docs-only change is neither. (The workflows' own `push.paths` are tested against this, ship-targets.test.mjs.)
 * Slice 507: release-rtst.yml has no push trigger any more, so the `rtst` value is read only by that test, never by a workflow.
 */
export function releaseWorkflows(changedFiles) {
    const hit = shipTargets({ changedFiles, bump: 'other' });
    const started = (name) => PRODUCTS[name].targets.filter((target) => !CONTENT_ONLY_TARGETS.includes(target)).some((target) => hit[target]);
    // Slice 734 A5: a release file (`dinorelease`) starts release-dino.yml although it makes no app due.
    const releaseFile = changedFiles !== null && touchedGroups(changedFiles).dinorelease;
    return { rtst: started('rtst'), dino: started('dino') || releaseFile };
}

/** The files changed since the product's last store marker tag, or undefined (no marker, or the diff failed: the flag then follows the release diff). */
function storeChangesFor(name, cwd) {
    if (!PRODUCTS[name].store) return undefined;
    const { prefix, configuredEnv } = PRODUCTS[name].store;
    if (configuredEnv && !process.env[configuredEnv]) { console.log(`ship-targets (${name}): ${configuredEnv} is not set (no Store submit), the store flag follows the release diff.`); return undefined; }
    const storeBase = previousReleaseTag(prefix, cwd);
    if (!storeBase) { console.log(`ship-targets (${name}): no ${prefix}* tag yet, the store flag follows the release diff.`); return undefined; }
    const files = changedFilesSince(storeBase, cwd);
    if (files === null) { console.log(`ship-targets (${name}): cannot diff against ${storeBase}, the store flag follows the release diff.`); return undefined; }
    console.log(`ship-targets (${name}): store changes since ${storeBase}`);
    return files;
}

/** Slice 733 part A: the files changed since the newest iPhone marker tag, or undefined (no marker, or the diff failed: `dinoios` then follows the release diff). */
function iosChangesFor(name, cwd) {
    if (!PRODUCTS[name].ios) return undefined;
    const marker = previousReleaseTag(PRODUCTS[name].ios.prefix, cwd);
    if (!marker) { console.log(`ship-targets (${name}): no ${PRODUCTS[name].ios.prefix}* tag yet, the iPhone flag follows the release diff.`); return undefined; }
    const files = changedFilesSince(marker, cwd);
    if (files === null) { console.log(`ship-targets (${name}): cannot diff against ${marker}, the iPhone flag follows the release diff.`); return undefined; }
    console.log(`ship-targets (${name}): iPhone changes since ${marker}`);
    return files;
}

export function planFor(name, versionEnv, cwd) {
    const { prefix } = PRODUCTS[name];
    const targets = PRODUCTS[name].targets.filter((target) => !CONTENT_ONLY_TARGETS.includes(target));
    const base = previousReleaseTag(prefix, cwd);
    console.log(base ? `ship-targets (${name}): changes since ${base}` : `ship-targets (${name}): no earlier ${prefix}* tag, building everything.`);
    const bump = productBump({ baseTag: base, version: process.env[versionEnv], prefix, commits: commitsSince(base, cwd), targets });
    return { changedFiles: changedFilesSince(base, cwd), bump, storeChangedFiles: storeChangesFor(name, cwd), iosChangedFiles: iosChangesFor(name, cwd) };
}

/**
 * Files changed in the working tree since the merge base with `base` (committed, uncommitted and untracked), as repo-root paths;
 * null when unknown. Git runs in the top level of the repo that contains `repoRoot` (default: the repo this script lives in),
 * never in the caller's current directory, so a run from another checkout or a subfolder still reads the right tree.
 */
export function localChangedFiles(base, repoRoot = DEFAULT_REPO_ROOT) {
    try {
        const top = git(['rev-parse', '--show-toplevel'], repoRoot);
        const mergeBase = git(['merge-base', 'HEAD', base], top);
        // -z: paths come NUL-separated and unquoted, so a non-ASCII name is not octal-escaped (which would match no pattern).
        const tracked = gitRaw(['diff', '--no-renames', '--name-only', '-z', mergeBase], top);
        const untracked = gitRaw(['ls-files', '--others', '--exclude-standard', '--full-name', '-z'], top);
        const files = [...tracked.split(NUL), ...untracked.split(NUL)].filter(Boolean);
        return [...new Set(files)];
    } catch {
        return null;
    }
}

/** The changed files given on standard input, one per line (`--stdin`); `*` or nothing means unknown. */
function readStdinFiles() {
    const lines = readFileSync(0, 'utf8').split(LINE_BREAK).map((line) => line.trim()).filter(Boolean);
    return lines.length === 0 || lines.includes('*') ? null : lines;
}

/** Reads `--local`, `--base <ref>`, `--repo-root <dir>`, `--files` and `--stdin` from an argument list. */
export function parseLocalArgs(argv) {
    const baseIndex = argv.indexOf('--base');
    const rootIndex = argv.indexOf('--repo-root');
    return {
        repoRoot: rootIndex >= 0 && argv[rootIndex + 1] ? argv[rootIndex + 1] : DEFAULT_REPO_ROOT,
        local: argv.includes('--local'),
        files: argv.includes('--files'),
        stdin: argv.includes('--stdin'),
        pickOutputs: argv.includes('--pick-outputs'),
        runGroups: argv.includes('--run-groups') ? argv[argv.indexOf('--run-groups') + 1] ?? '' : null,
        base: baseIndex >= 0 && argv[baseIndex + 1] ? argv[baseIndex + 1] : DEFAULT_LOCAL_BASE,
    };
}

/**
 * Slice 699 part C: `node test-map.mjs pick --json | node ship-targets.mjs --pick-outputs` prints one boolean per job (shared, sharedwindows, dinotests, dinocontent)
 * and appends them to $GITHUB_OUTPUT: tests.yml's and dinoreader.yml's `select` jobs. It is a pipe, never a file list, so the list decides and this only names jobs.
 * Part F adds `shared_groups` and `dinotests_groups` (groupOutputs).
 */
function mainPickOutputs() {
    const picked = JSON.parse(readFileSync(0, 'utf8'));
    writeOutputs({ ...suiteOutputs(picked), ...groupOutputs(picked) });
}

/**
 * Slice 699 part F: `TEST_GROUPS="a b" node ship-targets.mjs --run-groups <job>` runs those groups' commands from the list, as test-map.mjs does
 * (repo root, default shell). All run even after a failure; any failure fails the step. No time cap here: the job's own limit applies.
 */
function mainRunGroups({ runGroups: job, repoRoot }) {
    const names = (process.env.TEST_GROUPS ?? '').split(/\s+/).filter(Boolean);
    const failed = groupCommands(job, names, repoRoot).filter((command) => {
        console.log(`> ${command}`);
        return spawnSync(command, { cwd: repoRoot, shell: true, stdio: 'inherit' }).status !== 0;
    });
    if (failed.length > 0) {
        console.error(`ship-targets: ${failed.length} test command(s) failed:\n${failed.join('\n')}`);
        process.exitCode = 1;
    }
}

function mainLocal({ base, files, stdin, repoRoot }) {
    const changedFiles = stdin ? readStdinFiles() : localChangedFiles(base, repoRoot);
    if (files) {
        // `*` means unknown (git failed); an empty list prints nothing, so a clean tree is not mistaken for a failure.
        if (changedFiles === null) console.log('*');
        else if (changedFiles.length > 0) console.log(changedFiles.join(LINE_BREAK));
        return;
    }
    console.log(Object.entries(shipTargets({ changedFiles, bump: 'other' })).map(([key, value]) => `${key}=${value}`).join(LINE_BREAK));
}

function main() {
    const local = parseLocalArgs(process.argv.slice(2));
    if (local.pickOutputs) return mainPickOutputs();
    if (local.runGroups !== null) return mainRunGroups(local);
    if (local.local) return mainLocal(local);
    writeOutputs(shipTargetsPerProduct({ plans: plansFromEnv(process.env), forceAll: process.env.FORCE_ALL === 'true' }));
}

/**
 * Slice 369: each release workflow plans its own product only (`PRODUCT=rtst|dino`, version in `VERSION`), so the other
 * product's targets stay unset and its tag is never read. Without PRODUCT both are planned (RTST_VERSION / DINO_VERSION).
 */
export function plansFromEnv(env, plan = planFor) {
    if (!env.PRODUCT) return { rtst: plan('rtst', 'RTST_VERSION'), dino: plan('dino', 'DINO_VERSION') };
    if (!PRODUCTS[env.PRODUCT]) throw new Error(`ship-targets: unknown PRODUCT '${env.PRODUCT}' (expected ${Object.keys(PRODUCTS).join(' or ')})`);
    return { [env.PRODUCT]: plan(env.PRODUCT, 'VERSION') };
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    main();
}
