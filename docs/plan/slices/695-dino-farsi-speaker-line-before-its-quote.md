### Slice 695 — Dino: Farsi reads a speaker line written before its quote in the right place, and book titles come from the book
**Product:** Dino

*Built 2026-12-23, [PR #2398](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2398) (head 9848a601f); shelf title, heard audio, real Android phone and iOS not yet verified.*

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

*Changed while building:*
- Item 3 ran on the owner's PC (2026-12-23): content PR elinsoft-ltd/dino-content#17 is merged (d5cd447) and `content.lock` points to its content; reader schema is 2; `SpeakerFirstBaseline.txt` needed no line; all 483 packs rebuilt with new listening tracks. The superseded listening tracks stay listed in `files.json`. One manifest entry of a dropped repeated speaker line was removed by hand in Jack and Red Riding Hood (fa, ar): `join-audio` has no option for it.
- New in the code: an optional `pageStarts` argument, `Story.PageStarts()` and `DialogueLine.TagsDropped`.
- Files touched outside the Touches line: `StoryTranslator.cs`, `Story.cs`, `StoryPieces.cs`, `StoryTranslation.cs`, `WrittenLines.cs`, `SentenceDump.cs`, `SpeakerFirstLines.cs`, `tools/dino/reader-schema/versions.json`, `content.lock` and further `DinoReader.Tests` files (pack fixtures follow the reader version, through the new `CurrentReader.cs`; `git diff --stat origin/main...HEAD` lists them).
- Item 2: the join and the splitter stop at a page turn (`SpeakerFirst`, `SegmentSentenceSplitter`); the sentence numbers `StorySentences.Build` hands out still run over a page turn, so the highlight sentence of a piece after a turn may still equal the one before it.
- Item 2 drop rule: the second speaker line of the next page is dropped only when the same speaker goes on and the line is the very same text as the previous page's last speaker line (Jack: "said Jack."); Freddy page 7 keeps "whispered Freddy.".
- Item 4: the shelf and reading screen already take the book's own table first (`ShelfTitleChoice`, `StoryTranslator.TitleAsync`); the code table is the fallback. X Marks the Treasure! fa is now «ایکس جای گنج رو نشون می‌ده!»; Freddy's fa row was already right; Jack's fa row is unchanged (no corrected wording in the slice).

**Checks run**
- `check-audio` (483 manifests), `check-speaker-first` and `check-schema` passed.
- Full tests: the `test-map.mjs run` exit code was 0.
- Android emulator, pages 6, 7 and 11: sentence order and piece counts match in the app log. The emulator had no audio pack, so the pieces were silent.
- Harness gap: `install-audio-pack` returns `NotFound` for a locally imported paid book (cause not checked).

## Review
- `reviews/s695-high.md`: 2 important, both fixed.
- `reviews/s695-medium.md`: 0 important.
- `reviews/s695-content-high.md`: 0 important.
- `reviews/s695-tests-medium.md`: 0 important.

#### From review
- review read: `reviews/s695-high.md` findings 7/7 "the new page-start cut has no test"
- review read: `reviews/s695-medium.md` findings 4/4 "a read that starts mid-book"
- review read: `reviews/s695-content-high.md` findings 0/0 "None, important or small."
- review read: `reviews/s695-tests-medium.md` findings 2/2 "committed-record test no longer checks the hash suffix"
- Applied, high #1: the dropped speaker line and the written-line tables and highlight.
- Applied, high #2: a paragraph break inside a page is no longer taken for a page turn.
- Closed since the review: high #3 (a splitter page-start test was added); medium #4 and tests-medium #1 (this file's notes are brought up to date).

#### Small review findings (not fixed)
- tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs:379 no test puts the Farsi/Arabic comma or question mark before a tag (reviews/s695-high.md #4)
- tests/Dino/DinoReader.Tests/ShelfTitleChoiceTests.cs:27 the new own-title test repeats the one above it and cannot fail for item 4 (reviews/s695-high.md #5)
- tools/dino/reader-schema/versions.json:3 the frozen reader commit `ddeccf3` was the main tip at branch cut; check that no reading-code commit landed after it (reviews/s695-high.md #6)
- docs/plan/slices/695-dino-farsi-speaker-line-before-its-quote.md:50 `ReaderSchemaTests`, on the Touches line, was not updated (reviews/s695-high.md #7)
- src/Dino/DinoReader.Core/SpeakerFirst.cs:313 a read that starts mid-book still puts the repeated speaker line in front, while the whole-book join drops it (reviews/s695-medium.md #1)
- src/Dino/DinoReader.Core/WrittenLines.cs:64 a table entry for a dropped line is never shown, and `SpeakerFirstLines` still counts the dropped line; no test covers the builder tools with one (reviews/s695-medium.md #2)
- src/Dino/DinoReader.Core/SpeakerFirst.cs:294 the page-break test is O(pieces x pages) per book (reviews/s695-medium.md #3)
- tests/Dino/DinoReader.Tests/AudioPackTests.cs:155 the committed-record test no longer checks the hash suffix after `+` (reviews/s695-tests-medium.md #2)

#### Not yet verified
- [phone] The shelf shows the Farsi title from the book.
- [phone] The audio is heard in order with the new listening tracks (packs not published, the emulator had no pack).
- [phone] Any real Android phone: Freddy in Farsi, pages 6, 7 and 11.
- [owner] iOS.
