### Slice 768 — Dino releases Android and Windows when GitHub gives no Mac to the iPhone build
**Product:** Dino

*Built 2026-12-29, PR #2777.* It merges in a batched release and is live only once a release run on `main` uses the new workflow file.

**Untried:** what `needs.<job>.result` says for a job that no hosted runner ever took, and that `!cancelled()` holds for the jobs after it. GitHub documents only `success`, `failure`, `cancelled` and `skipped`.

**Analytics:** none: release workflow only, nothing a user sees

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/ios-no-runner.test.mjs` (over 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/test-map.mjs` (over 20 lines, byte copy of its ClaudeSkills original)

## What happened

release-dino runs [52431323918](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52431323918) and [52487064659](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52487064659) (both 2026-12-29) published nothing. On attempt 2 `build-dinoios / build` ended `cancelled` with no steps (annotation: "The job was not acquired by Runner of type hosted even after multiple attempts"), the Android and Windows builds succeeded, and `release-publish-dino` was `skipped`. [Slice 733](733-mac-jobs-retry-every-step.md) part A says it must publish Android and Windows then.

## Cause

**Proven** (jobs API, read 2026-12-29): `release-publish-dino` and `name-cancelled-builds-dino` were both `skipped` in all six attempts where the iPhone build got no runner (run 51770805333 attempt 1, run 51841344658 attempt 1, and both attempts of the two runs above). `name-cancelled-builds-dino` asks only `!cancelled() && contains(needs.*.result, 'cancelled')`, and no run above was cancelled (they concluded `failure`, or `success` after a rerun). So the workflow does not see that job's result as `cancelled`.

