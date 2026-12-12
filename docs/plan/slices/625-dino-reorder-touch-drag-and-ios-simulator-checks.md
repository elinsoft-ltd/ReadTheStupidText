# Slice 625 — Dino: scripted touch-drag and iOS simulator checks for reorder mode on a long shelf
**Product:** Dino

*Planned 2026-12-12 by the plan-cleanup index pass, split off Slice 624 (items 3-4 device checks).*

**Touches:** `src/Dino/DinoReader.App/Testing/`, `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `tools/phone/checks/`, `tools/` (iOS simulator flows)

**Why.** Slice 624 fixed the stall in reorder mode with many books (S21: janky frames 86-100% down to 2-5%) but could not show two things: a real touch drag on a 26-book scrolling shelf from its top and bottom part (Android and iOS), and the `reorder-frames` check on iOS. No scripted touch-drag flow exists, `uiautomator dump` fails while the mode animates, and `tools/` has no iOS simulator harness for the reorder mode.

**Work.**
- [ ] 1. A Debug test hook that reports each reorder tile's on-screen position.
- [ ] 2. A scripted touch drag (adb `input swipe` with a hold) on `big-shelf tiles=24` from a top tile and a bottom tile on the S21; the book moves and the order holds. Keep or drop the defensive Android `HoldScroll` on every move on that evidence.
- [ ] 3. The iOS simulator equivalent of the drag and of `reorder-frames` (Maestro or the repo's simulator flow).
- [ ] 4. Run `reorder-frames` on the build the hooks allow and record the numbers.
- [ ] 5. Product item (from Slice 627 item 28, Slice 624 skipped finding #2): in reorder mode a touch that starts on a cover and moves more vertically than horizontally before the long-press fires scrolls the shelf (today a touch on a cover never scrolls it, the Slice 382 design). Verify: on the S21 a swipe starting on a cover scrolls the shelf in reorder mode.
