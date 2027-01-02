### Slice 831: Dino: the Store price notice and the author and book pages behave
**Product:** Dino

*Planned (2027-01-02), from bugs the helpers of the 2027-01-02 run found and no slice held. Not decided when it is built.*

**Untried:** none

split-ok: the Store's pages only, useful alone and about half a day, built beside the other app slices

**Analytics:** none: the same buttons and pages, which already count their taps

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Author.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `.maestro/dino/notify-ask-unlock.yaml` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/KeyboardTap.cs` (over 20 lines, new), `src/Dino/DinoReader.Core/AuthorPages.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AuthorPagesPlaceTests.cs` (under 20 lines, new), `tests/Dino/DinoReader.Tests/BookPageNewerAppTests.cs` (under 20 lines, new). PR #3091 (Slice 829) claims the whole test folder by over 20 lines, so two new files of under 20 lines each may run beside it (the size rule). Open now in the same files: Slice 806 part D (PR #3071) edits StorePage.xaml, StorePage.xaml.cs and StorePage.BookPage.cs.

Evidence: on the emulator without billing, a layout check found the price notice's "Try again" (`StorePage.xaml:173`) over the tour card's text "Start with a free book" (Slice 826 part C). **Not proven on screen:** the tour overlay is added above the page (`Tour/TourSession.cs:248-256`, `ZIndex=55`), so the check may only see overlapping boxes. In code: `AuthorPage` is missing from `ApplyBottomSafeArea` (`StorePage.Panes.cs:315`); going back to an author page draws from the top (`StorePage.Author.cs`, the list is reset on each draw); a list change does not refill an open author page (`StorePage.xaml.cs:660-680`). From review: Back from an author page opened with "See all" shows the book page from its top (seen in the Windows check `dino-store-author`), and the writer links and the paperback row are taps on a label and a border, so the Windows keyboard cannot reach them (`StorePage.BookPage.cs`).

- [ ] **1.** Take a screenshot of the tour's Store step with prices failing (emulator without billing). If the button is drawn over the tour card or takes its taps, the notice stays under the card; if it is only the check that is wrong, fix the flow. Write which it was here.
- [x] **2.** The author page's last row is clear of the system gesture area, and an open author page shows the new list when the list changes.
- [x] **3.** Back keeps the place: on an earlier author page, and on the book page at the "More by" row.
- [x] **4.** On Windows the writer links and the paperback row are reached with Tab and opened with Enter.
- [ ] **5.** On the page of a book only a newer app can read, the Dino Plus button is hidden (as Get is greyed out there), so nobody subscribes for a book they cannot open yet; the "Get the new version of the app" link stays. Unit test; no new analytics event. *Decided by the coordinator (2027-01-02) as obvious behaviour, not an owner decision.* This answers the open question in Slice 806's *Waiting on the user*.

*Built, cloud batch 1 (2027-01-02):* items 2-4 (`AuthorPages` keeps a page's place and its book page's scroll; `KeyboardTap` on the writer links and paperback row). **Not yet verified:** Windows VM `dino-store-author`, `dino-book-page`; the tablet emulator for item 2. Tests for `AuthorPages.RememberPlace` and the book scroll are not written: the test folder is claimed by PR #3091.

**Verification:** Windows VM `dino-store-author` and `dino-book-page`; the foldable or tablet emulator for item 2; item 1's screenshots.
