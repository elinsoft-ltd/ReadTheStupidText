# Slice 625 — Dino: scripted touch-drag and iOS simulator checks for reorder mode on a long shelf
**Product:** Dino

*Plan-cleanup check 2026-12-12 (origin/main 4da6ef538): keep open, not started. No tile-position hook exists (git grep finds none); `HoldScroll` is still the unproven defensive call (ShelfReorderTiles.cs:473-505); the Slice 628 `drag finger source=` debug line exists (ShelfReorderView.cs:644). Item 6 yaml part is partly done: `ios-shelf-reorder-pan.yaml` already describes the removed tap lift and `shelf-reorder.yaml` has no `tap lift` left; only the `# expect-log: [Reorder] drag finger source=` line is missing. No outside waits.*

*Plan-cleanup check 2026-12-13 (origin/main 94e4837d3): keep open, not started; all 6 items still open and are own work. No tile-position hook (git grep finds none), `HoldScroll` still present and unproven, `shelf-reorder.yaml` still lacks `# expect-log: [Reorder] drag finger source=`. No outside waits.*

*Plan-cleanup check 2026-12-13 14:48 (origin/main 7679a3e71): keep open, not started; unchanged. `git grep` finds no tile-position hook, `HoldScroll` still in ShelfReorderTiles.cs (3 hits), `shelf-reorder.yaml` still has no `drag finger source=` expect-log. No outside waits.*

*Plan-cleanup check 2026-12-15 (origin/main 6a4a31e3e+): keep open. Item 3: the iOS simulator runner is available again (`gh run list --workflow dinoreader-ios-sim.yml`: six runs completed today, none queued), but none of today's runs used `ios-reorder-big-shelf.yaml` (the two read failed on the subscription-flip flow's verdict step), so item 3's run is still not done and is due now: `gh workflow run dinoreader-ios-sim.yml --ref main -f flow=.maestro/dino/ios-reorder-big-shelf.yaml` (not run by this read-only check). Item 5: no answer to the owner question in the user's messages (`user-says`, terms "yes, build it", "keep drag", "scrolls the shelf", "reorder": only the 2026-12-12 drag-and-drop complaint, which is the Slice 628 decision it clashes with); it stays an owner question, not a build.*

*Plan-cleanup check 2026-12-16 (origin/main 8318df172): keep open. Item 3 still not done: `gh run list --workflow dinoreader-ios-sim.yml -L 8` shows 8 runs on 2026-12-15 (latest 49667454904, 23:17 UTC), all failed at the "Subscription flip verdict" step, none queued and none with `flow=ios-reorder-big-shelf.yaml`; the run is due (`gh workflow run dinoreader-ios-sim.yml --ref main -f flow=.maestro/dino/ios-reorder-big-shelf.yaml`, not run by this read-only check). Item 5: `user-says` (terms "yes, build it", "keep drag", "reorder", "scrolls the shelf") finds no answer after the 2026-12-12 16:35 drag-and-drop complaint; no recorded decision in decisions.md or slices on a vertical swipe; it stays an owner question.*

*Plan-cleanup check 2026-12-16 03:05 (origin/main after 8318df172): keep open on item 3 only. `gh run list --workflow dinoreader-ios-sim.yml -L 8`: 8 runs, all failed, latest 49692320135 (2026-12-16 01:23 UTC); the logs of the three newest show `FLOW: .maestro/dino/ios-subscription-flip.yaml`, none ran `ios-reorder-big-shelf.yaml`, none queued. The run is due (not run by this read-only check). Item 5 is an owner product question (`user-says`: no answer after the 2026-12-12 16:35 complaint; no recorded decision), not part of the build: moved out to an Outstanding work line in the plan-cleanup index; the slice no longer holds it open. `[owner]` row above is moved with it.*

*Built, merged as PR #2034 (2026-12-14) and PR #2106 (item 3, 2026-12-16; iOS simulator run 49876749712 passed). Item 5 became Slice 665; the real-iPhone finger drag is the owner line in unverified.md. The Slice 628 `[phone]` line in `docs/plan/unverified.md` (scrolled drop on the finger's row, `drag finger source=`, wiggle) was removed because item 6 ran on the S21 with those logs checked.*

