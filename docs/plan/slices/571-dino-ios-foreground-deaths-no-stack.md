# Slice 571 — Dino: find and fix why the app dies in the foreground with no crash report
**Product:** Dino

*Plan-cleanup check 2027-01-02 (item 3 and item 4 Watch lines, both stay): 0 store `unclean_followup` reports since 2026-12-10. `app_opened` in 30 days: 1.149.1 ios 73, 1.150.6 ios 51, 1.140.4 ios 51 and android 44, 1.148.0 android 36; no 1.14x or newer build is near ~100 per platform, so no rate was computed. The comparison build 1.136.5 holds ios 162.*

*Plan-cleanup check 2026-12-31 (item 4 Watch line, stays): `app_opened` in 30 days: 1.149.1 ios 70, 1.140.4 ios 48 and android 44, 1.148.0 android 36, 1.150.6 ios 24; no 1.14x or newer build is near ~100 per platform, so no rate was computed. The comparison build 1.136.5 holds ios 215.*

*Plan-cleanup check 2026-12-27 (item 4 Watch line, stays): `app_opened` in 30 days, largest 1.14x builds are 1.140.4 ios 48 and android 44, 1.149.1 ios 41; none near ~100 per platform, so no rate was computed.*

*Plan-cleanup check 2026-12-25 (item 4 Watch line, stays): `app_opened` in 30 days, largest 1.14x builds are 1.140.4 ios 47 and android 44 (1.149.1 ios 30), still under ~100 per platform, so no rate was computed. `pull-crashes.mjs --app dino --from 2026-12-11 --to 2026-12-25 --channel store` holds 25 `unclean_exit` (android 21, ios 4; 1.140.4: 4).*

*Built 2026-12-10, merged as PR #1801 (335fa29b1), no device run (items 1 and 2 and the Android Close part of item 3 built; the iOS deaths are not explained yet, see the Watch lines; item 4 is a Watch line). Planned 2026-12-09 from production. The owner (2026-12-09): "if the code ran in production, it is already tested. if it crashed, we have tested it and we have a bug to fix that should be planned". Slice 244's iPhone check is therefore closed as tested in production, and what production showed is this bug.*

