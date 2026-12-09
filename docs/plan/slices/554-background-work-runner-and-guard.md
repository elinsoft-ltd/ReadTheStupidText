### Slice 554 — One tracked runner for background work, and a guard that only goes down
**Product:** Shared

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Shared/Sirous.Reading.Application/BackgroundWork.cs` (new), `tests/Shared/Shared.Tests/BackgroundWorkTests.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardTests.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardScanner.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new), `src/Dino/DinoReader.App/App.xaml.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`, `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** Background work is started by hand all over the app: `async void` (StorePage 14, ReadingPage 10, GalleryPage 10, BackupPage 6) and discarded tasks `_ = ...` (GalleryPage 16, ReadingPage 12, RecordPage 11, App.xaml.cs 11, CrashReporter 7). There is no helper (no FireAndForget or task tracker on origin/main; the nearest are Core's `BackgroundQueue` and the App's `BusyGuard`). A failure in such a task is lost, and order between tasks is by luck: the Android chunk-skip bug (note 2026-10-24) and the Slice 262 redesign were this kind.

**Design.**
- `BackgroundWork.Run(area, Func<Task>)`: runs the task, reports a failure as a fallback with its `FallbackArea`, and keeps the running tasks so a test (and a page that is leaving) can wait for them.
- `AsyncGuardTests`, modelled on `FallbackGuardTests` and `FallbackGuardScanner`: counts `async void` and discarded tasks per file in `src/Dino` and `src/Shared`, against a baseline file of `<path> <count>` lines whose counts may only go down. An `async void` that only awaits `BackgroundWork.Run` or is marked `// event-handler: <reason>` is not counted.

**Work.**
- [ ] 1. The guard and its baseline, written from today's counts. No app code changes; the test passes.
- [ ] 2. `BackgroundWork` with unit tests: a failure is reported once with its area, a cancel is not a failure, `WhenIdleAsync` waits for all.
- [ ] 3. Convert `App.xaml.cs` and `CrashReporter.cs` (not page files, so no clash with the page slices), lowering their baseline lines.
- [ ] 4. Write into this slice file the two lines the index pass lifts into the root `CLAUDE.md` *Tests* section: new background work goes through `BackgroundWork.Run`; the baseline may only go down.

The pages are converted by the slices that already open them (552, 555, 556, 557); each lowers its own baseline lines.

**Verification.** `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`; adding one `_ = Task.Run(...)` to any file under `src/Dino` makes `AsyncGuardTests` fail (tried once, then removed); Dino start-up flow on the Android emulator and the iOS simulator.
