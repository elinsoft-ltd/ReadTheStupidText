### Slice 782 — Dino: the spoken "story of" lines have wrong grammar in five languages

**Product:** Dino

Found reviewing PR #2714 (`reviews/wind-content-high.md` #1), carried by [Slice 780](780-dino-leftovers-of-night-2026-12-29.md).

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 60 lines), `src/Dino/DinoReader.Core/RecordLines.cs` (under 40 lines), `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (under 40 lines), `tests/Dino/DinoReader.Tests/*StoryEndingLine*.cs` (under 60 lines), `src/Dino/DinoReader.Core/ReaderSchema.cs` (under 5 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `content.lock` (under 20 lines), `tools/dino/DinoReader.BookBuilder/FrozenReader.cs` (under 60 lines), `tests/Dino/DinoReader.Tests/*Frozen*.cs` (under 80 lines), `src/Dino/DinoReader.Core/FlavourWords.cs` (deleted), `src/Dino/DinoReader.Core/LanguageRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/AnimalGuessAge.cs` (under 5 lines), `src/Dino/DinoReader.Core/*Rules.cs` (each only its `Flavours:` argument), `src/Dino/DinoReader.Core/KoreanNames.cs` (under 5 lines), `tests/Dino/DinoReader.Tests/KoreanRulesTests.cs` (under 40 lines), `src/Dino/DinoReader.Core/CLAUDE.md` (its Slice 719 line)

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
- [x] 4. The compatibility probe also counts the `spoken` lines (the ending and now-story lines), so a rebuilt pack lists an older version only when that reader finds those clips too. Today `FrozenReader.cs:241-260` reads only `sentences`, so a pack would list version 2 while a version 2 app silently skips both lines (`PremadeAudio.cs:54-55`, `StoryVoicing.cs:107-109`). The text looked up is the one the frozen reader itself makes. A test holds it. (Before item 2, since `build-audio` writes the lists.)
- [x] 5. What the Core `CLAUDE.md` says travels with the next raise of `ReaderSchema.Version` (Slice 719): 아직 in `NonNameWords` (`KoreanRules.cs`), 굳 and 곧 in `AdjectiveStemEndings` (`KoreanNames.cs`), with tests; `FlavourWords.cs`, `LanguageRules.Flavours`, `LanguageRules.FlavourWordLists` and every `Flavours:` argument deleted; that `CLAUDE.md` line removed. (Before item 2: Korean pieces may change.)

**Small findings, not fixed:** `.claude/skills/add-dino-language/SKILL.md:20` still names the deleted `FlavourWords` ("nothing reads `FlavourWords`").

**Done when** both lines read correctly in the five languages and the affected books carry the new clips.
