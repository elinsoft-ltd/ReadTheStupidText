# Slice 591 — Dino: one `book_update` `failed:17:18` in production
**Product:** Dino

*Planned 2026-12-09 (found by the iOS production check of the open `[owner]` lines; Slice 313's line "book text and sound update" ran in production and had one failure).*

**Touches:** `src/Dino/DinoReader.App/BookUpdater.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `worker/*` (only if the cause is there), `tests/Dino/DinoReader.Tests/*`

## Why

Read live on 2026-12-09 (Analytics Engine `dino_usage`, production dataset): `book_update` has 115 rows in 29 sessions, 11 countries (2026-11-22..2026-12-09): staged 55, updated 59, failed 1. The failed row is `failed:17:18`, French UI, shelf screen, 1.136.5. One failure in 115, no crash. The `book_update` event is written in `BookUpdater.cs` (the count class near line 624, Slice 313: docs/plan/slices/313-dino-book-text-and-sound-in-step.md).

## Work items

- [ ] 1. Decode what `17:18` means (grep `book_update` in `src/` and `worker/`; the result, from-version and to-version fields).
- [ ] 2. Find that session's Ninjalog log (French UI, 1.136.5, shelf).
- [ ] 3. Fix it if it is a real bug; otherwise record here why it is expected.
- [ ] 4. Add a test for the decoded case.
