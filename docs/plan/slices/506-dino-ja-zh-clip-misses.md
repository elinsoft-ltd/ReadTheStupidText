# Slice 506: Dino: Japanese and Chinese pre-made clips miss in almost every book

**Product:** Dino

*Plan-cleanup check 2026-12-05: own work done, merged PR #1554. The `CutLong` gap follow-up moved to a proposed new follow-up slice (item 1). Verdict: close.*

*Planned 2026-12-05 by the index pass, from the follow-up of [Slice 505](505-dino-freddy-fa-line-break-clip-mismatch.md) (its fix pass found it; Slice 505 is merged as PR #1552).* *Built 2026-12-05; merged as PR #1554 (c846eec8b); not yet released (batch release open) and not yet verified on a phone.*

**Touches:** `src/Dino/DinoReader.Core/StoryTranslation.cs`, `tests/Dino/DinoReader.Tests/StoryTranslationTests.cs`, `tests/Dino/DinoReader.Tests/PremadeAudioTests.cs` (the files PR #1552 changed; the mid-book probe `EveryMidBookStart_OfAFarsiRead_FindsItsClipsByPlace` lives there, Farsi-only, and is generalised to ja and zh), and, if the fix changes any pack's text hashes, the affected books' `content/dino/*/audio/ja/` and `audio/zh/` and `tools/dino/upload-store-story.ps1`.

**Why:** a read plays a pre-made clip only when the spoken text's hash matches a clip in the pack's table; a piece with no clip falls back to on-device speech with a different voice. Slice 505's probe over 270 real manifests shows ja and zh still miss in almost every book, the same before and after Slice 505: Freddy ja 239 to 217 and zh 149 to 135 start positions without a clip (after / before counts as the 505 fix pass reported them).

**Cause (confirmed by work item 1):** the app hashed `やったー！ これで` and the pack table holds `やったー！これで`. Originally written as likely cause, from code: `StoryTranslation.SplitSpoken` joins full-width sentences with a space where the pack's table text has none (Japanese and Chinese are written without spaces between sentences).

**Work:**
- [x] 1. Confirm the cause: run the 505 mid-book probe over all manifests and print, for a few ja and zh misses, the text the app hashes next to the table text.
- [x] 2. Fix the join for full-width scripts in `StoryTranslation.cs` (no space between sentences that end in a full-width stop), with tests for ja and zh.
- [x] 3. Rerun the probe: target 0 start positions without a clip per language, and no regression in any other language (compare per-language counts with Slice 505's evidence).
- [x] 4. If a pack's hashes change, rebuild and upload that pack; otherwise nothing to ship but the app. Not needed: no pack hash changes, only the app ships.

*Changed while building:*
- `StoryTranslation.SplitSpoken` keeps an empty gap empty (a full-width stop 。！？ followed by no space), so ja and zh pieces hash like the pack table. The 200-character overflow check counts the real gap length (empty, one space, or a line break), not a fixed 1.
- New probe `EveryMidBookStart_OfAJapaneseOrChineseRead_FindsItsClipsByPlace` in `PremadeAudioTests.cs` (the Farsi one generalised): prints the app text next to the table text for the first 3 misses. It excludes `good-enough`, which `StoreBuilder` cannot build.
- Tests added: 4 ja/zh/line-break cases, a 200-character boundary case, a blank-line gap case and `Hello！World`.

*Result:* before, all 31 ja/zh book cases missed (88,000+ start positions without a clip, e.g. goldilocks zh 144, x-marks-the-treasure ja 7263); after, 0 in every book. The Farsi probe cases were skipped here (the audio/fa manifests are LFS pointers), so Farsi was not rerun.

**Not yet verified:**
- [phone] a ja and a zh read plays from the pack (`read_voice` `premade`, no `text_mismatch` row).
- [phone] the Farsi probe cases were not rerun here (needs `git lfs pull` of the `audio/fa` manifests).
- Live check 2026-12-07 (after wave 4): not run, no scripted phone flow reads this text and asserts `read_voice` `premade`. Needed: a Dino phone flow that opens a ja and a zh book, starts the read and greps the usage line; it goes through its own reviewed slice (this docs run ships no code).

**Follow-up:** `CutLong` hard-cut fragments keep a " " gap in ja/zh (high #3; shipped books show 0 misses).

Back link: [Slice 505](505-dino-freddy-fa-line-break-clip-mismatch.md), *Follow-up*.

#### From review

- review read: reviews/s506-high.md findings 5/5 "CutLong hard-cuts a 200+ character sentence with no spaces"
- review read: reviews/s506-medium.md findings 3/3 "CjkBooks() can return zero rows"
- Applied (high file): 1 (overflow check counted a fixed 1 for the gap), 2 (boundary, blank-line and `Hello！World` tests), 5 (unbalanced italics in the status line).
- Skipped #3 (`reviews/s506-high.md`): "CutLong hard-cuts a 200+ character sentence with no spaces (usual for ja and zh) and gives every later fragment the gap " ". " - pre-existing; the probe shows 0 misses in all store books. Follow-up: carry an empty gap for the remainder of a hard cut at MaxSpokenChars.
- Skipped #4 (`reviews/s506-high.md`): "`RepoRoot()` walks up with `Path.GetDirectoryName(dir)!`, which returns null at the drive root; if `content/dino` is not found the next turn throws NullReferenceException." - only fails when the repo layout is missing, which CI never has.
- Skipped #1 (`reviews/s506-medium.md`): "CjkBooks() can return zero rows; an xunit v3 theory with no data fails." - nit: only when no ja/zh manifest is pulled in a checkout; accepted as the follow-up line above.
- Skipped #2 (`reviews/s506-medium.md`): "RepoRoot() loops with `Path.GetDirectoryName(dir)!`, which is null at the drive root" - same as high #4 above: only fails when the repo layout is missing, which CI never has.
- Skipped #3 (`reviews/s506-medium.md`): "CutLong gives every fragment after a hard cut (no space found, cut at MaxSpokenChars) the gap" - same as high #3 above; the Follow-up line carries it.
