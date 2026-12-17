# Slice 575 — Pick and leftover-worktree tooling (split out of Slice 538 items 1-3, 5, 10, 13, 14, 25, 26, 44, 45, 58, 88)
**Product:** Shared

*Built 2026-12-10 in ClaudeSkills (15 of 16 items; item 12 not built, waits on the owner's hook line). ClaudeSkills PR #692 merged; record merged as PR #1839 (bc309185f).*

*Plan-cleanup check 2026-12-10: close. Items 1-11 and 13-16 are built and merged. Item 12 is moved out: it is an owner step (a hook line in ClaudeSkills `home/settings.json`, which a builder never edits), not builder work; checked on ClaudeSkills origin/main, no plan-cleanup cap hook is registered (the cap is still prose at `skills/plan-cleanup/SKILL.md` step 3). It stays as one Outstanding work line; the owner never said anything about it (`user-says`: 0 matches).*

**Touches:** ClaudeSkills `skills/parallel-check/parallel_check.py`, `skills/run-wave/wave-step.mjs`, `skills/run-all-waves/clean-stale.mjs`, `next-slice.mjs`, `slice-runner.md`. Nothing in this repo's `src/`.

Build in ClaudeSkills. Each item keeps its text and Verify line from Slice 538 (`docs/plan/slices/538-feedback-loop-2026-12-07-2319-leftovers.md`), which holds the full wording.

1. [x] A worktree with no PR is not live work for `parallel_check.py --pick` (538 item 1).
2. [x] Two clashing in-progress drafts: the older resumes (item 2).
3. [x] The stop line names the blocking worktrees or PRs (item 3).
4. [x] `after-merge` compares with `--ignore-cr-at-eol` (item 5).
5. [x] Check, then fix if real: `wave-step.mjs merged` matching a `chore/docs-index-*` PR (item 10; `claimBranchRegex` at `wave-step.mjs:99,128`).
6. [x] `claim-prep` timeout and `&&` chaining in `slice-runner.md` (item 13).
7. [x] `clean-stale.mjs` removes merged or no-PR worktrees after a clean check (items 14, 26, 44, 45, 58, 88): on disk 2026-12-09 `s414`, `s483-pick`, `s530-3`, `s532-2`, `s435-3`.
8. [x] `claim-prep` refuses or shortens a slug that passes the path limit (item 25).
9. [x] Picker ignores `Starts after: Slice N`: `next-slice.mjs` honours only `starts after YYYY-MM-DD` and `parallel_check.py` has no slice-dependency check, so 487 and 488 were picked before 484 was built. Verify: a fixture slice with `Starts after: Slice N` (N not built) is not offered. (feedback loop 2026-12-09)
10. [x] A slice that needs an idle machine (480) was picked beside other work. Verify: the pick leaves a needs-idle slice out while another slice runs. (feedback loop 2026-12-09)
11. [x] Tonight's leftover worktrees are not in item 7's list: s487, s487-2, s488, s552, s542, s461, s515-2, s540-index, `_shelf-s480`; the merged remote branch `feat/s435-3` (PR #1722) is still on origin because housekeeping 3 wrote "I'd have asked" instead of deleting it. Verify: clean-stale lists and removes them; housekeeping deletes merged remote heads without asking. (feedback loop 2026-12-09)
12. [x] Built 2026-12-17 in ClaudeSkills Slice 133 (PR #767, merged 468673170): hook `skills/plan-cleanup/agent-cap.mjs`, registered in `home/settings.json` (PreToolUse Agent, SubagentStart, SubagentStop) after the owner's "5- do it" (2026-12-16); a scripted run on the installed hook denied the 7th and allowed one after a finish. Live check in a real plan cleanup still open (Slice 133 *Not yet verified*). Old note: [moved 2026-12-10 to an Outstanding work owner line; not this slice's builder work] NOT BUILT (Slice 575 builder: a refusing hook must be registered in `home/settings.json` `hooks`, which a builder never edits, and the plan-cleanup Agent calls leave no running-agent count a script could read; the cap is still prose in `skills/plan-cleanup/SKILL.md` line 26; needs the owner's hook line or a driver that dispatches the agents itself). The plan-cleanup "at most 6 agents at once" cap is prose only; 7 ran on 2026-12-09. Verify: a dispatcher or hook refuses a 7th. (feedback loop 2026-12-09)
13. [x] `status.json` of the night run went stale (still showed housekeeping-5 long after). Verify: status.json is rewritten at each driver step. (feedback loop 2026-12-09)
14. [x] The night board card said "done" for slices that built nothing. Verify: a slice session with no merged PR reports "not built". (feedback loop 2026-12-09)
15. [x] Slice sessions that ended with an empty log (435, 469, 561 try 2, housekeeping 1): nobody read the cause. Verify: the driver logs exit code and last stderr lines for a session with an empty log. (feedback loop 2026-12-09)
16. [x] (built as starter wording in `skills/run-wave/all-waves-start.md` step 5, tested by `housekeeping-start-575.test.mjs`; `tools/phone/preflight.ps1` itself is unchanged) `tools/phone/preflight.ps1 -Fix` ran over 2 minutes and was abandoned; the start waited on the phone pre-flight though most slices need no device (owner: "why do I need phone pre-flight for my run waves", "checking phone lock ... should not take more than a couple of minutes"). Verify: pre-flight has a 2-minute timeout and runs in parallel with the first wave. (feedback loop 2026-12-09)

**Done when** each item is ticked with a test.

*Changed while building:*

- Item 12 is not built. A refusing hook must be registered in `home/settings.json` `hooks`, which only the owner may change, and the plan-cleanup Agent calls leave no running-agent count a script could read. The cap stays prose in `skills/plan-cleanup/SKILL.md` line 26.
- Item 16 is wording only: the 2-minute cap and "run in parallel with the first wave" are starter wording in `skills/run-wave/all-waves-start.md` step 5 (test `housekeeping-start-575.test.mjs`); no code enforces the cap and `tools/phone/preflight.ps1` is unchanged.

~~**You:** register the 6-agent plan-cleanup cap hook~~ Done 2026-12-17 (owner, "5- do it", 2026-12-16; ClaudeSkills PR #767) | add a hook in ClaudeSkills `home/settings.json` `hooks` that refuses a 7th concurrent plan-cleanup Agent call, then tick item 12

#### From review

review read: `D:/ReadTheStupidText-worktrees/reviews/s575-high.md` findings 8/8 "`--leftovers` removes a worktree with no open PR and no commit outside the remotes, without checking how recently it was used."
review read: `D:/ReadTheStupidText-worktrees/reviews/s575-medium.md` findings 8/8 "A worktree whose PR closed but has fresh tracked edits is skipped as non-live work."
- Applied: every finding of both files except the three skips below (the fixer's skip list names no other).

- Skipped #7 (`reviews/s575-high.md`): "`claimBranchRegex` now rejects any `s<N>-...` branch whose slug contains `docs-index`, `feedback-loop` or `plan-cleanup` anywhere (`(?!.*(...))`)." - nit, caller told the fixer to skip it; the substring rule is what item 5 asks for.
- Skipped #7 (`reviews/s575-medium.md`): "`info(s).needsIdle` is false for UNKNOWN_FILE_INFO, so a transient git timeout on a running idle-only slice lets another slice start beside it." - nit, caller told the fixer to skip it.
- Skipped #8 (`reviews/s575-medium.md`): "A slice session that correctly finds its slice already built by an earlier night ends cleanly with no PR in its window, so Test-SliceMerged is false and the card says "NOT BUILT" although the slice is done." - nit, caller told the fixer to skip it.
- Applied #3 (`reviews/s575-check.md`): `--leftovers` keeps a worktree with uncommitted changes (`leftoverKeepReason` in `clean-stale.mjs`), test in `clean-stale.test.mjs`.
- Skipped #1 (`reviews/s575-check.md`): "An untracked-only worktree with no open PR no longer blocks other slices." - not a bug: a worktree with no open PR and no commits is not live work, which is exactly spec item 1.
- Skipped #2 (`reviews/s575-check.md`): "`HOUSEKEEPING_TAIL = '(?!.*(?:docs-index|feedback-loop|plan-cleanup))'` uses `.*` so it rejects a claim branch whose slug contains one of these words anywhere after `s<N>-`." - same as high #7: the substring rule is what spec item 5 asks for.
- Skipped #4 (`reviews/s575-check.md`): "The `NOT BUILT` note is a false negative when the slice session found the slice already merged and ended with exit 0." - nit, caller told the fixer to skip it.
- Skipped #5 (`reviews/s575-check.md`): "`fitSlug` is documented to cut at a `-` but `slug.slice(0, budget)` cuts mid-word, and a cut below the prefix returns the bare `s<N>`, dropping the given name." - nit, caller told the fixer to skip it.
- Skipped #6 (`reviews/s575-check.md`): "A deleted tracked file is dated by the mtime of the git index." - nit, caller told the fixer to skip it.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s575-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s575-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s575-suite.md` (run-suite --changed in `D:\ClaudeSkills-worktrees\s575`: all pass; `run-all-waves.test.mjs` 173/173; parallel_check unittest 80 OK)
