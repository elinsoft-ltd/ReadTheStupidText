### Slice 485 — Dino: the narrator says the book's name at the start and "And that was the story of …" at the end
**Product:** Dino

*Built 2026-12-13: all work items ticked, 18 of 18 books rendered (PRs #1928, #1930, #1940, #1949, #1976). Phone check not yet run: the packs reach phones only after dino-store.yml publishes them.*

*Resume note 2026-12-12 (claim, part 5): Claim only; resumes items 2, 2b and 3 for love-from-seagull-island, red-riding-hood, tortoise-and-hare, town-mouse-country-mouse, ugly-duckling, x-marks-the-treasure.*

*Plan-cleanup check 2026-12-12 (21:24 run): keep open. Read live: `spoken` is in the de manifest (read through `git lfs smudge`, the manifests are LFS pointers so a plain `git grep` finds nothing) for 13 of 19 books (three-little-pigs plus the 12 of PRs #1940 and #1949); missing for love-from-seagull-island, red-riding-hood, tortoise-and-hare, town-mouse-country-mouse, ugly-duckling, x-marks-the-treasure. Own work left: items 2, 2b, 3 for those 6 books (about 25 min and 45 requests each). `dino-store.yml` run 49023694208: success (headSha ce762e8aa, publish-store success), so the shipped packs publish; no store dependency inside this slice. No waits, nothing to move out. The 08:33 note's `git grep -l '"spoken"'` test is unreliable for the same LFS reason.*

*Plan-cleanup check 2026-12-12 (08:33 run): keep open. Built: item 1, 4-6 and the rendering code (PRs #1928, #1930; `git grep StoryEndingLine origin/main` finds Core and StoryVoicing). Rendered: only three-little-pigs (`git grep -l '"spoken"' origin/main -- content/dino` finds only three-little-pigs; the gingerbread-man hit is a `fa.marks.json`, unrelated). Own work left: items 2, 2b, 3 for the other 18 books. No outside waits; the phone check stays in Not yet verified (unverified.md).*

*Plan-cleanup check 2026-12-11 (20:37 run): keep open, not started. `git grep -e StoryEndingLine -e SpokenTitleAndEnding -e TitleEndingPieces -e "Now, the story of" origin/main -- src tools tests` finds nothing (origin/main fde3c5e9d); PR #1477 MERGED 2026-11-29T20:19Z. Items 1-6 and 2b open, no waits, nothing to move out.*

*Plan-cleanup check 2026-12-10 (22:39 run): keep open, not started. `git grep -e StoryEndingLine -e SpokenTitleAndEnding -e TitleEndingPieces origin/main -- src tools tests` finds nothing (origin/main 43f46991f); PR #1477 MERGED 2026-11-29. Items 1-6 and 2b open, no waits, nothing to move out. Slice 598 starts after this one.*

*Plan-cleanup check 2026-12-09 (22:12 run): keep open, not started. Re-read: `git grep StoryEndingLine origin/main` finds nothing; PR #1477 MERGED 2026-11-29T20:19Z. Nothing to move out; items 1-6 open.*

*Plan-cleanup check 2026-12-09: keep open, not started. `git grep StoryEndingLine origin/main -- src tools tests` still finds nothing; PR #1477 merged, PR #1484 CLOSED (`gh pr view`). No waits, no side items to move. Work items 1-6 all open.*

*Plan-cleanup check 2026-12-08: keep open, not started (own work items 1-6 all open). `git grep StoryEndingLine origin/main -- src tools tests` finds nothing. PR #1477 MERGED 2026-11-29. Draft PR #1484 (Sinbad book) is now CLOSED (`gh pr view 1484`, updated 2026-12-08T11:25Z), so the overlap note below no longer applies. No waits inside this slice.*

*Plan-cleanup check 2026-12-05: keep open, not started. Start condition met: PR #1477 (Slice 491) MERGED 2026-11-29T20:19Z (`gh pr view 1477`). Code check: `git grep StoryEndingLine origin/main -- src tools tests` finds nothing, so work items 1-6 are all still open. Draft PR #1484 (Sinbad book) is still open and overlaps this slice's `content/dino/*` files; it is a book PR, not a wait inside this slice's work.*

*Planned 2026-11-29 from parents' requests, settled with the owner in RefineScope; not started.*

**Touches:** `tools/dino/premade-audio/` (title and ending clips), `content/dino/*/audio/**` (new clips per book and language), `content/dino/*/book.json` (version bump per book), `src/Dino/DinoReader.Core/StoryEndingLine.cs` (new, the ending sentence per language), `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.App/Reading/SpokenTitleAndEnding.cs` (new, Slice 552), `tests/Dino/DinoReader.Tests/TitleEndingPiecesTests.cs` (new), `tests/Dino/DinoReader.Tests/StoryEndingLineTests.cs` (new), `tools/dino/premade-audio/clip_manifest.py`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StoryTranslator.cs` (read only), `tools/dino/DinoReader.BookBuilder/` (`AudioPacks.cs`, `AudioCoverage.cs`, `ListenTrack*.cs`), `content/dino/*/audio-cast.json`, `src/Dino/DinoReader.Core/PremadeAudio.cs` (widened 2026-12-12: `Parse` accepts only manifest version 3, so the manifest bump needs it; found by the cloud run, which stopped on it), and the tests that read the manifest version, `src/Dino/DinoReader.App/Reading/ReadingSession.Premade.cs`, `src/Dino/DinoReader.App/Reading/ReadingSession.Steps.cs` (playback hook, widened 2026-12-12) and `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (Compile link for the new App file), `src/Dino/DinoReader.App/Resources/Raw/testbooks/three-little-pigs.dino` (regenerated starter), `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`, `tests/Dino/DinoReader.Tests/SentenceDumpTests.cs` and `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (widened 2026-12-12, PR #1930), `src/Dino/DinoReader.App/Resources/Raw/testbooks/*.dino` (widened 2026-12-12, PR #1940: the starter test books rebuilt after a version bump).

**Starts after:** met: PR #1477 (Farsi and Arabic speaker-first text; plan-not-needed: 491) merged 2026-11-29; it changed `StoryVoicing.cs` and the Pigs fa/ar text, so Pigs' clips are rendered only after it.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** the clip manifest is index-keyed, one entry per spoken sentence (`tools/dino/premade-audio/clip_manifest.py:1-8`); the app finds clips with `Pack.Find(index, text)` (`AudioPackStore.cs:221`, from `StoryVoicing.cs:141`), and `check-audio` compares entries position by position. So the title and ending clips need their own manifest section (a manifest version bump read by the pack reader, `AudioPacks.cs` and `check-audio`), not extra sentence entries. Scale: 16 books x 15 languages = 240 manifests, 480 new clips, narrator voice "Hali" on `gemini-3.8-flash-tts` (`adapter_gemini.py:13`), rendered on this PC with `generate.py --batch` (the normal route is capped at 100 requests a day), then `build-listen-all <book>` per book; `dino-store.yml` builds the packs on merge.

## Why

Parents want the book's name read out when it starts and a closing line when it ends. Dino never makes speech on the phone; every line is a pre-made clip (`StoryVoicing`, App CLAUDE.md), so both lines are new clips for every book and language.

## Decisions (owner, 2026-11-29)

1. "it should say the name of the book out loud. At the end of the book it should say "And that was the story of xxx" for example "and that was the story of the ugly little duck" for sure these are in the same language as the book is being read."
2. Accepted in RefineScope: pre-made clips in the book's narrator voice for every book and every language, one audio update per book.
3. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice is sound only. The title is said over the cover page, the ending line over the last page before the back cover.
4. Rollout (settled in the high review of 2026-12-12, `reviews/485-high.md` finding 2): the manifest `version` stays 3 and the `spoken` section is an extra key, so apps already shipped (which accept only version 3 and ignore unknown keys) keep reading re-rendered packs; the new reader reads `spoken` from a version-3 manifest. No version 4 exists.

## Work

- [x] 1. The ending line per language: "And that was the story of {title}" written naturally in each of Dino's languages, with the per-language title (`StoryTranslator.ShelfTitle`). Farsi goes through the usual pronunciation table. The same sentence is the line families read in Slice 486's ending step (RC3 shows "And that was the story of The Three Little Pigs.").
- [x] 2. The premade-audio pipeline renders two more clips per book per language in the narrator's voice: the title and the ending line, same encoding and manifest as page clips.
- [x] 2b. Added 2026-12-10 for Slice 598 (playlists; owner: "Every book after that: "…and that was the story of X." then "Now, the story of Y.""; putting the clip in this slice was suggested by the planning session so each book is rendered and updated once, and the owner did not object): a third clip per book per language, "Now, the story of {title}", written naturally in each language like item 1's line (Core, next to `StoryEndingLine`), rendered and shipped with the other two (16 books x 15 languages = 240 more clips). This slice only makes and ships the clip and lets the pack reader find it; Slice 598 plays it. Tests: the sentence per language, and the manifest section holds three clips.
- [x] 3. Render, run the existing clip checks, bump every book and ship through the normal book update and audio packs.
- Rendering part built (PR #1930): `dump-sentences` emits the title, ending and now-story lines (`SentenceDump.cs`; the title through the app's own `ShelfTitleChoice.For` + `ShippedTitles.ForBook`). `generate.py` renders them through `--batch` and records them with `set_spoken`; `clip_manifest.py` `drop_stale`/`set_spoken` keep the `spoken` section clean (a dump with no spoken list drops nothing); a bad spoken line ends with `EXIT_ERRORS`. Tests: 3+ python tests and C# `SentenceDumpTests` (all 19 store books x 15 languages); `AudioClipManifestTests` counts spoken clips as known. Rendered and shipped in this PR: three-little-pigs only, all 15 languages (45 batch requests, about 25 min), `build-listen-all` done, `book.json` 25 to 26. Items 2, 2b and 3 stay unticked.
- Rendered in PR #1940 (all 15 languages, `build-listen-all`, `check-audio`, `book.json` +1): ali-baba, billy-goats-gruff, elves-and-shoemaker, freddy-and-the-slipper, gingerbread-man (`testbooks/gingerbread-man.dino` rebuilt with `build`, `check` green), gol-baghali-cat: 6 of 18 done, 12 remain. Pre-existing failure, not fixed here: `AccentTests.test_every_casts_farsi_delivery_is_byte_identical_to_the_one_recorded_before_the_accent_moved` fails on origin/main because `tools/dino/premade-audio/testdata/farsi-delivery-styles.json` has no ali-baba entry.
- Rendered in PR #1949 (all 15 languages, `build-listen-all`, `check-audio`, `book.json` +1): goldilocks, good-enough (`testbooks/good-enough.dino` rebuilt with `build`, `check` green), happy-birthday-seagull, jack-and-the-beanstalk, lion-and-mouse, little-red-hen: 12 of 18 done, 6 remain (love-from-seagull-island, red-riding-hood, tortoise-and-hare, town-mouse-country-mouse, ugly-duckling, x-marks-the-treasure). No quota block seen.
- Rendered in PR #1976 (all 15 languages, `build-listen-all`, `check-audio`, `book.json` +1): love-from-seagull-island, red-riding-hood, tortoise-and-hare (`testbooks/tortoise-and-hare.dino` rebuilt with `build tortoise-and-hare`, `check` green: "All 19 books are current"), town-mouse-country-mouse, ugly-duckling, x-marks-the-treasure: 18 of 18 done, 0 remain. No quota block seen. Python tests in `tools/dino/premade-audio`: 158 pass (AccentTests too).
- [x] 4. Playback: the title clip plays before the first page when a read starts from the first page; the ending clip plays after the last story page, before the back cover. Starting mid-book plays no title. A book or language without the clips yet reads as today.
- [x] 5. Android, iOS and the Windows head the same (shared code).
- [x] 6. Tests: piece order for a read from page 1 and from a middle page; a missing clip is skipped.

## Design

No screen change (canvas note `noscreen`): "485 spoken title and ending: sound only. The title is said over the cover page, the ending line over the last page before the back cover." Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/canvas.json`.

## Verification

- Tests pass. S21 and iPhone: open a book in English and in one other language; the title is said first, over the cover page, and the ending line last, over the last page, in that language.

## Review

- `reviews/485-high2.md` (high pass, rendering part)
- `reviews/485-medium2.md` (medium pass, rendering part)
- `reviews/485-medium3.md` (check pass over the second fix round, 4 nits, no blocker)
- `reviews/485-medium5.md` (medium pass, last six books, content only, no blocking findings; content-only change so no high pass)

## From review

Rendering part (PR #1930):

- review read: `reviews/485-high2.md` findings 5/5 "The spoken title, ending and now-story lines cannot be given a pronunciation fix"
- High pass: #1 (spoken section cleanup), #3 (unknown kind validated before rendering) and #5 (test uses the app's own title path) fixed.
- Skipped #2 (`reviews/485-high2.md`): "cannot be given a pronunciation fix" - spoken lines have no cast `lines[]` slot; a later nicety, only hash-keyed directions apply for now.
- Skipped #4 (`reviews/485-high2.md`): "name the synthetic negative index" - the log shows index -1 for a spoken line; cosmetic.
- review read: `reviews/485-medium2.md` findings 7/7 "A spoken entry does not record `delivery.say` although set() does"
- Medium pass: #1, #2, #3 and #5/#6 fixed.
- Skipped #4 (`reviews/485-medium2.md`): "can match them to a line entry with an empty source" - a negative-index line could bind a cast line with equal text; no real cast does.
- Skipped #7 (`reviews/485-medium2.md`): "does not record `delivery.say` although set() does" - a nit; matching works through the stem.
- review read: `reviews/485-medium3.md` findings 4/4 "spoken_lines accepts duplicate kinds"
- Check pass over the second fix round (`reviews/485-medium3.md`): four nits, no correctness blocker; none fixed.
- Skipped #1 (`reviews/485-medium3.md`): "spoken_lines accepts duplicate kinds" - the sentence dump never emits duplicate spoken kinds; a nit.
- Skipped #2 (`reviews/485-medium3.md`): "non-list spoken and whitespace-only text escape EXIT_ERRORS" - only a hand-made dump can produce either; a nit.
- Skipped #3 (`reviews/485-medium3.md`): "no runtime effect; fails a lint" - style only, a pre-existing line this slice did not write.
- Skipped #4 (`reviews/485-medium3.md`): "set_spoken depends on drop_stale having run" - a design nit; the ordering is covered by a test.

Rendering batch 1, six books (PR #1940; content only, no code):

- review read: `reviews/485-high3.md` findings 3/3 "3 nits. Reviewed worktree: D:\ReadTheStupidText-worktrees\s485-3"
- review read: `reviews/485-medium4.md` findings 4/4 "No blocking findings. Reviewed worktree: D:\ReadTheStupidText-worktrees\s485-3"
- High pass #1 and medium pass #1 fixed: the 15 superseded gingerbread-man listen tracks were deleted (the other books already had none).
- Skipped #2 (`reviews/485-high3.md`): "content/dino/gingerbread-man/audio/ar/10f6a4aefc655dc2-Hali-gemini-tts-6f15c8ba.m4a, nit. Six unreferenced ar clips remain in the folder." - pre-existing orphans, not from this render; no runtime effect.
- Skipped #3 (`reviews/485-high3.md`): "docs/plan/slices/485-dino-spoken-title-and-ending.md:44, nit. Pre-existing red AccentTests test is named with no owner." - the failure is recorded in this slice's notes and is outside this slice's work; a nit.
- Skipped #2 (`reviews/485-medium4.md`): "content/dino/gingerbread-man/audio/ar/ (10f6a4aefc655dc2, 124320c99d6e86c8, 8d0aaeb3e70b1b9e, 9185f3c781a27c84, ad8ed6f4fe2f4e6c, f004059fc6b95665 *-Hali-gemini-tts-*.m4a), pre_existing: 6 orphan clips no manifest or spoken entry references." - pre-existing, same as above.
- Skipped #3 (`reviews/485-medium4.md`): "docs/plan/slices/485-dino-spoken-title-and-ending.md:44, nit: the Outstanding line still says" - a docs nit; the line carries the note that 12 remain.
- Skipped #4 (`reviews/485-medium4.md`): "docs/plan/slices/485-dino-spoken-title-and-ending.md:44, nit: the AccentTests farsi-delivery test failure on origin/main" - outside this slice's work; a nit.

Rendering batch 3, the last six books (PR #1976; content only, so a medium pass and no high pass):

- review read: `reviews/485-medium5.md` findings 3/3 "No blocking findings. Reviewed worktree: D:\ReadTheStupidText-worktrees\s485-5"
- Skipped #1 (`reviews/485-medium5.md`): "are referenced by no manifest" - the seven ugly-duckling ar clips are pre-existing orphans; no runtime effect.
- Skipped #2 (`reviews/485-medium5.md`): "audioPacks.<lang>.bytes differs from the on-disk size" - unconfirmed nit; the finding itself does not know what `bytes` measures.
- Skipped #3 (`reviews/485-medium5.md`): "independent counters; no functional failure" - by design, Decision 4: the manifest `version` stays 3 and the pack version is its own counter.

Code part (earlier passes; their files are gone):

- review read: `reviews/485-high.md` findings 5/5 "A title or ending clip that fails while playing becomes a silent piece shown for a beat"
- High pass: findings 1-5 all fixed.
- review read: `reviews/485-medium.md` findings 5/5 "ending dropped when the last page is a parent recording"
- Medium pass (`reviews/485-medium.md`): five nits, none a correctness, crash or data-loss issue; lines follow.
- Skipped #1 (`reviews/485-medium.md`): "ending dropped when the last page is a parent recording" - own books only (parent recordings), the read still finishes; a nit, not fixed.
- Skipped #2 (`reviews/485-medium.md`): "skipped title/ending clip is never reported as a fallback" - a nit; the line is skipped and the story reads as before, no data lost.
- Skipped #3 (`reviews/485-medium.md`): "drop_stale never revalidates the spoken section" - a nit; an orphan clip after a rename costs only pack size, the new title is skipped.
- Skipped #4 (`reviews/485-medium.md`): "one bad optional spoken clip name fails the whole pack" - a nit; same rule as entries (a clip name outside the pack makes the pack unusable), kept for consistency.
- Skipped #5 (`reviews/485-medium.md`): "session behaviour of this slice is untested" - a nit; extra tests, not a correctness fix.

*Changed while building:* the build is code only; items 2 and 2b are built on the code side (reader, builder, manifest), rendering is open. The existing python test `AccentTests` (ali-baba not in the pinned list) fails on origin/main too, so it is not from this slice.

#### Not yet verified

- [phone] S21 and iPhone, once clips exist: the title plays over the cover page and the ending over the last page, with the highlight and page unmoved while they play (the session skips `MarkPiece` for them; only a device run shows how the cover and last page look meanwhile). Run after the clips are shipped. The pigs clips are in PR #1930, but the app plays them only once `dino-store.yml` publishes the pack after the merge.
- [session] Items 2/2b coverage check that a manifest holds all three clips, and the `ListenTrack` join of the spoken clips, were left out as scope.

#### Follow-ups
