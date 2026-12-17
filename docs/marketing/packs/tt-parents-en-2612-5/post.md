# Teaser video 4 of 6: X Marks the Treasure!, free (`tt-parents-en-2612-5`)

For TikTok and Instagram Reels (the same 9:16 file; the owner posts, 2026-12-24). Slice 669: docs/plan/slices/669-dino-teaser-videos-reels-tiktok.md

**Bio links (the two live ones, Decision 7):** Instagram https://go.elinsoft.co.uk/dino/ig-parents-en-2612 , TikTok https://go.elinsoft.co.uk/dino/tt-parents-en-2612
**This pack's own link** (for a place where a description link can be tapped; clicks tell platforms apart, not the six videos): https://go.elinsoft.co.uk/dino/tt-parents-en-2612-5 (counted as `tt-parents-en-2612-5`). No QR: a viewer cannot scan their own screen.

## Caption (TikTok / Reels)

Seagull spots Captain Kathryn running with a mysterious paper! Dino tells stories to children aged 1 to 9. Read the rest free. Link in bio.

#KidsBooks #ReadingWithKids #PirateStories #BedtimeStories

## The video

`video.mp4`: 1080 x 1920, 30 fps, 27.5 s, 5.6 MB. X Marks the Treasure! (`content/dino/x-marks-the-treasure/`, an original Dino book, not a classic tale; the caption does not call it one): the first 4 narrated pieces (story page 1, ending on "It was Captain Kathryn!"), then page 2's picture unspoken for 2 s, then a 3.5 s end card "X Marks the Treasure! / Dino Reader / Read the rest free in Dino Reader / link in bio". Narration is the book's own `audio/en/`; captions in Andika Bold. Built with `make-video.mjs --teaser ... --target 29 --sale free`.

**Why "free" (read 2026-12-17):** `content/dino/x-marks-the-treasure/book.json` line 138 `"access": "free"`; free is only what `book.json` says (`accessOf`, `.github/scripts/publish-store-books.mjs` lines 442-449, default paid); four books carry it. `tools/dino/full-shelf-books.json` lists it among the store books. Not in `book-plan.md`.

## Checks

- `ffprobe`: 1080 x 1920, 30 fps, 27.57 s (needs 20 to 30 s), 5,634,845 bytes.
- Caption timing (`ffmpeg silencedetect=n=-40dB:d=0.1`, run by the script): 4 of 4 caption starts within 0.3 s of the speech start of its own clip (corrected check, 2026-12-17: one to one in order, pauses and the end silence ignored, run with `--check-only` on the unchanged video); largest offset 0.049 s.
- `media-review` pass: pass (2026-12-17, six checks: pages change, captions in frame and in Andika, text order, end card, no QR, length).
- The link host answered 302 on the `test-check-en-2612` link; no real campaign link was opened.

## Known flaws

No music. The caption says "stories", not "classic stories", because this is Dino's own book. The unspoken last picture is the next page, on purpose. Caption limits and TikTok file size are UNVERIFIED in `channels.md`. Timing checked by `silencedetect`, not listened to.
