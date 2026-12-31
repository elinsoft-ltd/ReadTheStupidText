### Slice 788: Dino on Windows: a book moved in reorder mode never disappears

**Product:** Dino

*In progress (2026-12-31): claimed, branch `feat/s788`.*

*Plan-cleanup check 2026-12-31 (origin/main 4c07268b8): keep open, not started, no claim PR, no outside wait (the picker holds it only behind 771a in the order). Confirmed: the tag `dino-v1.150.16` code lines; `origin/main` still hides the cover (`ShelfReorderView.cs:712`) and shows it again only in `EndDrag` (:932); the owner PC's `shelf-order.json` (5 ids) and log visit 01:39:07 to 01:39:23; no Windows `reorder_*` row in 14 days (Android and iOS have rows; Windows sends other events). Added for Work 3: that visit's session (1.150.16) has sent rows seq 1-5 and 8-12, received 01:38:17 and 01:40:29, none of them a reorder event. Touches corrected: a new event name also needs the Worker's list (`worker/events/dino.ts`) and `UiUsage.cs`, and the VM check lives in `tools/desktop-vm/checks/`.*

**Touches:** `worker/events/dino.ts` (under 10 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 10 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 80 lines), `src/Dino/DinoReader.App/ShelfTileSync.cs` (under 40 lines, only if item 1 points there), `src/Dino/DinoReader.Core/ReorderUsage.cs` (over 20 lines: holds `ShelfCoverGuard`) and `src/Dino/DinoReader.Core/UsageEvent.cs` (under 10 lines), `docs/analytics/events.md` (own rows), `tools/desktop-vm/checks/*reorder*` (one reorder check), `tests/Dino/DinoReader.Tests/*Reorder*` (over 20 lines), `.claude/test-map.json` (under 10 lines: the new test class in `dino-scanners`)

**Untried:** the exact drag that loses a book; see Work item 1.

**Analytics:** `reorder_entered`, `reorder_moved`, `reorder_left` must arrive from Windows (none did in 14 days); new `reorder_cover_restored` (no detail, no book): a drag ended without its normal end and the cover had to be shown again.

## Why

Owner, 2026-12-31, on their Windows PC with 1.150.16 (Slice 665 check): "it fucked up. moving them made the bookd disapear!"

## What is known (read 2026-12-31)

- No book is lost: all 5 books are on the owner's disk and `shelf-order.json` holds the same 5 ids. The app log has one reorder visit, 01:39:07 to 01:39:23 UTC: 5 tiles built, 5 at close, moved=True, no error.
- **Not reproduced:** a Release test build of the `dino-v1.150.16` source in the Windows VM kept all 12 books through mouse drags, five moves in a row, early release, Space and arrows, Done and restart. Not tried: Cancel, tab or filter change, touch, a drop outside the window away from the taskbar, the Store build itself, a shelf with bought or downloading books. A drop on the taskbar was inconclusive.
- Likely cause (from code, not proven): `ShelfReorderView.cs:716` (tag `dino-v1.150.16`) sets the dragged cover to Opacity 0 100 ms after the lift, and only `EndDrag` (:951), reached from drop (:84) or `DropCompleted` (:334), shows it again. A Windows drag where neither arrives leaves the cover invisible until the mode closes, and the next drag can hide another.
- Possible cause: after Done, a moved book makes the shelf clear and re-add its tiles (`ShelfTileSync.cs:80-91`), and the Windows grid may not draw them again.
- `origin/main` has no fix. Android and iOS use a touch pan and never set Opacity 0.
- Analytics: Windows sent no reorder event in any version in 14 days, and nothing records a cover that vanished.

## Decisions

- At every moment outside a drag, every book on the shelf is visible in reorder mode and after Done, whatever way the drag ended.

## Work

