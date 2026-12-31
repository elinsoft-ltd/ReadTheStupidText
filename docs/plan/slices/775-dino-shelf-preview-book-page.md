### Slice 775 — Dino: new books on the child's shelf, the preview's end, and the new book page with offers and paperbacks
**Product:** Dino

*In progress (2026-12-31): part A merged as PR #2825 (d89163a9b), A1 and A2 stay open for the reading on released products; part B merged as PR #2892 (9f16a7a7f), not live yet (waits for the next batched release); part C merged as PR #2828 (f7f7a1174), C1a, C1c and C1d in PR #2854, C1 stays open for C1e; parts D and E not built.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the shelf and the book page are useful without search, authors or the new Plus page.

**Untried:** which price the Google and Microsoft price reads give on a real discounted book (part A)

**Analytics:** `preview_started` gains the detail `shelf` or `book_page`: where previews start; `preview_end_choice` gains `for_grown_ups` and `back_to_books`: do children hand the phone over; `book_page_opened` gains `preview_end`: does the shelf lead to the page; `book_offer_state` detail `buy`, `offer`, `plus_only`, `connect` when a paid book's page is shown: what buyers see; `purchase` as today; `after_purchase_choice` detail `shelf` or `store`: what they do after buying; `paperback_shown` and `paperback_opened` detail the link's language, with the book: is the Amazon row used.

**Starts after:** part A: none. Part B: Slice 786 part E. Part C: none. Part D: none. Part E: Slice 786 part B.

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
- Apple's prices are read by the daily GitHub job of Slice 786 part E into the database table `product_prices`, and the Worker serves them. The App Store Connect key stays out of the Worker. The job also runs by hand after an offer is set. (Changed 2026-12-30: it was a file in R2; owner: "2- agreed 3- ok".)
- An offer shows as an offer only when the normal price is higher than the current one, on every store.
- Legal note for whoever sets an offer: in the EU the crossed-out price must be the lowest of the 30 days before it (Directive 98/6/EC, article 6a). The job warns when a schedule breaks that.

## Work

**A. Each book has its own price, with the offer**

