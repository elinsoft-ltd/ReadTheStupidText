# Slice 548 — Phone harness: tap and find work when uiautomator dump is killed on the S21
**Product:** Shared

**Status:** in progress

**Touches:** `tools/phone/tap.ps1`, `tools/phone/common.ps1`, `tools/phone/test-tap.ps1`, `tools/phone/checks/tap-by-text.ps1` (new), `tools/phone/run-checks.ps1`, `tools/CLAUDE.md` (only if a rule changes).

## Evidence
2026-12-08 about 23:05 UTC, during the Slice 537 device check, `adb shell uiautomator dump` on the S21 (serial R3CR30FQT0V) was killed with rc 137 even on the home screen. `tools/phone/tap.ps1` (and anything reading the UI tree, such as `layout-check`) failed; the check fell back to the app's Debug test hooks plus screenshots.

## Work
- [ ] 1. Reproduce and find the cause: memory kill (low-memory killer, `dumpsys meminfo`, logcat `lowmemorykiller`/`am_kill`), a running accessibility service, the Samsung build, a stale `uiautomator` process. Try `uiautomator dump --compressed`, a `/data/local/tmp` target instead of `/sdcard/window.xml`, and killing leftover `uiautomator` processes first. Record the cause and which variant works in this slice file.
- [ ] 2. Make the harness survive it: in `tap.ps1` (dump helper in `common.ps1` if shared) add a fallback chain (kill leftover `uiautomator` and retry, compressed dump, other target path, then the app's own Debug test hooks where one covers the action). When all fail, exit with a clear, distinct error naming the cause and what was tried, never a silent failure; keep the existing rule that a stale dump is never tapped and a sent tap is never repeated. Cover it in `test-tap.ps1` (no device).
- [ ] 3. A check script `tools/phone/checks/tap-by-text.ps1`, registered in `run-checks.ps1`, that proves tap by text works on the S21 (open a known screen of the dev app, tap by visible text with `-ExpectText`, assert the result), plus a find-by-text probe on the home screen.
- [ ] 4. Record the result in `tools/CLAUDE.md` if a rule changes (for example the working dump variant, or "use the hook, not tap, on a build where the dump is killed").

## Decisions
- The S21 is for our tests, never asked for; USB first, else wireless; never cut its network; scripted flows only, each check stops at 10 minutes.

## Not yet verified
Everything: nothing built.
