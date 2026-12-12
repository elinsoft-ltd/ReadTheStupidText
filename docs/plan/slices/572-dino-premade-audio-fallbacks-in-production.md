# Slice 572 — Dino: store books fall back from pre-made audio in production
**Product:** Dino

*Planned 2026-12-09 from production. The owner (2026-12-09): "if the code ran in production, it is already tested. if it crashed, we have tested it and we have a bug to fix that should be planned". Slice 246's iPhone check is therefore closed as tested in production, and what production showed is this bug.*

*Plan-cleanup check 2026-12-09: verdict keep open. Items 1-4 are real, unbuilt own work (`git log origin/main` on `AudioPackStore.cs` and `ClipMisses.cs` shows nothing since Slice 474; no pack-hash compare script under `tools/dino/`). Item 5 waits on a release reaching users, so it left the slice as a Watch line in Outstanding work (read the same `premade_audio:*` fallbacks with `analytics-query` for the new version, write the numbers here).*

*Plan-cleanup check 2026-12-10: verdict keep open. `git log origin/main --since=2026-12-08` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty and no pack-hash compare script exists under `tools/dino/`, so items 1-4 are still unbuilt own work. The item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-11: verdict keep open. `git log origin/main --since=2026-12-10` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `tools/dino/premade-audio/` holds only generators (no pack-hash compare script, no `text_mismatch` match under `tools/`), so items 1-4 are still unbuilt own work. No outside waits inside the slice; the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12: verdict keep open. `git log origin/main --since=2026-12-11` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` shows only 435427464 (Slice 485 spoken title/ending clips: a `FindClip` refactor, not a fix for these fallbacks); `tools/dino/` still has no pack-hash compare script and `git grep text_mismatch origin/main -- tools` is empty, and `ClipMisses.cs` has no piece position in the fallback row. Items 1-4 are still unbuilt own work. Newest tag is `dino-v1.139.1`; no release carries a 572 fix, so the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12 (21:24 run): verdict keep open. `git log origin/main --since=2026-12-12` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `git grep "Slice 572" origin/main -- src tools tests` is empty; no pack-hash compare script under `tools/dino/` (only `BookBuilder` pack builders). Items 1-4 still unbuilt own work. Newest tag `dino-v1.139.3` carries no 572 fix; the item 5 Watch line stays in Outstanding work.*

**Touches:** `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.Core/ClipMisses.cs`, `tools/dino/**` (pack build), the affected books' audio packs, `tests/Dino/DinoReader.Tests/*AudioPack*Tests.cs`

**Why:** `dino_usage` fallbacks `premade_audio:*`, production, last 30 days (read with `analytics-query` 2026-12-09; weighted rows, a session can write several, sessions in brackets). Books are hashed ids:
- iOS 1.136.5: `text_mismatch` 28 (15 sessions): ar `bee62232...` 21 (10), ar `a02c0731...` 4 (3), fa `bee62232...` 3 (3). `no_pack` 11: en `1ca50c69...` 4 (2), ar `96640001...` 4 (1), en `61bb25b8...` 3 (1). `pack_failed` 2: es `96640001...` 2 (1).
- iOS 1.136.0: `no_pack` 4: en `bee62232...` 4 (1).
- Android: 1.136.0 `text_mismatch` 30 (12), `no_pack` 19 (5), `pack_failed` 8 (2); 1.137.2 `text_mismatch` 5 (2). So it is not iOS only.

`text_mismatch` means a piece's text hash does not match the pack's entry (`AudioPackStore.cs:220-225`, `ClipMisses.cs:91-93`): the book's text, most of all Arabic `bee62232...`, is likely out of line with the pack built for it (likely, not shown). The rows carry no page or hash, so the mismatching pieces are not known yet.

## Work items
1. [ ] Map the hashed ids to titles. For each book and language above, compare the shipped text's piece hashes with the live pack's entries (a script under `tools/dino/`, read-only on R2) and list the pieces that differ and why (text edited after the pack, a translation the pack lacks, a normalisation difference between platforms).
2. [ ] Fix the cause: rebuild the out-of-line packs through the normal pack pipeline, or fix the hashing if it differs from the builder's, with a test on a piece that failed.
3. [ ] `no_pack` and `pack_failed`: find why these books had no pack or the pack failed (the rolling-log lines `[AudioPack] pack ...` in R2 crash or problem reports, the pack list served by the Worker), and fix it.
4. [ ] The fallback row says which piece missed (position and language, no text), so the next mismatch names itself.
5. [moved out 2026-12-09 to a Watch line in Outstanding work; not this slice's work] After release, read the same fallbacks for the new version with `analytics-query` and write the numbers here next to 1.136.5's.

## Built in the cloud run (2026-12-12)
- Item 1, script: `tools/dino/premade-audio/compare_pack_hashes.py` (+ `test_compare_pack_hashes.py`, fixtures only) compares a `dump-sentences` JSON with a pack `manifest.json`, hashing as `PremadeAudio.HashOf` and `clip_manifest.text_hash` do, and lists the differing positions with a likely cause (no text printed). Never calls R2 or the Worker.
- Item 2: `PremadeAudio.HashOf` (SHA-256 of the NFC text) and the builder's `text_hash` are the same; no hashing difference found, so no hashing fix was made.
- Item 4, partly: `ClipMisses.Where()` names the missed pack positions per kind, and `StoryVoicing.ReportVoiceUsed` writes them (no text) into the rolling log line. The analytics fallback row (`area:reason`, language) still carries no position: that needs `FallbackUsage.cs`, `UsageCounter.cs`, `ReadingCounts.cs` and the Worker's closed detail list, none on this slice's **Touches:** line.

## Not yet verified
- Item 1: running the compare script against the live packs (needs the manifests from R2 and the hashed-id-to-title map).
- Item 2: any pack rebuild.
- Item 3 and item 5.
- Item 4: the position in the fallback row itself (see above); the log line is untested on a device.
