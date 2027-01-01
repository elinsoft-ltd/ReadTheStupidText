### Slice 810 — Dino: sideways, the free preview's buttons never cover the first line
**Product:** Dino

*Planned 2027-01-01 from the app check of the two new books (Slice 808).*

**Untried:** none

**Analytics:** none: a layout repair of an existing screen.

**Touches:** `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/PictureTextPages.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReadingLayout*.cs` (over 20 lines)

#### Evidence (2027-01-01, Android emulator, Debug build of d5cb73928)

- Phone sideways, free preview, picture + text: the view switch covers the start of the first line and the language switch its end. Still so 8 seconds after turning, playing and paused. Seen in The Boy Who Cried Wolf and The Fisherman and His Wife, in English.
- Screenshots: `D:\ReadTheStupidText-worktrees\reviews\books-2027-01-01\` (`wolf-03-preview-sideways.png`, `pass2\c-fisher-side-8s.png`, `pass3\d-fisher-side.png`).
- Not checked: older books, Farsi sideways, the full book sideways, an iPhone.
- Slice 174's mock (frame 93) already has the rule for a card with buttons in its corner: the first line starts under them.

#### Work

- [ ] **1.** Sideways in the free preview, the first line of words starts under the top bar and the language switch, or those sit where no words are. It holds in both reading directions, with two languages (the switch) and with three or more (the flag button), and after the card scrolls itself.
- [ ] **2.** The same check on the full book sideways; if its words are covered too, the same repair.
- [ ] **3.** Tests for the layout numbers; Android and iPhone alike.

#### Verification

- Emulator and iPhone simulator: a preview sideways in English and Farsi, two books, a screenshot each with the whole first line readable.

#### Settled: the picture size and crop stay as they are

Owner, 2027-01-01: "I have not changed your dimentions". Upright, the picture keeps filling the space as in Slice 174's accepted mock, and the books' picture rules do not change. No work here.
