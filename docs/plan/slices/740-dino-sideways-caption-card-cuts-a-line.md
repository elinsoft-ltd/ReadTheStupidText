### Slice 740 — Dino: the caption card on the sideways reading page shows half a line

**Product:** Dino

*Built 2026-12-25; checked sideways on the S21, the Android emulator and the iPhone and iPad simulators.*

**Untried:** none

**Analytics:** none: layout fix of an existing card

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs`, `.maestro/dino/text-card-cut-lines.yaml`, `tools/emulator/screenshot-frames.json` (the flows' new pictures), `.maestro/dino/ios-text-card-sideways.yaml`

## What was seen

- S21, Debug build of `feat/s731`, held sideways, The Gingerbread Man, page 5, English, story not playing, words shown. Screen capture 2400x1080.
- The picture is on the left, the caption card on the right, and the back, play and forward buttons are to the right of the card. The card shows the highlighted sentence "Soon the Gingerbread Man met a Cow in a green field." and then "Stop, Gingerbread Man!" said Cow. "Come and play with me!" The last line, `me!"`, is cut through the middle at the bottom of the card: only the upper part of its letters shows.
- Picture, on the PC only: `D:/ReadTheStupidText-worktrees/reviews/s731-device/sideways.png`.
- [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md) sized only the upright card in whole lines; its work item 3 says "the stacked and sideways cards keep their free scroll".
- Slice 731 did not cause it: its diff changes gesture handling and ends a settle on page change, with no size or layout change. No picture of this exact view from an older build was taken.

In the code (`PictureTextPages.cs`, read on origin/main `4d5f34150`, not run): the stacked and sideways cards are made by `TextPanel` with `fade: false`, which puts the padding on the `Border` and creates no `CaptionSettle`; the whole-line height is set only by `PlacePanel`, for the upright card.

## Work items

- [x] 1. Reproduce it on the sideways reading page, and check whether the stacked card (a tablet held upright) does the same.
  Reproduced on the emulator at 750x384 dp landscape (window 1152x2250, density 480). The stacked card (800x1280 dp) did not cut before the fix.
- [x] 2. The sideways card, and the stacked card where it does the same, rest on whole lines like the upright card: at first draw and after a hand drag or fling, on Android and iOS. Windows too where line positions are known (today it gives none: Slice 706, item 3).
  Checked sideways on the S21 and the emulator (Android) at first draw, after a drag and after a fling. The iPhone and iPad simulator check is under Verification.
- [x] 3. A test of the rule in `PictureTextBookTests.cs`, and the check in `text-card-cut-lines.yaml` extended to the sideways page.
- [x] 4. Device check sideways on the S21, with a picture.
  S21, dev build `b43049d20531`: first draw, two slow drags and a sideways swipe all passed; pictures `s21-1` to `s21-4` (`.png`).

## Verification

- [x] `node .github/scripts/test-map.mjs run`. Run on GitHub for `c21551325`; `test-map.mjs verify` answered `verified: 13 group(s)`.
- [x] `[phone]` S21, dev app only: on the sideways reading page the card ends on a whole line, at first draw and after a hand drag; keep a picture.
- [x] `[cloud]` iPhone simulator: the sideways card ends on a whole line at first draw. `ios-text-card-sideways.yaml` on the iOS queue, 2026-12-25: iPhone run 51836916099 and iPad run 51852277417, pictures looked at. Sideways, the card ends on a whole line at first draw, after a slow drag and after a fling (the drags did scroll the card). The iPad held upright (the stacked card) ends on a whole line at first draw. After the drag, a thin sliver of the highlight of the line above shows at the top edge of the iPad card, with no letters cut.

## Changed while building

- The sideways and stacked cards keep their padding on the `Border` and limit only the `ScrollView` to whole lines (`PictureTextBook.WholeLinesHeight`), with the same `CaptionSettle` as the upright card.
- Emulator flows `text-card-swipe` and `text-card-cut-lines` passed. Device pictures, on the PC only: `D:/ReadTheStupidText-worktrees/reviews/s740-device/`.

