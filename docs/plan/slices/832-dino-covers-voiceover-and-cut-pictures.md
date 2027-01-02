### Slice 832: Dino: covers, "Try again" reachable by VoiceOver, no shifted title, no cut back cover
**Product:** Dino

*Built 2027-01-02, merged as PR #3089 (1e4c02059), items 1-4 done on the iOS simulator; not yet verified: see below. Planned the same day from bugs the helpers of the 2027-01-02 run found and no slice held.*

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

**Back cover checked after the merge:**
- iOS, Farsi and Japanese: `ios-back-cover` PASS, run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53317562797 (the card and the drawn picture in fa and ja). The old Farsi failure was a test step, not the app: the flow never read the store list again after switching language.
- Android emulator: `back-cover.yaml` and `back-cover-fa.yaml` PASS with the drawn picture (there is no Japanese flow on Android).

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
- 16 lines, moved to docs/plan/small-findings.md

#### For CLAUDE.md (lifted 2027-01-02)
- In `src/Dino/DinoReader.App`, never put a spoken description on a view that holds a button (VoiceOver then does not reach the button); put it on a child layer, as `ArrivingCover` does on its dark face. (Slice 832: docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md)
- A layer that only covers a sibling asks for no size (`ArrivingCover.FaceView`, `SentenceMarkerView`): an iOS `GraphicsView` reports its frame as its desired size and the grid row keeps it. (Slice 832: docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md)

#### Not yet verified
- [owner] Hearing VoiceOver activate "Try again" on a real iPhone (already listed under Slice 801).
- [phone] Hearing TalkBack activate "Try again": the Android dump shows the badge focusable with its description but clickable=false.

## Part B: back cover without its picture, and "not listed" shown offline (coordinator, 2027-01-02)

Two faults left as small findings after part A that a reader would see.

**Analytics, part B:** none: nothing new is shown or tapped; `book_closed` already carries the reason (`offline` or `not_listed`) and the fallback `back_cover_missing` already counts a missing picture.

**Touches, part B:** `src/Dino/DinoReader.Core/BookDoor.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/Books/BookList.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookDoorTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/BookListTests.cs` (under 20 lines), `.maestro/dino/ios-back-cover.yaml` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines; also claimed by PR #3114, one added row).

- [ ] **B1.** Find why the English back cover showed the plain credits page with no picture in run 53317562797 (a fresh simulator, `ios-back-cover` alone), when fa and ja in the same run and English in run 53303825216 drew it. Known: the screenshot shows the live page (no card, no title), so `DrawnBackCover` gave no file (`ReadingPage.xaml.cs`), and the small cover picture is blank too; `three-little-pigs.dino` holds `back-cover.jpg`; the run's app log keeps only its last lines, so it says nothing about the English step. Not established: whether the files were missing at that moment (the launch's book text update runs then). Add one trace line `BACKCOVER live why=<book_names_none|file_missing> cover=<present|missing>` where the picture is dropped, print every `BACKCOVER` line in the iOS job for `back-cover` flows, add an English step after the Japanese one to `ios-back-cover`, then repeat the flow on iOS and the same order on Android. Fix only a cause the trace or the code shows; say plainly if it is the test's state.
- [x] **B2.** (built in cloud batch s832b-batch1: `BookDoorLook.ListRead`, `BookList.ReadFor` from `list_state` languages, `StoreClient.ListReadFor`, one extra list read when a joined read asked for fewer languages; tests in `BookDoorTests` and `BookListTests`; the app was not built here) A family that changes the language offline sees the closed covers as "not listed" (the update words) instead of offline: the store list is read only for the family's languages (`BookListPlan`, decision 19), so a new language looks like a book with no sound until the list is read again. Rule: when the held list was not read for the language, the door answers `Offline` without a network and `Coming` with one; `NotListed` only when a list read for that language has no sound. The Debug test store's held list counts as read for every language. Proven by a failing test first. Android, iOS and Windows.

**B1 state (2027-01-02, open):** the cause is not shown by the code. `DrawnBackCover` gives no path only when the story names no picture (`book_names_none`) or its file is missing (`file_missing`); nothing read plainly removes the files for a moment, so no fix was made. Added: the Debug line `BACKCOVER live why=... cover=present|missing` (`ReadingPage.xaml.cs`), a second English step `ios-back-cover-en-again` in `ios-back-cover.yaml`, and `BACKCOVER` lines in the iOS job log for `back-cover` flows.
- iOS simulator, `ios-back-cover`, PASS, head fcc25cdb7: run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53328901657 (attempt 4). The app logged `BACKCOVER shown lines=4 picture=drawn card=300` for all four openings and no `BACKCOVER live why=` line. The fa, ja and English-again openings are as before. The first English screenshot shows the credits card with no picture behind it; the English-again screenshot shows the picture.
- So the picture was in the book and not dropped by a language change: the app took the drawn path, and the first screenshot was taken a few seconds after opening on a fresh install. Whether it paints late or never on a first opening is not known.
- Android, S21 real phone: `back-cover`, `back-cover-fa`, then `back-cover` again, 3 of 3 PASS, the picture drawn each time, no `live why=` line. Limit: `back-cover.yaml` clears state, so the third run is not "English after a language change" on kept data.
- Next check, already in the flow (commit 8c631875d, not yet run): a second shot `ios-back-cover-en-later` 20 s after the first, on the next run of `ios-back-cover`. Picture there: it loads late (then decide about a loading state, the 500 ms rule). Picture missing: it never paints.

