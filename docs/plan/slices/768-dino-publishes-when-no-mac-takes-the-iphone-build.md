### Slice 768 — Dino releases Android and Windows when GitHub gives no Mac to the iPhone build
**Product:** Dino

*In progress (claimed).* High priority: while GitHub has no free Mac, no Dino app release goes out at all.

**Untried:** what `needs.<job>.result` says for a job that no hosted runner ever took, and that `!cancelled()` holds for the jobs after it. GitHub documents only `success`, `failure`, `cancelled` and `skipped`.

**Analytics:** none: release workflow only, nothing a user sees

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/ios-no-runner.test.mjs` (over 20 lines), `.github/CLAUDE.md` (under 20 lines)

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
- [x] **5.** `.github/CLAUDE.md`, the "Dino publishes without the iPhone build" bullet: a never-acquired job is not `cancelled` in `needs`.

## Verification

- `node --test .github/scripts/ios-no-runner.test.mjs` passes, and actionlint passes on the pull request.
- The script command above on both failed runs still exits 0 (the real data of the failure).
- **A run in the same form as the failed one cannot be made at will:** only GitHub's own lack of a free Mac produces a never-acquired job. Item 1 tries it while the shortage lasts. Otherwise the proof is the first real release with no Mac: a *Watch* line, not a work item of this slice. Read `gh run list --workflow release-dino.yml --limit 5` and the job's summary.