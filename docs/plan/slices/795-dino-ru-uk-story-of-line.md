### Slice 795 — Dino: the Russian and Ukrainian "the story of" lines read correctly for every title

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: a wording fix in two spoken lines, nothing new to see or tap.

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (its test) (under 20 lines), `.claude/skills/create-dino-story/SKILL.md` (under 20 lines), `.claude/skills/add-dino-language/SKILL.md` (under 20 lines), `.claude/agents/dino-story-reviewer.md` (under 20 lines), the ending and now-story clips of every book in `ru` and `uk` (private content store)

**Waits for:** none

Found by the review of The Crow and the Pitcher, 2026-12-31 (`D:/ReadTheStupidText-worktrees/reviews/crow-content-medium.md`). `StoryEndingLine.cs` puts the title, unchanged, after "про", which needs another word ending. So the Russian line says "Вот и вся история про Ворона и кувшин.", which means a male raven, and "про Муравей и Кузнечик" is plainly wrong; Ukrainian has the same fault. The other languages were not checked for this.

- [ ] **1.** Both lines in `ru` and `uk` take the title after a colon, as `de`, `fr`, `it` and `pl` already do (for example "Вот и вся история: {0}." and "А теперь история: {0}."), so no title has to change its ending.
- [ ] **2.** Read the other languages' lines with three real titles each and fix any with the same fault the same way.
- [ ] **3.** Re-record only the ending and now-story clips of the changed languages for every book, by Google's batch route only, no listening check by any service; one book folder pulled at a time, never the whole library; rebuild their listening tracks; `check-audio` passes for each.
- [ ] **4.** The books go up in this slice's own release run.
- [ ] **5.** So it does not happen again (owner, 2026-12-31: "is the slice 795 going to fix the skill as well so that it wont do the same mistake again?"): `create-dino-story` makes the text review of the translations read each language's spoken title, ending line and "Now, the story of" line with this book's title in it, as a listener, and fail a wrong word form; `dino-story-reviewer` has the same check in its list. `add-dino-language` says the two lines must take any title unchanged (a colon when the grammar would bend it), read aloud with three real titles before the language ships.

**Verification:** `node .github/scripts/test-map.mjs run`; `check-audio` per book.
