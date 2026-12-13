### Slice 554 — One tracked runner for background work, and a guard that only goes down
**Product:** Shared

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Built 2026-12-09, merged as PR #1739 (22b52ba27); the three device checks are in docs/plan/unverified.md. Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Shared/Sirous.Reading.Application/BackgroundWork.cs` (new), `tests/Shared/Shared.Tests/BackgroundWorkTests.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardTests.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardScanner.cs` (new), `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new), `src/Dino/DinoReader.App/App.xaml.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs`, `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** Background work is started by hand all over the app: `async void` (StorePage 14, ReadingPage 10, GalleryPage 10, BackupPage 6) and discarded tasks `_ = ...` (GalleryPage 16, ReadingPage 12, RecordPage 11, App.xaml.cs 11, CrashReporter 7). There is no helper (no FireAndForget or task tracker on origin/main; the nearest are Core's `BackgroundQueue` and the App's `BusyGuard`). A failure in such a task is lost, and order between tasks is by luck: the Android chunk-skip bug (note 2026-10-24) and the Slice 262 redesign were this kind.

**Design.**
- `BackgroundWork.Run(area, Func<Task>)`: runs the task, reports a failure as a fallback with its `FallbackArea`, and keeps the running tasks so a test (and a page that is leaving) can wait for them.
- `AsyncGuardTests`, modelled on `FallbackGuardTests` and `FallbackGuardScanner`: counts `async void` and discarded tasks per file in `src/Dino` and `src/Shared`, against a baseline file of `<path> <count>` lines whose counts may only go down. An `async void` that only awaits `BackgroundWork.Run` or is marked `// event-handler: <reason>` is not counted.

**Work.**
- [x] 1. The guard and its baseline, written from today's counts. No app code changes; the test passes.
- [x] 2. `BackgroundWork` with unit tests: a failure is reported once with its area, a cancel is not a failure, `WhenIdleAsync` waits for all.
- [x] 3. Convert `App.xaml.cs` and `CrashReporter.cs` (not page files, so no clash with the page slices), lowering their baseline lines.
- [x] 4. Write into this slice file the two lines the index pass lifts into the root `CLAUDE.md` *Tests* section: new background work goes through `BackgroundWork.Run`; the baseline may only go down.

**Lines for the root `CLAUDE.md` *Tests* section (item 4; the index pass lifts them):**
- New background work (a task nobody awaits) goes through `BackgroundWork.Run(area, work, reason)` in `Sirous.Reading.Application`: a failure is reported once as a fallback with its area and reason, a cancel is not a failure, `BackgroundWork.WhenIdleAsync()` waits for all. `async void` is for event handlers only, marked `// event-handler: <reason>`. (Slice 554: docs/plan/slices/554-background-work-runner-and-guard.md)
- `AsyncGuardTests` counts hand-started background work (`async void`, `_ = ...Async(...)`, `_ = Task.Run(...)`) per file in `src/Dino` and `src/Shared` against `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt`; a count may only go down: lower only the file you converted, never regenerate the whole file. (Slice 554)

**Built notes (2026-12-09).** `Run` takes a third argument, the `FallbackReason` (the closed reason list is shared with the Worker, so a new generic reason is a separate change). The converted App and CrashReporter calls use the nearest existing reasons (`Ui/tap_failed`, `Config/config_default`, `Store/update_check_failed`, `Pack/pack_sync_failed`); a dedicated `background_failed` reason needs the Worker's `FALLBACK_REASONS` and its comparing tests, outside this slice's Touches. `BackgroundWork.UseSink` is set once in `DinoApp`'s constructor.

The pages are converted by the slices that already open them (552, 555, 556, 557); each lowers its own baseline lines.

