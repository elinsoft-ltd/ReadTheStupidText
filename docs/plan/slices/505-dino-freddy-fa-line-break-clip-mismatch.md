# Slice 505: Dino: Freddy's Farsi pack misses a piece because the app joins a line break to a space (Cause B of Slice 476)

**Product:** Dino

*Built 2026-12-05 and merged (PR #1552, 7de228b81, 2026-12-05, not yet released: a batch release is open), not yet verified on a phone or after release (see Not yet verified).* *Planned 2026-12-05. Split out of Slice 476 item 4 by the index pass (Slice 476, Cause A, is built and merged as PR #1545).*

**Touches:** `tools/dino/DinoReader.BookBuilder/SentenceDump.cs`, `src/Dino/DinoReader.Core/StoryTranslation.cs`, the affected book's `content/dino/freddy-and-the-slipper/audio/fa/`, the BookBuilder tests, the probe script and `tools/upload-store-story.ps1` (widened by the coordinator at claim, 2026-12-05), and `tests/Dino/DinoReader.Tests/StoryTranslationTests.cs` and `tests/Dino/DinoReader.Tests/PremadeAudioTests.cs` (widened at build). Of the claim's list only `StoryTranslation.cs` and those two test files changed.

Why: Slice 476 fixed the position lookup for a read that starts mid-book (Cause A), but a probe over the real fa manifest after that fix still finds 50 start positions of Freddy with a piece without a clip. The Watch line in Slice 476 item 3 (no new fa `text_mismatch` rows after release) cannot go clean for Freddy until this is built.

**Cause B (Freddy; 1 session, 1 time in the 476 query), copied from Slice 476:** the app's `StoryTranslation.TranslatePieceAsync` cuts a translated piece into sentences and joins them back with a space (`SplitSpoken`, `StoryTranslation.cs:92-119`), so the quote "خیلی خوشمزه‌ست!\nمرغ و نخوده!" (`fa.json:16`, manifest index 13, hash `5d4a33a2...` = the text with the line break) is `...! مرغ...` (hash `12182f9d...`) in the app. `SentenceDump.Build` hashes the raw table text, so `check-audio` passes while the live read of Freddy fa misses this piece even from the top. Needs a change in `tools/dino/DinoReader.BookBuilder/SentenceDump.cs` (use the same cut as the app) and then `build-audio`/re-line of Freddy's fa manifest (the clip would be re-rendered or re-keyed), or in `StoryTranslation.SplitSpoken` (keep a line break).

**Work:**
- [x] 1. Cause B (Freddy), built by the second route (keep the line break in `StoryTranslation.SplitSpoken`; no re-line, no re-upload): make `SentenceDump.cs` cut pieces the way the app does, or keep the line break in `StoryTranslation.SplitSpoken`; re-line Freddy's fa manifest (`content/dino/freddy-and-the-slipper/audio/fa/`), re-upload. Done when a probe over the real fa manifest finds no start position of Freddy with a piece without a clip (50 before).
- [x] 2. (passed 2026-12-13, see Not yet verified) After release, the Slice 476 query (`dino_usage`, `blob1='fallback'`, `blob9='premade_audio:text_mismatch'`, `blob3='fa'`, `docs/analytics/dino-voice-queries.md`) shows no new fa row for Freddy (a Watch line, not a wait inside this slice).

*Changed while building:*
- Design option 2: `StoryTranslation.SplitSpoken`, `Sentences` and `CutLong` carry the raw gap between two sentences and keep it when it holds a line break (a blank line, CRLF or a space before the break included); any other gap stays one space. `SentenceDump.cs` is unchanged, it already hashes the raw table text. Freddy's manifest hashes already match, so no re-line and no re-upload.
- Tests: new cases in `StoryTranslationTests.cs` (break kept, run boundary, `CutLong`, several breaks, CRLF) and a Freddy case in the `EveryMidBookStart` probe theory in `PremadeAudioTests.cs`.
- Known runtime change: a machine-translation engine that returns "\n" between sentences now keeps it in the spoken and displayed text (before, every gap became a space).

*Evidence:* a probe over 270 real manifests (every book and language with a manifest and a table, LFS pulled): no language regressed. Freddy had 14 start positions without a clip in each of ar, da, de, es, fa, fi, fr, nb, nl, pt, ru, sv, now 0. de, da and es in the other books: 0 before and after. (The review's Outcome block says 269 manifests; the brief says 270.)

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s505-high.md findings 6/6 "SplitSpoken now keeps a '\n' between sentences for every language and every translation source"
- review read: D:/ReadTheStupidText-worktrees/reviews/s505-medium.md findings 3/3 "now keeps the break for every language, not only fa"
- Applied high #1, #5, #2, #4 (the Outcome block of `reviews/s505-high.md` says fixed for each).
- Skipped #3 (`reviews/s505-high.md`): "it calls Assert.SkipWhen on a Git LFS pointer manifest" - the existing probe cases skip the same way, and the Freddy case ran green against the pulled manifest.
- Skipped #6 (`reviews/s505-high.md`): "The slice file is edited only to set" - this record (status, Touches, ticks, evidence) is the fix.
- Medium #1 answered, not changed (`reviews/s505-medium.md`): "pre-made clip hashes built from old output for other languages could miss" - the 270-manifest probe above shows no language regressed.
- Skipped #2 (`reviews/s505-medium.md`): "Length check assumes a 1-char separator" - a nit, a kept gap pushes a run over 200 characters by at most 3 and no real table does it; on the follow-up list.
- Skipped #3 (`reviews/s505-medium.md`): "CutLong ignores '\n' as a cut point" - a nit, it was already so before this slice and no real table has a long newline-only text; on the follow-up list.

#### Follow-up (planned as [Slice 506](506-dino-ja-zh-clip-misses.md))
- ja and zh clip misses remain in almost every book (Freddy ja 239 to 217, zh 149 to 135 start positions without a clip, the same before and after this slice). The cause looks like the splitter joining full-width sentences with a space where the table has none.

#### For CLAUDE.md (lifted 2026-12-05)
- `StoryTranslation.SplitSpoken` keeps a line break the translation wrote between two sentences (the pre-made clip's text hash is of the table text with it); any other gap is one space. Never join sentences with a fixed space in `src/Dino/DinoReader.Core/StoryTranslation.cs` without running the mid-book probe over the real manifests. (Slice 505: docs/plan/slices/505-dino-freddy-fa-line-break-clip-mismatch.md)

#### Not yet verified
- [phone] a Freddy fa read of the "مرغ و نخوده" line plays from the pack with read_voice premade.
- [x] ~~Watch item 2: after release, no new fa `text_mismatch` row for Freddy.~~ (live check 2026-12-13, passed: `dino_usage` has 0 rows of `premade_audio:text_mismatch`, `blob3='fa'`, book af402c99… (Freddy) from versions >= 1.137.3 (first tag with PR #1552) over the last 14 days.)
- Live check 2026-12-07 (after wave 4): not run, no scripted phone flow reads this text and asserts `read_voice` `premade`. Needed: a Dino phone flow that opens Freddy in Farsi at the "مرغ و نخوده" line, starts the read and greps the usage line; it goes through its own reviewed slice (this docs run ships no code).

Back link: [Slice 476](476-dino-farsi-pack-text-mismatch.md), item 4 and its Diagnosis.
