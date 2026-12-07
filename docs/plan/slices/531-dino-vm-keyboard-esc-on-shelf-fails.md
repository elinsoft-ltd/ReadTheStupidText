### Slice 531 — Dino: Windows VM check `dino-keyboard` fails at "Esc on the shelf asks to close"
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `tools/desktop-vm/checks/dino-keyboard.ps1`, `tools/desktop-vm/Invoke-DesktopTest.ps1`, `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (the "Done when" means the Hyper-V VM check, not the S21)

**Why.** VM check `dino-keyboard` (full run of `Invoke-DesktopTest.ps1 -App dino`, vm1.log): FAIL in stage "Esc on the shelf asks to close" (passed before it: gate-by-keyboard, ink-title-bar, sheet-esc, esc-from-grown-up-page, Ctrl+1/2/3, Settings arrows) with `Exception calling "FindAll" with "2" argument(s): "Unrecognized error."` (a UIA error in the check, likely when the close dialog opens). The other 11 checks pass. A single-check run (`-Check dino-keyboard`, vm2.log) fails earlier ("lock is not on the shelf") because `-Check` does not finish onboarding first; see the rerun note in the sweep report.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Wrap the FindAll in the check with a retry, or read why UIA errors when the close dialog is up (the app or the check).
2. Make `-Check dino-keyboard` run the onboarding prerequisite chain like `dino-reorder` does.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.

**Rerun.** A second full run of `Invoke-DesktopTest.ps1 -App dino` (vm3.log, 2026-12-07 01:1x UTC) PASSED `dino-keyboard` through every stage including "Esc on the shelf asks to close", so the failure is intermittent (a UIA `FindAll` "Unrecognized error" race while the close dialog opens), not a steady break. All 12 VM checks passed in that run (exit 0). Work item 1 (retry) is the fix to build.
