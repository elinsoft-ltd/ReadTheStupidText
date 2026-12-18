# Combined feature reel: parents, English (`reel-parents-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption and the profile: https://go.elinsoft.co.uk/dino/reel-parents-en-2612 (counted as `reel-parents-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 76.4 s, H.264 + AAC. Every app screen fills the whole frame, with the captions in the middle of the screen on a soft dark veil; each caption comes first and leaves before the action plays clear. Scenes in the owner's order: caption "Why watching cartoon when you can listen to stories?!", the shelf scrolling through 12 books, "Traditional stories tailored for young kids!" and the wolf in the tub "No one gets harmed!", "Switch between 16 languages" with 16 flags and codes, Lion and the Mouse (English to German, the German line read), the learner caption and the Giant's one sung line, "Fee, fi, fo, fum! Hello, hello, everyone!", highlighted while it is sung, a playlist of 3 books gaining a 4th, the background music list ("Need background music?", then "Select from the list, or use your own"), end card (Dino icon, stores, "Link in the description", QR), centred. Every app screen is a real emulator recording of the Debug build, saved whole in `tools/dino/promo/recordings/` for later videos. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`).

## Caption (Reels / TikTok)

Why watching cartoon when you can listen to stories? Dino reads classic tales to children aged 1 to 9, in 16 languages, with a voice for every character. Playlists for bedtime and long journeys.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-parents-en-2612

#BedtimeStories #KidsBooks #LearnLanguages #ReadingWithKids

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. Which story does your little one ask for again and again?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", so "free to try" is true.)

## Profile (set once per account)

- Name field: Dino Reader
- Bio, Instagram and YouTube (up to 150 characters): `Bedtime stories for kids 1-9, read aloud in 16 languages with a voice for every character. Four stories free.`
- Bio, TikTok (up to 80 characters): `Bedtime stories for kids, read aloud in 16 languages. 4 stories free.`
- Profile link field (all three): https://go.elinsoft.co.uk/dino/reel-parents-en-2612
- Profile picture: `src/Dino/Branding/dino-icon-full.png`
- A link written in a caption usually cannot be tapped, so the profile carries the same link too.

## Known gaps (read before posting)

- **Captions:** they are the owner's own words; the shelf and lion scenes have none.
- **The music-list reorder is not shown**: no test hook moves a track (the drag handle has no automation id and scripted drags only scrolled the list), so the reel shows the deselect only. Nothing is drawn in its place.
- The pigs page is a still page (one frame held for its 10 s) with the English voice clip.
- **The Lion scene stops at German sentence 4**: the recording never reached "I'm the king of all the animals" (sentence 8). The scene is 9.6 s, only about 3 s of it highlight moving (the German voice is heard 4.8 s); the stretches where the recording holds one frozen picture are cut out, each of the 3 cuts covered by a light sweep on the beat.
- **The "Fee, fi, fo, fum!" frame is held 12.4 s**: the no-sound recording highlights it for about 1 s; the real frame is held for the whole Jack scene (the caption, then the sung line, 6.9 s, from 4.8 s into the scene), with nothing before or after the line.
- **The Debug build's "Unlocked ...s" countdown chip is painted over** (in the header's own colour) in the playlist and music scenes; it is not in the released app.
- The status-bar clock differs from scene to scene (recordings of different minutes).
- **The Debug build's "This part has no sound" label is painted over** (in the page's own colour) in the Jack scene: the Debug emulator has no paid audio pack, so the app's own voice clips are laid over the recordings (the Giant's sung line, the German line of the lion, the Three Little Pigs in English), timed to the highlight by frame; the released app shows no such label while the audio plays. Nobody has listened to the mix.
- **The shelf scroll is stitched from the recorded frames**: the emulator records the scroll at about 10 frames a second, so the real frames are painted on one tall picture and a window moves over it at a steady speed (no frame is invented); it shows the 12 books the recording reaches. The raw recording stays in `tools/dino/promo/recordings/`.
- **The playlist is not saved**: the scene ends on "4 of 4 will play" with the Save button not tapped.
- Voices: Lion (German), Giant (Elio, English) and the Three Little Pigs (English) are the app's own clips.
