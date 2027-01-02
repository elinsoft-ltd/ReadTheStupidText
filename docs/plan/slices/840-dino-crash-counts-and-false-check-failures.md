# Slice 840 — Dino: crash counts that are true, and checks that fail for the wrong reason
**Product:** Dino

*Planned 2027-01-02 from faults standing in `plan.md`, Outstanding work, with no slice (owner: "cant you put anything to be implemented now?"). Each part was checked against code, logs or live data first.*

**Untried:** none

**Analytics:** none: nothing a user sees changes; part A removes false crash reports

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/Crashes/AndroidCrashHooks.cs`, `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Sirous.Reading.Mobile.Shared.csproj`, `.github/workflows/store-crashes.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/dinoreader-ios-sim.yml`, `.github/scripts/ios-sim-driver-ready.sh`, `.github/scripts/ios-sim-store-prefs.sh` and their tests, `tools/dino/DinoReader.BookBuilder/CheckSchema.cs`, `tools/dino/DinoReader.BookBuilder/Program.cs`, `src/Dino/DinoReader.Core/FirstBookQuickRun.cs`, `.maestro/dino/default-view-per-book.yaml`, tests

## What was found

- **A, proved:** the three Android `unclean_exit` reports with `[FORCE STOP]` (1.152.7) are the owner's own S21: its `dumpsys activity exit-info` lists force stops with the same three pids (19477, 19703, 13374). It carries the Play build and had no `no-usage` marker, so a tool's force stop counted. The marker was written on it 2027-01-02. The app also counted any death with no managed report, whatever Android said ended it (2 store reports say `killDueToPackageUpdate`, an app update).
- **C, proved:** `check-schema` lets a record leave reader 1 out; `build-audio` writes it in, and the publisher holds a book whose record it would rewrite (run 53227476899).
- **E, the hook helper is no fault:** every simulator run approves `dino-test://` before its first boot, so the question never comes for a test hook (run 53314864399: hooks delivered, the optional tap only warns). The late question of run 52684531820 was for a `dinoreader://` link, which was not approved.
- **F, likely (reasoned from code):** the test feeds bytes only when its own loop is scheduled; on a loaded machine the watch's 40 ms timer judges stale bytes first and switches.
- **G, from the project file:** the lean variant sets `obj\lean\...` itself, which overrides `--artifacts-path`.

## Work items

Each part merges alone.

