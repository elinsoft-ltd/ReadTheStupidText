### Slice 562 — Supertonic readers: find what Android, iOS and Windows repeat, and keep one copy
**Product:** Shared

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner. The premise (that the logic is duplicated) comes from method names only; item 1 checks it before anything is built.*

**Touches:** `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/AndroidSupertonicSpeechReader.cs`, `src/Shared/Sirous.Reading.Infrastructure/Reading/SupertonicSpeechReader.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosSupertonicSpeechReader*.cs`, `src/Shared/Sirous.Reading.Application/Reading/SupertonicRead*.cs` (new), `tests/Shared/Shared.Tests/SupertonicRead*Tests.cs` (new), `docs/plan/notes/2026-12-supertonic-readers-compared.md` (new)

**Why.** The Android reader is 2014 lines with 42 lock, semaphore and Interlocked uses (39 commits since 2026-10-01); the Windows one is 1282 lines; the iOS one is 1579 lines over four files. About 44 method names appear in both the Android and the Windows file (`SpeakChunksAsync`, `PlayRunAsync`, `RestartForVoiceSwapAsync`, `SkipByAsync`, `PrepareChunksAsync`, `AcquireEngine`, `BeginGeneration`, `IsCurrent`, ...). `src/Shared/Sirous.Reading.Mobile.Shared/CLAUDE.md` asks to "keep Android and iOS identical" by hand. No folder file says why there are separate copies.

**Work.**
- [ ] 1. Compare the three readers method by method and write the note: for each shared name, same logic / differs on purpose (why) / differs by accident. Platform-only parts are already known: Android MediaPlayer playback, polling progress, `RefCountedTts`, clip files; Windows WinRT MediaPlayer and the stream API. If under a third of the shared names hold the same logic, stop here: record that in this slice and close it.
- [ ] 2. The read state that needs no engine or player (which read is current, generation and prepare tokens, skip targets, the voice-swap restart decision, chunk-duration records) becomes one pure class in `Sirous.Reading.Application` with unit tests, including the orderings behind the 2026-10-24 chunk-skip bug.
- [ ] 3. Android uses it; then iOS; then Windows. One platform per commit, each with its read flow passing before the next.
- [ ] 4. Every "differs by accident" line from the note is settled: made the same, or written down as on purpose.

**Verification.** `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`; the Dino read-aloud flows (read, pause, skip forward and back, change voice mid-read, lock the screen) on the S21, the iOS simulator and the Windows VM; `SherpaVersionPinTests` still pass.
