### Slice 734 — GitHub checks run only when the change can affect what they check
**Product:** Shared

*In progress (planned 2026-12-24, owner ask): part A merged as PR #2519 (462e48073, 2026-12-25); part B merged as PR #2507 (70cac686f, 2026-12-25), with its small review findings recorded in PR #2515; part C merged as PR #2522 (2026-12-25), some of its live runs not yet verified. No outside waits.*

**The rule (owner, 2026-12-24):** "it should be relevant to the fact that their change can affect 1 or another and the concequences of that break. for example the script has nothing to do with the platforms we run on, so it shouldn have been there."

So a file is on a check's list only when a change in it can change that check's result, and a break there would matter to what the check protects. How long a check takes is never a reason, for or against. The rule covers **every** pull request check, not only the app builds and not only scripts.

**Decisions (owner, 2026-12-24):**
- **1.** Skip the build "when nothing that affects iPhone has changed since the last successful one", and "on 1 we should apply the same logic to windows only and android only app changes".
- **2 ("agreed").** Work that merges to `main` after a good run does not bring the check back while this pull request's own files for it are the same. Accepted risk: two changes that only break together show up at the release build.
- **3 ("agreed").** A change to release scripts only makes no new app release. Accepted risk: a mistake in the script shows up at the next real release and delays it.
- **4 ("agreed").** Android and Windows keep building while a pull request is a draft; only the iPhone build waits for ready ([Slice 728](728-mac-jobs-second-place.md) part C).

Told to the owner, no objection: an error check for the release scripts no test runs; a "can we skip?" step that fails means the check runs; the one missing Windows file is added.

