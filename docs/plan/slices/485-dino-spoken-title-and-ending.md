### Slice 485 — Dino: the narrator says the book's name at the start and "And that was the story of …" at the end
**Product:** Dino

*Plan-cleanup check 2026-12-11 (20:37 run): keep open, not started. `git grep -e StoryEndingLine -e SpokenTitleAndEnding -e TitleEndingPieces -e "Now, the story of" origin/main -- src tools tests` finds nothing (origin/main fde3c5e9d); PR #1477 MERGED 2026-11-29T20:19Z. Items 1-6 and 2b open, no waits, nothing to move out.*

*Plan-cleanup check 2026-12-10 (22:39 run): keep open, not started. `git grep -e StoryEndingLine -e SpokenTitleAndEnding -e TitleEndingPieces origin/main -- src tools tests` finds nothing (origin/main 43f46991f); PR #1477 MERGED 2026-11-29. Items 1-6 and 2b open, no waits, nothing to move out. Slice 598 starts after this one.*

*Plan-cleanup check 2026-12-09 (22:12 run): keep open, not started. Re-read: `git grep StoryEndingLine origin/main` finds nothing; PR #1477 MERGED 2026-11-29T20:19Z. Nothing to move out; items 1-6 open.*

*Plan-cleanup check 2026-12-09: keep open, not started. `git grep StoryEndingLine origin/main -- src tools tests` still finds nothing; PR #1477 merged, PR #1484 CLOSED (`gh pr view`). No waits, no side items to move. Work items 1-6 all open.*

*Plan-cleanup check 2026-12-08: keep open, not started (own work items 1-6 all open). `git grep StoryEndingLine origin/main -- src tools tests` finds nothing. PR #1477 MERGED 2026-11-29. Draft PR #1484 (Sinbad book) is now CLOSED (`gh pr view 1484`, updated 2026-12-08T11:25Z), so the overlap note below no longer applies. No waits inside this slice.*

*Plan-cleanup check 2026-12-05: keep open, not started. Start condition met: PR #1477 (Slice 491) MERGED 2026-11-29T20:19Z (`gh pr view 1477`). Code check: `git grep StoryEndingLine origin/main -- src tools tests` finds nothing, so work items 1-6 are all still open. Draft PR #1484 (Sinbad book) is still open and overlaps this slice's `content/dino/*` files; it is a book PR, not a wait inside this slice's work.*

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `tools/dino/premade-audio/` (title and ending clips), `content/dino/*/audio/**` (new clips per book and language), `content/dino/*/book.json` (version bump per book), `src/Dino/DinoReader.Core/StoryEndingLine.cs` (new, the ending sentence per language), `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.App/Reading/SpokenTitleAndEnding.cs` (new, Slice 552), `tests/Dino/DinoReader.Tests/TitleEndingPiecesTests.cs` (new), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (new), `tools/dino/premade-audio/clip_manifest.py`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StoryTranslator.cs` (read only), `tools/dino/DinoReader.BookBuilder/` (`AudioPacks.cs`, `AudioCoverage.cs`, `ListenTrack*.cs`), `content/dino/*/audio-cast.json`.

**Starts after:** open PR #1477 (Farsi and Arabic speaker-first text; plan-not-needed: 491) merges: it changes `StoryVoicing.cs` and the Pigs fa/ar text, so Pigs' clips are rendered only after it.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** the clip manifest is index-keyed, one entry per spoken sentence (`tools/dino/premade-audio/clip_manifest.py:1-8`); the app finds clips with `Pack.Find(index, text)` (`AudioPackStore.cs:221`, from `StoryVoicing.cs:141`), and `check-audio` compares entries position by position. So the title and ending clips need their own manifest section (a manifest version bump read by the pack reader, `AudioPacks.cs` and `check-audio`), not extra sentence entries. Scale: 16 books x 15 languages = 240 manifests, 480 new clips, narrator voice "Hali" on `gemini-3.8-flash-tts` (`adapter_gemini.py:13`), rendered on this PC with `generate.py --batch` (the normal route is capped at 100 requests a day), then `build-listen-all <book>` per book; `dino-store.yml` builds the packs on merge.

## Why

Parents want the book's name read out when it starts and a closing line when it ends. Dino never makes speech on the phone; every line is a pre-made clip (`StoryVoicing`, App CLAUDE.md), so both lines are new clips for every book and language.

## Decisions (owner, 2026-11-29)

1. "it should say the name of the book out loud. At the end of the book it should say "And that was the story of xxx" for example "and that was the story of the ugly little duck" for sure these are in the same language as the book is being read."
2. Accepted in RefineScope: pre-made clips in the book's narrator voice for every book and every language, one audio update per book.
3. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice is sound only. The title is said over the cover page, the ending line over the last page before the back cover.

## Work

- [ ] 1. The ending line per language: "And that was the story of {title}" written naturally in each of Dino's languages, with the per-language title (`StoryTranslator.ShelfTitle`). Farsi goes through the usual pronunciation table. The same sentence is the line families read in Slice 486's ending step (RC3 shows "And that was the story of The Three Little Pigs.").
- [ ] 2. The premade-audio pipeline renders two more clips per book per language in the narrator's voice: the title and the ending line, same encoding and manifest as page clips.
- [ ] 2b. Added 2026-12-10 for Slice 598 (playlists; owner: "Every book after that: "…and that was the story of X." then "Now, the story of Y.""; putting the clip in this slice was suggested by the planning session so each book is rendered and updated once, and the owner did not object): a third clip per book per language, "Now, the story of {title}", written naturally in each language like item 1's line (Core, next to `StoryEndingLine`), rendered and shipped with the other two (16 books x 15 languages = 240 more clips). This slice only makes and ships the clip and lets the pack reader find it; Slice 598 plays it. Tests: the sentence per language, and the manifest section holds three clips.
- [ ] 3. Render, run the existing clip checks, bump every book and ship through the normal book update and audio packs.
- [ ] 4. Playback: the title clip plays before the first page when a read starts from the first page; the ending clip plays after the last story page, before the back cover. Starting mid-book plays no title. A book or language without the clips yet reads as today.
- [ ] 5. Android, iOS and the Windows head the same (shared code).
- [ ] 6. Tests: piece order for a read from page 1 and from a middle page; a missing clip is skipped.

## Design

No screen change (canvas note `noscreen`): "485 spoken title and ending: sound only. The title is said over the cover page, the ending line over the last page before the back cover." Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/canvas.json`.

## Verification

- Tests pass. S21 and iPhone: open a book in English and in one other language; the title is said first, over the cover page, and the ending line last, over the last page, in that language.

#### Not yet verified

#### Follow-ups