- [x] **A.** No `unclean_exit` report when a person or the system ended the app on purpose: Android exit reasons `UserRequested`, `UserStopped`, `PermissionChange`, `PackageStateChange`, `PackageUpdated`; iOS clears the run marker when the window is destroyed (app swiped away; likely, Apple's terminate call). Tests for the decision.
- [x] **B.** Hand-run workflow that reads the Microsoft Store's Dino failure rows; run once after the merge, result recorded in the Slice 311 file.
- [x] **C.** The pull-request schema check fails when a record is not what this builder would write.
- [x] **D.** `default-view-per-book.yaml` opens its books unlocked; passed on the owner's S21 (`tools/phone/run-flows.ps1`, 56 s, 2027-01-02).
- [x] **E.** `dinoreader://` is approved on the simulator like `dino-test://`; the driver warm-up reads the running app once before the first flow.
- [x] **F.** The quick-switch size test no longer depends on how fast the machine schedules it.
- [x] **G.** Two Android builds with their own `--artifacts-path` no longer share `obj\lean`.

## Built (cloud batch 1, s840-batch1)

- **A.** `CrashReportBuilder.AndroidEndedOnPurpose(reason)` (8, 10, 11, 15, 16; test `AndroidEndedOnPurposeTests`, 18 cases). `AndroidCrashHooks.EndedOnPurposeReason(since)` applies the same rule as `LastExitDescription` (newest main-process record, not older than the dead launch's start; no start, no record, below API 30 or a failure: null, so the death is still reported). `CrashReporter.SaveUncleanExit` writes a Note naming the reason and returns before anything is saved or queued (so no exit-counts follow-up). iOS: `window.Destroying` now clears the run marker on iOS as on Windows (`#if WINDOWS || IOS`; the session-end hook stays Windows only; Android unchanged, its comment says why). The Mobile.Shared `CLAUDE.md` line is updated.
  - **MAUI mapping (read from dotnet/maui `main` source by a helper; context7 was not reachable; the .NET 11 release tag was not read):** on iOS `Destroying` is raised from `applicationWillTerminate` (`MauiUIApplicationDelegate.WillTerminate`, and `SceneDidDisconnect` for scene apps); `Stopped` only from `applicationDidEnterBackground`. **Likely, not proven:** a foreground app swiped away in the switcher is first backgrounded (so `Stopped` fires and the marker is already cleared) and then killed while suspended, with no `applicationWillTerminate`; then part A's iOS line changes only a terminate while in front (for example a system or user termination that Apple delivers). Needs a device to settle.
- **B.** `.github/workflows/store-crashes.yml`: `workflow_dispatch` only, `contents: read`, Node 26, `node tools/crashes/pull-store.mjs --app dino`, the three Azure secrets and `DINOREADER_STORE_APP_ID: 9N9VHRLCZXN5` written in the file. The script prints failure names and counts, HTTP status codes and (on an unexpected reply) the first 200 characters of the store's answer; never a token or secret. `test-map.mjs check` passes (the `.github/workflows/**` line covers the new file). Not run (after the merge, by hand; result to the Slice 311 file).
- **C.** `check-schema --exact` (`CheckSchema.ExactProblem`, pure `ListedAsWritten`; test `CheckSchemaExactTests`: a record listing [2,3] where the probe finds [1,2,3] fails, the exact one passes); the message names stem and language only and says run `reader-fields <stem>`, push the content, commit `content.lock`. `tools-selftests.yml` job `hidden-packs` runs `check-schema <books> --exact` as a second step, only for the books whose sound or record the pull request moves (`check-audio-record.mjs --books`). Run on every book it failed 302 book languages on the PR's first try: 26 books' older records leave reader 1 out. Only a changed book's pack is built after a merge, so those stay until that book changes (then `reader-fields <stem>`).
- **D.** `default-view-per-book.yaml` uses the two books a fresh install holds with their sound, Gingerbread Man and Three Little Pigs. The imported Good Enough never opened: its sound is not fetched, so `open-book` answers `closed reason=coming` (seen twice on the emulator, 2027-01-02). If Gingerbread stops being free, the flow needs another free book.
- **E.** `ios-sim-store-prefs.sh` approves `dinoreader` next to `dino-test` in both modes and fails when it does not read back; `ios-sim-driver-ready.sh` takes `DRIVER_READY_APP_ID` (launch, one `maestro hierarchy` under the same limit, terminate; inside the budget; any failure warns, exit 0); the plain "Warm the Maestro driver" path passes `$BUNDLE_ID` (one line; the Duo inner path does not). Test: `ios-sim-scheme-approval.test.mjs` (9 pass, including a run of the script with a stub `maestro` and `xcrun`). The step keeps its 20 minute limit; the script's own 1080 s budget covers the warm-up.
- **F.** Shown first: with the loop delay raised to 100 ms the Standard case failed (expected StandardKept, got QuickSwitched). `FirstBookQuickRun.RunAsync` takes a test-only `clock` passed to `SlowLinkWatch`; the test uses a 60 s check time (the real timer never fires) and a fake clock read once at one `Observe` of 4,000,000 bytes, with `FirstBookSwitch.Decide` asserted for both totals. `AFastDownload_IsKept_EvenWithAQuickPackage` had the same race (a real 40 ms timer against its first `Observe`) and got the same fix. `FirstBookSwitchTests.ABookWithNoQuickPackage_IsJudgedSlowAndGoesOn` waits for the slow verdict for up to 5 s with zero bytes, so it has no stale-bytes race: left as it is.
- **G.** With `UseArtifactsOutput=true` the lean variant's `OutputPath` is `<artifacts>/bin/<project>.lean/<pivots>/` and its `IntermediateOutputPath` `<artifacts>/obj/<project>.lean/<pivots>/` (the SDK's own pivots, written out because the SDK fixes the obj folder before the project file is read); without it exactly `obj\lean\...`. Checked with `dotnet msbuild -getProperty` for `net11.0-android` and `net11.0-ios` (with a runtime identifier), lean and full, with and without artifacts output, two artifacts paths: all as described. The restore assets file stays shared. The sentence in `tools/CLAUDE.md` (line 15) is now true and was left as it is.

## Small review findings (review 1, high, no important finding; not fixed)

- `CrashReporter.AttachTo`: the iOS `Destroying` marker clear is unproven on a real swipe (Dino has one scene only).
- A frozen app the person swipes or force-stops (reasons 10 and 11) is now dropped as on purpose; a real ANR (6) is still reported.
- `CheckSchema.ExactProblem` runs outside a try/catch (`ReaderFields.Run` has one): a pack that cannot be read ends the run with a poorer message.
- `SaveUncleanExit` reads the system's exit record twice (`EndedOnPurposeReason`, then `LastExitDescription`).
- No context7 id recorded for the csproj change and the `ApplicationExitInfo` use (context7 was not reachable in the cloud session).

## Not yet verified

- **A:** the Android and iOS compile of the Mobile.Shared change (`CrashReporter.cs`, `AndroidCrashHooks.cs`) was checked by reading only (not built here); whether a swipe-away in front raises `Destroying` on a real iPhone; a real Android force stop, swipe and app update no longer reporting.
- **B:** the workflow was not run (after the merge: dispatch it once and record the result in the Slice 311 file); actionlint was not available here.
- **C:** the changed-books step on a pull request that moves `content.lock` (this one moves none, so it is skipped).
- **E:** the iOS simulator run (macOS): the approval of `dinoreader://` and the app warm-up.
- **G:** an Android build with two artifacts paths was not run here (only the evaluated paths).
