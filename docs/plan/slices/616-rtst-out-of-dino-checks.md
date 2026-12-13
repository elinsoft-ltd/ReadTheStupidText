### Slice 616 — RTST leaves the solution, the local check picker and the shared tests, so Dino work never builds or tests it
**Product:** Shared
**Kind:** tooling

*Plan-cleanup check 2026-12-11: keep planned, nothing built. Read from `origin/main`: `Shared.Tests.csproj` lines 25-28 still link the two RTST fakes and `UiCulture.cs`; `ReadTheStupidText.slnx` still holds the four RTST projects; `tools/test-targets.ps1` still names `rtst-android` (7 hits); no `ReadTheStupidText.Rtst.slnx` exists. Start condition Slice 615 is still planned with draft PR #1893 open (not merged). The `ReadTheStupidText.slnx` name lookups in `build-cache.ps1` and `Books.cs` are as item 6 says. Owner's words, 2026-12-11T20:25: "RTST is irrelevant and has no users. I dont care about it".*

*Plan-cleanup check 2026-12-12: keep open, ready to start, nothing built. The start condition is met: Slice 615 PR #1893 merged 2026-12-11T21:27Z (`gh pr view 1893`). On `origin/main` (13742c9da) `Shared.Tests.csproj` still links `TestFakes.cs`, `TranslationFakes.cs` (lines 25-26) and `UiCulture.cs` (line 28) from RTST folders; `ReadTheStupidText.slnx` still lists the RTST app, tray, phone app and tests; `tools/test-targets.ps1` has 7 `rtst-android` hits; no `ReadTheStupidText.Rtst.slnx`. Line numbers in items 3 and 6 may have shifted with 615 (it rewrote these files): re-read before editing. No wait or outside event in the slice.*

*Planned 2026-12-11 (owner, 2026-12-11: "RTST is irrelevant and has no users. I dont care about it").*

