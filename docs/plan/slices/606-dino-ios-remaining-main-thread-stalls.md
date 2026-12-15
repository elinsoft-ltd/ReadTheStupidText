### Slice 606 — Dino: the remaining iOS main-thread stalls after a subscription change, and the slow app start
**Product:** Dino

*In progress (parts 1 and 2 merged, #1892 and #1944; left: a, b and item 3 on iOS; e moved out; see the resume note).*

*Plan-cleanup check 2026-12-15 (20:30): keep open, part 3 in progress. Draft PR #2064 (`feat/s606-3`, updated 2026-12-15T20:13Z, `gh pr view 2064`) touches `dinoreader-ios-sim.yml`, `ios-subscription-flip.yaml`, GalleryPage/StorePage, `MainThreadSpans.cs` and `IosFlipBaselineGuardTests.cs` (a baseline-relative verdict, as the 2b resume note proposed); its fast checks are green. The last 6 `dinoreader-ios-sim.yml` runs (newest 49630477466, 2026-12-15T19:42Z) all conclude failure (`gh run list`), so a, b, item 3 on iOS and item 6 are still open own work. `RangeRemoveIsSafe => false` still on origin/main (ShelfTileSync.cs:170). Item e = Slice 631, built (#1968, #1974). No outside waits.*

*Plan-cleanup check 2026-12-13 (14:48): keep open, unchanged. `git log origin/main --since 2026-12-13 11:00` on GalleryPage.xaml.cs, ShelfTileSync.cs, StorePage.xaml.cs and ios-subscription-flip.yaml prints nothing; no open PR for 606 (`gh pr list`); newest `dinoreader-ios-sim.yml` run is 49101136167 (success, other flow), so a, b, item 3 on iOS and item 6 stand as in the resume note. Slice 631 (item e) is built (PR #1968, #1974). No outside waits.*

*Plan-cleanup check 2026-12-13 (11:41): keep open, unchanged. Item e now owns Slice 631 (`docs/plan/slices/631-dino-slow-app-start-since-setup-stalls.md` on origin/main). No commit on origin/main since 2026-12-12 21:00 touches GalleryPage.xaml.cs, ShelfTileSync.cs or the flip flow (`git log`); no open PR for 606; the newest `dinoreader-ios-sim` runs (49101136167, 49075889951) are other flows (`ios-back-cover.yaml`), so the flip verdict is still last seen failing in run 48995373224. Left: a and b, item 3 on iOS, item 6. No outside waits.*

*Plan-cleanup check 2026-12-12 (21:24): keep open. Checked: PR #1892 and #1944 MERGED (`gh pr list`); commit 11a24068d (part 2b) is on origin/main (`git branch -r --contains`); run 48995373224 conclusion failure (`gh run view`), so the 2b resume note holds. Own work still open: a and b (iOS simulator verdict fails with stalls of 811, 1488 ms), item 3 on iOS (`events=4 updated=0`, first rebuild 802 ms, `RangeRemoveIsSafe` still false), item 6. Item e moved out to a proposed new slice (Dino app start, `since=setup`; no other slice on origin/main owns it). No outside waits. Owner TestFlight check stays in Not yet verified.*

**resume (part 2b, 2026-12-12, second device failure):** commit 11a24068d (one `ItemsSource` swap per filter, unchanged-set guards, Just arrived reset only on rows or language change, Debug `AfterLayout` spans) did NOT fix a or b: sim run 48995373224 (https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/48995373224, log `D:\ReadTheStupidText-worktrees\reviews\s606-2-run48995373224.log`) FAILED with 4 stalls of 500 ms or more: `since=setup` 1985 ms (`CreateWindow:168x1`, other=1817), `lapse-store-on-top` 811 ms (no spans, other=811; was 738), `cancel-stand-in-background-return-tab-switches` 1488 ms (`ApplyTabShape:0x1`, other=1488), `lapse-then-background-return` 831 ms (no spans). No `[Layout] after` line printed (the 50 ms threshold shows none ran past it, or the 1 ms timer fires after the stall: unknown). Item 3 on iOS: `shelf edit=Edit events=4 updated=0`, first rebuild 802 ms with `StoryList.EditItems:770x1`, later edits `events=1` to 2, rebuilds 5 to 130 ms; item 2 (c) holds on iOS (`Keep events=0`, `updated=0`). The CI Debug simulator is noisy (stalls of 1 s and more with no span of ours), so another device run of the same shape will not name the cause. Next session: decide with a Release build on a real iPhone or a simulator, or add timing around the platform layout through the UIKit `LayoutSubviews` of the page (iOS-only handler), or accept that a and b are the CI simulator's own cost and make the verdict threshold relative to a baseline flow without a flip; do not repeat the same sim run. Item e is its own slice (not yet written).

**resume (part 2, superseded):** the next session reads the saved log `C:/Users/ashka/.claude/projects/D--ReadTheStupidText/21c8a1b4-5c66-4870-bf97-d091c20c0605/scratch/run-48989165724-failed.log` (if it is gone, rerun the sim job `dinoreader-ios-sim.yml` with `.maestro/dino/ios-subscription-flip.yaml`), adds Debug spans around the layout pass that follows `ApplyTabShape` and `ApplyFilter` (post-apply layout/invalidate on the iOS page), then fixes a and b (item 4) by reducing the work the platform lays out (e.g. fewer rows or visible tiles built at once, defer the Store rows) and reruns the sim job until the verdict passes (item 6). Item 3 on iOS is still unmeasured (the `events=` count shows runs). Item e moves to its own slice (not yet numbered; the owner or planner assigns the number).

**resume (part 1, superseded):** the next session runs `dinoreader-ios-sim.yml` with `.maestro/dino/ios-subscription-flip.yaml` and the S21 `run-flows.ps1 -App dino -Flow subscription`, reads the new spans (`StorePage.Measure`/`Arrange`/`Build`, `GalleryPage.Build`, `OnSizeAllocated`, `CreateWindow`), then does items 4, 5 and 6 and decides `RangeRemoveIsSafe`. The S21 was not available in part 1 (pre-flight failed), so item 1's measurement and every before/after number are still open.

*Plan-cleanup check 2026-12-12: keep open. Part 1 is merged as PR #1892 (`gh pr view 1892`: MERGED 2026-12-11T21:08:21Z). On origin/main: spans `StorePage.Measure` (StorePage.xaml.cs:419), `StoryTile.CornerKey` and `NotifyCornerChanged` (item 2 code), `RangeRemoveIsSafe => false` (item 3 code, off). The 2026-12-11 line below saying "no work item is built" is replaced by this: code for items 1-3 is built, none measured. Still open, all own work: run the simulator job and the S21 flow and read the spans (item 1), measure items 2 and 3, then items 4, 5, 6. No outside waits; the owner's TestFlight check stays in Not yet verified.*

*(Superseded) Plan-cleanup check 2026-12-11: keep open, ready to start. PR #1846 merged 2026-12-11T16:42:20Z (`gh pr view 1846`); `ShelfTileSync.cs`, `.maestro/dino/ios-subscription-flip.yaml`, `ReplanRowsAsync` and the `big-shelf` hook are on origin/main. No work item is built (no commit for items 1-6 on origin/main). Nothing moved out; no outside waits.*

**Starts after:** Slice 601 (its PR #1846 merged 2026-12-11, so the condition is met; written as a slice number so `next-slice.mjs` parses it, feedback loop 2026-12-13-1212; it holds the stall meter, the named spans, the `big-shelf` hook and the flows this slice measures with).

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

**Built so far (code only, headless session; no simulator or S21 run, so no numbers).**
- Item 1 (spans, Debug only): `StorePage.Measure`, `StorePage.Arrange`, `StorePage.Build` (a), `GalleryPage.OnSizeAllocated` (first layout, b and e), `GalleryPage.Build` and `CreateWindow` (e, the first page's build is inside it). The existing spans already cover `GalleryItems.Build`, `ApplyTab*` and the resume subscribers. **Still to do:** run the simulator job and the S21 flow, read which span now holds a's 771 ms, b's 1150 ms and e's `since=setup`; that decides items 4 and 5. Code reading alone named no cause for a, b or e, so no fix was written for them.
- Item 2 (c, code done): `StoryTile.ShownKey` no longer holds `ShowMore` and `Mode.IsGrownUp`; they are in `StoryTile.CornerKey`. `ShelfTileSync` compares the two keys apart (`ShelfTileKeys.Compare`): corner-only difference calls `StoryTile.NotifyCornerChanged()` on the tile on show (no collection event, `updated` stays 0), any other difference replaces as before. **Still to do:** before and after `shelf edit=... updated=` and rebuild ms on both platforms.
- Item 3 (d, code done, unmeasured): `ShelfTileEdit.RemoveRuns` joins neighbouring removes; `ShelfItems.RemoveRange` raises one Remove event per run, used on iOS and Android only (`ShelfTileSync.RangeRemoveIsSafe`; Windows keeps single removes). `shelf edit=... events=` now counts runs. Review of #1: range remove implemented, off by default (`RangeRemoveIsSafe` returns false, single removes ship) until a device run on the iOS simulator and the S21 shows it faster and safe. **Still to do:** measure on both platforms, then flip it on; if a run is no faster than the single removes, or a platform list mishandles a range Remove, set `RangeRemoveIsSafe` to false (the single-remove path is unchanged).
- Tests: `ShelfTileChangeTests` (Compare, CornerKey source guard, RemoveRuns), the existing `StoryTileShownKeyGuardTests` still pass. Items 4, 5, 6 are not started: they need item 1's numbers.

**Measured in part 2 (2026-12-12, branch feat/s606-2).**
- S21 `run-flows.ps1 -App dino -Flow subscription -Install`: PASS twice (408 s, 426 s). Worst stall after each flip step, run 2 (spans in): lapse-store-on-top 31 ms, books-tab-after-lapse 143, tab-switches-while-locked 65, purchase-store-on-top 42, books-tab-after-purchase 13, cancel-stand-in-background-return-tab-switches 156, lapse-then-background-return 133. All under 500 ms; a and b are not reproduced on the S21 (the 797 ms and 397 to 474 ms of part 1's S21 line are gone or below the 250 ms meter). Only stalls of 250 ms or more in the run: `since=setup` 802/844 ms (`CreateWindow:150x1 other=652`, `other=691`), 544/562 ms (no span), 397/392 ms (`GalleryPage.Build:96x1/56x1`, `other` 301/336), and one 285 ms with `StorePage.Measure:328x1` (the Store page's own measure, nested spans already taken off: unspanned views of the page, one call).
- Item 2 (c) on the S21: `shelf edit=Keep events=0 updated=9 ... rebuild ms=41/42` for the corner changes (the part 1 line on the simulator was `updated=20`, rebuild 570 ms). The 16-tile shelf has 9 tiles that differ in a state part, not 20 replaced. iOS simulator number: not measured (below).
- Item 3 (d) on the S21: the 8-book remove is `shelf edit=Edit events=9 updated=0 ... rebuild ms=3` as single removes; nothing to gain from a range remove there (3 ms), so `RangeRemoveIsSafe` stays false on Android. The iOS number is open, so item 3's decision for iOS is still open: `RangeRemoveIsSafe` ships false until an iOS run measures it, not a settled "stays false".
- Item e: the stall meter starts at the end of `CreateMauiApp`, so `since=setup` holds `CreateWindow` (144 to 153 ms, the first page's build inside it) plus the platform's own window, handler and first-layout work (`other` 650 to 690 ms on the S21, 2373 to 2637 ms on the simulator in runs 48975203048 and 48984648876). A `DinoApp.Ctor` span was tried and removed: it did not show in the window (the app object is built before the meter's first tick). Our code in it is 144 to 153 ms of 802 to 844 ms on the S21; the rest is no code of ours that a span names, so e is not fixed here (see "Moved out").
- iOS simulator: `dinoreader-ios-sim.yml` with `ios-subscription-flip.yaml` ran twice on this branch (runs 48984648876, 48986423045) and FAILED both times at its first assertion `id: FirstRunLanguage is visible` (60 s) with the first-run page on screen (`[Layout] slow page=FirstRunPage` lines). So no flip step ran and a, b, c and d have no iOS numbers from this slice. The same wait is in `ios-first-books-picker.yaml` (not run). Both iOS flows now wait for the visible text `Continue` (the first-run button, which iOS exposes as text like `Open in`). The only iOS startup numbers from those two runs: `since=setup` 1878 to 2517 ms with `CreateWindow` 123 to 144 ms; later 350, 279, 406 ms with no span.
- iOS simulator, run 48989165724 (https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/48989165724, commit 030b935a4): the flow now reaches the flip steps with the `Continue` wait. The verdict step FAILED. Stalls of 500 ms or more: 2 (4 in part 1). Worst: 772 ms (b: `since=cancel-stand-in-background-return-tab-switches spans=ApplyTabShape:1x1,ApplyChromeAndTab:0x1,ApplyShapeOnce:0x1 other=771`) and 738 ms (a: `since=lapse-store-on-top spans=ApplyFilter:5x1,StoreRow.Apply:0x4 other=733`). Rebuilds 123, 43, 109, 58, 23, 161 ms, none over 500 (c is fixed on iOS; it was 570 ms). Start: `since=setup` 1467 ms with `CreateWindow:103x1`, and 963 ms with `GalleryPage.Build:56x1,ApplyChromeAndTab:74x1`. No `StorePage.Measure`, `StorePage.Arrange`, `StorePage.Build` or `OnSizeAllocated` span appeared in the verdict step's log. So the time for a and b is spent after our spans return (platform layout of the applied tab or filter), not in our code. Item 3 on iOS stays unmeasured.

**Moved out.** e (app start) is platform window and first-layout time no span of ours reaches: if it is to be fixed it needs its own slice with finer spans (handler creation of the first page, the Android activity, the iOS scene connect) and a Release-build measure, since a Debug build on a CI simulator inflates it; not written here.

**Android and iOS.** Shared code, so each item has its Android number (S21) and its iOS number (simulator) in the slice.

**Verification.**
- `dinoreader-ios-sim.yml` with `.maestro/dino/ios-subscription-flip.yaml`: the verdict step passes (no stall of 500 ms or more after a flip, no rebuild of 500 ms or more), with the before numbers above beside the after numbers.
- S21 `run-flows.ps1 -App dino -Flow subscription`: PASS with every worst stall after a flip under 500 ms.
- App start: `since=setup` before and after on both.
- Not yet verified until the owner does it: a purchase and a cancel on the owner's iPhone with a TestFlight build.

**Out of scope.** Anything in RTST (maintenance mode).

#### From review

- review read: `reviews/606-high.md` findings 5/5 "ShelfTileSync.cs:26 (and :140, :169), important" - outcome: 4 fixed, 1 skipped (#5, below).
- review read: `reviews/606-medium.md` findings 3/3 "Hand-written Equals/GetHashCode compare only 7 members" - outcome: 3 nits, all skipped (below).
- Skipped #5 (`reviews/606-high.md`): "On CornerOnly the kept tile is only notified for ShowMore." - no other reader of Mode.* off the tile exists today (TileOverlay's root binding is overridden at its one use site, GalleryPage.xaml:79).
- Skipped #1 (`reviews/606-medium.md`): "src/Dino/DinoReader.App/ShelfTileSync.cs:170, nit. Range-remove ships off (RangeRemoveIsSafe => false); comment line" - intended: it ships off until a device run (item 3 stays unticked, in Not yet verified).
- Skipped #2 (`reviews/606-medium.md`): "src/Dino/DinoReader.App/StoryTile.cs:95-99, nit. Hand-written Equals/GetHashCode compare only 7 members; a later" - speculation about a future change; the members are the record's own seven.
- Skipped #3 (`reviews/606-medium.md`): "tests/Dino/DinoReader.Tests/ShelfTileChangeTests.cs:39-41, nit. Tests slice StoryTile.cs source text with IndexOf/Substring instead" - the repo's source-guard tests already work this way (StoryTileShownKeyGuardTests); MAUI types cannot be built in the test project.

## Review

Findings files (in `D:\ReadTheStupidText-worktrees\reviews\`):
- `reviews/606-high.md`: 5 findings, 4 fixed, 1 skipped (#5).
- `reviews/606-medium.md`: 3 findings, all nits, all skipped.
- `reviews/606-suite.md` (suite run): all green. Shared.Tests 1887 passed; DinoReader.Tests 6430 passed, 44 skipped; Windows Release MSIX built (`Build-TestPackage.ps1 -App dino`).

#### Not yet verified

- [chrome] iOS simulator verdict: still FAILING in run 48989165724 (2 stalls of 500 ms or more: a 738 ms, b 772 ms); needs the fix of item 4 and a rerun of `dinoreader-ios-sim.yml` with `.maestro/dino/ios-subscription-flip.yaml` until the verdict step passes.
- [chrome] Item 3 on iOS (range remove, `events=` count): not measured.
- [owner] A purchase and a cancel on the owner's iPhone with a TestFlight build.
