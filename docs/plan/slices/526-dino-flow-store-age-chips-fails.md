### Slice 526 — Dino: `store-age-chips` cannot scroll to "Jack and the Beanstalk"
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/store-age-chips.yaml`, `src/Dino/DinoReader.App/Testing/FullShelfPlan.cs`, `src/Dino/DinoReader.App/Testing/TestStore.cs`, `src/Dino/DinoReader.App/Testing/TestStore.Books.cs`, `src/Dino/DinoReader.App/StorePage.xaml`, `tools/dino/full-shelf-books.json`

**Why.** Check: `store-age-chips`. Expected: the "6-9" chip shelf shows Jack and the Beanstalk (log `[AgeChips] visible=True bands=2 selected=0`). Seen twice at the same step (run3.log, run9.log): `Scrolling DOWN until "Jack and the Beanstalk" is visible ... FAILED`. `store-age-chips-all-taps` passes on the same build.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Open debug-store-age-chips\ at the failing step: is the book missing from the test store, on another shelf, or below a longer list?
2. Fix the fixture, the flow or the shelf.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
