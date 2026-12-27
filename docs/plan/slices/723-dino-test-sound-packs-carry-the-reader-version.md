### Slice 723 — Dino: the test sound packs carry the app's reader version

**Product:** Dino

*Built 2026-12-25, merged as PR #2530 (c7b401a27); the five flows passed on the emulator, not run on the S21.*

**Untried:** none

**Analytics:** none: only Debug test hooks and scripted flows change, nothing a user sees.

**Touches:** `src/Dino/DinoReader.App/Testing/TestStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.ReaderSchema.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/FixturePackSchema.cs` (new) (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/FixturePackSchemaTests.cs` (new) (over 20 lines), `.maestro/dino/update-blocked-by-sound-reader.yaml` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.PackNoAsk.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.maestro/dino/reading-sound-getting.yaml` (under 20 lines)

**Migrations:** none

*Read at the claim (2026-12-25, `origin/main`):* since Slice 720 E2, `install-audio-pack` already gives its pack `Schema = ThisReader` (defined in `DinoTestCommands.PackNoAsk.cs`, pinned by `ReaderSchemaTests.InstallAudioPackHook_NamesThisAppsReader`), so the second bullet under *What the code shows* no longer holds. `FixtureListing` still has no `Schema`. The last two Touches paths were added for this: `ThisReader` takes its value from `FixturePackSchema`, and that test follows.

**Why.** The scripted flows that check a book's sound use made-up sound packs. Those packs do not say which reader they were built for, so the app counts them as reader 1. The app's reader is 2 since Slice 695 (commit b9f76a17e, 2026-12-22), so it refuses them, and flows that need one fail although the app is fine.

**What was seen.** `reading-sound-retry-on-open` failed twice on the S21 on 2026-12-24 (dev app, build of commit 05a6bee), both times because `ReadingSoundNote` never showed. The phone's log says `nothing to fetch (3 book(s) without a pack)`. Logs: `D:/ReadTheStupidText-worktrees/reviews/s717b-s21-run.log`, `s717b-s21-run2.log`, `s717b-s21-reading-sound.logcat.txt`, `s717b-s21-reading-sound-run2.logcat.txt`. The flow last passed on 2026-12-06/07.

Device run (2026-12-25, emulator) found two scripted-flow faults, fixed here: `update-blocked-by-sound-reader` expected `[BookUpdate] book_update skipped_schema:`, which the runner's matcher refuses when a digit follows (the log has `skipped_schema:2:3`), so the marker is now `[BookUpdate] book_update skipped_schema`; `reading-sound-getting` used `test-store mode=slow`, whose download (about 3 s) ended before the page computed its sound state (only `kind=None` logged), so it now uses `mode=stall` and the last step's switch to `off` lets the download finish in slow chunks.

**What the code shows** (read 2026-12-24). The cause is likely, not proven: no run on a fixed build yet, and none on a build of `main`.
*Confirmed 2026-12-25:* `reading-sound-retry-on-open` passed on the fixed build (emulator); its pack repair logged `Failed`, then `Ok`, not `nothing to fetch`.
- `TestStore.FixtureListing` makes an `AudioPackInfo` with no `Schema`, so it is `BookSchema.Original` (reader 1). `StoreItem.AudioIn` offers a pack only when `Schema.Supports()`.
- The hook `install-audio-pack` (`DinoTestCommands.InstallAudioPackAsync`) makes its pack the same way, and `AudioPackStore.InstallAsync` answers `NotFound` for a pack the reader does not support. So the 13 flows that use this hook likely fail too; none of them was run.
- `update-blocked-by-sound-reader` uses reader 2 as "newer than the app" and expects `skipped_schema:1:2`. The app is at 2 now, so the flow no longer checks what it says.

**Work items:**
1. [x] One place, `FixturePackSchema`, gives the made-up packs the app's own reader version (`ReaderSchema.Version`). `FixtureListing` and `install-audio-pack` both use it. A pack listed with `store-pack-schema` keeps the version the flow asked for.
2. [x] A unit test: a made-up pack is supported by the current reader, with no literal number in the hooks, so the next raise cannot break it.
3. [x] `update-blocked-by-sound-reader`: the "newer" reader number stays newer than the app after every raise, without editing the flow; its header and expected log lines match.
4. [x] `reader-schema-bump` skill: after raising the number, run one flow with a made-up pack (`reading-sound-getting`).

**Verification**
- [x] The unit test of item 2 fails with the packs as they are today and passes after the fix.
  On 428dc3357 with `origin/main`'s `TestStore.cs`, `FixtureListing_TakesItsSchemaFromFixturePackSchema` failed (14 of 15 passed). Restored: 33 of 34; the one failure, `Book_GetsTheFieldsOfEveryLanguageWithAPack`, was because the scratch copy had no `content/dino`.
- [x] `[phone]` S21 or emulator, dev app only: `reading-sound-retry-on-open`, `reading-sound-getting`, `reading-sound-failed-404`, `premade-audio-plays` and `update-blocked-by-sound-reader` pass. If `reading-sound-retry-on-open` still fails, the cause above is wrong: read its log and correct this file.
  Run 2026-12-25 on the emulator (x86_64, dev app, build key 9e6cd88ae577), not the S21. First run: `reading-sound-retry-on-open` PASS 154.6 s, `reading-sound-failed-404` PASS 191.7 s, `premade-audio-plays` PASS 79.9 s (`D:/ReadTheStupidText-worktrees/reviews/s723-emu-run.log`). After the two flow fixes: `reading-sound-getting` PASS 116.8 s and `update-blocked-by-sound-reader` PASS 268.1 s, with `skipped_schema:2:3`, `staged:35:36`, `updated:35:36` (`s723-rerun-reading-sound-getting.log`, `s723-rerun-update-blocked.log` in the same folder).

*Changed while building:*
- `FixturePackSchema` (new) gives the made-up packs the app's reader; `FixtureListing` and `ThisReader` use it.
- `store-pack-schema` takes `schema=newer` / `compatible=current`, and `update-blocked-by-sound-reader` uses those words.
- The `reader-schema-bump` skill says to run `reading-sound-getting` after a raise.
- The new test class is listed in `.claude/test-map.json`.
- The two flow fixes after the device run are described above.

*From review:* no important finding in three passes; no findings skipped. The small ones are listed below. `s723-high.md` #2 (no recorded evidence that the unit test failed before the fix) is answered by the run recorded under Verification.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s723-high.md` findings 3/3 "no longer pins the two numbers (app:book)"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s723-medium.md` findings 0/0 "No findings. /code-review not tried; reviewed by reading."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s723-medium2.md` findings 1/1 "The runner's log wait is 40 s by default"

#### Small review findings (not fixed)
- 3 lines, moved to docs/plan/small-findings.md

#### Not yet verified
- `[phone]` The five flows under Verification were not run on the S21 (emulator only).
- `[phone]` The other flows that use `install-audio-pack` were not run.
- `[cloud]` `update-blocked-by-sound-reader` had no iOS run.
- Live check 2026-12-25 (S21, Debug build of 4614b38, source-equal): `premade-audio-plays` passed; `reading-sound-getting` failed (missing `pack repair ... v1: Ok`, capture ended about 8 s after the 30 s stall was turned off: likely flow timing, not proven); `retry-on-open`, `failed-404` and `update-blocked-by-sound-reader` not reached. Follow-up: rerun the failed flow and lengthen its last wait if it is timing.
- Live check 2026-12-26 (iPhone simulator run [51847574008](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51847574008), b4fc7d534): `update-blocked-by-sound-reader` failed; its last step logged is "Simulator device failed to open dino-test://skip-first-run?lang=en." (a flow or simulator fault is likely, not proven). Follow-up: make the flow's iOS first-run skip work and run it again.
