# Slice 714 — Dino: store screenshot layout defects (Duo titles and menu dots, caption clips the icon)

**Product:** Dino

*Built 2026-12-24 (PR #2477), not merged yet. Not yet verified on a real iPhone Duo or a closed Android foldable. One open point for the owner: the menu circle still covers a few printed letters.*

**Touches:** `src/Dino/DinoReader.App/**/*Shelf*` (shelf layout on iPhone Duo), `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/TileOverlay.xaml`, `src/Dino/DinoReader.App/TileOverlay.xaml.cs`, `src/Dino/DinoReader.Core/ShelfTitleRules.cs`, `src/Dino/DinoReader.Core/FoldLayout.cs`, `tests/Dino/DinoReader.Tests/**`, `tools/dino/promo/store/*`, `tools/emulator/*.ps1` (caption rendering), `docs/store-listings/screenshots/dino/*`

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

## Open point for the owner

- On the narrow covers of the outer Duo, should the menu circle stay at the top right, or may it use another corner? Bottom right is free of titles on most covers.

## Tests

- `test-map.mjs run` exit 0 on 1cb8579ea. 10 groups passed on GitHub. The Android, iOS and Windows builds passed.

#### From review

review read: D:/ReadTheStupidText-worktrees/reviews/s714-high.md findings 4/4 "Play phone caption start size drops from 80 px to 70 px"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-check.md findings 1/1 "A phone caption that shrinks with the shorter band does not fail the self-test"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-dm-medium.md findings 3/3 "Korean captions wrap inside a word"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-dm-high.md findings 5/5 "The white menu circles cover the ends of printed titles"
review read: D:/ReadTheStupidText-worktrees/reviews/s714-check2.md findings 1/1 "The help text still says the Play phone band is 15% and the status bar is cut off"

No review found an important finding. In the picture review at level high, the review's own fork had rated the two caption findings (#1 and #2) important; the reviewer lowered them to small.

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

## Follow-ups

Each is older than this slice or outside it.

1. Slice 718 (PR 2480, merged 2026-12-24) changed shot 4's caption from 15 to 22 languages, and Hindi captions reached main the same day, both after these pictures were made. All phone sets now need a re-render with this tool, Hindi included. There is no Hindi set now.
2. Captions in uk, ro, ru, pl, ar and fa are forced onto one small line. The cause is `$MaxLineHeights = 3.0` (`tools/emulator/store-captions.ps1:39`), used by `Get-FittingFont`: two lines measure 3.35 x the font size in Andika and 3.25 x in Vazirmatn. Korean shots 1 to 3 break inside a word. Chinese shot 3 leaves one character alone.
3. dino-marketing PR 8 (raw shots, Slice 504) needs main merged in, keeping the phone captioned files of PR 12.
4. The retaken outer Duo stills are only in the draft release above. dino-marketing PR 11 (Slice 444) holds the old ones.

#### Not yet verified

- [phone] Opening and closing a foldable with Reorder or the menu tip open.
- [phone] The new layout on a real iPhone Duo or a closed Android foldable.
- [session] The inner Duo shelf.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/TileOverlay.xaml:38 The four menu-circle resources have no default in XAML (reviews/s714-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1128 Comment still says "Duo's 40 pt island strip" (reviews/s714-high.md #3)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:167 A space was lost in the `ShelfSizes` doc comment (reviews/s714-high.md #4)
- tools/emulator/test-store-captions.ps1:145 A caption that shrinks is printed but does not fail the test (reviews/s714-check.md #1)
- tools/emulator/store-captions.ps1:8 The help text still says the Play phone band is 15% and the status bar is cut off; the comment at line 58 is out of date too (reviews/s714-check2.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/ko/store-dino-phone-2-voices.png:1 Korean captions wrap inside a word; Chinese shot 3 leaves one character alone (reviews/s714-dm-medium.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/uk/store-dino-phone-1-picture.png:1 Small one-line captions in pl, ro, uk, ru, ar, fa (reviews/s714-dm-medium.md #2)
- dino-marketing store-listings/screenshots/dino/phone/store-dino-phone-6-ages.png:1 Menu dots cover part of two book titles on the two column phone shelf (reviews/s714-dm-medium.md #3)
- dino-marketing store-listings/screenshots/dino/phone-captioned/ko/store-dino-phone-1-picture.png:1 Korean captions break inside a word; Chinese shot 3 leaves one character alone (reviews/s714-dm-high.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/uk/store-dino-phone-1-picture.png:1 Captions in uk, ro, ru, pl, ar, fa are forced onto one small line (reviews/s714-dm-high.md #2)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-4-language.png:1 Shot 4 says "15 languages" in all 21 languages (reviews/s714-dm-high.md #3)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 White menu circles cover the ends of printed titles on the covers (reviews/s714-dm-high.md #4)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 Beside "My stories" is a pill holding only a lock icon (reviews/s714-dm-high.md #5)