**Verification, part B:** the new tests; `ios-back-cover` on the simulator; the Android `back-cover`, `back-cover-fa`, then `back-cover` again.

**Changed while building:**
- After review, `StoreClient.AskListAsync` reads the list one more time when the read it joined asked for fewer languages than the family now has.
- The Android flows ran on the S21, not the emulator.
- `tools/emulator/screenshot-frames.json` got a row for `ios-back-cover-en-again`, and one for `ios-back-cover-en-later`.

#### From review
- Applied #1 of `reviews/s832b-high.md` (a list read joined across a language change left books `Coming` or `Offline`; commit 23286e9c9), confirmed in `reviews/s832b-medium.md`.
- The other findings of the two passes are small and listed under *Small review findings*.
- review read: `reviews/s832b-high.md` findings 5/5 "nothing starts a second read"
- review read: `reviews/s832b-medium.md` findings 3/3 "A failed extra read reports the whole listing Offline"

#### Small review findings (not fixed)
- src/Dino/DinoReader.App/Books/BookList.cs:192 `_current` and `_readLanguages` are set one after the other, so one redraw can judge a new list against the old languages (reviews/s832b-high.md #2)
- src/Dino/DinoReader.App/Books/BookList.cs:267 `ReadState()` sits in the `try` of `LoadOnce`, so an unreadable state table alone would drop good rows (reviews/s832b-high.md #3)
- src/Dino/DinoReader.App/Books/BookList.cs:152 the legacy `ReplaceAsync` clears the languages in memory only, so a restart reads the old `list_state` again (reviews/s832b-high.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:384 no test holds the `listRead` wiring beyond a source check in `BookListTests` (reviews/s832b-high.md #5, reviews/s832b-medium.md #3)
- src/Dino/DinoReader.App/StoreClient.cs:541 a failed extra read reports the whole listing Offline although the first read succeeded (reviews/s832b-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:539 the extra read is a full sync run with its own `book_list_sync` report, so one screen load counts two reads (reviews/s832b-medium.md #2)

#### For CLAUDE.md
- `listRead` (`StoreClient.ListReadFor`) goes to both `BookDoor.OwnLanguageReads` and `BookDoorLook` in `ShelfAudioPacks.DoorOfBook`: both default to `true`, so a dropped argument compiles and a list never read for the language reads as "not listed" again. (Slice 832: docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md)

#### Not yet verified
- [phone] B2: changing the language offline was not run on a device; it has unit tests only.
- [phone] B1: the back cover in English after a language change on kept data was not run on Android (`back-cover.yaml` clears state).

## Part C: the empty back cover on a first opening, and a writer's name split over two lines (coordinator, 2027-01-02)

**Analytics, part C:** none: nothing new is shown or tapped; `back_cover_missing` already counts a missing picture. A new fallback reason is added only if the cause turns out to be a failure worth counting.

**Touches, part C:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/BackCoverPages.cs`, `src/Dino/DinoReader.App/BackCoverText.cs`, `src/Dino/DinoReader.Core/BackCoverCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/CreditLineWrap.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BackCoverTextTests.cs`, `tests/Dino/DinoReader.Tests/BackCoverTests.cs`, `.maestro/dino/ios-back-cover.yaml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines).

- [ ] **C1 (continues B1, which stays open until a run shows the picture).** The first opening of a fresh install shows the credits card with an empty picture; the second shows the picture (iPhone simulator run 53328901657; `BACKCOVER shown ... picture=drawn card=300` every time). To rule in or out, none proven: the path cached in `DrawnBackCovers` while the launch's text update replaces the book's files (the log shows "2 book(s) have older text than the store" as the book opens); the picture decoding late; a zero size when the image is built; a failed load that nothing reports. Prove the cause with a failing test or the `ios-back-cover-en-later` screenshot before fixing; a Debug trace says at the page whether the file exists, its length and the image's drawn size. Also add `ios-back-cover-en-later` to the two back-cover name lists of `dinoreader-ios-sim.yml` (check pass small finding).
- [ ] **C2.** A writer's name stays on one line on the back cover, in every language (seen in Farsi on the S21: the first name ends the "retold by" line, the surname sits alone). The released app (`dino-v1.152.15`) has the same code. A name wider than the card shrinks its line rather than break; the card's height estimate wraps the same way.