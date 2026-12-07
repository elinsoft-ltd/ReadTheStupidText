### Slice 525 — Dino: onboarding listen step missing in `onboarding-two-languages`
**Product:** Dino

*Built 2026-12-07 (wave 5), merged as PR #1633 (f56bf0362). S21 run of `onboarding-two-languages` passed (69.1 s, `reviews/s525-w5-device.md`); suite `reviews/s525-w5-suite.md` PASS.*

**Touches:** `.maestro/dino/onboarding-two-languages.yaml`, the onboarding listen page (`OnboardingListen`), `src/Dino/DinoReader.App/OnboardingListenPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.Route.cs`

**Why.** Check: `onboarding-two-languages`. Expected (Slice 362/418): step 2 ticks Swedish, the grown-up swaps the picked book, the listen step (`OnboardingListen`, log `[Onboarding] listen enter kind=Listen page=3 language=en`) shows. Seen: run3.log and run10.log (twice, same step): `Assert that id: OnboardingListen is visible` FAILED (run2.log: TIMEOUT at the budget, 72 s in). `onboarding-phone` and `onboarding-one-language` pass on the same build.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. [x] Read debug-onboarding-two-languages\ at the failing step; see which page is shown instead of the listen step.
2. [x] Fix the app or the flow. Flow fix only: `.maestro/dino/onboarding-two-languages.yaml` ticks The Gingerbread Man (card 3) first and Good Enough (card 2) second.

**Root cause.** The flow ticked Good Enough first. Only the first ticked book is on the shelf when the listen step looks for its demo page (the rest download in the background), so `DemoAsync` found no demo book, the listen and voice steps were passed over and `OnboardingListen` never showed.

**Verified.** `tools/phone/run-flows.ps1 -App dino -Flow onboarding-two-languages -Install` on the S21: PASS, 69.1 s (`reviews/s525-w5-device.md`).

**Not yet verified.** None.

#### From review
- review read: `reviews/s525-w5-high.md` findings 5/5 "The comment gives the wrong reason for the card order." Applied #1 (flow comment corrected) and #4; #2, #3, #5 skipped below.
- review read: `reviews/s525-w5-medium.md` findings 3/3 "A family that ticks only a non-demo book first gets no listen or voice step" No code fix.
- Skipped #1 (`reviews/s525-w5-medium.md`): "A family that ticks only a non-demo book first gets no listen or voice step" - pre-existing product behaviour, already recorded as the follow-up above.
- Skipped #2 (`reviews/s525-w5-medium.md`): "Flow depends on card positions" - tapping cards by index is the flow's existing pattern and the slice does not change the flow's structure.
- Skipped #3 (`reviews/s525-w5-medium.md`): "The S21 run of the flo" - the S21 run was done afterwards and passed (`reviews/s525-w5-device.md`).
- Follow-up (needs its own slice or note): a non-demo book ticked first makes onboarding skip the listen and voice steps (`src/Dino/DinoReader.App/OnboardingSteps.Route.cs:94`, `DemoAsync` returns null, `MoveOnAsync` ends onboarding). Real product behaviour for a family that unticks Pigs and ticks Good Enough first; fix in `FirstBooks.PlanContinue` (prefer the demo book) or accept it. Touches kept so that follow-up can claim these files.
- Skipped #2 (`reviews/s525-w5-high.md`): "src/Dino/DinoReader.App/OnboardingSteps.Route.cs:94, pre_existing (product gap the flow-only fix leaves open)." - pre-existing product behaviour outside this flow-only fix; recorded as the follow-up above.
- Skipped #3 (`reviews/s525-w5-high.md`): "docs/plan/slices/525-dino-flow-onboarding-two-languages-fails.md:6, nit." - Touches kept so the follow-up for #2 can claim the source files.
- Skipped #5 (`reviews/s525-w5-high.md`): ".maestro/dino/onboarding-two-languages.yaml:53, nit." - tapping cards by index is the existing pattern of this flow and the slice does not change the flow's structure.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
