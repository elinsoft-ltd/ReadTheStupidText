### Slice 661 — Desktop test VM: the -UpdateOnly refresh stalls in Windows Update round 1
**Product:** Shared

*Plan-cleanup check 2026-12-18: verdict close. The slice's own work (the round-1 stall) is fixed: the 2026-12-17 run (`C:\ProgramData\RtstDesktopVm\logs\result.txt` reads `EXIT 1`, refresh.log dated 2026-12-17 11:39, no later run) no longer stalled in round 1. Work item 4 ("run to a published clean") failed on a different fault (guest update KB5143579 fails 0x80240022; desktop does not return after its reboot). That is moved to a proposed new slice (no number yet: "Desktop test VM: refresh fails on KB5143579 and the desktop does not return"), which also owns the live refresh to a published `clean` and Slice 493's measurement unblocking. Item 4 below stays unticked here, marked moved.*

*Built 2026-12-16 (items 1 in part, 2, 3), merged as PR #2115 (5a53bde65); item 4 and the Verification section are open: not yet verified on the VM.*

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

- [x] 1. (in part) Per-poll diagnostics lines in `tools/desktop-vm/New-TestVm.ps1` log which of `Status`, `Result`, `TaskState`, `Rx`, `Cpu` came back, and the guest's boot time is read before each round. No live reproduction ran and no guest update log was read, so the cause below is inferred, not confirmed.
- [x] 2. Fix: `Get-UpdatePollVerdict` (result / rebooted / blind / working) and `Get-UpdateStallLimit` in `New-TestVm.ps1`; a guest boot newer than the round's start ends the round as a synthetic reboot round (`New-RebootedRoundResult`), a blind guest gets the longer reboot stall limit.
- [x] 3. Fast self-check `tools/desktop-vm/test-update-poll.ps1` (no VM; both `powershell` and `pwsh`), wired into `.github/workflows/tools-selftests.yml` and named in `tools/desktop-vm/CLAUDE.md`.
- [ ] 4. Run the refresh through `Start-ElevatedRefresh.ps1` to a published `clean`, then record Slice 493's sizes there.

~~**You:** run `Register-ElevatedRunner.ps1` elevated (the task runs a copy of `New-TestVm.ps1`, so the fix is not live until you do); then a session starts `Start-ElevatedRefresh.ps1` for item 4.~~ Done 2026-12-17: owner, "OK: task 'Rtst-DesktopVm-Refresh' registered (state Ready, run level Highest)"; the session started `Start-ElevatedRefresh.ps1` for item 4 the same day.

## Verification

- `Start-ElevatedRefresh.ps1` exits 0 and `%ProgramData%\RtstDesktopVm\logs\result.txt` reads `EXIT 0`.
- Re-run `Register-ElevatedRunner.ps1` (elevated) after changing `New-TestVm.ps1` or `_common.ps1`: the task runs a copy.

#### Not yet verified

- The cause of the stall is inferred (the guest rebooted by itself after the .NET update, or the host's poll failed and was read as "no status"); no guest update log was captured, so Work item 1 is only partly done.
- Work item 4 and the Verification section (the live refresh to a published `clean`, `result.txt` reading `EXIT 0`) the owner registered the runner 2026-12-17. Run 2026-12-17 10:10 (`Start-ElevatedRefresh.ps1`, EXIT 1, not passed): round 1 no longer stalled (it ended after about 54 min: 4 installed, 1 failed), so the original stall did not recur. New failure: the cumulative update `2026-12 Security Update (KB5143579) (26300.10251)` failed (result code 4, HRESULT 0x80240022); after the reboot the desktop did not come back within about 32 min (`New-TestVm.ps1:385`, screen `D:\ReadTheStupidText-worktrees\_desktop-vm\screens\20261217-113925-desktop-timeout.png`); the VM was restored to the old `clean` (nothing published). Next: find why KB5143579 fails in the guest and why the desktop does not return after that reboot, then rerun.

## Review

Findings files: `reviews/661-high.md` (review 1, high), `reviews/661-medium.md` (review 2, medium pass over the fixes) and `reviews/661-medium2.md` (review 3, medium pass over those fixes: 2 important skipped with reasons, 3 small listed not fixed). Review 1: 4 important, all fixed. Review 2: 3 important, all fixed; small finding 4 skipped with a reason (below); small finding 5 (named constants) recorded as a note, not promoted.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/661-high.md findings 6/6 "the 'rebooted' test is a bare `Boot -gt BootAtStart` with no tolerance"
- review read: D:/ReadTheStupidText-worktrees/reviews/661-medium.md findings 5/5 "after a synthetic 'guest restarted' round, Wait-Desktop runs and then the loop falls through"
- Fixed #1-#4 and #6 of `reviews/661-high.md`: a reboot needs a boot 2+ minutes newer than the one read before the round, on two polls in a row; the synthetic reboot result no longer claims an install and two in a row stop the loop; a Running task counts as progress; a blind guest is reported when the longer limit starts. #5: the self-test runs in `tools-selftests.yml`.
- Fixed #1-#3 of `reviews/661-medium.md`: a Running task no longer resets the stall clock, it gets the long reboot limit (`Get-UpdateStallLimit`), so a silent hung prompt still ends in a screenshot and `stalled`; no second restart after a synthetic round; the boot time read at round start is retried 3 times, then `$null`.
- Skipped #4 (`reviews/661-medium.md`): "Wait-UpdateRound is about 37 lines (rule: 3-30); move the blind/rebooted counters and limit switch into a helper." - small, not promoted; the counters are loop state shared with the stall watch, a helper needs by-ref state and is not simple.
- Skipped #5 (`reviews/661-medium.md`): "bare strings 'Running', 'result', 'rebooted', 'blind', 'working' repeated across functions and the self-test; use named constants." - small, not promoted.
- review read: D:/ReadTheStupidText-worktrees/reviews/661-medium2.md findings 5/5 "Get-UpdateStallLimit gives the long limit (UpdateRebootStallMin, 25 min) whenever TaskState is Running"
- Skipped #1 (`reviews/661-medium2.md`): "Get-UpdateStallLimit gives the long limit (UpdateRebootStallMin, 25 min) whenever TaskState is Running, which is the normal state all round." - documented intended tradeoff (the review itself notes the slice text documents it): a silent hung prompt still ends in a screenshot and `stalled` after 25 minutes, and a shorter limit would re-create the 2026-12-16 false stall.
- Skipped #2 (`reviews/661-medium2.md`): "A guest clock step (Hyper-V time sync/NTP) after the adapter is attached moves LastBootUpTime by more than the 2-minute margin with no reboot" - speculative: the boot time is read after the VM restore at each round start and a 2-poll confirmation is required, so a single clock step cannot flip the verdict.
- Skipped #3 (`reviews/661-medium2.md`): "Synthetic branch calls Wait-Desktop -BootedBefore with MinValue when $bootAtStart is null" - small, latent only (a null start cannot give a rebooted verdict today), listed not fixed.
- Skipped #4 (`reviews/661-medium2.md`): "Wait-UpdateRound (~45 lines) and Install-AllUpdates (~33) exceed the 3-30 line rule" - small, not promoted, listed not fixed.
- Skipped #5 (`reviews/661-medium2.md`): "Self-test covers only the pure helpers, not Wait-UpdateRound counters, Get-RoundStartBootTime or the synthetic branch" - small, not promoted, listed not fixed.
