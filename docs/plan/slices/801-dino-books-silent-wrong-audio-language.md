### Slice 801 — Dino: the audio pack language always matches the language the book opens in
**Product:** Dino

*In progress (2027-01-01). The app part may be built once the emulator reproduction is recorded below. Nothing live (store list, packs, workflows) changes in this slice.*

**Analytics:** a book kept closed, or opened without sound, with the reading language, the reason (hidden by this app's reader version is its own reason, not `no_pack`), which pack languages the phone holds, and how the wait ended (sound arrived, failed, or the person left).

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/ShelfArrivals.cs` (over 20 lines), `src/Dino/DinoReader.Core/PackExpectation.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (over 20 lines), `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), every other way into a read found below, `worker/events.ts` (under 20 lines), Dino tests and strings.

**Owner's answers (2027-01-01), to four scope questions:** "1-ok 2- what do you mean? it should not open it should be disabled if the full download is not finished for it. we even have a fucking design for it. why it was not the fucking case? 3 and 4 ok"

**Decisions from those answers** (the session's wording):

1. The pack language always matches the language the book opens in: every book, Android, iOS and Windows, also after a language change.
2. A store book whose sound in the reading language is not on the phone stays closed, whatever the reason: still coming, failed, offline, or hidden from this app version. The proposal to open it and wait inside was rejected. The existing design rules: Slice 596 ("A book is ready when its pictures and its main-language sound are in"; dark cover; a tap only shakes). Every other way into a read follows the same rule. A book already on the phone with an older working pack stays open; an own book with no store pack is not affected. When the sound exists only for a newer app, the cover says so and leads to the update (the nearest drawn state if the design has none, noted here).
3. Phones already in this state repair themselves at the next start or shelf show.
4. Analytics as in the line above.

The live store list (ways out below) is a separate decision, still with the owner.

**Owner's words (2027-01-01):** "Bug: Dino, Android. A German user's books open in German but play silently, because the app downloads the English audio pack." ... "State the confirmed cause, with file and line, before changing anything. If you cannot reproduce it, say so and stop. Do not ship a guess." Done when: "The audio pack language always matches the" (the message was cut off here; read as: the language the book opens in).

#### Evidence (Ninjalog, index `dino_usage`, 2026-12-31 21:27 to 2027-01-01 00:01 UTC, as the owner gave it)

- One phone, inferred: Android 17, country DE, `uiLang=de`, 1.150.18, fresh install; `intro_step story_languages:skipped`.
- 10 opens of the four free books, each `language=de` and `premade_audio:no_pack`; every `audio_pack_download` is `language=en` and `done`; no German pack at later launches either.

#### Part A: the store list offers the new packs to older apps (goes first)

**Owner (2027-01-01).** Question: "mark the new sound files as fine for the older app versions, and publish that to the live book store once the tests pass." Answer, verbatim: "yes". Covered: that listing change and one `dino-store.yml` run to publish it. Not covered: any app store submission, a forced update, cancelling a publish run that is going.

**Touches, part A:** `tools/dino/DinoReader.BookBuilder/FrozenReader.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/ReaderCompatibility.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/CheckSchema.cs` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Program.cs` (under 20 lines), `tools/dino/reader-schema/versions.json` (under 5 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `tests/Dino/DinoReader.Tests/FrozenReaderSpokenTests.cs` (over 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 5 lines)

- [x] **A1.** Readers 1 (up to 1.149.10; the app minimum is 1.140.4 Android and iOS, 1.149.0 Windows), 2 (1.149.11 to 1.150.18) and 3 (1.152.0 to 1.152.5) are each probed with their frozen reader. A reader is listed for a pack when it finds the clip of every **story sentence**; only the spoken title and ending lines may be missed. A reader that misses a story sentence is not listed for that pack. `check-schema` holds the same rule.
- [x] **A2.** The listing change goes out by re-sending `meta.json` only: no zip, track or package is uploaded again for it, no pack version changes, no committed pack record is rewritten. A full publish run writes the same lists, so it never reverts them.
- [x] **A3.** The refresh covers every book and language whose live pack lacks a reader it may have, including books not yet republished for reader 4, and runs before the book loop so it does not wait behind hours of zips. A live pack whose version is not the committed record's is listed only when the manifest inside the live zip holds the same clips as the committed one.
- [x] **A4.** Read at tags `dino-v1.149.10`, `dino-v1.150.18` and `dino-v1.152.5` and written here: the app takes the two fields from the store listing, not from inside the zip; a missing spoken line is skipped silently and the book reads on; a phone with the older pack can take the new one (it then no longer has the two spoken lines).
  - **The fields come from the listing** (`src/Dino/DinoReader.Core/StoreCatalog.cs:265-271` at 1.149.10, `:296-302` at 1.150.18, `:313-319` at 1.152.5); the download is refused on that same listed value (`src/Dino/DinoReader.App/AudioPackStore.cs:688` at 1.149.10, `:751` at the other two). The manifest inside the zip is read only by `PremadeAudio.Parse` (`AudioPackStore.cs:412` and `:1079` at 1.149.10; `:445`, `:1204` and `:1391` at the other two), which reads version, language, entries and spoken lines and no reader field.
  - **A missing spoken line is left out:** `SpokenClipAt` gives null when the words differ (`PremadeAudio.cs:54`, all three), `SegmentOf` then gives no segment (`src/Dino/DinoReader.App/Reading/SpokenTitleAndEnding.cs:34-39` at 1.149.10, `:38-43` at the other two) and `Surround` leaves the line out of the read (`:49`, `:70`). The line has its own log ("missing, skipped") and is not counted as a silent piece (`StoryVoicing.cs:81-82`, `:120-121`). When page 1 or the last page is a family recording the same null ends that step (`Reading/ReadingSession.Lines.cs:59-63`, `:73-77`, from 1.150.18).
  - **A fresh install is not refused by the text check:** `PackFit.Fits` compares story pieces only, never the spoken section (`src/Dino/DinoReader.Core/PackFit.cs:39-48` at 1.150.18 and 1.152.5; 1.149.10 has no such check).
  - **A phone with the older pack takes the new one:** a listed pack with a higher version is fetched (`src/Dino/DinoReader.Core/ShelfAudioPlan.cs:88` at 1.149.10, `:99` at the other two) once the book's text is not behind; the two spoken lines are then silent there.
  - **Probed (2027-01-01, `check-schema --verdict`, 29 books, 638 committed packs):** readers 2 and 3 find every story sentence of all 638; reader 1 of 599. Reader 1 misses whole stories in Hindi (all 29 books) and in Arabic and Farsi of `red-riding-hood`, `jack-and-the-beanstalk`, `freddy-and-the-slipper`, `fox-and-crow` and `emperors-new-clothes`; those 39 packs are not listed for it.
- [x] **A5.** After the run: the live list read back per reader and language, and 1.150.18 on the emulator (fresh install, German, Continue with no pick, a free book) plays German.
  - **Live (run 53120397061, head `ced3ba1d1`, listing step done 09:57Z):** readers 2 and 3 hide no pack; reader 1 hides 39 (`hi` 29, `ar` 5, `fa` 5).
  - **Emulator (Debug x86_64 of tag `dino-v1.150.18`, not the store APK; heard by the player log, not by ear):** fresh install passed (German pack installed 10:05:58Z, first German clip 10:06:50). Phone already silent (substitute: German pack deleted and the old list put back as the cache): an app restart alone fetched the pack (10:08:24 to 10:08:26) and it played on open. Removing the book and getting it again was not run. Offline, the old cached list stays until a launch with internet.

**Review of part A** (`D:/ReadTheStupidText-worktrees/reviews/s801-high.md`): no important finding. Small, not fixed: a book reader 1 cannot load would stop all publishing; a stale committed record could list readers on an unread live zip; `meta.json` is not read again before the write (only a manual upload could race it); the refresh skips the audio verdict; `upload-store-story.ps1` drops the older-app lists until the next `dino-store` run; the public log prints the title and ending line templates.

#### Part C: a publish can never again hide a sound language from an app still allowed

A guard that fails a publish which would hide a language from a reader version `app-config` still allows. Without it, the next reader raise can repeat this bug for reader 1.

**Touches, part C:** `.github/scripts/check-hidden-packs.mjs` and its test (new), `tools/dino/reader-schema/hidden-packs.json` (new), `.github/scripts/check-hidden-packs.live.json` (new, test data), `.github/scripts/publish-store-books.mjs` (under 20 lines, exports only), `.github/workflows/dino-store.yml` (under 20 lines), `.github/workflows/tools-selftests.yml` (over 20 lines), `.claude/test-map.json` (under 5 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 10 lines), `.github/scripts/test-map-selftests.test.mjs` (1 line: a cited line number in `tools-selftests.yml` moved), `tools/dino/upload-store-story.ps1` (under 20 lines)

**Analytics:** none: a publish and pull request check, nothing a user sees changes.

- [x] **C1.** For every book and language about to be published, the check works out which readers the live pack is offered to and which the new listing offers, and fails before anything is uploaded when a reader `app-config` still allows would not get a language. The allowed minimum is the live `app-config` `minVersion` per platform, mapped to readers as in part A (reader 1 up to 1.149.10, 2 from 1.149.11, 3 from 1.152.0, then the current one). An unreadable config, live list or verdict fails the check.
- [x] **C2.** Languages hidden today because that reader misses story sentences (reader 1: `hi` on 29 books, `ar` and `fa` on 5) are listed in a tracked file with the reason. A new one must be added there on purpose.
- [x] **C3.** The same check runs on a pull request that changes book content or the reader schema.
- [x] **C4.** The error names the book, language, reader and app versions in plain words.
- [x] **C5.** Tests: a replay of the 2026-12-31 change (`de`, `fr`, `it`, `pl`, `pt` listed without older readers) fails; today's live catalogue passes.
- [x] **C6.** A git read of a version tag that fails (or a `ReaderSchema.cs` that is there but has no readable version) stops the check with a clear error; only a tag that does not hold the file is reader 1. Tested.
- [x] **C7.** (`-CheckOnly` on the PC 2027-01-01, `red-riding-hood`: exit 0 and `meta.json` unchanged; with `de` removed, exit 1) The hand upload `tools/dino/upload-store-story.ps1` runs the same check before anything is sent or deleted, on the `meta.json` it is about to send (the older readers of the verdict written into it, as the publisher does). Proof: a test, and a `-CheckOnly` dry run on the PC.

- Built (PR #2966): `.github/scripts/check-hidden-packs.mjs`, exceptions in `tools/dino/reader-schema/hidden-packs.json`; runs in `dino-store.yml` right after `check-schema` (before any upload) and in the `hidden-packs` job of `tools-selftests.yml`. Readers of the allowed versions come from the `dino-v*` git tags (2 is 1.149.11 to 1.151.0).
- Checked 2027-01-01: the `hidden-packs` job passed on the PR (14m57s); on the PC with a real verdict of the committed books it passes, and with `de`, `fr`, `it`, `pl`, `pt` stripped of older readers it fails.
- Not yet verified: a real `dino-store` run with the new step (the next run after merge does it).
- *From review:* part C (`D:/ReadTheStupidText-worktrees/reviews/s801c-high.md`): no important finding; the small findings not closed by C6 and C7 are in `docs/plan/small-findings.md`.
- To lift later: none (the rule is in `.claude/skills/reader-schema-bump/SKILL.md`).

#### Part B: the app keeps a book closed until its sound is on the phone

- [ ] Reproduce on an Android emulator (1.150.18, German, Continue with no pick, free book, open).
- [ ] Cause with file:line, written below.
- [ ] Fix per the four decisions, on Android, iOS and Windows, with every way into a read listed here (`PackWait.ReadWithoutPack`, playlists, continue reading, deep links, a language change with the book already on the shelf, and any other).
- [ ] Tests that fail before the fix; analytics; device flows on Android, the iOS simulator and the Windows VM; before and after.

#### Cause

Confirmed from the code at tag `dino-v1.150.18`, the live store list and the app's own events (read 2027-01-01). Emulator run: see *Reproduction*.

**The app does not pick the wrong language.** It asks for German, the store list holds no German pack for its reader number, so it asks for nothing and logs nothing; the English it downloads is the book's own language, added when a book is opened.

- 1.150.18 is reader 2 (`src/Dino/DinoReader.Core/ReaderSchema.cs:12`); it takes a pack only when the pack is reader 2 or lists 2 as compatible (`:42`, `StoreCatalog.cs:92-93`).
- Slice 782 raised the reader to 3 and republished the packs (30 to 31 December). The packs of `de`, `fr`, `it`, `pl`, `pt` list no older reader, on purpose, so that "an app without this change keeps the pack it has" (Slice 782, item 3). The store serves only the newest pack, so an install with no pack yet gets none.
- Download: `AudioPackDue.cs:10-15` asks for the family's languages (`de`); the store has none for reader 2, so nothing is wanted. Opening a book also asks for the book's own language, `en` (`OpenedBookAudio.cs`, `ShelfAudioPacks.cs:132`), which reader 2 may read: every `audio_pack_download` is `en`.
- No fetch on open: `PackExpectation.cs:31` says no pack is expected, so the repair never runs, at this or any later launch.
- German text comes from the book's own translation, not from a pack, so the book opens in German and is silent.
- No change in these paths between 1.150.9 and 1.150.18 causes it; the store changed. Skipping the story-languages page has no part in it (the events hold no `story_languages` skip row either; only the page's "shown").

**Who is affected (live list, 2027-01-01):**

| App reader | Missing sound |
| --- | --- |
| 2 (1.150.x and older) with no pack on the phone yet | `de`, `fr`, `it`, `pl`, `pt` on all 29 books; also `fi`, `ro`, `ru`, `uk` on 13 (among them the free Gingerbread Man) |
| 3 (1.152.0 to 1.152.5) | `fi`, `ro`, `ru`, `uk` on those 13 |
| 4 (1.152.6) | every language on 16 books not yet republished (publish run 53098138804 still going) |

Every `release-dino.yml` run since 31 December failed at `schema-packs-gate`, so nothing newer than the 1.150 line was sent on to testers outside the team or to store review; what the public stores serve was not read.

The iOS Polish `no_pack` session (1.149.13) is the same rule.

**Ways out (for the owner; none built).** An app change cannot help phones that keep 1.150.18.

1. The store lists the new packs of the nine languages as readable by reader 2 (a `meta.json`-only publish). By the code an old app would then play every line but the spoken "story of" lines, which it passes over. Not tried; `check-schema` refuses such a listing today.
2. The store serves the old packs to old readers beside the new ones (needs the Worker to know the app's reader; the released app does not send it).
3. Get the newer app out and force the update (the owner's rule of 2026-12-13: no server fallback for old readers).

**For the app whatever is chosen:** a pack hidden because it is too new should log its own reason (not `no_pack`) and tell the parent to update.

#### Reproduction (2027-01-01, reproduced)

Debug x86_64 build of tag `dino-v1.150.18` (the released APK is arm64-only and crashed under translation on the emulator), AVD API 36, `de-DE`. Fresh install, story languages: Continue with no pick (`dino.story.sides` empty, language `de`), "Die drei kleinen Schweinchen": German text, "Dieser Teil hat keinen Ton", `premade_audio no_pack`; the only pack installed is `en`, also after force-stop, relaunch and reopen (`shelf audio de: nothing to fetch`). The live list's 29 `de` packs were all reader 3 with no older reader listed. No analytics sent (Debug).
