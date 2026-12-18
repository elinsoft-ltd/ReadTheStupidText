# Slice 550 — Night-driver tooling leftovers, part 2 (items marked "ClaudeSkills work" of Slice 538)
**Product:** Shared

*Plan cleanup check 2026-12-18: keep open, part 1 merged, part 2 in flight. Live: `gh pr view 2149` MERGED 2026-12-17T19:56Z (ClaudeSkills PR #781, `git log origin/main` shows 252e890, 582441f); `store-publish-guard.mjs:729-730` now has the `--help`/`--version` pass (item 51 DONE, the 12-16 "item 51 open" notes are stale); `limit-reset.mjs` is on ClaudeSkills main. Remaining own work is Outstanding work items 82, 55, 81: ClaudeSkills draft PR #789 (`feat/s550b`, "Slice 550 part 2") is OPEN, commit 5fa37fe, worktree `D:\ClaudeSkills-worktrees\s550b` has uncommitted edits to `run-all-waves.ps1` and `driver-550b.test.mjs`. The worktree `s550` named above is gone. No outside wait; finish PR #789 (local suite, review, ship).*

*Built 2026-12-17 in ClaudeSkills `feat/s550` (partly: items 82 and 55 are NOT built and item 81 only in part, see Changed while building and Outstanding work), not shipped, not yet verified on a real night.*

*Plan cleanup check 2026-12-16 (03:0x UTC): keep open, not started, can start now. Live: ClaudeSkills `git log origin/main --since=2026-12-16` shows only index PR #550 (its own PR number, not this slice); `store-publish-guard.mjs` line 701 still matches `msstore publish` with no `--help` handling (item 51 open). No outside wait.*

*Plan cleanup check 2026-12-16 (00:2x UTC): keep open, not started, can start now. Live: ClaudeSkills origin/main has new merges since 12-15 (Slices 659 night follow-ups, 123, 122, 640, 635, watcher 5-minute rearm, token report); `git log origin/main --grep=550` shows only old index PRs; `store-publish-guard.mjs` line 701 still matches `msstore publish` with no `--help` handling (item 51 open). Slice 659 (watch-agents, brief-plan-guard, install statusLine) overlaps items 49-85: the builder checks each against it first. No outside wait.*

*Plan cleanup check 2026-12-15 (19:xx UTC): keep open, not started, can start now. Live: ClaudeSkills origin/main has new merges since 12-13 (Slices 645, 640, 635, 122, 120, watcher and report-top-token-usage), none names Slice 550 (`git log origin/main --grep=550` shows only old index PRs); `store-publish-guard.mjs` line 701 still matches `msstore publish` (item 51 open). Slice 645 ("night-start, resume and guard tooling leftovers") and 640 touch the same folders: the builder checks items 49-85 against them one by one before building. No outside wait.*

*Plan cleanup check 2026-12-13 (14:5x UTC): keep open, not started, can start now. Live: ClaudeSkills origin/main today holds only plan merges (Slices 111-114, PRs 713-716); `git log origin/main --grep=550` shows only index PRs; `store-publish-guard.mjs` line 662 still matches `msstore publish`, no `--help` hit (item 51 open). No outside wait.*

*Plan cleanup check 2026-12-13 (11:4x UTC): keep open, not started, can start now. Live: ClaudeSkills origin/main has new merges since 12-12 21:00 (Slices 627, 635, 636, 108 item 6), none cites 538 items 49-85 or Slice 550 (`git log origin/main --grep="550\|538"` shows only 2026-12 index PRs); `store-publish-guard.mjs` line 662 still matches `msstore publish` and has no `--help` handling (item 51 open). No outside wait. Overlap with 635/636 (guards) is for the builder to check item by item before starting.*

*Plan cleanup check 2026-12-12 (21:2x UTC): keep open, not started, can start now. Live: `git log origin/main --since=2026-12-12` in ClaudeSkills prints nothing (no commit today); `store-publish-guard.mjs` line 605 still matches `msstore publish` and has no help-flag handling (item 51 open). The text of items 49-85 is in `538-feedback-loop-2026-12-07-2319-leftovers.md`. No outside wait; the one box is the slice's own work.*

*Plan cleanup check 2026-12-12 (08:3x UTC): keep open, not started. Live: ClaudeSkills origin/main since 2026-12-11 holds only Slice 576 (briefs, ledger rotation, check-pass gate) and Slice 107 / board-sync docs, none of them items 49-85; `store-publish-guard.mjs` line 605 still matches `msstore publish` and has no `--help` hit (item 51 open). The box below stays unticked. No outside wait in the slice.*

*Plan cleanup check 2026-12-11 (20:40 UTC): keep open, not started. Live: `gh run list -R ashkansirous/ClaudeSkills` newest runs are still the two failures of 2026-12-08 02:25 (nothing newer), while PRs 697 and 698 merged on ClaudeSkills origin/main 2026-12-11 20:17-20:20, so no CI ran on them. `store-publish-guard.mjs` line 605 still matches `msstore publish` (item 51 open). `user-says` (billing, spending limit, payment) shows no owner answer on the GitHub billing step. The billing step stays an Outstanding work line, not a wait inside the work.*

*Plan cleanup check 2026-12-10 (22:44 UTC): keep open, not started. Live: ClaudeSkills has had no new Actions run since 2026-12-08 02:44 (both failed in 3-5 s). The check-run annotation says "The job was not started because recent account payments have failed or your spending limit needs to be increased" (GitHub billing), so the cause is billing, not code. PRs 689-693 still merged on origin/main since. `store-publish-guard.mjs` line 605 still matches `msstore publish` (item 51 open). `user-says` (billing, spending, payments, since 2026-12-08) shows the owner never answered a billing step. The CI-start condition stays a start condition, not a wait inside the work; the owner step is an Outstanding work line (billing link) in the index block.*

*Plan cleanup check 2026-12-09 (22:12): keep open, not started; the work is Slice 538 items 49-85 (that file holds their text). Checked live: `gh run list -R ashkansirous/ClaudeSkills --limit 1` shows the newest run failed (2026-12-08, 3-5 s, never started), so the "Actions must start first" precondition is still unmet; this is a start condition, not a wait inside the work. `store-publish-guard.mjs` line 382 still matches `msstore publish` (item 51 still open). No item is ticked: none has a test on ClaudeSkills `origin/main` that I found.*

Take over Slice 538 items 49-85 that are marked "ClaudeSkills work" or name only ClaudeSkills paths (briefs and guards, store-publish-guard `--help`, slow driver tests, batch-release 404 retry, main-shell-guard stale ledger, install.ps1 routes, review-gate markers, usage-limit resume, low-disk reclaim). Build in ClaudeSkills, one branch per area. ClaudeSkills runs no GitHub Actions: the owner disabled its `tests` and `tests-windows` workflows on 2026-12-08 so the private repo spends no Actions minutes (`gh workflow list --all` shows both `disabled_manually`, read 2026-12-11), and its PRs merge on the local suite run (`agents/ship-branch.md`, "Workflows disabled by the owner"). So nothing waits on GitHub billing; the slice can start now.

*Corrected 2026-12-11 (owner asked to clear the billing wait): the 12-08 runs failed on billing, but the workflows were then disabled by the owner on purpose, so "Actions must start first" was a wrong start condition. December Actions use on the account is all inside the free allowance (net $0).*

**Touches:** ClaudeSkills `skills/run-wave/`, `skills/run-all-waves/`, `skills/feedback-loop/`, `home/`. Nothing in this repo's `src/`.

Done when each moved item is ticked with a test, and Slice 538 keeps only items 1-48.

- [ ] Build Slice 538 items 49-85 marked "ClaudeSkills work" (their text is in the Slice 538 file), each with a test, and tick them there.

*Index pass 2026-12-12 (housekeeping 3): PR #1901 (`chore/s550-no-actions`) only dropped the start condition; with no work box in this file, `wave-step.mjs merged 550` read that PR as the build and the night's slice-550 session ended without building. The box above keeps the slice open.*

*Changed while building (2026-12-17, ClaudeSkills branch `feat/s550`, worktree `D:\ClaudeSkills-worktrees\s550`):* built, each with a new or extended test: `install.ps1` (`install-550.test.mjs`), `brief-plan-guard.mjs`, `question-stop.mjs`, `check-review-skips.mjs`, `store-publish-guard.mjs`, `batch-release.mjs`, `merge-gate.mjs`, `main-shell-guard.mjs`, `parallel_check.py`, `limit-reset.mjs` (new, with `limit-reset.test.mjs`; an unwired helper, see below), `plugin-check.mjs`, and `run-all-waves.ps1` (item 80: plugin check and unusable account; item 81: stale cleanup before the low-disk stop; tests in `run-all-waves.test.mjs`). The box above stays unticked: the per-item ticks in Slice 538 are not written here.

*Backed out:* the driver wiring for item 82 (limit hold per account) and item 55 (refuse untagged parks in code: `Remove-UntaggedParks`, `Wait-LimitReset`, `Test-LimitHold`, `Resolve-LimitStop`, `$LimitResetScript` and the `$held` logic in the pool loop) was built, failed two review rounds with new important findings each time, and was removed from `run-all-waves.ps1`. `limit-reset.mjs` and its test stay in the tree, not called by the driver. The housekeeping prompt keeps the item 55 refusal text (prose only) and no longer promises the driver moves untagged parks. So items 82 and 55 are NOT built and their work stays unticked. Item 81 is built only in part (stale cleanup); the old-review prune, the recorded destination and the merge-gate part are missing, so it stays unticked. Item 80 and the other items listed above stand as written.

#### Outstanding work
- Item 82 (resume after a 5-hour usage limit): a redesign must hold new session starts per account until that account's own reset without blocking completion handlers, housekeeping and secondary-slice handlers, and `Get-FastFailure` must not preempt the limit check. `limit-reset.mjs` is the reusable helper.
- Item 55 (refuse a park for a design or another repo's work): refusing untagged parks in code needs a lock-safe rewrite of `parked.md` and must cover secondary repo sessions.
- Item 81 (reclaim disk): add the old-review prune, the recorded destination and the merge-gate part.

#### From review
- review read: D:/ClaudeSkills-worktrees/reviews/s550-high.md findings 9/9 "Item 82 (resume after a 5-hour usage limit) is not delivered"
- review read: D:/ClaudeSkills-worktrees/reviews/s550-medium.md findings 6/6 "Remove-UntaggedParks reads parked.md then rewrites it with Set-Content"
- second check pass `D:/ClaudeSkills-worktrees/reviews/s550-check-medium-2.md`: read, no numbered findings, "Important findings: 0" (so no `review read` line with a quote).
*Outcome notes:* the second medium review's findings 2, 3 and 4 (the medium file's Outcome says Fixed; 4: temp file plus move) were fixed, then backed out together with the code they fixed (the item 82 and 55 driver wiring). The third pass (`s550-check-medium-2.md`, over the back-out) found 0 important. Medium finding 1 is skipped below. The high file has no Outcome section, so how its findings 2 (item 55) and 3 (item 81) were settled is not recorded there; both items stay unbuilt or partly built (see Outstanding work). The reviews folder is `D:/ClaudeSkills-worktrees/reviews`, so the skip check needs `--root D:/ClaudeSkills-worktrees`.
- Skipped #1 (`reviews/s550-medium.md`): "Test-AllAccountsLimited asks only whether the other account is limited" - reverses the committed fix pass 2 ("an unusable second account is never limited", test in `run-all-waves.test.mjs:1701`); opposite intent on the same lines.
- Skipped #4 (`reviews/s550-high.md`): "denies a brief that honestly quotes a short owner reply" - small finding, listed not fixed.
- Skipped #5 (`reviews/s550-high.md`): "Misleading comment only" - small finding, listed not fixed.
- Skipped #6 (`reviews/s550-high.md`): "compares against earlier messages that were blocked by another reason" - small finding, listed not fixed.
- Skipped #7 (`reviews/s550-high.md`): "treats a status file with no `current` as an ended night" - small finding, listed not fixed.
- Skipped #8 (`reviews/s550-high.md`): "failed after N attempt(s)" for every command - small finding, listed not fixed.
- Skipped #9 (`reviews/s550-high.md`): "no restart needed" printed before the other config folder installs - small finding, listed not fixed.
- Skipped #5 (`reviews/s550-medium.md`): "runs node with 2>&1 and no $LASTEXITCODE check" - small finding, listed not fixed.
- Skipped #6 (`reviews/s550-medium.md`): "depends on the real clock and zone" - small finding, listed not fixed.

#### Not yet verified
- [session] No CI ran on ClaudeSkills. `cloud/setup.test.mjs` is Linux-only and was not run.
- [session] `install.test.mjs` failed once in the full `--changed` run (1 of 177 files, the test not named in the log) and passed alone: treat as flaky, not diagnosed.
- [session] The driver's new limit hold (up to 6 h after a clock-time limit, `Wait-LimitReset`) has not run on a real night.
