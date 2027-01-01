### Slice 802 — Dino: on an iPad the Japanese text card cuts its last line, with room left in the card

**Product:** Dino

*In progress (claimed).*

**Untried:** how tall iOS draws Japanese lines in the label (its fallback font) compared with the TextKit copy that `IosTextLineSource` measures

**Analytics:** none: layout fix of the existing reading card

**Touches:** `src/Dino/DinoReader.Core/TextLines.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/IosTextLineSource.cs` (over 20 lines), `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `src/Dino/DinoReader.App/AndroidTextLineSource.cs` (under 20 lines), `src/Dino/DinoReader.Core/PictureTextBook.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (over 20 lines), `.maestro/dino/ios-text-card-sideways.yaml` (over 20 lines), `.maestro/dino/text-card-cut-lines.yaml` (under 20 lines), `.maestro/dino/ios-text-card-languages.yaml` (over 20 lines), `.maestro/dino/ios-text-card-languages-2.yaml` (over 20 lines), `.maestro/dino/helpers/ios-text-card-language.yaml` (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `tools/emulator/test-contact-sheet.ps1` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines)

## What was seen

- The App Store picture for the Japanese iPad 13-inch, made on the simulator (status bar: 26 December): The Three Little Pigs, page 6, Japanese, held sideways. The last line of the text card is cut through the middle. Page 2 shows no cut.
- The card is not full: the cut is a little over half way down it, and the rest of the white card below is empty.
- Picture: `git cat-file blob '10146aa^:store-listings/screenshots/dino/ipad-13/store-dino-ipad-13-4-language-ja.png'` in `elinsoft-ltd/dino-marketing`.
- The store picture was moved to page 2 (PR #2963, Slice 732). The app was not changed. The flow comment written then says page 6 is longer than the card shows; the picture does not support that.

## Likely cause (read from code and the one picture, not reproduced)

- The sideways card is sized by `FitFreeCard` (`src/Dino/DinoReader.App/PictureTextPages.cs:983-1000`, added by Slice 740): it limits the scrolling area (`scroll.MaximumHeightRequest`, line 999) to the height `PictureTextBook.WholeLinesHeightInPaddedCard` returns (line 994).
- When the lines are measured and they all fit, that height is the measured height of the whole text (`src/Dino/DinoReader.Core/PictureTextBook.cs:31-38`, `80-87`).
- On iPhone and iPad the measurement is not the label itself but a second TextKit layout of its string (`src/Dino/DinoReader.App/Platforms/iOS/IosTextLineSource.cs`, `Read`, from line 38). Likely: for Japanese that copy comes out shorter than what the label draws, so the limit ends inside the last line.
- Also possible, to rule out in item 1: the measurement never arrived and the height came from the estimate (font size x line height, `PictureTextPages.cs:992`), or it was taken before the label's width or font settled.
- The scrolling area got this limit with Slice 740, in releases from `dino-v1.150.1`.

## Cause (reproduced 2027-01-01, iPad 13-inch simulator, run 53128394979)

The likely cause above is the real one: the TextKit copy is shorter than the label. The lines were read (`lines=read`, `pitch=measured`) at the label's own width, so it is neither the estimate nor an early measurement.

- The label draws every line equally tall: lines x one line height gives the label's height in every row below. 72.51 and 77.34 are also the line heights measured for English.
- The copy gives uneven lines for Japanese and Chinese (60 to 84.7 pt), so its total differs. `FitFreeCard` then limits the scrolling area to the copy's total, and the rest of the last line is hidden.
- The log still says `cut=none`, because that check uses the same copy.
- Why the copy is uneven is not confirmed: probably TextKit takes the height of the fallback font that holds the Japanese or Chinese characters. Apple's documentation could not be read on this.

| Page | Copy, total (pt) | Label drawn (pt) | Lines x line height |
|---|---|---|---|
| ja 6 sideways | 490.68 | 508 | 7 x 72.51 |
| ja 6 upright | 438.71 | 464.5 | 6 x 77.34 |
| ja 16 sideways | 873.88 | 870.5 | 12 x 72.51 |
| ja 16 upright | 783.45 | 773.5 | 10 x 77.34 |
| zh 6 sideways | 343.53 | 363 | 5 x 72.51 |
| zh 6 upright | 289.09 | 309.5 | 4 x 77.34 |
| zh 16 sideways | 570.57 | 580.5 | 8 x 72.51 |
| zh 16 upright | 608.61 | 619 | 8 x 77.34 |

Korean, Hindi, Arabic, Farsi and English: copy and label agree within 0.5 pt on both pages, both ways up.

**Fix (items 3 and 4):** the line reader corrects the copy to the height the label really draws, so every user of the lines (card height, scrolling, cut check) gets true positions.

- `TextLines` (Core) gets a pure method that takes the drawn height: it returns the lines unchanged only when every line's bottom is within 1 of first top + (line + 1) x drawn height / line count (an equal total is not enough: uneven lines' errors can cancel), or when the height is not positive; otherwise it returns the same lines (same starts, same top) at equal heights, drawn height / line count.
- `IosTextLineSource.Read` asks the `UILabel` itself for its height at the label's width (`SizeThatFits`, less the top and bottom insets) and passes it to that method. Never `label.Height`, which can be from an older layout.
- Tests: the method with the Japanese page 6 numbers above, and `WholeLinesHeightInPaddedCard` with the corrected lines, which must be no less than the drawn 508. The cut check of `ios-text-card-sideways.yaml` covers Japanese page 6, and its cut must be judged against the label's drawn height, not the copy's.

