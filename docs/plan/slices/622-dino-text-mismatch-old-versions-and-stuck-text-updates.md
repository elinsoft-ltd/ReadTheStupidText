### Slice 622 — Dino: pre-made voice that does not match the book's text on old app versions, and text updates that stay "behind"
**Product:** Dino

*Plan-cleanup check 2026-12-27 (run 1600):* verdict keep open, own work left is items 2 and 3. Item 2: read on `origin/main`, `ReportFallback` (`ReadingSession.Recordings.cs`) still calls `RecordFallback` with no versions; only `ReadingCounts.cs:157` passes them. The `dino_usage` query `double9 != 0 OR double10 != 0` still returns nothing; since 12-26 there are 3 `no_pack` rows from 1.149.11, both values 0. Item 3: `LiveAudioCheck.cs` has no commit since Slice 371, so nothing new. Item 4 is done and its *Watch* line is dropped on its own condition: 36 `text_mismatch` rows, all 1.136.x, last 12-19, none on 1.137.3 or later, and 1.136.x is now 28 of 195 distinct `blob16` over 7 days (summed by version). No open PR, no `Starts after` line; the picker holds it only by priority order (behind 698c).

*Plan-cleanup check 2026-12-26 (run 2134):* verdict keep open, own work left is items 2 and 3. Item 2: a `dino_usage` query for `premade_audio` fallbacks with `double9 != 0 OR double10 != 0` still returns nothing; 3 `no_pack` rows from 1.149.11 since 12-25 (last 12-26 19:59 UTC) carry no versions either. The piece-level path (`ReportPieceFallback` -> `ReportFallback`, `ReadingSession.Recordings.cs`) still passes none. Item 3 is narrower than written: the 2 fa pieces of Gingerbread Man are settled, Slice 572's live compare (2026-12-12) found every piece of the fa pack v6 matching, along with six other book/language packs; the other books and languages are still to compare. A range GET of the 23 store books' `en` packs without a proof or version: 19 answer 402, 4 answer 404 (the request lacks `?v`). Item 4 re-read: 36 `text_mismatch` rows, all 1.136.x, last 12-19; it stays a Watch line. No open PR for 622, no `Starts after` line.

*Built 2026-12-27, PR #2678, no buildable work left.* Planned 2026-12-12 (investigation first); built in part the same day, merged as PR #1927 (6eb66de25).

*Plan-cleanup check 2026-12-12 (run 0833):* verdict keep open, own work left is item 3 only. Next Dino release is out: `git tag -l 'dino-v*'` newest `dino-v1.139.1` (release 2026-12-12T08:04Z), and #1927 (6eb66de25) is in it; the S21 on 1.139.1 logs no behind-books line (see Not yet verified). Item 1 (name the books) is built; its remaining S21 look is moved out: no behind list exists to read on 1.139.1, and a stuck book on other devices can only be seen from user data. Item 4 waits on users updating and on data, so it moved out as a *Watch* line (index block, `dino_usage` `premade_audio:text_mismatch` by app version, 1.137.3 and later). Item 3 needs no release and is the work left. Items 1 and 4 below stay as history; see the index block for where they went.

*Plan-cleanup check 2026-12-12 (run 2124):* verdict keep open, own work left is item 3 only (nothing built for it: no server-wide text-versus-pack comparison on `origin/main`, only `.github/scripts/check-audio-record.mjs`). Item 1's S21 look is moved out (the 4 behind books cleared on 1.139.1 and cannot be read again; a stuck book shows only in user data); item 4 is the *Watch* line under Verification (newest tag now `dino-v1.139.3`), not slice work. Both stay unticked as history only.

