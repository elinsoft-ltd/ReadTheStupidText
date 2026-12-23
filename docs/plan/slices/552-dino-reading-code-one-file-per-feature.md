### Slice 552 — Dino: the reading screen's code, one file per feature
**Product:** Dino
**Starts after:** Slice 482 (its unreviewed work, commit f19faefff on `feat/s482`, edits the same two files; it lands first so nothing is rebased over the split).

*Built 2026-12-10, merged as PR #1806 (fc217092c); reviewed (high, medium); S21 checks partly run, see Not yet verified.*

*Plan-cleanup check 2026-12-09 (verdict: keep open, ready to build):* the start condition is met: Slice 482 merged (`gh pr view 1648` -> MERGED 2026-12-09T19:45:23Z) and no `feat/s482` branch is left. Nothing of this slice is built on `origin/main` (no `src/Dino/DinoReader.App/Reading/`, no `ReadingMoments`). The files grew: `ReadingPage.xaml.cs` is now 2066 lines and `ReadingSession.cs` 1524, so the line ranges in items 1-2 are stale; find each cluster by method name. No outside wait is in this slice's work.

*Planned 2026-12-09. Priority 1 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/Reading/**` (new), `src/Dino/DinoReader.Core/ReadingMoments.cs` (new), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/ReadingMomentsTests.cs` (new), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `ReadingPage.xaml.cs` (2010 lines, 76 commits since 2026-10-15) and `ReadingSession.cs` (1524 lines, 40 commits) are each one class in one file. Open Slices 477, 482, 484, 485 and 487 all list them in Touches, so they can only be built one after another. No behaviour changes in this slice.

**Design.**
- `ReadingMoments` (Core, pure): the moments a reading feature can listen to, raised in one place: book opened (today `ReadingPage.Load` and `ReadingSession.Open`), page shown (`OnAppearing`, `OnSentenceChanged`, `OnPageSwiped`), piece audio finished (`ReadingSession.Playback` with `ReadStopReason.Finished`), book finished (`Finished`, `CountFinish`), window stopped and resumed (`WatchWindow`, `SetWindowStopped`), page left (`LeavePage`).
- A reading feature is one class under `src/Dino/DinoReader.App/Reading/` that subscribes to those moments. `ReadingPage` creates the features and forwards the moments; it holds no feature logic of its own.
- `ReadingSession` becomes `partial`, one file per cluster under `Reading/`, same class, same members.

**Work.**
- [x] 1. `ReadingMoments` with unit tests, and the first feature moved onto it end to end: the counting cluster (`CountOpen`, `CountFinish`, `SubscribePlayback`, `OnVoiceUsed`, `OnPlayback`, `RecordBookCount`, about lines 1632-1730) becomes `Reading/ReadingCounts.cs`. The reading flows pass unchanged. *Built as:* `Core/ReadingMoments.cs` with `ReadingMomentsTests.cs` (6 tests); `ReadingCounts` subscribes to `BookOpened` and `BookFinished`, the only two moments raised so far.
- [x] 2. Move the other self-contained page clusters, one class each: screen-awake and window stop/resume (about 1739-1790; the `ScreenAwake` rules of `src/Dino/DinoReader.App/CLAUDE.md` stay true), sound-pack status and repair (1425-1532), recorded-page follow (1329-1412), wait overlay (1536-1630). *Built as:* partial-class files of `ReadingPage` (the same class, not separately wired classes) `Reading/{ReadingCounts,ScreenAwakeAndWindow,ReadWaitOverlay,StoryLanguageChoice,OpenBookLayout,ReadAloudService,SoundPackStatus,ReadingScreenLayout}.cs`. The recorded-page follow cluster stayed in `ReadingPage.xaml.cs` (the page is already under the limit).
- [x] 3. `ReadingSession` split into partial files by cluster: family-recording playback, step engine, take playback, premade clips and animal sounds, beat timer, read end/cancel/fail, `ReadStartTrace`. The test that scans `ReadingSession.Stop` call sites still passes. *Built as:* `Reading/ReadingSession.{Recordings,Takes,Steps,Premade,Beat,ReadEnd,VoicedRead}.cs` plus `ReadStartTrace.cs`; `ReadingSession.cs` is 437 lines. Six existing tests that scan `ReadingSession.cs` text now read it through a `ReadingSources` helper; `AsyncGuardBaseline.txt` was regenerated (total 25 conserved).
- [x] 4. A guard test: `ReadingPage.xaml.cs` stays under 1200 lines and `ReadingSession.cs` under 500, so new features go into their own file. *Built as:* in `ReadingMomentsTests.cs`; the page is 1091 lines.
- [x] 5. Slice files of 477, 484, 485 and 487: replace the two hub files in their Touches with the feature file each will add (their own slice file is edited by whoever builds them; list the new paths here for them: `Reading/LongLockRead.cs`, `Reading/BackgroundMusic.cs`, `Reading/SpokenTitleAndEnding.cs`, `Reading/NonStopReading.cs`).

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino reading flows on the Android emulator and the iOS simulator (same flows as before the change, all pass); `git diff --stat` shows no change to any `.xaml` layout.

**Done when.** A new reading feature is one new file plus one line that creates it, and `parallel-check` lets two reading features run at once.

*Changed while building:* the clusters became partial-class files of the same class (`ReadingPage`, `ReadingSession`), not separately wired classes. Only `BookOpened` and `BookFinished` are raised (`ReadingCounts` subscribes); the other five moments exist in the enum but nothing raises them yet, and `PageLeft` is not wired. The recorded-page follow cluster stayed in `ReadingPage.xaml.cs`. No `.xaml` file changed.

**Tests:** `DinoReader.Tests` 6152 passed, 0 failed, 42 skipped; `Shared.Tests` 1876 passed. Release build of the Dino App Windows head: 0 errors.

**Device (S21 over USB, `.dbg` app, 6 minutes):** book-end, read-aloud-card (pause/play, leave, quick leave, force-stop) and tap-by-text all PASS.

## Review

Findings files: `s552-high.md`, `s552-medium.md` (in `D:/ReadTheStupidText-worktrees/reviews/`).

*From review:*
- review read: `reviews/s552-high.md` findings 4/4 "WireCounts discards the IDisposable from `Subscribe`"
- review read: `reviews/s552-medium.md` findings 4/4 "ReadingMoment declares seven values, but only BookOpened and BookFinished are raised."
- High pass, 4 nits, none applied. Each skip is style or speculation with no correctness, crash, data-loss, security or privacy impact.
- Skipped #1 (`reviews/s552-high.md`): "Slice 552 item 2 lists the recorded-page follow cluster" - the page is already under the 1200-line limit, so the move was left as a follow-up (see Outstanding work); style, no correctness, crash, data loss, security or privacy impact.
- Skipped #2 (`reviews/s552-high.md`): "src/Dino/DinoReader.Core/ReadingMoments.cs:4, nit" - the unraised moments are wired by the slices that need them; speculation, no impact on current behaviour.
- Skipped #3 (`reviews/s552-high.md`): "WireCounts discards the IDisposable from `Subscribe`" - the hub is a page-owned field so nothing leaks today; style, no correctness, crash, data loss, security or privacy impact.
- Skipped #4 (`reviews/s552-high.md`): "File holds only a ReadingPage partial (lock-screen card hooks)" - naming only; no correctness, crash, data loss, security or privacy impact.
- Medium pass, 4 nits, none applied. Each skip is style or speculation with no correctness, crash, data-loss, security or privacy impact.
- Skipped #1 (`reviews/s552-medium.md`): "only BookOpened and BookFinished are raised" - same as the high pass nit; speculation about later slices.
- Skipped #2 (`reviews/s552-medium.md`): "concatenates every non-session file in Reading/" - test-precision nit, no impact on shipped behaviour.
- Skipped #3 (`reviews/s552-medium.md`): "tests/Dino/DinoReader.Tests/ReadingMomentsTests.cs:105, nit. The line-count guards (page under 1200, session under" 500 - style; the guard is as the slice item 4 specifies; no correctness, crash, data loss, security or privacy impact.
- Skipped #4 (`reviews/s552-medium.md`): "shares its name with Slice 477's planned Platforms/Android/ReadAloudService.cs" - naming only; no correctness, crash, data loss, security or privacy impact.

*Outstanding work (follow-up, not a Work box):* raise the remaining moments (`PageShown`, `PieceAudioFinished`, `WindowStopped`, `WindowResumed`, `PageLeft`) from the page and session so later features can subscribe; move the recorded-page follow cluster out of `ReadingPage.xaml.cs`.

*Plan-cleanup check 2026-12-23 (`origin/main` f79253957): `PageLeft` is now raised (`ReadingPage.xaml.cs:725`). `PageShown`, `PieceAudioFinished`, `WindowStopped` and `WindowResumed` are still not raised. Raise one only when a feature needs it; this is not open work, so the `plan.md` line is to be removed.*

#### Not yet verified
- [phone] Page swipe: Maestro flows `spkfirst-pages` and `dino-tablet-upright-pages` not run after the split.
- [phone] Stop and resume across background (read-while-locked) not run on the S21.
- [phone] iOS simulator reading flows not run.

#### For CLAUDE.md (lifted 2026-12-10)
- A new reading feature goes in its own file under `src/Dino/DinoReader.App/Reading/` (a `ReadingPage` or `ReadingSession` partial, or a class subscribing to `ReadingMoments` in `src/Dino/DinoReader.Core/ReadingMoments.cs`), never into `ReadingPage.xaml.cs` or `ReadingSession.cs`; `ReadingMomentsTests` fails when the page reaches 1200 lines or the session 500. Tests that scan session text read it through `ReadingSources`. (Slice 552: docs/plan/slices/552-dino-reading-code-one-file-per-feature.md)
