### Slice 721 — Dino: purchases that never finish, and iPhones that see no prices
**Product:** Dino

*Planned (new 2026-12-24, owner ask; no outside waits).*

**Untried:** what the app records when the Play payment sheet is left open or the app goes to the background during a purchase; and why the App Store price read returns nothing on iOS 1.136.5 (Saudi Arabia most of all). Neither has been run on a device.

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines)

**Migrations:** none

**Why.** Owner, 2026-12-24: "I want to know more about billing fallbacks! they were potentiially paying users if they were about to pay! The ultimate goal is to get paid."

**What the logs show** (`dino_usage`, 2026-11-24 to 2026-12-24, test versions left out, weighted rows; sessions are a lower bound; no field links one session to the next; most Android purchase rows are from GB, and the logs cannot tell the owner's or a tester's phone from a customer's)

- `store:billing_error`: 34 rows in 26 sessions (Android 14 sessions, iOS 12). Android: store code 3 (billing unavailable) 10 rows, timeout 6. iOS: timeout 18. None of the 26 sessions had a `purchase.*.started` before the error; 24 errors came at app start or on the shelf, 2 after a store-tab tap; none was followed by a `bought` in the session.
- After `purchase.*.started` (16 sessions):
  - Android yearly subscription: bought 2; no outcome event and the app went to the background 11 (versions 1.137.2, 1.137.8, 1.138.3, 1.139.2, 1.140.13).
  - Android book: bought 2, failed 3 (1.140.4), cancelled 2, no outcome event 6 (1.137.0, 1.138.2, 1.140.5).
  - iOS book: cancelled 2. Windows yearly subscription: no outcome 2.
  - 2 of the 16 sessions tried again.
- Android yearly subscription, week of 2026-12-13: shown 42, started 1, bought 0.
- Completed purchases in the 30 days: an earlier total query counted 8 (Android: yearly 6, book 2; iOS 0, Windows 0); the per-session rows above show 4. The difference is not explained.
- `store:prices_missing`: iOS 141 rows in 129 sessions, Android 23 rows in 22 sessions, Windows 1. iOS by week: 2026-11-29 version 1.136.5 Saudi Arabia 45 (41 sessions) and small counts in nine other countries; 2026-12-06 Saudi Arabia 9; 2026-12-13 US 8, Saudi Arabia 7, and 1.137.3, 1.137.9, 1.140.0, 1.140.1 with 1 to 4 each.
- In those 129 iOS sessions, after the first miss: `book_page_opened` 0, `dino_plus_opened` 0, `purchase.*.shown` 1, `prices_recovered` 0, `prices_shown` 0.
- iOS `prices_shown` in the 30 days: only on 1.145.1, 1.146.0, 1.149.1 (4), 1.149.2, 1.149.5, 1.149.9, 9 rows in all; none on 1.136.x, 1.137.x or 1.140.x. Which of those versions are store builds was not checked.
- iOS purchase events by version: 1.137.3 book started 2, cancelled 4, trial pages shown 14; 1.140.4 trial pages shown 10; 1.149.1 trial pages shown 2, `code.failed` 1. No iOS purchase row at all on 1.136.5. iOS bought: 0.

**What the code shows** (read 2026-12-24, `origin/main`, and `dino-v1.140.4` where named)

- `store:billing_error` is a failed price or store read while the phone has internet, not a failed Buy (`Purchases/BookPurchases.cs:776-867`). Its store code is kept in the event (`StoreCodes.cs:21-26`).
- At a Buy: user cancelled gives `cancelled`, already owned gives `already_owned`, pending gives `pending`, every other store answer gives `failed` (`AndroidPurchases.cs:110-116, 458-476`; iOS `DinoStoreKit.swift:110-132`). The code and message behind `failed` are thrown away: no event field, no trace line.
- `prices_missing`: the store answered but a sold book has no price, or a Buy-time ask says not sold (`BookPurchases.cs:221-226, 814-841`). The row is then not buyable. At `dino-v1.140.4` the paid rows say "can't be bought right now" in place of Buy (`Core/BookAccess.cs:226-234` at the tag); `main` also uses saved prices under 24 hours old and shows "Checking prices" with Try again (`BookPurchases.cs:546-552, 869-885`).
- A late or unacknowledged purchase is picked up at the next store read (`AndroidPurchases.cs:325-381, 445-453`; iOS `AppDelegate.cs:18`, `IosPurchases.cs:63`). An acknowledge failure is only written to the Debug log (`AndroidPurchases.cs:422-425`), and the comment at `:373` says Play refunds a purchase not acknowledged within 3 days.
- Earlier slices on prices: 565 (code on the row) and 590 (iOS prices) are built; 647 has a Watch line in `plan.md`.

**Decisions**

- Decided by this session: first make every purchase say how it ended and why, on all three platforms; the cause of the unfinished ones is fixed from what the probe and those reasons show.
- Decided by this session: nothing here changes a price, a product or a store listing, and nothing is pushed to a store.
- Decided by this session: the new event fields are recorded only on production builds, like every usage event.

**Work items**

1. The probe comes first in each part: A1 (a purchase left half-way on the S21) and B1 (the price read for a Saudi Arabia storefront). Its result is written into this file before that part's fix is built.

**A. Every started purchase says how it ended, and why**
**Touches, part A:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines)
**Waits for:** none

