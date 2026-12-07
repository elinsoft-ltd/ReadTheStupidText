### Slice 529 — Dino: `silent-piece-beat`, `silent-piece-beat-lock`, `read-while-locked` miss their audio-window log markers
**Product:** Dino

*Planned 2026-12-07 from the device sweep devsweep-2141. Nothing built.*

**Touches:** `.maestro/dino/silent-piece-beat.yaml`, `silent-piece-beat-lock.yaml`, `read-while-locked.yaml`, the AudioPack window code (`[AudioPack] window stopped`, `silent piece shown while the window is stopped`)

**Why.** Checks: `silent-piece-beat` expects `[Usage] fallback premade_audio:clip_missing times=1 queued` (run6.log); `read-while-locked` (run7.log) and `silent-piece-beat-lock` (run7.log) expect `[AudioPack] window stopped (lock, screen off, Home or another app)` and `[AudioPack] silent piece shown while the window is stopped`. All three: the flow ran, the marker was missing from logcat (tag RTST-TEST). Possible cause (unconfirmed): the S21 has stay-awake 7 and no secure lock, so the flow's lock/screen-off never stops the window.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Run one flow with a logcat capture; see whether the screen really turns off and the window stops.
2. If the phone setup is the cause, give the flows a phone-safe lock step; if the app, fix it.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
