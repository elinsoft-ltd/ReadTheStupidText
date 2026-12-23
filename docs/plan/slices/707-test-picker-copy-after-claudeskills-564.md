### Slice 707 — The test picker here follows ClaudeSkills Slices 567, 560 and 564: GitHub's passes count, one test run at a time, junk files select nothing, every run is logged
**Product:** Shared

*In progress: part C merged as PR #2403 (2e62d100d) with its self-test follow-up PR #2406 (caeb4e810); part A built 2026-12-23, part A not merged (PR #2407); part B not built. Planned new 2026-12-22, owner ask after night 2026-12-21-2247; amended the same day after a read of the open slices; no outside waits.*

**Untried:** none

**Touches:** `.github/scripts/test-map.mjs`, `.claude/test-map.json`, `tests/CLAUDE.md`, `docs/plan/unverified.md`, `docs/plan/slices/700-night-2026-12-20-1341-follow-ups.md`

**Migrations:** none

**Starts after:** part C: none. Part A: ClaudeSkills Slice 567 parts A and B and Slice 560 part A (changed 2026-12-22, owner ask: part A does not wait for Slice 564). Part B: ClaudeSkills Slice 564 parts A, B, C, D and G (A to C and G change the program this repo copies; G, added 2026-12-22, keeps a branch's test passes when `main` is merged into it; D adds the refusal of a whole test project typed by hand). Slices 703 (parts A2, A3), 704 (D2) and 705 (A2, B2) edit `.claude/test-map.json` too: whichever merges later rebases and runs `test-map.mjs check` again.

**Why.** `.github/scripts/test-map.mjs` is a byte copy of the owner's `skills/test-map/test-map.mjs` (the same git blob, 93772394, on both repos' `origin/main`, read 2026-12-22), and `.github/scripts/test-map-copy.test.mjs:13-20` fails on this PC whenever the two differ. ClaudeSkills Slice 564 changes the program, from the owner's answers of 2026-12-22 after the night 2026-12-21-2247 (read that morning; run counts are from a text search of the session transcripts and are approximate):

- The picker was started 5 to 12 times per slice here (498: 12, 699e and 699f: 8 each), and the record keeps only the last result per group, so nobody could say how many test cases a slice ran.
- A file no list line matches selects every group. This repo's list already has hand-written lines for that (`**/*.md` is `none`, `.claude/test-map.json:42`; `s3.log` is `none`, `:157`).
- Agents typed a whole test project by hand (`dotnet test`) about 15 times in the two 664d sessions. ClaudeSkills Slice 564 part D refuses that in a repo with the list; three written instructions here still tell an agent to do it (item B5).
- Two slices here tested on the PC at the same time, because this repo has the program but not the lock file ClaudeSkills has, and GitHub's passes were not accepted (night 2026-12-21-2247; ClaudeSkills Slices 560 and 567).

**Decisions.** The owner's answers are quoted in ClaudeSkills Slice 564 (`docs/plan/slices/564-test-runs-junk-files-hand-typed-tests-run-log.md` there).

- Markdown and `.txt` files carry no behaviour here, so the list does not set `textNeedsTests`; the owner: "For normal projects, .md and .text files as well".
- A list line that names a file, a file-name pattern or a file type still wins over the new file-type rule (ClaudeSkills Slice 564 decision 6), so `.claude/skills/*/SKILL.md` (`.claude/test-map.json:188`) keeps running a test. Put to the owner 2026-12-22 with that case; owner: "yes to both".
- That line runs the whole `tools-node` group for a skill-file edit, when the test that reads those files is `tests/skill-size.test.mjs` (a size cap per skill). Narrow it to that test; put to the owner 2026-12-22 in the same message; owner: "yes to both".

**A. The copy that counts GitHub's passes and tests one run at a time**
**Touches, part A:** `.github/scripts/test-map.mjs`, `tests/CLAUDE.md`
**Waits for:** none

- [x] **A1.** Copy the program from ClaudeSkills when its Slice 567 parts A and B and Slice 560 part A have merged (earlier for one of them if the copy test is red). `test-map-copy.test.mjs` passes. No group names a GitHub job yet (Slice 705 part B adds those), so the tests picked stay the same.
  - Copied 2026-12-23 with `cp` from the installed program, the same git blob (0da246cd) as ClaudeSkills `origin/main`; 567a, 567b and 560a are merged there. That blob also holds what merged with them: Slice 564 part A (the run log) and Slice 559 part H, so B1 still has parts B, C and G to copy. The copy test fails against the old program (1 fail) and passes against the new one. `pick --files` gave the same answer before and after for 13 files (runner, workflow, app, Markdown, log, icon, skill and picture cases); no group in the list names a `job`.
