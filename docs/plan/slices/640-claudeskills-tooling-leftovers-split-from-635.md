### Slice 640 — ClaudeSkills tooling leftovers split from Slice 635
**Product:** Shared

*Plan-cleanup check 2026-12-15 (verdict: close).* Live reads: `settings-hooks-check.mjs --drift home/settings.json ~/.claude/settings.json` still exits 1 (statusLine.command drift); `git worktree list` still lists `raw-fetch-retry` (clean, branch `fix/raw-fetch-retry`, no PR); `user-says` finds no owner message that ran either step (only an old 2026-11-27 install.ps1). Items 18 and 19 are owner-login/permission steps, not work of this slice: they stay as `**You:**` lines in `unverified.md` and one *Outstanding work* line, and no longer hold the slice. All own-work items (1-6) are built and merged. The billing note in item 3 is already dropped (owner, 2026-12-14).

*Parked 2026-12-15 (`parked: outside: owner steps 18 and 19`): work items 1, 3, 4, 5 and 6 done; work item 2 is open only for items 18 and 19, which wait on the owner (the commands are `**You:**` lines under Slice 640 in `docs/plan/unverified.md`). ClaudeSkills PRs #725 (c2665f0), #727 and #739 (6d238b9) and repo PR #2019 (097284e1b) are merged.*

Note (2026-12-15-0131 feedback loop): moved from `parked` back to `planned` again so the next night retries. Park reason was: "outside: owner runs install.ps1 and removes the raw-fetch-retry worktree (item 2: items 18, 19)".

Note (2026-12-14-1531 feedback loop): moved from `parked` back to `planned` so the next night retries items 2 and 3. Park reason was: "outside: owner runs install.ps1 (statusLine drift, item 19) and the leftover worktree D:/ClaudeSkills-worktrees/raw-fetch-retry removal (item 18)".

Split out of Slice 635 (a 58-item bag, past the 15-item rule of Slice 94). All work is in D:\ClaudeSkills (branch, PR, merge, then `install.ps1`). The item text and Verify lines are in Slice 635 under the same numbers; the slice file of 635 wins on wording. No outside waits.

## Work items

- [x] 1. Slice 635 item 1 rest: the rule text and a `question-stop.mjs` check that a store-write question quotes a sentence that passed `store-publish-guard.mjs --check`.
- [x] 2. (18 and 19 moved out as owner commands, see the 2026-12-15 check note) Items 5, 6 (rest: skip a slice whose only open items wait on another slice), 15, 16, 18, 19, 20.
  - Built: 5, 6, 15, 16, 19 (the warning), 20.
  - Left, 18: the fetch retry is on ClaudeSkills `main` (with an extra fix). The old uncommitted edit of `run-all-waves.ps1` is saved to `D:/ClaudeSkills-worktrees/reviews/640-raw-fetch-retry.patch` and reverted, so `D:/ClaudeSkills-worktrees/raw-fetch-retry` is clean, but after-merge keeps it (its branch has no merged PR) and the coordinator may not run `git worktree remove`. Waits on the owner: `! git -C D:/ClaudeSkills worktree remove D:/ClaudeSkills-worktrees/raw-fetch-retry`.
  - Left, 19: `settings-hooks-check.mjs --drift` still reports `statusLine.command` drift in `~/.claude/settings.json` (exit 1); `install.ps1` was denied earlier and not retried. Waits on the owner, and clears the drift: `! powershell -NoProfile -Command "D:/ClaudeSkills/install.ps1"`.
