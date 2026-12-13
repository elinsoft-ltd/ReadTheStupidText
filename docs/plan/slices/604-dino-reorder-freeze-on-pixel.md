### Slice 604 — Reorder mode stalls on the owner's Pixel (Android 17): find the cause on that kind of device, and make the app's logs able to show it
*Built 2026-12-11 (items 1 and 2; item 3 written only), merged as PR #1875 (50ffc2962, 2026-12-11T18:11Z). Closed 2026-12-12 by plan-cleanup: items 3 and 4 continue in Slice 624, item 5 done.*

**Product:** Dino

**Plan-cleanup check 2026-12-12:** close. Own work is done: items 1 and 2 merged (#1875, released in dino-v1.138.x; `git tag -l` shows dino-v1.138.9), item 5 done (an S21 debug-build probe with 14-26 books showed the stall; fix is Slice 624, plan.md row 624 planned, #1923 merged). Items 3 and 4 (the `reorder-frames` run on the S21 and on Android 17) are moved to Slice 624, which owns the check (its items 3-4 and *Not yet verified*); `reorder-frames.ps1` exists and was reworked there. The owner answered the book count on 2026-12-12 00:18 ("I have a problem only when I have more than 12 books in the shelf"); the Pixel model stays unanswered and nothing needs it. The reply to the owner with a build to try is Slice 624 item 5. The five nits under *From review* are counting edge cases and go with the first device data in Slice 624, not here.

**Plan-cleanup check 2026-12-11:** keep open. Corrected the status line (it said "not merged"): `gh pr view 1875` shows MERGED 2026-12-11T18:11:13Z, and origin/main has `ReorderSlow` in `UsageEvent.cs` and `tools/phone/checks/reorder-frames.ps1`; dino-v1.138.6 (20:37Z) is the latest release. Items 1 and 2 are done. Items 3 and 4 are this slice's own work (device runs, no outside wait; Firebase Test Lab is a tool, not a vendor reply); item 5 depends on their result. user-says shows no owner answer on the Pixel model or book count (only the 2026-12-10T20:51 report), so the owner question stays an optional note, nothing waits on it.
**Kind:** investigation

**Plan-cleanup check 2026-12-10:** keep open, nothing built. origin/main (43f46991f) has no `reorder_entered`, `reorder_slow` or `reorder-frames` outside this file; the reorder view/tile files last changed in Slices 382 and 418 (before this slice). No PR for 604 (the `#604` hit is an unrelated docs PR). Owner's words found in user-says (2026-12-10 20:51) are the report quoted under *Why*; the Pixel model and book count stay unanswered, so item 4 is not to wait for the owner's phone: it runs on Firebase Test Lab (or any arm64 Android 17 device); the owner's own Pixel is a bonus, not a wait.

**Touches:** `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/UiUsage.cs`, `src/Dino/DinoReader.Core` (usage event names), `worker/events.ts` (`EVENT_RULES`), `site/dino/privacy.html`, `STORE.md`, `tools/phone/` (a reorder frame-time check)

**Why.** Owner, 2026-12-10: "I tried testing the app on my pixel phone. The reordering is not working well. when I enable it the app goes into crazy mode as if it cannot produce the graphics and halts no wiggling happen. I cannot move the books around either. it was ok on my old iphone 8".

**What was found (2026-12-10).** No cause yet.
- App logs: one `Reorder` tap on Android 17, arm64, GB, app 1.138.2, 2026-12-10 16:18:34 UTC (probably the owner's; the data has no device model). The app records only the tap: no entered, moved or left event, no slow-frame or freeze event. No crash or fallback near it.
- Device: not reproduced on the S21 (SM-G991B, Android 15, 120 Hz) with the Play build, 3 books on the shelf. 1.137.8: reorder 1.03% janky frames (p90 5 ms, p99 61 ms), drag moved a book and the order held. 1.138.3: 1.44% janky (p90 7 ms, p99 15 ms), drag 1.23% janky, order held. logcat had no ANR, skipped-frames, Davey or exception line.
- Not run: a full shelf (the test hook caps at 12 books; the run was stopped when the owner picked up the phone), any Pixel, any Android 17 device. No Pixel emulator is installed and the released APK is arm64-only while the emulators here are x86_64.
- Code (likely, read only): every tile starts an endless rotation at once (`ShelfReorderTiles.cs`, `Animation ... Commit(view, "reorder-wiggle", 16, 520, repeat: () => true)`), each tile a clipped, shadowed `StoryCover` with an AspectFill image; cost grows with the number of books. The reorder files are unchanged since 2026-11-19. `ReorderTrace` is compiled out of store builds, so a store build prints no `[Reorder]` line. Other candidates: the tiles never built because the scroll had no width (`BuildOrWait`), and the Android touch handler (`Clickable=true` + `RequestDisallowInterceptTouchEvent`, flagged unconfirmed in Slice 382).

**Decisions.**
- Decided by this plan: no fix is written before a run shows the stall; the code reading above is a guess.
- Open (asked 2026-12-10): which Pixel model. Book count answered by the owner, 2026-12-12: "I noticed that I have a problem only when I have more than 12 books in the shelf."

**Work.**
- [x] 1. Usage events for reorder mode, closed lists only: `reorder_entered` (detail: book-count bucket `1_5`, `6_12`, `13_25`, `26_plus`), `reorder_moved`, `reorder_left` (detail: `moved` or `unchanged`), and one `reorder_slow` when the first 3 seconds of reorder mode drop more than a quarter of their frames (measured with the platform's frame callback; Android and iOS both). Each needs its `UsageEventName`, `EVENT_RULES` rule, `UsageCounter` call, test, and a line in `site/dino/privacy.html` and `STORE.md`.
- [x] 2. A `[Reorder]` summary line that store builds do print (one line on enter: tiles built, shelf width, book count; one on leave), so a logcat from any phone shows whether the tiles were built.
- [x] 3. (moved to Slice 624 item 4 on 2026-12-12; the S21 probe at 14-26 books ran there) `tools/phone` check `reorder-frames`: the dev build with 12 seeded books, reorder mode for 10 s, `dumpsys gfxinfo` framestats, one drag, the order check; FAIL over 10% janky frames or when the order does not hold. Run it on the S21 (written only: `tools/phone/checks/reorder-frames.ps1` exists and is listed in `tools/phone/test-run-checks.ps1`; not run, `preflight.md` said no phone on 2026-12-10/11: the pre-flight timed out).
- [x] 4. (moved to Slice 624 as a device-stage check, 2026-12-12; not done here) The same check on Android 17: a Pixel-class arm64 device from Firebase Test Lab (a debug build, which never counts in production analytics); does not wait for the owner's Pixel (plan-cleanup 2026-12-10). Record model, Android version, book count and the numbers here.
- [x] 5. When a run shows the stall, write the fix as its own slice from what the run shows. Done 2026-12-12: an S21 debug-build probe with 14, 18 and 26 books (`big-shelf`) showed 89-94% janky frames, p50 200-400 ms, and drags mostly not moving a book; the fix is Slice 624 (docs/plan/slices/624-dino-reorder-slow-with-many-books.md), which holds the numbers.

**Device probe 2026-12-12 (not item 3 itself).** `reorder-frames.ps1` was not run (the 10-minute cap was reached); the probe used `big-shelf tiles=12/16/24`. App logs: the owner's Pixel was last seen on 1.138.5 at 2026-12-11 23:24 UTC, so no `reorder_*` event has come from it yet. Items 3 and 4 continue in Slice 624 (item 4: the check at 26 books; item 1: the release build).

**Changed while building:**
- Items 1 and 2: usage events `reorder_entered`, `reorder_moved`, `reorder_left`, `reorder_slow` with the `[Reorder]` summary lines printed by store builds; the frame meter and usage session are `ReorderFrameMeter` / `ReorderUsageSession` in `src/Dino/DinoReader.Core/ReorderUsage.cs`, the platform frame probe is `ReorderFrameProbe` in `ShelfReorderTiles.cs`: Android `Choreographer`, iOS `CADisplayLink`, Windows none.
- `EVENT_RULES` lives in `worker/events/dino.ts` (the Touches line names `worker/events.ts`, which only re-exports).
- Files edited outside the Touches line: `worker/events/dino.ts`, `tools/phone/test-run-checks.ps1`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (the `reorder-frames` check's test hook calls `GalleryPage.DebugReorderMove`).

**From review:** (both findings files read in full)
- review read: `reviews/s604-high.md` findings 7/7 "The iOS frame probe does not compile". All 7 fixed per its Outcome: iOS `CADisplayLink.Create` signature (1), the check now enters grown-up mode (2), the order check for exactly 12 books (3), the expected frame time derived from the callbacks instead of the screen rate (4), long gaps and the tile-build freeze (5), `reorder_left` on Cancel or auto-lock (6), the Android callback no longer disposed inside its own `DoFrame` (7).
- review read: `reviews/s604-medium.md` findings 4/4 "`FrameInterval()` takes the lower quartile of observed gaps". All 4 fixed per its Outcome: a long gap is no longer discarded (1), the measured frame interval is bounded (2), `reorder_moved` after arrow moves (3), the Android probe's clock base (4).
- review read: `reviews/s604-final.md` findings 5/5 "A second Open while the mode is open counts a second" (nits, final check pass, none important), left for the real-device run: (1) a second `Open` while open double-counts `reorder_entered`; (2) a gap under 5 s (short lock) can send a false `reorder_slow`; (3) the lower-quartile interval can read an adaptive 120 to 60 Hz drop as slow; (4) the frame meter never completes on Windows, so no `reorder_slow` there; (5) `reorder-frames.ps1` does not assert the app's own `[Reorder] frames` line. These change only counting edge cases, so they wait for the first device data (items 3 to 5) to judge, and are written into item 5 as things to check.

**Checks run (2026-12-11):** `Shared.Tests` 1887, `DinoReader.Tests` 6463 and the worker tests 902 passed; the Windows, Android (Debug) and iOS (compile-only) builds succeeded.

**Not yet verified.**
- Item 3: the `reorder-frames` run on the S21 (no phone that night: the pre-flight timed out). [phone]
  - Live check 2026-12-13: unreachable in the first batch: the S21 was reachable, but the check needs the Debug build with hooks and `run-checks.ps1 -NoBuild` exited 8 "cache missed for dino debug, key 40cc89595cc6".
- Item 4: the same check on Android 17 / a Pixel-class arm64 device from Firebase Test Lab. [cloud]
- The frame probe on a real device: the Android (`Choreographer`) and iOS (`CADisplayLink`) branches of `ReorderFrameProbe` compile only; nobody has seen a `reorder_slow` or the `[Reorder]` lines from a real phone. [phone]
- Item 5 is open until a run shows the stall.

#### For CLAUDE.md
- `src/Dino/DinoReader.App/CLAUDE.md`: reorder mode reports `reorder_entered`, `reorder_moved`, `reorder_left` and `reorder_slow` through `UiUsage`, with closed detail lists kept equal in `ReorderUsage.cs` and `EVENT_RULES` (`worker/events/dino.ts`); `ReorderUsageTests` fails when they differ. Its `[Reorder]` summary lines print in store builds, so a logcat from any phone shows whether the tiles were built. (Slice 604: docs/plan/slices/604-dino-reorder-freeze-on-pixel.md)
