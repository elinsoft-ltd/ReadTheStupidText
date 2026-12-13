# Outstanding work: three small tooling lines, moved verbatim (2026-12-12)

Moved out of `plan.md`'s *Outstanding work* for the 50 KB size budget. Still open.

- Tooling gap (small, Slice 244): no way to run the Maestro flow `.maestro/dino/ios-read-audio.yaml` on the real iPhone 8 from this PC (only `tools/crashes/pull-iphone.ps1` reads crash logs; checked 2026-12-09, still true); needed only if a symbolicated crash must be reproduced. (Slice 406 item 17 moved here: the same gap, not Slice 406's work.)
- Slice 493 follow-up: add `tools/desktop-vm/test-shrink-state.ps1` to `.github/workflows/tools-selftests.yml` (run through `tools/run-selftests-ci-form.ps1` in pwsh and powershell). Check: `git grep test-shrink-state origin/main -- .github/workflows` (empty today). Moved out of Slice 493 (outside its Touches).
- Add a CI step that runs `worker`-independent `doc-budget.mjs` (plan.md is about 46 KB, under the 50 KB budget but close; check: `git grep -n doc-budget origin/main -- .github` finds nothing on 2026-12-11) - new small slice or fold into an existing docs-tooling slice.
