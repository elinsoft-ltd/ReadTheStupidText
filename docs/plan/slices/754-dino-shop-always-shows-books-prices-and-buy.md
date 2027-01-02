### Slice 754 — Dino: the shop always shows the books, the prices and a way to buy
**Product:** Dino

*Plan-cleanup check 2027-01-02. Watch E: done, its `plan.md` line is removed. `dino_usage` (SQL API) holds store `fallback` rows with the call facts from 1.150.18 and 1.152.4 (Android), 1.150.15 and 1.150.18 (iPhone) and 1.150.12.0 (Windows), and the values read as `docs/analytics/events.md` says (source google, apple or microsoft; sites prices, owned and acknowledge; network wifi or cellular; try 1, 4 or -1; elapsed ms set or -1). Watch A: due and still not counted (a guard refused the query command, and it was not redone another way), so its line stays.*

*Built 2026-12-27: all five parts are merged (A #2594, B #2600, C #2599, D #2621 as b6c211155 at 02:53 UTC, E #2622 as 97c098af1 at 03:40 UTC). B and C are in `dino-v1.150.9` (release run 52000223661): TestFlight uploaded, Play internal committed (alpha refused, `CHANGES_ALREADY_IN_REVIEW`), Microsoft Store submission committed; App Store and Play production were not submitted by that run. D and E are first in `dino-v1.150.11` (release run 52087930483, 2026-12-27: TestFlight uploaded, Microsoft Store submitted, Play upload skipped because 1.150.3 is in review for closed testing). Asked to send it to all Google Play customers in place of that review, the owner said on 2026-12-27: "no, I will send for review later when the current review is done". The watches for parts A and E are `plan.md` lines and do not hold the slice.*

*Plan-cleanup check 2026-12-31 (the `plan.md` Watch A and Watch E lines): both still open. A is due (from 2026-12-30) and was not counted; E's `fallback` row was not queried. The cleanup agent had no connector for either read, and its session's permission check had blocked a token-based analytics query, so it did not try another one.*

*Plan-cleanup check 2026-12-31 (the `plan.md` "parts B to E in the stores" line; live reads): Google Play is done, production and closed testing hold 1.150.18, which contains all five parts (internal 1.152.3). The App Store's newest live version is 1.150.6, older than all of B to E (first in 1.150.9 and 1.150.11); 1.152.3 is `PREPARE_FOR_SUBMISSION` with no build attached and goes only on the owner's ask (the Slice 732 send). The Microsoft Store submission of 1.152.3 was sent by release run 52885498773; its published state was not read. Only the App Store remains; the Play and TestFlight states in the 2026-12-27 lines are superseded.*

*Plan-cleanup check 2026-12-27 (live reads): Play internal 1.150.9, closed testing 1.150.3, production 1.148.0; App Store 1.150.6 `WAITING_FOR_REVIEW`; TestFlight 1.150.11 internal, external waiting for Beta review; release run 52134094237 (next version, from c7438ef5a) queued. Watch A is due from 2026-12-30. Watch E, partly seen: `dino_usage` holds one `store_list` (`live:1-2`) and one `store_offer` (`buy`) from 1.150.11 on iOS (14:45 UTC), and `store:*` fallback rows from 1.140.10, 1.148.0 and 1.149.1 still arrive; no `fallback` row with the new call facts (`double12` > 0) yet.*

*Planned 2026-12-26 (owner ask; no outside waits). Parts A to E each build and merge alone.*

**Untried:** the crash has not been reproduced locally; that the app's list route can answer from the shared copy the Sonos route uses, without a book update or a paid check going stale (work item A1 is the probe)

**Analytics:** `store_list` once per shop visit when the list is on screen or the visit ends without one (detail `<live|saved|none>:<wait bucket>`): do people see books, how fast, and from where; `store_offer` once per shop visit at its best state (detail `<buy|loading|unpriced|blocked|not_sold>`): do people see a price with a Buy button; `payments_blocked` once per session when the "can't take payments" text is on screen (detail the platform): how many people cannot pay, by country; `purchase` keeps its outcomes, so a declined card is `failed` with code 3, and a press on Buy or Subscribe that the check before the store's sheet ended is counted too, once, as `started` and then `failed` with code 900007 (the phone holds a sign of an earlier purchase and the store did not answer) or 900008 (bought already, waiting for approval), `cancelled` with code 900009 (the person stopped it) or `already_owned` (also when what was pressed is being finished: it is paid for already): how many people press and get no sheet, and why (a Buy on a locked shelf book that finds no book or no product is `started` and then `failed` with code 900004, the store was not reached, or 900005, not for sale, and one whose shelf locked before the sheet is `cancelled` with 900009; when the check itself was told no payment can be taken, it is `failed` with the store's own code, 3 for Google Play or 200103 for an iPhone); `purchase_finishing` once when a purchase is first shown as being finished, and once at its end (detail `<shown|listed|ruled_out>`, with whether it was a book or a plan): how often a paid purchase is listed late, and how often never; the `fallback` store rows gain source, call site, HTTP status, network kind, try and elapsed ms: which side failed and why

