# Slice 544 — Run-all-waves VM window and live-checks domain file
**Product:** Shared

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 515 item 11). Part (b) done 2026-12-08 by the coordinator: .claude/live-checks.local.json written in the primary checkout with the three domains the open [chrome] lines of docs/plan/unverified.md use (dino.elinsoft.co.uk, readthestupidtext.sirous.uk, play.google.com), git-ignored through .git/info/exclude (git check-ignore -v confirms). No owner question: the list is exactly the sites the checks name. Part (a) is still open.*

**Touches:** none in this repo (ClaudeSkills `skills/run-all-waves/`).

Moved out of Slice 515 item 11 (not built). Work: (a) `run-all-waves.ps1` leaves a window at a wave boundary for the VM when memory is low (today it only records `status.json lowMemory`); design it first. (b) Create `.claude/live-checks.local.json` once the owner's allowed Chrome domains are listed in a file or note; check it is git-ignored (`run-all-waves.ps1` reports `not-ignored`).