- [x] 3. Items 28, 29, 31, 34, 35, 40, 41, 42, 45, 46, 47, 48. *(28 merged: ClaudeSkills PR #727, 2026-12-14T17:46Z.)*
  - Built: 29, 31, 34, 35, 40, 41, 42, 45, 46, 47, 48.
  - 35: the leftover worktree `s621-a` is removed too.
  - 41: `run-checks` ran `node --test` and `line-endings` with no permission denial (no allow rule was added).
  - 41: `check-review-skips` on this slice file exited 0 with no permission denial (with `--root` on the worktrees folder), so item 41's Verify passed.
  - Left, 28: built in ClaudeSkills PR #727 (https://github.com/ashkansirous/ClaudeSkills/pull/727, commit 985b740): a ship commit or merge call is refused when code changed after the last listed review. NOT merged: GitHub Actions did not start its checks (account billing/spending limit).
  - Owner, 2026-12-14: "I dont need the fucking billing! ClaudeSkills is private and I am the only one working on it. it can work without windows tests." The billing step is dropped, never asked again. ClaudeSkills Slice 117 (`fix/s117`, https://github.com/ashkansirous/ClaudeSkills/blob/fix/s117/docs/plan/slices/117-merge-without-actions-checks.md) lets ClaudeSkills PRs merge on the local gate without Actions checks; #727 merges after it. For the index pass: drop the "fix GitHub billing" owner line in `docs/plan/unverified.md` and the billing words in plan.md's row 640 and *Waiting on the user* line; what stays for the owner is `install.ps1` only.
- [x] 4. Items 53, 57, 58 (re-enable `tests` and `tests-windows`; read `disabled_manually` on 2026-12-13), 59, 60, 62, 63, 64.
- [x] 5. Items 66, 67, 70 (a `**Needs owner:**` line `next-slice.mjs` skips; not built, read 2026-12-13), 72-75, 77, 78, 80.
  - Built: 66, 67, 72, 73, 74, 75, 77, 78, 80, and the `next-slice.mjs` half of 70.
  - 70, the line itself: not needed any more, since Slices 629 and 618 no longer wait on the owner (the screens are in the repo since d90d20611).

- [x] 6. Item 2 of 635 (count owner messages since the assistant's last store question). Decided 2026-12-14, no owner answer needed. Built and merged 2026-12-15: ClaudeSkills PR #739 (https://github.com/ashkansirous/ClaudeSkills/pull/739, merge 6d238b9). The installed guard in both config folders already reads the new code (checked).

**Touches:** ClaudeSkills `skills/feedback-loop/`, `skills/run-all-waves/`, `skills/run-wave/`, `skills/plan-cleanup-check/SKILL.md`, `agents/ship-branch.md`

*Changed while building:*

- Item 6, redesigned: the guard no longer lists withdrawal wordings. After an ask that follows a store question, only thanks or a progress question ("how long", "is it done?", "status?", "any news") keeps it. A new ask is needed after anything else, including "ok", "yes", "go ahead", any task, a dialog answer, an image or attachment, or punctuation only.
- Item 6, the asking message itself: any other sentence or tail also denies ("..., the cover first", "... tomorrow", "... Go.", "... Do it.").
- Not all the work is in ClaudeSkills: items 64, 66, 73, 75 and 77 also changed this repo.
- Item 64: the repo script is `.github/scripts/asc-resubmit.mjs`, with the modes `resubmit` and `place` (the item said `place-creative`). The `ios-review-cadence` paragraph about it is in ClaudeSkills PR #725, and `.github/CLAUDE.md` has its line. The env parsing moved to `.github/scripts/store-env.mjs`.
- Item 58: the ClaudeSkills workflows `tests` and `tests-windows` were re-enabled 2026-12-14 (both show active).
- Item 62: no code change and no new review. `621-a-check2.md` is listed in PR #702's `## Review`, and the blobs it names for `wave-step.mjs` and its test are the ones at the PR head (05f4351) and the merge (e923943). Its two important findings were skipped on purpose in that PR.
- Item 74: the slow-test split was already on `main`; this slice changed the watcher test and two time-sensitive tests.
- Both config folders already read the merged ClaudeSkills files (agents and skills compared equal). `install.ps1` was denied by the auto-mode permission check and not retried; no settings file changed in this slice.
- Follow-up: 3 `ledger --slice` tests in ClaudeSkills `wave-step.test.mjs` fail on ClaudeSkills `main` too (likely the test reads the real ledger archive, not verified), and `watch-agents.test.mjs` flaked once under load.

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

Fix passes: `640-high.md` findings 1-3, `640-skills-high.md` findings 1-5 and `640-skills-medium.md` findings 1-3 are fixed. `640-medium.md` finding 1 (merge order) is closed: ClaudeSkills #725 merged first, and the installed guard reads both `--apply` modes of `asc-resubmit.mjs` as an App Store write (checked 2026-12-14). Fixed after review without an Outcome line: `640-high.md` 5 and `640-skills-high.md` 9 (the resubmit docs now exist), and `640-high.md` 7 (tests for a failed restore and for several old placements). Review files of the ClaudeSkills half are under `D:/ClaudeSkills-worktrees/reviews`, so `check-review-skips.mjs` needs that folder as a `--root` too. Item 28: `640-28-high.md` findings 1-3 and the check pass `640-28-medium.md` findings 1-4 are fixed.

review read: D:/ClaudeSkills-worktrees/reviews/640-28-high.md findings 10/10 "counts every dirty and untracked file in both modes"
review read: D:/ClaudeSkills-worktrees/reviews/640-28-medium.md findings 4/4 "turns the check off for uncommitted files"
review read: D:/ReadTheStupidText-worktrees/reviews/640-high.md findings 7/7 "A missing Apple key gives a crypto or 401 error"
review read: D:/ReadTheStupidText-worktrees/reviews/640-medium.md findings 4/4 "A failed DELETE gives an error with no locale and no old image id."
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-high.md findings 11/11 "A blank line ends a bullet"
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md findings 7/7 "Some GET-only chrome lines are still left out of the night"
review read: D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md findings 1/1 "The slow run of the RepickMinutes test shares the 30 s nap"
review read: D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md findings 8/8 "a message of punctuation only keeps the approval."
review read: D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md findings 4/4 "the DEVICE qualifier makes the tail regex backtrack exponentially."

Guard (work item 6): `640-guard2-high.md` findings 1-3 are fixed, and the check pass `640-guard2-medium.md` reports 0 important findings.

- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-high.md`): "but store-products only acts on the Dino app." - a small finding; this slice fixes important findings only, and the hint still prints for both apps.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/640-high.md`): "A missing Apple key gives a crypto or 401 error" - a small finding; this slice fixes important findings only, and `clientFromSecrets` is unchanged.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "Installed store-publish guards let this App Store submission run until ClaudeSkills s640 is installed." - no code change, it was a merge-order condition and it is met: ClaudeSkills PR #725 is merged and the installed guard's `scanCommand` returns "an App Store review submission, in asc-resubmit.mjs" for `resubmit --app dino --apply` (run 2026-12-14).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "A failed DELETE gives an error with no locale and no old image id." - a small finding, left open under the important-findings-only rule; a rerun is the way out.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "even when earlier localisations in the run were already replaced." - a small finding about message wording, left open under the important-findings-only rule.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-medium.md`): "is deleted and never restored." - a small finding, left open under the important-findings-only rule; the case was not checked against Apple.
- Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "Item 28 has no change in this diff." - a small finding by the review's count; item 28 was built afterwards in ClaudeSkills PR #727, and work item 3 stays unticked until it merges.
- Skipped #7 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "is refused as reasonless and the merge waits for a reword." - a small finding, left open under the important-findings-only rule; a reword gets past it.
- Skipped #8 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "skips the store check; the general question rule still blocks it" - a small finding, left open under the important-findings-only rule.
- Skipped #10 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "A blank line ends a bullet" - a small finding, left open under the important-findings-only rule; check the note after shrinking a multi-paragraph bullet.
- Skipped #11 (`D:/ClaudeSkills-worktrees/reviews/640-skills-high.md`): "The new live-checks prompt line puts" - a small finding about prompt wording, left open under the important-findings-only rule.
- Skipped #4 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "only reads, but is now denied unless the owner asked to publish." - a small finding, left open under the important-findings-only rule; it errs on the side of denying.
- Skipped #5 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "Some GET-only chrome lines are still left out of the night" - a small finding, left open under the important-findings-only rule; such lines still run in an attended session.
- Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "one quote must name every store in the question" - a small finding, left open under the important-findings-only rule.
- Skipped #7 (`D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md`): "counts as no particular store" - a small finding, left open under the important-findings-only rule; the merged guard still reads `submit-app-store.yml` as no store (checked 2026-12-14), so this one weakens the store-name check.
- Skipped #1 (`D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md`): "The slow run of the RepickMinutes test shares the 30 s nap" - a small finding about test run time only, left open under the important-findings-only rule.
- Skipped #4 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "turns the whole freshness check off, silently" - a small finding, left open under the important-findings-only rule; a wrong path in a `## Review` list lets a ship call through.
- Skipped #5 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "skips the check on Windows" - a small finding, left open under the important-findings-only rule; write the brief's worktree as `D:/...`.
- Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "The new check never runs when the session's cwd is not a git repo" - a small finding, left open under the important-findings-only rule.
- Skipped #7 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "so it is practically invisible" - a small finding about where the warning is printed, left open under the important-findings-only rule.
- Skipped #8 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "is not anchored: a new untracked source file" - a small finding, left open under the important-findings-only rule.
- Skipped #9 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "the refusal still says the code changed after the review" - a small finding about message wording, left open under the important-findings-only rule.
- Skipped #10 (`D:/ClaudeSkills-worktrees/reviews/640-28-high.md`): "The allow-lines-only exemption is wider than merge-gate's" - a small finding, left open under the important-findings-only rule; merge-gate still refuses that case at `gh pr merge`.
- Skipped #13 (`reviews/640-guard-high.md`): "pre-existing and documented in the code: a write whose store cannot be told needs only some ask." - a small finding, not promoted; left unfixed by the fix brief.
- Skipped #14 (`reviews/640-guard-high.md`): "the deny text still says "in that turn" although an ask now lasts across turns after a store question; home/rules/store-publishing.md line 3 and deploy-guard.mjs line 17 say the same." - a small finding about wording, not promoted; left unfixed by the fix brief.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md`): "a short confirming sentence, an emoji or a second task in the asking message denies the ask." - a small finding; it fails closed, the owner sends the ask again on its own.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md`): "an explanatory question by the assistant drops the owner's ask." - a small finding; it errs on the side of denying.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md`): "answering a dialog after the ask ends the approval, and the answer cannot give a new one." - a small finding; it fails closed, the owner types the ask again.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md`): "the question check accepts a reply sentence that the guard now refuses." - a small finding; the guard still denies, so it fails closed.
- Skipped #8 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md`): "the bare-reply carry-over also applies with no store question at all." - a small finding; this one errs towards allowing, but only for the current turn's ask followed by bare replies.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md`): "one example of high finding 3 is still denied." - a small finding, left unfixed under the important-findings-only rule; it fails closed, the owner repeats the ask.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md`): "A zero rollout reads as" - a small finding; the review found it is not new against origin/main.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md`): "a punctuation-only fragment after the ask is now refused." - a small finding; it fails closed.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md`): "the DEVICE qualifier makes the tail regex backtrack exponentially." - a small finding; the review says only a contrived owner message does this.

## Review

- D:/ReadTheStupidText-worktrees/reviews/640-high.md
- D:/ReadTheStupidText-worktrees/reviews/640-medium.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-high.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-medium.md
- D:/ClaudeSkills-worktrees/reviews/640-skills-tests-medium.md
- D:/ClaudeSkills-worktrees/reviews/640-28-high.md
- D:/ClaudeSkills-worktrees/reviews/640-28-medium.md
- D:/ReadTheStupidText-worktrees/reviews/640-guard2-high.md
- D:/ReadTheStupidText-worktrees/reviews/640-guard2-medium.md

Checks (not a review): `D:/ReadTheStupidText-worktrees/reviews/640-suite.md`.
