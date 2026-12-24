### Slice 706 — Dino: the caption card on the upright reading page cuts the next line in half
**Product:** Dino

*Plan cleanup 2026-12-23: keep open, items 1-4 are not started. `gh pr list` and the remote branches show none for this slice, and no commit on `origin/main` since it was planned names a fix. The 664d sighting is recorded in `664-dino-seven-new-languages.md`, part D. `user-says` found no owner report about it.*

*In progress (claimed).*

**Untried:** none

**Touches:** `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `src/Dino/DinoReader.Core/TextLines.cs`, `tests/Dino/DinoReader.Tests/**`, `.maestro/dino/text-card-cut-lines.yaml`, `tools/emulator/screenshot-frames.json`

**Analytics:** none: a layout fix of an existing card, nothing new to see or tap

**Why.** The Slice 664d session saw it on the S21 (debug build of `feat/s664d`, upright reading page, The Gingerbread Man with the sound pill shown): the caption card cuts the next caption line through the middle, in English too. It was not checked on a released build, and no cause is known.

**Work items**

- [x] **1.** Reproduce it on the upright reading page with the sound pill shown. *(S21, 2026-12-24, two scripted runs of `text-card-cut-lines`, The Gingerbread Man, English: a small hand drag of the card leaves it at scrollY 63.67 with only the tops of the letters of the next line showing (`cut=3 edgeIn=13`). With the pill shown and no drag every card had whole lines, so the pill itself is not shown to matter.)*
- [x] **2.** Find the cause. *(The card's height is whole lines, and the app's own scrolls stop on a line, but after a hand drag or fling nothing moves the card to a line: `WatchScroll` in `PictureTextPages.cs` only notes the time.)*
- [x] **3.** Fix it on Android and iOS, and on the Windows head if it shares the layout. *(Built, not yet run on a device: item 4. `PictureTextBook.SettleTarget` picks the place, `CaptionSettle` decides when, `ICardScroll` says whether a finger is on the card and makes the short scroll, one part each for Android and iOS. While a finger rests on the dragged card the story waits too.)*
  - After a hand drag or fling of the upright card ends (finger up and movement over), the card settles by a short animated scroll on the nearest position where its bottom edge cuts no line; the start and the end of the text stay reachable. It never moves while the finger is still down, even when the finger rests.
  - The settling scroll is the app's own: it neither starts nor lengthens the pause that a hand scroll puts on following the story, and a new touch during it wins.
  - Only the upright card, which is sized in whole lines; the stacked and sideways cards keep their free scroll.
  - Where the line positions are not known (Windows always), the card is left where the hand put it, as today.
- [ ] **4.** Device check: the upright reading page with the sound pill shown: after a slow drag, a fling, and a drag with a resting finger; the pill coming and going over a card scrolled by the story; the story still scrolls the card after the pause.

**Seen, not fixed.** When the lines are never read (forced by the Debug hook only; no natural read failed in either run) the card is sized from the font size and is not whole lines high; no letters were cut in the pictures.

#### From review

- Skipped #4 (`reviews/706-high.md`): "a test asserts that the story's own scroll still cuts a line on a page with one taller line; not fixed and not listed in the slice." - small finding, not promoted by the coordinator: the case is constructed test data (one 70 dp line among 50 dp lines), not a page seen on a device.
