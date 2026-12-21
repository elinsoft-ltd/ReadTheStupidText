### Slice 699 — The tests to run are chosen from one list of folders and files, on the PC and in CI
**Product:** Shared

*Planned.*

*Cleanup check 2026-12-21: keep open, not started. PR #2340 merged 2026-12-21T11:59Z (`gh pr view 2340`), so that start condition is met. Still open: ClaudeSkills Slice 559 is planned and `skills/test-map/` is not on its `origin/main`; Slice 697 is planned, not started. `.github/scripts/test-map.mjs` and `.claude/test-map.json` are not on `origin/main`. The *Why* claims hold: `$testRules` and the added-suite rule are in `tools/test-targets.ps1`, `testSuites()` and `LINKED_TEST_FILES` in `ship-targets.mjs` (lines 312, 298), `tests.yml:100` runs `ship-targets.mjs --local --tests`.*

**Touches:** `.claude/test-map.json` (new), `.github/scripts/test-map.mjs` (new), `.github/scripts/test-map-copy.test.mjs` (new), `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/pr-gate.yml`, `.github/CLAUDE.md`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `tests/CLAUDE.md`, `CLAUDE.md`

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

**A. The list and the program, with every tracked file covered** (in progress, wave 2026-12-21, draft PR)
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
  Small review findings (not fixed) (part A) (`reviews/s699a-high.md`):
  - Skipped #6 (`reviews/s699a-high.md`): "`.claude/test-map.json:22` `tests/Shared/Shared.Windows.Tests/**` picks `shared-windows-tests` only." - small: CI's `sharedtests` group also runs `Shared.Tests` there; `$testRules` agrees with the map; decide in part C.
  - Skipped #7 (`reviews/s699a-high.md`): "`.claude/test-map.json:42-45` `worker-node` is limited to `worker/**`, `site/**` and root config files, but `site-checks.yml` has only `paths-ignore`" - small: narrower than CI on purpose (the point of the slice); a Worker test reading a file outside `worker/` and `site/` would not be picked.
  - #8 (the A3 record resting on a wrong reading of `dinoreader.yml`) is fixed above with findings 1 and 2.

  ## Review (part A)
  - High review: D:/ClaudeSkills-worktrees/reviews/s699a-high.md (5 important, all fixed; 2 small left, listed above).
  - Check pass: D:/ClaudeSkills-worktrees/reviews/s699a-medium.md (0 important).
  - Suite: D:/ClaudeSkills-worktrees/reviews/s699a-suite.md (792 node tests pass, `test-map.mjs check` exit 0).

