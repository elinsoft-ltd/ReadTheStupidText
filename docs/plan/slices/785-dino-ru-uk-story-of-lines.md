### Slice 785 — Dino: the Russian and Ukrainian "story of" lines have wrong grammar

**Product:** Dino

*Built 2026-12-31 by [Slice 795](795-dino-ru-uk-story-of-line.md), merged as PR #2922 (29e2c45): nothing of this slice's own is left. The publish of the new books and the release are Slice 795 item 4.*

*Cleanup check 2026-12-31, before the merge (origin/main 4c07268b8, book store at `content.lock` 6733e61): corrected below: the clip and pack counts (were 104 clips, 26 books, 52 packs, 572 packs at 55e3f46) and which of fi, sv and hi set the title off after a colon.*

Found reviewing the fox-and-crow book (`reviews/fox-content-high.md` #1). [Slice 782](782-dino-story-of-lines-grammar.md) fixed de, fr, it, pt and pl; Russian and Ukrainian were not in it.

**Touches:** `src/Dino/DinoReader.Core/StoryEndingLine.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (under 20 lines), `src/Dino/DinoReader.Core/ReaderSchema.cs` (under 5 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `content.lock` (under 20 lines), `src/Dino/DinoReader.App/Resources/Raw/testbooks/{three-little-pigs,gingerbread-man,tortoise-and-hare,good-enough}.dino` (rebuilt by the book builder)

**Untried:** none

**Analytics:** none: spoken words change, no screen, button or choice.

## Found (read on origin/main at 5f772aa1f and in the book store at the `content.lock` commit 55e3f46, not run)

- The Russian and Ukrainian ending and "now the story" templates put the title, always in its dictionary form, after "про", which asks for another case (`src/Dino/DinoReader.Core/StoryEndingLine.cs:23`, `:33`, `:49`, `:59`). Example: "Вот и вся история про Лис и ворона."
- No other language needs the change. de, fr, it, pt and pl set the title off after a colon since Slice 782, as fi already does in its ending line and hi in both. The other templates showed no like fault (read, not checked by a native speaker).
- To record again: 112 clips, the ending and now-story line in ru and uk of 28 books (56 packs; counted 2026-12-31 in the book store's manifests; the live store list showed 23 of the books that day). Count again when building; each newly shipped book adds 4 clips.
- A clip is found by the hash of its spoken text (`PremadeAudio.cs:54-55`), so `ReaderSchema.Version` goes up (now 3, `ReaderSchema.cs:12`; `StoryEndingLine` is on `check-reader-schema.mjs`'s list). The number is one for the whole app, so every book's sound pack is rebuilt (28 books, 22 languages, 616 packs on 2026-12-31), not only ru and uk.
- Installed apps without the change: the compatibility probe counts the spoken lines (Slice 782 item 4), so the new ru and uk packs list no older version. Such an app is not offered them (`StoreCatalog.cs:93`, `AudioPackStore.cs:751`): it keeps the packs it has, takes no update of a book it has ru or uk sound for (`ReaderSchema.cs:70-71`, `BookUpdater.cs:119`), and gets no ru or uk book sound for a new download until the app is updated. The other 20 languages' packs list the older version and keep working.
- An updated app that still has an old ru or uk pack finds no clip for the new words and leaves both lines out (`StoryVoicing.cs:107-109`) until the new pack downloads.
- A family's own recording of the ending line is keyed by the line, not its words (`RecordLines.cs:24-25`), so it keeps playing.

## Work items

- [x] 1. In ru and uk, set the title off after a colon in both lines ("Вот и вся история: {0}.", "А теперь — история: {0}.", "І це була історія: {0}.", "Тепер історія: {0}."), with the two languages added to the colon test in `StoryEndingLineTests`. (Slice 795, PR #2922; the Russian now-story line is "А теперь история: {0}.", without the dash.)
- [x] 2. Raise `ReaderSchema.Version` by one and add its row in `versions.json`, following the `reader-schema-bump` skill. If another slice is raising it at the same time, share one raise and one rebuild. (Slice 795: 3 to 4.)
- [x] 3. Steps 5 and 6 of that skill: record the ru and uk clips again, rebuild every store book's sound packs and listening tracks, raise the changed books' versions, push the private book store, and commit the new `content.lock`. Rebuild the starter test books for their new versions. (Slice 795 item 3: `dino-content` pull request 78.)
- [x] 4. Run `reading-sound-getting` with a made-up pack on the emulator (dev app). The release waits for the new packs (`schema-packs-gate`) after `dino-store.yml` publishes them. (The flow passed on the emulator, Slice 795; the publish and release are Slice 795 item 4.)

## Verification

- `node .github/scripts/test-map.mjs run` passes; `check-schema`, `check-audio` and `check-reader-schema.mjs` pass.
- The ru and uk manifests of every book carry the new words in `spoken.ending` and `spoken.nowStory`, with new clips.
- The change is in shared code, so it covers Android, iOS and Windows alike.

#### From review

*From review:* no findings skipped. This slice had no review of its own; the work was reviewed under [Slice 795](795-dino-ru-uk-story-of-line.md).
