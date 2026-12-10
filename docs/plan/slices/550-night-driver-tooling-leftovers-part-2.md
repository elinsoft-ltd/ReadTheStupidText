# Slice 550 — Night-driver tooling leftovers, part 2 (items marked "ClaudeSkills work" of Slice 538)
**Product:** Shared

*Planned 2026-12-09 by the plan cleanup (split out of Slice 538).*

*Plan cleanup check 2026-12-09 (22:12): keep open, not started; the work is Slice 538 items 49-85 (that file holds their text). Checked live: `gh run list -R ashkansirous/ClaudeSkills --limit 1` shows the newest run failed (2026-12-08, 3-5 s, never started), so the "Actions must start first" precondition is still unmet; this is a start condition, not a wait inside the work. `store-publish-guard.mjs` line 382 still matches `msstore publish` (item 51 still open). No item is ticked: none has a test on ClaudeSkills `origin/main` that I found.*

Take over Slice 538 items 49-85 that are marked "ClaudeSkills work" or name only ClaudeSkills paths (briefs and guards, store-publish-guard `--help`, slow driver tests, batch-release 404 retry, main-shell-guard stale ledger, install.ps1 routes, review-gate markers, usage-limit resume, low-disk reclaim). Build in ClaudeSkills, one branch per area; GitHub Actions on that repo must be able to start first (read `gh run list -R ashkansirous/ClaudeSkills --limit 1`).

**Touches:** ClaudeSkills `skills/run-wave/`, `skills/run-all-waves/`, `skills/feedback-loop/`, `home/`. Nothing in this repo's `src/`.

Done when each moved item is ticked with a test, and Slice 538 keeps only items 1-48.
