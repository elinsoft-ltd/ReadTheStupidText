### Slice 648 — Dino: store redesign (store home, All books with filters, book page, free preview, Dino Plus page and member badge, wide layouts)
**Product:** Dino

*In progress: parts A to E are merged (E: #2274, #2275, fix #2277, 2026-12-20); part F piece 1 (tablets, F2) merged 2026-12-20 (#2278); piece 2 (Windows, F1) merged 2026-12-20 (#2280); piece 3 (fold-out phones, F3) is being built. Parts are built one at a time, in the order C, D, E, F, each its own PR (owner, 2026-12-19: "do 1 part at a time, not all together").*

*Plan-cleanup check 2026-12-15: nothing of this slice is built (no `StoreHome`, `BookPagePlan`, `StoreTheme`, `PreviewPack`, `blurbs` or "Dino Plus" in `src/`, `tools/` or `worker/` on `origin/main`; no PR for it besides the docs PRs #2047, #2054). The start condition is met: Slice 643 is built and merged (#2039, #2056, #2060; row in `slices-done.md`), and the canvas is on `main` (32 files under `docs/design/dino-reader/2026-12-14-store-ideas/`). No wait inside the work. Verdict: keep open, ready to start at part A.*

*Plan-cleanup check 2026-12-16: re-read `origin/main` (tip f666d4b06). Still nothing built: `git grep` for StoreHome, BookPagePlan, StoreTheme, PreviewPack and "Dino Plus" in `src`, `tools`, `worker` finds no file; no commit or PR since #2047 touches this slice. The "Waits for" lines (A, B, C, D, E) are order inside the slice, not outside events; no store, vendor or date wait. No item is foreign work. Verdict: keep open, start at parts A and B (they wait for nothing).*

*Plan-cleanup check 2026-12-16 (second, `origin/main` ca26fbade): `git grep -i` for StoreHome, BookPagePlan, StoreTheme, PreviewPack and "Dino Plus" in `src`, `tools`, `worker` still finds nothing; the only PRs naming the slice are docs PRs (#2047, #2054, #2077, #2080). No outside wait in any part (A to F order only). The rail (Slice 418 decision 5) against the iPad/Duo boards' bottom bar is settled: Slice 418 decision 5 is an owner decision of 2026-11-19, but the owner decided on 2026-12-16 that the mock wins for iPad and the Duo left pane (see *Design*, "Owner decision (2026-12-16)"), and F2 builds the bottom bar there; Windows keeps the rail. (Checked 2026-12-16, Slice 660 item 13: `docs/plan/decisions.md` has no entry for 418 decision 5; it lives only in the 418 slice file.) Verdict: keep open, nothing built; start at parts A and B.*

*Plan-cleanup check 2026-12-18 (`origin/main` 583b9cf71): part A is done and live (A1-A4 ticked; live list: 20 books, all with blurbs and themes, inside pictures 200 for all 60, paid package 402). Parts B-F are unbuilt (`git grep` finds no `BookPagePlan`, `StoreHome`, `PreviewPack`, "Dino Plus" in `src`; only A's `StoreTheme`, `StoreCatalog`, `StoreBuilder` hits). No outside wait; "Waits for" lines are order inside the slice. The iPad and Duo bottom-bar question is settled by the owner decision of 2026-12-16 (see *Design*, line "Owner decision (2026-12-16)"; F2 already says so), so the `plan.md` Outstanding work line that still says "Say which one" is stale. Three small review notes (`s648a-medium3` skipped #1 to #3) stay as small items of this slice. Verdict: keep open, start at part B (C waits for B, D for C, E for A and C).*

**Starts after:** Slice 643 (Slice 647 part A merged, #2048) - met 2026-12-15.

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/StorePage.Plans.cs`, `src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs`, `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs`, `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/SubscriptionStore.cs`, `src/Dino/DinoReader.App/StoreTagBadge.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/CornerTabs.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.Core/StoreFilter.cs`, `src/Dino/DinoReader.Core/StoreFilterSelection.cs`, `src/Dino/DinoReader.Core/StoreTag.cs`, `src/Dino/DinoReader.Core/StoreTheme.cs` (new), `src/Dino/DinoReader.Core/StoreHome.cs` (new), `src/Dino/DinoReader.Core/BookPagePlan.cs` (new), `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.Core/SubscriptionCard.cs`, `src/Dino/DinoReader.Core/FoldLayout.cs`, `src/Dino/DinoReader.Core/SettingsLayout.cs`, `worker/stories.ts`, `worker/stories-catalogue.test.mjs`, `worker/stories-contract.test.mjs`, `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (new), `content/dino/*/book.json`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`

**Design:** canvas "Dino Reader store ideas", <https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz>, copied to `docs/design/dino-reader/2026-12-14-store-ideas/project/` (31 boards; index in `docs/design/dino-reader/README.md`). The canvas is the source of truth for layout and wording, except where an owner decision below says otherwise. Older slices' canvases are not changed.

| Screen | Phone | Windows | iPad | Fold-out phone (unfolded) |
|---|---|---|---|---|
| 1 Store home | [Main](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-Main) | [WinMain](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinMain) | [PadMain](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadMain) | [DuoMain](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-DuoMain) (home left, book right) |
| 1a All books, no filter | [AllBooksNone](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-AllBooksNone) | [WinAllBooksNone](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinAllBooksNone) | [PadAllBooksNone](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadAllBooksNone) | [DuoAllBooks](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-DuoAllBooks) (list left, filters right) |
| 1b All books, filtered | [AllBooks](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-AllBooks) | [WinAllBooks](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinAllBooks) (filters always open on the right) | [PadAllBooks](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadAllBooks) | DuoAllBooks |
| 1c Add filter | [AllBooksFilter](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-AllBooksFilter) | (no sheet; the panel) | [PadAllBooksFilter](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadAllBooksFilter) | DuoAllBooks |
| 2 Book page | [Book](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-Book) | [WinBook](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinBook) | [PadBook](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadBook) | DuoMain |
| 3 Free preview | [Preview](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-Preview) | [WinPreview](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinPreview) | [PadPreview](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadPreview) | [DuoPreview](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-DuoPreview) |
| 4 End of preview | [PreviewEnd](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PreviewEnd) | [WinPreviewEnd](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinPreviewEnd) | [PadPreviewEnd](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadPreviewEnd) | [DuoPreviewEnd](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-DuoPreviewEnd) |
| 5 Dino Plus page | [Plans](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-Plans) | [WinPlans](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-WinPlans) | [PadPlans](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-PadPlans) | [DuoPlans](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-DuoPlans) |
| 6 Member store home | [MemberMain](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-MemberMain) | as WinMain with the badge and Included pills | as PadMain | as DuoMain |
| 6a Member sheet | [MemberSheet](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-MemberSheet) | centred pop-up | centred pop-up | right pane |
| 6b Member book page | [MemberBook](https://claude.ai/artifact/Jd1UcjbaiwmxP46EBYsXxz#artboard-MemberBook) | as WinBook | as PadBook | as DuoMain |

## What exists today (read on origin/main 2026-12-14, and the live list)

- The Store is a tab of the grown-ups' corner (`StorePage`, a `ContentView`). It is one list: the "Just arrived" group, then the subscription card with both plans, then "All books". Age chips and an author picker sit above it.
- A book card shows a small cover, up to 2 tag badges, the title, the credits, the minutes and a pill on the right (Get, Buy with the price, Try again, a progress ring, "On the shelf", or a waiting note). Only the pill can be tapped. There is no book page.
- The plans are inside the subscription card (`StorePage.Plans.cs` only scrolls to it). Restore is a link on the Store's first line. "Redeem a code" appears only after a Restore that found nothing.
- The subscription is titled "Every book, one subscription". The name "Dino Plus" is not used anywhere yet.
- There is no preview. A paid book's package is refused by the server without a purchase proof (`worker/stories.ts`, 402 / 403).
- The catalogue (`GET /api/stories`, `StoreItem` in `StoreCatalog.cs`) has: age range, page count, minutes, author, languages, cover, free or paid, tags, the day added. It has no blurb, no themes and no page pictures. Prices are not in it; they come from each store.
- Tags today are New, Hot, Popular and Recommended, typed by hand. Slice 643 replaces them with New, Kids' favourite and Popular, worked out daily.
- Menu: `CornerTabs` is a bottom bar under 600 dp and a left rail from 600 dp (Books, Playlists, Store, Settings, the lock). Fold-out phones are known (`FoldLayout`: iPhone Duo, Galaxy Z Fold8 and Fold8 Ultra); the store shows one column on their inner screen.
- **Live list, read 2026-12-14 (`https://dinoreader.sirous.uk/api/stories`): 19 books, 4 free, 15 paid, the same 19 ids as `content/dino/*/book.json`.** The owner's note said 18 books and 14 paid; that count came from this session's first read and was one short.

## Decisions

Owner (2026-12-14, the request and the answers to the RefineScope questions; quoted or closely paraphrased):

1. No subscription card in the store list any more.
2. Store home from the top: a "Free books" row (line "Read these for free" and "See all", which opens All books with the Free filter), a small "HIGHLIGHTS" label with three rows (Just arrived, Kids' favourites, Popular; each with its line, "New this month", "Read again and again by Dino kids", "Bought most by parents", and "See all"), "BROWSE BY THEME" tiles, an "All books" button. Themes are categories, not tabs.
3. "Free books row: shows all free books (4 today), on every size (phone, iPad, Windows, Duo)."
4. Book cards show a price pill (white with a border) or a green "Free" pill. For a member every price pill becomes "Included" (gold with a star); free books still say "Free".
5. All books: one grid of every book, no groups; filter chips (dark, with × to remove) plus "Add filter"; the count line ("3 books · Kids' favourite"). "See all" on a highlight row and a theme tile open it with that filter applied; more filters can be added.
6. Filter groups: Highlights (New, Kids' favourite, Popular), Themes, Price (Free, Not on my shelf), with "Clear all" and "Show N books" (the button only in the phone sheet and the iPad pop-up; the Windows and Duo panels apply at once). **An Age group is added** (owner: "yes" to "Add an Age group ... The author picker would go; From the same author on the book page replaces it").
7. Themes: "add a themes list (1–2 per book) and fill it. Theme tiles on the store home and theme filters in All books only show for themes that at least 3 books have. Hide the rest." A hand-written list per book, set by the story writer (owner: "agree"). "Short reads" is every book of 5 minutes or less and needs no tag; "Free" comes from the price.
8. Blurb: "add a one-line blurb field per book to the catalogue and fill it" for every book. "The book page shows it under the book info." (The mock supersedes the place: the blurb sits under the buttons, `Book.dc.html`.)
9. Inside the book: "show the book's own first 3 page pictures. No new catalogue data."
10. Voices: "no voice count. The book info shows Ages 3–5 · 16 pages · 7 min and then the languages (English, فارسی)."
11. Book page, not subscribed: "Listen to 2 pages free" (tint), "Buy · <price>" (coral), and the Dino Plus button (brand purple, gold star, opens the plans). Dino Plus button text: "Every book with Dino Plus · from <price>/month, using the store's own monthly price (never hard-coded). If the price hasn't loaded, show Every book with Dino Plus without a price." This wording replaces the canvas's "/mo" on the book page and on the end-of-preview sheet.
12. Book page, subscribed: "Get for free" with "Included with your Dino Plus" under it. No preview button. *(Superseded by Slice 693 part B: a member now sees the preview button too; docs/plan/slices/693-dino-preview-for-everyone.md.)*
13. Free preview: "Listen to 2 pages free" opens the normal reading screen with a "Free preview · 2 of 2" chip: the first 2 pages, with voices and pictures. At the end a sheet: "What happens next?" with "Buy the whole book · <price>", the Dino Plus button and "Back to the store".
14. **The preview can be replayed** (owner: "agree" to "letting them replay it ... It also removes the Preview used state"). There is no "Preview used" state.
15. Dino Plus page: covers, "Every book in the store, with Dino Plus", 3 benefits, Yearly (Best value) and Monthly, Continue, Restore, Redeem a code. It opens from the book page, the end-of-preview sheet and the member badge. It reuses the existing plans and purchase code; prices come from the stores.
16. Members: a gold "Dino Plus" badge with a star in the store header. Tapping it opens a sheet: "You're a Dino Plus member · Every book in the store is included", Plan, Renews on, Books included, "Manage in the App Store" (Google Play on Android, Microsoft Store on Windows), Close.
17. Sizes: Windows has the left menu rail, All books with the filters as an always-open panel on the right, the book page with the cover beside the details, the preview with picture and words side by side, end of preview a centred 440 px pop-up, plans in two columns (benefits left, 400 px plans right). iPad is the phone flow, wider: rows of about 5 covers, All books in 4 columns, themes in 3 columns, filter and end-of-preview as centred pop-ups (520 and 460 px) and plans as a page with one centred 500 px column (the mock supersedes "plans as a pop-up": `PadPlans.dc.html`). iPhone Duo unfolded is two panes (home + book, All books + filters, preview picture + words, end-of-preview picture + buy options, plans benefits + plans); folded is the phone layout.
18. The store stays grown-up only (unlocked), like now.

Decided by the planning session (not the owner):

- Android is the same app: an Android tablet gets the iPad layout, and the Galaxy Z Fold8 and Fold8 Ultra unfolded get the iPhone Duo two-pane layout. `FoldLayout` already knows all three.
- The "Just arrived" highlight row is the books tagged New. The gold-edged new-books group that a new-books notification opens (Slices 470, 629) shows its books first in that row; it is no longer a separate group.
- A highlight row with no books is hidden. The 3-book minimum of decision 7 applies to every theme tile and theme filter, "Short reads" included; the "Free" tile shows whenever there is a free book.
- Filters: choices inside one group widen (New or Popular), groups narrow each other (New and Bedtime). Age choices are the age ranges the books carry (today 2–5, 3–5, 6–8, 8–10), in order.
- "Not on my shelf" means not downloaded to this device (`StoreRowState.Downloaded` is false).
- Tapping a card anywhere opens the book page. Buying, getting and the download ring move from the card's pill to the book page's main button, with the same states as today (Get, Buy with the price, Try again, the ring, "On the shelf", the waiting note, and Slice 647's "Prices couldn't load" with Try again). A book already on the shelf shows "On the shelf" in place of the buy buttons and no preview button.
- "From the same author" lists the other books with the same author text, and is hidden when there are none. "If you like this one" lists up to 6 other books that share a theme, then the same age range, never repeating the row above; hidden when empty.
- The blurb is one sentence per language the book has (a `blurbs` map beside `titles`), shown in the app's language with English as the fallback. A book with no blurb shows none.
- Themes are a closed set in code: Bedtime, Animals, Funny, Fairy tales. A new theme is a code change.
- "Inside the book": the book builder publishes small copies of the first 3 page pictures next to the cover thumbnail, at an address worked out from the book's id. The catalogue gains no field for them (decision 9).
- The preview is a small package per paid book holding its first 2 pages (text, pictures, and the ready-made voices for those pages), served without a purchase proof. Free books have no preview button: their main button is "Get".
- The preview chip counts the page ("Free preview · 1 of 2", then "2 of 2"). Leaving the preview early returns to the book page.
- The Dino Plus page keeps the line about renewal and the Terms and Privacy links that the subscription card has today, placed under the buttons, even though the canvas does not draw them: the App Store requires them next to an auto-renewing purchase.
- The member sheet hides "Renews on" when the store gave no date. A payment problem, the grace period and a trial show in the sheet with the lines and the "Fix payment" button the card has today. An ended subscription is a non-member again.
- The name "Dino Plus" replaces "Every book, one subscription" in the app, in every language the app has. The products' names in the store consoles are not changed by this slice.
- New usage events (production builds only, as every Dino event): book page opened, preview started, preview finished, the end-sheet choice, Dino Plus page opened (with where from), filter applied.

#### Design (Dino Reader store ideas canvas, 31 boards, section "Store redesign", added 2026-12-14)

31 boards (11 phone, 7 Windows, 8 iPad, 5 Duo) in `docs/design/dino-reader/2026-12-14-store-ideas/project/`. The boards agree with the plan on structure and wording; the differences are listed under *Plan changed to match the mock* below. Values are read from each board's markup (line 19). The boards use plain hex colours and inline stroke icons (24 px viewbox, 2.2 stroke), not Phosphor and not `var(--…)` tokens; the app maps each hex to its own colour resources.

**Shared parts, the same on every size unless a block says otherwise**

- **Fonts and ink:** Fredoka (400 to 700) on a cream page `#FFF6E6`, text `#2b2540`, quiet text `#5a5470`, links `#5B57E8`. (The canvas loads Fredoka and Andika from a web font host only to draw itself; the app uses its own fonts.)
- **Book card in a row:** cover 3:4, radius 12, shadow `0 3px 8px rgba(43,37,64,.15)`, then the title (13.5 px, 600, line height 1.2), then a pill. Widths: phone 118, iPad 140, Windows 150, Duo 112; 12 to 14 px between cards; rows scroll sideways. In a grid the title is 14 px and the cover radius is 14 on the wide grids.
- **Pills (22 px high, radius 11, 12 px, bold 700, 9 px side padding):** price = white, border 1.5 `#e6dcc8`, text `#2b2540`; Free = `#DFF0DA` with `#2E7D32`; Included = `#FFF0C2` with `#6b4a00` and a 12 px star `#b37a00` (left padding 7, gap 4); on the shelf = `#ECE7FF` with `#3f3bc4`, reading "On your shelf" (`AllBooksNone`, the one board that draws it). Tag badges on the book page: 22 px, 11.5 px, bold, New = `#DFF0DA`/`#2E7D32`, Kids' favourite = `#FFF0EA`/`#A4462A`.
- **Buttons:** coral `#FF7A59` with a `0 4px 0 #E2583A` shadow, white 600 text, fully round (Buy, Get for free, Continue, Buy the whole book, Show N books). Dino Plus button: `#5B57E8`, shadow `0 4px 0 #3f3bc4`, white 16 px/600, 56 px high, radius 28, a filled gold star (18 px, `#FFE27A`) before the text. "Listen to 2 pages free": 54 px high, radius 27, `#ECE7FF`, text `#3f3bc4`, 17 px/600, filled play triangle 18 px.
- **Filter chip (in the sheet or panel):** 40 px high, radius 20, 15 px/600. Off = white with a 2 px `#e6dcc8` border. On = `#2b2540` with white text and a 16 px tick before it. Group labels: HIGHLIGHTS, THEMES, PRICE, 13 px, 700, `#5a5470`. **The Age group is not on any board** (differs from the canvas by owner decision 1): it uses these same chips, between THEMES and PRICE, with the age ranges the books carry.
- **Filter chip on the list (applied):** 36 px high, radius 18, `#2b2540`, white 14 px/600 text, a 16 px × after the text. "Add filter": 36 px, radius 18, dashed 2 px `#c9c2ea` border, `#5B57E8` 14 px/600, a 16 px plus before the text.
- **Theme tile:** 60 px high, radius 16, 15 px/600, a 24 px line icon then the name; fills Bedtime `#E3E0FF`, Animals `#DFF0DA`, Funny `#FFF0C2`, Fairy tales `#FFE3D6`, Short reads `#D9EEF5`, Free `#F3E6F7`. The board draws all six; the app shows a theme tile only when at least 3 books have the theme (differs from the canvas by owner decision 7); the Free tile shows when there is a free book.
- **"All books" button on the home:** 60 px high, radius 16, white, 2 px `#e6dcc8` border, a 24 px books icon in `#5B57E8`, "All books" 16 px/600, a 20 px chevron at the end.
- **Bottom bar (phone, and drawn on iPad and in the Duo left pane):** white, Books, Playlists, Store, Settings, then "Unlocked" with a 30 px lock icon; icons 24 px, labels 12 px, active Store `#5B57E8` 600.
- **Prices:** every "£0.99", "£1.99" and "[YEARLY PRICE]" on a board is a placeholder for the store's own price (owner decision 8).

**1 · Store home** (`Main`, `WinMain`, `PadMain`, `DuoMain` left pane; member: `MemberMain`)

- **Phone (390 wide):** header with the Dino icon 34 px (radius 10) and "Store" 24 px/600. Then, 22 px apart: the "Free books" row (title 19 px/600, "See all" 14 px/600 at the right, the line "Read these for free" 12.5 px `#5a5470`, then covers); the label HIGHLIGHTS (13 px, 700, `#5a5470`); three rows, each with title, "See all" and a line: "Just arrived" / "New this month", "Kids' favourites" / "Read again and again by Dino kids", "Popular" / "Bought most by parents"; the label BROWSE BY THEME and the tiles in 2 columns, 10 px apart; the "All books" button; the bottom bar. The Free books row ends with every free book on every size (owner decision 3); the board draws 3.
- **Windows (1280 x 1720):** window bar 32 px ("Dino: Kids Books & Stories", minimise, maximise, close: Windows chrome, not built). Left rail 210 px white: Dino icon 36 px and "Dino" 18 px/600, then Books, Playlists, Store (selected: `#ECE7FF`, `#5B57E8`), Settings, "Unlocked" (rows 48 px high, radius 14, 16 px/600 with a 22 px icon; the lock row 52 px with a 28 px icon). Content: "Store" 28 px/600, side padding 36, row titles 20 px, covers 150 px wide, 14 px apart, theme tiles in 3 columns.
- **iPad (834 x 1700):** the phone order, side padding 28, covers 140 px, row titles 20 px, "Store" 28 px, theme tiles in 3 columns, the bottom bar drawn.
- **Duo (867 x 613):** two panes of 433 px with a 1 px `#2b2540` line between. Left: the home (side padding 18, covers 112 px, tiles in 2 columns, the bottom bar under the left pane only). Right: the book page (see 2).
- **Member (`MemberMain`):** the same, with a badge at the right of the header (36 px high, radius 18, `#FFF0C2`, 1.5 px `#F2C94C` border, a 16 px star `#E0A800` and "Dino Plus" 13.5 px/700 `#6b4a00`; opens the sheet) and every price pill replaced by the Included pill; Free pills stay.

**1a, 1b · All books** (`AllBooksNone`, `AllBooks`, `WinAllBooksNone`, `WinAllBooks`, `PadAllBooksNone`, `PadAllBooks`, `DuoAllBooks`)

- **Phone:** back button 44 px, "All books" 24 px/600, then the chips row (applied chips and "Add filter"; with no filter only "Add filter"), the count line (13 px, `#5a5470`: "9 books" with no filter, "3 books · Kids' favourite" with one; with two the names are joined by a comma: "2 books · Kids' favourite, Bedtime"), then the grid in 2 columns (16 px between rows, 14 between columns, side padding 18, title 14 px/600), the bottom bar.
- **Windows:** the rail, then the list with 5 columns (gap 18 and 16, cover radius 14) and the filters as an always-open panel on the right: 300 px wide, white, padding 22, "Filters" 20 px/600, the groups as above. "Clear all" (14 px/600) shows at the right of "Filters" only while a filter is on (`WinAllBooks` yes, `WinAllBooksNone` no). No "Show N books" button and no "Add filter" button: the list changes at once.
- **iPad:** 4 columns (same gaps), the chips row and count line as the phone. **Duo:** left pane the list in 3 columns (gap 14 and 12), right pane the filters as on Windows ("Filters" 20 px, "Clear all" while a filter is on, no Show button).

**1c · Filter sheet** (`AllBooksFilter` phone, `PadAllBooksFilter` iPad; Windows and Duo have the panel, no sheet)

- **Phone:** a bottom sheet on a `rgba(20,14,40,.5)` scrim, `#FFF6E6`, top radius 28, a grabber 40 x 5 `#d9d2c4`. Title "Filter books" 22 px/600 and "Clear all" 14 px/600 at the right. Groups HIGHLIGHTS (New, Kids' favourite, Popular), THEMES (Bedtime, Animals, Funny, Fairy tales, Short reads), PRICE (Free, Not on my shelf), then the coral 56 px button "Show 2 books" (18 px; N is the live count). The board has the chips Kids' favourite and Bedtime on. **iPad:** the same content as a centred pop-up 520 px wide, radius 28, padding 22 and 24, with "Show 2 books".

**2 · Book page** (`Book`, `WinBook`, `PadBook`, `DuoMain` right pane; member: `MemberBook`)

- **Phone, top to bottom:** back button 44 px; cover 138 px wide (radius 16) with, to its right, the badges, the title 24 px/600, "Ages 3–5 · 16 pages · 7 min" (13.5 px, `#5a5470`) and the languages line "English, فارسی" (the board's "3 voices · " is dropped, owner decision 2); the buttons (padding 20, 10 px apart); the blurb (15 px, line height 1.5); "Inside the book" (16 px/600; three pictures 96 x 128, radius 10, background `#F0E8D8`, 10 px apart); "From the same author" and "If you like this one" (16 px/600, rows of the 118 px cards).
- **Buttons, not subscribed:** "Listen to 2 pages free", then "Buy · <price>", then the Dino Plus button "Every book with Dino Plus · from <price>/month" (the board says "/mo"; owner decision 3, without the price when it has not loaded). **Subscribed (`MemberBook`):** "Get for free", with "Included with your Dino Plus" under it (14 px/600 `#6b4a00`, a 15 px star `#E0A800`); no preview button; the cards below show Included pills.
- **Windows:** cover and details side by side, 36 px between; the title 32 px, info 14 px, blurb 16 px, then the buttons in a column; "Inside the book" tiles 150 x 200, the two book rows with 140 px cards, row titles 17 px. **iPad:** cover 250 px (radius 18) beside the details, title 30 px, info 14 px; the blurb below at 17 px, full width; "Inside the book" tiles 160 x 214; the rows with 140 px cards. **Duo:** right pane: back button, cover 120 px (radius 14) beside the badges, title 22 px, info lines at 14 px, then the buttons; the blurb and the rows are not drawn in the pane and follow below the buttons as on the phone.
- The wide boards draw 4 "Inside the book" tiles and the phone draws 3: the slice keeps 3 (owner decision 9, "the first 3 page pictures").

**3 · Free preview** (`Preview`, `WinPreview`, `PadPreview`, `DuoPreview`)

- **Phone:** header: back button 44 px, the book's title 18 px/600, the chip "Free preview · 2 of 2" (30 px high, radius 15, `#FFF0C2`, `#6b4a00`, 13 px/600; the number is the current page). The picture fills the page (radius 18, `#F0E8D8`); over it a white card (`rgba(255,255,255,.95)`, radius 16, padding 10 and 14, 19 px text) with the words: the part already read in `#6f6884`, the sentence being read on `#FFE27A` (radius 8, a 4 px `#FFE27A` halo). Under it three round buttons 28 px apart: previous 64 px and next 64 px (`#ECE7FF`, icons `#5B57E8` 28 px), play 84 px coral with a 32 px white icon.
- **Windows:** picture (flex 3) and a white words panel (flex 2, radius 18, padding 24, 24 px text) side by side, controls below. **iPad:** as the phone with 24 px words. **Duo:** picture in the left pane; right pane: header, the white words panel (radius 18, padding 18, 21 px text), controls 56, 72, 56 px.

**4 · End of preview** (`PreviewEnd`, `WinPreviewEnd`, `PadPreviewEnd`, `DuoPreviewEnd`)

- **Phone:** the preview behind a scrim; a bottom sheet (as the filter sheet) with the cover 64 px (radius 10) beside "What happens next?" (21 px/600) and "That was the free part of <title>." (14 px, `#5a5470`); then "Buy the whole book · <price>" (coral, 56 px, 18 px), the Dino Plus button (same wording as the book page), the link "Back to the store" (15 px/600).
- **Windows:** a centred pop-up 440 px wide, radius 28, over the preview, the coral button 17 px. **iPad:** a centred pop-up 460 px wide. **Duo:** the picture in the left pane, the same choices as a pane on the right (padding 22 and 24).

**5 · Dino Plus page** (`Plans`, `WinPlans`, `PadPlans`, `DuoPlans`)

- **Phone, top to bottom:** back button 44 px; four covers 76 px wide (radius 10); the headline "Every book in the store, with Dino Plus" (26 px/600); three benefits with a green tick (20 px, `#2E7D32`, 15 px text): "Read and listen to every book", "New books as soon as they arrive", "Cancel any time"; the Yearly card (white, radius 18, 3 px `#5B57E8` border, padding 14 and 16; the badge "Best value" 24 px high, `#5B57E8`, white 12 px/700, on its top edge; "Yearly" 17 px/600, "Billed once a year" 13 px `#5a5470`, the store's yearly price at the right 17 px/600); the Monthly card (2 px `#e6dcc8` border; "Monthly", "Billed every month", the monthly price); "Continue" (coral, 56 px, 18 px); the links "Restore" and "Redeem a code" (13.5 px/600, 20 px apart).
- **Windows:** two columns: covers, headline and benefits on the left; the plans column 400 px wide on the right with Continue, Restore, Redeem a code (Continue 17 px). **iPad:** a page, not a pop-up: the same content in one centred column 500 px wide under the back button. **Duo:** left pane covers, headline, benefits; right pane (top padding 40) the two cards, Continue and the links.
- **Not drawn:** the renewal line, the Terms and Privacy links, a loading state and the failure state stay as the slice says (owner decision 9; Slice 647).

**6a · Member sheet** (`MemberSheet`; Windows and iPad as a centred pop-up and Duo as the right pane are not drawn)

- Phone bottom sheet as the filter sheet: a 52 px tile (radius 16, `#FFF0C2`) with a 28 px star `#E0A800`, beside "You're a Dino Plus member" (22 px/600) and "Every book in the store is included." (14 px `#5a5470`); a white card (radius 16, padding 4 and 16) with three rows at 15 px, the label `#5a5470` and the value 600: "Plan" / "Yearly", "Renews on" / the date, "Books included" / "All, and every new one"; the button "Manage in the App Store" (52 px, radius 26, `#ECE7FF`, `#3f3bc4`, 16 px/600); the link "Close" (15 px/600).

**New strings (both locales, then every language the app has)**

"Free books", "Read these for free", "HIGHLIGHTS", "Just arrived", "New this month", "Kids' favourites", "Read again and again by Dino kids", "Popular", "Bought most by parents", "BROWSE BY THEME", the six theme names, "All books", "Add filter", "Filter books", "Filters", "Clear all", "AGE", "Show N books" (N as a number), "N books · <filters>", "Not on my shelf", "On your shelf", "Listen to 2 pages free", "Buy · <price>", "Every book with Dino Plus", "Every book with Dino Plus · from <price>/month", "Get for free", "Included with your Dino Plus", "Included", "Inside the book", "From the same author", "If you like this one", "Ages A–B · N pages · M min", "Free preview · N of 2", "What happens next?", "That was the free part of <title>.", "Buy the whole book · <price>", "Back to the store", "Every book in the store, with Dino Plus", the three benefits, "Best value", "Yearly", "Billed once a year", "Monthly", "Billed every month", "Continue", "Restore", "Redeem a code", "You're a Dino Plus member", "Every book in the store is included.", "Plan", "Renews on", "Books included", "All, and every new one", "Manage in the App Store" (Google Play, Microsoft Store), "Close", "Dino Plus".

**Plan changed to match the mock (2026-12-14):**

- Free books row: it has the line "Read these for free" and a "See all" (`Main`, `WinMain`); "See all" opens All books with the Free filter set. The three highlight rows' lines are the exact words above (decision 2's "short subtitle").
- Book page order: the buttons come before the blurb (`Book`: cover and details, buttons, blurb, Inside the book, From the same author, If you like this one). Decision 8's "under the book info" is superseded (the mock supersedes this): the blurb sits under the buttons. C1 and C2 now say so.
- A book on the shelf shows the pill "On your shelf" in the All books grid (`AllBooksNone`). The book page's main button keeps "On the shelf" (not drawn).
- Member sheet: "Books included" reads "All, and every new one" (`MemberSheet`), not a number. B2 changed.
- Filters: the phone sheet and the iPad pop-up have "Show N books"; Windows and Duo have the always-open panel with no Show button and "Clear all" only while a filter is on (`WinAllBooks`, `WinAllBooksNone`, `DuoAllBooks`). D3 and F1 changed.
- iPad Dino Plus page is a page with a centred 500 px column, not a pop-up (`PadPlans`). Windows plans are two columns (`WinPlans`). Decision 17 and F2 changed. The end of preview is a bottom sheet on the phone, a centred pop-up of 440 px (Windows) and 460 px (iPad), and the right pane on Duo.
- Member badge, filter chips, theme tiles and the Included pill take the sizes and colours above.
- **Owner decision (2026-12-16): the mock wins.** The iPad boards and the Duo left pane draw the phone's bottom bar, so they build the bottom bar, not the rail of Slice 418 decision 5 (`docs/plan/slices/418-dino-one-shelf-with-a-lock.md` line 85). Windows keeps the left rail (its mock draws it).
- Not drawn, kept from the plan with their values: the loading, offline and empty states, the member sheet's trial, grace and payment lines, the Windows, iPad and Duo member sheets, the Duo book pane's blurb and rows, the book page's on-shelf, Try again, ring and waiting states.

## Proposed themes (to correct; the story writer checks each against the book's text in A2)

Read from the live list (minutes) and the titles; the five original stories were not read for this table.

| Book | Themes | 5 min or less |
|---|---|---|
| Ali Baba and the Forty Thieves | Fairy tales | |
| The Three Billy Goats Gruff | Fairy tales, Animals | |
| The Elves and the Shoemaker | Fairy tales, Bedtime | |
| Freddy and the Slipper | Funny | yes |
| The Gingerbread Man | Fairy tales, Funny | |
| Golbaghali Kitten | Animals, Bedtime | yes |
| Goldilocks and the Three Bears | Fairy tales, Funny | |
| Good Enough | Bedtime | yes |
| Happy Birthday Seagull | Animals, Funny | yes |
| Jack and the Beanstalk | Fairy tales | |
| The Lion and the Mouse | Animals, Bedtime | |
| The Little Red Hen | Animals, Funny | |
| Love from Seagull Island | Animals, Bedtime | |
| Little Red Riding Hood | Fairy tales | |
| The Three Little Pigs | Fairy tales, Animals | yes |
| The Tortoise and the Hare | Animals, Funny | |
| The Town Mouse and the Country Mouse | Animals | |
| The Ugly Duckling | Fairy tales, Animals | |
| X Marks the Treasure! | Funny | |

With this table every tile passes the 3-book minimum: Fairy tales 9, Animals 11, Funny 7, Bedtime 5, Short reads 5, Free 4. No filter from the canvas is dropped.

**Replaces:** the list-style Store. Each behaviour of the old one and where it goes:

- Subscription card in the list (title, line, yearly pill with "Save", monthly pill, terms, Terms and Privacy links): the Dino Plus page (part B).
- Card states active, trial, grace, payment problem with "Fix payment", "Manage subscription", ended: the member sheet (part B); ended shows the non-member store.
- Restore link on the Store's first line, and the result message after a Restore: "Restore" on the Dino Plus page, same result message.
- "Redeem a code" inside the nothing-found message: a permanent button on the Dino Plus page; the message keeps its own too.
- Age chips above the list: the Age group of the filters (part D).
- Author picker: dropped on purpose (owner, decision 6); "From the same author" on the book page.
- "Just arrived" group with the gold edge, cleared when the corner locks: the Just arrived row (part D), cleared the same way.
- Tagged books sorting first, at most 2 badges on a card: the highlight rows; the book page shows the badges; All books keeps the tagged-first order.
- The card pill's states (Get, Buy with price, Try again, progress ring, "On the shelf", waiting note): the book page's main button (part C). The card keeps only its price pill.
- Credits line on the card: the book page.
- Loading, offline and empty states of the Store: kept on the store home.
- One column, two from 800 dp, one on a fold-out's inner screen: replaced by the layouts of parts D and F.
- Faded Store tab that answers a tap with a hint while locked, and the grown-up re-check before each action: kept.
- `RequestPlans` (other screens asking the Store to show the plans): opens the Dino Plus page.

## Work

**A. Catalogue: blurb, themes and the first three page pictures**

**Touches, part A:** `worker/stories.ts`, `worker/stories-catalogue.test.mjs`, `worker/stories-contract.test.mjs`, `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `content/dino/*/book.json`, `content/dino/*/inside/` (new), `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tools/dino/upload-store-story.ps1`, `tools/dino/prepare-story-pictures.ps1`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.Core/StoreTheme.cs` (new), `tests/Dino/DinoReader.Tests/`
**Waits for:** none

- [x] **A1.** `book.json` and the built `meta.json` gain `blurbs` (language to one sentence) and `themes` (1 or 2 of Bedtime, Animals, Funny, Fairy tales). The builder refuses a store book with no English blurb, no theme, more than 2 themes or an unknown theme. The Worker passes both through `GET /api/stories`; `StoreItem` reads them (an older list without them reads as none). Tests: builder validation, Worker catalogue and contract tests, `StoreCatalogTests`.
- [x] **A2.** Fill all 19 books through the `dino-story-writer` agent: one blurb sentence per language the book has, and the themes, starting from the table above and corrected against each book's text. Write the final table here. The English and Farsi blurbs go to the owner as one list to read; no other language is an owner step.

  Done 2026-12-17: every `content/dino/*/book.json` has `themes` and a one-sentence `blurbs` entry in all 15 languages. The live list has 20 books, not 19: Destination Seagull Island (added 2026-12-15) is filled too. Corrected against the text: Good Enough is a football match between two friends (Funny, Animals, not Bedtime); Freddy is a fox (Animals added); Happy Birthday Seagull is warm rather than funny (Funny dropped); Town Mouse and Country Mouse ends with both mice going to sleep (Bedtime added).

  | Book | Themes | 5 min or less |
  |---|---|---|
  | Ali Baba and the Forty Thieves | Fairy tales | |
  | The Three Billy Goats Gruff | Fairy tales, Animals | |
  | Destination Seagull Island | Animals | |
  | The Elves and the Shoemaker | Fairy tales, Bedtime | |
  | Freddy and the Slipper | Funny, Animals | yes |
  | The Gingerbread Man | Fairy tales, Funny | |
  | Golbaghali Kitten | Animals, Bedtime | yes |
  | Goldilocks and the Three Bears | Fairy tales, Funny | |
  | Good Enough | Funny, Animals | yes |
  | Happy Birthday Seagull | Animals | yes |
  | Jack and the Beanstalk | Fairy tales | |
  | The Lion and the Mouse | Animals, Bedtime | |
  | The Little Red Hen | Animals, Funny | |
  | Love from Seagull Island | Animals, Bedtime | |
  | Little Red Riding Hood | Fairy tales | |
  | The Three Little Pigs | Fairy tales, Animals | yes |
  | The Tortoise and the Hare | Animals, Funny | |
  | The Town Mouse and the Country Mouse | Animals, Bedtime | |
  | The Ugly Duckling | Fairy tales, Animals | |
  | X Marks the Treasure! | Funny | |

  Tiles: Fairy tales 9, Animals 13, Funny 7, Bedtime 5, Short reads 5, Free 4; every tile has at least 3.
- [x] **A3.** The builder publishes small copies of each store book's first 3 page pictures beside the cover thumbnail, served without a purchase proof like the cover. The app works out their addresses from the book's id. Tests: the builder writes three files of the cover thumbnail's size class; the Worker serves them with no proof and still refuses the package.
- [x] **A4.** (Done, read live 2026-12-18: `GET https://dinoreader.sirous.uk/api/stories` returns 20 books, 20 with `blurbs`, 20 with `themes`; `/api/stories/<id>/inside-1..3` answer 200 for all 20 books; a paid book's `downloadUrl` answers 402 without a proof. The preview package check belongs to part E.) Build and upload the 20 books' new listing data through the normal book pipeline (a merged store-book bump uploads itself), then read the live list and confirm every book has a blurb, 1 or 2 themes and three inside pictures that load.

  Not run yet: A4 needs a merged build. The publish pipeline uploads a store book when its content hash changes, and per the builder report a blurb, theme or inside-picture change alone does not bump the version; only the same-version meta refresh path (`publish-store-books.mjs`, `runMetaRefresh`) uploads them. A4 is run after merge by reading the live list <https://dinoreader.sirous.uk/api/stories> (20 books, each with a blurb, 1 or 2 themes, and three inside pictures that answer 200 without a proof). The English and Farsi blurbs are in the `book.json` files for the owner to read at will; no owner step is needed.

*Part A, built 2026-12-17 (A1 to A3 ticked; A4 open until the post-merge read):* the Worker (`worker/stories.ts`) passes `blurbs`, `themes` and the inside pictures `inside-1..3` through, and the catalogue cache version is 4; `StoreTheme` and the `StoreItem` fields in `src/Dino/DinoReader.Core`; builder validation in `StoreValidation.cs` including the Starter books; the inside pictures script `tools/dino/prepare-story-pictures.ps1 -Inside` and the upload scripts (`upload-store-story.ps1`, `publish-store-books.mjs`); 20 books filled.

*Part A, changed while building:* the Town Mouse and Country Mouse Chinese title in `titles.json` is fixed (it held the Tortoise and Hare title; one string, bumps that book's version once, intended); 20 store books, not 19 (Destination Seagull Island); theme changes after reading the text: Good Enough, Freddy, Happy Birthday Seagull and Town Mouse and Country Mouse (the final table is under A2).

**B. Dino Plus page, member badge and member sheet**

**Touches, part B:** `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.App/StorePage.Plans.cs`, `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs`, `src/Dino/DinoReader.Core/SubscriptionCard.cs`, `src/Dino/DinoReader.App/Resources/Strings/`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`
**Waits for:** none

- [x] **B1.** The Dino Plus page (board 5): covers, the headline, 3 benefits, Yearly (Best value) and Monthly with the stores' own prices, Continue, Restore, Redeem a code, the renewal line and the Terms and Privacy links. It uses the existing plans and purchase code unchanged. A plan whose price has not loaded shows a loading state, then Slice 647's "Prices couldn't load" with Try again. `RequestPlans` opens this page; the subscription card's plan pills are replaced by one button that opens it, until part D removes the card.
- [x] **B2.** The member badge in the Store header and the member sheet (boards 6, 6a): Plan, Renews on (hidden without a date), Books included (the text "All, and every new one", not a number: `MemberSheet.dc.html`), the manage button named for the platform's store and opening the existing manage link, Close. Trial, grace and payment-problem lines and "Fix payment" show here.
- [x] **B3.** "Dino Plus" replaces "Every book, one subscription" in every string and every language the app has. `node tools/dino/check-public-name.mjs` still passes.
- [x] **B4.** Tests: the page's states (prices loading, loaded, failed; each plan chosen), the sheet's rows for monthly, yearly, trial, grace, payment problem and no date, on the Android, iOS and Windows purchase paths. One scripted flow opens the page and the sheet on Android and on iOS. *Built for Android only: the Android flow `.maestro/dino/dino-plus-page.yaml` opens the page and the sheet and PASSED on the S21; the iOS flow and the iOS compile were not run (no Mac), see below.*

*Built (part B):* the Dino Plus page, the member badge and member sheet, the "Dino Plus" strings in every language (`Resources/Strings/Features/DinoPlus.<lang>.resx`, `AppResources.DinoPlus.cs`), the `Store/` folder, the `SubscriptionCard` member rows, the tests `DinoPlusPageTests`, and the flows `dino-plus-page.yaml` (new) and `subscription.yaml` (updated).

*Changed while building (part B):* in `subscription.yaml` the `LapsedLockBadge` step now scrolls UP to the badge; "See plans in the Store" now opens the Dino Plus page, and the flow waits for `StorePlusPage` and goes Back.

*From review (part B):* `## Review` below lists `reviews/648b-high.md` and `reviews/648b-medium.md`; no important finding is left. The AsyncGuard failure found by the checks was fixed: the loading timer in `StorePage.DinoPlus.cs` now goes through `BackgroundWork.Run`.

#### Not yet verified (part B)

- [phone] The whole `subscription` flow needs about 11-12 minutes on the S21, over the 10-minute cap: it ran to the 3x tab-switch repeat after the "See plans" step with no failure; everything after it (child-shelf lock, trial/grace/expired, offline banner, big-shelf, main-stall) was not reached on this build.
- [cloud] iOS compile and the iOS flows (`dino-plus-page.yaml` on iOS, `subscription`) were not run (no Mac); the CI iOS run does them.

#### Small review findings (not fixed, part B)

- src/Dino/DinoReader.App/StorePage.xaml:422 The Plus page overlay and the member sheet have no Back handling of their own on Android (reviews/648b-high.md #5)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:167 `RefreshPlusPage` is longer than 30 lines (reviews/648b-high.md #6)
- src/Dino/DinoReader.App/StorePage.xaml.cs:540 The "plans shown" count now runs only from `RefreshPlusPage` while the page is open, which changes the funnel number (reviews/648b-high.md #7)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:146 A Restore or redeem holding the price read for the whole retry window shows "Prices couldn't load" (reviews/648b-medium.md #1)
- src/Dino/DinoReader.App/StorePage.Plans.cs:21 `ShowPlansIfRequested` can open the Plus page while the Store is off screen (reviews/648b-medium.md #2)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:117 `ClosePlusPage` does not reset the shown counters, so a close and reopen in one visit counts once (reviews/648b-medium.md #3)

**C. Book page**

**Touches, part C:** `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/StoreTagBadge.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.Core/BookPagePlan.cs` (new), `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.App/Testing/`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`, `tools/emulator/`, `tools/phone/`
**Waits for:** A, B

- [x] **C1.** The book page (boards 2, 6b), phone layout: cover, tag badges, title, "Ages 3–5 · 16 pages · 7 min", the languages line, the buttons (C2), then the blurb, "Inside the book" with the three pictures, "From the same author", "If you like this one" (sizes in *Design*). Pictures that take over 500 ms show a loading state. Tapping a card in the Store opens it; the card's pill no longer buys.
- [x] **C2.** The buttons, planned in a pure, unit-tested `BookPagePlan`: not subscribed and paid: "Buy · <price>" and the Dino Plus button ("Every book with Dino Plus · from <price>/month", or without the price when it has not loaded); subscribed: "Get for free" with "Included with your Dino Plus"; free: "Get"; on the shelf: "On the shelf" (a card in the grid shows the pill "On your shelf", `AllBooksNone.dc.html`). The main button carries today's Try again, progress ring and waiting states. ("Listen to 2 pages free" arrives with part E.)
- [x] **C3.** Tests: `BookPagePlan` for every combination of free or paid, member or not, on the shelf or not, price loaded or not; the two book rows' rules (same author, shared theme then age, no repeats, hidden when empty). One scripted flow on Android and on iOS: open a book, buy-button and Dino Plus button present, Dino Plus page opens and returns. *`BookPagePlanTests` green; `.maestro/dino/store-book-page.yaml` PASSED on the Android emulator and the iPhone simulator.*

*Built (part C):* the book page (`Store/StorePage.BookPage.cs`, `Store/BookPageText.cs`, `Store/InsidePicture.cs`, `Store/StoreRow.Pill.cs`), the pure `BookPagePlan` (`DinoReader.Core/BookPagePlan.cs`), the book-page strings in every language (`Resources/Strings/Features/BookPage.<lang>.resx`, `AppResources.BookPage.cs`), the inside-picture fetch in `StoreClient.cs`, the tests `BookPagePlanTests` and `PriceRetryEndTests`, and the flow `store-book-page.yaml` (new). Thirteen existing flows (`paid-books`, `store-get-gate`, `store-not-for-sale`, `store-payment-required`, `store-prices-retry`, `store-restore`, `store-server-errors`, `subscription`, `dino-redesign-store-settings` and the iOS twins `ios-store-payment-required`, `ios-store-prices-retry`, `ios-store-server-errors`, `ios-store-settings-restore`) now open the book page to buy, because a card in the list only opens it.

*Changed while building (part C):* `Purchases/PriceReadRetry.cs` is not in part C's Touches line: `PriceReadRetry.Trigger` now returns whether it started a schedule, and the new `PriceRetryTrigger.TriggerAndTell` tells the page once, so the "Checking prices..." strip shows at the start of a schedule begun by the app coming to the front or the network coming back (check2 finding 1). The list has one "Checking prices..." strip at its top; the book page has its own price-failed block with Try again. The Store list's footer note now wraps (its text ran past the screen edge). The Dino Plus button's label sits on two lines (the first pictures showed the text cut). `Testing/TestStore.cs`, `Testing/DinoTestCommands.FirstBooks.cs` and `tools/emulator/screenshot-frames.json` changed for the test hooks and frames.

*Device results (part C), Android emulator, upright, Debug build, 2026-12-19:* `store-book-page` PASS (75 s) and `subscription` PASS (348 s) on the final code. `store-prices-retry`, `store-get-gate`, `paid-books`, `store-payment-required`, `store-server-errors`, `store-not-for-sale` and `store-restore` PASS on the code before the last layout corrections. `dino-redesign-store-settings` FAILS at the LockChip held sideways; it fails the same on main without part C (Slice 690). Pictures: `D:/ReadTheStupidText-worktrees/reviews/s648c-shots4/` (outside the repo).

*Device results (part C), iPhone simulator, one fresh simulator per flow, 2026-12-19:* `store-book-page` PASS (run 50523112400), `ios-store-payment-required` PASS (50523135780), `ios-store-settings-restore` PASS (50523183694), `ios-store-server-errors` PASS (50523159650) and `ios-store-prices-retry` PASS (50523206455). The last two passed on a second attempt with the same code: on the first, the test tool did not see the Continue button that was on screen, and an "Open in Dino?" box stayed over the shelf. An earlier run of all five on one simulator (50516580753) failed on an empty shelf: the first real store read hides every book the live list sells, and `store-book-page` had marked the two free ones as sold; on iOS it now sells only Three Little Pigs. Each of these flows needs its own run.

*From review (part C):* see `## Review` below. All important findings are fixed.

#### Not yet verified (part C)

- [cloud] The Windows look of the book page (desktop VM) was not seen.
- [phone] A real store price on the book page and the Dino Plus button's "from <price>/month" (the emulator uses test prices).

#### Small review findings (not fixed, part C)

- src/Dino/DinoReader.App/StorePage.xaml:392 The book page's Back chevron is not mirrored for right-to-left languages (reviews/s648c-high.md #5)
- src/Dino/DinoReader.App/StoreClient.cs:509 Each failed "Inside the book" tile reports a fallback, the page has no retry, and the store-inside folder is never pruned (reviews/s648c-high.md #7)
- src/Dino/DinoReader.App/Store/BookPageText.cs:15 The page count is one "{0} pages" string: "1 pages" and no plural forms for Russian, Ukrainian, Polish, Arabic (reviews/s648c-high.md #8)
- .maestro/dino/dino-redesign-store-settings.yaml:62 The "a card shows its end" wait matches things that are not a card (same regex in ios-store-settings-restore.yaml:74) (reviews/s648c-check.md #1)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:163 The page message and the row strips have two sources, a millisecond window apart (reviews/s648c-high2.md #2)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:174 PriceNoticeNow runs PlanFor over every listed book on each redraw (reviews/s648c-high2.md #3)
- src/Dino/DinoReader.App/StorePage.xaml:502 The book page's price-failure block has no screen-reader grouping (reviews/s648c-high2.md #4)
- .maestro/dino/ios-store-prices-retry.yaml:117 The iOS twin asserts container ids that may not be in the iOS accessibility tree (reviews/s648c-high2.md #5)
- src/Dino/DinoReader.App/StorePage.xaml:250 The strip's Description repeats its Label's text and nothing announces the strip (reviews/s648c-check2.md #3)
- src/Dino/DinoReader.App/StorePage.xaml.cs:546 After leaving the Store and coming back, a stale strip or failure message can show for a short time (reviews/s648c-check2.md #4)
- .maestro/dino/store-prices-retry.yaml:72 The list's own Try again (StorePricesTryAgain) is no longer pressed by this flow (reviews/s648c-check2.md #5)
- .maestro/dino/subscription.yaml:214 The pre-purchase scroll matches the bare text '\$0\.99', which may not match on iOS (reviews/s648c-check3.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.cs:258 File.Create rewrites the cached cover on every list call; overlapping list calls could hit a sharing violation (reviews/s648c-check4.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.cs:255 The cached cover always uses the fixed TestCoverExtension (reviews/s648c-check4.md #3)
- .maestro/dino/store-book-page.yaml:7 The expected log line `paid=2` is false on iOS, where it is `paid=1`; the iOS marker check only warns (reviews/s648c-check6.md #1)
- .maestro/dino/store-book-page.yaml:110 The Buy match no longer pins the "·" between "Buy" and the price (reviews/s648c-check6.md #2)
- .maestro/dino/store-book-page.yaml:73 The shelf wait accepts either free book on both platforms (reviews/s648c-check6.md #3)

**D. Store home, All books and filters**

**Touches, part D:** `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs`, `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.Core/StoreHome.cs` (new), `src/Dino/DinoReader.Core/StoreFilter.cs`, `src/Dino/DinoReader.Core/StoreFilterSelection.cs`, `src/Dino/DinoReader.Core/StoreTag.cs`, `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.App/Testing/`, `src/Dino/DinoReader.App/ShelfHeader.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `tools/emulator/screenshot-frames.json`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`
**Waits for:** A, B, C (all merged)

*Claimed 2026-12-19, draft PR.* Settled before building (part D, planning session, not the owner):

- The mock draws no "Restore purchases" link and no footer note on the store home. Both stay, at the bottom of the home under the "All books" button: a parent who bought single books needs Restore on a new phone, and the stores require it. Its result messages and the 402 strip's link keep working.
- Everything the old list page did is kept on the home, or on All books where it is about the list: the loading state, the list error with Try again, the offline list, the empty state, the one "Checking prices..." strip, pull or refresh on return, the member badge, the scroll position when a book page closes, and the phone's Back (filter sheet, then book page, then All books, then home).
- All books opens over the home inside the Store tab, as the book page does (part C). A book opened from All books returns to All books with its filters and scroll position; from the home, to the home.
- The download event's "age filter set" and "author filter set" values (Slice 134) stay in the event: the first is true when an Age filter is on in All books, the second is always false now. New usage events belong to part E (E5).
- "Short reads" is a theme filter worked out from the minutes (5 or less); a book with no minutes is not a short read. The Free tile opens All books with the Price filter Free.
- A filter that no book in the list carries is not offered, except that a filter already on stays shown until it is removed. With no match the grid says so in one line and the chips stay.
- Phone layout only. A wide screen keeps working with the phone layout until part F; Windows must build and open.


- [x] **D1.** Store home (boards 1, 6), phone layout: the Free books row with every free book (with its line and "See all"), the HIGHLIGHTS label and the three rows with subtitle and "See all", BROWSE BY THEME tiles, the "All books" button. Cards show the price pill, the green "Free" pill, or for a member the gold "Included" pill. The subscription card, the age chips and the author picker are removed. Rows and tiles follow the hide rules in *Decisions*, worked out in a pure, unit-tested `StoreHome`. Loading, offline and empty states stay.
- [x] **D2.** All books (boards 1a, 1b): one grid of every book, the filter chips with ×, "Add filter", the count line. "See all" and a theme tile open it with that filter set.
- [x] **D3.** The filter sheet (board 1c): Highlights, Themes, Age, Price, "Clear all", "Show N books" with the live count (a sheet on the phone, a pop-up on iPad; Windows and Duo show it as an always-open panel without the button, "Clear all" only while a filter is on). A theme with fewer than 3 books is not offered.
- [x] **D4.** The new-books notification still lands on its books: they come first in the Just arrived row with the gold edge, and the row is cleared when the corner locks.
- [x] **D5.** Tests: `StoreHome` (free row, each highlight row, the 3-book minimum, hidden rows), the filter rules (inside a group, across groups, Not on my shelf, the count line's text), the member pills. One scripted flow on Android and on iOS: home, See all, add a filter, remove it, open a book.
  *Built (part D, run on the Android emulator and the iPhone simulator, see "Checked (part D)"):* the unit tests (`StoreHomeTests`, `StoreFilterTests`, `StoreFilterSelectionTests`, updated `StoreListChangeGuardTests`) and the new flow `store-home.yaml` with the helper `helpers/open-store-book.yaml` are written; `store-age-chips.yaml` and `store-age-chips-all-taps.yaml` are removed; `store-book-page.yaml` uses the helper. Moved to the new Store (follow-up): every flow that tapped a card, age chip, author row or the subscription card now reaches its book through the helper (it opens All books only when not already there, so it works from the home, with the default test list and for a book in no home row): `store-not-for-sale`, `store-get-gate`, `store-prices-retry`, `store-payment-required`, `store-server-errors`, `ios-store-payment-required`, `ios-store-prices-retry`, `ios-store-server-errors`, `paid-books`, `store-restore`, `after-onboarding-shelf-store`, `ios-store-settings-restore`, `store-tags`, `store-tags-unknown`, `dino-landscape-store`, `dino-landscape-store-tablet`, `dino-redesign-store-settings` (log marker now `[Redesign] store content=`), `dino-plus-page` (Plus opens from a paid book's Dino Plus button), `ios-subscription-flip`, `subscription`. Subscription-card facts are checked on the member sheet or Plus page; dropped on purpose: the ended-state card title and its "locked and hidden" line (the Books-tab banner already asserts the locked-book fact), the list's second `$0.99` Buy pill and "Included" tag (the book page asserts them), the `StoreSubscriptionTitle` scroll anchors, the `store-tag-*` badge ids (highlight rows `StoreSeeAllFavourites`/`StoreSeeAllPopular` replace them) and the tablet two-column check (part F).

*Built (part D):* the pure `StoreHome` and the new filter rules (`DinoReader.Core/StoreHome.cs`, `StoreFilter.cs`, `StoreFilterSelection.cs`; the age bands and the author picker are gone), the store home, All books and the filter sheet (`Store/StorePage.Home.cs`, `StorePage.AllBooks.cs`, `StorePage.Filter.cs`, `StoreCardView.cs`, `StoreHomeText.cs`), the strings in every language (`Resources/Strings/Features/StoreHome.<lang>.resx`, `AppResources.StoreHome.cs`), the just-arrived books leading the Just arrived row (`NewBooks/StorePage.JustArrived.cs`). Removed as unused: the strings `Store_AllAges`, `Store_AgeUpTo5`, `Store_Age6To9`, `Store_Author`, `Store_Anyone` and `Store_NoMatch` (property and key in all 18 resx files), and the old list's `shot-book-list` frame now points at board 1a. The Dino icon (34 dp, radius 10) shows before "Store" in the phone header (`ShelfHeader.cs`, outside part D's Touches, asked by the coordinator; the same title row, not a second title). RTL does not mirror rows or chevrons (Decision 100: layout never mirrors), a deviation from the mock's mirrored boards.

*Added after the first build (part D):*
- Under the phone's bottom bar the header row is hidden while All books, a book page or the Plus page is open; those pages have their own fixed Back row (chevron 9x15.4). Beside a rail only the content title row goes.
- Bold text: `Fredoka-SemiBold.ttf` (Android drew the variable Fredoka's Bold as regular). `DinoFonts.ApplyBold` / `ApplyBoldTree` and `UiBoldRules` (`DinoReader.Core`) choose the face, and the rule follows text changes. `ShelfHeader`'s title uses it, so the Books, Playlists and Settings titles changed too.
- Home spacing, wrapping chips, a bold book title, the Plus page left-aligned with a capped covers row and wrapping benefits, dividers in the member sheet.
- `AspectRatioView` counts a maximum width while measuring.
- The payment-problem title fix and the grace handling of the member sheet (commits c6816afd6 and de5130a9f).
- A page that laid itself out endlessly on All books was fixed; `LayoutPassTrace.NoteWhenSettled` (Debug) writes `[AllBooks] settled`, which a flow waits for.
- The `subscription` flow was split in two (`subscription`, `subscription-big-shelf`). `DinoTestCommands.BigShelf.cs` now lists its copies (Debug only).

#### Checked (part D)

- `DinoReader.Tests` 6822 passed, 0 failed, 1 skipped on de5130a9f; `Shared.Tests` 1886 passed and an iOS Debug build with 0 errors on an earlier part D build.
- Android emulator (Debug, de5130a9f) PASS: `dino-plus-page`, `store-book-page`, `store-restore`, `store-tags`, `store-home`, `paid-books`, `store-prices-retry`, `store-payment-required`, `store-server-errors`, `new-books-banner`, `store-not-for-sale` (with the flow edit of e8e169f73: it now scrolls up to the message, because the home keeps its scroll position), `after-onboarding-shelf-store`, `first-run-to-settings`, `dino-landscape-store`, `dino-landscape-store-tablet`. On 6b59e8b31 PASS: `subscription`, `subscription-big-shelf`. On older part D builds PASS: `store-tags-unknown`, `store-get-gate`.
- iPhone simulator on de5130a9f PASS: `dino-plus-page` (run 50561784080), `store-book-page` (50561792744), `store-home` (50563713741). On 6b59e8b31: `subscription-big-shelf` (50556606596). On older part D builds: `ios-store-prices-retry` (50545113409), `ios-store-payment-required` (50545126305), `ios-store-server-errors` (50545139259), `ios-store-settings-restore` (50547593756).

#### Known and accepted (part D)

- The member badge sits on its own line, so the content moves about 42 dp when it appears.
- "Every book with Dino Plus · from ..." wraps to two lines on Android.
- Rows and chevrons are not mirrored right to left (Decision 100).
- The "Listen to 2 pages free" button belongs to part E.

#### Not yet verified (part D)

- TalkBack hiding of the covered home (the home stays out of the accessibility tree under All books, the filter sheet and a book page).
- Windows only compiled (Debug), not opened; `tools/desktop-vm/checks/dino-keyboard.ps1` not run in the VM.
- The header's fit with the member badge in other languages; long text in uk, de, ru, fi and fa; Persian, Arabic and Turkish bold.
- The Best value badge's margin right to left; the look of the payment-problem sheet.
- The member sheet has no ScrollView and may clip Manage and Close on a short or sideways phone (candidate for part F).
- Status bar colour and top inset under the sub pages; Back keeps the home's scroll position; Back stays on top in a long All books list.
- The Plus page covers on a 360 dp phone.
- Not run: `dino-redesign-store-settings` (fails on main, Slice 690) and `ios-subscription-flip` (known failure on main, Slice 689). The iPhone part of `subscription.yaml` cannot run on the simulator.

#### Lifted 2026-12-20 (part D: rules in `src/Dino/DinoReader.App/CLAUDE.md` and `tools/CLAUDE.md`; findings in Slices 689 and 690)

- For `src/Dino/DinoReader.App/CLAUDE.md`: `Fredoka-SemiBold.ttf` is a static wght=600 instance made with fontTools from `Fredoka.ttf`; regenerate it if that changes. Bold Fredoka text goes through `DinoFonts.ApplyBold`, never only a Bold attribute. Never set a child's HeightRequest from SizeChanged inside a CollectionView cell: use `AspectRatioView`. A Grid's MaximumWidthRequest only clamps the result, star columns resolve from the unclamped width, and a Fill view with a finite maximum width is centred. HorizontalStackLayout and Auto columns give children unlimited width: use `Auto,*`. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For the test rules: after a device run read `[Layout] slow page=` in the log; a count that keeps climbing is an app bug even when the flow passes. On the iPhone simulator the real store list is read before the pretend store, so a flow leaves at least one book unsold.
- Finding for Slice 690: the endless layout while the phone is sideways also happens on the Books tab, before the Store is opened (`dino-landscape-store`, 2026-12-20: 1280 passes in 11.6 s), so the Store and Settings tabs are not the cause on their own; the two landscape store flows pass while it happens. main without part D (6e3510886) does the same on the Books tab: 1280 passes in 11.6 s before the Store is opened (same flow, 2026-12-20), so part D did not cause it.
- Slice 689: its work item 1 is done by part D (`DinoTestCommands.BigShelf.cs` now lists the copies, Debug only; `subscription-big-shelf` passed on Android on 6b59e8b31 and on the iPhone simulator, run 50556606596) and item 5 is done (`dino-plus-page.yaml` no longer mentions "Good Enough"; it passed on both platforms on de5130a9f). Items 2, 3, 4 and 6 are not touched by part D.
- Finding, not confirmed: ordinary Fredoka text looks thinner than the board on Android; the variable font probably draws at its light default.

**E. Free preview**

**Touches, part E:** `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (new), `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `worker/stories.ts`, `worker/stories-contract.test.mjs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.App/Resources/Strings/`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`
**Touches, part E, added by E1:** `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `tools/dino/DinoReader.BookBuilder/AudioPacks.cs`, `tools/dino/DinoReader.BookBuilder/Program.cs`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.github/workflows/dino-store.yml`, `worker/events/dino.ts`, `worker/events/lists.ts`, `worker/events.test.mjs`, `worker/events-ui.test.mjs`, `worker/CLAUDE.md`, `src/Dino/DinoReader.Core/BookPagePlan.cs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/StoryActions.cs`, `src/Dino/DinoReader.App/Reading/`, `src/Dino/DinoReader.App/Testing/`
**Touches, part E, app half:** `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.Core/` (new preview classes)
**Waits for:** A, C

- [x] **E1.** Before any code: read how a store book's pictures and ready-made voices reach the reading screen, and write here exactly which files the 2-page preview needs and its size for one book. Load `reader-schema-bump` and write here whether the preview changes how a book is read. (2026-12-20, see *E1 result*.)
- [x] **E2.** The builder makes a preview package per paid book (its first 2 pages: text, pictures, the ready-made voices for those pages). The Worker serves it without a purchase proof and still refuses the full package. Tests for both. (Server half, PR #2274, built 2026-12-20, merged as PR #2274, merge 6457a4c59; see *E2 and E5 server half built*.)
- [x] **E3.** "Listen to 2 pages free" on the book page of a paid book for a non-member (boards 2, 3): it downloads the preview (loading state with Cancel) and opens the normal reading screen with the "Free preview · N of <the file's page count>" chip (2, or 3 for two books). The preview is never added to the shelf and can be played again. (2026-12-20, app half, PR #2275; see *E3 to E6 app half built*.)
- [x] **E4.** After the last page of the file (page 2, or 3 for two books) the end sheet (board 4): "What happens next?", "Buy the whole book · <price>", the Dino Plus button with the decision-11 wording, "Back to the store". Buying from the sheet starts the normal purchase and download. (2026-12-20, app half, PR #2275; see *E3 to E6 app half built*.)
- [x] **E5.** The usage events listed in *Decisions*, for parts B to E, sent only by production builds; tests in the existing events suites. Split: **E5a** the Worker's closed event rules (done in the server half, PR #2274, `worker/events/dino.ts` and `worker/events/lists.ts`); **E5b** the app side (sending the events, production builds only, with tests) stays open for the app half. (E5b done 2026-12-20, app half, PR #2275; see *E3 to E6 app half built*.)
- [x] **E6.** Tests: the preview never reaches the shelf, the chip's count, the end sheet's choices, no preview button for members, free books or books on the shelf. One scripted flow on Android and on iOS: preview a paid book to the end sheet and go back to the store. (2026-12-20, app half, PR #2275; see *E3 to E6 app half built*.)

#### E1 result and build design (2026-12-20, planning session)

**Two pull requests, one after the other.** *Server half* (E2, plus the Worker's rules for E5's events): it goes live first. *App half* (E3, E4, the app side of E5, E6): built when the server half is merged.

**How a book reaches the reading screen today.** `story-v<n>.dino` holds the text, every translation and the pictures, and no sound. The ready-made voices are a separate zip per language (`audio-<lang>-v<n>.zip`: a manifest and the clips). A clip is found by its position among the spoken pieces of the whole book plus the hash of the piece's text, so the first 2 pages of a shortened book keep the same keys.

**Files of one preview:**

- `preview-v<story version>.dino`: the story cut to its first 2 pages (text, every translation, the cover and the 2 standard page pictures, no back cover).
- `preview-audio-<lang>-v<pack version>.zip`, one per language the book has a pack in: that pack's manifest cut to the title clip and the clips of pages 1 and 2, with the same `index`, hash and schema fields as the full pack. No ending clip.
- Size, measured on the files of `ali-cogia`: pictures 0.43 MB, cover about 0.2 MB, sound about 0.32 MB a language. A child's phone downloads the package and one language: about 1 MB. (All 18 languages in one file would be about 6 MB, so the languages stay separate.)

**Reader schema: no bump.** The preview is built from the same pieces, positions and hashes, and no file of the `READER_SET` is edited. If the build does need one of those files, follow the `reader-schema-bump` skill.

**Server half, rules:**

1. The builder cuts the story after it is built whole. Nothing of page 3 or later may be in the file, in any language: text, translations, speak tables and the "how to read" tables included. The cast keeps only speakers of pages 1 and 2 (the narrator stays).
2. The builder proves the cut per language: the spoken pieces of the shortened story equal the first pieces of the whole story (position and text hash). A difference fails that book's preview with a named error, and never holds back the book itself.
   **When 2 pages cannot be cut, the preview has 3.** In two live books (Destination Seagull Island, Love from Seagull Island) page 3 opens with "<name> said:". The sentence splitter reads that as belonging to the quote that ends page 2, so in the whole book that quote is one clip, and in a 2-page cut it is two pieces with no clip and no translation. Changing the splitter would raise the reader schema for every book. So the builder takes the smallest page count from 2 to 3 that passes the proof in every language; neither passes: that book has no preview and a named error. The app shows the page count of the file it opened ("1 of 3").
3. Nothing about the preview goes into `meta.json`. The Worker offers it from the files in the folder: `previewUrl` in the list when `preview-v<listed version>.dino` is there and the book is paid, and `previewAudio` (language to `{version, url}`) for each `preview-audio-<lang>-v<listed pack version>.zip` that is there. Raise `SHARED_SCHEMA_VERSION`.
4. Routes `/api/stories/<id>/preview?v=<n>` and `/api/stories/<id>/preview-audio/<lang>?v=<n>` answer 200 with no proof; `download`, `audio` and `listen` of a paid book still answer 402. A free book has no preview (404). Same cache headers as the inside pictures.
5. `dino-store.yml` builds and uploads the previews the live list lacks (the way `--audio-behind` works), fetching only the clips those previews need. They go up after every book upload and `meta.json`, so a failure there never holds back a book; the job then fails at the end and names the preview. A book is planned only when the version this run built (`artifacts/store/<id>/meta.json`, never `book.json`, whose number is lower for most books) is the listed one; any other is named in the log. The 6 rotate with the run number, so a book that always fails cannot block the others, and one bad language skips only that language. At most 6 books' previews per run, so the job stays inside its 60 minutes; the daily run or a hand start does the rest. A new or re-versioned book gets its preview in the same run.
6. The pull request also adds the Worker's event rules for: `book_page_opened`, `preview_started`, `preview_finished`, `preview_end_choice` (buy, dino_plus, back), `dino_plus_opened` (where from: book_page, preview_end, member_badge, and any other place the app opens it from), `filter_applied` (the closed filter ids). Closed lists only, production rows only, as every Dino event. Names follow the existing naming of the file.

**App half, rules:**

1. The preview leaves no trace: its own story library and its own sound-pack store in the cache folder, never the shelf's. No catalogue mark, no "reading" notes, no book-opened or book-finished count (the demo read's route, `MarkDemoRead`, is the model), no missing-sound repair.
2. Language: the language the reading screen would open the book in. No preview sound in that language: it reads the way a shelf book without sound does (silent beats; the app has no phone voices since Slice 278). *(Wording superseded by Slice 693 part B: the language is the child's remembered pick when the preview has that language's sound, else the app's language, `PreviewCache.ReadingLanguage`; docs/plan/slices/693-dino-preview-for-everyone.md.)*
3. A preview of the same version that is already in the cache opens with no download. The cache holds one preview; a new one replaces it.
4. The preview always starts at page 1 with the title, and never says the ending line.
5. The end sheet opens when the last page of the file has been read out (page 2, or page 3 for the two books whose cut has 3), or when the child taps next on that page. Closing it (scrim, Android back) stays on that page, where play starts the preview again. The chip counts against the file's own page count ("1 of 2", or "1 of 3"); the app never assumes 2.
6. "Buy the whole book" closes the preview and starts the book page's normal main button there, so the price, the ring, Cancel and every error are the ones that exist. The Dino Plus button opens the Dino Plus page; closing that returns to the book page. "Back to the store" closes the preview and the book page and shows the store as it was left.
7. The button shows only when `BookPagePlan` shows the Dino Plus button's case (paid, not a member, not on the shelf) and the list has a `previewUrl`; hidden with no network and nothing in the cache. A failed download says so on the book page with Try again.
8. The reading screen is the normal one ("opens the normal reading screen", decision 13): the header gets the chip in place of what does not fit, and everything that changes the shelf or the book (record, playlist, details, delete, share) is hidden in a preview.

**App half, where the code is (read 2026-12-20, line numbers drift):**

- Clip match: `PremadeAudio.ClipAt(index, text)`. Title and ending line: `StoryVoicing.WithTitleAndEnding` (`StoryVoicing.cs:211`), mid-book start `:252-265`, pack lookup by `story.SourceId` `:175-215`. The preview keeps the title and drops the ending.
- The package reader checks `SourceId == itemId` (`StoreClient.cs:842`); the preview file carries the real book's id, so only the separate library and pack store keep it apart from the shelf's copy.
- Opening: `StoryActions.ReadAsync` (`StoryActions.cs:28`) to `ReadingPage` (constructor `:67`, `MarkDemoRead` `:101`, `TryResolveFile` `:436`, `593`, `610`, `642`, `_session.Finished` through `OnSessionStateChanged` `:869`, `UpdateAsync` `:965`). `ReadingPage` uses the one shared `_library`; the preview needs its own without changing it for the shelf.
- What must not run for a preview: `ReadingCounts`, `RepairMissingSound` (`Reading/SoundPackStatus.cs:125`), the lock-screen card, the playlist row, `StarterStories.RecordStoreInstallAsync` (end of `ImportPackageAsync`, `StoreClient.cs:842`), the rating reminder, the "continue reading" place.
- Download: `StoreClient.DownloadAsync` `:524`, `FetchPackageFileAsync` `:794`, `InstallPackAsync` `:956`; pack store `AudioPackStore.InstallAsync` `:680`, constructor `:374`, sweeps `:829`.
- Book page: `BookPagePlan.Choose` (`DinoPlusButton = !Free && !Member && Purchasable(main)`), `Store/StorePage.BookPage.cs` (`BookInputOf` `:149`, `RefreshBookPage` `:175`, `BookMainTappedAsync` `:47`); list parser `Core/StoreCatalog.cs` (`HasQuick` is the pattern for an optional field).
- Events: `UsageEventName` (`Core/UsageEvent.cs`), `UsageCounter.Record*` (model `RecordStoreDownload` `:481`), the filter ids in `UsageDetail.StoreFilters` (`:226`); the closed lists the server accepts are in `worker/events/dino.ts` and `worker/events/lists.ts`, and a name or value outside them drops the row.

#### E2 and E5 server half built (2026-12-20, PR #2274, merged, merge 6457a4c59; E3, E4, E5b and E6 are in the app half below)

*Changed while building:*

- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (new) with the commands `preview-needs` and `build-preview`; `--preview-behind` and `--previews` in `.github/scripts/publish-store-books.mjs`; the preview steps in `dino-store.yml` after every book upload; `previewUrl`, `previewAudio`, the two routes and list schema 5 in `worker/stories.ts`; the closed event rules in `worker/events/dino.ts` and `worker/events/lists.ts`.
- A preview is planned by the version the run built (`artifacts/store/<id>/meta.json`), never `book.json`: the live version numbers are higher than `book.json`'s for 14 of the 19 paid books.
- The cut has 2 pages, or 3 when 2 fails the proof (rule 2 above). Read on the live list on 2026-12-20: 19 paid books, all pass the cut check in every language; 17 at 2 pages, 2 at 3 pages (`destination-seagull-island`, `love-from-seagull-island`).
- Sizes measured: `ali-cogia` package 0.65 MB, sound fa 352 KB, de 356 KB; `good-enough` 0.79 MB, en 189 KB, fa 196 KB; `tortoise-and-hare` 0.66 MB, en 348 KB, fa 375 KB.
- App half rules (wording only): the last page of the file is page 2, or 3 for two books; the app never assumes 2 (rule 5 above, E3 and E4). The Decisions line about the chip ("1 of 2", "2 of 2") was left as written.

*Checked:* `DinoReader.Tests` 6836 passed, 1 skipped (needs `DINO_LIVE_FA_MANIFEST`); `Shared.Tests` 1886; worker 949; `.github/scripts` 772; typecheck, actionlint and `check-reader-schema` green. An earlier run's 22 failures were missing book pictures in the worktree. No device run: the app does not change in this pull request.

#### E3 to E6 app half built (2026-12-20, PR #2275)

*What exists, and where:*

- Core: `FreePreview.cs` (the preview's choices and rules), `BookPagePlan.cs` (the preview button case), `StoreCatalog.cs` (reads `previewUrl` and `previewAudio`), `UsageEvent.cs` (the new event names).
- App: `Store/PreviewStore.cs` (own story library and sound-pack store in the cache folder, one preview kept), `Store/StorePage.Preview.cs` (the button, download with Cancel, the preview page), `Reading/ReadingPage.Preview.cs` (chip, hidden shelf actions, end of file), `Reading/PreviewEndSheet.cs` (board 4), `Registration/PreviewRegistration.cs`, and 18 `Resources/Strings/Features/Preview*.resx`.
- Tests: `FreePreviewTests.cs`, `PreviewShelfGuardTests.cs`, `StoreUsageTests.cs`. Flow: `.maestro/dino/store-preview.yaml` (paid book, preview, end sheet, back to the store), with a test store in `Testing/TestStore.cs`.

*Decisions made while building:*

- The button always says "Listen to 2 pages free", also for the two books with a 3-page file (the chip shows the file's own count).
- `preview_finished` is sent when the end sheet opens, so it counts each opening.
- The preview is read in the app's language with no fallback. A piece with no clip is a silent beat with the "no sound" pill.
- The gallery keeps the store open while the preview page is on top (`PreviewOnTop`).
- The preview button hides when the phone is offline.
- Files touched outside the *Touches* lines: `StorePage.xaml`, `StorePage.Plans.cs`, `GalleryPage.xaml.cs`, `Reading/ScanLayout.cs`, `Reading/SoundPackStatus.cs`, `Registration/PreviewRegistration.cs`, `Core/FreePreview.cs`. `StoryVoicing.cs` and `AudioPackStore.cs` were not needed.

#### Checked (part E, app half)

- Android emulator: the `store-preview` flow passed twice (106.8 s, then 109.5 s after the end sheet fix), with no `[Fallback]` or crash line. Pictures compared with boards 2, 3 and 4: the book page, the preview page, the end sheet in portrait, in landscape and at font scale 1.5, and text mode.
- The device pictures found one fault, fixed: the end sheet filled the whole page in portrait (its ScrollView had Fill alignment).
- iOS simulator: the same flow passed before the end sheet fix (run 50581451608). With the fix it passed again (run 50583491412, 206 s).

#### Not yet verified (part E, server half)

- [chrome] The remaining 13 books' previews: the job adds 6 per run, daily at 03:30 UTC and when this half merges. Read live 2026-12-20: the list has `previewUrl` and 18 `previewAudio` languages for 6 paid books (run 50574487309 of `dino-store.yml`), and a paid book's `download`, `audio` and `listen` still answer 402 (preview 200).

#### Fixed after the merge (part E, server half, 2026-12-20)

- Run 50586006446 of `dino-store.yml` (the app half's merge) put 6 more books' previews live with no voices: the list of 2992 clips went to the shared step as one value, over the 128 KB Linux allows, so the step did not start ("Argument list too long"). The list now goes as a file (`include-file` of `.github/actions/dino-content`). The preview plan still lists those 6 books (their languages have no preview sound), so they get their voices within the next few runs (6 books a run; 13 of 19 paid books wait: these 6, and 7 with no preview yet).

*Voice fix PR #2277 (merge 286a31300), recorded 2026-12-20:* the preview voices step passed more than Linux's 128 KB limit for one environment value; it is now read from a file. Publish run 50588394077: success. Live list then: 18 of 23 books have a preview, 12 with voices in 18 languages. Still silent: Love from Seagull Island, Tortoise and Hare, Little Red Riding Hood, Elves and Shoemaker, Little Red Hen, Town Mouse and Country Mouse. At most 6 per run; the nightly runs at 03:30 UTC on 21 and 22 December are expected to finish them (*Watch* line).

#### Not yet verified (part E, app half)

- [phone] A preview of a live store book with its real voices on Android and iOS (the test store's previews have no sound packs, so every run so far was silent).
- [session] The preview on Windows (part F checks the Windows boards).

#### Small review findings (not fixed, part E)

- `.github/scripts/publish-store-books.mjs:1490` a planned book with no valid id is dropped without being named (reviews/s648e1-high.md #2).
- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs:180` clip names from a manifest are not checked as plain file names (reviews/s648e1-high.md #3).
- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs:163` `entry["hash"]` is a bare key and `CutManifest` is 35 lines (reviews/s648e1-high.md #6).
- `.github/scripts/publish-store-books.mjs:665` and `tools/dino/DinoReader.BookBuilder/AudioPacks.cs:32` a missing space after `=` (reviews/s648e1-high.md #7).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:144` `preview_finished` is counted each time the end sheet opens, `preview_started` once per opened preview (reviews/s648e2-high.md #8).
- `src/Dino/DinoReader.App/Store/StorePage.Preview.cs:20` `_previewFailed` is written and never read (reviews/s648e2-high.md #11).
- `tests/Dino/DinoReader.Tests/PreviewShelfGuardTests.cs:36` the "never reaches the shelf" test reads source text, not behaviour (reviews/s648e2-high.md #12).
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:187` the "preview did not load" strip stays when the plan stops offering the preview (reviews/s648e2-high-2.md #3).
- `src/Dino/DinoReader.App/Store/StorePage.Preview.cs:115` the end sheet's price and Plus words are fixed when the preview page is built (reviews/s648e2-high-2.md #4).
- `src/Dino/DinoReader.App/Resources/Strings/Features/Preview.resx:7` the button says "2 pages" while two books have a 3-page preview (reviews/s648e2-high-2.md #6).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:210` when the grown-up mode ended during the preview, Buy and Dino Plus close it, count the choice and do nothing more; no purchase is possible (reviews/s648e2-medium.md #2).
- `tests/Dino/DinoReader.Tests/FreePreviewTests.cs:282` the "cover with no sentence" row never reaches the fallback it names (reviews/s648e2-medium2.md #1).
- `.maestro/dino/store-preview.yaml:129` the scrim tap at 25% would land on the sheet with very large text (reviews/s648e2-medium3.md #1).
- `.maestro/dino/store-preview.yaml:141` the same assert twice (reviews/s648e2-medium3.md #2).
- `.github/scripts/ship-targets.test.mjs:933` the new include-file test only matches source text and never runs the bash loop's branches (reviews/s648fix-medium.md #2).
- `.github/actions/dino-content/action.yml:14` when both `include` and `include-file` are given the patterns are merged silently; the `include-file` description does not say it adds to `include` (reviews/s648fix-medium.md #3).
- At font scale 1.5 the chip is cut after "2 of" (device pictures 2026-12-20).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:148` text mode: a last screen swiped to that starts with the end of page 1 shows "1 of 2", and next there goes back to the sentence being read (reviews/s648e2-medium2.md #3).

#### Lifted 2026-12-20 (part E: rules in `.github/CLAUDE.md`, `tools/CLAUDE.md` and `src/Dino/DinoReader.App/CLAUDE.md`)

- For `.github/CLAUDE.md`: the preview steps of `dino-store.yml` run last, after every book upload and `meta.json`, and never hold back a book; a preview is planned by the built `meta.json` version, never `book.json`. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `tools/CLAUDE.md`: the preview cut has 2 pages, or 3 when 2 fails the proof in any language; the app shows the file's own page count. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `src/Dino/DinoReader.App/CLAUDE.md`: a ScrollView inside a bottom-aligned card needs `VerticalOptions = Start`, else the card fills the page (`Reading/PreviewEndSheet.cs`). (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `src/Dino/DinoReader.App/CLAUDE.md`: a page pushed over the store must go through the gallery's `PreviewOnTop` (`GalleryPage.xaml.cs` `SyncTabViews`), else the store tab's Disappearing closes its book page and filters. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `src/Dino/DinoReader.App/CLAUDE.md`: a free preview leaves no trace: its own library and sound-pack store in the cache (`Store/PreviewStore.cs`), no shelf entry, reading note, open or finish count. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)

**F. Wide layouts: Windows, tablets and fold-out phones**

**Built in three pull requests, one after another (2026-12-20, owner: "do 1 part at a time, not all together"), each with its own tests: F2 tablets first (it also makes the shared layout class), then F1 Windows, then F3 fold-out phones. The tests of F4 are split over the three.**

**Touches, part F:** `src/Dino/DinoReader.App/Store/` (new), `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs`, `src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs`, `src/Dino/DinoReader.App/CornerTabs.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Testing/`, `src/Dino/DinoReader.Core/CornerLayout.cs`, `src/Dino/DinoReader.Core/ShelfTitleRules.cs`, `src/Dino/DinoReader.Core/FoldLayout.cs`, `src/Dino/DinoReader.Core/SettingsLayout.cs`, `src/Dino/DinoReader.Core/StoreLayout.cs` (new), `tests/Dino/DinoReader.Tests/`, `.maestro/dino/`, `.github/workflows/dinoreader-ios-sim.yml`, `tools/desktop-vm/checks/`
**Waits for:** D, E (both merged)

#### Settled before the build (part F, planning decisions 2026-12-20; the boards and the owner decisions in *Design* win)

1. One pure class, `StoreLayout` in `DinoReader.Core`, turns width, height, platform and fold state into one store shape (`Phone`, `Tablet`, `Windows`, `TwoPane`) and that shape's numbers (side padding, card width, page title and row title sizes, theme columns, All books columns and gaps, cover sizes, pop-up widths). The views read it and hold no width numbers of their own. The phone shape keeps every number it has today.
2. `Tablet` starts where the rail starts today (600 wide, not a phone held sideways, not an unfolded fold-out phone), iPad and Android alike, upright and sideways. All books has 4 columns at 834; more room adds a column only when a cover would grow past 1.5 times the board's.
3. The tablet menu is the phone's bottom bar on every tab (Books, Playlists, Store, Settings), upright and sideways, so the menu never jumps from the side to the bottom when the store opens. The shelf, Playlists and Settings keep their tablet book sizes and take the width the rail frees. A phone held sideways keeps its rail (not drawn); Windows keeps its rail (drawn).
4. The filter (520), the end of preview (460) and the member sheet (520) are centred pop-ups with all corners round on a tablet, with the same content, scrim tap and Back as the phone's bottom sheets. Each scrolls when its content is taller than the window (this also gives the member sheet the ScrollView it lacks). One shared helper places all three.
5. Tablet book page: cover 250 (radius 18) beside title 30 and info 14, blurb 17 at full width, the 3 "Inside the book" tiles at 160x214, rows of 140 cards. Dino Plus page: one centred 500 column. Preview: the phone's, with 24 px words.
6. Until their own pull request, Windows and the unfolded fold-out phones look as they do today.

- [x] **F1.** Windows (the Win boards): the store beside the left rail, All books with the filters as an always-open right panel and no sheet, the book page with the cover beside the details, the preview with picture and words side by side, the end of preview a centred 440 px pop-up, the plans in two columns.
- [x] **F2.** iPad and Android tablets (the Pad boards): rows of about 5 covers, All books in 4 columns, themes in 3 columns; the filter (520 px) and end-of-preview (460 px) sheets and the member sheet as centred pop-ups; the Dino Plus page as a page with one centred 500 px column. The menu follows the mock: the bottom bar on the iPad boards and the Duo left pane (owner decision 2026-12-16, see *Design*), not the rail of Slice 418.
- [x] **F3.** iPhone Duo, Galaxy Z Fold8 and Fold8 Ultra unfolded (the Duo boards): two panes for each screen as in decision 17; folding returns to the phone layout and keeps the open book and the chosen filters.
- [x] **F4.** Tests: the layout choice per width and per fold state in the pure layout classes; the Windows scripted check of each screen in the desktop VM; one tablet flow (`.maestro/dino/store-tablet.yaml`: home, All books, filter pop-up, book page, preview with its end pop-up, Dino Plus page) on the Android tablet emulator and on the iPad simulator; the fold layouts on the emulator's fold-out profile and the iOS simulator's widest phone size with the Duo override. (Piece 1 did the tablet part of this: `StoreLayoutTests`, `PreviewTabletWordsTests` and `store-tablet.yaml`; the Windows check, the fold layouts and the iPad simulator result are open.) Piece 2 did the Windows check (`tools/desktop-vm/checks/dino-store.ps1`, run in the desktop VM, see *Checked (part F, piece 2)*); the fold tests are left. Piece 3 did the fold tests (`StorePaneRulesTests`, `FoldLayoutTests`, `StoreLayoutTests`, `store-fold.yaml` on the Fold8 and Fold8 Ultra emulators and on the iPad Pro 13-inch simulator, see *Checked (part F, piece 3)*).

#### Settled before the build (part F, piece 2 of 3: Windows, planning decisions 2026-12-20; the Win boards and the owner decisions in *Design* win)

W1. `StoreLayout` gets real numbers for the `Windows` shape; the views still hold no width numbers of their own. Phone, tablet and fold-out numbers do not change.
W2. The grown-up corner's rail on Windows is the boards' (newer than WL1/WL2): 210 wide, white, a 1 px `#ece4d4` line at its right, padding 16 and 12, the Dino icon 36 and "Dino" 18 px, rows 48 high with radius 14, 16 px words and 22 px icons, 4 apart, the lock row 52 high at the foot with a 28 px icon. It is the same rail on Books, Playlists, Store and Settings, so the menu never changes width between tabs. The boards draw no "Ctrl+1" words: the shortcuts keep working and each shows in that row's tooltip. The kids' shelf keeps its own rail.
W3. Every Win board draws the rail, the book page, the preview, its end pop-up and the Dino Plus page included (Store selected). So the preview on Windows shows the rail too: a tab pressed there closes the preview and opens that tab, the lock row locks as it does from the store. An ordinary book being read never shows it. The scrim of the end of preview covers the window, rail included.
W4. Home: "Store" 28 px with no icon beside it, side padding 36, covers 150 wide and 14 apart, row titles 20 px, themes in 3 columns.
W5. All books: back button and title 24 px, the applied chips, the count line and the grid on the left; on the right the 345 px panel (the board's 300 px of content plus padding 22 each side and the 1 px `#ece4d4` line at its left, content-box as the board draws it; white, groups 18 apart), always open, no "Add filter", no "Show N books", no scrim. A chip pressed in it changes the list, the chips row and the count at once and keeps the keyboard focus on that chip. It scrolls when the window is shorter than it. 5 columns at 1280; a column goes when a cover would be narrower than 105 and one is added when a cover would grow past 1.5 times the board's.
W6. A Windows window too narrow for rail, panel and 2 covers of 105 (content column under 643: the 345 panel, the two sides of 36 and two covers of 105 with their gap of 16) keeps today's chips row with "Add filter" and the filter pop-up; crossing that width by resizing keeps the chosen filters and closes an open pop-up.
W7. Book page: cover 250 (radius 18) beside badges, title 32, info 14, blurb 16 and the buttons in one column at most 420 wide (the details column at most 520), 36 between cover and details; the 3 tiles 150x200; rows of 140 cards under 17 px titles. In a content column under 600 the cover is 180 so the buttons keep their words on one line or wrap whole.
W8. Preview: picture 3 parts and words panel 2 parts side by side, 20 apart, sides 24; the panel white, radius 18, padding 24, 24 px words that scroll with the sentence being read; the three controls below both, 28 apart (64, 84, 64). A window under 600 of content keeps the phone's preview.
W9. End of preview: centred pop-up 440 wide, radius 28, buttons as the board. Filter pop-up (W6) 520 and member sheet 520 as centred pop-ups, as on a tablet; Esc closes each, as Back does.
W10. Dino Plus page: sides 56, covers, headline and benefits on the left, the 400 px plans column on the right, 48 between, "Continue" 17 px; in a content column under 760 it is the tablet's one centred 500 column.
W11. Every new control is reachable by keyboard (Tab, Enter, Space) and has an `AutomationId`.
W12. Tests: the Windows numbers and each width limit above in `StoreLayoutTests` (1280, 1024, the narrow limits), the rail in the corner layout tests, and a new `tools/desktop-vm/checks/dino-store.ps1` that passes the real gate and checks and photographs home, All books with no filter and with two, the book page, the preview, its end pop-up and the Dino Plus page.

#### Settled before the build (part F, piece 3 of 3: fold-out phones, planning decisions 2026-12-20; the Duo boards and the owner decisions in *Design* win)

D1. `StoreLayout` gets real numbers for the `TwoPane` shape; phone, tablet and Windows numbers do not change. The shape is chosen on the inner screen of an iPhone Duo, Galaxy Z Fold8 or Fold8 Ultra in a window at least 760 wide (two panes of 380). An inner screen turned so that it is narrower than that (613 or 643 wide) takes the `Tablet` shape; a half-width split window under 600 takes the phone's, as `FoldLayout.EffectiveScreen` says today.
D2. The two panes are the two sides of the fold (`FoldLayout.PagesOf`), or two equal halves when no fold position is known, with a 1 px `#2b2540` line between. Each pane scrolls on its own. Nothing is drawn across the fold except a scrim.
D3. Store home (`DuoMain`): left the home (title 24, side padding 18, covers 112 wide and 14 apart, row titles 20, themes in 2 columns, the bottom bar under the left pane only); right the book page (back button, cover 120 radius 14 beside badges, title 22 and info 14, 16 between; buttons in one column at sides 18; blurb and rows below). Before any book is tapped the right pane shows the first book of the home's first row, without a back button. A tapped book opens in the right pane and the home keeps its scroll place; back there returns to the book before it, and after the last one to the first book.
D4. The menu in the grown-up corner on an unfolded fold-out phone is the bottom bar on every tab, as on a tablet (decision 3 above), so it never jumps from the side to the bottom: under the left pane in the Store, across the full width on Books, Playlists and Settings, which take the width the rail frees. The kids' shelf keeps its rail. In the Store the bar is drawn on the home only (the boards draw none on All books, the preview and Dino Plus).
D5. All books (`DuoAllBooks`): left the back button and title 24, the applied chips, the count line and 3 columns (gaps 14 down and 12 across, sides 18); right the filters, always open ("Filters" 20, "Clear all" only while one is on, sides 20, top 18, groups 16 apart), applied at once, no "Add filter", no "Show N books". A book tapped there opens its page in the right pane in place of the filters; its back button brings the filters back with the same choices.
D6. Free preview (`DuoPreview`): the picture fills the left pane; right the header (title 18, "Free preview" chip), the white words panel (radius 18, padding 18, sides 16, words 21 px, line height 1.55, scrolling with the sentence being read) and the controls 56, 72, 56 with 28 between.
D7. End of preview (`DuoPreviewEnd`): the picture stays in the left pane, darkened; the choices replace the right pane's content (padding 22 and 24, centred in height, cover 64, title 21), no pop-up and no sheet. Back does what it does on the phone's sheet.
D8. Dino Plus page (`DuoPlans`): left the back button, covers 76 wide, headline 26 and benefits 15 (sides 24); right, from 40 below the top, the two plan cards, Continue and the two links. The member sheet, not drawn, is the right pane with the same content and a close button (6a in *Design*).
D9. Folding and unfolding keep the place: the open screen, the open book, the chosen filters, the preview's page and whether it is playing, the end choices, the chosen plan. Folding with a tapped book open shows that book's page as on the phone; with only the first book shown (nobody tapped it) it shows the home. Unfolding with a book page open shows home (or All books, when it was opened from there) on the left and that book on the right. Folding while All books is open shows the phone's chips row with the same filters; an open filter sheet closes on unfolding and its choices stay.
D10. Android and iOS alike, through `FoldLayout`'s device and the debug hook `fold-state`.
D11. Tests: `StoreLayoutTests` for the shape per fold state and width and every number; a pure test class for what D9 keeps; a flow `.maestro/dino/store-fold.yaml` (home, book in the right pane, All books with two filters, preview, end choices, Dino Plus, fold and unfold with a book open and with filters on) on the Fold8 and Fold8 Ultra emulators, and the same screens on the iOS simulator with the Duo override. `.maestro/dino/store-preview.yaml` taps Pause before it waits for the end of the preview on a device with no voice, as `store-tablet.yaml` does.

#### F2 tablets built (part F, piece 1 of 3, PR #2278, f9b4e9cb3, 2026-12-20)

*Built:*

- `StoreLayout` (`DinoReader.Core/StoreLayout.cs`) gives the shape (Phone, Tablet, Windows, TwoPane) and every size. Windows and TwoPane carry phone numbers until pieces 2 and 3.
- Tablet store: side padding 28, row cards 140, themes 3 columns, All books 4 columns (5 or more only if covers would pass 1.5 times the board's); at 600 wide that gives 4 narrow columns (about 124 dp).
- Book page: cover 250 with the buttons beside it. Dino Plus page: a 500 column. Pop-ups: filter 520, end of preview 460, member sheet 520.
- Grown-up corner on a tablet: bottom bar instead of the rail (`CornerLayout.CornerChromeOf`); the kids' shelf keeps its tablet rail, so unlocking switches rail to bar. No Dino icon beside "Store" on a tablet (`CornerLayout.HeaderShowsIcon`).
- Preview: words 24 px, line height 1.55, in a white box over the picture (`ReadingLayoutRules.ForPreview`, `PreviewTabletWords`), also sideways and in text mode.
- The store is cream on every device (`ShelfPageRules.ContentIsCream`).
- Layout faults found against the boards and fixed: lilac rectangle in the bar after the rail (`CornerTabs.cs`), Dino Plus covers too tall (`AspectRatioView.cs`), "Store" title not on the 28 line (`ShelfHeader.cs`), empty strip above the back button (`GalleryPage.xaml`).
- Debug log markers: `[Redesign] store ... shape/columns/themes/popups`, `[Preview] end sheet shape=popup|sheet`.
- Flow changes: 8 screenshots in `store-tablet.yaml` with frame entries; the stale "Child's shelf" line removed from `dino-redesign-corner.yaml`; `dino-redesign-store-settings.yaml` no longer waits for the rail title (it also runs on a tablet).

*Changed while building:* `BackupPage.xaml.cs` was changed outside part F's Touches line (a one-line chrome change).

#### Checked (part F, piece 1; all on f9b4e9cb3, 2026-12-20)

- `DinoReader.Tests` 7003 total, 0 failed, 1 skipped. `Shared.Tests` 1886, 0 failed. Windows Debug build 0 errors. Flow lint 270 flows, 0 findings. Reader schema and sherpa pins pass.
- Tablet emulator RTST_Tablet: `store-tablet` PASS (126.3 s; again 134.7 s on 1b455968d with the pause step), `dino-redesign-corner` PASS (67.3 s), no crash; layout compared with the boards.
- Phone emulator: `store-home` PASS (69.9 s), `store-book-page` PASS (89.0 s), `dino-plus-page` PASS (81.6 s), no crash; store home cream, covers 3:4, no strip above the back arrow, only the small pill in the bar.
- Phone emulator: `dino-redesign-store-settings` FAILED on two runs at the `LockChip` assert after a Settings page opens sideways. It is recorded as failing on main (Slice 690); whether it is the same cause was not established.
- iPad simulator: `store-tablet` PASS (540 s, run 50599872762 on 1b455968d), no crash report; home, All books, filter pop-up, book page, preview, end pop-up and Dino Plus page looked at. The first run (50596813179) failed at `PreviewEnd`: the test book has no sound there, so the read ended by itself and the flow's next tap closed the pop-up; the flow now pauses first. `store-preview.yaml` has the same sequence without a pause.

#### Not yet verified (part F, piece 1)

- [session] The tablet preview with real voices.
- [session] The member pop-up on a tablet.
- [session] The Playlists and Settings tabs shown selected in the tablet's bottom bar (no screenshot shows them).

#### Small review findings (not fixed, part F piece 1)

- `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:112` `ApplyBookPageSizes` is 31 lines and keeps bare numbers (gap 12, `Thickness(0, 8, 0, 0)`, `(s.BookSide, 18, s.BookSide, 0)`, `4`) (reviews/s648f1-high.md #6).
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:83` and `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:16` missing space after the comma or `=` (reviews/s648f1-high.md #7, reviews/s648f1-medium.md #3).
- `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:190` the member sheet's scroll cap is floored at 200 on top of 34 padding; in a window under about 275 dp tall the card overshoots (reviews/s648f1-high.md #8, reviews/s648f1-medium.md #4).
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:82` the preview-words flag reaches the surface only inside `ApplyTransportLayout`, so a live resize that flips the answer while kind, rail and size class stay equal keeps the old setting (reviews/s648f1-medium.md #1).
- `src/Dino/DinoReader.App/AspectRatioView.cs:59` the base arrange still gets the uncapped `bounds.Width` while the height and the remeasure guard use the capped width (reviews/s648f1-medium2.md #1).
- `.maestro/dino/dino-redesign-store-settings.yaml:66` after the turn the flow asserts ids that are also on screen upright, so a turn that did not apply still passes and `shot-T2-store` is taken upright (reviews/s648f1-medium2.md #2).
- `.maestro/dino/store-tablet.yaml:11` four expect-log markers are bare fragments (`shape=tablet`, `columns=4`, `themes=3`, `popup=True`) that other log lines can also hold (reviews/s648f1-medium2.md #3).
- `src/Dino/DinoReader.App/ShelfHeader.cs:115` with the tablet bar's hidden icon, `Fit` still counts the icon's gap, so the title room is one gap short on Store, Settings and Playlists headers (reviews/s648f1-medium2.md #4).
- `tools/emulator/screenshot-frames.json:6` `shot-T1-corner` and `shot-T2-store` still point at the 2026-11-08 grown-up mock frames drawn with the tablet rail (reviews/s648f1-medium2.md #5).

#### Rules to lift later (part F, piece 1; index pass)

- For `src/Dino/DinoReader.App/CLAUDE.md:114`: "Cream on Books, Sand on Store and Settings" becomes cream on Books and Store, sand on Playlists and Settings. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `src/Dino/DinoReader.App/CLAUDE.md`: in the grown-up corner a tablet (upright or sideways) has the bottom bar; the kids' shelf keeps the rail; phone sideways, Windows and foldables keep the rail (check what the file says now about tablets). (Slice 648: docs/plan/slices/648-dino-store-redesign.md)

#### F1 Windows built (part F, piece 2 of 3, PR #2280, f8b2f25d0, 2026-12-20)

*Built:*

- `StoreLayout` (`DinoReader.Core/StoreLayout.cs`) has real numbers for the `Windows` shape: store side padding 36, home covers 150 wide and 14 apart, row titles 20, themes 3 columns, All books 5 columns at 1280, book page and Dino Plus page sizes, pop-up widths 440, 520 and 520. Phone, tablet and fold-out numbers did not change.
- The grown-up corner's rail on Windows is 210 wide (`CornerLayout.cs`, `CornerTabs.cs`), the same on Books, Playlists, Store and Settings. The free preview shows it too (`Reading/PreviewRail.cs`, `ReadingPage.Preview.cs`): a rail tab closes the preview and opens that tab, the lock row locks.
- All books: the filter panel is docked on the right, 345 wide with its line at the left, always open, with no "Add filter", no "Show N books" and no scrim. A window under the narrow limit (content column under 643) keeps the chips row, "Add filter" and the filter pop-up.
- Book page with the cover beside the details, Dino Plus page in two columns (one centred column in a narrow window), the split preview (picture and words side by side) and the centred pop-ups (end of preview 440, filter 520, member sheet 520).
- Keyboard: every new control can be reached with Tab, Enter and Space and has an `AutomationId`; Esc closes each pop-up.
- New check `tools/desktop-vm/checks/dino-store.ps1` with a test-only hook (`Testing/StoreFakeHook.cs`, `StoreFakeRequestPlan.cs`) that sets the test shop's books and member state from a request file.
- On the Windows Store tab the header lock chip is hidden, because the rail's lock row says it.
- The chip gaps and icons in All books were corrected on every platform, not only Windows.
- Covers and pictures use packaged image names with `.png`; without it the icon is blank on Windows.
- The test shop answers without a network (`FakePurchases.ReachedWithoutNetwork`): the desktop VM is offline and the member badge could not show otherwise.
- The filter panel refills when the language or what the books offer changes, never on a filter tap.

*Changed while building:* these files are outside part F's Touches line: `CloseQuestionPage.cs`, `DinoKeyTarget.cs`, `DinoWait.cs`, `FirstBooksPage.Covers.cs`, `FirstBooksPage.Views.cs`, `FirstRunPage.xaml.cs`, `OnboardingNotifyPage.cs`, `PictureTextPages.cs`, `UpdatePage.cs`, `ReadingSurface.cs`, `RateReminder/RatePopupPage.cs`, `Platforms/Windows/FullShelfRequest.cs`, `Purchases/BookPurchases.cs`, `Reading/PlaylistScreen.cs`, `Reading/PreviewRail.cs` (new), `Reading/ReadingScreenLayout.cs`, `Resources/Strings/AppResources.StoreHome.cs` and the 18 `StoreHome.<lang>.resx` files (all under `src/Dino/DinoReader.App/`), `src/Dino/DinoReader.Core/DinoKeyMap.cs`, `src/Dino/DinoReader.Core/ReadingLayoutRules.cs` and `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.

#### Checked (part F, piece 2; code at f8b2f25d0 unless said, 2026-12-20)

- `DinoReader.Tests` 7055 total, 7054 passed, 1 skipped, 0 failed. `Shared.Tests` 1886 passed. Windows and Android Debug builds 0 errors. Desktop check dry run passed. Flow lint 271 flows, 0 findings. Reader schema: nothing to raise.
- Desktop VM (Release build, offline) run 7: `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-store` all PASS. 9 pictures; the panel is 345 at 1280 and at 1024 wide; two filters took the count from 4 books to 2; Esc closed the end pop-up; a rail tab closed the preview. The pictures of run 6 were compared with the Win boards.
- Emulators at edfd979ec (before the Windows-only panel fix): `store-home` PASS on the phone (66.0 s), `store-tablet` PASS on the tablet (186.8 s), no crash.

#### Not yet verified (part F, piece 2)

- [session] The filter panel refilling after a purchase or a language change on a running Windows app.
- [session] A window under the narrow limit (chips row and filter pop-up, W6) on a running app.
- [session] The preview with real voices on Windows.
- [session] The preview rail following an automatic lock.
- [session] Windows text scaling above 100%.
- [session] Right-to-left on Windows.

#### Small review findings (not fixed, part F piece 2)

- `src/Dino/DinoReader.App/CornerTabs.cs:390` the lock row's tooltip is set once and never updated, so the unlocked rail shows "Locked (Ctrl+L)" (reviews/s648f2-high.md #5).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:269` rail presses share `_endChosen` with the end-sheet choices and ignore `_busy`, so a second press could run `chosen(tab)` twice (reviews/s648f2-high.md #6).
- `src/Dino/DinoReader.Core/CornerLayout.cs:338` `CornerSizes.RailLockHeight` is set to 52 but nothing reads it; `CornerTabs` has its own const (reviews/s648f2-high.md #9).
- `src/Dino/DinoReader.App/Testing/StoreFakeHook.cs:11` the class comment promises `failed ...`, but `ApplyAsync` has no failure path and can leave the hook half applied (reviews/s648f2-high.md #10).
- `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:191` `FitBookButtonsColumn` reads `BookHeaderGrid.Width`, which may depend on its children (unconfirmed) (reviews/s648f2-medium.md #1).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:104` the corner-lock subscription is added before the page appears and removed only in `LeavePage`, so a failed push leaves it (reviews/s648f2-medium.md #2).
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:123` `DropPreviewRailWhenLocked` returns while `_endChosen` is set and nothing runs it again (reviews/s648f2-medium.md #3).
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:43` when the corner locks mid-preview the split turns off and a reader whose saved mode is Text sees the page change (reviews/s648f2-medium.md #4).
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:117` the text style uses the saved mode while the pages are drawn in `DrawnMode` (reviews/s648f2-medium.md #5).
- `src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs:145` the 8 dp chip gap moved into the tap host, so a tap just right of an applied chip removes that filter (reviews/s648f2-check.md #2).
- `src/Dino/DinoReader.App/Store/StorePage.Filter.cs:88` when the window crosses the panel's narrow limit the panel hides or shows in a later dispatch, so for one layout pass the 345 column stays (reviews/s648f2-check.md #3).
- `src/Dino/DinoReader.App/DinoKeyTarget.cs:113` `DesktopTips.TextScale` makes a new WinRT `UISettings` on every read, and each card bound reads it (reviews/s648f2-check.md #4).
- `src/Dino/DinoReader.App/StorePage.xaml.cs:1569` a finished download does not re-render All books, so the docked panel keeps the old offer until the next render (reviews/s648f2-check2-2.md #1).
- `src/Dino/DinoReader.App/Store/StorePage.Filter.cs:71` a chip that was on when its choice stopped being carried stays shown after it is turned off (reviews/s648f2-check2-2.md #2).
- Seen by eye, not from a review: on a tablet the shadow under the filter pop-up's "Show N books" button is cut off flat at the bottom (picture PadAllBooksFilter).

#### Rules to lift later (part F, piece 2; index pass)

- For `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` or `src/Dino/DinoReader.App/CLAUDE.md`: the grown-up corner's rail on Windows is 210 wide on every tab (Books, Playlists, Store, Settings) and is also shown on the free preview. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For the same file: the Windows Store tab hides the header lock chip, because the rail's lock row says it. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For the same file: an `Auto` grid column collapses a docked panel on Windows; give it an explicit width. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)
- For `tools/desktop-vm/CLAUDE.md`: the VM is offline and runs a Release build, so a store check uses the test shop hook (`Testing/StoreFakeHook.cs`) and debug-only log lines never appear. (Slice 648: docs/plan/slices/648-dino-store-redesign.md)

#### F3 fold-out phones built (part F, piece 3 of 3, 2026-12-20)

*Built (piece 3):*

- The store in two panes on an unfolded fold-out phone: `StorePage.Panes.cs`, `StorePaneState` in `DinoReader.Core` (new), and the `StoreLayout`, `FoldLayout`, `CornerLayout` and `SettingsLayout` changes. The menu on an unfolded fold-out phone is the bottom bar.
- The two-pane preview: `OpenBookLayout`, `ReadingScreenLayout`, `PreviewEndSheet`.
- New flow `store-fold.yaml`; new helpers `helpers/fold-state.yaml` and `helpers/fold-open-store-book.yaml`; changed `dino-fold-corner-gate-settings.yaml`, `store-preview.yaml` and `helpers/open-store-book.yaml` (`centerElement` false); new `tools/emulator/fold-follow.sh`; `screenshot-frames.json`.
- Tests: `StorePaneRulesTests` (new), `FoldLayoutTests`, `PreviewTabletWordsTests`, `StoreLayoutTests`.
- The reading page's two scrolls (the reset to the top and the follow-scroll of the words panel) now go through `BackgroundWork.Run` in `ReadingSurface.cs`; `AsyncGuardBaseline.txt` went from 5 to 4.
- After merging main (which brought the preview's story-language button, Slice 693 B3), that button stays reachable in the Windows split and in the two-pane previews: it moves with the "Free preview" chip into the right end of the header row (`ReadingScreenLayout.PlacePreviewTrailing`).

*Changed while building (piece 3):* these files are outside part F's Touches line: `BackupPage.xaml.cs`, `ReadingSurface.cs`, `TransportRow.cs`, `PictureTextPages.cs`, `TextLineSource.cs`, `AndroidTextLineSource.cs`, `IosTextLineSource.cs` (all under `src/Dino/DinoReader.App/`), `src/Dino/DinoReader.Core/StorePaneState.cs`, `tools/emulator/fold-follow.sh`, `.maestro/dino/helpers/open-store-book.yaml` and `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt`.

Decisions while building (builder and coordinator):

- The phone and tablet previews keep their look (read and current words in ink, coming words dim `#b3abc2`, title in regular weight); only the two panes follow the Duo board.
- "All books" closes the right pane's book.
- On the Ultra screen the Dino Plus line takes two lines.
- Builder's readings of the plan: an inner screen under 760 wide is the Tablet shape; the member sheet uses the existing Close link; in two panes the store draws its own "Store" title; the `StoreShape` doc comment may be stale.

*Merge of main (2026-12-20):* main was merged into the branch with no conflicts. Its review is `reviews/s648f3-merge-medium.md` (1 important, fixed; the check pass `reviews/s648f3-medium9.md` found nothing).

#### Checked (part F, piece 3; 2026-12-20)

- Fold8 `store-fold` PASS (276.7 s) on the final code, pitch line `words pitch=32.61 multiplier=0.951 fits=True`, the screen size put back afterwards. Earlier Fold8 Ultra `store-fold` PASS (419.9 s, `fits=True`), fold corner gate PASS, `store-home` PASS, phone `store-preview` PASS (240.3 s), `store-book-page` PASS (133.2 s), `store-tablet` PASS (282.4 s).
- iOS: `store-fold` PASS on the iPad Pro 13-inch simulator (run 50689409078, 381 s).
- In the two-pane preview on the Fold8 the story-language button ("Story language:.*") and the "Free preview" chip both show (Three Little Pigs, preview sound `sv` and `en`).
- After the fix: `DinoReader.Tests` 7171 passed, 1 skipped; `Shared.Tests` 1886 passed; Windows build 0 errors; reader schema: nothing to raise; flow lint 0 findings.

#### Not yet verified (part F, piece 3)

- [phone] Folding during a purchase or a download.
- [owner] A real hinge device (the emulators' fold profiles only).
- [owner] A real fold-out iPhone: the iOS 27.2 runner has no iPhone Duo simulator ("Incompatible device"), so iOS was run on the iPad Pro 13-inch simulator only.
- [phone] The story-language button's order left of the chip and on the same row in two panes: both were shown, the bounds were not captured.
- [session] The story-language button in the Windows split preview (not run on Windows).
- Not applicable: the smallest-iPhone `store-fold` run (run 50686569937). An inner screen under 760 wide is the Tablet shape, so there are no two panes to check there.

#### Small review findings (not fixed, part F piece 3)

- `src/Dino/DinoReader.App/Store/StorePage.Panes.cs:59` `TwoPaneTitle.Text` is written only in `ApplyPanes`, so after a language change the left pane's "Store" title keeps the old language until the next fold or resize (reviews/s648f3-high.md #7).
- `src/Dino/DinoReader.App/StorePage.xaml.cs:1070` `plus` includes `MemberSheetView.IsVisible`, so in two panes the left pane stays touchable but is hidden from TalkBack and VoiceOver while the member sheet shows (reviews/s648f3-high.md #9).
- `src/Dino/DinoReader.App/ReadingSurface.cs:750` in panel mode every mark change animates back to the marked sentence when it is outside the top 60 % of the view, so a parent who scrolled up is pulled back at the next sentence (a choice of D6, reviews/s648f3-medium.md #4).
- `src/Dino/DinoReader.App/ReadingSurface.cs:739` the panel's 8 px top margin is a literal in two places (lines 624 and 739) (reviews/s648f3-medium2.md #1).
- `tools/emulator/fold-follow.sh:32` the header says TERM or INT restore the screen size, but a script started with `&` in a non-interactive shell ignores INT, so only TERM and the timeout reach `cleanup` (reviews/s648f3-medium3.md #3).
- `src/Dino/DinoReader.App/GalleryPage.xaml.cs:2754` in two panes the lock overlay stays on row 1 only, so a lock message stops at the bar's top edge while the right pane's bottom strip stays tappable under it (reviews/s648f3-medium3.md #2).
- `src/Dino/DinoReader.App/ReadingSurface.cs:815` `QueuePitchRead(0)` returns while an older read is pending, so a new font or size inside that window is never measured (reviews/s648f3-medium4.md #2).
- `src/Dino/DinoReader.App/Platforms/iOS/IosTextLineSource.cs:26` with no paragraph style on the text a new default one is put on it, which could override the label's centring and direction (reviews/s648f3-medium4.md #4).
- `src/Dino/DinoReader.App/ReadingSurface.cs:783` the known-pitch route rewrites the line height without bumping `_pitchGeneration`, so a chain mid-retry for the same key is not stopped (reviews/s648f3-medium6.md #1).
- `src/Dino/DinoReader.App/ReadingSurface.cs:852` `ReadPitch` divides by the multiplier written up to about 640 ms earlier and does not check it is still in force (reviews/s648f3-medium6.md #2).
- `src/Dino/DinoReader.App/ReadingSurface.cs:860` a chain that runs out of tries caches nothing and queues nothing, so the label stays at the 1.55 multiplier until the next page turn (reviews/s648f3-medium6.md #3).
- `src/Dino/DinoReader.App/ReadingSurface.cs:870` `QueuePitchCheck` has no generation, so a leftover check can log a `fits=` line from a mid-change read (reviews/s648f3-medium6.md #4).
- `.maestro/dino/store-preview.yaml:118` the chip check "[12] of 2" no longer proves the preview opens on page 1 (reviews/s648f3-medium7.md #1).
- `.maestro/dino/store-preview.yaml:2` the header still says the chip reads "Free preview · 1 of 2" on opening, but the flow accepts 1 or 2 (reviews/s648f3-medium7.md #2).
- `.maestro/dino/store-preview.yaml:194` the second preview run has no Pause, so on a slow emulator the ReadingBack tap could land on the scrim (reviews/s648f3-medium7.md #3).
- `src/Dino/DinoReader.App/ReadingSurface.cs:719` the reset-to-top scroll reports `FallbackReason.TapFailed`, though it is not a tap (reviews/s648f3-medium8.md #1).
- `src/Dino/DinoReader.App/ReadingSurface.cs:962` the words-panel follow-scroll reports `FallbackReason.TapFailed` too (reviews/s648f3-medium8.md #2).
- `src/Dino/DinoReader.App/Store/StorePage.Preview.cs:119` the end sheet's `Member` flag is fixed when the preview page is built, so a membership change during the read can make the first button's words and `PreviewChosenAsync` disagree (reviews/s648f3-merge-medium.md #2).
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:213` `PlacePreviewButtons` guards on the preview button's position only and moves `BookPreviewFailed` blindly beside it (reviews/s648f3-merge-medium.md #3).

#### Rules to lift later (part F, piece 3; index pass)

- For `src/Dino/DinoReader.App/CLAUDE.md`: "A Duo or Fold inner screen under 760 wide is Tablet, from 760 two panes; the menu on an unfolded fold-out phone is the bottom bar." (Slice 648: docs/plan/slices/648-dino-store-redesign.md)

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` green; the Worker tests green.
- Live list after A4: 20 books, each with a blurb, 1 or 2 themes, and three inside pictures that answer 200 without a proof; a paid book's full package still answers 402 without a proof; its preview package answers 200.
- Android (S21, released build) and iOS (simulator; a real iPhone where one is attached), not subscribed: store home shows the Free books row with 4 books, the highlight rows that have books, the theme tiles; See all opens All books filtered; a filter added and removed changes the count (including an Age filter); a paid book's page shows the three buttons with the store's own prices; the preview plays 2 pages with voices and pictures and ends on the sheet; the Dino Plus page opens from the book page and from the end sheet.
- The same two platforms with a test subscription: the gold badge, "Included" pills, the member sheet with the plan and the manage button, "Get for free" on a book page, no preview button.
- Windows (desktop VM): each Win board's screen, the always-open filter panel, the Microsoft Store wording on the manage button.
- Tablet and fold-out layouts as in F4.
- Prices: with the network off at first open, the Dino Plus button reads "Every book with Dino Plus" with no price, and no hard-coded price appears anywhere (`git grep` for "0.99" and "1.99" under `src/Dino` finds nothing in shipped strings).

## Out of scope

- The subscription products' names and descriptions in the App Store, Google Play and Microsoft Store consoles, and the store listings' text about the subscription: a store write only on the owner's own ask.
- Search, sorting choices and wish lists in the store.
- Any change to Sonos or Alexa, which sell the subscription only (Decision 175).
- Older slices' design canvases.

## Review

Part A findings files (outside the repo): `reviews/s648a-high.md`, `reviews/s648a-medium.md`.

#### From review

- review read: `reviews/s648a-high.md` findings 5/5 "The four Starter books (gingerbread-man, good-enough, three-little-pigs, tortoise-and-hare) never get blurbs". Findings 1, 3 and 5 applied; 2 and 4 skipped (below).
- review read: `reviews/s648a-medium.md` findings 5/5 "ListingProblems accepts blurbs the Worker silently drops". Findings 1 to 4 applied; 5 skipped (below).
- Skipped #5 (`reviews/s648a-medium.md`): "Inside pictures (pages 1-3, 288x384) of paid books are served without proof" - intended: A3 says the pictures are "served without a purchase proof like the cover", and the Worker test keeps the package refused.
- Skipped #2 (`reviews/s648a-high.md`): "`StoreItem.InsideUrls` returns three addresses for every valid id, whether or not the book has the pictures (the Worker keeps `heldInside` internal and the list line has no field for it)." - A3 fixes the rule as "no catalogue field, the app works out the addresses from the id"; a held-numbers field in the list line would change the Worker contract (Part C's job). After the review fix all 20 books publish the pictures, so part C treats a 404 as "no peek" only for a book published before A4 goes live.
- Skipped #4 (`reviews/s648a-high.md`): "The Chinese title is corrected here (it held the Tortoise and Hare title)." - Kept on the owner's instruction for this fix round; it is a one-string correction in `titles.json` of Town Mouse and Country Mouse, which bumps that book's version once, and is intended.
- review read: `reviews/s648a-medium3.md` findings 3/3 "No important findings (4 nits)" - 0 important; 3 small, listed and not fixed (added by Slice 668 item 15):
- Skipped #1 (`reviews/s648a-medium3.md`): "The 20-language check counts raw keys" - `StoreValidation.cs:189` counts keys before trim and lower-casing; the Worker merges `en` and `EN` (later wins), so two keys that collapse are not flagged and the count can differ by one. Not fixed: small, and Slice 668 item 15 only records the finding; the fix is a builder code change left to this slice's own later pass (open small item).
- Skipped #2 (`reviews/s648a-medium3.md`): "C# `Trim()` vs JS `trim()`" - `StoreValidation.cs:183` leaves U+FEFF where the Worker's `trim()` strips it, so a BOM-only blurb passes the builder and the Worker drops it. Not fixed: small, only a blurb made of U+FEFF alone is affected, and Slice 668 item 15 only records it (open small item).
- Skipped #3 (`reviews/s648a-medium3.md`): "The app collapses blurb/title keys with UiLanguage.Resolve (primary" subtag - `StoreCatalog.cs:296` uses `UiLanguage.Resolve` so `pt` and `pt-br` share one key, later wins, while the Worker keeps both. Not fixed: the reviewer called it "Likely intended for unsupported regions", so it is intended unless the owner says otherwise (open small item).
- Part B review `reviews/648b-high.md`: findings 1 and 2 (important) and 3 and 4 (loading-state, same area) fixed; 5, 6, 7 small, listed and not fixed:
- Skipped #5 (`reviews/648b-high.md`): "The Plus page overlay and the member sheet have no Back handling of their own: on Android, Back runs `GalleryPage.OnBackButtonPressed`, which sends a grown-up on a non-Books tab to the Books tab (closing the page through `Disappearing`) instead of closing just the page." - small, listed and not fixed in this PR (Back handling, RTL glyph mirroring and column centring stay open small items for part B's later pass).
- Skipped #6 (`reviews/648b-high.md`): "CLAUDE.md says every method does one thing, 3 to 30 lines." - small (`RefreshPlusPage` is 31 lines); listed, not fixed (open small item).
- Skipped #7 (`reviews/648b-high.md`): "small src/Dino/DinoReader.App/StorePage.xaml.cs:540 The" - small; it changes what the funnel number means, which the owner must confirm; listed, not fixed (open small item).
- review read: `reviews/648b-high.md` findings 7/7 "CLAUDE.md says every method does one thing, 3 to 30 lines." Findings 1 to 4 applied; 5 to 7 skipped (above).
- review read: `reviews/648b-medium.md` findings 3/3 "ShowPlansIfRequested clears the request then dispatches OpenPlusPage" - 0 important; the three small findings are listed and not fixed.
- Skipped #1 (`reviews/648b-medium.md`): "Restore or redeem holds the price read for the whole retry window" - small, listed in part B's small findings, not fixed in this PR (reason not recorded by the fixer).
- Skipped #2 (`reviews/648b-medium.md`): "if the Store tab disappears before the dispatch runs" - small, listed in part B's small findings, not fixed in this PR (reason not recorded by the fixer).
- Skipped #3 (`reviews/648b-medium.md`): "does not reset _monthlyShownCounted/_yearlyShownCounted" - small; the reviewer wrote "Probably intended; confirm"; listed, not fixed.
- Part C review files (outside the repo): `reviews/s648c-high.md`, `reviews/s648c-check.md`, `reviews/s648c-high2.md`, `reviews/s648c-check2.md`, `reviews/s648c-check3.md`, `reviews/s648c-check4.md`, `reviews/s648c-check5.md` (the one-space correction, no findings), `reviews/s648c-check6.md` (the iOS fix of `store-book-page.yaml`, no important findings). Every important finding is fixed; the small ones below are listed in part C's small findings and not fixed.
- review read: `reviews/s648c-high.md` findings 8/8 "The Dino Plus button has no accessible name" - 1 to 4 and 6 fixed (its Outcome section; #3 and #6 are the accessible name of the Dino Plus button and the card); 5, 7, 8 skipped (below).
- Skipped #5 (`reviews/s648c-high.md`): "The book page's Back chevron is not mirrored" - small, same open item as part B's Back and RTL glyph; reason not recorded by the fixer.
- Skipped #7 (`reviews/s648c-high.md`): "reports up to three fallbacks" - small; reason not recorded by the fixer.
- Skipped #8 (`reviews/s648c-high.md`): "{0} pages" string - small; reason not recorded by the fixer.
- review read: `reviews/s648c-check.md` findings 1/1 "so it no longer waits for the list" - small, skipped.
- Skipped #1 (`reviews/s648c-check.md`): "so it no longer waits for the list" - small; reason not recorded by the fixer.
- review read: `reviews/s648c-high2.md` findings 5/5 "have two sources" - 1 fixed (the list's one "Checking prices..." strip); 2 to 5 skipped (below).
- Skipped #2 (`reviews/s648c-high2.md`): "have two sources" - small, a millisecond window that ends by itself.
- Skipped #3 (`reviews/s648c-high2.md`): "PriceNoticeNow runs PlanFor over every listed book" - small; the fixer's reason: in memory, no I/O, cheap for tens of books (reconstructed from the findings file's Outcome).
- Skipped #4 (`reviews/s648c-high2.md`): "no screen-reader grouping" - small, accessibility grouping of the book page block.
- Skipped #5 (`reviews/s648c-high2.md`): "may not be in the iOS accessibility tree" - small, unconfirmed, checked on the next iOS run.
- review read: `reviews/s648c-check2.md` findings 5/5 "the failed message stays up for the whole" - 1 and 2 fixed (`PriceRetryTrigger.TriggerAndTell`; the comment); 3 to 5 skipped (below).
- Skipped #3 (`reviews/s648c-check2.md`): "repeats the Label's text" - small, accessibility polish of the strip, no wrong behaviour.
- Skipped #4 (`reviews/s648c-check2.md`): "a stale strip or failure message can show" - small, a short stale window on return to the Store that already existed for the failed block.
- Skipped #5 (`reviews/s648c-check2.md`): "is no longer pressed by this flow" - small, a missing scripted check of the list's Try again button, not a product fault.
- review read: `reviews/s648c-check3.md` findings 2/2 "so a full-match regex for just the price finds nothing" - 1 (important, the Dino Plus line cut off) fixed; 2 skipped (below). The same file's fix then left a XAML spacing fault that `reviews/s648c-check4.md` #1 found and fixed.
- Skipped #2 (`reviews/s648c-check3.md`): "finds nothing and the flow times out" - small; Android passed; reason not recorded by the fixer.
- review read: `reviews/s648c-check4.md` findings 3/3 "rewrites the cached cover on every list call" - 1 fixed; 2 and 3 skipped (below).
- Skipped #2 (`reviews/s648c-check4.md`): "rewrites the cached cover on every list call" - small, Debug test hook only; reason not recorded by the fixer.
- Skipped #3 (`reviews/s648c-check4.md`): "fixed TestCoverExtension" - small; it affects only the Debug test hook, and the four test packages share one format (reconstructed).

Part D findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`). Every important finding was fixed. Where a file has no Outcome section the fixer's reason is not recorded.

- review read: `reviews/s648d-high.md` findings 12/12 "Opening All books calls `AllBooksList.ScrollTo(0, position: Start)`" - 1 to 5 (important) and 9 fixed (its Outcome section); 6, 7, 8, 10, 11, 12 skipped (below).
- Skipped #6 (`reviews/s648d-high.md`): "ChangeSelection posts RenderAllBooks, which does not check `_allBooksOpen`." - small; reason not recorded.
- Skipped #7 (`reviews/s648d-high.md`): "SetProgress raises CardDescription on every percent" - small; reason not recorded.
- Skipped #8 (`reviews/s648d-high.md`): "Every home row builds all its cards at once" - small; reason not recorded.
- Skipped #10 (`reviews/s648d-high.md`): "The cover height is set from `Width` only after the first layout" - small; reason not recorded (the later `AspectRatioView` change touches the same cell).
- Skipped #11 (`reviews/s648d-high.md`): "The Just arrived row leads with the notification's books" - small; reason not recorded.
- Skipped #12 (`reviews/s648d-high.md`): "The home's rebuild key holds book ids, not row objects." - small; reason not recorded (the reviewer found no reachable failure today).
- review read: `reviews/s648d-check.md` findings 4/4 "The Included pill (the only pill with a star)" - 0 important; 1 to 4 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-check.md`): "The Included pill (the only pill with a star)" - small; reason not recorded.
- Skipped #2 (`reviews/s648d-check.md`): "Unconfirmed assumption behind the flow edits of fix 3 and 4" - small; reason not recorded.
- Skipped #3 (`reviews/s648d-check.md`): "lies under every overlay (they span rows 0 and 1)" - small; reason not recorded.
- Skipped #4 (`reviews/s648d-check.md`): "The flow scrolls down to StoreSeeAllPopular" - small; reason not recorded.
- review read: `reviews/s648d-devicefix.md` findings 2/2 "a quick close and reopen leaves two chains alive" - 0 important; 2 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-devicefix.md`): "a quick close and reopen leaves two chains alive" - small, Debug only; reason not recorded.
- Skipped #2 (`reviews/s648d-devicefix.md`): "`childOf` on the AutomationId of a layout container" - small; reason not recorded (the flows passed on both platforms).
- review read: `reviews/s648d-gracefix.md` findings 4/4 "StorePage.xaml no longer parses and the MAUI XAML compile" - 1 (important, the missing space between attributes) and 2 (the missing space in `StateLine`) fixed; 3 and 4 skipped (below).
- Skipped #3 (`reviews/s648d-gracefix.md`): "has no ScrollView; the grace state now adds" - small; reason not recorded (listed under Not yet verified as a candidate for part F).
- Skipped #4 (`reviews/s648d-gracefix.md`): "still say the Store's subscription card has the one Dino Plus button" - small; reason not recorded.
- review read: `reviews/s648d-gracefix2.md` findings 4/4 "header comment (lines 2-4) still describes the removed Store subscription card" - 0 important; 1 to 4 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-gracefix2.md`): "still describes the removed Store subscription card" - small; reason not recorded.
- Skipped #2 (`reviews/s648d-gracefix2.md`): "the new test has no case for Grace with no end date" - small; reason not recorded.
- Skipped #3 (`reviews/s648d-gracefix2.md`): "the Active member sheet in this flow never asserts" - small; reason not recorded.
- Skipped #4 (`reviews/s648d-gracefix2.md`): "the member sheet has no ScrollView and the grace state is now about 34 pt taller" - small; reason not recorded (Not yet verified lists it).
- review read: `reviews/s648d-mockfix.md` findings 5/5 "six `# expect-log: [Subscription] card visible=...` markers" - 1 to 3 (important) fixed; 4 and 5 skipped (below).
- Skipped #4 (`reviews/s648d-mockfix.md`): "row 0 hidden by a binding to MemberBadge.IsVisible" - small, not promoted (the boards draw other gaps there); the 42 dp move is listed under Known and accepted.
- Skipped #5 (`reviews/s648d-mockfix.md`): "side gaps still differ from the 18 rule once the host margin is 0" - small, not promoted (the boards draw other gaps there).
- review read: `reviews/s648d-flowfix.md` findings 7/7 "After the 4 s sleep only a screenshot records the Store's outcome" - 0 important; 1 to 7 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-flowfix.md`): "StoreHome (a Grid) and StoreEmpty (a VerticalStackLayout) are layouts" - small; reason not recorded.
- Skipped #2 (`reviews/s648d-flowfix.md`): "The iOS branch still sells gingerbread-man and three-little-pigs" - small; reason not recorded.
- Skipped #3 (`reviews/s648d-flowfix.md`): "the shelf title can be hidden on narrow screens" - small; reason not recorded.
- Skipped #4 (`reviews/s648d-flowfix.md`): "runs right after enter-grown-up with no wait for the store to be drawn" - small; reason not recorded.
- Skipped #5 (`reviews/s648d-flowfix.md`): "The four-state id regex means a Store stuck on loading" - small; reason not recorded.
- Skipped #6 (`reviews/s648d-flowfix.md`): "After the 4 s sleep only a screenshot records the Store's outcome" - small; reason not recorded.
- Skipped #7 (`reviews/s648d-flowfix.md`): "is stale: the column count is gone" - small; reason not recorded.
- review read: `reviews/s648d-boardfix.md` findings 7/7 "Bold labels whose text is set after the face walk keep a face chosen" - 1 and 2 (important) fixed (its Outcome section); 3 to 7 skipped (below).
- Skipped #3 (`reviews/s648d-boardfix.md`): "Only letters above U+00FF choose the fallback face" - small; reason not recorded.
- Skipped #4 (`reviews/s648d-boardfix.md`): "walks the whole home on every `RenderStore`" - small; reason not recorded.
- Skipped #5 (`reviews/s648d-boardfix.md`): "`ApplyBarHeaderRow` reads `ShownTab` while `ApplyTabShape` reads" - small; reason not recorded.
- Skipped #6 (`reviews/s648d-boardfix.md`): "The title change (item 4) reaches the Books, Playlists and Settings tabs" - small; reason not recorded (the change is listed under "Added after the first build").
- Skipped #7 (`reviews/s648d-boardfix.md`): "The 8 px chip gap is a physical right margin." - small, unconfirmed; reason not recorded (right to left stays under Not yet verified).
- review read: `reviews/s648d-boardfix2.md` findings 5/5 "`IsBold` takes the SemiBold family as the bold marker" - 0 important; 1 to 5 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-boardfix2.md`): "do not check the element was bold" - small; reason not recorded.
- Skipped #2 (`reviews/s648d-boardfix2.md`): "`IsBold` takes the SemiBold family as the bold marker" - small; reason not recorded.
- Skipped #3 (`reviews/s648d-boardfix2.md`): "A bold span with other-script text inside a bold formatted label" - small, unconfirmed (no such label today); reason not recorded.
- Skipped #4 (`reviews/s648d-boardfix2.md`): "sends the whole word to Fredoka plus Bold." - small, unconfirmed (needs a device); reason not recorded.
- Skipped #5 (`reviews/s648d-boardfix2.md`): "`before` is read after `title.Text` is assigned" - small; reason not recorded.
- review read: `reviews/s648d-boardfix3.md` findings 6/6 "The four Dino Plus covers are wider than a 360 dp phone's content" - 1 and 2 (important) fixed (its Outcome section); 3 to 6 skipped (below).
- Skipped #3 (`reviews/s648d-boardfix3.md`): "Best value badge uses a physical right margin of 14" - small; reason not recorded (right to left stays under Not yet verified).
- Skipped #4 (`reviews/s648d-boardfix3.md`): "is repeated by the `ApplyBoldTree(BookPage)` walk" - small, harmless as the reviewer wrote; reason not recorded.
- Skipped #5 (`reviews/s648d-boardfix3.md`): "overhang leaves only 2 dp to whatever is above the Yearly card" - small; reason not recorded.
- Skipped #6 (`reviews/s648d-boardfix3.md`): "The dividers depend on a -12 top margin" - small; reason not recorded.
- review read: `reviews/s648d-boardfix4.md` findings 2/2 "The covers Grid is measured at the unclamped width" - 1 (important) fixed (its Outcome section); 2 skipped (below).
- Skipped #2 (`reviews/s648d-boardfix4.md`): "but it does not mention that the measure still uses the unclamped" - small, a comment wording point; reason not recorded.
- review read: `reviews/s648d-boardfix5.md` findings 2/2 "puts the covers row on the right in a right-to-left language" - 0 important; 1 and 2 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-boardfix5.md`): "The new guard only checks that the word MaximumWidthRequest appears" - small; reason not recorded.
- Skipped #2 (`reviews/s648d-boardfix5.md`): "puts the covers row on the right in a right-to-left language" - small, unconfirmed; reason not recorded.
- review read: `reviews/s648d-boardfix6.md` findings 2/2 "look at ids that live only in the book page" - 0 important; 1 and 2 small, listed and not fixed.
- Skipped #1 (`reviews/s648d-boardfix6.md`): "The three assertNotVisible steps" - small and older than this part; the checks inside the book page later in the flow are the real ones.
- Skipped #2 (`reviews/s648d-boardfix6.md`): "at the scroll position it was left" - small, a comment only; the flow works from either scroll position.

Part E server half findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`):

- review read: `reviews/s648e1-high.md` findings 7/7 "the 6-book limit starves every later book when books that always fail sit first in stem order" - 1 (important), 4 and 5 (promoted small) fixed (its Outcome section: a book that always fails no longer blocks the rest, the preview is no longer named for an older version, the log is filtered); 2, 3, 6, 7 skipped (below).
- Skipped #2 (`reviews/s648e1-high.md`): "a planned book with no valid id is dropped silently" - small, not promoted; listed under part E's small findings.
- Skipped #3 (`reviews/s648e1-high.md`): "clip names from the manifest are used without the plain-file-name check the full pack applies" - small, not promoted; listed under part E's small findings.
- Skipped #6 (`reviews/s648e1-high.md`): "bare manifest key and a 35-line method against the repo rules" - small, not promoted; listed under part E's small findings.
- Skipped #7 (`reviews/s648e1-high.md`): "missing space after `=`" - small, not promoted; listed under part E's small findings.
- review read: `reviews/s648e1-check.md` findings 2/2 "the new version match skips 14 of the 19 paid books, so they never get a preview" - 1 (important, `previewsBehind` now compares the built `meta.json` version with the listed one; the brief given to the builder had named `book.json`) and 2 (promoted, the real proof lines pass the filter whole) fixed.
- Medium check pass 2 `reviews/s648e1-check2.md`: 0 important, no findings (it has no numbered finding, so no review-read quote).

Part E app half findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`): `reviews/s648e2-high.md`, `reviews/s648e2-high-2.md` (the same reviewer's second write), `reviews/s648e2-medium.md`, `reviews/s648e2-medium2.md`, `reviews/s648e2-medium3.md`. Every important finding is fixed; the small ones are listed in part E's small findings and not fixed. Each file's findings were read by their headline line and verdict, not each body to its last line.

- review read: `reviews/s648e2-high.md` findings 12/12 "preview_finished` is sent on every opening of the sheet" - 5 important (1 to 5) fixed, small 6, 7, 9 and 10 fixed with them (the medium check says its fixes for 1, 2, 4, 5, 6, 7, 9 and 10 hold); 8, 11, 12 skipped (below).
- Skipped #8 (`reviews/s648e2-high.md`): "`preview_finished` is sent on every opening of the sheet" - small, not promoted; listed under part E's small findings.
- Skipped #11 (`reviews/s648e2-high.md`): "`_previewFailed` is written and never read" - small, not promoted; listed under part E's small findings.
- Skipped #12 (`reviews/s648e2-high.md`): "reads source text, not behaviour" - small, not promoted; listed under part E's small findings.
- review read: `reviews/s648e2-high-2.md` findings 6/6 "for every book, while two books have" - 0 important left (its 5 first-read important findings were fixed while it ran); 1 to 6 are small, listed and not fixed (below).
- Skipped #1 (`reviews/s648e2-high-2.md`): "`_previewFailed` is written and never read" - small, not promoted; the same as high #11.
- Skipped #2 (`reviews/s648e2-high-2.md`): "`preview_finished` is sent on every opening of the end sheet" - small, not promoted; the same as high #8.
- Skipped #3 (`reviews/s648e2-high-2.md`): "is not re-evaluated by `RefreshBookPage`" - small, not promoted; listed under part E's small findings.
- Skipped #4 (`reviews/s648e2-high-2.md`): "are fixed when the preview page is built" - small, not promoted; listed under part E's small findings.
- Skipped #5 (`reviews/s648e2-high-2.md`): "read source text, so they pass when the text is there" - small, not promoted; the same as high #12.
- Skipped #6 (`reviews/s648e2-high-2.md`): "for every book, while two books have" - small, not promoted; the button's wording is a decision made while building (see *E3 to E6 app half built*).
- review read: `reviews/s648e2-medium.md` findings 2/2 "After the grown-up mode ended whi" - 1 (important, the chip and "next" after a swipe) fixed (the medium2 check passes it); 2 skipped (below).
- Skipped #2 (`reviews/s648e2-medium.md`): "After the grown-up mode ended whi" - small, not promoted; listed under part E's small findings.
- review read: `reviews/s648e2-medium2.md` findings 3/3 "a child who swiped to a last screen" - 0 important; 1, 2, 3 are small, listed and not fixed (the "Next sentence" loop of #2 was removed later and is no longer a finding).
- Skipped #1 (`reviews/s648e2-medium2.md`): "does not reach the fallback it names" - small, not promoted; listed under part E's small findings.
- Skipped #2 (`reviews/s648e2-medium2.md`): "can never run, and its comment describes a step the flow no longer takes" - fixed later in the flow file, so no longer open; not listed.
- Skipped #3 (`reviews/s648e2-medium2.md`): "a child who swiped to a last screen" - small, not promoted; listed under part E's small findings.
- review read: `reviews/s648e2-medium3.md` findings 2/2 "assumes the card's top edge is lower than 25% of the page" - 0 important (the end sheet fix and the scrim step); 1 and 2 are small, listed and not fixed.
- Skipped #1 (`reviews/s648e2-medium3.md`): "assumes the card's top edge is lower than 25% of the page" - small, not promoted; listed under part E's small findings.
- review read: `reviews/s648fix-medium.md` findings 3/3 "the next run adds the voices" - 0 important; #1 (the "next run adds the voices" wording) fixed; 2 and 3 skipped (below).
- Skipped #2 (`reviews/s648fix-medium.md`): "The new test only matches source text with regexes" - small, not promoted; reason not recorded; listed under part E's small findings.
- Skipped #3 (`reviews/s648fix-medium.md`): "the patterns are merged silently" - small, not promoted; reason not recorded; listed under part E's small findings.

Part F piece 1 findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`):

- review read: `reviews/s648f1-high.md` findings 8/8 "The free preview takes the tablet's 24 px words and the upright layout on a fold-out phone's unfolded screen" - 1 to 4 (important) fixed (its Outcome section: Fixed for each); 5 to 8 small, skipped (below).
- Skipped #5 (`reviews/s648f1-high.md`): "a phone turned with the filter sheet open changes the content width" - small; the fix for #2 covers the reshape; reason not recorded by the fixer.
- Skipped #6 (`reviews/s648f1-high.md`): "`ApplyBookPageSizes` is 31 lines and keeps bare numbers" - small; reason not recorded; listed under part F piece 1's small findings.
- Skipped #7 (`reviews/s648f1-high.md`): "Missing space after the comma in `Surface.SetControls(Sideways,rail" - small, style only; reason not recorded.
- Skipped #8 (`reviews/s648f1-high.md`): "scroll cap is 0.85 of `StoreRoot.Height` less 34, with a 200 floor" - small; reason not recorded.
- review read: `reviews/s648f1-medium.md` findings 4/4 "The preview-words flag reaches the surface only inside `ApplyTransportLayout`" - 0 important; findings 1 to 4 of the high review hold. Of its 4 small findings #2 (the `waitForAnimationToEnd` after the turn in `dino-redesign-corner.yaml`) was fixed; #1, #3 and #4 are listed as not fixed.
- Skipped #1 (`reviews/s648f1-medium.md`): "The preview-words flag reaches the surface only inside `ApplyTransportLayout`" - small; reason not recorded.
- Skipped #3 (`reviews/s648f1-medium.md`): "Missing space after `=` in `_sizes =StoreLayout...`" - small, style only; reason not recorded.
- Skipped #4 (`reviews/s648f1-medium.md`): "The member pop-up's scroll cap is floored at 200 on top of the card's 34 padding" - small, cosmetic overshoot; reason not recorded.
- review read: `reviews/s648f1-medium2.md` findings 5/5 "The base arrange still gets the uncapped bounds.Width" - 0 important; 1 to 5 small, listed and not fixed.
- Skipped #1 (`reviews/s648f1-medium2.md`): "The base arrange still gets the uncapped bounds.Width" - small; reason not recorded.
- Skipped #2 (`reviews/s648f1-medium2.md`): "so a turn that did not apply still passes" - small; reason not recorded.
- Skipped #3 (`reviews/s648f1-medium2.md`): "Four expect-log markers are bare fragments" - small; reason not recorded.
- Skipped #4 (`reviews/s648f1-medium2.md`): "so the title room is one gap short on Store" - small; reason not recorded.
- Skipped #5 (`reviews/s648f1-medium2.md`): "still point at the 2026-11-08 grown-up mock frames" - small; reason not recorded.
- review read: `reviews/s648f1-medium3.md` findings 1/1 "an empty untracked file sits in the worktree root" - 0 important (the pause step in `store-tablet.yaml`); #1 is gone (a temporary log of the tablet run, never committed).
- Skipped #2 (`reviews/s648e2-medium3.md`): "assertVisible id: PreviewEnd` appears twice in a row" - small, not promoted; listed under part E's small findings.

Part F piece 2 findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`). `reviews/s648f2-check2.md` is a broken draft, replaced by `reviews/s648f2-check2-2.md`.

- review read: `reviews/s648f2-high.md` findings 10/10 "Esc with the end-of-preview pop-up open leaves the whole preview instead of closing the pop-up" - 1 to 4, 7 and 8 fixed (its Outcome section); 5, 6, 9, 10 skipped (below).
- Skipped #5 (`reviews/s648f2-high.md`): "The lock row's tooltip is set once at build" - small; not promoted.
- Skipped #6 (`reviews/s648f2-high.md`): "Rail presses share `_endChosen` with the end-sheet choices" - small; not promoted.
- Skipped #9 (`reviews/s648f2-high.md`): "`CornerSizes.RailLockHeight` is set to 52 for the Windows corner but nothing reads it" - small; not promoted.
- Skipped #10 (`reviews/s648f2-high.md`): "The class comment promises `ok ...` or `failed ...`" - small; not promoted.
- review read: `reviews/s648f2-medium.md` findings 5/5 "`FitBookButtonsColumn` reads `BookHeaderGrid.Width`" - 0 important; 1 to 5 small, listed and not fixed.
- Skipped #1 (`reviews/s648f2-medium.md`): "says the grid's width does not depend on its children" - small; not promoted.
- Skipped #2 (`reviews/s648f2-medium.md`): "The corner-lock subscription is added in `MarkPreview`" - small; not promoted.
- Skipped #3 (`reviews/s648f2-medium.md`): "`DropPreviewRailWhenLocked` returns while `_endChosen` is set" - small; not promoted.
- Skipped #4 (`reviews/s648f2-medium.md`): "The split depends on `PreviewRailShown`" - small; not promoted.
- Skipped #5 (`reviews/s648f2-medium.md`): "`TextStyleOf(_layoutKind, Surface.Mode)` and `Surface.SetTextStyle` use the saved mode" - small; not promoted.
- review read: `reviews/s648f2-check.md` findings 4/4 "the Windows filter panel is built once and rebuilt only when the number of books changes" - 1 (important) fixed (`reviews/s648f2-check2-2.md` confirms it for purchases, a new book list and a language change); 2 to 4 skipped (below).
- Skipped #2 (`reviews/s648f2-check.md`): "the chip gap moved from Margin to Padding of the host that carries the tap" - small; not promoted.
- Skipped #3 (`reviews/s648f2-check.md`): "the panel hides or shows in a later dispatch" - small; not promoted.
- Skipped #4 (`reviews/s648f2-check.md`): "`DesktopTips.TextScale` makes a new WinRT `UISettings` on every read" - small; not promoted.
- review read: `reviews/s648f2-check2-2.md` findings 2/2 "a finished download does not re-render All books, so the docked panel keeps the old offer" - 0 important; 1 and 2 small, listed and not fixed.
- Skipped #1 (`reviews/s648f2-check2-2.md`): "a finished download does not re-render All books, so the docked panel keeps the old offer" - small; not promoted.
- Skipped #2 (`reviews/s648f2-check2-2.md`): "a chip that was on when its choice stopped being carried stays shown after it is turned off" - small; not promoted.

Part F piece 3 findings files (outside the repo, in the worktrees' `reviews/` folder; check with `--root D:/ReadTheStupidText-worktrees`). Where a file has no Outcome section the fixer's reason is not recorded. `reviews/s648f3-medium5.md` was not read for this record; its finding 1 is the one `reviews/s648f3-medium6.md` checks.

- review read: `reviews/s648f3-high.md` findings 10/10 "`ApplyTwoPaneBar` returns early when the chrome is a rail" - 1 to 6, 8 and 10 fixed (its Outcome section: 1 to 4 important, 5, 6, 8, 10 small fixed with them); 7 and 9 skipped (below).
- Skipped #7 (`reviews/s648f3-high.md`): "keeps the old language until the next fold or resize" - small; the Outcome section: "skipped listed in the slice, not fixed in this PR".
- Skipped #9 (`reviews/s648f3-high.md`): "TalkBack and VoiceOver cannot reach it" - small; the Outcome section: "skipped listed in the slice, not fixed in this PR".
- review read: `reviews/s648f3-medium.md` findings 4/4 "The shared wait overlay spans two rows but not the three columns" - 1 to 3 fixed (its Outcome section); 4 skipped (below).
- Skipped #4 (`reviews/s648f3-medium.md`): "A parent who scrolled up to re-read is pulled back at the next sentence" - the reviewer calls it "a choice to note in the slice, not a defect" (D6 asks for the follow-scroll); listed, not fixed.
- review read: `reviews/s648f3-medium2.md` findings 1/1 "the panel's 8 px top margin is a literal in two places" - 0 important; the one small finding is skipped (below).
- Skipped #1 (`reviews/s648f3-medium2.md`): "the panel's 8 px top margin is a literal in two places" - small, cosmetic; not promoted, listed, not fixed.
- review read: `reviews/s648f3-medium3.md` findings 3/3 "writes the host's row span 1 whenever there are no panes" - 1 (important) fixed (`reviews/s648f3-medium4.md` coverage notes confirm the rail's row span); 2 and 3 skipped (below).
- Skipped #2 (`reviews/s648f3-medium3.md`): "a lock message stops at the bar's top edge" - small, cosmetic and rare (the overlay is short-lived); not promoted, listed, not fixed.
- Skipped #3 (`reviews/s648f3-medium3.md`): "only TERM and the MAX timeout reach `cleanup`" - small, a documentation point about the test script; not promoted, listed, not fixed.
- review read: `reviews/s648f3-medium4.md` findings 4/4 "The natural line pitch is worked out as `LinePitch(read) / _label.LineHeight`" - 1 (important) fixed (the pitch chain with its generation, checked by `reviews/s648f3-medium6.md`); 2 and 4 skipped (below). Finding 3 (iOS `ApplyMarks` and the spacing) fixed, checked by `reviews/s648f3-medium5.md` ("the fixes for findings 1 and 3 of s648f3-medium4").
- Skipped #2 (`reviews/s648f3-medium4.md`): "so a new font or size is never measured" - small and rare (one preview holds one book); not promoted, listed, not fixed (reason not recorded by the fixer).
- Skipped #4 (`reviews/s648f3-medium4.md`): "would override the UILabel's own centring" - small, iOS only and unconfirmed (MAUI normally leaves a paragraph style); not promoted, listed, not fixed (reason not recorded by the fixer).
- review read: `reviews/s648f3-medium6.md` findings 4/4 "QueuePitchCheck has no generation" - 0 important; 1 to 4 small, listed and not fixed.
- Skipped #1 (`reviews/s648f3-medium6.md`): "rewrites Label.LineHeight and the native spacing without bumping `_pitchGeneration`" - small; the reviewer rates it needing two preview pages on the same font within 640 ms; not promoted.
- Skipped #2 (`reviews/s648f3-medium6.md`): "does not check it is still in force" - small, iOS only and unconfirmed; not promoted.
- Skipped #3 (`reviews/s648f3-medium6.md`): "caches nothing and queues nothing" - small, bounded and a missed fit only; not promoted.
- Skipped #4 (`reviews/s648f3-medium6.md`): "QueuePitchCheck has no generation" - small, it writes only the log; not promoted.
- review read: `reviews/s648f3-medium7.md` findings 3/3 "no longer proves the preview opens on page 1" - 0 important; 1 to 3 small, listed and not fixed.
- Skipped #1 (`reviews/s648f3-medium7.md`): "no longer proves the preview opens on page 1" - small, test flow only; not promoted.
- Skipped #2 (`reviews/s648f3-medium7.md`): "the flow now accepts 1 or 2 there" - small, a header comment; not promoted.
- Skipped #3 (`reviews/s648f3-medium7.md`): "has no Pause" - small, a flake risk only (it passed in the 2026-12-20 runs); not promoted.
- review read: `reviews/s648f3-medium8.md` findings 2/2 "the reset-to-top scroll reports FallbackReason.TapFailed" - 0 important; 1 and 2 small, listed and not fixed.
- Skipped #1 (`reviews/s648f3-medium8.md`): "the reset-to-top scroll reports FallbackReason.TapFailed" - small, not a behaviour bug (the reason name only); not promoted.
- Skipped #2 (`reviews/s648f3-medium8.md`): "the words-panel auto-scroll (follows the sentence being read) reports FallbackReason.TapFailed" - small; a new reason would also have to join the Worker's list; not promoted.
- review read: `reviews/s648f3-merge-medium.md` findings 3/3 "693b B3's preview language button is never visible in the two-pane previews" - 1 (important) fixed (`PlacePreviewTrailing`; `reviews/s648f3-medium9.md` found nothing); 2 and 3 skipped (below).
- Skipped #2 (`reviews/s648f3-merge-medium.md`): "The end sheet's `Member` flag is fixed when the preview page is built" - small; not promoted.
- Skipped #3 (`reviews/s648f3-merge-medium.md`): "moves `BookPreviewFailed` blindly beside it" - small, true today (all three stay in one stack); not promoted.
- Suite run / clean check: `reviews/s648f3-medium9.md` (check pass on the fix of the merge finding): 0 important, no numbered findings, so no review-read quote.