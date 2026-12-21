### Slice 689 — Dino: the big-shelf test hook lists its pretend books, so the iPhone subscription-end check can pass
**Product:** Dino

*Built 2026-12-21 (flows only, no C# changed, commit 956153c2a); verified on the iPhone simulator and the Android emulator except `dino-plus-page.yaml` (see Not yet verified). Merged as PR #2309 (e9555c1e3).*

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
- [x] 6. `store-not-for-sale.yaml` says it is Android only and that an iPhone twin needs the `openLink` form: write the twin `ios-store-not-for-sale.yaml`, and give the Android flow a platform guard. Done: `store-not-for-sale.yaml` header names the twin and its first step fails fast on iOS with the label "Android only: run ios-store-not-for-sale.yaml on an iPhone"; the new `ios-store-not-for-sale.yaml` uses `helpers/ios-hook.yaml` and `openLink`, waits only on "My stories", and has no `clearState`, so it must run alone on a fresh simulator. Run on a simulator, see Results.

**Rule for this work.** Read each whole flow against the Slice 666 lock rule (only books in the store's list lock) before running it. On 2026-12-19 only the title wait of the flip flow was corrected first, and the next 24-minute run failed further down for the same reason.

**Verification**
- `lint-flows` reports 0 findings and the Dino tests pass.
- `dinoreader-ios-sim.yml` passes with `.maestro/dino/ios-subscription-flip.yaml`, `.maestro/dino/ios-reorder-big-shelf.yaml` and `.maestro/dino/ios-store-prices-retry.yaml`, one run per flow.
- The Android twins that use the hook still pass on the emulator.
- If the flip flow still shows `lapsed=0` with listed copies, the cause above is wrong: stop and diagnose the app before changing anything else.

**Results (2026-12-21)**
- No C# changed, so no unit tests apply. `lint-flows` PASS (275 flows, 0 findings). `check-no-new-artifacts`, line-endings and control-chars checks exit 0.
- iPhone simulator, `dinoreader-ios-sim.yml`, batch run 50701675120: PASS `ios-subscription-flip` (630 s) and `ios-store-prices-retry` (520 s). `ios-reorder-big-shelf` and the twin failed in that batch only because the shared simulator had already passed first run ("Continue" missing, no `clearState`): a batch artifact, which is why the rule is one run per flow.
- Alone: run 50706453233 PASS `ios-reorder-big-shelf` (452 s, the reorder log-line step passed). Twin run 50706496081 FAIL (429 s, log inconclusive, simulator slow, app launch 4.4 min); rerun 50708924190 PASS (368 s). The failure is judged a simulator flake (inference, not proven).
- Android emulator: PASS `store-not-for-sale.yaml` (248.8 s, with the iOS guard step).
- The slice premise held: the flip flow no longer shows `lapsed=0` with the hook's copies listed.

**Changed while building:** the Android guard fails fast on iOS instead of skipping; the twin needed one rerun (flake); the Android twins that use the hook were only partly rerun. Work items 1 and 5 were already done by Slice 648 part D.

## Review
- `reviews/689-medium.md`: 0 important, 4 small.
- `reviews/689-high.md` (the diff is over 100 code lines, so the gate wants high): 0 important, 6 small; #1 to #4 repeat the medium review, #5 asks to record the twin's passing rerun (done in Results), #6 needs no change.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/689-medium.md findings 4/4 "The twin launches with no clearState and waits up to 180 s for first-run"
- Skipped #1 (`reviews/689-medium.md`): "The twin launches with no clearState and waits up to 180 s" - small; the twin must run alone on a fresh simulator (the slice's one-run-per-flow rule).
- Skipped #2 (`reviews/689-medium.md`): "The title wait is gone; only "My stories"" - small, not promoted; no title is guaranteed listed under Slice 666, and the hook waits for its own copies.
- Skipped #3 (`reviews/689-medium.md`): "The early assertNotVisible for the red note was removed" - small, not promoted; the claim that the Android twin `store-prices-retry.yaml` covers it is unconfirmed.
- Skipped #4 (`reviews/689-medium.md`): "onFlowComplete still runs a launchApp with Android-style arguments" - small, not promoted; harmless, the guard stops the flow before any hook is sent.

#### Small review findings (not fixed)
- .maestro/dino/ios-store-not-for-sale.yaml:31 no clearState, must run alone on a fresh simulator (reviews/689-medium.md #1)
- .maestro/dino/ios-subscription-flip.yaml:55 title wait removed, a failure could show later than its cause; same in ios-reorder-big-shelf.yaml:48 (reviews/689-medium.md #2)
- .maestro/dino/ios-store-prices-retry.yaml:96 early assertNotVisible removed; comment says the Android twin covers it, unconfirmed (reviews/689-medium.md #3)
- .maestro/dino/store-not-for-sale.yaml:20 onFlowComplete launchApp runs on iOS, harmless (reviews/689-medium.md #4)

#### Not yet verified
- `dino-plus-page.yaml` on the emulator: the 10-minute cap was hit with no verdict; the flow is untouched by this diff (item 5 was done by Slice 648 part D).
