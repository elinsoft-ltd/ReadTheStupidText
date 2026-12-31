### Slice 795 — Dino: the Russian and Ukrainian "the story of" lines read correctly for every title

**Product:** Dino

*In progress (claimed): built 2026-12-31, PR #2922, not merged yet, not released.*

**Untried:** none

**Analytics:** none: a wording fix in two spoken lines, nothing new to see or tap.

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (its test) (under 20 lines), `.claude/skills/create-dino-story/SKILL.md` (under 20 lines), `.claude/skills/add-dino-language/SKILL.md` (under 20 lines), `.claude/agents/dino-story-reviewer.md` (under 20 lines), `src/Dino/DinoReader.Core/ReaderSchema.cs` (under 5 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `content.lock` (under 20 lines), `src/Dino/DinoReader.App/Resources/Raw/testbooks/three-little-pigs.dino` (rebuilt), `src/Dino/DinoReader.App/Resources/Raw/testbooks/gingerbread-man.dino` (rebuilt), `src/Dino/DinoReader.App/Resources/Raw/testbooks/tortoise-and-hare.dino` (rebuilt), `src/Dino/DinoReader.App/Resources/Raw/testbooks/good-enough.dino` (rebuilt), the ending and now-story clips of every book in `ru`, `uk`, `ro` and `fi` (private content store)

**Waits for:** none

Found by the review of The Crow and the Pitcher, 2026-12-31 (`D:/ReadTheStupidText-worktrees/reviews/crow-content-medium.md`). `StoryEndingLine.cs` puts the title, unchanged, after "про", which needs another word ending. So the Russian line says "Вот и вся история про Ворона и кувшин.", which means a male raven, and "про Муравей и Кузнечик" is plainly wrong; Ukrainian has the same fault. The other languages were not checked for this.

**Covers Slice 785** (`785-dino-ru-uk-story-of-lines.md`), which plans the same Russian and Ukrainian fix and which nobody has started; the index pass closes its row. Taken from it: a clip is found by the text spoken, so `ReaderSchema.Version` goes up by one with a row in `versions.json` (skill `reader-schema-bump`), every book's packs are rebuilt for the new number, and the four starter test books are rebuilt. Wording: "Вот и вся история: {0}.", "А теперь история: {0}.", "І це була історія: {0}.", "Тепер історія: {0}."

- [x] **1.** Both lines in `ru` and `uk` take the title after a colon, as `de`, `fr`, `it` and `pl` already do (for example "Вот и вся история: {0}." and "А теперь история: {0}."), so no title has to change its ending.
- [x] **2.** (changed: `ro`, `fi` too; see the PR comment) Read the other languages' lines with three real titles each and fix any with the same fault the same way.
- [x] **3.** Re-record only the ending and now-story clips of the changed languages for every book, by Google's batch route only, no listening check by any service; one book folder pulled at a time, never the whole library; rebuild their listening tracks; `check-audio` passes for each.
  Done on the PC 2026-12-31: 203 new clips, 7 per book (`ru`, `uk`, `ro` both lines; `fi` the now-story line only), by Google's batch route only; no service or person listened. 638 packs and 638 listening tracks (29 books, 22 languages) and the four starter test books were rebuilt for reader 4, one book at a time. `check-audio` and `check-schema` pass for the whole library (638 of 638). The `ru`, `uk`, `ro` and `fi` packs list no older reader, so an older app keeps the pack it has. Content: `dino-content` pull request 78, merged 2026-12-31 (274e6cd), new `content.lock`.
- [ ] **4.** The books go up in this slice's own release run.
  Not done: `dino-store.yml` publishes the books in the night's batched release after the merge, and `schema-packs-gate` must pass before the Dino release.
- [x] **5.** So it does not happen again (owner, 2026-12-31: "is the slice 795 going to fix the skill as well so that it wont do the same mistake again?"): `create-dino-story` makes the text review of the translations read each language's spoken title, ending line and "Now, the story of" line with this book's title in it, as a listener, and fail a wrong word form; `dino-story-reviewer` has the same check in its list. `add-dino-language` says the two lines must take any title unchanged (a colon when the grammar would bend it), read aloud with three real titles before the language ships.

**Verification:** `node .github/scripts/test-map.mjs run`; `check-audio` per book.

*Built 2026-12-31:*

- From the older file (Slice 785 item 4): `reading-sound-getting`, with the made-up pack, passed on the emulator (80 s, dev app build key 3e0cca91962f, commit eef22cd3f, 2026-12-31).
- `tools-node` passes on the PC with the book content in place (795 test cases); the 13 failures it had in the cloud did not show up.

*Open book work other sessions must know:*

- Private content pull requests 70 to 77 (`fisherman-and-his-wife`, `boy-who-cried-wolf`, `magic-porridge-pot`, `hans-in-luck`) need reader-4 packs if they were built for reader 3.
- Public pull requests 2861, 2862, 2925 and 2926 also change `content.lock`, so whichever merges later must name a private commit that holds both.

#### From review

- First review (medium, committed code and docs): 0 important, 1 small.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s795-medium.md` findings 1/1 "The new rule tells a book run to fix"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s795-medium.md`): "without saying this is a code change that needs its own slice" - small, the rule for a code change is already in the `reader-schema-bump` skill.
- Content review (high, `dino-content` pull request 78): 0 important, 2 small.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s795-content-high.md` findings 2/2 "It stays grammatical and reads as two pauses"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s795-content-high.md`): "so this change did not bring it in" - small, the old lines did the same (the coordinator's reason).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s795-content-high.md`): "It stays grammatical and reads as two pauses" - small, still grammatical.

#### Small review findings (not fixed)

- .claude/skills/create-dino-story/SKILL.md:204 The new rule does not say that changing `StoryEndingLine.cs` is a code change with its own slice, a `ReaderSchema.Version` raise and re-recorded clips (reviews/s795-medium.md #1)
- content/dino/x-marks-the-treasure/audio/ru/manifest.json:1092 A title ending in "!" gets "!." in the line, also in this book's `uk`, `ro`, `fi` and `happy-birthday-seagull`'s `ro` (reviews/s795-content-high.md #1)
- content/dino/destination-seagull-island/audio/ro/manifest.json:1472 The title has its own colon, so both Romanian lines of this book have two colons (reviews/s795-content-high.md #2)

#### For .claude/skills/reader-schema-bump/SKILL.md

- Step 6: `build-listen-all` does not read `ReaderSchema.Version`; it skips a language whose track still matches its pack record (`ListenTrackFiles.IsUpToDate`). Pass `--force` unless step 5's `build-audio` has already run for every language at the new number; without it, languages whose clips did not change are skipped (18 of 22 in this slice), each with only a `skipped` line. (Slice 795: docs/plan/slices/795-dino-ru-uk-story-of-line.md)
- Step 5: every `build-audio` re-checks every language of the book whose clips are on disk (`ReaderCompatibility.WriteBookFields`), about 20 minutes a book for 22 languages; with only one language folder visible it took 4 to 10 minutes. (Slice 795: docs/plan/slices/795-dino-ru-uk-story-of-line.md)

#### Not yet verified

- [session] The 203 new clips were matched by text, not heard.
- [session] The reader-4 sound packs are not published yet: after `dino-store.yml`, `schema-packs-gate` has to pass before the Dino release.
