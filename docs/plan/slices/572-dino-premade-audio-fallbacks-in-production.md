# Slice 572 — Dino: store books fall back from pre-made audio in production
**Product:** Dino

*Planned 2026-12-09 from production. The owner (2026-12-09): "if the code ran in production, it is already tested. if it crashed, we have tested it and we have a bug to fix that should be planned". Slice 246's iPhone check is therefore closed as tested in production, and what production showed is this bug.*

*Plan-cleanup check 2026-12-09: verdict keep open. Items 1-4 are real, unbuilt own work (`git log origin/main` on `AudioPackStore.cs` and `ClipMisses.cs` shows nothing since Slice 474; no pack-hash compare script under `tools/dino/`). Item 5 waits on a release reaching users, so it left the slice as a Watch line in Outstanding work (read the same `premade_audio:*` fallbacks with `analytics-query` for the new version, write the numbers here).*

*Plan-cleanup check 2026-12-10: verdict keep open. `git log origin/main --since=2026-12-08` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty and no pack-hash compare script exists under `tools/dino/`, so items 1-4 are still unbuilt own work. The item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-11: verdict keep open. `git log origin/main --since=2026-12-10` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `tools/dino/premade-audio/` holds only generators (no pack-hash compare script, no `text_mismatch` match under `tools/`), so items 1-4 are still unbuilt own work. No outside waits inside the slice; the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12: verdict keep open. `git log origin/main --since=2026-12-11` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` shows only 435427464 (Slice 485 spoken title/ending clips: a `FindClip` refactor, not a fix for these fallbacks); `tools/dino/` still has no pack-hash compare script and `git grep text_mismatch origin/main -- tools` is empty, and `ClipMisses.cs` has no piece position in the fallback row. Items 1-4 are still unbuilt own work. Newest tag is `dino-v1.139.1`; no release carries a 572 fix, so the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12 (21:24 run): verdict keep open. `git log origin/main --since=2026-12-12` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `git grep "Slice 572" origin/main -- src tools tests` is empty; no pack-hash compare script under `tools/dino/` (only `BookBuilder` pack builders). Items 1-4 still unbuilt own work. Newest tag `dino-v1.139.3` carries no 572 fix; the item 5 Watch line stays in Outstanding work.*

*Built in part 2026-12-12 on branch feat/s572 (not merged): the log line and the offline compare script are built; items 1 (live run), 3 and 5 and item 4's analytics row are not. Items stay unticked.*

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

*Changed while building:*
- Item 1 script: the first manifest entry for an index wins, as in the app (`clips.TryAdd` in `PremadeAudio.ClipsOf`); a repeated index is reported as its own kind. The cause "unicode normalisation" compares the raw strings and then their NFC forms (the first review found the NFD branch unreachable, the second found the test hiding it). The script hashes the builder's dump text, so a difference that exists only in the text a device builds still needs a hash taken on the device.
- Item 2: needed no change; the app (`PremadeAudio.HashOf`) and the builder (`text_hash`) both hash SHA-256 of the NFC text.
- Item 4, next try: the analytics row needs `FallbackUsage.cs`, `UsageCounter.cs`, `ReadingCounts.cs` and the Worker's detail list, which are outside **Touches:**. Add them to **Touches:** for the next try, or plan the row as a follow-up slice (none written yet).

## Review
Findings files (outside the repo): `D:/ReadTheStupidText-worktrees/reviews/s572-review-high.md` (high), `D:/ReadTheStupidText-worktrees/reviews/s572-review-medium.md` (medium); suite result `D:/ReadTheStupidText-worktrees/reviews/s572-suite.md` (all green: DinoReader.Tests 6539 passed, 0 failed; Shared.Tests 1885; python 158).

#### From review
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-review-high.md findings 7/7 "The script judges a pack differently from the app when a manifest has two entries with the same index."
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-review-medium.md findings 5/5 "Malformed input crashes with a traceback"
- Review 1: #1 (important, duplicate index) applied; #6 (the `Where()` doc said the fallback row) applied, the doc now says the rolling log only. The other five were left out, with the reason only as the fixer's summary gave it (style; no per-finding reason was written, so these lines are reconstructed) (`reviews/s572-review-high.md`):
- Skipped #2 (`reviews/s572-review-high.md`): "Only the file loading is inside the try block that returns exit code 2." - reconstructed: nit, style; not changed.
- Skipped #3 (`reviews/s572-review-high.md`): "The NFD branch in `cause()` is unreachable" - reconstructed: nit, style; the same point came back as important in review 2 #1 and was fixed there.
- Skipped #4 (`reviews/s572-review-high.md`): "writes the miss kinds as literal strings" - reconstructed: nit, style; not changed.
- Skipped #5 (`reviews/s572-review-high.md`): "is counted but never recorded in `_positions`" - reconstructed: nit, style; not changed.
- Skipped #7 (`reviews/s572-review-high.md`): "Nothing covers the two changed call sites" - reconstructed: nit, style; not changed.
- Review 2: #1 (important, NFD label) applied. The other four are nits left out, reasons reconstructed (the fixer gave none per finding) (`reviews/s572-review-medium.md`):
- Skipped #2 (`reviews/s572-review-medium.md`): "Malformed input crashes with a traceback" - reconstructed: nit; not changed.
- Skipped #3 (`reviews/s572-review-medium.md`): "Misses at a negative position" - reconstructed: nit; not changed.
- Skipped #4 (`reviews/s572-review-medium.md`): "The XML doc of Where() is malformed" - reconstructed: nit; not changed (the `</summary>` still shares a line with the text in `ClipMisses.cs`).
- Skipped #5 (`reviews/s572-review-medium.md`): "has no test of its wiring" - reconstructed: nit; not changed.
- Review 3: check pass 3 (`reviews/s572-check-pass-3.md`), 7 findings (1 important, 6 nit); none applied, because applying code would make the pass stale again.
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-check-pass-3.md findings 7/7 "A malformed manifest or sentences file ends in a traceback and exit 1, not the documented exit 2."
- Skipped #1 (`reviews/s572-check-pass-3.md`): "A malformed manifest or sentences file ends in a traceback and exit 1, not the documented exit 2." - the script is an offline developer tool, a traceback still exits non-zero, and the same point was skipped as a nit in the medium pass.
- Skipped #2 (`reviews/s572-check-pass-3.md`): "a repeated index is reported as its own kind" - nit, wording of the slice text; the script keeps the first entry as the app does, no runtime effect.
- Skipped #3 (`reviews/s572-check-pass-3.md`): "A duplicate `index` in the shipped sentences collapses in the `shipped` dict" - nit, offline script header count on a malformed input; no runtime effect.
- Skipped #4 (`reviews/s572-check-pass-3.md`): "An entry with an empty `clip` is dropped before indexing" - nit, wording of one offline cause message; no runtime effect.
- Skipped #5 (`reviews/s572-check-pass-3.md`): "The `Where()` XML summary has the closing `</summary>` on the same line" - nit, XML doc style; no runtime effect.
- Skipped #6 (`reviews/s572-check-pass-3.md`): "`Note(piece, miss, position)` calls the 2-arg `Note`" - nit, a display-only difference in one rolling-log line (the `missed:` text shows the first kind per position); the counters are not changed.
- Skipped #7 (`reviews/s572-check-pass-3.md`): "The new `missed:` suffix wiring in `ReportVoiceUsed` has no test" - nit, the same point was skipped as a nit in the medium pass; the slice records it as not yet verified.

#### For CLAUDE.md
None.

#### For README.md
None (no user-facing change).

#### Not yet verified
- Item 1: running the compare script against the live packs (needs the manifests from R2 and the hashed-id-to-title map).
- Item 2: any pack rebuild (none was needed by the offline check; live packs not compared).
- Item 3 and item 5 not started.
- Item 4: the position in the analytics fallback row (see above). The rolling-log `missed:` line needs no device run (log line and offline script only); it is covered by unit tests of `ClipMisses.Where()` only, not of the `StoryVoicing` wiring.