**Where it stands (read 2026-12-24, `origin/main` 10fef5dc1, merges #1982 to #2481, runs 22 October to 24 December):**

| | iPhone | Android | Windows |
| --- | --- | --- | --- |
| Pull requests that built it / that did not need to (last 200 merges) | 87 / 8 | 87 / 10 | 86 / 11 |
| Later pushes with an earlier good build / that changed nothing relevant | 56 / 38 | 63 / 39 | 59 / 38 |

GitHub's `paths:` looks at the whole pull request on every push, so a notes-only push builds everything again. No workflow remembers that the same files already passed.

**Untried:** reading from the jobs API which earlier run of a pull request really ran a job (a skipped job also ends green); what `release-dino.yml` does when it starts and no app is due.

**Analytics:** none: build pipeline only, nothing a user sees changes.

**Touches:** `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/scripts/changed-since-pass.mjs` (new) (over 20 lines), `.github/scripts/changed-since-pass.test.mjs` (new) (over 20 lines), `.github/workflows/dinoreader-ios.yml` (over 20 lines), `.github/workflows/dinoreader-android.yml` (over 20 lines), `.github/workflows/dinoreader-windows.yml` (over 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/workflows/release-scripts.yml` (over 20 lines), `.github/workflows/dinoreader.yml` (over 20 lines), `.github/workflows/tests.yml` (over 20 lines), `.github/workflows/tools-selftests.yml` (over 20 lines), `.github/workflows/shared-debug-hooks.yml` (over 20 lines), `.github/workflows/site-checks.yml` (over 20 lines), `.github/workflows/public-name.yml` (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Migrations:** none

**Overlap:** 728 part C and [733](733-mac-jobs-retry-every-step.md) (parts A, B, D) edit some of the same files. Nothing here builds on them; the sizes above keep them from running at the same time. Keep 728's draft condition and 733's service check when both are on `main`.

**A. Right lists for the three app builds and the release**
**Touches, part A:** `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader-android.yml` (under 20 lines), `.github/workflows/dinoreader-windows.yml` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/workflows/release-scripts.yml` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** none

- [x] **A1.** The probe: find or make a `release-dino` run where `ship-targets.mjs` picks no app, and write here whether it makes a version, a draft or a tag. The jobs API half of *Untried* is B1.
  **Answer (2026-12-25, past run 51623264214, release-dino, push of 04390da2d):** `ship-targets` printed `dinoreader=true` and `dinoapp`, `dinoios`, `dinowin`, `dinostore`, `dinowinstore` all false. `shared / version` computed a version and the Dino tests ran, `shared / release-draft` was SKIPPED and every build and publish job was skipped: no draft, no tag, no release. Confirmed in `release-shared.yml`: `release-draft` runs only when `needs.version.outputs.dinoapp`, `dinoios` or `dinowin` is `true` (so it also holds when nothing at all is picked), and the draft is what `release-publish-dino` turns into the tag and release. The only tag the version job can push is the one-time baseline tag (`bootstrap-baseline-tags.sh`), and only when the product has no `dino-v*` tag yet.
- [x] **A2.** Out of the lists of all three apps, for pull requests and releases alike (`GROUPS` stays the one source): `release-shared.yml`, `release-dino.yml`, `tests.yml`, `store-submit.yml`, `find-release.sh`, `ship-targets.mjs`, `GitVersion.yml`, `stage-android-package.sh`, `ios-signing.sh`, `testflight-upload.sh`, `check-ios-icon.mjs`, `check-ios-firebase-plist.mjs` and the two icon hash files; `GitVersion.dino.yml` too, except on the Windows pull request list (that build computes its own version). Read each one's use again before removing it. What stays is what goes into the app or can break its build: the app and shared code, `global.json`, `.gitattributes`, the build workflow itself, the bundle and natives checks.
  **Done (2026-12-25).** One source: `GROUPS` in `ship-targets.mjs`; the files that start `release-dino.yml` without making an app due are `RELEASE_FILES` (group `dinorelease`, which `shipTargets` no longer reads). Each file's use was read again:
  - Removed from all three apps' lists (pull requests and releases): `release-shared.yml`, `release-dino.yml`, `tests.yml` and `find-release.sh` (no build job runs them; `find-release.sh` is run by release-shared's version/draft jobs), `ship-targets.mjs` (version job), `store-submit.yml` (a separate called workflow), `GitVersion.dino.yml` (the release passes its version in), `stage-android-package.sh` (runs only under `SIGN_RELEASE`), `ios-signing.sh`, `testflight-upload.sh`, `check-ios-icon.mjs`, `check-ios-firebase-plist.mjs` and the two icon hash files (all run only under `SIGN_RELEASE` in the signed iPhone build; the hash files are also read by Dino tests, which `test-map.json` picks).
  - `GitVersion.dino.yml` stays on the Windows pull request list (group `dinowinpr`), because `dinoreader-windows.yml` runs GitVersion with it when no version is passed in; it is no longer a release flag for any app (the Dino tests still run for it: it is in `dinoreader`).
  - Kept in, with why: `check-ios-bundle.sh` (the PR simulator build runs it), `check-android-natives.sh` (the PR build runs it on the unsigned `.aab`), `retry.mjs` (the PR iPhone build runs every download through it), `global.json`, `.gitattributes`, `Directory.Build.props`, `SherpaOnnxVersion.props`, `AndroidRelease.props`, `AndroidProguard.cfg`, each build workflow. `GitVersion.yml` is out of `core` and the three app lists too and in `RELEASE_FILES`: no Dino build reads it (`release-shared.yml` picks `GitVersion.dino.yml` for Dino, `dinoreader-windows.yml` uses `GitVersion.dino.yml`; only RTST builds read it), so it starts `release-dino.yml` and makes no app due.
  - `.claude/test-map.json` needed no change (`test-map.mjs check` passes; no file was added or removed). The RTST groups (`windows`, `android`, `ios`) keep their own copies of these files: RTST is dropped, not touched.
- [x] **A3.** Another platform's own files no longer start a build, in a pull request or a release: `src/Dino/DinoReader.App/Platforms/<other>/` and the three app files that are wholly Android (`AndroidCardScroll.cs`, `AndroidTextLineSource.cs`, `AndroidTextMeasurer.cs`). A test fails when a file left out this way has code outside its `#if ANDROID`. Files with only some platform code inside (`CardScroll.cs`, `TextLineSource.cs`, `IosUpdateTarget.cs`) still start all three.
  **Done.** `exclude` on each app group (a `!` entry after `src/Dino/DinoReader.App/**` in the workflow list; the last match decides): Android drops `Platforms/iOS/`, `Platforms/Windows/`; iPhone and Windows drop `Platforms/Android/`, the other of iOS/Windows and the three Android-only files (`ANDROID_ONLY_APP_FILES`). `ship-targets.test.mjs` checks the flags, the three workflow lists with GitHub's last-match rule, and that each Android-only file opens with `#if ANDROID` and closes it on its last line. csproj check: every `Platforms\<X>` reference in `DinoReader.App.csproj` sits under a condition for that platform's target framework (windows assets and manifest, iOS entitlements, plist, bundle resources, StoreKit2, Android proguard, R8 `.targets`, google-services); no unconditional `Compile` or `Import` of another platform's file, and the imports are `AndroidRelease.props` and `TestHooks.props` (both stay in). The release list takes the union (a file excluded from one app is in another's), so `release-dino.yml`'s push paths did not change.
