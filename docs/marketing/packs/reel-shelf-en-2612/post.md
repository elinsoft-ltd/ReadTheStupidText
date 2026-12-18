# Feature reel: the book shelf, English (`reel-shelf-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-shelf-en-2612 (counted as `reel-shelf-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 20.0 s, H.264 + AAC. It is the accepted combined reel's own scenes for this feature, the same picture, captions and timing: the caption "Why watching cartoon when you can listen to stories?!" (4 s), the book shelf scrolling down through the books (8 s), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `shelf`).

## Caption (Reels / TikTok)

Why watching cartoon when you can listen to stories? Dino is a shelf of classic tales for children aged 1 to 9, read aloud with a voice for every character.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-shelf-en-2612

#BedtimeStories #KidsBooks #ReadingWithKids #StorytimeForKids

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. Which story is on your shelf tonight?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", so "free to try" is true.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- **The shelf scroll is stitched from the recorded frames**: the emulator records the scroll at about 10 frames a second, so the real frames are painted on one tall picture and a window moves over it at a steady speed (no frame is invented); it shows the 12 books the recording reaches. The raw recording stays in `tools/dino/promo/recordings/`.
- **The shelf scene has no caption of its own** in the owner's storyboard, so this video opens on the combined reel's lead-in caption.
- The status-bar clock is the recording's (a different minute from the other videos).
- Nobody has listened to the mix. Ducking: this video has no app voice, so the music plays at full level.