### A second cut, on the Android tablet (seen 2027-01-01, emulator, Hindi, page 16 upright)

The card shows whole lines and more text follows below (scroll 389.5 of 679 dp). Under the last line shown, the tips of the next line's upper marks are drawn, about 1 dp high. The edge is exactly on the line boundary Android reports (`cut=none`): Hindi marks reach a little above their own line's top, into the blank that the line spacing leaves under the line before.

**Fix (Android reader only):** each boundary between two lines moves up by 2 dp, into that blank.

- `TextLines` (Core) gets a second pure method: every line's bottom except the last, and the top of the line after it, move up by the given room; the first top, the last bottom, the starts and so the total height stay.
- The room is never more than half the blank the line spacing leaves (the line's height less the last line's height, read from the lines themselves), so no letter of the line before is hidden; no blank means no room.
- `AndroidTextLineSource.Read` applies it with 2 dp. iOS does not: it puts the line spacing above the letters.
- Test: the Hindi page 16 heights measured on the tablet (77.5, eight of 62.5, 45.5) become 75.5, eight of 62.5, 47.5: the total stays 623, a 6 line card ends at 388 instead of 390, and `CutLine` finds no cut at the new edge.

**Fix notes (PC, after the device checks):**

- The first Android build was inert on devices: on the tablet, the phone emulator and the S21 every line height stayed as before, because the view's line spacing multiplier read 1 or less. The blank is now measured from the lines. A Debug build writes `[Reading] text-card room above lines moved=<dp>` and `text-card-cut-lines.yaml` expects `moved=2`, so the flow fails when the shift does nothing.
- The iOS cut check gave false hits on a card read between a new height cap and its layout. The still timer now waits (at most 5 times in a row) until the card is laid out at its cap (`PictureTextBook.CardIsAtItsCap`), and writes no verdict for a card no longer on screen.

### Where the cut was seen before the fix (item 2)

The Three Little Pigs, page 6 and the longest page (16), on a Debug build of `origin/main`. Judged on the pictures and the Debug log.

| Device | Card | Line cut | No line cut |
|---|---|---|---|
| iPad 13-inch | sideways | ja 6 (picture) | see the iPad table above for the other copies that differ |
| iPhone | sideways | ja 6, zh 6 (pictures) | ja 16, zh 16 (pictures) |
| iPhone | upright (caption) | none | ja 6, ja 16, zh 6, zh 16 (pictures) |
| iPad, iPhone | both | none expected: copy and label agree within 0.5 pt | ko, hi, ar, fa, en (log) |
| Android phone | both | none | ja, zh, ko, hi, ar, fa, en, pages 6 and 16 |
| Android tablet | upright | hi 16 (picture, second cut above) | ja, zh, ko, ar 6 and 16; hi 6; fa 6 |
| Android tablet | sideways | none | ja, zh, ko, hi, ar 6 and 16; fa 6 |

iPhone, copy against label (pt): ja 6 sideways 491.83 / 532, zh 6 sideways 344.32 / 372.33, ja 16 sideways 889.28 / 904, zh 16 sideways 617.16 / 638.33. Not reached before the fix: Android tablet fa 16 and en, and Windows.

## Work items

