### Slice 784: Dino: one list of Farsi words the voice must be asked to say another way

**Product:** Dino

*Built 2026-12-30 (items 1 to 4), merged as [PR 2844](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2844) (0e47326e1, 2026-12-31), in `dino-v1.152.1`. Not yet verified, see below.*

**Touches:** `tools/dino/premade-audio/say-words.json` (new, under 20 lines), `tools/dino/premade-audio/say_words.py` (new, under 80 lines), `tools/dino/premade-audio/audio_cast.py` (under 40 lines), `tools/dino/premade-audio/generate.py` (under 20 lines), `tools/dino/premade-audio/test_say_words.py` (new, under 200 lines), `tools/dino/premade-audio/test_premade_audio.py` (under 60 lines), `tools/dino/premade-audio/README.md` (under 15 lines), `tools/dino/DinoReader.BookBuilder/SayWords.cs` (new, under 120 lines), `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs` (under 60 lines), `tests/Dino/DinoReader.Tests/SayWordsTests.cs` (new, under 240 lines), `.claude/skills/create-dino-story/SKILL.md` (under 5 lines), `.claude/skills/create-dino-story/fa-glossary.md` (under 10 lines), `.github/workflows/dino-store.yml` (under 3 lines), `.github/workflows/tools-selftests.yml` (under 3 lines), `.github/workflows/dinoreader.yml` (under 3 lines), `.claude/test-map.json` (under 5 lines), `content.lock` (2 lines), `src/Dino/DinoReader.App/Resources/Raw/testbooks/` (the two test books the build rewrites)

**Untried:** none

**Analytics:** none: a pronunciation fix in recorded audio; no screen, button or choice changes.

## Why

Owner, 2026-12-30, on a book page: "it says "shalaap" instead of "shaalaap". This is happening on all the fucking books. Why cant you fix it once !" and, on «به‌به»: "should be read as "bah bah" it is being read as "be be"". The book text is right; the Gemini voice reads it wrong. A per-line `say` fixes one book only, so every new book gets the mistake again.

## Decisions

- `tools/dino/premade-audio/say-words.json`, per language: a list of `{"word", "say", "onlyRepeated"?}`. Farsi: «شالاپ» → «شاآلاپ», «تالاپ» → «تاآلاپ», «به» → «بَه» with `onlyRepeated`.
- A match is a run of the whole word, once or repeated, joined by a space, a half-space (ZWNJ) or nothing, with any vowel marks (U+064B-U+0652, U+0670) inside. Every part of the run is replaced; the separators stay. A letter, digit or mark next to the run means no match.
- `onlyRepeated` (the exclamation «به‌به», «به به», «بهبه», «به به به») replaces only runs of two or more, and a part joined by a half-space to another word does not count: «به» alone ("to"), «به بَهرام», «به بهت» and «به به‌زودی» stay as they are.
- A line's (or spoken piece's) own cast `say` wins: the list is not applied to it.
- Sung lines are left alone: a song clip keeps its name and lyrics (the list is for the Gemini voice), and existing songs are not re-made.
- The book text, the manifest `hash` and `text`, and the highlight alignment do not change. The manifest `say` records what was sent. A line with no listed word keeps its exact clip name.
- `check-audio` fails a language whose manifest has a Gemini clip (entry or `spoken`) where applying the list to `say ?? text` would change it, or where the text holds a listed word and `say` is neither the list's current spelling of that text nor one of the cast's own `say` values of that language. Song clips (`elevenlabs-song`) are not judged. A missing or unreadable list file is a tool error, never a pass.
- The word «مُشاوِر» ("moshaaver") is added later, when the owner has picked its sample.

## Work

1. [x] The list, `say_words.py` and its use in `audio_cast.py` (one place, so `generate.py`, `batch.py`, `render_all.py` and `songs.py` all get it); songs keep the cast's own say only.
2. [x] `check-audio` (`SayWords.cs`, `AudioAlignment.cs`), reading the same file; CI triggers and `test-map.json` include the list.
3. [x] `create-dino-story/SKILL.md` and `fa-glossary.md`: when the owner corrects how a word is said, it goes into the list the same turn (docs budget rules).
4. [x] PC: re-record the affected Farsi lines of the shipped books (billy-goats-gruff, fisherman-and-jinni, gingerbread-man, gol-baghali-cat, little-red-hen, love-from-seagull-island, three-little-pigs, ugly-duckling, x-marks-the-treasure, destination-seagull-island, ant-and-grasshopper, freddy-and-the-slipper, town-mouse-country-mouse, red-riding-hood), rebuild their Farsi listening tracks, raise their versions, push the content. Books on unmerged branches are not touched.

## Verification

- Python and .NET tests for the matching (doubled, tripled, marked, false friends, own say, songs).
- Every shipped Farsi manifest passes the new check before the merge.
- After the merge `dino-store.yml` uploads the changed books (read the run).

## Changed while building

