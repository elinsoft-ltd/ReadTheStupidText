# Slice 600 — Elevated runner for session-run admin steps (desktop test VM refresh and similar)
**Product:** Shared

*Plan-cleanup check 2026-12-10 22:43Z: verdict close. Items 1-2 are on origin/main (both scripts present under tools/desktop-vm/). Item 3 is the owner's one-time registration plus a real run; `Get-ScheduledTask Rtst-DesktopVm-Refresh` finds no task and no result.txt exists, and `user-says` finds no owner message about it. It stays as an Outstanding work line, not slice work.*

*Built 2026-12-10, merged as PR #1833 (6f462d178, 2026-12-10); item 3 (the real run) waits on the owner's one-time registration. Planned 2026-12-10 by plan cleanup (found while closing Slice 493: its real refresh needs an elevated PowerShell that no session has).*

**Touches:** `tools/desktop-vm/Register-ElevatedRunner.ps1`, `tools/desktop-vm/Start-ElevatedRefresh.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/CLAUDE.md`

## Why

Slice 493's VM refresh (`New-TestVm.ps1 -UpdateOnly`, which compacts `disk.vhdx`) needs an elevated PowerShell. Headless sessions are never elevated, so the owner is the only runner. Checked 2026-12-10: Windows `sudo.exe` exists but is disabled ("Sudo is disabled on this machine"), gsudo is not installed, no scheduled task runs the VM scripts as admin.

## Work

- [x] 1. Add `tools/desktop-vm/Register-ElevatedRunner.ps1`: run once by the owner in an elevated shell, it registers a scheduled task (run with highest privileges, trigger on demand only) that runs exactly `New-TestVm.ps1 -UpdateOnly` and writes its log to a known folder. Plus `Start-ElevatedRefresh.ps1` that a session calls (`schtasks /run`) and then reads the log. The task runs only that fixed script, never a command passed in.
- [x] 2. README and `tools/desktop-vm/CLAUDE.md` line: how a session starts the refresh and reads the result.
- [~] 3. Run it once for real and record guest used space and `disk.vhdx` size before and after (before: 25.0 GB). Moved out by the 2026-12-10 plan-cleanup check: it needs the owner's one-time registration (an outside step), so it is now an *Outstanding work* line (owner registers; then a session runs `Start-ElevatedRefresh.ps1` and records the sizes, under Slice 493's refresh). Slice 600's own work (items 1-2) is done.

## Not yet verified

- **You:** register the task once, from the primary checkout after this slice merges, in an elevated PowerShell 7 shell: `pwsh -NoProfile -File D:\ReadTheStupidText\tools\desktop-vm\Register-ElevatedRunner.ps1` (it prints `OK: task 'Rtst-DesktopVm-Refresh' registered`). Item 3 (the real run, via `Start-ElevatedRefresh.ps1`) follows from a session once it is registered. Unproven: the task launches the Store-installed `pwsh.exe` (a WindowsApps path) under Task Scheduler; if the task ends without `result.txt`, that path is the first suspect.
- Checked without elevation: `Register-ElevatedRunner.ps1 -DryRun` prints the definition; `Start-ElevatedRefresh.ps1` exits 2 with the register command when the task is absent.

- Not tested (no elevation here): the task runs as the registering user with `-LogonType Interactive`, so it works only while the owner is logged on (hidden window). SYSTEM or S4U was not chosen because the VM credential comes from `D:\secrets` and `%LOCALAPPDATA%` paths that I could not check under another account without running elevated. If the owner wants it to run logged off, that is a follow-up to test.

## Decisions

- What runs elevated is a copy, not the checkout: registration copies `New-TestVm.ps1`, `_common.ps1` and `autounattend.template.xml` into `%ProgramData%\RtstDesktopVm\runner` (SYSTEM and Administrators only) and the task runs the wrapper `run-refresh.ps1` there; logs and `result.txt` go to `%ProgramData%\RtstDesktopVm\logs` (Administrators write, Users read). After those VM scripts change, the owner re-runs `Register-ElevatedRunner.ps1` to refresh the copy. The VM root is always New-TestVm's default (`-VmRoot` was dropped from both scripts).
- The one-time registration stays an owner step (it needs an elevated shell once); every later refresh is session work.
- Alternative the owner may prefer: switch Windows sudo on in Settings, Developer settings (inline mode), which also lets a session elevate; broader than a fixed task, so not the default.

#### Built

- `Register-ElevatedRunner.ps1` copies `New-TestVm.ps1`, `_common.ps1` and `autounattend.template.xml` to the admin-only `%ProgramData%\RtstDesktopVm\runner` and registers the on-demand task `Rtst-DesktopVm-Refresh` (highest privilege, interactive logon, 8 h limit). The wrapper always writes `result.txt`.
- `Start-ElevatedRefresh.ps1` runs `schtasks /run`, polls, and exits 0 only on `EXIT 0`; exit 2 when the task is not registered.

#### From review

- review read: `reviews/s600-high.md` findings 8/8 "Elevated task runs scripts from a user-writable checkout (privilege escalation)."
- review read: `reviews/s600-medium.md` findings 6/6 "3 h task limit may cut a slow refresh mid-shrink."
- Every other finding of both passes was fixed (the Interactive principal was kept, with a hidden window added).
- Skipped #3 (`reviews/s600-medium.md`): "task bakes in the registering pwsh path." - same issue as the high pass's pwsh-path nit: the path stays the registration-time one; the register script prints it.
- Skipped #8 (`reviews/s600-high.md`): "tools/desktop-vm/Register-ElevatedRunner.ps1:60, nit. The task bakes in the current pwsh path," - not applied: the path stays the registration-time one; the register script prints it and the owner re-registers after a PowerShell update.

#### Review

- `D:\ReadTheStupidText-worktrees\reviews\s600-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\s600-medium.md`

#### For CLAUDE.md

Already added in `tools/desktop-vm/CLAUDE.md` by the builder; the index pass lifts it (Slice 600: docs/plan/slices/600-elevated-runner-for-desktop-vm-refresh.md).

#### For README.md

Already added in `tools/desktop-vm/README.md` by the builder; the index pass lifts it.
