### Slice 562 — Supertonic readers: find what Android, iOS and Windows repeat, and keep one copy
**Product:** Shared

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Built 2026-12-09, merged as PR #1740 (d88a21222); the Supertonic read flows on devices, the iOS compile and the Windows VM are not yet verified (see Not yet verified). Planned 2026-12-09. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner. The premise (that the logic is duplicated) comes from method names only; item 1 checks it before anything is built.*

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/AndroidSupertonicSpeechReader.cs`, `src/Shared/Sirous.Reading.Infrastructure/Reading/SupertonicSpeechReader.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosSupertonicSpeechReader*.cs`, `src/Shared/Sirous.Reading.Application/Reading/SupertonicRead*.cs` (new), `tests/Shared/Shared.Tests/SupertonicRead*Tests.cs` (new), `docs/plan/notes/2026-12-supertonic-readers-compared.md` (new)

**Why.** The Android reader is 2014 lines with 42 lock, semaphore and Interlocked uses (39 commits since 2026-10-01); the Windows one is 1282 lines; the iOS one is 1579 lines over four files. About 44 method names appear in both the Android and the Windows file (`SpeakChunksAsync`, `PlayRunAsync`, `RestartForVoiceSwapAsync`, `SkipByAsync`, `PrepareChunksAsync`, `AcquireEngine`, `BeginGeneration`, `IsCurrent`, ...). `src/Shared/Sirous.Reading.Mobile.Shared/CLAUDE.md` asks to "keep Android and iOS identical" by hand. No folder file says why there are separate copies.

**Work.**
- [x] 1. (Done 2026-12-09: about 25 of the 40 shared Android/Windows names hold the same logic, premise holds; note `docs/plan/notes/2026-12-supertonic-readers-compared.md`.) Compare the three readers method by method and write the note: for each shared name, same logic / differs on purpose (why) / differs by accident. Platform-only parts are already known: Android MediaPlayer playback, polling progress, `RefCountedTts`, clip files; Windows WinRT MediaPlayer and the stream API. If under a third of the shared names hold the same logic, stop here: record that in this slice and close it.
- [x] 2. (Built: `SupertonicReadState`, 18 tests in `SupertonicReadStateTests.cs`, the 18th added in review for a second `Dispose`. Active-read ownership stays per platform: it holds the platform's own engine type.) The read state that needs no engine or player (which read is current, generation and prepare tokens, skip targets, the voice-swap restart decision, chunk-duration records) becomes one pure class in `Sirous.Reading.Application` with unit tests, including the orderings behind the 2026-10-24 chunk-skip bug.
- [x] 3. (All three readers use it, in one uncommitted change, not three commits. Android target compiles; Windows reader compiles through Shared.Tests; iOS cannot compile on this PC. Read flows on devices NOT run yet: they belong to the device stage.) Android uses it; then iOS; then Windows. One platform per commit, each with its read flow passing before the next.
- [x] 4. (Settled in the note: the mid-read voice-change log line added to Android and iOS; three harmless differences left and written down.) Every "differs by accident" line from the note is settled: made the same, or written down as on purpose.

**Verification.** `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`; the Dino read-aloud flows (read, pause, skip forward and back, change voice mid-read, lock the screen) on the S21, the iOS simulator and the Windows VM; `SherpaVersionPinTests` still pass.

*Changed while building:* item 3 became one uncommitted change for all three readers instead of one commit per platform, because the iOS reader cannot be compiled on this PC and no read flow on a device ran between platforms. Active-read ownership stays in each reader (it holds that platform's own engine type); `SupertonicReadState` holds the rest. Item 4 is settled in `docs/plan/notes/2026-12-supertonic-readers-compared.md`: the "voice changed mid-read" log line was added to the Android and iOS readers (the Windows one already had it), and three harmless differences are left and written down there.

*Suite:* `Shared.Tests` 1835 passed; `DinoReader.Tests` 5810 passed, 39 skipped.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/562-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/562-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/562-medium-2.md`

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/562-high.md findings 5/5 "Orphaned comment about the generation counter; the fields were removed."
- review read: D:/ReadTheStupidText-worktrees/reviews/562-medium.md findings 4/4 "Scenario: stale comment misleads readers."
- review read: D:/ReadTheStupidText-worktrees/reviews/562-medium-2.md findings 3/3 "Dispose() is public but the class is not IDisposable"
- High found nits only; medium and the second medium pass found nits only. Applied: `SupertonicReadState.Dispose` is idempotent (it takes the synthesis token source under the gate and nulls it) with a new test; the orphaned generation comment and the double blank lines in the three readers were removed (high #1, #2; medium #3). The mid-read voice log line (medium #1) was kept as Slice 562 item 4, and Windows already logs it. High #5 (item 3 ticked while device flows were not run) is applied by the Not yet verified lines below. Medium #2 (double Dispose throws) was fixed by the idempotent Dispose.
- Skipped #3 (`reviews/562-high.md`): "Public `Dispose()` without `IDisposable`" - style only; the readers call it directly and the class needs no `using`; reconstructed.
- Skipped #4 (`reviews/562-high.md`): "is a property with a field-style name" - naming only; the property is one line and the nested Windows class is separate; reconstructed.
- Skipped #4 (`reviews/562-medium.md`): "`read!.Owners` null-forgiving after CanSkip" - `CanSkip` is covered by a unit test and the line is correct today; reconstructed.

#### Not yet verified
- The Supertonic neural read flows (read, pause, skip forward and back, change voice mid-read, lock screen) on the S21 were not reached: the S21 book run used premade clips only and wrote no Supertonic log lines, and Dino has no check that forces the neural path.
- The iOS edits (`IosSupertonicSpeechReader*.cs`) were never compiled: there is no Mac, so the first compile is the iOS CI job; the iOS simulator read flows have not run.
- The Windows VM read flows were not run (the Windows reader compiles only through `Shared.Tests`).
- [ ] Live check 2026-12-13: a flow that forces the Supertonic neural path (read, pause, skip, voice change) does not exist; the S21 check needs it.
