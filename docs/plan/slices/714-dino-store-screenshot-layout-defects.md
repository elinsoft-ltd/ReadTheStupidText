# Slice 714 — Dino: store screenshot layout defects (Duo titles and menu dots, caption clips the icon)

**Product:** Dino

*Built: items 3 to 5 (mock F on the outer Duo) merged 2026-12-25 as PR #2534 (ec829d166), items 1 and 2 merged 2026-12-24 as PR #2477 (4e9e8e0d7). Not verified on a real iPhone Duo or a closed Android foldable.*

**Touches:** `src/Dino/DinoReader.App/**/*Shelf*` (shelf layout on iPhone Duo), `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/TileOverlay.xaml`, `src/Dino/DinoReader.App/TileOverlay.xaml.cs`, `src/Dino/DinoReader.App/CornerTabs.cs`, `src/Dino/DinoReader.App/StoryLanguageButton.cs`, `src/Dino/DinoReader.App/ShelfEdges.cs`, `src/Dino/DinoReader.App/ShelfHeader.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs`, `docs/design/dino-reader/2026-12-25-duo-outer-shelf/**`, `src/Dino/DinoReader.Core/ShelfTitleRules.cs`, `src/Dino/DinoReader.Core/FoldLayout.cs`, `tests/Dino/DinoReader.Tests/**`, `tools/dino/promo/store/*`, `tools/emulator/*.ps1` (caption rendering), `docs/store-listings/screenshots/dino/*`

**Untried:** none

**Analytics:** none: a layout change of an existing screen and of store pictures, no new control or choice.

## Why

Found while running Slice 504 Part B (2026-12-22), moved out by the plan cleanup 2026-12-23. These are layout defects in store screenshots, not part of the "ages 1 to 9" work.

## Premise (read 2026-12-24)

- Newest outer Duo shots (draft release of run 51615252127): the screen is 466 pt wide with 3 columns of covers about 90 pt wide. Titles are cut ("the Beanst…", "Billy Goats…"), and the 34 pt menu circle takes 38% of a cover's width, over the printed title.
- The app keeps a guessed 40 pt strip free on the left (`FoldLayout.ContentLeftInset`), while the real clock and island column is on the right (about 84 pt) and is already kept free. The shelf loses both.
- Raw phone shot 6 is 1080 x 1823 with `statusBarPx` 128. The status icons end at about y 68, the Dino icon starts at y 124, and the frame cuts 128 px: the icon loses its top 4 px and touches the band.

## Decisions (the session's own, 2026-12-24)

