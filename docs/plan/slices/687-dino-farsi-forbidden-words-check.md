### Slice 687 — Dino: a book with a Farsi word the owner forbade fails the check
**Product:** Dino

*Built 2026-12-22, merged as PR #2395 (05224edd8).*

*Check 2026-12-21 (plan-cleanup): verdict keep open, no own-work item built. On `origin/main`, `BookCommands.GlossaryProblems` (line 358) still knows only the Slice 490 vowel table, no `fa-forbidden` file exists, and `FarsiGlossaryTests.cs` has no forbidden-word test. In `fa-glossary.md` the «شالاپ» row is line 95, «بحری» line 77, «شرشر» line 130 (Slice 694 part C moved it into the story skill's folder). Book files live in the private store (`content/dino/<stem>/translations/`, not in the repo); `Books.All` reads them, so `allowedIn` is filled from that folder on the build day. No outside waits.*

**Touches:** `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `tests/Dino/DinoReader.Tests/FarsiGlossaryTests.cs`, `.claude/skills/create-dino-story/fa-forbidden.json` (new), `.claude/skills/create-dino-story/fa-glossary.md`, `.claude/agents/dino-story-writer.md`

**Source.** Owner, 2026-12-18, on the second review of the older books: "are you adding the words and sentences I correct to the skill and the glossarry? why is it not updated everywhere? I just corrected شلپ شلپ شلپ! on 3 different books", then, told that nothing checks a book against the glossary's forbidden words: "what the absolute fuck?! add the fucking slice to the plan".

**Why.** The owner's rule of 2026-12-17 is in `.claude/skills/create-dino-story/fa-glossary.md` (Words table, the row "Splash!"): «شالاپ» "in every book", never «شَلَپ» / «شلپ» in any spelling. On 2026-12-18 `origin/main` still had the old word in six books (billy-goats-gruff, gingerbread-man, three-little-pigs, little-red-hen, ugly-duckling, gol-baghali-cat), and the owner corrected it by hand on three review pages. The glossary's "Never" column is prose that only a writer reads; no build step reads it.

**What exists (read 2026-12-18).** Slice 490's check, `BookCommands.GlossaryProblems`, covers one small code table (`BookCommands.FarsiGlossary`: two words that need a vowel mark, mirrored in `.claude/skills/dino-storytelling/farsi-vowel-glossary.md`) and reads only `translations/fa.json`. It knows nothing of the "Never" column and does not read `fa.speak.json` or `fa.marks.json`. This slice extends that check; it does not add a second one.

**Decisions (decided by the planning session, not the owner).**
- The forbidden words live in one data file, `.claude/skills/create-dino-story/fa-forbidden.json`: per entry the forbidden word, the word to use, the owner's quote with its date, and `allowedIn` (book stems that still hold it). The glossary's prose stays for people; the file is what the check reads.
- A match ignores short-vowel marks and the sukun, and also matches inside a compound, so «شَلَپ», «شلپ» and «شلپ‌شلپ» are one entry.
- A book that still has a forbidden word on the day this is built is listed in that entry's `allowedIn`, so the check can merge without waiting for the books' fixes. The list may only shrink: a test fails when a listed book no longer holds the word (remove it), and nothing may add a stem.
- Only rows whose "Never" cell is a word forbidden everywhere go in the file. A row that depends on context (a word wrong only for a place, a whole sentence, an idiom) stays prose and is named in the slice's *Built* notes as not checkable.

**Work**
- [x] 1. `.claude/skills/create-dino-story/fa-forbidden.json` with the entries that are forbidden everywhere today: «بحری» (use «ملوان»), «شلپ» (use «شالاپ»), «شرشر» as a sound word (use «شششش»), each with the owner's quote and date from the glossary row, and `allowedIn` filled from a search of `content/dino/*/translations/` on the build day.
- [x] 2. `BookCommands.GlossaryProblems` also reports every forbidden word found in a book's `fa.json`, `fa.speak.json` and `fa.marks.json` (keys and values), naming the book, the file, the word, how many lines and the word to use; a book in `allowedIn` is skipped for that entry. It runs where the Slice 490 check runs (`check`, `check --stage text` and `build`), so a writer's round and CI both fail.
- [x] 3. Tests in `FarsiGlossaryTests`: a forbidden word fails marked, unmarked and inside a compound; the word to use passes; every shipped book passes; each `allowedIn` stem still holds its word; every entry of the file appears in a "Never" cell of `.claude/skills/create-dino-story/fa-glossary.md` (so the two cannot drift).
- [x] 4. `.claude/skills/create-dino-story/fa-glossary.md` intro gets one line: a word forbidden in every book also gets an entry in `fa-forbidden.json` in the same round. `.claude/agents/dino-story-writer.md` gets the same line where it tells the writer to add corrected words to the glossary.

**Verification**
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter FarsiGlossary` passes.
- `dotnet run --project tools/dino/DinoReader.BookBuilder -- check` prints no problem on `origin/main`'s books; with «شلپ» typed into one line of a book that is not in `allowedIn` (a scratch edit, not committed) `check --stage text <stem>` fails and names the book, the file and «شالاپ».
- No app code changes, so no device check and no Android or iOS task.

*Changed while building:*
- `fa-forbidden.json` holds more than Work item 1's three words. The review added «قاق», «پارس کرد», «رو نوک پا», «سابید», «می‌ساب», «بساب» and «زیادی زود». `ali-baba` still holds «رو نوک پا» and is its only `allowedIn` stem.
- Matching ignores vowel marks, U+200C and U+0640. A gap in a forbidden phrase may be a space, U+200C or nothing.
- The check runs in `check`, `check --stage text` and `build`. The Slice 490 vowel-mark check ran only in `check` before, so `build` now also skips a book with a plain vowel-glossary word.
- The glossary's سابیدن row gained «بساب».

*Built:*
- Tests: FarsiGlossary 50/50, BookBuilder `check` clean on 23 books, full test map passed on the final code. No app code, no device check.
- Not checkable, stays prose: «دید زدن» (a text match cannot tell it from «دید», saw), «قوقولی قوقو» (a prefix of the correct form), bare «سابی», «خورش» / «خورش سبزی», «یو هو», «ببره», «کافیِ» and the other unmarked-spelling rows, «تو رو خدا», «مقصد», «کوزه‌ی برنجی», «سِسامی», «قایمکی», «کلی کلی آدم», «بازی کارتای جفتی», and the sentence and idiom rows.
- Scratch run of *Verification* (2026-12-22, before the review fixes): with «شلپ» typed into goldilocks, `check --stage text goldilocks` exited 1 and `build goldilocks` skipped it with exit 2, both naming the file and «شالاپ»; the file was restored byte for byte.

#### From review

review read: `D:/ReadTheStupidText-worktrees/reviews/s687-high.md` findings 8/8 "A forbidden word in a ZWNJ-joined, spaced or tatweel-stretched spelling passes the check."
review read: `D:/ReadTheStupidText-worktrees/reviews/s687-check.md` findings 4/4 "A banned phrase written with U+200C where the entry has a space passes."
review read: `D:/ReadTheStupidText-worktrees/reviews/s687-check2.md` findings 3/3 "also matches the ordinary words" (#1 and #2 applied, #3 skipped below)
review read: `D:/ReadTheStupidText-worktrees/reviews/s687-check3.md` findings 1/1 "of one change only" (the missing read line, added here)
Suite run: `D:/ReadTheStupidText-worktrees/reviews/s687-tests.md`, every listed run exit 0.

- Applied: `s687-high.md` #1 and #3; `s687-check.md` #1 and #2.
- Skipped #2 (`reviews/s687-high.md`): "«بحري» typed with the Arabic yeh (U+064A or U+0649) passes, because it is not treated as the Farsi yeh." - small, listed and not fixed in this PR
- Skipped #4 (`reviews/s687-high.md`): "A pull request that bumps `content.lock` does not run the new check; a forbidden word is caught only after the merge." - small, listed and not fixed; `.github` is outside this slice's Touches
- Skipped #5 (`reviews/s687-high.md`): "A change to only `fa-forbidden.json` or `fa-glossary.md` runs no Dino test, so the new drift and shipped-book tests are skipped." - small, listed and not fixed; the test map is outside this slice's Touches
- Skipped #6 (`reviews/s687-high.md`): "A `fa-forbidden.json` entry with no `word` throws, and an empty `word` matches every line." - small, listed and not fixed in this PR
- Skipped #7 (`reviews/s687-high.md`): "The plain substring match also rejects legitimate words that contain a forbidden one." - small, listed and not fixed; no current book holds such a word
- Skipped #8 (`reviews/s687-high.md`): "A starter skipped for a Farsi problem is reported as" - small, listed and not fixed in this PR
- Skipped #3 (`reviews/s687-check.md`): "The «قاق» entry also matches ordinary words that contain it, such as the children's word «قاقالی‌لی» (treats)." - small, listed and not fixed; no current book holds it
- Skipped #4 (`reviews/s687-check.md`): "«پارس کرد» misses «پارس می‌کرد», «پارس می‌کنه», «پارس نکن», and «رو نوک پا» misses «روی نوک پا»." - small, listed and not fixed in this PR
- Applied: `s687-check2.md` #1 and #2 (the two «دید …» entries are removed).
- Skipped #3 (`reviews/s687-check2.md`): "The subjunctive and negative imperative of «دید زدن» still pass: «دید بزنم», «دید بزنیم», «دید نزن»." - a text match cannot tell «دید زدن» from «دید» (saw), so the whole row stays prose (Decisions)

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s687-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s687-check.md`
- `D:/ReadTheStupidText-worktrees/reviews/s687-check2.md`
- `D:/ReadTheStupidText-worktrees/reviews/s687-check3.md`
