### Slice 810 — Dino: sideways, the free preview's buttons never cover the first line
**Product:** Dino

*In progress (claimed).*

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
- [x] **2.** The same check on the full book sideways; if its words are covered too, the same repair. (Settled from the code: the full book has the same floating chip and the same card, so it takes the same `CardRoomFor` rule, with no language control; the device look is not done.)
- [x] **3.** Tests for the layout numbers; Android and iPhone alike.

#### Verification

- Emulator and iPhone simulator: a preview sideways in English and Farsi, two books, a screenshot each with the whole first line readable.

#### Open point for the owner: pictures cut at the sides on tall phones

Upright, the picture fills the space and its sides are cut (Slice 174's accepted mock: "cropped to fit"). On the emulator's tall screen about 12% goes on each side, so the Wolf's page 1 loses half the Boy and the Fisherman's page 2 part of his back and of the fish. Goldilocks loses only part of the house. Nothing is built for this until the owner picks: keep characters away from the sides in new books' pictures, or show the whole picture with empty space around it.