1. [ ] Probe (the smallest run that shows it): the Store build or 1.150.16 in the VM with the ways not tried above, and a test that drops both end events. If the owner says whether it happened during the moves or after Done, start there. *Cloud batch 1 did the test half: `ReorderCoverGuardTests` starts a drag, drops both end events and shows the cover would stay hidden without the guard. Left for the PC: the run itself (item 4's check on 1.150.16's code).*
2. [x] Fix the cause found. If only the missing end event can be shown, a cover hidden by a drag is shown again when the drag ends in any way (pointer released or lost, window loses focus, next lift, mode closed). *Built (not built here: `ShelfReorderView.cs`, `UiUsage.cs`, the Windows `ReorderNative` P/Invoke; the Core part is tested). Core `ShelfCoverGuard` (in `ReorderUsage.cs`) decides which cover is hidden and what each end does; the view: the delayed hide asks the guard (a serial per lift, so it never hides after its drag ended, also for the same book lifted again), `EndDrag` ends the guard, `Close` and the next `StartDrag` show a hidden cover (`RestoreHiddenCover`), `StopFrames` (window focus lost or background) and a 500 ms Windows watch (no drag-over for 1.5 s and the left button up) call `AbandonDrag`, which ends the drag as `ShelfDragSession` ends a cancelled one (old order back). A live system drag is never restored: the button is down or drag-over keeps coming. Android and iOS (`ReorderTouchPan`) are unchanged (`AbandonDrag` returns at once for a pointer drag). The cause itself is NOT proven: only the missing end event can be shown from the code. `ShelfTileSync.cs:80-91` was read and left unchanged: it clears and re-adds the tiles after Done, and nothing in the code shows a moved tile that stays undrawn there.*
3. [x] Find why Windows sends no reorder events (never sent, or left in the unsent batch) and fix it; add `reorder_cover_restored`, each with a test that it fires. *The code alone does not show the cause. Read and ruled out: `ShelfReorderView.Open` -> `BeginUsage` -> `UiUsage.ReorderEntered`, `NoteMoved` -> `ReorderMoved`, `Close` -> `EndUsage` -> `ReorderLeft` have no platform branch; `UiUsage.Record` -> `UsageCounter.RecordGeneral` -> `Queue` -> `UsageQueueSender.EnqueueCore` (sampling is one roll per session, so a session that sent other rows was not sampled out; `Seq` is given in `Stamp`, inside `make`, only after sampling, so sampling leaves no seq gap); `IsNoise` drops only tap, screen and setting rows; the Worker's `parseEvent` has the four reorder names with `sources: [NO_BOOK]` and closed details (a refused row is dropped alone, the batch is kept). The missing seq 6 and 7 are therefore not explained by this path, and no Windows-only difference was found. Not proven, not written as a cause. What tests now show: reorder_entered, reorder_moved, reorder_left and reorder_cover_restored are each sent from the view and `UiUsage` (source wiring tests), the Worker accepts them (C# test reads `worker/events/dino.ts`), and one visit counts one moved and a moved left. `reorder_cover_restored` added: `UsageEventName`, `UiUsage`, `worker/events/dino.ts`, `docs/analytics/events.md`. Left for the PC / next data read: send a real Windows visit and read the session's rows by seq. Not done: a Worker-side test for the new name in `worker/events-ui.test.mjs` (claimed by #2931, see the CLOUD SCOPE line).*
4. [ ] A VM check that counts the drawn covers after each way a drag can end, shown to fail on the old code. *Written (not run here): `tools/desktop-vm/checks/dino-reorder.ps1` stages `788-drop-other-spot`, `788-drop-own-spot`, `788-release-outside-window`, `788-esc-during-drag`, `788-focus-lost-during-drag`, `788-second-drag-at-once`, `788-done-after-drag`, `788-cancel-after-drag`; each reports wanted and found drawn covers counted from the screen's pixels after a 2.5 s settle. Parsed with pwsh (0 errors); `test-check-dryrun.ps1` needs Windows. Left for the PC: run it on the fixed build and on `dino-v1.150.16`'s code, and tune the pixel thresholds (`$ColourDelta`, `$DrawnShare`) on the first run.*

## Verification

- The VM check of item 4 passes on the fixed build and fails on 1.150.16's code.
- Dino test suite green; reorder on Android (`reorder-drag`) still passes.
