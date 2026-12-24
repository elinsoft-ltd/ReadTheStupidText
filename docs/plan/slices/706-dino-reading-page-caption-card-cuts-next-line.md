### Slice 706 — Dino: the caption card on the upright reading page cuts the next line in half
**Product:** Dino

*Built (2026-12-24, PR #2461).*

*Plan cleanup 2026-12-23: keep open, items 1-4 are not started. `gh pr list` and the remote branches show none for this slice, and no commit on `origin/main` since it was planned names a fix. The 664d sighting is recorded in `664-dino-seven-new-languages.md`, part D. `user-says` found no owner report about it.*

**Untried:** none

**Touches:** `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `src/Dino/DinoReader.Core/TextLines.cs`, `tests/Dino/DinoReader.Tests/**`, `.maestro/dino/text-card-cut-lines.yaml`, `tools/emulator/screenshot-frames.json`

**Analytics:** none: a layout fix of an existing card, nothing new to see or tap

**Why.** The Slice 664d session saw it on the S21 (debug build of `feat/s664d`, upright reading page, The Gingerbread Man with the sound pill shown): the caption card cuts the next caption line through the middle, in English too. It was not checked on a released build, and no cause is known.

**Work items**

- [x] **1.** Reproduce it on the upright reading page with the sound pill shown. *(S21, 2026-12-24, two scripted runs of `text-card-cut-lines`, The Gingerbread Man, English: a small hand drag of the card leaves it at scrollY 63.67 with only the tops of the letters of the next line showing (`cut=3 edgeIn=13`). With the pill shown and no drag every card had whole lines, so the pill itself is not shown to matter. The drag gives the picture that was described; that it caused the 664d sighting is not certain.)*
- [x] **2.** Find the cause. *(The card's height is whole lines, and the app's own scrolls stop on a line, but after a hand drag or fling nothing moves the card to a line: `WatchScroll` in `PictureTextPages.cs` only notes the time.)*
- [x] **3.** Fix it on Android and iOS, and on the Windows head if it shares the layout. *(After a hand drag or fling of the upright card ends, the card settles by a short scroll on the nearest position where its bottom edge cuts no line. The decision logic is pure, in `DinoReader.Core/PictureTextBook.cs` (`SettleTarget`, `CutsLetters`, `CaptionSettle`, `FingersOnScreen`); the platform parts are `CardScroll.cs`, `AndroidCardScroll.cs` and `Platforms/iOS/IosCardScroll.cs`. Windows gives no line positions, so its card stays where the hand put it. While a finger rests on the dragged card the story waits too. Device check on Android in item 4; iOS compiled only.)*
  - After a hand drag or fling of the upright card ends (finger up and movement over), the card settles by a short animated scroll on the nearest position where its bottom edge cuts no line; the start and the end of the text stay reachable. It never moves while the finger is still down, even when the finger rests.
  - The settling scroll is the app's own: it neither starts nor lengthens the pause that a hand scroll puts on following the story, and a new touch during it wins.
  - Only the upright card, which is sized in whole lines; the stacked and sideways cards keep their free scroll.
  - Where the line positions are not known (Windows always), the card is left where the hand put it, as today.
- [x] **4.** Device check: the upright reading page with the sound pill shown: after a slow drag, a fling, and a drag with a resting finger; the pill coming and going over a card scrolled by the story; the story still scrolls the card after the pause. *(S21, 2026-12-24, Debug build `b4c41298a`, flow `text-card-cut-lines` PASS in 296 s: slow drag 63.67 to 50.67 and 82.33 to 101.67; fling 93.67 to 101.67; pill on and off over a story-scrolled card at scrollY 358.67, whole lines throughout; the story follows again after the pause; a tap on a sentence starts reading. A finger resting about 4 s (scripted adb, not in the flow): no movement, then the card settles after the lift.)*

**Seen, not fixed.** When the lines are never read (forced by the Debug hook only; no natural read failed in either run) the card is sized from the font size and is not whole lines high; no letters were cut in the pictures.

**Seen, not fixed.** A sideways swipe on the card does not turn the page, while the same swipe on the picture does. The build from before this fix does the same, so it is older than this slice; it is to get its own slice.

**Seen, not fixed.** Showing the sound pill after a hand drag redraws the card at the top, as before.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/706-high.md` (level high): 2 important findings, both fixed; finding 3 (small) promoted and fixed; finding 4 (small) not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/706-check.md` (level medium, fixes only): 0 important, 1 small, not fixed.

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/706-high.md` findings 4/4 "the settle timer is never re-armed from its own tick"
- review read: `D:/ReadTheStupidText-worktrees/reviews/706-check.md` findings 1/1 "when the finger lifts between the last settle tick and the still tick"
- Skipped #4 (`reviews/706-high.md`): "a test asserts that the story's own scroll still cuts a line on a page with one taller line; not fixed and not listed in the slice." - small finding, not promoted by the coordinator: the case is constructed test data (one 70 dp line among 50 dp lines), not a page seen on a device.
- Skipped #1 (`reviews/706-check.md`): "can fire during a normal settle when the finger lifts between the last settle tick and the still tick" - small, so listed under Small review findings and left for later.

#### Small review findings (not fixed)

- tests/Dino/DinoReader.Tests/PictureTextBookTests.cs:349 a page with one taller line can still be cut by the story's own scroll (constructed test data) (reviews/706-high.md #4)
- src/Dino/DinoReader.App/PictureTextPages.cs:495 the Debug cut verdict can fire just after a late finger lift (reviews/706-check.md #1)

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`:

- A one-shot MAUI `IDispatcherTimer` cannot be restarted from its own `Tick` (`Tick` runs, then `Stop`): use a repeating timer and stop it yourself (`PictureTextPages.cs`, the card's settle timer). (Slice 706: docs/plan/slices/706-dino-reading-page-caption-card-cuts-next-line.md)

#### Not yet verified

- iOS on a device or simulator (compiled only).
- Dragging by hand to the very end of a page.
- A touch during the settling scroll on a device (unit tested only).
- A released build.
