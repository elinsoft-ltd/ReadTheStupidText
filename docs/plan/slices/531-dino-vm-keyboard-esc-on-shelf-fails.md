### Slice 531 — Dino: Windows VM check `dino-keyboard` fails at "Esc on the shelf asks to close"
**Product:** Dino

*Built 2026-12-07 (merged as PR #1614, 9b8b4ba03); Windows VM checks passed, the retry path itself not yet seen firing.*

**Touches:** `tools/desktop-vm/checks/dino-keyboard.ps1`, `tools/desktop-vm/Invoke-DesktopTest.ps1`, `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (the "Done when" means the Hyper-V VM check, not the S21)

**Why.** VM check `dino-keyboard` (full run of `Invoke-DesktopTest.ps1 -App dino`, vm1.log): FAIL in stage "Esc on the shelf asks to close" (passed before it: gate-by-keyboard, ink-title-bar, sheet-esc, esc-from-grown-up-page, Ctrl+1/2/3, Settings arrows) with `Exception calling "FindAll" with "2" argument(s): "Unrecognized error."` (a UIA error in the check, likely when the close dialog opens). The other 11 checks pass. A single-check run (`-Check dino-keyboard`, vm2.log) fails earlier ("lock is not on the shelf") because `-Check` does not finish onboarding first; see the rerun note in the sweep report.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Wrap the FindAll in the check with a retry, or read why UIA errors when the close dialog is up (the app or the check).
2. Make `-Check dino-keyboard` run the onboarding prerequisite chain like `dino-reorder` does.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.

**Rerun.** A second full run of `Invoke-DesktopTest.ps1 -App dino` (vm3.log, 2026-12-07 01:1x UTC) PASSED `dino-keyboard` through every stage including "Esc on the shelf asks to close", so the failure is intermittent (a UIA `FindAll` "Unrecognized error" race while the close dialog opens), not a steady break. All 12 VM checks passed in that run (exit 0). Work item 1 (retry) is the fix to build.

**Work done.**
- [x] 1. `tools/desktop-vm/checks/dino-keyboard.ps1`: a UIA retry helper `Invoke-UiaRetry` (5 tries, 400 ms apart) wraps the close-question polls, `Find-GateSum`, `Wait-VisibleId` and the `Test-ReadingKeys` tile search.
- [x] 2. The same file has a `# after: dino-launch` header, so `-Check dino-keyboard` runs the onboarding chain first.

*Changed while building:* `Invoke-DesktopTest.ps1` and `DinoKeyboard.cs` (in **Touches**) were not changed; the fix is only in `dino-keyboard.ps1`. The retry also covers the gate sum, `Wait-VisibleId` and the reading-page tile search, not only the close-question poll (from review high 1 and 2, medium 2).

*From review:* high and medium passes plus a check pass found no blockers.
- review read: `reviews/s531-high.md` findings 4/4 "raw `(Get-DinoWindow).FindAll(...)` calls in this file stay unprotected"
- review read: `reviews/s531-medium.md` findings 6/6 "Retry wraps only FindAll; element property reads are unprotected"
- review read: `reviews/s531-check.md` (check pass, no numbered findings; 3 remaining nits listed below)
- High 1, 2 and 4, medium 2 and 5: fixed (confirmed in the diff by the check pass).
- Skipped #3 (`reviews/s531-high.md`): "`$ExpectOpen` is used only in a log message" - fixer: it only feeds the retry log line; a nit with no behaviour change.
- Medium 1, 3, 4 and 6 are not in the medium findings file's Outcome block (it lists only 2 and 5) and the fixer gave no reason; no outcome is recorded for them. Medium 4 is the same `$ExpectOpen` nit as high 3. Medium 6 (retry nested inside `Wait-Until`, so a persistent UIA fault overruns the timeout by about 2 s per poll) and medium 3 (the helper catches every exception, including "Dino Reader is not running") were still open at the check pass, as were: the helper comment says "every tree search" while some `Find-Uia*` calls stay unwrapped; and **Touches** lists two files the diff does not change.

**Checks.**
- `run-checks` PASS (`reviews/s531-suite.md`): PowerShell parse on pwsh 7 and Windows PowerShell 5.1, line endings, control characters, `tools/desktop-vm/test-check-dryrun.ps1` on both shells.
- Windows VM PASS (2026-12-07 02:16Z): `-Check dino-keyboard` with the onboarding chain (`reviews/s531-vm-keyboard.log`, exit 0, every stage including "Esc on the shelf asks to close") and a full 13-check run (`reviews/s531-vm-full.log`, exit 0).

#### For CLAUDE.md
None.

#### Not yet verified
- [vm] The UIA retry path never fired in the passing VM runs, so the intermittent "Unrecognized error." failure in "Esc on the shelf asks to close" stays unproven as fixed; watch later full VM runs for a `UIA search for ... failed (attempt` log line and a pass after it.
