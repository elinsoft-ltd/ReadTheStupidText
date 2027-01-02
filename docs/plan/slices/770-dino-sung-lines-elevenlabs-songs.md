### Slice 770 — Dino: a character who sings really sings (ElevenLabs song), with Google's voice as the fallback
**Product:** Dino

*Built and reviewed 2026-12-30.*

*Plan-cleanup check 2026-12-31 (verdict: closed, the Watch line fired): The Crow and the Pitcher has ElevenLabs song clips in all 22 languages (`audio/<lang>/*-elevenlabs-song-*.m4a` in the book's content folder, made 2026-12-30, listed in the manifests), and a coordinator session read the account's `tier` as `creator`. The music terms (https://elevenlabs.io/music-terms, read 2026-12-31) give Starter, Creator and Pro "For Individual Use Only"; Scale covers organizations under 10 employees. Which plan covers Elinsoft's books stays the owner's choice (one Outstanding work line in `plan.md`).*

*Plan-cleanup check 2027-01-02 (the choice is still open, no answer found with `user-says.mjs`): the book is already listed, so "before it is listed" no longer applies. The live list (`https://dinoreader.sirous.uk/api/stories`) shows The Crow and the Pitcher, The Emperor's New Clothes and The Man, the Boy and the Donkey, and Slice 811 put ElevenLabs songs into six older books, live 2027-01-02. The music terms (same link, "Last updated: 09 October 2026", read 2027-01-02) still give Free to Pro "For Individual Use Only" and Scale "fewer than 10 employees".*

*Changed while building:*
- `songs.py add` leaves speech clips too short to measure out of the volume match; with no speech clip yet it uses a fixed -18 LUFS, so the skill runs `add` again after the render.
- A song is always an `.m4a`, also in a `--format wav` run (`generate.py` `clip_file`, `batch.py`).
- `voice-pick` never makes a song: the caller makes it and hands over the file (its agent has no ElevenLabs tools).
- `songs.py list` shows an identical song once per book and language, not once across books.
- The new tests are in `test_songs.py`; `test_premade_audio.py` and `.claude/test-map.json` did not change.

*Checks:* 242 premade-audio tests green. Scratch run on The Ant and the Grasshopper (fa, en): with the two approved songs no line needs a request; with them deleted one line per language goes back to Gemini. The ElevenLabs steps of the skill have not been run on a real book.

*Review, small findings not fixed:* an unknown `--lang` ends in a traceback (`songs.py`); the ffmpeg tests do not skip without ffmpeg; the `find_ffprobe` docstring overstates its likeness to `ListenTrack.cs`; the skill's *Sung lines* steps 5 and 6 name `render_all.py` without `--books`, which defaults to every book.

**Untried:** none

**Analytics:** none: the app plays the same clip files as before, no new screen, button or choice

**Touches:** `tools/dino/premade-audio/songs.py` (new) (over 20 lines), `tools/dino/premade-audio/test_songs.py` (new) (over 20 lines), `tools/dino/premade-audio/audio_cast.py` (over 20 lines), `tools/dino/premade-audio/generate.py` (over 20 lines), `tools/dino/premade-audio/render_all.py` (under 20 lines), `tools/dino/premade-audio/encode.py` (over 20 lines), `tools/dino/premade-audio/test_premade_audio.py` (over 20 lines), `tools/dino/premade-audio/README.md` (over 20 lines), `.claude/skills/create-dino-story/SKILL.md` (over 20 lines), `.claude/skills/voice-pick/SKILL.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)

## Why

Owner, 2026-12-30, after listening to Google's ant speaking and then an ElevenLabs Music song, in Farsi and English: "this is good. voices match. apply this on the skill so it would be used going forward. fall back to google tts if I am out of credit in elevenlabs".

## Decisions

- Only sung lines use ElevenLabs. Everything else stays on Gemini TTS in batch mode (owner, 2026-12-30: "lets add the elevenlabs only for the singing parts of the books audio").
- The song is ElevenLabs Music (`eleven_music_v2_5`, voice plus backing music), not the text-to-speech "[singing]" voice: the owner rejected that one ("neither are singing").
- The approved recipe, word for word: prompt "Jolly children's marching song, one warm bright solo female voice singing in <language>, light acoustic guitar and hand claps, simple catchy melody, mid tempo. Starts singing immediately, no intro."; parameters `duration_seconds` 10, `lyrics_type` custom, `lyrics` the line's text. The style and the singer change per character, the rest stays.
- Decided by this session: songs are made through the signed-in ElevenLabs connection (the plugin's `creative_generate_in_flow`), the way the approved samples were made, not through an API key. No key is stored, and the Music API is refused on the free plan ("The Music API is only available to paid users", ElevenLabs docs, read 2026-12-30). So the Python tool never calls ElevenLabs: it lists the songs to make and takes in the files.
- Decided by this session: **the fallback is the default.** A sung line without a song file is an ordinary Gemini line, exactly as today. Running out of credit, a refusal or no connection therefore needs no special path and never blocks a book.
- Decided by this session: a **free** plan counts as "no credit" for a book that goes to a store, because the free plan gives no commercial licence. The skill says so to the owner once per book. (Music terms, https://elevenlabs.io/music-terms, read 2026-12-29: Starter, Creator and Pro are "For Individual Use Only"; which paid plan fits a company's app is the owner's choice, not decided here.)
- Songs are made in every language (owner, 2026-12-30, asked "Farsi and English only, or all 22 languages": "all 22 languages"). At 4 lines of 10 seconds a book needs about 14.7 minutes of music; the monthly caps in the music terms (read 2026-12-30) are Creator 62 and Pro 304 minutes, so about 4 or 20 books a month.
- One song per sentence piece. A verse the dump cuts into two pieces would be two unrelated songs, so a sung verse is written as one piece, like "Heave-ho, off we go! One more grain before the snow!" sang Ant; a verse in two pieces stays on Gemini.
- Not in this slice: music for the marketing videos (waits for the licence choice), and re-rendering books already in the store.

## Work

- [x] 1. **Cast marker and clip choice.** A `lines` entry in `audio-cast.json` takes `"sing": {"style": "<song style and singer>", "seconds": 10}` (`seconds` optional, 3 to 30, default 10); it may stand alone or beside `direction`, and applies in every language. `check` refuses a bad shape. A sung line's song clip is named `<text hash>-<voice>-elevenlabs-song-<tag>` (tag: hash of model, full prompt and seconds). `Generator.identity` returns the song's identity when that clip file exists in the folder, else today's Gemini identity, unchanged, so adding `sing` to a line re-renders nothing. `generate.py`, `generate.py --batch` and `render_all.py` all follow from that. Lyrics are the text Gemini would read (`say` when set).
- [x] 2. **`songs.py`.** `list --books <a,b> --langs <all|fa,...>` prints JSON, one entry per missing song (book, language, line, lyrics, full prompt, seconds, credits at 15 a second, clip name), identical songs once; `add --book --lang --clip <name> --file <mp3>` turns the downloaded file into the clip: leading and trailing silence trimmed, volume matched to that character's own speech clips in the folder (else the narrator's), and the same format as every other clip (the listening track joins clips without converting them, `ListenTrack.cs`), read back with ffprobe before it is kept. A name that is not a wanted song, or a file that is silent or not audio, is refused and nothing is written.
- [x] 3. **`render_all.py`:** a book where only a song was added or removed counts as changed, so the listening track, `check-audio`, stamp, version and build steps run for it.
- [x] 4. **Tests** (offline): no song file gives today's Gemini clip name; a song file wins and the manifest names it; removing it falls back; `list` and `add` as above, a refused file writes nothing; the changed-book rule. `.claude/test-map.json` regenerated.
- [x] 5. **Skills and README.** `create-dino-story`: the writer keeps a sung verse in one piece and marks it with `sing` in the cast; in `listening-review` the Farsi songs are made before the Farsi render, the other languages' songs after `translated`; the steps are `songs.py list`, one `account_get_usage` read, then one song at a time (poll until done, download, `songs.py add`), stopping at the first refusal or when the credits left are fewer than the next song costs; the normal render then fills every line without a song with Google's voice, and the report names those lines so they can be made later. `voice-pick`: a sung line's sample is a song. README: the marker, both commands, the fallback.

## Verification

- `python -I -W error -m unittest discover -s tools/dino/premade-audio` is green.
- On a scratch copy of The Ant and the Grasshopper (`--out`, Farsi and English): `songs.py add` with the two approved songs, then `generate.py --dry-run --batch` shows those two lines need no request; delete the song clips and the same dry run lists them as Gemini lines again. No credits and no Gemini requests are spent.
