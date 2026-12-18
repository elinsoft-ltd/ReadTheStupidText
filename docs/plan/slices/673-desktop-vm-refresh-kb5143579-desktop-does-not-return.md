### Slice 673 — Desktop test VM: refresh fails on KB5143579 and the desktop does not return
**Product:** Shared

*In progress: items 1 and 2 built 2026-12-18 and reviewed. The owner registered the runner and started the refresh 2026-12-18 10:58; that run ended `EXIT 1` (the host could not give the VM 6144 MB). No owner step is left: items 3 to 5 are a session's.*

resume: item 3. Check free host memory, then run `pwsh -NoProfile -File tools/desktop-vm/Start-ElevatedRefresh.ps1` and read `C:\ProgramData\RtstDesktopVm\logs\result.txt`. The runner copy is current (registered 2026-12-18 10:58), so no elevated step is needed unless `New-TestVm.ps1` or `_common.ps1` changes again (item 5 does change `_common.ps1`: build item 5 last, or after it ask the owner for one more registration).

**Touches:** `tools/desktop-vm/New-TestVm.ps1`, `tools/desktop-vm/_common.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/test-update-poll.ps1`

Source: Slice 661 item 4 (moved by plan-cleanup 2026-12-18). Blocks Slice 493's measurement.

## What happened (read 2026-12-17 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, `result.txt` = `EXIT 1`)

`Start-ElevatedRefresh.ps1` run 2026-12-17 10:10: round 1 no longer stalled (about 54 min, 4 installed, 1 failed). The cumulative update `2026-12 Security Update (KB5143579) (26300.10251)` failed (result code 4, HRESULT 0x80240022). After the reboot the desktop did not return within about 32 min (`New-TestVm.ps1:385`, screen `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261217-113925-desktop-timeout.png`). The VM was restored to the old `clean`; nothing published.

## Run of 2026-12-18 10:58 (owner; read 11:12 from `C:\ProgramData\RtstDesktopVm\logs\refresh.log`, 11 lines, `result.txt` = `EXIT 1`)

The owner ran `Register-ElevatedRunner.ps1` (10:58:03, `OK: task 'Rtst-DesktopVm-Refresh' registered`) and `Start-ElevatedRefresh.ps1` (started 10:58:25). The run never reached Windows Update: `Start-VM` (`_common.ps1:158`) failed with `'rtst-desktop-test' failed to restore. Unable to allocate 6144 MB of RAM: Insufficient system resources exist (0x800705AA)`; the log says the VM was restored to the old `clean`, nothing published. Host at 11:12: 31.7 GB total, 6.5 GB free; largest users: 24 `claude` processes 4.2 GB, Chrome 4.0 GB, 38 `node` 3.7 GB, an Android emulator (`qemu-system-x86_64-headless`, started 09:49) 3.0 GB, 17 `pwsh` 2.1 GB. So the item 2 fix (90 min reboot wait) is still untested.

Owner, 2026-12-18: "I wont check myself, remove it from my tasks and update the plan for the agent to pick up and check".

## Work

- [x] 1. Read the guest's update log (WindowsUpdate.log / CBS.log) for KB5143579 and find why it fails with 0x80240022 and why the desktop does not return after the reboot.
- [x] 2. Fix it in the refresh scripts (skip or retry that update, or a longer desktop wait), with a fast self-check where the logic is pure.
- [ ] 3. (session) Run `Start-ElevatedRefresh.ps1` to a published `clean`; `logs\result.txt` reads `EXIT 0`. First check the host has about 8 GB free (the VM takes 6144 MB); stop only what this session started, and name any other holder. The runner copy was refreshed 2026-12-18 10:58; a new elevated registration is needed only if `New-TestVm.ps1` or `_common.ps1` changes after that.
- [ ] 4. Record Slice 493's sizes on that `clean`.
- [ ] 5. Before the VM starts, the refresh checks that the host has the VM's memory free and, if not, ends at once with a plain line naming the needed and the free amount (and the largest memory users), instead of Hyper-V's 0x800705AA. Fast self-check for the pure part.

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

- **Owner step done 2026-12-18:** the runner was re-registered (10:58:03) and the refresh started (10:58:25); owner: "I ran it 6 minutes ago". It ended `EXIT 1` on host memory, see the run section above.
- **Session:** rerun the refresh with enough free host memory and read `C:\ProgramData\RtstDesktopVm\logs\result.txt` (`EXIT 0`), then record Slice 493's sizes (items 3 and 4). The 90 min reboot wait of item 2 has not run yet.
