### Slice 661 — Desktop test VM: the -UpdateOnly refresh stalls in Windows Update round 1
**Product:** Shared

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`

Source: owner's session 2026-12-16 ("do them!" on the night list; Slice 600's task was registered that session and the
refresh run twice through it). Blocks Slice 493's measurement (item 1 and its Verification section).

## What happened (read 2026-12-16)

Both runs of `tools/desktop-vm/Start-ElevatedRefresh.ps1` (08:30 and 09:00 local, through the `Rtst-DesktopVm-Refresh`
task) failed the same way:

- Desktop up, Windows Update turned on, `Default Switch` attached, activation OK.
- `updates round 1/6` installed 1/5 (KB890830) and 4/5 (KB5137299, .NET Framework security update) for ~15 min,
  then printed `starting` (that is, `Write-UpdateNote` got no `status.json`) every minute for 10 min.
- `_common.ps1:123` threw `stalled: Windows Update round 1 (no progress for 10 min)`; the VM was restored to the old
  `clean`; `disk.vhdx` unchanged (26,881,294,336 bytes, 2026-10-28).
- Stall screens: `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261216-085830-stalled.png` and
  `...\20261216-092616-stalled.png`: an idle, signed-in desktop, no dialog, no update UI.

Not known yet (the builder finds out first, from the guest): whether the guest rebooted by itself after the .NET
update (status file gone or unreadable after reboot), whether the guest task still ran, or whether the host's poll
(PowerShell Direct) failed and was read as "no status". `Assert-UpdateTaskAlive` did not fire, so the host never saw
the task in a non-Running state.

## Work

1. Reproduce with a run that logs, per poll, which of `Status`, `Result`, `TaskState`, `Rx`, `Cpu` came back and the
   guest's last boot time; read the guest's update log in `$dir` before the restore.
2. Fix the cause found (for example: treat a guest boot newer than the round's start as "round ended, reboot", or
   count CPU/Rx movement and a Running task as progress so the stall watch does not fire while TiWorker works).
3. Fast self-check in the repo's desktop-vm tests for the new rule.
4. Run the refresh through `Start-ElevatedRefresh.ps1` to a published `clean`, then record Slice 493's sizes there.

## Verification

- `Start-ElevatedRefresh.ps1` exits 0 and `%ProgramData%\RtstDesktopVm\logs\result.txt` reads `EXIT 0`.
- Re-run `Register-ElevatedRunner.ps1` (elevated) after changing `New-TestVm.ps1` or `_common.ps1`: the task runs a copy.
