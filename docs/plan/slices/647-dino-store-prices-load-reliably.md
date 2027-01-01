### Slice 647 — Dino: store prices load reliably for new users (start-up read, retries, saved prices, honest counts)
**Product:** Dino

*Plan-cleanup check 2026-12-31: the *After release* read was done (`dino_usage`, first launches since 2026-12-19, versions 1.141.5 and later, test version and Android x64 left out). "Can't buy" after retries: iOS 1 of 49 (2.0%, `prices_missing:standard`; 42 had `prices_shown`), Android 2 of 16 (12.5%, `billing_error`; 14 `prices_shown`), Windows 0 of 5 (3 `prices_shown`). Android's two, both 1.148.0: one code 3 BILLING_UNAVAILABLE (country IR, 2026-12-25), one code 2 SERVICE_UNAVAILABLE (MY, 2026-12-29). Android is over the 5% line on a small sample, so a new slice is proposed, as *After release* says; the Watch line is removed from `plan.md`.*

*Plan-cleanup check 2026-12-27 (Watch line, stays): the read is due no earlier than 2026-12-28, 1 day from now; not judged.*

*Plan-cleanup check 2026-12-25 (Watch line, stays unchanged): the read is due no earlier than 2026-12-28, 3 days from now; not judged.*

*Plan-cleanup check 2026-12-23: builds with part D are now live (App Store 1.149.1, Play production 1.148.0, Microsoft 1.149.11). The seven-day read in *After release* is due no earlier than 2026-12-28 and was not judged now (first launches of the last 3 days are only a handful).*

*Built and merged: part A as PR #2048, parts B, C and D as PR #2260 (5b735b79a, 2026-12-19). Some checks are not yet verified (see the end).*

*Part A merged 2026-12-14 as PR #2048 (cca19d6b0); parts B, C and D were built together and merged as PR #2260 (5b735b79a, 2026-12-19). Planned 2026-12-14. Owner's report: "the store is broken for new users. 3 of the 6 hit a store error on first launch ... If prices don't load, nobody can buy ... This is the first thing I'd fix." Owner, same day: "maybe 1% is acceptable, but for sure above 5% means that something was implemented wrong".*

