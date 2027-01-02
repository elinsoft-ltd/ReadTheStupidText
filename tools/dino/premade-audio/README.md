# premade-audio (Slice 246)

Renders a Dino book's spoken sentences with Gemini TTS, one clip per sentence, on the user's PC. Python, stdlib only (plus `ffmpeg` for AAC).
The sentences come from the app's own code through the BookBuilder, so clip N is the app's piece N and its `sentence` is the highlight.

**Google audio goes by batch only (half price). Never ask Google or any other service to listen to a clip and say what it hears: the owner listens.** (Slice 787) `generate.py` renders one book-language or the candidates for one line, `render_all.py` many books; both send through `batch.py`. No scratch script calls Google, and `../google-batch-only.test.mjs` fails on any other call.

## Key

`GEMINI_API_KEY`, read from the environment, then from `D:/secrets/readthestupidtext/secrets.env` (`KEY=VALUE` lines; override the path with
`PREMADE_AUDIO_SECRETS`). With no key the run stops at once with `skipped: no key` and sends nothing. Add it with the `manage-secrets` skill.

## Run

```bash
# 1. the sentences the app reads aloud (store or starter book, one language): index, highlight sentence, spoken text, source text, speaker, narrator flag
dotnet run --project tools/dino/DinoReader.BookBuilder -- dump-sentences three-little-pigs --lang fa --out tmp/pigs-fa.json
# 2. one clip per sentence (add --dry-run first to see how many requests it needs; sends nothing)
python tools/dino/premade-audio/generate.py --sentences tmp/pigs-fa.json --max-requests 10
# offline tests
python -I -W error -m unittest discover -s tools/dino/premade-audio
```

**Spoken title, ending and now-story lines (Slice 485).** The dump also has a `spoken` list after `sentences`: `title` (`ShelfTitleChoice.TitleIn`, the name the app hashes), `ending` (`StoryEndingLine.Ending`) and `nowStory` (`StoryEndingLine.NowStory`), each `{kind, text, narrator}`. `generate.py` renders them as three more pieces in the narrator's voice, same encoding, and `Manifest.set` records them in the manifest's `spoken` section (still version 3, an extra key; never an entry, so `check-audio` compares the same entries as before). A dump without the list (an older one) renders as before; a manifest without the section is still complete for `check-audio`.

The text is the displayed translation (`fa.json`), plain: the `fa.speak.json` "how to read" table is for the on-device voice only (user, 2026-11-03). Pieces with no
letter or digit are left out. The animals' sounds are real recordings the app plays at its own slots (Slice 255), so the dump and the clips leave them out: nothing is spoken or generated for them.
The highlight `sentence` is the one holding the segment's `SourceStart`, as in the app. Clips go to `content/dino/<book>/audio/<language>/<hash>-<voice>-<variant>.m4a` with `manifest.json` (see *Where the clips live*); `--out <root>` writes to `<root>/<book>/<language>/` instead (a scratch run).

## Where the clips live: the private content store (Slice 265, Slice 675)

The clip cache is under each book's folder, `content/dino/<book>/audio/<language>/` (clips and `manifest.json`), as files of the private content store (the manifests are text in its private repo, the clips are
objects of its bucket). This repo's git ignores `content/dino`, so a worktree holds no clip until `content.mjs pull` fetches it. The packs (zips) are rebuilt from the clips and live in R2.
A render writes into the book folders, so it starts with the worktree's own copy; the plain pull (no `--own`) only links to shared, read-only books (Slice 727).

```bash
node tools/dino/content/content.mjs pull --own --dir content/dino   # a full, writable copy of every book
```

A render's changed clips go up with `node tools/dino/content/content.mjs push --dir content/dino`, never `git add`.

