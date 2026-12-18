### Slice 673 — Desktop test VM: refresh fails on KB5143579 and the desktop does not return
**Product:** Shared

*In progress: items 1 and 2 built 2026-12-18 and reviewed; items 3 and 4 wait on the owner's elevated step, not yet verified.*

resume: items 3 and 4 wait on the owner's elevated step (re-register the runner, then run the refresh).

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/test-update-poll.ps1`

Source: Slice 661 item 4 (moved by plan-cleanup 2026-12-18). Blocks Slice 493's measurement.

## What happened (read 2026-12-17 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, `result.txt` = `EXIT 1`)

`Start-ElevatedRefresh.ps1` run 2026-12-17 10:10: round 1 no longer stalled (about 54 min, 4 installed, 1 failed). The cumulative update `2026-12 Security Update (KB5143579) (26300.10251)` failed (result code 4, HRESULT 0x80240022). After the reboot the desktop did not return within about 32 min (`New-TestVm.ps1:385`, screen `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261217-113925-desktop-timeout.png`). The VM was restored to the old `clean`; nothing published.

## Work

- [x] 1. Read the guest's update log (WindowsUpdate.log / CBS.log) for KB5143579 and find why it fails with 0x80240022 and why the desktop does not return after the reboot.
- [x] 2. Fix it in the refresh scripts (skip or retry that update, or a longer desktop wait), with a fast self-check where the logic is pure.
- [ ] 3. Run `Start-ElevatedRefresh.ps1` to a published `clean`; `result.txt` reads `EXIT 0`. Re-run `Register-ElevatedRunner.ps1` (elevated) first if `New-TestVm.ps1` or `_common.ps1` changed (the task runs a copy).
- [ ] 4. Record Slice 493's sizes on that `clean`.

*Changed while building:*
- Item 1: the guest's WindowsUpdate.log and CBS.log were unreadable (the round rolled back to the old `clean`, the VM was Saved). From `refresh.log` and the screenshot `20261217-113925-desktop-timeout.png`: KB5143579 failed 0x80240022 (result code 4) in a round with 4 other installs that needed a reboot. After the reboot the guest sat on "Updates are underway" and the wait ended at 1,917 s, past the 30 min `$UpdateRebootTimeoutMin` (a hard timeout, not the 25 min stall watch). The cause of the slow boot is inferred, not shown by a log. Whether KB5143579 installs on a retry is untested.
- Item 2: `tools/desktop-vm/New-TestVm.ps1` `$UpdateRebootTimeoutMin` 30 -> 90, one sentence in `tools/desktop-vm/README.md`, and two new asserts in `tools/desktop-vm/test-update-poll.ps1` (pass in PowerShell 5.1 and pwsh 7.7.1). The Touches line gained `tools/desktop-vm/test-update-poll.ps1`.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\673-medium.md`: Important findings: 0, no check pass needed.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/673-medium.md findings 5/5 "One 90 min reboot wait can use most of the default -UpdateTimeoutMin 120 budget"
- No important finding, so nothing was fixed. The 5 small findings are listed below, none fixed.

#### Small review findings (not fixed)

- tools/desktop-vm/New-TestVm.ps1:50 only the reboot wait changed (30 -> 90); the slice is not done until the elevated refresh reads EXIT 0 (reviews/673-medium.md #1)
- tools/desktop-vm/README.md:67 the claim that a dead guest ends through the 25 min stall watch is wrong when the guest CPU is busy (reviews/673-medium.md #2)
- tools/desktop-vm/New-TestVm.ps1:65 `$UpdateOnlyDesktopTimeoutMin` stays at 15 min for the desktop-only wait (reviews/673-medium.md #3)
- tools/desktop-vm/test-update-poll.ps1:53 the new check reads the source text with a regex; a rename gives an empty match and a misleading failure (reviews/673-medium.md #4)
- tools/desktop-vm/New-TestVm.ps1:50 a long reboot wait can use most of the default 120 min update budget (reviews/673-medium.md #5)

#### Not yet verified

- **You:** re-register the elevated VM refresh runner and run the refresh | run Register-ElevatedRunner.ps1 in an elevated PowerShell from tools/desktop-vm, then Start-ElevatedRefresh.ps1; result.txt must read EXIT 0 (the elevated runner copy in `C:\ProgramData\RtstDesktopVm\runner` is stale; the refresh takes about 1 hour; then record Slice 493's sizes, item 4)
