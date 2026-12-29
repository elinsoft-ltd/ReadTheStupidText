### Slice 743 — A changed Dino file runs only its own tests, and a base class also the tests of its subclasses
**Product:** Shared

*Checked 2026-12-26 (plan cleanup): keep open, nothing built (`origin/main` has no `dino-own-tests.mjs` and no `dino-own` group). ClaudeSkills Slice 592 is built (2026-12-25, PRs #977 and #987), and this repo's `test-map.mjs` is the same file as ClaudeSkills `main`'s. Not a wait: the picker held part A only for a `.claude/test-map.json` clash with draft PR #2621.*

*Checked 2026-12-27 (plan cleanup): keep open, all of A1-A5 and B1-B2 left. `origin/main` still has no `dino-own-tests.mjs` and no `dino-own` group, and `test-map.mjs` is still byte for byte ClaudeSkills `main`'s. PR #2621 merged 2026-12-27, so the clash named on 2026-12-26 is over. No wait holds part A (the picker has 743a behind another slice in the order only); part B waits for part A.*

*Planned 2026-12-25 (owner's ask; no outside waits).*

**Untried:** a test list group whose test classes are worked out from the changed files (not a fixed list), run by GitHub's `test` job and counted by the merge check; this repo's Dino groups all have a fixed command today

**Analytics:** none: build tooling only, nothing a user sees changes

**Touches:** `.github/scripts/test-map-areas.mjs` (over 20 lines), `.github/scripts/test-map-areas.test.mjs` (over 20 lines), `.github/scripts/dino-own-tests.mjs` (new) (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (new) (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/workflows/tests.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines)

## The rule (owner, 2026-12-25)

> "sure, next-slice is using remaining-slices, but it is not its base class. As such if remaining-slices is tested properly, it will work properly where ever it is used. in contrast, a base class can change the behavior of a concrete class. like if a private method that is calling a virtual method. no one even sees it, but it changes everything."

And on files such as startup and service registration: "they are completely irrelevant to the services we are testing."

So, for every file, however many others use it:

1. A changed file runs its own tests: the test classes that test it.
2. Being used by another file is no reason to run that file's tests.
3. Inheritance is a reason: a changed base class also runs the tests of every class that inherits from it, directly or indirectly.

Slice 699 part E applied this to startup and registration files only. Every other Dino file runs its whole area, or everything when no area pattern names it.

## Where it stands

Counted 2026-12-25 with the repo's own `resolveFile` on `.claude/test-map.json`. `DinoReader.Tests` has 410 test classes.

| | |
| --- | --- |
| `.cs` files under `src/Dino` | 679 |
| of these, no area line names it: all 410 classes run | 299 (44%), for example `SettingsPage.cs`, `AboutPage.cs`, `BookSheet.cs` |
| of these, a narrower line names it | 380 |
| Test classes picked for one changed file, median | 141 |
| The least any file picks (for example `MauiProgram.cs`) | 69 |
| Test files that name a type of the file, median / 90% / most | 1 / 7 / 70 |
| Files whose types no test file names | 214, of them 175 in `DinoReader.App` |

A pull request whose files pick more than 5 narrow groups runs the whole project (`MAX_NARROW_GROUPS` in `ship-targets.mjs`). The Dino test step of GitHub's `test` job took 3 min 39 s in run 51846270504; its set-up took about 1 minute more, which this slice does not change.

Own base classes in `src/Dino`: `SettingsSubPage` (7 pages, in `SettingsPage.cs`), `OnboardingSamplePage` (2 pages, in `OnboardingListenPage.cs`), and `ShelfRun`, `SubscriptionAnswer` and `StoryBackupException` with few subclasses. This comes from a text search, so the build confirms it.

## Decisions (by the planning session, not the owner)

- **A file's own tests** are the test classes that name a type the file declares, or read the file by its name. Naming a type only to set up another test counts too: the median is one test file, so a hand-kept list of exceptions is not worth it.
- **Scanner classes stay** (`dino-scanners`, `shared-guards`): they read the source files as text, so a change to a file they read can fail them. Each runs only for files it really reads (item A4).
- **Interfaces:** a changed interface runs the tests of the types that implement it only when it has a method with a body (it can then change them like a base class does). Without one, the compiler is the check.
- **Partial classes:** a type split over several files has the same own tests in each.
- **A file with no test of its own** runs the scanners only. It is never silent: the pick says "no test of its own" and names the file. Writing the missing tests is not part of this slice.
- **Accepted risk, from the owner's rule:** a file whose own tests are too weak can break a file that uses it with no test run on the pull request. The release still runs every Dino test, as today.
- A program works the list out from the source at each run. No per-file lines are kept by hand.

## Work

**A. Dino's own files**

*In progress (claimed).*

**Touches, part A:** `.github/scripts/dino-own-tests.mjs` (new) (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (new) (over 20 lines), `.github/scripts/test-map-areas.mjs` (over 20 lines), `.github/scripts/test-map-areas.test.mjs` (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines)
**Waits for:** none

1. Work item 1 (A1) is a probe; its result is written here before A2 starts.

  **A1 result (GitHub half, 2026-12-29, cloud batch 1; PC run: not done yet).** The probe was group `dino-own` (`github` job `suite` of `dinoreader.yml`, command `node .github/scripts/dino-own-tests.mjs --run {changed}`), with exact lines for `StoreLayout.cs` and then `ResumableDownload.cs`. `ship-targets.mjs` gave CI the same command with `{changed}` = `--base origin/main` (the pull request's own files), so CI and the PC read the same program. No change to `test-map.mjs` (the byte copy) was needed: a `github` group is only a name for a job, and the job works the classes out itself.
  - Push 1 (59321ab, one changed Dino file `StoreLayout.cs`): `dinoreader` run 52432916828, job `test` 162196890206 printed `> dotnet test ... --filter-class PreviewTabletWordsTests ... StoreLayoutTests ... StorePaneRulesTests ... TourLayoutTests` (4 classes, 324 tests passed) and then the scanners; job `suite` passed. `test-map.mjs verify --head 59321ab --base origin/main` did not name `dino-own` among its missing groups: the GitHub pass counts (it named only `scripts-node`, `scripts-node-owner`, `tools-selftests-root-pwsh`: the first failed in release-scripts run 52432916987 because `test-map-areas` still wants class filters for every group, fixed by A3; the others were still running).
  - Push 2 (5acfdaa, a second changed Dino file `ResumableDownload.cs` joined): `dinoreader` run 52433572591 asked again: job `test` 162199176459 printed one `dotnet test` with the classes of both files (`AudioPackStoreBesideTests`, `DownloadCancelTests`, `PreviewTabletWordsTests`, `ResumableDownloadTests`, `ResumeRetryTests`, `StoreDownloadResumeUsageTests` and the three more of `StoreLayout`; 376 tests passed), `suite` passed, and `verify --head 5acfdaa` again left `dino-own` out of the missing groups. So a second changed file made the job run again with more classes, and the pass at push 1 (324 tests) was not used for push 2: `verify` reads the job of the head commit.
  - An earlier pass for fewer classes counts only when the job is skipped on the head: `sameWork` in `test-map.mjs` then asks `feeding(list, group, files changed since that pass)` and any file the group's line or `tests` glob names (every `src/Dino/**` file here) asks again. Not run on GitHub (no skipped-on-head case was made); read from `test-map.mjs` `sameWork`/`feeding`, so it stays under *Not yet verified, part A*.
  - Both probe comments in `StoreLayout.cs` and `ResumableDownload.cs` are reverted; `git diff origin/main...HEAD` lists no file under `src/`.
- [ ] **A1.** A probe: one group `dino-own` in the list whose class filters are worked out from the changed files, for one file (`StoreLayout.cs`). Run it on the PC and in GitHub's `test` job on a draft pull request, then ask `test-map.mjs verify`. Write here whether the merge check counts the GitHub pass, and that it asks again after a second changed file joins (an earlier pass for fewer classes must never count for more). If the list program cannot do this, the change to it belongs in ClaudeSkills (`skills/test-map`), since this repo holds a byte copy: say so here first.
- [ ] **A2.** `dino-own-tests.mjs` prints the test classes for a list of changed files by the rule above: own tests, plus those of all direct and indirect subclasses. It reuses the type reading of `test-map-areas.mjs`. Tests on small made-up sources: a used file does not bring in its user's tests; a base class brings in the tests of a subclass and of a subclass of that; a partial class; an interface with and without a method body; a deleted and a renamed file; a file with no test.
- [ ] **A3.** The lines for `src/Dino/**` run `dino-own` and the scanners instead of the area groups and the whole set, and the `Shared.Tests` classes that name a type of the changed file instead of `shared-dino`. The `test` job runs the classes in one `dotnet test` start, so the limit of 5 groups no longer turns a wide pull request into a full run. The area checks that only served the old groups go; the check that every test class can be picked by something stays.
- [ ] **A4.** The classes of `dino-scanners` are read one by one: a class that reads only some files runs for those files only. Those that read every source file stay on every line.
- [ ] **A5.** Before and after, written here: test classes picked for `SettingsPage.cs`, `StoreLayout.cs`, `ResumableDownload.cs`, `MauiProgram.cs` and for the changed files of the merged pull requests #2556, #2557 and #2546, with the time of the test step in GitHub's job. The list of files with no test of their own goes here too.

**B. The shared code Dino is built from**

**Touches, part B:** `.github/scripts/dino-own-tests.mjs` (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (over 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/workflows/tests.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines)
**Waits for:** A (uses its program and its group)

- [ ] **B1.** The same rule for `src/Shared/**` (427 `.cs` files; the folder lines run all Dino and shared tests today): own tests in `Shared.Tests`, `Shared.Windows.Tests` and `DinoReader.Tests`, and those of subclasses in both `src/Shared` and `src/Dino`. A test covers a shared base class with a Dino subclass.
- [ ] **B2.** Before and after for three shared files, written here as in A5.

**Verification:** `node .github/scripts/test-map.mjs run` and `verify`; `node .github/scripts/test-map-areas.mjs` exits 0. On a pull request that changes one Dino file, GitHub's `test` job log lists only that file's own test classes and the scanners. On one that changes `SettingsSubPage`, it also lists the classes that test its subclasses.

## Out of scope

- ClaudeSkills' own list: Slice 592 there built the same rule (2026-12-25, PRs #977 and #987).
- What the release runs: all tests, as today.
- Device, emulator and Windows VM checks.
