### Slice 821 — Dino: the side menu's words are cut ("Boo...", "Setti...")
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: a layout fix on an existing screen.

**Touches:** `src/Dino/DinoReader.Core/LabelFit.cs` (under 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldLayoutTests.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs` (new) (under 20 lines)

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

#### Work

- [x] **1.** The side menu is as wide as its content needs plus the left cutout: a pure rule in `FoldLayout` with a unit test, used by the shelf, by the reorder mode and by the tour, so they all agree on where the shelf starts.
- [x] **2.** The side menu's labels fit at every text size: they may take two lines or get smaller, and are never cut with dots.

**Verification:** the unit test of item 1; the foldable emulator in both landscape turns (this also answers the two cutout lines of Slice 738 in `docs/plan/unverified.md`); the Windows VM at 225% text size: every side menu word is whole.
