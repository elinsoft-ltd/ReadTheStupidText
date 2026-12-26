### Slice 754 — Dino: the shop always shows the books, the prices and a way to buy
**Product:** Dino

*Planned 2026-12-26 (owner ask; no outside waits). Parts A to E each build and merge alone.*

**Untried:** that the app's list route can answer from the shared copy the Sonos route uses, without a book update or a paid check going stale (work item A1 is the probe)

**Analytics:** `store_list` once per shop visit when the list is on screen or the visit ends without one (detail `<live|saved|none>:<wait bucket>`): do people see books, how fast, and from where; `store_offer` once per shop visit at its best state (detail `<buy|loading|unpriced|blocked|not_sold>`): do people see a price with a Buy button; `payments_blocked` once per session when the "can't take payments" text is on screen (detail the store): how many people cannot pay, by country; `purchase` keeps its outcomes, so a declined card is `failed` with code 3; the `fallback` store rows gain source, call site, HTTP status, network kind, try and elapsed ms: which side failed and why

**Touches:** `worker/index.ts` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines), `worker/events/dino.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoFallbackSink.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/PriceReadRetry.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (over 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-server-errors.yaml` (over 20 lines), `.maestro/dino/ios-store-server-errors.yaml` (over 20 lines), `.maestro/dino/store-prices-retry.yaml` (under 20 lines), `.maestro/dino/ios-store-prices-retry.yaml` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines)

**Migrations:** none

**Overlaps:** Slices 698 (B, C) and 739 (C, D) change the same shop pages. Neither waits for the other.

## Why

Owner, 2026-12-26: new users came but "apparently they cannot [...] buy and we have to know why!", and on the scope: "you are responsible to make sure people will see the books and prices and can buy." On the server: "why would our servers be slow or down?!"

## What was found (2026-12-26)

**Logs** (`dino_usage`, production rows, small numbers; `timestamp` is upload time, `sinceLaunch` the time in the session)

- Last 48 h: `prices_shown` in 27 iOS and 13 Android sessions; no purchase started, so none failed.
- Versions 1.141.5 and later, 30 days, first launches outside GB: iOS 24, prices read in 21, shop opened in 5, a book's page in 1, Buy pressed in 0; Android 2, 2, 0, 0, 0. `prices_shown` means the price was read, not that it was on screen.
- All 14 Android purchase attempts of the 30 days are from GB, 1 to 18 December, and are the owner's own ("mine", 2026-12-26): 2 bought, 2 cancelled, 1 failed, 9 with no recorded end (before Slice 721).
- `store:billing_error` on Android 1.148.0 carries code 3 in Afghanistan and Iran. On iOS all 18 rows of the 30 days carry -1; the likely cause is the 20 s time-out, which gives no code.
- The purchase rows of 01:29 to 01:47 UTC on 2026-12-26 on 1.149.13 (GB, Android) are tests on the S21, not customers.

**Google's rules** (https://play.google.com/supported-locations?hl=en, version 2026/01, read in a browser 2026-12-26): no purchases in Iran, Russia, China, Cuba, Sudan and "Rest of the world", which includes Afghanistan and Bhutan: "Attempts to make in-app purchases on Google Play will fail. Subscriptions are not available in these locations." Google lists an unsupported country and an out-of-date Play Store among the causes of code 3 (https://developer.android.com/google/play/billing/errors).

**Products** (read through both stores' APIs 2026-12-26, nothing changed): Play 19 books and both plans ACTIVE in 174 regions, not AF, IR, BT; App Store 19 books and both plans APPROVED in 175 territories, Iran not among them.

**S21, Play install 1.149.13:** prices in 1.8 s; Google's sheet opens for a book and for the yearly plan. A declined test card also comes back as code 3, so code 3 on a price read and code 3 after Buy mean different things.

**Our server** (timed from the owner's PC 2026-12-26 01:52 UTC, 5 tries each): `/api/app-config` 0.10 to 0.16 s, `/api/stories` 0.8 to 1.5 s. The Sonos route passes the shared catalogue copy (`worker/index.ts`, `serveSonos`); the apps' route passes `undefined` (`serveStories`), so it uses only a 60 s copy inside one isolate, rebuilds from R2 while the user waits, and answers 503 when the rebuild fails. This makes the shop slow. It does not by itself explain a time-out (the app waits 45 s).

**Cloudflare and the app's own rows** (read 2026-12-26 about 02:00 UTC; no log links a phone's row to a server request)

- 24 Dec 00:00 to 26 Dec 02:00 UTC: 7,371 Worker runs, 3 crashes, 15 cut off by the phone, no hour of outage. A 503 the Worker answers itself counts as a successful run there, so this does not rule out failed lists.
- `store:*` fallback rows in 30 days, weighted: server answered 5xx 32, no network 54, timeout 8, DNS 2, 4xx 0; not split by cause: `store_unreachable` 141, `store_failed` 37.
- 25 Dec 08:00 UTC, the upload hour of the Afghan sessions: slowest 1% of Worker runs up to 23.6 s (the unit was read as microseconds and not checked; a long book download also counts as a long run).
- Not read: status codes by path and answer time by country (the read token lists no zone).

**Code** (`origin/main` 6a19801c3)

- A failed list shows an error page with no books (`StoreClient.ListAsync`, `StorePage.ShowOffline`), though the last list is already on disk (`store-listing.json`, `SaveListingAsync`, `LoadSavedListing`).
- Every paid card shows the price of one product, `...book.goldilocks` (`worker/stories.ts:481`, `BookAccess.PriceOf`, `PriceProductsOf`). If only that one has no price, no book has one.
- While the settings were never fetched, the shop treats paid books as not sold (`BookSales.SwitchKnownOn`), and the page does not listen for the settings arriving. `BookAccess.AssumeSold` exists for this case.
- `QueryPurchasesAsync` on Android has no time limit (`AndroidPurchases.OwnedPurchasesAsync`); the prices already read wait behind it.
- Code 3 on a price read shows "Prices couldn't load. Check your internet and try again."

## Decisions

- Owner, 2026-12-26 ("ok"): when Google cannot take payments the shop says "Google Play can't take payments on this phone", with the likely reasons (country, Play account, an old Play Store), and the free books come first.
- Owner, 2026-12-26 ("not yours to touch!"): no Dino Plus offer in the first-run tour.
- Owner, 2026-12-26 ("agreed"): the counts on the Analytics line. The part of that list about the first-run offer falls away with it.
- Decided by this session: the server part goes first, because it reaches every installed version with no store release.
- Decided by this session: saved books and saved prices are for showing only. Buy still asks the store, and a paid download still needs its proof from the Worker (Slice 647: "Saved prices are display only: Buy still asks the store").
- Decided by this session: nothing here is sent to a store. The release waits for the owner's ask.

## Work items

**A. The server answers the book list at once**
**Touches, part A:** `worker/index.ts` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines)
**Waits for:** none

