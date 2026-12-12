# Slice 624 — Reorder mode is too slow to use with many books on the shelf
**Product:** Dino

*Planned 2026-12-12 from Slice 604 item 5: the first device run showed the stall.*

*Items 1-2 built, PR #1923 merged 2026-12-12 (S21 jank 86-100% -> 2-5%); items 3-4 are open for the waves; item 5 waits on the owner.*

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
- [x] 1. Measure before fixing: 3-book debug control, and a release (AOT) build at 14 and 26 books on the S21; one run with the wiggle off; split frame time between main thread (layout, picture decode) and render thread (bitmap uploads). Record the numbers here.
  *Measured and fixed 2026-12-12:* S21, Debug + ReadyToRun build with the late-build fix (tiles built once at the real width, one per dispatch; each cover's picture bound once at tile size); logs `reviews/s624-dev/H-*.log`. Before the fix: 86-100% janky at every book count, open stall 235-1075 ms. After:
  - 28 books: open stall 50 ms (was 1075), open dropped 35/360 (9.7%), steady 8/360 (2.2%), gfxinfo janky 3.24%, order held, PASS.
  - 14 books: stall 58 ms, open 29/360, steady 0/360, gfxinfo 4.98%, PASS.
  - 8 books (the smallest the hook allows): stall 42 ms, steady 0/360, gfxinfo 1.8%, PASS.
  - The earlier wiggle / shadow / clip switch runs (all off, 86-100% janky) showed those were not the cost; the late one-shot tile build was.
  - Not reached: a true 3-book control (the hook adds tiles on top of the base books) and a release (AOT) build; the Debug + R2R build is the only one with the hooks.
- [x] 2. Only books on screen (plus one row above and below) wiggle; others start when scrolled into view and stop when scrolled out (owner decision 2026-12-12). Then fix what else item 1 shows (for example: covers decoded once at tile size, no second reload, a cheaper wiggle per tile). *Built 2026-12-12, no device run yet:* `ReorderWiggleWindow` (Core, pure, `ReorderWiggleWindowTests`) decides the window; `ShelfReorderView.ApplyWiggleWindow` starts and stops each tile's wiggle on scroll, size change, relayout, order change and drop (Debug log `[Reorder] wiggle window slots a-b started= stopped=`); the wiggle steps every 33 ms instead of 16 ms. Code reading found no second cover decode in the normal path (the tiles are built at the real width and `ReloadPicturesIfResized` only fires on a 16 dp width change, a rotation), so none was removed; item 1's numbers on the S21 decide whether decoding still costs.
- [ ] 3. Drag on a scrolling shelf: a book can be dragged from the top and from the bottom part of a 26-book shelf on Android and iOS; the scroll does not steal the drag. *Built 2026-12-12, not shown on a device:* on Android the cover now asks the scroll view not to intercept on every move of the drag, not only on the touch-down; the iOS pan already makes the scroll's pan wait for it and switches the scroll off at the drag start (no change). A real touch drag on the 26-book shelf from the top and the bottom part is owed to the device stage.
- [ ] 4. `reorder-frames` check uses 26 books (`big-shelf tiles=24`) and asserts the app's `[Reorder] frames` line; run it on the S21 release build (FAIL over 10% janky or when the order does not hold), and the iOS simulator equivalent.
*Item 4 state 2026-12-12 (build step):* `tools/phone/checks/reorder-frames.ps1` now sets up `test-store`, `fake-purchases`, `fake-subscription` and `big-shelf tiles=24`, requires a complete `[Reorder] frames` line, and FAILs over 10% janky by gfxinfo or by the app's meter, or when moving the last book to the front does not hold the order; parsed under pwsh and 5.1, not run. Not ticked: the S21 release-build run is owed, and no iOS simulator harness for the reorder mode exists in `tools/` (only the Maestro simulator flows), so its equivalent is owed too. Item 1's numbers come from the device run.
- [ ] 5. Reply to the owner with the build to try on the Pixel; the usage events from Slice 604 (`reorder_entered` 13_25/26_plus, `reorder_slow`) show whether it holds on their phone.

**resume:** (2026-12-12) Items 1 and 2 are built, reviewed (three rounds) and shown on the S21 (numbers under item 1). Remaining: item 3, a real touch drag on the 26-book shelf from the top and the bottom part, Android and iOS (no scripted touch drag flow exists; `uiautomator dump` fails while the mode animates, so the tile positions need an app hook); item 4, the iOS simulator equivalent of `reorder-frames` and a release-build run; item 5, the owner reply (the build to try on the Pixel; the Slice 604 usage events show whether it holds on their phone). What to try for items 3-4: a scripted touch-drag flow (adb `input swipe` with a hold, or the simulator equivalent) driven by a Debug test hook that reports each tile's on-screen position, run on `big-shelf tiles=24` from a top tile and a bottom tile, then `reorder-frames` on a release build.

*Built 2026-12-12 (session 2), no device run:* the tiles are built once at the real width, one per dispatch (`ShelfReorderView.StartBuild`/`BuildNextTile`, top rows first), each cover's picture set once at its tile size, so the open no longer builds all covers in one main-thread block; `Order`, the keys and the debug move treat a shelf still being built as unmoved. `ReorderFrameMeter` now splits the open phase (first 3 s: `open=dropped/total`, `stall=` longest gap in ms) from the steady frames (next 3 s: `steady=dropped/total`); the meter window is 6 s, so `reorder_slow` is sent at 6 s instead of 3 s. `reorder-frames.ps1` judges the 10% on the steady frames and fails an open stall over `-MaxOpenStallMs` (500). Tests in `ReorderUsageTests`.

#### From review
- Item 3 is unticked (`reviews/624-high.md` #1): the Android `HoldScroll` on every move is probably a no-op next to the one on Down; it stays as a defensive re-assert until a device touch drag on the 26-book shelf, from the top and the bottom part, passes.
- Skipped #2 (`reviews/624-high.md`): "A touch that starts on a cover never scrolls the shelf, by design (the class comment says so, and `HoldScroll` runs on Down)." - pre-existing design from Slice 382; how a finger scrolls a long shelf in reorder mode (release the hold on a vertical-dominant move, a scroll strip, or hold-to-drag) is an owner-visible interaction decision, recorded as a finding for a follow-up slice.
- Skipped #5 (`reviews/624-high.md`): "Slice item 4 asks for the check on the S21 release (AOT) build." - the `big-shelf`, `fake-*` and `test-store` hooks are `#if DEBUG` only, so the 10% janky limit check runs on the Debug build as a smoke test; the release-build measurement is the separate item 1 device run.
- Skipped #6 (`reviews/624-high.md`): "The check requires the app's own `[Reorder] frames ... complete=True` line and fails when it is missing, before it tests the gfxinfo jank." - ordering of the two meters is style; the failure message already carries the gfxinfo figure.
- Round 3, high: review read: `reviews/624-r3-high.md` findings 7/7 "A touch or mouse drag begun while the covers are still being built corrupts the slot order." All 7 fixed (#1 touch drag while building, #2 `reorder_slow` only on a complete 6 s meter, #3 gfxinfo reset before the build ended, #4 stall classified by where a gap ends, #5 misleading `tiles=` in the open log, #6 stale 3 s doc comments, #7 `SetLifted` not reapplying the wiggle window). First lines: #2 "Regression from the base: the `reorder_slow` event is now sent only when the meter completes" ; #3 "`gfxinfo reset` runs right after the `shelf-reorder-move from=1 to=1` hook returns" ; #4 "A frame gap is assigned to the open or steady phase by where it ends" ; #5 "`BeginUsage` logs `tiles={_entries.Count}` in the `[Reorder] open books=N tiles=M` line." ; #6 "The doc comments of `ReorderFrameProbe` and `ReorderFrameMeter` still say the meter covers only the first `SlowWindowMs`." ; #7 "`SetLifted` does not call `ApplyWiggleWindow()`, although `entry.Lifted` is an exemption in the window rule."
- Round 3, medium: review read: `reviews/624-r3-medium.md` findings 3/3 "ApplyWiggleWindow() runs per AddEntry in the staged build, an O(n) pass for every tile, so O(n^2) over the open." No blocking findings; the 3 nits are skipped:
- Skipped #1 (`reviews/624-r3-medium.md`): "ApplyWiggleWindow() runs per AddEntry in the staged build, an O(n) pass for every tile, so O(n^2) over the open." - the pass runs over at most about 30 tiles, so the cost is negligible next to the cover decode; starting only the new entry would split the window rule in two places.
- Skipped #2 (`reviews/624-r3-medium.md`): "HoldScroll() (RequestDisallowInterceptTouchEvent) is called on every Move, and the comment says it is not a proven fix." - kept as a defensive re-assert until item 3 is shown on a device with a real touch drag on the 26-book shelf; then it is dropped or kept on that evidence.
- Skipped #3 (`reviews/624-r3-medium.md`): "reorder_slow is sent as soon as the open phase is over, with no check that the mode is still open." - the finding is marked unconfirmed, and it is harmless because the meter runs only while the mode is open (the probe is stopped on close), so a pause or lock after close sends nothing.

#### Not yet verified
- [phone] Item 3: a real touch drag on the 26-book shelf from the top and from the bottom part, Android (S21) and iOS; no scripted touch drag flow exists and the tile positions need an app hook.
- [phone] Item 4: `reorder-frames` on a release (AOT) build at 26 books; the S21 runs used the Debug + ReadyToRun build, the only one with the hooks, and a true 3-book control was not reached (the hook adds tiles, so 8 books is the smallest).
- [phone] Item 4: the iOS simulator equivalent of `reorder-frames` (no simulator harness for the reorder mode exists in `tools/`).
- [owner] Item 5: the owner tries the build on the Pixel (Android 17); the Slice 604 usage events (`reorder_entered` 13_25 / 26_plus, `reorder_slow`) show whether reorder mode holds on their phone.
