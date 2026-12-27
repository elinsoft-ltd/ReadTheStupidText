### Slice 757: Dino: the paired (Duo) setup and tour match the boards (leftovers of Slice 701 part E)

**Product:** Dino

*Planned 2026-12-26 by the plan cleanup, from the differences recorded in Slice 701 part E.*

**Untried:** none

**Analytics:** none: layout fix of existing screens, no new choice

## Why

The mock wins over the build (`docs/design/dino-reader/2026-12-21-onboarding-redesign/project/`, the `duo_*` boards). Three visible faults were seen on the iPad Pro 13-inch simulator held in the Duo shape (9e087ed70) and left.

## Work

- [ ] 1. The purple picture pane runs to the bottom screen edge on iOS on O1, O2 and O6 (it stops about 24 pt short, a cream strip below it).
- [ ] 2. The tall picture pane on O3 and O5 does not crop Pip half off the left edge.
- [ ] 3. The T1 spotlight ring does not cut the title of the 4th free book.

Android and iOS both; Windows too where the same layout code serves it.

**Touches:** `src/Dino/DinoReader.App/OnboardingShell*.cs`, `src/Dino/DinoReader.App/OnboardingPairedParts.cs`, `src/Dino/DinoReader.App/Tour/*.cs`, `src/Dino/DinoReader.Core/OnboardingLayout.cs`, `src/Dino/DinoReader.Core/TourGeometry.cs`, `tests/Dino/DinoReader.Tests/**`
