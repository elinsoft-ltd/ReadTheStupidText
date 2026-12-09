# Supertonic readers compared (Slice 562, item 1)

Files: `AndroidSupertonicSpeechReader.cs` (2014 lines), `Sirous.Reading.Infrastructure/Reading/SupertonicSpeechReader.cs` (Windows, 1282), `IosSupertonicSpeechReader*.cs` (4 files). Read 2026-12-09 on `origin/main` 74270107c.

## Count

Method names by file (private and public, from the declarations): Android 119, Windows 73, iOS 92. Names in both Android and Windows: 40 (comm of the two lists). Android and iOS share 77 names; Windows and iOS 43. Of the 40 Android/Windows names, the ones whose bodies were read side by side:

| Name | Verdict |
| --- | --- |
| `BeginRead`, `LeaveRead` | same logic (Windows builds the read before taking the lock; no effect) |
| `SkipForward`, `SkipBackward`, `SkipByAsync`, `SkipOnEngineAsync` | same logic; differs on purpose in the player calls (Windows pauses `_player` and clears the source, Android/iOS stop polling) |
| `TakeOver`, `ReleaseUnlessSame`, `TryAcquireForVoice`, `ReplaceActiveEngine` | same logic |
| `ResolveVoice`, `PickVoice`, `ModelKey`, `KokoroLanguageOf` | same logic |
| `RestartForVoiceSwapAsync`, `VoiceSwap` | same logic; the "last chunk" test differs on purpose (Windows reads can grow while streaming, so it also asks `feed.IsComplete`) |
| `BeginPrepare`, `CancelPrepare`, `CancelPrepareLocked`, `BeginGeneration`, `IsCurrent` | same logic |
| `RecordChunkDuration` | same logic; differs on purpose only in which position it raises timing with |
| `Stop` (generation part) | same logic; the rest is player teardown, on purpose |
| `PlayRunAsync`, `SpeakChunksAsync`, `PlayGeneratedChunkAsync`, `PrepareChunksAsync`, `PrepareOffCallerAsync`, `GenerateChunkAsync`, `PlayChunkAsync` | differs on purpose: they wrap the platform player, the feed (Windows streaming) or the generation window (Android/iOS memory cap) |
| `AcquireEngine*`, `CreateEngine`, `WarmUp*` | differs on purpose: engine caches and the Android twin/`RefCountedTts` |
| `Pause`, `Resume`, `SetSpeed`, `UpdateState`, `RaiseTiming`, `Dispose` | differs on purpose: platform player |

Same logic: about 25 of the 40 shared names, which is well over a third, so the premise holds and items 2-4 were built.

## Differs by accident, and how each was settled (item 4)

1. Windows logged "voice changed mid-read; continuing at chunk N/M in the new voice" in `RestartForVoiceSwapAsync`; Android and iOS had no such line although both have `_log`. Made the same: both mobile readers now write that line (no activity id; their reads carry none).
2. `SkipByAsync` read `_activeRead` under the gate on Android/iOS and with `Volatile.Read` on Windows. Both are correct (the field is written under the gate; a stale read only turns a skip into a no-op). Left as is, written down here: harmless difference, not worth a behaviour change.
3. `BeginRead` builds the `ActiveRead` before the lock on Windows and inside it on Android/iOS. No effect (the object is not shared until assigned). Left as is.
4. Android and iOS check `engine.TryAcquire()` before the `try` that leaves the read; Windows checks it inside. Same outcome (the read is left exactly once on every path). Left as is.

## What was folded into one class

`Sirous.Reading.Application/Reading/SupertonicReadState.cs`: the generation counter and synthesis token (`BeginGeneration`, `IsCurrent`, `InvalidateGeneration` for Stop), the prepare token (`BeginPrepare`, `CancelPrepare`, `CancelPrepareLocked`), its `Gate` (the readers' `_gate`), `Dispose`, and the pure decisions `CanSkip`, `ShouldSwapVoice`, `NeedsOwnEngine` and `RecordChunkDuration` (total newly known). The `ActiveRead` class stays per platform: it holds the platform's own engine type.
