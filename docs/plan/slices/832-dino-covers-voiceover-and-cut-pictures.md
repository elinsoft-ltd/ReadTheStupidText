### Slice 832: Dino: covers, "Try again" reachable by VoiceOver, no shifted title, no cut back cover
**Product:** Dino

*Built 2027-01-02 (PR #3089), items 1-4 done on the iOS simulator; not yet verified: see below. Planned the same day from bugs the helpers of the 2027-01-02 run found and no slice held.*

**Untried:** how iOS exposes a button that sits inside a view with its own spoken description (Apple's rule is that VoiceOver then does not reach it; not run here)

**Analytics:** none: the "Try again" tap is already counted by `book_closed`

split-ok: cover pictures only, useful alone and about half a day with its simulator probes, built beside the other app slices

**Touches:** `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/BackCoverPages.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Motion.cs` (under 20 lines), `.maestro/dino/closed-book-failed.yaml` (under 20 lines), `src/Dino/DinoReader.Core/BackCoverCard.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BackCoverCardTests.cs` (under 20 lines). Open now in the same files: Slice 806 part D (PR #3071) edits ArrivingCover.cs.

Evidence: a cover carries its own description and "Try again" is its child (`ArrivingCover.cs`, `SemanticProperties.SetDescription(this, ...)`), which by Microsoft's MAUI docs hides the child from the iOS screen reader. On some iOS closed covers the dark part reaches about 18 pt below the picture and pushes the title down (Slice 801, *Found, not fixed*; no cause visible in code when planned, found under item 3). A wide back cover is drawn `AspectFill` (`BackCoverPages.cs:165`), so its sides are cut (noted by Slice 814; not seen on a device here).

- [x] **1.** Probe VoiceOver: on the iOS simulator, a Debug log line says for a failed closed cover whether the cover and its "Try again" are each their own accessibility element. A cover that is one and holds the button proves the fault. The iOS flows read the element tree, so a passing flow proves nothing here. Write the result here. *Result (batch 3, simulator): the fault is proven on the old code (run 53293754292: failed closed cover "cover=True retry=True retryInside=True") and gone with the fix (run 53297591430: "cover=False retry=True", the badge is its own element; a downloading cover has retry=none).* *Final code (run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53303825216): the failed cover logs "cover=False retry=True".*
- [x] **2.** With VoiceOver and TalkBack a failed cover offers "Try again" (its own element, or a named action of the cover); a cover that is only downloading does not. *Checked by structure, not by ear: iOS simulator "cover=False retry=True" on the failed cover; the Android element dump taken before batch 3, with TalkBack not switched on, showed "Try again" (German UI on that run) as its own node and none on a downloading cover.*
- [x] **3.** Find why the dark part is taller than the picture on those covers (The Three Little Pigs, The Gingerbread Man) on the iOS simulator, then make dark part and title sit as on other covers. *Batch 3: the run showed the batch-2 cell override changed only the cell (Three Little Pigs and Gingerbread Man: cover=229.3 dark=252, the dark part lay over the title). Fix: the dark face is a `FaceView` whose `MeasureOverride` returns `Size.Zero` (as `SentenceMarkerView` does), so it reports no height of its own and Fill stretches it over the cover; the `[CoverSize]` log stays for the PC to read again.* *Cause: the iOS `GraphicsView` reported its frame as its desired size and the grid row kept it. Run 53303825216: every cover and dark part are equal (229.3/229.3, one 233.3/233.3), and the titles are free on the screenshot.*
- [x] **4.** List the shipped books whose back cover is wider than the screen and screenshot one; draw it so that no text or face is cut. *List (read on the PC, 2027-01-02): all 33 shipped books' `back-cover.jpg` are 896 x 1200 (0.747 wide over high), so every one is cut at the sides on any stage narrower than 0.747 (a phone held upright). Fix: `BackCoverPicture.Frame` shows the whole width when the picture is wider than the stage. Built in batch 2 (the frame and its unit tests in `BackCoverCardTests.cs`): a stage narrower than the picture shows the whole width, centred vertically over the sand fill; a wider stage still fills it with 40% of the cut from the top.* *Simulator, English, upright phone (runs 53297591430 and 53303825216): the whole back cover width shows, sand above and below, the credits card stays on the picture.*

**Verification:** iOS simulator screenshots and the item 1 log line; Android emulator with TalkBack's element dump. Hearing it on a real iPhone is the owner's check already listed under Slice 801 in `docs/plan/unverified.md`.

**Changed while building:**
- The cover's spoken description moved from the cover grid to its dark face, so the cover is no longer one element and "Try again" is its own.
- Item 3 took two tries: the batch-2 height-0 override on `ArrivingCover` changed only the cell; batch 3 added `FaceView`. Both overrides are in the code.
- Review removed the iOS-only `[CoverA11y]` expect-log marker from `closed-book-failed.yaml` (an Android run would fail on it); the line is read by hand from the simulator log.
- `GalleryPage.xaml`, `BackCoverPages.cs` and `DinoTestCommands.Motion.cs` (on the Touches line) were not changed; `ShelfArrivalWiringTests.cs` and `tools/emulator/screenshot-frames.json` were.
- The final simulator run carried a throwaway commit (6555498c7, not on this branch) that ended the ios-back-cover flow after its English step.

#### From review
- Applied #1 of `reviews/s832-medium.md` (the iOS-only marker, commit 389e87ff), confirmed in `reviews/s832-medium-2.md`.
- The other findings of the four passes are small and listed under *Small review findings*.
- review read: `reviews/s832-medium.md` findings 5/5 "marker fails this flow on every Android phone run"
- review read: `reviews/s832-medium-2.md` findings 0/0 "the anchored marker parsers" (it has no numbered finding)
- review read: `reviews/s832-medium-3.md` findings 3/3 "the picture is now shorter than the stage"
- review read: `reviews/s832-high.md` findings 5/5 "the new test only scans source text"

#### Small review findings (not fixed)
- `src/Dino/DinoReader.App/ArrivingCover.cs:154` the height-0 `MeasureOverride` was a guess at review time, its comment states a cause as fact (reviews/s832-medium.md #2)
- `src/Dino/DinoReader.App/ArrivingCover.cs:133` with the description on an input-transparent face, a double tap on a downloading cover may not reach the shake; not checked with VoiceOver or TalkBack (reviews/s832-medium.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:135` each percent tick queues two delayed Debug log lines and `failed` is captured at queue time (reviews/s832-medium.md #4)
- `docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md:12` Touches and item 4 wording as of batch 1: "wider than the screen" does not match the portrait covers found (reviews/s832-medium.md #5)
- `src/Dino/DinoReader.App/BackCoverPages.cs:155` comment still says the picture fills the stage at every size (reviews/s832-medium-3.md #1)
- `src/Dino/DinoReader.Core/BackCoverCard.cs:143` the card is fitted to the stage height, not the picture's, so a tall card could reach onto the sand (reviews/s832-medium-3.md #2)
- `tests/Dino/DinoReader.Tests/BackCoverCardTests.cs:67` no named test for the boundary or a 0x0 stage of `Frame` (reviews/s832-medium-3.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:326` the `FaceView` comment stated the iOS cause before the simulator showed equal heights (reviews/s832-high.md #1)
- `src/Dino/DinoReader.App/ArrivingCover.cs:153` the `ArrivingCover.MeasureOverride` is probably redundant beside `FaceView` (reviews/s832-high.md #2)
- `tests/Dino/DinoReader.Tests/ShelfArrivalWiringTests.cs:74` the new test only scans source text and does not assert the kept `base.MeasureOverride` call (reviews/s832-high.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:218` the zero-size face applies on Android and Windows too, with no screenshot of a dark cover after batch 3 (reviews/s832-high.md #4)
- `docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md:14` the Evidence paragraph's "no cause visible in code" was stale; reworded in this docs pass (reviews/s832-high.md #5)
- Not from a review: pink slivers at the back cover stage corners, seen on the iOS simulator and not compared with main.

#### For CLAUDE.md
- In `src/Dino/DinoReader.App`, never put a spoken description on a view that holds a button (VoiceOver then does not reach the button); put it on a child layer, as `ArrivingCover` does on its dark face. (Slice 832: docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md)
- A layer that only covers a sibling asks for no size (`ArrivingCover.FaceView`, `SentenceMarkerView`): an iOS `GraphicsView` reports its frame as its desired size and the grid row keeps it. (Slice 832: docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md)

#### Not yet verified
- [owner] Hearing VoiceOver activate "Try again" on a real iPhone (already listed under Slice 801).
- [phone] Hearing TalkBack activate "Try again": the Android dump shows the badge focusable with its description but clickable=false.
- [session] The back cover in Farsi and Japanese on iOS: the ios-back-cover flow's Farsi step fails because the covers are closed with no sound in that language; whether main does the same is open (no main run since that door exists was found).
- [phone] The back cover on Android: the emulator showed the live page, no drawn picture.
