### Slice 688 — Dino: a book's spoken title, ending and "now, the story" line can have a reading-only spelling
**Product:** Dino

*In progress: tooling merged, items 4-5 follow with the owner's pick.*

**Touches:** `tools/dino/premade-audio/audio_cast.py`, `tools/dino/premade-audio/generate.py`, `tools/dino/premade-audio/clip_manifest.py`, `tools/dino/premade-audio/test_premade_audio.py`, `tools/dino/premade-audio/README.md`, `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs`, `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs`, `tests/Dino/DinoReader.Tests/` (the audio-alignment test file, found when built), `content/dino/good-enough/audio-cast.json`, `content/dino/good-enough/audio/fa/` (new clips, manifest, listening track), `docs/books/fa-glossary.md`

**Source.** Owner, 2026-12-18, second review of the older books, `good-enough`, Farsi spoken title: "it says \"be andazeye kafie khoob\" instead of \"be andazeye kafi khoob\"". The voice adds a linking -e after «کافی» in «به اندازه‌ی کافی خوب». The displayed title must not change.

**Why it cannot be fixed today (read on `origin/main` a2630fb0e, 2026-12-18).**
- The title clip's text is the displayed title: `SentenceDump.SpokenLines` (`tools/dino/DinoReader.BookBuilder/SentenceDump.cs:105-114`) takes it from `ShelfTitleChoice.For(..., ShippedTitles.ForBook)` (the table in `src/Dino/DinoReader.App/ShippedTitles.cs`, "Good Enough" at line 72; store books use their `titles.json`, `Books.cs:69`). The ending and now-story texts are `StoryEndingLine.Ending` / `NowStory` around that title (`SentenceDump.cs:112-113`; the Farsi templates are `StoryEndingLine.cs` lines 16 and 37), so the same phrase is in all three clips.
- A page line gets a `say` in `audio-cast.json` (`lines`), but an entry is found by a non-empty English `source` plus `speaker` (`audio_cast.py:104`, `check_line_entry`; `find_piece` at line 165). The spoken pieces are made by `generate.py:244-253` (`spoken_lines`) with `source ""`, `speaker None` and a negative index, so the loader rejects an entry for them and `find_piece` cannot match them.
- The generator would read a `say` fine once one reaches a piece: `spoken_text` (`generate.py:43-45`) returns `delivery.say or text`, and the clip file name is keyed by it (`identity`, line 86). The manifest records the displayed text's hash, not the `say`'s (`clip_manifest.py:100`; entries the same, line 90), and the app confirms a spoken clip by the hash of the displayed text (`PremadeAudio.SpokenClipAt`, `src/Dino/DinoReader.Core/PremadeAudio.cs:54-55`, called from `StoryVoicing.cs:150-153`). So the app's lookup needs no change.
- Two gaps nobody had named: `set_spoken` (`clip_manifest.py:95-102`) does not record the `say` the way `set` does for an entry (lines 92-93), and `check-audio` never looks at the manifest's `spoken` section (`AudioCoverage.Gaps` compares `SentenceDump.Build(...).Sentences` only, `AudioAlignment.cs:181`; `AudioCoverage.cs:25`). So "check-audio is clean" says nothing about a title, ending or now-story clip today.

**ReaderSchema.** Not affected, by design: the key the app uses (the displayed text's hash) and the manifest shape (an extra `say` key inside a `spoken` entry, which `PremadeAudio.SpokenOf`, lines 165-190, ignores) do not change, and none of the files in `READER_SET` (`.github/scripts/check-reader-schema.mjs:18-31`) is touched. The builder runs `node .github/scripts/check-reader-schema.mjs` and, if it reports a file, follows `.claude/skills/reader-schema-bump/SKILL.md` (bump, or `reader-schema-ok:` on the commit).

**Decisions (decided by the planning session, not the owner).**
- The key is the piece's kind and language: a new optional `"spoken": [{"kind": "title", "lang": "fa", "say": "..."}]` list in `audio-cast.json`, `kind` one of `title`, `ending`, `nowStory` (the manifest's own names, `SPOKEN_KINDS`). A `say` is language-specific, as for a line. `check` fails before any request on an unknown kind, a missing `lang` or `say`, or a kind set twice for one language.
- A `say` for `ending` or `nowStory` is the whole sentence, since each is its own clip.
- The correction is also recorded in `docs/books/fa-glossary.md`: the row «کافی خوب» (Good Enough, the spoken title, «به اندازه‌ی کافی خوب», no linking -e) is already on `origin/main` (line 113). This slice keeps that row in step with the chosen spelling (a line in it naming the `spoken` entry).

