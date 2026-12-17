### Slice 651 — Dino iOS: the Record intro does not leave after the tap, sideways

**Product:** Dino

*Status: in progress (PR #2134 adds Debug-only diagnostics only; item 1's cause is not named, item 2 not started; merging that PR does not complete the slice, the row stays planned). Slice 561 batch 12, item 9 of its new-slices list; likely an app bug, unconfirmed.*

*resume:* after the merge, dispatch `dinoreader-ios-sim` with `ios-landscape-record`, read which marker is missing (or the `[Tap] failed` line) in `Library/test-hook.log`, name the cause and fix it. Check item 2 (Android) only after the cause is named.
*resume:* 2026-12-17 16:29 UTC, run 50101512679 (`flows=.maestro/dino/ios-landscape-record.yaml`, main 33acbb4ff): the app ran (0 crash reports) and the simulator booted. Maestro failed on `id: RecordPageWords is visible` (16:53 and again 17:01). Markers: `[Record] intro Start tapped` FOUND; `[Record] intro pieces cut` and `[Record] open mode=PerCharacter` MISSING; `[Record] intro not on the navigation stack` and `[Tap] failed` absent. So the tap reaches `StartAsync` (`RecordIntroPage.cs` line 966) but never gets past `PiecesUnderWaitAsync` (line 972) / the busy guard: either `BusyGuard.RunAsync` dropped it (busy=True, then nothing else is logged) or `PiecesAsync` hangs or throws inside the guard with no catch line. The workflow's marker step only greps the marker text, so the `busy=` value was not read (full log: not kept). Next: (1) add Debug-only `IntroLog` lines inside the guarded work at its start (so a dropped tap is told apart from a started one) and before and after `PiecesAsync`, plus one for an exception from it; (2) make `dinoreader-ios-sim.yml` print the whole `intro Start tapped` line (the value of `busy=`), not only the marker; (3) rerun this one flow, then fix the named step. Earlier failed runs: 49950983231 (flow step: "Device A916FD44-... was requested, but it is not connected", app never ran, 0 of the 5 markers) and 49953190338 (`xcrun simctl install` failed, Mach error -308 "server died") both failed on the macOS simulator before the app ran, so no cause is named and no app code changed. Next: dispatch `dinoreader-ios-sim` again with `flows=.maestro/dino/ios-landscape-record.yaml` on `main` (about 25 min); if the simulator fails again at boot or install, look at `ios-sim-boot.sh` and its retry, then read `[Record] intro Start tapped`, `intro pieces cut`, `[Tap] failed` in `Library/test-hook.log` and fix that step.

*Claim note (part 2):* PR #2134 added the diagnostics first; this branch runs `ios-landscape-record`, reads the missing marker and fixes it.
*resume:* after the merge, dispatch `dinoreader-ios-sim` with `ios-landscape-record`, read which marker is missing (or the `[Tap] failed` line) in `Library/test-hook.log`, name the cause and fix it. Check item 2 (Android) only after the cause is named. The sim job's "not connected / not booted" start failure (boot wait and one retry of the flow) is Slice 660 item 10 (`docs/plan/slices/660-*.md`), not this slice: a dispatch that loses its run to it is rerun, not read as this bug.

*Plan-cleanup check 2026-12-15 (verdict: keep open, both items are the slice's own work, no outside wait).* Live reads: `gh run list --workflow=dinoreader-ios-sim` shows the newest run 49630477466 (sha 9c25f7592, 19:42 UTC) and the four before it all `failure`, so item 1 is still open. Slice 652's flow changes (`openLink` replaced by launch arguments, a second Start tap, a 90 s wait; commits 11e5bfc79, 6e51a866a, dca488e5a, 79b69ea21) are on `origin/main` and did not fix it: in run 49627710704 two taps on `RecordIntroStart` after the turn back to portrait leave the intro up and no `[Record]` line reaches the log (652 file, "Hand-over to Slice 651"), so the `openLink` part of the first paragraph is done. Suspect, unproven: `RecordIntroPage.cs` `StartAsync` (line 963) running through `_busy` (`BusyGuard`, line 73). Item 2's "Android shows the same" is unproven: no Android run or log is cited; check it only after item 1 names the cause.

*Plan-cleanup check 2026-12-16 (verdict: keep open, no change to the work).* Live read: `gh run list --workflow=dinoreader-ios-sim` shows three newer runs (49655704929, 49663133621, 49667454904, the last 2026-12-15 22:50 UTC) all `failure`; no commit has touched `RecordIntroPage.cs` or `ios-landscape-record.yaml` since 79b69ea21. In 49667454904 the failed steps are "Subscription flip verdict" and the final gate, so that run may be failing on another flow; whether `ios-landscape-record` still fails there was not read from the log. Item 1 stays open, item 2 stays unproven.

*Plan-cleanup check 2026-12-16 later (verdict: keep open).* Live read: the three newest `dinoreader-ios-sim` runs (49685624548, 49688136916, 49692320135, newest 2026-12-16 01:23 UTC, sha 61ecd751a) are all `failure`; in 49692320135 only the "Subscription flip verdict" step failed, and `gh run view 49692320135 --log` holds no line naming `ios-landscape-record` or `RecordPageWords`, so the log gives no verdict for this flow (it may not run in that batch). `git log origin/main -- RecordIntroPage.cs ios-landscape-record.yaml` still ends at 79b69ea21. No new fact: item 1 open (run the flow alone and read its Maestro output), item 2 unproven.

After the tap on `RecordIntroStart` the intro did not leave: `ios-landscape-record` failed on `RecordPageWords` not visible in runs 49440974697 and 49450801677 (205 s). Screenshots: draft release `ios-sim-shots-dino-49450801677-1`. The flow also still opens its hooks by `openLink`; use launch arguments.

## Work items

- [ ] 1. Find the cause (app or flow) from the run's log and shots, then fix it. Verify: `ios-landscape-record` passes on the simulator and logs `[Record] open mode=PerCharacter`.
- [ ] 2. Android shows the same: the Record page opens sideways from the intro. Verify: an emulator run.

**Touches:** `src/Dino/DinoReader.App/` (Record pages), `.maestro/dino/ios-landscape-record.yaml`

## Built (item 1, first step: name the cause)

Read live from run 49627710704 (`gh run view --log`) and its shots `ios-sim-shots-dino-49627710704-1`:

- The flow already uses launch arguments (no `openLink`); both taps on `RecordIntroStart` after the turn back to portrait complete, then `RecordPageWords` never shows (259 s).
- The final shot (step 022, after 90 s) shows the intro upright and complete: no wait overlay, no alert, all five characters ticked, Start enabled (hierarchy `enabled: true`, bounds [14,742][376,794], the same place as in the shot). So the button was where Maestro tapped and nothing covered it.
- The app's `Library/test-hook.log` of that run holds `HOOK ...` and `[Reorder]` lines but no `[Record] open` line; `RecordPage.Load` writes that line before it pushes, so the tap never got as far as `RecordPage.Load`.
- No log line exists between the tap and `RecordPage.Load` (`StartAsync`, the cut, `OpenRecordPageAsync`'s silent `NavigationStack` return, `Taps.RunAsync` swallowing an exception into a counter), and no earlier iOS simulator run reached the Record page by this Start button either, so the cause (a tap that never reaches the handler, a dropped busy tap, a failed cut, the silent stack return, or a swallowed exception) is **not yet named from a log**. Nothing in the app was changed to "fix" an unproven cause.
- Added instead (Debug-only, `TestHookLog`): `[Record] intro Start tapped busy=... mode=... ticked=... resume=...` on entry to `StartAsync` (busy=True means `BusyGuard` dropped it), `[Record] intro pieces cut count=N`, `[Record] intro not on the navigation stack: Record page not pushed`, and `[Tap] failed <Exception>: <message>` in `Taps.Report`. `ios-landscape-record.yaml` expects the first two, so the "Check the expect-log markers" step of the next `dinoreader-ios-sim` run names how far the tap got. Next step: run the flow, read which marker is missing, then fix that.

*Changed while building:* the first review found `IntroLog` (`RecordIntroPage.cs`) outside `#if DEBUG` while `TestHookLog` exists only under `#if DEBUG`, which breaks the Release build; `IntroLog` and its three call sites are now inside `#if DEBUG`.

*Checks:* `651-suite.md`: Shared 1886 pass; Dino 6351 pass, 46 skipped; Android Debug and Release builds 0 errors. No iOS compile or simulator run was possible on this PC.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/651-medium.md findings 3/3 "has no expect-log marker; absence of"
- Applied #1 (`reviews/651-medium.md`): important, `IntroLog` outside `#if DEBUG` broke Release; fixed.
- #2 (`reviews/651-medium.md`): the two new expect-log lines are not read by `dinoreader-ios-sim.yml`; recorded under *Not yet verified*, no code change.
- Skipped #3 (`reviews/651-medium.md`): "has no expect-log marker" - a not-on-stack marker in the expect-log list would fail a run that passes, because that line is a failure marker.
- review read: D:/ReadTheStupidText-worktrees/reviews/651-review2-medium.md findings 0/0 "- Release: IntroLog and all 3 call sites are inside `#if DEBUG`" (second pass on the fix: no findings).

#### Not yet verified

- No iOS compile or simulator run was possible on this PC; the iOS side of the diagnostics has never been compiled or run.
- The expect-log lines added to `ios-landscape-record.yaml` are not read by `dinoreader-ios-sim.yml` (it drops them, per the flow file header), so CI gives no regression protection from them (review #2).
- [phone] Item 1: `ios-landscape-record` on the iOS simulator with these log lines (the cause is read from the run, then fixed). Not run here: no Mac, and device runs come after review.
- Item 2 (Android): not started; it waits for item 1's cause. By code reading the Android path shares `RecordIntroPage.StartAsync`, so the new lines also show there on an emulator run (`record-page-shows-words.yaml` taps the same button).
