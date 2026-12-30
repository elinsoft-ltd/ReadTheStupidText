### Slice 779 — Dino: the `store-tablet` and `spkfirst-pages` flows fail

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Touches:** `.maestro/dino/store-tablet.yaml` (under 20 lines), `.maestro/dino/spkfirst-pages.yaml` (over 20 lines), `.maestro/dino/dino-tablet-upright-pages.yaml` (under 20 lines); `src/Dino/DinoReader.App/StorePage*` only if the app is at fault.

**Analytics:** none: test flows; a user-facing change found here adds its own.

**Found** by the final live checks of 2026-12-30, on debug builds of 05f6d6129 (source-equal, not the released build). Logs: `D:\ReadTheStupidText-worktrees\reviews\lc-fin-bb74e\`. Causes (read from the failed runs' logs and screenshots):

- `store-tablet`, tablet emulator: `scrollUntilVisible StoreThemeShortReads` (yaml line 106) did not find the row in 60 s, after `shot-PadMain`; the app logged `shape=tablet columns=4 themes=3`. The app is fine: the tile was fully visible in `shot-PadMain` and at the page's bottom (y 1856-1976). **Likely cause, not proven until a device run:** `centerElement: true` on a tile at the end of the page, which can never reach the centre, so Maestro keeps swiping. Maestro's source (`Orchestra.scrollUntilVisible`) loops until the timeout with no end-of-list stop, and gives up centring only after about 4 tries, so the exact path is unconfirmed. Fix: `centerElement` dropped. It is the only scroll in the flow.
- `spkfirst-pages`, S21: the flow waited for `StoryTile` before `import-test-book`. No book ships in the app (`items=0`, empty "My stories"), so it passed only with books left over from earlier flows. Fix: wait for `GalleryTitle`, import, then wait for `StoryTile` (90 s, a slow first import took over 20 s). (Batch 3 added `clearState` and the pretend store, see above; the retry block is kept.)
- `dino-tablet-upright-pages`: same fault (clearState plus skip-first-run, then `StoryTile` with no import, and the shelf is empty). Fixed: it waits for `GalleryTitle` (the header container in `ShelfHeader.cs` always carries it, books or not). The rest of the flow (LockChip, Settings, Backup) needs no book. PR #2814 claims the file only by a glob and does not change it.

**Device run at e6a5fef (PC, batch 3 input):** `dino-tablet-upright-pages` passed (tablet emulator, 60 s); unchanged.

- `store-tablet`: `scrollUntilVisible StoreThemeShortReads` now passes in 2.0 s, so dropping `centerElement` fixed that step (confirmed by the device run). The next step, `tapOn id: StoreAllBooks` after `shot-PadMain-themes`, failed with "Element not found" after 14.9 s, no crash; the screenshot shows the theme tiles at the bottom edge and no All books button. **Likely cause (read from `StorePage.xaml`, not yet run):** the button (`HomeAllBooks`) comes after the theme tiles (`HomeThemes`) and before Restore, so it is below the screen. Fix: `scrollUntilVisible StoreAllBooks` (speed 90, `centerElement: false`, 60 s), as `helpers/open-store-book.yaml` does. Steps after the tap have never run on a device; **checked by reading only** against the app code: `StoreAllBooksPage`, `AllBooksCount`, `AllBooksAddFilter` (`StorePage.AllBooks.cs`), `FilterShow`, `FilterSheetKidsFavourite` (`"FilterSheet" + ChoiceId`, `StorePage.Filter.cs`), `FilterChipKidsFavourite` (`StorePage.AllBooks.cs`), the book page ids and `StoreBookPlus` (the tablet moves the buttons into the header grid, so they are on screen), `ReadingPreviewChip`, `PreviewEnd`, `PreviewEndPlus`, `PreviewEndBack`, `StorePlusPage`, `StorePlusHeadline`, `StorePlusBack`. Every id exists; no later step was changed. The pop-up scrim taps (`4%,50%`, `4%,30%`) and the swipe on the preview page cannot be checked by reading.
- `spkfirst-pages`, Samsung S21: the waits for `GalleryTitle` and `StoryTile` passed; `open-book id: the-tortoise-and-the-hare page: 3` then failed on all 4 tries with `HOOK open-book failed no reading screen`. The log has `[Purchases] subscription state=Expired grants=False`, `shelf total=4 shown=2 lapsed=2`, `shelf stamped sold=2 bought=0`, `price read at start: 23 saved books`. **Likely cause (inferred from code and that log, not logged per book):** the book is locked: `StoryActions.ReadAsync` returns false when `BookSales.IsLocked`. The dev app held an ended test subscription, unlock records and a saved live list from earlier flows, so the shelf was not empty either. **A clean start alone may not be enough:** `BookAccess.ShelfAccessOf` makes a sold book with no unlock record `LockedUnbought` once a store read has completed (`ReadCompleted`), unless the account owns it or a subscription runs; a freshly imported tortoise book that the live list sells would lock the same way. Fix: `clearState` (with its comment line), `test-store mode=rich`, then `fake-purchases mode=on paid=tortoise-and-hare owned=tortoise-and-hare` before `skip-first-run lang=en` (the order of `store-cancel-audio.yaml`), and `fake-purchases mode=off` in `onFlowComplete`, which switches the real store back on. An owned sold book is `Readable` whatever the subscription says. No app code changed; the retry block is kept.

**Found, not fixed here:** `spkfirst-play.yaml` and `spkfirst-action-after.yaml` wait for `StoryTile` before `import-test-book` (same fault as `spkfirst-pages`); they open the same book (`the-tortoise-and-the-hare`) and so may meet the same lock.

**Work items**

- [x] 1. Find why each flow fails (flow, test data or app) and fix it.
- [ ] 2. Run `store-tablet` to its end and `spkfirst-pages`; then run `dino-tablet-upright-pages`, which got no result (cut by the time limit).

**Done when** all three flows pass.
