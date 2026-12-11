### Slice 615 — Shared tests run on Linux, so cloud sessions run them and the PC keeps only the Windows-only part
**Product:** Shared
**Kind:** tooling

*Plan-cleanup check 2026-12-11: keep open, nothing built yet. Read live: `Sirous.Reading.Infrastructure.csproj` and `Shared.Tests.csproj` on `origin/main` still target only `net11.0-windows10.0.19041.0`; `tests/Shared/Shared.Windows.Tests` does not exist; draft PR #1893 (`feat/s615`) is open (claimed, no work merged). All claims in Why hold. No outside waits and no foreign items in the work list. Slice 616 (RTST leaves the solution) starts after this slice and rewrites the same files; it is its own work, not an item here.*

*Planned 2026-12-11 (owner, RefineScope 2026-12-11: "agree on all"). Sibling slice in ClaudeSkills: Slice 107 (cloud gate), a different repo.*

**Touches:** `src/Shared/Sirous.Reading.Infrastructure/**`, `tests/Shared/Shared.Tests/**`, `tests/Shared/Shared.Windows.Tests/` (new), `ReadTheStupidText.slnx`, `.github/workflows/tests.yml`, `tests/CLAUDE.md`, `src/Shared/Sirous.Reading.Infrastructure/CLAUDE.md`

**Why.** The owner wants less work on their PC and more on Anthropic's cloud sessions. Today a cloud session builds the Dino core and runs `tests/Dino/DinoReader.Tests` (6436 tests, 0 failed, 16 s; Slice 613 proof). `tests/Shared/Shared.Tests` cannot run there: it targets `net11.0-windows10.0.19041.0` only because it references `Sirous.Reading.Infrastructure`, which has that target. The test project's own comment says the tests "exercise only pure logic and never load the WinRT/native engine". Slice 613 Decision 4 left this out on purpose ("Making the Shared tests run on Linux is not this slice").

**Decisions.**
1. **Split the shared tests (owner, 2026-12-11).** A run-anywhere part and a small Windows-only part. Cloud sessions run the Dino tests and the run-anywhere shared tests. The PC stops running those and keeps only the Windows-only part.
2. **RTST tests stay parked (owner, 2026-12-11).** `tests/Rtst/ReadTheStupidText.Tests` is not touched or retargeted (root `CLAUDE.md`, maintenance mode). If this slice breaks its build, that is accepted.
3. **Prove the speech library on Linux first (owner, 2026-12-11).** Item 1 is a probe; nothing is moved before it reports.
4. **How the split is made (decided by the planning session, not the owner; item 1 may change it):** `Sirous.Reading.Infrastructure` gets two targets, `net11.0` and `net11.0-windows10.0.19041.0`; files that use Windows APIs compile only for the Windows target. `Shared.Tests` becomes plain `net11.0`. Tests that need the Windows target move to a new project `tests/Shared/Shared.Windows.Tests`. Two projects, not a trait filter, so "what the PC runs" is one command with no filter to forget.
5. **Network stays "Limited"** in the cloud environment (Slice 613 Decision 3). `nuget.org` and `api.nuget.org` are on the default allowlist (Claude Code docs, cloud-environments, *Default allowed domains*, read 2026-12-11).

**Work.**
- [ ] 1. **Probe in a real cloud session, before any move.** Query context7 first for `org.k2fsa.sherpa.onnx` (which RIDs its native packages cover, `linux-x64` included) and for multi-targeting with `net11.0-windows`. Then, on a scratch commit of this branch, add `net11.0` to Infrastructure's targets and build it on Linux. Record in this file:
  - every file that fails to compile for `net11.0`, and which Windows API it uses;
  - whether restore works under the "Limited" network;
  - whether a tiny program loads the sherpa-onnx and onnxruntime native libraries on `linux-x64` (create the config object and read the version; no model);
  - how many `Shared.Tests` tests then build and pass on Linux, and the names of those that do not.
  If the native library does not load on Linux, the run-anywhere part still proceeds (the tests do not load it); record that and go on.
- [ ] 2. **Infrastructure builds for both targets.** `net11.0;net11.0-windows10.0.19041.0`. Windows-API files compile only for the Windows target (a `Windows/` folder condition in the project file, or `#if WINDOWS` where a file is mixed). `SupportedOSPlatformVersion` applies to the Windows target only. The Dino Windows head and `Mobile.Shared` keep getting the Windows target. No behaviour change in any app.
- [ ] 3. **`Shared.Tests` becomes `net11.0`.** Keep the linked files, `FallbackGuardTests` (with `FallbackGuardBaseline.txt`) and `SherpaVersionPinTests` in it. Any test that uses a fixed Windows path or path separator is fixed to run on both, not moved.
- [ ] 4. **`tests/Shared/Shared.Windows.Tests` (new)** holds only the tests item 1 showed need the Windows target. Add it to `ReadTheStupidText.slnx`. `InternalsVisibleTo` for it in Infrastructure.
- [ ] 5. **CI (`tests.yml`).** The `shared` job runs `Shared.Tests` on `ubuntu-latest`. A new job runs `Shared.Windows.Tests` on `windows-latest`, selected by the same `select` output as `shared`. Both gate the release as `shared` does today. The `rtst` job is unchanged (hand-run).
- [ ] 6. **Before and after numbers** in this file: tests the PC had to run for a shared change before (all of `Shared.Tests`, count and seconds) and after (`Shared.Windows.Tests` only, count and seconds); tests the cloud runs after, with seconds from a real cloud run.
- [ ] 7. **`tests/CLAUDE.md` and Infrastructure's `CLAUDE.md`.**
  - `tests/CLAUDE.md`: four projects; a cloud session runs `DinoReader.Tests` and `Shared.Tests`; the PC runs `Shared.Windows.Tests` and never `Shared.Tests` or `DinoReader.Tests` when a cloud run of the same commit passed; a new shared test goes in `Shared.Tests` unless it needs a Windows API.
  - Infrastructure `CLAUDE.md`: a new file that uses a Windows API goes in the Windows-only part; everything else must compile for `net11.0`.
  - Lines to lift into the root `CLAUDE.md` in the index pass (Tests section: the fourth project and its command; Layered structure: Infrastructure's two targets).

**Verification.**
- A real cloud session on this branch: `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` run to the end; counts and seconds recorded here.
- On the PC: `dotnet test tests/Shared/Shared.Windows.Tests/Shared.Windows.Tests.csproj` passes; the Dino Windows head still builds (`src/Dino/DinoReader.App/CLAUDE.md` build command).
- `Shared.Tests` count on Linux plus `Shared.Windows.Tests` count equals the `Shared.Tests` count before the split (no test lost).
- The `tests.yml` run of this PR: the ubuntu `shared` job and the Windows job are both green.

**Out of scope.** RTST tests; MAUI heads, Android and iOS builds in the cloud; the wave tooling that sends reviews and checks to the cloud (ClaudeSkills Slice 107).
