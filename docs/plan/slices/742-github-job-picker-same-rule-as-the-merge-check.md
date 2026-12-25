### Slice 742 — GitHub's job picker counts an earlier pass by the same rule as the merge check

**Product:** Shared

*Planned (new 2026-12-25, passed on by the ClaudeSkills Slice 588 session; no outside waits).*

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
