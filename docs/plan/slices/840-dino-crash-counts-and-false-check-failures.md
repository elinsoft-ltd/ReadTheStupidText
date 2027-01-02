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

- [ ] **A.** No `unclean_exit` report when a person or the system ended the app on purpose: Android exit reasons `UserRequested`, `UserStopped`, `PermissionChange`, `PackageStateChange`, `PackageUpdated`; iOS clears the run marker when the window is destroyed (app swiped away; likely, Apple's terminate call). Tests for the decision.
- [ ] **B.** Hand-run workflow that reads the Microsoft Store's Dino failure rows; run once after the merge, result recorded in the Slice 311 file.
- [ ] **C.** The pull-request schema check fails when a record is not what this builder would write.
- [ ] **D.** `default-view-per-book.yaml` opens its books unlocked; run on the emulator.
- [ ] **E.** `dinoreader://` is approved on the simulator like `dino-test://`; the driver warm-up reads the running app once before the first flow.
- [ ] **F.** The quick-switch size test no longer depends on how fast the machine schedules it.
- [ ] **G.** Two Android builds with their own `--artifacts-path` no longer share `obj\lean`.

## Not yet verified
