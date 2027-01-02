### Slice 801 — Dino: the audio pack language always matches the language the book opens in
**Product:** Dino

*Built (2027-01-01), all parts merged: part A as PR #2959 (ced3ba1d1) and #2965 (992da95ca), its store list live; part C as PR #2966 (d97cf2b7f) and #2969 (72751df76); part B as PR #2962 (c4dcd5ca4). Part B is not released yet (it waits for the driver's next batched release). Open checks are in `docs/plan/unverified.md`.*

**Analytics:** a book kept closed, or opened without sound, with the reading language, the reason (hidden by this app's reader version is its own reason, not `no_pack`), which pack languages the phone holds, and how the wait ended (sound arrived, failed, or the person left).

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/ShelfArrivals.cs` (over 20 lines), `src/Dino/DinoReader.Core/PackExpectation.cs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (over 20 lines), `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), `src/Dino/DinoReader.Core/PackWait.cs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryActions.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryVoicing.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/PlaylistReading.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs` (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.claude/test-map.json` (generated), `src/Dino/DinoReader.Core/BookDoor*.cs` (new, over 20 lines: the closed-book rule), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/UpdatePage.cs` (under 20 lines), `src/Dino/DinoReader.Core/AudioPackUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/ClipMisses.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/OpenBookDoorPlan.cs` (new), `src/Dino/DinoReader.App/Testing/OpenBookRequestHook.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs` (under 5 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 5 lines), `worker/events.test.mjs`, `docs/analytics/dino-voice-queries.md` (under 20 lines), `PRIVACY.md`, `STORE.md`, `site/dino/privacy.html`, `.maestro/dino/closed-book-*.yaml` (new), `.maestro/dino/reading-sound-*.yaml`, `.maestro/dino/silent-piece-beat*.yaml`, `.maestro/dino/record-*.yaml`, `.maestro/dino/read-long-lock.yaml`, `.maestro/dino/read-while-locked.yaml`, `.maestro/dino/read-aloud-card-pause.yaml`, `.maestro/dino/ios-read-back-reread-background.yaml`, `.maestro/dino/playlists-reading-lock.yaml`, `.maestro/dino/playlists-lock-screen-card.yaml`, `tests/Dino/DinoReader.Tests/BookDoor*Tests.cs` (new), `tests/Dino/DinoReader.Tests/OpenBookDoorPlanTests.cs` (new), `tests/Dino/DinoReader.Tests/AudioPack*Tests.cs`, `tests/Dino/DinoReader.Tests/ShelfArrivalsTests.cs`, Dino and worker tests and strings, `src/Dino/DinoReader.Core/BookAskThrottle.cs` (new), `src/Dino/DinoReader.App/PackRepair.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 5 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (under 5 lines), `src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs` (under 20 lines), `src/Dino/DinoReader.App/Playlists/PlaylistEditor.cs` (under 5 lines), `src/Dino/DinoReader.Core/Playlists/Playlist.cs` (under 20 lines), `src/Dino/DinoReader.Core/Playlists/PlaylistRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/SavedListMemory.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/BookAskThrottleTests.cs` (new), `tests/Dino/DinoReader.Tests/PlaylistRulesTests.cs`, `tests/Dino/DinoReader.Tests/SavedListMemoryTests.cs`, `.github/scripts/dino-own-tests.mjs` (under 20 lines), `.github/scripts/dino-own-tests.test.mjs` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tests/Dino/DinoReader.Tests/AuthoredVoiceTests.cs` (under 5 lines).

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

- [x] **B1.** Reproduce on an Android emulator (1.150.18, German, Continue with no pick, free book, open): *Reproduction* below.
- [x] **B2.** Cause with file:line, written below.
- [x] **B3.** Fix per the four decisions, on Android, iOS and Windows, as *How part B is built* says. *(batch 2: every way in below is built. The Android and Windows heads compile; iOS is shared code read through, not compiled here.)*
- [x] **B4.** Tests that fail before the fix, and the analytics. *(batch 1: `BookDoorTests`, `BookDoorUsageTests`, `BookDoorWiringTests`, new cases in `AudioPackWaitTests` and `ShelfArrivalsTests`, the Worker test in `worker/events.test.mjs`; event `book_closed`. batch 2: a read that goes on without sound logs `newer_app` or `delisted` (`AudioPackUsage.WhyNoPack`, used by `StoryVoicing`), with cases in `AudioPackUsageTests` and the Worker test.)*
- [x] **B5.** Device flows on Android, the iOS simulator and the Windows VM, before and after. *(The runs are listed below; what was not reached or did not pass is under *Not yet verified*. Flows for Android and iOS in `.maestro/dino/`: `closed-book-coming`, `closed-book-failed`, `closed-book-offline`, `closed-book-newer-app` (the Debug test store now lists what the `store-pack-schema ... schema=newer` hook staged), `closed-book-language-wait`. Changed to the new behaviour: `reading-sound-getting`, `reading-sound-failed-404`, `reading-sound-retry-on-open`, `reading-sound-no-internet`, `silent-piece-beat`, `silent-piece-beat-lock`. No new Windows VM check for a closed book: the Release test package has only the `open-book.request` hook, which cannot stage one. Flows that send `open-book` right after `skip-first-run` can find the book closed until its sound has landed, so the test hook asks for the sound and waits for the door, 25 s at most (flows and the phone checks wait 30 s for the page, the VM checks 40 s), then answers `HOOK open-book failed closed reason=<word> after <n> s`; `door=check` answers at once, for a flow that stages a closed book, and a reason that cannot clear (`newer_app`, `not_listed`) is always answered at once. The app's own rule is unchanged. With `test-store mode=offline` from the start no list is ever known and every store book stays closed, so the flows that used it for a silent book now use `mode=ok`, whose list has no English sound: `read-aloud-card-pause`, `read-long-lock`, `read-while-locked`, `record-only-the-words`, `record-per-character`, `record-per-language`, `record-title-and-ending`, `ios-read-back-reread-background`, `playlists-reading-lock`, `playlists-lock-screen-card`. Rule to lift to `src/Dino/DinoReader.App/Testing/CLAUDE.md`: the `open-book` wait, `door=check` and why `mode=ok`. The Debug line `[ShelfArriving] id=... state=... reason=...` shows a closed cover's state.)*
  - Before: the reproduction on 1.150.18 (*Reproduction* below).
  - Android emulator, passed: `closed-book-coming`, `closed-book-failed`, `closed-book-offline`, `closed-book-language-wait`, `closed-book-newer-app`, `reading-sound-getting`, `reading-sound-failed-404`, `reading-sound-retry-on-open`, `reading-sound-no-internet`, `silent-piece-beat`, `silent-piece-beat-lock`, `read-while-locked`, `read-aloud-card-pause`, `record-title-and-ending`, `record-only-the-words`, `record-per-character`, `record-per-language`, `playlists-reading-lock`, `playlists-lock-screen-card` (the `dumpsys` reads in its header were not run). The last six ran on the merged build. `closed-book-failed`, `-offline` and `-newer-app` ran again on head `b31481e6e` after the badge fix (`D:/ReadTheStupidText-worktrees/reviews/s801-b5-android`). `closed-book-failed`, `closed-book-coming` and `reading-sound-failed-404` passed again at `a21accee5`, after the last badge fix (`D:/ReadTheStupidText-worktrees/reviews/s801-b5-final`).
  - iOS simulator, passed: `closed-book-coming` (run 53161500514), `closed-book-language-wait` (53167777725), `reading-sound-no-internet` and `ios-read-back-reread-background` (53143577285, head `7f4e9da2b`). After the badge fix: `closed-book-failed` (53175950244), `closed-book-offline` (53175954147), `closed-book-newer-app` (53175957918). Later: `reading-sound-failed-404` (run 53188772636, `a21accee5`; its log shows the repair tried Missing404, then Ok after the hook), `closed-book-failed` again (53195577978, `ff08462a8`) and `silent-piece-beat` (53195577978; its log shows both silent pieces with `no_pack`).
  - Windows VM (build before the last merge of main), passed: `dino-open-book`, `dino-page-turn`, `dino-left-back` (`D:/ReadTheStupidText-worktrees/reviews/s801-vm-20270101-1450`). A closed cover was not seen on Windows.
  - iOS simulator, run 53143577285: the cause of its five failures was the scripts, not the app: a hook sent with `launchApp stopApp:false` delivers nothing to an iOS app that is already running (`.maestro/dino/helpers/ios-hook.yaml` says so). Three flows now use that helper (commit `303343cff`). `reading-sound-getting` was not converted or rerun on iOS; `closed-book-coming` covers the same state there. `reading-sound-retry-on-open` failed twice the same way (runs 53188772636 and 53195577978): the simulator's openLink of `dino-test://skip-first-run?lang=sv` timed out just after the first launch, before any sound step; the screen showed the shelf. Probably the simulator, not proven: a stall of the app at start is not ruled out. It passed on Android. `read-long-lock` takes over 10 minutes and was not rerun. In run 53188772636 `silent-piece-beat` also failed (the shelf came up after the flow's 60 s limit on a cold simulator) and so did `closed-book-failed` (Maestro lost its driver and the 900 s limit stopped it); both passed in run 53195577978.

##### How part B is built (read from origin/main at `ced3ba1d1`; the session's wording, from the decisions above)

**Today nothing at the door looks at the sound.** A tile is dark only while its download job runs (`ShelfArrivals.cs:13-14`, `BackgroundBooks.Arrivals.cs:121-135`); a book on the shelf with a `Failed`, queued or never-wanted pack is open.

**One pure rule in DinoReader.Core** answers, for a book and a reading language, *open* or *closed with a reason*; every way in below asks that one rule, and `PackExpectation` keeps its own meaning ("is a pack coming").

- Open: a pack in the reading language is on the phone (any version that works); an own or imported book with no store pack; a book that is wholly a family recording in the reading language; a book the live store list no longer holds (no sound can ever come for it, so closing would shut it for good; it reads as today and logs its reason).
- Closed: everything else from the store. Reasons: `coming`, `failed` (a pack that did not fit the text counts here), `offline`, `newer_app` (`ListedAudioIn(l) != null && AudioIn(l) == null`, `StoreCatalog.cs:100-105`), `not_listed` (the book is listed, this language is not). With no list known at all (first start offline) a store book is closed as `offline`, its own language included.
- `coming`, `failed` and `offline` use Slice 596's drawn states: dark cover, percent, the retry badge; a tap shakes, and retries where the badge already does. A closed book asks for its pack at each app start, shelf show, reconnect and language change, and opens by itself when the sound lands (decision 3).
- `newer_app`: the same dark cover with the words of the existing update strings in place of the percent; a tap goes through the grown-up gate to the existing `StoreUpdater.StartUpdateAsync` (nearest drawn state; the design has none). No new string when an existing one says it.
- Free previews stream their sound and are not affected.

**Ways into a read:**

- [x] Cover tap, and Enter or Space on Windows (`GalleryPage.xaml.cs:1931-1949`). *(batch 1: a closed book is a dark cover, its tap goes to `NotReadyAsync`; `newer_app` goes gate, then update. Not built here.)*
- [x] Book sheet "Read now", also when the sheet comes back after Record (`GalleryPage.xaml.cs:2125-2156`, `:523-531`). *(batch 1: the sheet opens only on a ready tile, and `ReadFromShelfAsync` ends in the funnel below, so a closed book never opens from it.)*
- [x] Playlist start (`GalleryPage.xaml.cs:2634-2652`): closed books are passed over; with none open it does not start. *(batch 1: `ShelfEntry` marks a closed book like a locked one.)*
- [x] Playlist next, previous and read-next (`Reading/PlaylistReading.cs:53`, `:112-129`): closed books are passed over. *(batch 1: `ReadAsync` answers false and the loop moves on, as for a lapsed book.)*
- [x] The common funnel `StoryActions.cs:28-42`, so the Windows and test hooks (`Testing/OpenBookRequestHook.cs:40`, `DinoTestCommands.cs:756`) follow the rule too. *(batch 1: `ClosedDoorOf`, before the lock and the push.)*
- [x] A language change on the shelf: books with no sound in the new language go dark at once. *(batch 1: a pick change rebuilds the shelf and `DarkCovers` asks the door in the new opening language.)*
- [x] A language change inside an open book (`Reading/StoryLanguageChoice.cs:203-212`, which skipped the wait): it waits with the existing overlay; on cancel, failure, no internet or `newer_app` the book stays in the language it had. *(batch 2: `ReadWaitOverlay` and `PackWait` wait with percent and Cancel, and the switch happens when the sound lands; the stored pick, the language button and `language switched` change only then. Otherwise the book stays in its language and a reading that was going on resumes. Debug line `[Reading] pack-wait language=... ended=... closed=...`.)*
- [x] Play, sentence tap, restart and auto-start inside an open book (`ReadingPage.xaml.cs:269-283`, `:558`, `:1011`, `:1070`, through `ReadWaitOverlay.cs:53-95`): `PackWait` no longer starts a silent read of a closed book; offline, cancel and failure end with no read and the book goes back to the shelf or stays still.
- There is no continue-reading, deep link, widget, shortcut, car or voice way in (searched).

**Analytics:** one event when a book is first shown closed in a shelf visit (reading language, reason, languages on the phone), one when that wait ends (`arrived`, `failed`, `left`), a tap on a closed cover with its reason, the update tap from the cover, and a read that goes on without sound logs `newer_app` or `delisted` instead of `no_pack` (`StoryVoicing.cs:63`, `:219`). Allowed values go in `worker/events/lists.ts` and `worker/events/dino.ts`; the old `no_pack` value stays allowed for released apps.

**Tests that change because the behaviour changes:** `ShelfArrivalsTests` (`A_book_on_the_shelf_is_dark_only_while_its_download_still_runs`), `AudioPackWaitTests` (the read-without-pack ends: no network, cancel, network lost, download failed).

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

#### From review

- Skipped #9 (`reviews/s801-high-2.md`): "A store book wholly recorded in lines is answered "not whole" on the first ask of each launch, so it is drawn closed for a moment and counted `book_closed` shown then arrived though no sound arrived." - small finding, not promoted: narrow (line recordings of a whole book with no store pack) and it heals by itself.
- Skipped #10 (`reviews/s801-high-2.md`): "The `book_closed` tap from a language change is not gated by DemoReadCounting, unlike the wait's end event (ReadWaitOverlay.cs:107), so a tap during the intro's demo read, if the list is reachable there, would be counted." - small finding, not promoted: an analytics edge in the intro's demo read only.
- Skipped #2 (`reviews/s801-medium-2.md`): "Missing space in `Playlist draft =playlist ?? ...`." - small finding, not promoted: spacing only, no behaviour effect.
- Skipped #2 (`reviews/s801-medium-4.md`): "Each whole percent of one pack redraws every dark cover, and each redraw runs the whole door rule on the main thread" - small finding, not promoted: only its comment was corrected.
- Skipped #1 (`reviews/s801-medium-5.md`): "a tap on the cover body (GalleryPage.Arrivals.cs:277) leaves the badge showing until the next redraw" - small finding, not promoted: it lasts only until the screen is drawn again.
- Skipped #2 (`reviews/s801-medium-5.md`): "A failed book nobody asked for is drawn as coming (no badge) while any run of its language reads the store list" - small finding, not promoted: it passes by itself, after about 45 s at the most.
- Skipped #3 (`reviews/s801-medium-5.md`): "A retry can be dropped without a try" - small finding, not promoted: two quick asks are needed, the badge comes back, and this behaviour is older than this slice.
- Skipped #1 (`reviews/s801-medium-6.md`): "An iOS pass does not prove the hourly retry happened." - small finding, not promoted: the log lines of the passing runs were read and show it.
- Skipped #2 (`reviews/s801-medium-6.md`): "An iOS pass does not prove the book was silent." - small finding, not promoted: the log lines of the passing runs were read and show it.
- Skipped #3 (`reviews/s801-medium-6.md`): "The third open can itself start the retry the flow is testing." - small finding, not promoted.
- Skipped #4 (`reviews/s801-medium-6.md`): "The 600-line tail now also takes every [AudioPack] and fallback line." - small finding, not promoted.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-high-2.md` findings 10/10 "Starting any playlist asks for the sound of every closed book on the shelf"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-medium-2.md` findings 2/2 "A closed book's cover stays at 0% for the whole sound download."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-medium-3.md` findings 0/0 "No findings."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-medium-4.md` findings 3/3 "A retry tap on a failed closed cover shows no wait while another book's sound downloads"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-medium-5.md` findings 3/3 "A book asked for while a run is busy is not redrawn at the ask"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s801-medium-6.md` findings 4/4 "An iOS pass does not prove the hourly retry happened."
- 18 small lines of parts A and B (review findings, and the two under *Found, not fixed*), moved to `docs/plan/small-findings.md`.

#### Found while testing, fixed here (part B)

- iOS: every dark cover held a hidden retry badge that stays in the accessibility tree. A flow tapped another book's hidden badge. VoiceOver may have offered "Try again" on covers that had not failed (not tried with VoiceOver). `ArrivingCover.ShowOnly` now adds and removes the badge and the update words (`src/Dino/DinoReader.App/ArrivingCover.cs:138`).
- `.github/scripts/dino-own-tests.mjs` ran `dotnet test` through a shell. A large pick passes the shell's line limit (8191 characters). It now starts dotnet without a shell. Proven by its own test with 300 classes; no real long pick has run since.
- `AuthoredVoiceTests` failed on every branch that merged main after the Fisherman book (#2862). "Flounder" is added to its list of animals with no animal kind (`tests/Dino/DinoReader.Tests/AuthoredVoiceTests.cs:84`).

#### Found, not fixed (part B)

- iOS: on some closed covers (Three Little Pigs, Gingerbread Man) the dark part reaches about 18 pt below the cover picture and pushes the title down. Seen after the badge fix too (`D:/ReadTheStupidText-worktrees/reviews/s801-ios-run5`, offline step-067, newer-app step-047). Cause not found. Not seen on the Android screenshots looked at. Slice 596's arriving books use the same overlay and layout, so it may be older than this slice (not checked). In `docs/plan/small-findings.md`.
- `tools/desktop-vm/checks/dino-store-shots.ps1` `Save-LanguageShots` (line 684) opens the book in `es` and `ja`, and now meets a closed door without those packs. In `docs/plan/small-findings.md`.
- iOS, moved 2027-01-02 to [Slice 832](832-dino-covers-voiceover-and-cut-pictures.md) items 1-2 (and the 18 pt dark part above to item 3): on a failed closed cover VoiceOver probably cannot reach "Try again". The cover carries `SemanticProperties.Description` and the retry badge is its child (`src/Dino/DinoReader.App/ArrivingCover.cs`); Microsoft's MAUI accessibility docs say the iOS screen reader cannot reach the children of such a control. Read from the docs, not tried; the iOS flows read the element tree, not VoiceOver.

#### Review (part B)

- `D:/ReadTheStupidText-worktrees/reviews/s801-high-2.md`: 10 findings, 5 of them important. The 5 important ones are fixed; 8 of 10 are fixed, #9 and #10 skipped (its Outcome section).
- `D:/ReadTheStupidText-worktrees/reviews/s801-medium-2.md`: 1 important fixed, 1 small skipped.
- `D:/ReadTheStupidText-worktrees/reviews/s801-medium-3.md` (the badge fix, the test picker, the test map): 0 findings.
- `D:/ReadTheStupidText-worktrees/reviews/s801-medium-4.md` (commits `9666d0fce` and `7f4e9da2b`): 1 important and 2 small. Findings 1 and 3 fixed in `4016cb1ab`, #2 skipped.
- `D:/ReadTheStupidText-worktrees/reviews/s801-medium-5.md` (commit `4016cb1ab`): 0 important, 3 small, all skipped.
- `D:/ReadTheStupidText-worktrees/reviews/s801-medium-6.md` (commit `303343cff`): 0 important, 4 small, all skipped.
- Not reviewed: the flow file fixes before `303343cff` and the DEBUG-only log lines of `9c311d511`.
- Suite run: passed at `ff08462a8` (`D:/ReadTheStupidText-worktrees/reviews/s801-app-3-suite.md`).

#### Not yet verified

- [phone] `read-long-lock` on Android was not run (it needs over 10 minutes).
- [session] iOS simulator: `reading-sound-retry-on-open` failed twice (see B5).
- [session] iOS simulator: `reading-sound-getting` and `read-long-lock` failed in run 53143577285 for the script reason and were not rerun.
- [session] iOS simulator: no run was found for `silent-piece-beat-lock`, `read-while-locked`, `read-aloud-card-pause`, the `record-*` flows or the `playlists-*` flows.
- [session] `dino-animal-sound` on Windows: it failed on the VM, which has no sound device.
- [session] A closed cover on Windows.
- [owner] **You:** VoiceOver on a dark cover. On a [TestFlight](https://testflight.apple.com/v1/app/6825053435) build that holds Slice 801 (not released yet): turn on airplane mode, change to a book language whose sound is not on the iPhone, wait for the retry badge on a dark cover, [turn VoiceOver on](https://support.apple.com/guide/iphone/iph3e2e415f/ios) and swipe to that cover. Say whether you can reach and press "Try again"; a cover that is only downloading must not offer it. An agent records the answer in the slice.
- [session] The privacy sentence added in `site/dino/privacy.html` must also go into `src/pages/dino/privacy.astro` of `elinsoft-ltd/elinsoft-site`: "that a book was kept closed because its sound in the language it opens in was not on the phone yet (why: still coming, failed, no internet, only for a newer app, or not offered in that language; where it was met: shown on the shelf, tapped, the update tapped, or how a wait inside the book ended; how many of the family’s languages have that book’s sound on the phone; about the store book and the reading language, from fixed lists);".

#### For CLAUDE.md (lifted 2027-01-01)

For `src/Dino/DinoReader.App/Testing/CLAUDE.md`:

- `open-book` (the test command and the `open-book.request` hook) waits for the book's sound, 25 s at most (`Testing/OpenBookDoorPlan.cs:18`, `Testing/OpenBookRequestHook.cs:53`), then answers `HOOK open-book failed closed reason=<word> after <n> s`. It does not wait for a subscription-locked book. `door=check` answers at once, for a flow that stages a closed book; `newer_app` and `not_listed` always answer at once. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- `test-store mode=offline` from the start leaves no store list, so every store book stays closed. For a silent book use `mode=ok`: its list has a Swedish pack only, so an English test book has no listed sound and reads in its own language. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- A hook that changes the test store's list (`list-audio-pack`, `store-pack-schema`) counts only at the next list read. Send `shelf-audio lang=<code>` after `set-language`, which only saves the language. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- A book opens in the child's pick only when that pack is installed, or the story-language test hook named it (`ShelfAudioPacks.cs:154-159`). (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- iOS keeps its data between flows: remove the pack first (`remove-audio-pack id=<id>&lang=<code>`). (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- `dinoreader-ios-sim.yml` prints the closed-book and reading-sound hook log lines in the job log step "Closed book log lines" for flows with `closed-book`, `reading-sound` or `silent-piece-beat` in the name. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- On iOS a hook to an app that is already running goes through `.maestro/dino/helpers/ios-hook.yaml`; `launchApp` with `stopApp: false` delivers nothing there. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
- A hidden MAUI view with an AutomationId stays in the iOS element tree: add and remove it instead of setting `IsVisible` (`ArrivingCover.cs:138`). (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)

For `src/Dino/DinoReader.App/CLAUDE.md`:

- Every way into a read asks `BookDoor` (`src/Dino/DinoReader.Core/BookDoor.cs:54`): a store book stays closed until its sound in the reading language is on the phone. Own and imported books, a whole family recording, a book gone from the store list and an own language with no listed sound stay open. (Slice 801: docs/plan/slices/801-dino-books-silent-wrong-audio-language.md)
