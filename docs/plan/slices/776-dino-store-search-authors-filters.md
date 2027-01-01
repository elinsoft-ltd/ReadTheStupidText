### Slice 776 — Dino store: search in every story language, author pages, new rows and filters
**Product:** Dino

*Plan check 2026-12-31: keep open, nothing of parts A, B or C is built (no `authorNames`, search, author page or `author-names` skill on `origin/main`; no open claim). Part A's wait is over: Slice 786 part B is merged (PR #2877; its live checks are still open in that slice). Part C now waits only on Slice 775 part E: part A there is merged (PRs #2825, #2828), part E is not built. The `Starts after` line said "part A: Slice 786 part B" and "part C: Slice 775 parts A and E" before.*

*In progress: part A built 2027-01-01 on feat/s776a (PR #2946), not merged; parts B and C not started.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; search and authors are useful on their own.

**Untried:** none

**Analytics:** `store_search_opened` detail `home` or `all_books` (which search field was tapped) when the search page opens: do people find search, and from where; `shop_language_pick` gains the where `search` (the story-language button in the search header); `store_search` detail `found` or `nothing`, once per search when typing stops: do searches work, never the words; `store_search_tapped` detail `author` or `story` (a story with its book): what a search leads to; `author_opened` detail `search`, `book_page` or `more_by`: are author pages used; `author_sorted` detail `popular`, `newest`, `a_z`; `store_row_opened` detail `free`, `on_offer`, `paperbacks` when "See all" is pressed: which row works; `filter_applied` gains `on_offer`, `paperback`, `author` and the ages `age_1_5`, `age_6_9`.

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

*In progress (claimed).*
**Touches, part B:** `src/Dino/DinoReader.Core/StoreAuthors.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/AuthorPages.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AuthorPagesTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Author.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Search.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (under 20 lines), `src/Dino/DinoReader.Core/StorePaneState.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreFilter.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/StoreSearch*.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.StoreSearch.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.BookPage.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreAuthorsTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreSearchTests.cs` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events/slice-776b.md` (new) (under 20 lines), `.maestro/dino/*store-search*.yaml` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/StoreSearch.cs` (under 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `.maestro/dino/store-search.yaml` and `.maestro/dino/ios-store-search.yaml` (under 20 lines each)
**Waits for:** A (uses its author names and result rows)

- [x] **B1.** The author's page: name, "Author · N books", Popular (the list's own popular tag first, then newest), Newest, A–Z (by the title shown, in that language's order), and every book with its price or state.
  - Built in cloud (Linux): `StoreAuthors` (Core, tested), `Store/StorePage.Author.cs`, the page in `StorePage.xaml`. The app heads (Android, iPhone, Windows) were not compiled here.
- [x] **B2.** "From the same author" becomes "More by …" with "See all"; the author's name on a book page opens the page too. No page and no link for "Traditional" or a retelling credit.
- [x] **B3.** The events of this part, and tests for sorting, two writers and "Traditional".
  - `author_opened` and `author_sorted` (`docs/analytics/events/slice-776b.md`); the two store search flows in `.maestro/dino/` gained the author steps and were not run (no device in the cloud).

**C. Rows and filters**
**Touches, part C:** `src/Dino/DinoReader.Core/StoreHome.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreFilter.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreFilterSelection.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Filter.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/StoreHome*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreHomeTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreFilterTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreFilterSelectionTests.cs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines)
**Waits for:** A (its author search is used in the picker), B (its author list)

- [ ] **C1.** Free books, On offer and Paperbacks on top, each with "See all" (All books with that filter on); the rows of today below. A row with no books is not there, and appears when a late price read brings an offer without moving what the person is touching.
- [ ] **C2.** The filters On offer, Paperback available, 1–5, 6–9 and Author with its searchable list. A filter that no book matches is not shown. The old exact age filters go; a saved or linked old one maps to the new.
- [ ] **C3.** The events of this part, each with a test.
- [ ] **C4.** Tests: no empty row and no filter without a book, for an empty list, no offers, no paperbacks and one author; "Show N books" is right for every pair of filters.

## Verification

- `node .github/scripts/test-map.mjs run` and the Worker tests; `store-search.yaml` on the S21 and an iPhone build; typing in Farsi and with a keyboard on the Windows VM.
- Live: `GET /api/stories` carries the Farsi name of Ashkan Sirous.
- The owner reads the Farsi author names once.

*Results, part A (2027-01-01):*

- Windows VM check `dino-store-search` on a644a9647: steps 01-09 PASS (focus, "thr", Clear, nothing found, Farsi typing, language list, both Esc, the All books field). Not covered: author rows and a matching Farsi title (the test store has neither).
- S21, `store-search.yaml` on 528f85c72: PASS (83 s); the keyboard was also gone after the header's Back and up after Clear. The only app change since is inside `#if WINDOWS`, plus a handler that does nothing on phones.
- iPhone simulator, `ios-store-search.yaml` on a644a9647: PASS (289 s), <https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53100144558>. It does not check that the keyboard is gone.
- `test-map.mjs run` on a644a9647: exit 0, all groups passed or had already passed on GitHub; Dino Windows and Android heads 0 errors.

## Review

Part A. The findings files are in `D:/ReadTheStupidText-worktrees/reviews/`.

