### Slice 753 — Dino: shelf covers go out of line and touch after the list changes
**Product:** Dino

*Planned (2026-12-26, seen on the S21). No outside waits.*

*Cleanup check 2026-12-26 (origin/main 307dd3b17): keep open, items 1 to 4 are not built (no `ShelfSpacingRefresh.cs`, no `dino-shelf-columns.yaml`, no remote branch named for 753). The picker holds it only for its place in the order (behind 701f).*

*Cleanup check 2026-12-27 (origin/main c7438ef5a): keep open, items 1 to 4 are still not built (no `ShelfSpacingRefresh.cs`, no `InvalidateItemDecorations` in `src/`, no `dino-shelf-columns.yaml`, no remote branch or build PR for 753; only the plan PR #2592). The code the likely cause names is unchanged (`InsertNew` at `ShelfTileSync.cs` line 156, `ApplyShelfEdit` at `GalleryPage.xaml.cs` line 948, MAUI 11.0.20), and there is still no test hook that removes a book. The picker holds it only for its place in the order (behind 698c), not for a wait.*

**Untried:** on Android, that asking the shelf list to recompute its item spacing (`InvalidateItemDecorations`) after an in-place change puts every cover back in its column; the repo has not run this.

**Analytics:** none: layout repair only, nothing new to see or tap.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/ShelfSpacingRefresh.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (over 20 lines), `.maestro/dino/dino-shelf-columns.yaml` (new) (over 20 lines)

**What was seen.** S21 (1080 px wide), store app 1.149.13, 2026-12-26 01:31Z, My stories with 2 columns, right after The Bremen Town Musicians was added from the Store in the same app run:

- Row 1: covers at x 42-522 and 540-1020, an 18 px gap.
- Row 2 (Goldilocks, The Gingerbread Man): 60-540 and 540-1020, no gap, starting 18 px further right.
- Row 3: as row 2.

**Likely cause (read in the code and MAUI 11.0.20 source, not reproduced).** A new book is inserted at the top of the bound list in place (`InsertNew` in `ShelfTileSync.cs` about line 156, called through `ApplyShelfEdit` in `GalleryPage.xaml.cs` about line 952). Android's `SpacingItemDecoration` gives each tile an inset by its column, and nothing recomputes the insets on an add or a remove, so a tile that changes column keeps the old one's. The numbers fit: 18 px is half the 12 dp gap at 3x.

- Removing a book (`RemoveAt`) is likely affected the same way. A reorder rebuilds the list (Clear and Add), so it is likely not; it is checked all the same.
- iOS uses `CollectionViewHandler2`, which sets spacing on the whole row group, so the fault is not expected there (inferred).
- The shelf is also the grown-ups' Books tab. The same applies wherever it has 3 or more columns (landscape, tablet, unfolded).
- The Store's All books list gets a new list on each change, so it is not expected to show this.

**Work items**

1. [ ] Probe: a scripted reproduction on Android. Start with at least 5 books on a 2-column shelf, add one (`import-test-book`, after confirming it takes the same in-place insert as a Store add, else add from the Store) and read every cover's bounds (`uiautomator dump`, or a Debug log marker that also works on iOS). It must fail before the fix. Then try `InvalidateItemDecorations` and write both results here. If the fault does not show, or the cause is another, stop and correct this file before building.
2. [ ] Android: after every change to the shelf list (add, remove, replace a tile, reorder) every cover sits in its column, with the same left edge in every row and the same gap between columns.
3. [ ] iOS: run the same steps on the simulator (`dinoreader-ios-sim.yml`). Fix it if it shows there, or record that it does not, with the bounds read.
4. [ ] The flow covers add, remove and reorder, and compares the bounds of all covers after each. No Debug hook for removing a book was found: add one, or drive the book's own Remove.

**Verification**

- `node .github/scripts/test-map.mjs run`.
- Android (emulator, then the S21): `dino-shelf-columns` fails on `main` and passes on the branch, in portrait and in landscape.
- iOS (simulator): the same flow's bounds are in line after add, remove and reorder.