*Plan-cleanup check 2026-12-15: keep open. Read on `origin/main`: `PriceReadRetry.cs` exists (part A, PR #2048 merged); `PriceCache.cs` is absent and `prices_shown` / `prices_recovered` appear nowhere in `src` or `worker`, so parts B, C and D are still to build (their only wait is part A, which is merged). A1 (read each store console for product states) is still unread: the publish guard denied it as a store write, so the next builder reads it by a route the guard allows. The 7-day Watch line stays in `plan.md`; it is not part of the work and cannot fire before part D ships.*

*Plan-cleanup check 2026-12-16: keep open, nothing changed since 2026-12-15. Re-read `origin/main`: `git ls-tree` lists `PriceReadRetry.cs` and its tests only, no `PriceCache.cs`; `git grep "prices_shown|prices_recovered|PriceCache" origin/main -- src worker` finds nothing; last Purchases commit is 5608d57be (part A). The "Waits for: A" lines on B, C and D are met (A merged), so they are not waits. The 7-day Watch line stays in `plan.md` (reads `analytics-query` after part D ships), outside the slice. No new user statement to record.*

*Plan-cleanup check 2026-12-16 (second, 03:03): keep open, unchanged. Re-read `origin/main`: `git grep "PriceCache|prices_shown|prices_recovered" origin/main -- src worker` finds nothing; `Purchases/` holds `PriceReadRetry.cs` and no `PriceCache.cs`; last Purchases commit for this slice is 5608d57be (part A). Parts B, C, D and A1 are the slice's own work and still open; the Watch at `plan.md` line 85 is outside the slice and cannot fire before part D ships.*

*Plan-cleanup check 2026-12-18: keep open. Re-read `origin/main` (583b9cf71): `git grep -E "PriceCache|prices_shown|prices_recovered" origin/main -- src worker` finds nothing; `git ls-tree origin/main src/Dino/DinoReader.App/Purchases/` lists `PriceReadRetry.cs` and no `PriceCache.cs`; later Purchases commits (Slices 666 and 667) are about owned books, not prices. Parts B, C, D are still to build; A1 is read on Play and App Store (above) and only Microsoft remains. The 7-day Watch (`plan.md` line 92) stays outside the slice; it cannot fire before part D ships. The `[ ] Needs a committed flow` line under *Not yet verified* is a device-check task for the device stage, not an item that holds the slice.*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (new), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs`, `src/Dino/DinoReader.App/Purchases/PurchaseUsage.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/PriceAnswerJudge.cs`, `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/Testing/FakePurchases.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.Core/PriceMemory.cs` (new), `src/Dino/DinoReader.Core/PriceReport.cs` (new), `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs`, `worker/events/dino.ts`, `worker/events/lists.ts`, `worker/events.test.mjs`, `docs/analytics/dino-voice-queries.md`, `.claude/skills/summary-of-the-day/SKILL.md`, `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/PriceAnswerJudgeTests.cs`, `tests/Dino/DinoReader.Tests/PriceMemoryTests.cs` (new), `tests/Dino/DinoReader.Tests/PriceReportTests.cs` (new), `tests/Dino/DinoReader.Tests/PriceRetryEndTests.cs` (new), `tests/Dino/DinoReader.Tests/PriceProblemLedgerTests.cs` (new), `.maestro/dino/store-prices-retry.yaml` (new), `.maestro/dino/ios-store-prices-retry.yaml` (new), `.maestro/dino/subscription.yaml`, `.maestro/dino/store-not-for-sale.yaml`, `.maestro/dino/ios-store-payment-required.yaml`, `.maestro/dino/ios-subscription-flip.yaml`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`, `src/Dino/DinoReader.App/Testing/PurchasesHookPlan.cs` (new), `tests/Dino/DinoReader.Tests/PurchasesHookPlanTests.cs` (new), `docs/plan/slices/647-dino-store-prices-load-reliably.md`
**Migrations:** none

## Why (read live 2026-12-14, three sources)

- **Logs (Analytics Engine `dino_usage`, production, distinct sessions, lower bounds):** a price error (`store:prices_missing` or `store:billing_error`) in 20 of 61 first launches in 7 days (33%) and 53 of 142 in 14 days (37%); 131 of 385 of all sessions in 14 days (34%). Most on iOS 1.136.5 (40 of 68 first launches); Android 1.136.0 7 of 39. Builds 1.137+ have too few first launches to read. No row carries a store code yet (Slice 565's code is -1 on every row). Separately, our own server's errors (`store_unreachable`, `update_check_failed`, ...) hit about 25% of first launches; they share the `store` area, so the first count (about half) mixed the two.
- **Code (origin/main):**
  - Prices are read only after our server's book list answers (`StoreClient.cs:376`, from the store page, the first-books page and the first-run prefetch); nothing reads them at app start, and a server failure means no price read at all.
  - Android and Windows never retry a failed price read; iOS retries once after 2 s (Slice 590).
  - Prices live only in memory (`BookPurchases._snapshot`); nothing is saved for the next launch.
  - A failed read leaves paid books with the red "This book can't be bought right now" note and no Buy button; nothing retries on its own.
  - The fallback is sent from the first failed read and never taken back when a later read works, so a short hiccup counts like an outage. No event says prices were shown.
  - `prices_missing` fires when at least one paid book has no price, so one missing product makes the whole read count as failed.
- **Device (S21, Play 1.139.1, warm start, not a first launch):** the price query answered `Ok`, 15 of 15 products, 2.9 s after launch. A true first launch was not run (needed the owner's OK to clear the app's data; given 2026-12-14).
- **What the vendors say:** Google's Play Billing errors page (developer.android.com/google/play/billing/errors) says to retry NETWORK_ERROR, SERVICE_UNAVAILABLE, SERVICE_DISCONNECTED and ERROR (backoff for background work; its sample tries 3 times, 2 s apart), and to not auto-retry BILLING_UNAVAILABLE (show Try again). RevenueCat's caching docs say apps should keep offerings themselves for offline display. No published "normal" failure rate was found; the owner's bar is used.

## Decisions (owner, 2026-12-14, answering the RefineScope questions)

1. Retry quietly, on all three platforms: after 2, 5 and 15 s, again when the network comes back or the app returns to the front, and when the store page opens. The owner added: read the prices at every app start in the background, never waiting for the store page.
2. If prices still fail after the retries: the store page says "Prices couldn't load. Check your internet and try again." with a Try again button; free books stay readable. The owner added: save the last good prices (for example a book at £0.99) and keep them valid for 24 hours; the store page tries for the latest price and, if that fails, shows the saved one.
3. Logs: send the price error only when prices are still missing after all retries; add a "prices shown" event and a "recovered after retry" event.
4. The S21's Play install may have its data cleared to test a real first launch, before and after the fix.
5. Target: price errors on under 1% of first launches; over 5% means something is still built wrong.

Decided by the planning session (not the owner):
- Google's BILLING_UNAVAILABLE (3) is not auto-retried, per Google; it goes straight to the Try again message.
- A saved or group price is shown only to display what a book costs; the Buy button asks the store for that one product when pressed, because a purchase on Play and StoreKit needs the product the store returned. The store's own payment sheet always shows the real price.
- A brand-new user has no saved prices, so part A (start-up read and retries) is what fixes first launches; part B helps returning users.

## Price groups (owner's question, 2026-12-14)

The owner asked whether each book's price must be fetched separately, since the plan is only free or £0.99 (maybe 3-4 price groups later, never a random price per book). Then, same day: "cant we say product x is £0.99 so product y is the same, given that they are in the same group? ... how the hell is this going to work with 1000 books for me?"

Today (origin/main, `BookPurchases.ReportPriceProblem`, `BookAccess.UnpricedBooks`): the app asks the store for every book's product in one request, and any paid book whose own product has no price makes the read count as `prices_missing` and that book shows "can't be bought right now". Nobody designed that for price groups; the code just never knew books share a price.

Decided by the owner (2026-12-14): the price shown comes from the book's price group. Each paid book stays its own store product, because the store uses it to know who owns which book and restore purchases, and Google Play and StoreKit start a purchase only with the details the store returned for that exact product (Play: `launchBillingFlow` takes the `ProductDetails` from `queryProductDetailsAsync`, read from Context7 2026-12-14). So:
- Our book list gives each paid book a price group. At start the app asks the store for one product per group (today one), so the start-up read is the same size with 20 books or 1000.
- Every paid book in a group shows that group's price.
- A book's own product details are asked for when its Buy button is pressed (and kept for the session); that wait shows a loading state.
- "Prices missing" means a whole group has no price; one book's product is never a store-wide error.
Part A covers it.

## Work

**A. Prices read at start, retried, and judged per book**

**Touches, part A:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (new), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/PriceAnswerJudge.cs`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `worker/stories.ts`, `worker/stories*.test.mjs`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tests/Dino/DinoReader.Tests/*`, `tests/contracts/store/listing.json`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Dino/DinoReader.App/AppConfigClient.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Usage/RemoteConfigClient.cs`
**Waits for:** none

**A1, not read (2026-12-14, part A build):** no store's product states were read, so it is unknown whether any product is not live or not approved, and nothing was changed in a store. `store-publish-guard.mjs` denied both read attempts as store writes: a GET-only script (read as an App Store Connect write) and `node .github/scripts/store-products-local.mjs --check-prices` (read as an App Review submission). Still to read, by someone the guard allows: [App Store in-app purchases](https://appstoreconnect.apple.com/apps/6825053435/distribution/iaps) and [subscriptions](https://appstoreconnect.apple.com/apps/6825053435/distribution/subscriptions), [Play Console, Dino Reader](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/), [Partner Center add-ons](https://partner.microsoft.com/dashboard/products/9N9VHRLCZXN5/addons). The one device reading on file: the S21 query of 2026-12-14 answered 15 of 15 products on Play.

**A1, read (2026-12-18, Slice 134c, by an agent with the new store guard in effect; reads only, nothing changed in any store):** no product is hidden, rejected or missing on Play or the App Store; three Apple books are still in review, and Microsoft could not be read.
- **Google Play** (androidpublisher API, GET `oneTimeProducts` and `subscriptions`): 19 one-time products, all 19 with an ACTIVE buy option; subscription `uk.sirous.dinoreader.sub`: monthly ACTIVE, yearly ACTIVE. Play has no inactive product.
- **App Store** (App Store Connect API, GET `/v1/apps/6825053435/inAppPurchasesV2` and the subscription group): 19 in-app purchases, 16 APPROVED and 3 WAITING_FOR_REVIEW (`uk.sirous.dinoreader.book.ali_cogia`, `.bremen_town_musicians`, `.fisherman_and_jinni`: waiting for Apple, so not buyable and priced on iOS only once approved); subscriptions `uk.sirous.dinoreader.sub.monthly` and `.yearly` both APPROVED.
- **Microsoft Store**: NOT READ. `store-products-local.mjs --check-prices` ran (also with `2>&1 | head -50`) and printed "NOT CHECKED: Partner Center refuses the add-on list (a subscription add-on exists)", naming 16 books whose Store ids are unknown (`ali_baba`, `billy_goats_gruff`, `destination_seagull_island`, `elves_and_shoemaker`, `freddy_and_the_slipper`, `gol_baghali_cat`, `goldilocks`, `good_enough`, `happy_birthday_seagull`, `jack_and_the_beanstalk`, `little_red_hen`, `love_from_seagull_island`, `red_riding_hood`, `tortoise_and_hare`, `town_mouse_country_mouse`, `ugly_duckling`). The script reads add-on states only through that list, so Microsoft's states stay unknown until those Store ids are given in `MICROSOFT_ADDON_IDS` (`{"<product id>": "<Store id>"}`). This is a gap in the script's list call, not in the guard.
- Fixes: none needed on Play or Apple (the 3 waiting books are in Apple's hands).

**A1, Microsoft (read 2026-12-18 by the main session):** all 19 book add-ons are live at USD 0.99; none is missing, hidden or unpriced. The ids came from the Store's public add-on list (`https://storeedgefd.dsx.mp.microsoft.com/v9.0/products/9N9VHRLCZXN5/addons?market=US&locale=en-us&deviceFamily=Windows.Desktop`, paged with `skipItems`); each add-on's displaycatalog entry then gave its product id and price. Partner Center was not needed (its page froze in Chrome three times). Repo variable `MICROSOFT_ADDON_IDS` was set to the 19 ids (`gh variable get` reads back 19). `store-products-local.mjs --check-prices` with those ids printed `ok ... USD 0.99` for the 16 books it lists.

| Book | Store id |
| --- | --- |
| ali_baba | 9N9HXK8CWTRD |
| ali_cogia | 9NK50G1NK8GF |
| billy_goats_gruff | 9PMZV753M9N5 |
| bremen_town_musicians | 9N9STNTM0LWG |
| destination_seagull_island | 9PPLCS8WCXJ6 |
| elves_and_shoemaker | 9NMQHMGRMJ0R |
| fisherman_and_jinni | 9NMVVHPP6DVH |
| freddy_and_the_slipper | 9NBT0ZXVMT5P |
| gol_baghali_cat | 9PFW5PV5H4XD |
| goldilocks | 9P7HG6S98TVG |
| good_enough | 9PNMBDRT79WB |
| happy_birthday_seagull | 9P5GD121FLXG |
| jack_and_the_beanstalk | 9NTSLH4NFRGS |
| little_red_hen | 9NMPXFRQ13R0 |
| love_from_seagull_island | 9N6J9F50FM6G |
| red_riding_hood | 9P2TD4XT7LBF |
| tortoise_and_hare | 9PJTG955KVP0 |
| town_mouse_country_mouse | 9NGJWZ4771WH |
| ugly_duckling | 9NTVXTRS14XD |

- [x] **A1.** *(Play and App Store read 2026-12-18 by an agent, Slice 134c: see "A1, read" above. Microsoft read 2026-12-18 by the main session, see "A1, Microsoft" below.)* Before any code: the `prices_missing` event does not carry which books were unpriced (only the phone's own trace line does). Read the store consoles (read-only) for every Dino product's state in each store, and write here whether some products are not live or not approved; fix any that are, and say so here.
- [x] **A2.** At every app start, start the price read in the background as soon as the store client can connect, using the product ids from the saved book listing (`store-listing.json`) when there is one, without waiting for our server's list. On first launch with no saved listing, start it the moment the list arrives.
- [x] **A3.** One shared retry schedule (`PriceReadRetry`, pure and unit-tested): 2, 5 and 15 s, then again on network back, app to the front and store page opening. Android retries NETWORK_ERROR, SERVICE_UNAVAILABLE, SERVICE_DISCONNECTED, ERROR and a setup timeout; never BILLING_UNAVAILABLE. iOS replaces its single 2 s retry with the shared schedule. Windows retries a non-zero HRESULT except `not_associated`.
- [x] **A4.** Price groups (owner, see *Price groups*): the book list (server and `store-listing.json`) gives each paid book a price group and the one product id the app asks for that group's price. The start-up read and the retries ask only for those (one today). Every paid book shows its group's price. Pressing Buy asks the store for that book's own product (loading state over 500 ms, kept for the session), then starts the purchase; if that ask fails, the book says "Couldn't reach the store. Try again." with Try again. "Prices missing" means a group without a price. Same on Android, iOS and Windows.
- [x] **A5.** Tests: the retry schedule (including Cancel and BILLING_UNAVAILABLE not retried), the start-up read not waiting for the server list, every book in a group showing the group price, the start-up read asking one product per group whatever the number of books, the Buy-time product ask, on Android, iOS and Windows paths.

Part A, from review: when the store answers at Buy time without the book's product, the book says "This book can't be bought right now" (no Try again) and it is reported as `prices_missing`, with the product id in the trace line; "Couldn't reach the store. Try again." is only for an ask that failed. While the device is offline, a "no such product" answer also counts as "Couldn't reach the store" and nothing is reported.

*Changed while building (part A, 2026-12-14):*
- A paid book's price is read from its price group's product. The server's table (`PRICE_GROUP_PRODUCTS`, `worker/stories.ts`) has one group, `standard`, priced by the Goldilocks book's product; a listing with no price group still asks every product of the book.
- A failed ownership query also makes the read retryable, because it throws the prices away too.
- A Buy and a background read share one Play connect.
- Device fix: when the paid-books switch is still unknown at start, it is fetched again when the network returns and when the book list arrives, and the owed start-up price read then runs (`AppConfigClient.cs`, `RemoteConfigClient.cs`, `PriceReadRetry.cs`). One case can still read twice (see *From review*).

**Design for B, C and D (settled 2026-12-19, before the build)**

- **What is saved:** one small JSON file in app data, per store product id: the store's display price, its currency code, the time (UTC). The rules (save, reuse, drop by age, drop by currency, live replaces saved) are pure code in `DinoReader.Core`, tested there; `PriceCache.cs` only reads and writes the file. A missing, broken or future-dated file counts as no saved prices and never throws. No purchase or ownership data goes in it.
- **Currency:** each platform read also hands back the currency code: Play `getPriceCurrencyCode`, StoreKit 2 the product's `priceFormatStyle` currency (through `DinoStoreKit.swift` and `StoreKit2Bridge.cs`), Microsoft `StorePrice.CurrencyCode`. A live read with another currency drops every saved price first, then saves its own. A read with prices but no currency code saves nothing.
- **When saved prices show:** after a read that failed or came back without that product's price, never before the first answer. Live prices of this session win over saved ones. Saved prices are display only: Buy still asks the store. Subscription plan prices follow the same rule.
- **While the retries run:** a book without a price shows a waiting state, never the red note and never the failure message. A wait over 500 ms is visible.
- **The failure message (C1):** one message with one Try again button on the store page, shown when the store was asked, the whole retry schedule ended, and no paid book has a live or saved price (BILLING_UNAVAILABLE, which is never retried, shows it at once). It leaves by itself when a price arrives. Books then carry no red note of their own. A single book the store answered without a price while other books have prices keeps its own note, because "check your internet" would be untrue there. No internet keeps today's offline look. Try again reads at once, shows it is working, and restarts the schedule. Where the Plus page already says this sentence, the same words are used in every language.
- **Network back (C2):** the full 2, 5, 15 s schedule runs again when the connection returns and prices are still missing.
- **Counts (D1):** `PriceReadRetry` tells its owner when the schedule ended without a price; only then is the last try's reason sent. A code that is not retried counts as an ended schedule. `prices_shown` goes out once per session at the first time a paid book has a price to show, detail `<live|saved>:<try>`; `prices_recovered` once per session, when a live price follows a failure, detail `<reason>:<code>`. The price groups and the book id travel in fields the Worker already accepts, or in new bounded ones validated on both sides. The Worker keeps accepting what older apps send.
- **Test hook and flow:** `fake-purchases` gets a setting that fails the first N price reads with a retryable store code, then answers, and one that always fails; each retry writes a log marker. `store-prices-retry.yaml` and its iOS twin check: prices appear with no tap after two failed reads; the message and Try again show when all tries fail; Try again brings the prices; an offline Buy shows its dialog. No flow cuts a device's network.

**Design for the two areas the reviews reopened (2026-12-19, after the second check pass; replaces the patches there)**

- **One end for every price read.** The good path and the thrown path of the read in `BookPurchases` follow the same order: take the store answer as it was before anything is recorded, record the outcome (ledger, counts, saved prices), then `Retry.Note`, then raise Changed once if the answer or the shown prices changed. No path compares the answer after `Retry.Note` has already started the schedule.
- **One way to wait for prices on the Store page.** Plus Continue waits through the same `WaitForPricesAsync` and price coordinator as the rest of the page (25 s limit, Cancel, leaving the page, never beside a Restore); it has no read of its own. Cancel or leaving ends silently.
- **The grown-up lock is checked after every wait and every dialog** on that path, before a dialog or the store's sheet opens; locked again ends silently.
- **The words follow the store's answer:** "Couldn't reach the store" only for `NotReached`; any other answer without a live price for the plan shows `DinoPlus_PricesFailed`. Both offer Try again and Cancel. Try again repeats the wait in a loop, not by calling Continue again.
- **The trial shown is the trial bought:** whether the plan starts with a trial is read after the live price is in. If the card changed from trial to no trial during the wait, the sheet does not open; the page shows the redrawn card for a new press.

**B. Saved prices, valid 24 hours**

**Touches, part B:** `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (new), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A

- [x] **B1.** Save each good price read (product id, the store's display price, currency, time) to app data. On a failed read, use saved prices younger than 24 hours; older ones are dropped. A live price always replaces a saved one. Same on Android, iOS and Windows.
- [x] **B2.** Tests: saved, reused within 24 hours, dropped after, replaced by a live read, a store country change (a different currency) drops the saved prices.

**C. What the user sees when prices still fail**

**Touches, part C:** `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A, B

- [x] **C1.** With no live and no saved price after all retries, the store page shows "Prices couldn't load. Check your internet and try again." with a Try again button (in place of the red per-book note), and free books stay readable. BILLING_UNAVAILABLE shows the same message with Try again. New string in all 15 app languages. Same on Android, iOS and Windows.
- [x] **C2.** (promoted from `reviews/647a-medium2.md` finding 1, rated important by the review fork and downgraded by the builder; Slice 654 item 16) When the network comes back, the price read gets one switch fetch and no short retry: a second failure after the connection is back waits for resume, a new book list or the store page. Run the short retry schedule (`PriceReadRetry`) again on network back, with a test. Check: a unit test of the retry on network back.

**D. Honest counts**

**Touches, part D:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Shared/Sirous.Reading.Application/Usage/*.cs`, `worker/events/*.ts`, `worker/events*.test.mjs`, `docs/analytics/dino-voice-queries.md`, `.claude/skills/summary-of-the-day/SKILL.md`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A

- [x] **D1.** `store:prices_missing` and `store:billing_error` are sent only when the whole retry schedule ended without a price (the store code of the last try kept). New events: `prices_shown` (once per session, with "live" or "saved" and the try number) and `prices_recovered` (a retry worked after a failure, with the first failure's reason and code). `prices_missing` carries the price group(s) without a price, and a failed Buy-time product ask is its own reason with the book id. Worker keeps them; tests on both sides.
- [x] **D2.** `docs/analytics/dino-voice-queries.md` and the `summary-of-the-day` skill: a "can't buy" count (price errors after retries) kept apart from our own server's store errors, and the share of first launches that got `prices_shown`. Fix the doc's store-detail column (it says blob2; the writer uses blob9).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`, the worker tests.
- S21 (owner's OK, 2026-12-14): clear Dino Reader's data on the Play install and launch, once before part A (baseline: logcat price lines, the time to a price, what the store page shows) and once on the build with the fix; also with the network off for 10 s at first launch, then on: prices appear with no tap.
- iOS: the same first launch on a simulator or TestFlight build, with the network cut for 10 s. Windows: the VM fresh install with the network cut for 10 s.

**Results (parts B to D, 2026-12-19):**

- Suite `D:\ReadTheStupidText-worktrees\reviews\647bcd-2-suite.md`: DinoReader.Tests 6689 passed (1 skipped, needs DINO_LIVE_FA_MANIFEST), Shared.Tests 1886 passed, worker typecheck exit 0, worker tests 941 passed, lint-flows 0 findings, Android Debug build and Windows test package 0 errors.
- Emulator, all PASS: store-prices-retry, paid-books, dino-plus-page, store-payment-required, store-restore, store-server-errors, subscription, store-not-for-sale (logs under `D:\ReadTheStupidText-worktrees\reviews\s647-device\`).
- Windows VM (`windows-2` and `windows-3` `run.log`): onboarding-keys, onboarding and launch PASS; dino-keyboard FAILED twice at gate-by-keyboard because the "Close Dino?" question was open over the shelf. After the check fixes in PRs #2264 and #2265 (both merged 2026-12-19) dino-keyboard passes too. What Windows has still not shown is in *Not yet verified* below.

## After release (Watch line in `plan.md`)

Seven days after the first build with part D reaches users: the share of first launches with a "can't buy" error after retries, and the share with `prices_shown`, per platform. Under 1%: done. Over 5%: a new slice with the store codes the rows carry.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\647a-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\647a-medium.md`
- `D:\ReadTheStupidText-worktrees\reviews\647a-check.md`
- `D:\ReadTheStupidText-worktrees\reviews\647a-medium2.md`
- `D:\ReadTheStupidText-worktrees\reviews\647bcd-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\647bcd-check.md`, `647bcd-reordered-check2.md`, `647bcd-reordered-check3.md` (the reviewer's check2 and check3 reordered so the findings come before the Outcome section; the originals are kept), then `647bcd-check4.md` to `647bcd-check8.md` (eight check passes; 7 and 8 read the iPhone flow fixes: no important finding, 2 and 4 small ones, planned in Slice 633 items 8 and 9 and Slice 689 items 2 and 4). `647bcd-check.md` was also reordered, in place, so its first wording is not kept.
- Suite: `D:\ReadTheStupidText-worktrees\reviews\647bcd-2-suite.md`, `647bcd-3-suite.md`, and the last one before the merge, `647bcd-4-suite.md`: DinoReader.Tests 6704 passed, Shared.Tests 1886 passed, worker tests 941 passed, lint-flows 266 flows with 0 findings

#### From review

*From review:* part A. The important findings were fixed: 1, 2 and 3 of `reviews/647a-high.md` and 1 of `reviews/647a-medium.md`; small finding 9 of `reviews/647a-high.md` (Buy-time ask tests) was fixed too. The other small findings are not fixed, because only important findings are fixed at this gate. No fixer skip line was on file, so the specific reason on each line is reconstructed after the fact.

- review read: `D:\ReadTheStupidText-worktrees\reviews\647a-high.md` findings 9/9 "No retry when the price query works but the ownership query fails."
- review read: `D:\ReadTheStupidText-worktrees\reviews\647a-medium.md` findings 5/5 "An offline Buy can say"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647a-check.md` findings 2/2 "No test covers Verdict's use inside BuyAsync."
- review read: `D:\ReadTheStupidText-worktrees\reviews\647a-medium2.md` findings 3/3 "Start-up price read can run twice."

- Skipped #4 (`reviews/647a-high.md`): "The first empty or failed iOS answer counts at once as a failed query." - reconstructed: A3 asked for the 2 s retry to go; what is left is an early red strip on a slow first answer and an out-of-date comment, and the shared schedule still asks again.
- Skipped #5 (`reviews/647a-high.md`): "under the Buy wait overlay with no Cancel" - reconstructed: the parent waits longer with a loading state on screen, but no wrong message or charge follows.
- Skipped #6 (`reviews/647a-high.md`): "A second offline Buy of the same book likely shows the generic failure." - reconstructed: it depends on how StoreKit answers offline, which nobody has checked, and this PC has no Mac to try it.
- Skipped #7 (`reviews/647a-high.md`): "Each Try again counts the buy prompt as shown again." - reconstructed: it only inflates usage numbers; no parent sees anything wrong and nothing is bought twice.
- Skipped #8 (`reviews/647a-high.md`): "Every standard-group price depends on the one Goldilocks product." - reconstructed: the owner chose group pricing, and the server can name another stand-in book without an app release.
- Skipped #2 (`reviews/647a-medium.md`): "A read can still end a reconnecting client that Buy holds" - reconstructed: the line is older than this slice and needs Play's service to drop during a purchase.
- Skipped #3 (`reviews/647a-medium.md`): "A failed subscription query schedules no retry." - reconstructed: single-book prices and buying are unaffected; only the subscription card waits for a later read.
- Skipped #4 (`reviews/647a-medium.md`): "A read that ends after Dispose can restart the schedule." - reconstructed: it needs a teardown in the middle of a read, and no screen depends on the extra reads.
- Skipped #5 (`reviews/647a-medium.md`): "No test hook produces StoreUnreachable or NotForSale." - reconstructed: it is test tooling, not app behaviour; the two dialogs stay listed as unchecked below.
- Skipped #1 (`reviews/647a-check.md`): "No test covers Verdict's use inside BuyAsync." - reconstructed: the test project does not link that class, so the offline Buy is kept as a device check below.
- Skipped #2 (`reviews/647a-check.md`): "The spec and enum comment leave out the offline case." - reconstructed: the spec sentence under part A now covers it; the enum comment is code and waits for the next change to that file.
- Skipped #1 (`reviews/647a-medium2.md`): "Network return gets one switch fetch, no short retry." - reconstructed: it takes a second failure after the connection is back, and resume, a new book list or the store page ask again. Now fixed as C2 (promoted, built in parts B to D).
- Skipped #2 (`reviews/647a-medium2.md`): "Start-up price read can run twice." - reconstructed: the cost is one extra store query (and a repeated report if it fails), not a wrong price.
- Skipped #3 (`reviews/647a-medium2.md`): "RefreshNowAsync and the event wiring have no test." - reconstructed: a coverage gap with no known wrong behaviour today.

*From review:* parts B to D (2026-12-19). One high pass, then eight check passes. Every important finding was fixed: 1 to 4 of `647bcd-high.md`, 1 of `647bcd-check.md`, 1 and 2 of `647bcd-check2.md`, 1 of `647bcd-check5.md`; the small findings 5 to 9 of `647bcd-high.md`, 2, 5, 6 and 9 of `647bcd-check.md`, 3 to 5 of `647bcd-check2.md` and 2 of `647bcd-check5.md` were fixed too. `647bcd-check2.md` and `647bcd-check3.md` replaced the patches by the design above ("Design for the two areas the reviews reopened"). The second suite run (`647bcd-2-suite.md`): 0 important findings, DinoReader.Tests 6689 passed, Shared.Tests 1886 passed, worker tests 941 passed, lint-flows 0 findings. The skips below are small and listed, not fixed.

- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-high.md` findings 9/9 "No compiler has built the Swift line"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-check.md` findings 9/9 "A read that throws never tells the price report or the ledger."
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-reordered-check2.md` findings 5/5 "adds a wait of seconds (a store read)"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-reordered-check3.md` findings 6/6 "Leaving the page while the Try again dialog is open"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-check4.md` findings 2/2 "is a comment only; no list enforces it"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-check5.md` findings 2/2 "likely never matches the Buy pill"
- review read: `D:\ReadTheStupidText-worktrees\reviews\647bcd-check6.md` findings 3/3 "does not name which book carries the price."

- Skipped #3 (`reviews/647bcd-check.md`): "saved prices of the old country show for up to 24 hours" - small, listed not fixed.
- Skipped #4 (`reviews/647bcd-check.md`): "from all entries including expired ones" - small, listed not fixed.
- Skipped #7 (`reviews/647bcd-check.md`): "so an equal key on one path suppresses the other" - small, listed not fixed.
- Skipped #8 (`reviews/647bcd-check.md`): "iOS Restricted, Windows NotAssociated" - small, listed not fixed.
- Skipped #1 (`reviews/647bcd-reordered-check3.md`): "The thrown-read catch always passes" - small, listed not fixed.
- Skipped #2 (`reviews/647bcd-reordered-check3.md`): "The good path can raise Changed twice when" - small, listed not fixed.
- Skipped #3 (`reviews/647bcd-reordered-check3.md`): "On the good path" - small, listed not fixed.
- Skipped #4 (`reviews/647bcd-reordered-check3.md`): "Leaving the page while the Try again dialog is open" - small, listed not fixed.
- Skipped #5 (`reviews/647bcd-reordered-check3.md`): "Only the trial is compared before and after the wait, not the price." - small, listed not fixed.
- Skipped #6 (`reviews/647bcd-reordered-check3.md`): "A Continue press while a Restore or redeem holds" - small, listed not fixed.
- Skipped #1 (`reviews/647bcd-check4.md`): "is a comment only; no list enforces it" - small, listed not fixed.
- Skipped #2 (`reviews/647bcd-check4.md`): "assumes the store opens within the first schedule" - small, listed not fixed.
- Skipped #1 (`reviews/647bcd-check6.md`): "does not name which book carries the price." - small, listed not fixed.
- Skipped #2 (`reviews/647bcd-check6.md`): "is not enforced by a platform guard" - small, listed not fixed.
- Skipped #3 (`reviews/647bcd-check6.md`): "goes stale on edit" - small, listed not fixed.
- Also small and open (named in the brief, no findings-file number): `PriceReadRetry.RunAsync` is over 30 lines.

#### Not yet verified

Part A. Device logs: `D:\ReadTheStupidText-worktrees\reviews\s647a-device\`.

- [phone] Prices actually appear with no tap on an account-backed device (S21 or a released build). The emulator answers `BILLING_UNAVAILABLE` (code 3), so only the read and the `store:billing_error` count were seen; logcat shows the retried reads only as usage lines.
- [x] The retries on a retryable store code: `store-prices-retry` passed on the emulator (parts B to D, 2026-12-19; logs `D:\ReadTheStupidText-worktrees\reviews\s647-device\`).
- [phone] The message when Buy is pressed offline.
- [x] Needs a committed flow, written (parts B to D build): `.maestro/dino/store-prices-retry.yaml` and `ios-store-prices-retry.yaml` with the hook `fake-purchases failprices=<n>`; lint-flows clean; the flows passed on the emulator (2026-12-19) and on the iPhone simulator (run 50496982564). (Slice 660 item 6, 2026-12-16): no `.maestro` flow or phone check cuts the network at first launch and reads that prices appear with no tap, so the live-check run marked the three `[phone]` lines above `unreachable: no flow, Slice 647`. Write one (a `tools/phone` check with a network-off start, or a hook that returns a retryable store code, logging each retry) so the device stage can run it.
- [x] Server: the price groups are live. The production book list returned `priceGroup` `standard` and the Goldilocks product id for all 19 paid books (of 23), and the Worker version deployed 2026-12-19T14:54:52Z (release of 5b735b79a) carries all traffic.
- [session] Windows: the price-failure message on the Store page has not been seen. The VM has no network adapter and no Store account, so its Store page lists free books only. There `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-keyboard` pass (2026-12-19, after the check fixes in PRs #2264 and #2265).
- [session] iOS: the Swift (`DinoStoreKit.swift`, `PriceAnswerJudge.cs`, `IosPurchases.cs`) compiles (iOS build run 50487508644, 2026-12-19). Simulator run 50487522701 failed all three flows for test reasons: iOS passes on only listed launch arguments and `failprices` was not listed, so no price read failed (fixed with `PurchasesHookPlan.LaunchKeys`, guarded by `PurchasesHookPlanTests`); `ios-store-payment-required` and `ios-subscription-flip` need a fresh install each and had been batched. Each was then run on its own: `ios-store-payment-required` passed (run 50492712272) and `ios-store-prices-retry` passed (run 50496982564). `ios-subscription-flip` failed (run 50496997473, 0 crash reports) at its wait for the expired-subscription notice: the log shows `total=20 lapsed=0` after the expiry. Likely cause, read from the code and the log and not yet shown by a run: the sold-book lock rule (2026-12-16) locks only books in the store's list, and the `big-shelf` test hook (`Testing/DinoTestCommands.BigShelf.cs`) never lists its copies, so no book locks. This slice does not touch that rule or that hook; on Android the `subscription` flow ends a subscription and passes. The hook fix is its own follow-up slice: Slice 689 (docs/plan/slices/689-dino-big-shelf-hook-lists-its-books.md).

#### For CLAUDE.md

None.
