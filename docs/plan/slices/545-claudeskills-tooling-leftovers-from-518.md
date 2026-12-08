# Slice 545 — ClaudeSkills tooling leftovers from Slice 518
**Product:** Shared

*Built 2026-12-08 in D:\ClaudeSkills-worktrees/s545 (uncommitted until shipped): items 1-6, 8, 9, 10 done; 7 and 11 partly built; 12 left. Not merged.*

**Touches:** none in this repo (ClaudeSkills, `D:\ClaudeSkills`).

Moved from Slice 518 (the item text stays there). Work is in D:\ClaudeSkills. First check Slice 520 (#666) and Slice 515 (#671) in ClaudeSkills and tick what they already built.

## Work
- [x] 1. Slice 518 item 2: store-publish-guard and phone-network guard allow read-only calls (`--check-prices`, `dumpsys platform_compat`, stay_on restore), with hook tests; device-test.md gets the never-rerun-altered line.
- [x] 2. Item 3: agents/store-listing.md works in a worktree only.
- [x] 3. Item 5: SKILL.md size test before push; deny `node --test --test-name-pattern` on run-all-waves.test.mjs.
- [x] 4. Item 6: device-test-running-fixer lets the mark's owner edit its slice file.
- [x] 5. Item 7: brief-plan-guard false rejections fixed, or one passing brief example.
- [x] 6. Item 8: Write/Edit-only line in update-docs, plan-cleanup, implement-slice agents; guard sees script-file edits of tracked Markdown.
- [ ] 7. Item 9: live-checks.mjs gates per job. (Partly: `releaseNotLive(line, jobs)` is built and tested, but nothing in the night driver calls it yet; the session that marks lines still reads the workflow's conclusion.)
- [x] 8. Item 10: run-all-waves treats our own parked draft as next wave's work; park notes never say "owner stopped it" without a quote.
- [x] 9. Items 15, 16: run-checks.md runs control-chars.mjs and line-endings.mjs; check-review-skips false flags, with hook tests.
- [x] 10. Items 17, 21: run-wave ship and merge brief templates (commit message, version statement, files, Test plan, `batch release: yes`, only complete review files listed, no merge of origin/main, no plain git push fallback).
- [ ] 11. Items 18, 19, 22: small guards (scratch files, board title length, coordinator read volume), a stalled slice commits to its feat/ branch, night live-checks skips RTST and parked lines. (Partly: scratch guard, board title cut, RTST skip and the read-volume, stalled-slice and mode-change rules are built; the stalled-slice commit is a written rule with no wave test.)
- [ ] 12. Item 26: one update-docs index pass on both repos (unverified.md lines of 403, 503, 504; ClaudeSkills plan row 87).

## Built
Items 1-6, 8, 9 and 10 are done, with hook tests. Items 7 and 11 are partly built, as their notes say: `releaseNotLive(line, jobs)` exists and is tested but no night-driver code calls it; the stalled-slice commit is a written rule with no wave test. Item 12 is not started. The work is in D:\ClaudeSkills-worktrees/s545 and is committed only when its ClaudeSkills PR ships.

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

#### Not yet verified
- [cloud] Linux-only `cloud/setup.test.mjs` depends on `board.mjs` and was not run on the Windows host (38 tests skipped); it runs in the ClaudeSkills PR's CI.
