### Slice 763 — Dino on Windows: the lock is missing from the shelf after a restart

**Product:** Dino

*In progress (claimed).*

**Untried:** that a Debug build, killed and started again on the Windows VM the same way, loses the lock row too and writes the test-hook line `[Redesign] pass=failed` naming the exception (the fault was seen only on a Release package).

**Analytics:** none: the existing lock row comes back, nothing new to see or tap; a failed layout pass is already reported as `ui:layout_failed`.

**Touches:** `tools/desktop-vm/checks/dino-keyboard.ps1` (over 20 lines), `.maestro/dino/lock-row-after-restart.yaml` (new, over 20 lines)

#### What was seen (device)

Twice on 2026-12-28, Windows VM, Release package of the current app code, a 1024 x 720 window maximised at 100% scale:

- Setup finished, the app was killed and started again.
- The kids' shelf shows Books, Playlists, Store and Settings, but no lock row at the rail's foot. No `GalleryLock` element for 30 s.
- The Books row has no selected pill.
- In the process that ran setup, the lock shows.
- No crash event.

Evidence copies: `D:\ReadTheStupidText-worktrees\reviews\s750l-device\run3\` (`shots\keyboard-restart.png` against `shots\onboarding-shelf.png`, and `vm.log`).

#### Read in code

- Ctrl+L still opens the gate. Tapping the faded Settings row only shows the hint and pulse, so a touch-only parent cannot unlock.
- No setting or intended state hides the lock.

#### Likely cause (not proven)

`CornerTabs.RebuildRail` (`src/Dino/DinoReader.App/CornerTabs.cs`, about lines 336-356) throws after the four tab rows and before the foot is added: in `DetachRoot`, in `BuildRailLock` / `GlyphWithRing` moving `Pulse.Ring`, or in the foot's `Add`. `GalleryPage.xaml.cs` `ReportPassFailure` (about line 348) swallows it and reports the fallback `ui:layout_failed`; nothing retries until a size or handler event.

#### Live data

`dino_usage`, 2026-11-28 to 2026-12-28: 9 `ui:layout_failed` rows, all Windows, about 6 sessions, versions 1.137.2 to 1.139.6, against about 37 Windows app starts. None on Android or iOS; none after 12-14. Whether those rows are this same fault is not known.

#### Work

- [x] 1. Probe: a Debug build on the Windows VM, set up, killed and started again the same way; read the test-hook log line `[Redesign] pass=failed`, which names the exception. Write it here before item 2. If the Debug build does not show the fault, say so here and get the exception from the Release form before changing code.
  - Answered 2026-12-29 by Slice 746 line g, not by a Debug run (none was made for this item): a Release build with a file log lost the lock row in 2 of 7 cold starts. The first throw is `COMException 0x800F1000` from `Children.Insert` in the second build of the bottom bar: Windows refuses to insert the native view of a tab kept from an earlier build, and every later build fails on that same view (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746g-diag`). So the *Likely cause* above had the right place, not the right reason.
- [ ] 2. Fix it: after a kill and restart the rail has its lock row at the foot and the Books row its selected pill.
  - The code is on `main` since PR #2738 (053ae1d41, Slice 746 line g): every build makes its own tab items, hit buttons and pulse ring. 20 of 20 cold starts on the VM had the lock row and Settings. Left here: the same proof on this slice's own path (setup, kill, start again), with the Books row's selected pill. No app code changes unless that check fails.
- [x] 3. A test for the fix that fails without it.
  - Met by `A_corner_tab_build_puts_in_only_its_own_new_layout_and_never_moves_a_view_of_an_earlier_one` in `tests/Dino/DinoReader.Tests/PassRetryTests.cs`, which came with the fix (053ae1d41). 2026-12-29: `CornerTabs.cs` before the fix (`053ae1d41^`) holds `this.Add(` and `.Remove(`, which the test forbids. With the old `CornerTabs.cs` and `Tour/CornerTabs.Stacked.cs` in the working tree, `--filter-class DinoReader.Tests.PassRetryTests` failed that test (and 3 more of the class: 4 of 16); after `git checkout` of both files all 16 passed. The old files were never committed. No new test file is needed.
- [ ] 4. A new stage in `tools/desktop-vm/checks/dino-keyboard.ps1` that kills and restarts the app and asserts the lock row shows; then update the comment of its `Open-GateByCtrlL` workaround. The workaround and the helpers `Restart-Dino` and `Get-ShelfState` come with PR #2711 (Slice 750 part L); this is a note, not a wait.
  - Built 2026-12-29 in `dino-keyboard.ps1`: stage `lock row and Books tab after restarts` (`Test-LockRowAfterRestart`, after `Store tab shows a paid row`). It runs `Restart-Dino` `$RestartsForLockRow` (5) times and after each, before anything opens the gate, asserts `GalleryLock` is visible within 10 s and that the Books hit (`CornerTabBooks`) has the UIA Name `$BooksTabSelectedName` ('Books, selected'); every failure starts with FAIL, names the restart and carries `Get-ShelfState`. The comments of `Open-GateByCtrlL` and `Restore-KidsShelf`, the 'last' comment and the result line name the new stage. Added time when all is well: about 5 restarts of a few seconds each.
  - 2026-12-29, batch 3: the UIA Name of the Books hit is 'Books, selected', confirmed on the VM. The stage with 5 restarts passed on the fixed build and also passed twice on the old build (`CornerTabs.cs` and `Tour/CornerTabs.Stacked.cs` from `053ae1d41^`, 10 restarts each), so it has not been shown to catch the fault: slice 746 line g measured the fault in 1 of 10 cold starts on the build just before the fix, 2 of 7 and 3 of 8 on others, all straight after `dino-onboarding`, while the stage ran after every other stage. It was made longer and moved to the front (first `Invoke-Stage`, straight after setup; the ink and cream trace counts are taken after it; `Store tab shows a paid row` is now the last stage that restarts the app); the result line says how many restarts ran. The count is 8, not 20 (review: 10 left too little room): one check has 240 s (`Invoke-InteractiveScript`, no `-TimeoutSec` passed by `Invoke-DesktopTest.ps1`), a restart costs about 10 s (1.5 s wait, start, wait for the shelf, look; estimate, not measured per stage) and the other stages and their 2 restarts about 100 s, so 20 restarts (about 300 s in all) would go over the limit and 8 (about 180 s) fit; the limit is not raised. At 1 in 10, 8 restarts miss the fault 43% of the time (5 missed 59%, 20 would miss 12%). Still to do on the PC: the same two runs of the changed stage (fixed build, and old `CornerTabs` files), and measure the stage's time to see whether the count can go up.
- [ ] 5. Check the same path (setup, kill, start again) on the rail layouts of an Android tablet and an iPad, and fix it there too if it shows.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: the new `dino-keyboard` stage passes on the fixed build and fails without the fix.
- Android tablet and iPad: after a kill and restart the rail shows the lock row.
