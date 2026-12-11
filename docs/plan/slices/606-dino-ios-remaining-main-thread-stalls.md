### Slice 606 — Dino: the remaining iOS main-thread stalls after a subscription change, and the slow app start
**Product:** Dino

*Planned.*

*Plan-cleanup check 2026-12-11: keep open, ready to start. PR #1846 merged 2026-12-11T16:42:20Z (`gh pr view 1846`); `ShelfTileSync.cs`, `.maestro/dino/ios-subscription-flip.yaml`, `ReplanRowsAsync` and the `big-shelf` hook are on origin/main. No work item is built (no commit for items 1-6 on origin/main). Nothing moved out; no outside waits.*

**Starts after:** PR #1846 is merged (met 2026-12-11; it holds the stall meter, the named spans, the `big-shelf` hook and the flows this slice measures with).

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/StoryTile.cs`, `src/Dino/DinoReader.App/ShelfTileSync.cs` (new, comes with PR #1846), `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/Testing/**`, `src/Dino/DinoReader.Core/**`, `.maestro/dino/subscription.yaml`, `.maestro/dino/ios-subscription-flip.yaml` (new, comes with PR #1846), `.github/workflows/dinoreader-ios-sim.yml`, `tests/Dino/DinoReader.Tests/**`

**Why.** The fix for the iOS freeze after a subscription change (PR #1846, `docs/plan/slices/601-dino-ios-freeze-after-subscription-change.md`, not merged when this was written) cut the stalls of 500 ms or more on the iOS simulator from 17 to 4 on a 20-book test shelf (run 48694908836, Debug build on a CI simulator). Its target, every stall under 500 ms, is not met. The owner's iPhone froze for about 10 s and was killed on TestFlight 1.138.3. Whether it still does is known only from a TestFlight build on that phone.

**Measured, to fix** (each with its line from the run):
- a. 782 ms with the Store on top at a lapse (`since=lapse-store-on-top`, spans `ReplanRowsAsync:6x1, ApplyFilter:5x1, StoreRow.Apply:0x4`, `other=771`). The time is in the Store's own drawing, in no span.
- b. 1099 ms and 1166 ms after a return from the background (`since=cancel-stand-in-background-return-tab-switches`; spans `PackResumeWatcher.NotifyForeground:10x1, UiUsage.Resumed:4x1`, `other=1150`). In no span. On the S21 the same step is the largest too (397 to 474 ms).
- c. 633 ms when leaving the grown-ups corner. All 20 tiles are replaced (`shelf edit=Keep events=0 updated=20`, `StoryTile.UpdateInPlace:554x1`, rebuild 570 ms), about 28 ms per replaced tile.
- d. 702 ms when the child's shelf drops 8 lapsed books (`shelf edit=Edit events=8 updated=0`, `other=702`).
- e. App start: `since=setup` stalls of 755 to 890 ms on the S21 and 1404 to 3153 ms on the iOS simulator, before any subscription step.

**Decisions.**
- Every change is in shared app code and is measured on both platforms.
- Spans are Debug only, compiled out of Release.
- A single source swap of the list measured 886 ms on the S21 and is not the answer for d.

**Work** (smallest first):
- [ ] 1. Name what fills a, b and e. Add spans (Debug only) where the time is `other`: the Store page's layout and row drawing, the resume path, app start (first page build, shelf load, first layout). Run the simulator job and the S21 flow once and read them.
- [ ] 2. c: leaving or entering the grown-ups corner changes a tile without replacing it where only the corner-only parts differ (the tile notifies, or the corner-only parts are bound to the page's mode). Before and after numbers.
- [ ] 3. d: removing several books is one list change if the platform list allows it, measured on both platforms before it is kept.
- [ ] 4. Fix what item 1 names for a and b.
- [ ] 5. Fix what item 1 names for e, or move e to its own slice if it is not the same code.
- [ ] 6. `.maestro/dino/ios-subscription-flip.yaml` and `.maestro/dino/subscription.yaml` keep passing, and the simulator job's verdict step passes.

**Android and iOS.** Shared code, so each item has its Android number (S21) and its iOS number (simulator) in the slice.

**Verification.**
- `dinoreader-ios-sim.yml` with `.maestro/dino/ios-subscription-flip.yaml`: the verdict step passes (no stall of 500 ms or more after a flip, no rebuild of 500 ms or more), with the before numbers above beside the after numbers.
- S21 `run-flows.ps1 -App dino -Flow subscription`: PASS with every worst stall after a flip under 500 ms.
- App start: `since=setup` before and after on both.
- Not yet verified until the owner does it: a purchase and a cancel on the owner's iPhone with a TestFlight build.

**Out of scope.** Anything in RTST (maintenance mode).
