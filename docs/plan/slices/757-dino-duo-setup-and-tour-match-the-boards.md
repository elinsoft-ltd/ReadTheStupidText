### Slice 757: Dino: the paired (Duo) setup and tour match the boards (leftovers of Slice 701 part E)

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: layout fix of existing screens, no new choice

## Why

The mock wins over the build (`docs/design/dino-reader/2026-12-21-onboarding-redesign/project/`, the `duo_*` boards). Three visible faults were seen on the iPad Pro 13-inch simulator held in the Duo shape (9e087ed70) and left.

## Work

- [x] 1. The purple picture pane runs to the bottom screen edge on iOS on O1, O2 and O6 (it stops about 24 pt short, a cream strip below it).
- [x] 2. The tall picture pane on O3 and O5 does not crop Pip half off the left edge.
- [x] 3. The T1 spotlight ring does not cut the title of the 4th free book.

Android and iOS both; Windows too where the same layout code serves it.

**Touches:** `src/Dino/DinoReader.App/OnboardingShell*.cs`, `src/Dino/DinoReader.App/OnboardingPairedParts.cs`, `src/Dino/DinoReader.App/Tour/*.cs`, `src/Dino/DinoReader.Core/OnboardingLayout.cs`, `src/Dino/DinoReader.Core/TourGeometry.cs`, `tests/Dino/DinoReader.Tests/**`, `src/Dino/DinoReader.App/OnboardingShell.Edges.cs` (new, about 90 lines; covered by the OnboardingShell*.cs glob), `src/Dino/DinoReader.Core/OnboardingDemo.cs` (under 20 lines), `src/Dino/DinoReader.Core/TourWideLayout.cs` (under 20 lines)

## Built (batch 1)

1. `OnboardingShell.Edges.cs`: while the shape is paired the bottom safe-area edge is freed on the page, the layouts above the shell, the shell and every layout of the picture pane; the foot host keeps its default, so its buttons clear the home indicator. Unpaired shapes get back each element's own edges. Side and top edges untouched.
2. `OnboardingDemo.Cover` moves the picture right just enough to keep Pip 16 dp from the left edge; wide frames unchanged.
3. `TourWideLayout.WholeCoversWidth` (room 349.5 gives 316); `StorePage.TourHome.cs` sets each row's scroll view to it while the tour runs and gives the width back (`RestoreTourRows`) when the tour ends or the fold closes.

### Not yet verified

- Item 1 on an iPad Pro 13-inch simulator in the Duo shape (O1, O2, O6): no cream strip under the pane, buttons clear of the home indicator, turning between paired and unpaired; Android's navigation bar likewise.
- Item 2 on O3 and O5: Pip whole in the tall pane.
- Item 3 on the open foldable at T1: three whole covers per row, the ring clear of any cover, the 4th book reachable by scrolling.
