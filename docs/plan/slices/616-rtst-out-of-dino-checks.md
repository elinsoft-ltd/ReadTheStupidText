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
- [ ] 1. **Count first.** List every test class in `tests/Shared/Shared.Tests` with the production type it covers, and mark each "Dino reaches it" or "RTST only" by reading the project references of `src/Dino/DinoReader.App`, `DinoReader.Core` and what they pull in. Record the table and the two totals (classes and tests) in this file before moving anything.
- [ ] 2. **Move the RTST-only tests** from item 1 to `tests/Rtst/ReadTheStupidText.Tests`. Lower `FallbackGuardBaseline.txt` only if a count changes. Record how many tests left `Shared.Tests`.
- [ ] 3. **Turn the fake-file links round.** `TestFakes.cs` and `TranslationFakes.cs` move to `tests/Shared/Shared.Tests/`; `ReadTheStupidText.Tests.csproj` links them. Update `LINKED_TEST_FILES` in `ship-targets.mjs` and line 112 of `tools/test-targets.ps1`, with their tests. Read `.github/CLAUDE.md` first: an edit to `ship-targets.mjs` is in the `tests.yml` paths.
- [ ] 4. **`UiCulture.cs` link** per Decision 3.
- [ ] 5. **The check picker stops naming RTST.** `tools/test-targets.ps1`: no `rtst-android` or `rtst-windows` build or device run and no `ReadTheStupidText.Tests` line for any shared or Dino path; a change under `src/Rtst/` or `tests/Rtst/` prints nothing to run, with one line saying RTST is parked. `tools/test-test-targets.ps1` asserts the new output for a `Mobile.Shared`, a `Domain`, a `DinoReader.Core` and an RTST-only file.
- [ ] 6. **Two solution files.** `ReadTheStupidText.Rtst.slnx` (new) holds the RTST app, tray, phone app and `ReadTheStupidText.Tests` plus the shared projects they reference; `ReadTheStupidText.slnx` drops those four. Check that `tools/emulator/build-cache.ps1` and `tools/dino/DinoReader.BookBuilder/Books.cs` (both look for `ReadTheStupidText.slnx` by name) still find it.
- [ ] 7. **Before and after numbers** in this file: for a `Mobile.Shared` change and a `Domain` change, the lines `test-targets.ps1 -Checks` printed before and after, and the seconds of the dropped builds and tests (one timed run of each dropped command before the change). `Shared.Tests` count before and after item 2.
- [ ] 8. **Rules.** `tests/CLAUDE.md`: the fakes live in `Shared.Tests`; a test of RTST-only code goes in `ReadTheStupidText.Tests`. `tools/CLAUDE.md` line on `test-targets.ps1 -Checks` ("Mobile.Shared names both Android apps") says Dino only. Line to lift into the root `CLAUDE.md` in the index pass: the second solution file, under *Stack & conventions*.

**Verification.**
- `tools/test-test-targets.ps1` passes in `pwsh` and `powershell`; `node --test .github/scripts/ship-targets.test.mjs` passes.
- `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` pass; the `Shared.Tests` count equals the count before minus the tests item 2 moved.
- `git grep -n "Rtst" -- tests/Shared/Shared.Tests/Shared.Tests.csproj ReadTheStupidText.slnx` prints no path into an RTST folder.
- `dotnet build ReadTheStupidText.slnx` builds no project under `src/Rtst/` (read the build output's project list).
- `tools-selftests.yml` and `tests.yml` are green on this PR.
- RTST itself is not built or tested by this slice (maintenance mode); a break there is accepted.

**Out of scope.** Deleting RTST code or its workflows; RTST store listings; renaming `RTST_*` variables or the repo.
