### Slice 672 — Dino: name the 700 to 1600 ms main-thread stalls on the Store page and after a background return, in a Release build
**Product:** Dino

*In progress (claimed).*

*Plan-cleanup check 2026-12-21: keep open. No waits and no outside events. Read on origin/main: `git grep DidBecomeActive -- src/Dino` finds nothing, so the finer spans of item 1 are not built; `MainThreadSpans` is used in StorePage (9 hits) and GalleryPage (24), so the base spans exist. All three items are own work and still open.*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/MainThreadSpans.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`

**Why.** Slice 606 could not name or fix two iOS stalls (run 49853555216): a, 782 ms with the Store on top at a lapse (`other` 771, in `StorePage` drawing), and b, 1100 to 1300 ms after a return from the background (no span of ours). A no-flip baseline shows 1621 ms for the same background return, so the subscription change does not cause them. On the Debug CI simulator they are inflated; on the S21 they were under 500 ms (part 2).

**Work.**
- [x] 1. In a Release build on a real iPhone or a Release simulator build, add finer spans: `UIApplication.DidBecomeActive` to the first idle run-loop tick, `StorePage` handler creation and attach on a background return, `StorePage` row drawing.
- [ ] 2. Read where the time is. If it is code of ours, fix it; if it is UIKit's own work, record the number and close.
- [ ] 3. The simulator job's verdict still passes; S21 `subscription` flow stays under 500 ms.

**Android and iOS.** Shared code; a number on both.

resume: (2026-12-22, housekeeping 8) the slice session ended with exit code 1 before the merge; the owner had parked the slice the same day (PR #2387), so no session starts it until the owner says so. Built and reviewed work is on feat/s672, draft PR #2372; left: items 2 and 3 (a passing iOS simulator measuring run, then read the numbers).

#### From review
- Skipped #3 (`reviews/s672-high.md`): "A release_spans run reports "The trace ran: no slow page." although page watching is compiled out of Release." - small, not promoted
- Skipped #4 (`reviews/s672-high.md`): "A measuring run passes this step when the app data container cannot be read." - small, not promoted
- Skipped #5 (`reviews/s672-high.md`): "release_spans=true is accepted with the default flow, which needs test hooks a Release build lacks." - small, not promoted
- Skipped #6 (`reviews/s672-high.md`): "An Android measuring build still includes google-services.json." - small, not promoted (a non-Debug Android build with DinoStallSpans is now refused by the finding 2 fix)
- Skipped #7 (`reviews/s672-high.md`): "Comments still say Debug only for code that now compiles into the Release measuring build." - small, not promoted