1. The outer Duo keeps its 3 columns (mock DO1).
2. The outer Duo gets no guessed left strip: `ContentLeftInset` returns 0 for it and the system safe area does the work (Slice 403 Decision 1: the real safe areas replace the guesses). The inner Duo keeps 40 until a real inner shot shows its safe area.
3. Narrow covers means the phone chrome (`ChromeFamily.Phone`) with 3 or more columns. There a title is 13 pt and takes up to 3 lines, and the menu circle is 26 dp, 4 dp in, with a 14 dp glyph; the tap area stays 48 dp. Every other shelf keeps 2 lines, its title size, and 34 / 8 / 18 dp (Slice 618). Same values on Android and iOS.
4. The caption frame leaves clear air above the app: the phone form cuts 36 px less at the top (92 px, still below the status icons' end at about 68) and its band is 36 px shorter (252 px), so the bottom cut, the picture size and the capture size (1080 x 1823) do not change.
5. **Owner, 2026-12-25, mock F.** On the outer Duo only the header row (icon, "My stories", flag button) keeps clear of the clock and island column. The cover grid and the tab bar use the full width, with 16 pt on both sides, and 3 columns stay. The menu circle stays at the top right with Slice 618's values (34 dp, 8 in, 18 dp glyph, 48 dp tap area), and titles go back to the normal shelf size and 2 lines. Decision 3's values no longer apply to the outer Duo; the rule goes if no other screen uses it. Some overlap of the circle with printed cover art is accepted, as on every other shelf.
6. **The session's own, 2026-12-25: the covers start below the clock and the ring.** The numbers below show them beside the first row of covers, not beside the header, so a full-width grid placed right under the header would have them on top of the third cover. The owner asked for both "full width" and "nothing under the clock/island", so the header area on the outer Duo reaches to just below the ring (about 160 pt) and the full-width covers start there. The cost is about 85 pt of height.

## The outer Duo's right column (measured 2026-12-25)

From shots 5 and 6 of draft release `store-shots-dino-iphone-duo-outer-51641105745-1` (1398 x 2034 px, 466 x 678 pt at 3x):

- The app's content and the tab bar's line stop at 382 pt, so iOS keeps 84 pt free on the right for the full height, tab bar included.
- What the system draws there is only the clock and the ring: 397.7 to 438.7 pt across, 86.7 to 151.0 pt down. The rest of the column is empty.
- The covers start at 76 pt today. Mock F's third cover would span 312 to 446 pt, so it would be under both.

## Work

- [x] 1. iPhone Duo store shots (run 50968868672): book titles are truncated and the menu dots overlap the covers. Reproduce, then fix the layout (Decisions 1 to 3). The shelf tile, its title height probe and the Reorder tile (`ShelfReorderTiles.cs`) take the same line count from Core; Core tests for each value. Verify: retaken Duo shots viewed.
  - Built in Core and the app (`src/Dino/DinoReader.Core/ShelfTitleRules.cs:81`, `src/Dino/DinoReader.Core/FoldLayout.cs:358`).
  - The outer Duo stills were retaken on GitHub at e00740957 (run 51641105745, draft release `store-shots-dino-iphone-duo-outer-51641105745-1`). All six were viewed. Every title on the two full shelf rows is whole. The empty strip at the screen edge is gone. The reader and record pages are intact.
  - The menu circle went from 34 to 26 dp. It still covers a few printed letters at the top right of most covers in shot 6 (unlocked shelf). Shot 5 (locked shelf) has no circles. The circle was not moved, because the owner decided the top right place (Slice 618 decision 1). See *Open point for the owner*.
  - Run 51641105745 itself ended as failed. After the six stills, flow `store-shot-ios-duo-video-1-reading` stopped with "Screen recording failed to start: RECORDING_FAILED exit_code=22" and hit its 1200 s limit (exit 124). No layout check failed. No preview video was made. No finished earlier run of that flow was found to compare with.
- [x] 2. Captioned phone shot 6: the caption band clips the top of the Dino icon. Fix the caption rendering (Decision 4), with a self-test for the cut, the band and the unchanged capture size; re-render, verify every captioned phone language set with the size check and a viewed sheet.
  - The caption frame is fixed, with a self-test for the cut, the band, the unchanged capture size and the unchanged caption start size (81 px).
  - 21 languages x 7 phone pictures were re-rendered. The size check was ok for each. They were viewed: the icon is whole in shot 6 in every language.
  - Merged in dino-marketing PR 12 (68f291de2). Nothing was pushed to a store.

- [x] 3. The covers and the tab bar use the full width on the outer Duo (Decisions 5 and 6).
  - The header keeps clear of the system's right column. The cover grid ignores that inset and has 16 pt on both sides; the tab bar runs edge to edge. The Store, Settings and Playlists contents keep today's safe area.
  - The covers' own list area starts below the clock and camera ring, so scrolled covers never pass under them.
  - The column count, the Reorder layer and the title height probe use the new width.
  - Core tests for the outer Duo's sides, first row and tile sizes, and that the inner Duo, phones, tablets and Windows do not change.
- [x] 4. Decision 3's narrow-cover rule: list every screen that still has `ChromeFamily.Phone` with 3 or more columns (the closed Android foldables too). If none is left, remove the rule and its tests. If one is, keep the rule for it only. Write the answer here.
  - Answer (read in the code 2026-12-25): the rule stays, for the closed Galaxy Z Fold8. An ordinary phone's shelf has 2 columns (`ShelfTitleRules.Columns`) and so has the closed Fold8 Ultra (`FoldLayout.OuterShelfColumnsUltra`); the closed Fold8 has 3 (`OuterShelfColumns`) on a 411 wide phone bar. Any closed Android foldable whose size is nearer the Fold8's than the Ultra's counts as one (`AndroidScreenOf`), and so does a half-width split (under 600) on the inner Fold8 or inner Duo (`EffectiveScreen`). The closed Duo is left out (`ShelfTitleRules.TileSizesOf`). A Split View half of the inner Duo keeps the narrow values: iOS reports its window as the outer screen, and it can be wider than the closed screen (about 475 x 669, half of the simulator's 951 x 669 pt inner screen, against 466 x 678), so no width tells them apart. The full-width rule also asks that the window fill its display (`FoldLayout.FillsDisplay`, compared in `IosFoldAdapter` against the main display; 1 pt tolerance). The retake in item 5 shows full width on the closed Duo simulator, which the code allows only when the window fills its display. The Debug `[Fold] insets` line did not appear in the CI job log, and a real Duo has not been tried.
