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
- [ ] 2. Only books on screen (plus one row above and below) wiggle; others start when scrolled into view and stop when scrolled out (owner decision 2026-12-12). Then fix what else item 1 shows (for example: covers decoded once at tile size, no second reload, a cheaper wiggle per tile).
- [ ] 3. Drag on a scrolling shelf: a book can be dragged from the top and from the bottom part of a 26-book shelf on Android and iOS; the scroll does not steal the drag.
- [ ] 4. `reorder-frames` check uses 26 books (`big-shelf tiles=24`) and asserts the app's `[Reorder] frames` line; run it on the S21 release build (FAIL over 10% janky or when the order does not hold), and the iOS simulator equivalent.
- [ ] 5. Reply to the owner with the build to try on the Pixel; the usage events from Slice 604 (`reorder_entered` 13_25/26_plus, `reorder_slow`) show whether it holds on their phone.
