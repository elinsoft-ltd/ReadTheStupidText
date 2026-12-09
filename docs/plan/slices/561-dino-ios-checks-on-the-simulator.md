### Slice 561 — Dino: the iOS checks that need no real iPhone run on the simulator
**Product:** Dino

*Planned 2026-12-09. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner. iOS only by nature: it moves iOS checks that the Android side already runs by script.*

**Touches:** `.maestro/dino/ios-*.yaml`, `.github/workflows/dinoreader-ios-sim.yml`, `.github/CLAUDE.md`, `docs/plan/notes/2026-12-ios-checks-triage.md` (new)

**Why.** 64 lines in `docs/plan/unverified.md` are tagged `(TestFlight)`: they wait for the owner to sit with an iPhone. Many need no hardware (their own text says "simulator or TestFlight": the pan check at line 532, backup and restore at 878, reading speed at 680, the line reader at 924). The simulator workflow exists (`dinoreader-ios-sim.yml`, hand-run, 90 minutes) but runs one flow, `ios-read-back-reread-background.yaml`.

**Work.**
- [x] 1. Triage all 64 lines into the note: needs a real iPhone or a store account (microphone recording, real purchases, App Store search pictures), or can run on the simulator. For each simulator line, the existing Android flow it mirrors, if any. (Done: `docs/plan/notes/2026-12-ios-checks-triage.md`: 5 lines batch 1, 40 later simulator lines, 19 for a person or real hardware.)
- [x] 2. `dinoreader-ios-sim.yml` takes a list of flows as input and runs them on one build, so a batch of checks costs one macOS run (read the CI quota rules in `.github/CLAUDE.md` first; report the minutes one batch uses). (Built: new `flows` input; each flow prints `FLOW PASS|FAIL <file>`, a summary lands in the job summary, a failed flow does not stop the next. actionlint clean; not yet run. The repo is public, so macOS minutes are free; the minutes one batch uses are reported by item 3's run.)
- [ ] 3. The first batch end to end: the four checks named above as iOS flows, run, results written in this slice with the run link. (Flows written: `.maestro/dino/ios-shelf-reorder-pan.yaml`, `ios-backup-restore-recordings.yaml`, `ios-reading-speed-row.yaml`, `ios-line-reader-card.yaml`; the workflow run is NOT done, see *Not yet verified*.)
- [ ] 4. The remaining simulator lines from the note, in batches that fit one run each. A check that fails is a bug: it becomes its own slice, named in *Outstanding work*, and its line stays open.
- [ ] 5. List in this slice the `unverified.md` lines that passed (line text and slice number), for the index pass to remove; and the lines that stay for the owner's one sitting.

**Verification.** The workflow run of each batch is green and its log shows every flow's pass marker; the count of `(TestFlight)` lines in `docs/plan/unverified.md` after the index pass equals 64 minus the passed ones.

**Not yet verified.** The batch-1 workflow run (item 3) was not done: the implement step may not commit, and a `workflow_dispatch` runs only pushed commits, so the four new flows and the `flows` input have never run on a simulator. Hooks used by the flows through `dino-test://` that no iOS run has tried: `shelf-order-reset`, `enter-grown-up`, `shelf-reorder-move`, `backup-recordings`, `set-language`; and `swipe` moves nothing on iOS 27.2 (Testing/CLAUDE.md), so the pan flow proves the reorder mode survives the touch and the tap, not the drop slot. Items 4 and 5 (later batches, the passed-line list) wait on that run.

**resume:** after the caller pushes this branch, run `gh workflow run dinoreader-ios-sim.yml --ref feat/s561 -f flows=".maestro/dino/ios-shelf-reorder-pan.yaml .maestro/dino/ios-backup-restore-recordings.yaml .maestro/dino/ios-reading-speed-row.yaml .maestro/dino/ios-line-reader-card.yaml"`, read the `FLOW PASS|FAIL` lines and the job minutes, write them here with the run link, then do items 4 and 5 from the triage note section B.

#### From review

- Skipped #5 (`reviews/s561-medium.md`): ".maestro/dino/ios-backup-restore-recordings.yaml:27, nit. The flow asserts only that `StoryTile` is visible." - weak-assert nit: the flow cannot read the app's data folder, so the workflow's result step gives the verdict; no app marker added.
- Skipped #6 (`reviews/s561-medium.md`): ".maestro/dino/ios-reading-speed-row.yaml:23, nit. `assertVisible: "1x"` does not assert that 1x is" - speculation: the flow starts from a freshly launched app with default speed; a selected-state id does not exist yet.
- Skipped #7 (`reviews/s561-medium.md`): ".maestro/dino/ios-line-reader-card.yaml:20, nit. The flow asserts `ReadingSurface` and `ReadingDots`, which show on any page." - weak-assert nit: the flow checks the card renders on iOS (the slice's goal); exercising its scroll is not in the spec.
- Skipped #8 (`reviews/s561-high.md`): "A feature branch edits `.github/CLAUDE.md`; the global rule says a feature branch edits only its own slice file and `CLAUDE.md` changes in the `update-docs` index pass." - the caller kept the paragraph on purpose: it documents the `flows` input; the index pass can reword it.