*Plan-cleanup check 2026-12-09 (verdict: keep open, nothing moved out). Checked on `origin/main`: the Android half of item 2 is already built by Slice 424 (commit 9b033260a: `AndroidCrashHooks` reads the newest main-process `ApplicationExitInfo`, `CrashReportBuilder.UncleanExitMessage` takes `exitReason`; so the Android reports in the window, 1.136.x/1.137.0, predate or may not carry it, re-read in item 1). The iOS half is not built: `CrashReportBuilder` line 88 puts MetricKit's last-day counts into the report at report time, and a later payload sends no follow-up (`git grep` for a follow-up found none). Items 1, 3 and 4 not started. Item 4 reads the new version after release; that is a read of own work, not a wait on a store, but if no release carries the fix within the slice, move it to a *Watch* line.*

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/**`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/Crashes/IosCrashHooks.cs`, `src/Shared/Sirous.Reading.Application/Crashes/**`, `tests/Shared/Shared.Tests/*Crash*Tests.cs`, plus the file the cause is found in

**Why:** The R2 crash store (`node tools/crashes/pull-crashes.mjs --app dino --from 2026-11-29 --to 2026-12-04 --channel store`, read 2026-12-09) holds 16 `unclean_exit` reports in that window, all "The run marker was left behind" with no stack: Android 14 (1.136.0: 9, 1.137.0: 3, 1.129.0: 1, 1.136.13: 1) and iOS 2 (both 1.136.5, build 20261122.101918, US phones):
- 2026-11-30 00:45Z, iOS 18, 4-6 GB RAM: the log ends with a finished read, Gallery, the grown-up gate, Gallery again and `[Purchases] products response: got=14 ...` at 00:42:34, then nothing.
- 2026-12-03 03:03Z, iOS 27, 8+ GB RAM: the log ends mid-read of a Russian pre-made-audio book (`premade clip plays (sentence 44)`), the same pages read twice.

The marker is cleared on `Window.Stopped` (`CrashReporter.cs:281`), so each was a death while the app was in the foreground. Apple has nothing for them: `python -I tools/crashes/pull-apple.py --app dino --builds 10` (2026-12-09) found 0 diagnostic signatures for the last 10 builds, and its 10 TestFlight crash submissions are all from before 2026-11-07. The reports carry no MetricKit exit counts (Slice 424 item 3), probably because the unclean-exit report is sent at the next launch, before MetricKit's daily payload arrives (likely, not shown).

## Item 1 findings (2026-12-10, 30 days, store channel)
- 52 reports: Android 49 (versions 1.118.0 to 1.137.8, 1.136.0 alone 25), iOS 3 (1.118.0, 1.136.5 twice). RAM band: 8+ 40, 6-8 9, 4-6 3. Last log line is in the reading/audio engine in 25, page navigation in 10, other/empty 17.
- Only the 8 reports from 1.136.13 on carry an exit reason (Slice 424), and every one is the Close case above (all CloseQuestionPage, then Gallery, on 8+ GB phones). The 44 without a reason cannot be told apart: some may be the same Close case (the 1.136.0 group is the biggest and predates 424), the 25 ending mid-audio are not.
- iOS 1.136.5: 2026-11-30 (iOS 18, 4-6 GB) the log ends after Gallery, the grown-up gate, Gallery and the Purchases products response, no book open; 2026-12-03 (iOS 27, 8+ GB) ends mid-read of the Russian pre-made-audio book, sentence 44. 2026-11-21 (1.118.0) has an empty tail. No common page or audio state; no MetricKit counts in any (they predate the follow-up).
- No common cause for the iOS deaths. Item 3's iOS part waits for the first follow-up report (Watch line below).

## Watch (both lines now live in `plan.md`, *Watch*)
- Watch: the first iOS follow-up (kind `unclean_followup`, message "Follow-up to the unclean exit of ...") after the release carrying this slice names memory limit, watchdog, bad access or abnormal; read with `pull-crashes.mjs --app dino`, then fix that cause in a new slice. Also watch whether Android reports on 1.137.9+ still show a reason other than the Close case.
- Watch (item 4): after the release, the `unclean_exit` count per 1,000 launches (follow-ups have their own kind, so they are never in it) on the new version via `analytics-query`, next to 1.136.5's.

## Work items
1. [x] (Read 2026-12-10, `pull-crashes.mjs --app dino --from 2026-11-10 --to 2026-12-10 --channel store`, full JSON; 52 `unclean_exit` reports: Android 49, iOS 3.) Read every `unclean_exit` report of the last 30 days on both platforms (the full JSON from R2, not the grouped listing) and list, per report, the last 10 log lines, the page, whether audio was playing and the RAM band; write the common pattern, if any, here.
2. [x] (Built 2026-12-10: iOS follow-up = `UncleanFollowUp` + `PendingCrashStore.NoteAwaitingExitCounts/TakeAwaitingExitCounts` + `CrashReporter.OnForegroundExitCounts`, called by `IosMetricSubscriber` with the `fg ...` counts only; the follow-up is its own kind `unclean_followup` (Worker `KINDS`, so the `unclean_exit` count never counts one death twice) whose message starts "Follow-up to the unclean exit of <minute>", no log tail; it is sent only when the payload's period ends after the dead launch began (otherwise the note waits for a later payload), and only while reporting is on. Android re-checked: `AndroidCrashHooks` + `AndroidExitText` are on `main` with tests in `UncleanExitFactsTests`; `UncleanFollowUpTests` covers the follow-up. iOS/Android heads not compiled here, owed to CI.) (Android half done by Slice 424, checked 2026-12-09; iOS follow-up open) When MetricKit's payload arrives after an unclean-exit report has already been sent, send its foreground abnormal-exit counts (memory limit, watchdog, bad access, abnormal) as a follow-up on that report, so the next iOS death says which kind it was. Android: attach `ApplicationExitInfo`'s reason for the last exit (API 30+) the same way. A unit test covers each.
3. [x] (The rest, the iOS deaths and the unexplained Android ones, moved to the first Watch line in `plan.md`. Part fixed 2026-12-10: the 8 Android reports that carry an exit reason (1.136.13 to 1.137.8) are all `ExitSelf, status 0, importance 100` with the log ending `page shown CloseQuestionPage`, `page left CloseQuestionPage`, `page shown GalleryPage`: the grown-up chose Close, `Application.Quit()` ended the process with no `Window.Stopped`, so the marker stayed and a false unclean exit was reported. Fix: `GalleryPage.CloseIfConfirmedAsync` calls `CrashReporter.MarkCleanExit()` before Quit; test `Clearing_the_run_marker_on_purpose_...`. The iOS deaths and the other Android ones are not explained, see the Watch line.) Fix the cause found in item 1 or 2. If neither names one, say so here with the evidence, and this item waits for the first report that carries an exit reason (a *Watch* line, not a wait).
4. [x] (Moved to the second Watch line in `plan.md`: it needs a release.) After release, the `unclean_exit` count per 1,000 launches on the new version is read with `analytics-query` and written here next to 1.136.5's. Not built in this slice: it is a *Watch* line, not a wait.

*Changed while building:*
- `src/Shared/Sirous.Reading.Application/Crashes/UncleanFollowUp.cs` (new): builds the follow-up (message "Follow-up to the unclean exit of <minute>; <counts>", no log tail, capped at 200 chars) and `PeriodCoversDeath`.
- `src/Shared/Sirous.Reading.Application/Crashes/PendingCrashStore.cs`: `NoteAwaitingExitCounts` / `TakeAwaitingExitCounts` (one note, max 2 days old, report stored without log tail).
- `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs`, `CrashReportBuilder.cs`: new kind `unclean_followup`; counts text for the follow-up without the "not this exit's cause" prefix.
- `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`: `OnForegroundExitCounts`, the note after an unclean-exit report, and `MarkCleanExit()`.
- `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/Crashes/IosCrashHooks.cs`: `IosMetricSubscriber` sends the follow-up with the payload's foreground counts and period end.
- `src/Dino/DinoReader.App/GalleryPage.xaml.cs`: `CloseIfConfirmedAsync` calls `CrashReporter.MarkCleanExit()` before `Application.Quit()` (Android Close no longer leaves the run marker).
- `worker/crashes.ts`, `worker/crashes.test.mjs`: `unclean_followup` added to `KINDS`.
- `tools/crashes/report.mjs`, `report.test.mjs`: the follow-up is shown on its `unclean_exit` line, not as its own group.
- `STORE.md`: crash-report kinds list names `unclean_followup`.
- `tests/Shared/Shared.Tests/Crashes/UncleanFollowUpTests.cs` (new).
- Checks run (`reviews/s571-suite.md`, after fix 2): Shared.Tests 1876 passed; DinoReader.Tests 6088 passed, 40 skipped; `tools/crashes` tests 67 pass; `worker/crashes.test.mjs` 30 pass; `Build-TestPackage.ps1 -App dino` exit 0; control-chars and line-endings checks exit 0. No device run.

#### Deploy order
The Worker (`worker/crashes.ts`) must be deployed, through the release pipeline only, before the app release that sends `unclean_followup`: an older Worker answers 400 for the new kind and the follow-up is dropped (the first report is unaffected).

#### Not yet verified
- The iOS follow-up end to end (a real death, MetricKit's payload arriving, the `unclean_followup` report reaching R2) is untested: it needs an iOS release and a death in the wild, see the first Watch line.
- [phone] The Close flow on an Android phone: Gallery, grown-up gate, Close, then the next launch sends no `unclean_exit` (no device run in this slice).
- [phone] The iOS MetricKit follow-up on an iPhone (a real foreground death, the payload arriving, `unclean_followup` in R2); no device run, and a death in the wild is needed.
- The `#if IOS` code (`CrashReporter.AwaitExitCounts`, `IosMetricSubscriber.SendFollowUp`) and the Android `GalleryPage` call were not compiled by this slice's build (Windows only); CI's iOS and Android jobs are the first compile. The Worker accepts the new kind only once deployed, so an app that sends it before that gets a 400 and the follow-up is dropped (the first report is unaffected).

#### From review
- review read: D:\ReadTheStupidText-worktrees\reviews\s571-high.md findings 7/7 "The follow-up goes out with the first MetricKit payload that has any foreground abnormal exit"
- review read: D:\ReadTheStupidText-worktrees\reviews\s571-medium.md findings 3/3 "The crash-report kinds list omits unclean_followup."
- Suite results: `reviews/s571-suite.md` (read; numbers in *Changed while building*).
- Review `reviews/s571-high.md` findings 1-7 applied, none skipped: follow-up needs a payload covering the death (1), counts text no longer says "not this exit's cause" (2), own kind `unclean_followup` instead of a second `unclean_exit` (3), Note before marker clear (4), no log tail in the note and note dropped when reporting is off (5), tests added (6), this section and the unticked item 3 (7).
- Review `reviews/s571-medium.md` findings 1 and 3 applied (report.mjs shows the follow-up on its `unclean_exit` line, not as its own group; STORE.md lists `unclean_followup`).
- Skipped #2 (`reviews/s571-medium.md`): "src/Shared/Sirous.Reading.Application/Crashes/UncleanFollowUp.cs:39, nit. PeriodCoversDeath is fed the dead launch's start, not its death time." - the death time is not known cheaply: the run marker is written when the app comes to the front, so no timestamp exists for when it died, and the log tail's last line would need parsing; the launch start is the safe lower bound (it can only add a payload that ended mid-run, whose counts still cover the launch).

## Follow-ups
- Live check 2026-12-11: `close-question-no-crash` passed on the S21 but covers the shelf Back, Close path only and does not assert a clean next launch. Needed: a flow for Gallery, grown-up gate, Close, then a relaunch with no `unclean_exit` (its own reviewed slice).