design-ok: the link below is a private listening page (audio clips and a pick per line), not a design mock; there is nothing to copy into docs/design/.

**Decisions (user, 2026-12-19).** Listening page https://claude.ai/artifact/BQS8vu82pNAbJhRkSqL5a4 (slug 5440fbfe-f30a-4616-b13f-cddd4035c765; answers in its db docs `answers/title`, `answers/ending`, `answers/nowStory`; pick ids 0 = plain text with no `say`, 1 = «کافی، خوب», 2 = «کافی ... خوب», 3 = «کافیْ خوب»). Pick (saved by the page 2026-12-19 01:46 UTC): title 0, ending 0, now-story 0, no notes. File 0 is what the page shows as **"Clip 2"** on each line (the page orders the files 2, 0, 3, 1), and the page saves `null`, not 0, when nothing is chosen, so 0 is a click, not a default. On 2026-12-20 the owner did not recognise the words "your pick 0" ("what do you mean. there was no option"); told it was Clip 2 on that page, his answer was "ok, approved. go live". So: the plain spelling is right and no `spoken` `say` is added. The audio he heard (a fresh render of the plain text, not the book's earlier clip) is installed as the three clips: `title-0.mp3`, `ending-0.mp3`, `nowStory-0.mp3` from the page (sha256 df26ec2e..., 69759ef4..., eb751122...), re-encoded once to AAC mono 24 kHz 48 kbps m4a over `6391dd9ebd7294f6-*`, `920b90beff4ec817-*`, `3e6a9805304e8c62-*` (same names, text hash unchanged, manifest unchanged). `build-audio good-enough --lang fa` gave pack v6, `build-listen good-enough --lang fa` the v6 track (159 s; the track joins page sentences only, so the spoken clips are not in it, it was rebuilt only because the pack version moved), `check-audio good-enough` clean, `stamp` unchanged (v21), `check` current. Not committed: owner, 2026-12-19, "you are not to create a pr anymore" (Slice 675 part D moves `content/dino/**` out of this repo); staged only.

