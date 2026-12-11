### Slice 604 — Reorder mode stalls on the owner's Pixel (Android 17): find the cause on that kind of device, and make the app's logs able to show it
**Product:** Dino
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
- Open (asked 2026-12-10, not answered): which Pixel model, and how many books are on its shelf.

**Work.**
- [x] 1. Usage events for reorder mode, closed lists only: `reorder_entered` (detail: book-count bucket `1_5`, `6_12`, `13_25`, `26_plus`), `reorder_moved`, `reorder_left` (detail: `moved` or `unchanged`), and one `reorder_slow` when the first 3 seconds of reorder mode drop more than a quarter of their frames (measured with the platform's frame callback; Android and iOS both). Each needs its `UsageEventName`, `EVENT_RULES` rule, `UsageCounter` call, test, and a line in `site/dino/privacy.html` and `STORE.md`.
- [x] 2. A `[Reorder]` summary line that store builds do print (one line on enter: tiles built, shelf width, book count; one on leave), so a logcat from any phone shows whether the tiles were built.
- [ ] 3. `tools/phone` check `reorder-frames`: the dev build with 12 seeded books, reorder mode for 10 s, `dumpsys gfxinfo` framestats, one drag, the order check; FAIL over 10% janky frames or when the order does not hold. Run it on the S21 (not run: written only).
- [ ] 4. The same check on Android 17: a Pixel-class arm64 device from Firebase Test Lab (a debug build, which never counts in production analytics); does not wait for the owner's Pixel (plan-cleanup 2026-12-10). Record model, Android version, book count and the numbers here.
- [ ] 5. When a run shows the stall, write the fix as its own slice from what the run shows.

**Not yet verified.**
- Everything in *Work*; this slice is the investigation. Items 1 to 3 are written but nothing was built or run here (no .NET SDK in the cloud session): the C# (`ReorderUsage.cs`, `ReorderFrameProbe` in `ShelfReorderTiles.cs`, the view wiring), the `ReorderUsageTests`, the Android/iOS frame callbacks and `tools/phone/checks/reorder-frames.ps1` are unbuilt and unrun. The worker tests (`events*.test.mjs`) pass. Item 3's S21 run, items 4 and 5 are open. `EVENT_RULES` lives in `worker/events/dino.ts` (the Touches line names `worker/events.ts`, which only re-exports).
