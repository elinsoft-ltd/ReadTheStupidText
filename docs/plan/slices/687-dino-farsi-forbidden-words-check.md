### Slice 687 — Dino: a book with a Farsi word the owner forbade fails the check
**Product:** Dino

*Planned.*

*Check 2026-12-21 (plan-cleanup): verdict keep open, no own-work item built. On `origin/main`, `BookCommands.GlossaryProblems` (line 358) still knows only the Slice 490 vowel table, no `fa-forbidden` file exists, and `FarsiGlossaryTests.cs` has no forbidden-word test. Path correction: `docs/books/` is gone and guarded (Slice 694 part C), so everywhere below `docs/books/fa-glossary.md` means `.claude/skills/create-dino-story/fa-glossary.md` (the «شالاپ» row is line 95, «بحری» line 77, «شرشر» line 130) and the new file is `.claude/skills/create-dino-story/fa-forbidden.json`. Book files live in the private store (`content/dino/<stem>/translations/`, not in the repo); `Books.All` reads them, so `allowedIn` is filled from that folder on the build day. No outside waits.*

**Touches:** `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `tests/Dino/DinoReader.Tests/FarsiGlossaryTests.cs`, `.claude/skills/create-dino-story/fa-forbidden.json` (new), `.claude/skills/create-dino-story/fa-glossary.md`, `.claude/agents/dino-story-writer.md`

**Source.** Owner, 2026-12-18, on the second review of the older books: "are you adding the words and sentences I correct to the skill and the glossarry? why is it not updated everywhere? I just corrected شلپ شلپ شلپ! on 3 different books", then, told that nothing checks a book against the glossary's forbidden words: "what the absolute fuck?! add the fucking slice to the plan".

**Why.** The owner's rule of 2026-12-17 is in `docs/books/fa-glossary.md` (Words table, the row "Splash!"): «شالاپ» "in every book", never «شَلَپ» / «شلپ» in any spelling. On 2026-12-18 `origin/main` still had the old word in six books (billy-goats-gruff, gingerbread-man, three-little-pigs, little-red-hen, ugly-duckling, gol-baghali-cat), and the owner corrected it by hand on three review pages. The glossary's "Never" column is prose that only a writer reads; no build step reads it.

**What exists (read 2026-12-18).** Slice 490's check, `BookCommands.GlossaryProblems`, covers one small code table (`BookCommands.FarsiGlossary`: two words that need a vowel mark, mirrored in `.claude/skills/dino-storytelling/farsi-vowel-glossary.md`) and reads only `translations/fa.json`. It knows nothing of the "Never" column and does not read `fa.speak.json` or `fa.marks.json`. This slice extends that check; it does not add a second one.

**Decisions (decided by the planning session, not the owner).**
- The forbidden words live in one data file, `docs/books/fa-forbidden.json`: per entry the forbidden word, the word to use, the owner's quote with its date, and `allowedIn` (book stems that still hold it). The glossary's prose stays for people; the file is what the check reads.
- A match ignores short-vowel marks and the sukun, and also matches inside a compound, so «شَلَپ», «شلپ» and «شلپ‌شلپ» are one entry.
- A book that still has a forbidden word on the day this is built is listed in that entry's `allowedIn`, so the check can merge without waiting for the books' fixes. The list may only shrink: a test fails when a listed book no longer holds the word (remove it), and nothing may add a stem.
- Only rows whose "Never" cell is a word forbidden everywhere go in the file. A row that depends on context (a word wrong only for a place, a whole sentence, an idiom) stays prose and is named in the slice's *Built* notes as not checkable.

**Work**
- [ ] 1. `docs/books/fa-forbidden.json` with the entries that are forbidden everywhere today: «بحری» (use «ملوان»), «شلپ» (use «شالاپ»), «شرشر» as a sound word (use «شششش»), each with the owner's quote and date from the glossary row, and `allowedIn` filled from a search of `content/dino/*/translations/` on the build day.
- [ ] 2. `BookCommands.GlossaryProblems` also reports every forbidden word found in a book's `fa.json`, `fa.speak.json` and `fa.marks.json` (keys and values), naming the book, the file, the word, how many lines and the word to use; a book in `allowedIn` is skipped for that entry. It runs where the Slice 490 check runs (`check`, `check --stage text` and `build`), so a writer's round and CI both fail.
- [ ] 3. Tests in `FarsiGlossaryTests`: a forbidden word fails marked, unmarked and inside a compound; the word to use passes; every shipped book passes; each `allowedIn` stem still holds its word; every entry of the file appears in a "Never" cell of `docs/books/fa-glossary.md` (so the two cannot drift).
- [ ] 4. `docs/books/fa-glossary.md` intro gets one line: a word forbidden in every book also gets an entry in `fa-forbidden.json` in the same round. `.claude/agents/dino-story-writer.md` gets the same line where it tells the writer to add corrected words to the glossary.

**Verification**
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter FarsiGlossary` passes.
- `dotnet run --project tools/dino/DinoReader.BookBuilder -- check` prints no problem on `origin/main`'s books; with «شلپ» typed into one line of a book that is not in `allowedIn` (a scratch edit, not committed) `check --stage text <stem>` fails and names the book, the file and «شالاپ».
- No app code changes, so no device check and no Android or iOS task.
