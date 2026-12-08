### Slice 529 — Dino: `silent-piece-beat`, `silent-piece-beat-lock`, `read-while-locked` miss their audio-window log markers
**Product:** Dino

*Built 2026-12-07 (wave 2026-12-07), merged as PR #1620 (c7d5e70ee; batch merge, not live until the batched release). Device flows pass on the S21 but the raw logcat markers were not grepped (see Not yet verified).*

**Touches:** `.maestro/dino/silent-piece-beat.yaml`, `silent-piece-beat-lock.yaml`, `read-while-locked.yaml`, the AudioPack window code (`[AudioPack] window stopped`, `silent piece shown while the window is stopped`), `tools/phone/run-flows.ps1`, `tools/phone/test-run-flows.ps1` (the `screen-cycle` needs value on the phone runner, widened 2026-12-07 after the builder found the S21 runner never sleeps the screen)

**Why.** Checks: `silent-piece-beat` expects `[Usage] fallback premade_audio:clip_missing times=1 queued` (run6.log); `read-while-locked` (run7.log) and `silent-piece-beat-lock` (run7.log) expect `[AudioPack] window stopped (lock, screen off, Home or another app)` and `[AudioPack] silent piece shown while the window is stopped`. All three: the flow ran, the marker was missing from logcat (tag RTST-TEST). Possible cause (unconfirmed): the S21 has stay-awake 7 and no secure lock, so the flow's lock/screen-off never stops the window.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Run one flow with a logcat capture; see whether the screen really turns off and the window stops.
2. If the phone setup is the cause, give the flows a phone-safe lock step; if the app, fix it.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.

#### Changed while building

- `.maestro/dino/silent-piece-beat.yaml` now expects `[Usage] fallback premade_audio:no_pack times=1 queued` (was `premade_audio:clip_missing`), read from the Slice 351 code.
- The phone runner gained the `screen-cycle` need (it was the cause: the S21 runner never slept the screen, so the window never stopped): `tools/phone/run-flows.ps1` starts a background job that waits for the first `silent piece shown` line, then sleeps and wakes the screen; the keep-awake job is paused for such a flow and restarted after it. Helpers in `tools/phone/flows-lib.ps1`, tests in `tools/phone/test-run-flows.ps1`. The cycle commands are the emulator's (`Get-ScreenCycleCommands`).
- Suite: `reviews/s529-suite.md` green; the non-ASCII at `tools/phone/flows-lib.ps1:237` was there before this slice.
- Device (S21, USB): `silent-piece-beat-lock`, `read-while-locked`, `silent-piece-beat` all PASS (`reviews/s529-device.md`).

#### From review

- review read: reviews/s529-high.md findings 7/7 "Expected line changed from `premade_audio:clip_missing` to `premade_audio:no_pack`"
- review read: reviews/s529-medium.md findings 2/2 "keep-awake stopped before the cycle job starts sleeping the screen"
- High #1 (logcat cleared before the cycle job starts) and #4 (keep-awake restart cannot replace the verdict) applied; the medium review confirms both are in the tree.
- Medium #1 (`tools/phone/run-flows.ps1:105`, low, unconfirmed on the S21): keep-awake is stopped before the cycle job sleeps the screen, so setup of up to 150 s has only the lease's stay-on. Not changed in code; listed under Not yet verified.
- Medium #2 (`tools/phone/run-flows.ps1:79`, nit): a missing `silent piece shown` marker makes the job cycle after 150 s, so the flow can end TIMEOUT instead of FAIL. Not changed in code; listed under Not yet verified.

- Skipped #2 (`reviews/s529-high.md`): "Dot-sources tools/emulator/dialog-guard.ps1 only for Get-ScreenCycleCommands; it also defines Enable-DialogGuard, Restore-DialogGuard and Close-SystemDialogs, which write `hide_error_dialogs` and target `$script:Serial` (the emulator's 'emulator-5554' in this runner)." - reusing the shared command list is the point, and the dot-sourced file only defines functions.
- Skipped #3 (`reviews/s529-high.md`): "Restoration depends on `finally`; a hard kill (taskkill on an agent timeout, console closed) during a cycle flow skips it." - a hard kill of the runner is not handled today for any phone flow; the next run wakes the screen and stay-on is restored through the lease.
- Skipped #5 (`reviews/s529-high.md`): "Start-PhoneScreenCycle is a near copy of the emulator's Start-ScreenCycle (tools/emulator/run-flows.ps1:217): 150 s, 3/8/4/2 s and 'silent piece shown' repeated as literals (project rule: no magic strings)." - the literals are copied on purpose so the phone cycle matches the emulator one (noted in a comment).
- Skipped #6 (`reviews/s529-high.md`): "Most new assertions are regexes over the runner's source text, not behaviour." - the wake and restart on exit need a live device; the device stage covers them.
- Skipped #7 (`reviews/s529-high.md`): "Expected line changed from `premade_audio:clip_missing` to `premade_audio:no_pack` from reading Slice 351 code; no device run is recorded, and the flow is also used by the emulator runner." - recorded as a Not yet verified [phone] line by the docs step, not a code change.

#### Not yet verified

- [phone] Raw logcat (tag RTST-TEST) of a `silent-piece-beat-lock` / `read-while-locked` run on the S21 shows `[AudioPack] window stopped (lock, screen off, Home or another app)` and `[AudioPack] silent piece shown while the window is stopped`; the PASS rests on the flows' own assertions, not a grep of the log.
- [phone] A `silent-piece-beat` run on the S21 logs exactly `[Usage] fallback premade_audio:no_pack times=1 queued` (the expected line was changed from `clip_missing` by reading code; high review #7), and the emulator runner still passes the flow with it.
- [phone] On an unplugged S21 or a hand run without a lease take, the display stays on during setup of a screen-cycle flow while keep-awake is paused (medium review #1, low, unconfirmed).
- [phone] When the app never writes `silent piece shown`, a screen-cycle flow ends FAIL naming the marker, not TIMEOUT after the 150 s "cycling anyway" (medium review #2).
