### Slice 561 — Dino: the iOS checks that need no real iPhone run on the simulator
**Product:** Dino

*Planned 2026-12-09. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner. iOS only by nature: it moves iOS checks that the Android side already runs by script.*

**Touches:** `.maestro/dino/ios-*.yaml`, `.github/workflows/dinoreader-ios-sim.yml`, `.github/CLAUDE.md`, `docs/plan/notes/2026-12-ios-checks-triage.md` (new)

**Why.** 64 lines in `docs/plan/unverified.md` are tagged `(TestFlight)`: they wait for the owner to sit with an iPhone. Many need no hardware (their own text says "simulator or TestFlight": the pan check at line 532, backup and restore at 878, reading speed at 680, the line reader at 924). The simulator workflow exists (`dinoreader-ios-sim.yml`, hand-run, 90 minutes) but runs one flow, `ios-read-back-reread-background.yaml`.

**Work.**
- [ ] 1. Triage all 64 lines into the note: needs a real iPhone or a store account (microphone recording, real purchases, App Store search pictures), or can run on the simulator. For each simulator line, the existing Android flow it mirrors, if any.
- [ ] 2. `dinoreader-ios-sim.yml` takes a list of flows as input and runs them on one build, so a batch of checks costs one macOS run (read the CI quota rules in `.github/CLAUDE.md` first; report the minutes one batch uses).
- [ ] 3. The first batch end to end: the four checks named above as iOS flows, run, results written in this slice with the run link.
- [ ] 4. The remaining simulator lines from the note, in batches that fit one run each. A check that fails is a bug: it becomes its own slice, named in *Outstanding work*, and its line stays open.
- [ ] 5. List in this slice the `unverified.md` lines that passed (line text and slice number), for the index pass to remove; and the lines that stay for the owner's one sitting.

**Verification.** The workflow run of each batch is green and its log shows every flow's pass marker; the count of `(TestFlight)` lines in `docs/plan/unverified.md` after the index pass equals 64 minus the passed ones.
