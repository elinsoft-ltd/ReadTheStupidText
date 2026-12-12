### Slice 633 — Small tooling and cleanup follow-ups (collected)

**Product:** Shared
**Touches:** `.github/workflows/tools-selftests.yml`, `.github/workflows/` (doc-budget step), `.github/scripts/store-products.mjs`, `.github/scripts/ship-targets.mjs`, `src/Dino/DinoReader.App/DinoReader.App.csproj`

*Planned 2026-12-12 (proposed by the plan-cleanup group 5 check; number given by the index pass). Not started.*

## Why
Five small, independent leftovers sat in plan.md's Outstanding work (moved to notes for size). Each is checked open on origin/main 4da6ef538 (2026-12-12).

## Work items
- [ ] 1. Add `tools/desktop-vm/test-shrink-state.ps1` to `.github/workflows/tools-selftests.yml` (run via `tools/run-selftests-ci-form.ps1` in pwsh and powershell). Open: `git grep test-shrink-state origin/main -- .github/workflows` is empty (from Slice 493).
- [ ] 2. Add a CI step running `doc-budget.mjs` (plan.md is 49,615 bytes, budget 50 KB). Open: `git grep doc-budget origin/main -- .github` is empty.
- [ ] 3. `store-products.mjs` lows (Slice 454): allow-list draft subscription version states (`APPLE_NON_DRAFT_VERSION_STATES`, line 1765, is a deny-list); note the state on rerun after a failed submit; in `checkSubscriptionFlags` reject `--submit` without `--apply`, and `--check-prices` with `--locales`/`--submit`.
- [ ] 4. Slice 305 leftover (a): move logging out of Infrastructure for the Dino Windows head (csproj comments lines 210-218), then drop the engine reference.
- [ ] 5. Slice 305 leftover (b): remove stale Dino sherpa path filters (`.github/scripts/ship-targets.mjs` lines 110, 150, 164, 181; the Sherpa props lines in `dinoreader*.yml`, `release-dino.yml`). Still present.
- [ ] 6. Dino iOS rolling log cut mid-word within ~5 s of a foreground kill: decide flush-every-line vs accept the window (decision, record it).
- [ ] 7. Slice 244 gap: no way to run `.maestro/dino/ios-read-audio.yaml` on the real iPhone 8 from this PC; only if a symbolicated crash must be reproduced.
