### Slice 748 — Dino: an iOS simulator run survives a simulator that dies mid-batch
**Product:** Dino

*Built 2026-12-26 (PR #2631); a forced simulator loss was replaced and the retry passed in dispatch run 52012060977, see item 3.*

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

1. [x] (probe) In one dispatch run, delete the booted simulator, create and boot a fresh one and run one flow on it. Also read the five failed retries' logs and say for each whether the device was lost or the flow failed on a healthy simulator.
   - Log reading (done on the PC 2026-12-26; this part of item 1 is read, the dispatch part is done by the run in item 3: a freshly created simulator does work on the same runner). Device lost when the retry ran: 51826862306 ios-picture-swipe-back (`was requested, but it is not connected`, then `Process spawn via launchd failed because device is not booted`), 51826557543 ios-store-server-errors (`Unable to boot device because we cannot determine the runtime bundle`) and record-save-fails (`Device boot failed`), 51779516430 ios-store-story-language (`Device boot failed`). 51846329248 ios-onboarding-tour: cannot tell; the first failure was `Connection interrupted` from CoreSimulatorService, the retry failed on an element with the app still running, so likely a flow failure on a live device. Two newer runs, 51931293492 and 51941925316: likely lost too. No flow that came after a lost device in the same batch passed.
2. [x] For a lost device (boot fails), create and boot a fresh simulator, install the app again, then retry the flow; the flows after it use the new one. Built in `ios-sim-replace.sh` (`replace`, `wait-booted`, `force-loss`) and called from the `Run the flow` step: after `wait_sim_booted` a simulator still not in `simctl list devices booted` is replaced by `ios-sim-boot.sh` (`RETRY_ATTEMPT=2` deletes the old one of the same name, the same `SIM_DEVICE_PATTERNS`, 20 s settle, capped at 600 s, TERM then KILL), the app is installed again (`APP_PATH`, now exported by `Install the app`), `SIM_UDID` is set in the shell and, through `$GITHUB_ENV`, for the later steps. Still at most 3 retries; a flow failing on a booted simulator is never retried; a failed replacement is a warning and the next retry tries again. The bootstatus cap is now a real cut-off (KILL after a 5 s grace), since a plain `wait` after TERM could hang. The iPhone Duo path is unchanged. Tests: `ios-sim-replace.test.mjs` (fake `xcrun`: device back, device replaced and app installed, replacement refused, boot hung and ignoring TERM, wait-booted cut off, forced loss).
   - What is lost with the old device: before replacing, the old simulator's app log (and `Library/test-hook.log`) is saved where readable to `$RUNNER_TEMP/sim-lost-log.txt`; the steps `Check the expect-log markers` and `Check the pack clips played` read it too, name each replaced flow in a warning (`sim-replaced.txt`) and the clip check is a warning, not a failure, after a replacement. A new simulator starts with a clean app state: each replacement prints a warning that says so. Small, not handled: `Subscription flip verdict` reads the new device's `layout-trace.log` and still fails when the replaced device lost it (a real gap in what the run proved).
   - Changed after review: a simulator counts as booted through `ios-sim-replace.sh is-booted` (a list that hangs means not booted); every `simctl` call on a lost simulator in the script has a time cap (TERM, grace, KILL); `SIM_UDID` goes to `$GITHUB_ENV` only after the app was installed on the new simulator.
3. [x] Show it on a runner: force the case (delete or shut down the device mid-batch) in one dispatch run and read the retry passing. The switch is the `force_sim_loss` dispatch input (default false): the simulator is deleted just before the second flow of the list (the first when there is one flow). Search the log for `FORCED SIM LOSS`, `REPLACEMENT SIM: <old> -> <new>`, `REPLACEMENT SIM: installing the app`, `retry 1 of <flow>: exit 0 (simulator <new>)` and that the third flow runs on the new device. Coordinator's choice: one run with the forced loss serves as both the probe (item 1) and the proof (item 3).
   - Proof run, 2026-12-26, success, on commit `1a6c1030b`: https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52012060977 with `force_sim_loss=true` and flows ios-onboarding-skip, ios-status-bar-icons, ios-reading-speed-row. The log reads `FORCED SIM LOSS: deleting simulator BEE8017C...`, `REPLACEMENT SIM: BEE8017C... -> FD6FC3B9...` and `retry 1 of .maestro/dino/ios-status-bar-icons.yaml: exit 0 (simulator FD6FC3B9...)`; the third flow, `FLOW PASS .maestro/dino/ios-reading-speed-row.yaml (87 s)`, ran on FD6FC3B9. From the loss to the retry result: 7 min 28 s.
   - Second proof run, 2026-12-26, success, on the last code commit `56a7bf188` (it only groups the `$GITHUB_ENV` writes of `Install the app`, actionlint SC2129): https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52020112807 with `force_sim_loss=true`, flow ios-status-bar-icons. The log reads `REPLACEMENT SIM: A82A9631... -> A1E44BD2...` and `retry 1 of .maestro/dino/ios-status-bar-icons.yaml: exit 0 (simulator A1E44BD2...)`.
   - The first proof run had three `LOG MARKER MISSING` warnings, cause not read; earlier runs' logs have such warnings too (0 to 10 per run in the six logs read for item 1).

#### From review

- review read: `reviews/s748-high.md` findings 8/8 "the cap warning prints $1 after shift 2"
- review read: `reviews/s748-medium.md` findings 3/3 "empties the lines already written, not just the tail"

High review on `074b9ac2d`: the review fork rated findings 1 and 2 important, the reviewer re-rated them small; both are fixed (uncapped `simctl` calls could hang; `SIM_UDID` was exported before the install). Medium review on the fixes: 0 important, 3 small.

- Skipped #3 (`reviews/s748-high.md`): "the replacement boot and install bypass .github/scripts/retry.mjs" - marked small and not promoted; only important findings are fixed.
- Skipped #4 (`reviews/s748-high.md`): "the cap warning prints $1 after shift 2" - marked small and not promoted; only important findings are fixed.
- Skipped #5 (`reviews/s748-high.md`): "kill_tree KILL runs after the TERM pass and grace" - marked small and not promoted; only important findings are fixed.
- Skipped #6 (`reviews/s748-high.md`): "the replacement simulator skips the 'Cold-start the app' and 'Warm the Maestro driver' steps" - marked small and not promoted; only important findings are fixed.
- Skipped #7 (`reviews/s748-high.md`): "does not count the replacement time" - marked small and not promoted; only important findings are fixed.
- Skipped #8 (`reviews/s748-high.md`): "the tests do not pin the contract with the workflow" - marked small and not promoted; partly covered by tests added since.
- Skipped #1 (`reviews/s748-medium.md`): "empties the lines already written, not just the tail" - marked small and not promoted; only important findings are fixed.
- Skipped #2 (`reviews/s748-medium.md`): "counts as not booted, so a healthy slow simulator can be deleted" - marked small and not promoted; only important findings are fixed.
- Skipped #3 (`reviews/s748-medium.md`): "other simctl and Maestro calls in the flow loop stay uncapped" - marked small and not promoted; older code, only important findings are fixed.

#### For CLAUDE.md

For `.github/CLAUDE.md`:

- A simulator lost mid-batch is replaced by the flow step of `dinoreader-ios-sim.yml`; a dispatch with `force_sim_loss=true` proves it; search the log for `REPLACEMENT SIM`. (Slice 748: docs/plan/slices/748-dino-ios-sim-run-survives-a-dead-simulator.md)

#### Small review findings (not fixed)

- .github/scripts/ios-sim-replace.sh:98 the replacement boot and install bypass `retry.mjs`, so a boot that hits its cap gets no `OUTSIDE_CAUSE` marker and no rerun (reviews/s748-high.md #3)
- .github/scripts/ios-sim-replace.sh:47 the cap warning names the first word of the command (`env`), not what was capped (reviews/s748-high.md #4)
- .github/scripts/ios-sim-replace.sh:50 the KILL pass misses children re-parented after TERM (reviews/s748-high.md #5)
- .github/workflows/dinoreader-ios-sim.yml:772 the replacement simulator skips the cold start and the Maestro driver warm-up (reviews/s748-high.md #6)
- .github/workflows/dinoreader-ios-sim.yml:563 the 200 min step cap does not count replacement time (reviews/s748-high.md #7)
- .github/scripts/ios-sim-replace.test.mjs:45 test gaps in the contract with the workflow, partly covered since (reviews/s748-high.md #8)
- .github/scripts/ios-sim-replace.sh:101 a capped `log show` drops the partial log (reviews/s748-medium.md #1)
- .github/scripts/ios-sim-replace.sh:72 two 20 s list timeouts can delete a healthy simulator (reviews/s748-medium.md #2)
- .github/workflows/dinoreader-ios-sim.yml:866 other `simctl` and Maestro calls in the flow loop are uncapped, older code (reviews/s748-medium.md #3)
