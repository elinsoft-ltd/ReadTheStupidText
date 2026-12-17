# Slice 550 — Night-driver tooling leftovers, part 2 (items marked "ClaudeSkills work" of Slice 538)
**Product:** Shared

*In progress (claimed).*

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

- resume: the 2026-12-17 session died at stage `checks` (exit 1, no end file, empty log). The work is staged but uncommitted in the ClaudeSkills worktree `D:\ClaudeSkills-worktrees\s550` (branch `feat/s550`; changes in CLAUDE.md, agents/update-docs.md, install.ps1, brief-plan-guard, check-review-skips, question-stop, each with a new test). Next: run the ClaudeSkills local suite there, fix what is red, then review gate, commit, ship, and tick items in Slice 538.
