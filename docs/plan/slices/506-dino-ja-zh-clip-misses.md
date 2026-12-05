# Slice 506: Dino: Japanese and Chinese pre-made clips miss in almost every book

**Product:** Dino

*Planned 2026-12-05 by the index pass, from the follow-up of [Slice 505](505-dino-freddy-fa-line-break-clip-mismatch.md) (its fix pass found it; Slice 505 is merged as PR #1552). *In progress (wave 2026-12-05), draft PR.*

**Touches:** `src/Dino/DinoReader.Core/StoryTranslation.cs`, `tests/Dino/DinoReader.Tests/StoryTranslationTests.cs`, `tests/Dino/DinoReader.Tests/PremadeAudioTests.cs` (the files PR #1552 changed; the mid-book probe `EveryMidBookStart_OfAFarsiRead_FindsItsClipsByPlace` lives there, Farsi-only, and is generalised to ja and zh), and, if the fix changes any pack's text hashes, the affected books' `content/dino/*/audio/ja/` and `audio/zh/` and `tools/dino/upload-store-story.ps1`.

**Why:** a read plays a pre-made clip only when the spoken text's hash matches a clip in the pack's table; a piece with no clip falls back to on-device speech with a different voice. Slice 505's probe over 270 real manifests shows ja and zh still miss in almost every book, the same before and after Slice 505: Freddy ja 239 to 217 and zh 149 to 135 start positions without a clip (after / before counts as the 505 fix pass reported them).

**Likely cause (unconfirmed, from code):** `StoryTranslation.SplitSpoken` joins full-width sentences with a space where the pack's table text has none (Japanese and Chinese are written without spaces between sentences).

**Work:**
- [ ] 1. Confirm the cause: run the 505 mid-book probe over all manifests and print, for a few ja and zh misses, the text the app hashes next to the table text.
- [ ] 2. Fix the join for full-width scripts in `StoryTranslation.cs` (no space between sentences that end in a full-width stop), with tests for ja and zh.
- [ ] 3. Rerun the probe: target 0 start positions without a clip per language, and no regression in any other language (compare per-language counts with Slice 505's evidence).
- [ ] 4. If a pack's hashes change, rebuild and upload that pack; otherwise nothing to ship but the app.

**Not yet verified:** (also in `docs/plan/unverified.md` once built)
- [phone] a ja and a zh read plays from the pack (`read_voice` `premade`, no `text_mismatch` row).

Back link: [Slice 505](505-dino-freddy-fa-line-break-clip-mismatch.md), *Follow-up*.
