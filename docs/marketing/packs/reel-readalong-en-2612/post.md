# Feature reel: read-along highlight, English (`reel-readalong-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-readalong-en-2612 (counted as `reel-readalong-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 20.4 s, H.264 + AAC. The accepted combined reel's scene for this feature, the same picture, caption, voice clip and timing: "Learning a new language? Follow every line as it is read." then Jack and the Beanstalk in text-only view with the Giant's line "Fee, fi, fo, fum! Hello, hello, everyone!" highlighted while it is sung (12.4 s; the only voice is that one clip, nothing before or after it), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `readalong`).

## Caption (Reels / TikTok)

Learning a new language? Follow every line as it is read. Dino highlights each line while a voice reads it, so little ones can see the words and hear them together.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-readalong-en-2612

#LearnToRead #ReadAlong #KidsBooks #LearnLanguages

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. What is the first word your child learned to read?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", so "free to try" is true; Jack and the Beanstalk itself is not one of the four.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- **The "Fee, fi, fo, fum!" frame is held 12.4 s**: the no-sound recording highlights it for about 1 s; the real frame is held for the whole scene (the caption, then the sung line, 6.9 s, from 4.8 s into the scene), with nothing before or after the line.
- **The Debug build's "This part has no sound" label is painted over** (in the page's own colour): the Debug emulator has no paid audio pack, so the app's own clip of the Giant's sung line is laid over the recording, timed to the highlight by frame; the released app shows no such label while the audio plays.
- Ducking (measured, `music.mjs measure --video readalong`): the music drops 12.3 dB under the voice. Nobody has listened to the mix.
