# Slice 567 — Dino: the Windows app writes its purchase trace to a file
**Product:** Dino

*Built 2026-12-10, merged as PR #1828 (f21000b2d, 2026-12-10); the Windows Release build (`Build-TestPackage.ps1 -App dino`) built, the Store build has not been run. Planned 2026-12-09. Slice 514's last check ("read the `product details:` line on a Store-installed Windows build") could not run on the Store build 1.138.0 installed on the owner's PC: the line is never written anywhere.*

**Touches:** `src/Dino/DinoReader.App/Purchases/PurchaseTrace.cs`, `src/Dino/DinoReader.App/Platforms/Windows/**` (trace sink), `tests/Dino/DinoReader.Tests/*PurchaseTrace*Tests.cs`

**Why:** `WindowsPurchases.cs:188` logs `product details: hresult=.. got=N priced=M` through `PurchaseTrace.Line` (`PurchaseTrace.cs:15-16`), which goes to `Debug.WriteLine` (compiled out of Release) and `AppTrace.Line`. On Windows `AppTrace` writes through `RollingFileSystemLog` only when `CrashLog.Writer` is set, and `CrashReporter.cs:62-65` returns early on Windows, so a Store build writes no purchase line. The Store package's LocalState holds only `window-trace.log` (read 2026-12-09).

## Work items
1. [x] On the Windows head, purchase-trace lines go to a small rolling file in the app's LocalState (the same place and size cap as `window-trace.log`), in Release builds too. No personal data beyond what the line already holds.
2. [x] A unit test shows a `PurchaseTrace.Line` call reaches the Windows sink.
3. ~~After release, rerun Slice 514's check on the Store build on the owner's PC: the `product details:` line shows `got=2`.~~ Moved 2026-12-09 (plan-cleanup) to a *Watch* line in `plan.md` *Outstanding work*: it waits on a release reaching the PC, so it is not this slice's work.

*Built:* `src/Dino/DinoReader.App/Platforms/Windows/PurchaseTraceFile.cs` writes `purchase-trace.log` in `FileSystem.AppDataDirectory` (next to `window-trace.log`), keeps the last 200 lines (trimmed on the first write of a run), never throws, and works in Release too. `PurchaseTrace.Line` forwards to it under `#if WINDOWS` through `PurchaseTraceFile.Line(Func<string> dir, tag, message)`. `tests/Dino/DinoReader.Tests/PurchaseTraceFileTests.cs` holds 5 tests.

*Changed while building:* `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` got a Compile link to `PurchaseTraceFile.cs` so the plain net11.0 test project can compile the sink. That file is outside this slice's *Touches* line; the link was needed to compile the sink. The one-line `#if WINDOWS` call in `PurchaseTrace.Line` is covered only by the Windows Release build (it compiles there), not by a unit test.

Reading `purchase-trace.log` on the Store build is covered by the `plan.md` *Watch* line that came from Slice 514's check (work item 3 above); it is not this slice's work.

*From review:*
- review read: `reviews/567-high.md` findings 5/5 "`FileSystem.AppDataDirectory` is read as an argument outside the try/catch"
- review read: `reviews/567-medium.md` findings 3/3 "TrimOnce marks the path trimmed before the read/rewrite succeeds"
- Review 1 (high), 5 nits: #1 (the app data folder was read outside the try/catch) and #2 (work item 2 unmet) fixed; the rest are listed below.
- Skipped #3 (`reviews/567-high.md`): "one shared capped-trace-file helper taking the file name" - reason reconstructed: a nit; `window-trace.log` is in RTST-era Windows code outside this slice's Touches, so the two stay separate.
- Skipped #4 (`reviews/567-high.md`): "write a temp file and `File.Move` with overwrite" - reason reconstructed: a nit; the trim happens once per run on a file of at most a few hundred short lines, same as `window-trace.log`.
- Skipped #5 (`reviews/567-high.md`): "sample or queue writes if a hot loop ever calls it" - reason reconstructed: a nit; purchase lines are few and no hot loop calls them.
- Review 2 (medium), 3 nits, none applied:
- Skipped #1 (`reviews/567-medium.md`): "add to Trimmed only after success" - reason reconstructed: a nit; a locked file at launch loses at most the trim for one run.
- Skipped #2 (`reviews/567-medium.md`): "queue or sample if ever called in a loop" - reason reconstructed: a nit; same as high #5, the lines are few.
- Skipped #3 (`reviews/567-medium.md`): "cap applies only at the first write of a run" - reason reconstructed: a nit about a code comment; the file stays small within a run.

## Review
- `reviews/567-high.md`
- `reviews/567-medium.md`
- `reviews/567-suite.md`

**Plan-cleanup check 2026-12-09:** keep open, nothing built. `origin/main`: `PurchaseTrace.cs` is unchanged since Slice 371 and still only `Debug.WriteLine` + `AppTrace.Line`; `WindowsPurchases.cs:188` still writes the `product details:` line; no code PR for items 1-2; `user-says` found no owner report on this. Own work left: items 1 and 2.
