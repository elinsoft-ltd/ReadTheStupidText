### Slice 757: Dino: the paired (Duo) setup and tour match the boards (leftovers of Slice 701 part E)

**Product:** Dino

*Built 2026-12-27 (PR #2641): all three items checked on Android and iOS; what is left is under Not yet verified.*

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

## Built (batch 2, PC)

Three CS1061 compile errors on the MAUI heads (`Page.SafeAreaEdges`, `View row`) are fixed in 944f92fb2. `OnboardingShell.Edges.cs` covers ContentPage, Layout, ContentView, Border and ScrollView; elements without the property are left out.

## Tests

- Android Debug build green.
- 48 tests of `OnboardingDemoTests` and `TourWideLayoutTests` pass.
- `test-map.mjs run`: 9 groups, all passed on GitHub (`dinoreader.yml` run 52030906785, `tests.yml` run 52030906932, `shared-windows-tests` run 52026033602 on cd191df, its files unchanged since).

## Device checks

- Android, emulator RTST_Fold8_inner with gesture navigation: items 1-3 pass. With the fold closed the normal inset is back; rows are full width again after the tour; T1 shows 3 whole covers per row, the 4th reachable by swipe. Ending with the real T5 lock tap leaves the right layout (the unlock itself was done by test hook).
- Cosmetic, left: on O3 and O5 the gesture handle slightly overlaps the bottom edge of the picture card.
- iOS, iPad Pro 13-inch simulator in the Duo shape: [setup pass](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52034618940), [tour pass](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52036669811); T1 shows 4 whole tiles, ring clear.
- Known, not from this slice: ending the tour through the test hook (`Testing/TourHook.cs:36-60`) leaves a narrow rail because it asks for no layout pass. Test hook only, same on `origin/main`.
- Covers are blank in the test store on both platforms (cause not checked on Android).

## Review

Findings files, in `D:/ReadTheStupidText-worktrees/reviews/`: `s757-medium.md` (1 important, fixed; 4 small, not fixed), `s757-medium-2.md` (check pass on that fix: 0 important, 3 small, not fixed), `s757-medium-3.md` (on the compile fix: 0 important, 1 small, not fixed).

*From review:* no findings skipped; the one important finding is fixed (`TourSizes` sets `_tourSizes` before the tour columns are placed, so `NarrowTourRows` no longer reads the old page sizes).

- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium.md findings 5/5 "NarrowTourRows reads the page field _sizes"
- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium-2.md findings 3/3 "keeps scroll views of rebuilt rows until RestoreTourRows"
- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium-3.md findings 1/1 "a picture-pane ScrollView now holds mixed Default and None edges on iOS"

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:8 `_bottomKept` keeps strong references to layouts that left the pane's tree while paired, released only on unpair (reviews/s757-medium.md #2)
- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:42 the pane's descendants are read once per Place, so a layout added later keeps the default bottom inset until the next Place; reach not shown (reviews/s757-medium.md #3)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:120 the right room is `pages.Right.Width`, not the grid column's real width, and `_tourNarrowed` keeps scroll views of rebuilt rows (reviews/s757-medium.md #4)
- src/Dino/DinoReader.Core/OnboardingDemo.cs:59 `PipColumns` is public only for tests, and the Pip pixel constants are tied to one bundled picture, so a recropped picture passes unnoticed (reviews/s757-medium.md #5)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:138 `_tourNarrowed` keeps scroll views of rebuilt rows until `RestoreTourRows` (reviews/s757-medium-2.md #1)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:129 the `_tourSizes ?? _sizes` fallback is unreachable and `_tourSizes` is not cleared when the tour ends (reviews/s757-medium-2.md #2)
- src/Dino/DinoReader.Core/TourWideLayout.cs:270 `Math.Floor` of a float division can drop one cover on a room that is mathematically n covers; no shipped width hits it (reviews/s757-medium-2.md #3)
- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:63 unconfirmed: a picture-pane ScrollView now holds mixed Default and None edges on iOS, which might change how top or side insets apply; no wrong behaviour shown (reviews/s757-medium-3.md #1)

#### Not yet verified

- Item 1 on Android with 3-button navigation.
- Item 1 on iOS while turning between paired and unpaired.
- Windows: not run on a device.
