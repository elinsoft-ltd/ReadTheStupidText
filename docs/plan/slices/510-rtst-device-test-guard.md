### Slice 510 — Device and VM test scripts refuse RTST (maintenance mode)
**Product:** Shared

*Built 2026-12-05; both reviews done (reviews/s510-high.md, s510-medium.md).*

**Touches:** `tools/rtst-maintenance.ps1` (new), `tools/phone/run-checks.ps1`, `tools/phone/run-flows.ps1`, `tools/phone/audio-timing.ps1`, `tools/emulator/run-flows.ps1`, `tools/emulator/install-debug.ps1`, `tools/emulator/store-screenshots.ps1`, `tools/emulator/store-captions.ps1`, `tools/desktop-vm/Invoke-DesktopTest.ps1`, `tools/desktop-vm/Build-TestPackage.ps1`, `tools/phone/test-run-checks.ps1`, `tools/phone/tap.ps1`, `tools/phone/reset-dev-app.ps1`, `tools/phone/restore-device-state.ps1`, `tools/phone/repro-pack-survives-install.ps1`, `tools/phone/preflight.ps1`, `tools/emulator/test-build-key.ps1`, `tools/phone/test-run-flows.ps1`, `tools/phone/test-tap.ps1`, `tools/phone/test-phone-leftovers.ps1`, `tools/CLAUDE.md`, `docs/plan/slices/510-rtst-device-test-guard.md`

Why: Slice 507 put RTST in maintenance mode (owner, 2026-12-05: "dont want to waste any test in production or anywhere on what it
does"), but only as a `CLAUDE.md` rule. The same evening the night run's live-checks session (started 21:19 UTC, before Slice 507
merged) ran `tools/phone/run-checks.ps1 -App rtst -Checks highlight` on the S21 at 21:30 UTC. The owner: "then why the fuck the app is
again being tested on s21". A rule an agent may not have read is not enough; the scripts themselves must refuse.

Decisions (decided by this session, from the owner's Slice 507 answers): every device, emulator and desktop-VM test script that takes an
app (`-App rtst|dino` or similar) stops at once with a clear message when the app is RTST, before any lease, build, install or
device call. The only way past it is the environment variable `RTST_ALLOW_TESTS=1`, for the owner's own hand run. Dino is unchanged.

Work:

- [x] `tools/rtst-maintenance.ps1` (new): one function `Assert-RtstTestsAllowed([string]$App)` that throws "RTST is in maintenance
  mode (Slice 507): no RTST device, emulator or VM tests. Set RTST_ALLOW_TESTS=1 only for a run the owner asked for." when `$App` is
  `rtst` (case-insensitive) and `$env:RTST_ALLOW_TESTS` is not `1`; writes nothing otherwise.
- [x] Call it as the first statement after `param(...)` in every script in Touches that takes an RTST app choice (read each script's
  own app parameter: the desktop-VM scripts may name it differently). A script whose only app is RTST calls it with `'rtst'`.
- [x] A self-test in `tools/phone/test-run-checks.ps1` (or the nearest existing test script): `-App rtst` exits non-zero with the
  maintenance message and never touches adb; `-App dino` is not stopped by the guard.
- [x] `tools/CLAUDE.md`: one line naming the guard and the override.

**Verification:** `pwsh -NoProfile -File tools/phone/run-checks.ps1 -App rtst -Checks highlight -NoBuild` exits non-zero at once with the
message and no adb call; the self-test passes; the `tools-selftests.yml` scripts pass.
