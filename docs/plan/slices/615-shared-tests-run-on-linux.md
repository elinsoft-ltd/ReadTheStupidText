### Slice 615 — Shared tests run on Linux, so cloud sessions run them and the PC keeps only the Windows-only part
**Product:** Shared
**Kind:** tooling
**Claimed:** 2026-12-11 night run (branch `feat/s615`, draft PR)

*Built 2026-12-11 (items 1-7), reviewed twice and fixed, merged as PR #1893 (2026-12-11T21:27Z); the real cloud-session run and the PR's `tests.yml` run are not yet verified. Planned 2026-12-11 (owner, RefineScope 2026-12-11: "agree on all"). Sibling slice in ClaudeSkills: Slice 107 (cloud gate), a different repo.*

*Slice 616 (RTST leaves the solution) starts after this slice and rewrites the same files; it is its own work, not an item here.*

**Touches:** `src/Shared/Sirous.Reading.Infrastructure/**`, `tests/Shared/Shared.Tests/**`, `tests/Shared/Shared.Windows.Tests/` (new), `ReadTheStupidText.slnx`, `.github/workflows/tests.yml`, `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`, `tests/CLAUDE.md`, `src/Shared/Sirous.Reading.Infrastructure/CLAUDE.md`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `.github/CLAUDE.md`

**Why.** The owner wants less work on their PC and more on Anthropic's cloud sessions. Today a cloud session builds the Dino core and runs `tests/Dino/DinoReader.Tests` (6436 tests, 0 failed, 16 s; Slice 613 proof). `tests/Shared/Shared.Tests` cannot run there: it targets `net11.0-windows10.0.19041.0` only because it references `Sirous.Reading.Infrastructure`, which has that target. The test project's own comment says the tests "exercise only pure logic and never load the WinRT/native engine". Slice 613 Decision 4 left this out on purpose ("Making the Shared tests run on Linux is not this slice").

**Decisions.**
1. **Split the shared tests (owner, 2026-12-11).** A run-anywhere part and a small Windows-only part. Cloud sessions run the Dino tests and the run-anywhere shared tests. The PC stops running those and keeps only the Windows-only part.
2. **RTST tests stay parked (owner, 2026-12-11).** `tests/Rtst/ReadTheStupidText.Tests` is not touched or retargeted (root `CLAUDE.md`, maintenance mode). If this slice breaks its build, that is accepted.
3. **Prove the speech library on Linux first (owner, 2026-12-11).** Item 1 is a probe; nothing is moved before it reports.
4. **How the split is made (decided by the planning session, not the owner; item 1 may change it):** `Sirous.Reading.Infrastructure` gets two targets, `net11.0` and `net11.0-windows10.0.19041.0`; files that use Windows APIs compile only for the Windows target. `Shared.Tests` becomes plain `net11.0`. Tests that need the Windows target move to a new project `tests/Shared/Shared.Windows.Tests`. Two projects, not a trait filter, so "what the PC runs" is one command with no filter to forget.
5. **Network stays "Limited"** in the cloud environment (Slice 613 Decision 3). `nuget.org` and `api.nuget.org` are on the default allowlist (Claude Code docs, cloud-environments, *Default allowed domains*, read 2026-12-11).

**Work.**
- [x] 1. **Probe in a real cloud session (done in a Linux container, see Built), before any move.** Query context7 first for `org.k2fsa.sherpa.onnx` (which RIDs its native packages cover, `linux-x64` included) and for multi-targeting with `net11.0-windows`. Then, on a scratch commit of this branch, add `net11.0` to Infrastructure's targets and build it on Linux. Record in this file:
  - every file that fails to compile for `net11.0`, and which Windows API it uses;
  - whether restore works under the "Limited" network;
  - whether a tiny program loads the sherpa-onnx and onnxruntime native libraries on `linux-x64` (create the config object and read the version; no model);
  - how many `Shared.Tests` tests then build and pass on Linux, and the names of those that do not.
  If the native library does not load on Linux, the run-anywhere part still proceeds (the tests do not load it); record that and go on.
