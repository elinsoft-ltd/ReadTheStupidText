### Slice 513 — Emulator runner tidy-ups (follow-ups of Slice 301)
**Product:** Shared

*Plan cleanup check 2026-12-08: keep open. Items 1-2 are on origin/main (#1579). Item 3 is not built: `Get-FlowWaitMs` (speed.ps1:210-221) sums each `timeout:` once and says a loop adds nothing, and `run-flows.ps1:551` computes the limit without logging it. No outside wait; the Not yet verified emulator line stays in unverified.md and does not hold the slice.*

*Items 1-2 merged as PR #1579 (d6cf04138, 2026-12-06); item 3 (follow-up) open; fast checks and both reviews done, not yet verified on a real emulator run (see below).*

*Planned 2026-12-05 by plan cleanup (moved out of the Outstanding work follow-ups of Slice 301).*

Small tooling fixes left by Slice 301's review.

**Touches:** `tools/emulator/speed.ps1`, `tools/emulator/common.ps1`, `tools/emulator/test-speed.ps1`, `tools/emulator/run-flows.ps1` (review fix: the caller text and per-flow limit)

## Work

- [x] 1. Overall timeout in `speed.ps1` `Wait-ProcessWithCrashWatch` (line ~208): the `while (-not $Process.WaitForExit(...))` loop waits forever. Bound it (a few minutes over the longest flow), kill the tree and report runner stuck. Self-test with a fake process that never ends.
- [x] 2. Reword `WATCH kill-wait done: the Maestro process ended after the kill.` (common.ps1:247) so a natural end does not read as a kill.
- [ ] 3. Scale the per-flow limit in `speed.ps1` (`Get-MaestroMaxSeconds`) by the `repeat:`/`retry:` loop count, or log the computed limit at flow start (s513-check finding 1; a `timeout:` inside a loop is counted once today).

*Changed while building:* the overall limit in `speed.ps1` is a base of 900 s plus the flow's own `timeout:` waits, with an `RTST_MAESTRO_MAX_SECONDS` override. A timeout is reported as "runner stuck" (not as a crash kill) in `run-flows.ps1`, and a Maestro timeout now ends the whole run (RunnerStuck), so one frozen emulator does not burn 15 minutes on every remaining flow. The `kill-wait done` line in `common.ps1` now says whether Maestro ended by itself or after the kill. Fast checks in the fix pass: `test-speed`, `test-lint-flows` and `lint-flows` under pwsh and 5.1, all exit 0.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s513-high.md findings 6/6 "timeout returns `$true`, indistinguishable from a crash kill"
- review read: D:/ReadTheStupidText-worktrees/reviews/s513-medium.md findings 3/3 "Per-flow limit counts only `timeout:` lines in the flow's own file."
- High 1-6: all fixed (timeout reported as runner stuck, header comment, limit tied to the flow with an override, lost space restored, self-test deepened, kill-wait line tells the two ends apart). The `tools/CLAUDE.md` rule line naming the limit is left for the index pass.
- Medium 1-3: all fixed (sub-flow and inline waits counted, a timeout ends the run, result carries TimedOut instead of a script global). No findings skipped.
- review read: D:/ReadTheStupidText-worktrees/reviews/s513-check.md findings 5/5 "tools/emulator/speed.ps1:215, important (low-likelihood)". Applied: none (verdict: no blocking findings); each has its own Skip line below.
- Skipped #1 (`reviews/s513-check.md`): "tools/emulator/speed.ps1:215, important (low-likelihood). Sum of `timeout:` counts a wait once" - follow-up: scale the limit by the loop count or log the computed limit at flow start; a known limit, and `RTST_MAESTRO_MAX_SECONDS` overrides it for a looping flow.
- Skipped #2 (`reviews/s513-check.md`): "tools/emulator/run-flows.ps1:452, nit. A cleanly killed timeout reports RunnerStuck/StuckPid, so summaries" - wording only; the run still stops correctly.
- Skipped #3 (`reviews/s513-check.md`): "tools/emulator/speed.ps1:236, nit. Timeout is checked before the crash probe each" - nit; a crash and the limit in one poll interval is rare and both end the run.
- Skipped #4 (`reviews/s513-check.md`): "tools/emulator/speed.ps1:214-215, nit. Regex `(?:runFlow|file)\s*:` also matches non-runFlow `file:` keys; `GetFullPath`" - nit; no flow in the repo uses such a path, and the lint passes.
- Skipped #5 (`reviews/s513-check.md`): "tools/emulator/run-flows.ps1:444, nit. `Get-Content $File.FullName -Raw` is wildcard-based; a flow named" - nit; no flow name contains brackets.

#### For CLAUDE.md (lifted 2026-12-06)
- `tools/emulator/speed.ps1`: one Maestro run has an overall limit (base 900 s plus the flow's own `timeout:` waits; `RTST_MAESTRO_MAX_SECONDS` overrides). Past it the tree is killed, the flow reports runner stuck and the run stops. (Slice 513: docs/plan/slices/513-emulator-runner-tidy-ups.md)

#### Outstanding work

- Follow-up: the per-flow limit in `speed.ps1` (`Get-MaestroMaxSeconds`) counts a `timeout:` once even inside `repeat:`/`retry:`; scale by the loop count or log the computed limit at flow start (s513-check finding 1).

#### Not yet verified
- [emulator] The next real emulator run shows the new runner stuck text and the per-flow time limits including sub-flow waits.
