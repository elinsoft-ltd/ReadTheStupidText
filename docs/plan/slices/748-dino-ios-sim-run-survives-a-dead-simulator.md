### Slice 748 — Dino: an iOS simulator run survives a simulator that dies mid-batch
**Product:** Dino

*In progress (claimed).*

**Untried:** that a freshly created simulator works on the same runner after the first one is lost

**Touches:** `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/scripts/ios-sim-replace.sh` (new, over 20 lines), `.github/scripts/ios-sim-replace.test.mjs` (new, over 20 lines)
**Analytics:** none: CI only, nothing a user sees changes

## Why

Slice 660 item 10 retries a flow once when the simulator is no longer booted. Read 2026-12-25 from the run logs since 2026-12-23: the retry fired 6 times in 5 runs and passed once.

| Run | Flow | Retry |
| --- | --- | --- |
| 51663278325 | ios-status-bar-icons | exit 0 |
| 51846329248 | ios-onboarding-tour | exit 1 (bootstatus finished) |
| 51826862306 | ios-picture-swipe-back | exit 1 (cause not read) |
| 51826557543 | ios-store-server-errors | exit 1 |
| 51826557543 | record-save-fails | exit 1 |
| 51779516430 | ios-store-story-language | exit 1 |

In runs 51826557543 and 51779516430 `simctl bootstatus` itself answered "boot failed", "Unable to boot device because we cannot determine the runtime bundle", and the retry then failed with "was requested, but it is not connected". Waiting for bootstatus cannot bring that device back.

## Work

1. [ ] (probe) In one dispatch run, delete the booted simulator, create and boot a fresh one and run one flow on it. Also read the five failed retries' logs and say for each whether the device was lost or the flow failed on a healthy simulator.
   - Log reading (done on the PC 2026-12-26; this part of item 1 is read, the dispatch part still needs the PC's macOS run). Device lost when the retry ran: 51826862306 ios-picture-swipe-back (`was requested, but it is not connected`, then `Process spawn via launchd failed because device is not booted`), 51826557543 ios-store-server-errors (`Unable to boot device because we cannot determine the runtime bundle`) and record-save-fails (`Device boot failed`), 51779516430 ios-store-story-language (`Device boot failed`). 51846329248 ios-onboarding-tour: cannot tell; the first failure was `Connection interrupted` from CoreSimulatorService, the retry failed on an element with the app still running, so likely a flow failure on a live device. Two newer runs, 51931293492 and 51941925316: likely lost too. No flow that came after a lost device in the same batch passed.
2. [x] For a lost device (boot fails), create and boot a fresh simulator, install the app again, then retry the flow; the flows after it use the new one. Built in `ios-sim-replace.sh` (`replace`, `wait-booted`, `force-loss`) and called from the `Run the flow` step: after `wait_sim_booted` a simulator still not in `simctl list devices booted` is replaced by `ios-sim-boot.sh` (`RETRY_ATTEMPT=2` deletes the old one of the same name, the same `SIM_DEVICE_PATTERNS`, 20 s settle, capped at 600 s, TERM then KILL), the app is installed again (`APP_PATH`, now exported by `Install the app`), `SIM_UDID` is set in the shell and, through `$GITHUB_ENV`, for the later steps. Still at most 3 retries; a flow failing on a booted simulator is never retried; a failed replacement is a warning and the next retry tries again. The bootstatus cap is now a real cut-off (KILL after a 5 s grace), since a plain `wait` after TERM could hang. The iPhone Duo path is unchanged. Tests: `ios-sim-replace.test.mjs` (fake `xcrun`: device back, device replaced and app installed, replacement refused, boot hung and ignoring TERM, wait-booted cut off, forced loss).
   - What is lost with the old device: before replacing, the old simulator's app log (and `Library/test-hook.log`) is saved where readable to `$RUNNER_TEMP/sim-lost-log.txt`; the steps `Check the expect-log markers` and `Check the pack clips played` read it too, name each replaced flow in a warning (`sim-replaced.txt`) and the clip check is a warning, not a failure, after a replacement. A new simulator starts with a clean app state: each replacement prints a warning that says so. Small, not handled: `Subscription flip verdict` reads the new device's `layout-trace.log` and still fails when the replaced device lost it (a real gap in what the run proved).
3. [ ] Show it on a runner: force the case (delete or shut down the device mid-batch) in one dispatch run and read the retry passing. The switch is the `force_sim_loss` dispatch input (default false): the simulator is deleted just before the second flow of the list (the first when there is one flow). Search the log for `FORCED SIM LOSS`, `REPLACEMENT SIM: <old> -> <new>`, `REPLACEMENT SIM: installing the app`, `retry 1 of <flow>: exit 0 (simulator <new>)` and that the third flow runs on the new device. Coordinator's choice: one run with the forced loss serves as both the probe (item 1) and the proof (item 3).
