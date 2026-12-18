# Feature reel: background music, English (`reel-music-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-music-en-2612 (counted as `reel-music-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 16.0 s (the lower edge of the 16 to 30 s range: the scene is the shortest of the combined reel because nothing much happens in it), H.264 + AAC. The accepted combined reel's scene for this feature, the same picture, captions and timing: "Need background music?", "Select from the list, or use your own", the music list with one track unticked (8 s), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `music`).

## Caption (Reels / TikTok)

Need background music? Select from the list, or use your own. Dino has a background music list for your playlists: pick tracks from it, or add your own.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-music-en-2612

#BedtimeStories #KidsBooks #ReadingWithKids #BackgroundMusic

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. What do you play for your little one at bedtime?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", so "free to try" is true.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- **The music-list reorder is not shown**: no test hook moves a track (the drag handle has no automation id and scripted drags only scrolled the list), so the video shows the deselect only. Nothing is drawn in its place.
- **The Debug build's "Unlocked ...s" countdown chip is painted over** (in the header's own colour); it is not in the released app.
- The status-bar clock is the recording's (a different minute from the other videos).
- This video has no app voice, so the music plays at full level. Nobody has listened to the mix.
