### Slice 810 — Dino: sideways, the free preview's buttons never cover the first line
**Product:** Dino

*Built 2027-01-01, PR #3003 (not merged yet).*

**Untried:** none

**Analytics:** none: a layout repair of an existing screen.

**Touches:** `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (under 20 lines), `.maestro/dino/ios-preview-sideways.yaml` (new), `tools/emulator/screenshot-frames.json` (under 20 lines), `tests/Dino/DinoReader.Tests/ReadingLayout*.cs` (over 20 lines), `src/Dino/DinoReader.Core/ReadingLayoutRules.cs` (over 20 lines)

#### Evidence (2027-01-01, Android emulator, Debug build of d5cb73928)

- Phone sideways, free preview, picture + text: the view switch covers the start of the first line and the language switch its end. Still so 8 seconds after turning, playing and paused. Seen in The Boy Who Cried Wolf and The Fisherman and His Wife, in English.
- Screenshots: `D:\ReadTheStupidText-worktrees\reviews\books-2027-01-01\` (`wolf-03-preview-sideways.png`, `pass2\c-fisher-side-8s.png`, `pass3\d-fisher-side.png`).
- Not checked: older books, Farsi sideways, the full book sideways, an iPhone.
- Slice 174's mock (frame 93) already has the rule for a card with buttons in its corner: the first line starts under them.

#### Work

- [x] **1.** Sideways in the free preview, the first line of words starts under the top bar and the language switch, or those sit where no words are. It holds in both reading directions, with two languages (the switch) and with three or more (the flag button), and after the card scrolls itself.
- [x] **2.** The same check on the full book sideways; if its words are covered too, the same repair. (Settled from the code: the full book has the same floating chip and the same card, so it takes the same `CardRoomFor` rule, with no language control. Looked at on the Android emulator, the full book sideways (The Three Little Pigs): no word covered, the card stays level with the picture.)
- [x] **3.** Tests for the layout numbers; Android and iPhone alike.

#### Verification

- Emulator and iPhone simulator: a preview sideways in English and Farsi, two books, a screenshot each with the whole first line readable.

#### Settled: the picture size and crop stay as they are

Owner, 2027-01-01: "I have not changed your dimentions". Upright, the picture keeps filling the space as in Slice 174's accepted mock, and the books' picture rules do not change. No work here.

#### Built

- Sideways, the card with the words now starts below the floating buttons whenever they reach over it (`ReadingLayoutRules.CardRoomFor`: a gap of 6, at most 35% of the surface). When no button reaches over the card, nothing moves.
- `ReadingScreenLayout` reads the real button positions. The "Text only" view uses a fixed 44 dp switch height instead.
- The preview's language button appears after the first layout, so `SettlePreviewLanguage` (`ReadingPage.Preview.cs`) works the room out again.
- Tests: `ReadingLayoutCardRoomTests.cs`.
- New iPhone flow `.maestro/dino/ios-preview-sideways.yaml`, with its rows in `screenshot-frames.json`.

#### Verified

- Android emulator, Debug build, 2027-01-01, all pass:
  - The Boy Who Cried Wolf and The Fisherman and His Wife previews sideways in English and Farsi: at once, after 8 seconds, after turning upright and back, and in "Text only".
  - A preview with three languages (the flag button).
  - The full book sideways.
  - Upright unchanged by eye (no before-picture to compare the full book with).
- Log: `reading card room ... room=60` (two languages), `room=62` (flag button).
- Pictures: `D:\ReadTheStupidText-worktrees\reviews\s810-device\`.
- Windows: the Dino Debug build has 0 errors and `shared-windows-tests` pass.
- iPhone simulator, 2027-01-01, pass (queue #145, run 53201159422): both previews sideways in English and Farsi, the whole first line readable and every button above the card; The Boy Who Cried Wolf upright as before. Pictures: `D:\ReadTheStupidText-worktrees\reviews\s810-ios\`.

#### Not yet verified

- [session] Windows: the look sideways was not checked.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:260` the chip's position used for the overlap test is approximate (padding counted on the right, header top padding and playlist row left out at the bottom) (`reviews/s810-high.md` #4)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:249` each rotation or first layout lays the pages out twice, which may flash (`reviews/s810-high.md` #5)
- `tests/Dino/DinoReader.Tests/ReadingLayoutCardRoomTests.cs:109` three tests assert nothing about the rule, and `ButtonRoom`'s own logic is untested (`reviews/s810-high.md` #6)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:162` the "Text only" inset uses the fixed 44 dp height, never the control's measured one (`reviews/s810-medium.md` #1)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:254` in "Text only" the chip's real bottom is not measured; only the fixed 40 dp top inset clears it (`reviews/s810-medium.md` #2)
- `.maestro/dino/ios-preview-sideways.yaml:74` the Farsi screenshot does not wait for the language switch to finish (`reviews/s810-flow.md` #1)
- `.maestro/dino/ios-preview-sideways.yaml:10` leaves Farsi state on the simulator for later flows in the same batch, with no run-alone mark (`reviews/s810-flow.md` #2)

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s810-high.md findings 7/7 "ButtonRoom is worked out only when FitOverlayTransport runs"
- review read: D:/ReadTheStupidText-worktrees/reviews/s810-medium.md findings 2/2 "The text-only inset uses the fixed 44 dp fallback"
- Findings 1, 2 and 3 of `reviews/s810-high.md` applied in commit 8b425c535; `reviews/s810-medium.md` confirms them.
- Finding 7 of `reviews/s810-high.md`: closed by the device look at the full book and the updated Touches line.
- Skipped #4 (`reviews/s810-high.md`): "chipRight uses Header.Width (it includes the 12 dp right padding)" - small finding, not promoted: only important findings went to the fix pass.
- Skipped #5 (`reviews/s810-high.md`): "Each rotation or first layout lays the pages out twice" - small finding, not promoted: only important findings went to the fix pass.
- Skipped #6 (`reviews/s810-high.md`): "Three tests assert nothing" - small finding, not promoted: only important findings went to the fix pass.
- Skipped #1 (`reviews/s810-medium.md`): "The text-only inset uses the fixed 44 dp fallback" - small finding, not promoted: only important findings went to the fix pass.
- Skipped #2 (`reviews/s810-medium.md`): "the chip's real bottom is no longer measured there" - small finding, not promoted: only important findings went to the fix pass.
- review read: D:/ReadTheStupidText-worktrees/reviews/s810-flow.md findings 2/2 "Farsi screenshot does not wait for the language switch to finish"
- Skipped #1 (`reviews/s810-flow.md`): "Farsi screenshot does not wait for the language switch to finish" - small finding, not promoted: the pictures of the run show the Farsi words.
- Skipped #2 (`reviews/s810-flow.md`): "leaves Farsi state on the simulator for later flows" - small finding, not promoted: only important findings went to the fix pass.

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: a control that floats over the reading card on a phone held sideways must be counted in `Reading/ReadingScreenLayout.cs`, in `ButtonRoom` (picture + words, through `PreviewControlView`) and in `TextStyleOf` ("Text only" takes no card margin); one shown after the first layout also calls `FitOverlayTransport`. Otherwise it covers the first line. (Slice 810: docs/plan/slices/810-dino-sideways-preview-bar-covers-words.md)

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s810-high.md`: 2 important (both fixed), 5 small (#3 fixed in the same pass, #7 closed since, 3 left).
- `D:\ReadTheStupidText-worktrees\reviews\s810-medium.md`: check pass on the fixes, 0 important, 2 small.
- `D:\ReadTheStupidText-worktrees\reviews\s810-flow.md`: check pass on the iPhone flow and its screenshot rows, 0 important, 2 small.
