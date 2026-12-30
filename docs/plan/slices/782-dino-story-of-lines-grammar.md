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

- [x] 1. In those five languages, set the title off after a colon in both lines, with a test per language. (Built in `StoryEndingLine.cs`; `StoryEndingLineTests.Five_languages_set_the_title_off_after_a_colon`. `RecordLines.cs`, `SentenceDump.cs` and `StoryVoicing.cs` already take both lines from `StoryEndingLine`, unchanged.)
- [ ] 2. Record the changed clips again for every affected book, raise those books' versions in the private book store and push it. (PC: needs the books.)
- [ ] 3. Check whether this changes how a piece finds its sound clip; if so, follow the `reader-schema-bump` skill, including what an app without this change does with the new clips.
  - Done (code, cloud): it does (a clip is found by the hash of its spoken text), so `ReaderSchema.Version` 2 to 3 and the version 2 row (`0d1d0079c2f1144c2885bfa9b5a32b6e5d5fe84e`) in `versions.json`. No test pinned the number.
  - Left (PC): steps 5 and 6 of the skill: `build-audio` for every language with a pack, `check-schema`, `stamp`, `build-listen-all`, `content.mjs push`, the new `content.lock`; the made-up-pack flow `reading-sound-getting`; the release waits for the packs (`schema-packs-gate`).
  - Found (not fixed here): the compatibility probe counts only the story pieces (`FrozenReader.cs:241-260` reads `sentences`; the `spoken` lines are `SentenceListing.Spoken`, `SentenceDump.cs:15`), so a rebuilt pack can list version 2 as compatible while a version 2 app finds neither new line and skips them silently (`PremadeAudio.cs:54-55`, `StoryVoicing.cs:107-109`). Needs its own slice: widen the probe to the spoken lines.
  - Left over by the Core `CLAUDE.md` (Slice 719): the Korean word additions and the `FlavourWords.cs` removal travel with the next raise, i.e. this one; files not on this Touches line.

**Done when** both lines read correctly in the five languages and the affected books carry the new clips.
