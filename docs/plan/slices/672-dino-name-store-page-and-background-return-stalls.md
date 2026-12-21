### Slice 672 — Dino: name the 700 to 1600 ms main-thread stalls on the Store page and after a background return, in a Release build
**Product:** Dino

*Planned 2026-12-18 (plan-cleanup, from Slice 606 stalls a and b); not started.*

*Plan-cleanup check 2026-12-21: keep open. No waits and no outside events. Read on origin/main: `git grep DidBecomeActive -- src/Dino` finds nothing, so the finer spans of item 1 are not built; `MainThreadSpans` is used in StorePage (9 hits) and GalleryPage (24), so the base spans exist. All three items are own work and still open.*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/MainThreadSpans.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`

**Why.** Slice 606 could not name or fix two iOS stalls (run 49853555216): a, 782 ms with the Store on top at a lapse (`other` 771, in `StorePage` drawing), and b, 1100 to 1300 ms after a return from the background (no span of ours). A no-flip baseline shows 1621 ms for the same background return, so the subscription change does not cause them. On the Debug CI simulator they are inflated; on the S21 they were under 500 ms (part 2).

**Work.**
- [ ] 1. In a Release build on a real iPhone or a Release simulator build, add finer spans: `UIApplication.DidBecomeActive` to the first idle run-loop tick, `StorePage` handler creation and attach on a background return, `StorePage` row drawing.
- [ ] 2. Read where the time is. If it is code of ours, fix it; if it is UIKit's own work, record the number and close.
- [ ] 3. The simulator job's verdict still passes; S21 `subscription` flow stays under 500 ms.

**Android and iOS.** Shared code; a number on both.
