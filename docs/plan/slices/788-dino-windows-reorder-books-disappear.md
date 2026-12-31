### Slice 788: Dino on Windows: a book moved in reorder mode never disappears

**Product:** Dino

*Built 2026-12-31: PR #2934, waiting for merge.*

*Plan-cleanup check 2026-12-31 (origin/main 4c07268b8): keep open, not started, no claim PR, no outside wait (the picker holds it only behind 771a in the order). Confirmed: the tag `dino-v1.150.16` code lines; `origin/main` still hides the cover (`ShelfReorderView.cs:712`) and shows it again only in `EndDrag` (:932); the owner PC's `shelf-order.json` (5 ids) and log visit 01:39:07 to 01:39:23; no Windows `reorder_*` row in 14 days (Android and iOS have rows; Windows sends other events). Added for Work 3: that visit's session (1.150.16) has sent rows seq 1-5 and 8-12, received 01:38:17 and 01:40:29, none of them a reorder event. Touches corrected: a new event name also needs the Worker's list (`worker/events/dino.ts`) and `UiUsage.cs`, and the VM check lives in `tools/desktop-vm/checks/`.*

**Touches:** `worker/events/dino.ts` (under 10 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 10 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 80 lines), `src/Dino/DinoReader.App/ShelfTileSync.cs` (under 40 lines, only if item 1 points there), `src/Dino/DinoReader.Core/ReorderUsage.cs` (over 20 lines: holds `ShelfCoverGuard`) and `src/Dino/DinoReader.Core/UsageEvent.cs` (under 10 lines), `docs/analytics/events.md` (own rows), `tools/desktop-vm/checks/*reorder*` (one reorder check), `tests/Dino/DinoReader.Tests/*Reorder*` (over 20 lines), `.claude/test-map.json` (under 10 lines: the new test classes in `dino-scanners`), `src/Dino/DinoReader.App/Testing/ReorderLostEndHook.cs` and `ReorderLostEndPlan.cs` (new, test packages only), `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (one line), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 10 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueFile.cs` and `UsageQueueStores.cs` (new), `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UsageQueueFileTests.cs` and `UsageQueueStoreWiringTests.cs` (new), `site/dino/privacy.html` (one phrase), `STORE.md` (one phrase), `.github/workflows/dinoreader.yml`, `tests/Dino/DinoReader.Tests/UsageQueueSenderTests.cs` and `UsageQueueSenderStubs.cs` (new), `worker/events-ui.test.mjs`

**Untried:** the exact drag that loses a book; see Work item 1.

**Analytics:** `reorder_entered`, `reorder_moved`, `reorder_left` must arrive from Windows (none did in 14 days); new `reorder_cover_restored` (no detail, no book): a drag ended without its normal end and the cover had to be shown again.

## Why

Owner, 2026-12-31, on their Windows PC with 1.150.16 (Slice 665 check): "it fucked up. moving them made the bookd disapear!"

## What is known (read 2026-12-31)

- No book is lost: all 5 books are on the owner's disk and `shelf-order.json` holds the same 5 ids. The app log has one reorder visit, 01:39:07 to 01:39:23 UTC: 5 tiles built, 5 at close, moved=True, no error.
- **Not reproduced:** a Release test build of the `dino-v1.150.16` source in the Windows VM kept all 12 books through mouse drags, five moves in a row, early release, Space and arrows, Done and restart. Not tried: Cancel, tab or filter change, touch, a drop outside the window away from the taskbar, the Store build itself, a shelf with bought or downloading books. A drop on the taskbar was inconclusive.
- Likely cause (from code, not proven): `ShelfReorderView.cs:716` (tag `dino-v1.150.16`) sets the dragged cover to Opacity 0 100 ms after the lift, and only `EndDrag` (:951), reached from drop (:84) or `DropCompleted` (:334), shows it again. A Windows drag where neither arrives leaves the cover invisible until the mode closes, and the next drag can hide another.
- Possible cause: after Done, a moved book makes the shelf clear and re-add its tiles (`ShelfTileSync.cs:80-91`), and the Windows grid may not draw them again.
- `origin/main` has no fix. Android and iOS use a touch pan and never set Opacity 0.
- Analytics: Windows sent no reorder event in any version in 14 days, and nothing records a cover that vanished.

## Decisions

- At every moment outside a drag, every book on the shelf is visible in reorder mode and after Done, whatever way the drag ended.

## Work

