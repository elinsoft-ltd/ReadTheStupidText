### Slice 647 — Dino: store prices load reliably for new users (start-up read, retries, saved prices, honest counts)
**Product:** Dino

*Planned 2026-12-14. Owner's report: "the store is broken for new users. 3 of the 6 hit a store error on first launch ... If prices don't load, nobody can buy ... This is the first thing I'd fix." Owner, same day: "maybe 1% is acceptable, but for sure above 5% means that something was implemented wrong".*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (new), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (new), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/PriceAnswerJudge.cs`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Shared/Sirous.Reading.Application/Usage/*.cs`, `worker/events/*.ts`, `worker/events*.test.mjs`, `docs/analytics/dino-voice-queries.md`, `.claude/skills/summary-of-the-day/SKILL.md`, `tests/Dino/DinoReader.Tests/*`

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
- A saved price is shown only to display what a book costs; the Buy button asks the store for that one product again when pressed, because a purchase on Play and StoreKit needs the product the store returned. The store's own payment sheet always shows the real price.
- A brand-new user has no saved prices, so part A (start-up read and retries) is what fixes first launches; part B helps returning users.

## Price groups (owner's question, 2026-12-14)

The owner asked whether each book's price must be fetched separately, since the plan is only free or £0.99 (maybe 3-4 price groups later, never a random price per book). Answer: each paid book stays its own store product, because the store uses it to know who owns which book and to restore purchases. The app already asks for all of them in one request (S21: 15 asked, 15 answered in one call). What changes: our own book list says which price group a book is in, so a book whose own product did not come back shows the price its group got from any other book. One missing product no longer counts as "prices missing" for the whole store. Part A covers it.

## Work

**A. Prices read at start, retried, and judged per book**

**Touches, part A:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (new), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/PriceAnswerJudge.cs`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** none

- [ ] **A1.** Before any code: read from the logs which book ids the `prices_missing` rows name (the event lists the unpriced ids), and write here whether one or two products cause most of them. If one product is missing in the store, fix it in the store console (read-only check first) and say so here.
- [ ] **A2.** At every app start, start the price read in the background as soon as the store client can connect, using the product ids from the saved book listing (`store-listing.json`) when there is one, without waiting for our server's list. On first launch with no saved listing, start it the moment the list arrives.
- [ ] **A3.** One shared retry schedule (`PriceReadRetry`, pure and unit-tested): 2, 5 and 15 s, then again on network back, app to the front and store page opening. Android retries NETWORK_ERROR, SERVICE_UNAVAILABLE, SERVICE_DISCONNECTED, ERROR and a setup timeout; never BILLING_UNAVAILABLE. iOS replaces its single 2 s retry with the shared schedule. Windows retries a non-zero HRESULT except `not_associated`.
- [ ] **A4.** Per-book judgement: our book list gives each paid book a price group (today one group, £0.99). A book whose own product did not come back shows its group's price taken from any book in that group that did. Its Buy button asks the store for that one product again when pressed. Only "no book in a group got a price" counts as prices missing.
- [ ] **A5.** Tests: the retry schedule (including Cancel and BILLING_UNAVAILABLE not retried), the start-up read not waiting for the server list, the group price, on Android, iOS and Windows paths.

**B. Saved prices, valid 24 hours**

**Touches, part B:** `src/Dino/DinoReader.App/Purchases/PriceCache.cs` (new), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A

- [ ] **B1.** Save each good price read (product id, the store's display price, currency, time) to app data. On a failed read, use saved prices younger than 24 hours; older ones are dropped. A live price always replaces a saved one. Same on Android, iOS and Windows.
- [ ] **B2.** Tests: saved, reused within 24 hours, dropped after, replaced by a live read, a store country change (a different currency) drops the saved prices.

**C. What the user sees when prices still fail**

**Touches, part C:** `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.Core/BookAccess.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A, B

- [ ] **C1.** With no live and no saved price after all retries, the store page shows "Prices couldn't load. Check your internet and try again." with a Try again button (in place of the red per-book note), and free books stay readable. BILLING_UNAVAILABLE shows the same message with Try again. New string in all 15 app languages. Same on Android, iOS and Windows.

**D. Honest counts**

**Touches, part D:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Shared/Sirous.Reading.Application/Usage/*.cs`, `worker/events/*.ts`, `worker/events*.test.mjs`, `docs/analytics/dino-voice-queries.md`, `.claude/skills/summary-of-the-day/SKILL.md`, `tests/Dino/DinoReader.Tests/*`
**Waits for:** A

- [ ] **D1.** `store:prices_missing` and `store:billing_error` are sent only when the whole retry schedule ended without a price (the store code of the last try kept). New events: `prices_shown` (once per session, with "live" or "saved" and the try number) and `prices_recovered` (a retry worked after a failure, with the first failure's reason and code). Worker keeps them; tests on both sides.
- [ ] **D2.** `docs/analytics/dino-voice-queries.md` and the `summary-of-the-day` skill: a "can't buy" count (price errors after retries) kept apart from our own server's store errors, and the share of first launches that got `prices_shown`. Fix the doc's store-detail column (it says blob2; the writer uses blob9).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`, the worker tests.
- S21 (owner's OK, 2026-12-14): clear Dino Reader's data on the Play install and launch, once before part A (baseline: logcat price lines, the time to a price, what the store page shows) and once on the build with the fix; also with the network off for 10 s at first launch, then on: prices appear with no tap.
- iOS: the same first launch on a simulator or TestFlight build, with the network cut for 10 s. Windows: the VM fresh install with the network cut for 10 s.

## After release (Watch line in `plan.md`)

Seven days after the first build with part D reaches users: the share of first launches with a "can't buy" error after retries, and the share with `prices_shown`, per platform. Under 1%: done. Over 5%: a new slice with the store codes the rows carry.
