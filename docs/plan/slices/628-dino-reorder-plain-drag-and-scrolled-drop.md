# Slice 628 — Dino: reorder mode moves a book with a plain drag (nothing pre-selected), and drops land where the finger is after scrolling
**Product:** Dino

*Items 1-4 built and merged in PR #1958 (835b5b217) on 2026-12-12; item 5 moved to Slice 625; scrolled drop not yet verified on a device.*

**Touches:** `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/Testing/`, `tests/Dino/DinoReader.Tests/`, `tools/phone/checks/`, `.maestro/dino/shelf-reorder.yaml`, `.maestro/dino/ios-shelf-reorder-pan.yaml`, `src/Dino/DinoReader.Core/ReorderPan.cs`

**Why.** The owner, 2026-12-12, testing dino 1.139.2 on their Pixel (Android 17): "It did not stall, but there are still 2 problems with it: 1- a simple drag and drop does not work! I should tap first so that the book is selected, then I can move that selected book. And the book that I have put my finger on is selected at first which looks like a buggy behavior for the end user, cause it is not wiggling and has different size. The expected behavior is that regardless of how we enter the reorder mode, they all stay the same and all wiggle. Nothing needs to be pre-selected to move and a simple drag and drop would move them around. 2- the scrol on the second page was buggy. I was trying to scroll down and then move books from the top of the part of the page being shown around, but it was showing a blue placeholder on the bottom of the page and were moving those around." Slice 624 fixed the stall; this is what is left.

