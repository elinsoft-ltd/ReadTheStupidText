### Slice 705 — The tools self-tests fit inside their time limits, and GitHub's passes are used so the PC does not repeat them
**Product:** Shared

*In progress (new 2026-12-22; part B added the same day, owner ask; no outside waits): part A items A3 and A4 merged as PR #2384 (21d9e6906), A5 done (#2314), A1 and A2 measured 2026-12-23 (PR #2414, no group needed a further split). Part A is complete (A1-A5 ticked). Part B (B1-B5) built and proven 2026-12-23 (PR #2418).*

**Untried:** none

**Touches:** `.claude/test-map.json`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `.github/workflows/tools-selftests.yml`, `tests/CLAUDE.md`, `tools/test-test-targets.ps1`, `tools/emulator/test-no-build.ps1`

**Migrations:** none

**Why.** Every PR that touches `tools/**` or `.maestro/**` can be stuck at the merge gate (PRs #2314, #2360, #2291).

- The `tools-selftests` group in `.claude/test-map.json` is `pwsh -NoProfile -File tools/run-selftests-ci-form.ps1`: every CI self-test step in both shells, one after the other. The local run cuts a group at 600 s. Slices 686 and 646 (PRs #2314 and #2360) could not get a local pass: exit 124, the steps PASS, none FAIL.
- The `selftests` job in `.github/workflows/tools-selftests.yml` has `timeout-minutes: 15`. The `powershell` leg was cancelled at the cap on PR #2360 (run 50954444543, 02:30:19Z to 02:45:26Z) and on `feat/s664d` (run started 01:48:27Z). It passed in 13m52s on PR #2314 (01:06:52Z to 01:20:44Z). The `pwsh` leg took 8-10 minutes.
- Read 2026-12-22 at 13:45Z, after the split of Slice 699 part E: 14 more runs of the four `tools-selftests-emulator-build-*` and `-lint-*` groups on this PC were cut off at 600 s, with other slices testing at the same time. On GitHub both shells had passed for PR #2291 by 10:29Z, but the merge check did not accept that and the pull request merged at 13:46Z.

**Both halves are needed (owner, 2026-12-22: "dont delete 705").** GitHub becomes the normal place for these tests (part B). The PC stays the fallback when GitHub does not run a group for a change or never starts it, so the groups must still fit the PC's 10-minute limit (part A).

**A. The self-tests fit their limits on the PC and on GitHub**
**Touches, part A:** `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `.github/workflows/tools-selftests.yml`, `tools/test-test-targets.ps1`, `tools/emulator/test-no-build.ps1`
**Waits for:** none

*2026-12-23 (owner: "yes"): `.claude/test-map.json` taken out of part A's Touches. A1 found no group to split, so part A does not edit the list and Slice 707 part B need not wait for it; part B below still does.*

*2026-12-22: Slice 699 part E (PR #2363) already split `tools-selftests` into 12 groups and raised the CI `selftests` job limit from 15 to 25 minutes. Left to this slice then: measure and prove (A1 and A4), and split again any group A1 showed still too close to the limit. `tools-selftests-phone-pwsh` took 555 s of the 600 s cap.*

- [x] **A1.** Measure the time of each step in both shells, on this PC and on GitHub. On the PC, measure through `node .github/scripts/test-map.mjs run --group <name>` (one group per run; the seconds are in the run log): it holds the PC-wide test lock (`run-suite.lock`, in this repo since Slice 707 part A, PR #2407), so no other test run of either repo goes at the same time. Other test runs waiting on the PC are no reason to skip A1 (owner, 2026-12-23: 705a does not wait for a free PC); never measure by calling `Invoke-CiStep` directly, which is outside the lock. Other load (builds, emulators, sessions) is written beside the numbers, not waited out. GitHub is 3 to 6 times faster than the best PC times seen (flow lint in `pwsh`: 45 to 52 s there, 289 s to over 600 s here); write here why, or that the cause was not found.
- [x] **A2.** Split the group (several test-map groups, or one per shell) so each part finishes well under 600 s locally. Update the `.claude/test-map.json` lines and keep the `test_map` drift test green. No step is dropped. (First split done by Slice 699 part E; the 2026-12-23 measurement found no group that needs another.)
- [x] **A3.** Split the CI job (preferred) or raise its limit, so the `powershell` leg has headroom. (Limit raised to 25 minutes by Slice 699 part E; read A1's GitHub times before splitting further.)
- [x] **A4.** Prove it: a local test-map run passes and the CI job is green, with the times quoted here.
- [x] **A5.** Then PR #2314 can be merged by its own slice session. (PR #2360 merged 2026-12-22 06:50Z.) (done 2026-12-22: PR #2314 merged, 1b2063c9a.)

*Measured 2026-12-22 (part A build).* **GitHub:** the step times of five recent runs (51067934901, 51047936326, 51031229814, 50992116605, 50954444543), in seconds. **PC** (i9-11950H, 16 threads): one pass of `Invoke-CiStep` per step, 14:35Z-15:42Z by the PC clock, **never with the PC free**: other sessions' test runs were going the whole time (processor load 100% for most of it), so the "no other test run going" that A1 asked for then was not met.

| Step | GitHub `pwsh` | GitHub `powershell` | PC `pwsh`, busy | PC `powershell`, busy |
|---|---|---|---|---|
| `test-lint-flows` | 28-44 | 117-196 | 321 | 389 |
| `lint-flows` | 13-23 | 53-93 | 172 (132 and 83 in later reruns) | 206 |
| `test-no-build` | 17-29 | 58-96 | 298 | 311, FAIL |
| `test-build-key` | 35-60 | 119-202 | 484 | not finished |
| `test-run-checks` | 6-10 | 7-9 | 332 | 30 (less busy) |
| `test-phone-leftovers` | 9-15 | 11-15 | 111 | 52 |
| `test-run-flows` | 3-6 | 6-7 | 51 | 9 |
| `test-speed` | 5-6 | 5-6 | 43 | 38 |
| `test-run-selftests-ci-form` | 11 | 11 | 36 | 15 |
| `test-lease` | 8 | 8-9 | 32 | 25 |
| every other step | 17 at most (`detached-process`) | 17 at most | 28 at most | 32 at most (`test-tap`; not all reached) |
| whole `selftests` job | 369-587 | 640-927 | | |

- **Cause:** mostly other test runs on the PC (`test-run-checks` 332 s at full load, 30 s at lower load). **Not the whole cause, and the rest was not found:** `lint-flows` alone, at 15-31% load, still took 83 s wall and 87 s of processor time, against 13-23 s on GitHub.
- **Group sums of the busy `pwsh` pass, before the split:** lint 493 s, `build` 784 s (over the 600 s cap), `phone` 544 s. **After the split:** lint 172, lint self-test 321, no-build 298, build key and prune 486, phone 161, phone runners 383, `emulator-rest` 204, `desktop-vm` 73, `root` 85. So 18 groups instead of 12; no step dropped (`test-map-selftests.test.mjs` 4/4, `test-map.mjs check` exit 0).
- **A3:** no further CI split and no new limit: the slowest `powershell` leg of the five runs was 927 s of the 1500 s limit.
- **Still over the limit on a fully busy PC, not fixable by grouping:** `test-build-key` and `test-no-build` are one step each. `test-no-build.ps1` asserted that each of its `-NoBuild` calls ends within 180 s, and under load `run-flows -NoBuild` missed it (the `powershell` FAIL above). The bound is now 420 s and only guards against a real build or a hang. The time is the flow lint `run-flows.ps1` runs first, not input hashing: measured 2026-12-22, `run-flows -NoBuild` took 194.9 s under `powershell` (192.9 s for `lint-flows.ps1` alone) and 74.6 s under `pwsh` (lint alone 99.3 s).
- **A4, local half passed** (2026-12-22): a full `test-map.mjs run` of this diff (record `reviews/s705a-tests.json`) passed every group it picked, on a PC that had 16 node processes running (not attributed). Seconds, `powershell`/`pwsh`: `tools-node` 110.6 (one run); `desktop-vm` 16.9/19.6; `emulator-build` 237.7/150.9; `emulator-lint` 136.4/65.4; `emulator-lintselftest` 212.0/165.7; `emulator-nobuild` 147.8/74.8; `emulator-rest` 52.3/56.4; `phone` 56.7/59.8; `phonerun` 26.6/28.8; `root` 49.8/51.8. Earlier the same day, under heavier load, `nobuild` in `powershell` took over 200 s and failed at the old 180 s bound.
- **A4, CI half passed** (2026-12-22, PR #2384, run 51136594153, head `ecf1d1c8b`): `selftests` (`powershell`) 940 s and (`pwsh`) 488 s, both green, against the 1500 s limit.
- **A1 and A2:** measured again on 2026-12-23, below. The 2026-12-22 numbers above were taken before the PC-wide test lock was in this repo (PR #2407).

*Measured 2026-12-23 (A1 and A2), with the PC-wide test lock.* **PC:** each of the 18 `tools-selftests-*` groups once, one `test-map.mjs run --group <name>` per group, 10:35Z-11:15Z by the PC clock, all passed. Run with `--record` pointing at a new file (so nothing was skipped as already passed) and `--list` pointing at a scratch copy of the list whose only change sent each group's output to a file (the picker shows output only on failure). Step seconds come from the `PASS` lines, which `run-selftests-ci-form.ps1` now ends with each step's seconds. The two `tools-download-hold-*` groups were run the same way without the output copy, so their number is the group time. **Other load:** processor load sampled between groups only, 3-45% apart from single readings of 54%, 65% and 100%; 17-18 `claude`, 14-39 `node`, 4-7 `pwsh` processes and one `vmmem` (a VM) were running; test runs of a ClaudeSkills worktree took turns on the lock between groups (the wait is not in the group seconds). **GitHub:** step start and end times of runs 51248658913, 51245723523, 51245287814, 51238074528 and 51219629348 (`gh api .../actions/runs/<id>/jobs`), lowest-highest.

| Group (seconds, of the 600 s cap) | `powershell` | `pwsh` |
|---|---|---|
| `emulator-build` | 261 | 124 |
| `emulator-lintselftest` | 157 | 127 |
| `emulator-nobuild` | 105 | 76 |
| `emulator-rest` | 97 | 107 |
| `emulator-lint` | 85 | 54 |
| `phone` | 49 | 51 |
| `root` | 44 | 47 |
| `phonerun` | 24 | 26 |
| `desktop-vm` | 20 | 22 |
| `download-hold` | 1 | 2 |

| Step (seconds) | PC `pwsh` | PC `powershell` | GitHub `pwsh` | GitHub `powershell` |
|---|---|---|---|---|
| `test-build-key` | 122 | 259 | 37-63 | 92-208 |
| `test-lint-flows` | 127 | 156 | 27-46 | 91-200 |
| `test-no-build` | 75 | 104 | 19-30 | 46-102 |
| `lint-flows` | 53 | 84 | 13-24 | 42-95 |
| `test-store-captions` (job `tool-tests`, 2 runs) | 55 | 49 | 20 | 32-35 |
| `test-phone-leftovers` | 18 | 16 | 8-16 | 10-15 |
| `test-run-checks` | 17 | 15 | 6-10 | 6-10 |
| `test-detached-process` | 17 | 17 | 16-17 | 16-17 |
| `test-tap` | 15 | 16 | 13-15 | 13-15 |
| `test-run-selftests-ci-form` | 12 | 11 | 11-12 | 11 |
| `test-test-targets` | 10 | 9 | 5-8 | 6-8 |
| `test-duplicate-functions` | 9 | 10 | 4-9 | 4-7 |
| `test-lease` | 9 | 9 | 7-8 | 8 |
| `test-shrink-state` | 7 | 8 | 3-4 | 2-5 |
| `test-run-flows` | 7 | 7 | 4-6 | 4-7 |
| `test-speed` | 7 | 7 | 5-6 | 5-6 |
| `test-check-dryrun` | 6 | 3 | 2-5 | 1-2 |
| every other step the runner runs | 5 at most | 4 at most | 5 at most | 17 at most (recording lock) |
| whole job `selftests` | | | 359-629 | 502-959 |
| whole job `tool-tests` | | | 263-281 | 55-64 |

- **PC against GitHub:** the 3-6 times gap in A1's text is mostly gone in `powershell` only; in `pwsh` the PC stays about 2-5 times slower. In `powershell` the four long emulator steps are now near or inside GitHub's own range (`test-build-key` 259 s against 92-208 s). In `pwsh` the PC is still about 2-5 times slower on those four (`test-lint-flows` 127 s against 27-46 s). The much larger 2026-12-22 times came with other test runs going at the same time. **The cause of the remaining `pwsh` gap was not found.**
- **A2:** no group needs a further split: the slowest is `emulator-build` in `powershell` at 261 s (44% of the cap), and it is one long step (`test-build-key`, 259 s) that grouping cannot divide. No group changed and no step was dropped. Not shown: that this holds on a PC at full load from builds or emulators, which the lock does not stop (on 2026-12-22, at full load, `test-build-key` took 484 s in `pwsh` and did not finish in `powershell`).

*From review:* no important finding left open. The one important finding (`reviews/s705a-medium.md` #1: `tools/test-test-targets.ps1` expected 12 self-test groups) is fixed; the two check passes found no important finding. The second round (A1 and A2, `reviews/s705a-2-medium.md`) found no important finding; its 3 small findings were false sentences in this file and are corrected above, none skipped. Its test record (`reviews/s705a-2-tests.json`) shows 19 of 19 groups passed.

- review read: `reviews/s705a-medium.md` findings 4/4 "The self-test still expects the 12 old self-test groups; the list now picks 18, so it fails."
- review read: `reviews/s705a-check.md` findings 0/0 "The self-test now expects the 18 tools-selftests groups"
- review read: `reviews/s705a-check2.md` findings 3/3 "The bound does not end a hang"
- review read: `reviews/s705a-2-medium.md` findings 3/3 "CI never runs its steps through"
- Skipped #2 (`reviews/s705a-medium.md`): "this diff alone starts no `selftests` job" - wording only, no behaviour change.
- Skipped #3 (`reviews/s705a-medium.md`): "is not shown by the table" - wording only, no behaviour change.
- Skipped #4 (`reviews/s705a-medium.md`): "The cause claim compares two different shells." - wording only, no behaviour change.
- Skipped #1 (`reviews/s705a-check2.md`): "they do not prove it on their own" - wording only, no behaviour change.
- Skipped #2 (`reviews/s705a-check2.md`): "The bound does not end a hang" - wording only, no behaviour change.
- Skipped #3 (`reviews/s705a-check2.md`): "what it missed was its own 180 s bound per call" - wording only, no behaviour change.

**B. GitHub's passes are used, so the PC does not repeat them**
**Touches, part B:** `.claude/test-map.json`, `.github/workflows/tools-selftests.yml`, `tests/CLAUDE.md`, `.github/scripts/test-map.mjs` (widened 2026-12-23: the copy was behind its ClaudeSkills original and its drift test was red), `tools/test-test-targets.ps1` (widened 2026-12-23: its expected lines must name the new group `shared-debug-hooks`; CI run 51349707605 failed without it)
**Waits for:** A

*Part B comes once Slice 707 part A (the program that can read GitHub's passes; ClaudeSkills Slice 567 part B) and Slice 703 item A2 (GitHub runs the whole `tools-node` group) are merged. The night picker does not read a wait of one part on another slice, so a session given part B before that checks both on `origin/main` first, builds nothing and says which one is missing.*

- [x] **B1.** A table here, one row per group of `.claude/test-map.json`: the GitHub workflow and job that runs it, whether that job runs all of the group's tests or only some, and which changed files start it. Read from the workflows, not from memory. A group no job runs in full stays on the PC and is named. The phone, emulator and Windows VM groups (`desktop-*`) stay on the PC.
- [x] **B2.** Each group GitHub runs in full gets its job line in the list (the format of ClaudeSkills Slice 567 item B1). `check` is green.
- [x] **B3.** Where the list picks a group for a change but the workflow's own path filter would not start its job, widen the filter, or leave the group to the PC and say so in the table. GitHub's Windows and macOS rules in `.github/CLAUDE.md` still hold.
- [x] **B4.** `tests/CLAUDE.md`: one line saying GitHub runs the marked groups, the PC runs the rest, and a GitHub failure is never replaced by a PC pass.
- [x] **B5.** Prove it on one real pull request that changes a file under `tools/`: it merges with no PC run of the marked groups. Written here: how long from push to all tests green, and the same for PR #2291 (the self-tests alone: green on GitHub 10:29Z, merged 13:46Z).

*B1 table, read 2026-12-23 from the workflows and from CI runs.* "All" means every test of the group runs on that runner: a group whose tests skip themselves or return early there is "some" and stays on the PC. "Marked" means the group has its job line in the list. "Starts it" is a changed file that matches the workflow's `pull_request` paths and makes the job's condition true:

- **T** `tools-selftests.yml` paths; job `selftests` when the list picks any `tools-selftests-*` group; job `tool-tests` also when it picks `tools-node` or `skill-size`.
- **S** `tests.yml` paths (shared engine, apps, solution, workflows, pins; not Markdown); the job when `select` picks its groups (or `select` fails).
- **D** `dinoreader.yml` paths (Dino, shared source, Dino tooling and release files; not Markdown); job `test` when `select` picks a Dino group (or fails).
- **W** `site-checks.yml`: every pull request except one that changes only `content.lock` or `.claude/**`.

| Group | Workflow and job | All or some | Starts it | Marked |
|---|---|---|---|---|
| `dino-content` | `tests.yml` `dino-content` | all | S | yes |
| `shared-tests` | `tests.yml` `shared` | all but the Debug-only classes (`shared-debug-hooks`) | S | yes |
| `shared-debug-hooks` | none (the job builds Release) | `StallHookTests`, `TestHookCommandTests` are `#if DEBUG`, as are their subjects | never | no, PC |
| `shared-guards` | `tests.yml` `shared` | all | S | yes |
| `shared-dino` | `tests.yml` `shared` | all but the Debug-only `TestHookCommandTests`; a Dino file cannot change its result (`Shared.Tests` compiles none), so only the lines with `shared-tests` pick `shared-debug-hooks` | S | yes |
| `shared-sherpa-pins` | `tests.yml` `shared` | all | S | yes |
| `shared-packs-workflow` | `tests.yml` `shared` | all | S | yes |
| `shared-windows-tests` | `tests.yml` `shared-windows` | all | S | yes |
| `dino-no-test-books` | `dinoreader.yml` `test` | all | D | yes |
| `dino-scanners` | `dinoreader.yml` `test` | all | D | yes |
| `dino-wiring` | `dinoreader.yml` `test` | all | D | yes |
| `dino-languages` | `dinoreader.yml` `test` | all | D | yes |
| `dino-music` | `dinoreader.yml` `test` | all | D | yes |
| `dino-tests` | `dinoreader.yml` `test` (Linux) | some: 3 Windows-only and 4 ffmpeg tests skip, some return early | D | no, PC |
| `dino-store` | `dinoreader.yml` `test` | some: `AudioPackStoreTests` returns early | D | no, PC |
| `dino-shelf` | `dinoreader.yml` `test` | some: `OwnBooksCleanupTests` | D | no, PC |
| `dino-reading` | `dinoreader.yml` `test` | some: `AudioPackStoreTests`, `PartTakePlaybackTests` | D | no, PC |
| `dino-usage` | `dinoreader.yml` `test` | some: `AudioPackStoreTests` | D | no, PC |
| `dino-packs` | `dinoreader.yml` `test` | some: `HighResStateFileTests`, `AudioPackStoreTests`, `OldVoicePacksTests` | D | no, PC |
| `dino-voices` | `dinoreader.yml` `test` | some: `PartTakePlaybackTests` | D | no, PC |
| `dino-recording` | `dinoreader.yml` `test` | some: `PartTakePlaybackTests` | D | no, PC |
| `dino-format` | `dinoreader.yml` `test` | some: `LibraryHardeningTests`, `PartTakePlaybackTests` | D | no, PC |
| `dino-other` | `dinoreader.yml` `test` | some: `ListenTrackTests` (ffmpeg) | D | no, PC |
| `worker-node` | `site-checks.yml` `test-downloads` | all | W | yes |
| `scripts-node` | `release-scripts.yml` `test` | some: the picker-copy and store-writes tests skip without ClaudeSkills; its paths also miss some picked files | release scripts, workflows, project files | no, PC |
| `tools-node` | `tools-selftests.yml` `tool-tests (pwsh)` | all (576 tests, 0 skipped) | T | yes |
| `skill-size` | `tools-selftests.yml` `tool-tests (pwsh)` | all (inside the `tools-node` command) | T | yes |
| `tools-python` | `tools-selftests.yml` `tool-tests (pwsh)` | some: 6 of 217 tests skip | T | no, PC |
| `tools-download-hold-pwsh` | `tools-selftests.yml` `tool-tests (pwsh)` | all | T | yes |
| `tools-download-hold-powershell` | `tools-selftests.yml` `tool-tests (powershell)` | all | T | yes |
| `tools-selftests-desktop-vm-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-desktop-vm-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-emulator-build-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-emulator-build-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-emulator-lint-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-emulator-lint-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-emulator-lintselftest-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-emulator-lintselftest-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-emulator-nobuild-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-emulator-nobuild-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-emulator-rest-pwsh` | `selftests (pwsh)` and `tool-tests (pwsh)` | some in each: `test-store-captions` runs in `tool-tests`, and a group names one job | T | no, PC |
| `tools-selftests-emulator-rest-powershell` | `selftests (powershell)` and `tool-tests (powershell)` | some in each, as above | T | no, PC |
| `tools-selftests-phone-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-phone-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-phonerun-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-phonerun-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `tools-selftests-root-pwsh` | `tools-selftests.yml` `selftests (pwsh)` | all | T | yes |
| `tools-selftests-root-powershell` | `tools-selftests.yml` `selftests (powershell)` | all | T | yes |
| `desktop-open-book` | none | needs the Windows VM | never | no, PC |
| `desktop-page-turn` | none | needs the Windows VM | never | no, PC |

- **The `phone`, `emulator` and `desktop-vm` self-test groups are marked:** they test the scripts with no phone, emulator or VM. B1's "stay on the PC" is read as the `desktop-*` groups, which drive one.
- **B3:** `tools-selftests.yml` now also starts on `.claude/skills/**`, `tests/skill-size.test.mjs` and `docs/analytics/**`, and `tool-tests` runs for `tools-node` or `skill-size` alone. Checked over every tracked file: each file that picks a marked group starts its workflow, except `src/Rtst/**` (the two shared groups; the PC decides there, and RTST is dropped).
- **A job that is skipped or never starts is not a pass:** the PC record then decides.
- **B5, proven on this PR (#2418), which changes `tools/test-test-targets.ps1`:** head `e15e7e422` pushed 14:05:42Z, all checks green 14:22:45Z (2026-12-23), 17 minutes; the slowest job was `selftests (powershell)`, 15m28s. The merge needed no PC run of the marked groups (one agent did run `tools/test-test-targets.ps1` by hand while fixing it). PR #2291 for comparison: self-tests green on GitHub 10:29Z, merged 13:46Z, 3 h 17 min after green.
- **Changed while building:** `.github/scripts/test-map.mjs` was copied from its ClaudeSkills original (its drift test was red). The new unmarked group `shared-debug-hooks` runs the Debug-only hook tests on the PC.

*Review (part B):*
- `reviews/s705b-high.md`: 1 important, fixed.
- `reviews/s705b-check.md`: 0 important.
- `reviews/s705b-medium.md`: 0 important (the CI fix).
- review read: `reviews/s705b-medium.md` findings 1/1 "says nothing under tools/ changed" (fixed: the note was rewritten).

*From review (part B):* the important finding is fixed (#1 of `reviews/s705b-high.md`); the small ones are not.

- review read: `reviews/s705b-high.md` findings 4/4 "so the Debug-only tests in them now run nowhere on an open PR"
- review read: `reviews/s705b-check.md` findings 2/2 "The group names its two Debug-only classes by hand and nothing checks the list"
- Skipped #2 (`reviews/s705b-high.md`): "The path guard counts only `tools-selftests-*` groups" - left as a small one; only important findings were fixed.
- Skipped #3 (`reviews/s705b-high.md`): "The CI rules still say `tools-selftests.yml` runs for" - left as a small one; only important findings were fixed. The "For CLAUDE.md" line below carries the correction to the index pass.
- Skipped #4 (`reviews/s705b-high.md`): "A skill-only or analytics-template-only change now starts `tool-tests` in both shells" - left as a small one; only important findings were fixed.
- Skipped #1 (`reviews/s705b-check.md`): "prefix makes `JOB_GROUPS.shared` count it as a group of the Release `shared` job" - left as a small one; only important findings were fixed.
- Skipped #2 (`reviews/s705b-check.md`): "The group names its two Debug-only classes by hand and nothing checks the list" - left as a small one; only important findings were fixed.

**Notes**

- Slice 699 (parts E and F merged, #2363 and #2370) and Slice 703 also touch `.claude/test-map.json` and `tools/run-selftests-ci-form.ps1`; whichever lands second merges `main`.
- This slice's own PR can use the split groups on its branch.
- One test run at a time on the PC is ClaudeSkills Slice 560 part A; it reaches this repo with Slice 707 part A.

#### For CLAUDE.md (lifted 2026-12-22)

- `.github/CLAUDE.md`: the tools self-tests are 18 `test-map` groups, not 12. (Slice 705: docs/plan/slices/705-tools-selftests-fits-its-time-limits.md)

#### For CLAUDE.md

- `.github/CLAUDE.md`: `tools-selftests.yml` also starts for `.claude/skills/**`, `tests/skill-size.test.mjs` and `docs/analytics/**`; its `scope` job sets `node` as well as `tooling`; test groups with a GitHub job line run on GitHub, the rest on the PC. (Slice 705: docs/plan/slices/705-tools-selftests-fits-its-time-limits.md)

#### Small review findings (not fixed)

- .claude/test-map.json / .github/scripts/ship-targets.test.mjs:383 The path guard counts only `tools-selftests-*` groups for `tools-selftests.yml`, so no test fails if that workflow later stops starting for a file that picks `tools-node` or `skill-size`; not fixed: not important (reviews/s705b-high.md #2)
- .github/CLAUDE.md:134 The CI rules still say `tools-selftests.yml` runs for `tools/**`, `.maestro/**` and itself, and line 140 says its `scope` job sets only `tooling`; not fixed: not important (reviews/s705b-high.md #3)
- .github/workflows/tools-selftests.yml:262 A skill-only or analytics-template-only change now starts `tool-tests` in both shells, which also runs the store captions and download hold self-tests; not fixed: not important (reviews/s705b-high.md #4)
- .claude/test-map.json:6 The new group's `shared-` prefix makes `JOB_GROUPS.shared` count it as a group of the Release `shared` job; not fixed: not important (reviews/s705b-check.md #1)
- .claude/test-map.json:6 The group names its two Debug-only classes by hand and nothing checks the list; not fixed: not important (reviews/s705b-check.md #2)
