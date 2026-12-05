### Slice 515 — Feedback loop 2026-11-27-0154: ClaudeSkills and board chores
**Product:** Shared

*Planned 2026-12-05 by plan cleanup (moved out of Slice 469, items 1, 2, 6-12); not started.*

Moved out of Slice 469 (items 1, 2, 6-12). Each is built on a `chore/` branch in ClaudeSkills or agent-progress-board and ticked here with its PR.

**Touches:** none in this repo (the work is in `D:\ClaudeSkills` and agent-progress-board; this slice file is the only file here).

## Work
- [ ] 1. Secret reads: rotate the Play service-account key via `manage-secrets`; PreToolUse guard allowing only `grep '^KEY='` reads of any `secrets.env`; pin that form in the `analytics-query` agent. Verify with a guard test.
- [ ] 2. `question-stop.mjs` blocks a turn ending "Reply 1, 2 or 3" unless each option's text is in the same message (hook test).
- [ ] 6. Release-only Windows build (`Build-TestPackage.ps1`) added to run-wave briefs from touched paths; `code-review-pass` checks a "Debug-only API outside #if DEBUG" finding.
- [ ] 7. One always-present staging folder for mirror-to-drive; status-body template with `## Where it's live`; `upload.py trash` refuses `*.main.md`.
- [ ] 8. Find why helpers' `under_step` reports are refused (card has no step tree) and fix brief or board.
- [ ] 9. run-wave worktree snippet uses an absolute path (no unset `$W`).
- [ ] 10. Find why `clean-stale.mjs --stale` was denied by auto mode in wave 10 but passed in wave 9; offer the owner the allow line if needed (never edit `autoMode`).
- [ ] 11. Plan a VM window at a wave boundary; create `.claude/live-checks.local.json` with the domains the owner already allowed.
- [ ] 12. agent-progress-board `sync-docs`: print the SourceError cause, replace two git calls per file with one `git cat-file --batch`, bounded retry.
