### Slice 651 — Dino iOS: the Record intro does not leave after the tap, sideways

**Product:** Dino

*Status: planned (Slice 561 batch 12, item 9 of its new-slices list; likely an app bug, unconfirmed).*

*Plan-cleanup check 2026-12-15 (verdict: keep open, both items are the slice's own work, no outside wait).* Live reads: `gh run list --workflow=dinoreader-ios-sim` shows the newest run 49630477466 (sha 9c25f7592, 19:42 UTC) and the four before it all `failure`, so item 1 is still open. Slice 652's flow changes (`openLink` replaced by launch arguments, a second Start tap, a 90 s wait; commits 11e5bfc79, 6e51a866a, dca488e5a, 79b69ea21) are on `origin/main` and did not fix it: in run 49627710704 two taps on `RecordIntroStart` after the turn back to portrait leave the intro up and no `[Record]` line reaches the log (652 file, "Hand-over to Slice 651"), so the `openLink` part of the first paragraph is done. Suspect, unproven: `RecordIntroPage.cs` `StartAsync` (line 963) running through `_busy` (`BusyGuard`, line 73). Item 2's "Android shows the same" is unproven: no Android run or log is cited; check it only after item 1 names the cause.

*Plan-cleanup check 2026-12-16 (verdict: keep open, no change to the work).* Live read: `gh run list --workflow=dinoreader-ios-sim` shows three newer runs (49655704929, 49663133621, 49667454904, the last 2026-12-15 22:50 UTC) all `failure`; no commit has touched `RecordIntroPage.cs` or `ios-landscape-record.yaml` since 79b69ea21. In 49667454904 the failed steps are "Subscription flip verdict" and the final gate, so that run may be failing on another flow; whether `ios-landscape-record` still fails there was not read from the log. Item 1 stays open, item 2 stays unproven.

*Plan-cleanup check 2026-12-16 later (verdict: keep open).* Live read: the three newest `dinoreader-ios-sim` runs (49685624548, 49688136916, 49692320135, newest 2026-12-16 01:23 UTC, sha 61ecd751a) are all `failure`; in 49692320135 only the "Subscription flip verdict" step failed, and `gh run view 49692320135 --log` holds no line naming `ios-landscape-record` or `RecordPageWords`, so the log gives no verdict for this flow (it may not run in that batch). `git log origin/main -- RecordIntroPage.cs ios-landscape-record.yaml` still ends at 79b69ea21. No new fact: item 1 open (run the flow alone and read its Maestro output), item 2 unproven.

After the tap on `RecordIntroStart` the intro did not leave: `ios-landscape-record` failed on `RecordPageWords` not visible in runs 49440974697 and 49450801677 (205 s). Screenshots: draft release `ios-sim-shots-dino-49450801677-1`. The flow also still opens its hooks by `openLink`; use launch arguments.

## Work items

- [ ] 1. Find the cause (app or flow) from the run's log and shots, then fix it. Verify: `ios-landscape-record` passes on the simulator and logs `[Record] open mode=PerCharacter`.
- [ ] 2. Android shows the same: the Record page opens sideways from the intro. Verify: an emulator run.

**Touches:** `src/Dino/DinoReader.App/` (Record pages), `.maestro/dino/ios-landscape-record.yaml`
