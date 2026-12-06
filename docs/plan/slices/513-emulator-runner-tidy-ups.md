### Slice 513 — Emulator runner tidy-ups (follow-ups of Slice 301)
**Product:** Shared

*Built 2026-12-06, not merged; fast checks and both reviews done, not yet verified on a real emulator run (see below).*

*Planned 2026-12-05 by plan cleanup (moved out of the Outstanding work follow-ups of Slice 301).*

Small tooling fixes left by Slice 301's review.

**Touches:** `tools/emulator/speed.ps1`, `tools/emulator/common.ps1`, `tools/emulator/test-speed.ps1`, `tools/emulator/run-flows.ps1` (review fix: the caller text and per-flow limit)

## Work

- [x] 1. Overall timeout in `speed.ps1` `Wait-ProcessWithCrashWatch` (line ~208): the `while (-not $Process.WaitForExit(...))` loop waits forever. Bound it (a few minutes over the longest flow), kill the tree and report runner stuck. Self-test with a fake process that never ends.
- [x] 2. Reword `WATCH kill-wait done: the Maestro process ended after the kill.` (common.ps1:247) so a natural end does not read as a kill.

*Changed while building:* the overall limit in `speed.ps1` is a base of 900 s plus the flow's own `timeout:` waits, with an `RTST_MAESTRO_MAX_SECONDS` override. A timeout is reported as "runner stuck" (not as a crash kill) in `run-flows.ps1`, and a Maestro timeout now ends the whole run (RunnerStuck), so one frozen emulator does not burn 15 minutes on every remaining flow. The `kill-wait done` line in `common.ps1` now says whether Maestro ended by itself or after the kill. Fast checks in the fix pass: `test-speed`, `test-lint-flows` and `lint-flows` under pwsh and 5.1, all exit 0.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s513-high.md findings 6/6 "timeout returns `$true`, indistinguishable from a crash kill"
- review read: D:/ReadTheStupidText-worktrees/reviews/s513-medium.md findings 3/3 "Per-flow limit counts only `timeout:` lines in the flow's own file."
- High 1-6: all fixed (timeout reported as runner stuck, header comment, limit tied to the flow with an override, lost space restored, self-test deepened, kill-wait line tells the two ends apart). The `tools/CLAUDE.md` rule line naming the limit is left for the index pass.
- Medium 1-3: all fixed (sub-flow and inline waits counted, a timeout ends the run, result carries TimedOut instead of a script global). No findings skipped.

#### For CLAUDE.md
- `tools/emulator/speed.ps1`: one Maestro run has an overall limit (base 900 s plus the flow's own `timeout:` waits; `RTST_MAESTRO_MAX_SECONDS` overrides). Past it the tree is killed, the flow reports runner stuck and the run stops. (Slice 513: docs/plan/slices/513-emulator-runner-tidy-ups.md)

#### Not yet verified
- [emulator] The next real emulator run shows the new runner stuck text and the per-flow time limits including sub-flow waits.
