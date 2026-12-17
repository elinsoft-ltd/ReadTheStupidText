# Teaser video 1 of 6: The Three Little Pigs, free (`tt-parents-en-2612-2`)

For TikTok and Instagram Reels (the same 9:16 file; the owner posts, 2026-12-18). Slice 669: docs/plan/slices/669-dino-teaser-videos-reels-tiktok.md

**Bio links (the two live ones, Decision 7):** Instagram https://go.elinsoft.co.uk/dino/ig-parents-en-2612 , TikTok https://go.elinsoft.co.uk/dino/tt-parents-en-2612
**This pack's own link** (for a place where a description link can be tapped, e.g. YouTube Shorts or Facebook; clicks tell platforms apart, not the six videos): https://go.elinsoft.co.uk/dino/tt-parents-en-2612-2 (counted as `tt-parents-en-2612-2`). No QR: a viewer cannot scan their own screen.

## Caption (TikTok / Reels)

Pip is in a big hurry to build his house... Dino tells classic stories to children aged 1 to 9! Read the rest free. Link in bio.

#BedtimeStories #KidsBooks #ReadingWithKids #ThreeLittlePigs

## The video

`video.mp4`: 1080 x 1920, 30 fps, 29.4 s, 8.9 MB. The Three Little Pigs (`content/dino/three-little-pigs/`): the first 5 narrated pieces (story pages 1 and 2, ending on "He built his house out of straw."), then page 3's picture unspoken for 2 s, then a 3.5 s end card "The Three Little Pigs / Dino Reader / Read the rest free in Dino Reader / link in bio". Narration is the book's own `audio/en/`; captions in Andika Bold. Built with `make-video.mjs --teaser ... --target 30 --sale free` (ffmpeg 9.0.2).

**Why "free" (read 2026-12-17):** `content/dino/three-little-pigs/book.json` line 123 `"access": "free"`; free is only what `book.json` says (`accessOf`, `.github/scripts/publish-store-books.mjs` lines 442-449, default paid). Four books carry it: three-little-pigs, gingerbread-man, lion-and-mouse, x-marks-the-treasure, so "4 books free" is the count. Not in `book-plan.md`.

## Checks

- `ffprobe`: 1080 x 1920, 30 fps, 29.40 s (needs 20 to 30 s), 8,877,325 bytes.
- Caption timing (`ffmpeg silencedetect=n=-40dB:d=0.1` on the finished sound track, run by the script): 5 of 5 caption starts within 0.3 s of the speech start of its own clip (corrected check, 2026-12-17: one to one in order, pauses and the end silence ignored, run with `--check-only` on the unchanged video); largest offset 0.049 s.
- `media-review` pass: pass (2026-12-17, six checks: pages change, captions in frame and in Andika, text order, end card, no QR, length).
- The link host answered 302 on the `test-check-en-2612` link; no real campaign link was opened.

## Known flaws

No music (pick the platform's own when posting). The unspoken last picture shows a moment the narration has not reached yet, on purpose. Caption limit, hashtag cap and file size for TikTok, and the caption limit for Instagram, are UNVERIFIED in `channels.md` (the caption here is under 150 characters). Caption timing was checked by `silencedetect`, not listened to.
