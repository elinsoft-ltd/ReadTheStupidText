# Slice 590 — Dino iOS: store prices missing (`store:prices_missing`, `store:billing_error`)
**Product:** Dino

*Built 2026-12-10 (items 1-3), merged as PR #1816 (c524e8356); the after-release read (item 4) and the iOS device check wait on a release reaching real iOS users and are tracked in `plan.md` and `docs/plan/unverified.md`. Planned 2026-12-09 (found by the iOS production check of the open `[owner]` lines; Slice 384's line "plans show in iOS app" ran in production and faulted).*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/StoreKit2Bridge.cs`, `tests/Dino/DinoReader.Tests/*`

## Why

Read live on 2026-12-09 (Analytics Engine `dino_usage`, production dataset, iOS only):
- `fallback store:prices_missing`: 86 rows in 81 iOS sessions, 14 countries, versions 1.130.0 to 1.137.2, 2026-11-15..2026-12-06.
- `fallback store:billing_error` (the price query failed): 5 rows in 3 sessions, 1.136.5, 2026-12-02..2026-12-05.
- Screens: first_run, shelf, reading, story_languages, record_intro.

So sold products came back with no price on iOS, and the plans and/or paid-book prices do not show. The cause is unknown (candidates: an asked product id not approved or not cleared for sale in those countries in App Store Connect; the StoreKit price query failing). The code that sets the two reasons is `BookPurchases.cs:656`.

Related, for context only: Slice 384 (docs/plan/slices/384-dino-subscription.md), Slice 346 (docs/plan/slices/346-dino-paid-books.md), Slice 358 (docs/plan/slices/358-dino-android-no-buy-button.md, the same symptom on Android).

## Work items

- [x] 1. Find the cause from three sources together: (a) the events' detail fields and the Ninjalog session logs around them; (b) the code in `BookPurchases` and the iOS StoreKit path (`IosPurchases.cs`, `StoreKit2Bridge.cs`); (c) App Store Connect product state through its API: is every product id the app asks for approved and cleared for sale in those 14 countries.
- [x] 2. Fix it.
- [x] 3. Tests for the fixed path.
- moved out: 4. After the next release, read the event rate of `store:prices_missing` and `store:billing_error` on iOS and write it here. It waits on a release reaching real iOS users, so it is a `Watch (Slice 590)` line in `plan.md`'s *Outstanding work* and a line in `docs/plan/unverified.md`, not an open box here.

## Changed while building

- **Cause (likely, not proven):** Apple's `products(for:)` returns zero priced products with every asked id in `invalid` when the store is not reached; the code counted that as "no price" (`prices_missing`).
- **Evidence:** Analytics Engine iOS fallbacks cluster in Saudi Arabia (77 sessions, 47 `prices_missing`, 6 `billing_error`) and in version 1.136.5. App Store Connect, read only: all 14 paid-book in-app purchases and both subscriptions are APPROVED and available in 175 territories including SAU, so App Store Connect is not at fault. The Ninjalog trace lines (`products response: got= of= invalid=`) were not read.
- **Fix:** new `PriceAnswerJudge.cs` (verdicts `AllKnown`, `SomeUnknown`, `NonePriced`, `NoneKnown`, `Failed`). `IosPurchases.QueryPricesAsync` retries once after 2 s on a zero-priced or failed answer (not on a timeout; a cancel propagates). Final verdict: `NonePriced` stays `prices_missing`; `NoneKnown` or `Failed` is `billing_error` and keeps the last prices. `BookPurchases` trace adds the unpriced ids. Tests: `PriceAnswerJudgeTests`.
- New file `PriceAnswerJudge.cs` sits beside the Touches paths (it is linked into the test project); `StoreKit2Bridge.cs` is untouched.

## From review