- [x] **A2.** Shown here with real runs: two `run`s in two worktrees of this repo do not overlap and the second prints its place in the line; a `run` stopped after its first group and started again prints "passed earlier" for it.
  - Two worktrees, `run --group scripts-node` in each, 2026-12-23 (lines stamped with the clock). First (`s707a`): started 03:46:52, `scripts-node: passed in 19254 ms` at 03:47:15. Second (temporary `s707a-a2`): started 03:46:55, at 03:47:02 printed `waiting for the host test lock: held by pid 8448 (D:\ReadTheStupidText-worktrees\s707a, group scripts-node) for 7 s; you are number 1 in line. It starts by itself: do not stop it or start it again.`, then `passed in 23042 ms` at 03:47:41, so it began about 03:47:18, after the first ended.
  - Stopped and started again: `run --files worker/appconfig.test.mjs,.github/scripts/test-map.mjs` (groups `scripts-node`, `worker-node`) was stopped (`taskkill /T`) after `scripts-node: passed`; the same command again printed `scripts-node: passed earlier, files unchanged`, ran `worker-node` (passed), exit 0, `1 group(s) run, 1 skipped`. The lock the stopped run left did not hold up the second.
- [x] **A3.** `tests/CLAUDE.md`: one line that a run may wait in line for another slice's tests and is never stopped and started again for that.

**B. The copy that follows ClaudeSkills Slice 564**
**Touches, part B:** `.github/scripts/test-map.mjs`, `.claude/test-map.json`, `tests/CLAUDE.md`, `docs/plan/unverified.md`, `docs/plan/slices/700-night-2026-12-20-1341-follow-ups.md`
**Waits for:** A