**Starts after:** Slice 615 (it rewrites `Shared.Tests.csproj`, `ReadTheStupidText.slnx` and `tests/CLAUDE.md`; draft PR #1893 was open when this was planned).

**Touches:** `ReadTheStupidText.slnx`, `ReadTheStupidText.Rtst.slnx` (new), `tests/Shared/Shared.Tests/**`, `tests/Rtst/ReadTheStupidText.Tests/**`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `tests/CLAUDE.md`, `tools/CLAUDE.md`

**Why.** RTST is in maintenance mode (root `CLAUDE.md`, Slice 507): Dino and shared work never builds, tests, reviews or fixes it. CI already follows that: the `rtst` job of `tests.yml` and every RTST build and release workflow is hand-run only. Four places still pull RTST into Dino work (read from `origin/main` on 2026-12-11):

- `tools/test-targets.ps1 -Checks`, the picker `run-checks` follows on the PC, still prints RTST lines. Its self-test asserts that a `Mobile.Shared` change names the RTST Android build and `ReadTheStupidText.Tests` (`tools/test-test-targets.ps1`, "Mobile.Shared always names both Android apps and both test projects"), and its device list still holds `rtst-android` and `rtst-windows`.
- `Shared.Tests.csproj` compiles three files that live in RTST folders: `tests/Rtst/ReadTheStupidText.Tests/TestFakes.cs`, `TranslationFakes.cs` and `src/Rtst/ReadTheStupidText.Mobile/UiCulture.cs` (Dino has its own `src/Dino/DinoReader.App/UiCulture.cs`). An RTST file can so break the shared tests.
- `ReadTheStupidText.slnx` holds the RTST app, tray, phone app and `ReadTheStupidText.Tests`, so a whole-solution build or a Visual Studio load builds them.
- Nobody has counted how many `Shared.Tests` tests cover code that only RTST reaches. Slice 615 moves that project to Linux; tests of RTST-only code are run for nothing on every shared change.

**Decisions.**
1. **RTST code stays in the repo and keeps building by hand** (root `CLAUDE.md`: "The RTST code stays in the repo as it is"). Nothing under `src/Rtst/` is deleted or edited. Decided by the planning session from that rule.
2. **Decided by the planning session, not the owner:** the RTST projects move to their own solution file `ReadTheStupidText.Rtst.slnx`; `ReadTheStupidText.slnx` keeps the shared and Dino projects only.
3. **Decided by the planning session, not the owner:** the two fake files move into `tests/Shared/Shared.Tests/` and `ReadTheStupidText.Tests` links them from there (the link turns round, so shared tests own their files). The `UiCulture.cs` link points at Dino's copy if the tests pass against it; if they do not, the two tests in `FallbackPartCTests.cs` that use it move to `ReadTheStupidText.Tests`.
4. **Decided by the planning session, not the owner:** a `Shared.Tests` test whose subject no Dino project references moves to `ReadTheStupidText.Tests` (parked with RTST). A test of code Dino reaches on any platform stays.
5. **Left alone on purpose:** the RTST workflows (already hand-run), `release-rtst.yml`'s target logic in `ship-targets.mjs`, the `InternalsVisibleTo` lines for RTST in the shared projects, the `rtst-*` VM checks and `.maestro/rtst/` flows (already refused by `tools/rtst-maintenance.ps1`, Slice 510), and the `RTST_*` environment variable names.

**Work.**
- [x] 1. **Count first.** List every test class in `tests/Shared/Shared.Tests` with the production type it covers, and mark each "Dino reaches it" or "RTST only" by reading the project references of `src/Dino/DinoReader.App`, `DinoReader.Core` and what they pull in. Record the table and the two totals (classes and tests) in this file before moving anything.
- [x] 2. **Move the RTST-only tests** from item 1 to `tests/Rtst/ReadTheStupidText.Tests`. Lower `FallbackGuardBaseline.txt` only if a count changes. Record how many tests left `Shared.Tests`.
- [x] 3. **Turn the fake-file links round.** `TestFakes.cs` and `TranslationFakes.cs` move to `tests/Shared/Shared.Tests/`; `ReadTheStupidText.Tests.csproj` links them. Update `LINKED_TEST_FILES` in `ship-targets.mjs` and line 112 of `tools/test-targets.ps1`, with their tests. Read `.github/CLAUDE.md` first: an edit to `ship-targets.mjs` is in the `tests.yml` paths.
- [x] 4. **`UiCulture.cs` link** per Decision 3.
- [x] 5. **The check picker stops naming RTST.** `tools/test-targets.ps1`: no `rtst-android` or `rtst-windows` build or device run and no `ReadTheStupidText.Tests` line for any shared or Dino path; a change under `src/Rtst/` or `tests/Rtst/` prints nothing to run, with one line saying RTST is parked. `tools/test-test-targets.ps1` asserts the new output for a `Mobile.Shared`, a `Domain`, a `DinoReader.Core` and an RTST-only file.
- [x] 6. **Two solution files.** `ReadTheStupidText.Rtst.slnx` (new) holds the RTST app, tray, phone app and `ReadTheStupidText.Tests` plus the shared projects they reference; `ReadTheStupidText.slnx` drops those four. Check that `tools/emulator/build-cache.ps1` and `tools/dino/DinoReader.BookBuilder/Books.cs` (both look for `ReadTheStupidText.slnx` by name) still find it.
- [x] 7. **Before and after numbers** in this file: for a `Mobile.Shared` change and a `Domain` change, the lines `test-targets.ps1 -Checks` printed before and after, and the seconds of the dropped builds and tests (one timed run of each dropped command before the change). `Shared.Tests` count before and after item 2.
- [x] 8. **Rules.** `tests/CLAUDE.md`: the fakes live in `Shared.Tests`; a test of RTST-only code goes in `ReadTheStupidText.Tests`. `tools/CLAUDE.md` line on `test-targets.ps1 -Checks` ("Mobile.Shared names both Android apps") says Dino only. Line to lift into the root `CLAUDE.md` in the index pass: the second solution file, under *Stack & conventions*.

**Verification.**
- `tools/test-test-targets.ps1` passes in `pwsh` and `powershell`; `node --test .github/scripts/ship-targets.test.mjs` passes.
- `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` pass; the `Shared.Tests` count equals the count before minus the tests item 2 moved.
- `git grep -n "Rtst" -- tests/Shared/Shared.Tests/Shared.Tests.csproj ReadTheStupidText.slnx` prints no path into an RTST folder.
- `dotnet build ReadTheStupidText.slnx` builds no project under `src/Rtst/` (read the build output's project list).
- `tools-selftests.yml` and `tests.yml` are green on this PR.
- RTST itself is not built or tested by this slice (maintenance mode); a break there is accepted.

**Out of scope.** Deleting RTST code or its workflows; RTST store listings; renaming `RTST_*` variables or the repo.

*Built 2026-12-12: merged as PR #1952 (a156feb24, 2026-12-12T17:29Z, [skip ci] batch merge; not live until a later merge without the marker). Index pass done 2026-12-12: root `CLAUDE.md`, `README.md`, `src/Rtst/ReadTheStupidText.App/CLAUDE.md` and `tools/emulator/README.md` updated. `tools-selftests.yml` and `tests.yml` on the PR not yet read.*

**Built (implement-slice, 2026-12-12).**
- Item 1 table (read from the types each test file names, checked against the Dino project references: Domain, Application, Mobile.Shared with Infrastructure and Documents, DinoReader.Core): all 111 test files in `Shared.Tests` test types in `src/Shared/*`, which Dino reaches. The one RTST-only subject was RTST's own `UiCulture` (`src/Rtst/.../UiCulture.cs`, linked into the csproj), used by 2 tests in `FallbackPartCTests.cs`. Totals before: 1887 tests; RTST-only: 1 class (a partial of `FallbackPartCTests`), 2 tests; Dino-reachable: 1885 tests.
- Item 2: the 2 tests moved to `tests/Rtst/ReadTheStupidText.Tests/UiCultureFallbackTests.cs`. `Shared.Tests` 1887 -> 1885 (0 failed). `FallbackGuardBaseline.txt` unchanged (no `src/` catch changed). RTST tests 630 -> 632 (+2; 2 skipped as before).
- Item 3: `TestFakes.cs` and `TranslationFakes.cs` now live in `tests/Shared/Shared.Tests/`; `ReadTheStupidText.Tests.csproj` links them. `LINKED_TEST_FILES` and the `test-targets.ps1` rule updated with tests.
- Item 4 (Decision 3 fallback): Dino's `UiCulture.cs` (`src/Dino/DinoReader.App/UiCulture.cs`) is MAUI-bound and has a different API, so it cannot be linked into plain `net11.0` `Shared.Tests`; the two tests moved instead and `Shared.Tests.csproj` links nothing from an RTST folder.
- Item 5: the picker names only `dino-android`, `dino-windows` and Dino/shared test projects; an RTST-only change prints one "parked" line.
- Item 6: `ReadTheStupidText.Rtst.slnx` added (app, tray, phone app, `ReadTheStupidText.Tests`, the five shared projects); `ReadTheStupidText.slnx` dropped the four RTST projects. `build-cache.ps1` and `Books.cs` look up `ReadTheStupidText.slnx` by name; it still exists, no change needed. `dotnet build ReadTheStupidText.slnx`: 0 errors, no `src/Rtst` project in the build output.
- Item 7, `test-targets.ps1 -Checks` lines. Mobile.Shared change, before (7): `rtst-android` build, `dino-android` build, `dino-windows` build, tests of `ReadTheStupidText.Tests`, `Shared.Tests`, `Shared.Windows.Tests`, `DinoReader.Tests`; after (5): `dino-android` build, `dino-windows` build, tests of `Shared.Tests`, `Shared.Windows.Tests`, `DinoReader.Tests`. Domain change, before (8): the same plus the `rtst-windows` build; after (5): as for Mobile.Shared.
- Item 7, seconds of the dropped commands (one warm incremental run each, on this PC): RTST Android build 90 s, RTST Windows build 67 s, `ReadTheStupidText.Tests` 47 s (38 s of test run, 632 tests). A Mobile.Shared change drops about 90 + 47 s; a Domain change about 90 + 67 + 47 s (about 3.4 minutes).
- Item 8: rules in `tests/CLAUDE.md` and `tools/CLAUDE.md`. **Line for the root `CLAUDE.md` index pass, under *Stack & conventions*:** "A second solution file, `ReadTheStupidText.Rtst.slnx`, holds RTST (app, tray, phone app, `ReadTheStupidText.Tests`); `ReadTheStupidText.slnx` holds the shared and Dino projects only (Slice 616)."
- Checks run: `test-test-targets.ps1` passes in `pwsh` 7.7.1 and `powershell` 5.1; `ship-targets.test.mjs` 188 pass; `Shared.Tests` 1885 pass; `DinoReader.Tests` 6522 pass, 44 skipped, 0 failed. `tools-selftests.yml` and `tests.yml` run on the PR only.
- Known: `ship-targets.mjs` is a core path, so merging this ships every app once. `RTST_ALLOW_TESTS=1` in `auto-apps.ps1` is untouched but `test-targets` no longer names `rtst`. `FallbackGuardTests` still scans `src/Rtst`.

## Review

Findings files: `D:\ReadTheStupidText-worktrees\reviews\616-high.md` and `D:\ReadTheStupidText-worktrees\reviews\616-medium.md`; suite run in `reviews\616-suite.md`, all green (Shared.Tests 1885, DinoReader.Tests 6522, ship-targets 188, test-test-targets in pwsh and powershell). Both passes: 0 blocking, 4 nits each (8 in all), none fixed.

*From review:*
- review read: `reviews/616-high.md` findings 4/4 "tools/test-targets.ps1:39, nit, an RTST-only change gets no Shared.Tests line though the repo guards scan src/Rtst."
- review read: `reviews/616-medium.md` findings 4/4 "src/Rtst/ReadTheStupidText.App/CLAUDE.md:31, nit, docs still send RTST builds to ReadTheStupidText.slnx."
- Skipped #1 (`reviews/616-high.md`): "an RTST-only change gets no Shared.Tests line though the repo guards scan src/Rtst." - slice item 5 asks for exactly this ("prints nothing to run" for a change under `src/Rtst/`) and RTST is in maintenance mode (Slice 507); the parked line is the accepted trade-off.
- Skipped #2 (`reviews/616-high.md`): "docs still say ReadTheStupidText.slnx holds RTST." - root `CLAUDE.md`, `README.md` and `src/Rtst/ReadTheStupidText.App/CLAUDE.md` are outside this slice's *Touches* and a feature branch does not edit them; goes to the index pass (see lines to lift below).
- Skipped #3 (`reviews/616-high.md`): "still says the picker prints rtst-android and rtst-windows." - `tools/emulator/README.md` is outside *Touches*; goes to the index pass.
- Skipped #4 (`reviews/616-high.md`): "editing a shared fake still turns on the RTST CI suite while the picker names only shared tests." - kept on purpose: Decision 5 leaves `ship-targets.mjs` target logic alone and the files are still linked into `ReadTheStupidText.Tests`, as for `MainThreadStub.cs`; the `rtst` CI job is hand-run.
- Skipped #1 (`reviews/616-medium.md`): "docs still send RTST builds to ReadTheStupidText.slnx." - same as high #2: `src/Rtst/ReadTheStupidText.App/CLAUDE.md` is outside *Touches*; index pass.
- Skipped #2 (`reviews/616-medium.md`): "root rules name only ReadTheStupidText.slnx, not the new Rtst.slnx." - the root `CLAUDE.md` line is already drafted in item 8 and lifted in the index pass, which a feature branch does not edit.
- Skipped #3 (`reviews/616-medium.md`): "CI selector and local picker disagree on shared fakes." - accepted per Decision 5 (leave `ship-targets.mjs` target logic alone); same as high #4.
- Skipped #4 (`reviews/616-medium.md`): "fake ownership reversed; RTST test project can break unnoticed." - accepted per Decision 3 (the link turns round so shared tests own the fakes) and the maintenance-mode rule that an RTST break is fine.

#### Lines to lift in the index pass
- Root `CLAUDE.md`, *Stack & conventions*: the second-solution-file line from item 8 (`ReadTheStupidText.Rtst.slnx`, Slice 616). Root `CLAUDE.md` lines 62 and 89 also say `ReadTheStupidText.slnx` holds RTST.
- `README.md` lines 89 and 123, `src/Rtst/ReadTheStupidText.App/CLAUDE.md` line 31: point the RTST build and F5 text at `ReadTheStupidText.Rtst.slnx`.
- `tools/emulator/README.md` line 12: the picker no longer prints `rtst-android` or `rtst-windows`; an RTST-only change prints a parked line.

#### For CLAUDE.md
Nothing beyond the lines in the list above (the `tests/CLAUDE.md` and `tools/CLAUDE.md` rules are already written in this branch).

#### Not yet verified
- [chrome] `tools-selftests.yml` and `tests.yml` run green on the PR (they run only there).
