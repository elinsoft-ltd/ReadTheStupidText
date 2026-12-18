# Feature reel: playlists, English (`reel-playlist-en-2612`)

Music: Fun Funk Upbeat from Pixabay; the terms caveat (promoting a product may need a licence or consent) is in `tools/dino/promo/reels/assets/bgm/LICENCE.md`.

For Instagram Reels, TikTok and YouTube Shorts (one 9:16 file). Link for the caption: https://go.elinsoft.co.uk/dino/reel-playlist-en-2612 (counted as `reel-playlist-en-2612`; `qr.png` / `qr.svg` hold the end card's code, which carries the scan marker `?q=1`).

`video.mp4`: 1080 x 1920, 30 fps, 17.2 s, H.264 + AAC. The accepted combined reel's scene for this feature, the same picture, caption and timing: "Play lists for bed time and long journeys", the playlist page with 3 books and a fourth added (9.2 s), then the end card (8 s: Dino icon, stores, "Link in the description", this pack's QR). The app screen fills the whole frame. Made with HyperFrames (`tools/dino/promo/reels/`, skill `dino-reel`; recipe `videos.json`, id `playlist`).

## Caption (Reels / TikTok)

Play lists for bed time and long journeys. Line up the stories your little one loves and let Dino read them one after another, with a voice for every character.

Get Dino Reader: https://go.elinsoft.co.uk/dino/reel-playlist-en-2612

#BedtimeStories #RoadTripWithKids #KidsBooks #ReadingWithKids

TikTok: add `#ParentsOfTikTok` to the hashtags.

## First comment

Free to try on iPhone, Android and Windows. Which four stories would be on your bedtime list?

(Checked against `docs/store-listings/dino/play.md` line 23 and `appstore-subscription.md` line 15: "Four illustrated stories are free", so "free to try" is true.)

## Profile (set once per account)

The same profile block as the combined reel's pack (`../reel-parents-en-2612/post.md`, "Profile"): name Dino Reader, the bio texts there, the picture `src/Dino/Branding/dino-icon-full.png`, and the profile link field holds the combined reel's link. A link written in a caption usually cannot be tapped, so the profile carries a link too.

## Known gaps (read before posting)

- **The playlist is not saved**: the scene ends on "4 of 4 will play" with the Save button not tapped.
- **The Debug build's "Unlocked ...s" countdown chip is painted over** (in the header's own colour); it is not in the released app.
- The status-bar clock is the recording's (a different minute from the other videos).
- This video has no app voice, so the music plays at full level. Nobody has listened to the mix.
