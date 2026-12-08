# Slice 544 — Run-all-waves VM window and live-checks domain file
**Product:** Shared

*Parked 2026-12-08: outside: owner decision (the allowed Chrome domain list is in no file; the owner step is in docs/plan/unverified.md, console and account steps). Planned 2026-12-08 (plan-cleanup, moved out of Slice 515 item 11). Not started.*

**Touches:** none in this repo (ClaudeSkills `skills/run-all-waves/`).

Moved out of Slice 515 item 11 (not built). Work: (a) `run-all-waves.ps1` leaves a window at a wave boundary for the VM when memory is low (today it only records `status.json lowMemory`); design it first. (b) Create `.claude/live-checks.local.json` once the owner's allowed Chrome domains are listed in a file or note; check it is git-ignored (`run-all-waves.ps1` reports `not-ignored`).
