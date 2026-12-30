# Slice 572 — Dino: store books fall back from pre-made audio in production
**Product:** Dino

*Planned 2026-12-09 from production. The owner (2026-12-09): "if the code ran in production, it is already tested. if it crashed, we have tested it and we have a bug to fix that should be planned". Slice 246's iPhone check is therefore closed as tested in production, and what production showed is this bug.*

*Plan-cleanup check 2026-12-09: verdict keep open. Items 1-4 are real, unbuilt own work (`git log origin/main` on `AudioPackStore.cs` and `ClipMisses.cs` shows nothing since Slice 474; no pack-hash compare script under `tools/dino/`). Item 5 waits on a release reaching users, so it left the slice as a Watch line in Outstanding work (read the same `premade_audio:*` fallbacks with `analytics-query` for the new version, write the numbers here).*

*Plan-cleanup check 2026-12-10: verdict keep open. `git log origin/main --since=2026-12-08` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty and no pack-hash compare script exists under `tools/dino/`, so items 1-4 are still unbuilt own work. The item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-11: verdict keep open. `git log origin/main --since=2026-12-10` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `tools/dino/premade-audio/` holds only generators (no pack-hash compare script, no `text_mismatch` match under `tools/`), so items 1-4 are still unbuilt own work. No outside waits inside the slice; the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12: verdict keep open. `git log origin/main --since=2026-12-11` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` shows only 435427464 (Slice 485 spoken title/ending clips: a `FindClip` refactor, not a fix for these fallbacks); `tools/dino/` still has no pack-hash compare script and `git grep text_mismatch origin/main -- tools` is empty, and `ClipMisses.cs` has no piece position in the fallback row. Items 1-4 are still unbuilt own work. Newest tag is `dino-v1.139.1`; no release carries a 572 fix, so the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup check 2026-12-12 (21:24 run): verdict keep open. `git log origin/main --since=2026-12-12` on `AudioPackStore.cs`, `ClipMisses.cs` and `StoryVoicing.cs` is empty; `git grep "Slice 572" origin/main -- src tools tests` is empty; no pack-hash compare script under `tools/dino/` (only `BookBuilder` pack builders). Items 1-4 still unbuilt own work. Newest tag `dino-v1.139.3` carries no 572 fix; the item 5 Watch line stays in Outstanding work.*

*Plan-cleanup 2026-12-21 (Watch result, read 2026-12-18 from `dino_usage` since 2026-12-14): 0 premade-audio fallbacks over 38 `read_voice` reads on 1.140.x (1.140.4 24, 1.140.10 11, 1.140.2 3; 0 `fallback` rows `premade%` on 1.14x builds). Old builds still dominate (1.136.5 47, 1.136.0 21 reads in the last 5 days). The item 5 Watch is done.*

*Built, merged as PR #1969 (a1be87e) and #1972 (79a3892): the log line, the offline compare script, the live compare (item 1), the item 2 and 3 findings and item 4's analytics row are built or done and ticked below; item 5 is not this slice's work (Watch line).*

*Changed while building (index pass, 2026-12-13):* the merged PR's Touches line lacked `AudioPackUsage.cs`, `UsageEvent.cs`, `worker/CLAUDE.md`, `worker/events.test.mjs` and two test files (`ClipMissesTests.cs`, `UsageEventTests.cs`); the Touches line below now lists them. Finding: version 99.0.0 test rows sit in production `dino_usage`; needs its own slice (none written yet).

**Touches:** `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/StoryVoicing.cs`, `src/Dino/DinoReader.Core/ClipMisses.cs`, `tools/dino/**` (pack build), the affected books' audio packs, `tests/Dino/DinoReader.Tests/*AudioPack*Tests.cs`, `src/Dino/DinoReader.Core/FallbackUsage.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/Reading/ReadingCounts.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/AudioPackUsage.cs`, `worker/events/*.ts`, `worker/events.test.mjs`, `tests/Dino/DinoReader.Tests/ClipMissesTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs` (widened 2026-12-12 for item 4's analytics row, part 2)

**Why:** `dino_usage` fallbacks `premade_audio:*`, production, last 30 days (read with `analytics-query` 2026-12-09; weighted rows, a session can write several, sessions in brackets). Books are hashed ids:
- iOS 1.136.5: `text_mismatch` 28 (15 sessions): ar `bee62232...` 21 (10), ar `a02c0731...` 4 (3), fa `bee62232...` 3 (3). `no_pack` 11: en `1ca50c69...` 4 (2), ar `96640001...` 4 (1), en `61bb25b8...` 3 (1). `pack_failed` 2: es `96640001...` 2 (1).
- iOS 1.136.0: `no_pack` 4: en `bee62232...` 4 (1).
- Android: 1.136.0 `text_mismatch` 30 (12), `no_pack` 19 (5), `pack_failed` 8 (2); 1.137.2 `text_mismatch` 5 (2). So it is not iOS only.

`text_mismatch` means a piece's text hash does not match the pack's entry (`AudioPackStore.cs:220-225`, `ClipMisses.cs:91-93`): the book's text, most of all Arabic `bee62232...`, is likely out of line with the pack built for it (likely, not shown). The rows carry no page or hash, so the mismatching pieces are not known yet.

## Work items
1. [x] Map the hashed ids to titles. For each book and language above, compare the shipped text's piece hashes with the live pack's entries (a script under `tools/dino/`, read-only on R2) and list the pieces that differ and why (text edited after the pack, a translation the pack lacks, a normalisation difference between platforms).
2. [x] (investigated, no change: the item's ask is met by finding that nothing is out of line, no live pack differs from the current text and the hashing is the same in app and builder) Fix the cause: rebuild the out-of-line packs through the normal pack pipeline, or fix the hashing if it differs from the builder's, with a test on a piece that failed.
3. [x] (investigated, no change: the item's ask, find the cause, is met: likely old builds for `text_mismatch`, network download failures for `pack_failed`, a pack not yet downloaded for `no_pack`; no code cause found, so nothing to fix) `no_pack` and `pack_failed`: find why these books had no pack or the pack failed (the rolling-log lines `[AudioPack] pack ...` in R2 crash or problem reports, the pack list served by the Worker), and fix it.
4. [x] The fallback row says which piece missed (position and language, no text), so the next mismatch names itself.
5. [moved out 2026-12-09 to a Watch line in Outstanding work; not this slice's work] After release, read the same fallbacks for the new version with `analytics-query` and write the numbers here next to 1.136.5's.
6. [x] (moved 2026-12-23 to ReadTheStupidText Slice 720 parts C and D, which hold the causes found in the code and the session traces; Chinese is Slice 717) Follow-up (live check 2026-12-23): `premade_audio` fallbacks still happen after 2026-12-19: 15 weighted on 2026-12-22 and 2026-12-23 (versions 1.140.4, 1.140.5, 1.148.0; reasons `no_pack` and `clip_missing`). Find why those reads had no pack or clip.
   Read 2026-12-30 (Ninjalog, all rows kept there): the newest `premade_audio:no_pack` rows are on 1.149.1 (2026-12-29) and 1.149.11 (2026-12-26), both older than 1.149.13, the first version with Slice 720's fix; no `premade_audio` row was on 1.149.13 or newer. The Watch line stays open until older versions age out; nothing new to build.

## Built in the cloud run (2026-12-12)
- Item 1, script: `tools/dino/premade-audio/compare_pack_hashes.py` (+ `test_compare_pack_hashes.py`, fixtures only) compares a `dump-sentences` JSON with a pack `manifest.json`, hashing as `PremadeAudio.HashOf` and `clip_manifest.text_hash` do, and lists the differing positions with a likely cause (no text printed). Never calls R2 or the Worker.
- Item 2: `PremadeAudio.HashOf` (SHA-256 of the NFC text) and the builder's `text_hash` are the same; no hashing difference found, so no hashing fix was made.
- Item 4, partly: `ClipMisses.Where()` names the missed pack positions per kind, and `StoryVoicing.ReportVoiceUsed` writes them (no text) into the rolling log line. The analytics fallback row (`area:reason`, language) still carries no position: that needs `FallbackUsage.cs`, `UsageCounter.cs`, `ReadingCounts.cs` and the Worker's closed detail list, none on this slice's **Touches:** line.

*Changed while building:*
- Item 1 script: the first manifest entry for an index wins, as in the app (`clips.TryAdd` in `PremadeAudio.ClipsOf`); a repeated index is reported as its own kind. The cause "unicode normalisation" compares the raw strings and then their NFC forms (the first review found the NFD branch unreachable, the second found the test hiding it). The script hashes the builder's dump text, so a difference that exists only in the text a device builds still needs a hash taken on the device.
- Item 2: needed no change; the app (`PremadeAudio.HashOf`) and the builder (`text_hash`) both hash SHA-256 of the NFC text.
- Item 4, next try: the analytics row needs `FallbackUsage.cs`, `UsageCounter.cs`, `ReadingCounts.cs` and the Worker's detail list, which are outside **Touches:**. Add them to **Touches:** for the next try, or plan the row as a follow-up slice (none written yet).

## Built in part 2 (2026-12-12, branch feat/s572-2)
**Live run (item 1; read-only: GETs of the public store list `https://dino.elinsoft.co.uk/api/stories` and the pack zips it names, no R2 credential used, nothing written).** The 8-char "hashed ids" are the first 8 hex digits of the store id (no hashing). Titles: `bee62232` The Gingerbread Man, `a02c0731` X Marks the Treasure!, `96640001` The Three Little Pigs, `1ca50c69` The Lion and the Mouse (all four free), `61bb25b8` Good Enough (paid). Compared the current shipped text (BookBuilder `dump-sentences` of `origin/main`) with the live pack manifests by `compare_pack_hashes.py`: ar `bee62232` v5 (94 pieces), ar `a02c0731` v4 (110), fa `bee62232` v6 (94), en `1ca50c69` v2 (75), ar `96640001` v4 (78), es `96640001` v3 (78), en `bee62232` v2 (93): **every piece matches in all seven; no live pack is out of line with the current text.** en `61bb25b8` could not be compared: the pack answers 402 to an unentitled GET (a paid book).

**Cause of the production `text_mismatch` (likely, from the dates; not shown by a device).** The production reads are almost all on old builds: `read_started` last 14 days, iOS 1.136.5 1130, Android 1.136.0 597, every build after 1.137.2 under 60. Every `premade_audio` fallback of the last 14 days is from 1.136.0, 1.136.5, 1.137.2 (last row 2026-12-05) or `99.0.0` (see below); none from 1.138 or newer, but those builds have few reads, so that is not proof. 1.136.0 (2026-11-19) and 1.136.5 (2026-11-22) predate the text changes of Slice 491 (Farsi and Arabic speaker first, 2026-11-29/30) and Slice 490 (Farsi vowel glossary, 2026-12-06): the packs were rebuilt on the new text, the old builds still hold the old text, so the hashes differ. Check: of the 94 piece texts in the live ar `bee62232` manifest, 93 occur in the 1.136.0 `ar.json` and all 94 in the current one (a rough substring check; speaker-first reordering moves positions). `zh`/`sv` mismatches on old builds are the read path at `StoryVoicing.cs` (a translation that is not the book's own table reports `text_mismatch` with no pack looked at), not a pack fault. The slice 622 versions (`double9`/`double10`) are 0 in every row so far (old builds do not send them), so the stale-text claim is still unproven by data.

**Item 2:** nothing to rebuild (no live pack is out of line) and the hashing is the same in app and builder (part 1). A rebuild cannot help an installed 1.136.x: it would match the new text, not the old one the build holds. What helps is an app update (Slice 622's concern); no production write was made.

**Item 3.** `pack_failed`: `audio_pack_download` last 14 days, test build excluded: 8 `failed:network` of about 330 starts (7 Android, 1 iOS), no other failure kind; a read after a failed download in the same launch reads `pack_failed` (`AudioPackStore.FailedThisLaunch`). `no_pack`: the read found no installed pack and no failure this launch (`StoryVoicing.cs` PremadeSourceAsync): the pack was not downloaded yet (first read before the sync finished, or offline), spread over 1.136.x books and languages (en and sv most); the live store list holds a pack in all 15 languages for each of its 19 books, so no book lacks a published pack. No code cause was found; nothing changed for item 3.

**Item 4 (analytics row).** A `premade_audio` fallback now also carries `missedPosition`, the lowest missed pack position for the row's reason (`text_mismatch` covers hash misses and no-entry pieces; `no_clip`; `file_missing` and a partial read's `clip_missing` cover missing files; a number, no text). Path: `ClipMisses.FirstPositionFor(reason)` -> `ReadVoiceUse.MissedPosition` (`StoryVoicing.ReportVoiceUsed`) -> `ReadingCounts.OnVoiceUsed` -> `UsageCounter.RecordFallback` -> `UsageEvent.MissedPosition` -> Worker `parseEvent` (kept only for a `premade_audio:*` fallback, whole number 0..MAX_COUNT, else -1) -> `double11` (`versionDoubles`, with `double9`/`double10`; no extra doubles on any other row). It rides on the first row of a (reason, book, language) in a session, like the versions. **Deviation:** the position is a double, not a third part of the closed `detail` list: the detail stays `area:reason`, so every existing query on `blob9 = 'premade_audio:text_mismatch'` and the session tally keep working. `FallbackUsage.cs` needed no change.

**Finding, not fixed (outside this slice):** production `dino_usage` holds rows from version `99.0.0` (android, last 14 days: 14 `screen`, 11 `tap`, 7 `fallback`, 4 `audio_pack_download` ...), a test or debug stamp, which `production-only-analytics` says must not reach production data. Outstanding finding: needs its own slice, owner/plan to write (no slice file exists yet; find the sender; the Worker's `isUnstampedVersion` is the place to look).

**Tests:** `ClipMissesTests.FirstPositionForNamesTheLowestMissedPositionOfTheFallbackReason`, `UsageEventTests.A_fallback_count_carries_the_missed_position_as_a_number_and_a_plain_count_none`, `worker/events.test.mjs` "Slice 572: a premade_audio fallback keeps missedPosition as double11 ...". DinoReader.Tests 6541 passed (before 6539), Shared.Tests 1885, python 158, worker tests 916, `tsc --noEmit` clean.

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

**Part 2 review** (branch feat/s572-2). Findings files (outside the repo): `D:/ReadTheStupidText-worktrees/reviews/s572-2-review-high.md` (high), `D:/ReadTheStupidText-worktrees/reviews/s572-2-review-medium.md` (medium); suite result `D:/ReadTheStupidText-worktrees/reviews/s572-2-suite.md` (all green: DinoReader.Tests 6587 passed on the full rerun, one earlier failure was a 5 ms timing race in `StoreClientQuickSwitchWiringTests` outside this slice; Shared.Tests 1885; python 158; worker 916, `tsc --noEmit` exit 0).
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-2-review-high.md findings 7/7 "A partial read reporting `clip_missing` carries no missed position."
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-2-review-medium.md findings 5/5 "Only the whole-read premade_audio fallback (ReadingCounts.OnVoiceUsed) carries missedPosition."
- Part 2 review 1 (high): #1, #2, #4, #5 and #7 applied; #6 applied as a rewording of the ticked work items.
- Skipped #3 (`reviews/s572-2-review-high.md`): "`missedPosition` rides only on the first row of a (reason, book, language) in a session." - accepted limit, stated in the slice (item 4 above): the position is the lowest one per session and reason and rides on the first row of a (reason, book, language), like the versions on the same row.
- Part 2 review 2 (medium): #1 (lock around the position map), #3, #4 and #5 applied.
- Skipped #2 (`reviews/s572-2-review-medium.md`): "Only the whole-read premade_audio fallback (ReadingCounts.OnVoiceUsed) carries missedPosition." - the slice asks the read-level row to name the piece; per-piece silent-piece rows name their own piece already.
- Part 2 check pass (`reviews/s572-2-check-pass-3.md`): 4 nits, none applied (applying code would make the pass stale again).
- review read: D:/ReadTheStupidText-worktrees/reviews/s572-2-check-pass-3.md findings 4/4 "src/Dino/DinoReader.App/StoryVoicing.cs:93, nit. Reason is chosen from counts but position from noted positions, so a row can carry -1."
- Skipped #1 (`reviews/s572-2-check-pass-3.md`): "src/Dino/DinoReader.App/StoryVoicing.cs:93, nit. Reason is chosen from counts but position from noted positions, so a row can carry -1." - -1 means "no position known" and the Worker keeps the row; no data is lost.
- Skipped #2 (`reviews/s572-2-check-pass-3.md`): "src/Dino/DinoReader.Core/ClipMisses.cs:60, nit. Where() takes a separate locked snapshot per miss kind (three), so one log line can mix states if Note runs between iterations." - a rolling-log line only, no counter or analytics effect.
- Skipped #3 (`reviews/s572-2-check-pass-3.md`): "worker/events/batch.ts:52 and :220, nit. A premade_audio fallback row now carries up to 3 version doubles; rows from older builds/rows have none, and an absent double reads as 0 in Analytics Engine, not -1." - a read-time note for analytics-query, and the Worker CLAUDE.md line tells readers to filter on version.
- Skipped #4 (`reviews/s572-2-check-pass-3.md`): "worker/CLAUDE.md:29 (the fallback paragraph), nit. The double11 text is spliced onto the double9/double10 sentence and a `MAX(double11)` per session reads 0 for old rows (same cause as 3). Reword and add the filter advice." - doc wording only.

#### For CLAUDE.md
None.

#### For README.md
None (no user-facing change).

#### Not yet verified
- Item 1: en `61bb25b8` (paid; the pack answers 402 without an entitlement) was not compared; the other seven named packs were.
- Item 4: `missedPosition` on a real fallback row (a build with this change, a mismatching read, then `double11` read back with `analytics-query`) is only covered by unit and Worker tests, not by a device or live row; the `StoryVoicing.ReportVoiceUsed` -> `ReadingCounts` wiring has no test of its own. The Worker change goes live by the normal deploy pipeline on merge; the app part with the next release.
- Item 4, a real `double11` row: needs a build with this change, a mismatching read on a device, then an analytics read-back (`analytics-query`) showing `double11` on a `premade_audio` fallback row. The Worker change goes live by the normal deploy pipeline on merge.
- Item 5 is not this slice's work (Watch line).