- [x] 5. Retake the outer Duo stills (`dinoreader-ios-sim.yml`, `duo_store_shots=true`, `duo_display=outer`) and view all six: every title whole, the circle at the top right, nothing under the clock or the ring, reader and record pages intact. Write the run, the draft release and the measured numbers here.
  - Run 51769100565, attempt 3: success, the preview video included. Draft release `store-shots-dino-iphone-duo-outer-51769100565-3`. Attempt 1 got no macOS runner. Attempt 2 took shots 1 to 5, then the Maestro driver died on shot 6.
  - All six were viewed. Nothing is under the clock or the ring. Only the header keeps clear of the right column; the covers and the tab bar use the full width. The reader and record pages are intact.
  - The first row's titles are whole. One whole row shows with its titles (the old stills showed 2). A second row of covers shows, with its titles below the tab bar, because the covers start below the ring (Decision 6).
  - In shot 6 the 34 dp circle covers a few printed cover letters (accepted overlap, Decision 5).
  - Measured: the right safe inset is 84 pt for the full height (from the shots of run 51641105745: the content and the tab bar stopped at 382 of 466 pt). Only the clock and the ring are drawn there, 397.7 to 438.7 x 86.7 to 151.0 pt. No public iOS API gives the ring's bottom, so Core holds a constant of 160 pt. The app's own reported insets were not read back.

## Open point for the owner

- Resolved 2026-12-25: the owner chose mock F (Decision 5).
- With the covers starting below the ring, only one row shows its titles. Mock F draws two whole rows, but no clock.

#### Design

