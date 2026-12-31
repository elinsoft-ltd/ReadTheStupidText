### Slice 738 — Dino: on the open iPhone Duo the side menu and bottom bar reach the screen edge
**Product:** Dino

*Plan-cleanup check 2026-12-25: close. Built and merged as PR #2556 (e75f6890f), 2026-12-25 19:39 UTC, items 1-4 done; inner run 51823867040 reads `success`; `ContentLeftInset` and `DuoIslandStrip` are gone from `src` and `tests` on `origin/main`. The new captioned inner 5 and 6 are not on the marketing repo's `main` (0 of the 44 PNGs in `reviews/s738-captions` match a file there): that is Slice 444's store set, moved to the plan's Outstanding work, as is small finding (a).*

*Planned (new 2026-12-25, a finding of Slice 444).* 2026-12-25: the start condition on Slice 444 is over and removed: the slice needed only the inner Duo screenshot run of PR #2500, which merged 2026-12-25 16:25 UTC; the rest of Slice 444 is not needed here.

**Untried:** the safe area the inner iPhone Duo reports on its left edge. It is read from store pictures only, not from a value the app or the system wrote.

**Analytics:** none: layout only, no screen, button or choice changes.

**Touches:** `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfHeader.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/OpenBookLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldBookTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreLayoutTests.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines; added at the claim: a caller of `ContentLeftInset` the plan did not list), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines; a caller Slice 701 part B added while this slice was open)

third review: code conflict with main (Slice 701 part B added a caller of the removed `ContentLeftInset`) (history: resolved, PR #2556 merged 2026-12-25)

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

1. [x] First change and probe: remove `ContentLeftInset` and `DuoIslandStrip` and their callers (tests updated), then run the inner Duo shots on GitHub from this branch. Write here where the side menu, bottom bar and first content start in shots 5 and 6.
2. [x] The side menu keeps its content clear of a left safe area with its background still at the edge (`CornerTabs` rail shape, `ShelfHeader`); the bottom bar is checked for the same. A test or Debug layout marker shows the rule.
3. [x] Android foldable: on an emulator of a foldable's inner size with a camera cutout, both landscape rotations, the side menu and bottom bar backgrounds reach the edges and no content sits under the cutout. View the pictures; fix what differs.
4. [x] Retake inner shots 5 and 6 from the built code and caption them again (`tools/emulator/store-captions.ps1 -Form iphone-duo-inner`). View both, and shots 1 to 4 of the same run, since the reader and record pages lose the strip too. No store write: nothing is uploaded or submitted.

## Verification

In the raw inner shots 5 and 6 the pixel at x = 0 has the menu's or bar's own colour beside the menu and bar, not the page cream. No content is under the clock column. The Dino tests pass.

## Built

- `ContentLeftInset` and `DuoIslandStrip` and all callers are removed: `FoldLayout`, `OnboardingLayout`, `StoreLayout`, `GalleryPage`, `FirstRunPage`, `OnboardingNotifyPage`, `OnboardingSteps.Languages`, `OnboardingListenPage`, `RecordPage`, `OpenBookLayout`.
- `CornerTabs`: the rail has `SafeAreaEdges` Left = Container; the bar root is (None, Container, None, Container) with the items Grid clearing the side insets, restored after `ShelfEdges.Apply` in the full-width case.
- A Debug-only "[Fold] edges" marker shows the rule.
- `ShelfHeader.cs` needed no change: it already insets the rail's content (`SafeAreaEdges` Container) and paints the rail wash to the edge.

## Changed from the plan

The bar line and the full-width bottom inset were changed while building (found by the Android device check and by the second check pass).

## Verified

- Item 1: inner Duo run 51823867040 (head 54e04acb8, conclusion success). Raw pictures 2853 x 2007. Shot 5: the side menu's colour #FFE9C7 starts at x = 0, its first content at x = 96 px (32 pt). Shot 6: the bottom bar is white from x = 0 to the right edge, the first book covers start at x = 84 px (28 pt). Nothing is under the clock column. Shots 1 to 4 viewed: fine.
- Item 2: the `ShelfHeader` inset plus the rail and bar rules above; the "[Fold] edges" marker shows it.
- Item 3: Android emulator (foldable inner size, tall cutout, both landscape rotations): menu and bar backgrounds reach the edges, nothing under the cutout.
- Item 4: inner shots 5 and 6 captioned in 21 languages (42 files), clock painted out; files on the PC in `D:\ReadTheStupidText-worktrees\reviews\s738-captions` (raw: `reviews\s738-inner-raw`). Caption words en and fa were viewed.

## Not yet verified

- [session] The 42 captioned inner shots are not added to the marketing repo and nothing is uploaded to a store.
- [session] Item 3 is not fully shown: the hook "fold-state fold8-inner" answered ok but the insets log said device=None in the first run.
- [phone] A fold-out phone with a left cutout in landscape: see small finding (a).
- [ios] The inner iPhone Duo was photographed in one landscape rotation only; the other is unchecked, and small finding (a), the cut side-menu labels, may show there too.

## Review

*From review:* no findings skipped (`reviews/s738-medium.md`, `reviews/s738-check2.md`).

- D:/ReadTheStupidText-worktrees/reviews/s738-medium.md
- D:/ReadTheStupidText-worktrees/reviews/s738-check2.md

Fixed finding #1 (s738-check2.md): src/Dino/DinoReader.App/CornerTabs.cs - tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs

#### Small review findings (not fixed)

- (a) On a fold-out phone with a left cutout in landscape the kids' 220 pt side menu cuts its labels ("Boo...", "Loc..."), because the menu's width does not grow by the cutout; likely also so on main by code (`ShelfHeader` already inset it), not run on main. *(Plan cleanup 2026-12-31, by code on `origin/main`, not run: still so. The shelf rail is the fixed `FoldLayout.InnerShelfRail` 220 with no inset added, and `CornerTabs.FitBarLabel` shrinks bar labels only, never rail labels.)*
- (b) `StoreLayout.PanesOf`'s `leftInset` parameter is now always 0 in `src`, and so is `FoldLayout.SpreadColumnsOf`'s; the comments on both still describe the Duo's left strip.
- (e) The open-book divider would sit off the fold if a left inset appeared again (the builder's note, not run).
- (c) The "[Fold] edges" marker reads positions before the native arrange, so early lines can be old.
- (d) Android `safeLeft` in the marker counts the cutout only.
