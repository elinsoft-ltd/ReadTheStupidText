### Slice 748 — Dino: an iOS simulator run survives a simulator that dies mid-batch
**Product:** Dino

*Planned (2026-12-25, moved out by the plan cleanup from the Slice 660 item 10 Watch line, which fired). No outside waits.*

**Untried:** that a freshly created simulator works on the same runner after the first one is lost

**Touches:** `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines)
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

- [ ] 1. (probe) In one dispatch run, delete the booted simulator, create and boot a fresh one and run one flow on it. Also read the five failed retries' logs and say for each whether the device was lost or the flow failed on a healthy simulator.
- [ ] 2. For a lost device (boot fails), create and boot a fresh simulator, install the app again, then retry the flow; the flows after it use the new one.
- [ ] 3. Show it on a runner: force the case (delete or shut down the device mid-batch) in one dispatch run and read the retry passing.
