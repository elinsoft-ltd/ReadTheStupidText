### Slice 757: Dino: the paired (Duo) setup and tour match the boards (leftovers of Slice 701 part E)

**Product:** Dino

*Built 2026-12-27, merged as PR #2641 (6df818d6a): all three items checked on Android and iOS, the iOS setup flow also after the last fix; what is left is under Not yet verified.*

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
- 85 tests of `OnboardingPairedTests`, `OnboardingDemoTests` and `TourWideLayoutTests` pass.
- `test-map.mjs run` at 42d22fb39: 9 groups, all passed on GitHub (`dinoreader.yml` run 52043781705, `tests.yml` run 52043781766, `shared-windows-tests` run 52026033602 on cd191df, its files unchanged since).

## Device checks

- Android, emulator RTST_Fold8_inner with gesture navigation: items 1-3 pass. With the fold closed the normal inset is back; rows are full width again after the tour; T1 shows 3 whole covers per row, the 4th reachable by swipe. Ending with the real T5 lock tap leaves the right layout (the unlock itself was done by test hook).
- Android again after the last fix (42d22fb39), same emulator, setup flow with 3-button and with gesture navigation: pass. The O3 and O5 cards end 16 dp above the bar or the gesture area, the whole words panel is visible, O1, O2 and O6 still reach the bottom, and every button clears the bar. The tour was not run again (the fix does not touch it).
- iOS, iPad Pro 13-inch simulator in the Duo shape, at 944f92fb2: [setup pass](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52034618940), [tour pass](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52036669811); T1 shows 4 whole tiles, ring clear.
- iOS setup flow after the last fix, iPad Pro 13-inch: pass, queue entry #79 on main 631b6ac73 (holds 6df818d6a), [run 52063041691](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52063041691), 213 s. Screenshots looked at (draft release `ios-sim-shots-dino-52063041691-1`): O1, O2 and O6 reach the bottom edge; O3 and O5 keep one bottom inset, Pip is whole. Entry #75 (run 52055591002) had failed with the iOS "Open in Dino?" sheet on screen; it showed no layout fault.
- Known, not from this slice: ending the tour through the test hook (`Testing/TourHook.cs:36-60`) leaves a narrow rail because it asks for no layout pass. Test hook only, same on `origin/main`.
- Covers are blank in the test store on both platforms (cause not checked on Android).

## Review

Findings files, in `D:/ReadTheStupidText-worktrees/reviews/`: `s757-medium.md` (1 important, fixed; 4 small, not fixed), `s757-medium-2.md` (check pass on that fix: 0 important, 3 small, not fixed), `s757-medium-3.md` (on the compile fix: 0 important, 1 small, not fixed).

The change is over 100 code lines, so its first review should have been `high`; the medium passes were the wrong level. `s757-high.md` (1 important, fixed; 3 small, not fixed) is that pass: O3's words panel stood under a 3-button bar, so the card panes (O3, O5) keep their bottom inset (42d22fb39).

third review: the first reviews ran at medium although the change is over 100 code lines; the high pass found an important fault and its fix needs a check pass

Fixed finding #1 (s757-high.md): src/Dino/DinoReader.App/OnboardingShell.Edges.cs, src/Dino/DinoReader.Core/OnboardingLayout.cs - tests/Dino/DinoReader.Tests/OnboardingPairedTests.cs

`s757-check.md` is the check pass on that fix: 0 important, 1 small, not fixed.

- review read: D:/ReadTheStupidText-worktrees/reviews/s757-high.md findings 4/4 "The bottom inset is freed for every paired picture pane"
- review read: D:/ReadTheStupidText-worktrees/reviews/s757-check.md findings 1/1 "The comment says the picture pane reaches the bottom edge for every paired shape"

*From review:* no findings skipped; the one important finding is fixed (`TourSizes` sets `_tourSizes` before the tour columns are placed, so `NarrowTourRows` no longer reads the old page sizes).

- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium.md findings 5/5 "NarrowTourRows reads the page field _sizes"
- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium-2.md findings 3/3 "keeps scroll views of rebuilt rows until RestoreTourRows"
- review read: D:/ReadTheStupidText-worktrees/reviews/s757-medium-3.md findings 1/1 "a picture-pane ScrollView now holds mixed Default and None edges on iOS"

#### Small review findings (not fixed)

- 10 lines, moved to docs/plan/small-findings.md

#### Not yet verified

- Item 1 on iOS while turning between paired and unpaired.
- Windows: not run on a device.