Fetch a book's clips before rendering or packing it: the generator treats a pointer file as an existing clip (so it would skip it) and `build-audio` refuses one. After a render, push the changed clips and the book's `audio-cast.json` (its `audioPacks`
record, updated by `build-audio`) with `content.mjs push`. **Then build the listening track on this PC (Slice 409):** `dotnet run --project tools/dino/DinoReader.BookBuilder -- build-listen-all <book>` runs `build-audio` and `build-listen` for every language that has a manifest (ffmpeg and ffprobe on the PATH, or `$FFMPEG`/`$FFPROBE`; about 1.5 to 4 minutes a book) and writes `audio/<lang>/listen-<lang>-v<n>[-t<take>].m4a` beside the clips (n is the pack version in `audio-cast.json`, take its optional `listenTake`; an older track of the language is deleted; `build-listen` refuses clips that no longer match the pack record); push the tracks with the clips and `audio-cast.json`, which now holds each language's `listenSeconds`. `check-audio` fails a language whose track is missing, empty, of another pack version or older than its clips. `dino-store.yml` does the rest on merge and installs no ffmpeg: it fetches only the books whose pack the live store lacks, builds those packs, stages the pushed tracks of any pack or track the live store lacks and uploads them with the book. The working files
(`batch-state.json`, `variants/`, kept `.wav`, `manifest.json.bak`) are git-ignored; the lock stays in `artifacts/premade-audio`.

**Check the manifests against the app (Slice 272):** `dotnet run --project tools/dino/DinoReader.BookBuilder -- check-audio [<book>...]` compares every `audio/<lang>/manifest.json` with the sentences the app reads now, position by position, and fails naming the book, language and first bad position (CI runs it on pull requests that touch Core, `StoryVoicing.cs`, the BookBuilder or `content/dino/**`, and in `dino-store.yml` before any pack is built). Fetch the manifests first: `node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/*/manifest.json"`. After a change that moves the count, re-run `generate.py` on the new dump (all clips present sends 0 requests and re-indexes the manifest) and `build-audio`.

## Cast: `content/dino/<book>/audio-cast.json`

Narrator voice and style, a voice and style per speaker name (as in the dump), an optional `direction` per character, optional `directions` by text hash (SHA-256 of the NFC
text; a hash follows the text if lines move) and optional `lines` for single lines: `{"speaker", "source", "occurrence"?, "as"?, "direction"?, "sing"?, "say"?, "lang"?}`. A line is found by
the dump piece's `speaker` (`null` for the narrator) and English `source`, which are the same in every language, never by index (each language's dump orders its pieces
differently), so one cast serves every language. `occurrence` (1-based, in dump order) is needed only when that speaker says that source more than once. An entry that matches no
piece, matches several without an `occurrence`, or sets a field of one piece twice fails the run before any request. `direction` applies in every language. The delivery sent to Gemini is `<style>; <direction>`
(`speech_metadata.style`). A speaker with no entry fails the run before any request. `check(sentences, language)` must run before any delivery (the language is a lower-case code such as `fa`). Format and rules: `audio_cast.py`. Fixture dumps for the Pigs binding test: `tools/dino/premade-audio/testdata/` (regenerate with `dump-sentences three-little-pigs --lang en|fa --out ...`).

### `as`: a line spoken in another character's voice

A line entry takes `"as": "<character name>"` (a name in `characters`): that piece is delivered with that character's voice, style and direction instead of its own speaker's. For a line the dump
tags as narration though characters say it, e.g. a chorus "they said together": `{"speaker": null, "source": "We all miss you, ...", "as": "Granny Seagull", "direction": "..."}` (Love from Seagull Island, page 15).
A `direction` on the same entry still wins over the character's own. An `as` that names no character, or sits on an entry whose speaker is not null, fails when the cast is loaded: `as` is for narration pieces only. It applies in every language.
`testdata/farsi-delivery-styles.json` pins the styles recorded before the accent moved (A8). An entry for a book added after A8 is optional: it is a copy of the current cast, so it guards only against later drift, and the test checks only the books that have one.

### `say`: a Gemini-only pronunciation fix per line (A6)

A line entry takes `say` next to (or instead of) `direction`: the text Gemini reads for that line in place of the book text, e.g. one word with a vowel mark.
`{"say": "...", "lang": "fa", "speaker": null, "source": "One evening, a big grey Wolf came walking down the road."}`. A `say` is language-specific, so it needs `lang` and applies
only to that language's run (other languages still match it against the dump so a stale entry fails, but do not apply it; its direction, if any, applies everywhere). The clip name follows the spoken text (the manifest `variant` stays the service and settings tag), so
changing a `say` re-renders that line only, and lines with the same `say`, voice and delivery share one clip. The manifest entry keeps the book `text` and `hash` (the app
matches clips by them) and records the `say`. The book text and the on-device voice are untouched.

