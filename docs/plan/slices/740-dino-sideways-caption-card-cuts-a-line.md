### Slice 740 — Dino: the caption card on the sideways reading page shows half a line

**Product:** Dino

*In progress (wave 2026-12-25), draft PR.*

**Untried:** none

**Analytics:** none: layout fix of an existing card

**Touches:** `src/Dino/DinoReader.App/PictureTextPages.cs`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs`, `.maestro/dino/text-card-cut-lines.yaml`, `tools/emulator/screenshot-frames.json` (the flow's three new pictures)

## What was seen

- S21, Debug build of `feat/s731`, held sideways, The Gingerbread Man, page 5, English, story not playing, words shown. Screen capture 2400x1080.
- The picture is on the left, the caption card on the right, and the back, play and forward buttons are to the right of the card. The card shows the highlighted sentence "Soon the Gingerbread Man met a Cow in a green field." and then "Stop, Gingerbread Man!" said Cow. "Come and play with me!" The last line, `me!"`, is cut through the middle at the bottom of the card: only the upper part of its letters shows.
- Picture, on the PC only: `D:/ReadTheStupidText-worktrees/reviews/s731-device/sideways.png`.
- [Slice 706](706-dino-reading-page-caption-card-cuts-next-line.md) sized only the upright card in whole lines; its work item 3 says "the stacked and sideways cards keep their free scroll".
- Slice 731 did not cause it: its diff changes gesture handling and ends a settle on page change, with no size or layout change. No picture of this exact view from an older build was taken.

In the code (`PictureTextPages.cs`, read on origin/main `4d5f34150`, not run): the stacked and sideways cards are made by `TextPanel` with `fade: false`, which puts the padding on the `Border` and creates no `CaptionSettle`; the whole-line height is set only by `PlacePanel`, for the upright card.

## Work items

- [ ] 1. Reproduce it on the sideways reading page, and check whether the stacked card (a tablet held upright) does the same.
- [ ] 2. The sideways card, and the stacked card where it does the same, rest on whole lines like the upright card: at first draw and after a hand drag or fling, on Android and iOS. Windows too where line positions are known (today it gives none: Slice 706, item 3).
- [x] 3. A test of the rule in `PictureTextBookTests.cs`, and the check in `text-card-cut-lines.yaml` extended to the sideways page.
- [ ] 4. Device check sideways on the S21, with a picture.

## Verification

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] `[phone]` S21, dev app only: on the sideways reading page the card ends on a whole line, at first draw and after a hand drag; keep a picture.
- [ ] `[cloud]` iPhone simulator: the sideways card ends on a whole line at first draw. A scripted drag there is untried: Maestro's swipe did turn pages on iOS 27.2 in Slice 731's run of 2026-12-25, but no card scroll was seen.

## Not yet verified

- Item 1 (reproduce on the device, and check the stacked card) and item 4 (S21 device check with a picture): need a device.
- The two device and simulator checks under Verification, and the new sideways section of `text-card-cut-lines.yaml` (written, never run).
- Item 2 on Windows: it gives no line positions, so the card stays where the hand leaves it, as for the upright card.
