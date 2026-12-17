# Slice 670: Dino books for age 5+ may have 26 pages; Farsi review audio plays at 1.75x

**Product:** Dino
**Touches:** `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `tests/Dino/DinoReader.Tests/{StoreStoryTests,StoreValidationStageTests,AuthoredVoiceTests}.cs`, `.claude/agents/dino-story-{writer,reviewer}.md`, `.claude/skills/{create-dino-story,dino-storytelling,voice-pick,farsi-review-book}/SKILL.md`, `book-plan.md` (the "Owner words only" rule text only)

Owner (2026-12-17):
- "books for 5+ kids can be more than 18 pages. it can be up to 26 pages."
- "can you always set the playback speed for the farsi preview to 1.75x? I want to review and 1x is too slow"

## Work items

- [x] `StoreValidation.MaxPagesFor(ageMin)`: 26 pages when the book's minimum age is 5 or more, else 18 (minimum stays 8); the text-stage line names the limit that applies. Tests for both sides: age 4 with 18 passes and 19 fails, age 5 with 19 and 26 passes, 27 fails (`StoreValidationStageTests`); `StoreStoryTests` uses the same function.
- [x] Page limit text in the writer and reviewer agents, `create-dino-story` and `dino-storytelling` skills.
- [x] Farsi (every) audio on an owner review or listening page plays at `playbackRate = 1.75`, set at `loadedmetadata`, `play` and `ratechange`: written in `create-dino-story`, `voice-pick` and `farsi-review-book`. No repo code builds these pages (they are Artifact pages written by the agents), so there is no builder or test.
- [x] `AuthoredVoiceTests`: Donkey, Dog, Cat and Rooster (Bremen Town Musicians) added to the animals without an animal kind. Fisherman, Jinni, Ali Cogia and the other new characters are all persons or fantasy kinds, so they need no entry.
- [x] Docs drift: `create-dino-story` board step table and listening-page text now follow the current flow (voices in `draft-review`, Farsi audio only after `story-approved`, `listening-review` ends on "text approved"); `book-plan.md` "Owner words only" lists `story-approved` and the `listening-review` to `text-approved` move; the reviewer's description says "the owner's rules, limits and fidelity to original.md (not taste)".

## Notes

- No `ReaderSchema.Version` bump: only the store-book validation limit changed, not how a book is read.
- No store-products doc mentions 18 pages.
- `docs/books/destination-seagull-island/original.md` records an earlier owner decision "at most 18 pages" for that book; left as it is.
