# Slice 575 — Pick and leftover-worktree tooling (split out of Slice 538 items 1-3, 5, 10, 13, 14, 25, 26, 44, 45, 58, 88)
**Product:** Shared

*Planned 2026-12-09 by the plan cleanup (split out of Slice 538).*

**Touches:** ClaudeSkills `skills/parallel-check/parallel_check.py`, `skills/run-wave/wave-step.mjs`, `skills/run-all-waves/clean-stale.mjs`, `next-slice.mjs`, `slice-runner.md`. Nothing in this repo's `src/`.

Build in ClaudeSkills. Each item keeps its text and Verify line from Slice 538 (`docs/plan/slices/538-feedback-loop-2026-12-07-2319-leftovers.md`), which holds the full wording.

1. [ ] A worktree with no PR is not live work for `parallel_check.py --pick` (538 item 1).
2. [ ] Two clashing in-progress drafts: the older resumes (item 2).
3. [ ] The stop line names the blocking worktrees or PRs (item 3).
4. [ ] `after-merge` compares with `--ignore-cr-at-eol` (item 5).
5. [ ] Check, then fix if real: `wave-step.mjs merged` matching a `chore/docs-index-*` PR (item 10; `claimBranchRegex` at `wave-step.mjs:99,128`).
6. [ ] `claim-prep` timeout and `&&` chaining in `slice-runner.md` (item 13).
7. [ ] `clean-stale.mjs` removes merged or no-PR worktrees after a clean check (items 14, 26, 44, 45, 58, 88): on disk 2026-12-09 `s414`, `s483-pick`, `s530-3`, `s532-2`, `s435-3`.
8. [ ] `claim-prep` refuses or shortens a slug that passes the path limit (item 25).
9. [ ] Picker ignores `Starts after: Slice N`: `next-slice.mjs` honours only `starts after YYYY-MM-DD` and `parallel_check.py` has no slice-dependency check, so 487 and 488 were picked before 484 was built. Verify: a fixture slice with `Starts after: Slice N` (N not built) is not offered. (feedback loop 2026-12-09)
10. [ ] A slice that needs an idle machine (480) was picked beside other work. Verify: the pick leaves a needs-idle slice out while another slice runs. (feedback loop 2026-12-09)
11. [ ] Tonight's leftover worktrees are not in item 7's list: s487, s487-2, s488, s552, s542, s461, s515-2, s540-index, `_shelf-s480`; the merged remote branch `feat/s435-3` (PR #1722) is still on origin because housekeeping 3 wrote "I'd have asked" instead of deleting it. Verify: clean-stale lists and removes them; housekeeping deletes merged remote heads without asking. (feedback loop 2026-12-09)
12. [ ] The plan-cleanup "at most 6 agents at once" cap is prose only; 7 ran on 2026-12-09. Verify: a dispatcher or hook refuses a 7th. (feedback loop 2026-12-09)
13. [ ] `status.json` of the night run went stale (still showed housekeeping-5 long after). Verify: status.json is rewritten at each driver step. (feedback loop 2026-12-09)
14. [ ] The night board card said "done" for slices that built nothing. Verify: a slice session with no merged PR reports "not built". (feedback loop 2026-12-09)
15. [ ] Slice sessions that ended with an empty log (435, 469, 561 try 2, housekeeping 1): nobody read the cause. Verify: the driver logs exit code and last stderr lines for a session with an empty log. (feedback loop 2026-12-09)
16. [ ] `tools/phone/preflight.ps1 -Fix` ran over 2 minutes and was abandoned; the start waited on the phone pre-flight though most slices need no device (owner: "why do I need phone pre-flight for my run waves", "checking phone lock ... should not take more than a couple of minutes"). Verify: pre-flight has a 2-minute timeout and runs in parallel with the first wave. (feedback loop 2026-12-09)

**Done when** each item is ticked with a test.
