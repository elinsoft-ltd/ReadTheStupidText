### Slice 779 — Dino: the `store-tablet` and `spkfirst-pages` flows fail

**Product:** Dino

*Built 2026-12-30: all three flows passed on the PC; merged as PR #2817 (e22d548f2). Test flows only, no release.*

**Untried:** none

**Touches:** `.maestro/dino/store-tablet.yaml` (under 20 lines), `.maestro/dino/spkfirst-pages.yaml` (over 20 lines), `.maestro/dino/dino-tablet-upright-pages.yaml` (under 20 lines); `src/Dino/DinoReader.App/StorePage*` only if the app is at fault.

**Analytics:** none: test flows; a user-facing change found here adds its own.

**Found** by the final live checks of 2026-12-30, on debug builds of 05f6d6129 (source-equal, not the released build). Logs: `D:\ReadTheStupidText-worktrees\reviews\lc-fin-bb74e\`. Causes (read from the failed runs' logs and screenshots):

- `store-tablet`, tablet emulator: `scrollUntilVisible StoreThemeShortReads` (yaml line 106) did not find the row in 60 s, after `shot-PadMain`; the app logged `shape=tablet columns=4 themes=3`. The app is fine: the tile was fully visible in `shot-PadMain` and at the page's bottom (y 1856-1976). **Likely cause, not proven until a device run:** `centerElement: true` on a tile at the end of the page, which can never reach the centre, so Maestro keeps swiping. Maestro's source (`Orchestra.scrollUntilVisible`) loops until the timeout with no end-of-list stop, and gives up centring only after about 4 tries, so the exact path is unconfirmed. Fix: `centerElement` dropped. It is the only scroll in the flow.
- `spkfirst-pages`, S21: the flow waited for `StoryTile` before `import-test-book`. No book ships in the app (`items=0`, empty "My stories"), so it passed only with books left over from earlier flows. Fix: wait for `GalleryTitle`, import, then wait for `StoryTile` (90 s, a slow first import took over 20 s). (That first failing run was on an install already past first run: `skip-first-run past-first-run pending=none`. Batch 3 added `clearState` and the pretend store, see below; the retry block is kept.)
- `dino-tablet-upright-pages`: same fault (clearState plus skip-first-run, then `StoryTile` with no import, and the shelf is empty). Fixed: it waits for `GalleryTitle` (the header container in `ShelfHeader.cs` always carries it, books or not). The rest of the flow (LockChip, Settings, Backup) needs no book. PR #2814 claims the file only by a glob and does not change it. (Read later in `App.CompleteFirstRun`, `App.xaml.cs`: on a first run `skip-first-run` also starts the four test books in the background, so the shelf is empty only until that import lands; the flow was never seen to fail on `StoryTile`.)

**Device run at e6a5fef (PC, batch 3 input):** `dino-tablet-upright-pages` passed (tablet emulator, 60 s); unchanged.

- `store-tablet`: the themes scroll then passed in 2.0 s. The next step, `tapOn id: StoreAllBooks` after `shot-PadMain-themes`, failed with "Element not found" after 14.9 s, no crash; the screenshot shows the theme tiles at the bottom edge and no All books button. Cause (read from `StorePage.xaml`): the button (`HomeAllBooks`) comes after the theme tiles (`HomeThemes`) and before Restore, so it is below the screen. Fix: `scrollUntilVisible StoreAllBooks` (speed 90, `centerElement: false`, 60 s), as `helpers/open-store-book.yaml` does. Before the next run the later steps were checked by reading only against the app code: `StoreAllBooksPage`, `AllBooksCount`, `AllBooksAddFilter` (`StorePage.AllBooks.cs`), `FilterShow`, `FilterSheetKidsFavourite` (`"FilterSheet" + ChoiceId`, `StorePage.Filter.cs`), `FilterChipKidsFavourite` (`StorePage.AllBooks.cs`), the book page ids and `StoreBookPlus` (the tablet moves the buttons into the header grid, so they are on screen), `ReadingPreviewChip`, `PreviewEnd`, `PreviewEndPlus`, `PreviewEndBack`, `StorePlusPage`, `StorePlusHeadline`, `StorePlusBack`. Every id exists; no later step was changed. The pop-up scrim taps (`4%,50%`, `4%,30%`) and the swipe on the preview page cannot be checked by reading; the passing run executed them. **Device run at 112bf81 (PC, tablet emulator RTST_Tablet, API 36, 164.5 s): `store-tablet` passed to its end**, so both causes are confirmed; an earlier run at the same commit was cut by the 10-minute budget after a slow cold boot, with no failed step.
- `spkfirst-pages`, Samsung S21: the waits for `GalleryTitle` and `StoryTile` passed; `open-book id: the-tortoise-and-the-hare page: 3` then failed on all 4 tries with `HOOK open-book failed no reading screen`. The log has `[Purchases] subscription state=Expired grants=False`, `shelf total=4 shown=2 lapsed=2`, `shelf stamped sold=2 bought=0`, `price read at start: 23 saved books`. **Likely cause, never proven (inferred from code and that log, not logged per book):** the book is locked: `StoryActions.ReadAsync` returns false when `BookSales.IsLocked`. The dev app held an ended test subscription, unlock records and a saved live list from earlier flows, so the shelf was not empty either. The flow now marks the book as owned, but no run showed the lock on its own. **A clean start alone may not be enough:** `BookAccess.ShelfAccessOf` makes a sold book with no unlock record `LockedUnbought` once a store read has completed (`ReadCompleted`), unless the account owns it or a subscription runs; a freshly imported tortoise book that the live list sells would lock the same way. Fix: `clearState` (with its comment line), `test-store mode=rich`, then `fake-purchases mode=on paid=tortoise-and-hare owned=tortoise-and-hare` before `skip-first-run lang=en` (the order of `store-cancel-audio.yaml`), and `fake-purchases mode=off` in `onFlowComplete`, which switches the real store back on. An owned sold book is `Readable` whatever the subscription says. No app code changed; the retry block is kept.
- `spkfirst-pages`, Samsung S21 (Android 15), device run at 112bf81, FAILED after 245 s. Clean start, test store rich, fake purchases on, `skip-first-run`, `HOOK import-test-book ok all`, `StoryTile` and `set-language fa` passed (the lock is not what stopped it). Then `open-book id: the-tortoise-and-the-hare page: 3` failed on all 4 tries with `HOOK open-book failed no book the-tortoise-and-the-hare`; the screenshot shows 3 books (Good Enough, Three Little Pigs, Gingerbread Man) and no tortoise. **Cause (read in the code, the log line agrees):** `TestBooks.ImportAfterAsync` (`Testing/TestStore.Books.cs`) skips a sold book when the name is `all` (Slice 346, `IsSoldAsync`), and the flow's own `fake-purchases paid=tortoise-and-hare` sells it; `skip-first-run` starts the same `all`. A book named by id is imported even when sold. **Fix (confirmed by the passing run below):** `import-test-book id: tortoise-and-hare` instead of `all` (`skip-first-run` already starts the other three), the `# expect-log:` line now reads `HOOK import-test-book ok tortoise-and-hare` (the hook logs `ok <names as typed>`), and the retry comment says the shelf already shows three books, so `StoryTile` does not prove the tortoise has landed; the first open is still sent again until the page is up.
  Read as a fresh device runs it (batch 3-2, code only): the fake store marks the tortoise paid and owned (`FakePurchases.SetPaid`, `OwnedProducts`), so `BookPurchases.ShelfAccessOf` finds it bought now and `Readable` whatever the subscription says; `open-book` finds the book by `BookMatch.Find` (source id, id, then the title slug `the-tortoise-and-the-hare`, which the title "The Tortoise and the Hare" gives); the package holds 15 pages, with bundled `fa` and `ar` translations, and the English text is the source, so pages 3 and 4 exist in all three; no pop-up is on a clean start (the rate reminder needs 10 counted opens, `RateReminderSchedule.OpensNeeded`; the flow also expects only `ReadingSurface`, and `HoldForShot` is optional). The run settled what no code read could (the import landing in time, how the pages look).
