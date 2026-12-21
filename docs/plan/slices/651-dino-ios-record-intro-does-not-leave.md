### Slice 651 — Dino iOS: the Record intro does not leave after the tap, sideways

**Product:** Dino

*Status: built 2026-12-21 (part 5): item 1 passed on the iOS simulator (run 50749100031), item 2 checked on the Android emulator (no bug there); merged (#2134, #2138, #2315, #2316, #2322). Slice 561 batch 12, item 9 of its new-slices list.*

*Claim note (part 2):* PR #2134 added the diagnostics first; this branch runs `ios-landscape-record`, reads the missing marker and fixes it.

*Status note (2026-12-21, part 4):* part 4 hops `IosTextMeasurer.Width` to the UI thread (see *Built (part 4)*) and awaits an iOS simulator rerun of `ios-landscape-record`; items 1 and 2 stay unticked.

*Claim note (part 5):* run 50749100031 (sha d7371187a) passed ios-landscape-record with [Record] open mode=PerCharacter; this branch ticks item 1 and runs the Android emulator check for item 2.

*Plan-cleanup check 2026-12-15 (verdict: keep open, both items are the slice's own work, no outside wait).* Live reads: `gh run list --workflow=dinoreader-ios-sim` shows the newest run 49630477466 (sha 9c25f7592, 19:42 UTC) and the four before it all `failure`, so item 1 is still open. Slice 652's flow changes (`openLink` replaced by launch arguments, a second Start tap, a 90 s wait; commits 11e5bfc79, 6e51a866a, dca488e5a, 79b69ea21) are on `origin/main` and did not fix it: in run 49627710704 two taps on `RecordIntroStart` after the turn back to portrait leave the intro up and no `[Record]` line reaches the log (652 file, "Hand-over to Slice 651"), so the `openLink` part of the first paragraph is done. Suspect, unproven: `RecordIntroPage.cs` `StartAsync` (line 963) running through `_busy` (`BusyGuard`, line 73). Item 2's "Android shows the same" is unproven: no Android run or log is cited; check it only after item 1 names the cause.

*Plan-cleanup check 2026-12-16 (verdict: keep open, no change to the work).* Live read: `gh run list --workflow=dinoreader-ios-sim` shows three newer runs (49655704929, 49663133621, 49667454904, the last 2026-12-15 22:50 UTC) all `failure`; no commit has touched `RecordIntroPage.cs` or `ios-landscape-record.yaml` since 79b69ea21. In 49667454904 the failed steps are "Subscription flip verdict" and the final gate, so that run may be failing on another flow; whether `ios-landscape-record` still fails there was not read from the log. Item 1 stays open, item 2 stays unproven.

*Plan-cleanup check 2026-12-16 later (verdict: keep open).* Live read: the three newest `dinoreader-ios-sim` runs (49685624548, 49688136916, 49692320135, newest 2026-12-16 01:23 UTC, sha 61ecd751a) are all `failure`; in 49692320135 only the "Subscription flip verdict" step failed, and `gh run view 49692320135 --log` holds no line naming `ios-landscape-record` or `RecordPageWords`, so the log gives no verdict for this flow (it may not run in that batch). `git log origin/main -- RecordIntroPage.cs ios-landscape-record.yaml` still ends at 79b69ea21. No new fact: item 1 open (run the flow alone and read its Maestro output), item 2 unproven.

*Plan-cleanup check 2026-12-18 (verdict: keep open, own work only, no outside wait).* Live reads: `gh pr view 2138` MERGED 2026-12-17 18:00 UTC (cf77df89d, the Start-tap diagnostics, is the newest commit on `RecordIntroPage.cs` and the flow); `gh run list --workflow=dinoreader-ios-sim` newest run is 50101512679 (2026-12-17 16:29 UTC, before that merge), so no run has yet read the new `[Record] intro` lines. Next step due (not done here, read-only check): dispatch `dinoreader-ios-sim` with `flows=.maestro/dino/ios-landscape-record.yaml` on `main` and read the printed `[Record] intro` lines. Item 1 open, item 2 unproven (needs item 1's cause).

After the tap on `RecordIntroStart` the intro did not leave: `ios-landscape-record` failed on `RecordPageWords` not visible in runs 49440974697 and 49450801677 (205 s). Screenshots: draft release `ios-sim-shots-dino-49450801677-1`. The flow also still opens its hooks by `openLink`; use launch arguments.

## Work items

- [x] 1. Find the cause (app or flow) from the run's log and shots, then fix it. Verify: `ios-landscape-record` passes on the simulator and logs `[Record] open mode=PerCharacter`. (Cause: `UIKitThreadAccessException`, fixed in parts 3 and 4; passed in run 50749100031.)
- [x] 2. Android shows the same: the Record page opens sideways from the intro. Verify: an emulator run. (Android never showed the bug; the emulator run passes, see *Built (part 5)*.)

**Touches:** `src/Dino/DinoReader.App/` (Record pages), `.maestro/dino/ios-landscape-record.yaml`

## Built (item 1, first step: name the cause)

Read live from run 49627710704 (`gh run view --log`) and its shots `ios-sim-shots-dino-49627710704-1`:

- The flow already uses launch arguments (no `openLink`); both taps on `RecordIntroStart` after the turn back to portrait complete, then `RecordPageWords` never shows (259 s).
- The final shot (step 022, after 90 s) shows the intro upright and complete: no wait overlay, no alert, all five characters ticked, Start enabled (hierarchy `enabled: true`, bounds [14,742][376,794], the same place as in the shot). So the button was where Maestro tapped and nothing covered it.
- The app's `Library/test-hook.log` of that run holds `HOOK ...` and `[Reorder]` lines but no `[Record] open` line; `RecordPage.Load` writes that line before it pushes, so the tap never got as far as `RecordPage.Load`.
- No log line exists between the tap and `RecordPage.Load` (`StartAsync`, the cut, `OpenRecordPageAsync`'s silent `NavigationStack` return, `Taps.RunAsync` swallowing an exception into a counter), and no earlier iOS simulator run reached the Record page by this Start button either, so the cause (a tap that never reaches the handler, a dropped busy tap, a failed cut, the silent stack return, or a swallowed exception) is **not yet named from a log**. Nothing in the app was changed to "fix" an unproven cause.
- Added instead (Debug-only, `TestHookLog`): `[Record] intro Start tapped busy=... mode=... ticked=... resume=...` on entry to `StartAsync` (busy=True means `BusyGuard` dropped it), `[Record] intro pieces cut count=N`, `[Record] intro not on the navigation stack: Record page not pushed`, and `[Tap] failed <Exception>: <message>` in `Taps.Report`. `ios-landscape-record.yaml` expects the first two, so the "Check the expect-log markers" step of the next `dinoreader-ios-sim` run names how far the tap got. Next step: run the flow, read which marker is missing, then fix that.

**Part 2, step 1 (resume note of run 50101512679; the cause is still not named, items 1 and 2 stay unticked):**

- `RecordIntroPage.cs` `StartAsync`, all inside `#if DEBUG` (Release compiles the old line only): `[Record] intro guarded work started` at the start of the work inside `BusyGuard` (a dropped tap shows `intro Start tapped busy=True` and no such line), `[Record] intro pieces cut starting` and `[Record] intro pieces cut returned` around the cut, and `[Record] intro pieces cut threw <Type>: <message>` from the new Debug-only `PiecesLoggedAsync` (rethrows unchanged).
- `dinoreader-ios-sim.yml`, step "Check the expect-log markers": after the marker check it prints every whole `[Record] intro` line from `Library/test-hook.log` (so the `busy=` value of `intro Start tapped` is in the log), or says there is no such line or no log.
- Checks: Shared and Dino test projects pass; Android Debug and Release builds 0 errors; `Build-TestPackage.ps1 -App dino` built the Windows MSIX (key f0ec4604af81). No iOS compile or simulator run possible here. Next: rerun `ios-landscape-record` and read those lines.

*Changed while building:* the first review found `IntroLog` (`RecordIntroPage.cs`) outside `#if DEBUG` while `TestHookLog` exists only under `#if DEBUG`, which breaks the Release build; `IntroLog` and its three call sites are now inside `#if DEBUG`.

*Checks:* `651-suite.md`: Shared 1886 pass; Dino 6351 pass, 46 skipped; Android Debug and Release builds 0 errors. No iOS compile or simulator run was possible on this PC.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/651-medium.md findings 3/3 "has no expect-log marker; absence of"
- Applied #1 (`reviews/651-medium.md`): important, `IntroLog` outside `#if DEBUG` broke Release; fixed.
- #2 (`reviews/651-medium.md`): the two new expect-log lines are not read by `dinoreader-ios-sim.yml`; recorded under *Not yet verified*, no code change.
- Skipped #3 (`reviews/651-medium.md`): "has no expect-log marker" - a not-on-stack marker in the expect-log list would fail a run that passes, because that line is a failure marker.
- review read: D:/ReadTheStupidText-worktrees/reviews/651-review2-medium.md findings 0/0 "- Release: IntroLog and all 3 call sites are inside `#if DEBUG`" (second pass on the fix: no findings).

## Review (part 2, step 1)

- `D:/ReadTheStupidText-worktrees/reviews/651-p2-medium.md`: 0 important findings, 2 small. No second review was needed (no important finding).
- `D:/ReadTheStupidText-worktrees/reviews/651-p2-suite.md`: suite run, Shared 1886 pass; Dino 6476 pass, 46 skipped.

#### From review (part 2, step 1)

- review read: D:/ReadTheStupidText-worktrees/reviews/651-p2-medium.md findings 2/2 "Debug takes PiecesLoggedAsync, Release calls PiecesUnderWaitAsync directly"
- Skipped #1 (`reviews/651-p2-medium.md`): "The new `[Record] intro` dump is at the end of the expect-log step" - the early exits before it fire only when there is no data or no markers, so the dump prints whenever there is something to print.
- Accepted #2 (`reviews/651-p2-medium.md`): "Release-only causes are not covered by the logs" - Debug takes `PiecesLoggedAsync`, Release calls the cut directly; simulator runs are Debug builds, so no change; remove the `#if` blocks once the cause is found.

## Built (part 3: the cause, named and fixed in code)

- Cause, read from iOS simulator run 50719471170: `[Record] intro pieces cut threw UIKitThreadAccessException`. The cut's `IosTextMeasurer` was built inside `Task.Run`, and iOS only allows its UIKit objects on the UI thread.
- Fix: `RecordPieces.cs` `MeasurerOnMainThread` builds the `PlatformTextMeasurer` on the UI thread (`src/Dino/DinoReader.App/RecordPieces.cs:129-132`); the measuring stays on the worker. Same helper on Android, iOS and Windows.
- Checks: `reviews/651-p3-suite.md` (suite run): Shared pass; Dino 6654 pass, 452 fail only because the private `content/dino` store is missing here; Android Debug build 0 errors. No iOS compile or simulator run was possible on this PC.
- Items 1 and 2 stay unticked: the fix is not yet proven on the simulator, and Android is unproven.

## Built (part 4: the width call hops to the UI thread)

- Cause (run 50728131690): after part 3 the constructor ran on the UI thread, but `IosTextMeasurer.Width` still called UIKit's `NSString.GetSizeUsingAttributes` from the cut's worker thread and threw `UIKitThreadAccessException`.
- Fix: `Width` in `src/Dino/DinoReader.App/Platforms/iOS/IosTextMeasurer.cs` measures directly when `MainThread.IsMainThread`, else `MainThread.InvokeOnMainThreadAsync(() => Measure(text)).GetAwaiter().GetResult()`. The `_gate` lock is taken only inside `Measure` (on the UI thread), never while a worker waits for the UI thread, so there is no lock-order deadlock. `Dispose` is unchanged. Part 3's `MeasurerOnMainThread` stays (the constructor still needs the UI thread).
- Cost: one UI-thread hop per `Width` call (many per cut); the Record intro already shows its wait overlay. Not batched, kept simple. If the simulator run is too slow, batch per page.
- Checks: Android Debug build only (iOS cannot compile on this PC). Items 1 and 2 stay unticked until the simulator flow logs `[Record] intro pieces cut returned` and `[Record] open mode=PerCharacter`.

## Review (part 4)

- `D:/ReadTheStupidText-worktrees/reviews/651-p4-medium.md`: 0 important findings, 4 small (per-word UI hop cost, possible UI-wait deadlock none found, stale comment `RecordPieces.cs:128` about measuring on the worker, disposed measurer still hops); none fixed. No second review was needed (no important finding).
- `D:/ReadTheStupidText-worktrees/reviews/651-p4-suite.md`: suite run, Shared 1886 pass; Dino 6654 pass, 452 fail only from the missing private `content/dino` store.

#### From review (part 4)

- review read: D:/ReadTheStupidText-worktrees/reviews/651-p4-medium.md findings 4/4 "Width hops to UI thread once per word"
- Skipped #1 (`reviews/651-p4-medium.md`): "Width hops to UI thread once per word" - small, not fixed; the fix works (no `UIKitThreadAccessException`); batching per page only if the simulator run is too slow (see *Not yet verified*).
- Skipped #2 (`reviews/651-p4-medium.md`): "deadlock risk if the UI thread ever waits on the cut" - small, not fixed; the reviewer found no such wait in the cut path, and `RecordPieces.MeasurerOnMainThread` already uses the same pattern.
- Skipped #3 (`reviews/651-p4-medium.md`): "Comment says" the measuring runs on the worker, now stale (`RecordPieces.cs:128`) - small, not fixed; a stale comment only, in a file outside this diff.
- Skipped #4 (`reviews/651-p4-medium.md`): "Disposed measurer still queues a UI hop" - small, not fixed; it returns 0 after the hop, no wrong behaviour.

## Review (part 3)

- `D:/ReadTheStupidText-worktrees/reviews/651-p3-medium.md` and `D:/ReadTheStupidText-worktrees/reviews/651-p3-medium-2.md`: 0 important findings, 2 small. No second review was needed (no important finding). The first file notes the code-review fork was not run (a 9-line hunk read by hand); the second ran the fork.

#### From review (part 3)

- review read: D:/ReadTheStupidText-worktrees/reviews/651-p3-medium.md findings 1/1 "sync-over-async GetResult on the worker"
- review read: D:/ReadTheStupidText-worktrees/reviews/651-p3-medium-2.md findings 2/2 "blocking GetAwaiter().GetResult() on the UI thread"
- Skipped #1 (`reviews/651-p3-medium.md`): "sync-over-async GetResult on the worker" - small; all callers await the cut, so nothing blocks the UI thread and it cannot deadlock today.
- Skipped #1 (`reviews/651-p3-medium-2.md`): "blocking GetAwaiter().GetResult() on the UI thread" - small; same reason, every call site awaits it.
- Skipped #2 (`reviews/651-p3-medium-2.md`): "the extra hop is redundant" - small; on Windows `WindowsTextMeasurer` already hops, so the second hop is harmless, and one shared helper keeps all three platforms alike.

## Built (part 5: the checks)

- Item 1: iOS simulator run 50749100031 (`workflow_dispatch`, sha d7371187a, includes part 4) ran `ios-landscape-record`: `FLOW PASS .maestro/dino/ios-landscape-record.yaml (194 s)`. Log: `[Record] intro pieces cut returned`, `[Record] intro pieces cut count=48`, `[Record] open mode=PerCharacter pieces=48 start=0 listening=False`; the expect-log step printed `LOG MARKER FOUND: [Record] open mode=PerCharacter`. Cause was `UIKitThreadAccessException` (parts 3 and 4).
- Item 2: Android emulator-5554 (RTST_Test), `run-flows.ps1 -App dino -Flow record-per-character,record-page-shows-words -NoBuild`: both PASS (148.0 s and 52.5 s); logcat shows `[Record] open mode=PerCharacter pieces=23` and `pieces=44`. Android never showed the bug (the cause was iOS-only UIKit threading); no change needed.
- The Debug-only `#if DEBUG` logging stays as is. Follow-up (small, optional): remove the Debug-only `[Record] intro` diagnostics and `PiecesLoggedAsync` `#if` blocks once the owner is happy.

## Review (part 5)

Docs only, no code changed: no review.

#### Not yet verified
- The iOS compile and the simulator run of part 2 step 1 cannot run on this PC; they run after merge by dispatching `dinoreader-ios-sim` with `flows=.maestro/dino/ios-landscape-record.yaml` on `main`.
- No iOS compile or simulator run was possible on this PC; the iOS side of the diagnostics has never been compiled or run.
- The expect-log lines added to `ios-landscape-record.yaml` are not read by `dinoreader-ios-sim.yml` (it drops them, per the flow file header), so CI gives no regression protection from them (review #2).
- None new from part 5: items 1 and 2 were run (see *Built (part 5)*). The older lines above about parts 2 and 4 are superseded by run 50749100031.
