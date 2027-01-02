### Slice 563 — Dino: closing the app with its own "Close?" question is reported as a crash
**Product:** Dino

*Plan-cleanup check 2027-01-02 (Watch line shared with Slice 571 item 3, stays unfired): `report.mjs -App dino -Since 2026-12-10` (42 reports) has no `close_question:confirm` in the saved pulls; `pull-crashes.mjs ... --to 2027-01-02 --channel store --kind unclean_followup` gives 0 reports. Seen outside the rule: three Android `unclean_exit`, 1.152.7, 2027-01-01 16:16Z, 17:20Z and 2027-01-02 10:10Z, all "UserRequested ... [FORCE STOP]", GalleryPage; likely test-phone force stops (the last matches the time of Slice 771's S21 run), so not the Close case.*

*Plan-cleanup check 2026-12-31 (Watch line shared with Slice 571 item 3, stays unfired): `report.mjs -App dino -Since 2026-12-10` (all pulls ran) holds no `close_question:confirm`; `pull-crashes.mjs ... --from 2026-12-10 --to 2026-12-31 --channel store --kind unclean_followup` gives 0 reports. Seen outside the rule: one Windows `unclean_exit`, store 1.150.11.0, 2026-12-31 03:41Z, last page RecordPage (cause not read).*

*Plan-cleanup check 2027-01-02: that Windows report's log tail was read. It ends at 03:40:35Z with the record page just shown for the third time, with no close or session-end line. Build 1.150.11 already clears the marker on an ordinary window close (`Window.Destroying`, Slice 720b), so a plain close is unlikely; a forced kill and a crash cannot be told apart from this log, and the Microsoft Store's own failure list was not read. Also seen, outside this slice: three Android store `unclean_exit` reports on 1.152.7 (2027-01-01 and 01-02) whose exit reason is `UserRequested` / `FORCE STOP`.*

*Built 2026-12-10, merged as PR #1804 (4bd334a1c); nothing left to verify on a device. Planned 2026-12-09 from the owner's day summary. Owner, 2026-12-09: "we need to add bugs in the slices for the findings ... I dont think we ahve anything for the crashes ... add them!" The design below was decided by the planning session, not by the owner.*

split-ok: Slices 563, 564 and 565 are three different bugs found in one day's data, in different code (crash reporting, the clip packs, the purchase clients); each is useful alone.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`, `tests/Shared/Shared.Tests/Crash*Tests.cs`, `.maestro/dino/close-question-no-crash.yaml` (new)

## Why

On 2026-12-09 the only Dino crash row (`app_crashes`, Android 1.136.0, Japan, kind `unclean_exit`) came from a new tablet whose
first launch (session `07a976689a539a6ec7437eb8cd592119`, Ninjalog `dino_usage`) ended at 184 s with `close_question:confirm`,
the grown-up pressing Back on the shelf and answering "yes, close". Its next launch (session `a10c54607b08ab7f19ff5af534d54fee`,
3 s) is the one that sent the report.

The code agrees (read 2026-12-09): the confirm calls `Application.Current?.Quit()` (`GalleryPage.xaml.cs:2421`), and the run
marker is cleared only by the window's `Stopped` event (`CrashReporter.cs:281`, `SetRunning(false)`). If the process ends before
`Stopped` arrives, the marker stays and the next launch reports an unclean exit. This is **likely, not proven**: item 1 proves
or disproves it. Slice 400's plan-cleanup checks counted 8 Android `unclean_exit` rows with no crash pair (2026-12-05 to
2026-12-08), so some of them may be this rather than real crashes.

## Work

