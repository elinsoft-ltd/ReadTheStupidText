### Slice 699 — The tests to run are chosen from one list of folders and files, on the PC and in CI
**Product:** Shared

*In progress: parts A (PR 2351), B (PR 2352), D (PR 2353) and C (PR 2356) merged 2026-12-21 (`git log origin/main`: merge commit f37e24559 for PR 2356). Parts E and F planned 2026-12-21 (new, from the test audit): the list still picked whole test projects, so one changed app file ran 5,057 test methods. Part E merged (PR 2363); part F built (PR 2370), the CI check of a store-file-only pull request is still owed.*

*Cleanup check 2026-12-21: keep open, not started. PR #2340 merged 2026-12-21T11:59Z (`gh pr view 2340`), so that start condition is met. Still open: ClaudeSkills Slice 559 is planned and `skills/test-map/` is not on its `origin/main`; Slice 697 is planned, not started. `.github/scripts/test-map.mjs` and `.claude/test-map.json` are not on `origin/main`. The *Why* claims hold: `$testRules` and the added-suite rule are in `tools/test-targets.ps1`, `testSuites()` and `LINKED_TEST_FILES` in `ship-targets.mjs` (lines 312, 298), `tests.yml:100` runs `ship-targets.mjs --local --tests`.*

**Touches:** `.claude/test-map.json` (new), `.github/scripts/test-map.mjs` (new), `.github/scripts/test-map-copy.test.mjs` (new), `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/pr-gate.yml`, `.github/CLAUDE.md`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `tests/CLAUDE.md`, `CLAUDE.md`, `.github/scripts/test-map-areas.mjs` (new), `.github/scripts/test-map-areas.test.mjs` (new)

**Starts after:** ClaudeSkills Slice 559 parts A and B (the program this slice copies). Part C also starts after Slice 697 (edits `ship-targets.mjs` and `tests.yml` for content-only pull requests) and PR #2340 (edits `tools-selftests.yml`; merged 2026-12-21, met); parallel-check, 2026-12-21.

**Untried:** none

**Why.** On 2026-12-21 the owner saw session `4c9409be` run far longer than expected on the Romanian language change (Slice 664 part F). Read from its transcript the same day:
- The main session typed the test commands into the test agent's brief by hand. Its own words: "I asked for every Dino test again without checking what had changed since they last passed". `DinoReader.Tests` had already run four times during the build; the fifth run came after changes to store text and a merge of `main` only.
- The Romanian change was not content-only: about 360 code lines in 39 files, so the first run of `DinoReader.Tests` and `Shared.Tests` was right. The repeats were the waste.
- Three hand-kept sources say which tests a path needs, and they disagree:
  - `tools/test-targets.ps1 -Checks` (`$testRules`, lines 115-129), which no rule tells agents to run;
  - `.github/scripts/ship-targets.mjs` (`GROUPS` 124-246, `testSuites()` 312-321), used by `tests.yml`;
  - the `paths:` lists in the workflow files.
  Examples: `content.lock` runs `DinoReader.Tests` in `test-targets.ps1:122` but is in neither `dinoreader.yml` nor `tests.yml`; `tests/contracts/**`, `worker/store-tags.ts` and `src/Dino/Branding/` are in the `dinoreader` group and workflow but have no row in `$testRules`.
- `tests/CLAUDE.md:16-27` and `CLAUDE.md:97-99` tell agents in prose which `dotnet test` commands to run.

Owner, 2026-12-21: "waht tests to run can easily be a definitive list decided by the files that are being changed. The agent should never be the one deciding this!" and "we should rely on code paths to take this decision and the same code should enforce it on implementation time and on ci."

**Decisions** (recommended answers put to the owner 2026-12-21; owner: "agree with all"; full text in ClaudeSkills Slice 559):
1. One list file in this repo says which files need which tests; the PC and CI read it with one program. It replaces the three sources above.
2. The test agent runs the program and takes no test commands; a merge is refused when the recorded passes do not cover what the list names.
3. A test group that passed is not run again unless a file feeding it changed.
4. A file the list does not know runs everything for that change, and a CI check fails until it gets a line.

Owner's addition, 2026-12-21 (their words): "There should be a rule for folder as a main picker rule and anything to opt-in and opt-out should be applied on top of that." Their examples: a critical file (core play content) also runs an extra end-to-end test; an index or factory file is opted out of the folder's tests and opted in only for the couple of unit tests that cover it.

Desk decisions (decided by this session, 2026-12-21, and told to the owner in chat the same day; they are settled for the build and are not questions for the owner):
- When several lines match a file, the most specific wins: a file line beats a folder line, a deeper folder beats a shallower one. A replace line must name at least one test group and carries a one-line reason (same as ClaudeSkills Slice 559).
- ClaudeSkills is a private repo and no workflow here checks out another repo, so CI uses a copy of the program at `.github/scripts/test-map.mjs`. A test on the PC fails when the copy differs from `~/.claude/skills/test-map/test-map.mjs` (the pattern of `store-writes-list.test.mjs:60-66`).
- The first add and replace lines in part D are this session's proposal from the code, not the owner's choice. The owner said which kinds of file they mean, not which files; each line carries its reason and the owner can change any of them in the list.
- Device and desktop checks named by an add line are recorded like any other group. They run on the PC (emulator or desktop VM); CI shows them as "needs a PC run" and does not fail on them.

**A. The list and the program, with every tracked file covered** (merged 2026-12-21, PR 2351)
**Touches, part A:** `.claude/test-map.json` (new), `.github/scripts/test-map.mjs` (new), `.github/scripts/test-map-copy.test.mjs` (new), `.github/CLAUDE.md`
**Waits for:** none