### `say-words.json`: a word the voice says wrong in every book (Slice 784)

Per language, a list of `{"word", "say", "onlyRepeated"?}`. A line without its own `say` that holds a listed word is sent with the word written as `say`, in every book; the manifest records it as that line's `say`.
The whole word matches, once or repeated (joined by a space, a half-space or nothing), with any vowel marks; `onlyRepeated` needs two or more («به‌به», never «به» alone). A line's own `say` and the lyrics of a song are left as they are, and so is a `--variants` candidate.
`check-audio` fails a language with a Gemini clip recorded without it, so a new word in the list means rendering the affected lines of the shipped books in the same pull request (`render_all.py` finds them). The rules are in `say_words.py` and `SayWords.cs`; their tests hold the same cases.

**A word the voice still gets wrong after a spelling fix is cut in from a kept recording, never asked of the voice again (Slice 809).** An entry may add `"recordings": {"Hali": {"one": "words/fa/x.m4a", "many": [...]}}` (paths relative to this folder; `one` for a line with one occurrence, `many` in turn for more). `kept_words.py` splits such a line around the word: only the text around it goes to Gemini (each piece its own clip, in the folder and never in a manifest), the Generator joins pieces and the kept file (volume matched, short fades, a pause by the punctuation), and a line that is only the word sends nothing. The joined clip's variant ends `-kept-<tag>`, so swapping a recording file rebuilds the affected lines under new names. `accepted-clips.json` (`{"<book>/<lang>": ["<clip file>"]}`) is the closed record of plain clips the owner accepted before this: they are kept as they are, and nothing is added to it. `generate.py` and `render_all.py` (also `--dry-run`) print one line per line holding a listed word and where its sound comes from: a kept recording, an accepted clip, or "the voice itself: the owner has to hear this one". `check-audio` fails a clip of a voice with a recording for a word it holds unless its variant holds `-kept-` or it is in the record. When the owner accepts a take of a word, cut it into `words/<lang>/` and list it in `say-words.json` the same turn.

### `sing`: a line a character sings (Slice 770)

A line entry takes `"sing": {"style": "<song style and singer>", "seconds": 10}`, alone or beside `direction`, in every language (`seconds` is optional, a whole number from 3 to 30, default 10; `check` refuses any other shape):
`{"speaker": "Ant", "source": "Heave-ho, off we go, one more grain before the snow!", "sing": {"style": "Jolly children's marching song, one warm bright solo female voice"}}`.
The line may then be an ElevenLabs Music song. The song's clip is `<text hash>-<voice>-elevenlabs-song-<tag>.m4a` (the tag is a hash of the model, the full prompt and the seconds) beside the other clips.
**The fallback is the default:** while that file is not in the folder the line is an ordinary Gemini line, with the same clip name as without `sing`, so marking a line re-renders nothing and a missing song never blocks a book. Once the file is there, `generate.py` and `render_all.py` use it and send nothing for that line; delete it and the next run asks Gemini for the line again.
A book where only a song was added or removed counts as changed in `render_all.py`, so the listening track, `check-audio`, stamp, version and build steps run for it.

```bash
# the missing songs as JSON: book, language, line, lyrics, prompt, seconds, credits (15 a second), clip
python tools/dino/premade-audio/songs.py list --books ant-and-grasshopper --langs fa
# a downloaded song becomes the clip of its line
python tools/dino/premade-audio/songs.py add --book ant-and-grasshopper --lang fa --clip <clip from the list> --file song.mp3
```

