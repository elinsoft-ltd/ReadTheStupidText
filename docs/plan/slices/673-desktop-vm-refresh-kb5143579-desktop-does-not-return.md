### Slice 673 — Desktop test VM: refresh fails on KB5143579 and the desktop does not return
**Product:** Shared

*Planned 2026-12-18 (plan-cleanup, moved from Slice 661 item 4); not started.*

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`

Source: Slice 661 item 4 (moved by plan-cleanup 2026-12-18). Blocks Slice 493's measurement.

## What happened (read 2026-12-17 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, `result.txt` = `EXIT 1`)

`Start-ElevatedRefresh.ps1` run 2026-12-17 10:10: round 1 no longer stalled (about 54 min, 4 installed, 1 failed). The cumulative update `2026-12 Security Update (KB5143579) (26300.10251)` failed (result code 4, HRESULT 0x80240022). After the reboot the desktop did not return within about 32 min (`New-TestVm.ps1:385`, screen `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261217-113925-desktop-timeout.png`). The VM was restored to the old `clean`; nothing published.

## Work

- [ ] 1. Read the guest's update log (WindowsUpdate.log / CBS.log) for KB5143579 and find why it fails with 0x80240022 and why the desktop does not return after the reboot.
- [ ] 2. Fix it in the refresh scripts (skip or retry that update, or a longer desktop wait), with a fast self-check where the logic is pure.
- [ ] 3. Run `Start-ElevatedRefresh.ps1` to a published `clean`; `result.txt` reads `EXIT 0`. Re-run `Register-ElevatedRunner.ps1` (elevated) first if `New-TestVm.ps1` or `_common.ps1` changed (the task runs a copy).
- [ ] 4. Record Slice 493's sizes on that `clean`.
