# Slice 731: Dino: a sideways swipe on the caption card does not turn the page

**Product:** Dino

*In progress. Planned 2026-12-24, found by the device check of [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md). No outside waits.*

**resume:** nothing is built (2026-12-25). The builder stopped before writing platform code: context7 answered "Monthly quota reached" (20 bonus requests from 2026-12-26), and the global rule allows no library code without that query. Query context7 (MAUI `SwipeGestureRecognizer`, Android `MotionEvent` and `requestDisallowInterceptTouchEvent`, the iOS and Windows gesture APIs), then build from *Findings so far*.

**Untried:** none

**Analytics:** none: the swipe is an existing way to turn the page, made to work where it already should; no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `.maestro/dino/text-card-swipe.yaml` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (under 20 lines), `src/Dino/DinoReader.App/AndroidCardScroll.cs`, `src/Dino/DinoReader.App/CardScroll.cs`, `src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs`, `src/Dino/DinoReader.Core/CaptionDrag.cs` (new)

## What is wrong

On the upright reading page a sideways swipe that starts on the caption card does nothing. The same swipe on the picture turns the page.

- Seen on the S21 (Android), The Gingerbread Man, English, 2026-12-24. The build from before Slice 706 and the build with it behave the same, so it is older than that slice. Pictures and logs: `D:/ReadTheStupidText-worktrees/reviews/s706-device/run3/` (`swipe-pair.png`, `swipe.logcat.txt`) and `run4/` (old and fixed builds, before and after each swipe).
- The code means it to work: `PictureTextPages.cs` adds `PanelSwipe` left and right to the card. The cause is not known. Likely, not checked: the card's scroll area takes the touch before the swipe is recognised.
- iOS and Windows were not tried.

## Findings so far

Read from source on 2026-12-25 (MAUI 11.0.20; AndroidX `NestedScrollView` from androidx-main, not the pinned version). No device run confirms any of it.

- **Android, likely:** the story `Label` has tap spans, so MAUI's gesture listener takes the whole touch at the press; the label has no swipe recogniser, so `PanelSwipe` on the parent `Border` never gets it. `NestedScrollView` also intercepts once vertical drift passes the touch slop, so a slanted swipe would be lost even with recognisers on the label. A level scripted swipe can pass and hide this: the flow needs a slanted swipe too.
- **iOS, unproven:** the `Border` and `ReadingSurface` both have swipe recognisers, so one swipe on the card may turn two pages. Check before and after the fix.
- **Windows, undecided:** the source does not show whether the inner scroll viewer takes the touch first.
- **Direction:** left is always next, right-to-left books included (`ReadingSurface.OnSwiped`, Slice 96).
- **Proposed design:** a pure `CaptionDrag` in `DinoReader.Core` that decides once between sideways and scroll and gives at most one page turn on lift; on Android fed from `AndroidCardScroll.Watch`, which stops the scroll view intercepting once sideways (as `ShelfReorderTiles.cs` does) and ends the settle when a page turns; on iOS only one of the two recognisers turns the page. It needs `AndroidCardScroll.cs`, `CardScroll.cs`, `Platforms/iOS/IosCardScroll.cs` and the new Core file, added to **Touches** above.

## Work items

- [ ] 1. Find why `PanelSwipe` never fires on Android, and whether the same happens on iOS (simulator) and on the Windows head.
- [ ] 2. A sideways swipe that starts on the card turns the page, on Android and iOS alike, the same way and in the same direction as on the picture (right-to-left books included). The upright, stacked and sideways cards all do it.
- [ ] 3. An up or down drag still scrolls the card, a tap on a sentence still starts reading there, and Slice 706's settling still works: a swipe that turned the page leaves no settling scroll behind.
- [ ] 4. A test for whatever decides between a sideways swipe and a scroll, and a flow that swipes on the card and checks the page number.

## Checks

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] S21: swipe left and right on the card and on the picture; slow drag and fling up and down on the card; tap a sentence.
- [ ] iOS simulator: the same swipe flow.
