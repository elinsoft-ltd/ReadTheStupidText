### Slice 782 — Dino: the spoken "story of" lines have wrong grammar in five languages

**Product:** Dino

Found reviewing PR #2714 (`reviews/wind-content-high.md` #1), carried by [Slice 780](780-dino-leftovers-of-night-2026-12-29.md).

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 60 lines), `src/Dino/DinoReader.Core/RecordLines.cs` (under 40 lines), `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (under 40 lines), `tests/Dino/DinoReader.Tests/*StoryEndingLine*.cs` (under 60 lines), `src/Dino/DinoReader.Core/ReaderSchema.cs` (under 5 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `content.lock` (under 20 lines), `tools/dino/DinoReader.BookBuilder/FrozenReader.cs` (under 60 lines), `tests/Dino/DinoReader.Tests/*Frozen*.cs` (under 80 lines), `src/Dino/DinoReader.Core/FlavourWords.cs` (deleted), `src/Dino/DinoReader.Core/LanguageRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/AnimalGuessAge.cs` (under 5 lines), `src/Dino/DinoReader.Core/*Rules.cs` (each only its `Flavours:` argument), `src/Dino/DinoReader.Core/KoreanNames.cs` (under 5 lines), `tests/Dino/DinoReader.Tests/KoreanRulesTests.cs` (under 40 lines), `src/Dino/DinoReader.Core/CLAUDE.md` (its Slice 719 line), `src/Dino/DinoReader.App/Resources/Raw/testbooks/{three-little-pigs,gingerbread-man,tortoise-and-hare,good-enough}.dino` (rebuilt by the book builder, only for item 2's raised versions), `.maestro/dino/reading-sound-getting.yaml` (under 15 lines), `.maestro/dino/premade-audio-plays.yaml` (under 10 lines)

*Built 2026-12-30, PR #2834; the Dino release waits for the sound packs of reader 3, see item 3.*

**Untried:** none

**Analytics:** none: spoken words change, no screen, button or choice.

## Found (read from the finding, not run)

The spoken "that was the story of ..." and "now the story of ..." lines are wrong in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"). Every such book has it.

## Work items

- [x] 1. In those five languages, set the title off after a colon in both lines, with a test per language. (Built in `StoryEndingLine.cs`; `StoryEndingLineTests.Five_languages_set_the_title_off_after_a_colon`. `RecordLines.cs`, `SentenceDump.cs` and `StoryVoicing.cs` already take both lines from `StoryEndingLine`, unchanged.)
- [x] 2. Record the changed clips again for every affected book, raise those books' versions in the private book store and push it. (Done on the PC 2026-12-30: 250 clips, two for each of 25 books in five languages; all 25 books one version up; dino-content pull request 47. The 250 replaced clips left `files.json`; the old listening tracks stay listed.)
- [x] 3. Check whether this changes how a piece finds its sound clip; if so, follow the `reader-schema-bump` skill, including what an app without this change does with the new clips.
  - Done (code, cloud): it does (a clip is found by the hash of its spoken text), so `ReaderSchema.Version` 2 to 3 and the version 2 row (`0d1d0079c2f1144c2885bfa9b5a32b6e5d5fe84e`) in `versions.json`. No test pinned the number.
  - Done (PC, 2026-12-30): step 5 of the skill: 550 packs and 550 listening tracks rebuilt (25 books, 22 languages), `check-schema`, `check-audio`, `stamp`, `check` and `verify` pass, the new `content.lock`. The 125 packs of the five languages list no older version, so an app without this change keeps the pack it has; the other 425 still list version 2.
  - Done (PC, 2026-12-30): the made-up-pack flow `reading-sound-getting` passed. The Dino release still waits for the packs of reader 3 (`schema-packs-gate`), which `dino-store.yml` publishes after the merge.
  - First device run (2026-12-30, emulator, build key 3dd750e1397d): `reading-sound-getting` and `premade-audio-plays` both failed. Cause, supported by the rerun: both lean on the live store's list, and all 506 live packs are still for reader 2 (`check-schema-packs.mjs`, 2026-12-30), so an app at reader 3 rightly expects no pack. `reading-sound-getting` switches the test store on only after the shelf read the live list (`test-store` reads no list again); `premade-audio-plays` asks for Farsi, but `skip-first-run` keeps an existing install's language (Swedish from the flow before), so its Farsi pack was never used. Fix, flows only: the test store goes on in the first launch, and the second flow sets Farsi itself. Rerun (2026-12-30, emulator, same build key 3dd750e1397d, after the flow-only fix): both passed together, `reading-sound-getting` in 93.2 s and `premade-audio-plays` in 87.9 s (`D:/ReadTheStupidText-worktrees/reviews/s782-device-flows-2.log`).
  - `reading-sound-retry-on-open` and `reading-sound-failed-404` also turn the test store on only after `skip-first-run`, so they probably fail the same way until the live packs are for reader 3 (read from their steps, not run).
  - Found on the way, not fixed: several `build-audio` runs at once in one book folder fail, because the frozen reader loads every book there (`FrozenReader.cs`, `ListBook` locks one book only) and reads another run's half-copied book. Separate worktrees with separate books work.
- [x] 4. The compatibility probe also counts the `spoken` lines (the ending and now-story lines), so a rebuilt pack lists an older version only when that reader finds those clips too. Today `FrozenReader.cs:241-260` reads only `sentences`, so a pack would list version 2 while a version 2 app silently skips both lines (`PremadeAudio.cs:54-55`, `StoryVoicing.cs:107-109`). The text looked up is the one the frozen reader itself makes. A test holds it. (Before item 2, since `build-audio` writes the lists.)
- [x] 5. What the Core `CLAUDE.md` says travels with the next raise of `ReaderSchema.Version` (Slice 719): 아직 in `NonNameWords` (`KoreanRules.cs`), 굳 and 곧 in `AdjectiveStemEndings` (`KoreanNames.cs`), with tests; `FlavourWords.cs`, `LanguageRules.Flavours`, `LanguageRules.FlavourWordLists` and every `Flavours:` argument deleted; that `CLAUDE.md` line removed. (Before item 2: Korean pieces may change.)

**Done when** both lines read correctly in the five languages and the affected books carry the new clips.

#### For CLAUDE.md

For `src/Dino/DinoReader.App/Testing/CLAUDE.md`:

- After a `ReaderSchema.Version` raise, a Dino flow that needs a listed pack turns the test store on in its first launch, before anything reads the live list: `test-store` reads no list again, and the live packs are still for the older reader. (Slice 782: docs/plan/slices/782-dino-story-of-lines-grammar.md)

#### Not yet verified

- [session] The 250 new story-of clips (de, fr, it, pt, pl) were made and matched by hash, not heard. Among them, in pt and pl, the `destination-seagull-island` title has its own colon, so both lines carry two colons ("Agora, a história: Destino: Ilha das Gaivotas."): worth one listen.
- [phone] `reading-sound-retry-on-open` and `reading-sound-failed-404` were not run with an app at reader 3.
- [session] The sound packs of reader 3 are not published yet: after `dino-store.yml`, `schema-packs-gate` has to pass before the Dino release.

#### Small review findings (not fixed)

- .claude/skills/add-dino-language/SKILL.md:20 still names the deleted `FlavourWords` ("nothing reads `FlavourWords`") (noted while building; also in reviews/s782-high.md, checked list)
- docs/plan/slices/782-dino-story-of-lines-grammar.md:7 Touches lists `ReaderSchemaTests.cs`, which this slice does not edit (reviews/s782-medium.md #2)
- src/Dino/DinoReader.Core/StoryEndingLine.cs:79 a title ending in "!" or "?" gives "?."; older than this slice, every language (reviews/s782-medium.md #3)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:298 the missed-line output names no book, language or reader (reviews/s782-high.md #1)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:175 the total for a reader without the language leaves out the spoken lines (reviews/s782-high.md #2)
- tests/Dino/DinoReader.Tests/FrozenReaderSpokenTests.cs:50 only the `ending` line is tested, not `nowStory` or `title` (reviews/s782-high.md #3)
- destination-seagull-island/audio/pt/manifest.json:1480 (and pl, in dino-content) a title with its own colon gives two colons in both story-of lines; worth one listen (reviews/s782-content-high.md #1)
- .maestro/dino/reading-sound-getting.yaml:23 sends `skip-first-run` with no wait for the first-run screen; may flake (reviews/s782-check.md #1)

- .github/workflows/tools-selftests.yml:212 the `lock` flag is read from `files-audio-alignment.txt` (files changed since that job last passed), but the job starts on the expanded list and `check-audio-record.mjs` compares with the pull request's base; so a second push that leaves `content.lock` alone, while another job's list still names it, starts the job without its `npm ci` and it fails (run 52803161309, 2026-12-30). The push after a failure takes the whole pull request again. Fix: always install, or set the flag from the pull request's own diff (found while shipping, cause read from the workflow)

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s782-medium.md findings 3/3 "follow-up names no slice"
- review read: D:/ReadTheStupidText-worktrees/reviews/s782-high.md findings 3/3 "output names no book, language or reader version"
- review read: D:/ReadTheStupidText-worktrees/reviews/s782-content-high.md findings 1/1 "a title with its own colon now gives two colons"
- review read: D:/ReadTheStupidText-worktrees/reviews/s782-check.md findings 1/1 "with no wait for the first-run screen"
- #1 of `s782-medium.md` (the probe follow-up named no slice): the follow-up became work item 4 of this slice, built in commit 6e0739945; there is no fixer report.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s782-medium.md`): "but the diff edits neither" - small, so only listed here; `content.lock` has been edited since by the PC part, the test file entry stays in Touches.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s782-medium.md`): "the same defect exists in every language before this change" - small, so only listed here and left unfixed in this pull request.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s782-high.md`): "output names no book, language or reader version" - small, so only listed here and left unfixed in this pull request.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s782-high.md`): "counts pieces only, while other probes now add the spoken lines" - small, so only listed here and left unfixed in this pull request.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s782-high.md`): "the new tests exercise only the" - small, so only listed here and left unfixed in this pull request.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s782-content-high.md`): "a title with its own colon now gives two colons" - small, so only listed here; the listen is under Not yet verified.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s782-check.md`): "with no wait for the first-run screen" - small, so only listed here and left unfixed in this pull request.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s782-medium.md` (first review): 0 important, 3 small.
- `D:/ReadTheStupidText-worktrees/reviews/s782-high.md` (items 4 and 5): 0 important, 3 small.
- `D:/ReadTheStupidText-worktrees/reviews/s782-content-high.md` (dino-content pull request 47): 0 important, 1 small.
- `D:/ReadTheStupidText-worktrees/reviews/s782-check.md` (the fixes): 0 important, 1 small.
