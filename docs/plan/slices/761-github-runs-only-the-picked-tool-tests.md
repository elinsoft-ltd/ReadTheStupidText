### Slice 761 — A changed device script runs only the GitHub tool tests that read it

**Product:** Shared

*Planned 2026-12-28 (owner's ask; no outside waits).*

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

- [ ] 1. Probe on a draft pull request: one self-test step gets a condition from the `scope` job's pick and is skipped. Write here whether `test-map.mjs verify` counts the job, and what the next push runs when a file of the skipped group changes.
- [ ] 2. `scope` hands the picked group names to `selftests` and `selftests-slow`, and each step runs only when its group is picked. The files are, as today, those changed since that job last passed, so a skipped group is one whose files did not change since a pass; when there is no such pass, the whole pull request decides.
- [ ] 3. `run-selftests-ci-form.ps1` skips every step with an `if:` today, so the PC would run nothing. It accepts exactly this one condition form and still reports any other as skipped; its self-test covers both.
- [ ] 4. The Dino content store self-tests run only for a change under `tools/dino/content/`, the cloud .NET self-tests only for `tools/cloud/`. In `tool-tests`, the Node, Python and lint steps run only when their own groups or a PowerShell file are in the change.
- [ ] 5. `test-map-selftests.test.mjs`: every self-test step names exactly one group of the list, and a step with no group or an unknown one fails, so no test can drop out silently. Before and after minutes for one changed Maestro flow, one changed `tools/phone/checks/` script and one changed `tools/desktop-vm/checks/` script are written here.

## Verification

- `node .github/scripts/test-map.mjs run` and `verify` exit 0.
- On a pull request that changes one Maestro flow, the job logs show only the flow lint, flow lint self-test and emulator-rest groups, in both shells.

## Out of scope

- The Dino app's own tests (Slice 743).
- Which groups a file picks (settled in Slice 726).