- [x] 1. Proof first (counts and the Analytics Engine cross-check written below): read every Dino `unclean_exit` since 2026-11-27 from the crash store (`node tools/crashes/report.mjs -App dino -Since 2026-11-27`) and count those whose last page (Slice 424 item 4) is `CloseQuestionPage` or `GalleryPage` right after a `close_question:confirm` in Ninjalog. Write the counts here.
  Found 2026-12-10 (the command ran, exit 0): 33 Dino `unclean_exit` reports since 2026-11-27 (31 Android, 2 iOS), none paired with an Apple/Play crash, 10 Apple crashes with no report of ours. The reports' own "last page" field was set on only 8 of the 33, always `NavigationPage` (never `CloseQuestionPage`), so it cannot show this. The saved log tail can: in 8 of the 33 (Android, 2026-12-02 to 2026-12-08) the tail's last page lines are `page shown CloseQuestionPage`, `page left CloseQuestionPage`, `page shown GalleryPage`, i.e. the process ended on the shelf right after the question went away. A Stay answer leaves the same lines, so these 8 are "consistent with" our own Close, not proven; the Ninjalog `close_question:confirm` cross-check was not run here (needs the owner's analytics token via `analytics-query`). 2 more tails mention the question earlier in the run only. So up to 8 of 33 (about a quarter) of the reports may be our own Close.
  Cross-check, Analytics Engine read 2026-12-10: Android sessions with `close_question:confirm` since 2026-11-27: about 20 distinct sessions (22 weighted taps; question shown 73, cancel 28). Android `unclean_exit` reports: 31 weighted (+2 iOS). The same-device link cannot be made (no device id in either dataset), so the exact share of reports that were our own Close is not provable. Together with the 8 of 33 log tails ending in the close question, the fix removes that class; the Watch line below measures the result.
- [x] 2. Android: the confirmed close marks the run as ended (`MarkNotRunning` through a small public `CrashReporter` call) before `Quit()`, so our own close is never a crash. Done by Slice 571: `CrashReporter.MarkCleanExit()` called at `GalleryPage.xaml.cs:2422` directly before `Quit()`.
- [x] 3. Windows head: the same close path (Esc on the shelf, `GalleryPage.xaml.cs:1310`) gets the same call; check that the Windows head keeps a run marker at all, and write what was found.
  Found 2026-12-10: Esc on the shelf (`DinoKeyAction.AskToClose`) runs the same `CloseIfConfirmedAsync` (the only `Quit()` call), so it already carries the `MarkCleanExit()` call. The Windows head keeps a run marker: `App.xaml.cs:93` calls `CrashReporter.AttachTo(window)` on every head, `Activated` writes `running.marker` and `Stopped` clears it (shared code, no `#if`). Nothing more to change.
- [x] 4. iOS: there is no Back button and no `Quit()` on iOS (git grep 2026-12-09 finds the one call above), so nothing changes there. Check this again at build time and write the grep result here; a new iOS close path gets the same call.
  Grep 2026-12-10, `git grep -n "Quit()\|exit(\|Environment.Exit\|Terminate" -- src/Dino src/Shared/Sirous.Reading.Mobile.Shared`: only `GalleryPage.xaml.cs:2423` (`Application.Current?.Quit()`, behind the Close question, which iOS never shows) and `CrashTestHook.cs:108` (`Environment.Exit`, the Debug kill hook that must leave the marker). No new iOS close path; nothing changes.
- [x] 5. A unit test: a confirmed close leaves no run marker, and the next start reports no unclean exit. Already proven by Slice 571's `UncleanFollowUpTests.Clearing_the_run_marker_on_purpose_reads_as_a_clean_exit_at_the_next_start` (marker written, `MarkNotRunning`, `TakeUncleanExit()` is null), with `Close_marks_a_clean_exit_directly_before_Quit_and_the_marker_goes_last` pinning the call order; no new test.
- [x] 6. A scripted flow `close-question-no-crash.yaml`: Back on the shelf, confirm, start again, and expect the Debug `closing on purpose, run marker cleared` line. Written `.maestro/dino/close-question-no-crash.yaml`. The flow itself asserts only that the close path ran (`closing on purpose`; absent on a pre-571 build); it does not assert the restart's clean exit, because the harness only has `expect-log` (whole log, no must-not-appear marker, no per-start split). No src change: no new note was added to `CrashReporter.cs`.
  Device run 2026-12-10, S21 over USB: `run-flows.ps1 -App dino -Flow close-question-no-crash -Install -Budget 10` PASS in 30.5 s. Logcat read by hand after the confirmed Close and the relaunch: `closing on purpose, run marker cleared` (pid 4773) and no `unclean exit` line on the restart (pid 5137). That second part was read from the log, not asserted by the flow.

## Built

2026-12-10. No src change in this slice (Slice 571 built the fix: items 2 to 5). This slice added the flow `.maestro/dino/close-question-no-crash.yaml`, the written proofs (items 1, 3, 4, 5) and the device run (item 6).

## Not yet verified

- [agent] The changed `close-question-no-crash` flow (Slice 595 item 21: it now also asserts no `unclean exit` line on the restart) has not run on a device.

## Verification

- Item 5 passes and the item 6 flow's `closing on purpose` line is read; since Slice 595 item 21 the flow also fails on an `unclean exit` line (`expect-no-log`); `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`.
- *Watch* (Outstanding work, not this slice): after a release with this fix reaches users, Android `unclean_exit` rows whose last page is the close question drop to zero.

#### From review

Findings files: `D:\ReadTheStupidText-worktrees\reviews\s563-high.md` and `D:\ReadTheStupidText-worktrees\reviews\s563-medium.md`.

review read: reviews/s563-high.md findings 5/5 "Flow can pass without proving the restart saw a clean exit."
review read: reviews/s563-medium.md findings 4/4 "The flow cannot fail on the bug it is named for."

- Skipped #5 (`reviews/s563-high.md`): "`MarkCleanExit()` clears the marker before `Quit()`." - pre-existing from Slice 571, not made worse here; the caller said to skip it.
- Skipped #1 (`reviews/s563-medium.md`): "The flow cannot fail on the bug it is named for." - the harness has only `expect-log` (whole log, no must-not-appear marker, no per-start split); not inventing harness features. The restart's clean exit was then read by hand from logcat in the 2026-12-10 device run (item 6).
