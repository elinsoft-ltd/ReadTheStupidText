### Slice 742 — GitHub's job picker counts an earlier pass by the same rule as the merge check

**Product:** Shared

*Built 2026-12-25 (new that day, passed on by the ClaudeSkills Slice 588 session); not yet verified on what GitHub runs for pull requests that push after the merge.*

**Untried:** `git merge-tree --write-tree` in a pull request job on GitHub's Ubuntu runner (it needs git 2.38 or newer)

**Analytics:** none: CI only, nothing a user sees changes

**Touches:** `.github/scripts/changed-since-pass.mjs` (over 20 lines), `.github/scripts/changed-since-pass.test.mjs` (over 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines)

## Problem

Two programs decide whether an earlier pass still counts for a job:

- `.github/scripts/changed-since-pass.mjs` on GitHub: when it counts, the job is skipped.
- `test-map.mjs verify` (the merge check, ClaudeSkills Slice 588): when it does not count, the skipped job is "not a pass" and its groups must run in the PC's queue.

`verify` is stricter, so GitHub skips jobs whose groups then fall to the PC. Wanted: GitHub runs those jobs by itself. The three differences, read in the code on 2026-12-25:

| Case | `verify` | `changed-since-pass.mjs` |
| --- | --- | --- |
| A merge of `main` on the branch resolved a file by hand | the groups that file feeds are asked again on every later commit where their job is skipped, also when the job passed after that merge (`handResolved`, `keptAcrossMerges`) | not looked at: a file resolved to the branch's own version does not differ from the pass, so it is not listed |
| The newest run that did not simply skip the job was cancelled | no pass (`runVerdict`, `skippedInBadRun`) | passed over, an older pass is used (`jobVerdict`, `findPassedRun`) |
| Which job is asked about for the Dino groups | `suite`, the job the list names | `test,test-windows` |

## The test case, as the logs show it

PR #2523, head bc5d37a784b30d0bb855efef389539f252093d75 (a notes-only commit): `test`, `test-windows` and `suite` were skipped (run 51818980054) and `verify` does not count the groups of `suite`.

- The cause there is the second and third row, **not** a merge resolved by hand. On the commit before, 9e2fe78df (run 51817343250), `test` and `test-windows` passed and `suite` was cancelled. GitHub asked only about the first two, found one changed file and skipped all three.
- fededd136, named in the request as the merge resolved by hand, is an ordinary commit with one parent. The two merges of `main` after it, c5720dfa6 and 9e2fe78df, were resolved by hand: `.claude/test-map.json` in both, `docs/analytics/events.md` in the first. By `verify`'s rule they ask again only for `tools-selftests-root-pwsh`, which GitHub did run on the head.

So the merge rule alone would leave this test case broken; all three rows are in this slice.

## Decisions (by the planning session)

- Only calls with `--guard-lists` change. The three app builds (`--decide` alone) keep Slice 734 Decision 2, so a merge does not bring an iPhone build back.
- Any doubt still prints `*` (everything), as today.
- The accepted cost: after a merge resolved by hand, the jobs fed by that file run on every later push of the pull request, because `verify` asks for them every time.
- `verify` and the byte copy `.github/scripts/test-map.mjs` are not changed here. The few lines of `handResolved` are written again in `changed-since-pass.mjs`, with a comment naming their source.

## Work

1. [x] A probe first: run `git merge-tree --write-tree --name-only --no-messages -z` on the parents of 9e2fe78df in a pull request job on `ubuntu-latest`, and write the git version and the result here.
   Result (run 51835797863, job `select`, read from its annotations; the probe step is removed again): `git version 2.56.1`; exit code `1` (a conflict); result `2395c4444b2cd31a034b4f3a506fea8b54588e57 .claude/test-map.json ` (tree id, then the one conflicted file, NULs turned into spaces).