**Touches:** `src/Dino/DinoReader.App/Testing/`, `src/Dino/DinoReader.App/ShelfReorderTiles.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `tools/phone/checks/`, `tools/` (iOS simulator flows), `.maestro/dino/`, `.github/workflows/dinoreader-ios-sim.yml`

**Why.** Slice 624 fixed the stall in reorder mode with many books (S21: janky frames 86-100% down to 2-5%) but could not show two things: a real touch drag on a 26-book scrolling shelf from its top and bottom part (Android and iOS), and the `reorder-frames` check on iOS. No scripted touch-drag flow exists, `uiautomator dump` fails while the mode animates, and `tools/` has no iOS simulator harness for the reorder mode.

**Work.**
- [x] 1. A Debug test hook that reports each reorder tile's on-screen position.
- [x] 2. A scripted touch drag (adb `input swipe` with a hold) on `big-shelf tiles=24` from a top tile and a bottom tile on the S21; the book moves and the order holds. Keep or drop the defensive Android `HoldScroll` on every move on that evidence.
  - Decided 2026-12-14 (S21, Debug build, 28 books, `run-checks reorder-drag` PASS): `PER-MOVE HOLD: not needed (both drags held with it off)`. The call on every move and its Debug switch (`reorder-hold`) are removed; the hold on touch-down stays.
  - Stuck drag found by the same check (every book but the last one: the drag started, then no moves and no drop): lifting a cover set its `ZIndex`, which MAUI applies on Android by removing the native view and adding it again, cancelling the finger's touch. Lifted covers are now drawn on top without that (`ShelfReorderTiles.Raise`: `TranslationZ` on Android, `Layer.ZPosition` on iOS; on the iOS simulator only the top drag has run, run 49389401520).
- [x] 3. The iOS simulator equivalent of the drag and of `reorder-frames` (Maestro or the repo's simulator flow).
  - 2026-12-16: run 49876749712 of `dinoreader-ios-sim.yml` on `fix/s625-s625b` passed `.maestro/dino/ios-reorder-big-shelf.yaml` (FLOW PASS, 649 s). `HOOK big-shelf ok 24 sold=12`; top drag from slot 1 dropped at 4 and bottom drag from slot 28 dropped at 25 (both `HOOK reorder-drag ok`, two different orders). Frames: top open=163/181 stall=380 steady=113/193; bottom open=129/183 stall=414 steady=94/191; slow=True. The simulator uses the hook (`source=offset`), not a touch.
  - Earlier run 49868340004 on main failed at the StoryTile assert: a second 'Open in "Dino"?' dialog was never tapped and iOS exposes no StoryTile id. Fixed in the flow (commit 08d176aca): tap Open in a repeat after skip-first-run, wait for the visible texts "My stories" and "Good Enough", optional `tapOn` Open before every later `openLink`.
- [x] 4. Run `reorder-frames` on the build the hooks allow and record the numbers.
  - 2026-12-14, S21, Debug build: PASS, 28 books. gfxinfo: 1180 steady frames, 53 janky (4.49%). App meter: open 43 of 360 frames dropped (11.9%) with a 58 ms stall; steady 2 of 360 (0.6%). Drag order held. Run before the stuck-drag fix of item 2 (`D:\ReadTheStupidText-worktrees\reviews\625-device-frames.log`).
- [x] 5. (Moved out 2026-12-16 to an Outstanding work owner question; not built, waits on the owner's answer, so it does not hold this slice.) Product item (from Slice 627 item 28, Slice 624 skipped finding #2): in reorder mode a touch that starts on a cover and moves more vertically than horizontally before the long-press fires scrolls the shelf (today a touch on a cover never scrolls it, the Slice 382 design). Verify: on the S21 a swipe starting on a cover scrolls the shelf in reorder mode.
- [owner] Answered 2026-12-16, built as Slice 665: "Draging and droping any books should reorder them. vertical or horizontal should have the same behavior. a normal swipe should not do anything horizontal and should move the page vertical. drag and drop means to have a finger press or key down for at least half of a second." Old question: say whether a vertical swipe on a book in reorder mode scrolls the shelf | Item 5 clashes with your Slice 628 decision (a plain press-and-drag moves any book). Proposed: a sideways drag moves the book at once, a vertical swipe before the half-second hold scrolls, after a hold any direction drags. Reply "yes, build it" or "no, keep drag".
- [x] 6. (from Slice 628 item 5, housekeeping 5 2026-12-12) Device check on the S21 release build: a scripted drag on `big-shelf tiles=24` before and after scrolling, using this slice's tile-position hook (item 1), checking the drop lands on the finger's row, the `[Reorder] drag finger source=` debug line, and the wiggle on every on-screen tile. The flows already dropped the tap lift (Slice 628's housekeeping move; `shelf-reorder.yaml` and `ios-shelf-reorder-pan.yaml` on main hold no `tap lift`), so what is left is the hook plus one line: use the item 1 tile-position hook in the scripted drag, and add `# expect-log: [Reorder] drag finger source=` to `shelf-reorder.yaml` (its header lists `drag start`, `drag wiggle` and `drag end drop` but not this line). (Item rewritten by Slice 635 item 69, 2026-12-13.) The tile-position hook (item 1) is Debug-only, so the scripted drag runs on a Debug build of the same source, not a release build.
  - 2026-12-14, S21, Debug build, after the stuck-drag fix: `reorder-drag` PASS, 28 books, scrolled 4479 px, the top and bottom drags held before and after scrolling (`D:\ReadTheStupidText-worktrees\reviews\625-fix-run.log`). The check passes a drag only when the order has the book at the target's place (the row the finger ended on), the app logged `drag finger source=native` and `drag end drop`, and every tile whose centre is in view wiggles. It skips the wiggle when the app logs `reduceMotion=True`; the same phone's earlier logs that day show `reduceMotion=False`.
  - `shelf-reorder.yaml` has the new expect-log line; the flow passed 1 of 1 on the phone, before the stuck-drag fix.

