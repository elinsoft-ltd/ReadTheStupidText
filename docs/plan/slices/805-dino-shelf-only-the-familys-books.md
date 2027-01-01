### Slice 805 — Dino: the shelf holds only the books the family got, every other book lives in the Store
**Product:** Dino

*Built 2027-01-01, merged as PR #2977 (bd967e658), not released yet (the next batched Dino release carries it); open checks in `docs/plan/unverified.md`. Slice 801 part B (PR #2962) is joined in (`df115b803`). Priority 9 (owner).*

**Untried:** none

**Analytics:** `preview_started` keeps its detail, and from this version on only `book_page` is sent: previews start in the Store alone; the `shelf` detail, the lock origin `preview_end` and `book_page_opened` with the detail `preview_end` stay accepted for older apps and are marked so in `docs/analytics/events.md`. No new event: nothing new is shown.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfFirstPart.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/ShelfBooks.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfListIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfFirstPart.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockedScreenTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfListIndexTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfIndexSourceTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfFirstPartTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ThankYouTests.cs` (under 20 lines), `.maestro/dino/shelf-new-books.yaml` (over 20 lines), `tools/phone/checks/paid-shelf-locked.ps1` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (new, over 20 lines), `tools/phone/check-flow-ids.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/PushedPageBackArrowSourceGuardTests.cs` (under 20 lines)

**Owner's words (2027-01-01, Google Pixel):** "why the fuck the preview files of the new books are showing up in my fucking shelf?!", "Shelf is where the fucking books that parents selected live in! the fucking store is the place where the fucking books that they did not get/buy live in!" and "this is priority 9".

#### Cause (read in the code)

Slice 775 part C, released in `dino-v1.152.0`, puts every book of the store on the child's shelf after the family's own (`ShelfBooks.Build` in Core, `GalleryPage.ShelfPreview.cs`). The 2026-12-30 request said "Books not owned show a "New" badge and a small lock mark" on the shelf and its mock drew four; "every book of the store" was the planning session's own decision.

#### Decisions

- **The rule (owner, quoted above; Decision 183):** the shelf shows only books the family got or bought. A book they did not get or buy is only in the Store. This replaces the shelf lines of Slice 775 (section B of the 2026-12-30 request, board `Main`, and its first two own decisions).
- Decided by the planning session, following from the rule:
  - It holds on the child's shelf and the parents' shelf, online and offline, with and without Dino Plus. A Plus member's shelf shows the books they added; the other Plus books wait in the Store.
  - A book on the phone that is locked (Plus ended, or never bought) goes back to the behaviour before Slice 775: hidden on the child's shelf, greyed on the parents' shelf, its files kept (Slices 384 and 666).
  - Previews open only from a book page in the Store.
- **Stays as built:** the book just bought comes first on the shelf ("Back to the shelf"), a book being downloaded shows as its dark cover, the book page, the preview itself, the lock.

#### Work

- [x] **1.** The child's shelf lists only the family's own books: no store book, no "New" badge, no lock mark, no tap that previews or downloads from the shelf. Locked copies are hidden there again. The just-bought book is still first. Tests: a store list of 23 books and a family with 2 gives 2 tiles; the same with Plus running; a locked copy gives none; a bought book is first; a book on its way keeps its dark cover.
- [x] **2.** What only served the store books on the shelf is removed, each after checking it has no other caller: the preview and "For grown-ups" path from the shelf, the store cover fetches, the shelf index file (`store-shelf.json`, deleted from phones that have it), and the cut of the first screenful if no family shelf needs it. The full store list still loads only after the first layout. Tests that guarded the removed parts go with them; a test fails if the shelf ever reads the store list to add tiles.
- [x] **3.** The flow `shelf-new-books.yaml` becomes a check of the rule: the store has books the family does not own, the shelf shows none of them, the Store shows them and their preview opens from the book page. An iPhone twin is written, which closes the line "The iPhone twin of `shelf-new-books.yaml` is not written" in `plan.md`. `paid-shelf-locked.ps1` and every other flow that taps a store book on the shelf follow.
- [x] **4.** Docs: `docs/analytics/events.md` as in the Analytics line; the shelf rule in `src/Dino/DinoReader.App/CLAUDE.md`, so no later slice puts store books on the shelf again.

#### Verification

- `node .github/scripts/test-map.mjs run` green.
- Android (S21 or emulator), an iPhone simulator and the Windows VM: a start with owned and unowned books, the shelf shows only the owned ones, also after an app restart and offline; the preview opens from the Store.
- An update over an install of 1.152.x: the extra covers are gone at the first start and the family's books and their order are unchanged.
- The start with 23 store books is not slower than before (the first-layout and shelf-drawn marks of Slice 775 C1b).

**Built (cloud batch 1, 2027-01-01):** Core `ShelfBooks.Own` replaces `Build`/`ShelfCover`/`ShelfTap`/`ShelfEver`; `ShelfListIndex` and `ShelfFirstPart` (Core) and `GalleryPage.ShelfFirstPart.cs` are deleted; `GalleryPage.ShelfPreview.cs` keeps only `ChildShelfBooks`; `StoryTile` lost `Cover`, "New" and the lock mark (XAML badges gone); `StoreClient.ShelfIndex.cs` keeps only the list moment and deletes `store-shelf.json` once at the first start (`DeleteLegacyShelfIndex`); `CoverFilesOnDisk`/`CoverOnDisk` removed; `shelf-new-books.yaml` rewritten and `ios-shelf-new-books.yaml` written (closes the plan.md line "The iPhone twin of `shelf-new-books.yaml` is not written": the index pass removes it); `paid-shelf-locked.ps1` needed no change (it reads the parents' shelf banners). Rules added to `src/Dino/DinoReader.App/CLAUDE.md` and `docs/analytics/events.md`. The cloud batch did not build `src/Dino/DinoReader.App` (MAUI) or the Windows head and did not run the flows; the device checks below came after.

#### Device checks (2027-01-01)

- Android S21: `shelf-new-books.yaml` passed, including the restart with the store unreachable; `paid-shelf-locked`, `store-locked-shelf-buy` and `store-thank-you` passed.
- Android S21, update: an install of 1.152.0 showed no extra covers, so the update ran over `dino-v1.152.7`. The extra covers and `store-shelf.json` were gone at the first start, and the order of all 4 copies was unchanged.
- Android S21, start time with 29 test store books: not slower. Median first layout 2178 -> 2194 ms, shelf log 3006 -> 3019 ms, 6 cold starts each.
- Windows VM: the shelf listed only the family's 2 books with 4 in the test store, also after an app restart with no network adapter. An unowned book previewed from its book page; the preview said it had no sound (not checked why).
- iPhone simulator: the shelf rule and the preview from the Store passed once (run 53170847658, up to the preview).
- After the join (S21, dev build `df115b803`): `closed-book-offline` and `shelf-new-books` (restart with the store offline) passed. After that restart the shelf showed Good Enough and The Tortoise and the Hare only, no store book, badge or price, both closed with the retry button (`reviews/805-shelf-final.png`). The iOS simulator, Windows VM and emulator were not run after the join.
- Tests on `df115b803`: `dino-tests-1` 3059 passed (1 skipped), `dino-tests-2` 3271, `dino-tests-3` 3967; flow lint 361 flows, 0 findings. The other groups run as PR checks, which gate the merge.

#### Two doubts settled (2027-01-01)

Neither is a bug.

**1. The empty child shelf after a restart.**

- Code: a purchase read that gets no answer, or runs without internet, keeps the saved record (`BookPurchases.KeepSubscription`; Android `SubscriptionOf` gives null for a failed query; Core tests in `SubscriptionAccessTests.cs` around line 338 cover that "not reached" keeps the record). Only an answered "no plan" with internet writes `Expired`, or the 3-day offline grace running out.
- `lapsed` in the log counts every locked book.
- S21, dev build, restart with the app's fake-offline in place before the read: the record was unchanged (`Active`), `shown=4 lapsed=0`, log "subscription kept (store not asked)".
- Restart where the real Play read ran first, online, and answered "no plan" to the dev package: the record went `Active` -> `Expired`, `shown=2 lapsed=2`. The pretend plan is gone after a force-stop, so this is the test harness; the same happened in the first sighting.
- A really ended plan: `shown=2 lapsed=2`, the record stays `Expired`.
- Hidden locked books are this slice's decision: the files are kept, and the parents' shelf shows them greyed.
- Not run: a real paid Play subscription (the `.dbg` package has none); "store errors while online" on a device (unit tests only).

**2. The closed covers.**

- Good Enough and The Tortoise and the Hare (paid in the live store) had story folders but no `audio-packs` folder, and their ids logged `[ShelfArriving] Queued percent=0 reason=coming`: the sound was not downloaded, and a closed cover is then Slice 801's rule.
- Real case: two live free books downloaded to the end (Three Little Pigs 61/61 clips, Gingerbread Man 81/81), the app killed and restarted with fake-offline: both covers opened and reading started (log; the sound was not heard). Picture: `D:/ReadTheStupidText-worktrees/reviews/805-downloaded-offline.png`.
- Code: `BookDoor` needs no network to open a book whose pack is installed.
- Offline was the app's own fake; the phone's network was never cut.

**For the reader:** an online "no plan" answer locks at once, without grace (e.g. another Google account in Play). Since this slice the locked books are then hidden from the child's shelf instead of shown with a lock, which follows the decision.

#### Changed while building

- `ios-shelf-new-books.yaml` has no restart step (its header says why): on the simulator the family's test books sometimes show only on the parents' shelf, as "Locked". `main`'s app did the same in probe runs 53179352901 and 53174958089; cause not known.
- `tools/phone/checks/paid-shelf-locked.ps1` needed no change.

#### Merge order

- Done: Slice 801 part B merged first and `df115b803` joined it (`MarkClosed` no longer reads the removed `Cover`, `StoryTile` has no `Cover` members, the `BookDoorWiringTests` line on `GalleryPage.ShelfPreview.cs` is gone, `ShelfIndexSourceTests` is out of `.claude/test-map.json`).

*From review:* cloud review, high, on `ce8a1117a` (2 important, both join findings); second review, medium, on `df115b803` (0 important, 5 small).

review read: reviews/805-high.md findings 8/8 "a property this slice deletes"
review read: reviews/805-medium.md findings 5/5 "only forbids names this change removed"

- Applied #1, #2 and #3 (`reviews/805-high.md`) in the join commit `df115b803`; checked in `reviews/805-medium.md`.
- Applied #5 (`reviews/805-medium.md`): this docs pass rewrote the stale line; there is no fixer report.
- Skipped #4 (`reviews/805-high.md`): "has no caller now" - small, listed below, not fixed.
- Skipped #5 (`reviews/805-high.md`): "Two more stale comments" - small, listed below, not fixed.
- Skipped #6 (`reviews/805-high.md`): "nothing reads it" - small, listed below, not fixed.
- Skipped #7 (`reviews/805-high.md`): "shows a book with two readable copies" - small, listed below, not fixed.
- Skipped #8 (`reviews/805-high.md`): "passes on either title" - small, listed below, not fixed.
- Skipped #1 (`reviews/805-medium.md`): "has no caller left" - small, listed below, not fixed.
- Skipped #2 (`reviews/805-medium.md`): "only forbids names this change removed" - small, listed below, not fixed.
- Skipped #3 (`reviews/805-medium.md`): "its comment names the removed shelf download" - small, listed below, not fixed.
- Skipped #4 (`reviews/805-medium.md`): "is no longer shown anywhere" - small, listed below, not fixed.

#### Small review findings (not fixed)

- 11 lines, moved to docs/plan/small-findings.md

#### Not yet verified

- [cloud] iPhone simulator: the shelf rule after a restart and offline.
- [cloud] iPhone simulator: why the test books sometimes show only on the parents' shelf as "Locked".
- [phone] Android: the parents' greyed view of a locked book was not looked at (the automated `paid-shelf-locked` check passed).
- [session] Windows VM: why the preview opened from the book page said it had no sound.
- [cloud] iPhone simulator: not run after the join with Slice 801 part B.
- [session] Windows VM and Android emulator: not run after the join with Slice 801 part B.