- [x] **A4.** The missing input: `.github/scripts/compile-dino-test-package.sh`, which the Windows pull request build runs, goes on the Windows pull request list only (it is not in the released app).
  **Done.** `compile-dino-test-package.sh` is on `dinoreader-windows.yml`'s pull request list only (group `dinowinpr`); a test shows it starts neither the other two builds nor `release-dino.yml`.
- [x] **A5.** A fix to a release script must still finish a release that failed: `release-dino.yml` keeps starting on the release files, and builds only apps with a change since their last release. With none due it makes no version, tag or release. Tests: script-only change, nothing due; script fix with an app change still waiting; Android-only change.
  **Done.** `release-dino.yml` is unchanged: its push paths are still derived from the groups and now start on every `RELEASE_FILES` entry (`releaseWorkflows` counts `dinorelease`). Tests (ship-targets.test.mjs): script-only change, nothing due; script fix with an app change waiting (that app only; Windows also asks for the store); Android-only change; a pending Microsoft Store submission and a pending iPhone `.ipa` after a script-only fix stay due. The test of `release-shared.yml` pins the draft's `if:` on a Dino app output.
- [x] **A6.** `release-scripts` runs `bash -n` on every `.github/scripts/*.sh`: today no test runs `ios-signing.sh`, `find-release.sh` or `stage-android-package.sh`. Show it fails on a broken script. Update the list rule in `.github/CLAUDE.md`.
  **Done.** Step "Check every shell script's syntax" in the `test` job of `release-scripts.yml` runs `bash -n` over `.github/scripts/*.sh` (20 scripts, all pass) and names the broken one; shown failing on a temporary broken copy outside the repo (exit 1, `::error file=...::syntax error`). The workflow's own `paths:` start with `.github/scripts/**`, so a change in any of them starts it. The list rule is in `.github/CLAUDE.md`.

*Changed while building (part A, 2026-12-25):*
- `RELEASE_FILES` in `ship-targets.mjs` (group `dinorelease`) starts `release-dino.yml` and makes no app due; group `dinowinpr` holds what only the Windows pull request build reads.
- `GitVersion.yml` was at first left in and then taken out (A2 names it, commit c4c7a52cc).

