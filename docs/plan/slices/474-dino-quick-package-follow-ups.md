# Slice 474: Dino: quick-package follow-ups (review findings and slow-link list timeout)

**Product:** Dino

*In progress (wave 2026-12-07), draft PR. Planned 2026-11-28 by plan-cleanup.*

*Plan-cleanup check 2026-12-05: keep open, not started, no waits or outside events. On origin/main: `MoveToTrash` is still void (AudioPackStore.cs:484) with the long `.trash-<guid>` marker (:244), so items 4 and 9 are open; `StoreClient.ListTimeout` is still 20 s (:207), item 2 open; `UpgradeQuickPackAsync` checks cancel only after the download, item 7 unchanged; item 1: StoreClient.cs:648 uses `item.Bytes` with a comment saying standard size, while FirstBooksPage.cs:271 already sets `Bytes` to `BytesFor(size)`, so the builder verifies as item 1 says. All nine items are the slice's own work.*

Moved out of Slice 463 (plan cleanup 2026-11-28). Code is the quick first-book package already on main (#1444, #1448).

**Touches:** `src/Dino/DinoReader.App/StoreClient.cs`, `StagedBookUpdates.cs`, `AudioPackStore.cs`, `src/Dino/DinoReader.Core/FirstBookSwitch.cs`, `src/Dino/DinoReader.App/FirstBooksPage.cs`, `src/Dino/DinoReader.App/HighResUpgradeRunner.cs`, tests under `tests/Dino/DinoReader.Tests/`.

**Work:**
- [ ] 1. F4: `SlowLinkWatch` (StoreClient.cs:648) uses `item.Bytes`; FirstBooksPage.cs:271 already sets `Bytes` to `BytesFor(size)`, so first check whether a slow high-res fetch can still switch to quick; fix with `item.BytesFor(size)` only if it cannot, and say so if already correct.
- [ ] 2. F8: the first-books store list timed out twice under an emulator `umts` link (ListTimeout 20 s, StoreClient.cs:207). Reproduce, decide whether the timeout or retry budget is too short for a slow link, fix, so the switch can be judged.
- [ ] 3. F10: classify a staged-package fault as transient only for IO, Unauthorized, Cancelled and ShelfRace, the rest bad (`StagedBookUpdates.cs`).
- [ ] 4. F11: `AudioPackStore.MoveToTrash` returns bool, falls back to `DeleteFolder`, drops `_opened` only on success.
- [ ] 5. F12: `DeleteBookAsync` clears `_opened` entries of the book's versions.
- [ ] 6. F13: dedupe leftover trash paths re-queued by a failed recovery pass.
- [ ] 7. F14: `UpgradeQuickPackAsync` re-checks cancel after the install gate wait.
- [ ] 8. F15: `AudioPackStore.Open` runs `EmptyTrash` on a background task after a kill.
- [ ] 9. F16: use a short `.trash` suffix so paths stay under MAX_PATH.
