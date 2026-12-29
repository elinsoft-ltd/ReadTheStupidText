### Slice 761 — A changed device script runs only the GitHub tool tests that read it

**Product:** Shared

*Built 2026-12-29, not yet verified on a pull request that changes one Maestro flow.*

**Untried:** the merge check (`test-map.mjs verify`) counting a green self-test job in which some steps were skipped

**Analytics:** none: build tooling only, nothing a user sees changes

**Touches:** `.github/workflows/tools-selftests.yml` (over 20 lines), `.github/scripts/test-map-selftests.test.mjs` (over 20 lines), `tools/run-selftests-ci-form.ps1` (over 20 lines), `tools/test-run-selftests-ci-form.ps1` (over 20 lines), `tools/CLAUDE.md` (under 20 lines)

**Migrations:** none

## Why (read 2026-12-27)

Slice 726 made each tool script pick only the groups that read it. On GitHub the `scope` job still turns any picked `tools-selftests-*` group into the whole `selftests` job in both shells, and also starts `tool-tests`. `tools-selftests` took 9 to 14 minutes in most full rounds of PRs #2656, #2657, #2658, #2659 and #2666, usually the longest part of the round.

Step times read in seven of those runs: Dino content store self-tests 111 to 160 s; in Windows PowerShell the flow lint 67 to 125 s and the no-build self-test 69 to 127 s; Node tests of tools and skills 117 to 201 s; PowerShell lint 62 to 183 s.

## Decisions

- Owner, 2026-12-28: "yes" to running only the tool tests a changed script needs.
- Owner, 2026-12-24 (Slice 726, decision 2): GitHub keeps running both shells. That stays: each picked group runs in both.
- Decided by the planning session: the test list `.claude/test-map.json` stays the only place that says who reads what. The workflow reads the pick and holds no second list.

## Work items

