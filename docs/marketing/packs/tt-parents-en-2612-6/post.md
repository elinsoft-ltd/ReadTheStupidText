# Teaser video 5 of 6: Goldilocks and the Three Bears, sold (`tt-parents-en-2612-6`)

For TikTok and Instagram Reels (the same 9:16 file; the owner posts, 2026-12-26). Slice 669: docs/plan/slices/669-dino-teaser-videos-reels-tiktok.md

**Bio links (the two live ones, Decision 7):** Instagram https://go.elinsoft.co.uk/dino/ig-parents-en-2612 , TikTok https://go.elinsoft.co.uk/dino/tt-parents-en-2612
**This pack's own link** (for a place where a description link can be tapped; clicks tell platforms apart, not the six videos): https://go.elinsoft.co.uk/dino/tt-parents-en-2612-6 (counted as `tt-parents-en-2612-6`). No QR: a viewer cannot scan their own screen.

## Caption (TikTok / Reels)

Three bears go for a walk while their porridge cools... Dino tells classic stories to children aged 1 to 9! 4 books free. Link in bio.

#BedtimeStories #KidsBooks #ReadingWithKids #Goldilocks

## The video

`video.mp4`: 1080 x 1920, 30 fps, 28.0 s, 7.4 MB. Goldilocks and the Three Bears (`content/dino/goldilocks/`): the first 3 narrated pieces (story page 1, ending on "...so off they went for a walk while it cooled down."), then page 2's picture unspoken for 2 s, then a 3.5 s end card "Goldilocks and the Three Bears / Dino Reader / Hear the rest in Dino Reader / 4 books free / link in bio". The end line never says the book is free (Decision 5). Narration is the book's own `audio/en/`; captions in Andika Bold. Built with `make-video.mjs --teaser ... --target 29 --sale sold`.

**Why "sold" (read 2026-12-17):** `content/dino/goldilocks/book.json` has `kind: Store` and no `access` key, and `accessOf` (`.github/scripts/publish-store-books.mjs` lines 442-449) makes that paid; `tools/dino/full-shelf-books.json` lists it as a store book the live store sells as paid. It has no row in `book-plan.md`, so it is shipped. "4 books free": the four `access: "free"` books (three-little-pigs, gingerbread-man, lion-and-mouse, x-marks-the-treasure).

## Checks

- `ffprobe`: 1080 x 1920, 30 fps, 28.00 s (needs 20 to 30 s), 7,402,853 bytes.
- Caption timing (`ffmpeg silencedetect=n=-40dB:d=0.1`, run by the script): 3 of 3 caption starts within 0.3 s of the speech start of its own clip (corrected check, 2026-12-17: one to one in order, pauses and the end silence ignored, run with `--check-only` on the unchanged video); largest offset 0.049 s.
- `media-review` pass: pass (2026-12-17, six checks: pages change, captions in frame and in Andika, text order, end card, no QR, length).
- The link host answered 302 on the `test-check-en-2612` link; no real campaign link was opened.

## Known flaws

No music. Whether the live store lists this book as paid today was read from the repo (book.json, `accessOf`, the full-shelf list), not from the live Worker. The unspoken last picture is the next page, on purpose. Caption limits and TikTok file size are UNVERIFIED in `channels.md`. Timing checked by `silencedetect`, not listened to.
