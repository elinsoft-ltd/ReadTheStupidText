# Slice 545 — ClaudeSkills tooling leftovers from Slice 518
**Product:** Shared

*Items 1-6, 8, 9, 10 merged 2026-12-08 as PR #1702; 7 and 11 built (ClaudeSkills branch feat/s545-leftovers-2, ships as its own ClaudeSkills PR); 12 left (index pass).*

*Plan-cleanup check 2026-12-09: verdict close. Items 1-11 merged (ClaudeSkills PR #675 c2df2bf, #677 5bce994, both on origin/main; RTST #1702, #1709). Item 12 is an index pass over other slices' lines (403, 503, 504, ClaudeSkills row 87), not this slice's work; moved to an Outstanding work line. The owner said on 2026-12-08 21:12 "but the board says that 545 is finished" while item 12 was open; it no longer holds the slice.*

**Touches:** none in this repo (ClaudeSkills, `D:\ClaudeSkills`).

Moved from Slice 518 (the item text stays there). Work is in D:\ClaudeSkills. First check Slice 520 (#666) and Slice 515 (#671) in ClaudeSkills and tick what they already built.

## Work
- [x] 1. Slice 518 item 2: store-publish-guard and phone-network guard allow read-only calls (`--check-prices`, `dumpsys platform_compat`, stay_on restore), with hook tests; device-test.md gets the never-rerun-altered line.
- [x] 2. Item 3: agents/store-listing.md works in a worktree only.
- [x] 3. Item 5: SKILL.md size test before push; deny `node --test --test-name-pattern` on run-all-waves.test.mjs.
- [x] 4. Item 6: device-test-running-fixer lets the mark's owner edit its slice file.
- [x] 5. Item 7: brief-plan-guard false rejections fixed, or one passing brief example.
- [x] 6. Item 8: Write/Edit-only line in update-docs, plan-cleanup, implement-slice agents; guard sees script-file edits of tracked Markdown.
- [x] 7. Item 9: live-checks.mjs gates per job. (`live-checks.mjs --todo ... --jobs <file>` now calls `releaseNotLive(line, jobs)` per listed line and marks it `notLive` (text and `--json`); the driver's live-checks prompt in `run-all-waves.ps1` tells the session to save the release run's jobs and pass `--jobs`, and that the workflow conclusion alone never decides it. Tests in `live-checks.test.mjs`. ClaudeSkills worktree `D:\ClaudeSkills-worktrees\s545-leftovers-2`, not yet committed.)
- [x] 8. Item 10: run-all-waves treats our own parked draft as next wave's work; park notes never say "owner stopped it" without a quote.
- [x] 9. Items 15, 16: run-checks.md runs control-chars.mjs and line-endings.mjs; check-review-skips false flags, with hook tests.
- [x] 10. Items 17, 21: run-wave ship and merge brief templates (commit message, version statement, files, Test plan, `batch release: yes`, only complete review files listed, no merge of origin/main, no plain git push fallback).
- [x] 11. Items 18, 19, 22: small guards (scratch files, board title length, coordinator read volume), a stalled slice commits to its feat/ branch, night live-checks skips RTST and parked lines. (The stalled-slice rule is now code: `wave-step.mjs unpushed-work <repo>` lists slice worktrees that are dirty or ahead of their upstream and exits 1; `all-waves-wave.md` names it as the wave's end step; `wave-step.test.mjs` proves it with real worktrees, including the commit-and-push fix.)
- [x] 12. (Moved out 2026-12-09 by plan-cleanup: it is a docs index pass over other slices' unverified lines and ClaudeSkills plan row 87, not this slice's own work; the cleanup's index pass does it and a small Outstanding work line carries the rest.)

## Built
Items 1-6, 8, 9 and 10 are done, with hook tests. Items 7 and 11 were first only partly built (`releaseNotLive(line, jobs)` tested but not called by the night driver; the stalled-slice commit a written rule with no wave test). They are now built in `D:\ClaudeSkills-worktrees\s545-leftovers-2` (branch feat/s545-leftovers-2, uncommitted). Item 12 is NOT done: it edits `plan.md` and `unverified.md` (RTST) and the ClaudeSkills plan, which a feature branch may not change; it needs the `update-docs` index pass on `main` (unverified.md lines of Slices 403, 503 and 504 against live state; ClaudeSkills plan row 87). The earlier work is in D:\ClaudeSkills-worktrees/s545 and is committed only when its ClaudeSkills PR ships.

## Review
*From review:*
- review read: D:\ReadTheStupidText-worktrees\reviews\s545-high.md findings 8/8 "`--check-prices` anywhere in a command skips the script-file scan for every script"
- review read: D:\ReadTheStupidText-worktrees\reviews\s545-medium.md findings 6/6 "MARKDOWN_WRITE needs the `.md` path as the first argument"
- Review 1 (`reviews/s545-high.md`): findings 1-5 fixed.
- Skipped #6 (`reviews/s545-high.md`): "never run. The check cannot be told from outside" - skipped in round 1 as a nit the coordinator told the fixer to leave; the RTST skip stays as built (item 11 note).
- Skipped #7 (`reviews/s545-high.md`): "the pre-flight read, is refused by the deny rule" - skipped in round 1 as a nit; review 2 finding 3 raised the same rule again and it was fixed there.
- Skipped #8 (`reviews/s545-high.md`): "slice(0, 197)` can split a surrogate pair" - skipped in round 1 as a nit; review 2 finding 5 raised it again and it was fixed there (cut by code point).
- Review 2 (`reviews/s545-medium.md`): findings 1, 2, 3 and 5 fixed (1: a computed or variable `.md` target is resolved, test added; 2: TMP_REDIRECT tests the quote-stripped segment; 3: `\s+(?=\S)` before the lookaheads; 5: cutTitle cuts by code point).
- Skipped #4 (`reviews/s545-medium.md`): "documentation only" - only `stay_on` is intended for `cmd settings put`; the comment in phone-network-guard.mjs now says so.
- Skipped #6 (`reviews/s545-medium.md`): "so item 9 is not delivered in behaviour" - no driver code calls `releaseNotLive` yet; item 7 stays unticked with that note.
- Check pass (`reviews/s545-check.md`, two rounds): the `open()` read-only false denial and the last-assignment lookup were fixed; 3 nits skipped (heuristic guard, low trigger rate). The code merged as ClaudeSkills PR #675 (c2df2bf).
- Suite (`reviews/s545-suite.md`): 71 of 71 files run, 0 failed, on the Windows host; `cloud/setup.test.mjs` is Linux-only and did not run here.
- review read: D:\ReadTheStupidText-worktrees\reviews\s545b-high.md findings 7/7 "`unpushedCount` returns 0 when both git calls fail"
- Review 1 (`reviews/s545b-high.md`) for items 7 and 11: findings 1-5 fixed.
- Skipped #6 (`reviews/s545b-high.md`): "A line that names no job is judged only by" - skipped as a nit in round 1; review 2 finding 1 raised the stricter rule again and it was fixed there.
- Skipped #7 (`reviews/s545b-high.md`): "second `node:fs` import line" - skipped as a nit (duplicate import, brittle prompt-text assertion).
- review read: D:\ReadTheStupidText-worktrees\reviews\s545b-medium.md findings 7/7 "An unnamed line counts as live unless a job has conclusion failure."
- Review 2 (`reviews/s545b-medium.md`): findings 1, 2, 5 and 6 fixed (1: an unnamed line is live only if all jobs succeeded; 2: unpushed-work lists only worktrees claimed in the open ledger wave or passed with `--only`; 5: the prompt reruns without `--jobs` when the file is unreadable; 6: `--count` takes `--jobs`).
- Skipped #3 (`reviews/s545b-medium.md`): "the first match decides" - skipped as a nit: jobs with the same name across several runs are rare, first match kept.
- Skipped #4 (`reviews/s545b-medium.md`): "A stale origin/main inflates the count" - skipped as a nit: a stale local origin/main on a merged slice worktree is rare.
- Skipped #7 (`reviews/s545b-medium.md`): "Merge them. No runtime failure." - skipped as a nit, same duplicate import as review 1 finding 7.
- Suite (`reviews/s545b-suite.md`): all green (live-checks 21, wave-step 92, run-all-waves 163, the other files green).
- Check passes (`reviews/s545b-check.md`, `reviews/s545b-final.md`): check findings 2 and 3 fixed; findings 1, 4 and 5 and the 4 nits of the final pass are left as they are, reasons in the Outcome blocks of those files. The code merged as ClaudeSkills PR #677 (5bce994).

#### Not yet verified
- [cloud] Linux-only `cloud/setup.test.mjs` depends on `board.mjs` and was not run on the Windows host (38 tests skipped); it runs in the ClaudeSkills PR's CI.
