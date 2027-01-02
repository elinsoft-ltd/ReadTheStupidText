### Slice 814 — Dino: a book opens on its cover, the buttons turn whole pages, and it ends on its back cover
**Product:** Dino

*Built 2027-01-01, draft PR #3040, not merged: held until the owner has seen the cover pictures and says go (see "Hold before the merge"). Device checks on 2027-01-02; see Not yet verified.*

**Go to build:** owner, 2027-01-01: "814! start it". The merge still waits for the owner's look at the cover screenshots (see "Hold before the merge").

**Untried:** none

**Analytics:** `cover_shown` when the front cover is on screen, once per opening (book, source, language, whether a title sound plays): how many openings start on the cover; `cover_left` when the cover goes (`how`: `itself`, `next`, `swipe`, `closed`): whether children wait for the title; `back_cover_shown` when the back cover is on screen (`how`: `itself`, `next`, `swipe`): how many reach it and how; `ending_done` when the ending line stops (`how`: `whole`, `left`): whether the ending is heard to the end; `read_again` when "Read again" is pressed (book, source, language): how many books are read twice in a row; the existing `next_page`, `previous_page`, `spoken_line` and `book_finished` keep their names and moments

**Touches:** `src/Dino/DinoReader.App/FrontCoverPages.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Covers.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/ReadingSurface.cs` (over 20 lines), `src/Dino/DinoReader.App/SpreadPages.cs` (over 20 lines), `src/Dino/DinoReader.App/BackCoverPages.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingSession.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Lines.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Steps.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.ReadEnd.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/SpokenTitleAndEnding.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/OpenBookLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingCounts.cs` (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/TransportRow.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/SkipPlanner.cs` (over 20 lines), `src/Dino/DinoReader.Core/LeftStepBack.cs` (over 20 lines), `src/Dino/DinoReader.Core/PageFollower.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/CoverPagesTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PageSkipTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/LeftStepBackTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TitleEndingPiecesTests.cs` (under 20 lines), `.maestro/dino/*.yaml` (over 20 lines), `tools/desktop-vm/checks/dino-left-back.ps1` (over 20 lines), `tools/desktop-vm/checks/dino-page-turn.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (under 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.Core/CoverCounts.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/OpeningTitle.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Beat.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Premade.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/PlaylistReading.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingText.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Motion.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AutoPlayRulesTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReadingModesTests.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `PRIVACY.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `STORE.md` (under 20 lines), `tools/desktop-vm/checks/_lib.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-animal-sound.ps1` (under 20 lines), `tools/desktop-vm/README.md` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)

#### The owner's words (2027-01-01)

"1- when a book is opened, it should show the cover when it reads its title "the three little pigs"
2- the next and previous buttons, should jump the whole page, not a track/sentence/paragraph!
3- when the book ends and it says "and that was the three little pigs" is should show the back cover page."

Decision 184 records it. It replaces Slice 485 decision 3 (title and ending over the story pages), Slice 62's "Skip buttons move by one sentence", and the silent back cover of Slices 237 and 359.

#### Required behaviour (the owner's request, 2027-01-01)

**1. Cover while the title is read**

- A front cover page before page 1, like the back cover after the last page. The same cover picture the shelf shows, full size, with no sentence text.
- A book opened from the start opens on the cover. The title plays over it, then it turns to page 1 by itself when the story starts.
- It stays on the cover if the title is paused. If the book doesn't start by itself, it waits on the cover and Play starts with the title.
- No title sound in this language: straight to page 1, as today.
- Starting from the middle shows no cover and says no title, as today.
- Also for the free preview, a title recorded by the family, and a later playlist book ("Now, the story of …").
- The cover is not a numbered page: page 1 stays page 1, and it doesn't count in pages read, progress or usage counts.
- The Picture / Text switch is hidden on it, as on the back cover.

**2. Next and Previous jump a whole page**

- Next goes to the start of the next page, Previous to the start of the previous page, from anywhere on the page. A page is what the reader shows as one page: in text view one screen of text, on an open foldable one spread.
- Playing: reading continues from the first sentence of that page. Paused or stopped: only the page turns, with no sound, and Play then starts there.
- If the child swiped to another page, jump from the page on screen.
- Next on the last story page: the back cover with the ending line. Previous on the back cover: the last story page.
- Previous on page 1: the cover with the title. Previous on the cover and Next on the back cover do nothing. Next on the cover: page 1.
- Fast repeated presses move one page each, both ways. The "Left" fix of Slice 769 A7 (`LeftStepBack`) keeps working per page, or goes if it is no longer needed.
- Same for the arrow keys on Windows.
- Labels and tooltips become "Next page" / "Previous page" in every language.
- Kept: a tap on a sentence reads from it; in a playlist the two buttons move between stories; Next on the last page of a free preview opens its end page.

**3. Back cover while the ending is read**

- When the last story page is finished, turn to the back cover, then play the ending line over it. It stays there, with "Read again" as today.
- The button shows Pause while the ending line plays, and "Read again" only after it. "Read again" starts from the cover with the title.
- No ending sound: still turn to the back cover when the story ends.
- No back cover in the book (Good Enough): stay on the last page, as today.
- Playlist: the back cover during the ending line, then the next book as today.
- Free preview: its ending stays as it is today.
- If the child has swiped away to another page, don't pull them to the back cover.

#### Suggested by this session, shown to the owner in the plan (answer: "plan it", no changes asked)

1. The whole cover picture shows, with the book's colour around it; on an open foldable one cover in the middle. Filling the screen would cut the printed title sideways.
2. A cover picture but no title sound: the book opens on page 1. Previous on page 1 still shows the cover, silently, and Play there starts page 1.
3. Good Enough has a live credits page today (`BackCoverPages.cs`, no `BackPicture`), reached by a swipe. It stays for a swipe; the story ends on the last story page and Next does nothing there.
4. The events on the `**Analytics:**` line.

#### Gaps settled from the code (decided by this session)

- No cover picture (`Story.CoverImageFile` is null, some family-made books): no cover page; any title is said over page 1, as today.
- The title is said once per opening: Next from the cover, or Previous to page 1 from page 2, does not repeat it. Previous from page 1 to the cover says it again, as the owner asked. Today every read from sentence 0 says it, so the jump needs an "opening already said" option.
- A page with no words: Next and Previous stop on it; while playing it shows for the silent beat, then reading goes on.
- A sentence or family recording that spans two screens: if it is already playing, Next turns the screen and the sound carries on; otherwise it plays from its start, and the screen stays where the child went.
- Next to the back cover while paused: no sound; Play there plays the ending line, and "Read again" comes after it.
- Playlist with no ending sound: the back cover shows for the silent beat before the next book opens.
- No back cover at all (family-made books): Next on the last page does nothing.
- Lock screen and notification buttons are unchanged (they only move between playlist stories, `ReadAloudService.cs`).

#### Code facts (read by a `ground-in-code` agent, origin/main 9a6d5dd45)

- Nothing tells the page that the title starts or ends: `MarkSentence` ignores both lines (`ReadingSession.Steps.cs:190-200`), and `SentenceChanged` for sentence 0 fires before the title. New signals are needed, also for a paused, failed or skipped title and while the sound pack loads. A recorded page 1 reads the title as a separate read (`ReadingSession.Lines.cs:57-68`).
- Places that take surface index 0 as page 1: the page label (`ReadingPage.xaml.cs:965`, `FoldLayout.PageNumberShown`), lock-screen progress (`ReadAloudService.cs`), the preview's last screen (`ReadingPage.Preview.cs:445-462`), `_shownPages[CurrentPage]` (`ReadingScreenLayout.cs`), `OpenBookLayout.cs:82`, the "surface page turned" logs.
- Turning the phone keeps the back cover through `_onBackCover` (`ReadingSurface.cs`); the front cover needs the same. `SpreadPages` has its own back-page code.
- `Finished` opens the next playlist book at once (`ReadingPage.xaml.cs:900-912`).
- "Read again" shows whenever the back cover does, also in the Windows tooltip (`TransportRow.cs:181`) and the foldable's end text (`OpenBookLayout.cs:143-156`).
- Jumps start from the shown page, never from `CurrentSentence` (it stays on the last sentence during the ending).
- `ReadingPage.xaml.cs` is near its 1200-line test limit and `ReadingSession.cs` has a 500-line limit: new code goes in partial files.
- `ReaderSchema.Version` stays, unless `Story.cs` or `StoryEndingLine.cs` changes (`reader-schema-bump`).

#### Work (one branch, tests first in each item)

- [x] **1. Cover.** The front cover page in the single page and the spread, the title start and end signals, the turn to page 1, rotation, the hidden switch, unchanged page numbers.
- [x] **2. Whole pages.** Jumps by the shown page for the buttons and the arrow keys, with the settled cases above; `LeftStepBack` per page or removed; the labels in all 22 `AppResources` files.
- [x] **3. Back cover.** Turn at the end of the story, the ending line, then "Read again" from the cover; the playlist hand-over; a child who swiped away is left alone.
- [x] **4. Events.** The five new events, each with a test for its moment, once, with its fields; the covers never count as pages read.
- [x] **5. Test scripts.** The Maestro flows and VM checks that press "Next sentence" / "Previous sentence" or expect page 1 on opening; `dino-left-back.ps1` is rewritten for pages.

Built 2027-01-01 in a cloud session, which did not build the app heads or run a flow or VM check; the device runs came on 2027-01-02 (below). Done 2027-01-02, after #3039 merged: the sentence about the cover counts is in `site/dino/privacy.html` and `STORE.md` (`PRIVACY.md` had it), and the effective date in `site/dino/privacy.html` and `PRIVACY.md` is 2 January 2027. Still to add: the same sentence and date in `elinsoft-ltd/elinsoft-site` (`src/pages/dino/privacy.astro`), with this merge; `privacy-in-step.yml` is red until that page is live.

#### Device checks (2027-01-02)

- S21, by hand, English and Persian: passed (cover, page 1 by itself, Next and Previous, silent cover; in English, the ending with Pause and then "Read again"). The Persian back cover flow passed.
- Windows VM: the cover, the page turns and `dino-left-back` passed, with no sound; Persian not run.
- Open foldable emulator, English and Persian: passed after the fix (cover, page 1 and back, back cover; the free preview's cover in English).
- Found and fixed: the foldable's cover had the title and buttons over it; two log markers in the Android flow were wrong.

#### Tests

- Order: cover with title, page 1, last page, back cover with ending.
- Next and Previous from the first, a middle and the last sentence of a page, while playing and while paused.
- A page with one sentence, a page with no words, a page that is a family recording, a text page split over 2 screens.
- Title or ending sound missing, and a book with no back cover.
- Turning the phone on the cover and on the back cover stays there.
- Playlist and free preview as written above.
- Page numbers and usage counts don't change.

**With the merge (worker/CLAUDE.md, Slice 737):** `elinsoft-site` `src/pages/dino/privacy.astro` gets the same cover-count sentence (same wording, with "and whether its title was said over the front cover") and date as `site/dino/privacy.html`, merged together with this pull request, else `privacy-in-step.yml` goes red. Its draft PR #17 edits the same page.

#### Verification

- Android phone, iPhone simulator, Windows and one open foldable, in English and Persian: open a book, let it read the title, press Next and Previous, let it end.
- Screenshots of the cover page on each go to the owner: there is no mock for it.

#### Hold before the merge (owner, 2027-01-01)

"Send me screenshots of the cover page on each: there is no mock for it, so I want to see it before release. Don't send anything to a store until I say so." A merge sends the app to Google Play's internal testing and TestFlight by itself (`release-dino.yml`), so the PR stays a draft until the owner has seen the cover screenshots and says go.

Lifted 2027-01-02: the owner saw the cover pictures and answered "814 ok". The coloured bands beside the cover on wide screens are accepted as they are. The merge ships to Play internal testing and TestFlight only; no store write.

#### From review

- Device check, 2027-01-02: `page-buttons-and-front-cover.yaml` now expects `[Usage] cover_shown` and `[Usage] cover_left` without `silent` / `next`. Both details depend on whether the test book's English sound pack, fetched by the app at launch, has arrived before the book is opened (on the S21 it had: `title`, then `itself` when the hook's `page=1` moved past the cover). `CoverPagesTests` still pins each detail.
- Skipped #2 (`reviews/s814-medium.md`): "On an open foldable's preview cover the language control now sits on the picture." - small: the phone's preview cover already carries the same control on the picture (Slice 698 B4); show it to the owner in the cover screenshots.
- Fixed finding #1 (s814-medium.md): src/Dino/DinoReader.Core/FoldLayout.cs, .maestro/dino/page-buttons-and-front-cover.yaml - tests/Dino/DinoReader.Tests/CoverPagesTests.cs
- Fixed finding #3 (s814-medium.md): src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs - tests/Dino/DinoReader.Tests/CoverPagesTests.cs
- Fixed finding #4 (`reviews/s814-medium.md`, its Outcome section): the flow's clearState comment in `.maestro/dino/page-buttons-and-front-cover.yaml`.
- review read: `reviews/s814-high.md` findings 4/4 "Next on the last page while playing counts the book as finished."
- review read: `reviews/s814-medium.md` findings 4/4 "In the free preview the cover's buttons always sit on the right page."
- Skipped #1 (`reviews/s814-high.md`): "Next on the last page while playing counts the book as finished." - small: the owner decides whether a finish reached that way should count; not changed in this pull request.
- Skipped #2 (`reviews/s814-high.md`): "An ending-only or silent-beat read counts as a new `read_started`." - small: not promoted to important, so left unfixed.
- Skipped #3 (`reviews/s814-high.md`): "the hook now logs `page=0` for the front cover." - small: a Debug test hook, not promoted to important, so left unfixed.
- third review: the cover-count privacy sentence was added after both earlier reviews (`reviews/s814-third-medium.md`, 1 important, fixed).
- Fixed finding #1 (s814-third-medium.md): site/dino/privacy.html, PRIVACY.md, STORE.md - tests/Dino/DinoReader.Tests/CoverPagesTests.cs
- Applied in the docs pass (`reviews/s814-high.md` #4, the five events had no catalogue rows): `docs/analytics/events/slice-814.md`.
- Suite run (`reviews/s814-tests.md`): `scripts-node-owner` exit 0 at head f17ea75c7bf0.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/Reading/ReadingPage.Covers.cs:306 Next on the last page while playing counts the book as finished; the owner's call (reviews/s814-high.md #1)
- src/Dino/DinoReader.App/Reading/ReadingSession.Lines.cs:165 an ending-only or silent-beat read counts as a new `read_started` (reviews/s814-high.md #2)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Motion.cs:41 missing space before `$` in the turn-page test hook's log call (reviews/s814-high.md #3)
- A wide back cover is cropped (not changed by this slice).

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`:

- The front cover is one page before page 0 (`FrontCoverPages`, `SkipPlanner.FrontCoverPage`) with no sentences: story page numbers, progress and counts never include it, so code that turns a surface page into a sentence or a page number allows for it. Next and Previous jump from the page on screen, never from `CurrentSentence` (it stays on the last sentence during the ending line). (Slice 814: docs/plan/slices/814-dino-cover-whole-pages-back-cover.md)

#### Not yet verified

- [session] iPhone simulator: `ios-page-buttons-and-front-cover.yaml` passed on 7a6a87336 (run 53244093056, silent cover in English only); Persian, the title and ending sound and "Read again" were not run on iPhone.
- [phone] No device run on the code after the last merge of main (7a6a87336); its build and GitHub checks are green.
- [session] Windows VM: the title and ending sound; Persian on Windows.
- [phone] Leaving the front cover by a swipe and by closing the book.
- [phone] A real fold phone (only the open foldable emulator was run).
- [phone] The page-buttons-and-front-cover flows were not re-run after their log marker fix.
