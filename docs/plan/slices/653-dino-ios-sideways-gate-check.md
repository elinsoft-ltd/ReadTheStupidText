### Slice 653 — Dino iOS: the sideways gate check passes

**Product:** Dino

*Status: built 2026-12-15 (Slice 561 batch 12, item 11 of its new-slices list); verified on the iOS simulator in run 49475493693, merged as PR #2058 (93fd084e2).*

`ios-landscape-gate` failed in runs 49440974697 and 49450801677 (364 s, `StoryTile` not visible, cause not read).

## Work items

- [x] 1. Read the run's log and shots, find the cause, fix the flow or the app (Android too if the app). Verify: PASS with the gate `Sheet` and `ShortCard` markers.

**Touches:** `.maestro/dino/ios-landscape-gate.yaml`

## Changed while building

- **Cause:** a flow bug, not the app. A leftover iOS "Open in Dino?" alert, left by the batch's earlier shelf flow, hid the shelf, so `StoryTile` never showed. Android is unaffected.
- **Fix:** a conditional `Cancel` tap at the start of `.maestro/dino/ios-landscape-gate.yaml` (after `launchApp`, before the `StoryTile` wait). `GatePage.xaml` was not changed.
- **Verified:** run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/49475493693 (commit 5eb615dfd): `ios-landscape-gate` FLOW PASS in 134 s. The markers `[Landscape] gate mode=ShortCard step=hold cardWidth=470` (sideways) and `mode=Sheet step=hold cardWidth=0` (upright) were read, twice. The shot shows one centred card with the ring beside "For grown-ups", the heading and Cancel.

## From review

review read: D:/ReadTheStupidText-worktrees/reviews/653-high.md findings 3/3 "the header's "Never run past the shelf" goes stale with the first passing run."
review read: D:/ReadTheStupidText-worktrees/reviews/653-medium.md findings 3/3 "the new step checks for the alert once and cancels once."
review read: D:/ReadTheStupidText-worktrees/reviews/653-check.md findings 3/3 "An alert that appears 1-2 s later would be missed and the shelf wait would time out."

All three passes (high, medium, check): 0 important, 3 small each.

- Applied: the stale header line (high #2, medium #3).
- Skipped #1 (`reviews/653-high.md`): "does not turn the simulator upright first" - small, not fixed per the gate; the verify run passed without it. Reason written by update-docs from the brief ("others skipped as small"), reconstructed.
- Skipped #3 (`reviews/653-high.md`): "can leave the "Open in Dino?" alert up" - small, and in `ios-landscape-shelf.yaml`, outside this slice; see the finding under *Not yet planned* below.
- Skipped #1 (`reviews/653-medium.md`): "checks for the alert once and cancels once" - small, not fixed per the gate; the verify run passed with the single dismissal. Reconstructed.
- Skipped #2 (`reviews/653-medium.md`): "other iOS flows still wait for" the shelf with no alert guard - small, other files than this slice's. Reconstructed.
- Skipped #1 (`reviews/653-check.md`): "An alert that appears 1-2 s later would be missed" - small, not fixed per the gate. Reconstructed.
- Skipped #2 (`reviews/653-check.md`): "matches by text only" - small, not fixed per the gate. Reconstructed.
- No change asked: #3 (`reviews/653-check.md`): "No change needed; the comment is accurate."

## Not yet planned (found outside this slice)

- `ios-landscape-shelf.yaml` failed in the same run 49475493693 at its "Run flow when Open in… visible" step: `Tap on "Open"` failed after the `dino-test://enter-grown-up` link (log line 1412). This is not this slice's flow. Done in Slice 652 (run 49627710704 passed the shelf flow, merged #2059; feedback loop 2026-12-15-1837); no new slice is needed.
