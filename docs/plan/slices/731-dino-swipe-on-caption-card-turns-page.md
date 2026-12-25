# Slice 731: Dino: a sideways swipe on the caption card does not turn the page

**Product:** Dino

*Built 2026-12-25, checked on the S21 (Android); not yet verified on iOS or Windows. Planned 2026-12-24, found by the device check of [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md). No outside waits.*

**Untried:** none

**Analytics:** none: the swipe is an existing way to turn the page, made to work where it already should; no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `.maestro/dino/text-card-swipe.yaml` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LifecycleSubscriptionTests.cs` (under 20 lines), `src/Dino/DinoReader.App/AndroidCardScroll.cs`, `src/Dino/DinoReader.App/CardScroll.cs`, `src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs`, `src/Dino/DinoReader.Core/CaptionDrag.cs` (new)

## What is wrong

On the upright reading page a sideways swipe that starts on the caption card does nothing. The same swipe on the picture turns the page.

- Seen on the S21 (Android), The Gingerbread Man, English, 2026-12-24. The build from before Slice 706 and the build with it behave the same, so it is older than that slice. Pictures and logs: `D:/ReadTheStupidText-worktrees/reviews/s706-device/run3/` (`swipe-pair.png`, `swipe.logcat.txt`) and `run4/` (old and fixed builds, before and after each swipe).
- The code means it to work: `PictureTextPages.cs` adds `PanelSwipe` left and right to the card. The cause is not known. Likely, not checked: the card's scroll area takes the touch before the swipe is recognised.
- iOS and Windows were not tried.

## Findings so far

As of 2026-12-25.

- **Android, confirmed** by a probe on the emulator on the old code: on a level swipe the story `Label` took the touch; on a slanted swipe the scroll view took it. A level scripted swipe alone can hide the second case, so the flow swipes slanted too.
- **iOS, read from MAUI source, not run:** the `Border` and `ReadingSurface` swipes could both fire, so iOS drops the `Border`'s recognisers (`ICardScroll.BorderTakesSwipes`, `CardScroll.cs`).
- **Windows:** behaviour unchanged (`NoCardScroll.WatchSwipe` in `CardScroll.cs` does nothing); not tried.
- **Direction:** left is always next, right-to-left books included (`ReadingSurface.OnSwiped`, Slice 96).
- **Sources:** context7 was not queried, it was out of quota (the owner's wave rule). Read instead: MAUI 11.0.20 source, androidx `NestedScrollView.java`, AOSP `ViewGroup.java`, developer.android.com, Apple's UIKit pages, and the installed `Microsoft.iOS` and `Mono.Android` reference XML.

*Changed while building:*

- `CaptionDrag` (`DinoReader.Core`) decides once between sideways and scroll and gives at most one page turn per lift; left is next, in right-to-left books too.
- Android follows the finger from `AndroidCardScroll.Watch` and holds the scroll view's intercept.
- iOS has its own sideways pan on the card's scroll view, which the scroll's pan waits for.
- The swipe length is 100 on both phones (`CaptionDrag.SwipeLength`: dp on Android, points on iOS).
- A second finger drops the gesture.
- New flow `.maestro/dino/text-card-swipe.yaml`. The test that reads both phones' source for one swipe length is in `LifecycleSubscriptionTests`, a class the `dino-scanners` group already runs, so `.claude/test-map.json` is not edited.

## Work items

- [ ] 1. Find why `PanelSwipe` never fires on Android, and whether the same happens on iOS (simulator) and on the Windows head.
  - Android answered (see *Findings so far*). Left: the iOS simulator and the Windows head, not run.
- [ ] 2. A sideways swipe that starts on the card turns the page, on Android and iOS alike, the same way and in the same direction as on the picture (right-to-left books included). The upright, stacked and sideways cards all do it.
  - Built for both phones; seen on the S21 on the upright and sideways cards. Left: iOS, the stacked card and a right-to-left book, not run.
- [ ] 3. An up or down drag still scrolls the card, a tap on a sentence still starts reading there, and Slice 706's settling still works: a swipe that turned the page leaves no settling scroll behind.
  - On the S21 a slow drag and a fling on the card kept the page, a sentence tap read and the sideways card dragged. Left: iOS, not run; no device result is recorded for a settling scroll left behind by a page turn.
- [x] 4. A test for whatever decides between a sideways swipe and a scroll, and a flow that swipes on the card and checks the page number.

## Checks

- [ ] `node .github/scripts/test-map.mjs run`.
  - Suite run `D:/ReadTheStupidText-worktrees/reviews/s731-tests.md` (head `2cee72f03`): no groups ran there; its record leaves five test groups waiting for the push, which is not a pass.
- [x] S21: swipe left and right on the card and on the picture; slow drag and fling up and down on the card; tap a sentence.
  - 2026-12-25, S21 over USB, build `9429ce9cd28f`: flow `text-card-swipe` PASS (84 s, after two start points were moved onto the card). Scripted checks: level and slanted swipes both ways on the upright card turned one page each, the picture turned both ways, a slow drag and a fling on the card kept the page, a sentence tap read, and the sideways card swiped and dragged.
  - Seen there, not fixed, and not checked whether older: the sideways card showed its last line "me!" cut at the bottom (`D:/ReadTheStupidText-worktrees/reviews/s731-device/sideways.png`).
- [ ] iOS simulator: the same swipe flow.
  - NOT RUN. Maestro's swipe moves nothing on iOS 27.2.

#### From review

- Skipped #2 (`reviews/s731-high.md`): "The open book's right-page words probably have the same dead swipe (older than this change)." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #3 (`reviews/s731-high.md`): "A curved swipe that starts upward turns nothing on the card but turns on the picture." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #4 (`reviews/s731-high.md`): "Unconfirmed: the iOS pan decides from `TranslationInView` inside `ShouldBegin`, never run on iOS." - small finding, not promoted: listed here, not fixed in this PR. The iOS simulator check must see `text-card swipe holds the scroll`.
- Skipped #6 (`reviews/s731-high.md`): "Work item 1's iOS and Windows answer is not recorded." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #1 (`reviews/s731-check.md`): "Unconfirmed: iOS card swipe now needs 100 pt; the picture likely turns on a shorter flick." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #2 (`reviews/s731-check.md`): "A second finger can likely still turn the page through the card's padding or the picture (older than this change)." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #3 (`reviews/s731-check.md`): "With a thumb resting elsewhere, a one-finger card swipe is ignored on Android but turns on iOS." - small finding, not promoted: listed here, not fixed in this PR.
- Skipped #4 (`reviews/s731-check.md`): "No space between the statement and its trailing comment." - small finding, not promoted: listed here, not fixed in this PR.
- Applied #1 (`reviews/s731-high.md`): a second finger on the story text could turn the page without a swipe; it now drops the gesture.
- Applied #5 (`reviews/s731-high.md`): the two phones asked for different swipe lengths; both now use `CaptionDrag.SwipeLength`.
- review read: D:/ReadTheStupidText-worktrees/reviews/s731-high.md findings 6/6 "A second finger on the story text can turn the page without any swipe."
- review read: D:/ReadTheStupidText-worktrees/reviews/s731-check.md findings 4/4 "With a thumb resting elsewhere, a one-finger card swipe is ignored on Android but turns on iOS."

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`:

