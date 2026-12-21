### Slice 665 — Dino: in reorder mode a half-second hold starts a drag; a quick swipe scrolls the shelf
**Product:** Dino

*In progress (claimed).*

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
- [ ] 1. Android: in `ShelfReorderTiles`, a touch on a book starts a drag only after the finger stays within the touch slop for 500 ms (a named constant); before that the touch is not handled, so the `ScrollView` scrolls vertically and a sideways move does nothing. Once the drag starts, moves in any direction carry the book (the existing drag, drop and edge-scroll code). Keep the hold-on-touch-down note at line ~485 in line with the new rule.
- [ ] 2. iOS: the same rule through the iOS gesture path (a long-press recogniser with `MinimumPressDuration` 0.5 s starts the drag; the scroll view's pan wins before it). Confirm the UIKit API shape with context7 before writing it.
- [ ] 3. Windows: Space held 0.5 s on the focused book starts the carry; a mouse drag keeps today's behaviour (a mouse is not a swipe).
- [ ] 4. Tests: a unit test for the hold timer decision (moved before 500 ms = swipe; still for 500 ms = drag) in `tests/Dino/DinoReader.Tests/`.
- [ ] 5. Device checks: update `tools/phone/checks/reorder-drag.ps1` to hold 600 ms before moving (adb `input swipe` with a still start), and add a check that a quick vertical swipe starting on a book scrolls the shelf and moves no book, and a quick sideways swipe moves nothing; update `.maestro/dino/shelf-reorder.yaml` and `.maestro/dino/ios-reorder-big-shelf.yaml` / `ios-shelf-reorder-pan.yaml` the same way.

**Verification.**
- S21: `reorder-drag` passes with the 600 ms hold (top and bottom book, before and after scrolling); the new swipe check shows the shelf scrolled and the book order unchanged.
- iOS simulator: `dinoreader-ios-sim.yml` with the updated reorder flow passes.
- Unit test green.
