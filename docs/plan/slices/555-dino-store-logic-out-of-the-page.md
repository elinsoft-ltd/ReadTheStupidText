### Slice 555 — Dino: the store's logic out of the page, tested without a device
**Product:** Dino

split-ok: Slices 555, 556 and 557 are the same kind of change on three different sets of files; each is useful alone, each is more than half a day, and one slice would hold three of the app's most edited files at once.

*Plan cleanup 2026-12-09 (22:12): verdict close. PR #1761 (`feat/s555`) merged 2026-12-09T21:20:32Z (`gh pr list`); `StoreDownloadRun`, `StoreFilterSelection`, `StoreListingRules`, `StoreRestoreRules` are on `origin/main`. Item 4 was met only for the outer download sequence; the stalled-part, wrong-size and purchase-lag retry tests moved to a proposed new slice, and the `store-server-errors` / `store-payment-required` emulator timeout follow-up (Open item below) to another. Unverified iOS and phone checks stay in `unverified.md`.*

*Built 2026-12-09, merged as PR #1761 (2026-12-09); unit suites green, store flows run on the Android emulator only (see Not yet verified). Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.Core/Store*.cs`, `tests/Dino/DinoReader.Tests/Store*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `StorePage.xaml.cs` (1457 lines) has no test file that names it and `StoreClient.cs` (1337 lines) has one, so the store's rules are checked only by device flows. The buying redesigns (Slice 358 "after five check rounds", Slice 384 under two strikes) were rules that gave different answers by state, found one device run at a time. Same pattern as the pure classes already in Core (`StoreRowRestore`, `BookSheetPlan`, `PictureSizeChoice`).

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` (data in, data out, no MAUI types, no user-facing text), with unit tests for every branch; the page or client keeps only the call. No behaviour changes.
- [x] 1. Filter and age-band selection (`StorePage.xaml.cs`, about lines 826-947): the first one end to end, with the store flow passing unchanged.
- [x] 2. The restore-purchases run (about 1187-1330): states and the message choice; `StoreRowRestore.LineFor` stays the one place that counts arrivals.
- [x] 3. `StoreClient`: the listing load and its retry policy (129, 279, 1287; the parse is already pure, `StoreCatalog.Parse` in Core) and `WantedPacks` (842).
- [x] 4. `StoreClient`: the download run and its retries (509-840) as a state machine that takes a fake fetch, with tests for offline, a stalled part, a wrong size and a retry that succeeds.
- [x] 5. `StorePage`'s 14 `async void` handlers go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino store flows (browse, buy with the test store, restore, offline) on the Android emulator and the iOS simulator pass unchanged.

*Built:* new Core classes `StoreFilterSelection`, `StoreRestoreRules`, `StoreListingRules` and `StoreDownloadRun` (`src/Dino/DinoReader.Core/`) with four test files (`StoreFilterSelectionTests`, `StoreRestoreRulesTests`, `StoreListingRulesTests`, `StoreDownloadRunTests`). `StorePage`'s 14 `async void` handlers and 3 discarded tasks now go through `BackgroundWork.Run`, and the `StorePage` line is removed from `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt`. `FallbackGuardBaseline.txt` is unchanged.

*Changed while building:*
- Item 3: `WantedPacks` already delegated to `AudioPackDue.For`, so only one test was added for it; the listing retry predicates (`ShouldRetry`, `IsTransient`, report reason) moved to `StoreListingRules`, while the load/retry loop around `StoreRetry` stays in `StoreClient`.
- Item 4: only the outer download sequence moved (`StoreDownloadRun.RunAsync`, fake steps in tests). The purchase-lag retry, stalled-part handling and wrong-size check stay in `StoreClient`, so those are still reached only through the client and device flows.
- Item 5 changes behaviour by design: `BackgroundWork.Run` now reports a handler failure as a `FallbackArea.Store` / `StoreFailed` fallback instead of crashing. `_loading` and `_restoring` are cleared in `finally` blocks; a cancel leaves the loading view on purpose.

*From review:* both findings files read to the last finding.
- review read: D:/ReadTheStupidText-worktrees/reviews/s555-high.md findings 6/6 "Slice item 4 asked for the download run and its retries"
- review read: D:/ReadTheStupidText-worktrees/reviews/s555-medium.md findings 6/6 "Harmless today; keep the original short-circuit or pass lazily."
- Applied high #3: the "could not get the story" debug log is restored before the cancel check (a `LogFailure` step in `StoreDownloadRun`, plus a test).
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s555-high.md`): "is still a one-line wrapper over" - style; what moved and what did not is recorded in *Changed while building* above.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s555-high.md`): "outer sequence moved into" - style; the limit is recorded in *Changed while building* above.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s555-high.md`): "is swallowed and reported as a generic" - intended: item 5 of this slice asks for it, and the flags are cleared in `finally` blocks.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s555-high.md`): "Predicates that used to short-circuit now run eagerly" - speculation; the helpers are pure and cheap.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s555-high.md`): "does one thing; 3-30 lines" - style, no behaviour risk.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "Confirm intended and record in the slice file" - intended per item 5; recorded in *Changed while building*.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "Check no caller relied on a loud fault" - same design as item 5; `_loading` is cleared in a `finally`, and the cancel leaves the loading view on purpose.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "Retry predicate lost its short-circuit" - speculation; the helpers are pure and cheap.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "hides the Prepare-before-Fetch ordering" - style, no behaviour risk today.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "is now emitted for the empty catalog" - one extra `[StoreRestore]` debug line for an empty catalog, harmless.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s555-medium.md`): "Use named arguments or a facts record struct" - style; callers are few and each is covered by a test.

*Verified:* `DinoReader.Tests` 6118 total, 0 failed; `Shared.Tests` 1865, 0 failed. Android emulator (Maestro): `store-age-chips`, `store-age-chips-all-taps`, `store-restore` and `first-books-offline` pass. `store-server-errors` failed twice, then passed 2 of 3 reruns on the same build: its four `scrollUntilVisible` steps use `centerElement` with a 30 s timeout on cards at the list end and sometimes exceed it (baseline `origin/main` passed it once). `store-payment-required` fails on unchanged `origin/main` too (same step, same timing), so this slice did not cause it.

#### Open item (for the plan session)
- A separate follow-up slice is needed: lengthen the `store-server-errors` scroll timeouts and look at `store-payment-required` on the emulator. No slice number yet; the plan session writes it.

#### Not yet verified
- [owner] iOS simulator store flows (browse, buy, restore, offline): no Mac was available.
- [phone] A successful book download and a cancel mid-download: no flow covers them.
- [phone] The S21 was not run.

## Follow-ups
- Live check 2026-12-11 (S21, Debug faf66cc6f): `store-restore`, `store-server-errors` and `store-age-chips` passed; `dino-redesign-store-settings` failed on the LockChip assertion (follow-up in Slice 556).
