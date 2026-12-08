# Short video: parents, English (`tt-parents-en-2612`)

For TikTok, Instagram Reels and YouTube Shorts (the same 9:16 file). Link for the bio / first description line (not clickable in a TikTok caption): https://go.elinsoft.co.uk/dino/tt-parents-en-2612 (counted as `tt-parents-en-2612`; `qr.png`/`qr.svg` are the end card's code).

`video.mp4`: 1080 x 1920, 25 fps, 42.3 s (about 38.8 s story + 3.5 s end card). The first three pages of The Three Little Pigs (`content/dino/three-little-pigs/pictures/1-3.jpg`, slow zoom) with the book's own English narration (`audio/en/`, clips in story order), burned-in captions (Arial Bold), end card "Dino tells classic stories to children aged 1 to 9" + QR + "4 books free - link in bio". Built with ffmpeg 9.0.2 (steps in `SKILL.md`, Short video).

## Caption (TikTok / Reels)

Dino tells classic stories to children aged 1 to 9! 🦕📖 Every character has its own voice. 4 books free. Link in bio.

#BedtimeStories #KidsBooks #ReadingWithKids

## YouTube Shorts

Title: Dino tells The Three Little Pigs. First description line: the link above. Setting: the Short is a read-aloud of a children's book, so "made for kids" (see `channels.md`; this turns off personalised ads, comments and the notification bell); the owner sets it.

## Checks

- Frames at 1 s, 6 s, 12 s, 22 s, 29 s and 39 s: pages change at the sentence boundaries, captions inside the frame, end card with QR. A `media-review` pass failed the first build (all pages the same, end card missing, captions cut); the file here is the rebuild. The rebuild passed a second `media-review` pass (pages, captions in frame, end card); caption-to-speech timing was built from the clip lengths, not listened to.
- The QR was not scanned (counting rule: never scan a real link); its content is the link above as written by `campaign-link.mjs qr`.

## Known flaws

Caption font is plain Arial, not the app's font. No music. Channel limits for TikTok upload length and caption are UNVERIFIED in `channels.md`.