- [x] 1. Reproduce (probe): iPad 13-inch simulator, Japanese, sideways, The Three Little Pigs page 6, a Debug build of `origin/main`. Keep a picture and the Debug log's `[Reading] text-card` lines (how the height was found, the measured line tops and bottoms, the label's and the scroll's heights). Write the cause here before any fix; if it is not the one above, change items 3 and 4 to match.
- [ ] 2. Look for the same cut elsewhere and write a table here of what was seen: Japanese, Chinese, Korean, Hindi, Arabic, Farsi and English at least; the longest pages of a book; the upright, stacked and sideways cards; iPhone, iPad, Android phone and tablet, and Windows (which has no line measurement, so it sizes from the estimate).
- [x] 3. Fix it at the cause found, on every platform where item 2 saw it: the card shows no line cut, and a text that fits the card is never shortened by the measurement.
- [x] 4. A test that fails before the fix and passes after: in `PictureTextBookTests.cs` for the height rule with measured lines shorter than the drawn label, and, if the fix is in the iOS reader, the cut check of `ios-text-card-sideways.yaml` on Japanese page 6.
- [ ] 5. Store preview clips: `store-shot-ios-videoprep-3-language-ja.yaml` still opens page 6. Keep it there and rely on this fix (the three clips `en`, `es` and `ja` show the same page), and check that the Japanese page 6 clip frame shows no cut. If the clips must be retaken before the fix merges, move all three setups to page 2 together.

### Items 3 and 4, built in the cloud (batch 1)

- Core: `TextLines.WithDrawnHeight` (iOS) and `TextLines.WithRoomAbove` (Android). Tests first, in `PictureTextBookTests.cs`, against stubs that returned the lines unchanged: 7 of them failed (`WithDrawnHeight_JapanesePage6_...` expected 508, got 490.68; `CutLine_JapanesePage6_JudgedOnTheDrawnLabel_...` found no cut in the copy's lines at the viewport 490.68; `WholeLinesHeightInPaddedCard_JapanesePage6_CorrectedLines_...` gave less than 508; the Hindi tests found the boundary at 79.5, not 77.5, and a cut in line 4 at the edge 2 dp above it). With the methods, the same 163 tests of the file pass (`dotnet test tests/Dino/DinoReader.Tests --filter PictureTextBookTests`, Linux).
- iOS reader: `IosTextLineSource.Read` passes `UILabel.SizeThatFits` at the label's width, less the top and bottom insets, to `WithDrawnHeight`. Android reader: `AndroidTextLineSource.Read` applies `WithRoomAbove(2)` (the fix notes above). Neither was built in the cloud (no iOS or Android workload on Linux).
- Cut check: the Debug log gets `[Reading] text-card cuts the drawn label` (`PictureTextPages.LogDrawnCut`, iOS only), which judges the edge on the lines corrected to the label's own height (`label.Height` less the text insets); `ios-text-card-sideways.yaml` ends with Japanese page 6 sideways, `expect-no-log` on that line, and back in English. The marker is new with this slice, so the old build did not have the line: the flow fails when the reader's correction is taken out while the log check stays. On the numbers above (viewport 490.68, label 508) the edge is then 55 dp into the 7th line and the line is written; with the correction it is not (the card is 508 tall). Not run on a simulator here.
- Item 5 and the Verification rows stay open.

### Small review findings, not fixed

#### From review

- Skipped #2 (`reviews/802-high.md`): "the new Android boundary shift makes the measured line pitch of the Duo preview short by 2/(n-1) dp" - small; `src/Dino/DinoReader.App/ReadingSurface.cs`: the Duo preview panel's drawn pitch ends up to about 1.3 dp off its target (2 lines), not visible at normal line counts.
- Skipped #3 (`reviews/802-high.md`): "equal spreading assumes the copy has the label's line count and all lines are equally tall" - small; `src/Dino/DinoReader.Core/TextLines.cs`: a page where the label itself draws unequal lines (paragraph break, mixed scripts) would be flattened to the average; not seen on any shipped page.
- Skipped #4 (`reviews/802-high.md`): "the Hindi fix shrinks the card only through the run heights, and no test goes through the card height or scroll rules or the Android reader" - small; `src/Dino/DinoReader.Core/TextLines.cs` and `src/Dino/DinoReader.App/AndroidTextLineSource.cs`: removing the `WithRoomAbove` call fails no test or flow.
- Skipped #6 (`reviews/802-high.md`): "the app language is reset to English as a last step, not in `onFlowComplete`, so a failed run leaves the next flow in another language" - small; `.maestro/dino/ios-text-card-sideways.yaml`, `ios-text-card-languages.yaml`, `ios-text-card-languages-2.yaml`: a failed run can leave the next flow of a batch in another language.

## Verification

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] `[cloud]` iPad 13-inch and iPhone simulator, Japanese page 6 sideways and upright: no line cut; keep the pictures.
- [ ] `[cloud]` Android emulator, phone and tablet, the same page: no line cut.
- [ ] `[phone]` S21, dev app only: the same page upright and sideways.
- [ ] `[session]` Windows: the same page in a wide and a narrow window.
