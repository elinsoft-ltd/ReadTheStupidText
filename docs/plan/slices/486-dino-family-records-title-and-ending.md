### Slice 486 — Dino: families record the title and the ending line too
**Product:** Dino

*Plan-cleanup check 2026-12-23 (21:04 run, origin/main f79253957 fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding/TitleClip/EndingClip in src, tests and .maestro finds nothing; `RecordTitleEndingTests.cs` and `record-title-and-ending.yaml` do not exist; RecordPage.cs last changed by 557 (3ef901b35, 2026-12-09). Starts-after met (485 built, in slices-done). RC2/RC3 design files are on main. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-21 (14:00 run, origin/main b41d3e09d fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds only BookSheet record-pill labels; RecordPage.cs last touched by 557/481/403. Starts-after met (481, 485 built). All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-18 (02:49 run, origin/main 583b9cf71 fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds only BookSheet record-pill labels; RecordPage.cs last touched by 557/481/403. Starts-after met. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-16 (03:03 run, origin/main ca26fbade fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds nothing; RecordPage.cs last touched by 557/481/403. Starts-after met. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-16 (00:12 run, origin/main fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds only BookSheet record-pill labels; RecordPage.cs last touched by 557/481/403. Starts-after met. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-15 (19:00 run, origin/main fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds only BookSheet record-pill labels; RecordPage.cs last touched by 557/481/403. Starts-after met (485 built, #1976). All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-13 (14:48 run, origin/main fetched): keep open, not started. Slice 485 is built (#1976 MERGED 2026-12-13T03:42Z; slices-done row "built"), so Starts-after is met. `git grep` for the record title/ending symbols in src, tests and .maestro finds nothing; RecordPage.cs last touched by 557/481/403, none by this slice. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-13 (11:41 run, origin/main fetched): keep open, not started. `git grep` for RecordTitle/RecordEnding/TitleStep/EndingStep/FamilyTitle/FamilyEnding in src, tests and .maestro finds only BookSheet record-pill labels; RecordPage.cs and StoryVoicing.cs last touched by 481/557/485/572, none by this slice. plan.md row says "planned (not started; 481 and 485 built)", which is correct. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-12 (21:24 run, origin/main 4da6ef538): keep open, not started. `git grep` for family title/ending record steps in src, tests and .maestro finds nothing (only BookSheet record-pill labels); `StoryVoicing.cs` lines 72 and 142 still play the narrator's title/ending (Slice 485 pieces exist). All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-12 (08:33 run, plan.md at 13742c9da): keep open, not started. Slice 485 row on origin/main is still "planned" but now has #1928 and #1930 merged (item 1 and rendering built: `StoryVoicing.cs` line 142 plays the narrator's title/ending via `SpokenLine.Title` and `StoryEndingLine.Ending`); 18 books still to render. No family title/ending record step in src (git grep). All 5 items open, own work, no outside waits; nothing moved out. Starts-after (481 built, 485 pieces exist) is a start condition only.*

*Plan-cleanup check 2026-12-11 (20:37 run): keep open, not started. origin/main: Slice 485 row still "planned (not started)", no title/ending clip code in src (git grep finds only BookSheet record-pill labels), RecordStepRules present. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-10 (22:39 run): keep open, not started. origin/main 43f46991f: Slice 485 row still "planned, not started"; git grep for title/ending clip code in src and tests finds only unrelated BookSheet record-pill labels. All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-09 (22:12 run): keep open, not started. Re-read: Slice 485 row still "planned, not started", no title/ending clip code in src (git grep on origin/main), RecordStepRules built (481, later refactored by 557). All 5 items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-09: keep open, not started. Re-read origin/main: Slice 481 built (#1642, in slices-done), Slice 485 still "planned, not started" in plan.md, no code built. Starts-after unmet for 485 only (a start condition, not a wait). All 5 work items open, own work, no outside waits; nothing moved out.*

*Plan-cleanup check 2026-12-08: keep open, not started. Slice 481 is built (RecordStepRules in src/Dino/DinoReader.Core/RecordStepRules.cs on origin/main; its row merged #1642). Slice 485 is still planned and no title/ending clip code is in src, so Starts-after is met for 481 only. All 5 work items open, all own work; no outside waits.*

*Plan-cleanup check 2026-12-05 (older; its "481 not built" claim is now wrong): keep open, not started. Slices 481 and 485 are still "planned" in plan.md on origin/main, and git grep finds no RecordStepRules, no title or ending clip code in src; so the Starts-after condition is unmet (a start condition, not a wait inside the work). All 5 work items open and are own work. Not in the DinoReader RTST-maintenance scope. No claims wrong.*

*Built 2026-12-24, merged as PR #2491 (8859cdbb9); checked on the S21 with a Debug build, not yet verified on an iPhone or the Windows head.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/RecordViews.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryVoicing.cs` (over 20 lines), `src/Dino/DinoReader.Core/` (whole folder: the files are not chosen yet) (recording piece ids for title and ending), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/RecordStepRulesTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/RecordTitleEndingTests.cs` (new) (over 20 lines), `.maestro/dino/record-title-and-ending.yaml` (new) (over 20 lines).

**Starts after:** Slice 485 (met: 485 built, #1976; the title and ending pieces exist).

*2026-12-17: the wait on the earlier record-page slice (number 481) left this line. It was met on 2026-12-07 (built, merged #1642), but the night picker could not find that pull request by its title and kept this slice out of two nights.*

## Why

A book read in a parent's voice that switches to the narrator for its title sounds odd.

## Decisions (owner, 2026-11-29)

1. Accepted in RefineScope: when the family records a book, the recording flow gets two short extra steps, the title and the ending line; if they skip them, the narrator's clips play.
2. Owner, 2026-11-29, Claude Design canvas (RC2): the book's name is a new first step before page 1: the cover, the title in big type, "Say the book's name:".
3. Owner, 2026-11-29, Claude Design canvas (RC3): the ending line is a new last step after the last page: the last page's picture, "Say the ending:", the line in the book's language, and a green "Recorded · m:ss" tag once recorded.
4. Owner, 2026-11-29, Claude Design canvas (note `rec`): the same button rule as Slice 481 on both steps (not recorded = Skip + Record; recorded = Record again + Next, Finish on the last step; recording = Stop only; Skip and Next never together; spaces kept). There is no Done button on the last step: Finish does that. The title step (RC2) keeps today's Done in the header, as the mock shows.

## Work

- [x] 1. Two record steps: the book's name before page 1 (RC2) and the ending line ("And that was the story of …" in the book's language, shown as the line to read, RC3) after the last page. Same buttons and rules as a page, per Slice 481's `RecordStepRules` (Skip + Record, Record again + Next, Stop only while recording). The ending step is the last step, so its Next reads Finish and its header has no Done; the last page line is no longer the last step and keeps the buttons a page has today.
- [x] 2. Playback uses the family's title or ending clip when it exists, else the narrator's (Slice 485), else nothing.
- [x] 3. Backup and restore carry the two new clips like page clips.
- [x] 4. Android, iOS and the Windows head the same.
- [x] 5. Tests: clip choice per case; the buttons per step state on the title and ending steps (no Done on the ending step); flow script records the title step and the ending step.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section), boards RC2 (`RecordTitle.dc.html`), RC3 (`RecordEnding.dc.html`) and the canvas note `rec` in `canvas.json`. Visual values (colours, sizes, copy) are read from those files, not repeated here. The canvas board titles say "Skip only" (RC2) and "Next only" (RC3); the frames and notes show Skip + Record and Record again + Finish, and the frames win.

- RC2 (1 frame): header "Record the book's name", sub-line "The book's name · before page 1", "Done" in the header; the cover picture with "The Three Little Pigs" in big type; prompt "Say the book's name:"; buttons Skip and Record (nothing recorded yet, no Next).
- RC3 (1 frame): header "Record the ending line", sub-line "The ending · after the last page"; the last page's picture; prompt "Say the ending:"; the green tag "Recorded · 0:03"; the line "And that was the story of The Three Little Pigs."; buttons "Record again" and "Finish". No Done in the header. Not recorded yet it looks like RC2 (Skip and Record).
- The pictures are stand-ins; the app shows the book's own cover and last page. The canvas captions under each board (what each state shows) are mock text, not UI.

New strings (all languages; language rule, `src/Dino/DinoReader.App/CLAUDE.md`; layout never mirrors): "Record the book's name", "The book's name · before page 1", "Say the book's name:", "Record the ending line", "The ending · after the last page", "Say the ending:", "Recorded · {m:ss}", "Record again" and "Finish" where not already present. The ending line's wording per language is Slice 485 item 1.

**Plan changed to match the mock (2026-11-29):**
- Old Design line ("until it arrives they reuse the page record layout") is replaced by RC2 and RC3 above: the title step shows the cover and the name in big type, the ending step shows the last page's picture with a "Recorded" tag.
- Old item 1's "same buttons and rules as a page" is made exact: the button table of Slice 481; no Done on the last step. Mock line: "No Done on the last step: Finish does that."

## Verification

- S21 and iPhone: record a book's title and ending, play it: both in the parent's voice; skip them on another book: the narrator says them. On the ending step: not recorded shows Skip + Record; after recording, Record again + Finish and no Done; while recording only Stop.

*Changed while building:*

- The mock headings ("Record the book's name", "Record the ending line") are not drawn: the header shows the book title, as the mock frames do. The Design lines above that call them headers are read this way.
- A saved title or ending has no Play (mock RC3); it can be heard in "Listen and change". A new take not saved yet keeps Play (`src/Dino/DinoReader.Core/RecordStepRules.cs:47`).
- An older book with a recorded first or last page now also says the title or ending, the narrator's if the family recorded none (`src/Dino/DinoReader.App/Reading/ReadingSession.Lines.cs:57-80`).
- "Record the rest" does not ask again for a skipped title; "Record again from the start" does (`src/Dino/DinoReader.Core/RecordLines.cs:42-44`).
- The onboarding recording has no title or ending step (`src/Dino/DinoReader.App/RecordPage.cs:164-167`).
- An older app version that saves the book again drops the two clips (not read in the code).

*Device check:* S21 (R3CR30FQT0V), Debug build. `.maestro/dino/record-title-and-ending.yaml` passed: title and ending both read in the family voice; the recorded ending step shows the empty slot, "Record again" and Finish; line spacing normal. `.maestro/dino/record-only-the-words.yaml` passed.

#### Not yet verified

- [owner] iPhone: the whole Verification line above.
- [session] The Windows head, run on a device.
- [phone] Skipping both lines so the narrator says them (covered by unit tests only).
- [phone] Play on a pending new take of the title or ending (added after the last device run, unit tests only).
- [phone] The other edited `record-*.yaml` flows: only `record-only-the-words.yaml` of them was run on a device.
- [owner] Native read of the new fa strings.

#### Follow-ups

Both are older than this slice, are not fixed and have no slice yet; each needs one.

- `src/Dino/DinoReader.App/RecordPage.cs:731-749`: Next moves on even when `CommitTakeAsync` fails to save a new take, so that take is lost and cannot be retried (`reviews/486-check-3.md`, "Noted outside this check").
- `src/Dino/DinoReader.App/RecordPage.cs`, `SaveFirstTakeAsync`: a failed first take stays in `_take`, so if a second take then saves, Next may save the failed one over it. Reported by a forked review and not checked (`reviews/486-check-2.md`).

#### From review

- review read: reviews/486-high.md findings 8/8 "Failure scenario: a parent records the book's name, then taps Done (the title step has Done)."
- review read: reviews/486-check.md findings 1/1 "the page is popped straight into `OnDisappearing`, which does not go through `LeaveByButtonAsync`"
- review read: reviews/486-check-2.md findings 4/4 "The take is held as the New take"
- review read: reviews/486-check-3.md findings 1/1 "a later change hides Play for a pending take in the views."
- review read: reviews/486-check-4.md findings 0/0 "each only appends class filters."

Applied: `reviews/486-high.md` #1 (the broken line of `record-only-the-words.yaml`), #2 ("Listen and change" when only the title or ending is recorded) and #3 (the old-take buttons and the swipe back are counted). `reviews/486-check-2.md` #1: the "Record again + Next" row of Decision 4 applies to a saved take; while a new take is pending the title and ending steps keep a page's row (Record again, Play, Next), so it can be heard before it replaces the old one. Small findings, left as they are (the 10 lines are also in docs/plan/small-findings.md):

- Small 4 (`reviews/486-high.md`): title said again when a recorded page 1 fails while paused and the user taps Play. Needs a corrupt recording plus a pause in the same instant.
- Small 5 (`reviews/486-high.md`): dropped spaces (`inPage =StoryRecordings`, `UseDinoInk=`, the shot-195 row of `screenshot-frames.json`). Formatting only.
- Small 6 (`reviews/486-high.md`): a book update that rewords a translated title keeps family clips that say the old name. Nothing shipping is known to reword a translated title now.
- Small 7 (`reviews/486-high.md`): `HasFamilyLine` now restarts a voiced read when the screen text arrives, which can say the title again. Reach unconfirmed, bundled translations are normally instant.
- Small 8 (`reviews/486-high.md`): a book fully recorded before this slice (or one whose ending was passed with Skip) gets the new step only by walking "Record again" through every line. The slice does not say how such a book adds them.
- Skipped #1 (`reviews/486-check.md`): "the iOS edge swipe leaves the title or ending step" - small, listed and not fixed in this PR.
- Skipped #2 (`reviews/486-check-2.md`): "caption has no key hint, though R still triggers it" - small, listed and not fixed in this PR.
- Skipped #3 (`reviews/486-check-2.md`): "Japanese and Chinese lines may sit tighter than the board on Android and iOS" - small, not measured on a device, listed and not fixed in this PR.
- Skipped #4 (`reviews/486-check-2.md`): "the recorded row is 352 units wide" - small, reach unconfirmed, listed and not fixed in this PR.
- Skipped #1 (`reviews/486-check-3.md`): "the flow header says a recorded step has no Play; true only once saved" - small, listed and not fixed in this PR.

Check pass 4 (`reviews/486-check-4.md`), on the test list change in `.claude/test-map.json`: no findings; it ran no test suites.
