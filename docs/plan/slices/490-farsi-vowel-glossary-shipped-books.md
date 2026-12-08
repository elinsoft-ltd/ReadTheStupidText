# Slice 490: Farsi vowel glossary in every shipped book
**Product:** Dino

*Built (merged 2026-12-06, PR #1574, 4d6cd8f03; not live until the driver's batched release, since every merge that night used a [skip ci] subject); the ear check of the re-rendered clips is not yet done.* (Planned 2026-11-29.) From the user, listening to Happy Birthday Seagull in Farsi: "there are a few words that should be written with vowels in farsi. The translator should keep the glossary and always write it with proper vowel, so that the audio translator does not get it wrong. ... "Kashti" should always have the "A". I heard it be read as "Koshti". "Gonde" should always keep the "o". I heard it as "Gande"."

The glossary and the writer's rule are in `.claude/skills/dino-storytelling/farsi-vowel-glossary.md` (with Happy Birthday Seagull, same PR). New books follow it. This slice brings the books already in the store in line.

## Decisions (user, 2026-12-06)

- Ear check page (64 re-rendered clips with کَشتی or گُنده, 13 books; three-little-pigs had no re-rendered clip with the word): page: https://claude.ai/artifact/StZU2e7X1whURusa6CGUVT . **Passed (owner, 2026-12-06):** the owner listened to 20 of the clips, all read right; the check is passed. Rule: a spelling fix with the vowel mark gets a 5-clip sample check, never a full ear check of every clip.

**Touches:** `content/dino/{billy-goats-gruff,freddy-and-the-slipper,gingerbread-man,goldilocks,jack-and-the-beanstalk,lion-and-mouse,little-red-hen,love-from-seagull-island,red-riding-hood,three-little-pigs,tortoise-and-hare,town-mouse-country-mouse,ugly-duckling,x-marks-the-treasure}/translations/fa.json`, their `audio/fa/**` and clip manifests, `tools/dino/DinoReader.BookBuilder/BookCommands.cs` (check), `tests/Dino/DinoReader.Tests/**` (check test), this file.

## Work

- [x] For each book above (lines with کشتی or گنده on origin/main 2026-11-29: x-marks 17, love-from-seagull-island 7, red-riding-hood 7, billy-goats-gruff 6, jack 6, lion 5, little-red-hen 3, pigs 3, tortoise 3, ugly-duckling 3, goldilocks 2, town-mouse 2, freddy 1, gingerbread 1): write every glossary word with its mark in `fa.json`.
- [x] Re-render only the changed Farsi clips (`tools/dino/premade-audio`, batch mode), `build-listen-all` for fa, `check-audio <stem>` passes. (Run 2026-12-06 in the worktree: `check-audio` over every book printed `All 270 audio manifests line up with the sentences the app reads.`, exit 0; `check` printed `All 18 books are current.`, exit 0.)
- [ ] One PR; the merge uploads the books (store books need no stamp; a starter is stamped).
- [x] A check that fails a Farsi book containing a plain glossary word (BookBuilder `check`), so the rule holds without anyone remembering it.

#### Outstanding

- Orphan clips: goldilocks has 101 entries in `audio/fa` against 89 in its manifest and tortoise-and-hare 90 against 80 (pre-existing; old clips of re-worded lines stay tracked). Delete the clips no manifest names, or make `check-audio` warn about them: a separate cleanup, not this slice.

#### From review

- Marks tables (`reviews/s490-farsi-vowel-glossary-medium.md` #1): kept the plain keys in `fa.marks.json` and made `tools/dino/sound-words-test/apply_marks.py` map the glossary's written forms back to plain before matching (`unmark_glossary`), so a re-run gives the same spoken text; `FarsiGlossaryTests` checks the script lists the same glossary rows.
- Skipped #1 (`reviews/s490-farsi-vowel-glossary-high.md`): "The glossary check only matches the exact Persian spelling." - exact spelling is the glossary's rule; no book has another form.
- Skipped #2 (`reviews/s490-farsi-vowel-glossary-high.md`): "The check flags every plain کشتی, but کشتی also means wrestling (read "koshti"), and the only offered fix is the ship form; no per-book exception." - the wrestling sense is rare and the glossary decides.
- Skipped #3 (`reviews/s490-farsi-vowel-glossary-high.md`): "Old clips for re-worded lines stay tracked; only the old listen-fa-v*.m4a files were deleted." - pre-existing orphan clips belong to a separate cleanup (see Outstanding).
- Skipped #4 (`reviews/s490-farsi-vowel-glossary-high.md`): "The glossary lives in three places: the md table, the FarsiGlossary constant, and the hand-written grep pattern `کشتی|گنده`." - a nit.
- Skipped #2 (`reviews/s490-farsi-vowel-glossary-medium.md`): "Glossary check compares only the exact Persian spelling, Ordinal." - exact spelling is the glossary's rule.
- Skipped #3 (`reviews/s490-farsi-vowel-glossary-medium.md`): "کشتی also means wrestling (read "koshti"); the check flags every plain کشتی and offers only the ship spelling, no per-book exception." - the wrestling sense is rare and the glossary decides.
- Skipped #3 (`reviews/s490-farsi-vowel-glossary-check.md`): "tools/dino/sound-words-test/apply_marks.py:67, nit (latent: no current book has both a marks file and plain-keyless کشتی; the two books with a marks file, gingerbread-man and three-little-pigs, hold only گنده keys, and the books that write کَشتی have no marks file)." - latent, no book has both today.
- Skipped #4 (`reviews/s490-farsi-vowel-glossary-check.md`): "tests/Dino/DinoReader.Tests/FarsiGlossaryTests.cs:67, nit. The apply_marks.py test only searches the file text for the tuple, it does not run unmark_glossary, so a break in the ezafe/key match (medium finding 1) would not fail it." - the C# suites do not run Python; the script-text check is the scope of this test.
- Skipped #5 (`reviews/s490-farsi-vowel-glossary-medium.md`): "Clips for re-worded lines stay tracked; goldilocks has 101 clips on disk against 89 in its manifest, tortoise-and-hare 90 against 80." - pre-existing orphan clips belong to a separate cleanup (see Outstanding).
- Applied (`reviews/s490-farsi-vowel-glossary-medium.md` #4, `reviews/s490-farsi-vowel-glossary-check.md` #1, #2): a malformed or null-valued `fa.json` is one problem line in `check`, not a crash; null cases added to `FarsiGlossaryTests`. Also applied: high #5 (the `check-audio` / `check` run is recorded above).
- Skipped #1 (`reviews/s490-farsi-vowel-glossary-check2.md`): "Glossary check matches the plain word anywhere, so a different word containing it" - substring matching is the glossary rule; the verb-form collision (کشتی as "you killed") is a rare cosmetic flag.
- Skipped #2 (`reviews/s490-farsi-vowel-glossary-check2.md`): "The glossary lives in three hand-kept copies" - the tests track the three copies in one direction (C# rows must appear in the other two), which is enough.
- Skipped #3 (`reviews/s490-farsi-vowel-glossary-check2.md`): "WithoutGlossaryMarks replaces every written form with its plain form across the whole text" - hiding the glossary marks in that test is the helper's purpose.
- Skipped #4 (`reviews/s490-farsi-vowel-glossary-check2.md`): "unmark_glossary unmarks the whole text before apply" - no current book has a marks file and a keyless glossary word.
- review read: reviews/s490-farsi-vowel-glossary-high.md findings 5/5 "The glossary lives in three places: the md table, the FarsiGlossary constant"
- review read: reviews/s490-farsi-vowel-glossary-medium.md findings 5/5 "Clips for re-worded lines stay tracked; goldilocks has 101 clips on disk"
- review read: reviews/s490-farsi-vowel-glossary-check.md findings 4/4 "A null value in fa.json"
- review read: reviews/s490-farsi-vowel-glossary-check2.md findings 4/4 "unmark_glossary unmarks the whole text before apply"
- Suite: PASS, recorded in `reviews/s490-suite.md`.

#### Not yet verified

- [x] Ear check of the glossary words (کَشتی, گُنده): passed by the owner 2026-12-06 (20 clips heard, all right).
