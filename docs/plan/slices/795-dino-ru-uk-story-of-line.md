### Slice 795 — Dino: the Russian and Ukrainian "the story of" lines read correctly for every title

**Product:** Dino

*Planned (2026-12-31).*

**Untried:** none

**Analytics:** none: a wording fix in two spoken lines, nothing new to see or tap.

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (its test) (under 20 lines), the ending and now-story clips of every book in `ru` and `uk` (private content store)

**Waits for:** none

Found by the review of The Crow and the Pitcher, 2026-12-31 (`D:/ReadTheStupidText-worktrees/reviews/crow-content-medium.md`). `StoryEndingLine.cs` puts the title, unchanged, after "про", which needs another word ending. So the Russian line says "Вот и вся история про Ворона и кувшин.", which means a male raven, and "про Муравей и Кузнечик" is plainly wrong; Ukrainian has the same fault. The other languages were not checked for this.

- [ ] **1.** Both lines in `ru` and `uk` take the title after a colon, as `de`, `fr`, `it` and `pl` already do (for example "Вот и вся история: {0}." and "А теперь история: {0}."), so no title has to change its ending.
- [ ] **2.** Read the other languages' lines with three real titles each and fix any with the same fault the same way.
- [ ] **3.** Re-record only the ending and now-story clips of the changed languages for every book, by Google's batch route only, no listening check by any service; one book folder pulled at a time, never the whole library; rebuild their listening tracks; `check-audio` passes for each.
- [ ] **4.** The books go up in this slice's own release run.

**Verification:** `node .github/scripts/test-map.mjs run`; `check-audio` per book.
