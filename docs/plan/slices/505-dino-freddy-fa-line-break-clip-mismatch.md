# Slice 505: Dino: Freddy's Farsi pack misses a piece because the app joins a line break to a space (Cause B of Slice 476)

**Product:** Dino

*In progress (wave 2026-12-05), draft PR.* *Planned 2026-12-05. Split out of Slice 476 item 4 by the index pass (Slice 476, Cause A, is built and merged as PR #1545).*

**Touches:** `tools/dino/DinoReader.BookBuilder/SentenceDump.cs`, `src/Dino/DinoReader.Core/StoryTranslation.cs`, the affected book's `content/dino/freddy-and-the-slipper/audio/fa/`, the BookBuilder tests, the probe script and `tools/upload-store-story.ps1` (widened by the coordinator at claim, 2026-12-05).

Why: Slice 476 fixed the position lookup for a read that starts mid-book (Cause A), but a probe over the real fa manifest after that fix still finds 50 start positions of Freddy with a piece without a clip. The Watch line in Slice 476 item 3 (no new fa `text_mismatch` rows after release) cannot go clean for Freddy until this is built.

**Cause B (Freddy; 1 session, 1 time in the 476 query), copied from Slice 476:** the app's `StoryTranslation.TranslatePieceAsync` cuts a translated piece into sentences and joins them back with a space (`SplitSpoken`, `StoryTranslation.cs:92-119`), so the quote "خیلی خوشمزه‌ست!\nمرغ و نخوده!" (`fa.json:16`, manifest index 13, hash `5d4a33a2...` = the text with the line break) is `...! مرغ...` (hash `12182f9d...`) in the app. `SentenceDump.Build` hashes the raw table text, so `check-audio` passes while the live read of Freddy fa misses this piece even from the top. Needs a change in `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (use the same cut as the app) and then `build-audio`/re-line of Freddy's fa manifest (the clip would be re-rendered or re-keyed), or in `StoryTranslation.SplitSpoken` (keep a line break).

**Work:**
- [ ] 1. Cause B (Freddy): make `SentenceDump.cs` cut pieces the way the app does, or keep the line break in `StoryTranslation.SplitSpoken`; re-line Freddy's fa manifest (`content/dino/freddy-and-the-slipper/audio/fa/`), re-upload. Done when a probe over the real fa manifest finds no start position of Freddy with a piece without a clip (50 before).
- [ ] 2. After release, the Slice 476 query (`dino_usage`, `blob1='fallback'`, `blob9='premade_audio:text_mismatch'`, `blob3='fa'`, `docs/analytics/dino-voice-queries.md`) shows no new fa row for Freddy (a Watch line, not a wait inside this slice).

Back link: [Slice 476](476-dino-farsi-pack-text-mismatch.md), item 4 and its Diagnosis.