2. [x] With `--guard-lists`, a run in which the job was cancelled, or listed as skipped while the run itself did not end well, is no pass and ends the search: print `*`. `dinoreader.yml` asks about `test,test-windows,suite`.
3. [x] With `--guard-lists`, add to the changed files every file resolved by hand in a merge of `main` between `origin/main` and the head (merges before the pass too). A merge with three parents, or of a commit not on `main`, prints `*`.
4. [x] Tests: the real runs and jobs of PR #2523 give `*` for the Dino jobs at bc5d37a78; a conflict resolved to the branch's own version is listed, before and after the pass; a clean merge adds nothing; a cancelled run gives `*`; a call without `--guard-lists` answers as before in each case.

**Rule to lift (index pass):** `.github/CLAUDE.md`, the Slice 734 C line: a cancelled run is no pass, and files resolved by hand in a merge of `main` count as changed, for the calls with `--guard-lists`.

**Verification:** `node --test .github/scripts/changed-since-pass.test.mjs`; `node .github/scripts/test-map.mjs run`; then, read-only against the live API with PR #2523's number and head, `changed-since-pass.mjs .github/workflows/dinoreader.yml "test,test-windows,suite" --guard-lists` prints `*`.

*Note on that last step:* run live with PR #2523's number, it would print `*` for an empty reason: GitHub returns no `pull_requests` on a merged pull request's runs. The replay under *Changed while building* restores the number.

*Changed while building:*

- Built in the cloud (run `cse_012UYzYR4HhP7vyvssouQMqu`), commit 09f329a83. The GitHub checks on it all passed: `select`, `test`, `test-windows`, `suite`, the release-scripts `test`, `actionlint`, `public-name`.
- Proof with PR #2523's real history (head bc5d37a78, read on the PC 2026-12-25): the old script lists only the notes file, so GitHub skipped the jobs; the new one, asked about `test,test-windows,suite`, prints `*`. The `suite` job of run 51817343250 was rerun at 18:39Z (attempt 2 passed), so the replay reads attempt 1.
- A fourth difference from `verify` is left as is: `verify` asks again after any non-Markdown change under `.github/`, while the picker's list guard covers only the listed files, the workflow and `.github/actions/`. It costs a PC run, never an untested merge.

*From review:* `reviews/742-high.md` (cloud, high, 0 important; four small findings).

- review read: `reviews/742-high.md` findings 4/4 "I found no input that lists too little."
- Skipped #1 (`reviews/742-high.md`): "The picker never reads that flag" - small, so listed and not fixed under the implementation gate; `merge-gate.json` has no `checksGate` key today.
- Skipped #2 (`reviews/742-high.md`): "sees only the latest attempt" - small, so listed and not fixed under the implementation gate.
- Skipped #3 (`reviews/742-high.md`): "does not map a skipped matrix leg back to its plain job name" - small, so listed and not fixed under the implementation gate; no caller asks for a leg.
- #4 is not a fault: the reviewer's note that four guard cases were found sound.

#### For CLAUDE.md

For `.github/CLAUDE.md`, added to the Slice 734 C rule on `changed-since-pass.mjs`:

- With `--guard-lists`, an earlier pass counts by the merge check's rule: a run in which the job was cancelled, or listed as skipped while the run itself did not end well, is no pass and ends the search (`*`), and files resolved by hand in a merge of `main` count as changed. Calls with `--decide` alone keep the old rule. (Slice 742: docs/plan/slices/742-github-job-picker-same-rule-as-the-merge-check.md)

#### Small review findings (not fixed)

- .github/scripts/changed-since-pass.mjs:151 `handResolvedSince` does not read `merge-gate.json` `"checksGate": false` as `verify` does (no such key today) (reviews/742-high.md #1)
- .github/scripts/changed-since-pass.mjs:80 `speaksAgainst` sees only the latest attempt of a run; `verify` walks every attempt (reviews/742-high.md #2)
- .github/scripts/changed-since-pass.mjs:82 a skipped matrix leg is not mapped to its plain job name (no caller asks for a leg) (reviews/742-high.md #3)

#### Not yet verified

- [cloud] What GitHub runs on the next two pull requests that push after the merge.