*Built (part A), merged as PR #2825 (d89163a9b); A1 and A2 stay open for the reading on released products.*
**Touches, part A:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/PriceMemory.cs` (over 20 lines), `src/Dino/DinoReader.Core/BookPrice.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/StoreKit2Bridge.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/FakePurchases.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/BookPriceTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PriceMemoryTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PriceWithoutGroupProductTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PriceReadRetryTests.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/PriceAnswerJudge.cs` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [x] **A1.** (code built; the reading itself is a check under *Not yet verified (part A)*, so parts B and D and Slice 777 do not wait for it) Probe: read the price of one paid book's own product on each store with the released products, and write here every field it gives (price, normal price, amount, currency), and what a made-up product id gives. No store change: a real discount is read only if one is running. Open: a `.dbg` Android build gets no Play products, the Windows VM is offline and no iOS route reads the real App Store, so this needs a store-installed build with this change.
- [x] **A2.** (built; the timing on devices is a check under *Not yet verified (part A)*) `BookPrice`: the shown text, the amount and currency when the store gives them, and the normal price when the store gives one that is higher. The price read asks for every paid book's own product; the group price is no longer shown for another book. Keep Slice 647's retries and Slice 754's quiet states, and measure that the first price is not slower than today.
- [x] **A3.** The state **Plus only**: listed as paid, `StoreAnswer.Answered`, and no product for this book. Prices still loading, a failed or partly failed read, purchases forbidden and payments blocked are never Plus only. (Built in a cloud batch: `BookAccess.IsPlusOnly`, `StoreCardPlan.PlusOnly`; its action stays `NotForSaleNow`, so today's screens do not change.)
- [x] **A4.** Tests: Plus only is never shown for any `StoreAnswer` but `Answered`; an offer needs a real higher normal price in the same currency; one missing product leaves the other books' prices alone. (`tests/Dino/DinoReader.Tests/BookPriceTests.cs`; the old group-price tests in `PriceWithoutGroupProductTests`, `PriceReadRetryTests` and `BookAccessTests` were rewritten to the new rule.)

**Part A, what the cloud batch built (batch 1)**

- `BookPrice` (Core): the shown text, amount, currency, normal text, normal amount and the store's on-sale flag. `IsOffer` is true only when both amounts exist and the normal one is higher in a real currency (Google Play, Apple), or, for text-only Microsoft, when the store says on sale and the two texts differ. A normal price that is not higher is dropped when the value is made. Google Play gives the normal price as an amount only, so **part D writes the crossed-out text from `NormalAmount` and `Currency` in the buyer's own format**; `CrossedOut` holds text only when the store wrote it (Microsoft). Apple's normal price is empty here: `BookPrice` already has the two fields part B fills.
- `PurchaseSnapshot.Details` and `PriceAnswer.Details` (by product id) carry the details beside the unchanged `Prices` text (the price the buyer pays). `BookPurchases` keeps live details per session (`KeepDetails`, same rule as the kept prices; an old offer never outlives its price) and hands the plan the detail only when its shown text equals the price the card shows.
- **The price shown is the price of the product Buy buys.** Found on `main`: `StorePage.BuyAsync` (`StorePage.xaml.cs` about line 1552) buys `row.Item.Products.FirstOrDefault(p => !SubscriptionProducts.Is(p))`, the book's own product, while `BookAccess.PriceOf` showed the price group's product first (Slice 647a) and then any other product of the book (a bundle's too). So a book could show Goldilocks' price and charge its own. Now `BookAccess.BuyProductOf` is that same rule and `PriceOf` reads only that product; a group's or a bundle's price is never shown for a book. `StorePage.xaml.cs` was not changed (part D's file); a test (`The_price_shown_is_the_price_of_the_product_the_buy_button_buys`) pins the equal rule, and part D must call `BookAccess.BuyProductOf` there instead of repeating it. What is bought did not change.
- One batched ask: `PriceProductsOf` asks every paid book's own product plus the plans in one list, no group product. Android splits a longer list with `PriceBatches.Split` (100 products a call; a failed batch fails the read, so nothing is Plus only, and the batches that worked keep their prices); Windows already answers for every add-on in one call; iOS asks once (Apple documents no limit). The old second ask for "the books' own products when the group has none" has nothing left to ask (`OwnProductsToAsk` is empty, `MissingGroupReport.Take` is null); remove that dead code in a later cleanup.
- Old saved prices: `PriceMemory` keeps its file format. A saved entry is read only by the card whose own product it belongs to (test `A_group_price_a_former_version_saved_is_never_shown_for_another_book`), and ages out after 24 hours.
- **Analytics:** no new event. `prices_missing` still counts a Plus only book (it is a paid book with no live price on an answered read), and `billing_error` is unchanged; part D decides whether Plus only stays counted as a missing price.
- The pretend store (`FakePurchases`) prices each book's own product, gives amount and currency, and has `OfferProducts` (a test fills it; no hook word yet) and `UnpricedProducts` for a Plus only book.
- A1 probe logging, one line per read on each head (field names and product ids only, no price text): `price fields: priced=<n> of=<n> no_product=[ids] <id>[amount=.. currency=.. normal=..]` (Android, iOS) and `price fields: priced=.. no_price=[ids] <id>[currency=.. normal=.. sale=..]` (Windows).
- Batch 3 (commit 36568f3b1): Plus only needs the price read to have ended (`BookAccess.Plan` and `IsPlusOnly` take `priceRead`, from `BookPurchases.PriceReadEnded`). A change in only the kept details asks for a redraw (`SameDetails`). The Windows `no_price` list also names asked ids the Store left out.

**Stale tests deleted (done, batch 1).** The 10 tests that described the old group rule are gone: 3 from `PriceReadRetryTests.cs` and 7 from `PriceWithoutGroupProductTests.cs` (with the helper `StoreWithoutGroup`); the other tests of both files stay (refusal, owned-query limit, told early, prices count, earlier live price gives way). The rules they covered that `BookPriceTests` did not yet cover now have tests there: a failed read keeps its code, asks no second time and leaves the earlier prices; a price that changed is replaced by the next read; own prices still show while the owned query is silent. The group never asked or shown, no second ask and `MissingGroupReport` null were already there.

**Store APIs (vendor docs read on the PC, 2026-12-30)**

- Google Play Billing 9.1, `ProductDetails.OneTimePurchaseOfferDetails`: <https://developer.android.com/reference/com/android/billingclient/api/ProductDetails.OneTimePurchaseOfferDetails> (`getPriceAmountMicros()` long, `getPriceCurrencyCode()`, `getFullPriceMicros()` Long, null for an offer without a discount, `getFormattedPrice()`). `QueryProductDetailsParams.Builder.setProductList` names no limit: <https://developer.android.com/reference/com/android/billingclient/api/QueryProductDetailsParams.Builder>.
- Android binding 9.1.0.2: `FullPriceMicros` is a nullable `Java.Lang.Long`, `PriceAmountMicros` is `long`, and `QueryProductDetailsResult.UnfetchedProductList` has `ProductId` and `StatusCodeValue`.
- Microsoft `StorePrice`, <https://learn.microsoft.com/en-us/uwp/api/windows.services.store.storeprice>: `FormattedPrice`, `FormattedBasePrice` and `CurrencyCode` are strings. `IsOnSale` is a bool, "True if the product is on sale; otherwise, false." The page does not say which price is paid in a sale, that both are equal without one, or what an unknown id gives.
- Apple `Product.price`: a `Decimal`, "The decimal representation of the cost of the product, in local currency." `displayPrice` is a localized `String`. `products(for:)` leaves unknown ids out and documents no limit. That a `Decimal` prints with a dot is not documented.
- Compiled: the Windows Release package and Android arm64 Debug on head 4f750cc0; the iOS app with the Swift bridge on 620e885a (run 52727852543).

**A1 must confirm on released products (the code relies on these):**

- Play: `fullPriceMicros` is non-null only while a discount runs, and `priceAmountMicros` is then the discounted price; a product id with no product comes back in `UnfetchedProductList`, not in the list.
- Microsoft: `FormattedBasePrice` differs from `FormattedPrice` and `IsOnSale` is true only during a sale; an unknown add-on is left out of `Products` with no error.
- Apple: `Product.price` and `displayPrice` are the same price the buyer pays; an unknown id is in the wrapper's `invalid` list; the amount text parses with the invariant culture.

**Device results (part A)**

- S21, on 4f750cc0: `store-locked-shelf-buy` PASS 151.9 s (it timed out once on the build before; no assertion failed), `store-prices-retry` PASS 111.3 s, `store-not-for-sale` PASS 179.5 s, `store-payments-blocked` PASS 135.6 s.
- iOS simulator, on 620e885a: `ios-store-not-for-sale` PASS 383 s.
- iOS simulator, on 4f750cc0: `ios-store-prices-retry` PASS 544 s (run 52732052443), `ios-store-payments-blocked` PASS 449 s (run 52738028679).
- Windows VM, package built from 4f750cc0: `dino-store` PASS in one run of 387 s with the check scripts of `main` (bf790d412), including the preview's end, Buy and "On the shelf". With this branch's older scripts it stopped twice on a UI Automation `FindAll` error, each time at another step and with the app alive (on 620e885a at "Back to the store" round 6, on 4f750cc0 at the Dino Plus exit). The passing run needed no search retry, so the cause of those two errors is not proven. The VM is offline: `price fields: priced=0`, `product details: hresult=0x803F6107`.

**Not yet verified (part A)**

- [session] A1: which fields each store gives for a released product (price, normal price, amount, currency), and what a made-up product id gives. If a store gives other fields than `BookPrice` reads, fix `BookPrice` and tell the parts that use it (B and D).
- [session] A2: the first price is not slower than before part A.
- Route: after the release, install the store build. Read the `[Purchases] price fields` lines in Android logcat, tag `RTST`, and on Windows in `%LOCALAPPDATA%\Packages\AshkanSirous.DinoReader_ddmqm8e4jr962\LocalState\purchase-trace.log`. Time the first price from the line timestamps (`product details` carries no duration). A discounted price can be read only while a real offer runs. No owner step.

**B. The iPhone's normal price comes from our server**

*Built (part B, 2026-12-31), merged as PR #2892 (9f16a7a7f).*
**Touches, part B:** `worker/apple-prices.ts` (new) (over 20 lines), `worker/apple-prices.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `src/Dino/DinoReader.App/Purchases/AppleOfferClient.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPrice.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/AppleOfferTests.cs` (new) (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (fills its normal price)

The probe and the job (once B1 and B2 here) are Slice 786 part E, items E1 to E3.

- [x] **B3.** `GET /api/stories/apple-prices?country=GBR`: that country's offers only, read from `product_prices` (the table holds two-letter countries, StoreKit gives three), cached for a short time; an unknown country gives an empty list.
- [x] **B4.** The iPhone app asks for its store country's offers beside the price read, never waits for it, and applies the three-way check above.
- [x] **B5.** Tests: another currency, a different current price, an offer that ended or has not begun, and no answer all show the current price only.

**Part B, what was built**

- Worker route `worker/apple-prices.ts`: a public GET with no key. It turns StoreKit's three-letter country into two letters and answers that country's offers only, cached for 5 minutes. A missing, malformed or unknown country is an empty list. Another method is 405, no database is 503, and a failed database read is a 500 with `no-store`.
- The Swift wrapper (`DinoStoreKit.swift`) adds `storefront` to the products answer.
- `AppleOfferClient` sends the store country and no id or account.
- `AppleOffers.Judge` (`src/Dino/DinoReader.Core/BookPrice.cs`) is the three-way check: the offer is running now, its price equals StoreKit's, and the currencies match. The normal price must also be higher.
- `AppleOfferFeed` (same file) asks in the background, at most once per 5 minutes per country, with a 10 s limit. A price read never waits for it, and it raises a price re-read only when the offers changed.
- **Analytics:** none for part B, because nothing a user sees changes yet; part D draws the crossed-out price.

*Changed while building:* the cloud batch left out `using Sirous.Reading.Application.Reading;` in `AppleOfferClient.cs`, which its Linux tests cannot see. Fixed on the PC (64c88f950); the Windows, Android and iOS C# heads then built there with 0 errors.

**Not yet verified (part B)**

- [session] The route `/api/stories/apple-prices?country=GBR` is not live until a merge to `main` without the CI skip marker deploys the Worker; then it answers a real offer once the daily price job has stored one.
- [session] On an iPhone build: the `price fields` trace line shows `storefront=GBR` and `normal=True` for a book with a running offer. Seen so far (2026-12-31, iPhone simulator, GitHub run 52917715340, this branch): the Mac built the Swift wrapper, and the app's real price read answered `price fields: priced=21 of=22 ... storefront=USA`, with no crash report. The regression flow `store-book-page.yaml` failed in that run before its first step: the runner was overloaded (load 512) and Maestro did not see the language page that the app log shows drawn; its rerun is GitHub run 52921049331, result in PR #2892. What is left needs the live route and a running offer.

**C. The child's shelf and the end of the preview**

*Built (part C, 2026-12-30), merged as PR #2828 (f7f7a1174); C1 stays open for the start-up timing.*

*Built (C1a, C1c, C1d; 2026-12-30), PR #2854: the start no longer depends on the shelf's size up to the first layout; C1 stays open for C1e.*

**Touches, part C:** `src/Dino/DinoReader.Core/KnownListing.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.Core/SavedListMemory.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/SavedListMemoryTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/FirstLayoutGate.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/FirstLayoutGateTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/ShelfIndex.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfIndexTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/StartupMarks.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KnownListingTests.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (over 20 lines), `src/Dino/DinoReader.App/ShelfTileSync.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfOrder.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfBooks.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/ShelfLockRules.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/PreviewStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/ShelfPress.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Preview*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/PaidShelf*.resx` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfLockRulesTests.cs` (over 20 lines), `.maestro/dino/store-preview.yaml` (over 20 lines), `.maestro/dino/shelf-new-books.yaml` (new) (over 20 lines), `.maestro/dino/store-tablet.yaml` (under 20 lines), `.maestro/dino/store-fold.yaml` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/FreePreviewTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfPressTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockedScreenTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/TileOverlay.xaml` (under 20 lines), `src/Dino/DinoReader.App/TileOverlay.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.PaidShelf.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksHandOff.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiUsageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PurchaseStoreCodeSourceTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (over 20 lines), `.maestro/dino/helpers/hold-grown-up-gate.yaml` (new) (under 20 lines), `.maestro/dino/helpers/hold-grown-up-gate-ios.yaml` (new) (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate.yaml` (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `src/Dino/DinoReader.App/IconView.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PreviewEndShapeTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PushedPageBackArrowSourceGuardTests.cs` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [ ] **C1.** The shelf's list (Core, pure): own books, then every other store book, with "New" and the lock mark by the rules above; for a Plus member no lock mark. Works for a shelf of 5, 23 and 200 books without a slower start (measure).
  - [x] **C1a. A 200-book list fits (found 2026-12-30, from the code, before measuring).** The live list weighs 325,279 bytes for 23 books (about 14,100 a book), so 200 books weigh about 2.8 MB, and two 1 MiB caps refuse it from about 74 books: `StoreClient.MaxListBytes` (the live answer fails) and `KnownListing.MaxSavedBytes` (the saved copy is deleted). One cap, 8 MiB, declared once in `KnownListing` and used by both; it stays a cap, so a runaway answer is still refused. `ParseSaved` compares the text's length with it and `LoadSavedListing` the file's bytes, as today. Tests: a listing of 200 books at the real size (over 2.8 MB, with non-Latin text) reads back all 200 and is savable; a text over the new cap is still no saved listing. Analytics: none (nothing a user sees changes).
  - [x] **C1b. Measure** the start-up with 5, 23 and 200 books on a device, after C1a. **Done 2026-12-30:** measured three times on the Galaxy S21 (AOT Debug, 6 counted starts per size, median ms and range); the first two are in C1c and C1d. After C1d (build of 7a7e7f8f9, same app code as PR #2854), for 5 / 23 / 200 books: first layout 1365 (1328-1418), 1394 (1349-1470), 1389 (1332-1543); shelf drawn 2239 (2179-2307), 2311 (2210-2382), 2504 (2378-2625); shelf rebuild 34 (19-51), 38 (21-75), 95 (77-121); worst main-thread stall 563 (480-589), 544 (501-644), 575 (499-591). The saved list was read after the first layout in all 21 runs, the main thread never waited for it, no crash. The list on the phone was the newer live one (335,986 bytes instead of 325,426), so this run is not on the identical list.
  - [x] **C1c. The start is slower with 200 store books (found 2026-12-30, Galaxy S21, AOT Debug build of 7d46a63f1, 6 counted starts per size, median ms and range).** First layout: 5 books 1446 (1385-1492), 23 books 1413 (1368-1531), 200 books 1531 (1500-1583). Shelf drawn: 2289 (2218-2461), 2368 (2309-2441), 2608 (2477-2794). Shelf rebuild: 17 (16-17), 22 (19-45), 91 (77-102). Worst main-thread stall: 538 (483-623), 566 (492-608), 662 (584-689). Extra time by step for 5/23/200 books: page built to handler created 172/169/250, prices read to reorder 67/83/225, reorder to shelf edit 15/30/96. Causes, *likely* (read from the code and the step times, not proven): the saved list is parsed synchronously on the main thread at start, parsed again for the shelf, and the 200 tiles are built on the main thread with one `File.Exists` each. Design: (a) one in-memory copy of the saved list per launch, a pure Core class `SavedListMemory` (own tests) shared by `StoreClient.ListedItem`, `ReadStartPricesAsync` and `SavedListAsync`; its load starts in the background when `StoreClient` is built, the file is read and parsed once, and the synchronous caller waits only for the rest of that load (the load runs on the thread pool and never needs the caller's thread or context; the wait is bounded and never cached when it gives up). (b) A successful `SaveListingAsync` replaces the copy with the already parsed list (no reparse), the file move and the memory swap under one lock, so two saves or a load begun before a save never leave an older list; a failed save keeps the old copy; `AskListAsync` drops the extra full parse by `KnownListing.IsSavable` and uses its parsed items (savable: at least one readable book and a text within `KnownListing.MaxListBytes`). (c) Every behaviour of today stays: newest save of this launch in saved order, null when empty, a damaged or too-big file deleted and reported once, a missing file is no list, an exception is never cached, the Debug guards `HideListing` and `Testing.TestStore.IsListing` still win. (d) Cheaper tiles: before `ApplyBuiltShelf` the per-book work moves off the main thread: one directory read of the `store-covers` cache into a set (a missing folder is an empty set) instead of one `File.Exists` per book, and the shown titles of the listed books, both passed into `ChildShelfTiles`; the tiles, their order, the fetch limits and a cover that arrives after the read are as before. Analytics: none, nothing a user sees changes. C1 and C1b (the re-measurement) belong to the PC.
  - [x] **C1d. The saved list is read only after the first layout (found 2026-12-30: C1c re-measured on the same Galaxy S21, AOT Debug build of 3c2bbbf5e, 6 counted starts per size, median ms and range).** First layout: 5 books 1417 (1396-1484), 23 books 1441 (1392-1514), 200 books 1528 (1507-1568). Shelf drawn: 2255 (2141-2423), 2398 (2361-2502), 2476 (2440-2562). Shelf rebuild: 17 (16-24), 25 (19-79), 55 (50-111). Worst main-thread stall: 535 (511-567), 538 (512-570), 619 (584-655). C1c made the shelf faster with 200 books (drawn 2608 to 2476, rebuild 91 to 55), but the first layout still comes about 110 ms later than with 5. 200 minus 5 books by start mark: `CreateMauiApp` end +11, activity created +42, first page built +83, first layout +117. Cause, *likely* (from the marks and the code, not proven): C1c starts the background read of the 2.8 MB list when `StoreClient` is built (`MauiProgram.cs:101`), so the parse runs beside the whole start and takes processor time and garbage collections from it; the shelf asks for the list only about 570 ms after the first layout. Design: (a) `StoreClient`'s constructor no longer starts the load. One method of `StoreClient`, called from `App.CreateWindow` at the first page's first non-empty layout (`SizeChanged` with a width and height over 0, once, on every platform and in Release too; no `Loaded` subscription), starts it and opens a gate. (b) The gate is a small pure Core class `FirstLayoutGate` (`Open()`, `WaitAsync(timeout)`; own tests: waits until opened, returns at once when already open, gives up after the timeout, opening twice is harmless). The background start readers wait for it, at most 5 seconds, so a start with no window (a push) still works: `SweepDownloadParts` as started in `App` and `ReadStartPricesAsync`, which checks for a list already fetched only after the wait. (c) A real demand (`ListedItem`, `SavedListAsync`) before the layout still loads at once, as today; everything C1c lists under (b) to (d) stays. (d) Debug-only start marks when the load begins and ends, and when the main thread has waited for it, so the next measurement proves or refutes the cause. Analytics: none, nothing a user sees changes. The re-measurement (C1b) belongs to the PC.
  - [ ] **C1e. The shelf of 200 books is drawn about 265 ms later than the shelf of 5 (found 2026-12-30, numbers in C1b).** The first layout is now level (1389 against 1365); the gap appears right after it: by start mark, 200 minus 5 books, redesigned shelf +262, shelf order +194, shelf edit +256, first cover shown +246. The real shelf today is 23 books, 72 ms behind 5. Cause, *likely* (from the marks, not proven): the 2.8 MB saved list takes about 300 ms to parse (1389 to 1689) and now overlaps the build of the shelf, and 200 tiles are built at once. Design (a redesign, not a third move of the same read): (a) first prove the cause with the marks (one run with the parse finished before the shelf asks, one with 23 tiles from a 200-book list); (b) if it is the parse: at each successful save of the list, write beside it a small shelf index (book id, version, shown titles, author, cover address and version, and the free, new and lock flags the shelf uses), written and replaced together with the list, never trusted when its stamp does not match the list; the shelf draws from the index, everything else keeps the full list; a missing, damaged or old index falls back to the full list as today; (c) if it is the tiles: draw the first screenful, add the rest after the first cover shows, in the same order, with no jump. Tests: the index reads back what the list says for 200 books, a stale or damaged index is ignored, one save replaces both. Analytics: none (nothing a user sees changes). Then measure again with 5, 23 and 200 books; C1 is ticked when the 200-book shelf is drawn within the range of the 23-book one.

resume: C1e only. Start from origin/main in a new worktree; C1a to C1d are merged with PR #2854. Measure the same way as C1b: Galaxy S21, AOT Debug build, 6 counted starts for each size, the start marks in the log.

- [x] **C2.** A tap on a book not owned opens its preview at once, locked or not, with a loading state over 500 ms. It never opens the lock.
- [x] **C3.** The preview's end as drawn: "To be continued…", "That was a peek at …", "Back to my books", "For grown-ups". The latter opens the lock and then that book's page; leaving the lock returns to the shelf. The old buttons with a price and the plan name go from the child's side. A preview from the book page returns there.
- [x] **C4.** The events of this part, each with a test.
- [x] **C5.** Tests: a new book never opens the lock; no price, plan name, Buy or outside link can be reached while locked (a test over every text and button of the locked screens); a member's shelf has no lock mark; a bought book is first.

*Built so far (cloud, 2026-12-30):* the pure shelf list (`ShelfBooks.cs`, now safe by itself for the caller's sets, one cover per store id, a calm `PreviewUnavailable` tap result for a copy the store no longer lists; `ShelfEver` keeps which books were ever on the shelf) with its tests; the child's locked shelf draws it (`GalleryPage.ShelfPreview.cs`, `StoryTile.Previewing`, "New" pill and lock mark in the tile template, covers fetched four at a time); a tap previews, downloads-and-opens (a Plus member) or says calmly there is no preview, and never asks for the lock; the end of the preview has only "Back to my books" and "For grown-ups" (every price, plan and Buy text, key and plan flag is gone from it and from all 22 language files); "For grown-ups" asks the real gate, then the Store opens that book's page (`BookPageHandOff`, origin `preview_end`); a preview from the book page ends back on that page; events `preview_started` (`shelf`), `preview_end_choice` (`back_to_books`, `for_grown_ups`; the three older words stay in the Worker's list) and `book_page_opened` (`preview_end`), each with a test; `LockedScreenTests` reads every locked-screen source and fails on a new text key, button, choice, price or outside link. Paid books switched off or an unreadable config keep the old shelf (no store list on it). The Maestro flows (`store-preview`, `store-tablet`, `store-fold`, `ios-preview-language`, new `shelf-new-books`) are written.

*Built in the cloud batch after the first device run (2026-12-30, batch 3):* (A) the flow step that failed: `shelf-new-books` taps "For grown-ups", which opens the gate, so it now runs the new helper `helpers/hold-grown-up-gate.yaml` (starts at the wait for the hold line); `pass-grown-up-gate.yaml` is the `GalleryLock` tap plus a `runFlow` of it (callers unchanged), and the iOS twin `pass-grown-up-gate-ios.yaml` got `hold-grown-up-gate-ios.yaml` the same way. (B) The end of the preview on a phone held upright is the board's full page, a fourth shape `page` in `PreviewEndSheet.cs`: background #FFF6E6, the picture over the full width (440 of 844, giving way on a small phone: the lower part keeps 300 dp), only its bottom corners round at 40, the title 32 and body 18, "Back to my books" and "For grown-ups" pinned at the bottom (padding 24 and 26, gap 12) under the scrolling words; no grabber, no scrim to tap (the scrim stays, shut to touch and hidden from a screen reader), Android Back closes it. The picture fills its frame, cropped with the focus 30 % down, as the mock's `object-position:50% 30%` (`StoreLayout.EndPagePictureFocusY`, `PreviewCoverFrame`); the page has its own picture (`NewPageCover`) and the small cover keeps `_image`. The sheet waits until it has a size before it draws, and logs `[Preview] end sheet shape=... width=...` once per opening (`ShowOnceSized`). The title uses the app's bold face. The page's own safe area keeps it below the status bar and the buttons above the home bar. The decision and the picture height are `StoreLayout.EndShapeOf` and `EndPageImageHeight` in Core, with `PreviewEndShapeTests`. A tablet and Windows keep the pop-up, two panes their own, a phone held sideways the bottom sheet; every value a shape sets is put back by the others. The debug mark prints `end sheet shape=page`. (C) Both button icons: the white two-books icon (`IconKind.TwoBooks`) before "Back to my books" and the closed lock (`LockGlyph`) before "For grown-ups", which is now made like the big button (a drawn face with no touch, a transparent real press over it, 48 high, its description for screen readers, id `PreviewEndForGrownUps`); the icons are not read out and a long translation wraps. `store-preview` closes the end with Back and checks the chip is on 2 of 2, takes `shot-775-preview-end` (row in `screenshot-frames.json`) and expects the `shape=page` mark. `store-tablet`, `store-fold`, `ios-preview-language` and `dino-store.ps1` need no change (they use ids and shapes that are kept). `LockedScreenTests` and `PurchaseStoreCodeSourceTests` still pass on the new source.

*Known gaps:* the shelf shows the store's last saved list, so a new book appears after the Store has been read once and the shelf is built again; a book bought but not yet downloaded sits among the other store books until its copy lands; an existing install shows "New" on every store book not yet on its shelf; the iPhone twin of `shelf-new-books` is not written.

**Device results (2026-12-30, part C)**

- Final app code (build 41109fa8108e): `store-preview` passed on the Android emulator (page shape logged once per opening, the picture matches the mock); `store-fold` passed on fold8 (two-pane shape once per opening, both buttons visible).
- The build just before the picture and first-draw fix (dab8287d1dd4): `store-tablet` passed; `shelf-new-books` passed on the S21 (96.8 s) and on the emulator (106 s). S21 timings: `GalleryPage.Build` 67 ms, first shelf layout 563 ms, settled 337 ms, preview open 302 ms the first time and 3 ms the second.
- Windows VM, earlier the same day, on older app code than both builds: onboarding, launch and `dino-store` passed (`tools/desktop-vm/checks/dino-store.ps1` as rewritten in commit 5f991e6ec).
- Windows VM, on the merged code (f3790b83e, `main` merged in): `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-store` passed. The end-of-preview pop-up shows the cover filling its frame, both buttons and no price; both buttons return to the book page, and Esc closes it. The one earlier stop at the voice step did not come back; cause unknown.
- Windows VM, 2026-12-31, with C1c and C1d (fd0be2d92): `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-store` passed on the first run. The first-run shelf shows its books with covers and titles, the store lists its 4 test books, and after a restart the shelf title and a book tile were there within the check's 30 s.

**Not yet verified (part C)**

- [session] The start on an iPhone with C1c and C1d: the shelf fills with its covers after the first layout (seen on the S21 and the Windows VM).
- [session] The start on Windows with a large saved store list, and a picture of the covers after a restart (the VM is offline and had 4 test books).
- [session] A preview from the child's locked shelf on Windows.
- [session] The end page on an iPhone: its shape and safe areas.
- [phone] Button text wrap in long languages (the icon rows in Farsi and Arabic too) and large text, and the picture's height on a 360 x 640 phone.
- [phone] A Plus member's tap on the shelf that downloads and opens a book.

#### For CLAUDE.md (lifted 2026-12-30)

- Lift into `worker/CLAUDE.md`, line 68, in place of its words from `book_page_opened` up to `dino_plus_opened`: "`book_page_opened` (shelf source = a store book; detail empty, `new_books` or `preview_end`), `preview_started` (shelf; detail `shelf` or `book_page`, none from apps before Slice 775), `preview_finished` (shelf; no detail), `preview_end_choice` (shelf; detail `back_to_books` or `for_grown_ups`; `buy`, `dino_plus` and `back` stay accepted for older apps)", and after the `dino_plus_opened` places add "(`preview_end` only from apps before Slice 775)". (Slice 775: docs/plan/slices/775-dino-shelf-preview-book-page.md)

**D. The book page, buying and "Thank you!"**
**Touches, part D:** `src/Dino/DinoReader.Core/BookPagePlan.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/BookPageText.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StoreRow.Pill.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs` (over 20 lines), `.maestro/dino/store-locked-shelf-buy.yaml` (over 20 lines), `.maestro/dino/ios-store-locked-shelf-buy.yaml` (over 20 lines)
**Waits for:** A (shows its offer and Plus only states)

- [ ] **D1.** The page as drawn, with "This book" (price, "Pay once. It stays yours.", "Buy this book") above the Dino Plus card. The offer look on the page, in the store's rows and on the author page comes from one shared view.
- [ ] **D2.** Plus only: Preview and the Dino Plus card, no single price and no strip. "Can't be bought right now" and its texts go. The store not answering keeps today's "connect" note.
- [ ] **D3.** The trial words on the Plus card show only when the store says this person can have a trial.
- [ ] **D4.** "Thank you!" after a finished purchase: "Back to the shelf" locks and shows the book first on the shelf; "Keep looking in the store" stays unlocked. The download goes on behind it. A purchase that is waiting or finishing keeps today's screens.
- [ ] **D5.** `book_offer_state` and `after_purchase_choice`, each with a test; the page's states tested one by one, on a phone, a tablet and Windows.

From part A: `StorePage.xaml.cs:595` `PlanHere` passes no `priceRead` (default true); part D must pass `_client.Sales.Purchases.PriceReadEnded` or make the parameter required before it shows Plus only.

**E. Paperbacks: a table, a skill and the row**
**Touches, part E:** `worker/paperbacks.ts` (new) (over 20 lines), `worker/paperbacks.test.mjs` (new) (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `.claude/skills/paperback-links/SKILL.md` (new) (over 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (new) (over 20 lines), `tools/dino/paperbacks/paperbacks.test.mjs` (new) (over 20 lines), `CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `src/Dino/DinoReader.Core/PaperbackLink.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/BookPage*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/PaperbackLinkTests.cs` (new) (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** D (the row sits on its page)

- [ ] **E1.** The table `paperbacks` is made by Slice 786 part A; read its columns in `worker/schema/books.sql`. The links live only there, so the skill's "show" also prints them all for a copy.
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

## Review

*From review:* (part A)

- review read: `reviews/s775a-b1-high.md` findings 8/8 "Store and Apple price APIs were written without a context7 query."
- review read: `reviews/s775a-b1-medium.md` findings 4/4 "StorePage's BookAccess.Plan call passes no priceRead, so it defaults to true."
- High review, 1 important (#1, vendor APIs written without docs): closed by the vendor docs read and the compiles under part A. #3 (the binding type) is closed the same way.
- High review #2, #4, #5, #8: applied in batch 3 (commit 36568f3b1), checked in `reviews/s775a-b1-medium.md`.
- Medium review on the fixes: 0 important. #1 is noted under part D.
- Skipped #4 (`reviews/s775a-b1-medium.md`): "it is the intended one-product-one-price rule and the slice file records it" - this slice's own A2 rule, a group price is never shown for another book.

#### Small review findings (not fixed)

- 4 lines, moved to docs/plan/small-findings.md

*From review:* (part C)

The findings files are in `D:/ReadTheStupidText-worktrees/reviews`; check with `--root D:/ReadTheStupidText-worktrees`.

- review read: `reviews/s775c-high.md` findings 8/8 "every store book not on the device starts a cover fetch on the first build"
- review read: `reviews/s775c-medium.md` findings 3/3 "A cover that is already on disk completes inside the build"
- review read: `reviews/s775c-b3-medium.md` findings 3/3 "A cover that fails for good"
- review read: `reviews/s775c-b3-medium-2.md` findings 9/9 "the picture is centred, not cropped around the board's"
- review read: `reviews/s775c-b4-medium.md` findings 4/4 "a reopen after a turn or resize can log the old shape."
- High review, 1 important (#1, a fetch and a full shelf rebuild for each store cover): fixed in commit 0ccef9f85, checked in `reviews/s775c-medium.md`. Its #4 (the event catalogue) is fixed in `docs/analytics/events.md`.
- Medium review on those fixes, 1 important (#1, covers already on disk used up the fetch budget): fixed in commit 77b5020fe. `reviews/s775c-b3-medium.md` is a byte-identical copy of `reviews/s775c-medium.md`.
- `reviews/s775c-b3-medium-2.md`: 0 important, 9 small; #7 (the 30 s wait before the gate helper), #8 (the helper's comment) and #6 (the picture's crop) are fixed.
- `reviews/s775c-b4-medium.md`: 0 important, 4 small; #3 (the stale line about the crop) is fixed.
- review read: `reviews/s775c2-medium.md` findings 3/3 "missing space after the comma"
- review read: `reviews/s775c2-b3-medium-2.md` findings 4/4 "a load that throws is never kept"
- review read: `reviews/s775c2-b5-medium-3.md` findings 3/3 "If the first page never lays out, the gate never opens"
- review read: `reviews/s775c2-high.md` findings 5/5 "has no production caller any more"
- High review of all of C1a to C1d at fa2271bdd: 0 important, 5 small; #1 to #4 were already listed below, #5 is new there.
- C1a to C1d: all three medium reviews had 0 important findings. `reviews/s775c2-b3-medium.md` and `reviews/s775c2-b5-medium.md` are byte-identical copies of `reviews/s775c2-medium.md`, and `reviews/s775c2-b5-medium-2.md` of `reviews/s775c2-b3-medium-2.md`. #1 of `reviews/s775c2-medium.md` (the missing space) is fixed. #2 of `reviews/s775c2-b5-medium-3.md` (a demand before the first layout waits on the main thread) is by design, C1d (c). The other small findings are open, listed below.

#### Small review findings (not fixed)

- 17 lines, moved to docs/plan/small-findings.md
- `StoreClientQuickSwitchWiringTests.TheWatchIsSizedByThePackageFetched_NotByTheRewrittenListedBytes(Standard)` failed once and passed on the rerun, on `main`'s code without this part (PR #2871, 2026-12-31: expected StandardKept, got QuickSwitched); cause not found
- tests/Dino/DinoReader.Tests/KnownListingTests.cs:86 the 200-book listing is sized in chars, not in bytes as its comment's real weight is (reviews/s775c2-medium.md #2)
- src/Dino/DinoReader.App/StoreClient.cs:182 one cap is compared with file bytes here and with chars in `ParseSaved` (reviews/s775c2-medium.md #3)
- src/Dino/DinoReader.Core/SavedListMemory.cs:101 a load that throws is not kept, so every later ask reads and reports again (reviews/s775c2-b3-medium-2.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:186 the load's delete of a damaged file can remove a good list a save has just moved in (reviews/s775c2-b3-medium-2.md #2)
- tests/Dino/DinoReader.Tests/SavedListMemoryTests.cs:92 the `Task.Run` calls here and at line 99 still pass no cancellation token; the Dino tests passed on GitHub with them (reviews/s775c2-b3-medium-2.md #3)
- src/Dino/DinoReader.Core/SavedListMemory.cs:74 `Save` holds the lock during the file move, so a main-thread ask during the first load can wait for it (reviews/s775c2-b3-medium-2.md #4)
- src/Dino/DinoReader.App/StoreClient.cs:433 `ReadStartPricesAsync` sets `_purchaseRead` only after the layout wait, so an install settling in the first seconds may run without the purchase proof; fix idea: a task that covers the wait and the read (reviews/s775c2-b5-medium-3.md #1)
- src/Dino/DinoReader.App/App.xaml.cs:86 a page that never lays out makes each price read wait up to 5 s, as a timed-out wait does not open the gate (reviews/s775c2-b5-medium-3.md #3)
- src/Dino/DinoReader.Core/KnownListing.cs:23 `IsSavable(string)` is now called only by tests, so they can stay green while the live overload changes (reviews/s775c2-high.md #5)

Also seen, not from a review:

- src/Dino/DinoReader.Core/StoreLayout.cs:448 the title's top edge in the end page's picture is slightly cut, because the mock's own crop cuts it
- On Windows the "Next sentence" tooltip can lie above the pop-up.
- Seen on the Windows VM, not checked further: on the book page the three "Inside the book" tiles were blank beige in the screenshot `store-04-book-page.png`, possibly still loading.
- src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs:25 iOS CA1422 (`UIScreen.MainScreen`), older than this part: it is an error in a Debug compile on the PC and the only one there; main's release builds (run 52659196613) compile without it

*From review:* (part B)

- review read: `reviews/s775b-b1-high.md` findings 5/5 "an unlisted exception keeps the country blocked for the session"
- High review at 154a70fbd (`reviews/s775b-b1-high.md`): 0 important, 5 small, listed in docs/plan/small-findings.md. Their line numbers are those of 154a70fbd.
- Check pass (medium) on the build fix 64c88f950 only (`reviews/s775b-b2-medium.md`): no findings.

#### Small review findings (not fixed)

- 5 lines, moved to docs/plan/small-findings.md

Also seen, not from a review:

- tools/dino/ios-queue/queue.mjs:695 `run <id>` takes an HTTP 404 on `gh run view` as "run gone" even seconds after its own dispatch (2026-12-31, runs 52917715340 and 52918145877; the first was read afterwards and was in progress). Effect: it exits 3 with the entry back to waiting while the Mac job goes on. Fix: ask again for a few minutes after the dispatch before calling a run gone. A tooling finding, not part of this slice's product work.