1. [x] Probe (the smallest run that shows it): the Store build or 1.150.16 in the VM with the ways not tried above, and a test that drops both end events. If the owner says whether it happened during the moves or after Done, start there. *Cloud batch 1 did the test half: `ReorderCoverGuardTests` starts a drag, drops both end events and shows the cover would stay hidden without the guard. First VM run on the old view (2026-12-31): after a drop on another spot, a drop on its own spot, a focus loss, a second drag at once, Done and Cancel every cover was drawn (wanted 2, found 2), so the loss was not reproduced: the VM always delivers Drop and DropCompleted. In that first run the release outside the window was never made, and Esc closed the whole mode before the count (both stages repaired in item 4). Then, on the VM, main's old shelf view plus the test hook of item 4 (not the Store build) lost the cover when the drag's end event was dropped: `788-lost-end` drew 1 of 2 covers, `788-lost-end-second-lift` 0 of 2 in the mode, and both 2 of 2 after Done. Every ordinary drag ending that ran on the old view passed (in the run with the hook the focus-loss stage could not take the focus away). So the owner's exact drag was NOT reproduced.*
2. [x] Fix the cause found. If only the missing end event can be shown, a cover hidden by a drag is shown again when the drag ends in any way (pointer released or lost, window loses focus, next lift, mode closed). *Built (not built here: `ShelfReorderView.cs`, `UiUsage.cs`, the Windows `ReorderNative` P/Invoke; the Core part is tested). Core `ShelfCoverGuard` (in `ReorderUsage.cs`) decides which cover is hidden and what each end does; the view: the delayed hide asks the guard (a serial per lift, so it never hides after its drag ended, also for the same book lifted again), `EndDrag` ends the guard, `Close` and the next `StartDrag` show a hidden cover (`RestoreHiddenCover`), `StopFrames` (the gallery leaves the screen; nothing calls it when the window only loses focus) and a 500 ms Windows watch (no drag-over for 1.5 s and neither mouse button held; it also covers a focus loss) call `AbandonDrag`, which ends the drag as `ShelfDragSession` ends a cancelled one (old order back). A live system drag is never restored: a mouse button is held (either one, so swapped buttons count too) or drag-over keeps coming. Android and iOS (`ReorderTouchPan`) are unchanged (`AbandonDrag` returns at once for a pointer drag). The cause itself is NOT proven: only the missing end event can be shown from the code. `ShelfTileSync.cs:80-91` was read and left unchanged: it clears and re-adds the tiles after Done, and nothing in the code shows a moved tile that stays undrawn there.*
3. [x] Find why Windows sends no reorder events (never sent, or left in the unsent batch) and fix it; add `reorder_cover_restored`, each with a test that it fires. *Likely cause, from code, Microsoft's documented limit and live data: the whole unsent queue was one `Preferences` string, which on Windows is one `ApplicationData.LocalSettings` value, and Microsoft's page says "Each setting can be up to 8K bytes in size" (4,096 characters). A save past it fails, `UsageQueueEdit.SaveOrRollBack` takes the row back out and `EnqueueMany` only writes a Debug line, so the count is lost; its `Seq` was already given in `Stamp`, which would explain the missing seq 6 and 7. 12 realistic counts are 4,324 characters (8,648 bytes; measured by `UsageQueueFileTests`). Live data, 90 days: since 1.149.5.0 none of 43 Windows sends has more than 11 rows, Android goes to 65, so the send at 40 waiting rows was never reached on Windows. This would lose every kind of Windows count late in a visit, not only reorder. The failing save itself was never watched on a PC, so the cause stays "likely". Built: on Windows the queue is a file, `dino.usage.queue.json` in `FileSystem.AppDataDirectory` (`UsageQueueFile.cs`: written to a `.tmp` beside it, then moved over it; a file that cannot be opened throws and is read again later, never treated as an empty queue; a failed save is kept in memory and saved at the next count or flush); `UsageQueueStores` picks it, Android and iOS keep the preference. Upgrade: with no file yet the old preference value is read once and deleted after the first save; an emptied or switched-off queue leaves an empty file, which always beats the old value, so nothing is sent twice or comes back. No new event and no new data. The path to the queue has no platform branch, and sampling and `IsNoise` do not drop reorder rows. What tests show: reorder_entered, reorder_moved, reorder_left and reorder_cover_restored are each sent from the view and `UiUsage` (source wiring tests), the Worker accepts them (C# test reads `worker/events/dino.ts`), and one visit counts one moved and a moved left. `reorder_cover_restored` added: `UsageEventName`, `UiUsage`, `worker/events/dino.ts`, `docs/analytics/events.md`. The Worker-side test for the new name is in `worker/events-ui.test.mjs`. The live data read after the release is under Not yet verified.*
4. [x] A VM check that counts the drawn covers after each way a drag can end, shown to fail on the old code. *`tools/desktop-vm/checks/dino-reorder.ps1` stages `788-drop-other-spot`, `788-drop-own-spot`, `788-release-outside-window`, `788-esc-during-drag`, `788-focus-lost-during-drag`, `788-second-drag-at-once`, `788-done-after-drag`, `788-cancel-after-drag`; each reports wanted and found drawn covers counted from the screen's pixels after a 2.5 s settle. The first VM run on the old view did not fail (item 1), so the loss is made on purpose. Test-package hook `reorder-lost-end.request` (`on` or `off`; `Testing/ReorderLostEndHook.cs`, only with `DINO_TEST_BOOKS`): the view ignores both end events of a system drag and `window-trace.log` gets a line per drag start and per ignored end. New stages `788-lost-end` and `788-lost-end-second-lift` count the covers in the mode and after Done, and stop with CHECK ERROR unless those lines show the drag started and its end was ignored. Repaired: `788-esc-during-drag` counts the shelf when Esc closed the mode, `788-release-outside-window` makes the window smaller first, `788-focus-lost-during-drag` proves the focus left the app, and a stage that could not run fails the check. Old view plus the hook: the two lost-end stages fail (item 1). Fixed build, VM, 2026-12-31 21:45:28Z to 21:50:14Z: exit 0, every 788 stage drew 2 of 2. That run was before main was merged in and before the queue change; the queue file cannot be proven on the VM, because test packages send no counts. Android `reorder-drag` on the S21: PASS, 28 books. Evidence in `D:/ReadTheStupidText-worktrees/reviews/`: `s788-vm-oldhook`, `s788-vm-fixed`, `s788-vm-fixed2`, `s788-vm-fixed3`.*

## Verification

- The VM check of item 4 passes on the fixed build and fails on 1.150.16's code.
- Dino test suite green; reorder on Android (`reorder-drag`) still passes.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/788-high.md`: 2 important, both fixed; 6 small.
- `D:/ReadTheStupidText-worktrees/reviews/788-check.md`: 0 important; 3 small.
- `D:/ReadTheStupidText-worktrees/reviews/788-check2.md`: 0 important; 3 small.
- `D:/ReadTheStupidText-worktrees/reviews/788-queue-high.md`: 2 important, both fixed; 1 small.
- `D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`: 0 important; 5 small.
- `D:/ReadTheStupidText-worktrees/reviews/788-check3.md`: 0 findings (the pass after main was merged in).

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/788-high.md` findings 8/8 "the watch reads the physical left button"
- review read: `D:/ReadTheStupidText-worktrees/reviews/788-check.md` findings 3/3 "the ordinary 788 stages can pass although no system drag started"
- review read: `D:/ReadTheStupidText-worktrees/reviews/788-check2.md` findings 3/3 "the stage does not prove a drag was still live when focus moved"
- review read: `D:/ReadTheStupidText-worktrees/reviews/788-queue-high.md` findings 3/3 "A brief lock on the queue file at its first read deletes every waiting count"
- review read: `D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md` findings 5/5 "A permanently unreadable queue file now stops all counting"
- review read: `D:/ReadTheStupidText-worktrees/reviews/788-check3.md` findings 0/0 "is the union of both parents"
- Applied #1 and #2 of `D:/ReadTheStupidText-worktrees/reviews/788-high.md` (important): either mouse button counts as held; the privacy page and `STORE.md` name `reorder_cover_restored`.
- Applied #3, #5 and #8 of `D:/ReadTheStupidText-worktrees/reviews/788-high.md`: a stage that could not run fails the check; the comments no longer say focus loss ends the drag; Work 3 was unticked until its fix was built.
- Applied #4 of `D:/ReadTheStupidText-worktrees/reviews/788-high.md` in part: the lost-end stages with the test hook fail on the old view. The open part is #1 of `788-check.md`.
- Applied #1 and #2 of `D:/ReadTheStupidText-worktrees/reviews/788-queue-high.md` (important): a locked queue file loses no waiting counts.
- Applied #5 of `D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`: Work 3 and the Touches line of this file now match the code.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/788-high.md`): "is not the shipped view" - `ReorderCoverGuardTests.cs:12`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/788-high.md`): "a next lift after a lost drag keeps the half-moved order" - `ShelfReorderView.cs:704`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/788-check.md`): "the ordinary 788 stages can pass although no system drag started" - `dino-reorder.ps1:461`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/788-check.md`): "does not prove the second lift came before" - `dino-reorder.ps1:429`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/788-check.md`): "a touch or pen drag on Windows may read as no button held" - `ShelfReorderView.cs:1045`; small and unconfirmed, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/788-check2.md`): "the stage does not prove a drag was still live when focus moved" - `dino-reorder.ps1:444`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/788-check2.md`): "Dino Reader is not required to be in front before the focus is moved" - `dino-reorder.ps1:445`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/788-check2.md`): "does not check that Dino Reader came back to the front" - `dino-reorder.ps1:435`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/788-queue-high.md`): "Every Windows count rewrites the whole queue file on the calling thread" - `UsageQueueSender.cs:353`; needs no change, the review measured a median of 2.0 ms and a max of 12 ms at 200 rows.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`): "Closing the app before a failed post-send save is retried resends the batch" - `UsageQueueSender.cs:379`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`): "A count made while the file cannot be read before the first read is dropped" - `UsageQueueSender.cs:164`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`): "delays sending by 5 minutes" - `UsageQueueSender.cs:237`; small, and the repo rule leaves a small finding unfixed in the PR that found it.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/788-queue-check.md`): "A permanently unreadable queue file now stops all counting" - `UsageQueueFile.cs:43`; needs no change, the review says nothing shipped produces that fault.

#### For CLAUDE.md

- On Windows a growing list never goes in one `Preferences` value (one `LocalSettings` value, at most 8K bytes per setting); it goes in a file, as `UsageQueueFile.cs` does. (Slice 788: docs/plan/slices/788-dino-windows-reorder-books-disappear.md)

#### Not yet verified

- [session] After the release, `analytics-query`: a Windows send with more than 11 rows.
- [session] After the release, `analytics-query`: `reorder_*` rows from Windows.
- [session] `reorder_cover_restored` being sent is covered by tests only.
- [session] No iOS build was run.
- [session] Touch or pen dragging on Windows was not tried.

#### Small review findings (not fixed)

- tests/Dino/DinoReader.Tests/ReorderCoverGuardTests.cs:12 the "without the guard" test exercises a toy class written in the test file (reviews/788-high.md #6)
- src/Dino/DinoReader.App/ShelfReorderView.cs:704 a next lift after a lost drag keeps the half-moved order (reviews/788-high.md #7)
- tools/desktop-vm/checks/dino-reorder.ps1:461 the ordinary 788 stages can pass although no system drag started (reviews/788-check.md #1)
- tools/desktop-vm/checks/dino-reorder.ps1:429 `788-lost-end-second-lift` does not prove the second lift came before the 1.5 s cover watch (reviews/788-check.md #2)
- src/Dino/DinoReader.App/ShelfReorderView.cs:1045 not confirmed: a touch or pen drag on Windows may read as no button held (reviews/788-check.md #3)
- tools/desktop-vm/checks/dino-reorder.ps1:444 the focus-loss stage does not prove a drag was still live when focus moved (reviews/788-check2.md #1)
- tools/desktop-vm/checks/dino-reorder.ps1:445 Dino Reader is not required to be in front before the focus is moved (reviews/788-check2.md #2)
- tools/desktop-vm/checks/dino-reorder.ps1:435 `Restore-DinoFocus` does not check that Dino Reader came back to the front (reviews/788-check2.md #3)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:379 closing the app before a failed post-send save is retried resends the batch (reviews/788-queue-check.md #1)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:164 a count made while the file cannot be read before the first read is dropped (reviews/788-queue-check.md #2)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:237 a file locked at the first read, during a flush, delays sending by 5 minutes (reviews/788-queue-check.md #3)

#### Follow-up outside this slice (for housekeeping: needs its own slice)

No plan line on `origin/main` covers this.

- The same Windows limit of 8K bytes per setting threatens `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `Preferences.Default.Set(InstalledKey, found.Serialize())`: estimated full at about 113 book and language pairs, while 29 live books in 4 languages would be 116. The failure is logged and reported, and the next start reads the old list.
- Further off, estimates from code: `SubscriptionStore.cs:311` and `:241`, `GalleryPage.ShelfPreview.cs:110`, `FirstBookPrefetch.cs:241` (no cap), `PackFitCheck.cs:34`, `BookPurchases.cs:33` and `:50`, `PurchaseUsage.cs:110`.
- No risk today: `RemoteConfigClient.cs:342` (352 bytes live).
