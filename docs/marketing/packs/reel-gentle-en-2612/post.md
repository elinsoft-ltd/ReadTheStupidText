# Feature reel: gentle stories, English (`reel-gentle-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-gentle-en-2612 (counted as `reel-gentle-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 18.0 s, H.264 + AAC. The accepted combined reel's scene for this feature, the same picture, captions, voice clip and timing: "Traditional stories tailored for young kids!", the wolf in the tub of The Three Little Pigs read in the app's own English voice, "No one gets harmed!" (10 s), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `gentle`).

## Caption (Reels / TikTok)

Traditional stories, tailored for young kids. In Dino, no one gets harmed, not even the wolf in the tub. Gentle tales for children aged 1 to 9, read aloud with a voice for every character.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-gentle-en-2612

#BedtimeStories #GentleStories #KidsBooks #ReadingWithKids

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. Which classic tale should we soften next?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", and The Three Little Pigs is one of the four, so "free to try" is true.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- The pigs page is a still page (one frame held for its 10 s) with the English voice clip, played from 2.8 s into the scene, after the first caption has gone.
- The caption "No one gets harmed!" comes in a pill on the wolf page after the page was seen alone, as in the combined reel.
- The status-bar clock is the recording's (a different minute from the other videos).
- Ducking (measured, `music.mjs measure --video gentle`): the music drops 12.5 dB under the voice. Nobody has listened to the mix.