`list` writes the lyrics as `[Verse]` and one row per line of the verse, and ends the prompt with "Sings the lines once each ...": a verse sent as one row had its first line sung three times and the second left out (Slice 811). Neither changes a clip name, so finished songs stay.
`songs.py` never calls ElevenLabs: the songs are made through the signed-in connection (`create-dino-story`, *Sung lines*). `add` trims the silence at both ends, matches the volume to that character's own speech clips in the folder (else the narrator's; with no speech clip yet, a fixed -18 LUFS),
writes the format of the other clips (the listening track joins them without converting) and reads it back with ffprobe before it is kept. A name that is not a song of that book and language, or a file that is silent or not audio, is refused (exit 1) and nothing is written. Adding the same name again replaces the song.
`add` needs `ffmpeg` and `ffprobe`; `--out <root>` works on a scratch folder, as in `generate.py`.

### `spoken`: a reading-only spelling for the title, ending and now-story clips (Slice 688)

`"spoken": [{"kind": "title", "lang": "fa", "say": "..."}]` in `audio-cast.json` gives the dump's spoken piece of that `kind` (`title`, `ending` or `nowStory`) a `say` for that language only; a `say` is the whole sentence, and `check` fails on an unknown kind, a missing `lang` or `say`, a kind set twice for one language, or an entry the dump has no piece for.
The manifest's `spoken` entry records the `say` (the app still keys by the displayed text's hash), `--variants -1`, `-2`, `-3` listens to candidates for title, ending, now-story, and `check-audio` now compares the `spoken` section (hash, clip file present and not empty, and the cast's `say`).

Listening test for 2-3 spellings of one line (one batch job with one request per candidate; writes no manifest entry):

```bash
python tools/dino/premade-audio/generate.py --sentences tmp/pigs-fa.json --variants 17 --say "<spelling 1>" --say "<spelling 2>"
```

The files land in `<out>/<book>/<language>/variants/<index>/1.m4a`, `2.m4a`, ... in the line's own voice and delivery (its `say` is ignored); a rerun replaces them (each only when its new clip is saved; after a complete run, files numbered beyond the candidates are removed). After a partial failure the same command asks only for the missing ones.
Put the chosen spelling into `audio-cast.json` as that line's `say` and render the book-language.

## Manifest (version 3)

`manifest.json` = `{"version": 3, "book", "language", "entries": [{"index", "sentence", "hash", "voice", "direction", "variant", "clip", "text"}]}`.
`variant` = `elevenlabs-song-<tag>` for a song, else `gemini-tts-<tag>`, the tag a hash of the request (model, voice, style incl. direction) built for a probe text. The clip file name is derived from text hash, voice and
variant, so a cache hit is "that file exists": an edited sentence renders one new clip, a changed voice, style or direction re-renders just the lines it touches, everything
else is reused. Saved after every clip; a rerun resumes. A manifest of another version is kept as `manifest.json.bak` and the list starts empty.

## Limits and budget

`--max-requests N` is the most requests in a run (default 200, so a typo cannot run a long book unbounded on a paid key; 0 = no limit). Every run prints how many requests it sends before the first one goes out.

One run per output folder: `<out>/.run.lock` (`artifacts/premade-audio/.run.lock` without `--out`) is an OS lock (dropped if the process dies); a second run exits 7. Exit codes: 0 done, 1 sentences failed or a clip is missing,
2 no ffmpeg, 3 no key, 4 401/403, 5 encode failure (the paid WAV is kept and encoded on the next run with no new request), 7 folder locked, 8 still waiting for a job, 9 the job was refused (400).
One rule picks the code at the end (`exit_code_for` in `generate.py`): a stop's own code (2-9 above) wins; otherwise 0 only when the run had no errors and every clip the book needs exists or is on the held-back list (clips an earlier run held back as silent or failed in several batch results), else 1. A run that ended cleanly but left a clip missing therefore exits 1, never 0.
A clip that trims to under 0.1 s (silent) counts as an error. Manifest entries that no longer match the dump (text, voice or variant) are dropped at the start of a run.

## Batch mode (the only route)

A batch request costs half of a normal one. Batch jobs are also not counted against the paid tier's cap of 100 requests a day (proven 2026-11-03: a batch submitted after the day's 100 were used succeeded), so a whole book-language renders in a few jobs. `--batch` is accepted from old commands and changes nothing.

```
python tools/dino/premade-audio/generate.py --sentences tmp/pigs-fa.json [--batch-chunk 200] [--poll-seconds 20] [--wait-minutes 60]
```

