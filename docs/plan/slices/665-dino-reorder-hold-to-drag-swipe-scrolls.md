### Slice 665 — Dino: in reorder mode a half-second hold starts a drag; a quick swipe scrolls the shelf
**Product:** Dino

*Built 2026-12-21 (items 1-5 done), verified on the S21 and in the unit suites; iOS simulator, real iPhone and Windows hold not yet run (see Not yet verified). Merged as PR #2323 (911d63ac3, with [skip ci]): not live until a merge to main without [skip ci].*

*2026-12-18 plan-cleanup check: verdict keep open (not started). `git grep` on origin/main finds no 500 ms hold constant, long-press or `MinimumPressDuration` in `ShelfReorderTiles.cs` / `ShelfReorderView.cs`; the last change to the tiles file is Slice 628. Line 485 still says a plain touch drags at once. No outside waits; the owner's decision (2026-12-16) is recorded above, nothing to ask.*

**Touches:** `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/Testing/`, `tools/phone/checks/`, `.maestro/dino/`, `tests/Dino/DinoReader.Tests/`

**Why.** Slice 625 item 5 asked the owner how a touch on a book in reorder mode should behave. The owner's answer, 2026-12-16: "Draging and droping any books should reorder them. vertical or horizontal should have the same behavior. a normal swipe should not do anything horizontal and should move the page vertical. drag and drop means to have a finger press or key down for at least half of a second."

Today (Slice 628, 2026-12-12) a plain press-and-drag on any book moves it at once, and a touch that starts on a book never scrolls the shelf (the Slice 382 design). On a long shelf in reorder mode, most of the screen is books, so the shelf is hard to scroll.

**Decisions (owner, 2026-12-16, quoted above).**
- A drag is a press held still for at least 0.5 s; after that the book moves with the finger in any direction (up, down, sideways, the same behaviour).
- A touch that moves before 0.5 s is a swipe, not a drag: its vertical part scrolls the shelf; its sideways part does nothing.
- Slice 628's other decisions stay: no book starts selected, every on-screen book wiggles, no tap-to-select step. This replaces only its "a plain press-and-drag moves the book at once".
- Keyboard (Windows, "key down for at least half of a second"): a key held for 0.5 s on the focused book starts carrying it; arrow keys then move it. Decided by this plan: the hold applies to the key that starts a carry today (Space); a shorter press does nothing.
- Android and iOS both (same app rule).

**Work.**
- [x] 1. Android: in `ShelfReorderTiles`, a touch on a book starts a drag only after the finger stays within the touch slop for 500 ms (a named constant); before that the touch is not handled, so the `ScrollView` scrolls vertically and a sideways move does nothing. Once the drag starts, moves in any direction carry the book (the existing drag, drop and edge-scroll code). Keep the hold-on-touch-down note at line ~485 in line with the new rule.
- [x] 2. iOS: the same rule through the iOS gesture path (a long-press recogniser with `MinimumPressDuration` 0.5 s starts the drag; the scroll view's pan wins before it). Confirm the UIKit API shape with context7 before writing it.
- [x] 3. Windows: Space held 0.5 s on the focused book starts the carry; a mouse drag keeps today's behaviour (a mouse is not a swipe).
- [x] 4. Tests: a unit test for the hold timer decision (moved before 500 ms = swipe; still for 500 ms = drag) in `tests/Dino/DinoReader.Tests/`.
- [x] 5. Device checks: update `tools/phone/checks/reorder-drag.ps1` to hold 600 ms before moving (adb `input swipe` with a still start), and add a check that a quick vertical swipe starting on a book scrolls the shelf and moves no book, and a quick sideways swipe moves nothing; update `.maestro/dino/shelf-reorder.yaml` and `.maestro/dino/ios-reorder-big-shelf.yaml` / `ios-shelf-reorder-pan.yaml` the same way.

**Verification.**
- S21: `reorder-drag` passes with the 600 ms hold (top and bottom book, before and after scrolling); the new swipe check shows the shelf scrolled and the book order unchanged.
- iOS simulator: `dinoreader-ios-sim.yml` with the updated reorder flow passes.
- Unit test green.

**Changed while building:**
- The hold decision is one pure function, `ReorderHold.Decide` (`src/Dino/DinoReader.Core/ReorderHold.cs`), hold time 500 ms. Android starts a dispatcher timer on touch down (`ShelfReorderTiles.cs`); iOS uses a `UILongPressGestureRecognizer`.
- Windows: Space held 0.5 s lifts the cover through a new `DinoKeyAction.ReorderHoldEnd` in `src/Dino/DinoReader.Core/DinoKeyMap.cs`, a file outside the slice's `Touches:` line.
- The Maestro flows cannot hold a finger, so they only check that a quick swipe starts no drag.

**Verified:**
- S21: `reorder-drag` PASS (69 checks): a 600 ms hold on the top and bottom book, before and after scrolling; quick vertical and sideways swipes moved no book. Run on the reviewed code.
- Suites: Shared 1886 pass, Dino 7185 pass (`reviews/665-suite.md`, suite run).

**Review:**
- `reviews/665-high.md` (high pass; 1 important finding, fixed)
- `reviews/665-medium.md` (check pass on the fix only; clean)

**From review:**
- review read: reviews/665-high.md findings 6/6 "On Android the hold timer can fire a few ms early and then never starts the drag."
- review read: reviews/665-medium.md findings 0/0 "now calls ReorderHold.Decide(ReorderHold.HoldMs, moved, slop)"
- Applied #1 (`reviews/665-high.md`): the Android timer fired early and never started the drag; `HoldElapsed` now decides on movement alone. The medium pass found it clean.
- Findings #2-#6 were marked small and nobody promoted them; listed below, not fixed. No finding skipped.

#### Small review findings (not fixed)
- src/Dino/DinoReader.App/ShelfReorderView.cs:381 an arrow key during a pending Space hold moves the focus, then the timer lifts the newly focused cover (reviews/665-high.md #3)
- src/Dino/DinoReader.App/ShelfReorderView.cs:395 every completed Space hold also logs "keyboard hold stopped" (reviews/665-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:262 the reorder hint text lacks the half-second hold (reviews/665-high.md #2)
- src/Dino/DinoReader.Core/ReorderPan.cs:4 doc comments and the `reorder-drag.ps1` header still say "no hold"; `StartsDrag` is only used by tests (reviews/665-high.md #5)
- tools/phone/checks/reorder-drag.ps1:117 the quick-swipe target can land off screen and the vertical swipe always goes down (reviews/665-high.md #6)

#### Not yet verified
- [cloud] iOS simulator run of `dinoreader-ios-sim.yml` with the updated reorder flow (the sim hook never reaches the long-press recogniser, so it checks only the quick swipe).
- [phone] Real iPhone: the 500 ms hold starts the drag.
- [phone] Windows: Space held 0.5 s lifts the cover.
- [phone] The new quick-swipe checks were not run against the pre-change build, so they are not shown to fail on the old behaviour.

**Owner's answer, 2026-12-31:** on their Windows PC with 1.150.16, moving books in reorder mode made the books disappear. The Windows check did not pass.