**Verification.** `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj`; adding one `_ = Task.Run(...)` to any file under `src/Dino` makes `AsyncGuardTests` fail (tried once, then removed); Dino start-up flow on the Android emulator and the iOS simulator.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s554-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\s554-medium.md`
- Suite: `D:\ReadTheStupidText-worktrees\reviews\s554-suite.md` (Shared.Tests 1843 pass; DinoReader.Tests 5810 pass, 39 skipped)

#### From review

- review read: `reviews/s554-high.md` findings 8/8 "The three CrashReporter conversions run before `BackgroundWork.UseSink` is called, so a failure is not reported."
- review read: `reviews/s554-medium.md` findings 3/3 "DiscardedTask regex also matches `_ = await FooAsync(...)`, where nothing keeps running."
- Findings #1-#4 of `reviews/s554-high.md` were fixed by the fixer; every other finding of both files has its line below.
- Skipped #5 (`reviews/s554-high.md`): "src/Dino/DinoReader.App/App.xaml.cs:150, nit. Every converted call is reported under an existing but wrong fallback reason: UI navigation and close-pages work becomes `Ui/tap_failed`; usage flush and crash-reporter tasks become `Config/config_default`." - a `background_failed` reason needs the Worker's `FALLBACK_REASONS`, outside this slice's Touches; already recorded in the built notes.
- Skipped #6 (`reviews/s554-high.md`): "tests/Shared/Shared.Tests/AsyncGuardScanner.cs:20, nit. The guard recognises only a literal `async void` declaration." - the spec counts `async void` only; async lambdas on page files are converted by the page slices, and widening the guard now would reset every baseline.
- Skipped #7 (`reviews/s554-high.md`): "tests/Shared/Shared.Tests/AsyncGuardScanner.cs:24, nit. The discard regex knows only `*Async(` names and `Task.Run|Delay|Factory`; it misses `_ = x.ContinueWith(...)` or a `Task`-returning call not named `...Async`, and it matches `_ = await FooAsync()` (an awaited discard, not background work)." - a name heuristic, kept simple on purpose; no such awaited discard exists in src today, so a baseline would not change.
- Skipped #8 (`reviews/s554-high.md`): "tests/Shared/Shared.Tests/AsyncGuardTests.cs:164, nit. `ReadBaseline` does `text[..space]` with `space == -1` and `int.Parse` with no check; a baseline line with no count, or a merge-conflict marker, throws `ArgumentOutOfRangeException` or `FormatException` from `ReadBaseline` instead of naming the bad line." - the test fails either way on a broken baseline; message wording only.
- Skipped #1 (`reviews/s554-medium.md`): "Unrelated background jobs (usage flush, launch count, resume refresh, crash upload) all report FallbackArea.Config / FallbackReason.ConfigDefault." - a distinct reason needs the Worker's `FALLBACK_REASONS`, outside this slice's Touches; already recorded in the built notes.
- Skipped #2 (`reviews/s554-medium.md`): "DiscardedTask regex also matches `_ = await FooAsync(...)`, where nothing keeps running." - the spec counts discards and the baseline comes from the scan; no awaited discard exists in src today.
- Skipped #3 (`reviews/s554-medium.md`): "Run (no token) treats every OperationCanceledException that is not a timeout as a silent cancel; RunCancellable reports a cancel as failure if its own token was not cancelled." - a bare cancel (no token, not a timeout) is not a failure, so `Run` logs it and records no fallback; `RunCancellable` differs because its own token's cancel is the expected one.

#### Not yet verified

- [x] (moved to docs/plan/unverified.md) Device 2026-12-09, Android emulator: `dino-redesign-shelf` PASS. `crash-report-reaches-stub` FAILED twice (`reviews/s554-flows.log`, `reviews/s554-flows-crash-rerun.log`): Maestro's crash watch (`run-flows.ps1`, `Find-AppCrashLines` in `tools/emulator/speed.ps1`) kills the run at the flow's deliberate `crash-test kind=managed` crash. The diff does not touch the crash trigger (`CrashTestHook`) and the harness has no allowance for a deliberate crash. Whether `main` passes this flow is unproven (not run on a main build). The S21 lease was held by another run.
- [x] (moved to docs/plan/unverified.md) Dino start-up on the iOS simulator not run.
- [x] (moved to docs/plan/unverified.md) Dino start-up on the S21 not run.
- The break-once trial (adding `_ = Task.Run` to `SettingsPage` made `AsyncGuardTests` fail, then removed) was done by the implementer, not an independent run.

#### Outstanding work / follow-ups

- A dedicated `FallbackArea` reason for background failures: `BackgroundWork.Run` takes a reason argument and the converted calls reuse existing reasons today; a `background_failed` reason needs the Worker's `FALLBACK_REASONS` and its comparing tests.
- [ ] Live check 2026-12-13: `crash-report-reaches-stub` still fails on the emulator (557d1ef18): the crash watch (`Find-AppCrashLines`, `tools/emulator/speed.ps1`) ends the run at the deliberate `crash-test kind=managed` crash. The harness needs an allowance for it.
