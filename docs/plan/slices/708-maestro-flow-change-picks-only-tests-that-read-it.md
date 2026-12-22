### Slice 708 — A changed Maestro flow runs only the self-tests that read it
**Product:** Shared

*Planned (new 2026-12-22, owner ask during night 2026-12-21-2247; no outside waits).*

**Untried:** none

**Touches:** `.claude/test-map.json`, `.github/scripts/test-map-selftests.test.mjs`, `tests/CLAUDE.md`

**Migrations:** none

**Starts after:** Slice 705 part A (PR #2384 edits the same `tools-selftests-*` lines of `.claude/test-map.json` and may split the groups again; this slice names the groups as that part leaves them).

**Why.** Owner, 2026-12-22, about Slice 672: "this is just a store page. why the hell does it need the whole test run".

Read on `origin/main`, 2026-12-22:

- `.claude/test-map.json` line 198: `{ "path": ".maestro/**", "run": [ ...all 12 `tools-selftests-*` groups... ] }`. Any flow file picks the emulator, phone, Windows VM and root self-tests, each in `powershell` and `pwsh`.
- Slice 672 (PR #2372) changed one line of `.maestro/dino/ios-release-stall-spans.yaml`, a flow only the iOS simulator workflow runs (`dinoreader-ios-sim.yml`). `test-map.mjs pick` in its worktree named all 12 groups for that file. The run started at 15:21Z while Slice 703c's run of the same groups was going; in 703c's run `tools-selftests-emulator-build-powershell` was cut at 600 s (exit 124).
- `.github/scripts/test-map-selftests.test.mjs` (Slice 699 part E) asserts that every rule that picks one of the self-test groups picks them all. That was written for `tools/**`, where one changed script can break any step. This slice changes it for `.maestro` paths only.
- The self-tests that read real flow files from disk:
  - `tools/emulator/test-lint-flows.ps1:176`: lints the whole real `.maestro` folder, iOS flows included.
  - `tools/emulator/test-contact-sheet.ps1:45,50`: `.maestro/dino/*.yaml` other than `store-shot-*`.
  - `tools/emulator/test-store-screenshots.ps1:33`: `.maestro/dino/needs-file/store-shot-*.yaml`.
  - `tools/phone/test-run-flows.ps1:136`: `.maestro/rtst`.
- The other matches for `.maestro` in the self-tests are path strings in assertions or files made in a temp folder (`test-activity.ps1`, `test-speed.ps1`, `test-run-flows.ps1:18`, `check-flow-ids.test.mjs`, `test-test-targets.ps1`). Not read yet: which of the 12 groups runs each script (item 1).

**The rule.** A changed flow picks the groups whose scripts read that flow from disk, and no other self-test group. The flow lint reads every flow, so its groups are picked for every flow. A path under `.maestro/` that no line names still picks all 12 (an unknown file stays safe).

- [ ] **1.** A table here, one row per `tools-selftests-*` group: the steps it runs (from `tools-selftests.yml` through `run-selftests-ci-form.ps1 -Only`), and which `.maestro` paths those steps read from disk. Read from the scripts, not from the list above; a script found reading flows that the list above misses is added.
- [ ] **2.** `.claude/test-map.json`: the one `.maestro/**` line becomes lines per path, following the table. `test-map.mjs check` is green.
- [ ] **3.** `.github/scripts/test-map-selftests.test.mjs`: the "picks them all" rule holds for every path except the `.maestro` lines, and new cases: `.maestro/dino/ios-release-stall-spans.yaml` picks only the groups the table names for it; a `.maestro/rtst/` flow picks the phone groups too; a `store-shot-*` flow picks the store screenshot step's groups; a file in a new folder under `.maestro/` picks all 12.
- [ ] **4.** Before and after, written here: the groups `pick` names for Slice 672's one-file change (12 before), and their summed PC times from Slice 705 item A1.
- [ ] **5.** `tests/CLAUDE.md`: one line with the rule above.

**Not in this slice.**

- The path filter of `.github/workflows/tools-selftests.yml` (`.maestro/**` starts the whole job on GitHub). GitHub's passes counting so the PC does not repeat them: Slice 705 part B.
- One test run at a time on the PC: Slice 707.
- `tools/**` still picks all 12 groups.

**Verification.**

- `node .github/scripts/test-map.mjs check` exits 0 and `node --test .github/scripts/test-map-selftests.test.mjs` passes.
- `node .github/scripts/test-map.mjs pick` on a branch that changes only `.maestro/dino/ios-release-stall-spans.yaml` prints the groups of item 1's table and nothing else from `tools-selftests-*`.
