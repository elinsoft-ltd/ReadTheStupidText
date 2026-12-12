# Slice 624 — Reorder mode is too slow to use with many books on the shelf
**Product:** Dino

*Planned 2026-12-12 from Slice 604 item 5: the first device run showed the stall.*

*Claimed 2026-12-12 (night run, branch `feat/s624`); items 1-5 below are being built.*

**Touches:** `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/StoryCover.xaml(.cs)` (cover picture reload), `tools/phone/checks/reorder-frames.ps1`, `src/Dino/DinoReader.App/Testing/` (book count for the check), tests in `tests/Dino/DinoReader.Tests/`

**Why.** Owner, 2026-12-10, on their Pixel (Android 17): "when I enable it the app goes into crazy mode as if it cannot produce the graphics and halts no wiggling happen. I cannot move the books around either." Owner, 2026-12-12: "I noticed that I have a problem only when I have more than 12 books in the shelf. do you ever test having many books on the shelf and then reordering them?" No test had ever used more than 12 books (the `full-shelf` hook stops at 12, every earlier run used 3).

**What the run showed (S21, debug build from origin/main c90abfb6a, 2026-12-12, `big-shelf` hook).**

| books on shelf | janky % | p50 / p90 / p99 frame | frames in 10 s | drag moved a book |
|---|---|---|---|---|
| 14 | 94 | 200 / 250 / 500 ms | 86 | once of two tries |
| 18 | 89 | 200 / 400 / 600 ms | 80 | no |
| 26 | 92 | 400 / 650 / 1150 ms | 48 | no |

