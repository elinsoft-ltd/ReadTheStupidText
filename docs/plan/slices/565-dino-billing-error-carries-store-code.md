### Slice 565 — Dino: a billing error says which store error it was
**Product:** Dino

*Plan-cleanup check 2026-12-09: keep open, all four items still unbuilt. Read origin/main: `BookPurchases.cs:656,673` still reports `billing_error` with no code (comment says the code is only in the trace line); no store-code field in `src/Dino`, `worker` or `docs/analytics`. No wait, no outside event, nothing to move out.*

*Planned 2026-12-09 from the owner's day summary. The owner asked 2026-12-09 "specially the billing error. why and when did they happen?"; the logs could say when but not why. Owner, same day: "add them!". The design below was decided by the planning session, not by the owner.*

split-ok: Slices 563, 564 and 565 are three different bugs found in one day's data, in different code (crash reporting, the clip packs, the purchase clients); each is useful alone.

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Shared/Sirous.Reading.Application/Usage/*.cs`, `worker/events/*.ts`, `worker/events*.test.mjs`, `tests/Dino/DinoReader.Tests/*Purchase*Tests.cs`

## Why

2026-12-09 17:28:13 UTC: a new Android phone in Bhutan (1.136.0, session `e6a01191918546320760c3094fd57ad9`) sent
`store:billing_error` 8 s into its first launch, on the welcome screen, before any shop page. It came from the price query
the app runs at start. `BookPurchases.cs:656` reports `billing_error` when the price query fails. The store's own answer
(Play's `BillingResponseCode`, StoreKit's error, the Windows HRESULT) goes only into the device's trace line
(`AndroidPurchases.cs:175-192`), so the logs cannot tell a country where Play billing is not offered from a Play service that
is out of date or a network failure.

## Work

- [ ] 1. The failed price query returns its store code with the result on all three platforms: Android `BillingResponseCode`, iOS the `StoreKitError`/`SKError` code, Windows the HRESULT.
- [ ] 2. The `billing_error` fallback row carries that code as a number in a numeric field of the event (never free text from the device). Name the field in `worker/events` and in `docs/analytics/` so the `summary-of-the-day` skill and `analytics-query` can read it.
- [ ] 3. Tests: each platform's code mapping, and the worker keeps the field.
- [ ] 4. Update `.claude/skills/summary-of-the-day/SKILL.md`'s *Why* bullet to read the code, with the meaning of the common Play codes (3 `BILLING_UNAVAILABLE`, 2 `SERVICE_UNAVAILABLE`, 6 `ERROR`, -1 `SERVICE_DISCONNECTED`), checked against Google's current docs through `library-docs`.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and the worker tests pass.
- An emulator run with no Play account signed in shows a `billing_error` row with code 3 in the Debug marker line.