*From review (part A):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734a-high.md` findings 1/1 "noted only because it is a separate rule from shipTargets"

**B. No repeat of an app build that already passed**
**Touches, part B:** `.github/scripts/changed-since-pass.mjs` (new) (over 20 lines), `.github/scripts/changed-since-pass.test.mjs` (new) (over 20 lines), `.github/scripts/pr-gate.test.mjs` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (over 20 lines), `.github/workflows/dinoreader-android.yml` (over 20 lines), `.github/workflows/dinoreader-windows.yml` (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** none

- [x] **B1.** The probe: on a throwaway pull request, push a build that passes, then a notes-only push, then a third push; write here how the jobs API shows a job that ran, one that was skipped and one that was cancelled.
  **Answer (2026-12-25, throwaway PR #2508 with an ubuntu-only workflow, closed, branch deleted; no Mac used; `GET /repos/{repo}/actions/runs/{id}/jobs?filter=latest`):**
  - Ran (run 51695001144): `conclusion: success`, a `runner_id`, `steps` with their own conclusions. A matrix job is one entry per leg, named `build (a)`, `build (b)`.
  - Skipped (runs 51695135850, 51695436433): `conclusion: skipped`, `runner_id: null`, `steps: []`, and a matrix job is **one** entry under the bare name `build`. The run itself still ends `success`, so a run's conclusion says nothing about the job.
  - Cancelled by the next push (run 51695315309): job and run `conclusion: cancelled`; the steps show which one was cut.
  - A token with only `permissions: contents: read` listed this workflow's runs and the run's jobs (public repo), so the small job needs no `actions: read`.
  - A run's `pull_requests` holds the pull request number while it is open and is empty after it is closed.

  **Build notes for B2 and B3 (follow from the above and from the code on `main`):**
  - "Newest run" = the newest run of this pull request (same workflow file, this pull request's number in `pull_requests`, not the current `GITHUB_RUN_ID`) in which the job reached a verdict (`success`, `failure` or `timed_out`; a matrix job: every leg `success`, else any leg failed). Skipped and cancelled are passed over. If that verdict is a failure, print everything: this is the "fail, then a notes-only push must run" case.
  - "Everything" is the single line `*` (what `ship-targets.mjs --stdin` already reads as unknown). The script exits 0 and never fails the job on an API or git error.
  - "Now" is the pull request's head sha (`github.event.pull_request.head.sha`), not the checked-out merge commit.
  - "That app's list" is the workflow's own `on.pull_request.paths` (last matching pattern decides), so part A's Windows-only entries work without a change here.
  - The small job sets no `permissions:` and asks for nothing new: `release-dino.yml`'s build jobs grant only `contents: write` (iOS, Android), and a called job asking for more ends every release `startup_failure` (`check-called-workflow-permissions.mjs`).
  - Skip only on an explicit answer: the build's `if:` is `!cancelled()` and `needs.<small job>.outputs.build != 'false'` (with each workflow's existing conditions, iOS keeping the draft condition), so a failed, skipped or silent small job builds. The small job itself runs only on `pull_request`.
  - `pr-gate.test.mjs` pins the iOS `build` job's `if:` line; update it so it still holds the draft condition.
  - `concurrency`, the retry steps of Slice 733 and `release-dino.yml` stay as they are.
- [x] **B2.** `changed-since-pass.mjs <workflow> <job>`: finds the newest run of this pull request in which that job **really ran and passed** (never a skipped, cancelled or failed one), and prints the pull request's own files that differ between that commit and now. "Own files" are the pull request's changes against its merge base with `main`, by content, deletions included, so work merged in from `main` does not count (Decision 2), while a file both sides changed does. No earlier pass, an unreadable commit (force-push) or an API error prints "everything". Tests for each case, and for: fail, then a notes-only push (must run).
- [x] **B3.** In the three app builds a small `ubuntu-latest` job runs it before the platform job and matches the result with that app's list; nothing relevant means the job is skipped, which `pr-gate` already counts as passed. If that small job does not succeed, the build runs. Release calls and hand runs always build. The iPhone job never asks for a Mac before this is decided. The run summary says why it was skipped and names the earlier run.
- [x] **B4.** Show it on the part's own pull request: a notes-only push skips all three; an Android-only edit builds Android only (needs part A's lists; without them, show it once both are on `main`); a shared code edit builds all three.
  **Shown (PR #2507, GitHub run ids):**
  - No earlier pass: at ready the iPhone job built (51698986677).
  - Notes-only push (41983f152): all three skipped (iOS 51699783559, Windows 51699783617, Android 51699783295).
  - Android-only edit (2622e15b9): Android only built (Android 51700021036 built; iOS 51700021067 and Windows 51700021166 skipped).
  - Shared code edit (the probe line removed again, a1a409d0e): all three built and passed (iOS 51701424099, Windows 51701423987, Android 51701424004).
  - A push changing only the script and its test (78225f3c6): Android (51697508781) and Windows (51697508817) skipped.
  - Merge of `main` (a66aee147): Android (51703808028) and Windows (51703808108) skipped although `main` brought app code (Decision 2); iOS (51703808080) built because both sides had changed `dinoreader-ios.yml`.

*Changed while building (part B, 2026-12-25):*
- Built: a `changed` job in the three Dino app workflows plus `.github/scripts/changed-since-pass.mjs`. In `dinoreader-ios.yml`, `preflight` (Slice 733 part D) now needs `changed`, and `build` needs both.
- The rule line is in `.github/CLAUDE.md`, in this branch.

*From review (part B):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734b-high.md` findings 3/3 "A comment line, a double-quoted or unquoted item inside the list truncates it"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734b-check.md` findings 0/0 "readPullRequestPaths never returns a partial list"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734b-check2.md` findings 0/0 "Code merged from main was not reviewed."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734b-check3.md` findings 1/1 "a draft cannot merge and marking it ready starts a new run"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734b-check4.md` findings 2/2 "a badly indented line would cut both alike and still pass"
- Skipped #1 (`reviews/s734b-check3.md`): "a draft cannot merge and marking it ready starts a new run" - small, listed and not fixed; only important findings are fixed.
- Skipped #1 (`reviews/s734b-check4.md`): "No dinoreader-*.yml has a push trigger, so nothing shipped reaches it" - small, listed and not fixed; only important findings are fixed.
- Skipped #2 (`reviews/s734b-check4.md`): "a badly indented line would cut both alike and still pass" - small, listed and not fixed; only important findings are fixed.
- #1 (marked small in the file, judged important on the PC): fixed in 78225f3c6.
- #2 (small), left as it is: no end-to-end test of the skip decision.
- #3 (small), left as it is: a merge of `main` alone never re-checks the merged result; accepted, Decision 2.

