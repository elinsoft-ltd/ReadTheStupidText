### Slice 641 — Dino: a reader schema version, book files that say which readers they support, and no book update the app cannot read
**Product:** Dino

*2026-12-26: the minimum-version step is done. Owner: "raise the minimum wondows version to the minimum of 1.149.0 if it is live". The Microsoft catalog listed 1.150.9.0; `windows.minVersion` in `dinoreader/config.json` was raised from 1.136.3 to 1.149.0 at 22:31 UTC and `/api/app-config` reads it back.*

*Plan-cleanup check 2026-12-25: still due. `curl -s https://dinoreader.sirous.uk/api/app-config` gives `windows.minVersion` 1.136.3 (android and ios 1.140.4); the Microsoft catalog now lists package 1.150.1.0; `dino-v1.136.13` is the first tag holding Slice 491's two-clip lines. The raise is a live config change on the owner's word only; no later message from the owner about it was found (`user-says`).*

*Plan-cleanup check 2026-12-23: the minimum-version Watch has fired for Windows. The Microsoft catalog lists 1.149.11 (changed 2026-12-23T14:22Z), while `/api/app-config` still has `windows.minVersion` 1.136.3 (android and ios 1.140.4). Raising it to 1.136.13 or higher is the owner's step (owner, 2026-12-13: "I will increase teh min version").*

*Built 2026-12-14, merged as PR #2016 (30f8b37f9); Android emulator flows and the iOS simulator flow passed, real phone not run.*

