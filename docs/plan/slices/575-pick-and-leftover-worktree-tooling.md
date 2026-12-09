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

**Done when** each item is ticked with a test.