**C. The same rule for every other check**
**Touches, part C:** `.github/workflows/dinoreader.yml` (over 20 lines), `.github/workflows/tests.yml` (over 20 lines), `.github/workflows/tools-selftests.yml` (over 20 lines), `.github/workflows/shared-debug-hooks.yml` (over 20 lines), `.github/workflows/release-scripts.yml` (over 20 lines), `.github/workflows/site-checks.yml` (over 20 lines), `.github/workflows/public-name.yml` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** B (uses its script)

- [x] **C1.** A table here: every job a pull request can start, what it reads, what a break in it would mean, and each entry on its list that cannot change its result. Known candidate: `site-checks` starts on almost any change, while it checks the website and the Worker. A guard that really scans the whole of `src/` or every tracked file keeps its wide list.
  **Table (2026-12-25; "list" = the workflow's `pull_request.paths`; when unsure an entry stays):**

  | Workflow / job | Reads | A break means | Taken out (why it cannot change the result) | Kept on purpose |
  | --- | --- | --- | --- | --- |
  | `dinoreader-ios` / `-android` / `-windows`: `changed`, `build` (+ `preflight` on iPhone) | the app, shared code, its build files (part A's lists) | that app no longer builds | done in A (release files, other platforms' own files) | all of A's lists |
  | `dinoreader.yml`: `select`, `test`, `test-windows`, `suite` | `DinoReader.Tests` (reads Core, App, Application, Domain, Documents, Infrastructure, Mobile.Shared, the BookBuilder, every workflow file through `NoBundledBooksTests`, icon files), the book manifests (`content.lock` is read through the shared step but the suite is not started by a pin) | a Dino test fails: the app misbehaves | `find-release.sh`, `ship-targets.mjs`, `stage-android-package.sh`, `check-android-natives.sh`, `ios-signing.sh`, `testflight-upload.sh`, `check-ios-bundle.sh`, `check-ios-icon.mjs`, `check-ios-firebase-plist.mjs`, `old-ipa-icon-digests.txt`: the list sends none of them to a Dino group (only to `scripts-node`, which `release-scripts` runs) | `release-shared.yml`, `release-dino.yml`, `tests.yml` (the list sends every workflow file to `dino-no-test-books`; `ship-targets.test.mjs` fails without them), the app and shared folders, `global.json`, `Directory.Build.props`, the three icon sources |
  | `tests.yml`: `select`, `dino-content`, `shared`, `shared-windows` | `Shared.Tests` (its repo-wide guards scan all of `src/`), `Shared.Windows.Tests`, the sherpa pins, the book manifests by pin | a shared engine test or guard fails; a clip no manifest names | the three release workflows, `find-release.sh`, `ship-targets.mjs`, `store-submit.yml`, the four release scripts, `check-android-natives.sh`, `check-ios-*`, both icon hash files, the three `dinoreader-*.yml`: the list sends none of them to a shared group | all of `src/` that the guards scan, `Directory.Build.props`, `global.json`, `content.lock` (starts `dino-content` only), `packs.yml`, `check-sherpa-pins.mjs`, `.gitattributes`, `GitVersion*.yml` (guard tests read them) |
  | `tools-selftests.yml`: `scope`, `reader-schema-selftest`, `audio-alignment`, `content-from-bucket`, `flow-lint`, `selftests`, `tool-tests` | `tools/**`, skills, the Maestro flows, `src/**` (flow lint reads every `# expect-log:` against the app source, the audio check reads Core/Application/BookBuilder), the content route files | a device-tool script, a flow, a skill size or an audio manifest breaks | none: every entry is read by a job named beside it (`scope` already keeps each job off the paths it does not read) | all |
  | `shared-debug-hooks.yml`: `debug-hooks` | `Shared.Tests` in Debug (two classes, but the project compiles Domain, Application, Infrastructure and the linked Mobile.Shared files), `.claude/test-map.json` (its command) | a Debug-only hook test fails | `*.slnx` (`dotnet test <csproj>` never reads it), `GitVersion.yml`, `GitVersion.dino.yml`, the two icon hash files, `requirements.txt` (no file of the project reads them); the same three lines of `.claude/test-map.json` no longer name `shared-debug-hooks` | `src/**` (Domain, Application, Infrastructure, Mobile.Shared are compiled in; unsure about the rest), `global.json`, `Directory.Build.props`, `.gitattributes` |
  | `release-scripts.yml`: `test` | every `.github/scripts/*.test.mjs` (they read the workflows, `GROUPS`, props, csproj, `PackConstants.cs`, `.claude/store-writes.json`, `tools/dino/content`), `bash -n`, the pin and packs checks | a release script or workflow would break the next release | none: its list is already what `scripts-node` of the test list sends | all |
  | `release-scripts.yml`: `actionlint` | the workflows, `.github/actionlint.yaml`, local actions' `action.yml` | a workflow with a bad expression or shell | for this job only the workflows and the config are on its list (`--match`), so a script or a props file no longer starts it (`.github/actions/` is covered by the list guard) | |
  | `site-checks.yml`: `test-downloads` | `worker/**` (code, tests, `check-site-eol.mjs`, `check-configs.mjs`), `site/**`, `alexa/skill-package/**` and `tests/contracts/store/**` (its tests read them), `tools/crashes/pull-crashes.mjs` and its `symbolicate.mjs`, `.maestro/dino/report-problem-stub.mjs`, the Wrangler configs, `package*.json`, `tsconfig.json`, `worker-configuration.d.ts`, `.gitattributes` | the website or the Worker would deploy broken | **everything else**: it used to start on any file but `content.lock` and `.claude/**` (app code, tests, docs, tools, workflows of other checks), none of which it reads | the list above |
  | `public-name.yml`: `public-name` | what `check-public-name.mjs` scans (site, Alexa skill, Worker strings, slices, the three app files, store listing text) and the tool tests | the old app name reaches a file a person reads | none | all |
  | `doc-budget.yml`: `budget` | `plan.md`, `CLAUDE.md` | a doc over its size budget | none (two files and itself) | all |
  | `pr-gate.yml` (`all-checks`, `test-map-check`, the four `pr-gate` jobs), `dependabot-auto-merge.yml` | the whole pull request, by design | the gate misreads a check | not touched (Decision of part C) | all |

  **Ways to end `success` without testing (audited, 2026-12-25):** `select` / `scope` outputs only choose whether a job starts or which narrow groups a `test` step runs: `test` and `shared` each have two mutually exclusive steps (whole project or the picked groups) so one always runs; `--run-groups` runs every picked group and fails if one fails or cannot be named. `continue-on-error` appears only on the `decide` steps (a failing decision means "run") and one cache save (`ship-targets.test.mjs` fails on any other). A missing secret or a fork fails the content step (it does not skip it); `content-from-bucket` is skipped on a fork, and a skipped job is never a pass. Matrix jobs (`selftests`, `tool-tests`) pass only when every leg passed (`jobVerdict`). A job counts as having passed only when its own `conclusion` is `success`; a skipped one never does, and another job's pass is never read. `tests.yml`'s `select` also runs `check-reader-schema.mjs` on the whole pull request every time (it is not narrowed).
- [x] **C2.** Take those entries out. `test-map.json` stays the one list for tests; the `paths:` of `tests.yml`, `dinoreader.yml` and `tools-selftests.yml` stay wide enough to start for every file it sends them (the existing test holds that).
  **Done.** Entries out as in the table; `site-checks.yml` now has a `paths:` list in place of `paths-ignore`; `.claude/test-map.json` lost `shared-debug-hooks` from its `*.slnx`, `GitVersion.yml` and `GitVersion.dino.yml` lines (3 lines). `ship-targets.test.mjs` now also holds `site-checks.yml` (group `worker-node`) and `shared-debug-hooks.yml` (group `shared-debug-hooks`) to the rule that every file the list sends to their group starts them.
- [x] **C3.** The jobs with a `select` or `scope` step decide on the files changed since that job last passed instead of the whole pull request; the others get the small job of B3. Job by job, so one job's pass never skips another. The four `pr-gate` jobs stay as they are: they look at the whole pull request by design.
  **Done (unit-tested; the live runs are under *Not yet verified*).** `changed-since-pass.mjs` now takes several jobs (union; `*` as soon as one has no pass), `--guard-lists` (everything when `.claude/test-map.json`, `ship-targets.mjs`, `changed-since-pass.mjs`, `test-map.mjs`, the workflow file or anything under `.github/actions/` differs between the pass and now: whole tree, merged-in work included), `--match` and `--output`. `tests.yml` `select`: one pick per job (`shared` with its groups, `shared-windows`, `dino-content`), each from its own pass. `dinoreader.yml` `select`: one pick for `test` and `test-windows` together (so `suite` is never half skipped). `tools-selftests.yml` `scope`: a list per job (`reader-schema-selftest`, `audio-alignment`, `content-from-bucket`, `flow-lint`, `selftests`, `tool-tests`); the output `node` became `tooltests`, and `flow-lint` no longer waits for `tooling` to be false (it runs on its own list, a few seconds). The small `changed` job (`--decide --guard-lists`) is in `shared-debug-hooks.yml`, `site-checks.yml`, `public-name.yml` and `release-scripts.yml` (`test` and `actionlint` each decided from their own pass). The test-map side: a job `skipped` on the head commit reads `skipped`, not `success` (`jobState`; test added in `ship-targets.test.mjs`), so the PC runs that group whole, as before. Also changed besides the Touches line: `.github/scripts/changed-since-pass.mjs` and its test (the mechanism), `docs/analytics/events.md` (one line: `reading_language_changed` has the new language in `language` and the language before in `detail`, from `LanguagePage.xaml.cs:247`).
- [x] **C4.** The rule goes into `.github/CLAUDE.md`: a new check, or a new entry on a list, says what in that file can change the result.
  **Done.** A bullet after the part B one.

Found by part C's first CI run (2026-12-25): `tools/test-test-targets.ps1` fails on origin/main since part A (#2519): it still expects the Dino Windows build for an Android-only purchases file, and `tools-selftests` did not start on part A because `ship-targets.mjs` is on no list that runs it.
**Fixed:** the stale expectation is gone, and a `ship-targets.mjs` change now picks `tools-selftests-root-pwsh` (GitHub then runs both shells) and starts `tools-selftests.yml`.

*From review (part C):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s734c-high.md` findings 2/2 "GitHub runs the check; the PC run picks nothing for it"
- 0 important; "none found that can change a result" (the entries taken off the lists).
- Skipped #1 (`reviews/s734c-high.md`): "GitHub runs the check; the PC run picks nothing for it" - small, listed and not fixed; only important findings are fixed.
- Skipped #2 (`reviews/s734c-high.md`): "Honest, but the tick means unit-tested only" - small, listed and not fixed; only important findings are fixed.

**Verification.** The script tests; the runs of B4 and the same three pushes for part C, with run ids here; the first release after part A builds only the apps that changed. A *Watch* line in `plan.md` after the last merge: count again after two weeks with the two rows of the table above.

**Part C, live on PR #2522 (2026-12-25, GitHub run ids):**
- Head 656da75d5 (the code): every check ran; only the two `selftests` legs failed (the stale expectation above).
- Notes-only push d95d253a2: the jobs that had passed were skipped (`debug-hooks` 51743665009, `test-downloads` 51743665025, `shared`, `shared-windows` and `dino-content` 51743665106, `release-scripts` `test` and `actionlint` 51743665109, `dinoreader` 51743665132; `tool-tests`, `audio-alignment`, `content-from-bucket`, `flow-lint` 51743665093); the failed `selftests` ran again (51743665093); `public-name` ran, because the changed Markdown file is on its list (51743665096).
- Push ce943003d (listed files changed, `test-map.json` among them): the jobs ran and all passed (51744804013, 51744804019, 51744804024, 51744804065, 51744804107).

#### Small review findings (not fixed)

- 5 lines, moved to docs/plan/small-findings.md.
- `.github/scripts/ship-targets.mjs:532` `releaseWorkflows` counts a release file by its own rule, apart from `shipTargets` (harmless: ignored files are filtered first) (reviews/s734a-high.md #1)
- `.claude/test-map.json:161` `site-checks.yml` lists `alexa/skill-package/**` and `tests/contracts/store/**`, which Worker tests read, but the test list never sends them to `worker-node`, so the PC run picks nothing for them (GitHub does run it) (reviews/s734c-high.md #1)
- `docs/plan/slices/734-checks-run-only-when-affected.md:139` C3 is ticked on unit tests only; the live pushes are under *Not yet verified* (reviews/s734c-high.md #2)

#### Not yet verified

- [session] Part C: a push that changes one job's own file and runs only that job, and a shared code edit, are not shown live.
- [session] Part C: the first real pull request after the merge shows `site-checks` skipped on a push that touches no Worker, site or Alexa file.
- [session] Part A: the first release after the merge builds only the apps with a change since their last release.
- [session] Part A: no live push of only release files yet; "nothing due, no draft" is shown by unit tests and by past run 51623264214.
- [session] Part B: "a failed build, then a notes-only push, must build" is shown by unit test only, not by a live run.

Read on 2026-12-25 with the built code: the range from `dino-v1.149.15` to the branch head (108 files) still makes Android, iPhone, Windows and the Store due, and a change of only release files makes no app due.

## Review

Part C.

- `D:/ReadTheStupidText-worktrees/reviews/s734c-high.md` (level high): 0 important, 2 small not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s734c-check.md` (level medium, the fix of the red `selftests` job): 0 important; its 2 small notes confirm the change and report no defect.
- `D:/ReadTheStupidText-worktrees/reviews/s734c-check2.md` (level medium, the same fix, on the PC): 0 important, 1 small not fixed (older than the fix): a change to only `.claude/test-map.json` or `test-map.mjs` can still break `tools/test-test-targets.ps1` without starting it.

Part B.

- `D:/ReadTheStupidText-worktrees/reviews/s734b-high.md` (level high): 0 important as marked, 3 small; finding 1 was judged important on the PC and fixed in 78225f3c6; 2 small not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s734b-check4.md` (the fix): 0 important, 2 small not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s734b-check2.md` (level medium, the merge resolution): 0 important, no findings.
- `D:/ReadTheStupidText-worktrees/reviews/s734b-check3.md` (the merge of `main`, 764043ec7): 0 important, 1 small not fixed.

Part A.

- `D:/ReadTheStupidText-worktrees/reviews/s734a-high.md` (level high): 0 important, 1 small not fixed.
