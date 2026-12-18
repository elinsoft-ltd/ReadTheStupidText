### Slice 673 — Desktop test VM: refresh fails on KB5143579 and the desktop does not return
**Product:** Shared

*In progress: items 1 to 6 done (6d on PR #2241). Open: item 7 (two wrong log lines, not fixed). The refresh run of 2026-12-18 20:44 ended `EXIT 0` (`result.txt` written 22:16:14): `clean` is refreshed and shrunk, the VM is on C:. The disk-space decision was made by the owner, 2026-12-18 about 20:40: "move it to c drive then" (moved at 20:42, `Move-VMStorage` to `C:\RtstDesktopVm\vm`, 40 s). Nothing waits on the owner.*

resume: after PR #2241 merges, re-register the runner (`Register-ElevatedRunner.ps1`, elevated, from main; it was last re-registered 22:16 with item 6 a to c); then item 7.

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/test-update-poll.ps1`, `tools/desktop-vm/test-refresh-memory.ps1`, `tools/desktop-vm/test-shrink-state.ps1`, `tools/desktop-vm/test-refresh-disk.ps1`, `.github/workflows/tools-selftests.yml`

Source: Slice 661 item 4 (moved by plan-cleanup 2026-12-18). Blocks Slice 493's measurement.

## What happened (read 2026-12-17 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, `result.txt` = `EXIT 1`)

`Start-ElevatedRefresh.ps1` run 2026-12-17 10:10: round 1 no longer stalled (about 54 min, 4 installed, 1 failed). The cumulative update `2026-12 Security Update (KB5143579) (26300.10251)` failed (result code 4, HRESULT 0x80240022). After the reboot the desktop did not return within about 32 min (`New-TestVm.ps1:385`, screen `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261217-113925-desktop-timeout.png`). The VM was restored to the old `clean`; nothing published.

## Run of 2026-12-18 10:58 (owner; read 11:12 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, 11 lines, `result.txt` = `EXIT 1`)

The owner ran `Register-ElevatedRunner.ps1` (10:58:03, `OK: task 'Rtst-DesktopVm-Refresh' registered`) and `Start-ElevatedRefresh.ps1` (started 10:58:25). The run never reached Windows Update: `Start-VM` (`_common.ps1:158`) failed with `'rtst-desktop-test' failed to restore. Unable to allocate 6144 MB of RAM: Insufficient system resources exist (0x800705AA)`; the log says the VM was restored to the old `clean`, nothing published. Host at 11:12: 31.7 GB total, 6.5 GB free; largest users: 24 `claude` processes 4.2 GB, Chrome 4.0 GB, 38 `node` 3.7 GB, an Android emulator (`qemu-system-x86_64-headless`, started 09:49) 3.0 GB, 17 `pwsh` 2.1 GB. So the item 2 fix (90 min reboot wait) is still untested.

Owner, 2026-12-18: "I wont check myself, remove it from my tasks and update the plan for the agent to pick up and check".

## Run of 2026-12-18 18:47 (session, elevated; read 20:14 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, `result.txt` = `EXIT 1`)

- Started with 9.6 GB free host memory; the VM started (memory was not the problem this time). Activation ok.
- Round 1 (5 updates): KB890830, a Defender update KB2267602 and `2026-12 .NET Framework Security Update (KB5137299)` (about 20 min) installed; the log's end summary again says `update failed: 2026-12 Security Update (KB5143579) (26300.10251): install failed, result code 4, HRESULT 0x80240022`. The reboot after round 1 came back: the "waiting for the rebooted desktop" wait reached at least 1,197 s (about 20 min) and round 2 then started, so the 90 min limit of item 2 held.
- Round 2: KB5143579 alone, downloading 1 to 2 min, installing from minute 4. At 19:49:26 Hyper-V paused the VM: events 12635/12636 `Virtual hard disk '...\vm\disk_677BC1C4-....avhdx' ... Current status: Disk Full` and 18524 `'rtst-desktop-test' was paused for critical error`; VM state `PausedCritical`. Drive D: had 0.33 GB free; the checkpoint's child disk had grown to 22.16 GB beside the 25.04 GB `disk.vhdx`.
- The log showed only `guest not answering` for 25 min, then `stalled: Windows Update round 2 (no progress for 25 min); screen: D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261218-201438-stalled.png`, `Refresh not published: the VM was restored to the old 'clean'`. After it: VM `Saved`, one checkpoint `clean` (28/10/2026 18:17:00), child disk 0 GB, D: back to 21.5 GB free (so D: had about 21.5 GB free at the start).
- Conclusion: D: (98 GB, about 50 GB of repos and worktrees besides the VM) is too small for a refresh. The update child disk reached 22.16 GB with the last update unfinished. The shrink then refuses unless free space on the disk's drive is at least the chain's size plus 5 GB (`$ShrinkRoomExtraBytes`, `Get-ShrinkSkipReason`): about 25.0 + 22.2 + 5 = 52 GB at that moment. So a refresh with a shrink needs about 75 GB free at the start, and D: had 21.5 GB. Whether KB5143579 installs on its second try is still unknown (the disk filled during it). The session did not check free disk space before starting the run.
- Decision (owner, 2026-12-18 about 20:40, after the question of 20:05): "move it to c drive then". Read at about 20:41: C: had 87.7 GB free, D: 22.6 GB. At 20:42 the session ran `Move-VMStorage -VMName rtst-desktop-test -DestinationStoragePath C:\RtstDesktopVm\vm` (40 s). Read after it: VM `Saved`, path `C:\RtstDesktopVm\vm`, disk `C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx` 25.04 GB, one checkpoint `clean` with the same id as before (9b51be17-9a69-4bed-b398-464e41c478d8; Hyper-V now shows its creation time as 18/12/2026 20:42:24, the move's time), C: 60.3 GB free. Only empty folders are left under `D:\ReadTheStupidText-worktrees\_desktop-vm\vm`; `screens`, `media` and `crash-evidence` stay on D: (the scripts' `-VmRoot`). With the VM on C: (about 62 GB free) the updates fit. The shrink is likely skipped by its own room check (it needs the update size to stay under about 16 GB), which leaves `clean` published and the disk unshrunk.

## Run of 2026-12-18 20:44 (session; facts read live by the coordinator)

Started 20:44 with the VM on C: (60.3 GB free). Log: `Free-memory check ok: needs 6656 MB, 10322 MB free.` Ended `EXIT 0` (`result.txt` written 22:16:14); it took 93 minutes.

- Round 1: found 5, installed 4, failed 1 (KB5143579, result code 4, HRESULT 0x80240022), then a reboot.
- Round 2: found 2, installed 2, failed 0, including `installed 2026-12 Security Update (KB5143579) (26300.10251)`. The desktop came back 341 s after that reboot. Round 3: found 0.
- So KB5143579 fails on its first try and installs on the retry after a reboot. The 90-minute reboot limit of item 2 was not needed this time (the waits were about 20 minutes and 341 s).
- Guest cleanup: used space 28.8 GB before, 26.1 GB after.
- New `clean` taken 22:11:55; the old one was merged away. The update layer reached 23.9 GB on disk before the merge; after the merge the disk was 26.8 GB and C: had 69.1 GB free, so the shrink had room and ran. (The session's forecast that it would skip was wrong: it compared against the unmerged chain.)
- Shrink states: merged, backup-made (copy 26.8 GB beside the disk), optimized, clean-retaken, verified. Final `clean` created 22:16:04.
- Final line: "Done. Checkpoint 'clean' replaced; the VM is off; checkpoint: clean; disk shrink: shrunk 0.0 GB -> 26.8 GB. Windows: Microsoft Windows 11 Enterprise Evaluation 26H2 (build 26300.10251). Windows Update is off. Took 93 minutes." VM licence: 38 days left.
- Read after it (22:16:29): VM `Off`, path `C:\RtstDesktopVm\vm`, one checkpoint `clean`, `disk.vhdx` 26.85 GB plus a 1.02 GB checkpoint child, no safety copy or marker left, C: 69.3 GB free, D: 47 GB free. The runner was re-registered at 22:16 from the primary checkout (main, with item 6 a to c).
- Two log lines in this run are wrong, see item 7.

## Work

- [x] 1. Read the guest's update log (WindowsUpdate.log / CBS.log) for KB5143579 and find why it fails with 0x80240022 and why the desktop does not return after the reboot.
- [x] 2. Fix it in the refresh scripts (skip or retry that update, or a longer desktop wait), with a fast self-check where the logic is pure.
- [x] 3. (session) Run `Start-ElevatedRefresh.ps1` to a published `clean`; `logs\result.txt` reads `EXIT 0`. Done: `EXIT 0`, written 2026-12-18 22:16:14 (run of 20:44 above). The runner was re-registered at 22:16 with item 6 a to c.
- [x] 4. Record Slice 493's sizes on that `clean`. Done, see *Changed while building*, item 4. Slice 493's own file is updated in the index pass, not here.
- [x] 5. Before the VM starts, the refresh checks that the host has the VM's memory free and, if not, ends at once with a plain line naming the needed and the free amount (and the largest memory users), instead of Hyper-V's 0x800705AA. Fast self-check for the pure part.
- [x] 6. Disk space. Fast self-check for the pure parts.
  - [x] 6a. Before the VM starts, the refresh checks free space on the VM disk's drive and ends at once with a plain line (needed, free) when the update child disk cannot fit (22.2 GB was not enough room on 2026-12-18).
  - [x] 6b. The refresh ends with a plain line when Hyper-V pauses the VM (`PausedCritical`, disk full) instead of 25 minutes of "guest not answering".
  - [x] 6c. A full build puts the VM's files where the VM now lives (C:, owner 2026-12-18: "move it to c drive then"), not under `<VmRoot>\vm` on D:.
  - [x] 6d. The shrink may put its safety copy on another drive when the disk's own drive has no room for it. Built, reviewed (PR #2241).
- [ ] 7. Two log lines are wrong (found in the run of 20:44, not fixed). Fast self-check for the pure parts.
  - (a) The shrink prints "Disk file before the shrink: 0.0 GB" and "shrunk 0.0 GB -> 26.8 GB": the before size reads as 0.
  - (b) The run ends with "WARNING: Refresh finished with a problem: update failed: ... KB5143579 ... install failed" although the same update installed in round 2. A first-try failure that a later round installs must not be reported as a problem at the end.

*Changed while building:*
- Item 1: the guest's WindowsUpdate.log and CBS.log were unreadable (the round rolled back to the old `clean`, the VM was Saved). From `refresh.log` and the screenshot `20261217-113925-desktop-timeout.png`: KB5143579 failed 0x80240022 (result code 4) in a round with 4 other installs that needed a reboot. After the reboot the guest sat on "Updates are underway" and the wait ended at 1,917 s, past the 30 min `$UpdateRebootTimeoutMin` (a hard timeout, not the 25 min stall watch). The cause of the slow boot is inferred, not shown by a log. Whether KB5143579 installs on a retry is untested.
- Item 2: `tools/desktop-vm/New-TestVm.ps1` `$UpdateRebootTimeoutMin` 30 -> 90, one sentence in `tools/desktop-vm/README.md`, and two new asserts in `tools/desktop-vm/test-update-poll.ps1` (pass in PowerShell 5.1 and pwsh 7.7.1). The Touches line gained `tools/desktop-vm/test-update-poll.ps1`.
- Main was red: the PR's `test-downloads` check failed 2026-12-18 because three books merged without regenerated Alexa models; fixed on main by PR #2229 (not this slice's change).
- Item 4 (sizes for Slice 493, read from the run of 20:44):
  - Disk file before the refresh: 25.04 GB (the old `clean`'s base, 2026-10-28 image).
  - Merged disk before `Optimize-VHD -Mode Pretrimmed`: 26.85 GB (the size of the safety copy). After it: 26.85 GB. The optimise step reclaimed nothing measurable (0.0 GB).
  - The guest cleanup freed 2.7 GB inside the guest (28.8 -> 26.1 GB).
  - Net: the refreshed image is 1.8 GB larger than the old one and holds the December 2026 updates.
  - Slice 493's own file is updated in the index pass, not here.
- Item 5: `Assert-HostMemoryForVm -Bytes` (helpers `Get-HostMemoryProblemForVm`, `Get-StartMemoryProblem`, `Get-StartMemoryNeedMB`, `Get-VmStartupBytes`, `Get-TopMemoryUsers`, `Test-VmHoldsMemory`) in `tools/desktop-vm/_common.ps1`. It runs only where a run makes its own first planned VM start: in `Update-CleanImage` after `Assert-UpdateOnlyReady` and right before `Restore-CleanCheckpoint -Start` (sized from the VM's configured startup memory), and in the full build before `Remove-ExistingVm` (sized from `$script:VmMemoryBytes`, 6 GB). Never on a recovery path (`Assert-UpdateOnlyReady`, `Resume-Shrink`, `Undo-Shrink`, `Wake-VmForShutdown`, `New-CleanFromBoot`, `Assert-CleanVerified`); `Restore-CleanCheckpoint` is unchanged from before the slice. A VM whose state is not Off or Saved holds its memory and skips the check with a log line. Need = the size plus 512 MB headroom (6656 MB today; the 512 is a guess, not measured). The shrink asks once, without throwing, in `Get-ShrinkSkipReason` and is skipped with a warning when memory is short. `New-VmShell` uses `$script:VmMemoryBytes`. Self-test `tools/desktop-vm/test-refresh-memory.ps1` (in `.github/workflows/tools-selftests.yml`); `test-shrink-state.ps1` stubs the shrink's helper. The check was first spread over every VM start (two fix rounds), then redesigned to this after check pass 2. The message line: "Not enough free memory to start the VM 'rtst-desktop-test': needs 6656 MB, only 3100 MB free. Largest memory users: 24 claude 4.2 GB, 9 chrome 4.0 GB. Close some of them and run it again; the VM was not started and nothing was changed." The Touches line gained `tools/desktop-vm/test-refresh-memory.ps1`, `tools/desktop-vm/test-shrink-state.ps1` and `.github/workflows/tools-selftests.yml`.
- Item 6 (a) to (c):
  - (a) `Assert-DiskRoomForVm` and the pure `Get-StartDiskProblem` in `tools/desktop-vm/_common.ps1` run beside the memory check, only at a run's own first planned VM start: in `Update-CleanImage` before `Restore-CleanCheckpoint -Start`, and in the full build before the old VM is touched. Never on a recovery path. A refresh needs 30 GB free on the VM disk's drive (`$script:RefreshDiskNeedBytes`; 22.2 GB was not enough on 2026-12-18). The full build needs 30 GB (`$script:BuildDiskNeedBytes`) on the new disk's drive, counting back the old VM's own disk files on that drive. The message line: "Not enough free disk space for the VM 'rtst-desktop-test': drive C: needs 30.0 GB, only 22.2 GB free. Free some space on drive C: and run it again; the VM was not started and nothing was changed." (the drive and sizes are examples).
  - (b) `Assert-VmNotPaused` and the pure `Get-PausedVmProblem` are called from `Step-StallWatch`, so every wait sees a `PausedCritical` VM on its next poll: a screenshot, then one plain line: "Hyper-V paused the VM 'rtst-desktop-test' (state PausedCritical: its disk is full): drive C: has 0.3 GB free. Free space on drive C: and run it again; screen: <png>" (the drive and figure are examples). Plain `Paused` does not throw. The refresh's existing failure path restores the old `clean`.
  - (c) New parameter `-VmStorageDir` (default `$script:DefaultVmStorageDir` = `C:\RtstDesktopVm\vm`), checked once by `Resolve-VmStorageDir` (absolute with a drive letter, not a drive root). `-VmRoot` keeps `screens`, `media`, `crash-evidence` and `sign`. A `-Force` full build deletes no folder. It reads the old VM's disk chain once, keeps only files named `disk.vhdx` or `disk_*.avhdx` that lie inside the VM's own Hyper-V folder, or directly beside it when the folder's leaf is the VM name (`Select-DeletableVmFiles`), runs `Remove-VM`, then deletes exactly those files (a 60 s wait for a file in use, one throw naming leftovers). Other files are kept and named in a warning. A file already at the new disk's path that is not the old VM's stops the build before the old VM is touched. It reads no other VM.
  - `Get-FreeBytes` moved to `_common.ps1`. Self-test `tools/desktop-vm/test-refresh-disk.ps1`, listed in `.github/workflows/tools-selftests.yml`.
  - The delete path took a first build, two fix rounds, a redesign (the other-VM read was removed) and one small fix.
- Item 6d (the shrink's safety copy may go to another drive), in `tools/desktop-vm/New-TestVm.ps1`:
  - Where the copy goes: beside the disk when the disk's drive has the chain + 5 GB (unchanged, decided from that drive alone); otherwise to one fixed folder `<VmRoot>\shrink-backup\` when that is another drive with the chain + 5 GB free and the disk's drive has the largest child disk + 5 GB for the merge (`Select-ShrinkBackupPlace`, `Get-LargestChildBytes`; the merge figure is an estimate, the Hyper-V docs give none); otherwise the shrink is skipped with a line naming both drives. `Get-ShrinkSkipReason` makes the choice before anything changes; a run that resumes at 'merged' with no copy chooses again (`Set-ShrinkBackupPlaceNow`).
  - The marker `disk.vhdx.shrink-state` is `<state> <place>` on one line (one word = the old format = beside), written before the first copied byte. `Get-ShrinkBackupPath` is the one function that names the copy (two copies at once is a plain stop).
  - A copy the marker places on the other drive that cannot be read stops the run with one plain line and changes nothing (`Assert-ShrinkBackupVisible`), so a missing drive is never read as "no copy".
  - `Restore-ShrinkBackup`: same drive is one `Move-Item` as before. Another drive: the marker says `backup-made`, the copy goes to `disk.vhdx.restore-partial` and is renamed over the disk (in place when there is no room for a second copy); it prints what it copies and its size, writes `rolled-back <place>` and `Invoke-ShrinkFrom` retakes `clean`. A copy that cannot be deleted afterwards is a warning (`Remove-RestoredBackup`) and is deleted at 'verified' (`Remove-ShrinkLeftovers`).
  - With the sizes of 2026-12-18 after the merge (26.8 GB disk, C: 69 GB free) the copy fits beside the disk, so the other-drive path has never run for real. Self-test cases in `tools/desktop-vm/test-shrink-state.ps1`; one sentence changed in `tools/desktop-vm/README.md`.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\673-medium.md`: Important findings: 0, no check pass needed.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-medium.md` (item 5, medium): 1 important, 5 small. The important one (the check ran only at the start, later VM starts were unchecked) is fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check.md` (check pass on that fix): 1 important, 3 small. The important one (the check inside `New-CleanFromBoot` could refuse the shrink rollback's own boot and end with no usable `clean`) is fixed by the redesign in *Changed while building*, item 5. A check pass on the second fix was required by the merge gate (next entry).
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check-2.md` (check pass on the second fix): 3 important, 6 small. Important: the check ran before `Resume-Shrink` and could refuse a recovery; the full build sized the check from the old VM's memory; a Paused VM was treated as holding no memory. All three fixed by the redesign.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check-3.md` (check pass on the redesign): 0 important, 5 small. No further review.
- `D:\ReadTheStupidText-worktrees\reviews\673-6-high.md` (item 6 a to c, first review, high): 3 important, 4 small. Important: the build's delete guard compared the drive root as a plain string; it deleted `$VmStorageDir` and not the folder the old VM lives in; the reclaimed-space credit counted every file under that folder. All fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-6-check.md` (check pass on those fixes): 3 important, 4 small. Important: the disk-chain walk deleted a parent disk that may belong to another VM; a file in the way of the new disk was found only after the old VM was deleted; the first locked file ended the delete loop. All fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-6-check-2.md` (required by the merge gate after the second fix): 3 important, 3 small. Important: the other-VM disk list never returned anything; its "unreadable" safeguard was too narrow; the 60 s wait for a locked file printed nothing. All fixed (the redesign removed the other-VM read; the wait prints a line).
- `D:\ReadTheStupidText-worktrees\reviews\673-6-check-3.md` (on the redesign): 1 important, 4 small. Important: a VM made by a full build has its disk outside `(Get-VM).Path`, so every `-Force` build refused. Fixed (the rule also takes the folder's parent when its leaf is the VM name).
- `D:\ReadTheStupidText-worktrees\reviews\673-6-check-4.md` (on the last fix): 0 important, 2 small. No further review.
- `D:\ReadTheStupidText-worktrees\reviews\673-6d-high.md` (item 6d, first review, high): 4 important, 6 small. Important: a copy on a missing drive read as "no copy"; the same-drive path read the other drive first; a failed delete of the copy after a good restore was reported as no usable `clean`; the cross-drive rollback copy printed nothing. All fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-6d-check.md` (check pass on those fixes): 1 important, 3 small. Important: a locked copy after a good cross-drive restore still stopped the rollback before `clean` was retaken. Fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-6d-check-2.md` (required by the merge gate after that fix): 0 important, 1 small. No further review.
- Checks for item 6d after the last fix: `test-shrink-state`, `test-refresh-disk`, `test-refresh-memory`, `test-check-dryrun` and `tools/phone/test-duplicate-functions.ps1` exit 0 in pwsh 7.7.1 and Windows PowerShell 5.1; parse of the changed scripts, `line-endings.mjs` and `control-chars.mjs` exit 0. A full `run-checks` pass runs separately; its result is not recorded here.
- Checks for item 6 after the last fix: `test-refresh-disk`, `test-refresh-memory`, `test-shrink-state`, `test-check-dryrun`, `tools/phone/test-duplicate-functions.ps1` passed in pwsh 7.7.1 and Windows PowerShell 5.1; parse of the changed scripts, `line-endings.mjs` and `control-chars.mjs` passed. A full `run-checks` pass runs separately; its result is not recorded here.
- Checks after the redesign: `test-refresh-memory`, `test-update-poll`, `test-memory-guard`, `test-shrink-state`, `test-check-dryrun`, `tools/phone/test-duplicate-functions.ps1` exit 0 in pwsh 7.7.1 and Windows PowerShell 5.1; parse of the changed scripts, `line-endings.mjs`, `control-chars.mjs` exit 0.
- Checks for item 5 (earlier design): `test-refresh-memory`, `test-update-poll`, `test-memory-guard`, `test-shrink-state`, `test-check-dryrun`, `test-crash-evidence`, `tools/phone/test-duplicate-functions.ps1` exit 0 in pwsh 7.7.1 and Windows PowerShell 5.1; PSScriptAnalyzer no new error in both; actionlint, `control-chars.mjs`, `line-endings.mjs` exit 0. The first checks run failed `test-duplicate-functions.ps1` (a second `Test-VmRunning`); the helper was renamed `Test-VmIsRunning`, and later (the redesign) replaced by `Test-VmHoldsMemory`, the final name.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/673-medium.md findings 5/5 "One 90 min reboot wait can use most of the default -UpdateTimeoutMin 120 budget"
- No important finding, so nothing was fixed. The 5 small findings are listed below, none fixed.
- review read: D:/ReadTheStupidText-worktrees/reviews/673-5-medium.md findings 6/6 "The check runs once at the start, but the VM is started again after the shrink"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-5-check.md findings 4/4 "also runs in the rollback's 'rolled-back' step, which has no recovery"
- Both important findings applied.
- review read: D:/ReadTheStupidText-worktrees/reviews/673-5-check-2.md findings 9/9 "A shrink recovery can still be refused by the memory pre-check"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-5-check-3.md findings 5/5 "The check reads Win32_OperatingSystem.FreePhysicalMemory"
- All three important findings of check-2 applied (redesign). Small findings still true in the code are listed below, none fixed; those the redesign made obsolete (empty catch, Running-only skip, the check inside `Restore-CleanCheckpoint` and `Wake-VmForShutdown`, the old VM's size on a full build, no run of `Assert-HostMemoryForVm` with fakes) are removed.
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6-high.md findings 7/7 "`Remove-ExistingVm` deletes `$VmStorageDir`, not the folder the existing VM actually lives in"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6-check.md findings 7/7 "Remove-OldVmFiles deletes after Remove-VM with `$ErrorActionPreference = 'Stop'`"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6-check-2.md findings 6/6 "Get-OtherVmDiskPaths never returns another VM's disk files"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6-check-3.md findings 5/5 "A VM that a full build created has its disks OUTSIDE `(Get-VM).Path`"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6-check-4.md findings 2/2 "The parent-folder branch rests on (Get-VM).Path being"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6d-high.md findings 10/10 "A backup on a missing or unreadable drive is read as"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6d-check.md findings 4/4 "A copy that cannot be deleted after a good cross-drive restore still ends the run with no 'clean'"
- review read: D:/ReadTheStupidText-worktrees/reviews/673-6d-check-2.md findings 1/1 "The 'verified' step deletes the copy with plain Remove-Item"
- All 5 important findings of item 6d applied (none skipped). Small findings of item 6d that still apply to the code are listed below, none fixed.
- All 10 important findings of item 6 applied (none skipped). Small findings of item 6 that still apply to the code are listed below, none fixed; the later rounds fixed or removed the rest (the drive-root string compare, the other-VM read and its tests, the raw-string path compare, the missing wait output, the unvalidated `-VmStorageDir`).

#### For CLAUDE.md

- `tools/desktop-vm/CLAUDE.md`, the shrink line: replace "the shrink needs an elevated shell and the disk's size + 5 GB free on its drive" with "the shrink needs an elevated shell and the chain's size + 5 GB free for its safety copy, beside the disk or, when the disk's drive is short, in `<VmRoot>\shrink-backup\` on another drive (that drive needs the chain + 5 GB, and the disk's drive the largest child disk + 5 GB for the merge); never delete either copy by hand while `disk.vhdx.shrink-state` exists, the marker's second word says where the copy is". (Slice 673: docs/plan/slices/673-desktop-vm-refresh-kb5143579-desktop-does-not-return.md; reviews/673-6d-high.md #9)

#### Small review findings (not fixed)

- tools/desktop-vm/New-TestVm.ps1:1404 the merge-room estimate (largest child disk + 5 GB) is below the old chain-size rule and the Hyper-V docs give no figure; if wrong the merge fills the disk's drive and the rollback has no room either (reviews/673-6d-high.md #5)
- tools/desktop-vm/New-TestVm.ps1:1321 a `.restore-partial` (or `.shrink-backup.partial`) left by a killed run is counted as used space before the room check, though the next copy overwrites it; the rollback can take the in-place branch when a rename-over was possible (reviews/673-6d-high.md #6)
- tools/desktop-vm/New-TestVm.ps1:1113 a stale copy in the other place overrides the place just chosen, and a full build does not look for leftovers (`Start-ShrinkMachine` never calls `Get-ShrinkBackupPath`), so a leftover can end in the two-copies stop on a fresh VM (reviews/673-6d-high.md #7)
- tools/desktop-vm/New-TestVm.ps1:1321 the in-place rollback copy (no room for a second copy) checks no room first, and a 0-byte disk right after its truncation may make `Get-VHD` throw so the next run cannot start the recovery by itself (not confirmed, needs a real VM) (reviews/673-6d-high.md #8)
- tools/desktop-vm/New-TestVm.ps1:1166 `Assert-ShrinkBackupVisible` also stops recoveries that never read the copy (`optimized`, `clean-retaken`, a `verified` with the drive gone); nothing is lost, the VM waits for the drive (reviews/673-6d-check.md #2)
- tools/desktop-vm/New-TestVm.ps1:1197 `Remove-ShrinkLeftovers` deletes the marker even when the copy could not be deleted, leaving a copy with no marker; the next run reads it as an interrupted shrink and finishes at 'verified' (reviews/673-6d-check.md #3, reviews/673-6d-check-2.md #1)

- tools/desktop-vm/_common.ps1:54 the PausedCritical line says "its disk is full" without checking it; Hyper-V also pauses for lost storage, and when the drive cannot be read the line shows 0.0 GB free (reviews/673-6-high.md #5)
- tools/desktop-vm/_common.ps1:234 `Assert-VmNotPaused` also throws in recovery waits (rollback boots, merge waits), and `Stop-VmGracefully` / `Wake-VmForShutdown` do not resume a PausedCritical VM, so such a rollback ends with the VM still paused (reviews/673-6-high.md #6)
- tools/desktop-vm/New-TestVm.ps1:1364 `-Force` missing with the VM present: the disk-room check or the "already exists and does not belong to the VM" line comes before the "Use -Force" line, so the owner is told the wrong thing (reviews/673-6-check-3.md #2, reviews/673-6-check-2.md #6)
- tools/desktop-vm/_common.ps1:154 a locked file after `Remove-VM` ends the build with the old VM gone; on the rerun a leftover `disk.vhdx` reads "does not belong to the VM", with no hint it is the old VM's (reviews/673-6-check-3.md #3)
- tools/desktop-vm/_common.ps1:111 `Get-VmDiskChainInfo` ends a chain silently when `Get-VHD` fails on a file, even under `-Strict`; a parent is then never listed or deleted (reviews/673-6-check-3.md #4, reviews/673-6-check.md #4)
- tools/desktop-vm/New-TestVm.ps1:278 `Remove-ExistingVm` leaves the old VM's empty folders and any file under another name, and nothing says so (reviews/673-6-check-3.md #5)
- tools/desktop-vm/_common.ps1:98 the "Not deleting disk files" warning names only the VM's own folder, though the rule also covers its parent when the leaf is the VM name (reviews/673-6-check-4.md #1)
- tools/desktop-vm/_common.ps1:131 the parent-folder rule rests on `(Get-VM).Path` being `<storage>\<VmName>`, read from evidence and tests, not from a live build (reviews/673-6-check-4.md #2)
- tools/desktop-vm/New-TestVm.ps1:42 `Resolve-VmStorageDir` also runs in `-UpdateOnly`, which ignores the path, so a bad `-VmStorageDir` fails a refresh; the runner passes none (reviews/673-6-check.md #6)
- tools/desktop-vm/_common.ps1:69 `Resolve-VmStorageDir` refuses only a drive root; a `subst` drive, a junction or `C:\Windows` passes and the room check reads the mapped drive (reviews/673-6-check.md #7)
- tools/desktop-vm/test-refresh-disk.ps1:184 the tests stub `Get-VmDiskChainInfo`, so the real chain walk, snapshot listing and a failing `Get-VHD` never run (reviews/673-6-check.md #5, reviews/673-6-check-2.md #4, reviews/673-6-high.md #7)

- tools/desktop-vm/_common.ps1:45 `Get-TopMemoryUsers` adds WorkingSet64, so shared pages count several times and the "largest users" figures can read high (reviews/673-5-medium.md #3)
- tools/desktop-vm/_common.ps1:1 the runner's admin-only copy is stale until `Register-ElevatedRunner.ps1` runs again (reviews/673-5-medium.md #6; recorded as the resume step)
- tools/desktop-vm/New-TestVm.ps1:1096 `New-CleanFromBoot` boots many minutes after the shrink's one memory check, with no check; memory lost in that window fails the boot (reviews/673-5-check-2.md #9; by design, a recovery path never refuses)
- tools/desktop-vm/New-TestVm.ps1:1236 the shrink skip text says the host "could not start the VM again" and ends "run it again; the VM was not started and nothing was changed", though nothing was started and the refresh is already published (reviews/673-5-check-2.md #7, reviews/673-5-check-3.md #2)
- tools/desktop-vm/_common.ps1:82 the check reads `FreePhysicalMemory` (free list only, not the standby cache), so it may refuse a start that would work (reviews/673-5-check-3.md #1)
- tools/desktop-vm/New-TestVm.ps1:1324 in a full build the memory check runs after `Get-EvalIso`, which may download a multi-GB ISO first (reviews/673-5-check-3.md #3)
- tools/desktop-vm/_common.ps1:67 the failure is a bare `throw` of a string, so the plain line arrives inside PowerShell's multi-line error block (reviews/673-5-check-3.md #4)
- tools/desktop-vm/test-refresh-memory.ps1:33 the wiring checks read source text (and `Get-FunctionBody` ignores its `$Next` argument); no run of `Update-CleanImage` with stubs shows "throw, no state change, lock released" (reviews/673-5-check-3.md #5, reviews/673-5-check-2.md #8)

- tools/desktop-vm/New-TestVm.ps1:50 only the reboot wait changed (30 -> 90); the slice is not done until the elevated refresh reads EXIT 0 (reviews/673-medium.md #1)
- tools/desktop-vm/README.md:67 the claim that a dead guest ends through the 25 min stall watch is wrong when the guest CPU is busy (reviews/673-medium.md #2)
- tools/desktop-vm/New-TestVm.ps1:65 `$UpdateOnlyDesktopTimeoutMin` stays at 15 min for the desktop-only wait (reviews/673-medium.md #3)
- tools/desktop-vm/test-update-poll.ps1:53 the new check reads the source text with a regex; a rename gives an empty match and a misleading failure (reviews/673-medium.md #4)
- tools/desktop-vm/New-TestVm.ps1:50 a long reboot wait can use most of the default 120 min update budget (reviews/673-medium.md #5)

#### Not yet verified

- **Owner step done 2026-12-18:** the runner was re-registered (10:58:03) and the refresh started (10:58:25); owner: "I ran it 6 minutes ago". It ended `EXIT 1` on host memory, see the run section above.
- The memory check's ok path ran on a real refresh (2026-12-18 20:44: "Free-memory check ok: needs 6656 MB, 10322 MB free."). Its refusal path (`EXIT 1` with the plain line in `refresh.log`) is shown only by the self-test.
- The disk-space refusal and the paused-VM line have run only in the self-test (stubs), not on a real short drive or a really paused VM.
- The `-Force` full build's delete path has never run against Hyper-V: `Remove-VM` and the `(Get-VM).Path` layout of a freshly built VM are read from the docs and from the old folder on D:, not from a live build.
- Item 6d's other-drive copy and cross-drive rollback have only run in the self-test (stubs, temp folders), never against a real second drive or Hyper-V.
- Verified by the run of 2026-12-18 20:44 and removed from this list: KB5143579's second-try install, the shrink, and item 4's sizes.
