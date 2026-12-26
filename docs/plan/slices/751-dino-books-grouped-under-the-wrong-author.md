### Slice 751 — Dino: books by different authors are grouped under one author in the shop

**Product:** Dino

*Planned 2026-12-26 (owner ask; plan line only, not built in this change). No outside waits, but it starts after the two-authors-per-book change (owner, same message), because the fix and that change touch the same author field. 2026-12-26: the two-authors change merged as PR #2583.*

*Plan cleanup 2026-12-26, verdict keep open. Read from the live `https://dinoreader.sirous.uk/api/stories` (23 books): the author text of Ali Cogia and the Jar of Olives is "Traditional", a placeholder and not a writer's name, and **ten** books carry it, so its row lists nine others, not four: The Fisherman and the Jinni, Ali Baba and the Forty Thieves, The Gingerbread Man, The Three Little Pigs, Goldilocks and the Three Bears, Jack and the Beanstalk, Little Red Riding Hood, The Little Red Hen, The Three Billy Goats Gruff. The other shared names are Ashkan Sirous (6 books), Aesop (3) and Brothers Grimm (2); no listed book has a separate `authors` list. So the cause is not a reteller's name, as "What is wrong" guessed: it is the shared word "Traditional". Where "five books" and "four others" stand below, read these ten and nine.*

**Decision (owner, 2026-12-26):** asked "For a retold tale, who counts as the author?" on the "same author" shelf: "Original writer only". The shelf groups by the original writer only; a retelling credit does not group books.

**Untried:** nothing on the listed author text (read 2026-12-26 from the live list, see the note above). The book info in `elinsoft-ltd/dino-content` itself has not been opened.

**Analytics:** none.

**Touches:** the book info of the wrongly grouped books in `elinsoft-ltd/dino-content` (a content pull request, reviewed and merged before the public one), `content.lock` (one line), and only if the cause is in code rather than data: `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (under 20 lines)

## What is wrong (owner, 2026-12-26; not yet checked in the data)

- The shop's book page row "From the same author" shows books whose author text is the same (`BookPageRows.SameAuthor` in `BookPagePlan.cs`: equal after trimming, ignoring letter case).
- The owner says the Ali Koja book, a story from Iran, shares its author with four other books that have nothing to do with it, so all five are listed as "the same author". Books that really belong together by author (for example two by one writer) should be grouped; these should not.
- Likely cause, not proven: the author text of those books holds a name that is not the original author (for example the person who retold or adapted them), so the match groups every book that name touches. The book info also has story-by and retold fields; which one the shop should group on is item 2.

## Work items

- [ ] 1. Read the author text of every shipped book (the live `/api/stories` list or the book info in `dino-content`) and write down which books share an author and who the real original author of each is. The owner gives the answer for any book where the info does not say.
  - 2026-12-26, live list: which books share an author is written down (note at the top). Left: the real original writer, if any, of each of the ten "Traditional" books; their listed credit reads only "Retold traditional tale".
- [ ] 2. Decide, with the owner, what "same author" means: the original author only, or also the retelling credit. Record it as a numbered Decision.
  - Answered 2026-12-26: the original writer only (see the Decision line above). Left: the numbered entry in `docs/plan/decisions.md`.
- [ ] 3. Fix the author text of the five books (and any other wrongly grouped book found in item 1) in `dino-content`, push with `content.mjs push --slice 751`, merge that content pull request first, then this repo's `content.lock` pull request.
- [x] 4. A test in `DinoReader.Tests` that two books with different original authors are not grouped, and that books sharing one of two authors are (after the two-authors change).
  - On `main` since #2583: `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs`, `SameAuthor_ListsTheOthersWithTheSameAuthorText_InListOrder` and `SameAuthor_FindsABookWithTwoAuthors_UnderEachName_NotOnlyUnderTheCombinedText`. If item 3 is fixed in code, the new "Traditional" rule gets its own test.
- [ ] 5. Check whether `reader-schema-bump` applies (author is listing text, so probably not) and say so in the pull request.

## Verification

On a phone with the live store list, the Ali Koja book page shows no "From the same author" row (or only books truly by its author), and each of the other four shows only its own author's books.
