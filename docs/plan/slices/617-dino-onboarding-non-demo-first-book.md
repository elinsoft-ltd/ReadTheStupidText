# Slice 617 — Dino onboarding: a non-demo first book must not skip the listen and voice steps
**Product:** Dino
**Touches:** `src/Dino/DinoReader.App/OnboardingSteps.Route.cs`, `src/Dino/DinoReader.Core/FirstBooks.cs`, `tests/Dino/DinoReader.Tests/**`

*Planned 2026-12-11 by the plan cleanup (split out of Slice 538 item 43).*

Source: Slice 525 follow-up (`docs/plan/slices/525-dino-flow-onboarding-two-languages-fails.md:28`), moved out of Slice 538 item 43.

## Why
A family that unticks the demo book (Pigs) and ticks only a non-demo book first gets no listen step and no voice step: `DemoAsync` returns null at `OnboardingSteps.Route.cs:94` and `MoveOnAsync` ends onboarding.

## Work items
1. [ ] Make onboarding offer the listen and voice steps for the first ticked book whether or not it is the demo (fix in `FirstBooks.PlanContinue` and the route). Verify: a unit test in `DinoReader.Tests` for a plan whose first ticked book is not the demo reaches both steps.
2. [ ] Add the same case to the onboarding flow check, or list it in `unverified.md` as a device check.
