### Slice 556 — Dino: the shelf's logic out of the page, tested without a device
**Product:** Dino

split-ok: see Slice 555 (three different sets of files, each useful alone and more than half a day).

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.Core/Shelf*.cs`, `tests/Dino/DinoReader.Tests/Shelf*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `GalleryPage.xaml.cs` is the largest file in the app (2297 lines, 48 commits since 2026-10-15, one test file names it) and `ShelfAudioPacks.cs` (970 lines) has none. It holds 16 discarded tasks and 10 `async void` handlers. Shelf bugs are found on a device (Slice 387 took 9 fix commits; Slice 530's `shelf-audio-on-start` took 4 PRs).

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` with unit tests; the page keeps only the call. `GalleryPage` still computes no widths (`src/Dino/DinoReader.Core/CLAUDE.md`). No behaviour changes.
- [ ] 1. Lock state and the pending lock message (`GalleryPage.xaml.cs`, about lines 600-660) and the locked-book price choice (793): the first one end to end, with the shelf flows passing unchanged.
- [ ] 2. The UI-work queue and pass (`RequestWork` 206, `RunUiPassAsync` 223): which work runs, in what order, and what is dropped when a newer request arrives.
- [ ] 3. Shelf refresh/check (372), the staged-update wait (715) and the header text choice (1098, returned as an enum, the page picks the string).
- [ ] 4. Reorder shape and keys (978, 1322).
- [ ] 5. `ShelfAudioPacks`: the run bookkeeping (resume, join, retire, end; 300-620), the missing check (138) and the offline wait (830), against a fake pack store.
- [ ] 6. The page's discarded tasks and `async void` handlers go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino shelf flows (first start, reorder, locked book, sound pill, update waiting) on the Android emulator, the iOS simulator and the Windows VM pass unchanged.
