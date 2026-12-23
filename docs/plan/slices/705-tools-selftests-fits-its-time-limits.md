### Slice 705 — The tools self-tests fit inside their time limits, and GitHub's passes are used so the PC does not repeat them
**Product:** Shared

*In progress (new 2026-12-22; part B added the same day, owner ask; no outside waits): part A items A3 and A4 merged as PR #2384 (21d9e6906), A5 done (#2314); open A1, A2 (measured through `test-map.mjs run`, which holds the PC-wide test lock; no wait for a free PC, owner 2026-12-23) and part B.*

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

*2026-12-22: Slice 699 part E (PR #2363) already split `tools-selftests` into 12 groups and raised the CI `selftests` job limit from 15 to 25 minutes. Still to do: measure and prove (A1 and A4), and split again any group A1 shows is still too close to the limit. `tools-selftests-phone-pwsh` took 555 s of the 600 s cap.*

- [ ] **A1.** Measure the time of each step in both shells, on this PC and on GitHub. On the PC, measure through `node .github/scripts/test-map.mjs run --group <name>` (one group per run; the seconds are in the run log): it holds the PC-wide test lock (`run-suite.lock`, in this repo since Slice 707 part A, PR #2407), so no other test run of either repo goes at the same time. Other test runs waiting on the PC are no reason to skip A1 (owner, 2026-12-23: 705a does not wait for a free PC); never measure by calling `Invoke-CiStep` directly, which is outside the lock. Other load (builds, emulators, sessions) is written beside the numbers, not waited out. GitHub is 3 to 6 times faster than the best PC times seen (flow lint in `pwsh`: 45 to 52 s there, 289 s to over 600 s here); write here why, or that the cause was not found.
- [ ] **A2.** Split the group (several test-map groups, or one per shell) so each part finishes well under 600 s locally. Update the `.claude/test-map.json` lines and keep the `test_map` drift test green. No step is dropped. (First split done by Slice 699 part E; open for the groups A1 finds too slow.)
- [x] **A3.** Split the CI job (preferred) or raise its limit, so the `powershell` leg has headroom. (Limit raised to 25 minutes by Slice 699 part E; read A1's GitHub times before splitting further.)
- [x] **A4.** Prove it: a local test-map run passes and the CI job is green, with the times quoted here.
- [x] **A5.** Then PR #2314 can be merged by its own slice session. (PR #2360 merged 2026-12-22 06:50Z.) (done 2026-12-22: PR #2314 merged, 1b2063c9a.)

*Measured 2026-12-22 (part A build).* **GitHub:** the step times of five recent runs (51067934901, 51047936326, 51031229814, 50992116605, 50954444543), in seconds. **PC** (i9-11950H, 16 threads): one pass of `Invoke-CiStep` per step, 14:35Z-15:42Z by the PC clock, **never with the PC free**: other sessions' test runs were going the whole time (processor load 100% for most of it), so A1's "no other test run going" is not met.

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
- **Left for A1 and A2:** both open. Changed 2026-12-23 (owner): A1 no longer waits for a free PC. The 2026-12-22 numbers above were taken before the PC-wide test lock was in this repo (PR #2407, merged 2026-12-23), so A1 is measured again through `test-map.mjs run --group`, as A1 now says.

*From review:* no important finding left open. The one important finding (`reviews/s705a-medium.md` #1: `tools/test-test-targets.ps1` expected 12 self-test groups) is fixed; the two check passes found no important finding.

- review read: `reviews/s705a-medium.md` findings 4/4 "The self-test still expects the 12 old self-test groups; the list now picks 18, so it fails."
- review read: `reviews/s705a-check.md` findings 0/0 "The self-test now expects the 18 tools-selftests groups"
- review read: `reviews/s705a-check2.md` findings 3/3 "The bound does not end a hang"
- Skipped #2 (`reviews/s705a-medium.md`): "this diff alone starts no `selftests` job" - wording only, no behaviour change.
- Skipped #3 (`reviews/s705a-medium.md`): "is not shown by the table" - wording only, no behaviour change.
- Skipped #4 (`reviews/s705a-medium.md`): "The cause claim compares two different shells." - wording only, no behaviour change.
- Skipped #1 (`reviews/s705a-check2.md`): "they do not prove it on their own" - wording only, no behaviour change.
- Skipped #2 (`reviews/s705a-check2.md`): "The bound does not end a hang" - wording only, no behaviour change.
- Skipped #3 (`reviews/s705a-check2.md`): "what it missed was its own 180 s bound per call" - wording only, no behaviour change.

**B. GitHub's passes are used, so the PC does not repeat them**
**Touches, part B:** `.claude/test-map.json`, `.github/workflows/tools-selftests.yml`, `tests/CLAUDE.md`
**Waits for:** A

*Part B comes once Slice 707 part A (the program that can read GitHub's passes; ClaudeSkills Slice 567 part B) and Slice 703 item A2 (GitHub runs the whole `tools-node` group) are merged. The night picker does not read a wait of one part on another slice, so a session given part B before that checks both on `origin/main` first, builds nothing and says which one is missing.*

- [ ] **B1.** A table here, one row per group of `.claude/test-map.json`: the GitHub workflow and job that runs it, whether that job runs all of the group's tests or only some, and which changed files start it. Read from the workflows, not from memory. A group no job runs in full stays on the PC and is named. The phone, emulator and Windows VM groups (`desktop-*`) stay on the PC.
- [ ] **B2.** Each group GitHub runs in full gets its job line in the list (the format of ClaudeSkills Slice 567 item B1). `check` is green.
- [ ] **B3.** Where the list picks a group for a change but the workflow's own path filter would not start its job, widen the filter, or leave the group to the PC and say so in the table. GitHub's Windows and macOS rules in `.github/CLAUDE.md` still hold.
- [ ] **B4.** `tests/CLAUDE.md`: one line saying GitHub runs the marked groups, the PC runs the rest, and a GitHub failure is never replaced by a PC pass.
- [ ] **B5.** Prove it on one real pull request that changes a file under `tools/`: it merges with no PC run of the marked groups. Written here: how long from push to all tests green, and the same for PR #2291 (the self-tests alone: green on GitHub 10:29Z, merged 13:46Z).

**Notes**

- Slice 699 (parts E and F merged, #2363 and #2370) and Slice 703 also touch `.claude/test-map.json` and `tools/run-selftests-ci-form.ps1`; whichever lands second merges `main`.
- This slice's own PR can use the split groups on its branch.
- One test run at a time on the PC is ClaudeSkills Slice 560 part A; it reaches this repo with Slice 707 part A.

#### For CLAUDE.md (lifted 2026-12-22)

- `.github/CLAUDE.md`: the tools self-tests are 18 `test-map` groups, not 12. (Slice 705: docs/plan/slices/705-tools-selftests-fits-its-time-limits.md)
