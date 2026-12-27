# Slice 591 — Dino: one `book_update` `failed:17:18` in production
**Product:** Dino

*Plan-cleanup check 2026-12-27 (origin/main c7438ef5a): known risk still there, `StagedBookUpdates.cs` catch-all at lines 544-551, `ReportApply(entry, Failed)` at 549; PR #2602 (merged 2026-12-27) kept it. It stays one Outstanding work line; the slice stays closed.*

*Plan-cleanup check 2026-12-25: the known risk below is still in `origin/main` (`StagedBookUpdates.cs` catch-all at line 470, `ReportApply(entry, Failed)` at 475). `BookUpdateEvents.Report` (`BookUpdater.cs`) leaves `Failed` out of its once-per-process dedupe on purpose ("every capped retry is counted"), so a fix belongs in that catch-all, not in `Report`. The slice stays closed.*

*Built 2026-12-10, merged as PR #1814 (f1033e246); the Ninjalog read (item 2) was not done, see *Not yet verified*. Planned 2026-12-09 (found by the iOS production check of the open `[owner]` lines; Slice 313's line "book text and sound update" ran in production and had one failure).*

**Touches:** `src/Dino/DinoReader.App/BookUpdater.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `worker/*` (only if the cause is there), `tests/Dino/DinoReader.Tests/*`

## Why

Read live on 2026-12-09 (Analytics Engine `dino_usage`, production dataset): `book_update` has 115 rows in 29 sessions, 11 countries (2026-11-22..2026-12-09): staged 55, updated 59, failed 1. The failed row is `failed:17:18`, French UI, shelf screen, 1.136.5. One failure in 115, no crash. The `book_update` event is written in `BookUpdater.cs` (the count class near line 624, Slice 313: docs/plan/slices/313-dino-book-text-and-sound-in-step.md).

## Work items

- [x] 1. Decode what `17:18` means. The detail is `<result>:<from>:<to>` (`BookUpdateUsage.Detail`, `BookTextCurrency.cs`): `failed:17:18` is a shelf book recorded at v17 whose store version is v18, and the update failed. `BookUpdateResult.Failed` is reported from five places, all retryable except the 404: `BookUpdater.cs` baseline fetch with no network (`SyncBehindAsync`, the `ReportEach` call), `StageResultAsync` (any download or storage failure; a 404 also gives up), `StageOneAsync` (weekly check, 404 only), and `StagedBookUpdates.cs` `ApplyOneAsync` (bad staged package, deleted and downloaded again; swap fault, entry kept and retried).
- [x] 3. Decided from code and counts, not from the log: no code change. All sources except the 404 are transient or self-healing by design (Slice 313): the pack is not given up, the next listing pass retries, and `UpdateCheckFailed` is reported as a fallback. The 404 is different and is a live possible cause of this row: `BookUpdater.cs` `StageResultAsync` and `StageOneAsync` call `BookTextFailures.GiveUp(id, storeVersion)` and still report `BookUpdateResult.Failed`, so a store that lists v18 before it serves the v18 package gives exactly `failed:17:18` once. After the give-up the book is not fetched again for v18 (`IsGivenUp` in `BehindAsync`, `SyncBehindAsync` and the weekly check) until the store version changes, so it stays on v17 text and never repeats per device; the "repeats per device" reopen rule below cannot catch it, and "most likely updated on a later pass" is unproven for it. The live data (59 `updated` rows against 1 `failed` in 115, no crash) is consistent with the transient sources but does not exclude the 404. A real bug in the transient sources would show as the same `failed:N:M` repeating for one device; one row does not. Reopen only if the count grows or repeats per device, or the Ninjalog read (item 2) shows a 404 for this row.
- Known risk (not fixed here): `StagedBookUpdates.cs` `ApplyOneAsync` (the catch-all swap fault) keeps the staged entry and reports `Failed` on every apply, and nothing dedupes it, so a persistent storage fault would repeat `failed:N:M` for one device on every apply, not once.
- [x] 4. Test added: `BookTextCurrencyTests.The_book_update_detail_is_result_from_to` has the `failed:17:18` case (`tests/Dino/DinoReader.Tests/BookTextCurrencyTests.cs`).

#### Not yet verified

- Item 2, the Ninjalog read: which of the five `Failed` sources produced the one `failed:17:18` row (404 give-up versus a transient failure). No tool in the night run reaches Ninjalog, so the log was not read and the 404 give-up cause is not excluded. Reopen if the count grows or repeats per device.

#### From review

- Skipped #4 (`reviews/s591-high.md`): "The new `failed:17:18` row only exercises `BookUpdateUsage.Detail` (string join plus clamp)." - kept on purpose as the decode record of the one production row; it was never meant to cover the retry or give-up behaviour.
- Skipped #2 (`reviews/s591-medium.md`): "the StagedBookUpdates.cs catch-all swap fault keeps the staged entry and reports Failed on every apply with no dedupe, but no slice is opened and no Watch line exists." - pre_existing, already recorded as a known risk in this slice from high #3.
- Skipped #5 (`reviews/s591-medium.md`): "has no Watch line or query, so it can never fire." - repeats skipped high #5; a Watch line needs an owner-approved query.
- Skipped #5 (`reviews/s591-high.md`): "has no owner, no Watch line and no query, so nothing will check it" - a Watch line needs an owner-approved query, out of scope for this fix.