**Touches:** `worker/index.ts` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines), `worker/events/dino.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoFallbackSink.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.Core/PriceReadRetry.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (over 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-server-errors.yaml` (over 20 lines), `.maestro/dino/ios-store-server-errors.yaml` (over 20 lines), `.maestro/dino/store-prices-retry.yaml` (under 20 lines), `.maestro/dino/ios-store-prices-retry.yaml` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines)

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

**The book list crashes** (Cloudflare Workers Logs, telemetry query API with `CF_OBSERVABILITY_READ_TOKEN`, 19 Dec 02:00 to 26 Dec 02:00 UTC)

- `GET dinoreader.sirous.uk/api/stories`: 222 answers of 500 against 2,041 good ones, about 1 in 10. All in 12 bursts of 6 s to 10 minutes, each at one Cloudflare location: US 6 bursts (160 answers), RU 30, GB 12, BR 10, SA 6, PH 4. The last: 25 Dec 14:56, US.
- Inside a burst nearly every request fails in 0 to 1 ms, so trying again does not help until that copy of the Worker is replaced.
- The error logged beside the 25 Dec burst: "This promise was created by a request that has since ended, so it can never settle."
- Cause in the code: `worker/stories.ts` keeps the list build a request started in a module-level map (`pending`, `appEntries`) and hands it to later requests. When the first request ends early, the build never finishes and is never removed, so every later request in that copy waits on it and is killed. `sharedPending` on the Sonos route has the same shape, and `POST /sonos` shows 500s in the same week.
- Good answers take 1.4 to 3.6 s at the median, depending on the day, and up to 10 s.
- Only the 25 Dec burst's message was read; the other bursts have the same status, outcome and 0 to 1 ms time.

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

**A. The server's book list never crashes, and answers at once**
**Touches, part A:** `worker/index.ts` (under 20 lines), `worker/stories.ts` (over 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines)
**Waits for:** none

- [x] **A1.**
  1. Probe first: reproduce the crash in a local Worker (first list request ends early while the list is being built, the next ones get 500 at once with "This promise was created by a request that has since ended"), and write down what else in `route` takes the `catalogue` argument. Write the result here before A2.
  2. Result 2026-12-26: not reproduced in a local Worker (the store-write guard refused the probe script; not worked around). In Node, with a first request whose R2 read never ends, the old code never answers the next request and the new code answers 200. The runtime's own 500 and its message are known from the production logs only. In `route` only the list takes `catalogue`; the tag cron, covers, downloads, audio and listening tracks do not.
