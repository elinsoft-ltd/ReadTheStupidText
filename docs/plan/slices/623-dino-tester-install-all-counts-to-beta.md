# Slice 623 — Dino: once an install makes a store test buy, all its counts go to the test dataset
**Product:** Dino

*Built 2026-12-12, merged as PR #1926 (8dd791fd) with `[skip ci]` (batched release: not live until the driver's batched release); the S21 and iOS simulator checks are not yet run.*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/Purchases/PurchaseUsage.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/TestCheckAsk.cs`, `worker/events/batch.ts`, `worker/events.test.mjs`, `tests/Dino/DinoReader.Tests/**`, `.claude/skills/summary-of-the-day/SKILL.md`

**Why:** on 2026-12-12 the owner asked: "do you have a way to separate my test buys from the real ones? both in our own analytics and from google play and apple? cause these mother fuckers apparently record my test purchase still as a purchase!" Slice 502 sends only the `bought` count of a test buy to `dino_usage_beta`; its item 4 notes that `shown` and `started` are counted before the buy and still reach `dino_usage`. A live read on 2026-12-12 (analytics-query, last 30 days) found exactly that:
- Android 1.138.3, 2026-12-11: `sub_yearly.started.paid` (2), `sub_monthly.shown.paid` (4) and `sub_yearly.shown.paid` (4) in production, while the matching `sub_yearly.bought.paid` (2) sits in beta.
- 2026-12-10, Android 1.138.3: `sub_yearly.started.paid` (1) in production, `bought` (1) in beta.
- 2026-12-10, Android 1.138.2: `book.started` on book `0fa29ae0d09643a9a16a5e586e8c7119` (2) in production, `book.bought` on the same book (1) in beta.

The funnel (shown, started, bought) is therefore inflated by the owner's own tests even though sales are not.

