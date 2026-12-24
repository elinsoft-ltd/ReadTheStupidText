# Slice 731: Dino: a sideways swipe on the caption card does not turn the page

**Product:** Dino

*Planned 2026-12-24, found by the device check of [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md). No outside waits.*

**Untried:** none

**Analytics:** none: the swipe is an existing way to turn the page, made to work where it already should; no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `.maestro/dino/text-card-swipe.yaml` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (under 20 lines)

## What is wrong

On the upright reading page a sideways swipe that starts on the caption card does nothing. The same swipe on the picture turns the page.

- Seen on the S21 (Android), The Gingerbread Man, English, 2026-12-24. The build from before Slice 706 and the build with it behave the same, so it is older than that slice. Pictures and logs: `D:/ReadTheStupidText-worktrees/reviews/s706-device/run3/` (`swipe-pair.png`, `swipe.logcat.txt`) and `run4/` (old and fixed builds, before and after each swipe).
- The code means it to work: `PictureTextPages.cs` adds `PanelSwipe` left and right to the card. The cause is not known. Likely, not checked: the card's scroll area takes the touch before the swipe is recognised.
- iOS and Windows were not tried.

## Work items

- [ ] 1. Find why `PanelSwipe` never fires on Android, and whether the same happens on iOS (simulator) and on the Windows head.
- [ ] 2. A sideways swipe that starts on the card turns the page, on Android and iOS alike, the same way and in the same direction as on the picture (right-to-left books included). The upright, stacked and sideways cards all do it.
- [ ] 3. An up or down drag still scrolls the card, a tap on a sentence still starts reading there, and Slice 706's settling still works: a swipe that turned the page leaves no settling scroll behind.
- [ ] 4. A test for whatever decides between a sideways swipe and a scroll, and a flow that swipes on the card and checks the page number.

## Checks

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] S21: swipe left and right on the card and on the picture; slow drag and fling up and down on the card; tap a sentence.
- [ ] iOS simulator: the same swipe flow.