- review read: D:\ReadTheStupidText-worktrees\reviews\s590-high.md findings 7/7 "The cause is a guess stated as fact"
- review read: D:\ReadTheStupidText-worktrees\reviews\s590-medium.md findings 5/5 "NoneKnown never fires on the wrapper's real empty answer."
- review read: D:\ReadTheStupidText-worktrees\reviews\s590-medium-2.md findings 4/4 "Cancellation during the 2 s retry delay returns"
- review read: D:\ReadTheStupidText-worktrees\reviews\s590-medium-3.md findings 3/3 "retry control flow untested (only pure helpers tested)"
- Applied (high): cause wording made a hypothesis, cancel during the retry delay, the stale comment, the double compute of unpriced books, a blank price counted as priced.
- Applied (medium): the real wrapper answer shape (empty list plus every id in `invalid`), cancel handling (propagates, no `billing_error`).
- Skipped #5 (`reviews/s590-high.md`): "The retry sequence in `QueryPricesAsync` is untested." - the retry flow is iOS-only code that needs a device to run; only the pure helpers are tested.
- Skipped #3 (`reviews/s590-medium.md`): "A cancel is reported as a timeout." - the null answer that also covers a cancel only changes a trace label, neither case retries.
- Skipped #4 (`reviews/s590-medium-2.md`): "Retry and verdict handling live only under Platforms/iOS" - Android has no twin: its symptom is Slice 358 and its cause is a different billing library.
- Suite: `reviews/s590-suite.md` (DinoReader.Tests 6263 passed, Shared.Tests 1876 passed; iOS compile and iOS device flow not run).

## Review

- D:\ReadTheStupidText-worktrees\reviews\s590-high.md
- D:\ReadTheStupidText-worktrees\reviews\s590-medium.md
- D:\ReadTheStupidText-worktrees\reviews\s590-medium-2.md
- D:\ReadTheStupidText-worktrees\reviews\s590-medium-3.md
- Suite: D:\ReadTheStupidText-worktrees\reviews\s590-suite.md

## Watch (Slice 590)

Rewritten 2026-12-16 (Slice 660 item 14). The device count is `COUNT(DISTINCT blob16)`, the per-launch session id (Slice 250); `index1` is the event name (`worker/events/batch.ts` line 44), not a device, and Dino has no install or device id by design. Query run 2026-12-16 (read-only, `analytics-query` route, token `CF_ANALYTICS_READ_TOKEN`): `SELECT blob6, COUNT() AS n, COUNT(DISTINCT blob16) AS sessions FROM dino_usage WHERE blob7='ios' AND timestamp > NOW() - INTERVAL '7' DAY GROUP BY blob6 ORDER BY blob6`, plus the same with `blob1='fallback' AND blob9 LIKE 'store:%'` grouped by `blob6, blob9`. Baseline 1.136.5: 64 sessions, `store:prices_missing` 45 rows in 42 sessions. On versions >= 1.138.4 there are 4 sessions (1.140.0, 1.140.1, 1.140.2, 1.140.4, one each): 1 `prices_missing` on 1.140.0, 1 `prices_missing` and 1 `billing_error` on 1.140.1, none on 1.140.2 or 1.140.4. Trigger: due at 30 distinct sessions on iOS versions >= 1.138.4 in 7 days (now 4); then write the share of sessions with `prices_missing` or `billing_error` against the 1.136.5 baseline here. Full text: `docs/plan/notes/2026-12-16-outstanding-detail.md`.

**Rate read 2026-12-21 (trigger reached; plan-cleanup check).** Same two queries (read-only, 7 days, iOS, `blob16` sessions): versions >= 1.138.4 have 33 sessions (1.140.4 21; 1.140.0, .1, .2, .5, .9, .10, .13, 1.141.4, 1.145.1, 1.146.0 one each; 1.149.1 two). `store:prices_missing` 3 rows in 3 sessions (1.140.0, 1.140.1, 1.149.1 `prices_missing:standard`) = 9% of sessions; `store:billing_error` 5 rows in 5 sessions (1.140.1, 1.140.4 x3, 1.140.9) = 15%; either of them in 7 of 33 sessions = 21%, against the 1.136.5 baseline `prices_missing` 42 of 64 sessions = 66% (2026-12-16 read). The fix (PR #1816) cut the missing-price share from about two thirds to about one tenth of sessions. Watch line closed.

## Not yet verified

Four checks (the event rate after the fix, the iOS compile, the iOS price-load path on a device or TestFlight build, why Saudi Arabia is the hot spot) are lines under Slice 590 in `docs/plan/unverified.md`; none is a box here.