- Item 4 (2026-12-30): 23 Gemini batch requests gave the 24 Farsi clips of the 14 books. Their Farsi listening tracks were rebuilt, their versions raised and the content pushed ([dino-content PR 52](https://github.com/elinsoft-ltd/dino-content/pull/52), open; `content.lock` pins `4372a227`, which holds the closed PR 49 and dino-content main with fox-and-crow).
- The build also rewrote the two committed test books, `gingerbread-man.dino` and `three-little-pigs.dino`; they are committed with the new pin.
- Book steps on the PC: `check-audio` reported "All 308 audio manifests line up" (14 books x 22 languages) and the build passed for each book. BookBuilder `check` failed on this PC, naming other books' missing back covers and two other books (good-enough, tortoise-and-hare) whose pictures and audio were never pulled here; GitHub runs it with the full content.

## Heard by a model (2026-12-30), not verified by ear

**No longer allowed (owner, 2026-12-31: "you should never ask google or any other voice service to do that!"; Slice 787).** This is the record of what was done; never repeat it. The owner listens.

gemini-3.7-flash wrote each new clip down in Latin letters six times; the count is the hearings with the vowel right. The control, the clip the owner accepted (north-wind-and-sun 64), got 4 of 6.

- At or above the control: billy-goats-gruff 78 (6), freddy-and-the-slipper 50 and 117 (6), town-mouse-country-mouse 13 and 45 (6), ant-and-grasshopper 67 (6), little-red-hen 94 (6) and 98 (4), three-little-pigs 62 (6), destination-seagull-island 42 and 116 (6), ugly-duckling 14 and 92 (6).
- Below the control at first, replaced by a better take with the same spelling: billy-goats-gruff 58 (0 to 6), gingerbread-man 56 (0 to 6), gol-baghali-cat 45 (0 to 5), x-marks-the-treasure 89 (1 to 6), fisherman-and-jinni 90 (3 to 6), red-riding-hood 61 (0 to 6).
- **Still below the control, installed as first recorded:** gol-baghali-cat 35 (0; best take 2), gol-baghali-cat 43 (0; best take 3), little-red-hen 3 (0; takes 0), little-red-hen 97 (0; best take 3), love-from-seagull-island 24 (2; no take heard with a long vowel, and some of its hearings were refused).
- 26 retake requests made, 2 refused. The spending-cap 429 came back twice and stopped the calls, so no other spelling was tried (`شاآآلاپ` is the first to try) and the list is unchanged. Takes are kept in `ReadTheStupidText-worktrees/reviews/s784-takes/`.

## From review

- review read: `reviews/s784-high.md` findings 6/6 "although test-map.json sends it to dino-tests-1/2/3."
- review read: `reviews/s784-medium.md` findings 1/1 "A render would still pick it up (the clip name changes)."
- Applied #1, important (`reviews/s784-high.md`, fixer report in its Outcome section): `say-words.json` added to `dinoreader.yml`'s `pull_request.paths`.
- Applied #4, small, promoted (`reviews/s784-high.md`, fixer report in its Outcome section): a text that holds a listed word must have been sent as the list spells it now, or as a cast `say` of that language. The check pass found its other part, a word removed from the list, still passing; that is listed below.
- The check pass (`reviews/s784-medium.md`) found no important finding and one small one.

## Small review findings (not fixed)

- tools/dino/DinoReader.BookBuilder/SayWords.cs:84 a cast's own `say` that still holds a listed word can never pass `check-audio`, and the message says to render again (reviews/s784-high.md #2)
- tools/dino/premade-audio/say_words.py:29 a vowel mark after a listed word's last letter (an ezafe kasra) is dropped by the replacement (reviews/s784-high.md #3)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:35 the C# and Python readers of the list accept different files (reviews/s784-high.md #5)
- tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:172 `ProblemsOfPack` is 33 lines, over the 3-30 line method rule (reviews/s784-high.md #6)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:93 removing a word from the list still leaves its old spelling passing (reviews/s784-medium.md #1)

## Not yet verified

- Of the five joined clips below, the owner has heard three; the other two and the clip fox-and-crow 11 now reuses have not been listened to by the owner. Never ask a model to hear them (Slice 787).

## Joined and reused clips (installed 2026-12-30)

- Owner, 2026-12-30, after three of the five on [the listening page](https://claude.ai/artifact/UGSNWcvFpv7qk9j7PG4mBj): "three repaired «پالاش» lines looks right". All five are installed (gol-baghali-cat 35 and 43, little-red-hen 3 and 97, love-from-seagull-island 24) and the three Farsi tracks rebuilt. The old clips are in `ReadTheStupidText-worktrees/reviews/s784-takes/before-splice/`.
- **A new recording of one of these five lines would undo the repair:** the clip names are those of the plain spelling, so `generate.py` keeps them as they are unless the text or the list changes.
- fox-and-crow 11 «به‌به‌به!» came to `main` recorded without the list, and failed GitHub's `audio-alignment` and one test. It now uses billy-goats-gruff 78 («بَه بَه بَه!», same narrator, heard right 6 of 6); its Farsi track is rebuilt.
- How the five were made: seven more spellings (`شاآآلاپ`, `شااالاپ`, `شآآآلاپ`, `شا لاپ`, `شاه‌لاپ`, `شاآلآپ`, `شآ‌لاپ`; 32 takes) reached at most 3 of 6, so the word itself was replaced in the old clips by the same narrator's well-read recording (north-wind-and-sun 64, fisherman-and-jinni 90, x-marks-the-treasure 89), cut in at the pauses. `splice.py` in `ReadTheStupidText-worktrees/reviews/s784-takes/splice/` made them.

## After the merge

- [session] GitHub passes again on PR 2844 with the new pin.
- [session] After the merge, the `dino-store.yml` run uploads the 15 books.
