### Slice 525 — Dino: onboarding listen step missing in `onboarding-two-languages`
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/onboarding-two-languages.yaml`, the onboarding listen page (`OnboardingListen`), `src/Dino/DinoReader.App/OnboardingListenPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.Route.cs`

**Why.** Check: `onboarding-two-languages`. Expected (Slice 362/418): step 2 ticks Swedish, the grown-up swaps the picked book, the listen step (`OnboardingListen`, log `[Onboarding] listen enter kind=Listen page=3 language=en`) shows. Seen: run3.log and run10.log (twice, same step): `Assert that id: OnboardingListen is visible` FAILED (run2.log: TIMEOUT at the budget, 72 s in). `onboarding-phone` and `onboarding-one-language` pass on the same build.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Read debug-onboarding-two-languages\ at the failing step; see which page is shown instead of the listen step.
2. Fix the app or the flow.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
