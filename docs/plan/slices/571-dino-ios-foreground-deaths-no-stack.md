# Slice 571 — Dino: find and fix why the app dies in the foreground with no crash report
**Product:** Dino

*Planned 2026-12-09 from production. The owner (2026-12-09): "if the code ran in production, it is already tested. if it crashed, we have tested it and we have a bug to fix that should be planned". Slice 244's iPhone check is therefore closed as tested in production, and what production showed is this bug.*

*Plan-cleanup check 2026-12-09 (verdict: keep open, nothing moved out). Checked on `origin/main`: the Android half of item 2 is already built by Slice 424 (commit 9b033260a: `AndroidCrashHooks` reads the newest main-process `ApplicationExitInfo`, `CrashReportBuilder.UncleanExitMessage` takes `exitReason`; so the Android reports in the window, 1.136.x/1.137.0, predate or may not carry it, re-read in item 1). The iOS half is not built: `CrashReportBuilder` line 88 puts MetricKit's last-day counts into the report at report time, and a later payload sends no follow-up (`git grep` for a follow-up found none). Items 1, 3 and 4 not started. Item 4 reads the new version after release; that is a read of own work, not a wait on a store, but if no release carries the fix within the slice, move it to a *Watch* line.*

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/**`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/Crashes/IosCrashHooks.cs`, `src/Shared/Sirous.Reading.Application/Crashes/**`, `tests/Shared/Shared.Tests/*Crash*Tests.cs`, plus the file the cause is found in

**Why:** The R2 crash store (`node tools/crashes/pull-crashes.mjs --app dino --from 2026-11-29 --to 2026-12-04 --channel store`, read 2026-12-09) holds 16 `unclean_exit` reports in that window, all "The run marker was left behind" with no stack: Android 14 (1.136.0: 9, 1.137.0: 3, 1.129.0: 1, 1.136.13: 1) and iOS 2 (both 1.136.5, build 20261122.101918, US phones):
- 2026-11-30 00:45Z, iOS 18, 4-6 GB RAM: the log ends with a finished read, Gallery, the grown-up gate, Gallery again and `[Purchases] products response: got=14 ...` at 00:42:34, then nothing.
- 2026-12-03 03:03Z, iOS 27, 8+ GB RAM: the log ends mid-read of a Russian pre-made-audio book (`premade clip plays (sentence 44)`), the same pages read twice.

The marker is cleared on `Window.Stopped` (`CrashReporter.cs:281`), so each was a death while the app was in the foreground. Apple has nothing for them: `python -I tools/crashes/pull-apple.py --app dino --builds 10` (2026-12-09) found 0 diagnostic signatures for the last 10 builds, and its 10 TestFlight crash submissions are all from before 2026-11-07. The reports carry no MetricKit exit counts (Slice 424 item 3), probably because the unclean-exit report is sent at the next launch, before MetricKit's daily payload arrives (likely, not shown).

## Work items
1. [ ] Read every `unclean_exit` report of the last 30 days on both platforms (the full JSON from R2, not the grouped listing) and list, per report, the last 10 log lines, the page, whether audio was playing and the RAM band; write the common pattern, if any, here.
2. [ ] (Android half done by Slice 424, checked 2026-12-09; iOS follow-up open) When MetricKit's payload arrives after an unclean-exit report has already been sent, send its foreground abnormal-exit counts (memory limit, watchdog, bad access, abnormal) as a follow-up on that report, so the next iOS death says which kind it was. Android: attach `ApplicationExitInfo`'s reason for the last exit (API 30+) the same way. A unit test covers each.
3. [ ] Fix the cause found in item 1 or 2. If neither names one, say so here with the evidence, and this item waits for the first report that carries an exit reason (a *Watch* line, not a wait).
4. [ ] After release, the `unclean_exit` count per 1,000 launches on the new version is read with `analytics-query` and written here next to 1.136.5's.
