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

- [ ] **A1.** Copy the program to `.github/scripts/test-map.mjs` and add `test-map-copy.test.mjs`: it compares the copy with the PC's own (`~/.claude/skills/test-map/`, then `D:\ClaudeSkills\skills\test-map\`) and skips in CI when neither is there.
- [ ] **A2.** `.claude/test-map.json` groups: `dino-tests` (`tests/Dino/DinoReader.Tests`), `shared-tests` (`tests/Shared/Shared.Tests`), `shared-windows-tests`, `scripts-node` (`.github/scripts/*.test.mjs`), `worker-node` (`worker/*.test.mjs`), `tools-node`, `tools-selftests` (the `tools/**/test-*.ps1` files). `tests/Rtst` stays parked (Slice 616) with an explicit "no tests" line that says so.
- [ ] **A3.** Folder lines taken from `$testRules` and `GROUPS`, one per source folder. Where the sources disagree (the examples under *Why*), the line follows what CI runs today and the slice file records each choice.
- [ ] **A4.** "No tests" lines for `**/*.md`, `docs/**`, `docs/store-listings/**` and the other paths that reach no test today. `test-map.mjs check` exits 0 on `main`.

**B. The PC uses the list**
**Touches, part B:** `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `tests/CLAUDE.md`, `CLAUDE.md`
**Waits for:** A

- [ ] **B1.** `tools/test-targets.ps1 -Checks` prints what `test-map.mjs pick` returns; the `$testRules` table (lines 115-129) and the added-suite rule (line 138) are deleted. The device-run mode is unchanged.
- [ ] **B2.** `tests/CLAUDE.md:16-27`, `CLAUDE.md:97-99` and `tools/CLAUDE.md:9`: the per-folder commands become one line, "run `node .github/scripts/test-map.mjs run`; it picks the tests, skips what already passed and writes the record the merge check reads".
- [ ] **B3.** `tools/test-test-targets.ps1` covers the new `-Checks` output.

**C. CI uses the list**
**Touches, part C:** `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `.github/workflows/tests.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/pr-gate.yml`
**Waits for:** A

- [ ] **C1.** `tests.yml`'s `select` job runs `test-map.mjs pick` instead of `ship-targets.mjs --local --tests` (line 100). `testSuites()` and `LINKED_TEST_FILES` leave `ship-targets.mjs`; its release planning stays.
- [ ] **C2.** `dinoreader.yml` and the `scope` job of `tools-selftests.yml` take their run/skip decision from the same `pick` output. Their `paths:` lists stay only as a coarse trigger, and `ship-targets.test.mjs` checks them against the list instead of against `GROUPS`.
- [ ] **C3.** `pr-gate.yml` gets a `test-map check` step: a pull request with a file no line matches fails, naming the file.
- [ ] **C4.** Tests in `ship-targets.test.mjs`: a store-text-only change picks no group; a `content.lock`-only change picks what Slice 697 defines; a `DinoReader.Core` change picks `dino-tests` and `shared-tests`.

**D. First add and replace lines**
**Touches, part D:** `.claude/test-map.json` (new)
**Waits for:** A

- [ ] **D1.** Confirm with `library-docs` how one test class is selected under xunit v3 on Microsoft.Testing.Platform (`--filter-class` is expected, not yet checked) and write the confirmed form into the group commands. No test here carries a category today, so a narrow group names its test classes.
- [ ] **D2.** Add lines (extra end-to-end check on top of the folder's tests) for the reading and playback core: `src/Dino/DinoReader.Core/PlaybackSteps.cs`, `HighlightMarks.cs`, `StorySegmenter.cs`, `SegmentSlicer.cs` add the desktop checks `tools/desktop-vm/checks/dino-open-book.ps1` and `dino-page-turn.ps1`.
- [ ] **D3.** Replace lines (only the tests that cover the file) for files that change whenever something is added:
  - `src/Dino/DinoReader.App/MauiProgram.cs`: `NoSpeechEngineTests`, `PreviewShelfGuardTests`;
  - `src/Dino/DinoReader.Core/StoreCatalog.cs`: the ten `Store*Tests` classes that reference it;
  - `src/Shared/Sirous.Reading.Infrastructure/Reading/SherpaEngineFactory.cs`: `FarsiDropAcceptanceTests`.
  Each line carries its reason. Before a file gets a replace line, read it: one that holds behaviour beyond registration keeps its folder's tests and gets no replace line.

**Verification.**
- `node .github/scripts/test-map.mjs check` exits 0; `node --test .github/scripts/test-map-copy.test.mjs .github/scripts/ship-targets.test.mjs` pass; `tools/test-test-targets.ps1` passes.
- Before and after, on a scratch branch: after a passing run, change one file under `docs/store-listings/` and run the checks. Before: the `dotnet test` commands `test-targets.ps1 -Checks` prints and their time. After: `test-map.mjs run` prints every group as "passed earlier, files unchanged" and runs no test.
- A pull request that changes only `MauiProgram.cs` runs the two named test classes in CI and on the PC, not all of `DinoReader.Tests`; the run times of both are written into this file.
- A pull request that adds a file in a new top-level folder fails `pr-gate` with the file named.
