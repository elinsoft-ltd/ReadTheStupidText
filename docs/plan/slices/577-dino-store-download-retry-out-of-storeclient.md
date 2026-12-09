# Slice 577 — Dino: the store download's stalled-part, wrong-size and purchase-lag retry out of StoreClient, with tests
**Product:** Dino

*Planned 2026-12-09 by the plan cleanup (follow-up of Slice 555).*

Follow-up to Slice 555 item 4, which moved only the outer download sequence (`StoreDownloadRun`). Move the purchase-lag retry, the stalled-part handling and the wrong-size check from `StoreClient` into pure Core code that takes a fake fetch, with unit tests for offline, a stalled part, a wrong size and a retry that succeeds. No behaviour change.

**Touches:** `src/Dino/DinoReader.App/StoreClient.cs`, `src/Dino/DinoReader.Core/StoreDownloadRun.cs`, `tests/Dino/DinoReader.Tests/StoreDownloadRunTests.cs`