- A MAUI swipe recogniser around the caption card's words does not hear a swipe on Android: the tap-span `Label` takes the touch, and the scroll view takes a slanted one. A sideways swipe there goes through `ICardScroll.WatchSwipe` and `CaptionDrag`, and is checked with a slanted swipe, not only a level one. (Slice 731: docs/plan/slices/731-dino-swipe-on-caption-card-turns-page.md)

#### Not yet verified

- [owner] iPhone (physical): a level swipe and a slanted swipe on the caption card each turn one page (one turn per swipe), an up or down drag scrolls, a sentence tap reads; try 60-90 pt drags on the picture and on the card (Maestro's swipe moves nothing on iOS 27.2).
- [session] Windows head: a sideways drag on the caption card.
- [phone] The stacked card (a tablet held upright): a sideways swipe on it turns the page.
- [phone] A right-to-left book: a swipe on the card turns in the same direction as on the picture.
- [phone] A real second finger on the card turns nothing.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/ReadingSurface.cs:615 The open book's right-page words probably have the same dead swipe (older than this change). (reviews/s731-high.md #2)
- src/Dino/DinoReader.Core/CaptionDrag.cs:54 A curved swipe that starts upward turns nothing on the card but turns on the picture. (reviews/s731-high.md #3)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:57 Unconfirmed: the iOS pan decides from `TranslationInView` inside `ShouldBegin`, never run on iOS; the iOS simulator check must see `text-card swipe holds the scroll`. (reviews/s731-high.md #4)
- docs/plan/slices/731-dino-swipe-on-caption-card-turns-page.md:33 Work item 1's iOS and Windows answer is not recorded; what is known is now under *Findings so far*, and the iOS simulator and Windows head are still not run. (reviews/s731-high.md #6)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 Unconfirmed: iOS card swipe now needs 100 pt; the picture likely turns on a shorter flick. (reviews/s731-check.md #1)
- src/Dino/DinoReader.App/PictureTextPages.cs:946 A second finger can likely still turn the page through the card's padding or the picture (older than this change). (reviews/s731-check.md #2)
- src/Dino/DinoReader.App/AndroidCardScroll.cs:101 With a thumb resting elsewhere, a one-finger card swipe is ignored on Android but turns on iOS. (reviews/s731-check.md #3)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 No space between the statement and its trailing comment. (reviews/s731-check.md #4)
