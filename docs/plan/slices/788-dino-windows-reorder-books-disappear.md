### Slice 788: Dino on Windows: a book moved in reorder mode never disappears

**Product:** Dino

*In progress (2026-12-31): claimed, branch `feat/s788`.*

*Plan-cleanup check 2026-12-31 (origin/main 4c07268b8): keep open, not started, no claim PR, no outside wait (the picker holds it only behind 771a in the order). Confirmed: the tag `dino-v1.150.16` code lines; `origin/main` still hides the cover (`ShelfReorderView.cs:712`) and shows it again only in `EndDrag` (:932); the owner PC's `shelf-order.json` (5 ids) and log visit 01:39:07 to 01:39:23; no Windows `reorder_*` row in 14 days (Android and iOS have rows; Windows sends other events). Added for Work 3: that visit's session (1.150.16) has sent rows seq 1-5 and 8-12, received 01:38:17 and 01:40:29, none of them a reorder event. Touches corrected: a new event name also needs the Worker's list (`worker/events/dino.ts`) and `UiUsage.cs`, and the VM check lives in `tools/desktop-vm/checks/`.*

**Touches:** `worker/events/dino.ts` (under 10 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 10 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 80 lines), `src/Dino/DinoReader.App/ShelfTileSync.cs` (under 40 lines, only if item 1 points there), `src/Dino/DinoReader.Core/ReorderUsage.cs` and `src/Dino/DinoReader.Core/UsageEvent.cs` (under 30 lines), `docs/analytics/events.md` (own rows), `tools/desktop-vm/checks/*reorder*` (one reorder check), `tests/Dino/DinoReader.Tests/*Reorder*` (under 150 lines)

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

1. [ ] Probe (the smallest run that shows it): the Store build or 1.150.16 in the VM with the ways not tried above, and a test that drops both end events. If the owner says whether it happened during the moves or after Done, start there.
2. [ ] Fix the cause found. If only the missing end event can be shown, a cover hidden by a drag is shown again when the drag ends in any way (pointer released or lost, window loses focus, next lift, mode closed).
3. [ ] Find why Windows sends no reorder events (never sent, or left in the unsent batch) and fix it; add `reorder_cover_restored`, each with a test that it fires.
4. [ ] A VM check that counts the drawn covers after each way a drag can end, shown to fail on the old code.

## Verification

- The VM check of item 4 passes on the fixed build and fails on 1.150.16's code.
- Dino test suite green; reorder on Android (`reorder-drag`) still passes.