- [x] 1. Probe on a draft pull request: one self-test step gets a condition from the `scope` job's pick and is skipped. Write here whether `test-map.mjs verify` counts the job, and what the next push runs when a file of the skipped group changes.
  - **Probe (cloud batch 1, PR #2742; 2 of the 4 allowed unmarked pushes used).** The workflow file is in this pull request and on the `--guard-lists` list, so `scope` gave every job the whole pull request in both rounds (no earlier pass counted); the picked groups came from the pull request's files, which hold the workflow (it picks `root` and `scan`). The probe gave the step `Phone tap self-test` the condition `contains(needs.scope.outputs.selftestgroups, ' phone ')`, where the output is the picked group names.
  - **Round A** (commit e71133b, run 52477107930): `scope` printed no `phone`; `Phone tap self-test` ended `skipped` in both legs of `selftests` while `Phone quoting self-test` (same group, no condition) ran; the `selftests (pwsh)` and `selftests (powershell)` jobs ended `success`, the run `success`. `node .github/scripts/test-map.mjs verify --head e71133b... --base origin/main` exited 1, but only for `scripts-node` and `scripts-node-owner` (a failed `release-scripts.yml` job, unrelated); it did not name `tools-selftests-root-pwsh` or `tools-selftests-scan-pwsh`, whose jobs were green with a skipped step, so **verify counts a green job whatever its steps did**: it reads the job's conclusion only (`jobState` / `runVerdict`, `.github/scripts/test-map.mjs:1393`, `:1295`), never a step.
  - **Round B** (push 04be75b: a first commit with the skip-CI marker touching `tools/phone/test-tap.ps1`, then an empty head commit without it; run 52479141086): `scope` now saw the file changed since the pass, `Phone tap self-test` ran (`success`, both shells) and so did the `scan` group (the three scans read every script). The probe edit put a comment after the file's `exit 0`, so `Switch-parameter assignment self-test` failed in `selftests-slow` (both shells): verify then named `tools-selftests-scan-pwsh` as failed (exit 1). That failure was my probe's own and shows the check works; the probe edit of the file and of the workflow is undone (the file is byte-equal to main).
  - **The danger.** A green job with a skipped group counts for that group at the head. That is safe only while a skip means the group's files did not change since a run in which the group really ran. It holds because `scope` decides each job from the files changed since THAT job last passed (`changed-since-pass.mjs`), by diff and not by the commit that carried them (round B: the file changed in a skip-CI commit was seen), and answers `*` (the whole pull request) for no earlier pass, a failed newest run, a changed list, picker, workflow or action, and any doubt. A job that failed never counts as a pass, so the next push gives the whole pull request. No change to `test-map.mjs` or `changed-since-pass.mjs` was needed.
- [x] 2. `scope` hands the picked group names to `selftests` and `selftests-slow`, and each step runs only when its group is picked. The files are, as today, those changed since that job last passed, so a skipped group is one whose files did not change since a pass; when there is no such pass, the whole pull request decides.
- [x] 3. `run-selftests-ci-form.ps1` skips every step with an `if:` today, so the PC would run nothing. It accepts exactly this one condition form and still reports any other as skipped; its self-test covers both.
- [x] 4. The Dino content store self-tests run only for a change under `tools/dino/content/`, the cloud .NET self-tests only for `tools/cloud/`. In `tool-tests`, the Node, Python and lint steps run only when their own groups or a PowerShell file are in the change.
- [x] 5. `test-map-selftests.test.mjs`: every self-test step names exactly one group of the list, and a step with no group or an unknown one fails, so no test can drop out silently. Before and after minutes for one changed Maestro flow, one changed `tools/phone/checks/` script and one changed `tools/desktop-vm/checks/` script are written here.

## Notes (cloud batch 1)

- **The condition:** `if: ${{ contains(needs.scope.outputs.<out>, ' <group> ') }}` with `<out>` `selftestgroups` (job `selftests`), `slowgroups` (`selftests-slow`) or `toolgroups` (`tool-tests`) and `<group>` the group name without its shell (`tools-selftests-phone`, `tools-download-hold`, `tools-node`...). `scope` writes each output as ` a b c ` from `picked-<job>.json` (`groups.mjs`, written by the step): the `-pwsh` and `-powershell` groups give one name, so both shells run a picked group. A pick that fails or cannot be read gives every group of `.claude/test-map.json` (and the step still ends red). No list of who reads what is in the workflow.
- **Item 3:** `run-selftests-ci-form.ps1` matches the whole value against `^\$\{\{ contains\(needs\.scope\.outputs\.(selftestgroups|slowgroups|toolgroups), ' [a-z0-9-]+ '\) \}\}$` (`$script:GroupPickCondition`); with that form a step is run as the group's `-Only` asks, any other `if:` (or that form with `env:`, `shell:`, `working-directory:`) is still SKIPPED. Its self-test has four new cases.
- **Item 4, what each step runs for** (all steps of `tool-tests` need `tooltests` or `pslint`; `tooltests` is now only a pick of `tools-download-hold-*`, `tools-node`, `skill-size` or `tools-python`, no longer any self-test group):
  - Download hold self-test: group `tools-download-hold` picked.
  - Fetch the book files, Install ffmpeg (pwsh): `tools-node`, `skill-size` or `tools-python` (the Node tests read the cover thumbnails; the Python premade-audio tests read each book's `audio-cast.json` and encode with ffmpeg).
  - Set up Python, Install Pillow (pwsh): `tools-node`, `skill-size` or `tools-python`.
  - Node tests of tools and skills (pwsh): `tools-node` or `skill-size`. Python tests of tools (pwsh): `tools-python`.
  - PowerShell lint: `pslint`, which is any `.ps1`, `PSScriptAnalyzerSettings.psd1` or this workflow in the change since `tool-tests` last passed (it parses and analyses every `.ps1` under `tools`).
  - Cloud .NET SDK hook self-tests: a change under `tools/cloud/` (they read `ensure-dotnet.sh` through fixtures) or this workflow. Dino content store self-tests: a change under `tools/dino/content/` or this workflow (their `.gitignore` is a fixture, not the repo's). Both also start `selftests`, which before ran them only with a self-test group.
  - `selftests`: `Install ffmpeg` only for `tools-selftests-emulator-rest` (the store size and caption self-tests are the only readers); `Set up Node` stays for every run (the run-checks stub, the cloud and content tests, and the node-reading steps need it).
- **Item 5:** `test-map-selftests.test.mjs` has `groupProblems`: a step of `selftests` / `selftests-slow` with no `if`, more than one group, a condition of another form or another job's output, an unknown group, a group whose `-Only` does not run it, or a second group that also runs it fails. Five tests mutate the real workflow to prove each failure.
- **Minutes.** Before, from run 52477107930 (a full round, every step ran; the same run as round A of the probe): job times `selftests` 667 s (pwsh) and 733 s (powershell), `selftests-slow` 150 s and 609 s, `tool-tests` 467 s and 166 s; the longest job (what a round waits for) was 733 s. Earlier full rounds are in the Why section (9 to 14 minutes for the whole `tools-selftests`). **After: added up from that run's step times, not measured** (setup, checkout, Node and post steps of a job that runs, plus the steps of the groups the list picks; `Install ffmpeg` only for `emulator-rest`; the job start and queue time are not counted). The picks come from `node .github/scripts/test-map.mjs pick`:
  - One Maestro flow (`.maestro/dino/*.yaml`): groups `emulator-lint`, `emulator-lintselftest`, `emulator-rest`. `selftests` 192 s (pwsh) / 311 s (powershell); `selftests-slow` 79 s / 311 s; `tool-tests` does not start (no `.ps1`). Longest job about 311 s (was 733 s).
  - One `tools/phone/checks/` script (`_device.ps1`): groups `emulator-rest`, `phone`, `phonerun`, `scan`. `selftests` 271 s / 294 s; `selftests-slow` 100 s / 332 s; `tool-tests` (lint only) 156 s / 161 s. Longest about 332 s.
  - One `tools/desktop-vm/checks/` script (`_lib.ps1`): groups `desktop-vm`, `root`, `scan`. `selftests` 209 s / 212 s; `selftests-slow` 100 s / 332 s; `tool-tests` 156 s / 161 s. Longest about 332 s. In the two script cases the `scan` group (build-key, 284 s in Windows PowerShell) is most of the time.
- **Not built here:** Windows PowerShell 5.1 and pwsh runs of `run-selftests-ci-form.ps1` and its self-test, and every self-test step; the pwsh on this host aborts at start (ETW library), so the two changed `.ps1` files were not parsed by pwsh here and were read for 5.1 syntax by eye (no ternary, `??` or `&&`). They run on the PC after this batch.
  - **Run on the PC since (2026-12-29).** The first Windows run found `tools/test-run-selftests-ci-form.ps1` red in both shells with 4 failed checks: the new fixture's `Own shell` step stood after the group-pick steps while the checks expected it before them. A mistake in the test, not in the runner. The step was moved, and the self-test then passed in Windows PowerShell 5.1 and in pwsh (exit 0 each).
  - **Full round of this pull request** at e98726fb5 (run 52483596715): every self-test group ran steps in both shells, none with zero: `root` 5, `desktop-vm` 7, `emulator-build` 1, `emulator-lint` 1, `emulator-nobuild` 1, `emulator-rest` 18, `phone` 5, `phonerun` 2, `emulator-lintselftest` 1, `scan` 3, `download-hold` 1. Skipped as intended: the cloud .NET and content store self-tests in `selftests`, and the book fetch, Python setup, Pillow, ffmpeg, Node and Python steps in `tool-tests`. Its only failure was the self-test above.

## Review

- `reviews/761-high.md`: 1 important finding, fixed (the book fetch and ffmpeg steps also run for the Python tests).
- `reviews/761-medium.md`: 0 important findings; the cloud worker checked its own fix.
- `reviews/761-check.md`: separate check of all fixes, the moved test step included: 0 important findings, 1 small.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/761-high.md findings 3/3 "picked alone no longer fetches the book files"
- review read: D:/ReadTheStupidText-worktrees/reviews/761-medium.md findings 0/0 "matches the other setup steps (Python, Pillow) and the slice note"
- review read: D:/ReadTheStupidText-worktrees/reviews/761-check.md findings 1/1 "no test guards the setup steps' group conditions in `tool-tests`"
- Applied #1 (`reviews/761-high.md`): the book fetch and ffmpeg steps in `tool-tests` also run for `tools-python`. No fixer report file was written; the fixer report is the cloud worker's commit 414339d, checked in `reviews/761-medium.md`.
- Skipped #2 (`reviews/761-high.md`): "the slice's probe does not show it for the first or last name of the list" - small, not sent to a fixer: only important findings are fixed.
- Skipped #3 (`reviews/761-high.md`): "a failing command substitution does not trigger" - small, not sent to a fixer: only important findings are fixed.
- Skipped #1 (`reviews/761-check.md`): "no test guards the setup steps' group conditions in `tool-tests`" - small, not sent to a fixer: only important findings are fixed.

#### Small review findings (not fixed)

- `.github/workflows/tools-selftests.yml:198` the probe showed only a middle group name matching, not the first or last of the list, so a trimmed space would skip that group silently (`reviews/761-high.md` #2)
- `.github/workflows/tools-selftests.yml:198` a crash of the step's `groups.mjs` would write an empty group list with `scope` still green, so the self-tests would be skipped silently (`reviews/761-high.md` #3)
- `.github/scripts/test-map-selftests.test.mjs:19` no test reads the `if:` of the fetch, Python, Pillow or ffmpeg steps in `tool-tests`, so a group dropped from one of them later would fail no test (`reviews/761-check.md` #1)

## Not yet verified

- [session] The Maestro-flow check in *Verification* above: read the logs of the next pull request that changes one Maestro flow.
- [session] The "after" minutes under *Minutes* above are added up from step times, not measured.

## Verification

- `node .github/scripts/test-map.mjs run` and `verify` exit 0.
- On a pull request that changes one Maestro flow, the job logs show only the flow lint, flow lint self-test and emulator-rest groups, in both shells. **Still to be verified:** this pull request changes the workflow and the runner, so its own run cannot show it. By command (`pick` for `.maestro/dino/after-onboarding-shelf-store.yaml`): `tools-selftests-emulator-lint-pwsh`, `tools-selftests-emulator-lintselftest-pwsh`, `tools-selftests-emulator-rest-pwsh`, which the scope step turns into ` tools-selftests-emulator-lint tools-selftests-emulator-lintselftest tools-selftests-emulator-rest ` (run against that file with the step's own script: `selftestgroups` and `slowgroups` held those three names).

## Out of scope

- The Dino app's own tests (Slice 743).
- Which groups a file picks (settled in Slice 726).
