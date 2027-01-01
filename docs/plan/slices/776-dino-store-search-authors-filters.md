### Slice 776 — Dino store: search in every story language, author pages, new rows and filters
**Product:** Dino

*Plan check 2026-12-31: keep open, nothing of parts A, B or C is built (no `authorNames`, search, author page or `author-names` skill on `origin/main`; no open claim). Part A's wait is over: Slice 786 part B is merged (PR #2877; its live checks are still open in that slice). Part C now waits only on Slice 775 part E: part A there is merged (PRs #2825, #2828), part E is not built. The `Starts after` line said "part A: Slice 786 part B" and "part C: Slice 775 parts A and E" before.*

*In progress: part A merged as PR #2946 (974c90661), not released; part B built, not merged (PR #2956); part C not started.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; search and authors are useful on their own.

**Untried:** none

**Analytics:** `store_search_opened` detail `home` or `all_books` (which search field was tapped) when the search page opens: do people find search, and from where; `shop_language_pick` gains the where `search` (the story-language button in the search header); `store_search` detail `found` or `nothing`, once per search when typing stops: do searches work, never the words; `store_search_tapped` detail `author` or `story` (a story with its book): what a search leads to; `author_opened` detail `search`, `book_page` or `more_by`: are author pages used; `author_sorted` detail `popular`, `newest`, `a_z`; `store_row_opened` detail `free`, `on_offer`, `paperbacks` when "See all" is pressed: which row works; `filter_applied` gains `on_offer`, `paperback`, `author` and the ages `age_1_5`, `age_6_9`; `store_row_shown` detail `free`, `on_offer`, `paperbacks` once per row per store visit: how many saw each top row; `author_pick_shown` detail `sheet` or `panel` and `author_pick_left` detail `button`, `back`, `closed`: is the writers list in the filters used; `shop_language_pick` gains the where `author_pick`.

