# Slice 592 — Dino: iOS release checks left from 2026-12-09
**Product:** Dino

*Planned 2026-12-09 by the feedback loop.*

*Claimed 2026-12-11 by a night run (branch `feat/s592`).*

*Plan cleanup check 2026-12-10 (keep open, nothing built yet):* item 1: run 48342623485 job `testflight-submit-dino` still shows the failed confirm step, but its log has expired (`gh run view --log` returns 1 line), so the cause cannot be read; later release-dino runs 48517948349, 48592076524 and 48661475589 ended success, so the confirm step passed on newer builds. `.github/scripts/asc-confirm-build.mjs` already polls 600 s every 30 s (`WAIT_SECONDS`), unchanged since Slice 354. Item 2: `gh run list --workflow dinoreader-ios-sim.yml` shows no run on `main`; the latest five are workflow_dispatch runs on `fix/s601*` and `feat/s561-3`, all failure (latest 48655769201, 2026-12-10 21:50Z); that is Slice 601's work, not this item. Item 3: the three `ios-back-cover-*` rows exist in `tools/emulator/screenshot-frames.json` (lines 42-44); not checked for a kept screenshot beyond that.

*Plan cleanup check 2026-12-11 (keep open; items 1-3 coded and MERGED, runs still missing):* PR #1883 (`feat/s592`) is MERGED (2026-12-11T18:55:40Z), so "not merged" below is stale; commit dd27337d6 holds the 1800 s wait. Item 1: the first release-dino run after the merge, 48869094023 (main), had its "Confirm App Store Connect received the build" step still running at 20:40Z; read its conclusion (Watch line in the index block), it is not this slice's work to wait for. Item 2: the only `dinoreader-ios-sim.yml` run after the merge, 48853040057 (workflow_dispatch on main, 2026-12-11T18:57Z), FAILED in "Run the flow" (`Assert that id: StoryTile is visible... FAILED`), so there is still no green run on main; the next builder dispatches the full flow list on main and fixes or hands the StoryTile failure (Slice 601 owns the iOS sim flow failures). Item 3: that same run's draft `ios-sim-shots-dino-48853040057-1` holds only `screenshots--step-009-assertCondition-StoryTile.png`, no `ios-back-cover-*.png`, because the run stopped before the back-cover flow; the keep step works, the three files are unproven.