- [x] **A1.** Copy the program to `.github/scripts/test-map.mjs` and add `test-map-copy.test.mjs`: it compares the copy with the PC's own (`~/.claude/skills/test-map/`, then `D:\ClaudeSkills\skills\test-map\`) and skips in CI when neither is there.
- [x] **A2.** `.claude/test-map.json` groups: `dino-tests` (`tests/Dino/DinoReader.Tests`), `shared-tests` (`tests/Shared/Shared.Tests`), `shared-windows-tests`, `scripts-node` (`.github/scripts/*.test.mjs`), `worker-node` (`worker/*.test.mjs`), `tools-node`, `tools-selftests` (the `tools/**/test-*.ps1` files). `tests/Rtst` stays parked (Slice 616) with an explicit "no tests" line that says so.
- [x] **A3.** Folder lines taken from `$testRules` and `GROUPS`, one per source folder. Where the sources disagree (the examples under *Why*), the line follows what CI runs today and the slice file records each choice.
  Choices recorded (built 2026-12-21; each follows CI, not `$testRules`):
  - `content.lock`: `dino-tests` (CI runs `DinoReader.Tests` in `tools-selftests.yml`'s content job; `test-targets.ps1` agrees; `dinoreader.yml` and `tests.yml` do not list it).
  - `src/Dino/DinoReader.App/**`: `dino-tests` + both shared groups (review fix: `dinoreader.yml` lists `src/Dino/DinoReader.App/**`, `tests.yml` lists it for the shared suite, and `DinoReader.Tests` compiles about 50 of its files; `$testRules` agrees).
  - `Sirous.Reading.Infrastructure/**`, `Mobile.Shared/**`, `AndroidRelease.props` and `AndroidProguard.cfg`: `dino-tests` + both shared groups (review fix: `dinoreader.yml` lists all of them; `Mobile.Shared/Usage/*` is compiled into `DinoReader.Tests`).
  - `src/**/*.csproj` and `src/**/*.props` are `add` lines (`scripts-node`) so the folder line still decides the .NET groups (review fix: the old replace line stripped `dino-tests` from the Domain, Application, Documents and Core project files).
  - `.github` files that `tests.yml` or `dinoreader.yml` list (`check-sherpa-pins.mjs`, `packs.yml`, `store-submit.yml`, the `dinoreader-*.yml` workflows and the Android/iOS scripts) have their own lines: shared groups, plus `dino-tests` where `dinoreader.yml` lists them. `GitVersion.dino.yml` and `tools/dino/icon/old-icon-hashes.txt`, `old-ipa-icon-digests.txt` also select the shared groups (tests.yml lists them).
  - `tests/contracts/**`, `worker/store-tags.ts`, `src/Dino/Branding/**`, `tools/dino/icon/**` and the other icon copies: `dino-tests` (in `GROUPS.dinoreader` and `dinoreader.yml`, no row in `$testRules`).
  - `src/**` fallback: shared groups (FallbackGuardTests and SherpaVersionPinTests scan all of `src/`); `src/Rtst/**` gets the same and nothing RTST-only (RTST is dropped).
  - `site/**`, `package*.json`, `tsconfig.json`, `wrangler*.jsonc`: `worker-node` (`site-checks.yml` runs the Worker tests on every PR but `.claude/**` and the pin).
  - `docs/analytics/**`: `tools-node` (`ninjalog-dashboards.test.mjs` reads them; not run by CI today, added because a test reads them).
  - `.claude/skills/**` and `SKILL.md`: `tools-node` (`tests/skill-size.test.mjs`, `tools/CLAUDE.md`). `tools-node` also runs `tests/skill-size.test.mjs`.
  - Left out, to decide in part B/C: `flow-lint` on `src/**/*.cs` (a lint step of `tools-selftests.yml`, not a test group); the Python tests under `tools/` (no CI runs them); `pwsh -File tools/run-selftests-ci-form.ps1` is the `tools-selftests` command (CI form of the workflow's self-test steps).
  - `.claude/test-map.json` itself is under `.claude/**` ("none"): it was untracked when `check` ran, so a line naming it would have failed `check`; add one after the first commit.
  - The copy and its test are covered by `.github/**` (`scripts-node`).
- [x] **A4.** "No tests" lines for `**/*.md`, `docs/**`, `docs/store-listings/**` and the other paths that reach no test today. `test-map.mjs check` exits 0 on `main`.

  #### From review
  Small review findings (not fixed) (part A): 2 lines, moved to docs/plan/small-findings.md (`reviews/s699a-high.md`).
  - #8 (the A3 record resting on a wrong reading of `dinoreader.yml`) is fixed above with findings 1 and 2.

  ## Review (part A)
  - High review: D:/ClaudeSkills-worktrees/reviews/s699a-high.md (5 important, all fixed; 2 small left, listed above).
  - Check pass: D:/ClaudeSkills-worktrees/reviews/s699a-medium.md (0 important).
  - Suite: D:/ClaudeSkills-worktrees/reviews/s699a-suite.md (792 node tests pass, `test-map.mjs check` exit 0).

**B. The PC uses the list** (merged 2026-12-21, PR 2352)
**Touches, part B:** `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `tests/CLAUDE.md`, `CLAUDE.md`
**Waits for:** A

Premise check, 2026-12-21 (read from `origin/main`; decided by this session, not the owner): `-Checks` prints more than tests. It also prints the `dotnet build` lines (`Get-FastCheckBuilds`, from `ship-targets.mjs`), the flow self-tests and `check-public-name.mjs`. `test-map.mjs pick` prints groups, not commands; the commands are the `command` field of each group in `.claude/test-map.json`. So:
- Only the test lines of `-Checks` come from the list: the script reads the changed files (`ship-targets.mjs --base`, RTST paths removed first, or `-Files`), passes them to `pick --json --files` in batches under 6000 characters (a Windows command line holds about 32K; `pick` has no stdin or list-file option and `test-map.mjs` stays a byte copy), and prints each picked group's `command`. The build lines, flow self-tests and public-name check stay as they are (they are not tests the list names; their own move is not part of this slice).
- The only consumer of the `-Checks` output is `tools/test-test-targets.ps1` (33 `Assert-Lines` cases, run in `tools-selftests.yml`); they are rewritten for the new test lines.
- `tools/CLAUDE.md:9` is the Android API 37 note, not a command list; the command description is at `tools/CLAUDE.md:28`. `CLAUDE.md:97-99` also lists the parked RTST test line: it goes with the rest.

- [x] **B1.** `tools/test-targets.ps1 -Checks` takes its test lines from `test-map.mjs pick --json` plus each group's `command` in `.claude/test-map.json`; the `$testRules` table (lines 115-129) and the added-suite rule (line 138) are deleted. Build lines, flow self-tests and the public-name check stay. The device-run mode is unchanged.
- [x] **B2.** `tests/CLAUDE.md:16-27`, `CLAUDE.md:97-99` and `tools/CLAUDE.md:28`: the per-folder commands become one line, "run `node .github/scripts/test-map.mjs run`; it picks the tests, skips what already passed and writes the record the merge check reads".
- [x] **B3.** `tools/test-test-targets.ps1` covers the new `-Checks` output.

  #### From review
  Small review findings (not fixed) (part B): 8 lines, moved to docs/plan/small-findings.md (reviews in `D:/ClaudeSkills-worktrees/reviews/s699b-high.md`).

  ## Review (part B)
  - High review: D:/ClaudeSkills-worktrees/reviews/s699b-high.md (1 important, fixed; the rest small, listed above).
  - Medium check pass over the fix: D:/ClaudeSkills-worktrees/reviews/s699b-medium.md (0 important).
  - Built: B1-B3 on branch feat/s699b-testmap-b (PR 2352). Checks: test-map check, test-test-targets.ps1 on PowerShell 7 and Windows PowerShell 5.1, 792 node tests, parse of the changed scripts, git diff --check, all clean.

**C. CI uses the list**
**Touches, part C:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/pr-gate.yml`, `.github/scripts/test-map.mjs` (re-copy), `.claude/test-map.json` (manual and optional markers), `tools/test-test-targets.ps1`, `.github/CLAUDE.md`
**Waits for:** none
*Waited for part A, Slice 697 and ClaudeSkills Slice 559 part F (the manual-group marker; see the corrections below); part C is merged (PR 2356).*

Corrections found while building parts B and D (2026-12-21, text only; the C items below are not rewritten):
- C1 must also read each group's `command` from `.claude/test-map.json`, as `tools/test-targets.ps1` now does (`pick` prints groups, not commands).
- The desktop-VM groups `desktop-open-book` and `desktop-page-turn` must not run in CI (they need the Hyper-V VM). A new part F of the ClaudeSkills test-map slice (Slice 559) adds a manual-group marker; part C waits for it, and `.github/scripts/test-map.mjs` must be re-copied after that part.

- [x] **C1.** `tests.yml`'s `select` job runs `test-map.mjs pick` instead of `ship-targets.mjs --local --tests` (line 100). `testSuites()` and `LINKED_TEST_FILES` leave `ship-targets.mjs`; its release planning stays.
- [x] **C2.** `dinoreader.yml` and the `scope` job of `tools-selftests.yml` take their run/skip decision from the same `pick` output. Their `paths:` lists stay only as a coarse trigger, and `ship-targets.test.mjs` checks them against the list instead of against `GROUPS`.
- [x] **C3.** `pr-gate.yml` gets a `test-map check` step: a pull request with a file no line matches fails, naming the file.
- [x] **C4.** Tests in `ship-targets.test.mjs`: a store-text-only change picks no group; a `content.lock`-only change picks what Slice 697 defines; a `DinoReader.Core` change picks `dino-tests` and `shared-tests`.
  Built (part C, 2026-12-21; not run in CI yet, only the fast checks below):
  - The program is re-copied from ClaudeSkills after its part F (`manual`, `optional`, `--files-from`). The list marks `desktop-open-book` and `desktop-page-turn` `manual`, and adds the D2 line `content/dino/**` (`none`, `optional`).
  - `ship-targets.mjs`: `testSuites()`, `contentChecks()`, `LINKED_TEST_FILES`, `--tests` and the groups that only picked suites (`unittests`, `sharedtests`, `dinocontentlock`, `sherpapins`, `infrastructure`) are gone. New: `--pick-outputs` (reads `pick --json` on standard input, prints `shared`, `sharedwindows`, `dinotests`, `dinocontent`), `JOB_GROUPS`, `suiteOutputs()`, `pickGroups()`. `rtst` is no longer an output (the `rtst` job never runs on a pull request).
  - Decision for Slice 697's pick (desk, minimal): a new group `dino-content` (command `dotnet test ... --filter-class "DinoReader.Tests.AudioClipManifestTests"`) and `content.lock` now runs only it (it used to run `dino-tests`, a part A choice that 697 superseded); the `dino-content` job of `tests.yml` reads that output.
  - `tests.yml` jobs `shared` and `shared-windows` now read their own output (`shared`, `sharedwindows`), so a change to the shared Windows tests alone skips the Ubuntu job. `dinoreader.yml` gets a `select` job (pull requests only, Linux, checkout and one `pick`, fail closed) and its `test` job waits for it.
  - `tools-selftests.yml` `scope`: `tooling` is true when `pick` (fed the changed list after the pin is replaced by the book paths it moved, through `--files-from -`) names `tools-selftests`. To keep that equal to the old behaviour the list lines for `.github/scripts/check-reader-schema*.mjs` and `.github/actions/dino-content/**` no longer name `tools-selftests` (those files are run by `scripts-node`; the Windows self-tests never ran for them). `flowlint`, `audio`, `guard` and `bucketproof` stay regex checks (not test groups).
  - List: `ReadTheStupidText.Rtst.slnx` gets a `none` line (RTST dropped); `tests.yml` and `dinoreader.yml` gain the path `ReadTheStupidText.slnx` (the list sends a solution edit to those groups; the new coverage test found both gaps).
  - Tests: the old `testSuites`/`contentChecks`/`--tests` cases and the `GROUPS`-derived paths cases for `tests.yml` and `dinoreader.yml` are replaced by cases that run the real `test-map.mjs` on the real list (store-text-only picks nothing; `content.lock` picks `dino-content` only; `DinoReader.Core` picks `dino-tests` and both shared groups; an unknown file picks every non-manual group and no desktop group) and a coverage test per workflow (every tracked file the list sends to its groups must start it; `src/Rtst/**` excepted). `fails without the fix: yes` (with the `content.lock` line put back to `dino-tests` the two `content.lock` cases fail).
  - `tools/test-targets.ps1`: an unknown change no longer prints the manual groups' commands. `tools/test-test-targets.ps1`: `$allGroups` drops the two desktop commands and adds `dino-content`; the `content.lock` case expects only that one command.
  - Known: a pull request that edits only `.claude/test-map.json` starts no test (`.claude/**` is `none`); `pr-gate`'s `test-map-check` covers it. The first run on `main` of `pr-gate.yml`'s new job needs nothing created (no secret or tag).

#### From review (part C)

- review read: D:/ClaudeSkills-worktrees/reviews/s699c-high.md findings 5/5 "so a PR changing only `tools/**/*.md`"
- 0 important findings; no finding skipped as important. The 5 small ones are left, not fixed:
  - `.github/workflows/tools-selftests.yml:98` `tooling` is false for a PR that changes only `tools/**/*.md` (`**/*.md` beats `tools/**`); the text saying "equal to the old behaviour" is not exact for that case (reviews/s699c-high.md #1).
  - `.claude/test-map.json:103` a PR that edits only the list starts no test; `pr-gate`'s `test-map-check` covers line coverage only (reviews/s699c-high.md #2).
  - `.github/scripts/ship-targets.mjs:303` `suiteOutputs` gives `false` for a `JOB_GROUPS` name missing from the list, so a renamed group skips its job silently (reviews/s699c-high.md #3).
  - `.github/scripts/ship-targets.mjs:311` `pickGroups` joins paths with commas into one `--files` argument (reviews/s699c-high.md #4).
  - `.github/CLAUDE.md:140` the new paragraph reads as history, not a rule (reviews/s699c-high.md #5).

## Review (part C)

- `D:/ClaudeSkills-worktrees/reviews/s699c-high.md` (high): 0 important; 5 small, left (listed above).
- Checks run: 785 node tests pass; `node .github/scripts/test-map.mjs check` exit 0; `tools/test-test-targets.ps1` passes on PowerShell 7 and on Windows PowerShell 5.1; actionlint clean.
- Not run: no workflow has run in CI yet. A PR that adds a file in a new top-level folder failing `pr-gate` with the file named is checked on the PR itself and is written here after that run.

Small review findings (not fixed) (part C): 5 lines, listed above.

**D. First add and replace lines** (merged 2026-12-21, PR 2353; D2's `content/dino/**` line not built, see D2)
**Touches, part D:** `.claude/test-map.json` (new), `tools/test-test-targets.ps1`
**Waits for:** A

Premise check, 2026-12-21 (read from `origin/main`; decided by this session, not the owner; the owner's rule stands: a file that holds behaviour keeps its folder's tests):
- `library-docs` could not confirm the `dotnet test` form from docs: `--filter-class`, `--filter-method`, `--filter-namespace`, `--filter-trait` and `--filter-query` exist in the xunit.v3 MTP runner (read from the package), the class name is fully qualified and may start or end with `*`, and a zero-match run has its own exit code (`--ignore-exit-code`). Whether `dotnet test <csproj> -- --filter-class X` or without `--`, and how several classes are written, is settled by one real run in D1.
- The three files named in the first draft of D3 all hold behaviour, read from `origin/main`: `MauiProgram.cs` has `CreateMauiApp`, `WireConfigFallbacks`, `BeginCrashReports` and Debug-only wiring; `StoreCatalog.cs` has JSON `Parse`, `Readable`, `IsWorkerLanguageCode` and a store-item record with logic (eleven classes reference it, five not named `Store*`); `SherpaEngineFactory.cs` has `Build`, `Generate`, `RequireModelFiles` and per-engine `Configure*` methods. By the rule above none of them gets a replace line.
- The registration files are `src/Dino/DinoReader.App/Registration/*.cs` (the header of `MauiProgram.cs`: one `Add<Area>` per file). They are the candidates for replace lines, and only where a file holds nothing but registration and a test class names it.
- The two desktop checks run only in the Hyper-V VM through `tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check <name>` (VM lock, MSIX build, 8 GB free); the list format has no command-less group, so each is a group whose command is that script.
- `content/dino/` is git-ignored (Slice 675), so an edit there resolves as an unknown file and picks every group: a `none` line fixes it (the small finding recorded under part B).

- [x] **D1.** Confirm by one real run on the PC how one test class is selected (`dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` with `--filter-class`, with and without `--`, and two classes in one command) and record the confirmed form and the zero-match exit code in this file. Use it for any narrow group D3 ends up needing.
  Result (run 2026-12-21 on this PC, from the part D worktree, SDK 11.0.100): the first form worked, so the form with `--` was not run.
  - One class: `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "DinoReader.Tests.PreviewShelfGuardTests"` ran 5 tests, passed, exit 0, 26.6 s (with the build).
  - Two classes: the same command with `--filter-class` given twice (`... --filter-class "DinoReader.Tests.PreviewShelfGuardTests" --filter-class "DinoReader.Tests.StoreFreeFirstTests"`) ran 21 tests, passed, exit 0, 3.7 s (build up to date).
  - A class that matches nothing (`--filter-class "DinoReader.Tests.NoSuchClassAnywhere"`): "Zero tests ran", exit 8, 3.4 s. So a narrow group whose class is renamed fails loudly.
- [x] **D2.** (Built in part D except the `content/dino/**` `none` line; that line and the `manual` markers were built in part C, 2026-12-21, after ClaudeSkills Slice 559 part F: `content/dino/**` is `none` and `optional`, and the two desktop groups are `manual`, so the decision below is closed.) Add lines (extra end-to-end check on top of the folder's tests) for the reading and playback core: `src/Dino/DinoReader.Core/PlaybackSteps.cs`, `HighlightMarks.cs`, `StorySegmenter.cs`, `SegmentSlicer.cs` add two groups, `desktop-open-book` and `desktop-page-turn`, whose commands run `tools/desktop-vm/checks/dino-open-book.ps1` and `dino-page-turn.ps1` through `Invoke-DesktopTest.ps1` on the PC. A `none` line for `content/dino/**` (git-ignored; the tracked pin `content.lock` keeps its line).
  Built: groups `desktop-open-book` and `desktop-page-turn` (`pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-open-book|dino-page-turn`) and four add lines, one per file. **Not built: the `none` line for `content/dino/**`.** `test-map.mjs check` fails any line that matches no tracked file (`the line content/dino/** matches no tracked file`, `test-map.mjs:151`), and that folder is git-ignored, so the line and an exit-0 `check` cannot both stand. The program stays a byte copy, so a file there still resolves as unknown and picks every group (the small finding under part B stays open). Decision needed: a program change in ClaudeSkills (a line may be marked `optional`), or leave it. `tools/test-test-targets.ps1` (outside part D's Touches, the brief allowed it) now lists the four new commands in `$allGroups`: its two "every group" cases failed otherwise.
- [x] **D3.** Replace lines (only the tests that cover the file) for files that hold nothing but registration: read each file in `src/Dino/DinoReader.App/Registration/` and any other file named by a test that reads it as text; a file with a test class that names it and no logic gets a replace line to that class (a narrow group per the form D1 confirmed), each with its reason; a file with logic keeps its folder's tests. `MauiProgram.cs`, `StoreCatalog.cs` and `SherpaEngineFactory.cs` get none (see the premise check). If no file qualifies, D3 is done with no replace line and says so here with what was read.
  Result: **no replace line exists.** Read all ten files in `Registration/` and grepped `tests/` for `Registration`: only `PreviewShelfGuardTests` and `StoreFreeFirstTests` name `PreviewRegistration.cs` and `PagesRegistration.cs` (both registration only), but seven whole-folder scanner classes read every `.cs` under `src/Dino/DinoReader.App` (`SearchOption.AllDirectories`), `Registration/` included: `NoSpeechEngineTests`, `SilentButtonGuardTests`, `LifecycleSubscriptionTests`, `AutomationIdAssignmentTests`, `UsagePlaybackTests`, `NewBooksPushTests`, `NoHardCodedUiTextTests` (and `PreviewShelfGuardTests` also scans the whole folder). A registration file is where a forbidden service or an unnamed button would be added, and a replace line would skip those guards (and `FallbackGuardTests`). The owner's rule: a file read by folder-wide guards keeps its folder's tests. The groups `dino-preview-shelf-guard` and `dino-store-free-first` were never merged into `.claude/test-map.json` or `tools/test-test-targets.ps1`.
  - No line for the other eight `Registration/` files either: `MusicRegistration.cs`, `PacksRegistration.cs`, `ReadingRegistration.cs`, `StoreRegistration.cs` hold logic; `PlaylistsRegistration.cs`, `PurchasesRegistration.cs`, `RecordingRegistration.cs`, `ShelfRegistration.cs` are registration only and the same scanners read them.
  - The D1 filter forms (`--filter-class "<full class name>"`, repeatable; zero match exits 8) stay recorded above for a later narrow group.

**E. Dino's tests are picked by area, and registration and startup files run only the scanners and their own tests**
**Touches, part E:** `.claude/test-map.json`, `.github/scripts/test-map-areas.mjs` (new), `.github/scripts/test-map-areas.test.mjs` (new), `tools/test-test-targets.ps1`, `tests/CLAUDE.md`
**Waits for:** C
*Parts A, B and D are merged too.*
**Starts after:** ClaudeSkills Slice 559 part G (draft PR 862, "one test group per folder", claimed 2026-12-21). The program here is a byte copy of that repo's; part G builds the same idea for that repo's own list, and what it adds to the program (if anything) is copied here first.

Why (owner, 2026-12-21): "slices 699 and 599 were aiming to run only the relvant tests for the changes that was made. so for example, if a business logic for the store perchase has changed, only the tests relevant to that logic would run. I clearly explained to the agent that for the shared files like startup and service registration files and keep getting updated based on basically smallest change in the project, we should not run the test set. instead they should only run their unit tests. but looking at the implementaiton of the part c, it seems like we are still ending up with running many tests. is it correct?"

It is correct. Read on `origin/main` 8d74e0cb5 on 2026-12-21 with `node .github/scripts/test-map.mjs pick --files <file>`: `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Registration/PurchasesRegistration.cs` and `src/Dino/DinoReader.App/MauiProgram.cs` each pick `dino-tests`, `shared-tests` and `shared-windows-tests`: 3,875 + 1,179 + 3 = 5,057 test methods. About 521 of them are in the 38 test files named for store, purchase or entitlement. The only narrow group in the list is `dino-content`.

**D3 is overturned.** Part D3 ended with "no replace line exists", because seven test classes read every `.cs` file under `src/Dino/DinoReader.App` as text. That is a reason to run those seven classes for a registration file, not the other 3,800 tests. The owner's rule stands as they gave it: registration and startup files run only their own unit tests, plus (decided by this session, 2026-12-21) the scanner classes, because a registration file is where a forbidden service would be added.

Facts the design rests on (read 2026-12-21): `src/Dino/DinoReader.App` has 171 `.cs` files in its root folder and `src/Dino/DinoReader.Core` 268 of 283, and `tests/Dino/DinoReader.Tests` 305 of 308, so folders alone cannot pick an area today; areas are picked by file-name pattern (`Store*.cs`, `Subscription*.cs`, `Shelf*.cs`, `Usage*.cs` ...). The audit's reports (`docs/plan/notes/2026-12-21-test-audit.md`) give every Dino test file a kind and an area: 45 store and purchase, 37 shelf, 22 reading and playback, 22 usage, 22 book format, 20 packs, 16 voices, 16 languages, 14 recording, 11 music, and smaller ones. Part D1 confirmed `--filter-class "<full class name>"`, repeatable, zero matches exits 8; a class name may start or end with `*` (read from the runner package, not yet run).

- [x] **E1.** One real run on the PC settles the filter form for a group of many classes: `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "DinoReader.Tests.Store*"` (a wildcard), and a run that leaves classes out (`--filter-not-class`) for the shared suite. Write the commands, counts and exit codes here; the groups below use the form that worked.
- [x] **E2.** `.github/scripts/test-map-areas.mjs` (new, with tests) prints for each area group the source files and the test classes in it, and fails when (a) a test class of `DinoReader.Tests` is in no group, or (b) a test class names a type declared in a source file whose line does not run that class's group. It reads type names from the source; it does not follow references further than one step. `node .github/scripts/test-map-areas.mjs` exits 0 on the finished list and runs in the `scripts-node` group.
- [x] **E3.** Groups in `.claude/test-map.json`: `dino-scanners` (the classes that read source or repo files as text: `NoSpeechEngineTests`, `SilentButtonGuardTests`, `LifecycleSubscriptionTests`, `AutomationIdAssignmentTests`, `UsagePlaybackTests`, `NewBooksPushTests`, `NoHardCodedUiTextTests`, `PreviewShelfGuardTests`, and any other the audit marks `scanner`), and one group per area, starting with the three largest (store and purchase, shelf, reading and playback) and adding the rest while E2 stays green. Lines: a file-name pattern per area under `src/Dino/DinoReader.App/**` and `src/Dino/DinoReader.Core/**` runs its area group plus `dino-scanners`. A file no pattern matches keeps today's line (the whole suite), so nothing loses tests by not being listed.
- [x] **E4.** Replace lines for `src/Dino/DinoReader.App/Registration/*.cs` and `src/Dino/DinoReader.App/MauiProgram.cs`: `dino-scanners` plus a narrow group of the test classes that name the file (`PreviewShelfGuardTests` and `StoreFreeFirstTests` for `PreviewRegistration.cs` and `PagesRegistration.cs`, found in D3; E2 lists the rest). Each line carries its reason. No shared group runs for them.
- [x] **E5.** A Dino app or Core change stops running the classes of `Shared.Tests` that test code only RTST reaches (the audit's two shared reports list them as "RTST-only subject": updates, voice pack setup, OCR, documents, speech, translation download; about 165 tests in one half and about 22 classes in the other, an estimate from type-name searches). A group `shared-dino` is `Shared.Tests` without those classes, and the `src/Dino/**` lines name it instead of `shared-tests`. A change under `src/Shared/**` still runs all of `shared-tests`. E2's check (b) covers the shared classes too.
- [x] **E6.** `tools/test-test-targets.ps1` and `tests/CLAUDE.md` follow the new groups. Measured and written here, with `test-map.mjs pick` and the test counts of the picked groups, before and after, for the three files named above (today 5,057 each), plus the wall time of `test-map.mjs run` for the purchase file before and after.

**Part E results (2026-12-22).**

E1, the filter forms (both work, content pulled into the worktree first):
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "DinoReader.Tests.Store*"`: 794 of 794 passed, exit 0, 16.6 s.
- `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`: 1886 of 1886, exit 0.
- The same with `--filter-not-class "ReadTheStupidText.Tests.UpdateTests" --filter-not-class "ReadTheStupidText.Tests.Ocr*"`: 1801 passed, exit 0 (85 left out). The namespace is `ReadTheStupidText.Tests`; a wrong one leaves nothing out and still exits 0.

E6, the three files, `test-map.mjs pick` before (`origin/main` list) and after, with the counts of the picked groups (test cases; groups may share classes):

| File | Before | After |
|---|---|---|
| `Platforms/Android/Purchases/AndroidPurchases.cs` | `dino-tests` 7267 + `shared-tests` 1886 + `shared-windows-tests` 3 = 9156 | `dino-store` 1815 + `dino-scanners` 941 + `shared-guards` 79 = 2835 |
| `Registration/PurchasesRegistration.cs` | 9156 | `dino-wiring` 21 + `dino-scanners` 941 + `shared-guards` 79 = 1041 |
| `MauiProgram.cs` | 9156 | `dino-wiring` 21 + `dino-scanners` 941 + `shared-guards` 79 = 1041 |

For the purchase file, warm build, same PC: before 325 s (`test-map.mjs run`), after 40 s (its three groups' commands run one by one). `shared-dino` alone runs 1291 of the 1886 shared cases. `DinoReader.Tests` (7267) and `Shared.Tests` (1886) totals are unchanged by this part.

Every area group passed when run alone. `dino-reading` (385 s), `dino-voices` (325 s) and `dino-languages` (340 s) are slow: a change in those areas saves little time.

CI stays as it was (added to part E, outside its Touches: `.github/scripts/ship-targets.mjs` and its test). `JOB_GROUPS` now says per job which picked groups start it: `dinotests` for `dino-tests` or any Dino area group (`dino-scanners` and `dino-wiring` included), `shared` for `shared-tests`, `shared-dino` or any Dino area group, `sharedwindows` for `shared-windows-tests` or any Dino area group; `dino-content` counts for none of the three. So CI runs the whole projects for a Dino file, as before. Checked over all 4367 tracked files, old list and mapping against new: no `tests.yml` or `dinoreader.yml` job and no `tools-selftests` pick was lost. `tools-selftests.yml` greps its own group and needed no change. `ship-targets.test.mjs` has three new cases (a store file, `PurchasesRegistration.cs`, `MauiProgram.cs`), and its `pull_request.paths` test reads the same `JOB_GROUPS`.

Open for part F:
- F1 runs the picked groups' own commands and so ends the whole-project rule above; it also decides whether area and registration files keep running the shared jobs (E4 says they run no shared group on the PC).
- `.github/CLAUDE.md` ("CI reads the same list") still describes one group per job.

Session decision (2026-12-22, part E review): the `Shared.Tests` classes that scan `src/` as text (`FallbackGuardTests`, `AsyncGuardTests`, `Crashes.UncleanFollowUpTests`) form the group `shared-guards`, which every area line and both registration and startup lines run. They are scanners, so E4's (and F3's) "no shared group" means no whole shared project. Also from that review: every class that reads source files is in `dino-scanners`, naming a file counts on every line, the whole-project and scanner groups carry a `tests` glob so an area file change makes their pass out of date, and the area check runs on every pull request (`pr-gate.yml`, job `test-map-check`).

Session decision (2026-12-22, part E): the single group `tools-selftests` passed the 10-minute group cap (exit 124), so it is now twelve groups (the emulator folder alone takes about 755 s in Windows PowerShell 5.1, so it is three: `tools-selftests-emulator-build-<shell>` with `-Only build`, `-emulator-lint-<shell>` with `-Only lint-flows.ps1`, `-emulator-rest-<shell>` chaining one `-Only` call per other script with `&&`; the other folders are one group per shell: `tools-selftests-<folder>-<shell>` for `desktop-vm`, `phone` and `root` (`tools/test-*.ps1`) in `pwsh` and `powershell`, each `run-selftests-ci-form.ps1 -Shell <shell> -Only ./tools/<folder>/`, root: `./tools/test-`). Every line that ran the old group runs all twelve, the cap and the self-tests are unchanged, and `.github/scripts/test-map-selftests.test.mjs` fails when a workflow step is in no group (or two) for a shell. `tools-selftests.yml`'s `scope` job now greps the prefix (CI itself runs the workflow steps as before).

Session decision (2026-12-22, part E): the CI job `selftests` of `tools-selftests.yml` has a 25-minute limit (was 15): its `powershell` leg was cancelled at 15m05s on PR 2363, and successful runs took 8 to 15 minutes.

*Changed while building:* the self-test group was split because one group passed `test-map.mjs`'s 10-minute cap. The closest of the new groups to the cap is `tools-selftests-phone-pwsh`: 555 s of 600 s (Windows PowerShell: 98 s; the cause of the difference was not checked).

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/699e-high.md findings 6/6 "On the PC, area, Registration and MauiProgram files run no Shared source guard."
- review read: D:/ReadTheStupidText-worktrees/reviews/699e-medium.md findings 2/2 "command lacks a space in"
- review read: D:/ReadTheStupidText-worktrees/reviews/699e-check.md findings 3/3 "A change to only the test list does not run"
- Applied: `reviews/699e-high.md` #1 to #5 (all important), and `reviews/699e-medium.md` #1 (the two class filters glued together in `dino-other`).
- Skipped #6 (`reviews/699e-high.md`): "A mixed diff runs the same tests twice (whole project plus its filtered area groups); an unknown file picks every area group on top of the full suites and `verify` requires them all." - small and not promoted; left open.
- Skipped #2 (`reviews/699e-medium.md`): "A type used in an interpolation hole after a nested string literal is still dropped: the plain-string pattern ends the literal at the first inner quote (`$"{string.Join(", ", Foo.Names)}"`)." - small and not promoted; left open.
- Skipped #1 (`reviews/699e-check.md`): "A change to only the test list does not run" - small and not promoted: a guard gap, no self-test is dropped now; left open.
- Skipped #2 (`reviews/699e-check.md`): "took 555 s of the 600 s group cap in the recorded run" - small and not promoted; left open.
- Skipped #3 (`reviews/699e-check.md`): "This help text and" - small and not promoted; the `.github/CLAUDE.md` wording belongs to the index pass; left open.

#### Small review findings (not fixed) (part E)
- `.claude/test-map.json:61` a mixed diff runs the same tests twice (whole project plus its area groups), and an unknown file picks every area group on top of the full suites (reviews/699e-high.md #6).
- `.github/scripts/test-map-areas.mjs:26` a type used in an interpolation hole after a nested string literal is still dropped (reviews/699e-medium.md #2).
- `.claude/test-map.json:185` a change to only the list does not run `test-map-selftests.test.mjs` (reviews/699e-check.md #1).
- `.claude/test-map.json:21` `tools-selftests-phone-pwsh` took 555 s of the 600 s group cap (reviews/699e-check.md #2).
- `tools/test-targets.ps1:15` the help text still names the removed group `tools-selftests`, and `.github/CLAUDE.md` still describes the single self-test run (reviews/699e-check.md #3).

## Review (part E)

- `D:/ReadTheStupidText-worktrees/reviews/699e-high.md` (high): 5 important, all fixed; 1 small, left.
- `D:/ReadTheStupidText-worktrees/reviews/699e-medium.md` (check pass): 0 important; 2 small, the glued-filter one fixed, 1 left.
- `D:/ReadTheStupidText-worktrees/reviews/699e-check.md` (check pass): 0 important; 3 small, left.
- No device check applies (tooling and CI only). No workflow has run these changes in CI yet. Part F remains.

**F. CI runs the area groups, and the whole suite still runs before a release**
**Touches, part F:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/CLAUDE.md`
**Waits for:** E

- [x] **F1.** `dinoreader.yml`'s `test` job and `tests.yml`'s `shared` job run the picked groups' commands from the list (today each runs its whole project when its output is true): `ship-targets.mjs --pick-outputs` passes the picked group names, and the job runs each one's `command`. A pull request that changes one store file runs the store group and `dino-scanners` only.
- [x] **F2.** The whole of `DinoReader.Tests` and `Shared.Tests` still runs once before a release is cut from `main`: read `release-dino.yml` and the workflows it calls and write here which job does it; if none does, add it to the release run (not to pull requests). This is what catches a test the area lines missed.
- [x] **F3.** Tests in `ship-targets.test.mjs` on the real list: a store file picks the store group and `dino-scanners`; `PurchasesRegistration.cs` and `MauiProgram.cs` pick `dino-scanners` and their narrow group and no shared group; an unmatched app file picks the whole suite; a `src/Shared/**` file picks all of `shared-tests`.

*Built (part F).*
- `ship-targets.mjs --pick-outputs` also prints `shared_groups` and `dinotests_groups`; the new `--run-groups <job>` runs each named group's `command` from the list (repo root, default shell, as `test-map.mjs` does) with `--configuration Release` added, all of them even after a failure, with no 10-minute cap. Each job has two steps: the whole project (unchanged command) unless a successful `select` named groups, else the named groups. An empty value means the whole project: its whole group was picked (`dino-tests`, `shared-tests`), `select` did not succeed, or the run is not a pull request.
- Area and registration files: `shared` runs only `shared-guards` for them and `shared-windows` no longer starts (no test there reads Dino files). This ends part E's "CI stays as it was". An unmatched `DinoReader.App` or `DinoReader.Core` file now runs `shared-dino` in place of the whole `Shared.Tests`, and still `shared-windows`, because the list says so.
- **F2 answer:** the release run already runs both whole projects, so nothing was added. `release-dino.yml` job `shared` calls `release-shared.yml`, whose `shared-test` job calls `tests.yml` (`suite: shared`: the whole `Shared.Tests` and `Shared.Windows.Tests`) and whose `dinoreader` job calls `dinoreader.yml` (the whole `DinoReader.Tests`). Both run for every Dino app target, `release-draft` needs `shared-test` to succeed and `dinoreader` not to fail, and in a push or hand run `select` is skipped, which takes the whole-project step.
- Not yet verified in CI: no workflow has run the picked-groups step. This pull request changes workflow files, which picks the whole projects, so the Verification line's "one pull request that changes only a store file" is owed to the first such pull request. Locally `--run-groups` passed in Release for `shared-guards` (79 cases) and `dino-wiring` (21 cases).
- `StoreClientQuickSwitchWiringTests.TheGrownUpsOwnCancel_IsNotASwitch` failed once (expected Cancelled, got QuickSwitched); its class then passed 9/9 and the full `dino-tests` rerun passed. No .NET code changed. That first `dino-tests` run took 599.8 s of the 600 s group cap.

#### From review (part F)
- review read: D:/ReadTheStupidText-worktrees/reviews/699f-high.md findings 5/5 "A broken group command merges green and fails a later, unrelated PR."
- review read: D:/ReadTheStupidText-worktrees/reviews/699f-check.md findings 1/1 "area group would go to the Ubuntu"
- Applied: `reviews/699f-high.md` #1 (the `shared` job now matches every `shared-*` group except `shared-windows-tests`).
- Skipped #2 (`reviews/699f-high.md`): "A broken group command merges green and fails a later, unrelated PR." - small and not promoted; left open.
- Skipped #3 (`reviews/699f-high.md`): "A PR touching many areas can run longer than the whole project did." - small and not promoted; left open.
- Skipped #4 (`reviews/699f-high.md`): "No test holds that a failed group command fails the step." - small and not promoted; left open.
- Skipped #5 (`reviews/699f-high.md`): "The new rule is written as slice history inside one very long paragraph." - small and not promoted; left open.
- Skipped #1 (`reviews/699f-check.md`): "A later `shared-windows-*` area group would go to the Ubuntu `shared` job, not `shared-windows`." - small and not promoted; left open.

#### Small review findings (not fixed) (part F)
- `.github/scripts/ship-targets.mjs:337` a broken group command merges green and fails a later, unrelated PR (reviews/699f-high.md #2).
- `.github/scripts/ship-targets.mjs:570` a PR touching many areas can run longer than the whole project did (reviews/699f-high.md #3).
- `.github/scripts/ship-targets.test.mjs:214` no test holds that a failed group command fails the step (reviews/699f-high.md #4).
- `.github/CLAUDE.md:140` the new rule is written as slice history inside one very long paragraph (reviews/699f-high.md #5).
- `.github/scripts/ship-targets.mjs:304` a later `shared-windows-*` area group would go to the Ubuntu `shared` job, not `shared-windows` (reviews/699f-check.md #1).

## Review (part F)

- `D:/ReadTheStupidText-worktrees/reviews/699f-high.md` (high): 1 important, fixed; 4 small, left.
- `D:/ReadTheStupidText-worktrees/reviews/699f-check.md` (check pass): 0 important; 1 small, left.
- No device check applies (CI only). Checks: `test-map.mjs run`, control-chars, line-endings and actionlint exit 0.

#### Not yet verified
- [session] After merge: open a scratch pull request that changes only one Dino store file, read in its checks that the store group and `dino-scanners` ran and nothing else from `DinoReader.Tests`, close it.

**Verification.**
- Parts E and F: `node .github/scripts/test-map.mjs check` and `node .github/scripts/test-map-areas.mjs` exit 0; `node --test .github/scripts/test-map-areas.test.mjs .github/scripts/ship-targets.test.mjs` pass; the E6 numbers are in this file; one pull request that changes only a store file shows in its checks that the store group and the scanners ran and nothing else from `DinoReader.Tests`.
- `node .github/scripts/test-map.mjs check` exits 0; `node --test .github/scripts/test-map-copy.test.mjs .github/scripts/ship-targets.test.mjs` pass; `tools/test-test-targets.ps1` passes.
- Before and after, on a scratch branch: after a passing run, change one file under `docs/store-listings/` and run the checks. Before: the `dotnet test` commands `test-targets.ps1 -Checks` prints and their time. After: `test-map.mjs run` prints every group as "passed earlier, files unchanged" and runs no test.
  Measured 2026-12-21 on this PC (one scratch file `docs/store-listings/dino/zz-scratch.txt`, removed after; `--files` limits the pick to it, because a plain `run --base origin/main` would have picked this branch's own diff and started `dotnet test`, which I stopped): after, `test-map.mjs pick --files <file>` printed `no tests: ... <- docs/store-listings/**`, `test-map.mjs run --files <file>` printed `nothing to run: every changed file has a "no tests" line` (no test started, no time spent) and `tools/test-targets.ps1 -Checks -Files <file>` printed "No build or unit-test project is touched by this change". Before (the script of the commit before part B, `276d732a4~1`): `-Checks` printed the same one line, so the old form already ran nothing for store text only; the old form's gain is elsewhere (the three sources no longer disagree, one program in CI). Not measured: a run "passed earlier, files unchanged" (needs a passing full run first, over 10 minutes; owed to the device/CI stage).
- ~~A pull request that changes only a file with a replace line runs only the named test classes in CI and on the PC.~~ Struck: D3 ended with no replace line (whole-folder scanner tests read all of `DinoReader.App`), so no such pull request exists.
- A pull request that adds a file in a new top-level folder fails `pr-gate` with the file named.

## Review (part D)

- `D:/ClaudeSkills-worktrees/reviews/s699d-medium.md`: 1 important finding, fixed (D3: no replace line).
- `D:/ClaudeSkills-worktrees/reviews/s699d-medium-2.md` (check pass): 1 important finding, left as an owner decision; 4 small.
- `D:/ClaudeSkills-worktrees/reviews/s699d-medium-3.md` (check pass on the `why` rewording): 0 important; 3 small (all already listed above).
- Checks run: `node .github/scripts/test-map.mjs check` exit 0; `node --test .github/scripts/*.test.mjs` 792 pass, 0 fail; `tools/test-test-targets.ps1` passes on pwsh 7.7.1 and on PowerShell 5.1; the control-chars and line-endings guards exit 0.
- Important finding left (decision for the owner; a program change in ClaudeSkills is needed): the two desktop-VM groups join the "unknown file selects every group" fallback (`test-map.mjs:135`), so an unmapped file would select `Invoke-DesktopTest.ps1`, which needs the Hyper-V VM. The fix would be a group marker that opts a group out of the fallback.
- Small, done: the `why` text on the `PlaybackSteps` line was reworded.

Small review findings (not fixed) (part D): 3 lines, moved to docs/plan/small-findings.md.
