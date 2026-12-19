### Slice 493 — Desktop test VM: the monthly refresh cleans update leftovers and shrinks the disk file
**Product:** Shared

*Plan-cleanup check 2026-12-05 (verdict: keep open):* nothing built. `git grep SkipCompact|StartComponentCleanup|Optimize-VHD origin/main -- tools/desktop-vm` finds nothing; `New-TestVm.ps1` last changed by the -UpdateOnly commit 1cd51ca09. No PR beyond the planning PR #1498. Live: `disk.vhdx` is still 26,881,294,336 bytes (25.0 GB, written 2026-10-28), child `.avhdx` 4 MB; D: now 20 GB free (80% used), so the 2026-12-01 emergency has eased but the slice's goal stands. The VM is shared with Dino (maintenance mode applies to RTST only). Items 1-5 are all own work; item 1 and the Verification run need an elevated shell (an owner-run or elevated session step, not a wait). No outside waits.

*In progress: built (items 2-5, in `tools/desktop-vm/New-TestVm.ps1`), the owner/elevated run is pending (item 1 and the Verification section).* Owner asked for it 2026-12-01 ("yes" to: write a planned slice that adds cleanup and shrinking to the VM's monthly refresh).

*Plan-cleanup check 2026-12-08 (verdict: keep open):* still nothing on `origin/main` (`git grep SkipCompact|StartComponentCleanup|Optimize-VHD origin/main -- tools/desktop-vm` finds nothing). PR #1665 (`feat/s493`, 7 commits, last update 2026-12-08 15:05Z) is OPEN and unmerged; the branch holds code for items 2-5 (`-SkipCompact`, DISM cleanup steps, `Optimize-VHD -Mode Pretrimmed`, CLAUDE.md line), size gain not verified on the VM. Live: `disk.vhdx` is still 26,881,294,336 bytes (2026-10-28). Remaining own work: finish the checkpoint-merge redesign in the PR, merge, item 1 measure and the Verification runs (elevated shell, a session step, not a wait). No outside waits.

*Plan-cleanup check 2026-12-09 (verdict: keep open):* the 2026-12-08 note above is out of date. PR #1665 is MERGED (`gh pr view 1665` mergedAt 2026-12-08T22:40:57Z); `git grep SkipCompact|Optimize-VHD origin/main -- tools/desktop-vm` now finds it in New-TestVm.ps1, README.md, CLAUDE.md and `test-shrink-state.ps1`. Items 2-5 are built and merged. Live: `disk.vhdx` is still 26,881,294,336 bytes (written 2026-10-28), so no refresh has run on it yet. Left own work: item 1 (measure, elevated shell, a session step not a wait). The Verification runs stay in *Not yet verified* (`unverified.md`) and do not hold the slice. The Follow-up (add `test-shrink-state.ps1` to `tools-selftests.yml`) is not this slice's work: `git grep test-shrink-state origin/main -- .github/workflows` finds nothing; moved to an *Outstanding work* line.

*Plan-cleanup check 2026-12-09 22:12 (verdict: close):* PR #1665 MERGED 2026-12-08T22:40:57Z; `git grep -c SkipCompact origin/main -- tools/desktop-vm` finds it in New-TestVm.ps1 (7), README, CLAUDE.md; `disk.vhdx` still 26,881,294,336 bytes (2026-10-28), so no real refresh has run. Item 1 (measure the guest folders before cleanup) was a pre-build step to size the gain; the cleanup is now built and the real `-UpdateOnly` run prints guest used space and file size before and after, which is the measurement that matters. Item 1 and every run in Verification need an elevated shell on the real VM: they stay in *Not yet verified* (`unverified.md`) and do not hold the slice (rule 6). Items 2-5 are done, so the slice's own work is finished.

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/CLAUDE.md`


## Why

D: filled up on 2026-12-01 (0.8 GB free on a ~98 GB drive). The desktop test VM's base disk
`D:\ReadTheStupidText-worktrees\_desktop-vm\vm\disk.vhdx` is 25.0 GB (dynamic, 64 GB max), last written 2026-10-28,
the day of the first online rebuild that installed Windows updates into the image
(docs/plan/notes/2026-10-28-desktop-vm-updated-image.md). Before that the image never went online and was smaller. The
`clean` checkpoint's child disk is 0 GB, so nothing has grown since; the size is the update install itself.

Neither the full build nor `-UpdateOnly` removes what Windows Update leaves behind (superseded component-store copies
under `C:\Windows\WinSxS`, the `SoftwareDistribution\Download` cache, Delivery Optimization cache, CBS/DISM logs, temp
files), and nothing ever compacts the dynamic VHDX, so freed space inside the guest is never given back to D:.
`Remove-GuestUpdateLeftovers` (New-TestVm.ps1) only removes the script's own update task and folder.

How much the cleanup frees was **not measured**: mounting the VHDX to look inside needs an elevated shell, which the
planning session did not have. Item 1 measures it.

## Decisions

- The owner's rule stands: the VM is the test VM and is never deleted or rebuilt to save space (owner, 2026-12-01).
- Existing rule kept (`tools/desktop-vm/CLAUDE.md`): `-UpdateOnly` never leaves the VM without a usable `clean`.
- Decided by this session: a dynamic VHDX that is the parent of a checkpoint chain cannot be compacted, so shrinking the
  file means merging every checkpoint into `disk.vhdx`, compacting it, and taking `clean` again. To keep the rule above,
  the base disk is copied aside first when D: has room (file size + 5 GB free); without room the run says so and skips
  only the shrink step (cleanup inside the guest still runs and still helps the next compaction).
- Decided by this session: cleanup and shrink run as part of `-UpdateOnly` (every monthly refresh) and at the end of a
  full build, with a `-SkipCompact` switch to leave the disk file alone. No separate script.

## Work

- [x] 1. (moved to *Not yet verified*: elevated step, superseded by the before/after numbers of the real refresh run, 2026-12-09) **Measure first (elevated).** Mount `disk.vhdx` read-only, list the big guest folders (`Windows\WinSxS`,
  `Windows\SoftwareDistribution`, `Windows\Logs`, `Windows\Temp`, `ProgramData`, `Users`, `hiberfil.sys`,
  `pagefile.sys`), and write the numbers into this file. Dismount before anything else runs.
- [x] 2. **Guest cleanup before the checkpoint** (new function, called after `Disable-GuestWindowsUpdate` and before
  `Complete-Build` in both the full build and `Update-CleanImage`): `DISM /Online /Cleanup-Image /StartComponentCleanup
  /ResetBase`, empty `C:\Windows\SoftwareDistribution\Download`, `Delete-DeliveryOptimizationCache -Force`, clear
  `C:\Windows\Temp`, the user temp folder and `C:\Windows\Logs\CBS`, `powercfg /h off`, then `Optimize-Volume
  -DriveLetter C -ReTrim` so the freed blocks reach the VHDX. Each step best effort with a warning
  (`Add-UpdateWarning`), with a progress line per step and a stall limit like every other wait in the script. The
  guest's used space is printed before and after.
- [x] 3. **Shrink the disk file after the new `clean` is published** (new function at the end of `Update-CleanImage`
  and of a full build): VM off; copy `disk.vhdx` aside when D: has room (else warn and skip the shrink); merge every
  checkpoint (`Remove-VMCheckpoint`, wait for the merge to finish); `Optimize-VHD` on `disk.vhdx` (mode chosen from the
  docs: Full needs the disk mounted read-only, so check with context7 / Microsoft Learn which mode works on an unmounted
  dynamic VHDX); take `clean` again; boot once and run the existing `Assert-WindowsUpdateOff` read-back; delete the copy
  only after that passes. Any failure restores the copy and takes `clean` from it. Print the file size before and after.
- [x] 4. Fail early with a plain message when the shell is not elevated (Mount-VHD / Optimize-VHD return 0x80070522
  "A required privilege is not held by the client" otherwise).
- [x] 5. README "Monthly refresh" paragraph and `tools/desktop-vm/CLAUDE.md`: one line each on the cleanup, the shrink,
  `-SkipCompact`, the elevated shell, and the room it needs on D:.

## Verification

- Run `tools/desktop-vm/New-TestVm.ps1 -UpdateOnly` in an elevated shell on the real VM: it ends with `clean` present,
  the VM stopped, Windows Update off, and prints the guest's used space and the `disk.vhdx` size before and after.
  Record both numbers here (before: 25.0 GB file).
  - Measured by the real refresh of 2026-12-18 20:44 (Slice 673 item 4: docs/plan/slices/673-desktop-vm-refresh-kb5143579-desktop-does-not-return.md): disk file 25.04 GB before the refresh (the old `clean`'s base, 2026-10-28 image); merged disk 26.85 GB before `Optimize-VHD -Mode Pretrimmed` and 26.85 GB after, so it reclaimed nothing measurable (0.0 GB); guest cleanup freed 2.7 GB inside the guest (28.8 -> 26.1 GB used). Net: the refreshed image is 1.8 GB larger than the old one and holds the December 2026 updates.
- `tools/desktop-vm/Invoke-DesktopTest.ps1` passes one existing desktop flow against the new `clean`.
- `tools/desktop-vm/test-check-dryrun.ps1` still passes.
- Interrupt test: stop the run during the shrink step; the next `-UpdateOnly` resumes or rolls back the shrink and ends with a usable `clean` (`Reset-TestVm.ps1` only points at `-UpdateOnly`).

*Changed while building:*
- Built in `tools/desktop-vm/New-TestVm.ps1`: `Invoke-GuestCleanup` (item 2), `Invoke-ShrinkDisk` with the state machine `Invoke-ShrinkStep` / `Invoke-ShrinkFrom` / `Undo-Shrink` / `Resume-Shrink` (item 3), `Assert-CompactAllowed` (item 4), the `-SkipCompact` switch, and the README and `tools/desktop-vm/CLAUDE.md` lines (item 5).
- The disk copy is taken after the checkpoint merge, not before: the base disk alone lacks the child deltas, so a copy taken first would not be the state of `clean`.
- The shrink uses `Optimize-VHD -Mode Pretrimmed`: Full, Quick and Retrim need the disk mounted read-only, which this unmounted dynamic VHDX does not allow.
- The guest shuts down gracefully before the merge (review 2 finding 3).
- The merge-wait area was redesigned after check passes 3 and 4 into one `Wait-CheckpointMerge` fed by `Get-MergeState`. `Get-MergeState` reads checkpoints, the VM status, the disk chain size and any `.avhd(x)` file outside the chain; the wait is done only after two polls in a row, and its stall token is progress-based (status, chain bytes, file set). The orphan scan is limited to the VM's own `<base>_*.avhd*` files, so another VM's disks in the same folder no longer block it. `Resume-Shrink` merges leftover checkpoints first through `Remove-AllCheckpoints`.
- Guest cleanup has only the 40-min cap (`$CleanupStepTimeoutMin`); the stall watch there was removed, because the job state never changed and a healthy `DISM /ResetBase` was aborted.
- `Stop-VmGracefully` polls up to 3 min for the VM to reach Off before it falls back to a power cut; `Assert-CleanVerified` uses it too.
- Pass 8: a guest cleanup timeout keeps the installed updates and the run still takes 'clean', but sets `$script:CleanupIncomplete` and the final summary says "clean (cleanup incomplete ...)" with a warning. `Resume-Shrink` never runs `Optimize-VHD` under `-SkipCompact` or without elevation (it rolls back from started and merged), and a recovery that rolled back is added to the update warnings. The marker is written to `.shrink-state.tmp` and renamed; an empty or unknown marker with a backup and a 'clean' resumes at 'clean-retaken' (read-back first), never 'verified'.
- `Get-FreeBytes` reads the volume through `[IO.DriveInfo]` and supports drive letters only (a UNC or mounted-folder disk path is not handled; the comment no longer says it is).

## Review

- `reviews/s493-high-pass-1.md`: 3 important, 5 nit; 7 fixed (one a doc rewording), 1 skipped as intended.
- `reviews/s493-medium-pass-2.md`: 3 important, 2 nit; 4 fixed, 1 skipped.
- `reviews/s493-medium-check-pass-3.md`: 3 important, 3 nit; all 6 addressed in the redesign above (the file has no Outcome section).
- `reviews/s493-medium-check-pass-4.md`: 2 important, 4 nit; 5 fixed, 1 skipped (nit 6).
- `reviews/s493-suite.md`: parse and dry-run checks, see Checks run.
- `reviews/s493-medium-pass-5.md`: 2 important, 5 nit; 4 fixed, 3 skipped (#3, #6, #7, see below).
- `reviews/s493-medium-pass-6.md`: 1 important, 4 nit; read as listed, all fixed in the redesign below.
- `reviews/s493-medium-pass-7.md`: 3 important, 4 nit; answered by the redesign below.
- `reviews/s493-high-pass-8.md`: 8 findings; 1, 2, 3, 5 and 8 fixed, 4, 6 and 7 skipped (below).
- `reviews/s493-medium-pass-8.md`: 4 findings; 3 and 4 fixed, 1 and 2 skipped (below).
- `reviews/s493-suite-8.md`: `test-shrink-state.ps1` passes in pwsh 7.7.0 and Windows PowerShell 5.1; ps-parse, control-chars, line-endings and check-review-skips exit 0.
- Redesign after `reviews/s493-medium-pass-7.md` (no more patches): shrink and recovery are one ordered state machine (marker `disk.vhdx.shrink-state`: started, merged, backup-made, optimized, clean-retaken, verified; one `Resume-Shrink`; a failed step rolls back, a failed rollback throws and keeps the marker); guest cleanup steps are best effort (a timeout is a warning and keeps the installed updates); `Stop-VmGracefully` handles Saved and Paused and warns on the forced power-off; the final summary names the real state and never says Done without `clean` (`Get-DoneState`); nits 4-7 fixed. New self-test `tools/desktop-vm/test-shrink-state.ps1` covers each state's resume and rollback (this supersedes the skipped pass-2 #5 "no tests" note above).

#### From review

review read: reviews/s493-high-pass-1.md findings 8/8 "Resume-InterruptedShrink also runs when 'clean' already exists"
review read: reviews/s493-medium-pass-2.md findings 5/5 "The merge wait can throw while Hyper-V deletes avhdx files."
review read: reviews/s493-medium-check-pass-3.md findings 6/6 "so the watch never sees progress"
review read: reviews/s493-medium-check-pass-4.md findings 6/6 "Orphan detection lists every `*.avhd*` in the base disk's folder, not just this VM's."
review read: reviews/s493-medium-pass-5.md findings 7/7 "A stale own-VM `<base>_<guid>.avhdx` counts as an unfinished merge forever"
review read: reviews/s493-high-pass-8.md findings 8/8 "A recovery done by Resume-Shrink is only a Write-Host line."
review read: reviews/s493-medium-pass-8.md findings 4/4 "Resume-Shrink detects a rollback by matching its own return text with -like '*rolled*'."

- Skipped #7 (`reviews/s493-high-pass-1.md`): "Assert-CompactAllowed stops every non-elevated run before any work" - this is what item 4 asks for (fail early with a plain message when the shell is not elevated), and the message names `-SkipCompact`.
- Skipped #5 (`reviews/s493-medium-pass-2.md`): "About 300 lines of new recovery logic (backup, marker, resume, merge wait) have no tests." - the decisions need the Hyper-V cmdlets mocked and a real VM; the interrupt test under Verification covers them, and the caller chose to skip it.
- Skipped #6 (`reviews/s493-medium-check-pass-4.md`): "Guest cleanup step now has no stall limit, only the 40-min $CleanupStepTimeoutMin; the header comment says a healthy DISM can be silent 35 min, leaving little margin." - the 40-min cap is the design; the margin is a tuning call the first real run shows.
- Skipped #3 (`reviews/s493-medium-pass-5.md`): "Cleanup step timeout is not a warning" - superseded by the redesign: a timeout is a warning, the installed updates are kept (a throw would discard them), and the summary reports "clean (cleanup incomplete)"; the margin is tuned after the first real run.
- Skipped #6 (`reviews/s493-medium-pass-5.md`): "Get-FreeBytes throws on UNC / mounted-folder disk paths" - drive-letter paths only is documented on the function; the VM's disk lives on a local drive, and the limit is stated on the function.
- Skipped #7 (`reviews/s493-medium-pass-5.md`): "A stale own-VM `<base>_<guid>.avhdx` counts as an unfinished merge forever" - a leftover avhdx of this VM is real leftover and should block until looked at.
- Skipped #4 (`reviews/s493-high-pass-8.md`): "Resume at 'merged' copies the disk aside again with no free-space check." - the caller skipped it (nit; needs a crash between two adjacent statements).
- Skipped #1 (`reviews/s493-medium-pass-8.md`): "A guest cleanup step that times out (usually DISM /ResetBase) only adds a warning and sets CleanupIncomplete." - already handled by the pass-8 high fix and a design decision: a timeout never discards installed updates; it keeps them, marks the checkpoint 'clean (cleanup incomplete)' in the summary and raises a warning, and the next `-UpdateOnly` finishes the cleanup.
- Skipped #2 (`reviews/s493-medium-pass-8.md`): "DISM /ResetBase accepts exit 3010 (reboot pending); the final component-store cleanup runs at the next boot, after the guest ReTrim step (line 625)." - a ReTrim after the final reboot is not simple (the guest is checkpointed straight after that restart); the first shrink gain may be partial and the next refresh trims the rest; the first real run shows whether it matters.
- Skipped #6 (`reviews/s493-high-pass-8.md`): "The new self-test is not wired into .github/workflows/tools-selftests.yml." - the workflow is outside this slice's Touches; follow-up: add `test-shrink-state.ps1` to `tools-selftests.yml` (run through `tools/run-selftests-ci-form.ps1` in pwsh and powershell) in a later slice.
- Skipped #7 (`reviews/s493-high-pass-8.md`): "tools/desktop-vm/New-TestVm.ps1:1043 (list at line 67), nit. The shrink states are repeated as bare string literals" - the self-test parses the script and fails on a renamed state, so a missed rename is caught; a constant per state adds churn for a one-file tool.

#### Checks run

- `tools/desktop-vm/test-check-dryrun.ps1` passes; `New-TestVm.ps1` parses in pwsh and in Windows PowerShell 5.1.
- No repo suite covers `tools/desktop-vm` (`.github/scripts/run-suite.mjs` does not exist in this repo).
- `reviews/s493-suite.md`: `New-TestVm.ps1` parses in pwsh and Windows PowerShell 5.1 with 0 errors; `test-check-dryrun.ps1`, `test-memory-guard.ps1` and `test-crash-evidence.ps1` pass in both.

#### Not yet verified

*Plan-cleanup check 2026-12-10 (owner lines collapsed, verdict stays close):* the 8 `[owner/elevated]` lines below are one owner step, not eight. Live: no elevated route for a session exists. `where sudo gsudo` finds only `C:\Windows\System32\sudo.exe` and `sudo --help` says "Sudo is disabled on this machine"; gsudo is not installed; `net session` from the session shell fails (not elevated); `tools/desktop-vm` has no elevated runner (README line 58: Hyper-V needs no elevation, only the shrink does) and `schtasks` lists no admin task for the VM. `disk.vhdx` is still 26,881,294,336 bytes (2026-10-28), child `.avhdx` 4 MB (2026-12-09), so the refresh has not run. The single owner line is: **[owner] run `New-TestVm.ps1 -UpdateOnly` once in an elevated PowerShell**; it covers old lines 1 (superseded by its before/after numbers), 2, 5, 6, 7 and 8 together. After it, `Invoke-DesktopTest.ps1` needs no elevation, so that line is session work, and the interrupt test is optional (`test-shrink-state.ps1` covers the state machine). A numberless new slice proposes an elevated runner. Old lines kept below as history.

- [owner/elevated: needs an elevated shell on the real VM] Item 1: mount `disk.vhdx` read-only, measure the big guest folders, write the numbers into this file.
- [owner/elevated: needs an elevated shell on the real VM] Run `New-TestVm.ps1 -UpdateOnly` and record the guest used space and the `disk.vhdx` size before and after (before: 25.0 GB file).
- [owner/elevated: needs an elevated shell on the real VM] Run `Invoke-DesktopTest.ps1` against the new `clean`.
- [owner/elevated: needs an elevated shell on the real VM] Interrupt test: stop the run during the shrink; the next `-UpdateOnly` finds a usable `clean` (`Reset-TestVm.ps1` only points to `-UpdateOnly`).
- [owner/elevated: needs an elevated shell on the real VM] The real refresh end to end with the redesigned `Wait-CheckpointMerge` / `Get-MergeState`, and `Resume-Shrink` merging leftovers.
- [owner/elevated: needs an elevated shell on the real VM] The `Optimize-VHD` size gain on the real `disk.vhdx`.
- [owner/elevated: needs an elevated shell on the real VM] That the 3-minute `Stop-VmGracefully` wait for Off is enough for the real guest.
- [owner/elevated: needs an elevated shell on the real VM] That `Invoke-Command -AsJob` works over PowerShell Direct, and that `Get-VHD` returns `ParentPath` for the disk chain walk.
- [agent-later] A real `-UpdateOnly` refresh with an interrupted shrink, and the `disk.vhdx` size gain: both need an elevated shell and the Hyper-V VM (headless runs have no elevated shell).

#### Follow-up

- Add `tools/desktop-vm/test-shrink-state.ps1` to `.github/workflows/tools-selftests.yml` (run through `tools/run-selftests-ci-form.ps1` in pwsh and powershell). It is outside this slice's Touches, so it goes in a later slice.
