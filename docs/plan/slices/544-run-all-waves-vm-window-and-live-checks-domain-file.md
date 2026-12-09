# Slice 544 — Run-all-waves VM window and live-checks domain file
**Product:** Shared

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 515 item 11). Part (b) done 2026-12-08 by the coordinator: .claude/live-checks.local.json written in the primary checkout with the three domains the open [chrome] lines of docs/plan/unverified.md use (dino.elinsoft.co.uk, readthestupidtext.sirous.uk, play.google.com), git-ignored through .git/info/exclude (git check-ignore -v confirms). No owner question: the list is exactly the sites the checks name. Part (a) is still open.*

*Back to planned 2026-12-08 (feedback loop 2026-12-08-1903; park reason kept above). Part (b): the interactive session wrote the domain file and recorded it in PR #1705. Part (a): the "design it first" step is the wave's own work, not an owner question: the wave writes the design in this file and builds it (owner, 2026-12-08: "what is the point of refine and plan if you are going to stop every minute to ask a question").*

*2026-12-08 (housekeeping 1 of night 2026-12-08-2040): the slice had no checkbox, so tonight's slice-544 session saw `merged` and built nothing; the work list below was added. The night's park note (owner decision on domains) no longer holds, since part (b) is done (#1705).*

*2026-12-09 plan-cleanup check: verdict close. Both work items are done and read live: ClaudeSkills PR #680 state MERGED 2026-12-09T01:25:53Z (`gh pr view 680`); `VmWindowMinutes` is on ClaudeSkills origin/main in skills/run-all-waves/run-all-waves.ps1 (`git grep`, 5 hits); .claude/live-checks.local.json exists (98 bytes) and `git check-ignore -v` names .git/info/exclude. The "(not built)" sentence at the bottom is the original brief, now superseded by Work and Design as built above. Not own work, left out: releasing the hold early when memory recovers (a later refinement, no slice yet).*

**Touches:** none in this repo (ClaudeSkills `skills/run-all-waves/`).

## Work
- [x] (b) .claude/live-checks.local.json written and git-ignored (PR #1705)
- [x] (a) design (in this file) and build the VM window at a wave boundary in ClaudeSkills skills/run-all-waves/run-all-waves.ps1 (ClaudeSkills PR #680, merged 2026-12-09, 166 driver tests pass; reviews high, medium and final in reviews/s544-*.md)

**Design as built (a):** in the rolling pool, when a slice is about to start, free memory is under `-LowMemoryGb` (8) and slice sessions are running, the driver stops starting slices and housekeeping (a hold, at most `-VmWindowMinutes` 120, at most one per `-VmWindowEveryMinutes` 120). When every session has ended it re-reads free memory and runs the live-checks session alone, so the desktop VM can start. Each window is recorded in `status.json` `vmWindows` (`outcome`: `drained` or `expired: sessions still running`). `-VmWindowMinutes 0` turns it off. Not built (later refinement): releasing the hold early when memory recovers.

Moved out of Slice 515 item 11 (not built). Work: (a) `run-all-waves.ps1` leaves a window at a wave boundary for the VM when memory is low (today it only records `status.json lowMemory`); design it first. (b) Create `.claude/live-checks.local.json` once the owner's allowed Chrome domains are listed in a file or note; check it is git-ignored (`run-all-waves.ps1` reports `not-ignored`).