- [ ] **B1.** Copy the program from ClaudeSkills after its Slice 564 parts A, B, C and G have merged (one copy when all four are in, or one per part if a part merges alone and the copy test is red). `test-map-copy.test.mjs` passes.
- [ ] **B2.** Read every list line that names a picture, a video, a log or a text file and keep each one a test really reads (`.claude/skills/*/SKILL.md`, `site/dino/icon.png`, `docs/store-listings/screenshots/dino/play-feature-graphic.png`, `tools/dino/icon/old-icon-hashes.txt` and the like). Remove the lines the rule now covers (`**/*.md`, `s3.log`) only when `test-map.mjs check` and `pick` give the same answer without them; write here which lines went.
  - Added early (2026-12-23, ahead of B1): six `.claude/test-map.json` lines name the `.txt` files a test reads (the three C# guard baselines, `SpeakerFirstBaseline.txt`, `icon/expected-sizes.txt`, the emulator and phone fixtures), with the groups they had. ClaudeSkills Slice 564 part B makes an unnamed `.txt` file select nothing and the merge gate runs that program against this list, so the lines must be on `main` first. B2 stays open.
  - Added early too (2026-12-23): 15 file-name and file-type lines for the pictures, sounds and fonts a test, the app build or a deploy check reads (Alexa icons, Sonos pictures and clips, site `.webp` shots, the source icon, the Dino app's icons, fonts, pictures and animal sounds, the in-app product review screenshot, the promo caption fonts), each with the groups it had. `bee.m4a` and the app icons select their tests again under the new program. Checked over every tracked file of each line: same groups before and after with today's program and the new one; `check` exits 0 with both.
  - Left unnamed on purpose (they select nothing under the new program; no test or build step found that reads them): the site videos, `tools/dino/icon/dino-mask.svg`, `tools/dino/promo/store/assets/` `bgm` and `images/book-cover.jpg`, and the RTST art (RTST is dropped). `DinoIconFilesTests` also scans every picture under `docs`, `src`, `site`, `tools` and `alexa` for the old icon; a picture that did not run `dino-tests` before still does not. B2 stays open for reading the older lines.
- [ ] **B3.** The `.claude/skills/*/SKILL.md` line runs a new group that holds only `tests/skill-size.test.mjs`, not `tools-node`. First read which tests of `tools-node` read a skill's `SKILL.md` (a search of the test sources, written here); any other one found joins the new group. The `test_map` drift test and `check` stay green.
- [ ] **B4.** `tests/CLAUDE.md`: one line each for the run log (`<worktrees>/reviews/<worktree>-tests.log.jsonl`), the file types that select nothing, "a second start waits for the running one", and "a whole test project is run by its group name, `node .github/scripts/test-map.mjs run --group <name>`, never typed".
- [ ] **B5.** The three written instructions that type a whole test project are reworded to name the group and `run --group`: the `[cloud]` check of `docs/plan/unverified.md` (line 315 on 2026-12-22: "runs `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`"), the baseline runs in `tests/CLAUDE.md`, and Slice 700 item 11. No check is dropped: each still runs the same tests.
- [ ] **B6.** Measured and written here, before and after the copy: `test-map.mjs pick --files` for (a) one stray `tmp.log` beside one changed `Store*.cs` file, (b) `site/dino/icon.png`, (c) one new `.png` under `docs/store-listings/screenshots/` that no line names, (d) one `.claude/skills/<name>/SKILL.md`. Expected after: (a) only the store file's groups, (b) the same groups as before, (c) no group, (d) only the skill-size group.

**C. Test runner, workflow and startup files run only their own tests**
**Touches, part C:** `.claude/test-map.json`, `.github/scripts/test-map-areas.test.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/test-map-selftests.test.mjs`
**Waits for:** none

Owner, 2026-12-22: "changing a test runner, is as changing start file or main. My rule clearly was that changing these files should only cause unit tests of them to run". The rule is from 2026-12-21 (Slice 699 part E), and there it reached only `MauiProgram.cs` and `Registration/*.cs`. ClaudeSkills got the same fix in its Slice 559 part H.

- [x] **C1.** `.github/scripts/ship-targets.mjs`, `.github/workflows/tests.yml` and every other workflow and CI script line that names `dino-tests`, `shared-tests` or `shared-windows-tests` runs `scripts-node` only, plus a small group holding just the tests that read that file by name where such tests exist. `.github/workflows/tools-selftests.yml` and `tools/test-targets.ps1` run their own self-tests, not all 18 self-test groups.
  - Found by a search of the test sources (2026-12-23). `ship-targets.mjs`, `tests.yml` and the other workflow and CI script lines are named only by node tests of `scripts-node` (`ship-targets.test.mjs`, `test-map-selftests.test.mjs`, `check-called-workflow-permissions.test.mjs`); one C# test reads them without naming them: `NoBundledBooksTests.No_CI_workflow_or_store_build_script_sets_DinoTestBooks` walks every file under `.github/` except `scripts/` and `CLAUDE.md` (cloud review finding 1, 2026-12-23). New group `dino-no-test-books` (just that class, 5 test cases) is on every workflow line that used to pick `dino-tests` (`store-submit`, `dinoreader-android`, `dinoreader-ios`, `dinoreader-windows`, `tests`, `dinoreader`, `release-shared`, `release-dino`), so a workflow edit starts the `dinotests` job through that small group (never the whole project), as before. Not covered, needs `dinoreader.yml` `pull_request.paths` (outside this part's files): `packs.yml`, `tools-selftests.yml`, the other workflows, `.github/actions/**`, `.github/licenses/**`, `actionlint.yaml`, `dependabot.yml` never started that job (before or after); the guard test runs only when something else starts the job. Everything else in the finding is as before: they run `scripts-node` only.
  - New group `shared-sherpa-pins` holds `SherpaVersionPinTests` (it runs `check-sherpa-pins.mjs` by name; 3 test cases). That file's line runs it plus `scripts-node`.
  - New group `shared-packs-workflow` holds `NorwegianVoicesTests`, `NordicLanguageTests` and `PiperTokensTests` (they read `packs.yml` by name; 52 test cases). That file's line runs it plus `scripts-node`.
  - `tools-selftests.yml` is read by `tools/run-selftests-ci-form.ps1`, whose self-test `tools/test-run-selftests-ci-form.ps1` is in the root self-test groups; `tools/test-targets.ps1` has its self-test `tools/test-test-targets.ps1` in the same groups. Both lines run `tools-selftests-root-powershell` and `tools-selftests-root-pwsh` (the workflow also `scripts-node`).
  - Two tests outside this part's Touches held the old rule and were changed on the owner's word ("fix it", 2026-12-23): `test-map-selftests.test.mjs` (a line that picks one self-test group had to pick all 18; the two lines above are now excepted and a new test holds them to the root groups) and `ship-targets.test.mjs` (the pin checker case now expects the `shared` job only, not `sharedwindows`).
- [x] **C2.** `src/Dino/DinoReader.App/App.xaml.cs` is read for behaviour first: what is wiring follows the `MauiProgram.cs` line; if it holds behaviour, the tests of that behaviour are named one by one.
  - Read 2026-12-23 (674 lines, class `DinoApp`). It is lifecycle wiring: `CreateWindow` attaches window events to services (`SonosLinkRouter`, `NewBooksPushRouter`, `StoreClient`, `RateReminderHost`, `CrashReporter`, `PackResumeWatcher`, usage flush), and the root page, first-run and update-page methods call classes that have their own tests. No test names `DinoApp`; the only test mention of `App.xaml` is `LocalizedUiTests` leaving it out of a scan. So it follows the `MauiProgram.cs` line: only `dino-wiring`, `dino-scanners`, `shared-guards`.
- [x] **C3.** A test fails when a line for a file under `.github/` names a whole test project.
  - `test-map-areas.test.mjs`: "the real list: no line for a file under .github/ names a whole test project" (the catch-all `.github/**` is skipped; it runs `scripts-node`).
- [x] **C4.** Measured with `pick --files`, before (2026-12-22): `tools/test-targets.ps1` 19 groups, `tools-selftests.yml` 19, `ship-targets.mjs` 4, `tests.yml` 4, `App.xaml.cs` 3. After: written here.
  - Before, measured again 2026-12-23 on this branch: `tools/test-targets.ps1` 19 (`tools-node` and the 18 self-test groups), `tools-selftests.yml` 19 (`scripts-node` and the 18), `ship-targets.mjs` 4 and `tests.yml` 4 (`dino-tests`, `shared-tests`, `shared-windows-tests`, `scripts-node`), `App.xaml.cs` 3 (`dino-tests`, `shared-dino`, `shared-windows-tests`).
  - After: `tools/test-targets.ps1` 2 (`tools-selftests-root-powershell`, `tools-selftests-root-pwsh`), `tools-selftests.yml` 3 (those two and `scripts-node`), `ship-targets.mjs` 1 and `tests.yml` 1 (`scripts-node`), `App.xaml.cs` 3 (`dino-wiring`, `dino-scanners`, `shared-guards`).

**Verification.**

- `node .github/scripts/test-map.mjs run --group scripts-node` passes on this PC with `test-map-copy.test.mjs` in it.
- `node .github/scripts/test-map.mjs check` exits 0.
- Item A2's two real runs.
- Item B6's four before and after results.
- One real `test-map.mjs run` in a slice worktree writes a line to the run log with test-case counts for a `dotnet test` group and a `node --test` group.

#### Part C: built (update-docs, 2026-12-23)

**Built.** Test runner, workflow and startup files now run only their own tests (commits 7f9da23, 8255dee, 93f0316, 011ea30). `.claude/test-map.json` lines for `ship-targets.mjs`, the workflows and `tools/test-targets.ps1` no longer name `dino-tests`, `shared-tests` or `shared-windows-tests`. Three new groups: `shared-sherpa-pins` (3 cases), `shared-packs-workflow` (52 cases) and `dino-no-test-books` (5 cases). `App.xaml.cs` follows the `MauiProgram.cs` line. A new test in `test-map-areas.test.mjs` fails when a `.github/` line names a whole test project.

**Changed.** `.claude/test-map.json`, `.github/scripts/test-map-areas.test.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/test-map-selftests.test.mjs` (the last two outside Touches, on the owner's word "fix it", 2026-12-23). Items C1 to C4 are ticked above with their evidence; the measured before and after for C4 is in item C4.

**Review notes.**
- Review 1 (high, at 93f0316): 1 important finding. Workflow files no longer ran `NoBundledBooksTests`. Fixed in 011ea30 with the group `dino-no-test-books` on every workflow line that used to pick `dino-tests` (written under C1).
- Review 2 (medium, at 011ea30): 0 findings.
- Known, not fixed: (a) `.github/scripts/test-map-areas.test.mjs` around line 183, `whole()` matches only commands ending in `.csproj`, so a whole-project command with extra flags is not flagged. (b) The first C1 evidence about `NoBundledBooksTests` was wrong; the fix in 011ea30 corrects it.
- Known, unchanged from `main`: files under `.github/` outside `dinoreader.yml`'s `pull_request.paths` do not start the dino job on a pull request.
- Checks at 011ea30: `test-map.mjs run` on the PC passed (`scripts-node`, 812 cases). The Windows PowerShell self-test group `tools-selftests-root-powershell` was not run.

**Follow-up fix (2026-12-23).** `tools/test-test-targets.ps1` (outside part C's Touches) kept a hand-written list of "every test group" without `shared-sherpa-pins`, `shared-packs-workflow` and `dino-no-test-books`; the three are added to its expected list (the picker was right: an unknown or unreadable change runs every group, and the check is as strict as before). `test-map.mjs run --group tools-selftests-root-powershell` then passed on the PC.
- Known, not fixed (follow-up review): (a) `.claude/test-map.json` around line 195, a change to the test list alone does not run this self-test; (b) `tools/test-test-targets.ps1` around line 137, the failing-pick check cannot see extra groups; (c) the list comment at line 46 of that file sits above the wrong variable.

#### For CLAUDE.md (lifted 2026-12-23)

- `tests/CLAUDE.md`: a change to a test runner, a workflow or `tools/test-targets.ps1` runs only the tests that read that file (`scripts-node` plus a small group such as `shared-sherpa-pins`, `shared-packs-workflow`, `dino-no-test-books`), never a whole test project; `.github/` list lines naming a whole project fail `test-map-areas.test.mjs`. (Slice 707: docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md)

#### For README.md (part C)

- none

#### Not yet verified (part C)

- [cloud] A pull request that edits a workflow file starts the `dinotests` job and runs `dino-no-test-books` there; not seen on GitHub.

#### Part A: built (update-docs, 2026-12-23)

**Built.** `.github/scripts/test-map.mjs` is a byte copy of the ClaudeSkills `test-map.mjs` (blob 0da246cd), and `tests/CLAUDE.md` has one new line about waiting in line. Items A1 to A3 are ticked above with their evidence.

**Changed.** The copy also brought ClaudeSkills' run log and its test-runner-files rule, so part B's item B1 still needs the remaining ClaudeSkills Slice 564 parts B, C and G.

**Review notes.**

## Review: D:\ReadTheStupidText-worktrees\reviews\s707a-high.md (1 important, 7 small)

No second review: no code changed after it.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s707a-high.md findings 8/8 "A run that waited in line does not check again whether the group already passed, so it can repeat it."
- Skipped #1 (`reviews/s707a-high.md`): "A leftover lock or ticket whose pid now belongs to a protected process" - the fix cannot live in this copy (item A1: the program is copied from ClaudeSkills, and test-map-copy.test.mjs requires equality); the same code is on ClaudeSkills main as a documented limit (lockIsLive). Planned as ClaudeSkills Slice 560 part C.

#### Small review findings (not fixed) (part A)

- .github/scripts/test-map.mjs:1002 After a group times out the lock is released, but on Windows only the `cmd.exe` shell was killed, so `dotnet test` can keep running beside the next run. (reviews/s707a-high.md #2)
- .github/scripts/test-map.mjs:993 A run that waited in line does not check again whether the group already passed, so it can repeat it. (reviews/s707a-high.md #3)
- .github/scripts/test-map.mjs:925 A record that cannot be read at the moment of a save is treated as empty, so earlier passes can be erased. (reviews/s707a-high.md #4)
- .github/scripts/test-map.mjs:814 Each waiting run lists the whole temp folder every 500 ms to find the tickets. (reviews/s707a-high.md #5)
- .github/scripts/test-map.mjs:911 `runGroups` is about 50 lines; the root CLAUDE.md says a method is 3-30 lines. (reviews/s707a-high.md #6)
- .github/scripts/test-map.mjs:784 Taking over this process's own left-over lock keeps the old `what` and `started`, so waiters are told the wrong group and hold time. (reviews/s707a-high.md #7)
- tests/CLAUDE.md:21 The new line says never to stop a waiting run, but not to start it in the background; a foreground tool call is stopped at its time limit (fixable in this repo). (reviews/s707a-high.md #8)

#### Planned in ClaudeSkills (part A; nothing waits on the user)

- The fix is ClaudeSkills Slice 560 part C (planned 2026-12-23, not built); part B here copies it with the program. The bug: after a killed run or power cut, if the dead run's pid is reused by a protected process, every later `test-map.mjs run` waits forever. Until it is fixed, delete `%TEMP%\run-suite.lock` and `%TEMP%\run-suite.lock.wait-*` by hand.
- Proposed rule (untested): when the pid answers EPERM and its start time is unknown, the entry is stale only if its process image is readable and is not node.
- A session in ReadTheStupidText could not make the fix: the wave gate refused the ClaudeSkills claim against this repo's wave ledger (the reading of the agent that tried). That gate problem is ClaudeSkills Slice 563 item 24.

#### For CLAUDE.md (part A)

- none beyond the line already added to `tests/CLAUDE.md`

#### For README.md (part A)

- none

#### Not yet verified (part A)

- [session] The run-log line for a `dotnet test` group: no `dotnet` group ran in part A; it fits part B.
