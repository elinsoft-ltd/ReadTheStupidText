# Slice 577 — Dino: the store download's stalled-part, wrong-size and purchase-lag retry out of StoreClient, with tests
**Product:** Dino

*Built 2026-12-10, merged as PR #1794 (a43fc6beb); not yet run on a device.*

Follow-up to Slice 555 item 4, which moved only the outer download sequence (`StoreDownloadRun`). Move the purchase-lag retry, the stalled-part handling and the wrong-size check from `StoreClient` into pure Core code that takes a fake fetch, with unit tests for offline, a stalled part, a wrong size and a retry that succeeds. No behaviour change.

**Touches:** `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.Core/StoreDownloadRun.cs`, `src/Dino/DinoReader.Core/StoreBodyReader.cs` (new), `src/Dino/DinoReader.Core/PurchaseLagRetry.cs` (moved here from `src/Dino/DinoReader.App/Purchases/PurchaseLagRetry.cs`, deleted), `tests/Dino/DinoReader.Tests/StoreDownloadRunTests.cs`, `tests/Dino/DinoReader.Tests/StoreBodyReaderTests.cs` (new), `tests/Dino/DinoReader.Tests/PurchaseLagRetryTests.cs`, `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`

#### Work items
- [x] `src/Dino/DinoReader.Core/StoreBodyReader.cs` (new): the stall-timer / cap read loop, `CopyAsync` and `ReadTextAsync`; `StoreClient` calls it.
- [x] `PurchaseLagRetry` moved to `src/Dino/DinoReader.Core/PurchaseLagRetry.cs` (the App copy is deleted).
- [x] `StoreDownloadRun` gained `StallTimeout`, `IsStall` and `ThrowIfOverCap`; `StoreClient` uses them.
- [x] New `tests/Dino/DinoReader.Tests/StoreBodyReaderTests.cs`: stall mid-body, slow-but-moving, caller cancel, over cap, exactly at cap, oversized list, offline, lag retry succeeds.

*Checks:* DinoReader.Tests 6087 passed / 0 failed / 41 skipped; Shared.Tests 1865 passed; Windows Release build exit 0.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s577-high.md findings 7/7 "Fix: move the read/write/reset-stall-timer/cap loop into Core behind a stream or fake-fetch seam"
- High pass: 1 important and 6 nits, all 7 fixed (the important one by moving the read loop into `StoreBodyReader`).
- review read: D:/ReadTheStupidText-worktrees/reviews/s577-medium.md findings 4/4 "Timing-dependent tests (60 ms gaps under a 300 ms stall timeout"
- Skipped #1 (`reviews/s577-medium.md`): "Test helper `CopyWithStallTimerAsync` re-implements that wiring" - test-quality nit, no behaviour change.
- Skipped #2 (`reviews/s577-medium.md`): "can flake on a loaded CI runner" - test-quality nit, margins left as they are.
- Skipped #3 (`reviews/s577-medium.md`): "does not exercise the real StoreClient lag predicate" - test-quality nit, the real predicate sits in the App.
- Skipped #4 (`reviews/s577-medium.md`): "Minor layering smell." - style nit, no behaviour change.

#### Not yet verified
- A device store download on the S21 (a first-book download and a paid-book download) after the read-loop move; not run in this session, a later device check run owns it.
