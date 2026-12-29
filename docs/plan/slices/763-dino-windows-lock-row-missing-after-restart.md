### Slice 763 — Dino on Windows: the lock is missing from the shelf after a restart

**Product:** Dino

*Built and tested 2026-12-29 (Windows VM, Android tablet emulator, iPad simulator); merge pending in PR #2753.*

**Untried:** that a Debug build, killed and started again on the Windows VM the same way, loses the lock row too and writes the test-hook line `[Redesign] pass=failed` naming the exception (the fault was seen only on a Release package). Not run, and no longer needed for the fix: the exception was read from a Release build (item 1).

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
- [x] 2. Fix it: after a kill and restart the rail has its lock row at the foot and the Books row its selected pill.
  - The code is on `main` since PR #2738 (053ae1d41, Slice 746 line g): every build makes its own tab items, hit buttons and pulse ring. 20 of 20 cold starts on the VM had the lock row and Settings.
  - Shown on this slice's own path 2026-12-29: the fixed build (dino-windows-97c976512fd4) on the Windows VM, set up, killed and started again, had the lock row and the Books hit named 'Books, selected' after every one of 14 restarts (`D:/ReadTheStupidText-worktrees/reviews/s763-device/b5-fixed.log`). This slice's PR changes no app code, so nothing ships to users from it.
- [x] 3. A test for the fix that fails without it.
  - Met by `A_corner_tab_build_puts_in_only_its_own_new_layout_and_never_moves_a_view_of_an_earlier_one` in `tests/Dino/DinoReader.Tests/PassRetryTests.cs`, which came with the fix (053ae1d41). 2026-12-29: `CornerTabs.cs` before the fix (`053ae1d41^`) holds `this.Add(` and `.Remove(`, which the test forbids. With the old `CornerTabs.cs` and `Tour/CornerTabs.Stacked.cs` in the working tree, `--filter-class DinoReader.Tests.PassRetryTests` failed that test (and 3 more of the class: 4 of 16); after `git checkout` of both files all 16 passed. The old files were never committed. No new test file is needed.
- [x] 4. A new stage in `tools/desktop-vm/checks/dino-keyboard.ps1` that kills and restarts the app and asserts the lock row shows; then update the comment of its `Open-GateByCtrlL` workaround. The workaround and the helpers `Restart-Dino` and `Get-ShelfState` come with PR #2711 (Slice 750 part L); this is a note, not a wait.
  - Built 2026-12-29: stage `lock row and Books tab after restarts` (`Test-LockRowAfterRestart`), the first stage, straight after setup in a `-Check dino-keyboard` run. It runs `Restart-Dino` `$RestartsForLockRow` (14) times and after each, before anything opens the gate, asserts `GalleryLock` is visible within 10 s and that the Books hit (`CornerTabBooks`) has the UIA Name `$BooksTabSelectedName` ('Books, selected', confirmed on the VM). A missing lock row or unselected Books tab starts with FAIL, names the restart and carries `Get-ShelfState`; the summary and failure texts give the seconds. The comment of `Open-GateByCtrlL` names the stage.
  - Fails without the fix: the old build (dino-windows-6fcdb59a2021, the code before the fix) failed with 'the lock row is missing from the shelf after restart 2 of 14 (waited 10 s)' (`reviews/s763-device/b5-old1.log`). The fixed build (dino-windows-97c976512fd4) passed all 12 stages, 14 restarts in 80 s (`reviews/s763-device/b5-fixed.log`).
  - After merging `main` (4a01d8625, which brought the 1-second gate hold of Slice 767), a build of that commit (dino-windows-7b115cb149ad) passed all 12 stages, 14 restarts in 95 s (`reviews/s763-device/b7-merged.log`). The try before it (`b6-merged.log`) was stopped at the 10-minute limit on a busy PC with no result.
  - The fault is chance: the old build passed three earlier runs, two with 5 restarts each when the stage ran last (`vm-prefix.log`, `vm-prefix2.log`) and one with 8 restarts at the front (`b4-old1.log`). At about 1 in 10 per cold start, 14 restarts miss it about 23% of the time, so one pass is not proof that the fault is gone.
  - Time: about 131 s for the whole check with 8 restarts (host log stamps); about 170 s with 14 (inferred from screenshot times), limit 240 s.
- [x] 5. Check the same path (setup, kill, start again) on the rail layouts of an Android tablet and an iPad, and fix it there too if it shows.
  - `.maestro/dino/lock-row-after-restart.yaml`, 3 upright and 2 sideways restarts, passed on the Android tablet emulator RTST_Tablet (187 s, `reviews/s763-device/tablet-rerun/`) and on an iPad Pro 13-inch simulator, iOS 27.2 (276 s, [run 52528752552](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52528752552), commit 476e42af2; no app code or flow changed since). The fault did not show there, so nothing to fix. The flow uses the hook `skip-first-run` in place of the setup pages.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: the new `dino-keyboard` stage passes on the fixed build and fails without the fix.
- Android tablet and iPad: after a kill and restart the rail shows the lock row.

## Review