- `reviews/776a-high.md`: high, 60875e199..1453b8dce (app heads not compiled). 13 findings, 7 important; 1-8 and 11-13 fixed, 9 and 10 not fixed.
- `reviews/776a-check.md`: medium, 1453b8dce..8de3c0a7d. 1 important finding, fixed.
- `reviews/776a-device-check.md`: medium, f947ccfbe..37e7cb824. Clean of important findings; 1 small.
- `reviews/776a-device-check-2.md`: medium, 37e7cb824..528f85c72. No findings.
- `reviews/776a-device-check-3.md`: medium, 528f85c72..a644a9647. Clean of important findings; 2 small.

#### From review

- Applied #1-#8 and #11-#13 of `reviews/776a-high.md` (fixer report): a new writer's first book can publish; screen readers no longer reach pages under the search; one header, with the language button; the search screen and fields are counted; Chinese and Japanese match no longer reaches author names mid-word; Hindi vowel signs are not word boundaries; the result's price pill updates and is drawn like the card's; the keyboard goes down on a result tap; the two-screen layout is handled; `<writer>` is quoted in the skill's commands.
- Skipped #9 (`reviews/776a-high.md`): "how often `store_search` is counted is not what the slice line says" (a small finding, so it was not handed to the fixer; it is listed under *Small review findings*).
- Skipped #10 (`reviews/776a-high.md`): "folding drops marks that change the letter in Hindi, Japanese and Russian." (a small finding that was not handed to the fixer: it can only add results to a search, never hide one).
- Applied #1 of `reviews/776a-check.md` (fixer report, f947ccfbe): Back closes the open language list before the search.
- Skipped #1 (`reviews/776a-device-check.md`), for the named `Wait-GoneId` line only: "A wait can throw instead of polling when the element vanishes mid-read." The fixer report probed that both PowerShells read a throwing getter there as null, so that line only polls once more; `Get-SeenAutomationIds` was changed to pass over a vanished element.
- Skipped #1 (`reviews/776a-device-check-3.md`): "Keyboard users on Windows can no longer Tab to Clear." WinUI's own text box delete button is no tab stop either; select all and Delete empties the field by keyboard.
- Skipped #2 (`reviews/776a-device-check-3.md`): "The VM check presses Clear only through UIA" (a small finding, left open under the gate's rule that only important findings are fixed).
- Skipped #2 (`reviews/776b-check.md`): "Going Back to an earlier author page draws its grid from the top, so the scroll position is lost." (a small finding, listed only, not fixed in the PR that found it; only with stacked author pages).
- review read: `reviews/776a-high.md` findings 13/13 "folding drops marks that change the letter in Hindi, Japanese and Russian."
- review read: `reviews/776a-check.md` findings 1/1 "Back leaves the search with the story-language list still open."
- review read: `reviews/776a-device-check.md` findings 1/1 "A wait can throw instead of polling when the element vanishes mid-read."
- review read: `reviews/776a-device-check-2.md` findings 0/0 "closing the page, Back on the results, a tab change and teardown all reach CloseSearch"
- review read: `reviews/776a-device-check-3.md` findings 2/2 "Keyboard users on Windows can no longer Tab to Clear."

#### Not yet verified

- [session] `GET https://dinoreader.sirous.uk/api/stories` carries `authorNames` with the Farsi name of Ashkan Sirous, and `node tools/dino/authors/author-names.mjs show` lists 22 names per writer: only after the new Worker is live (Workers Builds does not build a merge that carries the skip-CI marker, so it waits for the next Workers Builds run of main).
- [owner] **You:** read the five Farsi author names once | once the new Worker is live, open https://dinoreader.sirous.uk/api/stories (or ask a session to run the skill `author-names` show), read the `fa` name of each writer and say which one is wrong.
- [phone] Store search on the live store: a typed writer name shows an author row that opens that writer's books, and a Farsi word finds a Farsi title (no device run covered either).
- [session] iPhone simulator: the keyboard is gone after the search's header Back (`ios-store-search.yaml` does not assert it).

#### Small review findings (not fixed)

- src/Dino/DinoReader.Core/StoreSearchCounter.cs:12 `store_search` is counted once per typing pause, not once per search, and an author tapped within 500 ms of the last letter leaves that search uncounted (reviews/776a-high.md #9)
- src/Dino/DinoReader.Core/SearchText.cs:65 folding drops marks that change the letter in Hindi, Japanese and Russian; only extra results (reviews/776a-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.Search.cs:56 Windows keyboard users cannot Tab to Clear; as with WinUI's own text box, select all and Delete empties the field (reviews/776a-device-check-3.md #1)
- tools/desktop-vm/checks/dino-store-search.ps1:311 the VM check presses Clear only through UI Automation, never by mouse (also line 322) (reviews/776a-device-check-3.md #2)

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: on Windows, MAUI `Focus()` did not bring the caret back after the search's Clear button hid itself (cause not proven): keep the button out of focus (`IsTabStop = false`, `AllowFocusOnInteraction = false`) and focus the native `TextBox` (`Store/StorePage.Search.cs`). (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)
- `worker/CLAUDE.md`: the list's `writerNames` are not in the entries; they travel with the entries array through a `WeakMap` (`carryWriterNames`, `writerNamesOf` in `worker/book-list.ts`), so a new array made from the list, or a new cache that stores it, must carry them over. (Slice 776: docs/plan/slices/776-dino-store-search-authors-filters.md)

#### For README.md

- Dino Reader's store can be searched by story title or author, in every story language the user has.
