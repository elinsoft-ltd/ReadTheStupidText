# Slice 592 — Dino: iOS release checks left from 2026-12-09
**Product:** Dino

*Planned 2026-12-09 by the feedback loop.*

*Claimed 2026-12-11 by a night run (branch `feat/s592`).*

*Plan cleanup check 2026-12-10 (keep open, nothing built yet):* item 1: run 48342623485 job `testflight-submit-dino` still shows the failed confirm step, but its log has expired (`gh run view --log` returns 1 line), so the cause cannot be read; later release-dino runs 48517948349, 48592076524 and 48661475589 ended success, so the confirm step passed on newer builds. `.github/scripts/asc-confirm-build.mjs` already polls 600 s every 30 s (`WAIT_SECONDS`), unchanged since Slice 354. Item 2: `gh run list --workflow dinoreader-ios-sim.yml` shows no run on `main`; the latest five are workflow_dispatch runs on `fix/s601*` and `feat/s561-3`, all failure (latest 48655769201, 2026-12-10 21:50Z); that is Slice 601's work, not this item. Item 3: the three `ios-back-cover-*` rows exist in `tools/emulator/screenshot-frames.json` (lines 42-44); not checked for a kept screenshot beyond that.

**Touches:** `.github/workflows/dinoreader-ios-sim.yml`, `.github/workflows/release-dino.yml`, `tools/emulator/screenshot-frames.json`

1. [ ] The 15:56Z batch release run 48342623485 (sha b898b6d3f) failed in job `testflight-submit-dino`, step "Confirm App Store Connect received the build", after altool said UPLOAD SUCCEEDED for DinoReader 1.138.0; nobody reported it (the 21:48Z run was green). Check that 1.138.0 reached TestFlight and why the confirm step timed out at 10 minutes. Verify: the build is read in App Store Connect and the cause is written here; the confirm step is fixed or its wait raised.
   - Read 2026-12-10 (plan cleanup, App Store Connect builds for app 6825053435): the cause is the wait, not a lost upload. Build 20261209.160213 (1.138.0) is in App Store Connect, VALID, uploaded 2026-12-09T16:40:59Z, about 19 minutes after altool reported UPLOAD SUCCEEDED (16:21Z). The same step also failed release-dino.yml run 48652765599 (2026-12-10T21:33:54Z, head 99b06059): build 20261210.213831 (1.138.4) is VALID, uploaded 2026-12-10T22:17:14Z, 15 s after the 600 s wait (22:06:51Z to 22:16:59Z) gave up. Fix: raise `WAIT_SECONDS` (600, `.github/scripts/asc-confirm-build.mjs` line 20) to about 1800, and its test.
2. [ ] Slice 561 merged (PR #1736) after commit 3f75d8319 rewrote the "Check the pack clips played" step of `dinoreader-ios-sim.yml`; no simulator run since. Rerun it. Verify: a `dinoreader-ios-sim.yml` run on main, conclusion success, with that step green.
3. [ ] Slice 561 review skips: "flows depend on batch order" (skipped as a repeat four times) and medium-5 #1 (the three back-cover screenshots are never kept, so the new `screenshot-frames.json` rows point at nothing). Verify: the flows run in any order, and every `screenshot-frames.json` row points at a kept screenshot.

**Done when** each item is ticked with a run.