- The app's own lines: `[Reorder] open books=N tiles=0 width=-1`, then `tiles built late` 0.15–0.5 s later; first-3-seconds meter dropped 156/186, 170/205, 175/188 frames (`slow=True`).
- Main-thread stalls of 1.1–1.3 s at open, and 0.4 s (14), 0.6 s (18), 1.0 s (26) inside the 10 s; the stalled spans are `AspectRatioView.Arrange/Measure` and `OnPictureChanged`. gfxinfo "Slow bitmap uploads" on 80 of 86 frames (14 books). Choreographer "Skipped 30-69 frames" on every run; `Davey!` over 1 s at 26. No ANR, exception or GC storm. Tiles do wiggle, slowly: a very low frame rate, not a hang.
- Caveat: a debug (JIT) build, so the numbers are inflated; the earlier release-build S21 run with 3 books was 1–1.4% janky. No 3-book debug control was run, so how much is tile count and how much is the build is not yet separated.
- Logs and screenshots: `D:\ReadTheStupidText-worktrees\reviews\s604-device-probe\run2\`.

**Likely causes (code reading, Slice 604 2026-12-12; confirm in item 1).**
- Every tile runs its own endless 16 ms rotation of a clipped, shadowed cover with an AspectFill image plus a lift-shadow border (`ShelfReorderTiles.cs` ~270, ~316): cost grows with the book count, and each frame re-uploads cover bitmaps.
- Tiles are built late (the scroll had no width yet) and then every cover's picture is reloaded (`ReloadPicturesIfResized`, `StoryCover.ReloadPicture`), so every cover decodes twice on the main thread.
- With 13 or more books (3 columns) the reorder surface is taller than the screen and scrolls; on Android a vertical move before the drag starts can be taken by the scroll and end the drag as cancelled (`ShelfReorderTiles.cs` ~407, ~427).

**Decisions.**
- Decided by this plan: the target is reorder mode as smooth with 26 books as it is with 3: under 10% janky frames on the S21 release build, and a drag moves a book in the top and the bottom part of a scrolling shelf.
- Decided by this plan: the fix is chosen from what item 1 measures, not from the guesses above.
- Android and iOS get the same fix (same shared code).
- Owner, 2026-12-12: "do we need to wiggle all books all the time? I mean only 12 max can be in the screen on my phone so wiggling anything that is not being shown is also useless". So only the books on screen wiggle (plus the row just above and below, so a book scrolling in is already moving); a book off screen stays still and starts wiggling when it scrolls in. This is built whatever item 1 shows; item 1 still decides the rest of the fix, because at 14 books only 2 are off screen and the run was already 94% janky.

**Work.**
- [ ] 1. Measure before fixing: 3-book debug control, and a release (AOT) build at 14 and 26 books on the S21; one run with the wiggle off; split frame time between main thread (layout, picture decode) and render thread (bitmap uploads). Record the numbers here.
- [x] 2. Only books on screen (plus one row above and below) wiggle; others start when scrolled into view and stop when scrolled out (owner decision 2026-12-12). Then fix what else item 1 shows (for example: covers decoded once at tile size, no second reload, a cheaper wiggle per tile). *Built 2026-12-12, no device run yet:* `ReorderWiggleWindow` (Core, pure, `ReorderWiggleWindowTests`) decides the window; `ShelfReorderView.ApplyWiggleWindow` starts and stops each tile's wiggle on scroll, size change, relayout, order change and drop (Debug log `[Reorder] wiggle window slots a-b started= stopped=`); the wiggle steps every 33 ms instead of 16 ms. Code reading found no second cover decode in the normal path (the tiles are built at the real width and `ReloadPicturesIfResized` only fires on a 16 dp width change, a rotation), so none was removed; item 1's numbers on the S21 decide whether decoding still costs.
- [ ] 3. Drag on a scrolling shelf: a book can be dragged from the top and from the bottom part of a 26-book shelf on Android and iOS; the scroll does not steal the drag. *Built 2026-12-12, not shown on a device:* on Android the cover now asks the scroll view not to intercept on every move of the drag, not only on the touch-down; the iOS pan already makes the scroll's pan wait for it and switches the scroll off at the drag start (no change). A real touch drag on the 26-book shelf from the top and the bottom part is owed to the device stage.
- [ ] 4. `reorder-frames` check uses 26 books (`big-shelf tiles=24`) and asserts the app's `[Reorder] frames` line; run it on the S21 release build (FAIL over 10% janky or when the order does not hold), and the iOS simulator equivalent.
*Item 4 state 2026-12-12 (build step):* `tools/phone/checks/reorder-frames.ps1` now sets up `test-store`, `fake-purchases`, `fake-subscription` and `big-shelf tiles=24`, requires a complete `[Reorder] frames` line, and FAILs over 10% janky by gfxinfo or by the app's meter, or when moving the last book to the front does not hold the order; parsed under pwsh and 5.1, not run. Not ticked: the S21 release-build run is owed, and no iOS simulator harness for the reorder mode exists in `tools/` (only the Maestro simulator flows), so its equivalent is owed too. Item 1's numbers come from the device run.
- [ ] 5. Reply to the owner with the build to try on the Pixel; the usage events from Slice 604 (`reorder_entered` 13_25/26_plus, `reorder_slow`) show whether it holds on their phone.

**resume:** (night 2026-12-12-0031, two device runs failed) Built and reviewed (both passes): the wiggle window (`Core/ReorderWiggleWindow.cs`, `ShelfReorderView.ApplyWiggleWindow`), 33 ms wiggle step, Android `HoldScroll` on every move, the 26-book `reorder-frames` check. Built after review 2, NOT yet reviewed: the measuring tooling (`reorder-perf [wiggle|shadow|clip=on|off]` Debug hook in `Testing/DinoTestCommands.ReorderPerf.cs`, `Core/ReorderPerfSwitches.cs`, `StoryCover.DropEffectsForMeasuring`, `run-checks.ps1` `-BigShelfTiles -MinBooks -CleanShelf -PerfArgs`). Device runs on the S21 (logs `D:\ReadTheStupidText-worktrees\reviews\s624-dev\A-G.log`; the "AOT" variant is Debug config + ReadyToRun, the only build with the hooks; real book counts are 28, 16 and 8, because the hook adds tiles on top of the base books):
- Debug JIT, 26 books, wiggle window on: 96.3% janky (gfxinfo), app meter 90.7% dropped; drag order held.
- AOT: 28 books 91% (gfxinfo 41/45), wiggle off 100%, wiggle+shadow off 100%, wiggle+clip off 96.7%, all three off 100% (app meter 86-91%), 16 books 98.7%, 8 books 97% (app meter 72.5%). So wiggle, shadow and clip are not the cost; the app meter and gfxinfo stay at 86-100% even at 8 books.
- Main-thread stall at open falls with book count: 1075 ms (28), 392 ms (16), 235 ms (8); with the switches off it is still 850 ms with no named span, which points at the one-shot late tile build (`tiles=0` at open, then all tiles at width=360) and the cover picture loads, not at the per-frame wiggle. Not proven.
- The earlier release-build S21 run with 3 books was 1-1.4% janky, so the Debug+R2R build may carry a fixed overhead of its own; the 3-book control on the same build is still missing (the hook adds tiles, so an 8-book shelf is the smallest so far).
Next: (1) review the tooling (high then medium); (2) get a true 3-book control on the same build (skip `big-shelf`) and a real release build number (the owner's Pixel and Slice 604 `reorder_slow` events are the release source); (3) split the first 3 s of the app meter into tile build vs steady frames (the meter includes the build, gfxinfo is reset after open) and judge the 10% on steady frames; (4) if steady frames are fine, fix the late build (build tiles once at real width, decode covers once at tile size, off the main thread or spread over frames) and keep the check's failing rule on the open; (5) item 3 needs a scripted touch drag flow (none exists; `uiautomator dump` fails while the mode animates, so tile positions must come from an app hook).

#### From review
- Item 3 is unticked (`reviews/624-high.md` #1): the Android `HoldScroll` on every move is probably a no-op next to the one on Down; it stays as a defensive re-assert until a device touch drag on the 26-book shelf, from the top and the bottom part, passes.
- Skipped #2 (`reviews/624-high.md`): "A touch that starts on a cover never scrolls the shelf, by design (the class comment says so, and `HoldScroll` runs on Down)." - pre-existing design from Slice 382; how a finger scrolls a long shelf in reorder mode (release the hold on a vertical-dominant move, a scroll strip, or hold-to-drag) is an owner-visible interaction decision, recorded as a finding for a follow-up slice.
- Skipped #5 (`reviews/624-high.md`): "Slice item 4 asks for the check on the S21 release (AOT) build." - the `big-shelf`, `fake-*` and `test-store` hooks are `#if DEBUG` only, so the 10% janky limit check runs on the Debug build as a smoke test; the release-build measurement is the separate item 1 device run.
- Skipped #6 (`reviews/624-high.md`): "The check requires the app's own `[Reorder] frames ... complete=True` line and fails when it is missing, before it tests the gfxinfo jank." - ordering of the two meters is style; the failure message already carries the gfxinfo figure.
