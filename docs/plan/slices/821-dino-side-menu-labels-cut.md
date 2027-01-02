### Slice 821 — Dino: the side menu's words are cut ("Boo...", "Setti...")
**Product:** Dino

*In progress (claimed).*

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
