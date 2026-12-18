### Slice 673 — Desktop test VM: refresh fails on KB5143579 and the desktop does not return
**Product:** Shared

*In progress: items 1, 2 and 5 built (item 5 on 2026-12-18) and reviewed. The owner registered the runner and started the refresh 2026-12-18 10:58; that run ended `EXIT 1` (the host could not give the VM 6144 MB). The session run of 18:47 ended `EXIT 1` at 20:14: drive D: filled up. The disk-space decision is made (owner, 2026-12-18 about 20:40: "move it to c drive then"); nothing waits on the owner. Item 5 is built and reviewed. The session moved the VM to C: at 20:42 (`Move-VMStorage` to `C:\RtstDesktopVm\vm`, 40 s). Next: re-register the runner, then item 3 runs again.*

resume: the VM is under `C:\RtstDesktopVm\vm` (read 2026-12-18 20:42: state `Saved`, disk 25.04 GB, one checkpoint `clean`). Re-register the runner (`Register-ElevatedRunner.ps1`, elevated) so the copy in `C:\ProgramData\RtstDesktopVm\runner` has item 5; run `Start-ElevatedRefresh.ps1` (item 3); then item 6.

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/test-update-poll.ps1`, `tools/desktop-vm/test-refresh-memory.ps1`, `tools/desktop-vm/test-shrink-state.ps1`, `.github/workflows/tools-selftests.yml`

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

## Work

- [x] 1. Read the guest's update log (WindowsUpdate.log / CBS.log) for KB5143579 and find why it fails with 0x80240022 and why the desktop does not return after the reboot.
- [x] 2. Fix it in the refresh scripts (skip or retry that update, or a longer desktop wait), with a fast self-check where the logic is pure.
- [ ] 3. (session) Run `Start-ElevatedRefresh.ps1` to a published `clean`; `logs\result.txt` reads `EXIT 0`. First check the host has about 8 GB free (the VM takes 6144 MB); stop only what this session started, and name any other holder. The runner copy was refreshed 2026-12-18 10:58; a new elevated registration is needed only if `New-TestVm.ps1` or `_common.ps1` changes after that.
- [ ] 4. Record Slice 493's sizes on that `clean`.
- [x] 5. Before the VM starts, the refresh checks that the host has the VM's memory free and, if not, ends at once with a plain line naming the needed and the free amount (and the largest memory users), instead of Hyper-V's 0x800705AA. Fast self-check for the pure part.
- [ ] 6. Disk space. (a) Before the VM starts, the refresh checks free space on the VM disk's drive and ends at once with a plain line (needed, free) when the update child disk cannot fit (22.2 GB was not enough room on 2026-12-18). (b) The refresh logs a plain line when Hyper-V pauses the VM (`PausedCritical`, disk full) instead of 25 minutes of "guest not answering". (c) A full build puts the VM's files where the VM now lives (C:, owner 2026-12-18: "move it to c drive then"), not under `<VmRoot>\vm` on D:. (d) The shrink may put its safety copy on another drive when the disk's own drive has no room for it. Fast self-check for the pure parts.

*Changed while building:*
- Item 1: the guest's WindowsUpdate.log and CBS.log were unreadable (the round rolled back to the old `clean`, the VM was Saved). From `refresh.log` and the screenshot `20261217-113925-desktop-timeout.png`: KB5143579 failed 0x80240022 (result code 4) in a round with 4 other installs that needed a reboot. After the reboot the guest sat on "Updates are underway" and the wait ended at 1,917 s, past the 30 min `$UpdateRebootTimeoutMin` (a hard timeout, not the 25 min stall watch). The cause of the slow boot is inferred, not shown by a log. Whether KB5143579 installs on a retry is untested.
- Item 2: `tools/desktop-vm/New-TestVm.ps1` `$UpdateRebootTimeoutMin` 30 -> 90, one sentence in `tools/desktop-vm/README.md`, and two new asserts in `tools/desktop-vm/test-update-poll.ps1` (pass in PowerShell 5.1 and pwsh 7.7.1). The Touches line gained `tools/desktop-vm/test-update-poll.ps1`.
- Main was red: the PR's `test-downloads` check failed 2026-12-18 because three books merged without regenerated Alexa models; fixed on main by PR #2229 (not this slice's change).
- Item 5: `Assert-HostMemoryForVm -Bytes` (helpers `Get-HostMemoryProblemForVm`, `Get-StartMemoryProblem`, `Get-StartMemoryNeedMB`, `Get-VmStartupBytes`, `Get-TopMemoryUsers`, `Test-VmHoldsMemory`) in `tools/desktop-vm/_common.ps1`. It runs only where a run makes its own first planned VM start: in `Update-CleanImage` after `Assert-UpdateOnlyReady` and right before `Restore-CleanCheckpoint -Start` (sized from the VM's configured startup memory), and in the full build before `Remove-ExistingVm` (sized from `$script:VmMemoryBytes`, 6 GB). Never on a recovery path (`Assert-UpdateOnlyReady`, `Resume-Shrink`, `Undo-Shrink`, `Wake-VmForShutdown`, `New-CleanFromBoot`, `Assert-CleanVerified`); `Restore-CleanCheckpoint` is unchanged from before the slice. A VM whose state is not Off or Saved holds its memory and skips the check with a log line. Need = the size plus 512 MB headroom (6656 MB today; the 512 is a guess, not measured). The shrink asks once, without throwing, in `Get-ShrinkSkipReason` and is skipped with a warning when memory is short. `New-VmShell` uses `$script:VmMemoryBytes`. Self-test `tools/desktop-vm/test-refresh-memory.ps1` (in `.github/workflows/tools-selftests.yml`); `test-shrink-state.ps1` stubs the shrink's helper. The check was first spread over every VM start (two fix rounds), then redesigned to this after check pass 2. The message line: "Not enough free memory to start the VM 'rtst-desktop-test': needs 6656 MB, only 3100 MB free. Largest memory users: 24 claude 4.2 GB, 9 chrome 4.0 GB. Close some of them and run it again; the VM was not started and nothing was changed." The Touches line gained `tools/desktop-vm/test-refresh-memory.ps1`, `tools/desktop-vm/test-shrink-state.ps1` and `.github/workflows/tools-selftests.yml`.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\673-medium.md`: Important findings: 0, no check pass needed.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-medium.md` (item 5, medium): 1 important, 5 small. The important one (the check ran only at the start, later VM starts were unchecked) is fixed.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check.md` (check pass on that fix): 1 important, 3 small. The important one (the check inside `New-CleanFromBoot` could refuse the shrink rollback's own boot and end with no usable `clean`) is fixed by the redesign in *Changed while building*, item 5. A check pass on the second fix was required by the merge gate (next entry).
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check-2.md` (check pass on the second fix): 3 important, 6 small. Important: the check ran before `Resume-Shrink` and could refuse a recovery; the full build sized the check from the old VM's memory; a Paused VM was treated as holding no memory. All three fixed by the redesign.
- `D:\ReadTheStupidText-worktrees\reviews\673-5-check-3.md` (check pass on the redesign): 0 important, 5 small. No further review.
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

#### Small review findings (not fixed)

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
- The memory check has not refused a real start: run read-only on the host 2026-12-18 19:03 it printed need 6656 MB, free 7116 MB, and "Free-memory check skipped: 'rtst-desktop-test' is already running" (that was the first design; the redesign has not run on the host). The refusal path (`EXIT 1` with the plain line in `refresh.log`) is shown only by the self-test.
- The runner copy does not have item 5 yet (re-registration is a session step, see resume).
- KB5143579's second-try install, the shrink and the sizes of item 4: the next refresh run, now on C:.