#### Built

- Item 1: `src/Dino/DinoReader.App/Testing/DinoTestCommands.ReorderTiles.cs` (Debug only). `reorder-tiles` logs each tile's rectangle and wiggle state; `reorder-drag from= to=` runs a tile's pan callbacks where no tool can touch (the iOS simulator; its log says `source=offset`).
- Phone checks: `tools/phone/checks/reorder-drag.ps1` (new), with the helpers it shares with `reorder-frames.ps1` moved to `tools/phone/checks/_reorder.ps1`. `run-checks` passes `-BigShelfTiles` and `-CleanShelf` to `reorder-drag` too.
- iOS: `.maestro/dino/ios-reorder-big-shelf.yaml` (new) and a "Reorder log lines" step in `.github/workflows/dinoreader-ios-sim.yml`, which copies the app's `test-hook.log` and fails the big-shelf flow without two `reorder-drag ok` orders. A Debug iOS build also writes the `[Reorder]` summary lines to that log.
- `.maestro/dino/shelf-reorder.yaml`: `# expect-log: [Reorder] drag finger source=`.

*Changed while building:* the defensive Android `HoldScroll` on every move was removed, and a stuck drag the new check found was fixed (both under item 2).

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/625-high.md` findings 7/7 "The iOS flow stays green when the bottom drag fails." (1-6 fixed, 7 skipped)
- review read: `D:/ReadTheStupidText-worktrees/reviews/625-medium.md` findings 3/3 "The check can report PASS although the app crashed" (all 3 fixed)
- review read: `D:/ReadTheStupidText-worktrees/reviews/625-check.md` findings 1/1 "between Began and Ended leaves the drag live" (small, listed, not fixed)
- review read: `D:/ReadTheStupidText-worktrees/reviews/625-check2.md` findings 0/0 "the negative assert fails; the wait does not turn a failed reorder into a pass."
- `GalleryPage.xaml.cs:1603-1604` closes reorder mode before the shelf refresh and shows no loading state; the shelf redrew about 1-3 s later on the simulator; not checked on a real device (possible breach of the >500 ms loading rule).
- Skipped #1 (`reviews/625-check.md`): "between Began and Ended leaves the drag live" - listed here and not fixed: it is a small finding, and only important findings are fixed.
- Skipped #7 (`reviews/625-high.md`): "`DriveDragAsync` is about 60 lines, against the project rule "Every method does one thing; 3-30 lines."" - style rule only, no failure at run time (the caller's decision).

## Review

- `D:\ReadTheStupidText-worktrees\reviews\625-high.md` (2 important, 5 small)
- `D:\ReadTheStupidText-worktrees\reviews\625-medium.md` (0 important, 3 small)
- `D:\ReadTheStupidText-worktrees\reviews\625-check.md` (0 important, 1 small: a throw in the debug `reorder-drag` hook leaves the drag live; listed, not fixed)
- `D:\ReadTheStupidText-worktrees\reviews\625-check2.md` (0 findings; covers the 8 s wait added to `.maestro/dino/ios-reorder-big-shelf.yaml`)
- `D:\ReadTheStupidText-worktrees\reviews\625b-medium.md` (0 important, 3 small, listed, not fixed: the retry loop ends once "My stories" shows even if a late dialog covers the app; the optional `tapOn` Open is unguarded in about 8 places; the first dialog still uses the old single guarded `runFlow`)

#### For CLAUDE.md

- (`src/Dino/DinoReader.App/CLAUDE.md`) Never set `ZIndex` on a view while a finger is on it: MAUI applies it on Android by removing the native view and adding it again, which cancels the touch. Raise it as `ShelfReorderTiles.Raise` does (`TranslationZ` on Android, `Layer.ZPosition` on iOS). (Slice 625: docs/plan/slices/625-dino-reorder-touch-drag-and-ios-simulator-checks.md)

#### Not yet verified

- [owner] A finger drag in reorder mode on a real iPhone: the simulator uses the hook (`source=offset`), not a touch.

#### Rerun after the stuck-drag fix

S21, Debug build of the fixed source, 2026-12-14: `reorder-frames` PASS (28 books, 1237 frames by gfxinfo, 19 janky (1.54%); app meter open 42/360 dropped (11.7%) with an 83 ms stall, steady 8/360 (2.2%); drag order held). Flow `shelf-reorder` PASS 1/1 (`drag finger source=native`, wiggle `running=True`, `drag end drop`). Logs: `reviews/625-rerun-*`.

#### Live check 2026-12-18 (S21, Debug build)

- PASS: mid-drag frames (host `adb exec-out screencap` loop; Maestro `takeScreenshot` cannot run during a swipe) show the lifted cover drawn above its neighbour and the dashed drop slot, with a shadow.
- FAILED, follow-up: `.maestro/dino/shelf-reorder.yaml` fails twice on the S21 at its first assertion "2nd book is the pigs": the default shelf order is now Pigs first, Gingerbread Man second, so the flow's premise is stale (the later `pig` and `tortoise` checks likely need the same update). Needs a fix of the flow (to be planned as its own slice).
