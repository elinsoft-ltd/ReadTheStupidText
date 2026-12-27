### Slice 751 — Dino: books by different authors are grouped under one author in the shop

**Product:** Dino

*Built 2026-12-27, PR #2642.*

*Plan cleanup 2026-12-26, verdict keep open. Read from the live `https://dinoreader.sirous.uk/api/stories` (23 books): the author text of Ali Cogia and the Jar of Olives is "Traditional", a placeholder and not a writer's name, and **ten** books carry it, so its row lists nine others, not four: The Fisherman and the Jinni, Ali Baba and the Forty Thieves, The Gingerbread Man, The Three Little Pigs, Goldilocks and the Three Bears, Jack and the Beanstalk, Little Red Riding Hood, The Little Red Hen, The Three Billy Goats Gruff. The other shared names are Ashkan Sirous (6 books), Aesop (3) and Brothers Grimm (2); no listed book has a separate `authors` list. So the cause is not a reteller's name, as "What is wrong" guessed: it is the shared word "Traditional". Where "five books" and "four others" stand below, read these ten and nine.*

**Decision (owner, 2026-12-26):** asked "For a retold tale, who counts as the author?" on the "same author" shelf: "Original writer only". The shelf groups by the original writer only; a retelling credit does not group books.

**Untried:** nothing on the listed author text (read 2026-12-26 from the live list, see the note above). The book info in `elinsoft-ltd/dino-content` itself has not been opened.

**Analytics:** none.

**Touches:** the book info of the wrongly grouped books in `elinsoft-ltd/dino-content` (a content pull request, reviewed and merged before the public one), `content.lock` (one line), and only if the cause is in code rather than data: `src/Dino/DinoReader.Core/BookPagePlan.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs` (under 20 lines), `docs/plan/decisions.md` (one entry)

## What is wrong (owner, 2026-12-26; not yet checked in the data)

- The shop's book page row "From the same author" shows books whose author text is the same (`BookPageRows.SameAuthor` in `BookPagePlan.cs`: equal after trimming, ignoring letter case).
- The owner says the Ali Koja book, a story from Iran, shares its author with four other books that have nothing to do with it, so all five are listed as "the same author". Books that really belong together by author (for example two by one writer) should be grouped; these should not.
- Likely cause, not proven: the author text of those books holds a name that is not the original author (for example the person who retold or adapted them), so the match groups every book that name touches. The book info also has story-by and retold fields; which one the shop should group on is item 2.

## Work items

- [x] 1. Read the author text of every shipped book (the live `/api/stories` list or the book info in `dino-content`) and write down which books share an author and who the real original author of each is. The owner gives the answer for any book where the info does not say.
  - Done 2026-12-27, `book.json` of the ten books in `dino-content`: all ten have author "Traditional" and retold true. Eight have storyBy "traditional" (ali-baba, ali-cogia, fisherman-and-jinni, billy-goats-gruff, gingerbread-man, jack-and-the-beanstalk, little-red-hen, three-little-pigs): a tale nobody owns. goldilocks has storyBy "Robert Southey", red-riding-hood "Charles Perrault; Brothers Grimm"; no other listed book is by them (Perrault wrote it before the Grimms), so by the owner's rule none of the ten has another book by its writer and the row is hidden for all ten.
  - 2026-12-26, live list: which books share an author is written down (note at the top). Left: the real original writer, if any, of each of the ten "Traditional" books; their listed credit reads only "Retold traditional tale".
- [x] 2. Decide, with the owner, what "same author" means: the original author only, or also the retelling credit. Record it as a numbered Decision.
  - Answered 2026-12-26: the original writer only (see the Decision line above). Done: Decision 179 in `docs/plan/decisions.md`.
- [x] 3. Fix the author text of the five books (and any other wrongly grouped book found in item 1) in `dino-content`, push with `content.mjs push --slice 751`, merge that content pull request first, then this repo's `content.lock` pull request.
  - Fixed in code instead of data (2026-12-27): "Traditional" is a marker, not a writer's name, so changing it in `dino-content` would put an invented name on the book. `BookPageRows.SameAuthor` (`BookPagePlan.cs`) now takes a book's writers through a private `Writers` helper: a book whose author names hold the traditional marker (`BackCover.IsTraditional`) has none, so it gets an empty row and is in no other book's row, also when a retelling credit stands beside the marker. `dino-content` and `content.lock` are not touched.
- [x] 4. A test in `DinoReader.Tests` that two books with different original authors are not grouped, and that books sharing one of two authors are (after the two-authors change).
  - On `main` since #2583: `tests/Dino/DinoReader.Tests/BookPagePlanTests.cs`, `SameAuthor_ListsTheOthersWithTheSameAuthorText_InListOrder` and `SameAuthor_FindsABookWithTwoAuthors_UnderEachName_NotOnlyUnderTheCombinedText`. If item 3 is fixed in code, the new "Traditional" rule gets its own test.
  - Tests: `SameAuthor_TraditionalTales_HaveNoWriter_AndDoNotListEachOther`, `SameAuthor_ARetellingCreditBesideTraditional_DoesNotGroupBooks`.
- [x] 5. Check whether `reader-schema-bump` applies (author is listing text, so probably not) and say so in the pull request.
  - Does not apply: `BookPagePlan.cs` is not in `READER_SET` of `.github/scripts/check-reader-schema.mjs`, and the change does not touch how a book is read. `node .github/scripts/check-reader-schema.mjs --base origin/main` printed "Reader schema: nothing to raise."

## Verification

On a phone with the live store list, the Ali Koja book page shows no "From the same author" row (or only books truly by its author), and each of the other four shows only its own author's books.

### Test results (2026-12-27)

- Tests passed on GitHub, all 6 groups of `test-map.mjs run` (runs 52029335698 and 52029335677).
- The Dino Windows Release publish built on the PC.
- Android emulator, Debug build of 355b24a38, live store list:
  - Ali Cogia: `author=0`; scrolled to the end, no "From the same author" row.
  - Goldilocks: `author=0` (log line only; the page was not scrolled to the end).
  - The Lion and the Mouse: `author=2`, with The Tortoise and the Hare and The Town Mouse and the Country Mouse.
  - Good Enough: `author=5`; four cards read, all Ashkan Sirous books, the fifth card off screen.

## Review

One medium review of 355b24a38: 0 important findings, so no second review.

*From review:* nothing applied; the four small findings are listed below, not fixed.

review read: `D:/ReadTheStupidText-worktrees/reviews/s751-medium.md` findings 4/4 "no other reteller name is"

#### Small review findings (not fixed)

- src/Dino/DinoReader.Core/BookPagePlan.cs:203 only a retelling credit beside "Traditional" is ignored; other reteller names would still group (no shipped book reaches it) (reviews/s751-medium.md #1)
- src/Dino/DinoReader.Core/BookPagePlan.cs:203 a real writer named beside the marker is dropped too (by design) (reviews/s751-medium.md #2)
- src/Dino/DinoReader.Core/StoreCatalog.cs:27 `AuthorNames` returns `Authors` untrimmed (from before this change) (reviews/s751-medium.md #3)
- tests/Dino/DinoReader.Tests/BookPagePlanTests.cs:313 no test for the marker as second name or in other letter case inside `Authors` (reviews/s751-medium.md #4)

### Not yet verified

- The other eight "Traditional" books' pages were not opened on a device (same rule, covered by the unit tests). For the next device batch, not the owner.
- iOS was not run (shared code, no iOS-specific change). For the next device batch, not the owner.
- The flow `store-book-page` was stopped by the 10-minute cap with no result (its test authors are not affected by the change). For the next device batch, not the owner.