- `reviews/s763-medium-medium.md` (cloud, read by hand, no review fork): 0 important, 3 small.
- `reviews/s763-flow-medium.md` (the flow file): 1 important, fixed; 4 small.
- `reviews/s763-flowfix-medium.md` (check pass on that fix): 0 findings.
- [Cloud review of 782ee0ff6](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2753#issuecomment-8187502665) (a PR comment): 1 important (10 restarts might pass the 240 s limit), fixed; 3 small.
- `reviews/s763-b3-medium.md`: 0 important, 4 small.
- `reviews/s763-high.md` (the whole change after merging `main`, over 100 code lines): 0 important, 3 small.

*From review:*

- review read: reviews/s763-medium-medium.md findings 3/3 "a late Restyle gives a false FAIL"
- review read: reviews/s763-flow-medium.md findings 5/5 "On iOS the flow can pass without ever showing an iPad rail."
- review read: reviews/s763-flowfix-medium.md findings 0/0 "all five items in one grid row with the same padding"
- review read: reviews/s763-b3-medium.md findings 4/4 "A lock-row failure now skips every other keyboard stage"
- review read: reviews/s763-high.md findings 3/3 "does not name which restart"
- Applied #1 (`reviews/s763-flow-medium.md`, the Outcome of that file is the fixer report): each restart waits for the lock below Settings, which only the rail gives (476e42af2); checked by `reviews/s763-flowfix-medium.md`.
- Applied #1 of the cloud review of 782ee0ff6 (fixer report: the CLOUD TRIAGE comment on PR #2753): the count went from 10 to 8, then to 14 after the check's time was measured on the VM. Its #3 (`RestartsRun` not initialised) was fixed too.
- Answered by the `b5-old1.log` and `b5-fixed.log` runs: cloud review #2 and b3 #1 (the stage not shown to fail without the fix), and b3 #2 (14 restarts not run, item 4 still saying 8).
- Skipped #1 (`reviews/s763-medium-medium.md`): "a late Restyle gives a false FAIL" - small, not fixed.
- Skipped #2 (`reviews/s763-medium-medium.md`): "is read outside Invoke-UiaRetry" - small, not fixed.
- Skipped #3 (`reviews/s763-medium-medium.md`): "the expected name is hard-wired to English" - small, not fixed; the VM runs in English.
- Skipped #2 (`reviews/s763-flow-medium.md`): "is ignored once a language is stored" - small, not promoted.
- Skipped #3 (`reviews/s763-flow-medium.md`): "does not import the test books" - small, not promoted.
- Skipped #4 (`reviews/s763-flow-medium.md`): "markers are checked once over the whole flow" - small, not promoted.
- Skipped #5 (`reviews/s763-flow-medium.md`): "the flow replaces setup with the" - small, not promoted.
- Skipped #1, its second part (`reviews/s763-b3-medium.md`): "one look accepts the lock" - small, not fixed.
- Skipped #3 (`reviews/s763-b3-medium.md`): "A lock-row failure now skips every other keyboard stage" - small, not fixed.
- Skipped #4 (`reviews/s763-b3-medium.md`): "holds only for a single-check run" - small, not fixed.
- Skipped #1 (`reviews/s763-high.md`): "does not name which restart" - small, not fixed.
- Skipped #2 (`reviews/s763-high.md`): "does not follow" - small, not fixed.
- Skipped #3 (`reviews/s763-high.md`): "The comment still says the gate hold is 2 s; it is 1 s." - small, not fixed; came with `main`.

#### Small review findings (not fixed)

- tools/desktop-vm/checks/dino-keyboard.ps1:424 the Books tab's Name is read once, with no wait (reviews/s763-medium-medium.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:425 the Name is read outside `Invoke-UiaRetry` (reviews/s763-medium-medium.md #2)
- tools/desktop-vm/checks/dino-keyboard.ps1:25 the expected name is English only (reviews/s763-medium-medium.md #3)
- .maestro/dino/lock-row-after-restart.yaml:21 no `clearState`, so the English name depends on the stored language (reviews/s763-flow-medium.md #2)
- .maestro/dino/lock-row-after-restart.yaml:24 no `clearState`, so an install past first run may have no test books (reviews/s763-flow-medium.md #3)
- .maestro/dino/lock-row-after-restart.yaml:8 the `expect-log` markers are checked once for the whole flow (reviews/s763-flow-medium.md #4)
- .maestro/dino/lock-row-after-restart.yaml:20 the flow uses the `skip-first-run` hook for setup (reviews/s763-flow-medium.md #5)
- tools/desktop-vm/checks/dino-keyboard.ps1:422 the stage looks once for the lock row (reviews/s763-b3-medium.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:578 a lock-row failure stops the later keyboard stages (reviews/s763-b3-medium.md #3)
- tools/desktop-vm/checks/dino-keyboard.ps1:413 "straight after setup" holds only in a single-check run (reviews/s763-b3-medium.md #4)
- tools/desktop-vm/checks/dino-keyboard.ps1:7 the header comment does not say the first stage replaces the `dino-launch` process (cloud review of 782ee0ff6 #4, PR #2753 comment)
- tools/desktop-vm/checks/dino-keyboard.ps1:419 a failure inside `Restart-Dino` or the Books tab lookup does not name the restart (reviews/s763-high.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:170 the comment's "so this stage is the last" does not follow, also line 376 (reviews/s763-high.md #2)
- tools/desktop-vm/checks/dino-keyboard.ps1:191 the comment says the gate hold is 2 s, it is 1 s (reviews/s763-high.md #3)

#### Seen, not caused here

- `esc-from-grown-up-page` failed once on the VM ('Esc on the Settings list locked the shelf', `reviews/s763-device/vm-fixed.log`) and passed in the six other finished runs that reached it (`vm-fixed2`, `vm-prefix`, `vm-prefix2`, `b4-old1`, `b5-fixed`, `b7-merged`); the cause is not known, likely a race in the check.
- The flow-fix review saw saved sideways-phone dumps where the rail's lock row overlaps Settings (`reviews/s763-flowfix-medium.md`); not checked further.