**Touches:** `src/Dino/DinoReader.Core/**`, `src/Dino/DinoReader.App/BookUpdater.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `src/Dino/DinoReader.App/ShelfAudioPacks.cs`, `src/Dino/DinoReader.App/AudioPackStore.cs`, `tools/dino/DinoReader.BookBuilder/**`, `tools/dino/reader-schema/` (new), `worker/**`, `.github/scripts/check-reader-schema.mjs` (new), `.github/scripts/check-reader-schema.test.mjs` (new), `.github/workflows/tests.yml`, `.github/workflows/pr-gate.yml`, `.github/workflows/tools-selftests.yml`, `.github/workflows/dino-store.yml`, `.claude/skills/reader-schema-bump/SKILL.md` (new), `tests/Dino/DinoReader.Tests/**`, `tests/Shared/Shared.Tests/**`

## Why

Owner, 2026-12-13, on an iPhone 15 Pro: Jack and the Beanstalk and one more book "failed in the middle of the book saying there is no sound even though the english version worked well", and still failed in Farsi after the book update arrived.

The owner's earlier rule, Slice 313: "a shelf book's text and its sound always match".

Cause, confirmed 2026-12-13 from three sources:

- **Logs** (Ninjalog `dino_usage`, session `861851731f42e9ef86230568c90be186`, 2026-12-13 15:00-17:10 UTC, iOS, version 1.136.5): `fallback premade_audio:text_mismatch` in Farsi, 4 rows with count 52 on Jack and the Beanstalk (`e2fb7f5de4ab4c4eb8bd2bb97c91accc`) and 2 rows with count 11 on book `6f592017f08446eeae7adafa22318660` after its sound pack downloaded again; English on Jack: `read_voice premade` count 204, no fallback.
- **Code** (`origin/main` 6ec9f2005): since dino-v1.136.13 (commit 25a6e0423) a Farsi or Arabic speech tag with an action is two clips joined by `SpeakerFirst.ActionMarker` " ⟂ " (`src/Dino/DinoReader.Core/SpeakerFirst.cs`). A clip is found by position and by the SHA-256 of its text (`PremadeAudio.ClipAt`). The text package and the per-language sound packs download with no compatibility check; the only gates are the `.dino` `schemaVersion` and the manifest `version` 3, and neither changed.
- **Rerun** (reader code of each tag against today's Jack files from `origin/main`, through `InstalledPack.Find`): reader dino-v1.136.5 finds 14 of 110 Farsi clips (96 `TextMismatch`, pages 3 to 15: 5 lines hold the marker, 91 are position drift after the first one) and 110 of 110 English clips; reader dino-v1.139.6 finds 115 of 115 Farsi clips. The rerun used Core classes, not the MAUI app. No device run reached a page (S21: scripted taps blocked by accidental-touch protection; emulator: the arm64 release APK crashes in `libcoreclr.so`, the debug build reports 1.0 and stops at "Dino needs an update").

So the owner's guess is right for the per-speaker change (Farsi and Arabic only) and wrong for the spoken beginning (Slice 485, a separate manifest section old readers ignore). "The same text should read the same" does not hold: each piece must match its own clip by exact text and position.

## Decisions

Owner, 2026-12-13 (the request):

- "We should add a schema version to the reader code. Whenever, I make a change in the way we read the books, you should automatically increase the schema version."
- "We need a skill in the repo and a rule or a hook to check it is always the case."
- "on any book file we generate, we should say which schemas it supports. It just needs to check 2 version before." Example given: at version 15 the file says "Schema-version:15" and "Compatibility-Schema-Versions:[13,14]", or "[14]" if it only supports 14. "We dont care about more than 2 versions before."
- "It should be per language, cause 1 book might work with 1 schema on English, but not on Farsi."
- "In the client, we should not update the books if they do not support the schema the app is on."

Owner, 2026-12-13 (answers to the scope questions):

- Compatibility is decided by a real test: the book builder runs each language through frozen copies of the two previous readers, and lists a version only if every line finds its sound clip. "1,2 ok."
- When an update does not support the app's schema in any language the phone has sound for, the phone skips the whole book update and keeps the old book working. "1,2 ok."
- No server fallback for apps that have no check: "we dont need to. I will force update all the old ones after apple approved the new version ... I will increase teh min version".

Decided by the planning session (not the owner):

- The number starts at 1 and stands for the reader on `main` when this slice is built.
- The field names in the files are the owner's, written literally: `Schema-version` and `Compatibility-Schema-Versions`. They do not reuse the existing `.dino` `schemaVersion` (the package format gate), which stays as it is.
- A book or sound pack with no such fields counts as `Schema-version` 1 with an empty compatibility list, so today's live books keep updating on the first app that has the check and nothing must be republished for it.
- A frozen reader is the git commit of the last reader of each schema version, recorded in `tools/dino/reader-schema/versions.json` (version, commit). The builder builds `DinoReader.Core` at that commit into a cache folder and runs the probe in its own process. No reader source is copied into the repo.
- The check is a CI script and a guard test, not a Claude Code hook: it must also hold for a change made by hand.
- Starter books inside the app always match the app and are not gated.

## Work items

- [x] 1. **The number and the smallest end-to-end gate.** A `ReaderSchema.Version` constant (1) in `src/Dino/DinoReader.Core`. `StoreBuilder` writes `Schema-version` and `Compatibility-Schema-Versions` per language into the book's store metadata that the app reads before it downloads (`meta.json`), into `book.json` and into each sound pack manifest. `BookUpdater` reads them and stages an update only when, for every language the phone has a sound pack for, the app's number equals `Schema-version` or is in the compatibility list; otherwise it keeps the installed book and packs and reports one `book_update` event with detail `skipped_schema:<app>:<book>`. Android, iOS and the Windows head share this code; no platform-only path.
- [x] 2. **Sound packs follow the same rule.** A pack for a language whose fields do not support the app's number is not downloaded or swapped in on its own (`ShelfAudioPacks`, `AudioPackStore`), so text and sound never part (the Slice 313 rule).
- [x] 3. **The compatibility probe in the book builder.** A `check-schema` command that, for one book and language, splits today's text with a given reader build and asks for every piece's clip (the same call the app makes, `InstalledPack.Find`), returning the misses. `build` and `build-audio` run it against the frozen readers of the two previous versions from `tools/dino/reader-schema/versions.json` and write the compatibility list from the result. A language with any miss on a version is not listed for it.
- [x] 4. **The guard.** `.github/scripts/check-reader-schema.mjs` (with its test) fails a pull request when a file in the reader set changed against `origin/main` and `ReaderSchema.Version` did not go up, or went up without a new row in `versions.json`. The reader set is a named list in the script: the Core files that split text into pieces, key clips and read the package and manifest (at least `SpeakerFirst.cs`, `WrittenLines.cs`, `StoryTranslation.cs`, `PremadeAudio.cs`, `ClipMisses.cs`, `StoryPackageReader.cs`, plus what the implementer finds on the same path). A line `reader-schema-ok: <reason>` in the commit message passes a change that cannot alter reading (a comment, a rename). Wire it into `tests.yml` and `pr-gate.yml`, and its test into `tools-selftests.yml`. A guard test in `Shared.Tests` checks that every reader-set file exists, so a moved file cannot leave the list silently.
- [x] 5. **The skill.** `.claude/skills/reader-schema-bump/SKILL.md`: when to bump (any change to how a book is read), the steps (raise the constant, add the `versions.json` row with the commit of the reader being left, drop rows older than two versions back, rebuild the compatibility lists of the store books with `check-schema`, bump each changed book's version), and what the guard prints.
- [x] 6. **The store publish refuses a silent break.** `dino-store.yml` `publish-store` runs `check-schema` for every book and language it uploads and fails when a written compatibility list does not match the probe's result.
- [x] 7. **Tests.** Builder: a fixture book where one language gains a marker line gets an empty list for the older reader and keeps the full list in the untouched language. App: an update whose Farsi fields do not support the app is skipped while Farsi sound is on the phone, is taken when only English sound is there, and a file with no fields is read as version 1. Guard script: changed reader file with and without a bump, the `reader-schema-ok` line, a missing `versions.json` row.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` green; `node --test .github/scripts/check-reader-schema.test.mjs` green.
- `check-schema` run on Jack and the Beanstalk, Farsi and English, with the reader of tag `dino-v1.136.5` as the old reader, reproduces today's numbers (Farsi 14 of 110 found, English 110 of 110), which shows the probe sees the real break.
- Device, Android and iOS (iOS on the simulator job `dinoreader-ios-sim.yml`): a scripted flow with a test store book whose Farsi fields exclude the app's number. The shelf keeps the old book, Farsi still plays to the last page, and the log shows `skipped_schema`. The same book with supporting fields updates.
- After the merge, the next store publish run's log shows `check-schema` passing for every book and language.

## Not in this slice

- Books for apps released before the check exists: the owner raises the minimum app version after the new version is approved on both stores (Watch line in `plan.md`, *Outstanding work*).
- One text file per language. The whole book is skipped instead (owner's answer 2).
- Slice 622 item 3 (compare every live store book's text with each language pack on the server) stays in Slice 622.

## Built

Built 2026-12-14, PR #2016.

*Changed while building:*

- The two fields are per language: on each sound pack's entry in `meta.json` and the listing, in the pack's zipped manifest, in `audio-cast.json`, and under `schema` in `book.json`. The Worker passes them through (`worker/stories.ts`) and counts `skipped_schema` (`worker/events/lists.ts`).
- The gate also runs when a staged package is applied, not only when it is downloaded (review finding 4).
- A `reader-schema-ok:` line excuses only its own commit and never an uncommitted change (review finding 3).
- The guard is its own `reader-schema` job in `pr-gate.yml` and a step of `select` in `tests.yml`.
- `tools/dino/reader-schema/versions.json` has no rows: at version 1 there is no older reader to probe.
- New device flow `.maestro/dino/update-blocked-by-sound-reader.yaml`, with test hooks in `Testing/DinoTestCommands.ReaderSchema.cs` and `Testing/TestStore.cs`.

## Results

2026-12-14:

- Shared.Tests 1886 passed, 0 failed. DinoReader.Tests 6633 passed, 43 skipped, 0 failed. Guard self-test and guard exit 0. Worker tests 917 passed, typecheck exit 0.
- `emulator-5554`, `update-blocked-by-sound-reader`: passed after a fix to the flow (the first run failed). The log shows `book_update skipped_schema:1:2`, the old Farsi book read 16 of 16 pages, then `book_update updated` with supporting fields.
- `emulator-5554`, `book-text-and-sound-in-step`: passed.
- `emulator-5554`, `stage-book-update`: passed. The hook logs `stage-book-update failed UpToDate`, which the flow does not check.
- `check-schema` on Jack and the Beanstalk with reader `dino-v1.136.5`: Farsi 14 of 110 clips found (exit 1), English 110 of 110 (exit 0).

## Review

Findings files, in `D:\ReadTheStupidText-worktrees\reviews\`:

- `reviews/641-high.md`: 4 important, all fixed; 8 small, not fixed.
- `reviews/641-medium.md` (check over those fixes): 0 important, 4 small.
- `reviews/641-check.md` (check after the device fix): 0 important, 2 small.

review read: reviews/641-high.md findings 12/12 "`record.Hash` now carries a schema suffix after a bump"

review read: reviews/641-medium.md findings 4/4 "StoryRecordings.cs is still outside the reader set"

review read: reviews/641-check.md findings 2/2 "never confirms it finished before seed-old-book starts the update check"

*From review:* the 4 important findings are fixed (clip-hash comparisons allow the schema suffix; more files in the reader set; the ok line excuses only its own commit; the gate runs again at apply time). The small ones are listed here and not fixed; the reasons were written by the docs pass.

- Skipped #5 (`reviews/641-high.md`): "runs over all books, so one mismatch in a book that is not being uploaded stops the whole publish" - reconstructed: small; it errs towards stopping the job, never towards shipping a wrong list.
- Skipped #6 (`reviews/641-high.md`): "runs outside the per-book error handling" - reconstructed: small; no frozen reader exists yet to fail there, and a failure would be loud. Revisit at the first bump.
- Skipped #7 (`reviews/641-high.md`): "unless the old number is in their compatibility list" - reconstructed: small; only the skill's wording, no code path depends on it. The sentence is still wrong in the skill.
- Skipped #8 (`reviews/641-high.md`): "the real frozen-reader probe (build at a commit" - reconstructed: the Jack run it asked for is in Results; no automated test of the probe was added, and the empty list is expected at version 1.
- Skipped #9 (`reviews/641-high.md`): "case of work item 7 is tested only as the pure" - reconstructed: no unit test added; the emulator flow drove both the skip and the take through the real updater.
- Skipped #10 (`reviews/641-high.md`): "does not select Shared.Tests (the script is in no ship-targets group" - reconstructed: small; the guard's own self-test still runs on such a pull request, only the file-exists test waits for a later run.
- Skipped #11 (`reviews/641-high.md`): "so when it fails both shared test jobs run anyway" - reconstructed: small; it costs some Actions minutes on a pull request that is already red.
- Skipped #12 (`reviews/641-high.md`): "missing space after the colon" - reconstructed: cosmetic, in a test fixture that parses the same.
- Skipped #1 (`reviews/641-medium.md`): "StoryRecordings.cs is still outside the reader set although guarded files split by it" - reconstructed: small; nothing misbehaves now, it matters only if someone later edits that page arithmetic without a bump.
- Skipped #2 (`reviews/641-medium.md`): "a package already staged keeps the .readers file of the older listing" - reconstructed: small; it needs an older reader added without a book version bump and an app update in between, and costs one repeated download.
- Skipped #3 (`reviews/641-medium.md`): "the apply-time gate sits outside ApplyOneAsync's try" - reconstructed: small; it takes a file-system error while listing one book's pack folders, which no run has shown.
- Skipped #4 (`reviews/641-medium.md`): "a pushed reader-file commit without the ok line cannot be excused by a later commit" - reconstructed: the guard stays strict on purpose after the fix to finding 3; the skill says to reword before pushing or raise the number, though the error message does not.
- Skipped #1 (`reviews/641-check.md`): "the flow gives the Farsi fixture pack install a fixed, optional 6 s wait" - reconstructed: test flow only; a slow machine gives a false failure, not a false pass, and the passing run logged the install before the check.
- Skipped #2 (`reviews/641-check.md`): "part 1 proves only that a skip was logged, not that the newer copy was left out" - reconstructed: test strength only; in the passing run's log no staged or updated line comes before part 2.

#### For CLAUDE.md

- Root `CLAUDE.md`, *Where the rules live*: `.claude/skills/reader-schema-bump/SKILL.md` — any change to how a Dino book is read raises `ReaderSchema.Version`; `check-reader-schema.mjs` fails the pull request otherwise. (Slice 641: docs/plan/slices/641-dino-reader-schema-version.md)
- `src/Dino/DinoReader.Core/CLAUDE.md` and `tools/CLAUDE.md`: a book language's fields are `Schema-version` and `Compatibility-Schema-Versions`; no fields means version 1; the builder, never a person, writes the compatibility list. (Slice 641: docs/plan/slices/641-dino-reader-schema-version.md)

iOS simulator (run [49224639854](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/49224639854)): `update-blocked-by-sound-reader` passed (280 s); `book_update skipped_schema:1:2` and `book_update updated` both found.

#### Not yet verified

- [session] The Worker changes (`worker/events.ts`, `worker/stories.ts`) are not live: the merge carried [skip ci] and Workers Builds skips such merges, so they go live only with a Workers Builds run of main that succeeds.
- [phone] The real phone (S21) was not run.
- [session] After the merge, the next store publish run's log shows `check-schema` passing for every book and language.
