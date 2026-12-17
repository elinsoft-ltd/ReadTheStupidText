# Teaser video 3 of 6: The Lion and the Mouse, free (`tt-parents-en-2612-4`)

For TikTok and Instagram Reels (the same 9:16 file; the owner posts, 2026-12-22). Slice 669: docs/plan/slices/669-dino-teaser-videos-reels-tiktok.md

**Bio links (the two live ones, Decision 7):** Instagram https://go.elinsoft.co.uk/dino/ig-parents-en-2612 , TikTok https://go.elinsoft.co.uk/dino/tt-parents-en-2612
**This pack's own link** (for a place where a description link can be tapped; clicks tell platforms apart, not the six videos): https://go.elinsoft.co.uk/dino/tt-parents-en-2612-4 (counted as `tt-parents-en-2612-4`). No QR: a viewer cannot scan their own screen.

## Caption (TikTok / Reels)

Uh-oh, a teeny-tiny Mouse is tiptoeing past a sleeping Lion... Dino tells classic stories to children aged 1 to 9! Read the rest free. Link in bio.

#BedtimeStories #KidsBooks #ReadingWithKids #AesopFables

## The video

`video.mp4`: 1080 x 1920, 30 fps, 25.3 s, 5.2 MB. The Lion and the Mouse (`content/dino/lion-and-mouse/`): the first 3 narrated pieces (story page 1, ending on "Pitter-patter, pitter-patter, pitter-patter, went her little feet."), then page 2's picture unspoken for 2 s, then a 3.5 s end card "The Lion and the Mouse / Dino Reader / Read the rest free in Dino Reader / link in bio". Narration is the book's own `audio/en/`; captions in Andika Bold. Built with `make-video.mjs --teaser ... --target 26 --sale free`.

**Why "free" (read 2026-12-17):** `content/dino/lion-and-mouse/book.json` line 78 `"access": "free"`; free is only what `book.json` says (`accessOf`, `.github/scripts/publish-store-books.mjs` lines 442-449, default paid); four books carry it. Not in `book-plan.md`.

## Checks

- `ffprobe`: 1080 x 1920, 30 fps, 25.37 s (needs 20 to 30 s), 5,240,510 bytes.
- Caption timing (`ffmpeg silencedetect=n=-40dB:d=0.1`, run by the script): 3 of 3 caption starts within 0.3 s of the speech start of its own clip (corrected check, 2026-12-17: one to one in order, pauses and the end silence ignored, run with `--check-only` on the unchanged video); largest offset 0.049 s.
- `media-review` pass: pass (2026-12-17, six checks: pages change, captions in frame and in Andika, text order, end card, no QR, length).
- The link host answered 302 on the `test-check-en-2612` link; no real campaign link was opened.

## Known flaws

No music. The unspoken last picture is the next page, on purpose. Caption limits and TikTok file size are UNVERIFIED in `channels.md`. Timing checked by `silencedetect`, not listened to.
