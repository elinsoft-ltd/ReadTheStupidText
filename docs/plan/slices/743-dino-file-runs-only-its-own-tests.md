### Slice 743 — A changed Dino file runs only its own tests, and a base class also the tests of its subclasses
**Product:** Shared

*Checked 2026-12-26 (plan cleanup): keep open, nothing built (`origin/main` has no `dino-own-tests.mjs` and no `dino-own` group). ClaudeSkills Slice 592 is built (2026-12-25, PRs #977 and #987), and this repo's `test-map.mjs` is the same file as ClaudeSkills `main`'s. Not a wait: the picker held part A only for a `.claude/test-map.json` clash with draft PR #2621.*

*Checked 2026-12-27 (plan cleanup): keep open, all of A1-A5 and B1-B2 left. `origin/main` still has no `dino-own-tests.mjs` and no `dino-own` group, and `test-map.mjs` is still byte for byte ClaudeSkills `main`'s. PR #2621 merged 2026-12-27, so the clash named on 2026-12-26 is over. No wait holds part A (the picker has 743a behind another slice in the order only); part B waits for part A.*

*Planned 2026-12-25 (owner's ask; no outside waits).*

**Untried:** a test list group whose test classes are worked out from the changed files (not a fixed list), run by GitHub's `test` job and counted by the merge check; this repo's Dino groups all have a fixed command today

**Analytics:** none: build tooling only, nothing a user sees changes

**Touches:** `.github/scripts/test-map-areas.mjs` (over 20 lines), `.github/scripts/test-map-areas.test.mjs` (over 20 lines), `.github/scripts/dino-own-tests.mjs` (new) (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (new) (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/workflows/tests.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines)

## The rule (owner, 2026-12-25)

> "sure, next-slice is using remaining-slices, but it is not its base class. As such if remaining-slices is tested properly, it will work properly where ever it is used. in contrast, a base class can change the behavior of a concrete class. like if a private method that is calling a virtual method. no one even sees it, but it changes everything."

And on files such as startup and service registration: "they are completely irrelevant to the services we are testing."

So, for every file, however many others use it:

1. A changed file runs its own tests: the test classes that test it.
2. Being used by another file is no reason to run that file's tests.
3. Inheritance is a reason: a changed base class also runs the tests of every class that inherits from it, directly or indirectly.

Slice 699 part E applied this to startup and registration files only. Every other Dino file runs its whole area, or everything when no area pattern names it.

## Where it stands

Counted 2026-12-25 with the repo's own `resolveFile` on `.claude/test-map.json`. `DinoReader.Tests` has 410 test classes.

| | |
| --- | --- |
| `.cs` files under `src/Dino` | 679 |
| of these, no area line names it: all 410 classes run | 299 (44%), for example `SettingsPage.cs`, `AboutPage.cs`, `BookSheet.cs` |
| of these, a narrower line names it | 380 |
| Test classes picked for one changed file, median | 141 |
| The least any file picks (for example `MauiProgram.cs`) | 69 |
| Test files that name a type of the file, median / 90% / most | 1 / 7 / 70 |
| Files whose types no test file names | 214, of them 175 in `DinoReader.App` |

A pull request whose files pick more than 5 narrow groups runs the whole project (`MAX_NARROW_GROUPS` in `ship-targets.mjs`). The Dino test step of GitHub's `test` job took 3 min 39 s in run 51846270504; its set-up took about 1 minute more, which this slice does not change.

Own base classes in `src/Dino`: `SettingsSubPage` (7 pages, in `SettingsPage.cs`), `OnboardingSamplePage` (2 pages, in `OnboardingListenPage.cs`), and `ShelfRun`, `SubscriptionAnswer` and `StoryBackupException` with few subclasses. This comes from a text search, so the build confirms it.

## Decisions (by the planning session, not the owner)

- **A file's own tests** are the test classes that name a type the file declares, or read the file by its name. Naming a type only to set up another test counts too: the median is one test file, so a hand-kept list of exceptions is not worth it.
- **Scanner classes stay** (`dino-scanners`, `shared-guards`): they read the source files as text, so a change to a file they read can fail them. Each runs only for files it really reads (item A4).
- **Interfaces:** a changed interface runs the tests of the types that implement it only when it has a method with a body (it can then change them like a base class does). Without one, the compiler is the check.
- **Partial classes:** a type split over several files has the same own tests in each.
- **A file with no test of its own** runs the scanners only. It is never silent: the pick says "no test of its own" and names the file. Writing the missing tests is not part of this slice.
- **Accepted risk, from the owner's rule:** a file whose own tests are too weak can break a file that uses it with no test run on the pull request. The release still runs every Dino test, as today.
- A program works the list out from the source at each run. No per-file lines are kept by hand.

## Work

**A. Dino's own files**

*Built 2026-12-29 (PR #2729). The slice is still in progress: part B is planned.*

**Touches, part A:** `.github/scripts/dino-own-tests.mjs` (new) (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (new) (over 20 lines), `.github/scripts/test-map-areas.mjs` (over 20 lines), `.github/scripts/test-map-areas.test.mjs` (over 20 lines), `.github/scripts/ship-targets.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (over 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `tools/test-test-targets.ps1` (over 20 lines), `tools/test-targets.ps1` (under 20 lines)
**Waits for:** none

1. Work item 1 (A1) is a probe; its result is written here before A2 starts.

  **A1 result (2026-12-29; GitHub half in cloud batch 1, PC run afterwards).** The probe was group `dino-own` (`github` job `suite` of `dinoreader.yml`, command `node .github/scripts/dino-own-tests.mjs --run {changed}`), with exact lines for `StoreLayout.cs` and then `ResumableDownload.cs`. `ship-targets.mjs` gave CI the same command with `{changed}` = `--base origin/main` (the pull request's own files), so CI and the PC read the same program. No change to `test-map.mjs` (the byte copy) was needed: a `github` group is only a name for a job, and the job works the classes out itself.
  - Push 1 (59321ab, one changed Dino file `StoreLayout.cs`): `dinoreader` run 52432916828, job `test` 162196890206 printed `> dotnet test ... --filter-class PreviewTabletWordsTests ... StoreLayoutTests ... StorePaneRulesTests ... TourLayoutTests` (4 classes, 324 tests passed) and then the scanners; job `suite` passed. `test-map.mjs verify --head 59321ab --base origin/main` did not name `dino-own` among its missing groups: the GitHub pass counts (it named only `scripts-node`, `scripts-node-owner`, `tools-selftests-root-pwsh`: the first failed in release-scripts run 52432916987 because `test-map-areas` still wants class filters for every group, fixed by A3; the others were still running).
  - Push 2 (5acfdaa, a second changed Dino file `ResumableDownload.cs` joined): `dinoreader` run 52433572591 asked again: job `test` 162199176459 printed one `dotnet test` with the classes of both files (`AudioPackStoreBesideTests`, `DownloadCancelTests`, `PreviewTabletWordsTests`, `ResumableDownloadTests`, `ResumeRetryTests`, `StoreDownloadResumeUsageTests` and the three more of `StoreLayout`; 376 tests passed), `suite` passed, and `verify --head 5acfdaa` again left `dino-own` out of the missing groups. So a second changed file made the job run again with more classes, and the pass at push 1 (324 tests) was not used for push 2: `verify` reads the job of the head commit.
  - An earlier pass for fewer classes counts only when the job is skipped on the head: `sameWork` in `test-map.mjs` then asks `feeding(list, group, files changed since that pass)` and any file the group's line or `tests` glob names (every `src/Dino/**` file here) asks again. Not run on GitHub (no skipped-on-head case was made); read from `test-map.mjs` `sameWork`/`feeding`, so it stays under *Not yet verified, part A*.
  - Both probe comments in `StoreLayout.cs` and `ResumableDownload.cs` are reverted; `git diff origin/main...HEAD` lists no file under `src/`.
  - PC run (2026-12-29): `test-map.mjs run --group dino-own` exit 0, 1456 tests, 73 classes picked, group command 47.8 s (83 s with everything around it); the group's own command again, already built: 1456 passed, 0 failed, 0 skipped, 12 s.
  - Final form, head 48c417ac46f51a942a3425401b567bbb467640df (probe: one comment line in `SettingsPage.cs`, reverted before the merge): `test-map.mjs verify` exit 0 (`verified: 8 group(s) covered`), `dino-own` passed on GitHub (job `suite` 162227996928). `test-map-areas.mjs` exit 0. All PR checks green, both `selftests` shells included.
- [x] **A1.** A probe: one group `dino-own` in the list whose class filters are worked out from the changed files, for one file (`StoreLayout.cs`). Run it on the PC and in GitHub's `test` job on a draft pull request, then ask `test-map.mjs verify`. Write here whether the merge check counts the GitHub pass, and that it asks again after a second changed file joins (an earlier pass for fewer classes must never count for more). If the list program cannot do this, the change to it belongs in ClaudeSkills (`skills/test-map`), since this repo holds a byte copy: say so here first.
- [x] **A2.** `dino-own-tests.mjs` prints the test classes for a list of changed files by the rule above: own tests, plus those of all direct and indirect subclasses. It reuses the type reading of `test-map-areas.mjs`. Tests on small made-up sources: a used file does not bring in its user's tests; a base class brings in the tests of a subclass and of a subclass of that; a partial class; an interface with and without a method body; a deleted and a renamed file; a file with no test.
- [x] **A3.** The lines for `src/Dino/**` run `dino-own` and the scanners instead of the area groups and the whole set, and the `Shared.Tests` classes that name a type of the changed file instead of `shared-dino`. The `test` job runs the classes in one `dotnet test` start, so the limit of 5 groups no longer turns a wide pull request into a full run. The area checks that only served the old groups go; the check that every test class can be picked by something stays.
- [x] **A4.** The classes of `dino-scanners` are read one by one: a class that reads only some files runs for those files only. Those that read every source file stay on every line.
- [x] **A5.** Before and after, written here: test classes picked for `SettingsPage.cs`, `StoreLayout.cs`, `ResumableDownload.cs`, `MauiProgram.cs` and for the changed files of the merged pull requests #2556, #2557 and #2546, with the time of the test step in GitHub's job. The list of files with no test of their own goes here too.

**Part A results (cloud batch 1, 2026-12-29).**

*How the pick works.* `.github/scripts/dino-own-tests.mjs` is the group `dino-own` (command `node .github/scripts/dino-own-tests.mjs --run --scanners {changed}`; CI hands it `--base origin/main`, so it reads the pull request's own files) and `shared-own` (`--project shared`, the `Shared.Tests` classes that read the file by name: they cannot compile a Dino type). Every file under `src/Dino/DinoReader.App/**` and `DinoReader.Core/**` now runs `dino-own`, `shared-guards` (now also `LogUserTextTests`, which scans all of `src`), `shared-own` and `shared-windows-tests` (unchanged); `Registration/*.cs`, `MauiProgram.cs` and `App.xaml.cs` run the same without `shared-windows-tests`. The area groups `dino-store`, `-shelf`, `-reading`, `-usage` (kept only for `worker/events/**`), `-packs`, `-voices`, `-languages`, `-recording`, `-music`, `-format`, `-other`, `-wiring` and every line that named them are gone; `dino-file-readers` (8 classes) holds what the Maestro flows, `worker/stories.ts` and Farsi rule file lines named in `dino-other`. A pull request is at most `dino-own` + `shared-guards` + `shared-own` groups, so the limit of 5 narrow groups (`MAX_NARROW_GROUPS`) no longer turns a wide pull request into a full run (test `a wide pull request is still one dino-own group`). Not one `dotnet test` start for everything: `dino-own` (own tests and the scanners, one start) and `shared-guards` / `shared-own` (the `shared` job) are separate starts of different projects.

*A4: which files each `dino-scanners` class reads* (read in the test source, `grep` of the paths it builds; 83 patterns before, 73 classes after). A class stays in `dino-scanners` (runs on every Dino change) when it reads a folder, goes through `ReadingSources` / `SourceText` or the answer was not clear after reading it (about 60 of them, for example `NoHardCodedUiTextTests`, `LocalizedUiTests`, `AutomationIdAssignmentTests`, `SilentButtonGuardTests`, `UiUsageTests`, `LifecycleSubscriptionTests`, `DinoIconFilesTests`, `ReadingMomentsTests`, `NoSpeechEngineTests`). These read only the files named, and are in `SCANNER_READS` (`dino-own-tests.mjs`), so each runs for those files only (and, for the ones listing none, for no Dino source file at all):
  - `AspectRatioViewSourceGuardTests`: `App/AspectRatioView.cs`; `AnimalFromBookTests`: `App/StoryVoicing.cs`, `App/SettingsRows.cs` (and `Core` and `Shared` types it names); `IosFirebasePlistTests`: `App/Platforms/iOS/GoogleService-Info.plist`; `LeanSharedSwitchesTests`: `App/DinoReader.App.csproj`; `NotifyAskWaitCountTests`: `App/OnboardingNotifyPage.cs` and `App/Resources/Strings/Features/NewBooksPush*.resx`; `ShelfTileChangeTests`: `App/StoryTile.cs`, `App/ShelfTileSync.cs`; `StoreEveryFieldFixtureTests`: `App/StoreTagBadge.cs`; `StoreFreeFirstTests`: `App/StorePage.xaml.cs`; `RecordTitleEndingTests`: `App/RecordPage.cs`.
  - Read only `worker/**` (through `WorkerEventsSource`, `worker/store-tags.ts`, `worker/campaign-links.ts`) or the solution file, so no Dino source file: `BookTextCurrencyTests`, `AudioPackUsageTests`, `PurchaseStoreCodeTests`, `PurchaseUsageTests`, `ReorderUsageTests`, `StoreContractTests`, `StoreUsageCallFactsTests`, `StoreUsageVisitTests`, `UsageFallbackTests`, `UsageEventTests`, `UsageContextTests` (the line `worker/events/**` still runs the usage classes).
  - Not measured: the other 60 were not read one by one (the batch's time went to the program, the list and the tests), so they stay on every line; a later pass can move more into `SCANNER_READS`.

*A5: before and after* (test classes picked, `DinoReader.Tests` + `Shared.Tests`; "before" is `origin/main`'s list read with its own `test-map.mjs pick`, "after" is this branch's list with `dino-own-tests.mjs`; both counted by the script `measure.mjs` of this batch's scratchpad over the same working tree, 396 test classes in `DinoReader.Tests` hold a test; the pull request rows are the `src/Dino` files only, because each of those pull requests also changed a test file, which runs the whole project before and after):

| Changed file(s) | Before | After |
| --- | --- | --- |
| SettingsPage.cs | Dino 396 + Shared 85 | Dino 73 + Shared 4 |
| StoreLayout.cs | Dino 172 + Shared 3 | Dino 76 + Shared 4 |
| ResumableDownload.cs | Dino 147 + Shared 3 | Dino 78 + Shared 4 |
| MauiProgram.cs | Dino 93 + Shared 3 | Dino 73 + Shared 4 |
| PR2556 (Slice 738) src/Dino files | Dino 396 + Shared 85 | Dino 84 + Shared 4 |
| PR2557 (Slice 739b) src/Dino files | Dino 396 + Shared 85 | Dino 102 + Shared 4 |
| PR2546 (Slice 739a) src/Dino files | Dino 218 + Shared 3 | Dino 108 + Shared 4 |

`SettingsPage.cs` is the base-class case: it declares `SettingsSubPage`, so the classes that test its seven pages (2 distinct classes, `LifecycleSubscriptionTests` and `SettingsSonosPlaylistCountsTests`) join its own tests and the scanners; before, it ran the whole project. `ResumableDownload.cs` before (147 classes, `dino-packs` and the scanners) is now its 5 own classes plus the scanners. Files under `DinoReader.App/Platforms/**` and `Testing/**` mostly have no test of their own and pick only the scanners.

*Time of the test step in GitHub's job.* Before: 3 min 39 s (run 51846270504, whole project, from the slice's own count). After, on the probe pull request with the program as in the probe (own classes plus all 83 scanner patterns as a second start): 69 s for one changed file (run 52432916828, job 162196890206, step `Run the picked Dino test groups`, 02:27:13 to 02:28:23, 324 + 1967 tests) and 58 s for two (run 52433572591, job 162199176459, 02:32:18 to 02:33:16, 376 + 1967 tests). Time of the final form (own tests and the scanners in one `dotnet test` start): 40 s, 1456 passed (`dinoreader` run 52441827819, job `test` 162226882955, step `Run the picked Dino test groups`, 03:35:19Z to 03:35:59Z; command `node .github/scripts/dino-own-tests.mjs --run --scanners --base origin/main --configuration Release`), with the same 73 classes as on the PC, against 3 min 39 s before.

*`shared-own` on GitHub.* `tests` run 52441827738, job `shared` 162226828721, step 03:34:18Z to 03:35:02Z, on a shallow checkout: it printed `fatal: Not a valid object name origin/main`, fetched it, then `no test class picked for 1 changed Dino file(s), nothing run`, as expected (no `Shared.Tests` class reads `SettingsPage.cs`); the 4 guard classes ran, 90 passed.

*Changed while building (two fixes on the PC after cloud batch 1):* (1) `tools/test-test-targets.ps1` still expected the removed Dino groups (red `selftests (pwsh)`, run 52437934652). (2) `tools/test-targets.ps1 -Checks` printed `{changed}` unfilled, and that line ran nothing and exited 0: it is now filled with the changed files, and `dino-own-tests.mjs` refuses an unfilled `{changed}`, an unknown option, or neither files nor `--base`.

*Files with no test of their own* (`dino-own-tests.mjs` names each on its standard error as `no test of its own: <file>`; 255 of the 737 `.cs` files under `src/Dino`, counted with `node .github/scripts/dino-own-tests.mjs <file>` per file; the counting differs from the 214 of the first count, which looked at types only):
  - `DinoReader.App/`: AndroidTextLineSource.cs, AndroidTextMeasurer.cs, AnimalSoundsPage.cs, AppConfigClient.cs, AudioPackLog.cs, BackgroundMusic.cs, BackupPage.xaml.cs, BookOrigins.cs, BookTextFailures.cs, BookUpdater.cs, BookUpdating.cs, CardScroll.cs, CloseQuestionPage.cs, DeveloperMode.cs, DinoFallbackSink.cs, DinoFonts.cs, DinoLog.cs, DinoTokens.cs, DinoWait.cs, DownloadQuality.cs, ExportFolders.cs, ExternalActivityGuard.cs, FirstFrameWatch.cs, GalleryText.cs, GatePage.xaml.cs, GrownUpGate.cs, GrownUpHeader.cs, HighResUpgrades.cs, HoldRingDrawable.cs, IconView.cs, LanguageCard.cs, LanguageChooser.cs, LanguagePage.xaml.cs, LockBar.cs, LockTimer.cs, ModeSwitch.cs, MusicPreview.cs, MusicSettingsPage.Preview.cs, MusicSettingsPage.Test.cs, OldVoicePacksCleanup.cs, OnboardingShell.cs, OwnBooksCleanup.cs, OwnMusicPicker.cs, PackFitCheck.cs, PackRepair.cs, PackRepairCard.cs, PageArt.cs, PageImageSize.cs, PageRendering.cs, PagerDots.cs, PicturePages.cs, PictureSizeSource.cs, PictureTextPages.cs, PlatformHidden.cs, PlatformMusicTrackFetcher.cs, ReadAloudHost.cs, ReadingClips.cs, ReadingSpeedPage.cs, ReadingSpeedPreference.cs, ReadingSurface.cs, ReadingText.cs, ReadingTheme.cs, RecordBooks.cs, RecordSwipeBack.cs, RecordingAudio.cs, ReportProblemPage.cs, ScanPages.cs, ScreenAwake.cs, ScreenReader.cs, SentenceMarkerView.cs, SharedWork.cs, ShelfAudioPacksCard.cs, ShelfEdges.cs, ShelfReorderTiles.cs, SoundStatusPill.cs, SoundStatusPillRing.cs, SpreadPages.cs, StoreRowsRing.cs, StoryCover.xaml.cs, StoryLanguageButton.cs, StoryLanguagesPage.cs, StoryTranslator.cs, SystemBarIcons.cs, SystemTheme.cs, TextLineSource.cs, TextPages.cs, ToggleSwitch.cs, ToggleSwitchAccessibility.cs, TraceLinesStop.cs, TransportRow.cs, UiCulture.cs, UpdatePage.cs, UpdatingBar.cs, UsageCountsPage.cs, UsageLaunchStore.cs, ViewMoves.cs, ViewPlace.cs, ZoomablePage.cs
  - `DinoReader.App/NewBooks/`: NewBooksHandOff.cs, NewBooksPushPlatform.cs, NewBooksPushSettings.cs, PreferencesNewBooksTimes.cs
  - `DinoReader.App/Platforms/Android/`: AndroidReadAloud.cs, InstallReferrerSource.cs, MainApplication.cs, MusicPlayer.android.cs, OwnMusicPicker.android.cs, RateOpener.android.cs, RecordingAudio.android.cs, StoreUpdater.android.cs
  - `DinoReader.App/Platforms/Android/Folding/`: AndroidFoldAdapter.cs
  - `DinoReader.App/Platforms/Windows/`: DinoCursor.cs, DinoFocusRing.cs, DinoTitleBar.cs, DinoWindowFrame.cs, FullShelfRequest.cs, LayoutCycleTrace.cs, MusicPlayer.windows.cs, NewBooksPushPlatform.windows.cs, RateOpener.windows.cs, RecordFocus.cs, RecordingAudio.windows.cs, StoreUpdater.windows.cs, WinUiCrashTrace.cs, WindowTrace.cs
  - `DinoReader.App/Platforms/iOS/`: AppDelegate.cs, IosAttributes.cs, IosNowPlaying.cs, IosSystemTheme.cs, IosTextLineSource.cs, IosTextMeasurer.cs, MusicPlayer.ios.cs, Program.cs, RateOpener.ios.cs, RecordSwipeBack.ios.cs, RecordingAudio.ios.cs, StatusBarPageViewController.cs, StoreUpdater.ios.cs, SystemBarIcons.ios.cs
  - `DinoReader.App/Platforms/iOS/Folding/`: IosFoldAdapter.cs
  - `DinoReader.App/Platforms/iOS/Purchases/`: StoreKit2Bridge.cs
  - `DinoReader.App/Playlists/`: PlaylistEditor.cs, PlaylistLog.cs, PlaylistStore.cs
  - `DinoReader.App/Purchases/`: BuyingRowIcons.cs, PurchaseTrace.cs, PurchaseUpdates.cs, PurchaseUsage.cs, SonosLinkedProof.cs, SubscriptionEndClient.cs, SubscriptionStore.cs
  - `DinoReader.App/RateReminder/`: RateOpener.cs, RateReminderHost.cs
  - `DinoReader.App/Reading/`: PreviewRail.cs, ReadStartTrace.cs, ReadingSession.Beat.cs, ReadingSession.Lines.cs, ReadingSession.ReadEnd.cs, ReadingSession.Takes.cs
  - `DinoReader.App/Registration/`: MusicRegistration.cs, PacksRegistration.cs, PagesRegistration.cs, PlaylistsRegistration.cs, PurchasesRegistration.cs, ReadingRegistration.cs, RecordingRegistration.cs, ShelfRegistration.cs, StoreRegistration.cs
  - `DinoReader.App/Store/`: BookPageText.cs, InsidePicture.cs, StoreHomeText.cs, StoreRow.Pill.cs
  - `DinoReader.App/Testing/`: DinoTestCommands.Backup.cs, DinoTestCommands.BigShelf.cs, DinoTestCommands.DinoWait.cs, DinoTestCommands.Fallbacks.cs, DinoTestCommands.FirstBooks.cs, DinoTestCommands.Fold.cs, DinoTestCommands.FullShelf.cs, DinoTestCommands.GateSolve.cs, DinoTestCommands.Motion.cs, DinoTestCommands.MusicDownloads.cs, DinoTestCommands.Offline.cs, DinoTestCommands.OpenLink.cs, DinoTestCommands.Playlists.cs, DinoTestCommands.Purchases.cs, DinoTestCommands.RateReminder.cs, DinoTestCommands.ReaderSchema.cs, DinoTestCommands.Record.cs, DinoTestCommands.ReorderPerf.cs, DinoTestCommands.ReorderTiles.cs, DinoTestCommands.SeedOldBook.cs, DinoTestCommands.ShelfAudio.cs, DinoTestCommands.Sonos.cs, DinoTestCommands.SoundPill.cs, DinoTestCommands.TextCard.cs, DinoTestCommands.UserReport.cs, FakePurchases.Ownership.cs, FakePurchases.cs, GatePage.GateSolve.cs, MainThreadStallTrace.cs, NewBooksPushFake.cs, NewBooksTestCatalogue.cs, OpenBookRequestHook.cs, ShelfScroller.cs, StartupMarks.cs, StoreFakeHook.cs, StoryLanguageHook.cs, TestStore.Books.cs, UserReportRefusePlan.cs
  - `DinoReader.App/Tour/`: StorePage.TourHome.cs, TourCardRows.cs, TourHost.cs, TourRail.cs, TourStore.cs
  - `DinoReader.Core/`: AnimalGuessAge.cs, AnimalSoundTables.cs, ArabicMarks.cs, ArabicRules.cs, AttributionRun.cs, AvatarPalette.cs, CharacterAliases.cs, ChineseRules.cs, DanishRules.cs, DashDialogue.cs, DutchRules.cs, EnglishRules.cs, FarsiRules.cs, FinnishRules.cs, FlavourWords.cs, FrenchRules.cs, GermanRules.cs, HindiNames.cs, HindiRules.cs, HindiWords.cs, ItalianRules.cs, JapaneseRules.cs, KoreanNames.cs, KoreanRules.cs, NarrationSubjects.cs, NorwegianRules.cs, PagePalette.cs, ParagraphBreak.cs, PolishRules.cs, PortugueseRules.cs, RomanianRules.cs, RomanianWords.cs, RussianRules.cs, SentenceBoundaries.cs, SpanishRules.cs, SpeakerTagParser.cs, SwedishRules.cs, TagPatterns.cs, TurkishRules.cs, UkrainianRules.cs

*Verification of the picks (run of the program on file names, 2026-12-29):* one Dino file: `node .github/scripts/dino-own-tests.mjs --scanners src/Dino/DinoReader.Core/StoreLayout.cs` prints the 4 classes `PreviewTabletWordsTests`, `StoreLayoutTests`, `StorePaneRulesTests`, `TourLayoutTests` and the scanner classes. `SettingsSubPage` (in `SettingsPage.cs`): `node .github/scripts/dino-own-tests.mjs src/Dino/DinoReader.App/SettingsPage.cs` prints `LifecycleSubscriptionTests` and `SettingsSonosPlaylistCountsTests` (the pages `AboutPage`, `AnimalSoundsPage`, `MusicSettingsPage`, `ReadingSpeedPage`, `ReportProblemPage`, `StoryLanguagesPage`, `UsageCountsPage` inherit it). For `SettingsPage.cs` those two classes are also scanner classes, so its 73 classes equal the scanner set (`GrownUpHeader.cs`, which has no test of its own, gives the same 73). The GitHub proof of inheritance is the final form's log line, which names the seven inheriting pages and says `own tests 1 ... their tests 2`; the proof that subclass tests get added to a pick is the unit tests in `dino-own-tests.test.mjs`. Own classes that are not scanners were seen on GitHub in the two earlier probes (`StoreLayout.cs`, `ResumableDownload.cs`), with the probe form of the program.

**Not yet verified, part A.**
- A job skipped on the head that carries an earlier pass: no such case was made on GitHub; the rule is read from `test-map.mjs` (`sameWork`, `feeding`).
- A pull request where `shared-own` picks a class has not run on GitHub yet.

*From review:* every important finding was fixed. They were high #1 to #4, fixed in 26014865e, and the medium pass (`reviews/s743a-medium.md`) judged those four fixes right; the medium and check passes found no important finding. The small findings were not fixed and are listed below.
- review read: `reviews/s743a-high.md` findings 7/7 "ownTests is 33 lines"
- review read: `reviews/s743a-medium.md` findings 4/4 "has no end boundary"
- review read: `reviews/s743a-check.md` findings 4/4 "the 8000-character split limits the printed line only"

#### Small review findings (not fixed)
- .github/scripts/ship-targets.mjs:372 `OWN_GROUPS` is defined twice (also in `test-map-areas.mjs`), and `dino-own` counts as one narrow group, so a pull request touching dozens of Dino files never falls back to the whole project (reviews/s743a-high.md #5)
- .github/scripts/test-map-areas.mjs:201 the "class run by no group" check counts the rest and whole-project groups, so it can hardly fail on the real list (reviews/s743a-high.md #6)
- .github/scripts/dino-own-tests.mjs:162 `ownTests` is 33 lines, over the 3-30 line limit (reviews/s743a-high.md #7)
- .github/scripts/dino-own-tests.mjs:265 a changed Dino file with no test of its own only prints a line and the run is green; a type used only through extension methods, reflection or XAML is not found by the name match (reviews/s743a-medium.md #1)
- .github/scripts/dino-own-tests.mjs:156 `readsFile` has no end boundary, so `App.cs` also matches `App.csproj`: more classes picked than needed, never fewer (reviews/s743a-medium.md #2)
- .github/scripts/dino-own-tests.mjs:218 the `--unshallow` fetch is wrong for a `--base` with no `origin/` prefix; `ship-targets.mjs` always passes `origin/main` (reviews/s743a-medium.md #3)
- .github/scripts/dino-own-tests.mjs:61 `where T : class` followed by an identifier can be read as a type declaration, which only widens the pick (not run to confirm) (reviews/s743a-medium.md #4)
- .github/scripts/dino-own-tests.mjs:277 the 8000-character split limits the printed line only, not the inner `dotnet test` command, so a very wide change fails loudly on the PC (reviews/s743a-check.md #1)
- tools/test-targets.ps1:214 the line printed for an unreadable change (`--base origin/main`) covers committed changes only and ignores the script's own `-Base` (read from the code, not run) (reviews/s743a-check.md #2)
- .github/scripts/test-map.mjs:789 `test-map.mjs run` puts every changed file on one command line without splitting, so over about 8000 characters `cmd.exe` refuses it (reviews/s743a-check.md #3)
- .github/scripts/dino-own-tests.mjs:241 `test-map.mjs run --group dino-own` (or `shared-own`) with no changed file exits with an error instead of running nothing (read from the code, not run) (reviews/s743a-check.md #4)

**B. The shared code Dino is built from**

*Built 2026-12-29 (cloud batch 1, PR #2733); GitHub's run and the review are below. The PC pass and GitHub's jobs are recorded under PC pass.*

**Touches, part B:** `.github/scripts/dino-own-tests.mjs` (over 20 lines), `.github/scripts/dino-own-tests.test.mjs` (over 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/workflows/tests.yml` (under 20 lines), `.claude/test-map.json` (over 20 lines), `tests/CLAUDE.md` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines)
**Waits for:** A (uses its program and its group)

- [x] **B1.** The same rule for `src/Shared/**` (427 `.cs` files; the folder lines run all Dino and shared tests today): own tests in `Shared.Tests`, `Shared.Windows.Tests` and `DinoReader.Tests`, and those of subclasses in both `src/Shared` and `src/Dino`. A test covers a shared base class with a Dino subclass.
- [x] **B2.** Before and after for three shared files, written here as in A5. (Written from counts of this batch's measuring script (a throwaway, not kept: it calls `ownTests` and `everyLineScanners` of the program for each file), see below; the GitHub time is under *Not yet verified, part B*.)

**Part B results (cloud batch 1, 2026-12-29).**

*How it works.* `dino-own-tests.mjs` now picks for every changed file under `src/Dino/` and `src/Shared/` in three projects (`PICK_PROJECTS`: `dino`, `shared`, `sharedwindows`; `--project` takes all three; the result has `dino`, `shared`, `sharedwindows`). Same type reader, same picker as part A: a changed file runs the classes that name a type it declares (only where the project can compile it: `Shared.Tests` no Dino file, `Shared.Windows.Tests` only Domain, Application and Infrastructure) or read it by name, and the classes of every type that inherits from a changed base class (an interface only with a method body), in `src/Shared` and `src/Dino` alike. `--scanners` adds the every-line scanners for a shared file too. The five `src/Shared/Sirous.Reading.*/**` lines now run `dino-own`, `shared-guards`, `shared-own` and `shared-debug-hooks` (plus `shared-windows-tests` on Domain, Application and Infrastructure only); `dino-own` and `shared-own` got `src/Shared/**` in their `tests` globs, so `test-map.mjs verify` asks again when another shared file joins.
- *The specific lines.* `AndroidRelease.props`: `dino-own`, `shared-own`, `scripts-node` (no test class reads it by name; the script tests do). `AndroidProguard.cfg`: `dino-own`, `shared-own` (no test reads it: the program names it as having no test of its own and runs the scanners). `SherpaOnnxVersion.props`: `dino-own`, `shared-own` (finds `SherpaVersionPinTests` by name), `shared-windows-tests` (the native runtime test loads that version), `scripts-node`. `AndroidSherpaPackaging.props`: `shared-own`, `scripts-node`. `PackConstants.cs`: the folder set plus `scripts-node`. `TestHooks.Dino.plist`: `dino-own` (finds `IosTestHookSchemeTests` by name), `shared-guards`, `shared-own`.
- *Scanners and debug hooks, read.* The `Shared.Tests` classes that read source as text are the four of `shared-guards` (they scan all of `src`; run on every line) and `LaunchUseTests`, which names the `Mobile.Shared` files it reads (found by name). `StallHookTests` and `TestHookCommandTests` read no file: they test `#if DEBUG` types, so they matter only when a file declares those types; the list cannot express that, so `shared-debug-hooks` (own workflow, Debug build, two classes) stays on every shared `.cs` line and is left off the props/cfg lines. `JOB_GROUPS.shared` in `ship-targets.mjs` now leaves `shared-debug-hooks` out: without `shared-tests` on the line, the `shared` job (Release) would have run it, and its classes do not exist in Release. The Dino scanners that read `src/Shared` by folder stay in `dino-scanners` and run on every line (the program does not tell which, so all of them).
- *Where `Shared.Windows.Tests` runs.* Only on Windows: the group `shared-windows-tests` (the whole project, one class, 3 tests; GitHub job `shared-windows` of `tests.yml`, `windows-latest`) stays on the Domain, Application and Infrastructure lines and `SherpaOnnxVersion.props`, never on `Documents` or `Mobile.Shared` (the project references neither). The program also names the picked Windows classes (`--project sharedwindows`), and on another system it exits 1 with `windows-only: <classes>`: they are never run, never counted as passed and never dropped silently on Linux. In the cloud and on a Linux runner no Windows class runs; the PC or the Windows job does.
- *The `shared` job's checkout* in `tests.yml` is now `fetch-depth: 0` (the small fix from part A: no `fatal: Not a valid object name origin/main` line).
- *The GitHub jobs for a pull request that changes only `src/Shared` files:* `dinoreader.yml` starts on `src/Shared/Sirous.Reading.{Domain,Application,Documents,Infrastructure,Mobile.Shared}/**` and the props/cfg files in its `paths`, and its `select` job picks `dino-own` (job `suite`); `tests.yml` starts on the same paths and picks `shared-own` and `shared-guards` (job `shared`); `shared-windows-tests` starts job `shared-windows`; `shared-debug-hooks.yml` starts on `src/**`. Read from the workflow files and `ship-targets.test.mjs` (which fails when a file the list sends to a group would not start its workflow); not run on GitHub yet.
- *Tests added* (`dino-own-tests.test.mjs`, `ship-targets.test.mjs`): a shared base class with a Dino subclass and a subclass of that (made-up sources); a shared file picks its own tests in all three projects; `Shared.Windows.Tests` is its own project and cannot name a type of `Mobile.Shared`; a shared file with no test of its own is named and picks no class; a shared interface pulls in implementers only with a method body; no class means no `dotnet test` and no empty filter, for all projects; the Windows classes are refused on a non-Windows system; shared files pick one `dino-own` group and `shared-guards shared-own`, `shared-debug-hooks` is not a `shared` job group.
- *Run here:* `node .github/scripts/dino-own-tests.mjs --project shared --run src/Shared/Sirous.Reading.Application/Reading/PackConstants.cs` started one `dotnet test` of `Shared.Tests` with the 6 classes it picked: 186 passed, 0 failed (exit 0).

*B2: before and after* (test classes picked; "before" = what the five folder lines ran: every class of `DinoReader.Tests` (396), of `Shared.Tests` (121) and of `Shared.Windows.Tests` (1); "after" = the measuring script over this branch's program, Dino = own + the 73 every-line scanners, Shared = own + the 4 guards, Windows = picked classes; the program counts are exact, `noOwn` is the file's own count of no test of its own). There is no shared base class with a Dino subclass in `src/Shared` today (checked with the program's own type reader over all 428 `.cs` files: the only shared bases have shared subclasses, `ReportedSystemLog` has one in `Mobile.Shared`), so the three files are: the interface with a method body that eight shared types implement, an ordinary class with its own tests, and one with none. The Dino-subclass case is held by the unit test, not by a real file.

| Changed file | Before (Dino + Shared + Windows) | After |
| --- | --- | --- |
| `Application/Reading/ISpeechReader.cs` (interface with body, 8 implementers, none in Dino) | 396 + 121 + 1 | 73 + 1 (+4 guards) + 1 |
| `Application/Reading/PackConstants.cs` (own tests) | 396 + 121 + 1 | 73 + 6 (+4 guards) + 0 |
| `Application/Activity/ActivityLog.cs` (no test of its own) | 396 + 121 + 1 | 73 + 0 (+4 guards) + 0, named as `no test of its own` |

Files with no test of their own: 200 of the 428 `.cs` files under `src/Shared` (`node` over all of them with `ownTests`; the program names each on its standard error as `no test of its own: <file>`; the list is not repeated here). Time of the test step in GitHub's job: before and after not measured for the shared job (no run of a pull request that changes a shared file exists in this batch's reach; the Dino job's 3 min 39 s before and 40 s after of part A are for Dino files); see *Not yet verified, part B*.

*PC pass (2026-12-29).*
- `test-map.mjs verify --head 56a6b64a4cc164c685bd6539e63cb2e176cada99` exits 0: 5 groups covered (`dino-no-test-books`, `scripts-node`, `scripts-node-owner`, `tools-selftests-root-pwsh`, `tools-selftests-scan-pwsh`). `test-map-areas.mjs` exits 0.
- On Windows, `dino-own-tests.mjs --project sharedwindows --run src/Shared/Sirous.Reading.Application/Reading/ISpeechReader.cs` picked `Shared.Windows.Tests.WindowsTargetTests`: 3 passed, 0 failed. For the same file `--project shared` listed 1 name and `--project dino --scanners` 73, the same as the table.
- What GitHub found that the cloud could not (no `pwsh` there): 13 checks of `tools/test-test-targets.ps1` still expected the whole-project groups for `src/Shared` files. The four expectations (a `Mobile.Shared` iOS file, the sherpa packaging props, Infrastructure, Domain) are now exact sets of the new groups; the self-test passes in `pwsh` and Windows PowerShell 5.1, and GitHub's `selftests (pwsh)` job passed on 56a6b64a4.

**Not yet verified, part B.**
- *Watch:* read the GitHub `test` and `shared` jobs (their log lines and the time of the test step) on the first pull request that changes a `src/Shared` file. The GitHub time of the test step for a shared file is not measured yet.

*From review (`reviews/s743b-high.md`, 0 important):* the small findings were not fixed.
- `dino-own-tests.mjs:267`: the picked `Shared.Windows.Tests` classes have no group of their own; the whole one-class project runs in job `shared-windows`, so nothing is dropped, but the pick itself is only printed.
- `dino-own-tests.mjs:24`: `PICK_PROJECTS` and `canCompileType` repeat `PROJECTS` and `canCompile` of `test-map-areas.mjs` (a circular import forbids the spread).
- `.claude/test-map.json:89`: a test that calls extension methods through an instance never names the static class, so a name match misses it (same limit as part A).
- `.claude/test-map.json:110`: the `Info.plist` line for `IosTestHookSchemeTests` still runs `dino-tests-1`.
- `ship-targets.mjs:337`: `shared-debug-hooks` is left out of the `shared` job by name; a second Debug-only group would need the same.

*Check pass (`reviews/s743b-check.md`, 0 important):* small, not fixed: `tools/test-test-targets.ps1:116` checks the command only, not that `SherpaVersionPinTests` is picked by it.
- review read: `reviews/s743b-high.md` findings 5/5 "Every picked Windows class is dropped"
- review read: `reviews/s743b-check.md` findings 1/1 "this self-test still passes"

**Verification:** `node .github/scripts/test-map.mjs run` and `verify`; `node .github/scripts/test-map-areas.mjs` exits 0. On a pull request that changes one Dino file, GitHub's `test` job log lists only that file's own test classes and the scanners. On one that changes `SettingsSubPage`, it also lists the classes that test its subclasses.

## Out of scope

- ClaudeSkills' own list: Slice 592 there built the same rule (2026-12-25, PRs #977 and #987).
- What the release runs: all tests, as today.
- Device, emulator and Windows VM checks.

## Review

- D:/ReadTheStupidText-worktrees/reviews/s743a-high.md
- D:/ReadTheStupidText-worktrees/reviews/s743a-medium.md
- D:/ReadTheStupidText-worktrees/reviews/s743a-check.md
- D:/ReadTheStupidText-worktrees/reviews/s743b-high.md
- D:/ReadTheStupidText-worktrees/reviews/s743b-check.md

#### For CLAUDE.md

Nothing to lift for part A: its rule is already in `tests/CLAUDE.md`, edited on this branch (Slice 743: docs/plan/slices/743-dino-file-runs-only-its-own-tests.md). Nothing for `README.md`.

Part B also has nothing to lift: its rule is in `tests/CLAUDE.md`, edited on this branch. Nothing for `README.md`.
