### Slice 775 — Dino: new books on the child's shelf, the preview's end, and the new book page with offers and paperbacks
**Product:** Dino

*Planned.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the shelf and the book page are useful without search, authors or the new Plus page.

**Untried:** whether Apple's server API still lists an in-app purchase's normal price, per country, while a temporary price is running (part B); which price the Google and Microsoft price reads give on a real discounted book (part A)

**Analytics:** `preview_started` gains the detail `shelf` or `book_page`: where previews start; `preview_end_choice` gains `for_grown_ups` and `back_to_books`: do children hand the phone over; `book_page_opened` gains `preview_end`: does the shelf lead to the page; `book_offer_state` detail `buy`, `offer`, `plus_only`, `connect` when a paid book's page is shown: what buyers see; `purchase` as today; `after_purchase_choice` detail `shelf` or `store`: what they do after buying; `paperback_shown` and `paperback_opened` detail the link's language, with the book: is the Amazon row used.

**Touches:** `src/Dino/DinoReader.Core/BookPagePlan.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `worker/stories.ts` (over 20 lines); each part below has its own full line

## Why

Owner, 2026-12-30:

- Shelf: "Books not owned show a "New" badge and a small lock mark, never a price. A tap opens the free preview straight away, never the lock. For Plus members every book opens in full, with no lock mark. … Child side: no prices, plan names, Buy buttons or outside links. A book just bought comes first on the shelf."
- Preview: "ends on "To be continued…": "Back to my books" (main) and "For grown-ups" (quiet), which opens the lock, then that book's page."
- Offers: "the normal price crossed out in red, the offer price, and an "Offer" tag. The crossed-out price must be a real price in the buyer's currency. … If it isn't known, show only the current price." On the iPhone: "dont we have an api to call from ours? cant we return this?"
- Plus only: "the listing says paid, the store answered, and it has no product for the book. Show Preview and Dino Plus, and no single price. … If the store did not answer, keep today's "connect" note and never call it Plus only. This replaces "can't be bought right now" (Slice 358)."
- Paperbacks: "Use the language selected at the top. If there is no copy in it, link to the English one and say "in English"." And: "it should be dynamic. have a table in the db and I keep updating it with a skill."
- After buying: "Thank you!" with 2 choices. "Back to the shelf" locks. "Keep looking in the store" stays unlocked."

## Design

- C1, `docs/design/dino-reader/2026-12-30-store-plus-lock/project/` (<https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe>): `Main` (shelf), `Preview`, `PreviewEnd`, `Book`, `Purchase`, `Thanks`, `ShelfAfter`.
- C2, `docs/design/dino-reader/2026-12-30-shop-search-authors/project/` (<https://claude.ai/artifact/4W7WueZ3aqcReLuhaqKjHH>): `Offer`, `PlusOnly`, `Paper`. C1's `Book` wins for the page's shape (cover, facts, languages, Preview, blurb, "Keep the story going", "This book" card, Dino Plus card); C2 gives the crossed-out price, the "Offer" tag, the paperback row and "More by …".
- Not built: the greyed-out £1.99 row of `PlusOnly` and `Paper`.
- Not designed, so today's screens stay: purchase loading and errors, the Plus member's store, tablet, bedtime, German and Arabic layouts. A state with no board (waiting, finishing, prices loading, payments blocked) keeps today's strip, placed in the "This book" card.

## What is known (read 2026-12-30)

- The shelf shows only downloaded books; a sold, unbought copy is hidden while locked (`GalleryPage.xaml.cs`, about line 959). The preview opens only from the Store's book page.
- **One price is shown on every paid book:** `BookAccess.PriceOf` takes the price of the group's one product, The Goldilocks book (Slice 647a). So today no book can be on offer alone, and none can be seen to have no product.
- Prices are kept as text and a currency; there is no amount and no normal price (`IBookPurchases`, `PriceMemory`).
- **Google Play** (Billing Library 9.1 in the app) gives `fullPriceMicros` and the discount for a discounted one-time product. **Microsoft** gives `FormattedBasePrice` beside `FormattedPrice`, with `IsOnSale`; the plain numbers come only as text and only from Windows 11 22H2. **Apple's StoreKit** gives the current price only.
- **Apple's server API can fill that gap:** `GET /v1/inAppPurchasePriceSchedules/{id}/manualPrices` and `/automaticPrices`, with `filter[territory]` and `include=inAppPurchasePricePoint,territory`, return `customerPrice`, the currency, `startDate`, `endDate` and `manual` per country (Apple's reference, read 2026-12-30). StoreKit gives the buyer's store country (`Storefront.countryCode`, three letters). Nothing in the repo reads either today.
- **What others do** (RevenueCat's forum, read 2026-12-30): type the old price in by hand, or keep a second full-price product and cross out its price. Both go stale or need a product nobody buys. Reading Apple's own schedule avoids both.
- The Worker has no App Store Connect key; the GitHub workflows have one. The Worker's list is rebuilt within about 1 to 6 minutes. Old apps ignore unknown fields.
- A store that answers without a product: Google lists it as unfetched, Apple leaves it out, Microsoft leaves it out of `Products` with no error (its own sample treats it so; the reference does not say).
- Live database: one D1, `dino-stats`; `worker/schema/*.sql` is applied by the deploy. No skill writes rows today. `printProductId` in the list is another app's product, not a paperback.

## Decisions

Owner: the quotes above.

Decided by this session (the first four were in the plan the owner answered with "plan it"):

- The child's shelf shows every book of the store. The family's own books come first, in today's order (a book just bought is first); the others follow, newest first. They have no ⋮ and are not in the reorder view. Offline, the last list and saved covers show; a preview that cannot load says so in a calm line.
- A copy that is locked (never bought, or Plus ended) looks and acts like a book not owned: lock mark and preview. "New" shows only on books that were never on the shelf. The "why are these locked" banner shows only while unlocked, since the child side names no plans.
- A preview started by a grown-up on the book page ends back on that page and does not lock.
- A tap on a book a Plus member has not downloaded starts the download and opens it, with today's download ring.
- **An iPhone offer shows only when three things agree:** our server's offer row for the buyer's country is running today, its offer price equals the price StoreKit shows, and the currencies match. Otherwise only StoreKit's price shows. StoreKit's price is always the one the buyer pays.
- The Apple price table is a file our daily GitHub job writes to R2, the store's live-data route, and the Worker serves. The App Store Connect key stays out of the Worker. The job also runs by hand after an offer is set.
- An offer shows as an offer only when the normal price is higher than the current one, on every store.
- Legal note for whoever sets an offer: in the EU the crossed-out price must be the lowest of the 30 days before it (Directive 98/6/EC, article 6a). The job warns when a schedule breaks that.

## Work

**A. Each book has its own price, with the offer**
**Touches, part A:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/PriceMemory.cs` (over 20 lines), `src/Dino/DinoReader.Core/BookPrice.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/StoreKit2Bridge.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/FakePurchases.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/BookPriceTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PriceMemoryTests.cs` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [ ] **A1.** Probe: read the price of one paid book's own product on each store with the released products, and write here every field it gives (price, normal price, amount, currency), and what a made-up product id gives. No store change: a real discount is read only if one is running.
- [ ] **A2.** `BookPrice`: the shown text, the amount and currency when the store gives them, and the normal price when the store gives one that is higher. The price read asks for every paid book's own product; the group price is no longer shown for another book. Keep Slice 647's retries and Slice 754's quiet states, and measure that the first price is not slower than today.
- [ ] **A3.** The state **Plus only**: listed as paid, `StoreAnswer.Answered`, and no product for this book. Prices still loading, a failed or partly failed read, purchases forbidden and payments blocked are never Plus only.
- [ ] **A4.** Tests: Plus only is never shown for any `StoreAnswer` but `Answered`; an offer needs a real higher normal price in the same currency; one missing product leaves the other books' prices alone.

**B. The iPhone's normal price comes from our server**
**Touches, part B:** `.github/scripts/apple-book-prices.mjs` (new) (over 20 lines), `.github/scripts/apple-book-prices.test.mjs` (new) (over 20 lines), `.github/workflows/dino-apple-prices.yml` (new) (over 20 lines), `worker/apple-prices.ts` (new) (over 20 lines), `worker/apple-prices.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `src/Dino/DinoReader.App/Purchases/AppleOfferClient.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPrice.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/AppleOfferTests.cs` (new) (over 20 lines), `.github/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (fills its normal price)

- [ ] **B1.** Probe, read only: read the manual and automatic prices of 2 live books with the existing key and write here what comes back per country. Say whether a schedule with a temporary price keeps the normal price before and after it. If it does not while the offer runs, the job keeps the last normal price it read itself; that is the fallback and needs no other design.
- [ ] **B2.** The job: once a day and by hand, it reads every paid book's schedule, writes one file (product, country, currency, normal price, offer price, first and last day) to R2 and keeps yesterday's normal prices. It only reads from Apple. A failed read leaves the old file.
- [ ] **B3.** `GET /api/stories/apple-prices?country=GBR`: that country's offers only, cached for a short time; an unknown country gives an empty list.
- [ ] **B4.** The iPhone app asks for its store country's offers beside the price read, never waits for it, and applies the three-way check above.
- [ ] **B5.** Tests: another currency, a different current price, an offer that ended or has not begun, and no answer all show the current price only.

**C. The child's shelf and the end of the preview**

*In progress (claimed).*
**Touches, part C:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (over 20 lines), `src/Dino/DinoReader.App/ShelfTileSync.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfOrder.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfBooks.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/ShelfLockRules.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/PreviewStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/ShelfPress.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Preview*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/PaidShelf*.resx` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfLockRulesTests.cs` (over 20 lines), `.maestro/dino/store-preview.yaml` (over 20 lines), `.maestro/dino/shelf-new-books.yaml` (new) (over 20 lines), `.maestro/dino/store-tablet.yaml` (under 20 lines), `.maestro/dino/store-fold.yaml` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/FreePreviewTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfPressTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockedScreenTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/TileOverlay.xaml` (under 20 lines), `src/Dino/DinoReader.App/TileOverlay.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.PaidShelf.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksHandOff.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiUsageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PurchaseStoreCodeSourceTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PushedPageBackArrowSourceGuardTests.cs` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [ ] **C1.** The shelf's list (Core, pure): own books, then every other store book, with "New" and the lock mark by the rules above; for a Plus member no lock mark. Works for a shelf of 5, 23 and 200 books without a slower start (measure).
- [x] **C2.** A tap on a book not owned opens its preview at once, locked or not, with a loading state over 500 ms. It never opens the lock.
- [x] **C3.** The preview's end as drawn: "To be continued…", "That was a peek at …", "Back to my books", "For grown-ups". The latter opens the lock and then that book's page; leaving the lock returns to the shelf. The old buttons with a price and the plan name go from the child's side. A preview from the book page returns there.
- [x] **C4.** The events of this part, each with a test.
- [x] **C5.** Tests: a new book never opens the lock; no price, plan name, Buy or outside link can be reached while locked (a test over every text and button of the locked screens); a member's shelf has no lock mark; a bought book is first.

*Built so far (cloud, 2026-12-30):* the pure shelf list (`ShelfBooks.cs`, now safe by itself for the caller's sets, one cover per store id, a calm `PreviewUnavailable` tap result for a copy the store no longer lists; `ShelfEver` keeps which books were ever on the shelf) with its tests; the child's locked shelf draws it (`GalleryPage.ShelfPreview.cs`, `StoryTile.Previewing`, "New" pill and lock mark in the tile template, covers fetched four at a time); a tap previews, downloads-and-opens (a Plus member) or says calmly there is no preview, and never asks for the lock; the end of the preview has only "Back to my books" and "For grown-ups" (every price, plan and Buy text, key and plan flag is gone from it and from all 22 language files); "For grown-ups" asks the real gate, then the Store opens that book's page (`BookPageHandOff`, origin `preview_end`); a preview from the book page ends back on that page; events `preview_started` (`shelf`), `preview_end_choice` (`back_to_books`, `for_grown_ups`; the three older words stay in the Worker's list) and `book_page_opened` (`preview_end`), each with a test; `LockedScreenTests` reads every locked-screen source and fails on a new text key, button, choice, price or outside link. Paid books switched off or an unreadable config keep the old shelf (no store list on it). The Maestro flows (`store-preview`, `store-tablet`, `store-fold`, `ios-preview-language`, new `shelf-new-books`) are written, not run.

*Not yet verified:* C1's start of the app with a shelf of 5, 23 and 200 books, measured on a device (the box stays open for that); every app file of this part was written without a build (MAUI, XAML and platform code): the shelf, the tile marks, a tap, the preview from the shelf on a phone, a tablet, the Windows head and the iPhone, the end sheet's texts in Farsi and Arabic, "For grown-ups" through the real gate to the book page, and a Plus member's tap that downloads and opens. `tools/desktop-vm/checks/dino-store.ps1` still presses the removed `PreviewEndPlus`, `PreviewEndBuy` and `PreviewEndBack` (about 45 changed lines, over the 20 this part may change there): its Plus and Buy exits and its end-pop-up id need a rewrite by the slice that owns that file. Other known gaps: the shelf shows the store's last saved list, so a new book appears after the Store has been read once and the shelf is built again; a book bought but not yet downloaded sits among the other store books until its copy lands; an existing install shows "New" on every store book not yet on its shelf; the iPhone twin of `shelf-new-books` is not written.

**D. The book page, buying and "Thank you!"**
**Touches, part D:** `src/Dino/DinoReader.Core/BookPagePlan.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/BookPageText.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StoreRow.Pill.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs` (over 20 lines), `.maestro/dino/store-locked-shelf-buy.yaml` (over 20 lines), `.maestro/dino/ios-store-locked-shelf-buy.yaml` (over 20 lines)
**Waits for:** A (shows its offer and Plus only states)

- [ ] **D1.** The page as drawn, with "This book" (price, "Pay once. It stays yours.", "Buy this book") above the Dino Plus card. The offer look on the page, in the store's rows and on the author page comes from one shared view.
- [ ] **D2.** Plus only: Preview and the Dino Plus card, no single price and no strip. "Can't be bought right now" and its texts go. The store not answering keeps today's "connect" note.
- [ ] **D3.** The trial words on the Plus card show only when the store says this person can have a trial.
- [ ] **D4.** "Thank you!" after a finished purchase: "Back to the shelf" locks and shows the book first on the shelf; "Keep looking in the store" stays unlocked. The download goes on behind it. A purchase that is waiting or finishing keeps today's screens.
- [ ] **D5.** `book_offer_state` and `after_purchase_choice`, each with a test; the page's states tested one by one, on a phone, a tablet and Windows.

**E. Paperbacks: a table, a skill and the row**
**Touches, part E:** `worker/schema/paperbacks.sql` (new) (under 20 lines), `worker/paperbacks.ts` (new) (over 20 lines), `worker/paperbacks.test.mjs` (new) (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `.claude/skills/paperback-links/SKILL.md` (new) (over 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (new) (over 20 lines), `tools/dino/paperbacks/paperbacks.test.mjs` (new) (over 20 lines), `CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `src/Dino/DinoReader.Core/PaperbackLink.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/PaperbackLinkTests.cs` (new) (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** D (the row sits on its page)

- [ ] **E1.** The table `paperbacks` in the live database: book id, language, link, date changed; one row per book and language. The deploy creates it.
- [ ] **E2.** The list carries `paperbacks` per book (language and link); a book without one has no field. The shared list's version number goes up.
- [ ] **E3.** The skill `paperback-links`, for "add the paperback of <book>", "change", "remove" and "show the paperbacks". Its script takes a book's name or id, a language and a link. It checks that the book is in the live list, that the language is one of the book's, and that the link is an Amazon product page that opens; it shortens the link to its product number and drops tracking parts. It shows the change, writes the one row, then reads the live list until the change is there and says so. It writes only this table.
- [ ] **E4.** The row "Buy the paperback · On Amazon": the link in the language chosen at the top; without one, the English link with "in English"; without either, no row. It opens outside Dino with no second check. No tracking or partner code is added.
- [ ] **E5.** `paperback_shown` and `paperback_opened`, each with a test.
- [ ] **E6.** Tests: falls back to English and says so; no row without a link; a bad link in the table never breaks the book's place in the list.
- [ ] **E7.** Fill the table with the owner's links when they are given; until then no row shows. The boards' three books (Freddy and the Slipper, X Marks the Treasure, Love from Seagull Island) are examples.

## Verification

- `node .github/scripts/test-map.mjs run` and the Worker tests.
- S21, an iPhone build and the Windows VM: shelf, preview, "For grown-ups", lock, page, buy with a test account, "Thank you!", both choices, and the locked shelf after it.
- Live: the skill adds a test link to one book, `GET /api/stories` shows it, the app shows the row, the skill removes it.
- Offers are proven with test data; a real offer is checked when the owner first runs one.
