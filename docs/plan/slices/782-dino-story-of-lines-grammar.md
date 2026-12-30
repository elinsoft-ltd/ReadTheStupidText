### Slice 782 — Dino: the spoken "story of" lines have wrong grammar in five languages

**Product:** Dino

Found reviewing PR #2714 (`reviews/wind-content-high.md` #1), carried by [Slice 780](780-dino-leftovers-of-night-2026-12-29.md).

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 60 lines), `src/Dino/DinoReader.Core/RecordLines.cs` (under 40 lines), `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (under 40 lines), `tests/Dino/DinoReader.Tests/*StoryEndingLine*.cs` (under 60 lines), `src/Dino/DinoReader.Core/ReaderSchema.cs` (under 5 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `content.lock` (under 20 lines)

*In progress, claimed 2026-12-30 on `feat/s782`.*

**Untried:** none

**Analytics:** none: spoken words change, no screen, button or choice.

## Found (read from the finding, not run)

The spoken "that was the story of ..." and "now the story of ..." lines are wrong in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"). Every such book has it.

## Work items

- [ ] 1. In those five languages, set the title off after a colon in both lines, with a test per language.
- [ ] 2. Record the changed clips again for every affected book, raise those books' versions in the private book store and push it.
- [ ] 3. Check whether this changes how a piece finds its sound clip; if so, follow the `reader-schema-bump` skill, including what an app without this change does with the new clips.

**Done when** both lines read correctly in the five languages and the affected books carry the new clips.