- [ ] **A1.** Run the probe on the S21 dev app with a Play licence-test account: start the yearly subscription and a book purchase, and each time (a) close the payment sheet, (b) send the app to the background with the sheet open and come back, (c) let the test card decline. Write which events and which local trace lines appear, and whether a result ever reaches the app.
- [ ] **A2.** `purchase.*.failed` carries the store's code (and on iOS the StoreKit error kind) in the event, and the message in the local purchase trace. Android, iOS and Windows.
- [ ] **A3.** A started purchase always gets one outcome event. If the app comes back or starts again with no answer, it asks the store and reports `bought`, `cancelled`, `pending` or `abandoned`, with the seconds since the start.
- [ ] **A4.** A failed acknowledge is reported as a fallback with its code, and retried at the next store read.
- [ ] **A5.** Tests for A2 to A4, and a scripted phone flow for the three A1 cases on the dev app.

**B. iPhones that see no prices can buy**
**Touches, part B:** `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (under 20 lines)
**Waits for:** none

- [ ] **B1.** Run the probe: read from App Store Connect (read only) whether every book product and both subscriptions are on sale with a price in Saudi Arabia, the US and the other countries in the list above; read which of 1.136.5, 1.137.x, 1.140.x and 1.145 to 1.149 were store builds; and run the price read on an iOS build with the storefront set to Saudi Arabia. Write what comes back.
- [ ] **B2.** Fix what B1 shows in the app (a product id the store does not return, a storefront without a price, a read that gives up too early). A product or price that must change in App Store Connect is listed for the owner with its page link, not changed here.
- [ ] **B3.** `store:prices_missing` carries the storefront country, how many products were asked for and how many came back, so a miss says which products and where.
- [ ] **B4.** Tests for B2 and B3.

**Device check**

- Android: only the dev app `uk.sirous.dinoreader.dbg` on the S21 with a licence-test account, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. No real payment is made. Never clear or uninstall the store app `uk.sirous.dinoreader`.
- iOS: a simulator or TestFlight build with a sandbox account.

**Verification**

- `node .github/scripts/test-map.mjs run` is green.
- S21 dev app: each of the three A1 cases ends with exactly one outcome event, and the declined card shows its store code.
- iOS build with a Saudi Arabia storefront: the store shows a price and a Buy button on every sold book and both plans.
- Ninjalog, the week after the release: no `purchase.*.started` without an outcome on the fixed version; every `failed` has a code; `store:prices_missing` rows name the storefront.
