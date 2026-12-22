### Slice 708 — A changed Maestro flow runs only the self-tests that read it
**Product:** Shared

*Built 2026-12-22, checks passed, not merged; no device test (tooling only).*

**Untried:** none

**Touches:** `.claude/test-map.json`, `.github/scripts/test-map-selftests.test.mjs`, `tests/CLAUDE.md`, `tools/test-test-targets.ps1`, `.github/scripts/test-map.mjs`

`.github/scripts/test-map.mjs` was copied byte for byte from ClaudeSkills here because `test-map-copy.test.mjs` failed on the PC with the older repo copy (`.github/CLAUDE.md`, "The test list").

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

- [x] **1.** A table here, one row per `tools-selftests-*` group: the steps it runs (from `tools-selftests.yml` through `run-selftests-ci-form.ps1 -Only`), and which `.maestro` paths those steps read from disk. Read from the scripts, not from the list above; a script found reading flows that the list above misses is added.
- [x] **2.** `.claude/test-map.json`: the one `.maestro/**` line becomes lines per path, following the table. `test-map.mjs check` is green.
- [x] **3.** `.github/scripts/test-map-selftests.test.mjs`: the "picks them all" rule holds for every path except the `.maestro` lines, and new cases: `.maestro/dino/ios-release-stall-spans.yaml` picks only the groups the table names for it; a `.maestro/rtst/` flow picks the phone groups too; a `store-shot-*` flow picks the store screenshot step's groups; a file in a new folder under `.maestro/` picks all 12.
- [x] **4.** Before and after, written here: the groups `pick` names for Slice 672's one-file change (12 before), and their summed PC times from Slice 705 item A1.
- [x] **5.** `tests/CLAUDE.md`: one line with the rule above.

**Item 1 table** (each row is the `powershell` and the `pwsh` group; 18 groups after Slice 705 part A).

| Group `tools-selftests-…` | Steps | Real `.maestro` paths read |
|---|---|---|
| `desktop-vm` | the `tools/desktop-vm/test-*` steps | none |
| `emulator-build` | `test-build-key`, `test-build-prune` | every flow: `test-build-key` runs `run-flows.ps1 -NoBuild`, which lints all of `.maestro` first |
| `emulator-lint` | `lint-flows.ps1` | every flow |
| `emulator-lintselftest` | `test-lint-flows` | every flow (lints and copies the whole folder) |
| `emulator-nobuild` | `test-no-build` | every flow (same `run-flows.ps1 -NoBuild` lint) |
| `emulator-rest` | the other `tools/emulator/test-*` steps | `dino/*.yaml` and `dino/needs-file/themed-icon-s21.yaml`, which `screenshot-frames.json` names (`test-contact-sheet`), `dino/needs-file/store-shot-*.yaml` (`test-store-screenshots`), `dino/report-problem-stub.mjs` (`test-need-stubs`) |
| `phone` | `test-phone-*`, `test-tap`, `test-quoting`, `test-timing`, `test-duplicate-functions` | none |
| `phonerun` | `test-run-checks`, `test-run-flows` | `rtst/*.yaml` (`test-run-flows`); its `-DryRun` calls also read `dino/{store-restore,paid-books,subscription,store-payment-required}.yaml` and the `dino/helpers/{open-store-book,ios-hook}.yaml` they include (missed by the list above) |
| `root` | `tools/test-*` steps | none (`test-test-targets` passes flow paths as strings) |

**Item 4, Slice 672's one-file change** (`.maestro/dino/ios-release-stall-spans.yaml`). Before: all 18 groups. After: 10 (`emulator-build`, `-lint`, `-lintselftest`, `-nobuild`, `-rest`, two shells each). Slice 705 A1 (`pwsh`, busy PC, group sums): 2183 s before, 1481 s after; A1 has no group sums for `powershell`. Slice 705 A4's run has both shells: 1609 s before, 1299 s after.

**Also seen.** `tools/dino/promo/store/store-media.test.mjs` reads real Dino flows, and no `.maestro` line picks `tools-node` (same before this slice).

**Not in this slice.**

- The path filter of `.github/workflows/tools-selftests.yml` (`.maestro/**` starts the whole job on GitHub). GitHub's passes counting so the PC does not repeat them: Slice 705 part B.
- One test run at a time on the PC: Slice 707.
- `tools/**` still picks all 12 groups.

**Verification.**

- `node .github/scripts/test-map.mjs check` exits 0 and `node --test .github/scripts/test-map-selftests.test.mjs` passes.
- `node .github/scripts/test-map.mjs pick` on a branch that changes only `.maestro/dino/ios-release-stall-spans.yaml` prints the groups of item 1's table and nothing else from `tools-selftests-*`.

*Changed while building:*

- `tools/test-test-targets.ps1`: expectations updated to the new `.maestro` lines.
- `.github/scripts/test-map.mjs`: the byte copy was refreshed because its copy test was red. This covers the need Slice 707 item A1 names.

#### From review

- review read: `reviews/s708-medium.md` findings 4/4 "A flow edit picks no .NET or Node test group, though several tests read real flows."
- review read: `reviews/s708-check.md` findings 0/0 "(small) stay as listed in the slice file."
- review read: `reviews/s708-copy.md` findings 2/2 "An edited Maestro flow or stub can pass"
- Fixed #1 (`reviews/s708-medium.md`): `.maestro/dino/needs-file/themed-icon-s21.yaml` now picks `emulator-rest` too.
- `reviews/s708-check.md`: no findings.
- `reviews/s708-copy.md`: its 2 small findings were already listed (#2 and #4 of `reviews/s708-medium.md`).
- Skipped #2 (`reviews/s708-medium.md`): "(pre-existing) A flow edit picks no .NET or Node test group, though several tests read real flows." - small, not promoted: listed, not fixed in this PR.
- Skipped #3 (`reviews/s708-medium.md`): "Nothing checks the narrow lines against what the self-tests actually read; the cases repeat the hand-written table." - small, not promoted: listed, not fixed in this PR.
- Skipped #4 (`reviews/s708-medium.md`): "A narrow `.maestro` line can drop the flow-lint groups without a test noticing." - small, not promoted: listed, not fixed in this PR.

*Checks (2026-12-22):* `test-map.mjs run` exit 0: 2 groups run (`scripts-node`, `tools-node`, 1384 test cases), 18 passed earlier.

#### For CLAUDE.md

- Nothing to lift: item 5 already put the rule in `tests/CLAUDE.md`.

#### Not yet verified

- None. Tooling only, no device test.

#### Small review findings (not fixed)

- .claude/test-map.json:204 (pre-existing) A flow edit picks no .NET or Node test group, though several tests read real flows. (reviews/s708-medium.md #2)
- .github/scripts/test-map-selftests.test.mjs:83 Nothing checks the narrow lines against what the self-tests actually read; the cases repeat the hand-written table. (reviews/s708-medium.md #3)
- .github/scripts/test-map-selftests.test.mjs:65 A narrow `.maestro` line can drop the flow-lint groups without a test noticing. (reviews/s708-medium.md #4)
