### Slice 809: Dino: a sound word the voice gets wrong comes from a kept recording, never from the voice

**Product:** Dino

*Built 2027-01-01 in cloud batch 1 ([PR #3001](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/3001)), not merged; not yet verified: nobody has listened to a clip built from a kept recording.*

**Touches:** `tools/dino/premade-audio/words/fa/*.m4a` (new, 4 files), `tools/dino/premade-audio/say-words.json` (under 15 lines), `tools/dino/premade-audio/accepted-clips.json` (new, under 40 lines), `tools/dino/premade-audio/say_words.py` (under 80 lines), `tools/dino/premade-audio/kept_words.py` (new, under 220 lines), `tools/dino/premade-audio/generate.py` (under 80 lines), `tools/dino/premade-audio/batch.py` (under 40 lines), `tools/dino/premade-audio/render_all.py` (under 20 lines), `tools/dino/premade-audio/run_common.py` (under 5 lines), `tools/dino/premade-audio/test_kept_words.py` (new, under 320 lines), `tools/dino/premade-audio/test_say_words.py` (under 10 lines), `tools/dino/premade-audio/README.md` (under 15 lines), `tools/dino/DinoReader.BookBuilder/SayWords.cs` (under 110 lines), `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs` (under 25 lines), `tests/Dino/DinoReader.Tests/SayWordsTests.cs` (under 140 lines), `.claude/skills/create-dino-story/SKILL.md` (under 5 lines), `.claude/skills/create-dino-story/fa-glossary.md` (under 5 lines), `.github/workflows/dino-store.yml` (under 3 lines), `.github/workflows/tools-selftests.yml` (under 3 lines), `.github/workflows/dinoreader.yml` (under 3 lines), `.claude/test-map.json` (under 5 lines)

**Untried:** none

**Analytics:** none: a pronunciation fix in recorded audio; no screen, button or choice changes.

## Why

Owner, 2027-01-01, on page 24 of the Hans in Luck review page («شالاپ، شالاپ!»): "whyy the fuck is it this hard for you to get  \"shaalaap\" right?! Lets fix it for once and then update the fucking skill so it wouldnt make the same fucking mistake". Earlier, 2026-12-30: "it says "shalaap" instead of "shaalaap". This is happening on all the fucking books. Why cant you fix it once !"

[Slice 784](784-dino-farsi-say-words.md) sends the voice another spelling («شاآلاپ»), and the voice still says the first vowel short in some takes. Measured on spectrograms: first vowel of the Hans clip recorded with that spelling 0.15 to 0.17 s, in well-read recordings 0.22 to 0.41 s. «تالاپ» has the same fault (Hans line 29 about 0.07 s, about 0.35 s in crow-and-pitcher). Eight spellings failed; cutting in a good recording of the word by the same narrator worked.

## Decisions

- **The tool never lets Gemini say a listed word where a kept recording in that voice exists.** Nobody and nothing is asked to listen to a clip (owner, 2026-12-31). Google is called only by `batch.py`.
- **Kept recordings** are AAC 24 kHz mono files under `tools/dino/premade-audio/words/<lang>/` (this public repo; `check-no-tracked-books` guards only `content/dino`, `docs/books` and the marketing folders). A `say-words.json` entry names them per voice: `"recordings": {"Hali": {"one": "words/fa/x.m4a", "many": ["words/fa/a.m4a", "words/fa/b.m4a"]}}` (paths relative to the list's folder; `many` is optional). `word`, `say`, `onlyRepeated` keep working alone (as for «به»).
- A line with exactly one listed-word occurrence uses `one`; a line with more cycles through `many` (through `one` without `many`), so a doubled word is not one copy twice.
- **Starting recordings**, all Hali, from the shipped clips: «شالاپ» `many` = seconds 1.19-2.18 and 2.35-3.39 of x-marks-the-treasure `85bbab815f2bcad3-Hali-gemini-tts-6de2d2f6.m4a`; `one` = north-wind-and-sun `ca196454809ffb12-Hali-gemini-tts-d693aa50.m4a` (the clip the owner accepted). «تالاپ» `one` = crow-and-pitcher `520be32475ed3be6-Hali-gemini-tts-6de2d2f6.m4a`. Files are in `content/dino/<book>/audio/fa/`.
- **Finding the word:** the Slice 784 whole-word, once-or-repeated rule, run over the text that would be sent, matching both the book spelling and the list's `say` spelling. A line whose book text holds a word with a recording in its voice, while its cast `say` hides it in a third spelling, stops the run before any request.
- **A line built from parts:** only the text around the word goes to Gemini (batch only), each piece as its own clip keyed by its own text, voice and delivery (kept in the folder, so a swapped recording asks for nothing new). A piece with no letter or digit asks for nothing. The word comes from the kept file, its volume matched to the line (the pieces; else other clips of that voice in the folder), short fades, a pause by the punctuation at the joint. A line that is only the word, once or repeated, sends nothing to Gemini.
- The joined clip's variant is `<service>-<settings tag>-kept-<tag of the recordings used and the join recipe>`, so **swapping a recording file is enough**: the next render rebuilds the affected lines under new names. The manifest `say`, `text` and `hash` are as before.
- A word in a voice with no kept recording (and a word with no recording at all) is rendered as today.
- **The run's report** (`generate.py`, `render_all.py`, also `--dry-run`) names every line holding a listed word and where its sound comes from: the kept recording, a clip the owner accepted earlier, or the voice itself, written as "the owner has to hear this one".
- **`accepted-clips.json`** is the closed record of clips shipped or hand-joined before this slice: `{"<book>/<lang>": ["<clip file>", ...]}`. A listed-word line whose plain clip is in the record and in the folder keeps it: never re-recorded, never deleted. It is not added to for new renders.
- The 22 clips in it: billy-goats-gruff `9cbc38e514ea81b7-Hali-gemini-tts-6de2d2f6`; crow-and-pitcher `520be32475ed3be6-...-6de2d2f6`; destination-seagull-island `2e460056ce546c75-...-6de2d2f6`; fisherman-and-his-wife `ca196454809ffb12-...-6de2d2f6`; fisherman-and-jinni `6e82e1923c378c73-...-6de2d2f6`; fox-and-crow `520be32475ed3be6-...-500ef535`; gingerbread-man `aee5cbd9300e33df-...-6de2d2f6`; gol-baghali-cat `5c11e28ce9b3fdd4-...-e56bf4bc`, `a429d81bc699cd6d-...-e56bf4bc`, `063e3158c56a625b-...-e56bf4bc`; little-red-hen `ddfc22ec2ec116c3-...-6de2d2f6`, `425f9ce770ceff00-...-6de2d2f6`, `1ed5c99f51b98157-...-6de2d2f6`; love-from-seagull-island `d5695aed4fa39926-...-6de2d2f6`; man-boy-and-donkey and north-wind-and-sun `ca196454809ffb12-...-d693aa50`; three-little-pigs `9cbc38e514ea81b7-...-6de2d2f6`; ugly-duckling `8821c9c172b82102-...-6de2d2f6`; x-marks-the-treasure `85bbab815f2bcad3-...-6de2d2f6`; hans-in-luck (unmerged branch `feat/dino-book-hans-in-luck`) `de3d3cdb0a640ad8-...-6de2d2f6` («شالاپ، شالاپ!») and `3b20357604d2c002-...-6de2d2f6` (line 29); magic-porridge-pot (unmerged branch) `651f1bcf876dabcd-...-02bbde5a`. All `Hali-gemini-tts`, `.m4a`.
- **`check-audio`** fails a clip (entry or `spoken`, not a song) whose voice has a kept recording for a word its text or `say` holds, unless its variant holds `-kept-` or the clip is in the record. A missing or malformed list or record is a tool error, never a pass.

## Work

1. [x] The kept recordings, the list's `recordings` field (`say_words.py`, `SayWords.cs`) and `accepted-clips.json`.
2. [x] `kept_words.py` and its use in `generate.py`, `batch.py`, `render_all.py`: split, request only the pieces, join, record, report.
3. [x] `check-audio` rule (`SayWords.cs`, `AudioAlignment.cs`); CI trigger paths and `test-map.json` include `accepted-clips.json`.
4. [x] `create-dino-story/SKILL.md`, `fa-glossary.md` (the «شالاپ» row) and `premade-audio/README.md` say plainly: a sound word the voice gets wrong is fixed with a kept recording of the word, not another spelling; after every Farsi render the coordinator lists each line holding a listed word and says where its sound came from before the page goes to the owner; when the owner accepts a recording of a word, it is added to the kept set the same turn. Docs budgets hold.
5. [x] Tests in Python and C# holding the same cases as each other.

## Verification

- Python and .NET tests: splitting, word-only lines, voice without a recording, accepted clips, a swapped recording, the check.
- Every shipped Farsi manifest passes `check-audio`; a `render_all.py --dry-run` on hans-in-luck and magic-porridge-pot (copies of their folders) shows their accepted clips kept.

## What was run

Checked on the PC, 2027-01-01, after merging main:

- 271 premade-audio tests, 0 skipped.
- `render_all.py --dry-run --langs fa`: 33 book-languages, 0 requests.
- The real prepare step, run with no network on the 17 books that hold these words: nothing deleted, added or changed, and no manifest entry moved. The accepted clips of hans-in-luck (`de3d3cdb...`, `3b203576...`) and magic-porridge-pot (`651f1bcf...`) are kept.
- `check-audio`: no problem line about the word rule or a kept recording; magic-porridge-pot passes. hans-in-luck (unmerged, copied from its worktree) still fails it for unfinished work of that book: other languages' clips are not rendered for the new text, and the `fa` listening track has to be rebuilt (`build-audio`, `build-listen`), which that book's own run does.

## Review

#### From review

review read: `reviews/s809-high.md` findings 9/9 "fails a correctly joined kept clip"

review read: `reviews/s809-medium.md` findings 4/4 "a voice-recorded clip wrongly labelled"

- Applied #1 of `reviews/s809-high.md` (important): the `check-audio` say check now skips `-kept-` clips (commit 02070860c), checked in `reviews/s809-medium.md`.
- `reviews/s809-medium.md`: 0 important findings.
- The small findings of both passes are listed below.

#### Small review findings (not fixed)

- tools/dino/premade-audio/kept_words.py:224 the loudness reference for a line that is only the word depends on what the folder holds at build time, and the plan tag does not include it, so a later render never rebuilds the clip (reviews/s809-high.md #2)
- tools/dino/premade-audio/kept_words.py:121 a one-letter piece (a lone «و») is sent to Gemini as its own clip; if it comes back silent the line cannot be built (reviews/s809-high.md #3)
- tools/dino/premade-audio/kept_words.py:106 a ZWNJ suffix on a recorded word is cut off and voiced as a separate clip, with a hard seam (reviews/s809-high.md #4)
- tools/dino/premade-audio/batch.py:420 piece clips in no manifest are counted in `summary.rendered` and `summary.cached`, so `unit.changed` can read true when nothing was recorded (reviews/s809-high.md #5)
- tools/dino/premade-audio/kept_words.py:250 `report` names the wrong sound source for a sung line whose song clip is present (reviews/s809-high.md #6)
- tools/dino/premade-audio/kept_words.py:184 a cast `say` that keeps one recorded word and hides a second in a third spelling does not stop the run (reviews/s809-high.md #7)
- tools/dino/premade-audio/README.md:74 the list entry is still described without `recordings`; the Touches line undercounts `kept_words.py` and lists the unchanged `run_common.py` (reviews/s809-high.md #8)
- tools/dino/premade-audio/kept_words.py:193 under `--format wav` an accepted clip never matches, so the line is rendered again and its old clip dropped (reviews/s809-high.md #9)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:137 a kept clip skips the say check also for listed words with no kept recording in its voice (reviews/s809-medium.md #1)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:137 both checks trust the `-kept-` mark of the variant alone, so a wrongly labelled voice take would pass (reviews/s809-medium.md #2)
- tests/Dino/DinoReader.Tests/SayWordsTests.cs:123 the new theory covers only the allow path (reviews/s809-medium.md #3)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:77 the `Problems` summary does not say that kept clips are not judged (reviews/s809-medium.md #4)

#### Not yet verified

- [owner] Nobody has listened to a clip built from a kept recording: the next Farsi render builds one and the owner hears it on the review page. A rejected recording is replaced under `tools/dino/premade-audio/words/fa/` (that file and nothing else); the next render rebuilds the affected lines under new names.
- [owner] The run report also names «به» lines as "the owner has to hear this one" (19 lines in shipped books), because «به» has no recording.
