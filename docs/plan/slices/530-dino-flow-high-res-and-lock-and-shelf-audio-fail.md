### Slice 530 — Dino: `high-res-choice-phone`, `high-res-swap-on-wifi`, `lock`, `shelf-audio-on-start` fail on the S21
**Product:** Dino

*Planned 2026-12-07 from the device sweep devsweep-2141. Nothing built.*

**Touches:** `.maestro/dino/high-res-choice-phone.yaml`, `high-res-swap-on-wifi.yaml`, `lock.yaml`, `shelf-audio-on-start.yaml` and the code they cover

**Why.** run8.log: `high-res-choice-phone` `Assert that id: ReadingSurface is visible` FAILED; `high-res-swap-on-wifi` missing markers `[HighRes] <id>: fetching the high-res pack`, `high-res v`, `swapped` (15 s). run9.log: `lock` `Assert that id: LockChip is not visible` FAILED; `shelf-audio-on-start` missing `[AudioPack] shelf audio fa: finished`. One run each (first failure); rerun once before fixing.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Rerun each once; the ones that fail again at the same step get their debug folder read.
2. Fix app or flow per flow.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
