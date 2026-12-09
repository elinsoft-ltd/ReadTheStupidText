# Slice 567 — Dino: the Windows app writes its purchase trace to a file
**Product:** Dino

*Planned 2026-12-09. Slice 514's last check ("read the `product details:` line on a Store-installed Windows build") could not run on the Store build 1.138.0 installed on the owner's PC: the line is never written anywhere.*

**Touches:** `src/Dino/DinoReader.App/Purchases/PurchaseTrace.cs`, `src/Dino/DinoReader.App/Platforms/Windows/**` (trace sink), `tests/Dino/DinoReader.Tests/*PurchaseTrace*Tests.cs`

**Why:** `WindowsPurchases.cs:188` logs `product details: hresult=.. got=N priced=M` through `PurchaseTrace.Line` (`PurchaseTrace.cs:15-16`), which goes to `Debug.WriteLine` (compiled out of Release) and `AppTrace.Line`. On Windows `AppTrace` writes through `RollingFileSystemLog` only when `CrashLog.Writer` is set, and `CrashReporter.cs:62-65` returns early on Windows, so a Store build writes no purchase line. The Store package's LocalState holds only `window-trace.log` (read 2026-12-09).

## Work items
1. [ ] On the Windows head, purchase-trace lines go to a small rolling file in the app's LocalState (the same place and size cap as `window-trace.log`), in Release builds too. No personal data beyond what the line already holds.
2. [ ] A unit test shows a `PurchaseTrace.Line` call reaches the Windows sink.
3. ~~After release, rerun Slice 514's check on the Store build on the owner's PC: the `product details:` line shows `got=2`.~~ Moved 2026-12-09 (plan-cleanup) to a *Watch* line in `plan.md` *Outstanding work*: it waits on a release reaching the PC, so it is not this slice's work.

**Plan-cleanup check 2026-12-09:** keep open, nothing built. `origin/main`: `PurchaseTrace.cs` is unchanged since Slice 371 and still only `Debug.WriteLine` + `AppTrace.Line`; `WindowsPurchases.cs:188` still writes the `product details:` line; no code PR for items 1-2; `user-says` found no owner report on this. Own work left: items 1 and 2.