`docs/design/dino-reader/2026-12-25-duo-outer-shelf/project/OptF.dc.html` (board F; its README holds the owner's prompt). From the board: covers 134 x 179, 14 between columns, 16 between rows, 16 at the sides; circle 34, 8 in, glyph 18; titles 14, 2 lines. Header, on the closed Duo's Books tab only: padding 16 left, 14 top, 10 bottom, nothing at the right beyond the system's 84 pt; gap 10; icon 36, radius 10; title 21; a flag pill 44 tall (flag 30, chevron 14, 66 wide). The other tabs keep the phone's header. The board does not draw the clock (Decision 6).

## Tests

- The `test-map` groups ran on GitHub after the pushes (PR checks).
- The touched Core test classes passed locally, 248/248.
- The Android and iOS Debug builds had 0 errors.

#### From review

review read: D:/ReadTheStupidText-worktrees/reviews/s714-high.md findings 4/4 "Play phone caption start size drops from 80 px to 70 px"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-check.md findings 1/1 "A phone caption that shrinks with the shorter band does not fail the self-test"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-dm-medium.md findings 3/3 "Korean captions wrap inside a word"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-dm-high.md findings 5/5 "The white menu circles cover the ends of printed titles"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-check2.md findings 1/1 "The help text still says the Play phone band is 15% and the status bar is cut off"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-full-high.md findings 4/4 "A Split View half on the inner iPhone Duo gets the closed-Duo full-width layout."
review read: D:/ReadTheStupidText-worktrees/reviews/s714-full-check.md findings 2/2 "A Split View half of the inner iPhone Duo still gets the closed-Duo layout"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-full-check2.md findings 3/3 "The window is compared with the app's main display, not with the screen the scene is on."

The reviews of items 3 to 5 (`s714-full-high.md`, `s714-full-check.md`) found one important finding each, both applied. No review of items 1 and 2 found an important finding. In the picture review at level high, the review's own fork had rated the two caption findings (#1 and #2) important; the reviewer lowered them to small.

- Applied #1 (`reviews/s714-high.md`), the caption text size, in 48224766. The check pass covered that fix.
- Skipped #2 (`reviews/s714-high.md`): "The four menu-circle resources have no XAML default" - small, so the merge gate records it here and does not fix it.
- Skipped #3 (`reviews/s714-high.md`): "Comment still says content clears the Duo's 40 pt island strip" - small, so the merge gate records it here and does not fix it.
- Skipped #4 (`reviews/s714-high.md`): "A space was lost in the ShelfSizes doc comment" - small, so the merge gate records it here and does not fix it.
- Skipped #1 (`reviews/s714-check.md`): "A phone caption that shrinks with the shorter band does not fail the self-test" - small, so the merge gate records it here and does not fix it.
- Skipped #1 (`reviews/s714-check2.md`, the check after main was merged in): "The help text still says the Play phone band is 15% and the status bar is cut off" - small, so the merge gate records it here and does not fix it.
- Skipped #1 (`reviews/s714-dm-medium.md`): "Korean captions wrap inside a word" - small and outside this slice's change, kept as follow-up 2.
- Skipped #2 (`reviews/s714-dm-medium.md`): "Small one-line captions in pl, ro, uk, ru, ar, fa" - small and older than this slice, kept as follow-up 2.
- Skipped #3 (`reviews/s714-dm-medium.md`): "Menu dots cover part of two book titles on the covers" - small; Decision 3 keeps the two column shelf as it was (Slice 618).
- Skipped #1 (`reviews/s714-dm-high.md`): "Korean captions break inside a word" - small and outside this slice's change, kept as follow-up 2.
- Skipped #2 (`reviews/s714-dm-high.md`): "forced onto one small line" - small and older than this slice, kept as follow-up 2.
- Skipped #3 (`reviews/s714-dm-high.md`): "Older than this change and already tracked" - small; follow-up 1 covers the re-render after Slice 718.
- Skipped #4 (`reviews/s714-dm-high.md`): "The white menu circles cover the ends of printed titles on the book covers" - small; Decision 3 says "Every other shelf keeps 2 lines, its title size, and 34 / 8 / 18 dp (Slice 618)".
- Skipped #5 (`reviews/s714-dm-high.md`): "the Debug countdown-hide hook empties the label but keeps the chip" - small, so the merge gate records it here and does not fix it.
- Applied #1 and #2 (`reviews/s714-full-high.md`): the Split View half (that fix, a minimum width, was replaced after the check pass) and mock F's header.
- Skipped #3 (`reviews/s714-full-high.md`): "Every tab switch on the closed Duo resizes the hidden covers list by about 84 pt" - small, so it is listed here and not fixed; look for a stall or a lost scroll position in the simulator.
- Skipped #4 (`reviews/s714-full-high.md`): "clears any layout equal to None, not only the ones it set" - small, so it is listed here and not fixed; no layout in those trees declares None today.
- Applied #1 (`reviews/s714-full-check.md`): the minimum width is replaced by "the window fills its display".
- Skipped #2 (`reviews/s714-full-check.md`): "The flag pill differs from mock F in two strokes." - small, so it is listed here and not fixed.
- Skipped #1 (`reviews/s714-full-check2.md`): "The window is compared with the app's main display, not with the screen the scene is on." - small, so it is listed here and not fixed.
- Skipped #2 (`reviews/s714-full-check2.md`): "A window that turns into a non-foldable shape keeps the last published" - small, so it is listed here and not fixed.
- Skipped #3 (`reviews/s714-full-check2.md`): "line lost the space before" - small, so it is listed here and not fixed.

## Follow-ups

Each is older than this slice or outside it.

1. Slice 718 (PR 2480, merged 2026-12-24) changed shot 4's caption from 15 to 22 languages, and Hindi captions reached main the same day, both after these pictures were made. All phone sets now need a re-render with this tool, Hindi included. There is no Hindi set now.
2. Captions in uk, ro, ru, pl, ar and fa are forced onto one small line. The cause is `$MaxLineHeights = 3.0` (`tools/emulator/store-captions.ps1:39`), used by `Get-FittingFont`: two lines measure 3.35 x the font size in Andika and 3.25 x in Vazirmatn. Korean shots 1 to 3 break inside a word. Chinese shot 3 leaves one character alone. **Done by Slice 736** (merged, PR #2628, 2026-12-26): at most two counted lines, Korean wraps only between words, no one-character Chinese line, all 22 phone languages rendered again and every caption band read by eye. Not checked: the iPhone Duo captioned sets were last rendered on 2026-12-25, before 736; they get the new wrapping when the PC renders them (Slice 750 item 2).
3. dino-marketing PR 8 (raw shots, Slice 504) needs main merged in, keeping the phone captioned files of PR 12.
4. The retaken outer Duo stills are only in the draft release above. dino-marketing PR 11 (Slice 444) holds the old ones.

#### Not yet verified

- [phone] Opening and closing a foldable with Reorder or the menu tip open.
- [phone] The new layout on a real iPhone Duo or a closed Android foldable.
- [session] The inner Duo shelf.
- [session] On the closed Duo, the Playlists, Store and Settings tabs, Reorder, the shelf banners and the lock hint were not looked at.
- [session] A Split View half of the inner Duo has not been seen on a simulator.

#### Small review findings (not fixed)

- 19 lines, moved to docs/plan/small-findings.md
