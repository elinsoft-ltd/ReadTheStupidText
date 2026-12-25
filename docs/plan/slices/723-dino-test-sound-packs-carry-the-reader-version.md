### Slice 723 — Dino: the test sound packs carry the app's reader version

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: only Debug test hooks and scripted flows change, nothing a user sees.

**Touches:** `src/Dino/DinoReader.App/Testing/TestStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.ReaderSchema.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/FixturePackSchema.cs` (new) (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/FixturePackSchemaTests.cs` (new) (over 20 lines), `.maestro/dino/update-blocked-by-sound-reader.yaml` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.PackNoAsk.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.maestro/dino/reading-sound-getting.yaml` (under 20 lines)

**Migrations:** none

*Read at the claim (2026-12-25, `origin/main`):* since Slice 720 E2, `install-audio-pack` already gives its pack `Schema = ThisReader` (defined in `DinoTestCommands.PackNoAsk.cs`, pinned by `ReaderSchemaTests.InstallAudioPackHook_NamesThisAppsReader`), so the second bullet under *What the code shows* no longer holds. `FixtureListing` still has no `Schema`. The last two Touches paths were added for this: `ThisReader` takes its value from `FixturePackSchema`, and that test follows.

**Why.** The scripted flows that check a book's sound use made-up sound packs. Those packs do not say which reader they were built for, so the app counts them as reader 1. The app's reader is 2 since Slice 695 (commit b9f76a17e, 2026-12-22), so it refuses them, and flows that need one fail although the app is fine.

**What was seen.** `reading-sound-retry-on-open` failed twice on the S21 on 2026-12-24 (dev app, build of commit 05a6bee), both times because `ReadingSoundNote` never showed. The phone's log says `nothing to fetch (3 book(s) without a pack)`. Logs: `D:/ReadTheStupidText-worktrees/reviews/s717b-s21-run.log`, `s717b-s21-run2.log`, `s717b-s21-reading-sound.logcat.txt`, `s717b-s21-reading-sound-run2.logcat.txt`. The flow last passed on 2026-12-06/07.

Device run (2026-12-25, emulator) found two scripted-flow faults, fixed here: `update-blocked-by-sound-reader` expected `[BookUpdate] book_update skipped_schema:`, which the runner's matcher refuses when a digit follows (the log has `skipped_schema:2:3`), so the marker is now `[BookUpdate] book_update skipped_schema`; `reading-sound-getting` used `test-store mode=slow`, whose download (about 3 s) ended before the page computed its sound state (only `kind=None` logged), so it now uses `mode=stall` and the last step's switch to `off` lets the download finish in slow chunks.

**What the code shows** (read 2026-12-24). The cause is likely, not proven: no run on a fixed build yet, and none on a build of `main`.
- `TestStore.FixtureListing` makes an `AudioPackInfo` with no `Schema`, so it is `BookSchema.Original` (reader 1). `StoreItem.AudioIn` offers a pack only when `Schema.Supports()`.
- The hook `install-audio-pack` (`DinoTestCommands.InstallAudioPackAsync`) makes its pack the same way, and `AudioPackStore.InstallAsync` answers `NotFound` for a pack the reader does not support. So the 13 flows that use this hook likely fail too; none of them was run.
- `update-blocked-by-sound-reader` uses reader 2 as "newer than the app" and expects `skipped_schema:1:2`. The app is at 2 now, so the flow no longer checks what it says.

**Work items:**
1. [x] One place, `FixturePackSchema`, gives the made-up packs the app's own reader version (`ReaderSchema.Version`). `FixtureListing` and `install-audio-pack` both use it. A pack listed with `store-pack-schema` keeps the version the flow asked for.
2. [x] A unit test: a made-up pack is supported by the current reader, with no literal number in the hooks, so the next raise cannot break it.
3. [x] `update-blocked-by-sound-reader`: the "newer" reader number stays newer than the app after every raise, without editing the flow; its header and expected log lines match.
4. [x] `reader-schema-bump` skill: after raising the number, run one flow with a made-up pack (`reading-sound-getting`).

**Verification**
- [ ] The unit test of item 2 fails with the packs as they are today and passes after the fix.
- [ ] `[phone]` S21 or emulator, dev app only: `reading-sound-retry-on-open`, `reading-sound-getting`, `reading-sound-failed-404`, `premade-audio-plays` and `update-blocked-by-sound-reader` pass. If `reading-sound-retry-on-open` still fails, the cause above is wrong: read its log and correct this file.
