### Slice 532 — Dino: `first-book-slow-link`, `first-books-cancel-real-store`, `high-res-limited-then-wifi` have no passing device run
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/first-book-slow-link.yaml`, `.maestro/dino/first-books-cancel-real-store.yaml`, `.maestro/dino/high-res-limited-then-wifi.yaml`, `tools/emulator/start-warm.ps1`, `tools/emulator/run-flows.ps1`, `tools/emulator/common.ps1`, `tools/phone/run-flows.ps1`, `tools/emulator/lint-flows.ps1`

**Why.** The S21 link is fast, so `first-book-slow-link` (`WaitLine`) and `first-books-cancel-real-store` (`WaitCancel`) fail at their first wait step (the book finishes before the wait UI shows; run2.log). `high-res-limited-then-wifi` needs cellular-only and the phone runner skips it (a device-wide network change). On the emulator (`run-flows.ps1 -App dino -Install`, throttled by `adb emu network speed edge` and `delay gprs`, emu1.log) all three failed ("0 passed, 3 failed"); the throttle was set by hand, so this is not a clean result. `tools/emulator/start-warm.ps1` has no throttle option.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Add a throttle parameter (`-NetSpeed`, `-NetDelay`) to `start-warm.ps1` or `run-flows.ps1` and a flow header `# needs: slow-link`.
2. Run the three flows with it and read the failures.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