**Work**
- [x] 1. `audio_cast.py`: read, validate and bind the `spoken` list (`check`, a `bind_spoken`, the docstring example); a bound `say` reaches `Delivery.say` of the dump's spoken piece with the same `kind`. `clip_manifest.set_spoken` records the `say`; `drop_stale` / `identity` already follow the clip stem. Tests in `test_premade_audio.py`: accepted, each rejection above, a `say` of another language not applied, `--variants` on a spoken piece.
- [x] 2. `check-audio`: also compares the manifest's `spoken` section with the dump's spoken list (hash of each text, clip file present and not empty) and, when the cast has a `spoken` `say`, that the entry carries it. A test in the audio-alignment tests: a missing title clip, a stale hash and a missing `say` each fail; a clean book passes. `build-audio` packs the clips as before (`AudioPacks.cs:113-115` already lists the `spoken` entries); run it for `good-enough` fa and confirm the new clips are in the pack.
- [x] 3. `premade-audio/README.md` describes the `spoken` list in two lines. Run `check-reader-schema.mjs` and write its verdict in the slice.
- [x] 4. (built as the owner's pick, plain text, no `say`; clips installed) `good-enough` Farsi: add `spoken` entries for `title`, `ending` and `nowStory` that read «کافی خوب» without the linking -e (two or three candidate spellings rendered with `--variants`, never changing the displayed title), render the three clips with the book's narrator voice (Hali), `build-audio good-enough --lang fa`, `build-listen-all good-enough`, `check-audio good-enough` clean.
- [x] 5. (pick 0 on all three: see Decisions (user, 2026-12-19)) A listening page for the owner's ear (`voice-pick`, one question per clip kind, the candidates of item 4 against the current clip, since nobody else can hear it); the owner's pick is written into the slice and the `audio-cast.json` entries are set to it, re-rendered if the pick differs from the one built first.

*Items 4 and 5 were not in the tooling PR (#2249).* The book's clips and `audio-cast.json` went to the private book store with `content.mjs push` on 2026-12-20 (dino-content #4) and go live with PR #2282, together with the `docs/books/fa-glossary.md` line; the pick is in Decisions above.

**Built (items 1-3, 2026-12-19).** `audio_cast.py` reads, validates and binds `spoken` (a dump with no piece of the kind fails; another language's entry is not judged); `set_spoken` records the `say`; `--variants -1/-2/-3` reach title/ending/nowStory (tested). `AudioCoverage.SpokenGaps` + `AudioAlignment.ReadSpoken/SpokenSaysIn`: a manifest with no `spoken` section stays complete unless the cast has a spoken `say` (then each kind is a gap); with a section, each dump line needs an entry with the right hash, a present non-empty clip and the cast's `say`. `LiveAudioCheck` (downloaded packs) is unchanged. `check-reader-schema.mjs`: "Reader schema: nothing to raise." (exit 0). `check-audio` over all 391 manifests (all have a `spoken` section): clean, no existing-book spoken problems, so CI needs no softening. `docs/books/fa-glossary.md` not touched (the row at line 113 is a table row and open PR #2183 edits that file); add the `spoken` mention when items 4 and 5 land. The `build-audio good-enough` pack check waits for item 4's clips. Two Python tests (152 run, 2 fail) fail the same on `origin/main` itself (the implement agent's run in the primary checkout), unrelated (`test_every_casts_farsi_delivery_is_byte_identical...`: its pinned book list lacks 4 casts; `test_the_real_pigs_farsi_spelling_fixes_land_on_their_lines`: finds an empty say).

**Verification**
- `python -m unittest tools/dino/premade-audio/test_premade_audio.py` and the audio-alignment tests pass.
- `dotnet run --project tools/dino/DinoReader.BookBuilder -c Release -- check-audio good-enough` ends clean, and fails when a `spoken` clip or `say` is removed (scratch edit, not committed).
- The owner's pick on the listening page, written in this file.
- No app code changes, so no device check and no Android or iOS task; the app's lookup is unchanged (above).

## Review
- `reviews/s688-high.md`: 1 important (fixed), 5 small left.
- `reviews/s688-medium.md`: check pass over the fix; 0 important, 1 small left.

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/s688-high.md findings 6/6 "check-audio passes a stale clip after a `say` is removed from the cast."
- review read: D:/ReadTheStupidText-worktrees/reviews/s688-medium.md findings 1/1 "is reported stale."
- Finding 1 of the high review (a stale `say` the cast no longer has) was fixed in `AudioCoverage.SpokenProblem`: `check-audio` now fails a manifest entry that carries a `say` the cast no longer has; the medium pass confirmed it. No finding skipped.
- Checks: Python 152 run, 2 fail (the same two fail on `origin/main`); AudioAlignment tests 26 passed; `check-reader-schema` nothing to raise; `check-audio` on all 391 books clean.

#### Small review findings (not fixed)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` cast path rebuilt as `<audio folder>/../../audio-cast.json` (reviews/s688-high.md #2)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:206` `SpokenSaysIn` throws on a non-string `say` (reviews/s688-high.md #3)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` magic strings where constants exist (reviews/s688-high.md #4)
- `tools/dino/premade-audio/test_premade_audio.py:289` the variants test does not test its name (reviews/s688-high.md #5)
- `docs/plan/slices/688-dino-spoken-piece-reading-spelling.md:30` the "fail on main" line was unchecked; now confirmed on `origin/main` by the implement agent (reviews/s688-high.md #6)
- `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs:102` an empty-string manifest `say` is reported stale (reviews/s688-medium.md #1)

#### Not yet verified
- [phone] none; no app code changes.
- [owner] The Farsi spoken title, ending and now-story for `good-enough` read «کافی خوب» without the linking -e (item 5's listening page; the pick is still to come).
- [session] `build-audio good-enough --lang fa` packs the new clips (waits for item 4's clips).
