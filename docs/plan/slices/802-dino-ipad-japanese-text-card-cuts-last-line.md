### Slice 802 — Dino: on an iPad the Japanese text card cuts its last line, with room left in the card

**Product:** Dino

*In progress (claimed).*

**Untried:** how tall iOS draws Japanese lines in the label (its fallback font) compared with the TextKit copy that `IosTextLineSource` measures

**Analytics:** none: layout fix of the existing reading card

**Touches:** `src/Dino/DinoReader.App/Platforms/iOS/IosTextLineSource.cs` (over 20 lines), `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `src/Dino/DinoReader.App/AndroidTextLineSource.cs` (under 20 lines), `src/Dino/DinoReader.Core/PictureTextBook.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (over 20 lines), `.maestro/dino/ios-text-card-sideways.yaml` (over 20 lines), `.maestro/dino/text-card-cut-lines.yaml` (under 20 lines), `.maestro/dino/ios-text-card-languages.yaml` (over 20 lines), `.maestro/dino/ios-text-card-languages-2.yaml` (over 20 lines), `.maestro/dino/helpers/ios-text-card-language.yaml` (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `tools/emulator/test-contact-sheet.ps1` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines)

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

## Work items

- [ ] 1. Reproduce (probe): iPad 13-inch simulator, Japanese, sideways, The Three Little Pigs page 6, a Debug build of `origin/main`. Keep a picture and the Debug log's `[Reading] text-card` lines (how the height was found, the measured line tops and bottoms, the label's and the scroll's heights). Write the cause here before any fix; if it is not the one above, change items 3 and 4 to match.
- [ ] 2. Look for the same cut elsewhere and write a table here of what was seen: Japanese, Chinese, Korean, Hindi, Arabic, Farsi and English at least; the longest pages of a book; the upright, stacked and sideways cards; iPhone, iPad, Android phone and tablet, and Windows (which has no line measurement, so it sizes from the estimate).
- [ ] 3. Fix it at the cause found, on every platform where item 2 saw it: the card shows no line cut, and a text that fits the card is never shortened by the measurement.
- [ ] 4. A test that fails before the fix and passes after: in `PictureTextBookTests.cs` for the height rule with measured lines shorter than the drawn label, and, if the fix is in the iOS reader, the cut check of `ios-text-card-sideways.yaml` on Japanese page 6.
- [ ] 5. Store preview clips: `store-shot-ios-videoprep-3-language-ja.yaml` still opens page 6. Keep it there and rely on this fix (the three clips `en`, `es` and `ja` show the same page), and check that the Japanese page 6 clip frame shows no cut. If the clips must be retaken before the fix merges, move all three setups to page 2 together.

## Verification

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] `[cloud]` iPad 13-inch and iPhone simulator, Japanese page 6 sideways and upright: no line cut; keep the pictures.
- [ ] `[cloud]` Android emulator, phone and tablet, the same page: no line cut.
- [ ] `[phone]` S21, dev app only: the same page upright and sideways.
- [ ] `[session]` Windows: the same page in a wide and a narrow window.
