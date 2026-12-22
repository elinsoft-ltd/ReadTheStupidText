### Slice 705 — The tools self-tests fit inside their time limits, and GitHub's passes are used so the PC does not repeat them
**Product:** Shared

*Planned (new 2026-12-22; facts read 2026-12-22; part B added the same day, owner ask; no outside waits).*

**Untried:** none

**Touches:** `.claude/test-map.json`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `.github/workflows/tools-selftests.yml`, `tests/CLAUDE.md`

**Migrations:** none

**Why.** Every PR that touches `tools/**` or `.maestro/**` can be stuck at the merge gate (PRs #2314, #2360, #2291).

- The `tools-selftests` group in `.claude/test-map.json` is `pwsh -NoProfile -File tools/run-selftests-ci-form.ps1`: every CI self-test step in both shells, one after the other. The local run cuts a group at 600 s. Slices 686 and 646 (PRs #2314 and #2360) could not get a local pass: exit 124, the steps PASS, none FAIL.
- The `selftests` job in `.github/workflows/tools-selftests.yml` has `timeout-minutes: 15`. The `powershell` leg was cancelled at the cap on PR #2360 (run 50954444543, 02:30:19Z to 02:45:26Z) and on `feat/s664d` (run started 01:48:27Z). It passed in 13m52s on PR #2314 (01:06:52Z to 01:20:44Z). The `pwsh` leg took 8-10 minutes.
- Read 2026-12-22 at 13:45Z, after the split of Slice 699 part E: 14 more runs of the four `tools-selftests-emulator-build-*` and `-lint-*` groups on this PC were cut off at 600 s, with other slices testing at the same time. On GitHub both shells had passed for PR #2291 by 10:29Z, but the merge check did not accept that and the pull request merged at 13:46Z.

**Both halves are needed (owner, 2026-12-22: "dont delete 705").** GitHub becomes the normal place for these tests (part B). The PC stays the fallback when GitHub does not run a group for a change or never starts it, so the groups must still fit the PC's 10-minute limit (part A).

**A. The self-tests fit their limits on the PC and on GitHub**
**Touches, part A:** `.claude/test-map.json`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `.github/workflows/tools-selftests.yml`
**Waits for:** none

*2026-12-22: Slice 699 part E (PR #2363) already split `tools-selftests` into 12 groups and raised the CI `selftests` job limit from 15 to 25 minutes. Still to do: measure and prove (A1 and A4), and split again any group A1 shows is still too close to the limit. `tools-selftests-phone-pwsh` took 555 s of the 600 s cap.*

- [ ] **A1.** Measure the time of each step in both shells, on this PC with no other test run going and on GitHub. GitHub is 3 to 6 times faster than the best PC times seen (flow lint in `pwsh`: 45 to 52 s there, 289 s to over 600 s here); write here why, or that the cause was not found.
- [ ] **A2.** Split the group (several test-map groups, or one per shell) so each part finishes well under 600 s locally. Update the `.claude/test-map.json` lines and keep the `test_map` drift test green. No step is dropped. (First split done by Slice 699 part E; open for the groups A1 finds too slow.)
- [ ] **A3.** Split the CI job (preferred) or raise its limit, so the `powershell` leg has headroom. (Limit raised to 25 minutes by Slice 699 part E; read A1's GitHub times before splitting further.)
- [ ] **A4.** Prove it: a local test-map run passes and the CI job is green, with the times quoted here.
- [x] **A5.** Then PR #2314 can be merged by its own slice session. (PR #2360 merged 2026-12-22 06:50Z.) (done 2026-12-22: PR #2314 merged, 1b2063c9a.)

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