- `spkfirst-pages`, Samsung S21 (Android 15), device run at df7c91402: **PASS** (94.2 s), every `expect-log` marker found, `HOOK fake-purchases ok off` ran at the end, no crash. The four screenshots show the tortoise book in `fa` (pages 3 and 4), `ar` (page 3) and `en` (page 3).

**Found, not fixed here:** `spkfirst-play.yaml` and `spkfirst-action-after.yaml`; see *For the index pass* below.

**Work items**

- [x] 1. Find why each flow fails (flow, test data or app) and fix it.
- [x] 2. Run `store-tablet` to its end and `spkfirst-pages`; then run `dino-tablet-upright-pages`, which got no result (cut by the time limit).
  All three passed on the PC on 2026-12-30: `store-tablet` to its end (164.5 s, tablet emulator RTST_Tablet API 36, commit 112bf81), `dino-tablet-upright-pages` (60.4 s, tablet emulator, commit e6a5fef), `spkfirst-pages` (94.2 s, S21 Android 15, commit df7c91402); each tablet flow file is unchanged since its run. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s779-device/` (`spkfirst-pages`: files ending `-r4`).

**Done when** all three flows pass.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s779-medium.md`: medium, at c65458d9a, 0 important.
- `D:/ReadTheStupidText-worktrees/reviews/s779-medium-2.md`: medium, fixes of the last batch (at 50e5ffe), 0 important.
- The two earlier batch 1 reviews (heads 9ea6edf9 and 7f0f305b, 0 important, 3 small each) are only on PR #2817 as comments.
- Checks: `test-map.mjs run` exit 0; its three groups (lint-flows with 337 flows and 0 findings, its self-test, the emulator-lease self-test) passed on GitHub at df7c91402, run 52695672021.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s779-medium.md findings 2/2 "only item 2 (the device run) proves them"
- review read: D:/ReadTheStupidText-worktrees/reviews/s779-medium-2.md findings 2/2 "the StoryTile wait after the import cannot show the tortoise landed"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s779-medium.md`): "work item 1 is ticked" - settled since: the device runs passed and prove both fixes.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s779-medium.md`): "they need their own slice with a number" - this branch does not change those two flows; the index pass plans that slice (below).
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s779-medium-2.md`): "cannot show the tortoise landed" - the flow's comment now says so and the retry block covers a slow import.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s779-medium-2.md`): "tied to the typed id" - the open-book step is what shows the book is there.