**Decisions (this planning session, 2026-12-12):**
- An install that gets a `Test` answer from a store test check (Slice 502: Android Worker check, iOS `Transaction.environment`) remembers it in a preference, `dino.usage.testerInstall`. From then on every usage batch from that install goes to the beta route (`/api/events/beta`), the same as a TestFlight build (Slice 251). It is never cleared by the app; a reinstall clears it.
- The counts of the buy that revealed it (`shown`, `started` already queued but not yet sent) are moved to beta too: the queue is re-tagged before the next send. Counts already sent cannot be taken back (Analytics Engine is append-only).
- iOS: a TestFlight build already sends everything to beta (Slice 251). A sandbox buy from an App Store build (Xcode or a sandbox account) sets the same flag.
- Windows: no test marker exists (Slice 502), unchanged.
- The rows already in production (listed under Why, plus Slice 502 item 6's Dec 1-3 rows) are written into `.claude/skills/summary-of-the-day/SKILL.md` as known owner test rows to leave out of answers; they age out of Analytics Engine about 90 days after they were written.
- Store reports are outside this slice: Google's help says license-tester test orders are not in Play's subscription reporting (support.google.com/googleplay/android-developer/answer/7391949, read 2026-12-12). Apple's pages read on 2026-12-12 do not say whether sandbox buys or offer-code redemptions count in Sales and Trends; an offer code redeemed in the production App Store is a real (free) subscription to Apple and to our store-notification rows (`ios.subscribed.code`). Read 2026-12-14 (Slice 635 item 56): "App Analytics excludes sales metrics (In-App Purchases, sales, paying users, proceeds) from TestFlight builds, while Sales and Trends includes them." (https://developer.apple.com/help/app-store-connect/measure-app-performance/differences-in-reporting-tools/), so the owner's TestFlight test buys do count in Sales and Trends and not in App Analytics. Offer-code redemptions are reported apart, in the Subscription Offer Redemption Report (https://developer.apple.com/help/app-store-connect/reference/subscription-offer-redemption-report/), and offer code data is in the Sales and Trends subscription reports (https://developer.apple.com/news/?id=bjj0cjau). Apple's pages read say nothing about sandbox buys made outside TestFlight.

**Work:**
- [x] 1. App: set `dino.usage.testerInstall` when a buy is marked `PurchaseMark.Test` (Android and iOS, in `BookPurchases`); `UsageCounter` sends every batch to the beta route while it is set, and re-tags queued counts once it is set. Unit tests: after a Test answer, the next batch goes to beta; a `None` or `Unverified` answer does not set it.
- [x] 2. Worker: nothing new if the beta route is reused; add a test that a batch on the beta route with purchase counts never writes `DINO_USAGE`.
- [x] 3. `summary-of-the-day` skill: list the known owner test rows to leave out (dates, version, detail, book id).

**Verification:**
- S21, Play license tester, production-track build: open the paywall, buy `sub_yearly`, then open the paywall again. `analytics-query` finds the second `shown` in `dino_usage_beta` and none in `dino_usage` after the buy.
- iOS: a sandbox buy from a non-TestFlight build sets the flag (simulator StoreKit test, `xcode` environment).

**Not yet verified:**
- [phone] S21 Play license-tester check (first Verification line above) not run on a device.
- [owner] iOS simulator StoreKit sandbox check (second Verification line above) not run.

**Built as:** the build does not re-tag queued counts; the Worker reads a batch-level `tester` flag (set from the `dino.usage.testerInstall` preference) and writes the whole batch to beta, queued counts included. A Test answer sets the flag from `BookPurchases` even when the buy was never queued. Work item 1 and Decisions lines 14-15 above describe the earlier design (client switches route, queue re-tagged); this paragraph is what was built.

**Changed while building:**
- Cloud-built. Core: `TesterInstallFlag` (in `TestCheckAsk.cs`) and `UsageBatch.ToJson(..., tester)`; `UsageCounter` adds `"tester":true` to a batch while the flag is set; Worker `worker/events/batch.ts` routes a flagged batch to `DINO_USAGE_BETA` on either route.
- `BookPurchases.ReplaceMarkOrReport` calls `NoteMark` before the `queued` check, so a Test answer marks the install even when the buy was never queued (review 1 fix, with a new test).

**Checks run:** Dino.Tests 6522 pass, Shared.Tests 1887 pass, worker events tests 113 pass, Android build ok.

## Review
- `reviews/623-high.md` (1 important, 4 nits)
- `reviews/623-medium.md` (5 nits)

#### From review
review read: `reviews/623-high.md` findings 5/5 "A Test answer from the Android store check does not mark the install when the buy was never queued"
review read: `reviews/623-medium.md` findings 5/5 "NoteMark ignores its injected `usage`; flag is global static."
- Applied high #1 (not-queued Test answer did not set the flag), #2 (test for it), #5 (slice wording and Not yet verified lines).
- Skipped #3 (`reviews/623-high.md`): "Two JSDoc blocks are stacked: the original "Turns one raw count into a data point" comment is orphaned from `PointMaker` by the new Slice 623 comment and `TesterContext`." - doc-only nit, not applied in this round.
- Skipped #4 (`reviews/623-high.md`): "`tester` is read from the client body unauthenticated, so any caller can post `tester: true` and have a whole batch written to beta instead of production." - accepted limitation: the beta route already accepts anything, so this widens no trust.
*Reasons for #1-#5 checked against the code on 2026-12-14 (Slice 635); the reasons of the original round were not recorded.*

- Skipped #1 (`reviews/623-medium.md`): "NoteMark ignores its injected `usage`; flag is global static." - nit: the app builds its `PurchaseUsage` over the one real counter (`BookPurchases.cs` line 16), so no second counter in the app can set the flag by accident.
- Skipped #2 (`reviews/623-medium.md`): "NoteMark runs up to three times per Test buy (Record, ReplaceMark, ReplaceMarkOrReport)" - the repeat is harmless: the flag only goes to true.
- Skipped #3 (`reviews/623-medium.md`): "No test for tester:true with DINO_USAGE_BETA unbound" - small, not promoted: the behaviour is right (`worker/events/batch.ts` line 208 drops the count when the binding is missing); only a test is missing.
- Skipped #4 (`reviews/623-medium.md`): "lists no rows" - the Dec 1-3 rows belong to Slice 502 item 6, still unticked, which lists them for `analytics-query`.
- Skipped #5 (`reviews/623-medium.md`): "Ticked item 1 still describes the unbuilt design" - the "Built as" paragraph records the real design and says so; item 1 and the Decisions text are left as planned.