*Plan-cleanup check 2026-12-13 (run 1141):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.139.5` (`git tag -l 'dino-v*'`), #1927 is in it; `origin/main` has no server-wide text-versus-pack comparison for item 3 (`git log origin/main -- .github/scripts/check-audio-record.mjs` shows only Slice 546/409 commits, nothing for 622). A starting point exists: `check-audio --live` (`tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs`) downloads each live pack and compares its manifest with the repo book's sentences, read only; item 3 is to run or extend it for every store book and language, including the 2 fa pieces of Gingerbread Man. Items 1 and 4 stay moved out (item 4 is the Watch line under Verification).

*Plan-cleanup check 2026-12-13 (run 1448):* verdict keep open, unchanged from run 1141. Read: newest tag `dino-v1.139.5`; `git log origin/main --grep=622` shows only the plan, claim and #1927 commits, so item 3 (server-wide text-versus-pack comparison) is still not started; `LiveAudioCheck.cs` has no 622 change. `user-says` for "622" and "text does not match" finds only the 2026-12-12 question already quoted under Why. Items 1 and 4 stay moved out (item 4 is the Watch line).

*Plan-cleanup check 2026-12-15 (run 1900):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.140.5`; `git log origin/main` for `LiveAudioCheck.cs` and `check-audio-record.mjs` since 12-13 shows nothing for 622, so item 3 is still not started. Ran `check-audio --live` from a docs worktree (read only): all 15 books fail with "tool error ... 402 (Payment Required)" on the pack download, and `curl` of `/api/stories/<ali-baba id>/audio/ar?v=2` also returns 402, so the live tool as it stands cannot read the packs (a repo-side gap inside item 3: the check needs the entitlement or a test route the app's own download has; not yet read which). Item 4 data read live (dino_usage SQL API, `fallback` rows with `premade_audio:text_mismatch` since 2026-12-12): 29 rows, every one on 1.136.0 (Android) or 1.136.5 (iOS), none on 1.137.3 or later, last one 2026-12-14 18:59 UTC; the versions doubles read 0 on these old builds, as expected. That matches "old versions only" but is not yet proof, so the Watch line stays.

*Plan-cleanup check 2026-12-16 (run 0012):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.140.5` (`git tag -l 'dino-v*'`); `git log origin/main --since=2026-12-15` for `LiveAudioCheck.cs` and `check-audio-record.mjs` and `--grep=622` print nothing, so item 3 is still not started. The 402 seen on 12-15 is the paid-book gate: `worker/CLAUDE.md` line 35 and `worker/alexa.ts:274` say the listen/download route answers 402 to a caller with no `X-Purchase-Proof` while `paidBooks.enabled` is on (likely cause, not yet shown by a request with a proof). `LiveAudioCheck.cs` sends no proof or auth header (`git grep` for token/Authorization/X- finds none). So the first step of item 3 is a way for the check to read packs without a purchase (a proof route or a read of the pack files from the bucket), then the comparison. Items 1 and 4 stay moved out (item 4 is the Watch line in `plan.md`).

*Plan-cleanup check 2026-12-16 (run 0303):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.140.5`; `git log origin/main --since=2026-12-16` for `LiveAudioCheck.cs` and `check-audio-record.mjs` prints nothing, and `--grep=622` shows no new commit, so item 3 is still not started (first step: a proof-free way to read packs, see run 0012). Item 4 data re-read live (dino_usage SQL API, `premade_audio:text_mismatch` since 2026-12-12, app version is `blob6`): 29 rows, 1.136.5 x15 and 1.136.0 x14, last 2026-12-14 18:59:49 UTC, none on 1.137.3 or later and none since 12-14. The Watch line stays (plan.md line 153; nothing for the owner to do). Items 1 and 4 stay moved out as history.

*Plan-cleanup check 2026-12-18 (run 0249):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.140.12`; `git log origin/main --since=2026-12-16` for `LiveAudioCheck.cs` and `check-audio-record.mjs` prints nothing, and `--grep=622` shows only the 12-12 commits, so item 3 is still not started (first step unchanged: a proof-free way to read packs, see run 0012). Item 4 data re-read live (dino_usage SQL API, `premade_audio:text_mismatch` since 2026-12-12, blob6): 32 rows, 1.136.5 x18 (last 2026-12-16 13:17 UTC) and 1.136.0 x14 (last 12-13); none on 1.137.3 or later. Watch line stays (plan.md line 160).

*Plan-cleanup check 2026-12-23 (run 2104):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.149.11`; `git log origin/main --since=2026-12-21T12:00` for `LiveAudioCheck.cs`, `check-audio-record.mjs`, `worker/alexa.ts` and `worker/stories.ts` prints nothing, so item 3 is still not started. Live pack downloads of the 23 store books (`en` pack, range GET without a proof): 4 answer 206 and 19 answer 402, so only the 4 free books can be compared without a proof-free read route (a repo-side first step of item 3, not an outside wait). Item 4 data re-read (dino_usage SQL API, `premade_audio:text_mismatch` since 2026-12-12): 36 rows, 1.136.5 x22 (last 12-19) and 1.136.0 x14 (last 12-13), none on 1.137.3 or later; no `premade_audio` row with a non-zero `double9` exists yet. The Watch line stays.

*Plan-cleanup check 2026-12-21 (run 1400):* verdict keep open, own work left is item 3 only. Read: newest tag `dino-v1.149.2`; `git log origin/main --since=2026-12-18` for `LiveAudioCheck.cs`, `check-audio-record.mjs` and `worker/alexa.ts` shows only Slice 675 part C (a0a033932, a pipeline content-store read, not a 622 change; `LiveAudioCheck.cs` untouched, still sends no purchase proof), and `--grep=622` prints nothing, so item 3 is still not started (first step unchanged: a proof-free way to read packs, see run 0012). Item 4 data re-read live (dino_usage SQL API, `premade_audio:text_mismatch` since 2026-12-12, blob6): 36 rows, 1.136.5 x22 (last 2026-12-19 19:57 UTC) and 1.136.0 x14 (last 12-13); none on 1.137.3 or later. Watch line stays in `plan.md` (updated counts in the index block).

*Plan-cleanup check 2026-12-25 (run 2129):* verdict keep open, own work left is items 2 (reopened) and 3. Item 2 does not work live: `dino_usage` since 2026-12-12 holds no `premade_audio` row with any `double9` / `double10` value (not even -1; query `double9 != 0 OR double10 != 0` returns nothing), though #1927 ships from `dino-v1.139.0` and rows exist from 1.140.4, 1.140.5 and 1.148.0. Likely cause, read in code and not shown by a run: the piece-level report (`ReadingSession.Recordings.cs` line 33, reached from `ReportPieceFallback`) calls `RecordFallback` without versions, so it can take the "first row of the session" before `ReadingCounts.OnVoiceUsed`, which is the only caller that passes them; `double11` (Slice 572) rides on the same call. Item 3 is still not started: newest tag `dino-v1.150.1`; since 12-23 `LiveAudioCheck.cs` has no commit (`worker/stories.ts` changed in Slices 717a and 719, language order and a comment); of the 23 store books' `en` packs, 4 answer 206 and 19 answer 402 without a purchase proof. Item 4 re-read: 36 `text_mismatch` rows, 1.136.5 x22 (last 12-19) and 1.136.0 x14 (last 12-13), none on 1.137.3 or later; it stays a Watch line. No `Starts after` line and the picker names no wait.

**Kind:** investigation

**Touches:** `src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Premade.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingCounts.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/SoundPackStatus.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.App/PremadeFallbackVersions.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Steps.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.VoicedRead.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/LiveTextCompare.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Program.cs` (under 20 lines), `.github/scripts/fetch-live-audio-packs.mjs` (over 20 lines), `.github/scripts/fetch-live-audio-packs.test.mjs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `tests/Dino/DinoReader.Tests/**`

**Analytics:** none: no new event; the existing `premade_audio` fallback row gets its text and pack version on every path.

*Read 2026-12-27 before building (what is left, on `origin/main` 003b8a0df):*

- Item 1 is not built further: the 4 behind books cleared on 1.139.1 and cannot be read again (see *Not yet verified*).
- Item 2: three callers send a `premade_audio` fallback, and only `ReadingCounts.OnVoiceUsed` passes the versions. `ReadingSession.ReportFallback` (used by `ReportPieceFallback` and the clip-could-not-play path) and `SoundPackStatus.ReportMissingOnPlay` pass none, and `UsageCounter.RecordFallback` sends only the first row per session. So the versions are looked up in one place that every `premade_audio` caller goes through, and the missed position is still sent when the piece-level report comes first.
- Item 3: no purchase proof and no new Worker route is needed. `LiveAudioCheck.OpenPack` reads its cache folder first, and `.github/scripts/fetch-shelf-packages.mjs` already reads the private bucket with `wrangler r2 object get --remote` (read only). The packs are fetched the same way into that cache (key `dinoreader/stories/<id>/audio-<lang>-v<n>.zip`), then `check-audio --live` compares them. Never uploads anything; packs stay outside the repo.

## Why

Owner, 2026-12-12: "why do we still have books on peoples device when the text does not match the voice? arent we syncing the packages all together? like both text and voice? and dont we update them automatically on peoples device when they open the app? Do we have a mismatch on our own servers?"

The owner's earlier rule, Slice 313: "a shelf book's text and its sound always match".

What the three sources showed (2026-12-12):

- **App events (dino_usage, 2026-11-28..12-11, test rows out):** `premade_audio:text_mismatch` 60 and `premade_audio:no_pack` 32 (weighted). text_mismatch in about 30 sessions, nearly all Android 1.136.0 and iOS 1.136.5, 2 sessions on 1.137.2; **none on 1.138.x**. Books: Gingerbread Man (`bee62232`) 32, Three Little Pigs 10, Billy Goats Gruff 10, X Marks the Treasure 9, Good Enough 9, one unmapped id `18cab2f1` 5 (likely an own book, inferred). Book updates and pack downloads did run in those sessions (inferred from events). The fallback detail carries only `premade_audio:<reason>`, no text or pack version, so which side was stale cannot be read. 4 `no_pack` rows came from version 99.0.0 (looks like a test build, inferred).
- **Server (live GET /api/stories, 19 books):** Gingerbread Man text v21 with en pack v1: 93 of 93 pieces match the text. fa pack v5: 92 of 94 match; 2 pieces ("آدمک زنجبیلی گفت", "و رفت رو پشت روباه.") are not in the package's fa tables (unconfirmed). Other books and languages not compared.
- **Code (origin/main):** text (.dino) and audio packs are separate downloads with separate versions. The clip check is per piece by hash (`PremadeAudio.ClipAt`, `AudioPackStore.cs` ~225). `BookUpdater` stages new text and applies it on the next cold start; packs wait for the text (`ShelfAudioPacks.cs` ~622). Both exist at `dino-v1.136.0` and `dino-v1.136.5`.
- **Earlier fixes:** Slice 476 (Cause A, PR #1545), Slice 505 (Freddy line break, PR #1552) and Slice 506 (ja/zh, PR #1554) are first in `dino-v1.137.3`. That fits "none on 1.138.x": the remaining mismatches are likely people who have not updated the app (likely, not shown).
- **S21, Play build 1.138.3 (2026-12-12):** Gingerbread Man en plays 93 of 93 clips, no fallback. But every launch logs "4 book(s) have older text than the store, their packs wait" (en and fa), without naming the books. Whether those 4 ever get their new text is not known.

## Work

1. (moved out, history) Name the books in the "older text than the store, their packs wait" log line (`ShelfAudioPacks.cs` ~622), then on the S21 Play build find which 4 books they are and why their staged text does not apply across cold starts (two cold starts, check `StagedBookUpdates` and the 7-day `BookUpdater` throttle). Fix the cause so a behind book reaches the store's text within one cold start after the check. Android and iOS.
- [x] 2. Add the on-device text version and the pack version to the `premade_audio` fallback event (Worker `worker/events/batch.ts` accepts and stores them; `worker/events.test.mjs` updated), so analytics can tell stale text from a stale pack. (Reopened 2026-12-25, was ticked: built in #1927, but no live row carries the versions. To do then: make every `premade_audio` first row carry them, with a test through the piece-level path, then read one live row with `double9` set.) (2026-12-27: the code is built with tests; the live row is under *Not yet verified*.)
- [x] 3. Compare every store book's current text with each language pack on the server (extend `check-audio` or a one-off run), including the 2 unconfirmed fa pieces of Gingerbread Man; any real mismatch gets its pack rebuilt. (2026-12-26: the 2 fa pieces are settled, and ar, fa, en Gingerbread Man, ar X Marks, en Lion and the Mouse, ar and es Three Little Pigs match, all from Slice 572's live compare of 2026-12-12; the rest was still to compare then.) (2026-12-27: done, `check-audio --live` exit 0, every store book in every language compared, 0 mismatched; no pack needs rebuilding.)
- [x] 4. Re-query `premade_audio:text_mismatch` by app version after item 1 ships; if any appears on 1.137.3 or later, treat it as a new cause in this slice. (2026-12-27: re-queried, 36 rows, 1.136.0 x14 and 1.136.5 x22, none on 1.137.3 or later, with 1.137.3 and later now most users; no new cause, the *Watch* line in `plan.md` is dropped.)

**resume (history, replaced by the 2026-12-27 build under *Built*; nothing to resume):** (2026-12-12; replaced by the 2026-12-25 check above: item 2 is reopened, items 1 and 4 moved out) Item 2 is built and merged (#1927): the behind-book log line names each book, and `premade_audio` fallbacks carry `double9` (text version) and `double10` (pack version). Item 3 is not started and needs no release: extend `check-audio` (or a one-off run) to compare every store book's current text with each language pack on the server, including the 2 unconfirmed fa pieces of Gingerbread Man, and rebuild any pack that really differs. Items 1 and 4 need a Play build with the new log line, so they run after the next Dino release (S21 cold starts to name the 4 behind books; then re-query `premade_audio:text_mismatch` by version).

## Built

*Changed while building:*

- Item 1 (part): the "older text than the store, their packs wait" log line in `ShelfAudioPacks.cs` now names each behind book as `<id8> v<installed>><store>` through `BookTextCurrency.NameBehind` (`BookTextCurrency.cs`, unit tested in `BookTextCurrencyTests.cs`). Item 1 stays unticked: no cause of a book staying behind across cold starts was found by reading `BookUpdater.cs` / `StagedBookUpdates.cs`, so no fix was made. It needs the S21 look at the 4 named books after this ships in a Play build.
- Item 2: the first `premade_audio` fallback row of a read now carries `TextVersion` and `PackVersion` (`UsageEvent.cs`, `UsageCounter.cs`, `ReadingCounts.cs`). The Worker (`worker/events/dino.ts`, `worker/events/batch.ts`) stores them as `double9` (text version) and `double10` (pack version), -1 for a value the build did not send; other rows keep their length. The app side compiled in local Android and Windows builds. Live rows from a new build are not checked.
- Items 3 and 4 not started; left unticked. (As of 2026-12-12; since then both are done.)

*Tests (run 2026-12-12, `feat/s622` at `31ce170`, from `D:\ReadTheStupidText-worktrees\reviews\622-suite.md`):* Shared.Tests passed 1887; DinoReader.Tests passed 6523; worker `node --test *.test.mjs` 912 of 912 pass; `control-chars.mjs` and `line-endings.mjs` exit 0. The suite file lists no numbered findings.

*Built 2026-12-27 (items 2 and 3, PR #2678):*

- Item 2: the new `src/Dino/DinoReader.App/PremadeFallbackVersions.cs` is the one lookup of the installed text and pack version, on a background thread. `UsageCounter.RecordFallback` sends the first `premade_audio` row through it, so all callers carry the versions; `FlushAsync` waits up to 2 s for a running lookup. `ReadingCounts.cs` lost its own lookup; the piece-level report also passes the missed position. It logs `fallback versions <id>/<lang>: text v<n>, pack <v<n>|none>`. Cause (the piece-level report took the first row without versions): likely, read from code only.
- Item 3: `.github/scripts/fetch-live-audio-packs.mjs` (read-only fetch from the private bucket into the live-check cache) and `tools/dino/DinoReader.BookBuilder/LiveTextCompare.cs` with `check-audio --live` (a mismatch exits 1). Result 2026-12-27, exit 0: 506 book languages (23 books x 22 languages) compared, 0 not compared; 51,902 pieces, all matching, 0 mismatched; repo text equals served text; all 506 manifests line up. No pack needs rebuilding. The remaining `text_mismatch` rows therefore likely come from old app versions on phones (likely, not shown).
- Known behaviours: the versions are read just after the fallback, so a pack swap in progress reports the new version; a lookup over 2 s sends its row with the next send; the session-total repeat row still has no versions.

*Tests (2026-12-27, head `23744f0c3`, record `D:\ReadTheStupidText-worktrees\reviews\s622-2-tests.json`):* `test-map.mjs run` exit 0, 12 groups run, 1 skipped (`scripts-node`, run by GitHub: success), 15302 test cases; Dino Windows compile exit 0; `control-chars` and `line-endings` exit 0. The builder's Android Debug build passed; iOS was not compiled. With the two key lines reverted the 2 wiring tests failed; they read source text because no test project compiles the MAUI reader. The first `test-map` run failed a pre-check (the new node test was missing from the `NOT_REPO` table of `scan-tests-picked.test.mjs`); fixed in `23744f0c3`.

## Review

*From review:* both passes gave nits only, no blockers. No finding was skipped as wrong; none was fixed in this slice's build, each is open below.

- review read on 2026-12-12 (the file is gone from disk, looked for on 2026-12-27; its findings are listed below): `622-high.md` findings 7/7 "The new `textVersion` and `packVersion` go to Analytics Engine only"
- review read on 2026-12-12 (the file is gone from disk, looked for on 2026-12-27; its findings are listed below): `622-medium.md` findings 4/4 "`versionDoubles` makes the doubles array 8 or 10 long"

Open nits, high pass (`reviews/622-high.md`):

1. `worker/ninjalog.ts:67`: the Ninjalog document does not carry `textVersion` / `packVersion`, so Ninjalog logs cannot separate a stale text from a stale pack. Not fixed.
2. `ReadingCounts.cs:118`: `AudioPackStore.InstalledVersion` runs on the reading path and can wait on `_swapLock` during a background pack swap. Not fixed.
3. `ReadingCounts.cs:117`: `StarterStories.RecordedVersion` is a Preferences value that is deliberately lowered by 1 to force a refetch, so `double9` can read store-1 when the disk text matches. Not fixed; read `double9` with this in mind.
4. `worker/events/batch.ts:52`: the trailing comment repeats "double7 listen range, double8 plan state (Slice 500)". No runtime effect. Not fixed.
5. `worker/events/dino.ts:290`: bare `"fallback"` and `PREMADE_AUDIO_DETAIL_PREFIX` duplicate the `premade_audio` area and the detail separator (magic strings). Not fixed.
6. `worker/CLAUDE.md:21`: the `double9` / `double10` line (first `premade_audio` fallback row only; session-total repeat rows hold -1) is for the index pass to lift.
7. Item 2 was ticked while the app side was uncompiled: it now says the app side compiled in local Android and Windows builds, live rows unchecked.

Open nits, medium pass (`reviews/622-medium.md`):

1. `worker/events/batch.ts:52`: same garbled comment as high #4.
2. `worker/events/batch.ts:222`: `versionDoubles` stores -1 for the one version not sent; queries must treat -1 as "none".
3. `ReadingCounts.cs:116`: versions are looked up on every fallback but used only on the first row per (area, reason, book, language) per session. Not fixed.
4. `UsageCounter.cs:300`: the session-total row carries no versions, and a mid-session text update is not reflected. Not fixed.

*From review (2026-12-27, items 2 and 3):* no important findings in the high pass or in the check pass on the fixes; the 6 small ones of the high pass are listed below, not fixed.

- review read: `D:\ReadTheStupidText-worktrees\reviews\622-2-high.md` findings 6/6 "repeat rows now wait up to 2 s behind a pending lookup."
- review read: `D:\ReadTheStupidText-worktrees\reviews\622-2-check-2.md` findings 0/0 "The stated reason is true: the only listing in"

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/UsageCounter.cs:390` a shelf book's first `premade_audio` row is stamped (seq, time, screen) after the background lookup, and a kill during the lookup loses it (reviews/622-2-high.md #1); small, listed and not fixed under the gate's triage.
- `src/Dino/DinoReader.App/UsageCounter.cs:679` repeat rows now wait up to 2 s behind a pending lookup, so a suspend or kill in that window loses them (reviews/622-2-high.md #2); small, listed and not fixed under the gate's triage.
- `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs:181` `check-audio --live` can exit 0 with a book's text never compared (reviews/622-2-high.md #3); small, listed and not fixed under the gate's triage.
- `.github/scripts/fetch-live-audio-packs.mjs:43` a null `bytes` in the live list makes a good file fail three times (reviews/622-2-high.md #4); small, listed and not fixed under the gate's triage.
- `.github/scripts/fetch-live-audio-packs.mjs:109` the folder argument is not checked, and `check-audio --live` cannot read a custom folder (reviews/622-2-high.md #5); small, listed and not fixed under the gate's triage.
- `.github/scripts/fetch-live-audio-packs.mjs:108` a mistyped `--book` silently fetches every book (reviews/622-2-high.md #6); small, listed and not fixed under the gate's triage.

#### For CLAUDE.md

- `worker/CLAUDE.md` (lift in the index pass): `dino_usage` `double9` = text version and `double10` = pack version, only on the first `premade_audio` fallback row of a session; every other row has 8 doubles, and -1 means "not sent" (Slice 622: docs/plan/slices/622-dino-text-mismatch-old-versions-and-stuck-text-updates.md).
- `tools/CLAUDE.md` (lift in the index pass): to compare every live pack with the text, paid books included, run `.github/scripts/fetch-live-audio-packs.mjs` and then `check-audio --live`. The fetch cache holds paid book files: it stays outside the repo and is deleted after use (Slice 622: docs/plan/slices/622-dino-text-mismatch-old-versions-and-stuck-text-updates.md).

## Not yet verified

- [phone] Item 1: the log line now names each behind book (`<id8> v<installed>><store>`, `BookTextCurrency.NameBehind`, unit tested). Which 4 books are behind and why (two S21 cold starts on a Play build with this change) is not known; no code fix was made.
- [chrome] Item 2: a live `premade_audio` first row with `double9` set, from the first Dino release that contains PR #2678.
- [phone] Item 2: the on-phone fallback itself. S21 on 2026-12-27, debug build `1d4e76098f1e`: `pack-no-ask` causes 4, 2 and 5 pass, no crash or ANR, but the pack was installed before each read, so no fallback and no `fallback versions` line appeared. It needs a scripted state where the pack fetch still fails when the book is read, which does not exist.
- [cloud] Item 2: iOS was not compiled locally.
- Follow-up (live check 2026-12-12): the S21 had Play 1.138.3, which logged "4 book(s)" behind on every launch; after updating it from Play internal to 1.139.1 (versionCode 1139001), two cold starts logged only `[AudioPack] shelf audio en/fa: run starts (launch)` and `nothing to fetch (0 book(s) without a pack)`, no behind-books line. The update (or its first start) cleared the 4; the pre-update list was not captured, so which books and why stays unknown. Next step: read `dino_usage` for the behind-books event by app version (item 4) instead of the S21.

## Out of scope

Users who stay on 1.136.x cannot get app code fixes; asking them to update (an in-app update prompt) is a separate owner decision, not planned here.

## Verification

- Unit tests for the named-books log line and the staged-text apply path; `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `tests/Shared/Shared.Tests`.
- `worker/events.test.mjs` passes with the new fields.
- S21 (Play build after release) and iOS: logcat shows 0 books behind after two cold starts; read the 4 named books with no `text_mismatch`.
- Live query shows the new version fields on `premade_audio` rows from the new build.
