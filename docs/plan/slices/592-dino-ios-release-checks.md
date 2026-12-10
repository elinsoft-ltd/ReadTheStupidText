# Slice 592 — Dino: iOS release checks left from 2026-12-09
**Product:** Dino

*Planned 2026-12-09 by the feedback loop.*

**Touches:** `.github/workflows/dinoreader-ios-sim.yml`, `.github/workflows/release-dino.yml`, `tools/emulator/screenshot-frames.json`

1. [ ] The 15:56Z batch release run 48342623485 (sha b898b6d3f) failed in job `testflight-submit-dino`, step "Confirm App Store Connect received the build", after altool said UPLOAD SUCCEEDED for DinoReader 1.138.0; nobody reported it (the 21:48Z run was green). Check that 1.138.0 reached TestFlight and why the confirm step timed out at 10 minutes. Verify: the build is read in App Store Connect and the cause is written here; the confirm step is fixed or its wait raised.
2. [ ] Slice 561 merged (PR #1736) after commit 3f75d8319 rewrote the "Check the pack clips played" step of `dinoreader-ios-sim.yml`; no simulator run since. Rerun it. Verify: a `dinoreader-ios-sim.yml` run on main, conclusion success, with that step green.
3. [ ] Slice 561 review skips: "flows depend on batch order" (skipped as a repeat four times) and medium-5 #1 (the three back-cover screenshots are never kept, so the new `screenshot-frames.json` rows point at nothing). Verify: the flows run in any order, and every `screenshot-frames.json` row points at a kept screenshot.

**Done when** each item is ticked with a run.
