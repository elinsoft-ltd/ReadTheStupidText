### Slice 526 — Dino: `store-age-chips` cannot scroll to "Jack and the Beanstalk"
**Product:** Dino

*Built 2026-12-07, merged as PR #1625 (65dca939d; [skip ci] batch merge, not live until a later release without the marker), verified on the S21 Debug build 2026-12-07. No unverified.md lines to remove: the S21 check was recorded under Verified, not as a Not yet verified line.*

**Touches:** `.maestro/dino/store-age-chips.yaml`, `docs/plan/slices/526-dino-flow-store-age-chips-fails.md`

**Why.** Check: `store-age-chips`. Expected: the "6-9" chip shelf shows Jack and the Beanstalk (log `[AgeChips] visible=True bands=2 selected=0`). Seen twice at the same step (run3.log, run9.log): `Scrolling DOWN until "Jack and the Beanstalk" is visible ... FAILED`. `store-age-chips-all-taps` passes on the same build.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Open debug-store-age-chips\ at the failing step: is the book missing from the test store, on another shelf, or below a longer list?
2. Fix the fixture, the flow or the shelf.

**Built (2026-12-07).** Findings: the debug folder holds only maestro.log (screenshots purged), so the cause is read from the log and the code. Live data is fine (`GET /api/stories`: Jack and the Beanstalk is ageMin 6, ageMax 8; the 6-9 shelf has 6 books, Jack second after "Good Enough"); `FullShelfPlan` is not used by this flow (it reads the live list only). Cause (read from the log and code; the passing S21 run below confirms the fix): the age chips sit outside the CollectionView, so the flow's "scroll UP until 1-5 is visible" never scrolled the list; after scrolling the long 1-5 list down to Freddy, tapping 6-9 left the short list at that offset, Jack was above the screen and `scrollUntilVisible` only scrolls DOWN. Fix: `.maestro/dino/store-age-chips.yaml` now taps 6-9 first (list at the top), then 1-5 (Freddy is further down the longer list), then All ages; no code or fixture change.

**Verified (2026-12-07).** run-checks PASS (`reviews/s526-suite.md`). S21 R3CR30FQT0V, `tools/phone/run-flows.ps1 -App dino`, exit 0, 184 s: PASS `store-age-chips` (68.4 s) and PASS `store-age-chips-all-taps` (114.4 s) (`reviews/s526-device.md`). Nothing left unverified.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass. Met: both flows passed on the S21 (see *Verified*).

#### From review

- review read: `reviews/s526-high.md` findings 7/7 "Fix rests on a cause the slice calls "likely, not proven"."
- review read: `reviews/s526-medium.md` findings 5/5 "assertNotVisible Jack under 1-5 runs after scrolling the list down to Freddy."
- review read: `reviews/s526-check.md` findings 1/1 "lists skipped medium #2-#5 but not the fixed medium #1"
- Fixed #4 (`reviews/s526-high.md`): stale comment moved above the first `scrollUntilVisible` and wrapped; the flow comment now says not to add a scroll before a chip tap.
- Fixed #5 (`reviews/s526-high.md`): Touches set to the flow YAML plus this slice file.
- Fixed #6 (`reviews/s526-high.md`): the S21 check was recorded as a [phone] line while unrun; it ran and passed, so it is now under *Verified*.
- Fixed #1 (`reviews/s526-medium.md`): `assertNotVisible` for Jack under 1-5 now runs right after tapping 1-5, before the scroll (after the scroll he is above the screen and the check could never fail).
- Fixed #1 (`reviews/s526-check.md`): the fixed medium #1 is now listed here so nobody moves the assert back below the scroll.
- Skipped #1 (`reviews/s526-high.md`): "Fix rests on a cause the slice calls "likely, not proven"." - the S21 device run proved it: `store-age-chips` passed (`reviews/s526-device.md`).
- Skipped #2 (`reviews/s526-high.md`): "Order works only through data/layout coincidence (retained offset after 6-9 must leave Freddy, row 7 of 12 on 1-5, below the screen)." - the flow follows today's live data on purpose and its header says so; the flow comment now also says not to add a scroll before a chip tap.
- Skipped #3 (`reviews/s526-high.md`): "The risky long-list to short-list transition (offset beyond new content, the 9-12 crash class) is no longer exercised; the old order did it." - `store-age-chips-all-taps` still covers the transition.
- Skipped #7 (`reviews/s526-high.md`): "Final `extendedWaitUntil visible: "1–5"` after All ages passes even if All ages does nothing (chip is always visible)." - pre-existing, outside this slice's cause.
- Skipped #2 (`reviews/s526-medium.md`): ".maestro/dino/store-age-chips.yaml:44, nit (repeat of high #2)." - repeat of high #2: the flow follows today's live data on purpose.
- Skipped #3 (`reviews/s526-medium.md`): ".maestro/dino/store-age-chips.yaml:1, nit (repeat of high #3)." - repeat of high #3: `store-age-chips-all-taps` covers the transition.
- Skipped #4 (`reviews/s526-medium.md`): ".maestro/dino/store-age-chips.yaml:56, pre-existing (repeat of high #7)." - pre-existing, repeat of high #7.
- Skipped #5 (`reviews/s526-medium.md`): "docs/plan/slices/526-dino-flow-store-age-chips-fails.md:20, nit." - the S21 run has since passed (`reviews/s526-device.md`), so Done-when is met.
