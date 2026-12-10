# Slice 600 — Elevated runner for session-run admin steps (desktop test VM refresh and similar)
**Product:** Shared

*Planned 2026-12-10 by plan cleanup (found while closing Slice 493: its real refresh needs an elevated PowerShell that no session has).*

**Touches:** `tools/desktop-vm/Register-ElevatedRunner.ps1`, `tools/desktop-vm/Start-ElevatedRefresh.ps1`, `tools/desktop-vm/README.md`, `tools/desktop-vm/CLAUDE.md`

## Why

Slice 493's VM refresh (`New-TestVm.ps1 -UpdateOnly`, which compacts `disk.vhdx`) needs an elevated PowerShell. Headless sessions are never elevated, so the owner is the only runner. Checked 2026-12-10: Windows `sudo.exe` exists but is disabled ("Sudo is disabled on this machine"), gsudo is not installed, no scheduled task runs the VM scripts as admin.

## Work

- [ ] 1. Add `tools/desktop-vm/Register-ElevatedRunner.ps1`: run once by the owner in an elevated shell, it registers a scheduled task (run with highest privileges, trigger on demand only) that runs exactly `New-TestVm.ps1 -UpdateOnly` and writes its log to a known folder. Plus `Start-ElevatedRefresh.ps1` that a session calls (`schtasks /run`) and then reads the log. The task runs only that fixed script, never a command passed in.
- [ ] 2. README and `tools/desktop-vm/CLAUDE.md` line: how a session starts the refresh and reads the result.
- [ ] 3. Run it once for real and record guest used space and `disk.vhdx` size before and after (before: 25.0 GB).

## Decisions

- The one-time registration stays an owner step (it needs an elevated shell once); every later refresh is session work.
- Alternative the owner may prefer: switch Windows sudo on in Settings, Developer settings (inline mode), which also lets a session elevate; broader than a fixed task, so not the default.
