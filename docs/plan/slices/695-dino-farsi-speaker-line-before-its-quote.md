### Slice 695 — Dino: Farsi reads a speaker line written before its quote in the right place, and book titles come from the book
**Product:** Dino

*In progress (claimed).*

*Plan-cleanup check 2026-12-21: keep open, nothing built, no outside waits. `origin/main` still has `ReaderSchema.Version = 1`, no page-break handling in `SpeakerFirst.cs`/`SegmentSentenceSplitter.cs` (last touched by Slice 491 and the language slices), and `ShippedTitles.cs` still holds the old rows (X Marks the Treasure! fa «ایکس یعنی گنج!», line 302; Freddy fa already reads «فردی و دمپایی روفرشی», line 322). No PR for items 1-4 exists. The Added-2026-12-21 owner question (drop a repeated speaker line across a page turn) is not a wait: it stays out of the build until the owner answers, listed as an Outstanding line in the index.*

**Touches:** `src/Dino/DinoReader.Core/SpeakerFirst.cs`, `src/Dino/DinoReader.Core/SegmentSentenceSplitter.cs`, `src/Dino/DinoReader.Core/ReaderSchema.cs`, `src/Dino/DinoReader.App/ShippedTitles.cs`, `tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs`, `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs`, `tools/dino/DinoReader.BookBuilder/SpeakerFirstBaseline.txt`

**Source.** Owner, 2026-12-20, second review of Freddy and the Slipper (comments on the review page). Page 6: "it is repeating the same \"Goft\" it should be 1 or the other". Page 11: "wrong order I assume. The next sentece is still read by tummy's voice". X Marks the Treasure!, title: "marks is translated wrong in all 3 titles. \"X jaye ganj ro neshoon mide\" is right".

**Why.** The Farsi (and Arabic) reading order is built by `SpeakerFirst.Join` (Slices 254, 280, 491). It handles a line written quote first, speaker line after ("...," said X.). Two shapes in Freddy and the Slipper come out wrong, read on 2026-12-20 from `dump-sentences freddy-and-the-slipper --lang fa` and the book's `story.md`:

1. **A speaker line written before its quote** (page 11): `"A clog?" asked Tummy. "A flip-flop?" Said Freddy, "Oh! Wait! Now I know!`. "A flip-flop?" is Tummy's (the dump gives it speaker Tummy, and it is recorded in Tummy's voice), "Said Freddy," introduces the quote after it. The join treats "Said Freddy," as the tag of the quote before it and moves it in front: «فردی گفت،» is heard, then Tummy's voice says «دمپایی لاانگشتیه؟». The book's own translation table shows the same wrong pairing (`"A flip-flop? ‖ Said Freddy,"`).
2. **A sentence that runs over a page turn** (pages 6 and 7): page 6 ends `Said Freddy, "Er... not."` and page 7 starts `"I know!" whispered Freddy.` The pieces "Er...", "not.", "I know!" and "whispered Freddy." share one sentence number (28), so page 7's speaker line is moved in front of page 6's words: «فردی گفت، فردی یواشکی گفت. اممم... نه.» and page 7's «فهمیدم!» has no speaker line. Jack and the Beanstalk pages 5 and 6 have the same page-turn join (`"Are you lost?"` / `"I think she lives up in the clouds," said Jack.`), there without an audible fault.

**Titles.** A store book's Farsi title lives in its `titles.json`, and the store row shows it (`ShippedTitles.ShownInStore` prefers the listing's own titles). The shelf after download reads `ShippedTitles.ForBook`, the table in code, which still holds the old Farsi titles of the three books corrected on 2026-12-20 (X Marks the Treasure!, Freddy and the Slipper, Jack and the Beanstalk). The SKILL says a store book needs no row there; these rows are from before `titles.json` existed.

**Decisions (decided by the planning session, not the owner).**
- The fix is in the reading code, not in the books' English text: the owner's verse stays as written.
- A page turn always ends a sentence for the join: no tag is moved across it.
- A tag followed by a comma and an opening quote belongs to the quote after it and stays where it is written (it is already speaker first).
- This changes how a book is read, so `ReaderSchema.Version` goes up (`.claude/skills/reader-schema-bump/SKILL.md`) and the Farsi and Arabic manifests of affected books are rejoined with `join-audio` (no new recording: only the order changes).

