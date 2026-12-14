### Slice 640 — ClaudeSkills tooling leftovers split from Slice 635
**Product:** Shared

*In progress 2026-12-14: items 1 and 4 done, items 2, 3 and 5 have open sub-items (listed under each); ClaudeSkills half merged as ClaudeSkills PR #725 (c2665f0), the repo half merged as PR #2019 (097284e1b).*

Split out of Slice 635 (a 58-item bag, past the 15-item rule of Slice 94). All work is in D:\ClaudeSkills (branch, PR, merge, then `install.ps1`). The item text and Verify lines are in Slice 635 under the same numbers; the slice file of 635 wins on wording. No outside waits.

## Work items

- [x] 1. Slice 635 item 1 rest: the rule text and a `question-stop.mjs` check that a store-write question quotes a sentence that passed `store-publish-guard.mjs --check`.
- [ ] 2. Items 5, 6 (rest: skip a slice whose only open items wait on another slice), 15, 16, 18, 19, 20.
  - Built: 5, 6, 15, 16, 19 (the warning), 20.
  - Left, 18: the fetch retry is on ClaudeSkills `main`, but `D:/ClaudeSkills-worktrees/raw-fetch-retry` still exists with an uncommitted edit of `run-all-waves.ps1`; compare it with `main`, then remove it.
  - Left, 19: `install.ps1` did not run (denied), and `settings-hooks-check.mjs --drift` still reports `statusLine.command` drift in `~/.claude/settings.json` (run 2026-12-14; none in `~/.claude-b`).
