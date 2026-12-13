### Slice 633 — Small tooling and cleanup follow-ups (collected)

**Product:** Shared

*Plan-cleanup check 2026-12-13: items 1, 2, 3, 5, 6 are on main (PR #1982 merged 2026-12-13T03:23Z; `doc-budget.yml` and the `test-shrink-state.ps1` step are on origin/main). Item 4's decision is on main (PR #1986 merged), but the csproj comment is still the old one ("The Windows head keeps Infrastructure (logging)", `Sirous.Reading.Mobile.Shared.csproj` line 32): the one-line comment fix is the only own work left. Item 7 is an outside gap, not this slice's work: moved to Outstanding work (index block). Verdict: keep open, item 4 only.*
*Re-check 2026-12-13 (later): `gh run list --workflow doc-budget.yml` shows a success (run 49123052881, 14:42Z) and `tools-selftests.yml` succeeded on PRs (run 49120496210), so the "Not yet verified" CI first-run line is settled. Item 4 still open: csproj line 32 on origin/main still reads "The Windows head keeps Infrastructure (logging)". Verdict unchanged: keep open, item 4 only.*
**Touches:** `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/workflows/release-dino.yml`, `.github/workflows/dinoreader.yml`, `.github/workflows/dinoreader-android.yml`, `.github/workflows/dinoreader-ios.yml`, `.github/workflows/doc-budget.yml`, `.github/scripts/store-products.mjs`, `.github/scripts/store-products.test.mjs`, `.github/scripts/ship-targets.mjs`, `.github/scripts/ship-targets.test.mjs`

*Built 2026-12-13 (items 1, 2, 3, 5, 6; item 4 not built, item 7 an owner/outside item), not merged. CI-only scripts: no device run.*

## Why
Five small, independent leftovers sat in plan.md's Outstanding work (moved to notes for size). Each is checked open on origin/main 4da6ef538 (2026-12-12).

## Work items
- [x] 1. (Built: step "Desktop VM shrink state self-test" in `selftests`, a one-line `run:` so `run-selftests-ci-form.ps1` runs it in both shells.) Add `tools/desktop-vm/test-shrink-state.ps1` to `.github/workflows/tools-selftests.yml` (run via `tools/run-selftests-ci-form.ps1` in pwsh and powershell). Open: `git grep test-shrink-state origin/main -- .github/workflows` is empty (from Slice 493).
- [x] 2. (Built: new workflow `.github/workflows/doc-budget.yml`, pull requests that touch `plan.md` or `CLAUDE.md`; it measures with `wc -c` against the same 50,000 / 20,000 byte numbers, because ClaudeSkills' `doc-budget.mjs` is not in this repo and a copy would drift.) Add a CI step running `doc-budget.mjs` (plan.md is 49,615 bytes, budget 50 KB). Open: `git grep doc-budget origin/main -- .github` is empty.
- [x] 3. (Built: `APPLE_DRAFT_VERSION_STATES` allow-list = PREPARE_FOR_SUBMISSION, READY_FOR_REVIEW (a version put in a review submission that a failed run never submitted); the reuse log line names the state found; `checkSubscriptionFlags` rejects `--submit` without `--apply` and `--check-prices` with `--locales` or `--submit`; tests in `store-products.test.mjs`.) `store-products.mjs` lows (Slice 454): allow-list draft subscription version states (`APPLE_NON_DRAFT_VERSION_STATES`, line 1765, is a deny-list); note the state on rerun after a failed submit; in `checkSubscriptionFlags` reject `--submit` without `--apply`, and `--check-prices` with `--locales`/`--submit`.
- [ ] 4. **(Decided 2026-12-13, not built.)** The csproj comment says Infrastructure is referenced only for logging, but `Mobile.Shared`'s Windows target uses Infrastructure for far more: `WindowsPlatformServices` builds the `SupertonicSpeechReader` (the sherpa-onnx neural voice) and `SpeechReader`, `WindowsNeuralReader` catches `NeuralEngineUnavailableException`, `UsageGate`/`DeviceProbe` use `Infrastructure.Usage`, and `DinoReader.App/PictureSizeSource.cs:155` uses `Translation.WindowsPackUpdateNetwork`. Decision (coordinator, 2026-12-13): keep the engine reference; the Windows head still needs Supertonic via `WindowsPlatformServices`, `Infrastructure.Usage` and `WindowsPackUpdateNetwork`. Splitting the readers out of Infrastructure is not planned (RTST maintenance mode, no user-visible gain). Work: correct the csproj comment (lines 210-218) so it says why the reference stays; the next session builds this one-line comment fix.
- [x] 5. (Built, narrowed by what grep showed still needed: removed `AndroidSherpaPackaging.props` from the `dinoapp` group and `IosSherpaPackaging.props` from the `dinoios` group of `ship-targets.mjs`, and those two lines from `dinoreader-android.yml`, `dinoreader-ios.yml`, `dinoreader.yml`, `release-dino.yml` and `tests.yml` (the parity tests derive these lists from the groups); `ship-targets.test.mjs` row for the Android props is now `{ android: true }`. The iOS props file is still under Mobile.Shared root, so it still selects Dino through `sharedroot`. KEPT on purpose: `SherpaOnnxVersion.props` in `CORE_PATHS` (line 110) and every Dino workflow, because Dino Windows still links the engine (item 4); `AndroidSherpaPackaging.props` in the RTST `android` group (line 150), because RTST Android still imports it. CI fix: `tools/test-test-targets.ps1` still expected the Dino Android build for that props file; Dino's csproj does not import it (Slice 305), so the expectation is now the two shared test projects only.) Slice 305 leftover (b): remove stale Dino sherpa path filters (`.github/scripts/ship-targets.mjs` lines 110, 150, 164, 181; the Sherpa props lines in `dinoreader*.yml`, `release-dino.yml`). Still present.
- [x] 6. (**Decision: accept the 5 s window, no code change.** `RollingLogFile.Append` already flushes at once for Warning/Error, on the next line after 5 s, on a 5 s idle timer, on page change and on going to the background (Slice 424 item 5; `RollingLogFile.cs` lines 40-60). Flushing every trace line would add a disk write per line on the reading and audio paths for a case that only costs a foreground kill (app swiped away) up to ~5 s of buffered trace lines, including a torn last line; that is accepted because the lost lines are only the last few seconds of trace, never earlier history, and every crash path already calls `Flush()`.) Dino iOS rolling log cut mid-word within ~5 s of a foreground kill: decide flush-every-line vs accept the window (decision, record it).
- [x] 7. (Moved out 2026-12-13 to Outstanding work: not this slice's work, an outside gap.) Slice 244 gap: no way to run `.maestro/dino/ios-read-audio.yaml` on the real iPhone 8 from this PC; only if a symbolicated crash must be reproduced.

## Changed while building
- Item 4 not built: moving logging out of Infrastructure would not let the engine reference go (Dino's Windows head still builds Supertonic through `WindowsPlatformServices` and uses `Infrastructure.Usage` and `WindowsPackUpdateNetwork`). It needs a decision: split the Windows readers out of Infrastructure in a new slice, or keep the engine and fix the csproj comment. The csproj is untouched.
- Item 5 narrowed: the Android and iOS Sherpa packaging props filters are removed; the `SherpaOnnxVersion.props` filter stays for Dino Windows, and `ship-targets.mjs` line 150 stays for RTST Android.
- Item 7 stays an owner/outside item.
- `**Touches:**` updated to the real file set.

## Review
- `D:/ReadTheStupidText-worktrees/reviews/633-high.md`: 7 findings. Fixed #1, #3, #4, #5; #2 skipped (pre-existing); #6 accepted; #7 handled with a no-bump marker in the merge commit.
- `D:/ReadTheStupidText-worktrees/reviews/633-medium.md`: 3 findings. #1 and #3 fixed; #2 skipped (accepted).

#### From review
- review read: `reviews/633-high.md` findings 7/7 "READY_FOR_REVIEW is still treated as a reusable draft"
- review read: `reviews/633-medium.md` findings 3/3 "Check runs only on PRs touching plan.md/CLAUDE.md"
- Skipped #2 (`reviews/633-high.md`): "READY_FOR_REVIEW is still treated as a reusable draft" - pre-existing: the old deny-list reused it too; the item 3 allow-list keeps it on purpose, so no change here.
- Accepted #6 (`reviews/633-high.md`): "numbers are hard-coded and duplicate" - accepted: this repo has no `doc-budget.mjs`, so the budgets are copied and can drift.
- Handled #7 (`reviews/633-high.md`): "Merging this change will cut Dino Android and iOS builds" - handled by a no-bump marker in the merge commit.
- Skipped #2 (`reviews/633-medium.md`): "Check runs only on PRs touching plan.md/CLAUDE.md" - accepted: PRs are the only path to main and the repo has no `doc-budget.mjs` to share, so the numbers are copied and can drift.
- `D:/ReadTheStupidText-worktrees/reviews/633-check.md`: 5 findings. #1 fixed (a version in an unknown Apple state now stops the run instead of its locales counting as held); #2 fixed (`AndroidSherpaPackaging.props` back in the `sherpapins` group, so `tests.yml` lists it again); #5 fixed (header says `--submit` needs `--apply`).
- Skipped #3 (`reviews/633-check.md`): "AndroidSherpaPackaging.props and IosSherpaPackaging.props were dropped from the dinoapp and dinoios groups on the premise that Dino mobile links no engine; the premise is unguarded." - the premise is recorded in this slice file; no guard test added.
- Skipped #4 (`reviews/633-check.md`): "Budgets 50000 and 20000 are hard-coded and duplicate ClaudeSkills doc-budget.mjs (accepted in the earlier round, noted as skipped item 2)." - accepted earlier, see `reviews/633-medium.md` #2.

## Checks
Node tests 645/645 (after the check-pass fixes); `Shared.Tests` Sherpa and FallbackGuard 53/53; actionlint clean on the changed workflows.
Earlier: Node tests 644/644; `Shared.Tests` Sherpa and FallbackGuard 53/53; YAML and actionlint clean. No device run (CI scripts only).

#### Not yet verified
- `doc-budget.yml` and the new `tools-selftests.yml` desktop-VM shrink-state step run for the first time in CI.
