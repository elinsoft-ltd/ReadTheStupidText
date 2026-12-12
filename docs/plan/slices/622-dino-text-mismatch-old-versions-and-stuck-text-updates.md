### Slice 622 — Dino: pre-made voice that does not match the book's text on old app versions, and text updates that stay "behind"
**Product:** Dino

*Planned 2026-12-12 (decided by the session that investigated the owner's question; investigation first).*

**Kind:** investigation

**Touches:** `src/Dino/DinoReader.App/BookUpdater.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `src/Dino/DinoReader.App/Reading/ReadingSession.Premade.cs`, `src/Dino/DinoReader.Core/ClipMisses.cs`, `src/Dino/DinoReader.Core/AudioPackUsage.cs`, `src/Dino/DinoReader.Core/PremadeAudio.cs`, `worker/events/batch.ts`, `worker/events.test.mjs`, `tests/Dino/DinoReader.Tests/**`, `tests/Shared/Shared.Tests/**`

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

- [ ] 1. Name the books in the "older text than the store, their packs wait" log line (`ShelfAudioPacks.cs` ~622), then on the S21 Play build find which 4 books they are and why their staged text does not apply across cold starts (two cold starts, check `StagedBookUpdates` and the 7-day `BookUpdater` throttle). Fix the cause so a behind book reaches the store's text within one cold start after the check. Android and iOS.
- [x] 2. Add the on-device text version and the pack version to the `premade_audio` fallback event (Worker `worker/events/batch.ts` accepts and stores them; `worker/events.test.mjs` updated), so analytics can tell stale text from a stale pack.
- [ ] 3. Compare every store book's current text with each language pack on the server (extend `check-audio` or a one-off run), including the 2 unconfirmed fa pieces of Gingerbread Man; any real mismatch gets its pack rebuilt.
- [ ] 4. Re-query `premade_audio:text_mismatch` by app version after item 1 ships; if any appears on 1.137.3 or later, treat it as a new cause in this slice.

## Not yet verified

- Item 1: the log line now names each behind book (`<id8> v<installed>><store>`, `BookTextCurrency.NameBehind`, unit tested). No code cause of a book staying behind across cold starts could be shown by reading `BookUpdater.cs` / `StagedBookUpdates.cs`, so no fix was made; which 4 books are behind and why needs the S21 look (two cold starts).
- Item 2: the app side (`UsageEvent.TextVersion` / `PackVersion`, sent on the first `premade_audio` fallback row of a read) is not compiled here (no MAUI workload in the cloud session); the Worker side and its tests pass. Live rows from a new build are not checked.
- Items 3 and 4 not started (server comparison, live query).

## Out of scope

Users who stay on 1.136.x cannot get app code fixes; asking them to update (an in-app update prompt) is a separate owner decision, not planned here.

## Verification

- Unit tests for the named-books log line and the staged-text apply path; `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `tests/Shared/Shared.Tests`.
- `worker/events.test.mjs` passes with the new fields.
- S21 (Play build after release) and iOS: logcat shows 0 books behind after two cold starts; read the 4 named books with no `text_mismatch`.
- Live query shows the new version fields on `premade_audio` rows from the new build.
