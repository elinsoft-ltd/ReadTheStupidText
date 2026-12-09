### Slice 555 — Dino: the store's logic out of the page, tested without a device
**Product:** Dino

split-ok: Slices 555, 556 and 557 are the same kind of change on three different sets of files; each is useful alone, each is more than half a day, and one slice would hold three of the app's most edited files at once.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.Core/Store*.cs`, `tests/Dino/DinoReader.Tests/Store*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `StorePage.xaml.cs` (1457 lines) has no test file that names it and `StoreClient.cs` (1337 lines) has one, so the store's rules are checked only by device flows. The buying redesigns (Slice 358 "after five check rounds", Slice 384 under two strikes) were rules that gave different answers by state, found one device run at a time. Same pattern as the pure classes already in Core (`StoreRowRestore`, `BookSheetPlan`, `PictureSizeChoice`).

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` (data in, data out, no MAUI types, no user-facing text), with unit tests for every branch; the page or client keeps only the call. No behaviour changes.
- [ ] 1. Filter and age-band selection (`StorePage.xaml.cs`, about lines 826-947): the first one end to end, with the store flow passing unchanged.
- [ ] 2. The restore-purchases run (about 1187-1330): states and the message choice; `StoreRowRestore.LineFor` stays the one place that counts arrivals.
- [ ] 3. `StoreClient`: the listing load and its retry policy (129, 279, 1287; the parse is already pure, `StoreCatalog.Parse` in Core) and `WantedPacks` (842).
- [ ] 4. `StoreClient`: the download run and its retries (509-840) as a state machine that takes a fake fetch, with tests for offline, a stalled part, a wrong size and a retry that succeeds.
- [ ] 5. `StorePage`'s 14 `async void` handlers go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino store flows (browse, buy with the test store, restore, offline) on the Android emulator and the iOS simulator pass unchanged.
