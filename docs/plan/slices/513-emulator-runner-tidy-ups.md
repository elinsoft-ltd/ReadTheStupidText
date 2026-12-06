### Slice 513 — Emulator runner tidy-ups (follow-ups of Slice 301)
**Product:** Shared

*In progress (wave 2026-12-06), draft PR.*

*Planned 2026-12-05 by plan cleanup (moved out of the Outstanding work follow-ups of Slice 301); not started.*

Small tooling fixes left by Slice 301's review.

**Touches:** `tools/emulator/speed.ps1`, `tools/emulator/common.ps1`, `tools/emulator/test-speed.ps1`

## Work

- [ ] 1. Overall timeout in `speed.ps1` `Wait-ProcessWithCrashWatch` (line ~208): the `while (-not $Process.WaitForExit(...))` loop waits forever. Bound it (a few minutes over the longest flow), kill the tree and report runner stuck. Self-test with a fake process that never ends.
- [ ] 2. Reword `WATCH kill-wait done: the Maestro process ended after the kill.` (common.ps1:247) so a natural end does not read as a kill.
