### Slice 753 — Dino: shelf covers go out of line and touch after the list changes
**Product:** Dino

*Built 2026-12-29, PR #2735: the fix works on the S21 and the Android emulator; the corrected reorder step on the iPhone simulator (item 3) is still waiting.*

*Cleanup check 2026-12-26 (origin/main 307dd3b17): keep open, items 1 to 4 are not built (no `ShelfSpacingRefresh.cs`, no `dino-shelf-columns.yaml`, no remote branch named for 753). The picker holds it only for its place in the order (behind 701f).*

*Cleanup check 2026-12-27 (origin/main c7438ef5a): keep open, items 1 to 4 are still not built (no `ShelfSpacingRefresh.cs`, no `InvalidateItemDecorations` in `src/`, no `dino-shelf-columns.yaml`, no remote branch or build PR for 753; only the plan PR #2592). The code the likely cause names is unchanged (`InsertNew` at `ShelfTileSync.cs` line 156, `ApplyShelfEdit` at `GalleryPage.xaml.cs` line 948, MAUI 11.0.20), and there is still no test hook that removes a book. The picker holds it only for its place in the order (behind 698c), not for a wait.*

**Untried:** on Android, that asking the shelf list to recompute its item spacing (`InvalidateItemDecorations`) after an in-place change puts every cover back in its column; tried on 2026-12-29 (S21 and emulator), it works.

**Analytics:** none: layout repair only, nothing new to see or tap.

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/ShelfSpacingRefresh.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/ShelfNativeList.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/ShelfColumnsCheck.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfColumnsCheckTests.cs` (new) (over 20 lines), `.maestro/dino/dino-shelf-columns.yaml` (new) (over 20 lines)

**What was seen.** S21 (1080 px wide), store app 1.149.13, 2026-12-26 01:31Z, My stories with 2 columns, right after The Bremen Town Musicians was added from the Store in the same app run:

- Row 1: covers at x 42-522 and 540-1020, an 18 px gap.
- Row 2 (Goldilocks, The Gingerbread Man): 60-540 and 540-1020, no gap, starting 18 px further right.
- Row 3: as row 2.

**Likely cause (read in the code and MAUI 11.0.20 source; reproduced on 2026-12-29, see item 1).** A new book is inserted at the top of the bound list in place (`InsertNew` in `ShelfTileSync.cs` about line 156, called through `ApplyShelfEdit` in `GalleryPage.xaml.cs` about line 952). Android's `SpacingItemDecoration` gives each tile an inset by its column, and nothing recomputes the insets on an add or a remove, so a tile that changes column keeps the old one's. The numbers fit: 18 px is half the 12 dp gap at 3x.

- Removing a book (`RemoveAt`) is likely affected the same way. A reorder rebuilds the list (Clear and Add), so it is likely not; it is checked all the same.
- iOS uses `CollectionViewHandler2`, which sets spacing on the whole row group, so the fault is not expected there (inferred).
- The shelf is also the grown-ups' Books tab. The same applies wherever it has 3 or more columns (landscape, tablet, unfolded).
- The Store's All books list gets a new list on each change, so it is not expected to show this.

**Work items**

1. [x] Probe: a scripted reproduction on Android. Start with at least 5 books on a 2-column shelf, add one (`import-test-book`, after confirming it takes the same in-place insert as a Store add, else add from the Store) and read every cover's bounds (`uiautomator dump`, or a Debug log marker that also works on iOS). It must fail before the fix. Then try `InvalidateItemDecorations` and write both results here. If the fault does not show, or the cause is another, stop and correct this file before building.
   - Result 2026-12-29: with the fix switched off (`SPACING=off`) the fault shows, with it on it does not. Off, S21 (at f13428754, `reviews/s753-runB-logcat.txt`): upright start, add, remove and reorder failed (gap 6 or 0 dp, wanted 12), sideways add 9.3, remove and reorder 18.7 (wanted 14). Off, emulator (`reviews/s753-emulator-fix-off.log`): upright start 7.2, add 7.2, remove 0 (wanted 14), sideways add 11, remove 18.3 (wanted 14); both reorder reads and landscape-start ok. The proof on the unfixed app is this switch-off run, not a build of `main` (the hooks do not exist there).
2. [x] Android: after every change to the shelf list (add, remove, replace a tile, reorder) every cover sits in its column, with the same left edge in every row and the same gap between columns.
   - Result 2026-12-29, fix on: S21 PASS, all 8 reads ok in 308 s (upright covers at 0 and 172 dp, width 160, gap 12, 3 rows; sideways at 0, 148 and 296, width 134, gap 14, 2 rows; `reviews/s753-recheck-phone.log`). Emulator PASS, all 8 ok in 303 s (upright 0 and 197 dp, gap 14; sideways 4 columns at 0, 151.2, 303.2, 454.5; `reviews/s753-recheck-emulator-2.log`). `shelf-reorder-move moved` (1 to 1, then 1 to 4) in both orientations on both.
3. [ ] iOS: run the same steps on the simulator (`dinoreader-ios-sim.yml`). Fix it if it shows there, or record that it does not, with the bounds read.
   - 2026-12-29, queue #105, [run 52463341138](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52463341138) at f13428754: the flow passed (453 s) and the log holds all 8 `HOOK shelf-columns ok` lines, none failed, with no iOS code added to the fix. Two gaps: `HOOK shelf-reorder-move moved` is missing in that log (the old reorder step, corrected later), so the reorder read proves nothing on iOS; the exact cover positions are not in the job log, only the verdicts. Queue #111 runs the corrected flow at d510bb7e: waiting when this was written.
4. [x] The flow covers add, remove and reorder, and compares the bounds of all covers after each. No Debug hook for removing a book was found: add one, or drive the book's own Remove.
   - Result: `dino-shelf-columns.yaml` does add, remove and reorder in both orientations and compares all covers after each; the hook for removing a book is `shelf-remove`. Run on the S21 and the emulator 2026-12-29 (item 2).

**Verification**

- `node .github/scripts/test-map.mjs run`.
- Android (emulator, then the S21): `dino-shelf-columns` fails on `main` and passes on the branch, in portrait and in landscape.
- iOS (simulator): the same flow's bounds are in line after add, remove and reorder.

**Built (cloud batch 1, code only, nothing built or run here).** Items 1 to 4 stay unticked: each is *code in, not run* (item 1's probe, item 2's device result and item 3's simulator run are the PC's). (As of batch 1; the ticks above are later.)

- `Platforms/Android/ShelfSpacingRefresh.cs`: `Request(list)` posts `RecyclerView.InvalidateItemDecorations()` on the list's own queue (after the adapter's change from the same call is dispatched); nothing with no handler, a zero native handle or a view that is no longer attached. A Debug-only `Enabled` switch (default true, this process only, absent in Release).
- `GalleryPage.ApplyShelfEdit` calls it after `_tileSync.Apply` for every result kind except `Keep` (`Edit` = removes and inserts, `Reset` = clear and add; `Keep` moves no tile, a replaced tile keeps its cell). Every edit of `_items` goes through `ApplyShelfEdit` (grep: the page only reads `_items` elsewhere), so an add, a remove, a swap and a saved reorder (`DoneReorderAsync` -> `RefreshShelfAsync`) are all covered. `#if ANDROID` only.
- Debug hooks in `Testing/DinoTestCommands.cs` (Android and iOS alike): `shelf-columns label=<step> tiles=any|up|down|same`, `shelf-remove from=<slot>`, `shelf-spacing mode=on|off` (Android; a no-op ok on iOS). The native frames are read in the same file (`NativeCoverFrames`: RecyclerView children on Android in dp; UICollectionView visible cells on iOS in points). The verdict rule is `JudgeShelfColumns` (pure, `internal static`): two rows or more, one width, one left edge per column (a last row that is not full holds the first columns, in right-to-left the last ones), one gap, all within 1 dp. The read waits (6 s at most) for the tile count and two equal reads, 200 ms apart; a read that never settles fails.
- Flow `.maestro/dino/dino-shelf-columns.yaml` (one file for both platforms, as `subscription-big-shelf.yaml`: Android launch arguments, iOS `helpers/ios-hook.yaml`): `big-shelf tiles=8` (12 books or so, needs `fake-purchases` and `fake-subscription` as in that flow), then `step=start`, `add`, `remove`, `reorder`, rotate, then `landscape-start`, `landscape-add`, `landscape-remove`, `landscape-reorder`; each step has its own `# expect-log: HOOK shelf-columns ok step=<label>` and `# expect-no-log: HOOK shelf-columns failed` fails the run on any bad verdict. `maestro test -e SPACING=off` turns the fix off.
- No new launch key: `label`, `tiles`, `from`, `to`, `mode` and `id` are in `AppLaunchKeys` already (`tiles` carries a word here, not a number: a `+` in an iOS URL is a space).

**Read in the source, not proved.**

- MAUI's Android `SpacingItemDecoration.GetItemOffsets` (read on the `main` branch of dotnet/maui on 2026-12-29; then read at tag 11.0.20, commit 85a476d9: `SpacingItemDecoration.cs` lines 84-85, 110 and 147-148 do what is described here; `AdapterNotifier.cs:49-61` (insert, remove) never calls `InvalidateItemDecorations`; `MauiRecyclerView.cs:335` calls it only on a layout-direction change. So the likely cause is confirmed, and the device runs above show it) gives every cell `HorizontalOffset` on both sides, then replaces the sides with `GetCrossAxisOffsets(HorizontalOffset * 2, spanIndex, spanSize, spanCount)`: the start inset is `spacing * spanIndex / spanCount`, the end inset is what is left. So an inset depends on the cell's column (`spanIndex`), and a cell that moves column needs its insets asked again. That fits the 18 px seen (half the 12 dp gap at 3x) and a row 2 that starts 18 px right of row 1.
- AndroidX `RecyclerView.invalidateItemDecorations()` marks every child's `LayoutParams.mInsetsDirty` and requests a layout (documented: "re-query decoration offsets"; it does nothing when the list has no decoration, and MAUI adds this one for a grid). An adapter insert or remove does not mark the insets of the cells that stay, which is the fault's likely cause. Whether the call has to wait until the adapter's change is dispatched: the refresh is posted to the list's queue so that it runs after the change made in the same call; a layout that runs after it measures with the dirty flag set. Seen working on the S21 and the emulator on 2026-12-29 (items 1 and 2).
- iOS: MAUI's `CollectionViewHandler2` lays the grid out with `UICollectionViewCompositionalLayout` and sets the spacing on the whole group (the inter-item and inter-group spacing, no per-cell inset), so a cell that changes column gets the group's spacing again with the next layout pass. This is inferred (not the 11.0.20 source, not run): nothing is added for iOS, and the simulator run of the flow reads the frames (item 3).
- `import-test-book id=thanks-book` takes the same in-place insert as a Store Get: `ImportTestBookAsync` (`Testing/DinoTestCommands.FirstBooks.cs` line 19) -> `TestBooks.Start` -> `store.DownloadAsync` (`Testing/TestStore.Books.cs` line 73) -> `StoreClient.DownloadAsync` raises `LibraryChanged` on `DownloadOutcome.Done` (`StoreClient.cs` line 569-571, the same call a Store Get makes) -> `GalleryPage.OnLibraryChanged` (`GalleryPage.xaml.cs` line 634) -> `RefreshShelfAsync` -> `ApplyShelfEdit`. The thanks book has a book id of its own (`7ba11686000000000000000000000001`), so it is a new tile at the top, not a replacement.
- Removing: `shelf-remove from=<slot>` calls `StoreClient.RemoveFromShelfAsync(<book source id>)` (`StoreClient.cs` line 1109: the library delete, then `LibraryChanged`), which ends in the same refresh as the book's own Remove (`RemoveBookAsync` -> `RefreshShelfAsync`, `GalleryPage.xaml.cs` line 2395). It does not drive the confirm alert or `StoryActions.TryDeleteAsync`; the hook is the shelf's half of a Remove.
- Reordering: `DebugReorderMove` (hook `shelf-reorder-move`) opens the mode and moves a book; Done runs `DoneReorderAsync` -> `TrySaveOrderAsync` -> `CloseReorder` -> `RefreshShelfAsync` (`GalleryPage.xaml.cs` about line 1736-1745), so a saved reorder reaches the shelf list as a `Reset` (clear and add) through `ApplyShelfEdit`, covered by the refresh.

**Scope.** In batch 1 `cloud-touches.mjs` reported every path outside this slice's own Touches as claimed by #2732 (Slice 760). In batch 3 it was run again for `src/Dino/DinoReader.Core/ShelfColumnsCheck.cs`, `tests/Dino/DinoReader.Tests/ShelfColumnsCheckTests.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs` and `src/Dino/DinoReader.App/Testing/ShelfNativeList.cs`: all free, so all four are on the Touches line. `ShelfScroller.cs` is not edited and a separate `ios-shelf-columns.yaml` is not needed (the one flow runs on both). The product code (`GalleryPage.xaml.cs`, `ShelfSpacingRefresh.cs`) does not change in batch 3.

**Batch 2 (PC): Android Debug and the Windows Release package compile; the flow did not parse on the emulator or the S21, so nothing was checked on a device; lint-flows.ps1 passed the file that Maestro refused.** (Batch 3 fixes follow.)

**Batch 2 (PC), second pass, at f13428754 (seen results).**

- S21, fix switched off: the fault shows. Upright start, add, remove and reorder reads FAILED (gap 6 or 0 dp, wanted 12; row 1 starts at 0 and 166 dp, row 2 at 6 and 166); sideways start ok, add FAILED (gap 9.3, wanted 14), remove and reorder FAILED (18.7).
- S21, fix on: all 8 shelf-columns reads ok (upright 2 columns at 0 and 172 dp, gap 12; sideways 3 columns at 0, 148 and 296 dp, gap 14).
- Android emulator, fix on: all 8 reads ok (upright 2 columns at 0 and 197 dp, gap 14; sideways 4 columns).
- Both runs with the fix on still FAILED as flows, only because `HOOK shelf-reorder-move moved` never appeared: the hook logged `HOOK shelf-reorder-move failed not in grown-up mode or position out of range` in both orientations, so the two reorder reads prove nothing yet.
- Cause (read in code, batch 3-2): the flow sent `from=1 to=4` in one go; `GalleryPage.DebugReorderMove` opens the mode and calls `ShelfReorderView.DebugMove` at once, and `DebugMove` refuses a real move while `IsBuilding` (`_pending` or `_build` set). A move onto its own place is allowed then.
- Fix (flow only, batch 3-2): in both orientations and on both platforms the flow first sends `from=1 to=1` (opens the mode), waits for `ReorderDone`, waits 8 s (the view finishes building), sends `from=1 to=4` (the mode is open, `OpenReorder` returns at once on `_reorder.IsVisible`, so nothing is closed or rebuilt), waits 3 s, taps `ReorderDone`. Header `# expect-no-log: HOOK shelf-reorder-move failed` added (an opening move also logs `moved`). The header and SPACING comments no longer say the fault shows at step=add. The file parses with `yaml.safe_load_all`; every new command has the form already used in the file. Not run on a device; the PC rechecks.

**Built (cloud batch 3, code only; the MAUI app was not built here, the Core class and its tests were).**

- The flow: the `evalScript` value at line 68 is now in double quotes (the unquoted value held `: `, which Maestro refused at `:68:77`). The file parses with `yaml.safe_load_all` (two documents: header and commands). It was not checked against the Maestro documentation (no documentation tool in this session); every command in it is one the repo's other flows already use in the same form (`launchApp` with `arguments`, `runFlow` with `when`, `file` and `env`, `extendedWaitUntil` with `optional`, `scrollUntilVisible`, `setOrientation`).
- The pure rule moved to `src/Dino/DinoReader.Core/ShelfColumnsCheck.cs` (`CoverFrame`, `RowsOf`, `Judge`, `SameFrames`, `Describe`, `NeedsMoreRows`, `Combine`; same rules and messages, every method 3 to 30 lines, tolerance 1 dp). `DinoTestCommands.cs` keeps only its three dispatch entries; the hook code is in `DinoTestCommands.ShelfColumns.cs` (`ShelfColumnsAsync` and `SettledShelfVerdictAsync` split into short methods) and the native list in `ShelfNativeList.cs`.
- Right to left: the hook no longer reads `gallery.FlowDirection` (always MatchParent). It reads the native list's own direction: Android `RecyclerView.LayoutDirection == Rtl`, iOS `UICollectionView.EffectiveUserInterfaceLayoutDirection == RightToLeft`. The log line carries `rtl=`.
- The `[ShelfColumns]` frame list is formatted by `ShelfColumnsCheck.Describe` with the invariant culture (the inner interpolation used the phone's culture before).
- Sideways, fewer than two rows: when the settled read holds fewer than two rows, the hook scrolls the native list by one cover height at once (Android `RecyclerView.ScrollBy` and the sum of `OnScrolled` dy, which is the exact distance; iOS `SetContentOffset` without animation, clamped, then `LayoutIfNeeded`), reads again, puts the list back by the distance it moved (down first, up when the list is at its end) and judges both reads together (`Combine` adds the distance moved to the second read's tops and keeps a cover seen twice once). 3 s limit; on a timeout the first read is judged alone and the put-back still runs. iOS frames are now relative to the visible part of the list (content offset taken off) so both platforms combine the same way. The log line carries `scrolled=`.

**Not built here:** `ShelfNativeList.cs` (Android and iOS: `RecyclerView.OnScrollListener`, `EffectiveUserInterfaceLayoutDirection`, `SetContentOffset`), `DinoTestCommands.ShelfColumns.cs`, the dispatcher edit in `DinoTestCommands.cs` (all of `src/Dino/DinoReader.App`), and the yaml on a device.

**Not yet verified (the PC).**

- [x] The flow with the switch off (`maestro test -e SPACING=off .maestro/dino/dino-shelf-columns.yaml`) fails on the Android emulator and then the S21 (the fault is reproduced; the probe of item 1), portrait and landscape: seen on the S21 upright already at `step=start` (big-shelf adds its books in place) and sideways at `step=landscape-add`. Seen on both 2026-12-29 (item 1).
- [x] The flow with the switch on passes every step on the emulator and then the S21, portrait and landscape (item 2). If the fault does not show without the fix, or `InvalidateItemDecorations` does not repair it, stop and correct this file. Passed on both 2026-12-29 (item 2).
- [ ] [session] The corrected reorder step on the iPhone simulator (`node tools/dino/ios-queue/queue.mjs status`, #111).
- [x] The first compile of the Android code at 846ebfeab (`ShelfSpacingRefresh.cs`, `NativeCoverFrames`, `DebugShelfLayout`), as built on the PC in batch 2 (Android Debug compiled).
- [x] The compile of the batch 3 code on Android, iOS and Windows (`ShelfNativeList.cs`, `DinoTestCommands.ShelfColumns.cs`, the scroll and the effective direction): Android and arm64 debug builds and the Windows package built on the PC, iOS by run 52463341138.
- [x] `ShelfColumnsCheck` unit tests (`ShelfColumnsCheckTests`, 15 tests: a full grid, a last row that is not full, the same right to left, one row only, a wrong gap, the owner's wrong left edge, a wrong width, too many covers, a culture-proof log field, the combining of two reads); run here, 15 of 15 passed.
- [x] The reorder step reads the shelf after a fixed 8 s wait: if the shelf redraws later the read may be of the old layout (the hook cannot tell a reordered shelf from the old one by count). The move succeeded on both Android devices (2026-12-29), and the flow's `expect-no-log` line catches a wait that is too short.

#### For CLAUDE.md

CLAUDE.md line to lift: `src/Dino/DinoReader.App/Testing/CLAUDE.md`: Slice 753 hooks (Debug only, Android and iOS, `DinoTestCommands.ShelfColumns.cs`, native list in `ShelfNativeList.cs`, rule in Core `ShelfColumnsCheck`): `shelf-columns label=<step> tiles=any|up|down|same` reads every cover's frame from the native list (dp, the list's own layout direction, not the page's) and logs `[ShelfColumns] <step> ... rtl=.. scrolled=.. frames=...` then `HOOK shelf-columns ok step=<step> rows=.. covers=..` or `failed step=<step> <what>` (two rows or more, one width, one left edge per column, one gap, 1 dp; `any` on the first call, then `up`/`down`/`same` against the last settled count; with fewer than two rows on screen the list is scrolled one row, read again and put back, and both reads are judged together); `shelf-remove from=<slot>` removes the book on a 1-based slot through `StoreClient.RemoveFromShelfAsync`; `shelf-spacing mode=on|off` (Android) switches `ShelfSpacingRefresh` off. Flow `dino-shelf-columns.yaml` (`-e SPACING=off` leaves the fault in).
CLAUDE.md line to lift: `src/Dino/DinoReader.App/CLAUDE.md`: after any in-place edit of the shelf list, `GalleryPage.ApplyShelfEdit` asks Android's list to work out its covers' column insets again (`Platforms/Android/ShelfSpacingRefresh.cs`); an edit of the bound list outside `ApplyShelfEdit` must call it too. (Slice 753)

## Review

Findings files (no important finding in any, so no fixer ran):

- `reviews/s753-high.md`: 0 important, 4 small.
- `reviews/s753-medium.md`: 0 important, 5 small.
- `reviews/s753-medium-2.md`: 0 important, 1 small.
- `reviews/s753-check.md`: 0 important, 4 small. Run on the PC, because the three cloud files carry no blob ids.

#### From review

- review read: reviews/s753-high.md findings 4/4 "the right-to-left rule is fed a value that is never true"
- review read: reviews/s753-medium.md findings 5/5 "Settling normally prevents it."
- review read: reviews/s753-medium-2.md findings 1/1 "the 8 s wait is a fixed guess at the build time"
- review read: reviews/s753-check.md findings 4/4 "the rule accepts a short row in the middle of the shelf"
- Applied: all 4 findings of `reviews/s753-high.md`, built in batch 3 (commit d0bde35ff): the list's own layout direction, a second read after a scroll, the rule split into Core `ShelfColumnsCheck`, a culture-invariant frame list.
- Skipped #1 (`reviews/s753-medium.md`): "Narrow window (only after a 3 s stall), Debug hook only." - small, test code only, not fixed.
- Skipped #2 (`reviews/s753-medium.md`): "Only a false failure on an almost-end list in landscape" - small, test code only, not fixed.
- Skipped #3 (`reviews/s753-medium.md`): "Settling normally prevents it." - small, test code only, not fixed.
- Skipped #4 (`reviews/s753-medium.md`): "Not a regression (same rule as before the move), noted for completeness." - small, test code only, not fixed.
- Skipped #5 (`reviews/s753-medium.md`): "the removed code did the same" - small, test code only, not fixed.
- Skipped #1 (`reviews/s753-medium-2.md`): "This is a timing risk, not a bug" - test flow only, not fixed; the move succeeded on both Android devices and the `expect-no-log` line catches a wait that is too short.
- Skipped #1 (`reviews/s753-check.md`): "Nothing shipped reaches it: a grid layout leaves only the last row short" - small, test code only, not fixed.
- Skipped #2 (`reviews/s753-check.md`): "a false failure, never a false pass" - small, test code only, not fixed.
- Skipped #3 (`reviews/s753-check.md`): "the reorder steps would still pass if nothing was saved" - small, test code only, not fixed. The step can miss a save that fails; `shelf-reorder-move moved` was read in both Android logs.
- Skipped #4 (`reviews/s753-check.md`): "a run that stops in the sideways half leaves the device in landscape" - small, test code only, not fixed.
- Note from `reviews/s753-check.md`: the scroll-and-read-again path did not run in either Android log (every read says `scrolled=0`), so it is untested there.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:307 the 3 s timeout does not cancel the scroll-and-read (reviews/s753-medium.md #1)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:339 scrolls by the cover height, not the row pitch, and accepts any non-zero move (reviews/s753-medium.md #2)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:105 a first cover of width 0 makes every later cover read as differing (reviews/s753-medium.md #3)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:135 the distance from the list edge to a row's first cover is not checked directly (reviews/s753-medium.md #4)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:171 inline literals "any"/"up"/"down"/"same" and "on"/"off" (reviews/s753-medium.md #5)
- .maestro/dino/dino-shelf-columns.yaml the 8 s wait is a fixed guess at the reorder view's build time (reviews/s753-medium-2.md #1)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:121 a short row in the middle of the shelf is accepted (reviews/s753-check.md #1)
- src/Dino/DinoReader.App/Testing/ShelfNativeList.cs:89 iOS frames keep `VisibleCells` order, which `SameFrames` relies on (reviews/s753-check.md #2)
- .maestro/dino/dino-shelf-columns.yaml:181 the reorder steps would still pass if nothing was saved (reviews/s753-check.md #3)
- .maestro/dino/dino-shelf-columns.yaml:243 a run that stops in the sideways half leaves the device in landscape (reviews/s753-check.md #4)

#### Findings outside this slice

- `tools/emulator/lint-flows.ps1` passes a flow Maestro cannot parse (seen in batch 2: an unquoted `: ` in `evalScript`).
- `SideBySideAudioTests.CancelBeforeTheAudioStarted_MarksTheLandedRunsAudioCancelled` (from Slice 739 part C) failed once on GitHub (run 52464334637), passed on its one rerun and in 13 of 13 local runs; no audio code is in this change. It waits with 25 `Task.Yield()` (`Settle()`), so a timing flake is likely, not proven. Owner: Slice 739.
- `ios-open-book-swipe-back.yaml` failed in the same simulator batch (queue #106, assertion `StoryText is not visible`, run 52463341138). Queue #106 had no iPad device named, though Slice 760 item 1 says it is an iPad flow; #107 is queued with the iPad. Whether this change plays a part was not checked.
- The flow run likely left the S21's auto-rotate off (`accelerometer_rotation` was 1 before the first run, 0 after; the flow's `setOrientation` is the likely cause).