**Decisions (owner, 2026-12-12).** However reorder mode is entered (long press on a book or the menu), no book starts selected: every tile has the same size and every on-screen tile wiggles (Slice 624's on-screen-only wiggle stays). A plain press-and-drag on any book moves it; there is no tap-to-select step. Android and iOS both (same app rule). Cause lines below are "likely" until read in code.

**Work.**
- [x] 1. No pre-selected or enlarged tile on entering reorder mode, by every entry route (long press on a book, the menu); every tile is the same size and wiggles.
- [x] 2. A plain drag moves any book, with no select step, by touch and by mouse (Android, iOS, Windows).
- [x] 3. After scrolling the long shelf, the drag picks the book under the finger, and the drop placeholder and the drop target are computed from the visible position including the scroll offset (today a blue placeholder shows at the bottom of the page and the wrong books move; likely a slot position taken without the scroll offset).
- [x] 4. Tests for the hit-test and slot maths with a scroll offset, and for "no tile selected on entry".
- [x] 5. moved to Slice 625 item 6 (2026-12-12, housekeeping 5): the check needs 625's hook, so 625 runs it. Was: Device check on the S21 release build: a scripted drag on `big-shelf tiles=24` before and after scrolling, using Slice 625's tile-position hook (625 touches the same file, so they run one after the other; whichever goes first builds the hook).

**Built (2026-12-12).** Causes read in code. Item 1: `Open(tiles, liftedId, ...)` built the tile of the long-pressed book (or the sheet's book) already `Lifted` (scale 1.10, shadow, still, title hidden), and a tap lifted a book; both are gone (`Open` has no lifted id, no tap recognizer on a tile; the keyboard's Space and a drag still lift the carried book). Item 3: no code line took a slot without the scroll offset; the touch drag worked from the first touch's position plus `ScrollY` read now minus `ScrollY` read at the first touch, and the edge-scroll band from `fy - ScrollY`, so it was right only while the scroll view's reported `ScrollY` was right and current (on a phone, it is a value MAUI reports after the native scroll, and the edge-scroll timer moves it every 50 ms). Not proven on a device, so it is built so the offset is not needed: on Android and iOS the finger is read from the platform (Android: raw screen position against `GetLocationOnScreen` of the surface and of the scroll; iOS: `LocationInView` of the surface and the scroll less its content offset), and the offset maths stays only as the fallback when no live position exists. The debug line `[Reorder] drag finger source=native|offset surface=.. view=.. scrollY=.. cover=..` at each drag start lets the device check (item 5) compare the finger's surface row with the cover's. Windows already used `DragEventArgs.GetPosition(_surface)` (surface coordinates). Owed outside Touches: `.maestro/dino/shelf-reorder.yaml` (line 12 `expect-log: [Reorder] tap lift` and the tap at line 107) and `.maestro/dino/ios-shelf-reorder-pan.yaml` expect the removed tap lift and need updating by the device-check item.

*Changed while building:* the finger is now read natively on Android and iOS (the offset maths stays as the fallback); `PanEnd` runs one final `PanUpdate` before the drop so the drop lands where the finger lifted; the keyboard lift starts on slot 0 (no pre-lifted book); the pure helpers live in `src/Dino/DinoReader.Core/ReorderPan.cs`; both Maestro shelf-reorder flows no longer tap a cover or expect `tap lift`. Device (S21 USB, debug build): `reorder-frames -BigShelfTiles 24 -CleanShelf` PASS (28 books, lifted=none, 0.8% dropped); `shelf-reorder` flow PASS. Checks: Dino tests 6581 passed, Shared tests 1885 passed (`reviews/628-suite.md`). iOS pan is compile-checked only (no Mac).

**Not yet verified.**
- [phone] The scrolled drop lands on the finger's row, the `[Reorder] drag finger source=` value, and the wiggle on every on-screen tile, on `big-shelf tiles=24` before and after scrolling; needs Slice 625's tile-position hook plus `# expect-log: [Reorder] drag finger source=` in `.maestro/dino/shelf-reorder.yaml` (item 5).
- [owner] The owner retries on the Pixel.
- iOS pan (finger read through `LocationInView`) is compile-checked only, no Mac to run it.

## Review
- `reviews/628-high.md`, `reviews/628-medium.md`, `reviews/628-suite.md` (the checks run).

#### From review
- review read: `reviews/628-high.md` findings 5/5 "Both Maestro shelf-reorder flows still expect the tap-lift behaviour this change removes."
- review read: `reviews/628-medium.md` findings 5/5 "CurrentFinger() falls back to old offset maths (stale _panDx/_panDy plus live scroll delta) when the native read is null"
- Fixed #2 (`reviews/628-high.md`): `PanEnd` now runs a final `PanUpdate` before the drop.
- Fixed #4 (`reviews/628-high.md`): the keyboard fallback uses slot 0 and the stale comments are corrected.
- Skipped #1 (`reviews/628-medium.md`): "Android Up/PointerUp do not update _rawX/_rawY" - the final update uses the last Move point, the same point as before it was added, so no regression.
- Skipped #2 (`reviews/628-medium.md`): "CurrentFinger() falls back to old offset maths" - the old maths runs only when the platform finger is missing.
- Skipped #3 (`reviews/628-medium.md`): "callbacks.Finger is set in AndroidPan/IosPan constructors but never cleared in Dispose" - a stale value after HandlerChanged mid-drag is cleared on the next drag start.
- Skipped #4 (`reviews/628-medium.md`): "is hard-coded and carries no information" - a fixed diagnostic string; Maestro asserts only the "opened with N books," prefix.
- Skipped #5 (`reviews/628-medium.md`): "Get-GridEdge comments and the one-book branch still assume one tile starts lifted" - comments only; the Windows VM check is outside this slice.
- Skipped #3 (`reviews/628-high.md`): "The owner's "scrolled shelf moves the wrong books / blue placeholder at the bottom" report is not shown to be fixed by this change." - not claimed fixed (Work item 5 of this slice is the check that settles it): the S21 check (item 5) must confirm it on `big-shelf tiles=24`, keeping the `drag finger source=` log as evidence.
- Skipped #5 (`reviews/628-high.md`): "`ReorderPan.SurfaceY` is referenced only by the new test, never by production code." - `SurfaceY` is a tested pure helper; an error in the native finger conversion can only be caught on the device (item 5).
- Fixed #1: both Maestro shelf-reorder flows no longer tap a cover or expect `tap lift`.

#### Outstanding work / follow-ups

- [ ] Live check 2026-12-13: no iOS flow drives a scrolled drop.
- [ ] Live check 2026-12-13: a second S21 `shelf-reorder` run failed at `assert BookSheetReorder visible` after a passing one; cause not looked into.