#### From review

- review read: `reviews/s740-high.md` findings 6/6 "A page whose text already fits is therefore"
- review read: `reviews/s740-medium.md` findings 1/1 "the two paths now differ, so a short comment there would help"
- review read: `reviews/s740-check.md` findings 2/2 "a settle aligns only the bottom edge and there is no top fade"
- review read: `reviews/s740-ios-medium.md` findings 3/3 "the flow has no `onFlowComplete` portrait reset"
- No important findings in any of the four passes.
- High #1 (a text that fits could be dragged) and #4 (a null check that cannot happen): fixed in `bf38e8cc7`. High #6 (item 2 ticked with no device evidence): `bf38e8cc7` unticked it; it was ticked again after the S21 and emulator checks.
- Skipped #2 (`reviews/s740-high.md`): "The step never swipes sideways on the card" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #3 (`reviews/s740-high.md`): "the Windows card gets a blank strip, or still cuts a line" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #5 (`reviews/s740-high.md`): "so the rule now lives twice" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s740-medium.md`): "the two paths now differ, so a short comment there would help" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s740-check.md`): "so the top line can show cut" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s740-check.md`): "putting the padding back on the label margin would keep every test green" - small, so listed and not fixed (only important findings go to the fixer).

#### Not yet verified

- [phone] The stacked card (800x1280 dp) on Android after the fix: it has not been looked at (only on the iPad simulator, at first draw).
- [session] Windows: it gives no line positions, so these cards are sized from the estimated line height only and stay where the hand leaves them; look at the sideways, stacked and split-preview cards there.

#### Small review findings (not fixed)

- .maestro/dino/text-card-cut-lines.yaml:461 the flow never swipes sideways on the card, or on the blank area below the last whole line (reviews/s740-high.md #2)
- src/Dino/DinoReader.App/PictureTextPages.cs:977 Windows sizes these cards from the estimated line height only, so a blank strip or a cut line is possible (reviews/s740-high.md #3)
- src/Dino/DinoReader.Core/PictureTextBook.cs:85 `WholeLinesHeight` repeats the rule of `UprightCardHeight`, and the wiring is untested (reviews/s740-high.md #5)
- src/Dino/DinoReader.App/PictureTextPages.cs:1006 the free card and `PanelContent` now set `_scrollPad` differently with no comment there (reviews/s740-medium.md #1)
- src/Dino/DinoReader.App/PictureTextPages.cs:976 with lines of different heights (fallback glyphs) the top line can show cut on the sideways and stacked cards (reviews/s740-check.md #1)
- src/Dino/DinoReader.Core/PictureTextBook.cs:85 no test covers the padding wiring: the padding back on the label margin would keep every test green (reviews/s740-check.md #2)
- src/Dino/DinoReader.App/PictureTextPages.cs:976 seen on the S21 after a slow drag: a 1 dp sliver of the highlight of the line above can show at the card's top edge, with no letters cut (`s21-2-after-drag.png`)
- src/Dino/DinoReader.App/ReadingPage.xaml:41 a "Reading page 5" pill lies over the sideways card's first line (`card-26`, `card-27`, emulator). It shows only while the child looks at another page than the one being read, and sits at the top centre of the screen. It predates this slice: the pill dates from Slice 62, and the card's first line was at the same height before the fix (S21 picture of Slice 731's run). No older picture shows the two together. The simulator pictures of 2026-12-25 show no pill (nothing was being read)
- .maestro/dino/ios-text-card-sideways.yaml:39 no `onFlowComplete` portrait reset, so a failed run leaves the simulator sideways (reviews/s740-ios-medium.md #1)
- .maestro/dino/ios-text-card-sideways.yaml:59 the fling picture proves nothing if the slow drag already reached the end; in the runs of 2026-12-25 the card did move (reviews/s740-ios-medium.md #2)
- tools/emulator/screenshot-frames.json:47 a space was dropped in the `ios-back-cover-en` row (reviews/s740-ios-medium.md #3)
