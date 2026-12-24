# Slice 714 — Dino: store screenshot layout defects (Duo titles and menu dots, caption clips the icon)

**Product:** Dino

*In progress (claimed).*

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

- [ ] 1. iPhone Duo store shots (run 50968868672): book titles are truncated and the menu dots overlap the covers. Reproduce, then fix the layout (Decisions 1 to 3). The shelf tile, its title height probe and the Reorder tile (`ShelfReorderTiles.cs`) take the same line count from Core; Core tests for each value. Verify: retaken Duo shots viewed.
- [ ] 2. Captioned phone shot 6: the caption band clips the top of the Dino icon. Fix the caption rendering (Decision 4), with a self-test for the cut, the band and the unchanged capture size; re-render, verify every captioned phone language set with the size check and a viewed sheet.