**B. The PC uses the list** (built, wave 2026-12-21, draft PR; B1 to B3 done, in review)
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
  Small review findings (not fixed) (part B) (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`):
  - Skipped #2 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:130 a file name with a comma is split by pick" - small: only widens the selection; `pick` splits on commas and `test-map.mjs` stays a byte copy.
  - Skipped #3 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-test-targets.ps1:25 the self-test hard-codes the list's commands, and CI does not run it when the list changes" - small, not promoted by the coordinator: the `tools-selftests.yml` trigger edit is part C's file, so it is decided there.
  - Skipped #4 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:131 the pick-failure fallback has no self-test and is narrower than its note says" - small: the self-test half is added with finding 1; a malformed list is a real error and stays one.
  - Skipped #5 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:134 a picked group with no `command` prints an empty line" - small: no such group exists today (the picked commands are now filtered for empties anyway).
  - Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:122 Windows PowerShell 5.1 reads the list and node's JSON without UTF-8" - small: all ASCII today.
  - Skipped #10 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/CLAUDE.md:28 the `-Checks` sentence became a run-on rule" - small: wording only.
  - Skipped #11 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-test-targets.ps1:61 a dropped self-test case: a `content/dino` book file" - small, not promoted by the coordinator: no real change set holds such a path because that folder is git-ignored since Slice 675.
  - Found while running the checks (decided nothing, for part D): `content/dino/**/book.json` matches no line in `.claude/test-map.json` today because the folder is git-ignored, so an edit there picks every group - small.

  ## Review (part B)
  - High review: D:/ClaudeSkills-worktrees/reviews/s699b-high.md (1 important, fixed; the rest small, listed above).
  - Medium check pass over the fix: D:/ClaudeSkills-worktrees/reviews/s699b-medium.md (0 important).
  - Built: B1-B3 on branch feat/s699b-testmap-b (PR 2352). Checks: test-map check, test-test-targets.ps1 on PowerShell 7 and Windows PowerShell 5.1, 792 node tests, parse of the changed scripts, git diff --check, all clean.

**C. CI uses the list**
**Touches, part C:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/pr-gate.yml`
**Waits for:** A

- [ ] **C1.** `tests.yml`'s `select` job runs `test-map.mjs pick` instead of `ship-targets.mjs --local --tests` (line 100). `testSuites()` and `LINKED_TEST_FILES` leave `ship-targets.mjs`; its release planning stays.
- [ ] **C2.** `dinoreader.yml` and the `scope` job of `tools-selftests.yml` take their run/skip decision from the same `pick` output. Their `paths:` lists stay only as a coarse trigger, and `ship-targets.test.mjs` checks them against the list instead of against `GROUPS`.
- [ ] **C3.** `pr-gate.yml` gets a `test-map check` step: a pull request with a file no line matches fails, naming the file.
- [ ] **C4.** Tests in `ship-targets.test.mjs`: a store-text-only change picks no group; a `content.lock`-only change picks what Slice 697 defines; a `DinoReader.Core` change picks `dino-tests` and `shared-tests`.

**D. First add and replace lines** (in progress, wave 2026-12-21, draft PR)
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
- [ ] **D2.** (Built except the `content/dino/**` `none` line, which is not built; see the note below.) Add lines (extra end-to-end check on top of the folder's tests) for the reading and playback core: `src/Dino/DinoReader.Core/PlaybackSteps.cs`, `HighlightMarks.cs`, `StorySegmenter.cs`, `SegmentSlicer.cs` add two groups, `desktop-open-book` and `desktop-page-turn`, whose commands run `tools/desktop-vm/checks/dino-open-book.ps1` and `dino-page-turn.ps1` through `Invoke-DesktopTest.ps1` on the PC. A `none` line for `content/dino/**` (git-ignored; the tracked pin `content.lock` keeps its line).
  Built: groups `desktop-open-book` and `desktop-page-turn` (`pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-open-book|dino-page-turn`) and four add lines, one per file. **Not built: the `none` line for `content/dino/**`.** `test-map.mjs check` fails any line that matches no tracked file (`the line content/dino/** matches no tracked file`, `test-map.mjs:151`), and that folder is git-ignored, so the line and an exit-0 `check` cannot both stand. The program stays a byte copy, so a file there still resolves as unknown and picks every group (the small finding under part B stays open). Decision needed: a program change in ClaudeSkills (a line may be marked `optional`), or leave it. `tools/test-test-targets.ps1` (outside part D's Touches, the brief allowed it) now lists the four new commands in `$allGroups`: its two "every group" cases failed otherwise.
- [x] **D3.** Replace lines (only the tests that cover the file) for files that hold nothing but registration: read each file in `src/Dino/DinoReader.App/Registration/` and any other file named by a test that reads it as text; a file with a test class that names it and no logic gets a replace line to that class (a narrow group per the form D1 confirmed), each with its reason; a file with logic keeps its folder's tests. `MauiProgram.cs`, `StoreCatalog.cs` and `SherpaEngineFactory.cs` get none (see the premise check). If no file qualifies, D3 is done with no replace line and says so here with what was read.
  Result: **no replace line exists.** Read all ten files in `Registration/` and grepped `tests/` for `Registration`: only `PreviewShelfGuardTests` and `StoreFreeFirstTests` name `PreviewRegistration.cs` and `PagesRegistration.cs` (both registration only), but seven whole-folder scanner classes read every `.cs` under `src/Dino/DinoReader.App` (`SearchOption.AllDirectories`), `Registration/` included: `NoSpeechEngineTests`, `SilentButtonGuardTests`, `LifecycleSubscriptionTests`, `AutomationIdAssignmentTests`, `UsagePlaybackTests`, `NewBooksPushTests`, `NoHardCodedUiTextTests` (and `PreviewShelfGuardTests` also scans the whole folder). A registration file is where a forbidden service or an unnamed button would be added, and a replace line would skip those guards (and `FallbackGuardTests`). The owner's rule: a file read by folder-wide guards keeps its folder's tests. The groups `dino-preview-shelf-guard` and `dino-store-free-first` were never merged into `.claude/test-map.json` or `tools/test-test-targets.ps1`.
  - No line for the other eight `Registration/` files either: `MusicRegistration.cs`, `PacksRegistration.cs`, `ReadingRegistration.cs`, `StoreRegistration.cs` hold logic; `PlaylistsRegistration.cs`, `PurchasesRegistration.cs`, `RecordingRegistration.cs`, `ShelfRegistration.cs` are registration only and the same scanners read them.
  - The D1 filter forms (`--filter-class "<full class name>"`, repeatable; zero match exits 8) stay recorded above for a later narrow group.

**Verification.**
- `node .github/scripts/test-map.mjs check` exits 0; `node --test .github/scripts/test-map-copy.test.mjs .github/scripts/ship-targets.test.mjs` pass; `tools/test-test-targets.ps1` passes.
- Before and after, on a scratch branch: after a passing run, change one file under `docs/store-listings/` and run the checks. Before: the `dotnet test` commands `test-targets.ps1 -Checks` prints and their time. After: `test-map.mjs run` prints every group as "passed earlier, files unchanged" and runs no test.
- ~~A pull request that changes only a file with a replace line runs only the named test classes in CI and on the PC.~~ Struck: D3 ended with no replace line (whole-folder scanner tests read all of `DinoReader.App`), so no such pull request exists.
- A pull request that adds a file in a new top-level folder fails `pr-gate` with the file named.

## Review (part D)

- `D:/ClaudeSkills-worktrees/reviews/s699d-medium.md`: 1 important finding, fixed (D3: no replace line).
- `D:/ClaudeSkills-worktrees/reviews/s699d-medium-2.md` (check pass): 1 important finding, left as an owner decision; 4 small.
- `D:/ClaudeSkills-worktrees/reviews/s699d-medium-3.md` (check pass on the `why` rewording): 0 important; 3 small (all already listed above).
- Checks run: `node .github/scripts/test-map.mjs check` exit 0; `node --test .github/scripts/*.test.mjs` 792 pass, 0 fail; `tools/test-test-targets.ps1` passes on pwsh 7.7.1 and on PowerShell 5.1; the control-chars and line-endings guards exit 0.
- Important finding left (decision for the owner; a program change in ClaudeSkills is needed): the two desktop-VM groups join the "unknown file selects every group" fallback (`test-map.mjs:135`), so an unmapped file would select `Invoke-DesktopTest.ps1`, which needs the Hyper-V VM. The fix would be a group marker that opts a group out of the fallback.
- Small, done: the `why` text on the `PlaybackSteps` line was reworded.

Small review findings (not fixed) (part D) (`D:/ClaudeSkills-worktrees/reviews/s699d-medium.md`):
- Small finding 1: The `content/dino/**` gap: no `none` line can exist (`check` fails a line that matches no tracked file), so an edit there still picks every group (see D2).
- Small finding 2: `tools/test-test-targets.ps1:33` no self-test asserts the four new add lines.
- Small finding 3: `DinoReader.Tests` does not reference `DinoReader.App`, so no test compiles the registration files; a typo in an `AddTransient` line passes the text-reading tests. Whether the App builds are chosen outside test groups (`test-targets.ps1 -Checks` prints the Dino builds) is not confirmed here.