- Only cache misses are sent (see *Manifest* for the clip names). `--max-requests N` caps how many go into this run's batches.
- Misses are split into several jobs at `--batch-chunk` requests (default 200) or about 15 MB of inline requests (the vendor limit is 20 MB).
- **Resume:** each submitted job name and the clip keys it covers are written to `<out>/<book>/<language>/batch-state.json` before polling. Waiting more than `--wait-minutes` (default 60) ends the run with exit 8 and the state kept; rerun the same command and it polls the pending job instead of submitting again (a job lives 48 h; Google's target is 24 h, observed about 2 minutes for 20 requests). A finished job's clips are saved, then its state entry is removed. Before each submit an "intent" (a unique display name `rtst-<book>-<lang>-<n>-<id>` and its keys) is written to the state file; if the answer is lost, a rerun finds the job by that name in `GET v1beta/batches` instead of submitting twice. A job the vendor no longer knows (404/410) is dropped and its clips become misses. A clip that comes back silent is listed in the state file and not requested again until `batch-state.json` is deleted.
- **Errors:** a request that failed (or came back without audio, or silent) is reported by key, the good clips are kept, and the failed ones stay misses for the next run; exit 1. A FAILED/EXPIRED/CANCELLED job clears its state, is reported, exit 1. A 400/401/403 on submit or poll exits 4 with the message and no retry (jobs already submitted stay in the state file).
- Clips an earlier run held back (silent, or failed in two batch results) are printed as `note:` lines and do not make a rerun exit 1; a clip already saved is never rewritten from a batch result that arrives later. A submit that failed with 429/5xx exits 1 and says a rerun resumes (it looks the job up by name first). A state file with a malformed entry stops the run with a message and sends nothing.
- `--dry-run` prints how many requests and jobs it would send, also with `--variants`. A `--variants` run keeps its own `batch-state.json` in its `variants/<index>/` folder.
- **Many books at once: `render_all.py` (Slice 637).** Rendering Slice 485's clips for 18 books took about 21 hours when each book was submitted and waited for in turn. One command now pays the wait once:

  ```
  python tools/dino/premade-audio/render_all.py [--books a,b|all] [--langs all|fa,de,...] [--dry-run] [--max-jobs 100] [--max-enqueued-tokens N] [--file-input] [--test-sentence TEXT] [--no-book-steps]
  ```

  It dumps the sentences of every chosen book and language (BookBuilder `dump-sentences`), finds the misses with the usual cache check, and prints one plan (misses per book-language, number of jobs, biggest job, one submit phase and one wait phase); `--dry-run` stops there and sends and writes nothing. Then one **submit phase** puts every book-language's misses into jobs named `rtst-<book>-<lang>-<n>-<id>` (at most `--max-jobs` alive at once, the vendor's 100; the rest go in as jobs finish, still in the same run) and writes them to one run-level `render-all-state.json` (in `--out`, default `artifacts/premade-audio`) before polling; a rerun polls them and submits nothing twice (a lost submit answer is found by its display name). One **wait phase** polls all jobs together, and as each job ends its book-language's clips are written, encoded and recorded in its manifest, without waiting for the other books. The failure rules are the ones above (exit 4 on 400/401/403 or 9 on a refused submit, 404/410 drops the job, `--wait-minutes` ends with exit 8 and the state kept, a failed or silent key stays a miss). After the wait, for the books that changed and are complete: `build-listen-all`, one `check-audio`, `stamp`, `build` and `check`, once for all of them (`--no-book-steps` skips this). Between `stamp` and `build` each of those books' `book.json` version is raised to at least 1 above its version in `origin/main`, store books and starters alike (`stamp` alone skips store books and does not see audio). A book already above `origin/main` keeps its version, so a rerun after a failed step raises nothing twice; a book `origin/main` does not have keeps its version. Fetch first, so `origin/main` is current. The book steps need the books' `audio/` and `high-res/` in the worktree's own copy (`content.mjs pull --own`); then push the clips, the tracks and `book.json` with `node tools/dino/content/content.mjs push --dir content/dino` (the run prints that line when the books live in a clone of the content store).
  - **Input route:** jobs carry their requests inline (at most 200 requests or 15 MB a job). When all requests of a run together pass 15 MB, or with `--file-input`, each job's requests are instead uploaded as a JSONL file to the Files API and the job is created from the file; its results come back as a file that is downloaded and read line by line (a failed download is tried again at the next poll). A failed upload creates no job and stops the run (exit 9, 4 or 1). Built from the Batch API docs and tested against fakes only: not yet proven by a live run.
  - **Enqueued-token cap:** `--max-enqueued-tokens N` keeps the estimated input tokens (UTF-8 bytes of text and style / 3) of the jobs alive at once under `N`, splitting and holding back jobs; one job always goes when none is alive. Default 0, no limit: the rate-limits page listed no value for `gemini-3.8-flash-tts` (read 2026-12-14) and no API returns the account's value; AI Studio's Rate Limit page shows it. If the vendor refuses jobs for it, set this or lower `--max-jobs`.
  - **Small real run:** `--test-sentence TEXT` renders only that one sentence for each chosen book-language (none of the books' misses), into `<out>/test-sentence/<book>/<language>/` with its own state file, so the real clips and manifests are not touched; the book steps still run for the chosen books. Run it in a scratch worktree and never commit the result (the books' version is bumped). The same sentence twice is cached and renders nothing, so change it for a new run.

    ```bash
    git worktree add --detach ../ReadTheStupidText-worktrees/s637-smallrun origin/main
    cd ../ReadTheStupidText-worktrees/s637-smallrun
    node tools/dino/content/content.mjs pull --own --dir content/dino --include "content/dino/three-little-pigs/audio/**" --include "content/dino/goldilocks/audio/**" --include "content/dino/gingerbread-man/audio/**" --include "content/dino/three-little-pigs/high-res/**" --include "content/dino/goldilocks/high-res/**" --include "content/dino/gingerbread-man/high-res/**"
    python tools/dino/premade-audio/render_all.py --books three-little-pigs,goldilocks,gingerbread-man --langs en,fa,de --test-sentence "A small test sentence." --file-input --dry-run
    python tools/dino/premade-audio/render_all.py --books three-little-pigs,goldilocks,gingerbread-man --langs en,fa,de --test-sentence "A small test sentence." --file-input
    ```

    That is 9 paid requests in 9 jobs. Leave out `--file-input` to try the inline route.
