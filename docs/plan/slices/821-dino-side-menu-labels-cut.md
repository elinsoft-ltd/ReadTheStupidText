### Slice 821 — Dino: the side menu's words are cut ("Boo...", "Setti...")
**Product:** Dino

*Built 2027-01-02, not merged. Side menu words whole in the Windows VM (225% and 100%) and on the foldable emulator's inner screen; not run on a real fold-out phone, iPad or iPhone.*

**Type:** bug

**Untried:** none

**Analytics:** none: a layout fix on an existing screen.

**Touches:** `src/Dino/DinoReader.Core/LabelFit.cs` (over 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldLayoutTests.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs` (over 20 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/CornerLayoutTests.cs` (over 20 lines)

**Kind:** bug

#### Where it was found

- Foldable: Slice 738, inner screen of the foldable emulator (2250x1688), turned so the camera cutout is on the left, 2026-12-25. Board card `readthestupidtext/slice-738/bug-rail-squeezed-rot1`.
- Windows at 225% text size: Slice 746, 2026-12-29 (was a line in `plan.md`).

#### Evidence

- Foldable: `D:/ReadTheStupidText-worktrees/reviews/s738-device/fix-shelf-rot1-again.png` shows "Boo..." and "Setti..."; the log says `[Fold] edges left=77 width=123.2`. The side menu has a fixed width (`FoldLayout.cs`, `InnerShelfRail` 220 and `ShelfRailWidth`), applied at `GalleryPage.xaml.cs:1097`, and the cutout's 77 is taken out of it.
- Windows: `D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746g-recheck/s746gr-s225-5.png` shows "Pla...", "Se...", "Loc...".
- Both labels are one line cut at the end (`CornerTabs.cs:444`). The rule that makes a label smaller until it fits looks like it covers the bottom bar only (`CornerTabs.cs:129`, likely).

#### How to see it

Open the shelf on the foldable emulator's inner screen in the landscape turn with the cutout on the left; or open Dino on Windows with the text size at 225%.

third review: redesign of the side menu text fit, replaces s821-high-2.md

#### Work

- [x] **1.** The side menu is as wide as its content needs plus the left cutout: a pure rule in `FoldLayout` with a unit test, used by the shelf, by the reorder mode and by the tour, so they all agree on where the shelf starts.
- [x] **2.** The side menu's labels fit at every text size: they may take two lines or get smaller, and are never cut with dots.

#### Redesign of the text fit (2027-01-02)

- Measured in the Windows VM at 225% text size, on the attached label: "Playlists" is 114 wide at size 16, 107 at 13.7 and still 92 at 8; "Unlocked" 122, 115 and 99. Windows enlarges small text more than large text, so a smaller font hardly narrows a word, and the old rule (width follows size) broke it in the middle.
- With `FontAutoScalingEnabled` off the width follows the size exactly (63 at 16, 32 at 8). So a name that does not fit at full size with the system's text size on top is drawn without it, at the largest size whose measured width fits (`LabelFit.RailFit`): some size always fits, so no word breaks. A name that fits keeps its size and follows the system, so 100% looks as before.
- All 22 languages were measured: the widest single word is "Wiedergabelisten" (127 at size 16), drawn at about 13.9 in the unlocked menu. The menu does not need to be wider.
- Run in the Windows VM with this code: every side-menu word is whole at 225%, locked and unlocked ("Playlists" drawn at 28.1, "Unlocked" at 25), and every size and place at 100% is the same as before the redesign. Pictures: `D:/ReadTheStupidText-worktrees/reviews/s821-vm4/`.

#### Found while checking (not fixed here)

- Windows at 225% text size: the grown-ups' gate dialog is clipped on the right (unlocking still worked).
- Windows at 225% text size: the book titles under the covers are cut ("The Thre...", "Good...").

**Verification:** the unit test of item 1; the foldable emulator in both landscape turns (this also answers the two cutout lines of Slice 738 in `docs/plan/unverified.md`); the Windows VM at 225% text size: every side menu word is whole.

*Changed while building:*

- The side menu's width adds the left cutout strip (`FoldLayout.ShelfRailWidth` with `leftInset`). The tour's narrow menu does not call this rule: it keeps its own 84 plus the same strip (`CornerLayout.NarrowRailOf`).
- The words are fitted by the really measured width (`LabelFit.RailFit`): a name that fits keeps its size and follows the system text size, else it is drawn without the system scale at the largest size that fits. The Windows VM failed twice after the cloud fixes (font size worked out by ratio), and the fit was redesigned on the PC.
- The lock row and the tab rows grow with a second line; the Ctrl+N hint gives way when it would not fit and stays in the tooltip; the open lock's tip is judged with the rows' real heights (`CornerLayout.RailTipFits`).
- The foldable emulator showed that a direct 180-degree turn left the menu at the old width (the window keeps its size, only the side strips move). Fixed in `60800fe25`: the shelf is shaped again when the left strip changes (`GalleryPage.ReapplyShapeIfLeftInsetMoved`).

#### Verified on 2027-01-02 (at `677994428` / `60800fe25`)

- Windows VM, 225% and 100% text size, locked and unlocked: every side menu word is whole; at 100% locked the side column is pixel-identical. Pictures: `D:/ReadTheStupidText-worktrees/reviews/s821-vm5/`.
- Foldable emulator, inner screen, both turns and straight flips both ways, also in reorder mode: words whole, the menu 256.6 pt wide with a 36.6 pt cutout on the left and 220 with it on the right, books to the right of the menu. Pictures and logs: `D:/ReadTheStupidText-worktrees/reviews/s821-device3/`.
- The unlocked foldable shelf has the bottom bar, no side menu.
- The emulator form of Slice 738's fold-out cutout check is answered here; its lines in `docs/plan/unverified.md` stay, since no real phone or iPhone Duo was used.

#### From review

- review read: `reviews/s821-medium.md` findings 5/5 "a single word that cannot split over two lines"
- review read: `reviews/s821-medium-2.md` findings 3/3 "compares the current root with itself"
- review read: `reviews/s821-high.md` findings 6/6 "the Ctrl+N hint can flicker"
- review read: `reviews/s821-medium-3.md` findings 4/4 "is never reset when the hint shows again"
- review read: `reviews/s821-high-2.md` findings 8/8 "the tooltip goes stale once the hint is hidden"
- review read: `reviews/s821-medium-4.md` findings 2/2 "A fit that runs before the label has text writes a blank or bare tooltip"
- review read: `reviews/s821-high-3.md` findings 5/5 "the open lock's tip can be clipped when a row takes two lines"
- review read: `reviews/s821-medium-5.md` findings 0/0 "showing or hiding the tip changes no row's height"
- Applied #1 and #2 (`reviews/s821-medium.md`), in `4ea691f5f`, checked in `reviews/s821-medium-2.md`: a single long word shrinks, and the fit runs once the label is laid out.
- Applied #1 and #2 (`reviews/s821-high.md`), in `79043fb93`, checked in `reviews/s821-medium-3.md`: the hint no longer flickers, and a hidden hint keeps its tooltip.
- Applied #1 (`reviews/s821-high-2.md`), in `ec8f3fda8`, checked in `reviews/s821-medium-4.md`: the tooltip follows the lock's words and the hint's return.
- Applied #1 (`reviews/s821-high-3.md`), in `677994428`, checked in `reviews/s821-medium-5.md`: the tip rule takes the rows' real heights.
- Applied #2 (`reviews/s821-high-3.md`), in `60800fe25`, after the emulator showed it: the menu width follows the cutout after a 180-degree turn.
- `reviews/s821-medium-5.md`: 0 important findings. No finding skipped among the important ones; the small ones still open are listed below.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.Core/LabelFit.cs:50` Hiding the hint is counted as freeing the column gap too, so the first pass can size for a room one gap too wide (`reviews/s821-high-3.md` #3, `reviews/s821-high-2.md` #6, `reviews/s821-medium-3.md` #3)
- `src/Dino/DinoReader.App/CornerTabs.cs:178` A shrunk name stays large after the system text size is lowered while the app is open, until the menu is rebuilt or its row changes (`reviews/s821-high-3.md` #4)
- `src/Dino/DinoReader.App/CornerTabs.cs:230` The `IsCurrent(i, _roots[i])` guard is always true, so a replaced build's label or hint is not dropped (`reviews/s821-high-3.md` #5, `reviews/s821-medium-2.md` #2)
- `tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:13` The wiring tests only check that a string is in the source file (`reviews/s821-high.md` #6, `reviews/s821-medium-3.md` #4, `reviews/s821-high-2.md` #7)
- `src/Dino/DinoReader.Core/LabelFit.cs:60` A name with no spaces (Japanese, Chinese) counts as one word, so it shrinks instead of wrapping (`reviews/s821-medium-2.md` #1, `reviews/s821-high-2.md` #3)
- `src/Dino/DinoReader.Core/FoldLayout.cs:169` The summary says the tour takes the menu's width from this rule; the tour uses its own (`reviews/s821-medium.md` #4)
- `src/Dino/DinoReader.App/CornerTabs.cs:206` A hidden hint keeps its remembered width until the menu is rebuilt (`reviews/s821-high-2.md` #5)
- `src/Dino/DinoReader.App/CornerTabs.cs:178` A fit with a size not yet known puts a shrunk label back to full size (`reviews/s821-high-2.md` #2)
- `src/Dino/DinoReader.App/CornerTabs.cs:147` The fit runs on every root size change, with a measure and two font writes per row (`reviews/s821-high-2.md` #8)
- `src/Dino/DinoReader.App/CornerTabs.cs:220` With the hint drawn, the row's tooltip only repeats its visible word (`reviews/s821-medium-4.md` #2)

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`, *Screens, navigation, layout*:

- Fit a label's text by measuring the attached label at the size it is drawn, never from a ratio of another size: Windows, Android and iOS enlarge small text more than large text. To shrink below what the system scale allows, turn `FontAutoScalingEnabled` off (`LabelFit.RailFit`, `CornerTabs.DrawnWidth`); a view never attached measures 0 on a device. (Slice 821: docs/plan/slices/821-dino-side-menu-labels-cut.md)
- A turn from one landscape to the other keeps the window's size, so `OnSizeAllocated` does not run: anything that reads `SideInsets` needs its own trigger (`GalleryPage.ReapplyShapeIfLeftInsetMoved`). (Slice 821: docs/plan/slices/821-dino-side-menu-labels-cut.md)

#### Not yet verified

- [phone] A real fold-out phone with a cutout: the side menu's words in both landscape turns (only the emulator was used; the same check as Slice 738's fold-out line).
- [cloud] The side menu on an iPad, the iPhone Duo and iOS in general was not run.
- [phone] No language other than English was seen on screen in the side menu.
- [phone] The tour's Store rows after a 180-degree turn were not checked.
- [session] The system text size changed while the app is open was not tried (Windows VM).