- [x] **A2.** No request ever waits on work another request started: `pending` and `sharedPending` go, on the apps' route and on the Sonos and Alexa ones. Only finished lists are kept between requests. Two requests that both need a list may both build it.
- [x] **A3.** The apps' list uses the shared catalogue copy: a held list up to 5 minutes old is served at once and refreshed after the answer. Only the list; covers, downloads and paid checks keep reading fresh.
- [x] **A4.** When a rebuild fails, the last good list (up to 30 minutes old) is served in place of a 503, and the failure is logged.
- [x] **A5.** Tests: a first request that ends early never breaks the next (it fails on today's code), served from the copy, refreshed after, served after a failed rebuild, 503 only when no list was ever read, a new or removed book appears within 5 minutes. A guard test refuses a promise kept in a module-level variable or map in `worker/`. Time `/api/stories` 5 times before and after the deploy and write both here.
  - Live 2026-12-26 03:37:45 UTC (merge 87c4502e2, Workers Build 736894d8, success). From the owner's PC, 5 calls 12 s apart: before (01:52 UTC) 0.8 to 1.5 s; after 0.07 to 0.19 s, while the Worker went on refreshing the list for 1.0 to 1.6 s after answering. The first call after the deploy, with no list held, took 1.4 s.
  - **Watch:** from 2026-12-30 on, count the answers of 500 or more on `dinoreader.sirous.uk/api/stories` since the deploy through the Workers telemetry query API (`CF_OBSERVABILITY_READ_TOKEN`). The week before had 222 in 12 bursts, with up to about two days between bursts. None: drop this line. Any: read the logged message and reopen part A.

**B. The shop shows books when the list cannot be fetched**
**Touches, part B:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-server-errors.yaml` (over 20 lines), `.maestro/dino/ios-store-server-errors.yaml` (over 20 lines)
**Waits for:** none

- [x] **B1.** A failed list, or one with no answer after 3 s, shows the last saved list in its saved order through the same filters as a live one. A live list that arrives later replaces it without moving a page the user has opened.
- [x] **B2.** With no saved list (a first launch), a failed list is asked again after 2, 5 and 15 s and when the network returns; the wait says what it waits for, with Cancel. The error page comes only after that.
- [x] **B3.** While the settings are unknown the shop page alone uses `BookAccess.AssumeSold`, and it redraws when the settings arrive. Shelf books, updates and locks keep today's rule.
- [x] **B4.** Tests and the two server-error flows on Android and iOS: saved list shown, first launch recovers, settings arriving late show Buy.

Tried on 2026-12-26 (`reviews/s754b-device/`), before part C was merged in: Android emulator, `store-server-errors.yaml`; iPhone simulator, `ios-store-server-errors.yaml` PASS (867 s, run 51946969545) and `ios-store-settings-restore.yaml` PASS (run 51920617874). Both iPhone runs also hold a crash report with `XPC_EXIT_REASON_SIGTERM_TIMEOUT`, as noted in Slice 728: the app sat idle in its main loop and was ended as the simulator dropped out, after the last step in run 51946969545. The merge with part C (`c86603bfb`: the owned set on the cards, no sheet for a book that became free during the check) has unit and source tests only; the device check of part D runs the shop flows on it.

**C. A price does not hang on one book or one slow answer**
**Touches, part C:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)
**Waits for:** none

- [x] **C1.** When the store answers without a price for the group's product, the same read asks for the books' own products, and each card shows its own price. Android, iOS and Windows.
- [x] **C2.** Android's owned-purchases query gets the 15 s limit the other Play calls have. Prices already read are shown without waiting for it, and what the user owns is kept, never wiped, when it times out.
- [x] **C3.** Tests: the group's product missing, the owned query never answering, both together.

Test tools added for part C (also `src/Dino/DinoReader.App/Testing/**`, `.maestro/dino/*store-ownership-silent*.yaml`, `tools/dino/ios-queue/queue.test.mjs`). For `Testing/CLAUDE.md` (lifted 2026-12-26): `fake-purchases` takes `ownership=silent|<seconds>` (each ownership read ends unanswered at the platform's own limit, or answers late) and `group=unpriced` (the price group's product has no price, the books' own products do); turning `ownership` on gives one "no internet" answer first, so an earlier read is forgotten, and after a pretend buy ends as bought the ownership read answers at once again.

Found by the iPhone check (2026-12-26, run 51928738129): Cancel on every wait screen was hidden from VoiceOver on iOS, because `WaitOverlay` put a description on the whole overlay (also touched: `src/Shared/Sirous.Reading.Mobile.Shared/Waiting/WaitOverlay.cs`, under 20 lines). iOS no longer gets that description; the line and detail labels read themselves. Proof: `ios-store-ownership-silent-earlier-plan.yaml` finds Cancel. For `Mobile.Shared/CLAUDE.md` (lifted 2026-12-26): never put `SemanticProperties.Description` on a container with buttons on iOS, it hides them from VoiceOver and Maestro.

Tried on 2026-12-26 (`reviews/s754c-device/`): Android emulator and iPhone simulator with the pretend store: a silent store with and without an earlier purchase, late prices, each book's own price, an ordinary book purchase, the subscription and the Dino Plus page (the last four on Android only). With a silent store and no sign of an earlier purchase the sheet opened 5.2 s after the press plus the page's redraw. Windows is built and unit-tested, not tried by hand. No real store was used.

#### From review

Part C: `reviews/s754c-high.md`, `s754c-check.md`, `s754c-check2.md`, `s754c-check3.md` (its four important findings ended a design that was taken out again), `s754c-check4.md` and `s754c-check5.md` (no important finding in either). Small ones left as they are:

- `BookPurchases.cs`: a redeem screen that fails to open still counts the next store update as a redeemed code (it can only lengthen a wait).
- `BookAccess.cs`, `StoreReadGate`: a purchase's read can end a running Restore, which then answers without its own sync; and a caller whose read was ended that way cannot cancel its wait (the wait has a limit).
- `StorePage.xaml.cs`: a Subscribe stopped because its trial changed is counted as cancelled by the person (since part E the Worker keeps its code, 900009).
- `StorePriceCoordinator.cs`: a comment still says two store calls never overlap.

**D. The truth when the store cannot take payments**
**Touches, part D:** `src/Dino/DinoReader.Core/BookAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.maestro/dino/store-prices-retry.yaml` (under 20 lines), `.maestro/dino/ios-store-prices-retry.yaml` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SheetWatch.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `src/Dino/DinoReader.Core/SubscriptionCard.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/**` (over 20 lines), `.maestro/dino/*store-payments-blocked.yaml` (new) (over 20 lines), `.maestro/dino/*store-purchase-finishing.yaml` (new) (over 20 lines), `tools/dino/ios-queue/queue.test.mjs` (under 20 lines)
**Waits for:** C (uses its price answer to tell a refusal from a missing price)

- [x] **D1.** Code 3 on a price read or on connecting gives a new store answer, "payments blocked": the shop, the book page and the Dino Plus page say Google Play can't take payments on this phone and the likely reasons, with Try again. No internet advice. All 22 languages.
- [x] **D2.** Coming back to the app asks the store once more after code 3, so a user who fixed their Play account sees prices without a restart.
- [x] **D3.** Code 3 after Google's sheet was open says the payment was not accepted and to check the card or payment method, for books and plans.
- [x] **D4.** iOS: check that a device that may not pay (StoreKit's restricted answer) already gets its own true text, and that a declined payment gets the D3 text; fix what does not.
- [x] **D5.** Tests for each state and text, and the price flow with a fake code 3.
- [x] **D6.** From part C (behaviour from before this slice): the store says "bought" and the one read after it fails or times out, so nothing is said and the card offers Buy or Subscribe again. The card of what was just bought says the purchase is being finished, offers no Buy or Subscribe (for a plan: neither plan), and the read is asked again until the store lists it or rules it out. The page is free meanwhile, and a book listed later downloads with every chosen story language. All 22 languages, for books and plans, on Android, iOS and Windows, with tests.

What a person sees (part D): Google Play cannot take payments: "Google Play can't take payments on this phone. The reason can be your country, your Play account or an old Play Store app." with Try again, no price, no Buy, no Dino Plus button (the free preview stays). A device where payments are switched off: "Purchases are turned off on this device. You can allow them in the device's settings." A payment refused after the sheet was open: "The payment was not accepted. Check your card or payment method and try again." Bought and not listed yet: "Your purchase is being finished. You don't need to buy again."

How it differs from the plan, and why:
- `PriceReadRetry.cs` is in `src/Dino/DinoReader.App/Purchases/`, not in Core. The two `store-prices-retry` flows are unchanged; the new states have their own four flows, because a price once read is kept and would hide the message.
- Being finished is one more fact in `OwnershipLedger` (Core), saved with the time of purchase, so a restart keeps it. A full read that does not list the purchase rules it out only 2 minutes after the purchase (`RuleOutAfter`): a store can be slow to list what it just sold.
- The app asks again after 3, 6, 10, 15, 20, 30 and then every 60 seconds, at once when the connection or the app comes back, and never while offline.
- Coming back to the app also asks once more on a device where payments are switched off.
- D4, already right on iOS: a restricted device never offers Buy, is not counted as a fault, and a cancel is never a failure. Fixed: it said "can't be bought right now" on the cards and "check your internet" on the Dino Plus page; it now has its own text everywhere, also for StoreKit's `purchaseNotAllowed` at a Buy. **A declined card on iOS does not get the D3 text:** Apple documents no answer that says so (its own sheet tells the person), so the general "didn't go through" text stays; naming the card would be a guess.
- Files outside the Touches line: `Store/StorePage.BuyCheck.cs`, `Store/StorePage.BookPage.cs`, `StoreClient.cs` (the late download), `StoryTile.cs` and `GalleryPage.xaml(.cs)` (a locked book on the shelf says "being finished" in place of its Buy), `Purchases/IBookPurchases.cs`, `Purchases/SheetWatch.cs`, `Core/BookPagePlan.cs`, `Core/SubscriptionCard.cs`, `AppResources.DinoPlus.cs`, `Testing/`, `tools/dino/ios-queue/queue.test.mjs`. `IosPurchases.cs` needed no change.

Left as it is, on purpose: a shelf's locked book still shows Buy while payments are blocked (pressing it says why); a small shop card shows no button while its purchase is being finished, the sentence is on its page; a plan being finished also stops Buy on the books it includes; an iOS purchase answered after its page closed, followed by a failed read, is not marked as being finished; a late book whose download fails keeps its Get in the shop; a press on a purchase being finished was counted as `failed` with `PurchaseCheckWaiting` (part E counts it as `already_owned`).

Checked before the review (2026-12-26): Android, iOS (simulator, compiled on Windows) and the Windows Release package build. `test-map.mjs run` passed `dino-other` (2217) and `dino-scanners` (1488); by hand the classes `Purchase*` (260), `Pric*` (160) and `Stor*` (802) passed, and `lint-flows.ps1 -CheckSource` found nothing. After the review fixes: the Android compile and the test classes of what they touch. GitHub runs the other groups on the pushed pull request. No flow has run on a device: `store-payments-blocked`, `store-purchase-finishing` and their `ios-` twins (each iOS one needs its own run) are only linted.

For part E: the marked place for `payments_blocked` is in `BookPurchases.NoteRead`, where `payments blocked=True` is logged once per change. For `Testing/CLAUDE.md` (lifted 2026-12-27): `fake-purchases` takes `failcode=<n>` (Play's number for the failing price reads), `buy=unreachable buycode=3` (Play refuses the connection), `buy=fail buycode=3` (after the sheet) and `afterbuy=<n>|silent` (the next n reads after a purchase say nothing about the account). For `Purchases` rules (lifted 2026-12-27): a Buy never comes back while `OwnershipLedger.Finishing` holds the product.

**E. Every store error says whose it is and why, and the shop is counted**
**Touches, part E:** `worker/events/dino.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoFallbackSink.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `tools/dino/dino-usage-report.ps1` (over 20 lines), `worker/events/batch.ts` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCallFacts.cs` (new, over 20 lines), `src/Dino/DinoReader.Core/ShopVisitCounts.cs` (new, over 20 lines), `src/Dino/DinoReader.Core/HeldCounts.cs` (new, over 20 lines), `src/Dino/DinoReader.Core/FinishingCounts.cs` (new, over 20 lines), `src/Dino/DinoReader.Core/StoreListRun.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.VisitCounts.cs` (new, over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BuyCheck.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/OpenPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/PurchaseCount.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/PurchaseUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/PriceReport.cs` (under 20 lines), `docs/analytics/dino-voice-queries.md` (under 20 lines)
**Waits for:** B (counts its saved list), D (counts its blocked state)

- [x] **E1.** Store fallback rows carry the source (our server, Google, Apple, Microsoft), the call site, the HTTP status, the network kind, the try and the elapsed ms, from closed lists and numbers only. New fields are appended; no stored position moves.
- [x] **E2.** An iOS price time-out sends its own code in place of -1.
- [x] **E3.** `store_list`, `store_offer`, `payments_blocked` and `purchase_finishing` as on the Analytics line, each with a test that it fires once with its fields, on Android, iOS and Windows.
  - `purchase_finishing` (from part D's review): once when a purchase is first shown as being finished, and once at its end (detail `<shown|listed|ruled_out>`, with whether it was a book or a plan). The entries and their ends are in `OwnershipLedger` (Core). Part D adds no event.
  - From part B's reviews: one failed load of the book list counts once, not once per try (up to four rows today), and a purchase started before any settings were read still counts as shown and started (`StorePage.xaml.cs`, `s754b-check.md` finding 2).
- [x] **E4.** The Worker accepts the new fields and events, and is live before an app version that sends them.
  - Live 2026-12-27: the Worker was rebuilt from `main` (97c098af1) through the deploy hook (build c3ce5075-1874-4b28-8e86-5817493a5b6a, success, 03:42 UTC); `/api/stories` answers 200 and the privacy page on dinoreader.sirous.uk shows the new "About the store" paragraph. So part E's Worker code is live before any app version that sends the new fields.
  - No live row with the new fields exists yet, because no released app sends them; the old and new shapes are covered by `worker/events.test.mjs`.
- [x] **E5.** The privacy page, `PRIVACY.md` and `STORE.md` name the new fields.
- [x] **E6.** From part C: the Worker keeps the store code on a `purchase` row that is `cancelled` too (today only on `failed`, so 900009, a press the person stopped during the check before the sheet, arrives with no code), and a `purchase` row can say that its sheet opened although the store had not said what the account owns (no field holds that today; the app only writes it in its log line `buy check: ... step=Open answered=False`).

##### As built (part E, 2026-12-26)

Stored columns of `dino_usage`, all appended (`worker/events/batch.ts` `shopDoubles`): a store `fallback` row writes -1 in `double9` to `double11` (those stay the `premade_audio` versions), then `double12` source, `double13` call site, `double14` HTTP status, `double15` network, `double16` try, `double17` elapsed ms; a `purchase` whose sheet opened with ownership unread writes `double18` = 1. The three lists are stored as 1-based positions (0 none), so a new word goes at the end of its list. Every other row keeps its length. The values are in `docs/analytics/events.md`.

- **An old app and the new Worker:** its rows are accepted and stored exactly as before. **A new app and an old Worker:** a store `fallback` and a `purchase` row keep all their old fields and lose only the new ones; the four new events are dropped, the batch still answers 204. The first is tested in `worker/events.test.mjs`, with its twin (a field the Worker does not know is ignored); the second was also run once by hand, new rows against the Worker's code from before this part.
- **Decision, a purchase being finished:** a press on Buy or Subscribe for something already being finished is `already_owned`, not `failed`: the purchase itself was counted `bought`, once, and the store already has it. A purchase waiting for approval stays `failed` with 900008.
- One failed load of the book list is one `store:*` row, with the number of its last try; a load that was cancelled after a failed try counts too, one cancelled before any answer does not.
- A store failure is counted once per session for each reason, source and call site (before: for each reason), so a cover that timed out no longer hides the list that timed out after it. `MAX(double3)` is taken per those.
- Counts made before the first settings arrive (the shop's, a purchase's, a store failure's) wait in memory, at most 60, and go out with the settings' own switch and rate. They are lost if the app is closed before that; nothing waits for them.
- `source` = `app` means nobody outside is known to have been asked (a page that could not be drawn, a file on the phone). "The phone's network" is not a source: it is `network` = `offline`, or a time-out with the kind of network it was on.
- An iPhone price request with no answer in time sends 900010. Google Play and the Microsoft Store give no code at a time-out; `elapsedMs` tells it there.

Different from the plan: `payments_blocked` is counted where the text is shown (shop, Dino Plus page, a buy's message, the shelf's locked book), not at the place part D marked in `BookPurchases.NoteRead`, which runs with no page open; its detail is the platform. `FallbackKind.cs` needed no change; the files the plan did not name are now on the Touches line. A visit that goes to the background is counted with what it had shown by then; prices that arrive after the person comes back are not added. An empty shop, or one with no paid book, counts as `not_sold`.

Known, left as it is: a purchase whose app was killed behind the store's page counts `shown` at the next run's first read, even if no page said so.

The first real rows (read-only, after the merge, the Worker's build and an app release), also in `tools/dino/dino-usage-report.ps1`:

```sql
SELECT blob1 AS name, blob9 AS detail, blob7 AS platform, blob10 AS country, double12 AS source, double13 AS site, double14 AS http_status, double15 AS network, double18 AS owned_unread, SUM(_sample_interval * double1) AS rows_counted
FROM dino_usage
WHERE timestamp > NOW() - INTERVAL '2' DAY AND blob6 <> '99.0.0'
  AND (blob1 IN ('store_list', 'store_offer', 'payments_blocked', 'purchase_finishing') OR (blob1 = 'fallback' AND double12 > 0) OR (blob1 = 'purchase' AND double18 = 1))
GROUP BY name, detail, platform, country, source, site, http_status, network, owned_unread ORDER BY rows_counted DESC LIMIT 200
```

Owed with this part, done: `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site` got the same paragraph (elinsoft-site PR #22, merged 2026-12-27 03:43 UTC).

## Verification

- `node .github/scripts/test-map.mjs run` is green for each part.
- Part A live: `/api/stories` timed 5 times after the deploy, against 0.8 to 1.5 s before.
- Android (emulator or the S21 dev app) and iOS simulator: server failing with a saved list shows books; first launch with a failing server recovers; code 3 shows the new text; a declined card shows its own.
- No real payment is made on any device.

## Review

#### From review

Part E (`D:\ReadTheStupidText-worktrees\reviews\s754e-high.md`: two important findings, fixed). (1) The network kind of a store failure is read where the call failed and travels with it (the list's failed try, the price problem sent when the retry schedule ends, book and plan calls); an offline phone's row keeps `our_server` or the store as who was asked and says `network` = offline, and `docs/analytics/events.md` says how to read the pair. A failed price query is caught inside each platform's code, so its network is read when that read returns to the shared code, which can be after the ownership query. (2) `tryNo` of a price or purchase read is the retry's own count of failed reads since the last good one (`PriceReadRetry.CountRead`), not the session's read number; a call nobody retries sends -1. Also fixed, one docs line (finding 10: `dino-voice-queries.md` groups `store:*` rows by `double12` and `double13` too). Small, left:

- Skipped #3 (`reviews/s754e-high.md`): "`Queue` reads `Enabled` and runs the held count's `make()`/`Stamp` outside the catch that `UsageQueueSender.EnqueueMany` gives every other count." - small, listed, not fixed.
- Skipped #4 (`reviews/s754e-high.md`): “A price request the caller cancelled is counted as 900010, "Apple gave no answer in time".” - small, listed, not fixed.
- Skipped #5 (`reviews/s754e-high.md`): "A failed book list is counted only when the whole retry run ends, so an app closed or killed before that counts nothing (before, the first try was counted at once)." - small, listed, not fixed.
- Skipped #6 (`reviews/s754e-high.md`): "A failure on the phone while saving or importing a book is blamed on our server unless it is `StoreStorageException` or `UnauthorizedAccessException`." - small, listed, not fixed.
- Skipped #7 (`reviews/s754e-high.md`): "`elapsedMs` of a failed book download is the time of the whole download (purchase check, transfer, import), not of the call that failed." - small, listed, not fixed.
- Skipped #8 (`reviews/s754e-high.md`): "The Worker stores any `tryNo` from 0 to the count limit, though `events.md` says 1-9 or -1; only the app clamps it." - small, listed, not fixed.
- Skipped #9 (`reviews/s754e-high.md`): “A modal page over the gallery ends the shop visit, so one visit can count `store_list` and `store_offer` twice, although "a page over the shop is the same visit".” - small, listed, not fixed.
- Skipped #1 (`reviews/s754e-check.md`): "A failed price query's row can carry a later network than the one it failed on." - small, listed, not fixed.
- Skipped #2 (`reviews/s754e-check.md`): "A read that throws after line 1023 counted it is counted a second time." - small, listed, not fixed.
- Skipped #3 (`reviews/s754e-check.md`): "Two rows from the retried purchase read send tryNo -1, which `events.md` gives to a call nobody retries." - small, listed, not fixed.
- Skipped #1 (`reviews/s754e-check2.md`): "A shelf press ended before its sheet reports 0 seconds, however long it waited." - small, listed, not fixed.
- Skipped #3 (`reviews/s754e-check2.md`): “The "one cancelled count" tests run a hand-written copy of the count, not `BookPurchases.CountLeftBeforeSheet`.” - small, listed, not fixed.
- review read: `reviews/s754e-check2.md` findings 3/3 "The `purchase` row does not describe the shelf's ends that came in with the merge." (the row is corrected)
- review read: `reviews/s754e-check3.md` findings 1/2 "The `purchase` row does not say what 900007 and 900008 mean." (both findings are corrected)
- Skipped #1 (`reviews/s754e-check4.md`): "A held shop or purchase count made before the install campaign was read is released without `installCampaign`, although it may be known by then." - small, listed, not fixed.
- Skipped #2 (`reviews/s754e-check4.md`): "The Ninjalog document carries no store call facts (`storeCall`) and no `ownedUnread`; only Analytics Engine gets them." - small, listed, not fixed.

Part E on Android (emulator, 2026-12-26 and 2026-12-27): `store-payments-blocked`, `store-locked-shelf-buy`, `store-server-errors`, `store-prices-retry`, `store-not-for-sale` and a temporary flow that leaves the shop and comes back pass on aa2a93a32 or the same app code before main was merged in; `store-purchase-finishing` passed on an older build. One `store_list` and one `store_offer` per shop visit, `payments_blocked` once per app run, one `started` and one outcome per press on Buy, and failed server calls counted as our server with their HTTP status (429, 503). A Debug build sends none of it. iPhone simulator: `ios-store-prices-retry` passes (2026-12-27, run 52047985639). Never seen on a device: `store_offer` as `not_sold` or `loading`, `store_list` as `none` (unit tests only).

Part D (`D:\ReadTheStupidText-worktrees\reviews\s754d-high.md`: four important findings, fixed). (1) The free preview's end sheet offers no Buy and no Dino Plus button while payments are blocked or turned off, or while the purchase is being finished; it asks the plan again as it opens, and a member keeps "Get for free". (2) A Buy whose own check was told no payment can be taken ends with that message, not "Couldn't reach the store", also on a phone with a sign of an earlier purchase. (3) The Dino Plus page shows loading, not the internet text, while the store is asked again. (4) The missing event for "being finished" is `purchase_finishing` on the Analytics line, built in part E3. Small, left:

- Skipped #5 (`reviews/s754d-high.md`): "A finishing entry can stay for good (no Buy) if no certain read ever comes, and the 60 s re-read has no upper bound." - small, listed, not fixed.
- Skipped #6 (`reviews/s754d-high.md`): "`Kick(now: true)` during a running read is lost, and a new purchase does not restart the 3, 6, 10 s phase of a loop already at 60 s." - small, listed, not fixed.
- Skipped #7 (`reviews/s754d-high.md`): "A late book fetched by itself in the open shop goes through `GetAsync`, as if the parent had tapped Get." - small, listed, not fixed.
- Skipped #8 (`reviews/s754d-high.md`): "A purchase listed only as pending counts as arrived, so the app tries to download a book not yet paid for." - small, listed, not fixed.

Found by the part D device run, fixed here: Buy on a locked book on the shelf could never work, on any platform. It looked the book up in the store's list by the shelf copy's own id, which is new at every download, not by the store's id. So customers read "The purchase didn't go through. Please try again." and the payment store was never asked. Both kinds of locked book were hit: a plan that ended (since dino-v1.130.0) and an older or once-free copy of a book now sold (since dino-v1.140.7). Changed: the book is looked up by its store id (`ShelfBuy` in Core); with no list, the entry the phone already knows is used; a book nobody knows says the store can't be reached, with Try again, and one the store's list leaves out says it is not for sale now. The failed press was never counted as a purchase; now every press with a store id is counted: one with a known product as its outcome (after `shown`, when the shelf is still unlocked), and one that finds no book or product as a purchase started and failed, with why (the store not reached, or the book not for sale) and the book's store id; a book with no store id counts nothing. The tests missed it because none ran the shelf's lookup with a book whose own id differs from its store id, and no flow pressed Buy on a locked book (`store-locked-shelf-buy` and its `ios-` twin do now).

Part D check pass (`reviews/s754d-check2.md`: two important findings, fixed). (1) The store's sheet never opens over a shelf that has locked again: the lock is asked after the list and saved-list waits and again right before the Buy, and such a press is counted once as cancelled, with no message. (2) A press that finds no book or product is counted once. Both are decided in `Purchases/ShelfPress.cs` (new, run by `ShelfPressTests`) and `BuyCheck.CountNoProduct`. Small, left:

- Skipped #3 (`reviews/s754d-check2.md`): "Each Try again records another `shown` row." - small, listed, not fixed.
- Skipped #4 (`reviews/s754d-check2.md`): "A list that answered Ok with no readable book is treated as a failed list." - small, listed, not fixed.
- Skipped #1 (`reviews/s754d-check.md`): "An open end sheet does not follow a later answer from the store." - small, listed, not fixed.
- Skipped #2 (`reviews/s754d-check.md`): "A sheet that opens while a blocked phone asks the store again has Buy (no price) and Dino Plus." - small, listed, not fixed.
- Skipped #3 (`reviews/s754d-check.md`): "A purchase waiting for approval still gets Buy and Dino Plus on the end sheet (older than this fix)." - small, listed, not fixed.
- review read: `reviews/s754d-check2.md` findings 4/4 "The store's buying sheet can open over a shelf that has locked again."
- review read: `reviews/s754d-check3.md` findings 1/1 "The Analytics line does not name the new shelf rows." (the line is corrected)

Part D on Android (emulator, 2026-12-26, parts B, C and D together): `store-payments-blocked`, `store-purchase-finishing`, `store-server-errors`, `store-ownership-silent`, `store-ownership-silent-earlier-plan`, `store-prices-retry`, `store-not-for-sale`, `paid-books`, `subscription`, `dino-plus-page`, `store-preview` and `store-locked-shelf-buy` pass; the "can't take payments" text is whole in English, Farsi and German in the shop, on a book's page, after a preview and on the locked shelf. A press on a locked book gives one `started` and one outcome. "Purchases turned off" (iPhone) has unit tests only. Seen, not part of this slice: in Farsi a system alert is laid out left to right, so its last full stop sits at the wrong end.

Part D on the iPhone simulator (2026-12-26, runs 52020780983 and 52024980589): `ios-store-payments-blocked` and `ios-store-locked-shelf-buy` failed because of the test tooling. The app still saw the App Store's name behind the pretend store, and code 3 is a refusal only from Google Play, so it showed the "couldn't reach" text. A press on a locked book did reach the store there. Fixed in the hook: `fake-purchases` takes `store=google`, and without it the pretend store has the platform's own name (rule for `Testing/CLAUDE.md`, lifted 2026-12-27: an iOS flow that needs Google Play's answers says `store=google` on every `mode=on` line; a test checks it). Nothing changes in a released build. Rerun on 2026-12-27 with the fix: `ios-store-payments-blocked` (run 52040246928) and `ios-store-locked-shelf-buy` (run 52043597860) pass; `ios-store-server-errors` (run 52028170002), `ios-store-purchase-finishing` and `ios-store-ownership-silent-earlier-plan` passed before it.

Part B (`D:\ReadTheStupidText-worktrees\reviews\s754b-high.md`: three important findings, fixed; `s754b-check.md`, `s754b-check2.md`, `s754b-check3.md`: the check passes, no important finding). Small, left:

- While the settings are unknown, the background book update also reads a 403 as a refusal and gives up on that version of the book (`s754b-check.md` 1).
- A purchase made while the settings were never read loses its first purchase counts (`s754b-check.md` 2); fixed in part E3.
- `BookSales.RecordDownload` and `BookSales.ProofHeader` have no caller any more (`s754b-check.md` 3).
- With part C merged in (`s754b-check3.md`, no important finding): "Couldn't reach the store" can show for a book the settings just made free; a press the app ends because the book became free is counted as cancelled by the person; with the settings unknown, Get on a kept purchase may ask for the file without its proof (not shown to happen); the shelf's Buy for a locked book does not ask again whether books are still sold.
- Skipped #4 (`reviews/s754b-high.md`): "a book page open on a book the live list no longer has stays on an orphaned row with Buy." - small, listed, not fixed.
- Skipped #6 (`reviews/s754b-high.md`): "fetched settings equal to the default raise no change event, so the rows keep Buy." - small, listed, not fixed.
- Skipped #7 (`reviews/s754b-high.md`): "the Dino Plus page stays open when the settings arrive and say nothing is sold." - small, listed, not fixed.
- Skipped #9 (`reviews/s754b-high.md`): "each of the four asks reports its own fallback, so one failed load now counts four in the store error rows." - fixed in part E3.
- Skipped #10 (`reviews/s754b-high.md`): "after Cancel on a first load the page says" - small, listed, not fixed.

Part A:

- `D:\ReadTheStupidText-worktrees\reviews\s754a-high.md`: one important finding (the apps could get a list up to 30 minutes old with nothing failed), fixed: the apps get a list over 5 minutes old only when a rebuild failed (`oldOnlyOnFailure`). Five of its six small findings fixed too; the sixth was the A1 result, now above.
- `D:\ReadTheStupidText-worktrees\reviews\s754a-medium.md`: the check pass over those fixes, no important finding.
- Small, left: a Sonos request gets a 5 to 30 minute old list at once while another request rebuilds; a failed rebuild answers with the list picked up before it, even if another request stored a newer one meanwhile; the rewritten test in `worker/downloads.test.mjs` covers the path without a shared copy only.
- Alexa passes no shared copy, so it still answers 503 when its own rebuild fails.
- Done in PR #2597 (checked 2026-12-26: `check-reader-schema.test.mjs` passes 12 of 12 on `main`; the "cached ~60 s" comment is gone): the missing `RecordSaveRules` list entry from Slice 735.