- [ ] 3. Items 28, 29, 31, 34, 35, 40, 41, 42, 45, 46, 47, 48.
  - Built: 29, 31, 34, 40, 42, 45, 46, 47, 48.
  - Left, 28: no change. `reviews-fresh` (Slice 51) is still run by instruction only.
  - Left, 35: the removal of empty leftovers is built, and `s617`, `s626`, `s621`, `fl-0955` and `lc-final` are gone; the ClaudeSkills `s621-a` worktree is still there (clean, its PR #702 merged).
  - Left, 41: the `check-review-skips` default roots and the exact `run-checks` forms are built; no allow rule was added.
- [x] 4. Items 53, 57, 58 (re-enable `tests` and `tests-windows`; read `disabled_manually` on 2026-12-13), 59, 60, 62, 63, 64.
- [ ] 5. Items 66, 67, 70 (a `**Needs owner:**` line `next-slice.mjs` skips; not built, read 2026-12-13), 72-75, 77, 78, 80.
  - Built: 66, 67, 72, 73, 74, 75, 77, 78, 80, and the `next-slice.mjs` half of 70.
  - Left, 70: the line is not set on [629](629-dino-notify-ask-page.md) or on [618](618-dino-shelf-menu-button-and-first-unlock-tip.md) item 1.

Item 2 of 635 (count owner messages since the assistant's last store question) joins this slice once the owner answers.

**Touches:** ClaudeSkills `skills/feedback-loop/`, `skills/run-all-waves/`, `skills/run-wave/`, `skills/plan-cleanup-check/SKILL.md`, `agents/ship-branch.md`

*Changed while building:*

- Not all the work is in ClaudeSkills: items 64, 66, 73, 75 and 77 also changed this repo.
- Item 64: the repo script is `.github/scripts/asc-resubmit.mjs`, with the modes `resubmit` and `place` (the item said `place-creative`). The `ios-review-cadence` paragraph about it is in ClaudeSkills PR #725, and `.github/CLAUDE.md` has its line. The env parsing moved to `.github/scripts/store-env.mjs`.
- Item 58: the ClaudeSkills workflows `tests` and `tests-windows` were re-enabled 2026-12-14 (both show active).
- Item 62: no code change and no new review. `621-a-check2.md` is listed in PR #702's `## Review`, and the blobs it names for `wave-step.mjs` and its test are the ones at the PR head (05f4351) and the merge (e923943). Its two important findings were skipped on purpose in that PR.
- Item 74: the slow-test split was already on `main`; this slice changed the watcher test and two time-sensitive tests.
- Both config folders already read the merged ClaudeSkills files (agents and skills compared equal). `install.ps1` was denied by the auto-mode permission check and not retried; no settings file changed in this slice.

#### For CLAUDE.md

None beyond the `asc-resubmit.mjs` line already added to `.github/CLAUDE.md` on this branch.

#### Not yet verified

- No CI run of ClaudeSkills `tests` or `tests-windows` since they were re-enabled.
- The full ClaudeSkills suite was not rerun after the two test-only timing and date fixes (both files pass alone).
- The Linux-only tests were not run.
- Item 74's Verify (the suite runs under budget twice in a row) was not run.
- `asc-resubmit.mjs` has never been run against App Store Connect (no store write without the owner's ask), so item 64's "no 409/404 retry" is open until the next resubmit.
- `tools/desktop-vm/checks/dino-reorder.ps1` passed in the VM with two books only; the one-book case was not exercised.
- Item 5's Verify (plan cleanup rerun on the old Slice 550 text) has no recorded run.
- Item 46's Verify (a night where helper steps show on the board card) needs a night run.
- Item 80's Verify (the `report-step.md` chain runs as written) has no recorded run.

#### From review

Fix passes: `640-high.md` findings 1-3, `640-skills-high.md` findings 1-5 and `640-skills-medium.md` findings 1-3 are fixed. `640-medium.md` finding 1 (merge order) is closed: ClaudeSkills #725 merged first, and the installed guard reads both `--apply` modes of `asc-resubmit.mjs` as an App Store write (checked 2026-12-14). Fixed after review without an Outcome line: `640-high.md` 5 and `640-skills-high.md` 9 (the resubmit docs now exist), and `640-high.md` 7 (tests for a failed restore and for several old placements). Review files of the ClaudeSkills half are under `D:/ClaudeSkills-worktrees/reviews`, so `check-review-skips.mjs` needs that folder as a `--root` too.

review read: D:/ReadTheStupidText-worktrees/reviews/640-high.md findings 7/7 "A missing Apple key gives a crypto or 401 error"
review read: D:/ReadTheStupidText-worktrees/reviews/640-medium.md findings 4/4 "A failed DELETE gives an error with no locale and no old image id."
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-high.md findings 11/11 "A blank line ends a bullet"
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md findings 7/7 "Some GET-only chrome lines are still left out of the night"
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md findings 1/1 "The slow run of the RepickMinutes test shares the 30 s nap"

- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-high.md`): "but store-products only acts on the Dino app." - a small finding; this slice fixes important findings only, and the hint still prints for both apps.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/640-high.md`): "A missing Apple key gives a crypto or 401 error" - a small finding; this slice fixes important findings only, and `clientFromSecrets` is unchanged.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "Installed store-publish guards let this App Store submission run until ClaudeSkills s640 is installed." - no code change, it was a merge-order condition and it is met: ClaudeSkills PR #725 is merged and the installed guard's `scanCommand` returns "an App Store review submission, in asc-resubmit.mjs" for `resubmit --app dino --apply` (run 2026-12-14).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "A failed DELETE gives an error with no locale and no old image id." - a small finding, left open under the important-findings-only rule; a rerun is the way out.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "even when earlier localisations in the run were already replaced." - a small finding about message wording, left open under the important-findings-only rule.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "is deleted and never restored." - a small finding, left open under the important-findings-only rule; the case was not checked against Apple.
- Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "Item 28 has no change in this diff." - a small finding by the review's count; it means item 28 is not built, so work item 3 stays unticked.
- Skipped #7 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "is refused as reasonless and the merge waits for a reword." - a small finding, left open under the important-findings-only rule; a reword gets past it.
- Skipped #8 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "skips the store check; the general question rule still blocks it" - a small finding, left open under the important-findings-only rule.
- Skipped #10 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "A blank line ends a bullet" - a small finding, left open under the important-findings-only rule; check the note after shrinking a multi-paragraph bullet.
- Skipped #11 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "The new live-checks prompt line puts" - a small finding about prompt wording, left open under the important-findings-only rule.
- Skipped #4 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "only reads, but is now denied unless the owner asked to publish." - a small finding, left open under the important-findings-only rule; it errs on the side of denying.
- Skipped #5 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "Some GET-only chrome lines are still left out of the night" - a small finding, left open under the important-findings-only rule; such lines still run in an attended session.
- Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "one quote must name every store in the question" - a small finding, left open under the important-findings-only rule.
- Skipped #7 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "counts as no particular store" - a small finding, left open under the important-findings-only rule; the merged guard still reads `submit-app-store.yml` as no store (checked 2026-12-14), so this one weakens the store-name check.
- Skipped #1 (`D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md`): "The slow run of the RepickMinutes test shares the 30 s nap" - a small finding about test run time only, left open under the important-findings-only rule.

## Review

- D:/ReadTheStupidText-worktrees/reviews/640-high.md
- D:/ReadTheStupidText-worktrees/reviews/640-medium.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-high.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md

Checks (not a review): `D:/ReadTheStupidText-worktrees/reviews/640-suite.md`.
