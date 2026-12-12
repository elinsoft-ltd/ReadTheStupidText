# Slice 628 — Dino: reorder mode moves a book with a plain drag (nothing pre-selected), and drops land where the finger is after scrolling
**Product:** Dino

*Planned 2026-12-12.*

**Touches:** `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/Testing/`, `tests/Dino/DinoReader.Tests/`, `tools/phone/checks/`

**Why.** The owner, 2026-12-12, testing dino 1.139.2 on their Pixel (Android 17): "It did not stall, but there are still 2 problems with it: 1- a simple drag and drop does not work! I should tap first so that the book is selected, then I can move that selected book. And the book that I have put my finger on is selected at first which looks like a buggy behavior for the end user, cause it is not wiggling and has different size. The expected behavior is that regardless of how we enter the reorder mode, they all stay the same and all wiggle. Nothing needs to be pre-selected to move and a simple drag and drop would move them around. 2- the scrol on the second page was buggy. I was trying to scroll down and then move books from the top of the part of the page being shown around, but it was showing a blue placeholder on the bottom of the page and were moving those around." Slice 624 fixed the stall; this is what is left.

**Decisions (owner, 2026-12-12).** However reorder mode is entered (long press on a book or the menu), no book starts selected: every tile has the same size and every on-screen tile wiggles (Slice 624's on-screen-only wiggle stays). A plain press-and-drag on any book moves it; there is no tap-to-select step. Android and iOS both (same app rule). Cause lines below are "likely" until read in code.

**Work.**
- [ ] 1. No pre-selected or enlarged tile on entering reorder mode, by every entry route (long press on a book, the menu); every tile is the same size and wiggles.
- [ ] 2. A plain drag moves any book, with no select step, by touch and by mouse (Android, iOS, Windows).
- [ ] 3. After scrolling the long shelf, the drag picks the book under the finger, and the drop placeholder and the drop target are computed from the visible position including the scroll offset (today a blue placeholder shows at the bottom of the page and the wrong books move; likely a slot position taken without the scroll offset).
- [ ] 4. Tests for the hit-test and slot maths with a scroll offset, and for "no tile selected on entry".
- [ ] 5. Device check on the S21 release build: a scripted drag on `big-shelf tiles=24` before and after scrolling, using Slice 625's tile-position hook (625 touches the same file, so they run one after the other; whichever goes first builds the hook).

**Not yet verified.**
- [owner] The owner retries on the Pixel.