**Added 2026-12-21 (owner, Jack and the Beanstalk page 5: "why it says twice that jack goft? it is the same person. 1 time is enough").** Page 5 reads «جَک گفت. سلام مُرغ کوچولو. جَک گفت. گم شدی؟»: the second speaker line is page 6's, pulled back over the page turn (item 2 puts it on page 6). Item 2's test also checks that page 5 holds one «جَک گفت.». **Decision (owner, 2026-12-21, run-all-waves start question): drop it.** When the same speaker goes on talking on the next page, that page starts straight with the words, with no second «جَک گفت.»; build it with item 2 and test it on page 6.

**Work items**
- [x] 1. `SpeakerFirst`: a dialogue tag that ends with a continuing mark and is followed by an opening quote is the tag of the quote after it; it is never moved in front of the quote before it. Test with the Freddy page 11 line (expected order: asked Tummy, A clog?, A flip-flop?, Said Freddy, Oh!, Wait!, Now I know!).
- [x] 2. A page break ends the sentence: no piece of the next page shares a sentence with the page before, in the splitter and in the join. Test with Freddy pages 6 and 7 and Jack pages 5 and 6.
- [x] 3. Raise `ReaderSchema.Version`; update `SpeakerFirstBaseline.txt`; run `join-audio` for the books whose order changes (at least freddy-and-the-slipper and jack-and-the-beanstalk; `check-speaker-first` names the rest) and `check-audio` for them; save through the content store (`content.mjs push`).
- [x] 4. `ShippedTitles.ForBook`: the shelf shows a downloaded store book's title from the book's own titles (the installed listing's `titles`), the code table only for a book that has none; correct or drop the Farsi rows of the three books. Android and iOS and Windows share this code; one test on the title choice.

**Verification**
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (SpeakerFirstTests, ReaderSchemaTests, the title test).
- `dump-sentences freddy-and-the-slipper --lang fa`: page 6 holds one speaker line before «اممم... نه.», page 7 starts with «فِرِدی یواشکی گفت.» then «فهمیدم!», page 11 reads Tummy's two questions before «فِرِدی گفت،».
- `check-audio freddy-and-the-slipper jack-and-the-beanstalk` prints no gap.
- On a phone (Android and iOS), Freddy in Farsi: pages 6, 7 and 11 are heard in that order, and the shelf shows «فِرِدی و دمپایی روفرشی».

**Not yet verified (cloud build, 2026-12-22)**
- Item 3 ran on the owner's PC (2026-12-23): content PR elinsoft-ltd/dino-content#17 (not merged), `content.lock` points to it; `SpeakerFirstBaseline.txt` needed no line; all 483 packs rebuilt with new listening tracks. The superseded listening tracks stay listed in `files.json`. One manifest entry of a dropped repeated speaker line was removed by hand in Jack and Red Riding Hood (fa, ar): `join-audio` has no option for it.
- Two tests fail with the content pulled, both in files outside the Touches line: `PremadeAudioTests.PiecesAsync` leaves out `pageStarts: story.PageStarts()` (the app passes it), and `AudioPackTests.EveryCommittedPackRecord...` expects a 64-character hash (schema 2 adds `+2-1`). With both one-line fixes the run is 6914 passed, 0 failed, 1 skipped.
- The phone checks above were not run.
- Item 2: the join and the splitter stop at a page turn (`SpeakerFirst`, `SegmentSentenceSplitter`); the sentence numbers `StorySentences.Build` hands out still run over a page turn (that file is not on the Touches line), so the highlight sentence of a piece after a turn may still equal the one before it.
- Item 2 drop rule: the second speaker line of the next page is dropped only when the same speaker goes on and the line is the very same text as the previous page's last speaker line (Jack: "said Jack."); Freddy page 7 keeps "whispered Freddy.".
- Item 4: the shelf and reading screen already take the book's own table first (`ShelfTitleChoice`, `StoryTranslator.TitleAsync`); the code table is the fallback. X Marks the Treasure! fa is now «ایکس جای گنج رو نشون می‌ده!»; Freddy's fa row was already right; Jack's fa row is unchanged (no corrected wording in the slice).
- Cloud test run: the bump makes 72 more `DinoReader.Tests` fail (fixtures that list packs with schema version 1: AudioPackStoreTests, ShelfAudioPlanTests, FreePreviewTests, AudioPackDueTests and others); those files are outside the Touches line and are not changed. 280 tests fail with or without the change (private book content missing here).
