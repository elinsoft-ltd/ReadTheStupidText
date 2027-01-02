### Slice 721 — Dino: purchases that never finish (every purchase says how it ended, and why)
**Product:** Dino

*Plan-cleanup check 2027-01-02, the Watch line: not due today. Read now: App Store (GB) 1.150.6, public since 2026-12-29 05:52Z (due from 2027-01-05); public Play page 1.152.4, and it served 1.150.18 "updated 2026-12-30" per the Slice 596 note of 2026-12-31 (due from 2027-01-06); Microsoft Store due from 2027-01-03 (served 1.150.11 on 2026-12-27). No purchase rows were read.*

*Plan-cleanup check 2026-12-31, the Watch line: not due today. Read now: App Store (GB) 1.150.6, public since 2026-12-29 05:52Z (due from 2027-01-05); public Play page 1.150.18 (when it went public was not read); Microsoft Store published 1.152.3, and served 1.150.11 on 2026-12-27 (due from 2027-01-03 at the latest). No purchase rows were read.*

*Plan cleanup 2026-12-27, the Watch line: not due. Microsoft Store serves 1.150.11, App Store 1.149.1 and the public Play page 1.148.0 (both below 1.149.13); tag `dino-v1.149.13` is dated 2026-12-24, so 7 days cannot have passed before 2026-12-31.*

*2026-12-26, closed as built. Owner: "I dont have access to s21. why would I need ro accept my own terms". So agreeing to Google's book purchase terms is no longer asked of the owner. The two book cases of A1 (purchase sent to the background, purchase declined) were not reached and stay under Not yet verified: Google's one-time "Review and agree" terms screen comes before the payment sheet, and the owner does not have the phone. They are not passed. The Watch line in `plan.md` shows from real users whether purchases end properly.*

*2026-12-26: A1 probed on the S21 store app 1.149.13; 4 of the 6 cases reached. Not reached: the book purchase sent to the background and the book purchase declined (see Not yet verified). Merged as PR #2585 (f3684c73e); docs only.*

*Plan cleanup 2026-12-25: keep open, only A1 left, and it can be run now. The S21's store app `uk.sirous.dinoreader` is 1.149.13 (versionCode 1149013), installed from Play (`dumpsys package`: installer `com.android.vending`, updated 2026-12-24 15:26), and tag `dino-v1.149.13` contains part A (f8765af9c), so "needs the store package from a Play test track" is met. The licence-test account is recorded in Slice 358 (ticked 2026-11-14, `ashkan.sirous@gmail.com`; not re-read today). Worker: `PURCHASE_OUTCOMES` on `main` has `abandoned`, and `wrangler deployments list` shows deployments on 2026-12-25, after the merge. iOS: the App Store has 1.149.1, which is older than part A; `dino-ios-v1.150.1` holds it. The Play production version was not read. The week-after-release log read is now a Watch line in `plan.md`, not part of this slice.*

*In progress (2026-12-24): part A merged as PR #2451 (f8765af9c), with A1 open (six real Play sheet cases); iOS's cancelled and failed cases not yet verified. Planned 2026-12-24 (new, owner ask; no outside waits). Corrected the same day: the first version had a part B on iPhone prices, written without a search of the earlier slices; Slices 590 and 647 already built that, so part B is removed (see "Earlier slices").*

**Untried:** what the app records when a book purchase goes to the background with the Play payment sheet open. For the yearly subscription this was run on the S21 on 2026-12-26; the book is still untried.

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

**Earlier slices** (read from `origin/main` 2026-12-24; first version is the first `dino-v` tag that holds the merge)