- [x] 2. **Infrastructure builds for both targets.** `net11.0;net11.0-windows10.0.19041.0`. Windows-API files compile only for the Windows target (a `Windows/` folder condition in the project file, or `#if WINDOWS` where a file is mixed). `SupportedOSPlatformVersion` applies to the Windows target only. The Dino Windows head and `Mobile.Shared` keep getting the Windows target. No behaviour change in any app.
- [x] 3. **`Shared.Tests` becomes `net11.0`.** Keep the linked files, `FallbackGuardTests` (with `FallbackGuardBaseline.txt`) and `SherpaVersionPinTests` in it. Any test that uses a fixed Windows path or path separator is fixed to run on both, not moved.
- [x] 4. **`tests/Shared/Shared.Windows.Tests` (new)** holds only the tests item 1 showed need the Windows target. Add it to `ReadTheStupidText.slnx`. `InternalsVisibleTo` for it in Infrastructure.
- [x] 5. **CI (`tests.yml`).** The `shared` job runs `Shared.Tests` on `ubuntu-latest`. A new job runs `Shared.Windows.Tests` on `windows-latest`, selected by the same `select` output as `shared`. Both gate the release as `shared` does today. The `rtst` job is unchanged (hand-run).
- [x] 6. (cloud seconds in Not yet verified) **Before and after numbers** in this file: tests the PC had to run for a shared change before (all of `Shared.Tests`, count and seconds) and after (`Shared.Windows.Tests` only, count and seconds); tests the cloud runs after, with seconds from a real cloud run.
- [x] 7. **`tests/CLAUDE.md` and Infrastructure's `CLAUDE.md`.**
  - `tests/CLAUDE.md`: four projects; a cloud session runs `DinoReader.Tests` and `Shared.Tests`; the PC runs `Shared.Windows.Tests` and never `Shared.Tests` or `DinoReader.Tests` when a cloud run of the same commit passed; a new shared test goes in `Shared.Tests` unless it needs a Windows API.
  - Infrastructure `CLAUDE.md`: a new file that uses a Windows API goes in the Windows-only part; everything else must compile for `net11.0`.
  - Lines to lift into the root `CLAUDE.md` in the index pass (Tests section: the fourth project and its command; Layered structure: Infrastructure's two targets).

**Built (2026-12-11, implement-slice, local run).** Items 1-7 built; item 1 was probed in a Linux container (Docker Desktop on the PC, image `mcr.microsoft.com/dotnet/sdk:11.0` = SDK 11.0.101, the worktree copied in, nothing written back), not in a cloud session.

*Item 1 findings (context7 `/k2-fsa/sherpa-onnx`; the NuGet cache shows `org.k2fsa.sherpa.onnx.runtime.{linux-x64,linux-arm64,osx-*,win-*,android-*}` packages):*
- Restore with `net11.0;net11.0-windows10.0.19041.0` fails on Linux with NETSDK1100 ("set EnableWindowsTargeting"), restore included. So the Windows target is added only on Windows: `TargetFrameworks` is `net11.0`, and `net11.0;net11.0-windows10.0.19041.0` when `IsOSPlatform('Windows')`. A Linux restore then needs no Windows targeting pack.
- Files that fail to compile for `net11.0` (all `CS0246`, the `Windows.*` namespace): `Logging/LogPaths.cs` (`Windows.Storage`, only its parameterless constructor), `Reading/AudioChunkPaths.cs`, `Reading/PackFolders.cs` (`Windows.Storage`), `Reading/SpeechReader.cs` (`Windows.Media.*`), `Reading/SupertonicSpeechReader.cs` (`Windows.Media.*`, `Windows.Storage`), `Settings/LocalSettingsStore.cs`, `Usage/UsageFileStore.cs` (`ApplicationData`), `Translation/WindowsPackUpdateNetwork.cs` (`Windows.Networking.Connectivity`), `Usage/WindowsUsage.cs` (`Windows.ApplicationModel`). They then break `Reading/CompositeSpeechReader.cs` (uses both readers) and `Reading/ClipboardReader.cs` (uses `Input/NativeMethods.cs`, user32). `NativeMethods.cs` and `Usage/WindowsDeviceProbe.cs` (kernel32) compile on Linux but are Windows-only, so they are left out too.
- Fix: those files are in a `net11.0` `Compile Remove` block of the csproj (plus `Windows\**` for new files); `LogPaths` is kept in both targets with `LogPaths()` under `#if WINDOWS` (its internal constructor is what the tests use).
- Restore under "Limited" network: not tested (the container has open network; nuget.org restore worked). Needs the cloud session. Restore, `sherpa-onnx` 1.13.8 and `Microsoft.ML.OnnxRuntime.Managed` 1.28.0 all resolved from nuget.org.
- Native load on `linux-x64` (tiny console app in the container, `dotnet run`): `SherpaOnnx.VersionInfo.Version` = 1.13.8 (sha 11afbd00), `new OfflineTtsConfig()` works, `OrtEnv.Instance().GetVersionString()` = 1.28.2 (native onnxruntime). Both native libraries load on linux-x64; no model used.
- `Shared.Tests` on `net11.0`: all 1887 tests build and run on Linux, 1887 pass, 0 failed, with `node` and a git checkout present. No test needs the Windows target, no test uses a Windows path (nothing to fix). Without `node` `SherpaVersionPinTests.EveryPinInTheRepo_EqualsTheVersionProps` fails (the SDK image has no node; the cloud image and `ubuntu-latest` do, not checked for the cloud) and it runs `git ls-files`, so the checkout must be a git repo.
- So the Windows-only part holds no test moved out of `Shared.Tests`: `Shared.Windows.Tests` is three new tests (the Windows-only types are in the Windows target and compile; `LogPaths()` exists; the sherpa-onnx native library loads on Windows).

*Before and after (item 6).* Before: the PC ran all of `Shared.Tests`, 1887 tests, test run 6.2 s (24 s with a warm build). After: the PC runs `Shared.Windows.Tests`, 3 tests, 4.7 s (8 s with a warm build). Linux container: `Shared.Tests` 1887 tests, 6.5 s test run (the whole container step, with copy, restore and build, 45 s with a warm package cache, about 2 min 20 s counting the node install). Cloud seconds: see Not yet verified. Total tests: 1887 on Linux + 3 Windows = 1890 (the 1887 before the split plus the 3 new ones; none lost). `DinoReader.Tests` on the PC after the change: 6463 total, 6419 passed, 44 skipped, 0 failed (unchanged by this slice).

*Other checks.* `Build-TestPackage.ps1 -App dino` built the Dino Windows MSIX (310 s, key 07b3d1d75d5c). `.github/scripts/*.test.mjs`: 640 pass.

*Changed while building:* Touches widened. The builder found that `.github/scripts/ship-targets.mjs` group `sharedtests` listed only `tests/Shared/Shared.Tests/`, so a PR that changes only the Windows tests would not select the suites. The slice now also edits `.github/scripts/ship-targets.mjs` and `.github/scripts/ship-targets.test.mjs` (the new folder in the group and its expectations), `tools/test-targets.ps1` and `tools/test-test-targets.ps1` (the PC's local selector, see review below) and `.github/CLAUDE.md` (the Test gating paragraph). `tests.yml`'s `pull_request.paths` lists the new folder too.

#### For CLAUDE.md
*Lines to lift into the root `CLAUDE.md` (index pass).* Tests section: "`dotnet test tests/Shared/Shared.Windows.Tests/Shared.Windows.Tests.csproj` is the fourth project (Infrastructure's Windows target); `Shared.Tests` is plain `net11.0` and runs on Linux (needs node and git)." Layered structure: "Infrastructure builds `net11.0` and, on Windows, `net11.0-windows10.0.19041.0`; Windows-API files compile only for the Windows target."

## Review

*From review:*
- review read: `reviews/s615-high.md` findings 5/5 "The first test cannot fail at run time."
- review read: `reviews/s615-medium.md` findings 4/4 "The local selector does not know the new project"
- Applied medium #1 (`tools/test-targets.ps1` and `tools/test-test-targets.ps1`): the PC's selector now selects `Shared.Windows.Tests` for Infrastructure and Windows-test changes.
- Applied high #3 (`.github/CLAUDE.md`): the Test gating paragraph now names the `shared-windows` job.
- Skipped #1 (`reviews/s615-high.md`): "It is a compile check only." - kept on purpose: the compile is the check that the Windows-only types stay in the Windows target, and the sherpa-onnx native-load test beside it is the real runtime check.
- Skipped #2 (`reviews/s615-high.md`): "no longer tested on Windows anywhere" - this is Slice 615 Decision 1 (owner, 2026-12-11): the PC keeps only the Windows-only part, and the trade-off is recorded in the Decisions.
- Skipped #4 (`reviews/s615-high.md`): "hand-kept allowlist" - a missing entry breaks the `net11.0` build in the ubuntu `shared` job, which is the check for it; no extra guard is added.
- Skipped #5 (`reviews/s615-high.md`): "The grant is unused today." - item 4 of this slice requires `InternalsVisibleTo` for the new project, and later Windows tests will use it.
- Skipped #2 (`reviews/s615-medium.md`): "hand-kept inventory of Windows-API files" - same as high #4: the ubuntu `shared` job's `net11.0` build is the completeness check.
- Skipped #3 (`reviews/s615-medium.md`): "cannot fail at runtime." - same as high #1: a compile-time check on purpose, with the native-load test as the runtime check.
- Skipped #4 (`reviews/s615-medium.md`): "no ruleset or other workflow requires the status check" - checked: the ruleset requires only `all-checks`, so no gate names `shared` alone.

**Not yet verified.**
- [cloud] A real cloud session on this branch runs `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` under the "Limited" network (restore works, `node` is on PATH for `SherpaVersionPinTests`), with counts and seconds recorded here.
- [cloud] The `tests.yml` run of this PR (ubuntu `shared` and Windows `shared-windows` jobs) is read from the PR checks after push. Read 2026-12-12 on a later PR (run 48982287558, `feat/s485-3`): `shared` (ubuntu) success, 61 s; `shared-windows` success, 74 s; `rtst` skipped.

**Verification.**
- A real cloud session on this branch: `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` run to the end; counts and seconds recorded here.
- On the PC: `dotnet test tests/Shared/Shared.Windows.Tests/Shared.Windows.Tests.csproj` passes; the Dino Windows head still builds (`src/Dino/DinoReader.App/CLAUDE.md` build command).
- `Shared.Tests` count on Linux plus `Shared.Windows.Tests` count equals the `Shared.Tests` count before the split (no test lost).
- The `tests.yml` run of this PR: the ubuntu `shared` job and the Windows job are both green.

**Out of scope.** RTST tests; MAUI heads, Android and iOS builds in the cloud; the wave tooling that sends reviews and checks to the cloud (ClaudeSkills Slice 107).
