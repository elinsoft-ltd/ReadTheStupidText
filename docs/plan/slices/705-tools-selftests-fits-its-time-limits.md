### Slice 705 — The tools self-tests fit inside their time limits
**Product:** Shared

*Planned (new 2026-12-22; facts read 2026-12-22; no outside waits).*

**Untried:** none

**Touches:** `.claude/test-map.json`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `.github/workflows/tools-selftests.yml`

**Migrations:** none

**Why.** Every PR that touches `tools/**` or `.maestro/**` can be stuck at the merge gate (PRs #2314, #2360, #2291).

- The `tools-selftests` group in `.claude/test-map.json` is `pwsh -NoProfile -File tools/run-selftests-ci-form.ps1`: every CI self-test step in both shells, one after the other. The local run cuts a group at 600 s. Slices 686 and 646 (PRs #2314 and #2360) could not get a local pass: exit 124, the steps PASS, none FAIL.
- The `selftests` job in `.github/workflows/tools-selftests.yml` has `timeout-minutes: 15`. The `powershell` leg was cancelled at the cap on PR #2360 (run 50954444543, 02:30:19Z to 02:45:26Z) and on `feat/s664d` (run started 01:48:27Z). It passed in 13m52s on PR #2314 (01:06:52Z to 01:20:44Z). The `pwsh` leg took 8-10 minutes.

**Work items**

*2026-12-22: Slice 699 part E (PR #2363) already split `tools-selftests` into 12 groups and raised the CI `selftests` job limit from 15 to 25 minutes. Still to do: measure and prove (items 1 and 4). `tools-selftests-phone-pwsh` took 555 s of the 600 s cap.*

- [ ] **1.** Measure the time of each step in both shells.
- [ ] **2.** Split the group (several test-map groups, or one per shell) so each part finishes well under 600 s locally. Update the `.claude/test-map.json` lines and keep the `test_map` drift test green. No step is dropped.
- [ ] **3.** Split the CI job (preferred) or raise its limit, so the `powershell` leg has headroom.
- [ ] **4.** Prove it: a local test-map run passes and the CI job is green, with the times quoted here.
- [ ] **5.** Then PRs #2314 and #2360 can be merged, each by its own slice session.

**Notes**

- Slice 699 (in progress, parts E and F) and Slice 703 also touch `.claude/test-map.json` and `tools/run-selftests-ci-form.ps1`; whichever lands second merges `main`.
- This slice's own PR can use the split groups on its branch.
