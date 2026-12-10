### Slice 565 — Dino: a billing error says which store error it was
**Product:** Dino

*Built 2026-12-10, merged as PR #1826 (b8fba34d5). Items 1-4 done and ticked. The Android and iOS heads were not compiled on this Windows host, and the emulator check was not reached (see Not yet verified).*

*Planned 2026-12-09 from the owner's day summary. The owner asked 2026-12-09 "specially the billing error. why and when did they happen?"; the logs could say when but not why. Owner, same day: "add them!". The design below was decided by the planning session, not by the owner.*

split-ok: Slices 563, 564 and 565 are three different bugs found in one day's data, in different code (crash reporting, the clip packs, the purchase clients); each is useful alone.

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/IBookPurchases.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs`, `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs`, `src/Shared/Sirous.Reading.Application/Usage/*.cs`, `worker/events/*.ts`, `worker/events*.test.mjs`, `tests/Dino/DinoReader.Tests/*Purchase*Tests.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/DinoFallbackSink.cs`, `docs/analytics/dino-voice-queries.md`, `.claude/skills/summary-of-the-day/SKILL.md`

## Why

2026-12-09 17:28:13 UTC: a new Android phone in Bhutan (1.136.0, session `e6a01191918546320760c3094fd57ad9`) sent
`store:billing_error` 8 s into its first launch, on the welcome screen, before any shop page. It came from the price query
the app runs at start. `BookPurchases.cs:656` reports `billing_error` when the price query fails. The store's own answer
(Play's `BillingResponseCode`, StoreKit's error, the Windows HRESULT) goes only into the device's trace line
(`AndroidPurchases.cs:175-192`), so the logs cannot tell a country where Play billing is not offered from a Play service that
is out of date or a network failure.

## Work

- [x] 1. The failed price query returns its store code with the result on all three platforms: Android `BillingResponseCode`, iOS the `StoreKitError`/`SKError` code, Windows the HRESULT.
- [x] 2. The `billing_error` fallback row carries that code as a number in a numeric field of the event (never free text from the device). Name the field in `worker/events` and in `docs/analytics/` so the `summary-of-the-day` skill and `analytics-query` can read it.
- [x] 3. Tests: each platform's code mapping, and the worker keeps the field.
- [x] 4. Update `.claude/skills/summary-of-the-day/SKILL.md`'s *Why* bullet to read the code, with the meaning of the common Play codes (3 `BILLING_UNAVAILABLE`, 2 `SERVICE_UNAVAILABLE`, 6 `ERROR`, -1 `SERVICE_DISCONNECTED`), checked against Google's current docs through `library-docs`.

*Changed while building:*

- Touches widened beyond the planned list: `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/DinoFallbackSink.cs`, the new `src/Shared/Sirous.Reading.Application/Usage/StoreCodes.cs`, `docs/analytics/dino-voice-queries.md` and `.claude/skills/summary-of-the-day/SKILL.md`.
- Store code wire encoding: Android `BillingResponseCode` as is, negatives sent as `100 - code`; iOS the StoreKit/SKError code, negatives sent as `100000 - code`; Windows the low 16 bits of the HRESULT.
- The code travels as `deviceCount` (`double4` in the Worker) only on `store:billing_error` fallback rows; `-1` means none. The Worker constant is `FALLBACK_STORE_CODE_DETAIL` (`worker/events/dino.ts`, `worker/events/lists.ts`); the field is documented in `docs/analytics/dino-voice-queries.md` and read by the `summary-of-the-day` skill.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s565-high.md` (level high)
- `D:/ReadTheStupidText-worktrees/reviews/s565-medium.md` (level medium, three rounds)
- `D:/ReadTheStupidText-worktrees/reviews/s565-suite.md` (check-pass suite: Shared.Tests 1876 passed, DinoReader.Tests 6339 passed, worker events tests exit 0, Windows Release build of Dino built)

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and the worker tests pass.
- An emulator run with no Play account signed in shows a `billing_error` row with code 3 in the Debug marker line.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s565-high.md findings 5/7 (#6 and #7 not read past their headings; the fixer's lines below cover them) "The test covers `Sirous.Reading.Application.Usage.StoreCodes` and the sink extension"
- review read: D:/ReadTheStupidText-worktrees/reviews/s565-medium.md findings 13/13 "FallbackCodeMemory never cleared. FIXED (Take on read)."
- Fixed high #3 (iOS negative codes sent as `100000 - code`) and #4 (the skill now says `0x6107` is the app not associated with the Microsoft Store, and that the low 16 bits drop the facility).
- Skipped #5 (`reviews/s565-high.md`): "The test covers `Sirous.Reading.Application.Usage.StoreCodes` and the sink extension, both in the Shared Application project, but it sits in `tests/Dino/DinoReader.Tests`." - moving the tests is speculative churn; the Touches glob `*Purchase*Tests.cs` already names the file.
- Skipped #7 (`reviews/s565-high.md`): "`StoreCodes.cs` (67 lines) holds three unrelated public types: the `StoreCodes` mapping class, the `IFallbackCodeSink` interface and the `FallbackCodeSinks` extension." - file naming is style, no fault.
- Skipped #3 (`reviews/s565-medium.md`): "StoreCodes.cs, ReportCode silently drops the code when the sink is" - speculative: the one production sink (DinoFallbackSink) is an IFallbackCodeSink and nothing wraps it.
- Skipped #4 (`reviews/s565-medium.md`): "StoreCodes.cs, HRESULT & 0xFFFF drops the facility. SKIPPED (nit). Fork" - the low 16 bits are the documented design (Windows Store errors are told apart by their low word).
- Round 2 (`reviews/s565-medium.md`): fixed #6 (a Play setup refusal returns from the read as an unreachable snapshot with PricesFailed and its code; `BookPurchases.ReportReadProblems` turns that into a billing_error carrying the code via `StoreCodes.UnreachableReason`; the snapshot stays unreachable on purpose, so the last owned books are kept and not wiped), #7 (`ConnectAsync` returns the code, no instance field) and #8 (`FallbackCodeMemory.Note` with no code drops the remembered one).
- Round 3 (`reviews/s565-medium.md`): fixed #9 (the iOS "StoreKit 2 unavailable" read returns plain `Empty` again, so it stays store_failed). Skipped #10 (`reviews/s565-medium.md`): "AndroidPurchases.cs:36, nit, every Play setup refusal" - kept, intended: every Play setup refusal is a billing_error with its code, which is what the slice wants for the no-Play-account case (code 3). Skipped #11 (`reviews/s565-medium.md`): "StoreCodes.cs (ReportCode), nit, same as #3" - already dispositioned as skipped above. Skipped #12 (`reviews/s565-medium.md`): "StoreCodes.cs:48 (OfHResult), nit, same as #4" - already dispositioned as skipped above; the Worker drops an out-of-range code to none. Skipped #13 (`reviews/s565-medium.md`): "UsageCounter.cs, nit, the file has LF endings with a git CRLF warning" - style, unverified; line-endings check exits 0.
- Fixed #1 and #2: the once-per-problem key now holds the store code, and the session-total row carries the latest real code (`FallbackCodeMemory`); iOS negative codes are sent as `100000 - code` (domain still not kept).

#### Not yet verified

- [phone] Emulator check not reached: with no Play account signed in, the Debug marker `[Purchases] billing error prices code=3` should show code 3. No x86_64 Debug APK is cached and no flow asserts the marker; a new flow with `# expect-log:` is needed.
- [session] The Android and iOS heads were not compiled on this Windows host; CI and Mac builds compile them. The unchecked bits are the `(int?)answer.Result?.ResponseCode` cast and the `StoreKit2Answers.Error` parsing.
