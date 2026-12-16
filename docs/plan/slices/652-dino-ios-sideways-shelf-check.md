### Slice 652 — Dino iOS: the sideways shelf check passes

**Product:** Dino

*Status: Built 2026-12-15 (flow changes only), merged as PR #2059 (951376934). The shelf and reorder-pan flows passed on the iOS simulator in run 49627710704; the Record flow still fails after its intro and is handed to Slice 651.*

`ios-landscape-shelf` failed in runs 49440974697 and 49450801677 (133 s; in the second, the tap on the "Open" dialog found no element, a flow fault because the flow still uses `openLink`).

## Work items

- [x] 1. Replace `openLink` by launch arguments in the shelf, Record and reorder-pan flows. Verify: each flow's hooks run with no "Open" dialog.
- [x] 2. Rerun the shelf flow; fix what it then shows. Verify: PASS with the markers book sheet `card=False` and `card=True width=580`.

**Touches:** `.maestro/dino/ios-landscape-shelf.yaml`, `ios-landscape-record.yaml`, `ios-shelf-reorder-pan.yaml`

## Changed while building

- Item 1: the shelf, Record and reorder-pan flows (and no other flow) now pass their hooks as launch arguments (`launchApp` `arguments: cmd: ...`): no `openLink`, no "Open in Dino?" tap. One exception: `shelf-reorder-move` in `ios-shelf-reorder-pan.yaml` stays `openLink` plus the Open tap. It needs the open reorder mode, one launch carries one hook, and a restart closes the mode (grown-up mode is only in memory); removing it needs app code outside this slice's Touches. The sideways shelf flow also turns upright, then sideways again, after its restart so the second turn is a real one.
- Item 1 for the Record flow is met: no `openLink`, no Open dialog; the flow reaches the intro and taps Start.
- Item 2: run 49627710704 (head 79b69ea21): `ios-landscape-shelf` PASS (357 s) and `ios-shelf-reorder-pan` PASS (248 s). The log has `[Landscape] book sheet card=False`, `[Landscape] book sheet card=True width=580`, `layout=rail` and `railWidth=250`; 0 crash reports. Earlier failure cause (likely, unproven): in run 49618240530 the shelf flow's first `StoryTile` wait ran out its 300 s as the first flow after the Maestro driver warm-up; in the next run it passed as the second flow of the batch. The old `openLink` "Open" dialog failure is gone.
- Limit: no marker is specific to the corner, so the live switch into the corner while sideways is not proven apart from the kids' shelf's `layout=rail` / `railWidth=250` (logged before the restart).
- Checks: `tools/emulator/lint-flows.ps1` exit 0 (248 flows, 0 findings); `check-no-new-artifacts.mjs` exit 0.

## Hand-over to Slice 651

`ios-landscape-record` still fails in run 49627710704: after the intro turns back to portrait, two taps on `RecordIntroStart` do not open the Record page (`RecordPageWords` never shows, `RecordIntroStart` is still enabled, no `[Record]` line reaches the iOS log). Likely `RecordIntroPage.cs` `StartAsync` / `BusyGuard` or the navigation (unproven). This is not part of this slice; Slice 651 (`docs/plan/slices/651-dino-ios-record-intro-does-not-leave.md`) owns it.

## Review

- review read: D:/ReadTheStupidText-worktrees/reviews/652-high.md findings 5/5 "shelf-reorder-move still goes by openLink"
- review read: D:/ReadTheStupidText-worktrees/reviews/652-medium.md findings 3/3 "LIMIT header says"
- review read: D:/ReadTheStupidText-worktrees/reviews/652-medium-2.md findings 3/3 "The 90 s wait cannot recover a tap"
- 0 important findings in each of the three passes. Small findings, listed and not fixed except where noted: the stale LIMIT header in the Record flow (fixed); the lone `shelf-reorder-move` `openLink` (recorded above); no corner-specific marker for the live switch into the corner while sideways (a limit, recorded above). The other small findings (retry only covers one lost tap, header wording, no settle check after the PORTRAIT turn) were listed only.

#### From review

*From review:* no findings skipped (small findings listed above, none of them important).

#### Not yet verified

- [phone] `ios-landscape-record` passes on the iOS simulator once Slice 651 fixes the intro Start (this slice only removed its `openLink`).
