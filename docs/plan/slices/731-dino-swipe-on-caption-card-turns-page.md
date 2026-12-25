# Slice 731: Dino: a sideways swipe on the caption card does not turn the page

**Product:** Dino

*Built 2026-12-25, merged as PR #2528 (4d5f34150), checked on the S21 (Android) and, for the card swipe, on an iPhone simulator; not yet verified on a real iPhone or Windows. Planned 2026-12-24, found by the device check of [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md). No outside waits.*

**Untried:** none

**Analytics:** none: the swipe is an existing way to turn the page, made to work where it already should; no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `.maestro/dino/text-card-swipe.yaml` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LifecycleSubscriptionTests.cs` (under 20 lines), `src/Dino/DinoReader.App/AndroidCardScroll.cs`, `src/Dino/DinoReader.App/CardScroll.cs`, `src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs`, `src/Dino/DinoReader.Core/CaptionDrag.cs` (new)

## What is wrong

On the upright reading page a sideways swipe that starts on the caption card does nothing. The same swipe on the picture turns the page.

- Seen on the S21 (Android), The Gingerbread Man, English, 2026-12-24. The build from before Slice 706 and the build with it behave the same, so it is older than that slice. Pictures and logs: `D:/ReadTheStupidText-worktrees/reviews/s706-device/run3/` (`swipe-pair.png`, `swipe.logcat.txt`) and `run4/` (old and fixed builds, before and after each swipe).
- The code means it to work: `PictureTextPages.cs` adds `PanelSwipe` left and right to the card. The cause is not known. Likely, not checked: the card's scroll area takes the touch before the swipe is recognised.
- iOS and Windows were not tried when this was planned; for the iOS simulator run after the merge see *Checks*.

## Findings so far

As of 2026-12-25.

- **Android, confirmed** by a probe on the emulator on the old code: on a level swipe the story `Label` took the touch; on a slanted swipe the scroll view took it. A level scripted swipe alone can hide the second case, so the flow swipes slanted too.
- **iOS, read from MAUI source, not run:** the `Border` and `ReadingSurface` swipes could both fire, so iOS drops the `Border`'s recognisers (`ICardScroll.BorderTakesSwipes`, `CardScroll.cs`).
- **iOS simulator, run 2026-12-25 on the built code** (see *Checks*): the card swipe turned one page. It does not say whether iOS had the fault before the change.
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
  - Android answered (see *Findings so far*). Left: whether iOS had the fault before the change (the 2026-12-25 simulator run was on the built code) and the Windows head, not run.
- [ ] 2. A sideways swipe that starts on the card turns the page, on Android and iOS alike, the same way and in the same direction as on the picture (right-to-left books included). The upright, stacked and sideways cards all do it.
  - Built for both phones; seen on the S21 on the upright and sideways cards, and on the iPhone simulator on the caption card (level and slanted, both ways). Left: a real iPhone, the stacked card and a right-to-left book, not run.
- [ ] 3. An up or down drag still scrolls the card, a tap on a sentence still starts reading there, and Slice 706's settling still works: a swipe that turned the page leaves no settling scroll behind.
  - On the S21 a slow drag and a fling on the card kept the page, a sentence tap read and the sideways card dragged. On the iPhone simulator up and down drags kept the page (weak: the card had nothing to scroll). Left: on iOS a sentence tap and a card that scrolls, not run; no device result is recorded for a settling scroll left behind by a page turn.
- [x] 4. A test for whatever decides between a sideways swipe and a scroll, and a flow that swipes on the card and checks the page number.

## Checks

- [ ] `node .github/scripts/test-map.mjs run`.
  - Suite run `D:/ReadTheStupidText-worktrees/reviews/s731-tests.md` (head `2cee72f03`): no groups ran there; its record leaves five test groups waiting for the push, which is not a pass.
- [x] S21: swipe left and right on the card and on the picture; slow drag and fling up and down on the card; tap a sentence.
  - 2026-12-25, S21 over USB, build `9429ce9cd28f`: flow `text-card-swipe` PASS (84 s, after two start points were moved onto the card). Scripted checks: level and slanted swipes both ways on the upright card turned one page each, the picture turned both ways, a slow drag and a fling on the card kept the page, a sentence tap read, and the sideways card swiped and dragged.
  - Seen there, not fixed, and not checked whether older: the sideways card showed its last line "me!" cut at the bottom (`D:/ReadTheStupidText-worktrees/reviews/s731-device/sideways.png`).
- [ ] iOS simulator: the same swipe flow.
  - 2026-12-25, iPhone simulator, iOS 27.2: [run 51804350929](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51804350929), branch `chore/ios-caption-swipe`, flow `.maestro/dino/ios-text-card-swipe.yaml` (not merged). Card swipes, level and slanted, both ways, turned exactly one page and stayed in the book. Up and down drags kept the page (weak: the card had nothing to scroll).
  - Left: the `[Reading] text-card swipe` log lines were not obtained, so `text-card swipe holds the scroll` has not been seen. A tap, a scrolling card and the drag length stay for a real iPhone.
  - Maestro's swipe did move pages on iOS 27.2 in this run; the earlier "moves nothing on iOS 27.2" did not hold here.
  - Seen in the same run: a right swipe on the picture of page 6 left the book. Planned as [Slice 741](741-dino-ios-right-swipe-on-the-picture-leaves-the-book.md).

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

#### For CLAUDE.md (lifted 2026-12-25)

For `src/Dino/DinoReader.App/CLAUDE.md`:

- A MAUI swipe recogniser around the caption card's words does not hear a swipe on Android: the tap-span `Label` takes the touch, and the scroll view takes a slanted one. A sideways swipe there goes through `ICardScroll.WatchSwipe` and `CaptionDrag`, and is checked with a slanted swipe, not only a level one. (Slice 731: docs/plan/slices/731-dino-swipe-on-caption-card-turns-page.md)

#### Not yet verified

- [owner] iPhone (physical): a level swipe and a slanted swipe on the caption card each turn one page (one turn per swipe), an up or down drag scrolls a card that has more text, a sentence tap reads; try 60-90 pt drags on the picture and on the card (the simulator run of 2026-12-25 covered the swipes, not the tap, a scrolling card or the drag length).
- [session] iOS simulator: the `[Reading] text-card swipe` log lines, `text-card swipe holds the scroll` among them, were not obtained in run 51804350929.
- [session] Windows head: a sideways drag on the caption card.
- [phone] The stacked card (a tablet held upright): a sideways swipe on it turns the page.
- [phone] A right-to-left book: a swipe on the card turns in the same direction as on the picture.
- [phone] A real second finger on the card turns nothing.

#### Small review findings (not fixed)

- 8 lines, moved to docs/plan/small-findings.md