1. [ ] **A1.** Probe first: with the shared copy passed on the app's list route in a local Worker, show that a list request with a held copy does not read R2 before it answers, and write down what else in `route` takes the `catalogue` argument. Write the result here before A2.
2. [ ] **A2.** The apps' list uses the shared catalogue copy: a held list up to 5 minutes old is served at once and refreshed after the answer. Only the list; covers, downloads and paid checks keep reading fresh.
3. [ ] **A3.** When a rebuild fails, the last good list (up to 30 minutes old) is served in place of a 503, and the failure is logged.
4. [ ] **A4.** Tests: served from the copy, refreshed after, served after a failed rebuild, 503 only when no list was ever read, a new or removed book appears within 5 minutes. Time `/api/stories` 5 times before and after the deploy and write both here.

**B. The shop shows books when the list cannot be fetched**
**Touches, part B:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-server-errors.yaml` (over 20 lines), `.maestro/dino/ios-store-server-errors.yaml` (over 20 lines)
**Waits for:** none

5. [ ] **B1.** A failed list, or one with no answer after 3 s, shows the last saved list in its saved order through the same filters as a live one. A live list that arrives later replaces it without moving a page the user has opened.
6. [ ] **B2.** With no saved list (a first launch), a failed list is asked again after 2, 5 and 15 s and when the network returns; the wait says what it waits for, with Cancel. The error page comes only after that.
7. [ ] **B3.** While the settings are unknown the shop page alone uses `BookAccess.AssumeSold`, and it redraws when the settings arrive. Shelf books, updates and locks keep today's rule.
8. [ ] **B4.** Tests and the two server-error flows on Android and iOS: saved list shown, first launch recovers, settings arriving late show Buy.

**C. A price does not hang on one book or one slow answer**
**Touches, part C:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)
**Waits for:** none

9. [ ] **C1.** When the store answers without a price for the group's product, the same read asks for the books' own products, and each card shows its own price. Android, iOS and Windows.
10. [ ] **C2.** Android's owned-purchases query gets the 15 s limit the other Play calls have. Prices already read are shown without waiting for it, and what the user owns is kept, never wiped, when it times out.
11. [ ] **C3.** Tests: the group's product missing, the owned query never answering, both together.

**D. The truth when the store cannot take payments**
**Touches, part D:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/PriceReadRetry.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-prices-retry.yaml` (under 20 lines), `.maestro/dino/ios-store-prices-retry.yaml` (under 20 lines)
**Waits for:** C (uses its price answer to tell a refusal from a missing price)

12. [ ] **D1.** Code 3 on a price read or on connecting gives a new store answer, "payments blocked": the shop, the book page and the Dino Plus page say Google Play can't take payments on this phone and the likely reasons, with Try again. No internet advice. All 22 languages.
13. [ ] **D2.** Coming back to the app asks the store once more after code 3, so a user who fixed their Play account sees prices without a restart.
14. [ ] **D3.** Code 3 after Google's sheet was open says the payment was not accepted and to check the card or payment method, for books and plans.
15. [ ] **D4.** iOS: check that a device that may not pay (StoreKit's restricted answer) already gets its own true text, and that a declined payment gets the D3 text; fix what does not.
16. [ ] **D5.** Tests for each state and text, and the price flow with a fake code 3.

**E. Every store error says whose it is and why, and the shop is counted**
**Touches, part E:** `worker/events/dino.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoFallbackSink.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines)
**Waits for:** B (counts its saved list), D (counts its blocked state)

17. [ ] **E1.** Store fallback rows carry the source (our server, Google, Apple, Microsoft), the call site, the HTTP status, the network kind, the try and the elapsed ms, from closed lists and numbers only. New fields are appended; no stored position moves.
18. [ ] **E2.** An iOS price time-out sends its own code in place of -1.
19. [ ] **E3.** `store_list`, `store_offer` and `payments_blocked` as on the Analytics line, each with a test that it fires once with its fields, on Android, iOS and Windows.
20. [ ] **E4.** The Worker accepts the new fields and events, and is live before an app version that sends them.
21. [ ] **E5.** The privacy page, `PRIVACY.md` and `STORE.md` name the new fields.

## Verification

- `node .github/scripts/test-map.mjs run` is green for each part.
- Part A live: `/api/stories` timed 5 times after the deploy, against 0.8 to 1.5 s before.
- Android (emulator or the S21 dev app) and iOS simulator: server failing with a saved list shows books; first launch with a failing server recovers; code 3 shows the new text; a declined card shows its own.
- No real payment is made on any device.
