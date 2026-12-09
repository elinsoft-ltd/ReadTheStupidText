# Slice 582 — Dino iOS: store prices missing (`store:prices_missing`, `store:billing_error`)
**Product:** Dino

*Planned 2026-12-09 (found by the iOS production check of the open `[owner]` lines; Slice 384's line "plans show in iOS app" ran in production and faulted).*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/StoreKit2Bridge.cs`, `tests/Dino/DinoReader.Tests/*`

## Why

Read live on 2026-12-09 (Analytics Engine `dino_usage`, production dataset, iOS only):
- `fallback store:prices_missing`: 86 rows in 81 iOS sessions, 14 countries, versions 1.130.0 to 1.137.2, 2026-11-15..2026-12-06.
- `fallback store:billing_error` (the price query failed): 5 rows in 3 sessions, 1.136.5, 2026-12-02..2026-12-05.
- Screens: first_run, shelf, reading, story_languages, record_intro.

So sold products came back with no price on iOS, and the plans and/or paid-book prices do not show. The cause is unknown (candidates: an asked product id not approved or not cleared for sale in those countries in App Store Connect; the StoreKit price query failing). The code that sets the two reasons is `BookPurchases.cs:656`.

Related, for context only: Slice 384 (docs/plan/slices/384-dino-subscription.md), Slice 346 (docs/plan/slices/346-dino-paid-books.md), Slice 358 (docs/plan/slices/358-dino-android-no-buy-button.md, the same symptom on Android).

## Work items

- [ ] 1. Find the cause from three sources together: (a) the events' detail fields and the Ninjalog session logs around them; (b) the code in `BookPurchases` and the iOS StoreKit path (`IosPurchases.cs`, `StoreKit2Bridge.cs`); (c) App Store Connect product state through its API: is every product id the app asks for approved and cleared for sale in those 14 countries.
- [ ] 2. Fix it.
- [ ] 3. Tests for the fixed path.
- [ ] 4. After the next release, read the event rate of `store:prices_missing` and `store:billing_error` on iOS and write it here.

## Not yet verified

- [ ] The event rate after the fix (item 4), read from `dino_usage` once a release is in real iOS users' hands.