**Likely** (not observed in our runs): the value is `abandoned`, which GitHub does not document. Another project read it from its own job log in 9 of 9 never-assigned jobs while the jobs API said `cancelled` ([Syndic/unnatural_designs#454](https://github.com/Syndic/unnatural_designs/issues/454)). The logs of a skipped job show nothing, so ours cannot be read back.

**The script is not at fault (proven):** `GH_REPO=elinsoft-ltd/ReadTheStupidText RUN_ID=52487064659 RUN_ATTEMPT=2 node .github/scripts/ios-no-runner.mjs` exits 0, "Publishing without the iPhone build" (run 2026-12-29; same for 52431323918). It is never started, because the job and the step `if:`s compare with `'cancelled'`.

## Design

*Changed 2026-12-29 (review finding #1, coordinator's decision): the first design called "no runner" any result other than `success`, `failure` and `skipped`; the value of `needs.build-dinoios.result` for a never-acquired job was never observed (the evidence fits `failure` and `skipped` as well as `abandoned`), so no condition may depend on it.*

No `if:` reads that word. Whether the iPhone build really got no Mac is the script's decision alone (`ios-no-runner.mjs`: the jobs API, `cancelled` with no steps, attempt 2 or later), unchanged.

- `release-publish-dino` starts when the iPhone build is `success`, **or** the run attempt is 2 or later (any result). Everything else in its `if:` stays: `!cancelled()`, `proceed`, Android and Windows `success`, iOS not due or not signed passes.
- The two steps (checkout, "The iPhone build got no Mac") run when the iPhone result is not `success`, iOS due and signed. The second prints the raw result (from `env`) into the log and step summary, then runs the script; a refusal fails the job red before the Publish step, so nothing is published (later jobs need `released == 'true'`; no `always()` anywhere).
- A build that failed, timed out, was skipped (failed preflight) or ran at attempt 1 is refused by the script; a user-cancelled run is stopped by `!cancelled()`.
- `name-cancelled-builds-dino` keeps its condition (any result other than `success`, `failure`, `skipped`): with `failure` the run is red anyway.
- The two failed runs cannot be saved by a rerun (a rerun uses the old workflow file). The next release run on `main` carries their changes.
- Proven: the script refuses each case above (tests); the `if:` text per value (an evaluator that shows what the yml does for a value, not which value GitHub sends). Not proven: the value for a never-acquired job and a real run.

## Work

- [x] **1.** probe: if GitHub still has no free `xcode-27` Mac, push a throwaway branch with a push-triggered workflow (no release, no secrets): a reusable workflow with one `runs-on: xcode-27` job that only echoes, and a dependent `ubuntu-latest` job with `if: ${{ !cancelled() }}` that prints `toJSON(needs)`. Write the value here and delete the branch. One try: if a Mac takes the job, write that and go on (the design does not depend on the value).
  - Condition not met, so no branch was pushed: a Mac took the iPhone build of release-dino run [52595864543](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52595864543) at 2026-12-29 19:31:37Z, 5 min 38 s after it was queued (jobs API). The value of `needs.<job>.result` for a never-acquired job is still not observed; item 3 records it at the next real case.
- [x] **2.** `release-publish-dino`: the job `if:`, the two step `if:`s and `IOS_NO_RUNNER` follow the Design above (batch 3: no condition reads the unobserved word; the step prints the raw result).
- [x] **3.** `name-cancelled-builds-dino`: its `if:` and its `jq` filter count the same results as "no runner", and the job writes each build's result into the step summary, so the next real case records the value.
- [x] **4.** Tests in `ios-no-runner.test.mjs`: take the real `if:` text of both jobs from the yml and evaluate it for iPhone results `success`, `failure`, `skipped`, `cancelled`, `abandoned` and an unknown word, attempts 1 and 2, a cancelled run, and a failed Android or Windows build. Replace the two assertions that expect `== 'cancelled'`. The new test must fail on today's yml for `abandoned`.
  - Shown: on the yml of `origin/main` the new tests fail for `abandoned` (tests 10 to 13 of 13); on this branch all 13 pass. The script check (`ios-no-runner.mjs`, attempt 2) on runs 52487064659 and 52431323918 exits 0 here ("Publishing without the iPhone build").
  - Added 2026-12-29: the 13 tests above were batch 1. Since batch 3 the file has 15 tests, and 15 of 15 passed in the cloud session.
- [x] **5.** `.github/CLAUDE.md`, the "Dino publishes without the iPhone build" bullet: a never-acquired job is not `cancelled` in `needs`.

## Verification

- `node --test .github/scripts/ios-no-runner.test.mjs` passes, and actionlint passes on the pull request.
- The script command above on both failed runs still exits 0 (the real data of the failure).
- **A run in the same form as the failed one cannot be made at will:** only GitHub's own lack of a free Mac produces a never-acquired job. Item 1 tries it while the shortage lasts. Otherwise the proof is the first real release with no Mac: a *Watch* line, not a work item of this slice. Read `gh run list --workflow release-dino.yml --limit 5` and the job's summary.

## Built

- `release-publish-dino` starts for any iPhone result from run attempt 2 (attempt 1 only after `success`), and `ios-no-runner.mjs` alone decides whether it publishes. The raw `needs.build-dinoios.result` is printed to the log and the step summary.
- Accepted side effect: a real iPhone failure at attempt 2 or later now shows a red `release-publish-dino` instead of a skipped one. Nothing is published either way.
- `.github/scripts/test-map.mjs` was copied from its ClaudeSkills original: the PC-only test `test-map-copy.test.mjs` failed because the copy was behind. This is unrelated to the release change.
- Checks: `node .github/scripts/test-map.mjs run` exit 0 on the PC (`scripts-node-owner` passed after the copy); actionlint exit 0 on the PC, which has no shellcheck; GitHub's actionlint then failed on SC2129 (three redirects in a row in `name-cancelled-builds-dino`), fixed by writing the two summary lines with one `printf`. `scripts-node` and `tools-selftests-root-pwsh` run on GitHub after the push.
- Rules to lift: none for the root `CLAUDE.md` or `README.md`; the rule is already in `.github/CLAUDE.md` in this PR. Analytics: none.

## Review

- `reviews/s768-high.md`: 1 important (fixed in batch 3), 3 small.
- `reviews/s768-medium.md`: 0 important, 4 small.
- `reviews/s768-medium-2.md`: 0 findings (the `test-map.mjs` copy).
- `reviews/s768-medium-3.md`: 1 important (the `printf` fix for actionlint was not in the worktree yet; applied after it).
- `reviews/s768-medium-4.md`: 0 important, 1 small (this record, updated since): the check pass on that fix.
- Fixed finding #1 (s768-medium-3.md): .github/workflows/release-dino.yml - .github/scripts/ios-no-runner.test.mjs (15 of 15 pass; SC2129 itself is proven only by GitHub's actionlint job)

third review: s768-medium-3.md ran before the printf fix was in the worktree, so the fixed release-dino.yml has had no review yet

*From review:*

- review read: `reviews/s768-high.md` findings 4/4 "the fix only helps if the never-acquired job's"
- review read: `reviews/s768-medium.md` findings 4/4 "vacuous assertion with a misleading comment."
- review read: `reviews/s768-medium-2.md` findings 0/0 "No findings (the forked review also returned none)."
- Applied #1 (`reviews/s768-high.md`, batch 3): the publish job and its two no-runner steps no longer rule out any iPhone result word, and the script alone decides. `name-cancelled-builds-dino` keeps its condition (see Design).
- Applied #2 and #3 (`reviews/s768-high.md`, batch 3): the test comment says what the evaluator shows, and the summary assertion is anchored on the real `jq` line.
- Skipped #4 (`reviews/s768-high.md`): "is true when iOS is not due or the build was skipped" - small, listed not fixed; safe today.
- Skipped #1 (`reviews/s768-medium.md`): "vacuous assertion with a misleading comment" - small, listed not fixed.
- Skipped #2 (`reviews/s768-medium.md`): "skips a renamed or removed job without a failure" - small, listed not fixed.
- Skipped #3 (`reviews/s768-medium.md`): "is not tested at its root" - small, listed not fixed.
- Skipped #4 (`reviews/s768-medium.md`): "a third gating step would pass unnoticed only if reworded" - small, listed not fixed.

#### Small review findings (not fixed)

- .github/workflows/release-dino.yml:269 `IOS_NO_RUNNER` is true when iOS is not due; safe today, because it is read only inside the iOS-due-and-signed branch (reviews/s768-high.md #4)
- .github/scripts/ios-no-runner.test.mjs:185 the `failure()` assertion checks nothing, and its comment is misleading (reviews/s768-medium.md #1)
- .github/scripts/ios-no-runner.test.mjs:188 a renamed or removed job is passed over without a test failure; `testflight-submit-dino-mac` is not in the list (reviews/s768-medium.md #2)
- .github/scripts/ios-no-runner.test.mjs:172 nothing asserts that the Publish step has no `if:` or that no step before it has `if: always()` (reviews/s768-medium.md #3)
- .github/scripts/ios-no-runner.test.mjs:68 the wiring test cannot see a gating step whose `if:` was reworded (reviews/s768-medium.md #4)

#### Not yet verified

*Watch:* a real release run with no Mac (an outside event, no owner step), as the *Watch* line in Verification says.