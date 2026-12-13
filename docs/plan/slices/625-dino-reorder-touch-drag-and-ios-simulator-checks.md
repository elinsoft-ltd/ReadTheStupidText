# Slice 625 — Dino: scripted touch-drag and iOS simulator checks for reorder mode on a long shelf
**Product:** Dino

*Plan-cleanup check 2026-12-12 (origin/main 4da6ef538): keep open, not started. No tile-position hook exists (git grep finds none); `HoldScroll` is still the unproven defensive call (ShelfReorderTiles.cs:473-505); the Slice 628 `drag finger source=` debug line exists (ShelfReorderView.cs:644). Item 6 yaml part is partly done: `ios-shelf-reorder-pan.yaml` already describes the removed tap lift and `shelf-reorder.yaml` has no `tap lift` left; only the `# expect-log: [Reorder] drag finger source=` line is missing. No outside waits.*

*Plan-cleanup check 2026-12-13 (origin/main 94e4837d3): keep open, not started; all 6 items still open and are own work. No tile-position hook (git grep finds none), `HoldScroll` still present and unproven, `shelf-reorder.yaml` still lacks `# expect-log: [Reorder] drag finger source=`. No outside waits.*

*Plan-cleanup check 2026-12-13 14:48 (origin/main 7679a3e71): keep open, not started; unchanged. `git grep` finds no tile-position hook, `HoldScroll` still in ShelfReorderTiles.cs (3 hits), `shelf-reorder.yaml` still has no `drag finger source=` expect-log. No outside waits.*

*Planned 2026-12-12 by the plan-cleanup index pass, split off Slice 624 (items 3-4 device checks).*

**Touches:** `src/Dino/DinoReader.App/Testing/`, `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `tools/phone/checks/`, `tools/` (iOS simulator flows), `.maestro/dino/`

**Why.** Slice 624 fixed the stall in reorder mode with many books (S21: janky frames 86-100% down to 2-5%) but could not show two things: a real touch drag on a 26-book scrolling shelf from its top and bottom part (Android and iOS), and the `reorder-frames` check on iOS. No scripted touch-drag flow exists, `uiautomator dump` fails while the mode animates, and `tools/` has no iOS simulator harness for the reorder mode.

**Work.**
- [ ] 1. A Debug test hook that reports each reorder tile's on-screen position.
- [ ] 2. A scripted touch drag (adb `input swipe` with a hold) on `big-shelf tiles=24` from a top tile and a bottom tile on the S21; the book moves and the order holds. Keep or drop the defensive Android `HoldScroll` on every move on that evidence.
- [ ] 3. The iOS simulator equivalent of the drag and of `reorder-frames` (Maestro or the repo's simulator flow).
- [ ] 4. Run `reorder-frames` on the build the hooks allow and record the numbers.
- [ ] 5. Product item (from Slice 627 item 28, Slice 624 skipped finding #2): in reorder mode a touch that starts on a cover and moves more vertically than horizontally before the long-press fires scrolls the shelf (today a touch on a cover never scrolls it, the Slice 382 design). Verify: on the S21 a swipe starting on a cover scrolls the shelf in reorder mode.
- [ ] 6. (from Slice 628 item 5, housekeeping 5 2026-12-12) Device check on the S21 release build: a scripted drag on `big-shelf tiles=24` before and after scrolling, using this slice's tile-position hook (item 1), checking the drop lands on the finger's row, the `[Reorder] drag finger source=` debug line, and the wiggle on every on-screen tile. The flows already dropped the tap lift (Slice 628's housekeeping move; `shelf-reorder.yaml` and `ios-shelf-reorder-pan.yaml` on main hold no `tap lift`), so what is left is the hook plus one line: use the item 1 tile-position hook in the scripted drag, and add `# expect-log: [Reorder] drag finger source=` to `shelf-reorder.yaml` (its header lists `drag start`, `drag wiggle` and `drag end drop` but not this line). (Item rewritten by Slice 635 item 69, 2026-12-13.)
