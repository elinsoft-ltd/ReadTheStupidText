# Feature reel: 16 languages, English (`reel-langs-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-langs-en-2612 (counted as `reel-langs-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 24.8 s, H.264 + AAC. The accepted combined reel's two scenes for this feature, the same pictures, captions, voice clip and timing: "Switch between 16 languages" with the 16 flags and their codes (7.2 s), Lion and the Mouse switched from English to German with the German line read in the app's own voice (9.6 s), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `langs`).

## Caption (Reels / TikTok)

Switch between 16 languages. Dino reads classic tales to children aged 1 to 9 in English, German and 14 more, with a voice for every character. Perfect for little ones learning a new language.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-langs-en-2612

#LearnLanguages #BilingualKids #KidsBooks #BedtimeStories

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. Which language would you pick for your child?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", and The Lion and the Mouse is one of the four, so "free to try" is true. 16 is the number of entries in `tools/dino/promo/reels/languages.json`, Italian included, 2026-12-18.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- **The Lion scene stops at German sentence 4**: the recording never reached "I'm the king of all the animals" (sentence 8). The scene is 9.6 s, only about 3 s of it highlight moving (the German voice is heard 4.8 s); the stretches where the recording holds one frozen picture are cut out, each of the 3 cuts covered by a light sweep on the beat.
- The Persian flag is the plain tricolour with no emblem (the owner's rule).
- The status-bar clock differs between the two scenes (recordings of different minutes).
- Ducking (measured, `music.mjs measure --video langs`): the music drops 11.9 dB under the German voice. Nobody has listened to the mix.
