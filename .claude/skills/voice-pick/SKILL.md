---
name: voice-pick
description: Put a listening choice in front of the user and bring back their pick - render the same lines in each candidate voice (or spelling, flavour, pace) with the apps' own packs, publish one private listening page with a play button and a pick per question, wait for the answers, and return them. Use for "pick the default <language> voice", "which voice for the narrator", "listen to these and choose", Slice 195 and any slice whose work starts with the user's ear.
---

# Voice pick

The user's ear decides; this skill only makes listening fast and brings the answer back. It never
changes app code. The caller applies the pick (usually through `implement-slice`).

## 0. Measure or reuse before asking the ear

- A check a tool can measure (silence, clipping, length against the text, loudness, speed: ffmpeg, `run.py`'s length check)
  is measured and decided by the tool; it never goes on a page (Slice 330 was closed by measuring with ffmpeg, #1064).
- A question already answered (the slice file's *Decisions (user, <date>)*, an earlier page's answers) is reused, shown only
  as "your earlier pick" when the candidates are the same, and never asked again.
- Only a choice that is purely about how it sounds goes on the page. If nothing is left, publish no page and say so.
- A page that asks the owner to keep N shows at least 2N new candidates, or says at the top that fewer remain and why
  (2026-12-08: a music page offered 16 tracks for a pick of 10 and the owner had to ask for more).
- **At most 3 samples per option** on a listening or look page: one representative book and language unless the question is
  the difference between them, never a full grid of books x languages x variants. Owner, 2026-12-06: "I dont need you to make
  20 audios and pictures like what you did just now. 3 samples are fucking enough! dont waste my fucking resources".

## 1. Render

- Scratch files (venv, WAVs) live outside the repo or in the job's `tmp` folder, never in a tracked folder.
- Dino reads only pre-made clips, rendered with Gemini TTS: render Dino candidates with `tools/dino/premade-audio`
  (`generate.py`, see its README). Google audio goes by batch only (half price). Never ask Google or any other service to listen to a clip and say what it hears: the owner listens.
- **A sung line's sample is a song, never the voice reading it (Slice 770):** the `voice-pick` agent has no ElevenLabs tools and never makes one. The calling main thread or coordinator makes the song first (`create-dino-story`,
  *Sung lines*) and hands over the finished file. Play it after a line the same character speaks, at the same volume, since the question is whether the two sound like one character. With no file, use the Gemini clip and say on the
  page that the song is missing.
- Use the caller's lines; else two everyday sentences in the language plus one with a number and a name.
  The same lines for every candidate, the app's default pace, no flavour unless the question is about flavours.
- Label each clip with the voice id the code uses (the Gemini voice name for a Dino candidate) and a plain hint (woman/man). Convert to MP3 or OGG at 64-96 kbps to keep the page small.
- A Dino pick becomes the default by writing the chosen Gemini voice into the book's `audio-cast.json` (see `tools/dino/premade-audio/README.md`, *Cast*), then re-rendering the clips; the app needs no code change.
- Skip a candidate whose clip is silent or cut (check length against the text, as `run.py` does) and say so.

## 2. Page

- Publish one private Artifact (load `artifact-design` and `artifact-capabilities` first). Audio files go up as
  artifact assets in one publish. Capabilities: `{"assets":{}, "db":{"rules":[{"path":"answers","write":"user"}]}, "user":{}}`.
- One card per question ("Default Norwegian voice", "Dino narrator, woman", ...): every candidate in a row with
  play, and one choice (radio) plus an optional note. A "Done" button writes `answers/<question>` and `answers/done`.
- **Farsi audio plays at 1.75x, always (owner, 2026-12-17: "1x is too slow").** On every owner listening page, each audio element
  (every language the page plays, Farsi above all) gets `playbackRate = 1.75` set at `loadedmetadata`, at `play` and at
  `ratechange` (the browser resets the rate on load, and the owner's own change is put back), and the page says "plays at 1.75x".
- Order the candidates randomly but the same for every question, so the first one isn't favoured.
- Earlier picks for the same question (from the slice file) are shown preselected and labelled "your earlier pick".

## 3. Wait and return

- Give the caller the page link before the first wait, never only with the final report (a subagent has no message tool, so write
  "page: <link>" into the slice file's decisions the moment the page is published); the link is never held back until the answers arrive.
- Poll `answers` with `ArtifactData` every 5 minutes; stop at `done`, or after 2 hours idle (report "no answer yet",
  the page link, and keep nothing running).
- Write the page link into the slice file the caller names under *Listening page (owner has not answered yet)*; only the owner's picks, once given, go under *Decisions (user, <date>)*.
- Report: page link, each question -> picked voice id, notes, skipped candidates. At most 8 lines.
