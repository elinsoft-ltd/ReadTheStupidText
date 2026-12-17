# Combined feature reel: parents, English (`reel-parents-en-2612`)

**NOT FOR POSTING: stand-in music, final track (Fun Funk Upbeat, Pixabay) not in yet.** The stand-in track has no licence text on record (see `tools/dino/promo/reels/assets/bgm/LICENCE.md`), so its use in an advertisement is not cleared.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the bio / first description line: https://go.elinsoft.co.uk/dino/reel-parents-en-2612 (counted as `reel-parents-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 33.5 s, H.264 + AAC. Scenes in the owner's order: caption "Why watching cartoon when you can listen to stories?!", the shelf scrolling, "Traditional stories tailored for young kids!" and the wolf in the tub "No one gets harmed!", "Switch between 15 languages" with 15 flags and codes, Lion and the Mouse (English to German, the German line read), the learner caption and Jack's text-only line highlighted as read, a playlist of 3 books gaining a 4th, the background music list (one track deselected), end card (Dino icon, stores, "Link in the description", QR). Every app screen is a real emulator recording of the Debug build. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`).

## Caption (Reels / TikTok)

Why watching cartoon when you can listen to stories? Dino reads classic tales to children aged 1 to 9, in 15 languages, with a voice for every character. Playlists for bedtime and long journeys. Link in bio.

#BedtimeStories #KidsBooks #LearnLanguages #ReadingWithKids

## Known gaps (read before posting)

- **Captions:** they are the owner's own words (the extra shelf and lion captions were removed); the shelf and lion scenes have none.
- **Music is a stand-in** (`cheerful-kids-11.m4a`, the track the LinkedIn bedtime film uses) until your pick (Fun Funk Upbeat, Pixabay) is supplied; Pixabay refused the automated download (HTTP 403, Cloudflare challenge) and nothing was worked around. To swap: put the file in `tools/dino/promo/reels/assets/bgm/`, run `node music.mjs duck assets/bgm/<file>` and render again. See `assets/bgm/LICENCE.md` there for the track's source and the three Pixabay pages.
- **The music-list reorder is not shown**: no test hook moves a track (the drag handle has no automation id and two scripted drags did not start it), so the reel shows the deselect only. Nothing is drawn in its place.
- The pigs page is a still page (a 1.4 s recording with its last frame held) with the English voice clip.
- The Debug emulator has no voice: the book's own audio clips are laid over the recordings, timed to the highlight by frame (Jack's "Fee, fi, fo, fum!" at 19.0 s, the German "Ich bin der König von allen Tieren!" at 14.9 s). Nobody has listened to the mix.
- Voices: Lion (German), Giant (Elio, English) and the Three Little Pigs (English) are the app's own clips.