**Touches:** `src/Dino/DinoReader.Core/StoreFilter.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (over 20 lines), `worker/stories.ts` (over 20 lines); each part below has its own full line

**Starts after:** part A: none. Part B: none. Part C: Slice 775 part E.

## Why

Owner, 2026-12-30:

- "Rows on top: Free books, On offer, Paperbacks. A row with no books is hidden. Keep the existing rows below them."
- "Search by story title or author, in every story language the user has: with English and Farsi, both "ash" and "اش" find Ashkan Sirous. Match the start of any word, so "ant" finds "Anthony" and "The Ant…" but not "Giant". Ignore case and accents, and treat Arabic and Persian forms of the same letter as equal. Results are grouped: Authors with a person icon, Stories with a cover."
- "First check whether author names exist per language in the listing. If not, propose how to add them."
- "Author page: name, number of books, Popular / Newest / A–Z, and all their books. "See all" on "More by …" opens it. Keep Decision 179: original writers only, no page for "Traditional"."
- "Filters: add "On offer", "Paperback available" and one Author row that opens a searchable author list. Ages are 1–5 and 6–9. Never show a filter that no book matches."

## Design

`docs/design/dino-reader/2026-12-30-shop-search-authors/project/` (<https://claude.ai/artifact/4W7WueZ3aqcReLuhaqKjHH>): `Main`, `Search`, `SearchFa`, `Author`, `Filters`, `AuthorPick`. Book counts, authors and prices on the boards are examples. The Plus member's store and tablet layouts are not designed: today's stay around the new rows.

## What is known (read 2026-12-30)

- **Author names are held once per book** (`author`, `authors`), not per language; titles are per language (`titles`). The live list names these original writers: Aesop, Ashkan Sirous, Brothers Grimm, Elham Shafiei Gol, Hans Christian Andersen. "Traditional" is a marker, not a writer.
- The store has a Free books row, the highlight rows and theme tiles (`StoreHome`), "All books" with filters (`StoreFilter`), and "From the same author" on the book page. There is no search, no author page and no sorting.
- The ages in the list are 1-5, 6-8, 6-9 and 8-10 (live `GET /api/stories`, 23 books, 2026-12-31; on 2026-12-30 this line read 3-5, 6-8, 6-9, 8-10 and 2-5). The app filters by the exact range.
- The user's story languages are the app language and up to two more (`StoryLanguages`).

## Decisions

Owner: the quotes above; Decisions 178 and 179 stay.

Decided by this session (the first two were in the plan the owner answered with "plan it"):

- **Author names per language** live only in the database table `author_names` (Slice 786; owner, 2026-12-30: "2- agreed"): each writer once, with the name in all 22 languages. They are changed by asking a session, through the skill `author-names`. The Worker adds `authorNames` to each book in the list. The job that publishes a book fails when its writer has no names in the table. The owner checks the Farsi names; well-known writers use the name printed on books in that language.
- **Ages:** a book is in 1–5 or 6–9 when its own range overlaps it, so the 8–10 book is under 6–9.
- An author is found by the name in any of the user's story languages and by the original name.
- Chinese and Japanese write no spaces between words, so there a match anywhere in the title or name counts.
- A Farsi half-space counts as the start of a word.
- Search runs on the phone over the saved list: no words leave it and it works offline.
- The result line under the authors shows the name in the chosen story language, with the original name beside it when it differs (board 3).
- Two writers on one book: the book is on both their pages.
- "On offer" on an iPhone fills only from Slice 775 part B's checked offers.

## Work

**A. Author names per language, and search**

**Touches, part A:** `.claude/skills/author-names/SKILL.md` (new) (over 20 lines), `tools/dino/authors/author-names.mjs` (new) (over 20 lines), `tools/dino/authors/author-names.test.mjs` (new) (over 20 lines), `CLAUDE.md` (under 20 lines), `worker/author-names.ts` (new) (over 20 lines), `worker/author-names.test.mjs` (new) (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `.github/scripts/publish-store-books.mjs` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (under 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreSearch.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/SearchText.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Search.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/StoreSearch*.resx` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/StoreSearchTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.maestro/dino/store-search.yaml` (new) (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `worker/book-list.ts` (under 20 lines), `worker/book-list.test.mjs`, `worker/events.test.mjs` (under 20 lines), `src/Dino/DinoReader.Core/StoreSearchCounter.cs` (new) (under 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.StoreSearch.cs` (new) (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StoreCardView.cs` (over 20 lines), `src/Dino/DinoReader.Core/StorePaneState.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StorePaneRulesTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (under 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `src/Dino/DinoReader.App/BorderlessEntry.cs` (new) (over 20 lines), `.maestro/dino/ios-store-search.yaml` (new) (over 20 lines), `tools/desktop-vm/checks/dino-store-search.ps1` (new) (over 20 lines), `tools/desktop-vm/README.md` (under 20 lines), `tests/Dino/DinoReader.Tests/ShelfListIndexTests.cs` (under 20 lines)
**Waits for:** none

- [x] **A1.** `authorNames` in the list from `author_names`, with the publish check. The skill `author-names` shows, adds and changes a writer's names, and fills the 5 writers of today in all 22 languages; it writes only that table and reads the live list until the change is there. Old apps ignore it; the new app without it uses the one name.
  - The live fill was run on 2027-01-01: 5 writers, 22 languages each, read back from the live table `author_names` by SQL. The names are only in the database. The list carries them once the new Worker is live; the owner's read of the Farsi names is open (*Not yet verified*).
- [x] **A2.** `SearchText`: one form for comparing (case, accents, Arabic and Persian ye and kaf, alef forms, te marbuta and he, vowel marks, the Turkish dotted and dotless i) and the word starts.
- [x] **A3.** The search field on the store's home and "All books", the results page with Authors and Stories, the matched part marked, Clear, "nothing found", and the line that says which languages are searched. Results update while typing; the keyboard's Back and Windows' Esc leave it.
- [x] **A4.** The two search events, each with a test that no typed text is in them.
- [x] **A5.** Tests: "ash" and "اش" both find Ashkan Sirous with English and Farsi; "ant" finds "The Ant…" and "Anthony", not "Giant"; "كي" and "کی" find the same; an accent typed or left out finds the same; a language the user does not have is not searched.

*Built, part A:*

- The list carries `authorNames` per book (writer, language, name) from `author_names`, and a top-level `writerNames` for writers with no listed book (`worker/author-names.ts`, `worker/book-list.ts`).
- Skill `author-names` (`tools/dino/authors/author-names.mjs`): `show`, `add`, `change`, `--new-writer` for a new writer's first book and `--dry-run`; it writes only that table.
- `publish-store-books.mjs` refuses an upload whose writer lacks names (outcome `noAuthorNames`).
- `SearchText`, `StoreSearch` and `StoreSearchCounter` in `DinoReader.Core`; the search page in `Store/StorePage.Search.cs`, opened from the store's home and from All books, with the story-language button in its header.
- An author result shows that writer's books in the same search page; the author page is part B.

*Changed while building:*

- Windows Clear button: MAUI `Focus()` did not bring the caret back (focus stayed on the results, VM check). Now the button cannot take focus (no tab stop) and the native text box gets the focus. The exact cause inside MAUI was not proven.
- New `BorderlessEntry.cs`: the search field with no underline.
- New `.maestro/dino/ios-store-search.yaml`: the iPhone simulator never exposed the id `StoryTile` that the Android flow waits for.

**B. Author pages**

**Touches, part B:** `src/Dino/DinoReader.Core/StoreAuthors.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/AuthorPages.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AuthorPagesTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Author.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Search.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.Core/StorePaneState.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreFilter.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/StoreSearch*.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.StoreSearch.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.BookPage.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreAuthorsTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreSearchTests.cs` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events/slice-776b.md` (new) (under 20 lines), `.maestro/dino/*store-search*.yaml` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/StoreSearch.cs` (under 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `.maestro/dino/store-search.yaml` and `.maestro/dino/ios-store-search.yaml` (under 20 lines each), `tools/desktop-vm/checks/dino-store-author.ps1` (new) (over 20 lines), `tools/desktop-vm/README.md` (under 20 lines)
**Waits for:** A (uses its author names and result rows)

- [x] **B1.** The author's page: name, "Author · N books", Popular (the list's own popular tag first, then newest), Newest, A–Z (by the title shown, in that language's order), and every book with its price or state.
  - Built in cloud (Linux): `StoreAuthors` (Core, tested), `Store/StorePage.Author.cs`, the page in `StorePage.xaml`. The app heads (Android, iPhone, Windows) were not compiled here.
- [x] **B2.** "From the same author" becomes "More by …" with "See all"; the author's name on a book page opens the page too. No page and no link for "Traditional" or a retelling credit.
- [x] **B3.** The events of this part, and tests for sorting, two writers and "Traditional".
  - `author_opened` and `author_sorted` (`docs/analytics/events/slice-776b.md`); the two store search flows in `.maestro/dino/` gained the author steps and were not run (no device in the cloud).

**C. Rows and filters**

*Built (2027-01-01, code 468839add), not merged; open checks under* Not yet verified*.*
**Touches, part C:** `src/Dino/DinoReader.Core/StoreHome.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreFilter.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreFilterSelection.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Filter.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/StoreHome*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreHomeTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreFilterTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreFilterSelectionTests.cs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StoreHomeText.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StoreRow.Pill.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Search.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.StoreHome.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreRowsFilterTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageTests.cs` (under 20 lines), `worker/events-776c.test.mjs` (new) (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.HomeTopRows.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs` (under 20 lines), `docs/analytics/events/slice-776c.md` (new) (under 20 lines), `src/Dino/DinoReader.Core/StorePaneState.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShopVisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/StoreFakeRequestPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/StoreFakeHook.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreFakeRequestPlanTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreRowsFilterPageTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (under 20 lines), `.maestro/dino/store-rows-filters.yaml` (new) (over 20 lines), `.maestro/dino/store-fold.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-store-rows-filters.ps1` (new) (over 20 lines), `tools/desktop-vm/README.md` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** A (its author search is used in the picker), B (its author list)

- [x] **C1.** Free books, On offer and Paperbacks on top, each with "See all" (All books with that filter on); the rows of today below. A row with no books is not there, and appears when a late price read brings an offer without moving what the person is touching.
- [x] **C2.** The filters On offer, Paperback available, 1–5, 6–9 and Author with its searchable list. A filter that no book matches is not shown. The old exact age filters go; a saved or linked old one maps to the new.
- [x] **C3.** The events of this part, each with a test.
- [x] **C4.** Tests: no empty row and no filter without a book, for an empty list, no offers, no paperbacks and one author; "Show N books" is right for every pair of filters.

*Built, part C (cloud, Linux; the app heads were not compiled here):*

- Core: `StoreHome.Plan` gives the top rows (`StoreTopRow`: Free books, On offer, Paperbacks; `TopRows`, `BooksOf`), `StoreHome.ChangeOf` / `SlotOf` / `ScrollAfterChange` decide what a late price read does to one row; `StoreFilter` has the groups Price (Free, On offer, Not on my shelf), Paperback, Age (1-5, 6-9 by overlap) and Author, with a `StoreFilterContext` (shop language and the ids whose card shows an offer); `StoreFilterSelection.Restore` maps an old age key to the filter or filters it overlaps; `StoreFilter.AuthorPick` is the picker's list.
- App: `StoreRow.IsOnOffer` is the card's own rule (price pill with the crossed-out price); `Store/StorePage.HomeTopRows.cs` draws the three top rows and, on a price read, adds, takes away or redraws only the On offer or Paperbacks row (keeps each row's sideways scroll and moves the page scroll by the row's height when it appears above the view); `Store/StorePage.AuthorPick.cs` is the Author row and the searchable list over the filter sheet (Back, Esc and its back button close only the list); the filter sheet and the panel build again only when the offered choices change, and the count "Show N books" is worked out again after a late price read.
- Two-pane home: On offer stands at the left under Free books, Paperbacks at the top of the right screen (`DuoHomeRow.OnOffer`, `Paperbacks`). While the tour arranges rows on an open foldable the home is built again when these two rows change (the tour moves the rows out of `HomeRows`).
- Events `store_row_opened` and the new `filter_applied` values, with Worker lists and tests (`docs/analytics/events/slice-776c.md`); `StoreFilter.UsageIdOf` is what the page sends (an Author filter is the word `author`).
- `GetAsync` sends the real `authorFilterSet`; the age value reads the Age group as before.
- 10 new strings in all 22 files of the StoreHome set.

*Decisions taken while building (part C):*

- Nothing saves a filter selection today (it belongs to the visit) and no link carries one, so the only door an old age key could come through is `OpenAllBooks`; it goes through `StoreFilterSelection.Restore`.
- The Author filter is one writer at a time; a new pick replaces the one before. "Any author" leads the list while a writer is picked. The group order is Highlights, Themes, Price, Paperback, Age, Author (the board's order).
- A card's offer pill follows the Main board (S21 check: it cut "$1.99" to "$1.9"): the crossed-out price and the price on one line with a pink edge, no "Offer" tag on cards; the tag stays on the book page.
- The age chips read "1–5" and "6–9" (numbers only, as the board); the group headings keep the sheet's own style (small capitals) for every group, as before.
- The picker's header has the story-language button, as the board shows (`StoreLanguageAuthorPick`; `shop_language_pick` with the where `author_pick`). A change of language refreshes the list.
- `StoreUsage.FilterIdOf` in `FreePreview.cs` (claimed by another pull request) is unchanged: it would send a writer's name for an Author choice, so the page never calls it for one (`StoreFilter.UsageIdOf`); fold the two when that file is free.
- The Worker tests of this part are in `worker/events-776c.test.mjs` (`worker/events.test.mjs` is held by another pull request).

*To check on the PC, part C:*

- Build the three app heads (Android, iPhone, Windows): not compiled here.
- Home: the three top rows in the board's order; On offer appears by itself after the price read without moving the covers in view (scroll down first, then wait for the read) and keeps each row's sideways position; on an iPhone it fills only from the checked offers.
- Two screens (fold): On offer under Free books at the left, Paperbacks first at the right; the guided tour still rings the Free books row.
- All books: "See all" of each top row opens the right filter; the sheet shows Price, Paperback, Age (1–5, 6–9) and the Author row; the author list searches by a name in any story language and the original; Back, Esc and the back button close only the list; "Show N books" follows a late offer read while the sheet is open.
- `store_row_opened` and the new `filter_applied` values arrive (`docs/analytics/events/slice-776c.md`).

*Device fixes, part C (PC; run again on the devices and the VM, all pass: see* Results, part C*):*

- Windows card price: MAUI 11.0.20 maps the strikethrough, but the line is under 1 px in pale ink at the pill's size; Windows now draws its own 1 px bar over the crossed-out price (`StoreCardView.WithStrikeBar`), Android and iOS keep the text decoration. The unseen copy of the price that sizes the bar is hidden from screen readers with `IsInAccessibleTree=false` on the label itself, because Windows ignores `ExcludedWithChildren`.
- Flow `store-rows-filters` (iPhone): the taps on the sheet's 1–5 chip and Author row first centre the row (`centerElement`); likely cause, from the log: the clipped row counted as visible and the tap hit "Show N books".
- Flow `store-home` (phone): the three home scrolls run at speed 40 (was 90), which likely flung past the row.
- Windows VM check `store-rows-filters`: it scrolls the home in 5 % steps until each "See all" is clear of the scroll view's lower edge (`Show-OnHome`) before pressing it.

*Device observations, part C, not fixed (open):*

- Windows: after a writer is picked, the keyboard focus ring sits on the left "Books" tab (cause not looked at).
- Windows: the book page's own crossed-out price (`BookPriceView`) may show the same thin line (not checked).

## Verification

- `node .github/scripts/test-map.mjs run` and the Worker tests; `store-search.yaml` on the S21 and an iPhone build; typing in Farsi and with a keyboard on the Windows VM.
- Live: `GET /api/stories` carries the Farsi name of Ashkan Sirous.
- The owner reads the Farsi author names once.

*Results, part A (2027-01-01):*

- Windows VM check `dino-store-search` on a644a9647: steps 01-09 PASS (focus, "thr", Clear, nothing found, Farsi typing, language list, both Esc, the All books field). Not covered: author rows and a matching Farsi title (the test store has neither).
- S21, `store-search.yaml` on 528f85c72: PASS (83 s); the keyboard was also gone after the header's Back and up after Clear. The only app change since is inside `#if WINDOWS`, plus a handler that does nothing on phones.
- iPhone simulator, `ios-store-search.yaml` on a644a9647: PASS (289 s), <https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53100144558>. It does not check that the keyboard is gone.
- `test-map.mjs run` on a644a9647: exit 0, all groups passed or had already passed on GitHub; Dino Windows and Android heads 0 errors.

*Results, part B (2027-01-01):*

*Built, part B:*

- The author page: `Store/StorePage.Author.cs` draws it; `StoreAuthors` (who is on it and the three sortings) and `AuthorPages` (the stack of open pages and what Back returns to) are in `DinoReader.Core`.
- It opens from a search result (which now opens this page instead of listing the books inside the search), from a writer's name on the book page and from "See all" of "More by".
- The header has the story-language button.
- Events `author_opened` and `author_sorted`; `shop_language_pick` gains the where `author` (`docs/analytics/events/slice-776b.md`).

*Decisions taken while building:*

- Newest sorts by `StoreItem.AddedAt`; a book with no date goes last.
- Popular: books with the Popular tag first, then newest.
- A–Z: by the shown title in the story language's culture; in every order the last ties end on the title, then the id.
- Each writer has an own link on the book page.
- "More by" names the first original writer who has other books, lists only that writer's other books, and "See all" opens that page; with none the row is hidden.
- Back and Esc close an open language list before they leave the author page.

*Found by device checks and fixed:*

- The count line said "Author" twice.
- The writer's name and the "More by" heading lost their bold weight when `FontFamily` was set after `ApplyBoldTree`.
- The phone flow's `hideKeyboard` closed the search.

Rule to lift later: see *For CLAUDE.md* below.

*Verification results, part B:*

- S21, `store-search.yaml` on aaa6fab8d: PASS (117.9 s), log `D:/ReadTheStupidText-worktrees/reviews/s776b-device-store-search-2.log`.
- iPhone simulator, `ios-store-search.yaml` on 3b9251da8 (before the header and bold fixes): PASS, <https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53120450308>.
- Windows VM, `dino-store-search`, the package of 3b9251da8: PASS, all 9 steps.
- Windows VM, `dino-store-author` (new check), aaa6fab8d: steps 01-04 PASS (author row, page with the count line and bold name, Newest, A–Z). Steps 05-10 (language list, both Esc, More by, See all, Esc back):
  Rerun on 2027-01-01 with the same package and the check's language step fixed (head d21a3c2bf): PASS, all 10 steps. 05-10: the language list opens, the first Esc closes only the list, the second goes back to the results, "More by", See all opens the author page, Esc goes back to the book page. Pictures in `reviews/s776b-vm-author-3`.
- Live: the new Worker events and the app change are not live from this merge. The Worker is built by Workers Builds, which a merge with the skip-CI subject does not start, so the events count only after a later merge without it.

*Results, part C (2027-01-01):*

- GitHub suites and `test-map.mjs` on 468839add: all passed, exit 0; the three app heads build.
- S21 on 652098c87: `store-home` PASS (79 s), `store-rows-filters` PASS (138 s), 0 FATAL; offer card seen: both prices whole, the old one crossed out, pink edge. `store-search` PASS on ecd13a267.
- iPhone simulator on 652098c87: `store-rows-filters` PASS, markers `author_pick_shown`, `author_pick_left` and `filter_applied` found, 0 crashes, <https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53185677091>. `ios-store-search` PASS on ecd13a267, <https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53175655083>.
- Windows VM: `dino-store-rows-filters` PASS on 468839add; `dino-store` PASS on 652098c87; `dino-store-author` PASS on 3ee67360c; `dino-store-search` PASS on ecd13a267.
- Fold emulator (inner 2250x1688) on 652098c87: On offer under Free books on the left, Paperbacks first on the right, tour ring on the Free books row: PASS (hooks and screenshots by hand; `store-fold.yaml` does not check row order).

## Review

Part A. The findings files are in `D:/ReadTheStupidText-worktrees/reviews/`.

- `reviews/776a-high.md`: high, 60875e199..1453b8dce (app heads not compiled). 13 findings, 7 important; 1-8 and 11-13 fixed, 9 and 10 not fixed.
- `reviews/776a-check.md`: medium, 1453b8dce..8de3c0a7d. 1 important finding, fixed.
- `reviews/776a-device-check.md`: medium, f947ccfbe..37e7cb824. Clean of important findings; 1 small.
- `reviews/776a-device-check-2.md`: medium, 37e7cb824..528f85c72. No findings.
- `reviews/776a-device-check-3.md`: medium, 528f85c72..a644a9647. Clean of important findings; 2 small.

Part B. The findings files are in `D:/ReadTheStupidText-worktrees/reviews/`.

- `reviews/776b-high.md`: high, working tree at ea542cca8 against 974c90661. 10 findings, 6 important; 1-6 fixed, 7-10 (small) not fixed.
- `reviews/776b-check.md`: medium, ea542cca8..e11c62a67. 1 important finding, fixed; 1 small, not fixed.
- `reviews/776b-device-check.md`: medium, uncommitted changes on 3b9251da8. No important findings, 2 small; #2 fixed in d21a3c2bf, #1 not fixed.
- `reviews/776b-device-check-2.md`: medium, uncommitted change on aaa6fab8d. No findings.
- `reviews/776b-merge-check.md`: medium, the two merges of `origin/main` (e57b5a1e8, 06e727f34). No findings.

Part C. The findings files are in `D:/ReadTheStupidText-worktrees/reviews/`.

- `reviews/776c-high.md`: high, `origin/main...HEAD` at 33cdd8d21. 10 findings, 6 important; 1-6 fixed, 7-10 (small) not fixed.
- `reviews/776c-check.md`: medium, 33cdd8d21..ecd13a267. No important finding, 3 small; #2 and #3 fixed since, #1 not fixed.
- `reviews/776c-device-check.md`: medium, the device fixes only, ecd13a267..468839add. No important finding, 2 small, not fixed.

#### From review

- Applied #1-#8 and #11-#13 of `reviews/776a-high.md` (fixer report): a new writer's first book can publish; screen readers no longer reach pages under the search; one header, with the language button; the search screen and fields are counted; Chinese and Japanese match no longer reaches author names mid-word; Hindi vowel signs are not word boundaries; the result's price pill updates and is drawn like the card's; the keyboard goes down on a result tap; the two-screen layout is handled; `<writer>` is quoted in the skill's commands.
- Skipped #9 (`reviews/776a-high.md`): "how often `store_search` is counted is not what the slice line says" (a small finding, so it was not handed to the fixer; it is listed under *Small review findings*).
- Skipped #10 (`reviews/776a-high.md`): "folding drops marks that change the letter in Hindi, Japanese and Russian." (a small finding that was not handed to the fixer: it can only add results to a search, never hide one).
- Applied #1 of `reviews/776a-check.md` (fixer report, f947ccfbe): Back closes the open language list before the search.
- Skipped #1 (`reviews/776a-device-check.md`), for the named `Wait-GoneId` line only: "A wait can throw instead of polling when the element vanishes mid-read." The fixer report probed that both PowerShells read a throwing getter there as null, so that line only polls once more; `Get-SeenAutomationIds` was changed to pass over a vanished element.
- Skipped #1 (`reviews/776a-device-check-3.md`): "Keyboard users on Windows can no longer Tab to Clear." WinUI's own text box delete button is no tab stop either; select all and Delete empties the field by keyboard.
- Skipped #2 (`reviews/776a-device-check-3.md`): "The VM check presses Clear only through UIA" (a small finding, left open under the gate's rule that only important findings are fixed).
- Skipped #2 (`reviews/776b-check.md`): "Going Back to an earlier author page draws its grid from the top, so the scroll position is lost." (a small finding, listed only, not fixed in the PR that found it; only with stacked author pages).
- Applied #1-#6 of `reviews/776b-high.md` (its Outcome section): a writer opened from a book page always stacks a page, so Back returns to the book; that Back counts no new `book_page_opened` and keeps the two-pane trail; "See all" of "If you like this one" closes the author page and the search first; the page follows the design board (language button, avatar, cover grid, chips); "More by" lists only the named writer's books; the heading takes its direction from the whole sentence.
- Applied #1 of `reviews/776b-check.md` (its Outcome section): Back and Esc close the open language list before the author page.
- Applied #2 of `reviews/776b-device-check.md` (d21a3c2bf): the Windows check finds the language button by its id.
- Skipped #7 (`reviews/776b-high.md`): "the header lines do not line up." (a small finding, left open under the gate's rule that only important findings are fixed).
- Skipped #8 (`reviews/776b-high.md`): "its last row can lie in the system gesture area." (a small finding, left open under the same gate rule).
- Skipped #9 (`reviews/776b-high.md`): "the Windows keyboard cannot reach them" (a small finding, left open under the same gate rule).
- Skipped #10 (`reviews/776b-high.md`): "the open book page is refilled but an open author page is not" (a small finding, left open under the same gate rule).
- Skipped #1 (`reviews/776b-device-check.md`): "The author header's count line was its only one" (a small finding, left open under the same gate rule).
- review read: `reviews/776b-high.md` findings 10/10 "the header lines do not line up."
- review read: `reviews/776b-check.md` findings 2/2 "Back/Esc with the story-language list open on the author page closes the page, not the list."
- review read: `reviews/776b-device-check.md` findings 2/2 "BookPage_Author has no user left."
- review read: `reviews/776b-device-check-2.md` findings 0/0 "The click goes to the middle of the found rectangle"
- review read: `reviews/776a-high.md` findings 13/13 "folding drops marks that change the letter in Hindi, Japanese and Russian."
- review read: `reviews/776a-check.md` findings 1/1 "Back leaves the search with the story-language list still open."
- review read: `reviews/776a-device-check.md` findings 1/1 "A wait can throw instead of polling when the element vanishes mid-read."
- review read: `reviews/776a-device-check-2.md` findings 0/0 "closing the page, Back on the results, a tab change and teardown all reach CloseSearch"
- review read: `reviews/776a-device-check-3.md` findings 2/2 "Keyboard users on Windows can no longer Tab to Clear."
- Applied #1-#6 of `reviews/776c-high.md` (judged fixed in `reviews/776c-check.md`): the scroll moves after an added row has its height; the tour's grid is cleared; the author list covers the pages under it; `author_pick_shown`, `author_pick_left` and `store_row_shown` are sent; the Author row's spoken name follows the pick; the list's header has the story-language button.
- Skipped #7 (`reviews/776c-high.md`): "the list spans the fold" (a small finding, left open under the gate's rule that only important findings are fixed).
- Skipped #8 (`reviews/776c-high.md`): "In two panes both columns share one scroll" (a small finding, left open under the same gate rule).
- Skipped #9 (`reviews/776c-high.md`): "The two-pane right page's first book ignores the On offer and Paperbacks rows." (a small finding, left open under the same gate rule).
- Skipped #10 (`reviews/776c-high.md`): "never get the SemiBold face." (a small finding, left open under the same gate rule).
- Skipped #1 (`reviews/776c-check.md`): "A top row replaced before its first layout gets no scroll shift." (a small finding, left open under the same gate rule).
- Applied #2 and #3 of `reviews/776c-check.md` (read in the files): the `dino-store-author` paragraph in `tools/desktop-vm/README.md` is indented again, and the comments in `UsageEvent.cs` and `worker/events/lists.ts` name `UsageDetail`.
- review read: `reviews/776c-high.md` findings 10/10 "A new On offer row is measured before it is in the page"
- review read: `reviews/776c-check.md` findings 3/3 "The dino-store-author paragraph lost its two-space indent."
- Skipped #1 (`reviews/776c-device-check.md`): "the strike bar may lie over the current price if the price strings hold right-to-left characters" (a small finding, no such Microsoft Store price seen; left open under the same gate rule).
- Skipped #2 (`reviews/776c-device-check.md`): "A space was lost" (a small finding, left open under the same gate rule).
- review read: `reviews/776c-device-check.md` findings 2/2 "A space was lost"

#### Not yet verified

- Done (read 2027-01-01): `GET https://dinoreader.sirous.uk/api/stories` returned 200 with `authorNames` / `writerNames`, 22 languages for each of 5 writers, and `node tools/dino/authors/author-names.mjs show` gave the same five `fa` names.
- [owner] **You:** read the five Farsi author names once. | The names are live (read 2027-01-01): open https://dinoreader.sirous.uk/api/stories, read the `fa` name of each of the five writers under `authorNames` / `writerNames` (or read them in the chat report) and say which one is wrong; a session then changes it with the skill `author-names`.
- [phone] Store search on the live store: a typed writer name shows an author row that opens that writer's books, and a Farsi word finds a Farsi title (no device run covered either).
- [session] iPhone simulator: the keyboard is gone after the search's header Back (`ios-store-search.yaml` does not assert it).
- [phone] Author page on the live store: a free book and a Plus book show their Free and Plus pills on the cards (the test store's data shows only a price and "On your shelf").
- [phone] Author page: Newest's order on a device (the two test books sort the same as A–Z; only tests cover the order).
- [phone] Author page: the open story-language list closes when the page is closed by a tab change or the grown-up lock.
- [phone] Part C: On offer appears after a late price read without moving the covers in view, and each row keeps its sideways position.
- [session] Part C, iPhone: On offer fills only from the checked offers.
- [session] Part C: "Show N books" follows a late offer read while the filter sheet is open.
- [phone] Part C: the author list finds a writer by a name typed in another story language (the test store's writers have only test names; neither the flow nor the VM check types one).
- [session] Part C: `store_row_opened` and the new `filter_applied` values arrive live (the Worker change is live only after a merge without the skip marker starts Workers Builds).

#### Small review findings (not fixed)

- 4 lines, moved to docs/plan/small-findings.md
- src/Dino/DinoReader.App/Store/StorePage.Author.cs:140 A right-to-left name aligns `AuthorName` to the right while `AuthorOriginal` and the count stay at the left (reviews/776b-high.md #7)
- src/Dino/DinoReader.App/Store/StorePage.Panes.cs:314 `AuthorPage` is missing from `ApplyBottomSafeArea`, so in two panes its last row can lie in the system gesture area (reviews/776b-high.md #8)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:81 The writer links are `Label`s with a tap gesture, not buttons: the Windows keyboard cannot reach them (reviews/776b-high.md #9)
- src/Dino/DinoReader.App/StorePage.xaml.cs:1230 When the live list replaces the saved one, an open author page is not refilled (reviews/776b-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.Author.cs:119 Going Back to an earlier author page draws its grid from the top, so the scroll position is lost (reviews/776b-check.md #2)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:189 Back or Esc from an author page opened with See all shows the book page from its top, not at the "More by" row (seen in the Windows check `dino-store-author`, step 10)
- src/Dino/DinoReader.App/Resources/Strings/AppResources.BookPage.cs:19 `BookPage_Author` has no user left (reviews/776b-device-check.md #1)
- src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs:123 On an open foldable the author list spans the fold and is not in `ApplyBottomSafeArea` (reviews/776c-high.md #7)
- src/Dino/DinoReader.App/Store/StorePage.HomeTopRows.cs:175 In two panes both columns share one scroll, so keeping one column still moves the other (reviews/776c-high.md #8)
- src/Dino/DinoReader.App/Store/StorePage.Home.cs:38 The two-pane right page's first book ignores the On offer and Paperbacks rows (reviews/776c-high.md #9)
- src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs:149 The author list's title, and "Any author" when nothing is found, never get the SemiBold face (reviews/776c-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.HomeTopRows.cs:114 A top row replaced before its first layout gets no scroll shift (reviews/776c-check.md #1)
- src/Dino/DinoReader.App/Store/StoreCardView.cs:309 On Windows, if the Microsoft Store writes a price with right-to-left letters, the bar could cross out the price the buyer pays; not confirmed, give each price its own view or isolate it (U+2066/U+2069) (reviews/776c-device-check.md #1)
- tools/desktop-vm/checks/dino-store-rows-filters.ps1:314 A space is missing in `-and$row` (reviews/776c-device-check.md #2)

#### For CLAUDE.md (lifted 2027-01-01)

- `src/Dino/DinoReader.App/CLAUDE.md`: on Windows, MAUI `Focus()` did not bring the caret back after the search's Clear button hid itself (cause not proven): keep the button out of focus (`IsTabStop = false`, `AllowFocusOnInteraction = false`) and focus the native `TextBox` (`Store/StorePage.Search.cs`). (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)
- `worker/CLAUDE.md`: the list's `writerNames` are not in the entries; they travel with the entries array through a `WeakMap` (`carryWriterNames`, `writerNamesOf` in `worker/book-list.ts`), so a new array made from the list, or a new cache that stores it, must carry them over. (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)

#### For README.md (lifted 2027-01-01)

- Dino Reader's store can be searched by story title or author, in every story language the user has.

#### For CLAUDE.md (lifted 2027-01-01)

- `src/Dino/DinoReader.App/CLAUDE.md`: a label whose `FontFamily` is set again after `DinoFonts.ApplyBoldTree` loses its weight: set `FontAttributes` Bold with the family, or call `DinoFonts.ApplyBold` after it (`BookTitle` and `BookAuthorTitle` show the form). (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)
- `src/Dino/DinoReader.App/CLAUDE.md`: on Windows a `Span`'s strikethrough at small sizes is under 1 px: draw a bar (`StoreCardView.WithStrikeBar`). (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)
- `tools/CLAUDE.md`: Maestro `scrollUntilVisible` on iOS counts a row under a sheet's bar as visible: use `centerElement` (`.maestro/dino/store-rows-filters.yaml`). (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)

#### For README.md (lifted 2027-01-01)

- Dino Reader's store has a page for each author, with their books sorted by Popular, Newest or A–Z.
- Dino Reader's store home shows Free books, On offer and Paperbacks first, and All books filters by price, paperback, age and author.
