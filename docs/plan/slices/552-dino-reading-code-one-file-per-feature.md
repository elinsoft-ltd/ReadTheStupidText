### Slice 552 — Dino: the reading screen's code, one file per feature
**Product:** Dino
**Starts after:** Slice 482 (its unreviewed work, commit f19faefff on `feat/s482`, edits the same two files; it lands first so nothing is rebased over the split).

*Plan-cleanup check 2026-12-09 (verdict: keep open, ready to build):* the start condition is met: Slice 482 merged (`gh pr view 1648` -> MERGED 2026-12-09T19:45:23Z) and no `feat/s482` branch is left. Nothing of this slice is built on `origin/main` (no `src/Dino/DinoReader.App/Reading/`, no `ReadingMoments`). The files grew: `ReadingPage.xaml.cs` is now 2066 lines and `ReadingSession.cs` 1524, so the line ranges in items 1-2 are stale; find each cluster by method name. No outside wait is in this slice's work.

*Planned 2026-12-09. Priority 1 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/Reading/**` (new), `src/Dino/DinoReader.Core/ReadingMoments.cs` (new), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/ReadingMomentsTests.cs` (new), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `ReadingPage.xaml.cs` (2010 lines, 76 commits since 2026-10-15) and `ReadingSession.cs` (1524 lines, 40 commits) are each one class in one file. Open Slices 477, 482, 484, 485 and 487 all list them in Touches, so they can only be built one after another. No behaviour changes in this slice.

**Design.**
- `ReadingMoments` (Core, pure): the moments a reading feature can listen to, raised in one place: book opened (today `ReadingPage.Load` and `ReadingSession.Open`), page shown (`OnAppearing`, `OnSentenceChanged`, `OnPageSwiped`), piece audio finished (`ReadingSession.Playback` with `ReadStopReason.Finished`), book finished (`Finished`, `CountFinish`), window stopped and resumed (`WatchWindow`, `SetWindowStopped`), page left (`LeavePage`).
- A reading feature is one class under `src/Dino/DinoReader.App/Reading/` that subscribes to those moments. `ReadingPage` creates the features and forwards the moments; it holds no feature logic of its own.
- `ReadingSession` becomes `partial`, one file per cluster under `Reading/`, same class, same members.

**Work.**
- [ ] 1. `ReadingMoments` with unit tests, and the first feature moved onto it end to end: the counting cluster (`CountOpen`, `CountFinish`, `SubscribePlayback`, `OnVoiceUsed`, `OnPlayback`, `RecordBookCount`, about lines 1632-1730) becomes `Reading/ReadingCounts.cs`. The reading flows pass unchanged.
- [ ] 2. Move the other self-contained page clusters, one class each: screen-awake and window stop/resume (about 1739-1790; the `ScreenAwake` rules of `src/Dino/DinoReader.App/CLAUDE.md` stay true), sound-pack status and repair (1425-1532), recorded-page follow (1329-1412), wait overlay (1536-1630).
- [ ] 3. `ReadingSession` split into partial files by cluster: family-recording playback, step engine, take playback, premade clips and animal sounds, beat timer, read end/cancel/fail, `ReadStartTrace`. The test that scans `ReadingSession.Stop` call sites still passes.
- [ ] 4. A guard test: `ReadingPage.xaml.cs` stays under 1200 lines and `ReadingSession.cs` under 500, so new features go into their own file.
- [ ] 5. Slice files of 477, 484, 485 and 487: replace the two hub files in their Touches with the feature file each will add (their own slice file is edited by whoever builds them; list the new paths here for them: `Reading/LongLockRead.cs`, `Reading/BackgroundMusic.cs`, `Reading/SpokenTitleAndEnding.cs`, `Reading/NonStopReading.cs`).

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino reading flows on the Android emulator and the iOS simulator (same flows as before the change, all pass); `git diff --stat` shows no change to any `.xaml` layout.

**Done when.** A new reading feature is one new file plus one line that creates it, and `parallel-check` lets two reading features run at once.
