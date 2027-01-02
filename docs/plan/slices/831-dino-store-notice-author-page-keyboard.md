### Slice 831: Dino: the Store price notice and the author and book pages behave
**Product:** Dino

*Built 2027-01-02, not merged; some checks are open (Not yet verified below). Planned the same day from bugs the helpers of the 2027-01-02 run found and no slice held.*

**Untried:** none

split-ok: the Store's pages only, useful alone and about half a day, built beside the other app slices

**Analytics:** none: the same buttons and pages, which already count their taps

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Author.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `.maestro/dino/notify-ask-unlock.yaml` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/KeyboardTap.cs` (over 20 lines, new), `src/Dino/DinoReader.Core/AuthorPages.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AuthorPagesPlaceTests.cs` (under 20 lines, new), `tests/Dino/DinoReader.Tests/BookPageNewerAppTests.cs` (under 20 lines, new). PR #3091 (Slice 829) claims the whole test folder by over 20 lines, so two new files of under 20 lines each may run beside it (the size rule). Open now in the same files: Slice 806 part D (PR #3071) edits StorePage.xaml, StorePage.xaml.cs and StorePage.BookPage.cs.

Evidence: on the emulator without billing, a layout check found the price notice's "Try again" (`StorePage.xaml:173`) over the tour card's text "Start with a free book" (Slice 826 part C). **Not proven on screen:** the tour overlay is added above the page (`Tour/TourSession.cs:248-256`, `ZIndex=55`), so the check may only see overlapping boxes. In code: `AuthorPage` is missing from `ApplyBottomSafeArea` (`StorePage.Panes.cs:315`); going back to an author page draws from the top (`StorePage.Author.cs`, the list is reset on each draw); a list change does not refill an open author page (`StorePage.xaml.cs:660-680`). From review: Back from an author page opened with "See all" shows the book page from its top (seen in the Windows check `dino-store-author`), and the writer links and the paperback row are taps on a label and a border, so the Windows keyboard cannot reach them (`StorePage.BookPage.cs`).

- [x] **1.** Take a screenshot of the tour's Store step with prices failing (emulator without billing). If the button is drawn over the tour card or takes its taps, the notice stays under the card; if it is only the check that is wrong, fix the flow. Write which it was here.
  *It was only the layout check.* On the emulator without billing, the "Try again" button ([401,688][682,804]) lies fully under the tour card (about x 37-1043, y 626-838): it is not drawn over the card, and a tap on its place did not retry. The flow `notify-ask-unlock` now sets the tour done before its layout check; run once after the change: PASS. This answers the open `notify-ask-unlock` line of Slice 826 part C.
- [x] **2.** The author page's last row is clear of the system gesture area, and an open author page shows the new list when the list changes.
- [x] **3.** Back keeps the place: on an earlier author page, and on the book page at the "More by" row.
- [x] **4.** On Windows the writer links and the paperback row are reached with Tab and opened with Enter.
- [x] **5.** On the page of a book only a newer app can read, the Dino Plus button is hidden (as Get is greyed out there), so nobody subscribes for a book they cannot open yet; the "Get the new version of the app" link stays. Unit test; no new analytics event. *Decided by the coordinator (2027-01-02) as obvious behaviour, not an owner decision.* This answers the open question in Slice 806's *Waiting on the user*.

**Verification:** Windows VM `dino-store-author` and `dino-book-page`; the foldable or tablet emulator for item 2; item 1's screenshots.

*Built (2027-01-02):* items 2-5 in cloud batches 1 and 2 (`AuthorPages` keeps a page's place and its book page's scroll; `KeyboardTap` on the writer links and paperback row; the Dino Plus button hidden on a newer-app book page; unit tests `AuthorPagesPlaceTests.cs` and `BookPageNewerAppTests.cs`), item 1 as written under it.

*Checked:* Android build 0 errors and all GitHub jobs green on 7cbfc321c. Item 2: tablet emulator, author page with 9 books, the last row is clear of the gesture area. Item 3: Windows VM `dino-store-author` PASS and `dino-book-page` PASS (head 7cbfc321c); Back (Esc) from "See all" returns the book page at the "More by" row.

*Changed while building:* one compile fix made on the PC (the usings in `Store/StorePage.Author.cs`).

#### Not yet verified

- [phone] Item 2: a long scrolling author list, and the list updating while the page is open (the tablet emulator run had 9 books).
- [session] Item 3: an earlier author page keeping its place (no check scrolls an author page).
- [session] Item 4: Tab and Enter on the writer links and the paperback row on Windows (no check does it).
- [phone] Item 5: the page of a book only a newer app can read, not seen on any device (unit test only).

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/Store/KeyboardTap.cs:26` `Make` can wire the same native element twice (reviews/s831-high.md #3)
- `src/Dino/DinoReader.App/Store/KeyboardTap.cs:50` `Ring` puts back a hard-coded resting look (reviews/s831-high.md #4)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:159` the kept place is a list index, so a changed list can land on another book (reviews/s831-high.md #6)
- `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs:133` stray blank line at the end of `RedrawSearchPages` (reviews/s831-high.md #7)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:115` the author-list retry runs all 10 tries when the list never reports the asked index (reviews/s831-medium.md #1)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:97` `_authorFirstIndex` is 0 until a Scrolled event arrives after a restore (reviews/s831-medium.md #2)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:107` the retry chains have no generation token (reviews/s831-medium.md #3)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:74` the book-page restore scrolls even if the user has scrolled meanwhile (reviews/s831-medium.md #4)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:66` no fallback signal when a restore gives up after 10 tries (reviews/s831-medium.md #5)
- `tests/Dino/DinoReader.Tests/BookPageNewerAppTests.cs:17` the new test covers only one of the Plus-offering states (reviews/s831-high-2.md #1)
- `tests/Dino/DinoReader.Tests/AuthorPagesPlaceTests.cs:1` no test that `Back` and `Open` keep the place of the page under (reviews/s831-high-2.md #2)

*From review:* cloud reviews of batch 1 (high), of its fixes (medium) and of batch 2 (high). The 2 important findings were fixed; no other pass found an important one.

- review read: `reviews/s831-high.md` findings 7/7 "Book-page scroll restore waits a fixed 150 ms"
- review read: `reviews/s831-medium.md` findings 5/5 "the retry chains have no generation token"
- review read: `reviews/s831-high-2.md` findings 3/3 "The new test covers only the BookMain.Buy state"
- Applied #1 (`reviews/s831-high.md`): the book-page scroll restore waits for the content to be tall enough (commit a9c2a48ee, checked by `reviews/s831-medium.md`).
- Applied #2 (`reviews/s831-high.md`): the author list's ScrollTo is retried until the list reports the index (commit a9c2a48ee, checked by `reviews/s831-medium.md`).
- Applied #5 (`reviews/s831-high.md`): batch 2 added `AuthorPagesPlaceTests.cs` for `RememberPlace`, `RememberBookScroll` and `Choose`.
- Applied #3 (`reviews/s831-high-2.md`): item 5 is listed under Not yet verified above.
- Skipped #3 (`reviews/s831-high.md`): "can wire the same native element twice" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #4 (`reviews/s831-high.md`): "puts back a hard-coded resting look" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #6 (`reviews/s831-high.md`): "a changed list can land on another book" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #7 (`reviews/s831-high.md`): "Stray blank line left at the end" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #1 (`reviews/s831-medium.md`): "the author-list retry runs all 10 tries" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #2 (`reviews/s831-medium.md`): "until a Scrolled event arrives" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #3 (`reviews/s831-medium.md`): "the retry chains have no generation token" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #4 (`reviews/s831-medium.md`): "scrolls even if the user has scrolled meanwhile" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #5 (`reviews/s831-medium.md`): "no fallback signal when a restore gives up" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #1 (`reviews/s831-high-2.md`): "The new test covers only the BookMain.Buy state" - marked small by the review, and small ones are recorded, not fixed in this PR.
- Skipped #2 (`reviews/s831-high-2.md`): "The tests cover the RememberPlace/RememberBookScroll setters" - marked small by the review, and small ones are recorded, not fixed in this PR.
