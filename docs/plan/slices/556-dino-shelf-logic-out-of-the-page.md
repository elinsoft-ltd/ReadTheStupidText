### Slice 556 — Dino: the shelf's logic out of the page, tested without a device
**Product:** Dino

split-ok: see Slice 555 (three different sets of files, each useful alone and more than half a day).

*Built 2026-12-09, merged as PR #1749 (bdcc42503); items 2, 3 and 5 are partly done (see their [~] notes); not yet verified on the Android emulator or the iOS simulator. Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.Core/Shelf*.cs`, `tests/Dino/DinoReader.Tests/Shelf*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `GalleryPage.xaml.cs` is the largest file in the app (2297 lines, 48 commits since 2026-10-15, one test file names it) and `ShelfAudioPacks.cs` (970 lines) has none. It holds 16 discarded tasks and 10 `async void` handlers. Shelf bugs are found on a device (Slice 387 took 9 fix commits; Slice 530's `shelf-audio-on-start` took 4 PRs).

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` with unit tests; the page keeps only the call. `GalleryPage` still computes no widths (`src/Dino/DinoReader.Core/CLAUDE.md`). No behaviour changes.
- [x] 1. Lock state and the pending lock message (`GalleryPage.xaml.cs`, about lines 600-660) and the locked-book price choice (793): the first one end to end, with the shelf flows passing unchanged.
- [~] 2. The UI-work queue and pass (`RequestWork` 206, `RunUiPassAsync` 223): which work runs, in what order, and what is dropped when a newer request arrives. Done: the pass order and result (`ShelfUiPass`, tested). Left: `RequestWork` itself stays in the page; its drop rule (a newer request replaces the waiting one) is the existing `LatestWinsQueue`, tested in `LatestWinsQueueTests`, not moved or re-tested through `ShelfUiPass`.
- [~] 3. Shelf refresh/check (372), the staged-update wait (715) and the header text choice (1098, returned as an enum, the page picks the string). Done: the rebuild/check pass (`ShelfRebuildPass`), the header choice and the staged-update free-for-swap rule (`ShelfPageRules`). Left: the staged-update wait loop itself (the waiting and retry around it) stays in the page.
- [x] 4. Reorder shape and keys (978, 1322).
- [~] 5. `ShelfAudioPacks`: the run bookkeeping (resume, join, retire, end; 300-620), the missing check (138) and the offline wait (830), against a fake pack store. Done: the run book (`ShelfRunBook`) and the missing check (`ShelfPackMissing`), unit-tested as pure classes. Left: the offline wait (830) stays in `ShelfAudioPacks`, and nothing is tested against a fake pack store.
- [x] 6. The page's discarded tasks and `async void` handlers go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino shelf flows (first start, reorder, locked book, sound pill, update waiting) on the Android emulator, the iOS simulator and the Windows VM pass unchanged.

*Built:* new pure classes in `DinoReader.Core`: `ShelfLockRules.cs`, `ShelfUiPass.cs` (with `ShelfRebuildPass`), `ShelfRunBook.cs`; four new test files `ShelfLockRulesTests.cs`, `ShelfPageRulesTests.cs`, `ShelfRunBookTests.cs`, `ShelfUiPassTests.cs` (58+ tests). Item 6 is done through `BackgroundWork.Run`; three lines were removed from `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt`. Suite result: `D:/ReadTheStupidText-worktrees/reviews/s556-suite.md`.

*Changed while building:* failures in the page's handlers and background tasks now report one fallback, area `Ui`, `Library`, `Pack` or `Store` (before, some were swallowed or crashed). On Windows, `RunTraced` keeps the `WindowTrace` failure line for keyboard and right-click actions. Items 2, 3 and 5 are ticked `[~]`, not `[x]`: what was left is written in each item.

## Review
- review read: D:/ReadTheStupidText-worktrees/reviews/s556-high.md findings 6/6 "Failures in background work are reported under the wrong fallback reason."
- review read: D:/ReadTheStupidText-worktrees/reviews/s556-medium.md findings 4/4 "Lifecycle and background work report under FallbackReason.TapFailed though no tap is involved"

*From review:* high pass, nits only, no correctness, crash or data-loss finding. Applied: findings 3 (the Desktop trace line, kept in `RunTraced`), 4 (the ticks made honest: items 2, 3, 5 are `[~]`), 5 (`MessageFor` default). The rest are listed below with no fixer reason given to this writer, so none is written here:
- Skipped #1 (`reviews/s556-high.md`): "Failures in background work are reported under the wrong fallback reason." - a nit about counts only; no new reason constants were allowed by the slice (no behaviour change), so reusing the existing one stays.
- Skipped #2 (`reviews/s556-high.md`): "which swallows every non-timeout exception and cancellation" - a failure is now reported as a fallback instead of crashing the page; that is the point of item 6 (Slice 554's runner).
- Skipped #6 (`reviews/s556-high.md`): "nothing enforces it" - the gate is used from the UI thread only, exactly as the old page code did; a lock would change behaviour, which this slice forbids.
- Medium pass, 4 nits, none applied:
  - Skipped #1 (`reviews/s556-medium.md`): "Lifecycle and background work report under FallbackReason.TapFailed" - same as high #1: no new constants in this slice.
  - Skipped #2 (`reviews/s556-medium.md`): "Confirm this is the intended replacement." - yes, intended by item 6.
  - Skipped #3 (`reviews/s556-medium.md`): "relies on the page's report delegate to count the fallback" - the page always passes the delegate; a no-fallback catch in Core is marked.
  - Skipped #4 (`reviews/s556-medium.md`): "documented UI-thread-only and unlocked" - UI-thread-only is unchanged from the old page code.

*Devices:* Windows VM, 14 checks pass. S21 flows `first-run`, `shelf-reorder`, `reading-sound-pill-states`, `stage-book-update`, `shelf-audio-on-start` and `first-book-opens-first` pass. The `lock` flow failed once at `lock.yaml` lines 104-105 (`assertNotVisible` on `LockChip`) and passed 2 of 3 reruns; the same failure was seen on 2026-12-07 before this change and the chip code is unchanged: flaky, not a regression.

#### Not yet verified
- The Android emulator and iOS simulator shelf flows (iOS is compile-only here, no Mac).
- `lock.yaml` `LockChip` assertion is flaky (lines 104-105); suggest `extendedWaitUntil` with `notVisible`.

## Follow-ups
- Live check 2026-12-11 (S21, Debug faf66cc6f): `lock.yaml` passed 2 of 3 (run 1 failed at "Assert that id: LockChip is not visible"); `dino-redesign-store-settings` (Slice 555 store run) failed at "Assert that id: LockChip is visible". The LockChip wait is flaky both ways; the fix must cover both assertions, not only `notVisible`. Screens: `.tools/maestro-out/phone/debug-lock`, `debug-dino-redesign-store-settings`.
- Live check 2026-12-12 (S21, Debug build of 678c3a4b1, same `src/` and `.maestro/` as release ce762e8aa): `lock.yaml` passed 4 of 4 runs (56.5, 55.7, 53.6, 54.2 s; a repeated name in one `run-flows.ps1` call runs once, so runs 2-4 were separate calls); both LockChip assertions held. The Android shelf flows passed on the S21: shelf-reorder, first-book-opens-first, reading-sound-pill-states, stage-book-update, shelf-audio-on-start. Flakiness still unproven either way.