*Built 2026-12-11 (branch `feat/s592`, merged as PR #1883): items 1 and 3 coded, item 2 left for a run on main; no item ticked yet, each needs a real run (see Not yet verified). Fast suite green (`reviews/s592-suite.md`).*

**Touches:** `.github/workflows/dinoreader-ios-sim.yml`, `.github/workflows/release-dino.yml`, `tools/emulator/screenshot-frames.json`, `.github/scripts/asc-confirm-build.mjs`, `.github/scripts/asc-confirm-build.test.mjs`, `.maestro/dino/ios-shelf-titles-follow-story-language.yaml`, `.maestro/dino/ios-back-cover.yaml`

1. [ ] (built, not yet run: tick once a release run's confirm step passes with the 1800 s wait; built 2026-12-11: `WAIT_SECONDS` 600 -> 1800 in `asc-confirm-build.mjs`, test added in `asc-confirm-build.test.mjs`; `testflight-submit-dino` has no `timeout-minutes`, so the 6 h default does not cut the wait) The 15:56Z batch release run 48342623485 (sha b898b6d3f) failed in job `testflight-submit-dino`, step "Confirm App Store Connect received the build", after altool said UPLOAD SUCCEEDED for DinoReader 1.138.0; nobody reported it (the 21:48Z run was green). Check that 1.138.0 reached TestFlight and why the confirm step timed out at 10 minutes. Verify: the build is read in App Store Connect and the cause is written here; the confirm step is fixed or its wait raised.
   - Read 2026-12-10 (plan cleanup, App Store Connect builds for app 6825053435): the cause is the wait, not a lost upload. Build 20261209.160213 (1.138.0) is in App Store Connect, VALID, uploaded 2026-12-09T16:40:59Z, about 19 minutes after altool reported UPLOAD SUCCEEDED (16:21Z). The same step also failed release-dino.yml run 48652765599 (2026-12-10T21:33:54Z, head 99b06059): build 20261210.213831 (1.138.4) is VALID, uploaded 2026-12-10T22:17:14Z, 15 s after the 600 s wait (22:06:51Z to 22:16:59Z) gave up. Fix: raise `WAIT_SECONDS` (600, `.github/scripts/asc-confirm-build.mjs` line 20) to about 1800, and its test.
2. [ ] (left for after the merge: a CI run on main, not run by the builder) Slice 561 merged (PR #1736) after commit 3f75d8319 rewrote the "Check the pack clips played" step of `dinoreader-ios-sim.yml`; no simulator run since. Rerun it. Verify: a `dinoreader-ios-sim.yml` run on main, conclusion success, with that step green.
3. [ ] (code built 2026-12-11, not yet run: `dinoreader-ios-sim.yml` runs every flow with its own `--test-output-dir` and the new step "Keep the flow screenshots" puts the PNGs (`ios-back-cover-en|fa|ja`) in the draft release `ios-sim-shots-dino-<run id>-<attempt>`; `ios-shelf-titles-follow-story-language.yaml` now sets English itself at its start, so it no longer depends on batch order; the other flows already restore or set English; open until a run shows the three files in the draft) Slice 561 review skips: "flows depend on batch order" (skipped as a repeat four times) and medium-5 #1 (the three back-cover screenshots are never kept, so the new `screenshot-frames.json` rows point at nothing). Verify: the flows run in any order, and every `screenshot-frames.json` row points at a kept screenshot.

**Done when** each item is ticked with a run.

*Changed while building:* Touches widened beyond the planned files: the confirm script and its test (item 1), and the shelf-titles and back-cover Maestro flows (item 3), which now set English themselves at their start so they no longer depend on batch order. Item 3 puts each flow's output in its own `--test-output-dir` and the new step "Keep the flow screenshots" uploads the PNGs to the draft release `ios-sim-shots-dino-<run id>-<attempt>`.

#### From review

- review read: `reviews/s592-high.md` findings 7/7 "assets are uploaded flat by bare file name"
- review read: `reviews/s592-medium.md` findings 3/3 "Any flow that runs after ios-back-cover deletes its PNGs"
- High #1, #2, #3 and #7 fixed (screenshots also searched in the working directory, back-cover flow sets English itself, screenshot step no longer fails the job on an API error, item 1 left unticked until a run). Medium #1 and #2 fixed (the `rm` runs once before the loop; duplicate asset names no longer lose the upload).
- Skipped #4 (`reviews/s592-high.md`): "assets are uploaded flat by bare file name" - nit; reconstructed (the fixer's reason was not recorded in the brief).
- Skipped #5 (`reviews/s592-high.md`): "drafts pile up, never deleted" - nit; reconstructed (the fixer's reason was not recorded in the brief).
- Skipped #6 (`reviews/s592-high.md`): "test checks only the constant" - nit; reconstructed (the fixer's reason was not recorded in the brief).
- Skipped #3 (`reviews/s592-medium.md`): "A draft release is made for every run with any PNG (including Maestro failure shots), and none is ever cleaned up, so drafts pile up." - nit; failure shots in the draft help diagnosis and the slice asks for one draft per run.

#### Not yet verified

- [session] Item 1: a `release-dino.yml` run whose "Confirm App Store Connect received the build" step passes with the 1800 s wait (builds were listed 15-19 minutes after upload).
- [chrome] Item 2: a `dinoreader-ios-sim.yml` run on `main` after the merge, conclusion success, "Check the pack clips played" step green.
- [chrome] Item 3: the draft release `ios-sim-shots-dino-<run id>-<attempt>` of that same run holds `ios-back-cover-en.png`, `ios-back-cover-fa.png` and `ios-back-cover-ja.png`.