- **One book, three languages at a time** (measured 2026-11-18, `docs/plan/notes/2026-11-18-premade-audio-parallel.md`: about 1:43 a language against 3:45 one by one) is the recipe for a single book with `generate.py` by hand: the lock allows one run per output folder, so give each process its own scratch `--out <scratch>/pa-<lang>` (empty, or holding only that language's earlier batch state), run at most three at once (`xargs -P3`), and when one exits 0, check its `manifest.json` names only bare clip files, then copy that language's clips and `manifest.json` into `content/dino/<book>/audio/<lang>/`. Not more than three until a wider run is measured. For more than one book use `render_all.py`.
- **429 "exceeded its monthly spending cap"** is the Gemini project's spend cap, not a rate limit: stop, don't resubmit, and ask the user to raise it at https://ai.studio/spend; jobs already submitted wait (`BATCH_STATE_RUNNING`, all requests pending) and a rerun polls them once the cap is raised.

## Encoding

`ffmpeg` (on PATH or `$FFMPEG`), native `aac` encoder, mono 48 kb/s, `-movflags +faststart`, leading and trailing silence cut at -50 dB with a 0.05 s pad kept
(`silenceremove` forward and on the reversed audio). Without ffmpeg the run exits with a message; `--format wav` keeps the vendor's WAV (24 kHz mono 16-bit) instead.

## Request shape

`models/gemini-3.8-flash-tts:batchGenerateContent`, single speaker: the shapes are in the docstring of `batch.py`. The clip names hold a hash of the older Interactions request (`adapter_gemini.py`, `settings_request`): it is never sent and must not change, or every clip is recorded again. Voices Hali, Elio, Cleo are not in the doc's 30-voice list (the extended voice library).

## Known gaps

- Voices in `audio-cast.json` other than Hali are chosen from the documented descriptors, not yet heard.