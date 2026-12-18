# Background music: status and licence (Slice 671, decision 8 and 18)

**Current state: STAND-IN TRACK until the owner's pick is supplied.** The reel is mixed with `cheerful-kids-11.m4a`, the real track the LinkedIn bedtime film already uses (owner, 2026-12-17: "use whatever music you have for now, I will change it later"). Source and licence, copied from `../linkedin/b-bedtime/SPEC.md` (lines 69-71) and `REVIEW.md` (lines 57-60): HeyGen free music catalog via HyperFrames, catalog track "Astral Generated Music: 3602ebd4" (cheerful upbeat preschool pop, 43 s, the owner's pick 11 of 11 for that film, 2026-11-20); the catalog gives no separate licence text. **No licence text is on record for this track** (checked 2026-12-17: `SPEC.md` and `REVIEW.md` of the LinkedIn bedtime film say the catalog answer has no licence or terms field; the raw candidate list `raw/music-candidates/candidates.json` is not committed; the track's git history, `be2319ea4`, holds no licence file). Whether HeyGen's free music catalog allows use in a product advertisement is therefore **not verified**: the reel and its pack are NOT FOR POSTING until the track is swapped for the owner's pick (Fun Funk Upbeat, Pixabay) or the catalog's terms are read and written here. Tempo read by `node music.mjs tempo assets/bgm/cheerful-kids-11.m4a`: 120.3 bpm, first beat at 0.05 s, so the cuts on the 0.5 s grid of `index.html` land on its beat.

To swap in the owner's pick (Fun Funk Upbeat, Pixabay, below): put the file in this folder, run `node music.mjs tempo assets/bgm/<file>` (move the cuts in `index.html` if the tempo is not 120), then `node music.mjs duck assets/bgm/<file>` and render again. One file and one command.

`PLACEHOLDER-beat-120bpm.m4a` is a synthetic beat made by `node music.mjs placeholder` (ffmpeg expressions); it is no longer used. The Pixabay download was refused: `curl` to the Pixabay page returned HTTP 403 with Cloudflare's "Just a moment..." challenge on 2026-12-17, so no Pixabay track was fetched (no work-around was tried).

The owner's three short-listed tracks (Pixabay):

1. Fun Funk Upbeat, kornevmusic: https://pixabay.com/music/funk-fun-funk-upbeat-615464/
2. Funk Retro Disco Summer, kornevmusic: https://pixabay.com/music/disco-funk-retro-disco-summer-569041/
3. Percussion Fresh Cheerful Salsa Celebratory Party Music, REDproductions: https://pixabay.com/music/happy-childrens-tunes-percussion-fresh-cheerful-salsa-celebratory-party-music-183160/

Licence wording to keep beside the chosen file (as read on 2026-12-17 by the planning session, https://pixabay.com/service/terms/; this builder could not fetch the page): commercial use without credit is allowed, but promoting a product "is likely" to need a licence or consent. The owner picked from the list after being told. When the track is added, write here: the track page address, the date and the licence text read that day.

`music-ducked.m4a` is the stand-in track (first 33.5 s, faded out over the last 1.5 s) with the 12 dB ducking under the three voice windows of `cues.json`; it is regenerated, never edited.
