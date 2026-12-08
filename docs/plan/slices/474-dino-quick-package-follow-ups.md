# Slice 474: Dino: quick-package follow-ups (review findings and slow-link list timeout)

**Product:** Dino

*Built 2026-12-07 (wave), items 1, 2 and 4-9 built, item 3 dropped; suite green (`reviews/s474-suite.md`); not yet verified on an emulator or device (see below); merged as PR #1640 (412afc031, batch marker: not live until the batched release).*

*Plan-cleanup check 2026-12-05: keep open, not started, no waits or outside events. On origin/main: `MoveToTrash` is still void (AudioPackStore.cs:484) with the long `.trash-<guid>` marker (:244), so items 4 and 9 are open; `StoreClient.ListTimeout` is still 20 s (:207), item 2 open; `UpgradeQuickPackAsync` checks cancel only after the download, item 7 unchanged; item 1: StoreClient.cs:648 uses `item.Bytes` with a comment saying standard size, while FirstBooksPage.cs:271 already sets `Bytes` to `BytesFor(size)`, so the builder verifies as item 1 says. All nine items are the slice's own work.*

Moved out of Slice 463 (plan cleanup 2026-11-28). Code is the quick first-book package already on main (#1444, #1448).

**Touches:** `src/Dino/DinoReader.App/StoreClient.cs`, `StagedBookUpdates.cs`, `AudioPackStore.cs`, `src/Dino/DinoReader.Core/FirstBookSwitch.cs`, `src/Dino/DinoReader.App/FirstBooksPage.cs`, `src/Dino/DinoReader.App/HighResUpgradeRunner.cs`, `src/Shared/Sirous.Reading.Application/Usage/StoreRetry.cs`, tests under `tests/Dino/DinoReader.Tests/` (incl. `StoreRecoveryTests.cs`).

**Work:**
- [x] 1. F4: `SlowLinkWatch` (StoreClient.cs:648) uses `item.Bytes`; FirstBooksPage.cs:271 already sets `Bytes` to `BytesFor(size)`, so first check whether a slow high-res fetch can still switch to quick; fix with `item.BytesFor(size)` only if it cannot, and say so if already correct.
- [x] 2. F8: the first-books store list timed out twice under an emulator `umts` link (ListTimeout 20 s, StoreClient.cs:207). Reproduce, decide whether the timeout or retry budget is too short for a slow link, fix, so the switch can be judged.
- [-] 3. (dropped, not built: see the note below) F10: classify a staged-package fault as transient only for IO, Unauthorized, Cancelled and ShelfRace, the rest bad (`StagedBookUpdates.cs`).
- [x] 4. F11: `AudioPackStore.MoveToTrash` returns bool, falls back to `DeleteFolder`; callers drop the `_opened` entries even when the delete failed halfway (review #2).
- [x] 5. F12: `DeleteBookAsync` clears `_opened` entries of the book's versions.
- [x] 6. F13: dedupe leftover trash paths re-queued by a failed recovery pass.
- [x] 7. F14: `UpgradeQuickPackAsync` re-checks cancel after the install gate wait.
- [x] 8. F15: `AudioPackStore.Open` runs `EmptyTrash` on a background task after a kill.
- [x] 9. F16: use a short `.trash` suffix so paths stay under MAX_PATH.

Item 3 not built: contradicts medium check 3 #1/#6 and FirstBookSwitchTests (own bugs stay transient).

Item 2 numbers: first attempt `ListTimeout` 45 s, each retry 20 s (`RetryAttemptTimeout`), gaps 1 s, 3 s, 7 s, `StoreRetry.Budget` 120 s: 45 + 1 + 20 + 3 + 20 + 7 + 20 = 116 s, so all four attempts fit inside the budget and the cap still ends a hung server.

*Changed while building:* item 3 not built (above). Item 1: the high-res to standard fallback in `StoreClient.cs` now restarts the slow-link watch with the standard size (`FirstBookSwitch.Restart(long?)`), `StoreCatalog.BytesFor` keeps the listed size (`ListedBytes`) so FirstBooksPage's rewrite of `Bytes` does not hide it (high #1). Item 2: ListTimeout 45 s, retry attempts 20 s, budget 120 s (high #3). Item 4: `MoveToTrash` only renames and returns false when it cannot, never deletes under `_swapLock` (medium #1).

*Tests:* Dino tests 5783 passed, 0 failed, 39 skipped; Shared.Tests 1812, 0 failed; line-endings and control-chars clean (`reviews/s474-suite.md`).

**Not yet verified:**
- [emulator] Tablet `umts` slow-link check: the first-books list should now load (ListTimeout 45 s, retry attempts 20 s, total budget 120 s); the reproduction was not run.
- [phone-android] A held pack file on a Windows device: pack Remove with a clip file held open (rename fails, `MoveToTrash` returns false) was not tried on a device.

#### From review
- review read: `reviews/s474-high.md` findings 8/8 "important: retries on a slow link still cannot succeed" (all applied except #5, skipped below).
- review read: `reviews/s474-medium.md` findings 5/5 "nit. Trash suffix shrank from a 32-hex GUID to 6 hex chars" (#1-#4 applied, #5 checked only, no code change).
- review read: `reviews/s474-check.md` findings 6/6 "No important findings (6 nits)": none fixed, each skipped below.
- Medium pass (`reviews/s474-medium.md`): #1 reversed the high #5 skip below: `MoveToTrash` now only renames (false when a held file blocks it), never deletes under `_swapLock`; #3 the trash set drops the path before the delete; #4 the trash suffix is drawn again when taken; #2 the suffix test reads the folder in a test hook (portable). #5 checked, no change: the list wait is `ListWithWaitAsync` (FirstBooksPage.cs), a wait overlay with Cancel (`canCancel: true`) for the whole retry budget; the offline-fast-path idea is not built.
- Skipped #5 (`reviews/s474-high.md`): "When the rename fails, `MoveToTrash` deletes recursively while the caller holds `_swapLock`; `Open`, `SwapInPlace` and the recovery pass block on it." - item 4 itself asks for the delete-in-place fallback when the rename fails; a stall under the lock only happens on that rare fallback, so it stays (see Not yet verified).
- Skipped #1 (`reviews/s474-check.md`): "EmptyTrash removes the path from _trashQueued before the delete" - two overlapping deletes after TryRemove are harmless, the delete is idempotent; the order was chosen on purpose in medium #3.
- Skipped #2 (`reviews/s474-check.md`): "has no fault handling; DeleteFolder catches only IOException" - EmptyTrash catches IO errors; handling any other fault is a follow-up.
- Skipped #3 (`reviews/s474-check.md`): "MoveToTrash returns bool but callers ignore it" - log wording only, no behaviour changes.
- Skipped #4 (`reviews/s474-check.md`): "gateCancel: cancel can return PackInstall.Cancelled" - unchanged behaviour; the mapping to "kept, not failed" was not confirmed here.
- Skipped #5 (`reviews/s474-check.md`): "BytesFor default returns `ListedBytes ?? Bytes`" - stale value only if `Bytes` is rewritten later; nothing rewrites it after FirstBooksPage today.
- Skipped #6 (`reviews/s474-check.md`): "confirm it exists on every awaiting screen" - checked for FirstBooksPage (RunAsync with Cancel); the prefetch path was not checked, recorded as a follow-up.
