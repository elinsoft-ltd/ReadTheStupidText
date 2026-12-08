### Slice 493 — Desktop test VM: the monthly refresh cleans update leftovers and shrinks the disk file
**Product:** Shared

*Plan-cleanup check 2026-12-05 (verdict: keep open):* nothing built. `git grep SkipCompact|StartComponentCleanup|Optimize-VHD origin/main -- tools/desktop-vm` finds nothing; `New-TestVm.ps1` last changed by the -UpdateOnly commit 1cd51ca09. No PR beyond the planning PR #1498. Live: `disk.vhdx` is still 26,881,294,336 bytes (25.0 GB, written 2026-10-28), child `.avhdx` 4 MB; D: now 20 GB free (80% used), so the 2026-12-01 emergency has eased but the slice's goal stands. The VM is shared with Dino (maintenance mode applies to RTST only). Items 1-5 are all own work; item 1 and the Verification run need an elevated shell (an owner-run or elevated session step, not a wait). No outside waits.

*In progress: built (items 2-5, in `tools/desktop-vm/New-TestVm.ps1`), the owner/elevated run is pending (item 1 and the Verification section).* Owner asked for it 2026-12-01 ("yes" to: write a planned slice that adds cleanup and shrinking to the VM's monthly refresh).

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/CLAUDE.md`

**resume:** PR #1665 is open and green but the merge gate wants a clean check pass. The check pass (`reviews/s493-medium-check-pass-3.md`, 3 important) found: (1) `New-TestVm.ps1:~643` the cleanup stall token is the constant job state, so a healthy DISM step over 30 min aborts: make the token follow real progress (guest disk/VHD size or a heartbeat) or drop the stall limit for those steps and keep only the 40-min cap; (2) `~863` `Wait-CheckpointMerge -AllowCheckpoints` can return before the `clean-prev` merge has started: wait until no `clean-prev` checkpoint and no `.avhdx` is left; (3) `~896` `Resume-InterruptedShrink` waits 60 min and throws when a leftover checkpoint remains. Items 2 and 3 are the checkpoint-merge wait area, which two fix rounds already touched: redesign it as one function that polls `Get-VMSnapshot` plus the `.avhdx` files with a progress-based stall check, instead of patching again. Nits 4-6 (Get-ChainBytes 0 mid-read, Save-CleanFromBoot ends with a power cut, Get-FreeBytes on UNC) are optional. Then rerun the check pass, list it in the PR Review section and merge (batch release: yes).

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

- [ ] 1. **Measure first (elevated).** Mount `disk.vhdx` read-only, list the big guest folders (`Windows\WinSxS`,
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
- `tools/desktop-vm/Invoke-DesktopTest.ps1` passes one existing desktop flow against the new `clean`.
- `tools/desktop-vm/test-check-dryrun.ps1` still passes.
- Interrupt test: stop the run during the shrink step; the next `-UpdateOnly` (or `Reset-TestVm.ps1`) finds a usable `clean`.

*Changed while building:*
- Built in `tools/desktop-vm/New-TestVm.ps1`: `Invoke-GuestCleanup` (item 2), `Invoke-ShrinkDisk` / `Invoke-ShrinkDiskSafely` (item 3), `Assert-CompactAllowed` (item 4), the `-SkipCompact` switch, and the README and `tools/desktop-vm/CLAUDE.md` lines (item 5).
- The disk copy is taken after the checkpoint merge, not before: the base disk alone lacks the child deltas, so a copy taken first would not be the state of `clean`.
- The shrink uses `Optimize-VHD -Mode Pretrimmed`: Full, Quick and Retrim need the disk mounted read-only, which this unmounted dynamic VHDX does not allow.
- The guest shuts down gracefully before the merge (review 2 finding 3).

## Review

- `reviews/s493-high-pass-1.md`: 3 important, 5 nit; 7 fixed (one a doc rewording), 1 skipped as intended.
- `reviews/s493-medium-pass-2.md`: 3 important, 2 nit; 4 fixed, 1 skipped.

#### From review

review read: reviews/s493-high-pass-1.md findings 8/8 "Resume-InterruptedShrink also runs when 'clean' already exists"
review read: reviews/s493-medium-pass-2.md findings 5/5 "The merge wait can throw while Hyper-V deletes avhdx files."

- Skipped #7 (`reviews/s493-high-pass-1.md`): "Assert-CompactAllowed stops every non-elevated run before any work" - this is what item 4 asks for (fail early with a plain message when the shell is not elevated), and the message names `-SkipCompact`.
- Skipped #5 (`reviews/s493-medium-pass-2.md`): "About 300 lines of new recovery logic (backup, marker, resume, merge wait) have no tests." - the decisions need the Hyper-V cmdlets mocked and a real VM; the interrupt test under Verification covers them, and the caller chose to skip it.

#### Checks run

- `tools/desktop-vm/test-check-dryrun.ps1` passes; `New-TestVm.ps1` parses in pwsh and in Windows PowerShell 5.1.
- No repo suite covers `tools/desktop-vm` (`.github/scripts/run-suite.mjs` does not exist in this repo).

#### Not yet verified

- [owner/elevated: needs an elevated shell on the real VM] Item 1: mount `disk.vhdx` read-only, measure the big guest folders, write the numbers into this file.
- [owner/elevated: needs an elevated shell on the real VM] Run `New-TestVm.ps1 -UpdateOnly` and record the guest used space and the `disk.vhdx` size before and after (before: 25.0 GB file).
- [owner/elevated: needs an elevated shell on the real VM] Run `Invoke-DesktopTest.ps1` against the new `clean`.
- [owner/elevated: needs an elevated shell on the real VM] Interrupt test: stop the run during the shrink; the next `-UpdateOnly` (or `Reset-TestVm.ps1`) finds a usable `clean`.
- [owner/elevated: needs an elevated shell on the real VM] That `Invoke-Command -AsJob` works over PowerShell Direct, and that `Get-VHD` returns `ParentPath` for the disk chain walk.