- 358, Android "Connect to the internet to buy" with no Buy button: built, from 1.126.0.
- 455, the `purchase` event with `shown`, `started`, `bought`, `pending`, `cancelled`, `failed`, `already_owned`: built, from 1.136.7. This slice builds on it: 455 gave no reason on `failed` and no outcome for a purchase the store never answered.
- 565, a billing error carries the store's code: built, from 1.138.3.
- 590, iOS prices missing: built (PR #1816).
- 647, prices load reliably (a second read, saved prices, "Checking prices" with Try again, `prices_shown` and `prices_recovered`): part A from 1.140.2, parts B to D from 1.141.5. In the stores since App Store 1.149.1 and Play production 1.148.0 (the plan's read of 2026-12-23).
- So the `prices_missing` rows above, on iOS 1.136.5, 1.137.x and 1.140.x, are from before the full fix, and `prices_shown` exists only from 1.141.5. Whether the fix works is the Watch line of Slice 647 in `plan.md` (no earlier than 2026-12-28; the owner's bar of 2026-12-14: under 1% of first launches with a price error is fine, over 5% gets a new slice). Nothing about prices is planned here.

**Decisions**

- Decided by this session: first make every purchase say how it ended and why, on all three platforms; the cause of the unfinished ones is fixed from what the probe and those reasons show.
- Decided by this session: nothing here changes a price, a product or a store listing, and nothing is pushed to a store.
- Decided by this session: the new event fields are recorded only on production builds, like every usage event.

**Work items**

1. The probe comes first: A1 (a purchase left half-way on the S21). Its result is written into this file before the fix is built.

**A. Every started purchase says how it ended, and why**
**Touches, part A:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/Sources/DinoStoreKit/DinoStoreKit.swift` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines)
**Waits for:** none

- [ ] **A1.** Run the probe on the S21 dev app with a Play licence-test account: start the yearly subscription and a book purchase, and each time (a) close the payment sheet, (b) send the app to the background with the sheet open and come back, (c) let the test card decline. Write which events and which local trace lines appear, and whether a result ever reaches the app.
  - Left open: the probe ran, but no payment sheet could be opened, see the A1 result below. None of the six cases (the yearly subscription and a book purchase, each closed, sent to the background and declined) was reached; they are listed under *Not yet verified*.
  - 2026-12-25: run it on the S21's Play-installed store app (1.149.13, has part A) signed in as the licence tester, not the dev app. Go on only if Google's sheet shows a test payment method; never clear or uninstall the app. A cancelled or failed row from this phone may be counted as a real one (Slice 502 flags only `bought`; whether Slice 623 covers it was not checked), so note the run's time.
  - 2026-12-26: 4 of 6 cases reached, see "A1 result, 2026-12-26". Left: book (b) and (c). Book (b) and (c) not reached (owner, 2026-12-26, above); no work left to do on A1.
- [x] **A2.** `purchase.*.failed` carries the store's code (and on iOS the StoreKit error kind) in the event, and the message in the local purchase trace. Android, iOS and Windows.
- [x] **A3.** A started purchase always gets one outcome event. If the app comes back or starts again with no answer, it asks the store and reports `bought`, `cancelled`, `pending` or `abandoned`, with the seconds since the start.
- [x] **A4.** A failed acknowledge is reported as a fallback with its code, and retried at the next store read.
- [x] **A5.** Tests for A2 to A4, and a scripted phone flow for the three A1 cases on the dev app.
  - The phone flow (`tools/phone/checks/purchase-outcomes.ps1`) runs on the Debug fake store, not on Google's sheet.

**A1 result (probe on the S21, 2026-12-24 06:18-06:22Z, dev app 99.0.0): no payment sheet could be opened, so none of the six cases was reached.**

- Google Play Billing connects and answers `code=Ok`, but gives the dev app no products: `product details: code=Ok debug='' asked=1 got=0 unfetched=1 [uk.sirous.dinoreader.book.goldilocks:3]`, the same for `[uk.sirous.dinoreader.sub:3]`, and `prices missing count=19 of=19`. There is no Buy button and Continue is greyed, so no `purchase.*` event was written.
- Likely cause, not confirmed: `uk.sirous.dinoreader.dbg` is not an app in Google Play. A real sheet needs the store package from a test track with a licence-test account.
- Still unknown: whether Play's answer reaches the app after the sheet is left open or the app goes to the background.
- What Google's documentation says (read 2026-12-24): the result listener fires on return from the launcher if the sheet was still visible, but not in every case, and the app should ask `queryPurchasesAsync` in `onResume` and on connect. So A3 is built to hold whether or not the listener answers.
- The A5 phone flow therefore runs on the Debug fake store (`Testing/FakePurchases.cs`), which covers the app's side of the three cases and not Google's sheet.

**A1 result, 2026-12-26 (S21, store app 1.149.13 from Play, licence-test account, no real payment): in all 4 cases reached a result came to the app, but only after Google's sheet or message was closed.**

| Case | Started (UTC) | What Google showed | `buy answer code` | Settled line | What the app showed |
| --- | --- | --- | --- | --- | --- |
| Yearly (a) closed | 01:29:55 | Back gave no result at first; Play showed "You'll get these benefits if you subscribe" (No, thanks / Continue); result after "No, thanks" | UserCancelled | `sub_yearly.cancelled.paid` code=-1 seconds=47 | Dino Plus page, no message |
| Yearly (b) background | 01:30:53 | Home for about 15 s and back: no result on leaving or returning, the sheet was still open; result after Back closed it | UserCancelled | `sub_yearly.cancelled.paid` code=-1 seconds=42 | Books shelf, locked |
| Yearly (c) declined ("Test card, always declines") | 01:32:28 | "Declined by always denied test instrument", nothing logged until "Got it" was tapped | BillingUnavailable | `sub_yearly.failed.paid` code=3 seconds=101 | "The purchase didn't go through. Please try again." |
| Book (a) closed (The Ugly Duckling) | 01:40:21 | A "Review and agree" page (consent to immediate performance and losing the right of withdrawal, only button "Agree") before any payment method; closed with Back | UserCancelled | `book.cancelled` code=-1 seconds=30 | Book page with the Buy button, not owned |
| Book (b) and (c) | not reached | The "Review and agree" page shows no test payment method, so the run stopped under A1's own rule. "Agree" is a legal consent on the owner's account, so no agent tapped it | none | none | none |

- Finding: a declined card reaches the app as `BillingUnavailable`, store code 3. So code 3 on `purchase.*.failed` can mean a declined card, not only that billing is unavailable. (This says nothing about code 3 on `store:billing_error`, which is a failed store read.)
- Finding: a customer who leaves with Google's sheet or message still open gives no answer until it is closed; one who never comes back is what `abandoned` (A3) is for.
- The first tap on Subscribe before case (c) had no visible effect; the cause is not known.
- Not counted: the `no-usage` marker was on for the whole run (01:26Z to 01:42Z), the log shows the usage batches "not sent: TestInstall", and the last batches were dropped the same way before the marker was removed, so this run is not in the production counts.

**Device check**

- Android: only the dev app `uk.sirous.dinoreader.dbg` on the S21 with a licence-test account, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. No real payment is made. Never clear or uninstall the store app `uk.sirous.dinoreader`. (Replaced for A1 on 2026-12-25: the dev app gets no products from Play, so A1 uses the store app, see A1. The rest of the line holds.)
- iOS: a simulator or TestFlight build with a sandbox account, for the cancelled and failed cases of A2 and A3.

**Verification**

- `node .github/scripts/test-map.mjs run` is green.
- S21 dev app: each of the three A1 cases ends with exactly one outcome event, and the declined card shows its store code.
- Ninjalog, the week after the release: no `purchase.*.started` without an outcome on the fixed version, and every `failed` has a code. (Moved 2026-12-25 to a Watch line in `plan.md`; it does not hold this slice.)

**Built (2026-12-24)**

*The settling rule* (`Purchases/OpenPurchases.cs`, `Purchases/BuyAnswers.cs`)

- One outcome per started purchase. The open purchase is saved on the device, so a later run of the app can settle it.
- A store read that holds the product settles it as `bought` or `pending`, even when the read is incomplete.
- `abandoned` comes only from a complete online read, started at least 10 minutes after the purchase started, or in a later run of the app.
- A store answer that names only other products settles no Buy.
- Known limits: Play's cancel and failure answers name no product, so they go to the sheet on screen; two tries of one product cannot be told apart.

*Events*

- `purchase` has the new outcome `abandoned`.
- A settled outcome carries `seconds`, the whole seconds since the start.
- `failed` carries the store's code in `deviceCount`: the Play code, the Windows HRESULT or purchase status, or 200001 and up for StoreKit; the app's own codes 900000 to 900006 when the store gives none.
- New fallback `store:acknowledge_failed`, with Play's code.

*Release order:* the Worker change must be live before an app version with this code reaches people.

*Files changed outside the Touches line:* `docs/analytics/dino-voice-queries.md`; in `src/Dino/DinoReader.App/`, `Purchases/{AcknowledgeFallback,BuyAnswers,IBookPurchases,OpenPurchases,PurchaseCount,PurchaseUpdates,PurchaseUsage,SheetWatch,SwitchablePurchases}.cs`, `Testing/{DinoTestCommands,DinoTestCommands.Purchases,FakePurchases,PurchasesHookPlan}.cs` and `UsageCounter.cs`; `src/Dino/DinoReader.Core/{BookAccess,StoreKit2Answers}.cs`; `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs`; `tools/phone/test-run-checks.ps1`; `worker/events.test.mjs`.

*Results*

- `node .github/scripts/test-map.mjs run` at 42d6bcc61: exit 0, 8655 test cases (1 group not counted). Purchase classes: 230 of 230.
- Android and Windows x64 Debug builds: 0 errors. iOS was built in CI (`dinoreader-ios` passed on 42d6bcc61).
- S21 dev app, `purchase-outcomes`: 3 of 3 (cancelled; `abandoned` with seconds=23 after a restart; failed with code=6). The usage batch was not sent (DebugBuild).

*Changed while building:*

- A store read reports `bought`, `pending` or `abandoned` only; `cancelled` comes from the store's own answer (A3 lists all four for the read).
- `abandoned` waits as the settling rule says, instead of being reported as soon as the app comes back.
- The A5 phone flow runs on the Debug fake store, because the probe could open no payment sheet.

*From review:* every important finding was applied; the small ones left are listed below.

- review read: `D:/ReadTheStupidText-worktrees/reviews/s721a-high.md` findings 11/11 "any incomplete read settles nothing, even a purchase the read proves"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s721a-check.md` findings 4/4 "an answer naming another product settles the Buy whose sheet is up"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s721a-check2.md` findings 1/1 "an older try left to a newer one is not settled by the read that settles the newer one"

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s721a-high.md`: 4 important findings, all fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s721a-check.md`: 2 important findings, both fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s721a-check2.md`: 0 important findings.

#### Small review findings (not fixed)

- 6 lines, moved to docs/plan/small-findings.md

#### Event catalogue rows to add

Added to `docs/analytics/events.md` by the index pass 2026-12-24.

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `purchase` | detail `<what>.<outcome>[.<offer>]`, outcomes now including `abandoned`; `seconds` on a settled outcome; `deviceCount` = store code on `failed` | A started buy settles, by the store's answer or by a later store read | How does every started purchase end, and why did the failed ones fail? | 721 |
| `fallback` `store:acknowledge_failed` | `deviceCount` = Play's response code | Google Play refuses to acknowledge a paid purchase (Android) | Are paid purchases at risk of being refunded? | 721 |

#### For CLAUDE.md (lifted 2026-12-24)

For `src/Dino/DinoReader.App/CLAUDE.md`:

- A started Buy is noted and settled only through `Purchases/OpenPurchases.cs`, which counts one outcome; never record a Buy outcome directly. A store read says `abandoned` only when complete and online, 10 minutes after the start or in a later run. (Slice 721: docs/plan/slices/721-dino-purchases-that-never-finish.md)
- A store answer goes to its Buy through `Purchases/BuyAnswers.cs`; an answer that names only other products settles no Buy. (Slice 721: docs/plan/slices/721-dino-purchases-that-never-finish.md)

#### Not yet verified

- [phone] A1, two of six cases not reached: a book purchase sent to the background, and a book purchase with the declining test card. Google's one-time "Review and agree" terms screen comes before the payment sheet, and the owner does not have the phone (owner, 2026-12-26: "I dont have access to s21. why would I need ro accept my own terms"). No agent presses Agree for the owner.
- [owner] iOS: the cancelled and failed cases of A2 and A3 on a sandbox account.
- [phone] The full ten-minute wait before `abandoned` in one run of the app.
- [session] **Watch:** the week after the release, Ninjalog shows no `purchase.*.started` without an outcome on the fixed version, and every `failed` has a code.