#### Small review findings (not fixed)

- 2 lines, moved to docs/plan/small-findings.md

## For the index pass

Done 2026-12-30: the row is in `slices-done.md` and the new slice is [Slice 781](781-dino-spkfirst-play-flows-clean-start.md). The notes below are what it was written from.

- Set the Slice 779 plan row to built after the merge.
- Add one new planned Dino slice with the next free number (781 was free on `origin/main` on 2026-12-30): **"Dino: `spkfirst-play` and `spkfirst-action-after` flows need the clean start"**.
  - **Product:** Dino. **Untried:** none. **Analytics:** none: test flows only. **Touches:** `.maestro/dino/spkfirst-play.yaml`, `.maestro/dino/spkfirst-action-after.yaml`.
  - Found (read from the files and `App.CompleteFirstRun`, not run): both run `skip-first-run`, wait for `StoryTile` before `import-test-book id: all`, open `the-tortoise-and-the-hare`, and have no `clearState`, test store or pretend store. On a clean device `skip-first-run` itself starts the four test books, so that wait should pass there. It is likely to fail, as `spkfirst-pages` first did, on an install already past first run with an empty shelf; a leftover lock could also stop the open (never proven).
  - Work: apply the start block of `.maestro/dino/spkfirst-pages.yaml` (`clearState` with its comment, `test-store mode=rich`, `fake-purchases` with the tortoise paid and owned, `skip-first-run`, wait for `GalleryTitle`, import `tortoise-and-hare` by name, `fake-purchases` off in `onFlowComplete`), then run both on the S21.
  - Watch: both flows read aloud (`play: page`), and `clearState` wipes downloaded packs, so the comment's "needs no pack" reason does not carry over.
  - **Done when** both pass.
