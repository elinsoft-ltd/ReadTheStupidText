### Slice 689 — Dino: the big-shelf test hook lists its pretend books, so the iPhone subscription-end check can pass
**Product:** Dino

*In progress (claimed).*

**Touches:** `src/Dino/DinoReader.App/Testing/DinoTestCommands.BigShelf.cs`, `.maestro/dino/ios-subscription-flip.yaml`, `.maestro/dino/ios-reorder-big-shelf.yaml`, `.maestro/dino/ios-store-prices-retry.yaml`, `.maestro/dino/dino-plus-page.yaml`, `.maestro/dino/store-not-for-sale.yaml`, `.maestro/dino/ios-store-not-for-sale.yaml` (new), `tools/phone/checks/reorder-frames.ps1`

**Source.** Found while building Slice 647 (2026-12-19). Simulator run 50496997473 on commit 4371d60eb failed at "scroll until LapsedSubscribe" after 474 s with no crash; its trace says `total=20 lapsed=0`.

**Why.** A check of what a reader sees when the subscription ends cannot pass on iPhone, so it protects nothing. The app's rule itself is not known to be wrong: the Android `subscription` flow passed on the emulator the same day.

**Likely cause (read from code, not yet shown by a run).** Since Slice 666 (commit 358c5aa38) `BookSales.ShelfAccessOf` never locks a book with no store listing, and once the live listing is read `StoreClient.ListedItem` returns only listed books. `DinoTestCommands.BigShelf.cs` adds its 16 copies without listing them, so none locks and `ShelfPurchaseRefresh.Decide` keeps the shelf as it was.

**Decisions (decided by the building session, not the owner).**
- Only the Debug test hook and the flows change. The rule that an unlisted book is never locked stays.
- The copies are kept in a dictionary and `sales.Listing` looks there first, then asks the listing function that was there before.

**Work**
- [x] 1. `DinoTestCommands.BigShelf.cs`: the copies count as listed, through the `Listing` setter, in Debug builds only. Done by Slice 648 part D (`subscription-big-shelf` passed on Android on 6b59e8b31 and on the iPhone simulator, run 50556606596; docs/plan/slices/648-dino-store-redesign.md).
- [x] 2. `ios-subscription-flip.yaml`: the comment at line 31 contradicts lines 54-55; correct it, and make the wait at line 57 not depend on three hand-typed titles. Done: comment corrected; the title wait removed ("My stories" and the hook's own `TestBooks.PendingAsync` suffice). The cause stated above held (the hook now lists its copies; no contradiction found in the app).
- [x] 3. `ios-reorder-big-shelf.yaml` line 49 waits for "Good Enough", which the live listing may lock or hide in the same way: check it and fix it if so. Check `reorder-frames.ps1`, which uses the same hook. Done: the title wait removed. `reorder-frames.ps1` (and `_reorder.ps1`) wait for no title and count books through the `shelf-reorder-move` hook, so no change.
- [x] 4. `ios-store-prices-retry.yaml`: line 96 repeats line 101's check, and the name at line 20 says prices recover "by themselves" while the flow proves recovery only after one tap on Try again. Remove the repeat and correct the name. Done.
- [x] 5. `dino-plus-page.yaml` line 70 also waits for "Good Enough" (it passed on the emulator on 2026-12-19): make the wait independent of whether the live listing sells that book. Done by Slice 648 part D (the flow no longer mentions "Good Enough"; it passed on both platforms on de5130a9f; docs/plan/slices/648-dino-store-redesign.md).
- [x] 6. `store-not-for-sale.yaml` says it is Android only and that an iPhone twin needs the `openLink` form: write the twin `ios-store-not-for-sale.yaml`, and give the Android flow a platform guard. Done (the guard is a first step that fails on iOS naming the twin; the twin is not yet run on a simulator, see Verification).

**Rule for this work.** Read each whole flow against the Slice 666 lock rule (only books in the store's list lock) before running it. On 2026-12-19 only the title wait of the flip flow was corrected first, and the next 24-minute run failed further down for the same reason.

**Verification**
- `lint-flows` reports 0 findings and the Dino tests pass.
- `dinoreader-ios-sim.yml` passes with `.maestro/dino/ios-subscription-flip.yaml`, `.maestro/dino/ios-reorder-big-shelf.yaml` and `.maestro/dino/ios-store-prices-retry.yaml`, one run per flow.
- The Android twins that use the hook still pass on the emulator.
- If the flip flow still shows `lapsed=0` with listed copies, the cause above is wrong: stop and diagnose the app before changing anything else.
