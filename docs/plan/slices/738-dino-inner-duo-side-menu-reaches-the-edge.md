### Slice 738 — Dino: on the open iPhone Duo the side menu and bottom bar reach the screen edge
**Product:** Dino

*Planned (new 2026-12-25, a finding of Slice 444).* **Starts after:** Slice 444. It needs the inner Duo screenshot run that works only on PR #2500; once that PR is merged, the rest of Slice 444 is not needed.

**Untried:** the safe area the inner iPhone Duo reports on its left edge. It is read from store pictures only, not from a value the app or the system wrote.

**Analytics:** none: layout only, no screen, button or choice changes.

**Touches:** `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfHeader.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/OpenBookLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldBookTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreLayoutTests.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines; added at the claim: a caller of `ContentLeftInset` the plan did not list)

## What is wrong

Read in the raw pictures of inner run 51730228893 (2853 x 2007, 3 pixels to a point):

- Shot 5 (shelf, side menu): a page-cream strip exactly 120 px (40 pt) wide stands left of the side menu, top to bottom.
- Shot 6 (shelf, bottom bar): the white bar starts at the same 120 px. On the right it runs to the screen edge.
- In both, the clock and Wi-Fi column is on the right, and the content keeps about 84 pt clear of it. Nothing of the system's is drawn on the left.

Read in the code on `origin/main` (2026-12-25):

- `FoldLayout.ContentLeftInset` returns `DuoIslandStrip` (40) for the inner Duo only.
- `GalleryPage.ApplyShapeOnce` sets it as the whole page's left padding, so only the page's own colour can show there: neither the side menu nor the bottom bar can reach the edge.
- The same value pads `FirstRunPage`, the onboarding voice and languages pages, `RecordPage` and `OpenBookLayout`, and is subtracted in `OnboardingLayout` and `StoreLayout`.
- The side menu's tabs (`CornerTabs`, rail shape) use `SafeAreaEdges.None`; the bottom bar and `ShelfHeader` use `Container`.

Likely, not shown: the system reports no left safe area on the inner screen, so the 40 pt is only the guess. The pictures fit this (the bar's items sit evenly from 120 px) but no log gives the value. The other landscape rotation was not photographed.

## Decisions (the session's own, 2026-12-25)

1. The guess goes: the inner Duo gets no left strip, the same as the outer (Slice 714 decision 2 kept it only until a real inner shot). Slice 403 Decision 1 already says real safe areas replace the guesses, so the mocks' 40 pt strip is not kept.
2. The side menu's and bottom bar's background reaches the screen edge. Their content keeps the system's safe inset, on whichever side the system reports one.
3. Android foldables behave the same: background to the edge, content clear of a cutout or the system bars. Same code, no platform branch.

## Work

1. [ ] First change and probe: remove `ContentLeftInset` and `DuoIslandStrip` and their callers (tests updated), then run the inner Duo shots on GitHub from this branch. Write here where the side menu, bottom bar and first content start in shots 5 and 6.
2. [ ] The side menu keeps its content clear of a left safe area with its background still at the edge (`CornerTabs` rail shape, `ShelfHeader`); the bottom bar is checked for the same. A test or Debug layout marker shows the rule.
3. [ ] Android foldable: on an emulator of a foldable's inner size with a camera cutout, both landscape rotations, the side menu and bottom bar backgrounds reach the edges and no content sits under the cutout. View the pictures; fix what differs.
4. [ ] Retake inner shots 5 and 6 from the built code and caption them again (`tools/emulator/store-captions.ps1 -Form iphone-duo-inner`). View both, and shots 1 to 4 of the same run, since the reader and record pages lose the strip too. No store write: nothing is uploaded or submitted.

## Verification

In the raw inner shots 5 and 6 the pixel at x = 0 has the menu's or bar's own colour beside the menu and bar, not the page cream. No content is under the clock column. The Dino tests pass.

## Not yet verified

- [needs Mac/GitHub inner Duo run] Item 1 code is written (`ContentLeftInset`, `DuoIslandStrip` and all callers removed, tests updated); the inner Duo shot run and the write-up of where the side menu, bottom bar and first content start in shots 5 and 6 are not done.
- [needs Mac/GitHub inner Duo run] Item 2: `CornerTabs` rail now sets `SafeAreaEdges` Left = Container (background still at the edge); the bar and `ShelfHeader` already use Container. Not seen on a device; no layout marker or test was added, since a safe-area rule has no pure part.
- [needs Android foldable emulator] Item 3 not run.
- [needs emulator/Mac] Item 4 (retake inner shots 5 and 6, captions) not run.
