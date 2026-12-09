# Slice 548 — Phone harness: tap and find work when uiautomator dump is killed on the S21
**Product:** Shared

**Status:** done (all items merged, #1725, #1727)

*Plan cleanup check 2026-12-09: verdict close. All 4 work items and all 5 follow-ups are ticked and on `origin/main` (PR #1725 and PR #1727 merged; `Get-PhoneDumpXml` in `tools/phone/common.ps1`, `tools/phone/checks/tap-by-text.ps1` present; no open s548 PR). The "Not yet verified" lines stay in `unverified.md` and do not hold the slice.*

**Touches:** `tools/phone/tap.ps1`, `tools/phone/common.ps1`, `tools/phone/test-tap.ps1`, `tools/phone/checks/tap-by-text.ps1` (new), `tools/phone/run-checks.ps1`, `tools/CLAUDE.md` (only if a rule changes).

## Evidence
2026-12-08 about 23:05 UTC, during the Slice 537 device check, `adb shell uiautomator dump` on the S21 (serial R3CR30FQT0V) was killed with rc 137 even on the home screen. `tools/phone/tap.ps1` (and anything reading the UI tree, such as `layout-check`) failed; the check fell back to the app's Debug test hooks plus screenshots.

## Work
- [x] 1. Reproduce and find the cause: memory kill (low-memory killer, `dumpsys meminfo`, logcat `lowmemorykiller`/`am_kill`), a running accessibility service, the Samsung build, a stale `uiautomator` process. Try `uiautomator dump --compressed`, a `/data/local/tmp` target instead of `/sdcard/window.xml`, and killing leftover `uiautomator` processes first. Record the cause and which variant works in this slice file.
  **Cause (S21 over USB, 2026-12-08, reproduced twice):** a leftover Maestro driver (`am instrument ... dev.mobile.maestro.test/androidx.test.runner.AndroidJUnitRunner`, pid 20650, plus `dev.mobile.maestro`) still held the phone's one UiAutomation slot. logcat: `IllegalStateException: UiAutomationService ... already registered` from `UiAutomationManager.registerUiTestAutomationService`. Not memory (MemAvailable 2.9 GB, no lmkd/am_kill lines), not an accessibility service (`enabled_accessibility_services` null), not the Samsung build. While it was held, plain, `--compressed` and `/data/local/tmp` dumps ALL exited 137 with no output; after `am force-stop dev.mobile.maestro.test` and `dev.mobile.maestro` the plain dump, `--compressed` and `/data/local/tmp/w.xml` all worked (no `uiautomator` process was left over). Starting the Maestro instrument again put the phone back in the failing state, and `tap.ps1 -List` then freed the slot itself and read the screen. Samsung prints `UI hierchary dumped to:` (typo): `Test-UiDumpOk` matches `dumped to`, so it is fine.
- [x] 2. Make the harness survive it: in `tap.ps1` (dump helper in `common.ps1` if shared) add a fallback chain (kill leftover `uiautomator` and retry, compressed dump, other target path, then the app's own Debug test hooks where one covers the action). When all fail, exit with a clear, distinct error naming the cause and what was tried, never a silent failure; keep the existing rule that a stale dump is never tapped and a sent tap is never repeated. Cover it in `test-tap.ps1` (no device).
  Built: `Get-PhoneDumpXml` in `common.ps1` (plain, free the slot and plain, `--compressed`, `/data/local/tmp`; old file deleted before each attempt); `tap.ps1` exits 8 (nothing tapped) with the cause, every variant's exit code and output, and the advice to use the Debug test hooks (a hook cannot be chosen automatically: each action has its own). The dump after a sent tap uses the same chain and still never repeats the tap (exit 7). 22 new no-device assertions in `test-tap.ps1` run against a fake adb.
- [x] 3. A check script `tools/phone/checks/tap-by-text.ps1`, registered in `run-checks.ps1`, that proves tap by text works on the S21 (open a known screen of the dev app, tap by visible text with `-ExpectText`, assert the result), plus a find-by-text probe on the home screen.
  Built: the catalogue is read from the `# check:` header of the file (no table in `run-checks.ps1`); `test-run-checks.ps1`'s expected catalogue lists it. Dino gallery: `tap.ps1 -List` must show `My stories` and `Settings`, then `-Text Settings -ExpectText 'Store and Settings are for grown-ups. Tap the lock to unlock.'`. Its body ran on the S21 and passed (exit 0), run directly with a 5-minute deadline because `run-checks -NoBuild` had no cached APK (the dev app on the phone was not installed by run-checks).
- [x] 4. Record the result in `tools/CLAUDE.md` if a rule changes (for example the working dump variant, or "use the hook, not tap, on a build where the dump is killed").
  One rule line added to `tools/CLAUDE.md`.

## Decisions
- The S21 is for our tests, never asked for; USB first, else wireless; never cut its network; scripted flows only, each check stops at 10 minutes.

## Built
Built as the slice describes (items 1 to 4).

*Changed while building / after review:* `Stop-AutomationHolders` now stops only a holder that is running, a "dumped to" success must contain `<hierarchy` (else it counts as a failed attempt), and "freed" is printed only when something was stopped.
No fast checks via `.github/scripts/run-suite.mjs`: that file does not exist, so the phone self-tests were run instead.
Device run on the S21 over USB, 2026-12-09: the `tap-by-text` body passed; a leftover Maestro driver was freed by `tap.ps1 -List`; with no holder running, nothing was force-stopped.

## Review
- `D:\ReadTheStupidText-worktrees\reviews\s548-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\s548-medium.md`
- `D:\ReadTheStupidText-worktrees\reviews\s548-check.md` (check pass 1)
- `D:\ReadTheStupidText-worktrees\reviews\s548-check2.md` (check pass 2: PASS, no blocking findings, 5 follow-ups)

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-check2.md findings 5/5 "the -Quick comment says a poll never outlasts its deadline"
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-high.md findings 7/7 "Stop-AutomationHolders always claims it freed the slot."
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-medium.md findings 6/6 "Any failed first dump force-stops the Maestro driver, with no check one is running."
- Applied: high #3 and medium #5 (stop only a running holder, print "freed" only when something stopped), medium #1 (same change: no force-stop when no holder runs), medium #2 (`<hierarchy` required).
- Skipped #4 (`reviews/s548-medium.md`): "The typo test only calls Test-UiDumpOk; nothing proves" - the script runs top-level and finds the phone through adb.exe; too big a change, the chain itself is covered by fake-adb tests.
- Skipped #1 (`reviews/s548-high.md`): "post-tap loop can overshoot -WaitSeconds by minutes" - nit, not fixed (same finding as medium #3); reason not recorded by the fixer, reconstructed.
- Skipped #3 (`reviews/s548-medium.md`): "may overrun -WaitSeconds" - nit, not fixed; reason not recorded by the fixer, reconstructed.
- Skipped #2 (`reviews/s548-high.md`): "the chain never remembers the variant that worked." - nit, not fixed; reason not recorded by the fixer, reconstructed.
- Skipped #4 (`reviews/s548-high.md`): "tap.ps1 wiring (exit 8, no tap, exit 7 path) is untested." - needs a fake adb.exe, same reason as medium #4.
- Skipped #5 (`reviews/s548-high.md`): "README does not document exit 8 or the tap-by-text check." - nit, README.md not updated; reason not recorded by the fixer, reconstructed.
- Skipped #6 (`reviews/s548-high.md`): "blind 10 s sleep before the first read." - nit, not fixed; reason not recorded by the fixer, reconstructed.
- Skipped #7 (`reviews/s548-high.md`): "kills any uiautomator process without owner check." - nit about the `-AllowEmulator` case, not fixed; reason not recorded by the fixer, reconstructed.
- Check pass (`reviews/s548-check.md`): fixed #1 (a hung dump is a failed variant, chain goes on, exit 8), #2 (post-tap poll uses `Get-PhoneDumpXml -Quick`, one attempt), #3 (blind force-stop only on exit 137).
- Skipped #4 (`reviews/s548-check.md`): "no test of tap.ps1's exit-8 path (nothing tapped) or that Invoke-BeforeTap passes other errors through." - nit, needs a fake adb.exe (as above). Skipped #5 (`reviews/s548-check.md`): "the check passes on a healthy phone without exercising Stop-AutomationHolders and depends on English copy." - nit, a healthy phone cannot be made to hold the slot.
- Skipped #6 (`reviews/s548-medium.md`): "loose substring match on the -List output" - nit; the brief does not say whether it was fixed, treated as not fixed; reason not recorded, reconstructed.

### Follow-up pass (the 5 follow-ups below, branch `feat/s548-2`)
All 5 follow-ups are built and ticked. Review files:
- `D:\ReadTheStupidText-worktrees\reviews\s548-2-high.md` (1 important + 2 nits, all fixed)
- `D:\ReadTheStupidText-worktrees\reviews\s548-2-medium.md` (nits 1 and 2 fixed, nit 3 skipped)
- `D:\ReadTheStupidText-worktrees\reviews\s548-2-check.md` (4 nits, not fixed)
- Suite: `D:\ReadTheStupidText-worktrees\reviews\s548-2-suite.md` (the 8 `tools/phone` tests pass under pwsh and Windows PowerShell 5.1).
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-2-high.md findings 3/3 "The `-Quick` 8 s adb timeout never takes effect."
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-2-medium.md findings 3/3 "The read-back `& $Adb @('shell','cat',$step.Path)` sits outside any try/catch."
- review read: D:/ReadTheStupidText-worktrees/reviews/s548-2-check.md findings 4/4 "`$xml = ''` is written twice in a row."
- Applied: high #1 (the quick timeout is captured in a local before the closure), high #2 (the poll rethrows a budget error), high #3 (a non-BUDGET error past the deadline becomes a BUDGET message), medium #1 (the `cat` read-back is inside the try/catch), medium #2 (same poll fix as high #2).
- Skipped #3 (`reviews/s548-2-medium.md`): "The global `Invoke-Adb` stub and the expired `Set-CheckDeadline` are not restored in try/finally." - test hygiene only; the stub and deadline are cleared on the normal path and a throwing assert ends the run anyway.
- Not fixed, check nits (`reviews/s548-2-check.md`): #1 "`$xml = ''` is written twice in a row." (style); #2 "the cause is lost" when a real adb error lands past the deadline and is rethrown as a BUDGET message (speculative); #3 "A BUDGET error in the post-tap poll is rethrown after the tap was sent." (the BUDGET from the poll comes after the tap; speculative, run-checks maps it to TIMEOUT without a retry); #4 "no try/finally, so a failing assertion between define and `Remove-Item` leaks the fake" (same as medium #3).
Device, S21 over USB, 2026-12-09: `tap.ps1 -Text Settings` passed with the post-tap poll, and `run-checks` tap-by-text passed (24 s).

### Follow-ups (from D:\ReadTheStupidText-worktrees\reviews\s548-check2.md)
- [x] `tools/phone/common.ps1:441`: the per-variant catch also swallows the run-checks budget-exceeded error from `Invoke-Adb`; later variants hit the same expired deadline and the caller gets the generic DumpUnavailable (tap.ps1 exit 8). Rethrow on a budget message or when `Test-PastDeadline` is true.
- [x] `tools/phone/common.ps1:438` (nit): the `-Quick` comment says a poll never outlasts its deadline, but the single attempt can block for the full adb timeout (30 s). Pass a short timeout through the Adb seam or check the deadline around the call.
- [x] `tools/phone/common.ps1:442` (nit): `$looksHeld` is set only when `$tried.Count -eq 0`, so a caught prep failure on the first variant stops the blind force-stop firing on a real exit 137. Use a separate first-attempt flag.
- [x] `tools/phone/common.ps1:438` (nit): `-Quick` uses only `$plan[0]`, so the post-tap poll cannot free a held slot or fall back. Document it, or fall back to the full chain after N failures.
- [x] `tools/phone/test-tap.ps1:138` (nit): the exit-1 test overwrites `.Adb` of `New-FakeAdb` with a hand-written scriptblock, so the `New-FakeAdb` arguments are dead. Add an exit-code parameter to `New-FakeAdb`.

## Not yet verified
- `tap-by-text` through `run-checks.ps1 -App dino -Checks tap-by-text` (run-checks missed the cache and had no Debug APK; its body passed on the S21 run directly). A real run where the dump is killed and the chain fails every variant (exit 8) was not seen on a device: no way to make all four variants fail was found; the `tap.ps1` exit 8 and exit 7 wiring has no no-device test either (needs a fake adb.exe, skipped).
- The `-Quick` 8 s timeout path, the `cat` read-back fallback, the budget rethrow and the tap.ps1 exit 8 path: they fire only when `uiautomator dump` is killed or hangs, and there is no way to force that on the S21; covered by fake-adb tests only.
- `**Touches:**` also needed `tools/phone/test-run-checks.ps1` (its expected-catalogue list): edited, listed here for the caller.
