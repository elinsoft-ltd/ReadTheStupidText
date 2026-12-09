# Slice 544 — Run-all-waves VM window and live-checks domain file
**Product:** Shared

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 515 item 11). Part (b) done 2026-12-08 by the coordinator: .claude/live-checks.local.json written in the primary checkout with the three domains the open [chrome] lines of docs/plan/unverified.md use (dino.elinsoft.co.uk, readthestupidtext.sirous.uk, play.google.com), git-ignored through .git/info/exclude (git check-ignore -v confirms). No owner question: the list is exactly the sites the checks name. Part (a) is still open.*

*Back to planned 2026-12-08 (feedback loop 2026-12-08-1903; park reason kept above). Part (b): the interactive session wrote the domain file and recorded it in PR #1705. Part (a): the "design it first" step is the wave's own work, not an owner question: the wave writes the design in this file and builds it (owner, 2026-12-08: "what is the point of refine and plan if you are going to stop every minute to ask a question").*

*2026-12-08 (housekeeping 1 of night 2026-12-08-2040): the slice had no checkbox, so tonight's slice-544 session saw `merged` and built nothing; the work list below was added. The night's park note (owner decision on domains) no longer holds, since part (b) is done (#1705).*

**Touches:** none in this repo (ClaudeSkills `skills/run-all-waves/`).

## Work
- [x] (b) .claude/live-checks.local.json written and git-ignored (PR #1705)
- [ ] (a) design (in this file) and build the VM window at a wave boundary in ClaudeSkills skills/run-all-waves/run-all-waves.ps1

Moved out of Slice 515 item 11 (not built). Work: (a) `run-all-waves.ps1` leaves a window at a wave boundary for the VM when memory is low (today it only records `status.json lowMemory`); design it first. (b) Create `.claude/live-checks.local.json` once the owner's allowed Chrome domains are listed in a file or note; check it is git-ignored (`run-all-waves.ps1` reports `not-ignored`).
