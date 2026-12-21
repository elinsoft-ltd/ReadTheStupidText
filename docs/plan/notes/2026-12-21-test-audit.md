# Test audit, 2026-12-21 (the ten reports, verbatim)

Read-only audit of every test file on `origin/main` 8d74e0cb5 by ten agents, one report each. The agents read every test name and opened bodies only where a verdict needed them; nothing was built or run. Slices 699 (parts E and F), 702 and 703 are planned from these lines. Counts on that commit: `DinoReader.Tests` 308 files and 3,875 test methods, `Shared.Tests` 121 and 1,179, `Shared.Windows.Tests` 1 and 3, Worker node tests 38 files and 924 cases, `.github/scripts` 31 and 674, 207 Dino device flows.

---

## Report: dino-00

### Audit: DinoReader.Tests, list dino-00 (79 files, 1033 [Fact]/[Theory])

#### Table
| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| ActionAfterQuoteTests | 19 | unit | reader-playback | yes | keep |
| AnimalCharacterTests | 16 | content | voices | yes | trim |
| AnimalFromBookTests | 9 | content+scanner | voices | yes | keep |
| AnimalGuessWordsRomanianTests | 2 | unit | voices | yes | trim |
| AnimalGuessWordsUkrainianTests | 1 | unit | voices | yes | trim |
| AnimalSoundClipTests | 19 | content+scanner | voices | yes | trim |
| AnimalSoundTests | 30 | unit | voices | yes | trim |
| AppConfigCrashReportsTests | 2 | unit | crash-reporting | yes | keep |
| AppConfigTests | 10 | unit | updates | yes | keep |
| AppCultureTests | 3 | unit | languages-translation | yes | keep |
| AspectFitTests | 4 | unit | other | no production caller | delete |
| AspectRatioViewSourceGuardTests | 5 | scanner(src/Dino/DinoReader.App/AspectRatioView.cs,one-file) | other | yes | keep |
| AttributeFallbackTests | 3 | unit | other | yes | keep |
| AudioAlignmentTests | 22 | integration | packs-download | yes | keep |
| AudioClipManifestTests | 3 | content | book-content | yes | trim |
| AudioCoverageTests | 15 | integration | build-ci | yes | keep |
| AudioPackDueTests | 3 | unit | packs-download | yes | keep |
| AudioPackStoreTests | 71 | integration | packs-download | yes | keep |
| AudioPackTests | 14 | integration+content | build-ci | yes | keep |
| AudioPackUsageTests | 10 | unit+scanner(worker-events) | usage-analytics | yes | keep |
| AuthoredVoiceTests | 9 | content | voices | yes | keep |
| AutoPlayRulesTests | 5 | unit+scanner(3-4-named-app/core-files) | reader-playback | yes | keep |
| AutomationIdAssignmentTests | 5 | scanner(src/Dino/DinoReader.App,recursive) | device-harness | yes | keep |
| BackCoverCardTests | 9 | unit | book-format | yes | keep |
| BackCoverPictureTests | 15 | integration+content | book-format | yes | keep |
| BackCoverTests | 26 | unit+content | book-format | yes | keep |
| BackCoverTextTests | 11 | unit | languages-translation | yes | keep |
| BackCoverThanksTests | 13 | unit+content | book-format | yes | duplicate(1) |
| BackInFlightTests | 1 | unit | other | yes | keep |
| BackgroundQueueTests | 21 | unit | packs-download | yes | keep |
| BeatCoverFactsTests | 4 | unit | shelf | yes | keep |
| BigShelfPlanTests | 6 | unit | device-harness | yes | keep |
| BookAccessTests | 27 | unit | store-purchase | yes | trim |
| BookBuilderTests | 34 | integration+content | build-ci | yes | trim |
| BookMatchTests | 6 | unit | book-format | yes | keep |
| BookPagePlanTests | 27 | unit | store-purchase | yes | keep |
| BookPlayNotesTests | 9 | unit | usage-analytics | yes | keep |
| BookSheetPlanTests | 12 | unit | shelf | yes | keep |
| BookTextCurrencyTests | 24 | unit+scanner(worker-events) | updates | yes | keep |
| BookUpdatePlanTests | 23 | unit | updates | yes | keep |
| BundledTranslationsTests | 19 | unit+integration | languages-translation | yes | keep |
| BusyGuardTests | 7 | unit | other | yes | keep |
| CancelledAudioLanguagesTests | 3 | unit | packs-download | yes | keep |
| ClipMissesTests | 5 | unit | usage-analytics | yes | keep |
| ConnectionCancelScopeTests | 6 | unit | packs-download | yes | keep |
| ContentStoreRouteTests | 6 | integration(git-process) | build-ci | yes | unsure |
| CornerLayoutTests | 16 | unit | shelf | yes | trim |
| CountdownHidePlanTests | 3 | unit | device-harness | yes | keep |
| DeferredRemeasureTests | 14 | unit | shelf | yes | keep |
| DinoIconFilesTests | 9 | content+scanner(docs,src,site,tools,alexa;recursive) | build-ci | yes | trim |
| DinoKeyMapTests | 22 | unit | other | yes | keep |
| DinoPlusPageTests | 18 | unit | store-purchase | yes | keep |
| DownloadCancelSlotTests | 3 | unit | packs-download | yes | keep |
| EditorLayoutTests | 6 | unit | other | no production caller | delete |
| FarsiClipKeyTests | 6 | integration+content | voices | yes | unsure |
| FarsiGlossaryTests | 8 | content | book-content | yes | duplicate(1) |
| FarsiMarksTests | 10 | content | book-content | yes | unsure |
| FirstBookPrefetchTests | 15 | unit | packs-download | yes | keep |
| FirstBookSwitchTests | 26 | unit+timers | packs-download | yes | keep |
| FirstBooksLoadCopyTests | 10 | unit | shelf | yes | keep |
| FirstBooksTests | 9 | unit | shelf | yes | trim |
| FlavourTests | 15 | unit | voices | yes | trim |
| FoldBookTests | 39 | unit+scanner(emulator-profiles) | reader-playback | yes | trim |
| FoldLayoutTests | 20 | unit | shelf | yes | keep |
| ForcedUpdateRulesTests | 11 | unit | updates | yes | keep |
| FreePreviewTests | 35 | unit | store-purchase | yes | keep |
| FullShelfPlanTests | 11 | unit+scanner(.maestro/dino,flat) | device-harness | yes | keep |
| GalleryTests | 33 | unit+integration | shelf | yes | trim |
| GateKeypadTests | 11 | unit | settings | yes | trim |
| GenderGuesserTests | 8 | unit | voices | yes | keep |
| GentleTextTests | 2 | content | book-content | yes | keep |
| HighResPackTests | 21 | integration+content | build-ci | yes | keep |
| HighResStateFileTests | 5 | integration | packs-download | yes | keep |
| HighResUpgradePlanTests | 17 | unit | packs-download | yes | trim |
| HighlightMarksTests | 3 | content | highlight | yes | keep |
| HoldGestureTests | 19 | unit | shelf | yes | keep |
| InsidePicturesTests | 4 | integration | build-ci | yes | keep |
| InstalledShelfAudioTests | 5 | unit | shelf | yes | keep |
| IosAppLanguagesTests | 5 | scanner(src/Dino/DinoReader.App) | languages-translation | yes | keep |

#### Delete (outdated) - 42 tests
All paths below are under tests/Dino/DinoReader.Tests unless they start with src/. "Dead" means `git grep -w` over src and tools finds only the declaration: the code compiles but nothing in the product calls it. Delete the dead production member with the test. Own books (the editor) were removed by Slice 278 (docs/plan/slices/278-dino-store-books-only.md:56).

| Where | Dead subject | Tests |
|---|---|---|
| EditorLayoutTests.cs:5-52 (whole file) | src/Dino/DinoReader.Core/EditorLayout.cs:16 (page editor) | 6 |
| AspectFitTests.cs:5-31 (whole file) | src/Dino/DinoReader.Core/AspectFit.cs:4 (app uses MAUI `Aspect.AspectFit`, PictureTextPages.cs:414) | 4 |
| FlavourTests.cs:6-118, 157-197 | FlavourGuess.cs:13 and FlavourTransform.cs:9: no caller outside their own files (CLAUDE.md:20 in Core still describes FlavourGuess) | 15 |
| GalleryTests.cs:289, 325, 370, 402 | StoryTitles.FromText, StoryDraft (x2), GalleryLayout.ShowsOverlay | 4 |
| GateKeypadTests.cs:35, 41 | ChoiceLabels.cs:8 `Unique` | 2 |
| AnimalSoundTests.cs:318 (A_grown_up_cow...), :337 (TheDraft_Carries...) | AnimalSounds.FlavourFor (AnimalSounds.cs:236), StoryDraft | 2 |
| AnimalSoundClipTests.cs:178 TheSlotFilterChange | one-off Slice 255 before/after comparison against AnimalSounds.WithSound (AnimalSounds.cs:98), which has no caller | 1 |
| BookAccessTests.cs:127 (also side assert :98) | BookAccess.UnpricedBooks (BookAccess.cs:389) | 1 |
| CornerLayoutTests.cs:185, 189 | CornerLayout.PillKeepsLabel (:173), BooksGeometry (:221). :206 also uses BooksGeometry at :209 (trim, not counted) | 2 |
| FoldBookTests.cs:210 | FoldLayout.SpreadAfterTurn (FoldLayout.cs:278). :265 also asserts dead BottomInset at :270-272 (trim) | 1 |
| FirstBooksTests.cs :63, :73 (ToDownload calls at :67, :77) | FirstBooks.ToDownload (FirstBooks.cs:38) | 2 |
| HighResUpgradePlanTests.cs:193 OnlyAPackageThatNeverParses... | HighResUpgradePlan.IsContentFault (:166) | 1 |
| AudioClipManifestTests.cs:79 ABookInTheStillToCleanList... | `BooksStillWithOrphans` is empty, so the loop never runs and SkipWhen is false: cannot fail | 1 |

Also trim: AnimalCharacterTests.cs:89 asserts the dead WithSound inside an otherwise useful test.

#### Duplicates - 4 tests
- BackCoverThanksTests.cs:146 Every_starter_keeps_the_hash = BookBuilderTests.cs:96 Check_PassesOnTheCommittedBooks (CheckHashes does `BookHash.Of(book) != ContentHash` over Books.Starters, tools/dino/DinoReader.BookBuilder/BookCommands.cs:225-231). 1
- FarsiGlossaryTests.cs:44 Every_shipped_book_writes_the_glossary_words_marked = the same Check (CheckFarsiGlossary, BookCommands.cs:375-378, identical query). 1
- DinoIconFilesTests.cs:135 NoIconFile_IsAnOldBookHugPicture is a subset of :158 NoPictureInTheRepo (manifest paths are all under alexa/site/src/tools, the feature graphic under docs; :152 scans all of them against the same hash list). 1
- BookBuilderTests.cs:129 TheValidationByBook_IsEmpty vs :123 EveryBookOfTheRepo_PassesTheStoreValidation: same books through Problems and ProblemsByBook (StoreValidation.cs:35, :49). Near-duplicate. 1
- (Dead anyway) GalleryTests.cs:363 has its own StoryDraftTests class beside StoryDraftTests.cs, another list's file: StoryDraft has no production caller, so that whole file is likely deletable too.

#### Not needed - 3 tests
- AnimalGuessWordsUkrainianTests.cs:9 and AnimalGuessWordsRomanianTests.cs:9: assert that four word lists contain one literal word each (restates the constants). The cedilla test is real. 2
- AnimalSoundClipTests.cs:220 TheSession_SpeaksOnlyUpToASlot: seven source-line `Contains`, including a log string; the planning behaviour is covered by ASlot_SplitsTheRead / Plan_IsAFlatList (:122). 1

#### Unsure - 4 items
- FarsiClipKeyTests.cs:161 TheLiveStorePack_Matches: skipped unless DINO_LIVE_FA_MANIFEST is set; nothing in the repo sets it (only slice docs mention it). Manual diagnostic for Slice 296; delete unless the owner uses it.
- FarsiMarksTests.cs:181 Stripping_the_marks_gives_back_the_earlier_plain_pigs_text: pins a hash of the pre-marking text (one-off migration check); any wording fix to the pigs book fails it.
- FarsiGlossaryTests.cs:68 The_sound_word_tool_unmarks...: guards tools/dino/sound-words-test, an offline Slice 145 experiment harness (its README).
- ContentStoreRouteTests.cs:28 ABookIsReadFromThisReposGit_WhileTheBaseStillTracksTheFolder (and :88 the NotGitLfs hint test): transition route from the move to the private store; unreachable once every PR base has no content/dino. I did not verify GitBaseline for another use.

#### Slow or heavy
- BookBuilderTests.cs:98 full `check` (builds all starters, validates all books); :125, :131 validate every store book; :331 `Task.Delay(2100)`.
- DinoIconFilesTests.cs:158 hashes every picture under docs, src, site, tools, alexa.
- FirstBookSwitchTests.cs:151, :177 250 ms real delays; :49, :63 real timers.
- AudioPackStoreTests (71 tests, real disk and zips; 30 s guard timeouts at :870-872, :999).
- ContentStoreRouteTests.cs:125 starts git processes. AudioClipManifestTests, FarsiClipKeyTests, HighResPackTests read or write many files.
- AutomationIdAssignmentTests.cs:19 scans the app folder recursively.

---

## Report: dino-01

### Audit dino-01: 77 files, 911 test methods

Method: all test names listed; bodies read only where a judgment needed them.

#### Table
| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| IosFirebasePlistTests.cs | 2 | scanner (one iOS plist) | build-ci | yes | keep |
| IosFlipBaselineGuardTests.cs | 5 | scanner (named .maestro, workflow, source files) | build-ci | yes | unsure |
| IosPrivacyStringsTests.cs | 4 | scanner (named files) | build-ci | yes | keep |
| IosUpdateTargetTests.cs | 1 | unit | updates | yes | keep |
| JoinAudioTests.cs | 11 | unit + content | book-content | yes | trim (duplicate) |
| KeptOwnedTests.cs | 9 | unit | store-purchase | yes | keep |
| KnownListingTests.cs | 7 | unit | store-purchase | yes | keep |
| LandscapeLayoutTests.cs | 23 | unit | shelf | yes | keep |
| LanguageAttributionTests.cs | 24 | unit | book-format | yes | keep |
| LanguageCastTests.cs | 10 | integration (disk) | voices | yes | trim |
| LanguageRulesTests.cs | 27 | unit | book-format | yes | trim |
| LatestWinsQueueTests.cs | 5 | unit | other | yes | keep |
| LatestWinsWorkerTests.cs | 2 | unit | other | yes | keep |
| LayoutPassTallyTests.cs | 6 | unit | reader-playback | yes | keep |
| LayoutSourceTallyTests.cs | 5 | unit | reader-playback | yes | keep |
| LeanSharedSwitchesTests.cs | 3 | scanner (two csproj) | build-ci | yes | trim |
| LibraryHardeningTests.cs | 16 | integration (disk) | book-format | yes | keep |
| LifecycleSubscriptionTests.cs | 5 | scanner (App, Mobile.Shared, Rtst.Mobile, recursive) | other | yes | keep |
| LineBreaksTests.cs | 1 | unit | book-format | yes | keep |
| ListenTallyTests.cs | 19 | unit | usage-analytics | yes | keep |
| ListenTrackFilesTests.cs | 18 | integration (disk) | tooling | yes | keep |
| ListenTrackTests.cs | 21 | integration (ffmpeg, disk) | tooling | yes | keep |
| LocalizedUiClickTests.cs | 3 | scanner (resx) | languages-translation | yes | delete |
| LocalizedUiSpeedLabelTests.cs | 1 | scanner (resx) | languages-translation | yes | keep |
| LocalizedUiTests.cs | 17 | scanner (resx, App *.xaml top level) | languages-translation | yes | trim (duplicate, dead key) |
| LockBadgePlacementTests.cs | 2 | unit | shelf | yes | keep |
| LockClockAreaTests.cs | 38 | unit | shelf | yes | keep |
| LockClockTests.cs | 18 | unit | shelf | yes | keep |
| LockScreenCardRulesTests.cs | 9 | unit | reader-playback | yes | keep |
| MainThreadSpanRecorderTests.cs | 8 | unit | reader-playback | yes | keep |
| MainThreadStallMeterTests.cs | 8 | unit | reader-playback | yes | keep |
| MusicDownloadQueueTests.cs | 21 | integration (disk) | music | yes | keep |
| MusicDownloadRulesTests.cs | 18 | unit | music | yes | keep |
| MusicPackFetcherTests.cs | 10 | integration (disk) | music | yes | keep |
| MusicPackStoreTests.cs | 8 | integration (disk) | music | yes | keep |
| MusicPlaylistTests.cs | 34 | unit | music | yes | keep |
| MusicPreviewRulesTests.cs | 9 | unit | music | yes | keep |
| MusicRowRulesTests.cs | 4 | unit | music | yes | keep |
| MusicTrackListTests.cs | 6 | unit | music | yes | keep |
| NativeNetworkFakes.cs | 0 | helper, no tests | other | yes | keep |
| NewBooksLayoutTests.cs | 6 | unit | shelf | yes | keep |
| NewBooksPushTests.cs | 31 | unit + scanner (src/Dino recursive) | notifications | yes | keep |
| NewBooksTests.cs | 17 | unit | shelf | yes | keep |
| NoBundledBooksTests.cs | 5 | scanner (.github recursive, App csproj) | build-ci | yes | keep |
| NoHardCodedUiTextTests.cs | 3 | scanner (DinoReader.App recursive) | languages-translation | yes | keep |
| NoSpeechEngineTests.cs | 10 | unit + scanner (DinoReader.App recursive) | voices | yes | keep |
| NotifyAskWaitCountTests.cs | 2 | scanner (two files) | usage-analytics | yes | keep |
| OfflineNoticeTests.cs | 14 | unit | store-purchase | yes | keep |
| OldVoicePacksTests.cs | 4 | integration (disk) | packs-download | yes | unsure |
| OnboardingDemoTests.cs | 24 | unit | other | yes | keep |
| OnboardingLayoutTests.cs | 10 | unit | other | yes | keep |
| OnboardingNonDemoFirstBookTests.cs | 7 | unit | other | yes | keep |
| OnboardingShapeTests.cs | 10 | unit | other | yes | keep |
| OpenLinkPlanTests.cs | 2 | unit | book-format | yes | keep |
| OwedShelfRebuildTests.cs | 7 | unit | shelf | yes | keep |
| OwnBooksCleanupTests.cs | 15 | integration (disk) | shelf | yes | unsure |
| OwnMusicStoreTests.cs | 10 | integration (disk) | music | yes | keep |
| OwnMusicTests.cs | 20 | unit | music | yes | keep |
| PackExpectationTests.cs | 8 | unit | packs-download | yes | keep |
| PackRepairTests.cs | 24 | unit | packs-download | yes | keep |
| PageOrderTests.cs | 4 | unit | book-format | yes | delete (with dead code) |
| PaidShelfAccessTests.cs | 16 | unit | store-purchase | yes | keep |
| ParentRecordingTests.cs | 16 | integration (disk) | recording | yes | keep |
| PartTakeCommitTests.cs | 11 | integration (disk) | recording | yes | keep |
| PartTakePlaybackTests.cs | 32 | integration (disk) | recording | yes | keep |
| PartTakesCollection.cs | 0 | helper, no tests | recording | yes | keep |
| PendingUiWorkTests.cs | 13 | unit | shelf | yes | keep |
| PictureBookSentenceDumpTests.cs | 6 | content | tooling | yes | keep |
| PictureSizeChoiceTests.cs | 6 | unit | packs-download | yes | keep |
| PictureTextBookTests.cs | 50 | integration (disk) | book-format | yes | trim (dead code) |
| PitchShifterTests.cs | 15 | unit | voices | yes | delete (with dead code) |
| PlayerHandOffTests.cs | 11 | unit | reader-playback | yes | keep |
| PlaylistMusicRulesTests.cs | 5 | unit | music | yes | keep |
| PlaylistRulesTests.cs | 21 | unit | playlists | yes | keep |
| PlaylistScreenRulesTests.cs | 2 | unit | playlists | yes | keep |
| PremadeAudioTests.cs | 22 | unit | reader-playback | yes | keep |
| PreviewPackTests.cs | 14 | integration (disk) | tooling | yes | keep |

#### Delete (outdated)
- `LocalizedUiClickTests.cs:13,29,53` (3 tests) can no longer fail. `ClickWordedKeys = []` (line 9), production `ClickWorded = []` (`src/Dino/DinoReader.App/Resources/Strings/AppResources.cs:62`), and no resx under `Resources/Strings` has a `...Click` key.
- `LeanSharedSwitchesTests.cs:31,52` (2 theories, 8 rows) guard only `src/Rtst/.../ReadTheStupidText.Mobile.csproj`. RTST is dropped, yet these sit in the Dino suite. Keep the Dino theory at :14.
- `PictureTextBookTests.cs:25-75,81,91,100,201` and `:208-273,424,430` (22 tests) test `PictureTextBook` members with no production caller: SplitPages/ImportPages, FillEmptySlots, WithPicture(PageDraft), IsPictureText(PageDraft), PlacePanel, PanelMaxHeight, SnapPanelHeight (`src/Dino/DinoReader.Core/PictureTextBook.cs:203-235`, `:27-114`). The app's `PlacePanel` is its own private method (`PictureTextPages.cs:355`). Editor removed (`src/Dino/DinoReader.App/CLAUDE.md:33`). Delete with the code.
- `PageOrderTests.cs` (4 tests): only caller is `StoryDraft` (`StoryDraft.cs:124-154`), and nothing in src or BookBuilder constructs `StoryDraft`. Delete with the code.
- `LanguageCastTests.cs:127`, `LanguageRulesTests.cs:204` (2 tests) exercise that same dead `StoryDraft`.
- `PitchShifterTests.cs` (15 tests): `PitchShifter` is reached only through `FlavourTransform` (`FlavourTransform.cs:32`), and `FlavourTransform.For` has no caller. `src/Dino/DinoReader.Core/CLAUDE.md:19` records it as waiting for a later deletion slice (FlavourTests, not in this list, goes with it).
- `LocalizedUiTests.cs:~95` trim only: the key list includes `Book_EditPages`, which nothing displays (only declared at `AppResources.cs:347`).

#### Duplicates
- `LocalizedUiTests.cs:153` `The_pages_hold_no_hard_coded_text` vs `NoHardCodedUiTextTests.cs:14`: the latter scans the same xaml recursively with a wider attribute list. Only difference: the former also flags a single-letter literal. 1 test.
- `JoinAudioTests.cs:158` `EveryPieceOfTheJoinedBooks...` vs `check-audio` in `.github/workflows/tools-selftests.yml:172` and `dino-store.yml:97`. It skips when manifests are LFS pointers (its own comment at :155-156 says so). 1 test.

#### Not needed
- None beyond the items above.

#### Unsure
- One-off migrations still wired into the app, so their tests are live; delete only when the owner drops the migration: `OwnBooksCleanupTests.cs` (15), `OldVoicePacksTests.cs` (4), `MusicPackStoreTests.cs:47,61` (legacy folder adoption, 2), old corner step in `OnboardingDemoTests.cs:198,210` (2), old asked key in `NewBooksPushTests.cs:44,82` (2).
- `IosFlipBaselineGuardTests.cs` (5): only checks the text of a simulator measurement flow and workflow (Slice 606). Deletable if that measurement is finished.
- `LifecycleSubscriptionTests.cs:30`: one of three scan roots is RTST Mobile; drop that root (no test count change).

#### Slow or heavy
- `ListenTrackTests.cs:128,152,163,185` start ffmpeg (a 90 s tone at :185); skipped where ffmpeg is missing.
- `MusicDownloadQueueTests.cs:247` (600 ms delay), `:411` (300 ms), `:457` (20 ms poll).
- Recursive source scans: `NoSpeechEngineTests`, `NoHardCodedUiTextTests`, `LifecycleSubscriptionTests`, `NewBooksPushTests.cs:65`.
- `JoinAudioTests.cs:158` loads every book when manifests are pulled.

---

## Report: dino-02

### Audit dino-02

#### Table

| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| PreviewShelfGuardTests.cs | 5 | scanner (DinoReader.App, one recursive *.cs pass) | store-purchase | yes | keep |
| PreviewTabletWordsTests.cs | 15 | unit | reader-playback | yes | keep |
| PriceAnswerJudgeTests.cs | 9 | unit | store-purchase | yes | keep |
| PriceMemoryTests.cs | 11 | integration (temp file in 1 test) | store-purchase | yes | keep |
| PriceProblemLedgerTests.cs | 10 | unit | store-purchase | yes | keep |
| PriceReadRetryTests.cs | 21 | unit | store-purchase | yes | trim (assert) |
| PriceReportTests.cs | 10 | unit | usage-analytics | yes | trim (3 not needed) |
| PriceRetryEndTests.cs | 19 | unit | store-purchase | yes | keep |
| PurchaseLagRetryTests.cs | 6 | unit | store-purchase | yes | keep |
| PurchaseStoreCodeTests.cs | 11 | unit + scanner (worker/ file) | usage-analytics | yes | keep |
| PurchaseTraceFileTests.cs | 5 | integration | store-purchase | yes | keep |
| PurchaseUsageTests.cs | 18 | unit + scanner (worker/ file) | usage-analytics | yes | keep |
| PurchasesHookPlanTests.cs | 2 | unit + scanner (.maestro/dino ios-*.yaml, top folder) | device-harness | yes | keep |
| RangeToBoxMapperTests.cs | 9 | unit | highlight | yes | keep |
| RateReminder/RateCardLifecycleTests.cs | 23 | unit | other | yes | keep |
| RateReminder/RateReminderScheduleTests.cs | 13 | unit | other | yes | keep |
| RateReminder/RateStoreWaitTests.cs | 5 | unit | other | yes | keep |
| ReadAloudServiceRulesTests.cs | 47 | unit | reader-playback | yes | duplicate (1) |
| ReadStartClockTests.cs | 4 | unit | usage-analytics | yes | keep |
| ReaderSchemaTests.cs | 13 | integration | book-format | yes | keep |
| ReadingChoicesTests.cs | 11 | unit | languages-translation | partly | trim (2 delete) |
| ReadingLayoutRulesTests.cs | 16 | unit | reader-playback | yes | keep |
| ReadingModesTests.cs | 51 | unit | reader-playback | partly | trim (2 delete) |
| ReadingMomentsTests.cs | 7 | unit + scanner (App reading sources) | reader-playback | yes | keep |
| ReadingPauseStateTests.cs | 7 | unit | recording | yes | keep |
| ReadingSpeedTests.cs | 6 | unit | reader-playback | yes | keep |
| RecordCommitTests.cs | 15 | integration | recording | yes | keep |
| RecordIntroRulesTests.cs | 10 | unit | recording | yes | keep |
| RecordPartsTests.cs | 34 | integration | recording | yes | keep |
| RecordRecorderRunTests.cs | 8 | unit (50 ms timeouts) | recording | yes | keep |
| RecordSplitTests.cs | 34 | integration | recording | yes | keep |
| RecordStepRulesTests.cs | 7 | unit | recording | yes | keep |
| RecordTakeCommitStepsTests.cs | 6 | integration | recording | yes | keep |
| RecordingLanguageTests.cs | 14 | integration | recording | yes | keep |
| RecordingMergeTests.cs | 18 | integration | recording | partly | trim (1 delete) |
| ReorderHoldTests.cs | 7 | unit | shelf | yes | trim (2 not needed) |
| ReorderPanTests.cs | 5 | unit | shelf | partly | trim (2 delete) |
| ReorderPerfSwitchesTests.cs | 4 | unit | device-harness | yes | keep |
| ReorderScrolledDropTests.cs | 10 | unit + scanner (2 App files) | shelf | yes | keep |
| ReorderUsageTests.cs | 24 | unit + scanner (worker/ file) | usage-analytics | yes | duplicate (1-2) |
| ReorderWiggleWindowTests.cs | 11 | unit | shelf | yes | keep |
| ReviewFixTests.cs | 17 | unit | voices | yes | keep |
| RomanianMatchingTests.cs | 8 | unit | voices | partly | trim (assert) |
| ScanLayoutTests.cs | 20 | unit | highlight | partly | trim (1 delete) |
| ScanRequestsTests.cs | 3 | unit | packs-download | yes | keep |
| ScandinavianGuessTests.cs | 4 | unit | languages-translation | no (production caller gone) | delete |
| ScrollAnchorRulesTests.cs | 8 | unit | shelf | yes | keep |
| SegmentTextLocatorTests.cs | 5 | unit | highlight | yes | keep |
| SentenceDumpTests.cs | 10 | content | tooling | yes | keep |
| SettingsLayoutTests.cs | 8 | unit | settings | partly | trim (1 delete) |
| SettingsSubscriptionTests.cs | 12 | unit | settings | yes | keep |
| SettleGateTests.cs | 5 | integration (timers) | store-purchase | yes | keep |
| SharedLookupTests.cs | 9 | integration (timers) | store-purchase | yes | keep |
| ShelfAudioLanguagesTests.cs | 5 | unit | packs-download | yes | keep |
| ShelfAudioNetworkTests.cs | 1 | unit | packs-download | yes | keep |
| ShelfAudioPlanTests.cs | 17 | unit | packs-download | yes | keep |
| ShelfDragSessionTests.cs | 13 | unit | shelf | yes | keep |
| ShelfLockRulesTests.cs | 10 | unit | shelf | yes | keep |
| ShelfMenuTipRuleTests.cs | 8 | unit | shelf | yes | keep |
| ShelfOrderTests.cs | 30 | integration | shelf | partly | trim (3 delete) |
| ShelfOrderUnreadableReportTests.cs | 3 | integration | shelf | yes | keep |
| ShelfPageRulesTests.cs | 9 | unit | shelf | yes | keep |
| ShelfRefreshRuleTests.cs | 4 | unit | shelf | yes | keep |
| ShelfRunBookTests.cs | 19 | integration (timers) | packs-download | yes | keep |
| ShelfScrollPlanTests.cs | 6 | unit | device-harness | yes | keep |
| ShelfTileChangeTests.cs | 10 | unit + scanner (2 App files) | shelf | yes | unsure (1) |
| ShelfTileEditTests.cs | 15 | unit | shelf | yes | keep |
| ShelfTitleChoiceTests.cs | 7 | unit | languages-translation | yes | keep |
| ShelfTitleRulesTests.cs | 17 | unit | shelf | partly | trim (5 delete) |
| ShelfUiPassTests.cs | 10 | unit | shelf | yes | keep |
| SilentBeatTests.cs | 10 | unit | reader-playback | yes | keep |
| SilentButtonGuardTests.cs | 9 | scanner (DinoReader.App, recursive) | usage-analytics | yes | keep |
| SonosLinkTests.cs | 9 | unit | sonos-alexa | yes | keep |
| SonosProofRenewalTests.cs | 20 | unit | sonos-alexa | yes | keep |
| SonosProofVaultTests.cs | 29 | unit (fakes) | sonos-alexa | yes | keep |
| SoundPillHookPlanTests.cs | 6 | unit | device-harness | yes | keep |

Total: 76 files, 937 tests.

Method: test names of all 76 files read; bodies read only where a judgment needed them; production use checked by searching src/ and tools/ (excluding src/Rtst) for each type and public member the tests call. No tests were run. All paths below are under tests/Dino/DinoReader.Tests unless they start with src/.

#### Delete (outdated) - 21 tests

1. ScandinavianGuessTests.cs:11,22,31,37 (4, whole file). ScriptLanguageGuesser.Guess (src/Dino/DinoReader.Core/ScriptLanguageGuesser.cs:11) has no production caller; the only other mention in src is a doc comment in UkrainianRules.cs:5. LanguageRulesTests.cs (not my list) also references it, and check-reader-schema.test.mjs names it, so deleting the source file needs those checked.
2. ReadingChoicesTests.cs:85,97 (2). WizardSteps is referenced by no other file in src; the own-book wizard was removed by Slice 278 part A (commit 127116028).
3. ShelfTitleRulesTests.cs:55,65,75,81,89 (5). ShelfTitleRules.PillWidth (src/Dino/DinoReader.Core/ShelfTitleRules.cs:49) has no caller; src/Dino/DinoReader.App/ShelfHeader.cs:9 says "The Grown-ups pill is gone".
4. ShelfOrderTests.cs:22,26,30 (3). ShelfOrder.MoveBefore (ShelfOrder.cs:34) is called by nothing; only a doc comment (ShelfReorderView.cs:11) names it.
5. ReorderPanTests.cs:14,26 (2). ReorderPan.StartsDrag (ReorderPan.cs:19) has no caller; Slice 665 uses ReorderHold.Decide (ShelfReorderTiles.cs:557,603). ThresholdFor and FingerOnSurface tests stay.
6. RecordingMergeTests.cs:396 (1). StoryRecordings.MergeablePages / WithMerged (StoryRecordings.cs:382,389) have no caller; only the clip versions are used.
7. ScanLayoutTests.cs:175 (1). ImportedText.SplitByPages (ImportedText.cs:34) has no caller.
8. SettingsLayoutTests.cs:17 (1 theory). SettingsLayout.StoreColumns (SettingsLayout.cs:28) has no caller. I did not check where the store's column count is decided now.
9. ReadingModesTests.cs:591 (1). StoryDraft.MarkPicturesAsPages and Story.NewOwnBook have no production caller (StoryDraft is referenced by no other src file).
10. ReadingModesTests.cs:140 (1). LineWrapper.CountLines (LineWrapper.cs:78) is used only by tests. (It also serves as the expected-value helper at :247,:509,:524, so the method must stay while those do.)

Trim only (no test removed): ReadingModesTests.cs:347-356 goes through the dead StoryDraft although the assertion is about Story.Mode; RomanianMatchingTests.cs:75-76 asserts the uncalled FlavourGuess.Guess and ScriptLanguageGuesser.Guess; PriceReadRetryTests.cs:209 asserts the uncalled BookAccess.UnpricedBooks; ScanLayoutTests.cs:44 asserts the uncalled HasScannedPages.

#### Duplicates - 3 tests

- ReadAloudServiceRulesTests.cs:398 repeats :294. Same sequence (Playing, ForegroundEntered, Off not immediate, GraceElapsed -> Stop); Running() at :147 is the same setup plus Applied.
- ReorderUsageTests.cs:242 repeats :99 and does not test what its name says: Feed (:58-60) builds the meter with the same interval it feeds, so there is no "60 fps cap on a 120 Hz panel". :99 does it properly.
- ReorderUsageTests.cs:265 overlaps :114 (gap over the ceiling counts for nothing). Only the "callback before Begin" part is new: merge.

#### Not needed - 5 tests

- PriceReportTests.cs:60,69 (2 theories). PriceReport.IsShownDetail / IsRecoveredDetail (PriceReport.cs:82 on) are validators no production code calls, so they test a C# mirror, not what the app sends or what the Worker accepts.
- PriceReportTests.cs:97 (1). Asserts a constant is in FallbackReason.All.
- ReorderHoldTests.cs:9,12 (2). Restate the constants HoldMs=500 and HoldSeconds=0.5.

#### Unsure - 2 tests

- ShelfTileChangeTests.cs:50. Reads ShelfTileSync.cs for the literal "RangeRemoveIsSafe => false;". It guards a decision, but only as source text.
- ReorderScrolledDropTests.cs:68. Asserts names such as "LiftedId" are absent from ShelfReorderView.cs; guards a finished fix (Slice 628) and can only fail if the same names return.

Kept on purpose: the other source scanners (PreviewShelfGuard, ReorderScrolledDrop wiring, ShelfTileChange :35, SilentButtonGuard, PurchasesHookPlan, the Worker-list checks) cover App or Worker code these tests cannot load. ReadingMomentsTests.cs:103 is a file-size rule, not a behaviour test.

#### Slow or heavy

No sleep or timer over 500 ms is waited on in the normal path. Real short timers: SharedLookupTests.cs:44-154 (30-50 ms), SettleGateTests.cs:7 (80 ms), RecordRecorderRunTests.cs:42,51 (50 ms), ShelfRunBookTests.cs:190 (Task.Delay 50). The 5 s and 30 s values are safety limits. Heavier: SentenceDumpTests (builds store books), SilentButtonGuardTests and PreviewShelfGuardTests.cs:~60 (read all App sources), the recording tests (temp folders, zips).

#### Also noticed

- src/Dino/DinoReader.App/CLAUDE.md:90 tells agents to size the header title from ShelfTitleRules.PillWidth, which nothing calls now.
- src/Dino/DinoReader.App/ShelfReorderView.cs:11 says the move is done by ShelfOrder.MoveBefore, which nothing calls.

---

## Report: dino-03

### Audit dino-03: tests/Dino/DinoReader.Tests (76 files, 994 [Fact]/[Theory] methods)

Coverage: every file counted and classified; files with findings were body-read. Many pure-unit files (SoundPill*, Speaker*, StoreLayout, StoreKit2, Subscription*, StorySegmenter, StoryTranslation and similar) were judged from method names and greps only, not every body, so their keep verdict is weaker. 'subject exists' rests on the types compiling into the test project; tests were not run.

#### Table
| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| SoundPillText | 9 | unit | reader-playback | yes | keep |
| SoundStatusPillState | 10 | unit | reader-playback | yes | keep |
| SpeakerAttributor | 35 | unit | reader-playback | yes | keep |
| SpeakerFirst | 27 | unit | reader-playback | yes | keep |
| StarterStory | 7 | content | book-content | yes | keep |
| StarterUpdate | 39 | content | book-content | yes | keep |
| StatusBarIcons | 3 | unit | other | yes | keep |
| StoreBodyReader | 9 | integration | store-purchase | yes | keep |
| StoreCatalogAudio | 4 | unit | store-purchase | yes | keep |
| StoreCatalog | 20 | unit | store-purchase | yes | keep |
| StoreClientQuickSwitchWiring | 6 | integration | store-purchase | yes | keep |
| StoreContract | 6 | scanner (contracts/store, worker) | store-purchase | yes | keep |
| StoreDownloadRun | 12 | unit | store-purchase | yes | keep |
| StoreErrorText | 4 | unit | store-purchase | yes | keep |
| StoreEveryFieldFixture | 4 | unit+scanner (one App file) | store-purchase | yes | duplicate (part) |
| StoreFakeRequestPlan | 3 | unit | store-purchase | yes | keep |
| StoreFilterSelection | 11 | unit | store-purchase | yes | keep |
| StoreFilter | 19 | unit+content | store-purchase | yes | keep |
| StoreFreeFirst | 13 | unit+scanner (DinoReader.App, named files) | store-purchase | yes | keep |
| StoreHome | 15 | unit | store-purchase | yes | keep |
| StoreKit2Answers | 25 | unit | store-purchase | yes | keep |
| StoreLayout | 45 | unit | store-purchase | yes | keep |
| StoreListChangeGuard | 8 | scanner (DinoReader.App, named files) | store-purchase | yes | keep |
| StoreListingBlurbTheme | 22 | unit | store-purchase | yes | duplicate (part) |
| StoreListingRules | 8 | unit | store-purchase | yes | keep |
| StoreOutputFolderCollection | 0 | unit | store-purchase | yes | keep |
| StorePaneRules | 18 | unit | store-purchase | yes | keep |
| StorePriceCoordinator | 16 | integration | store-purchase | yes | keep |
| StoreRecovery | 35 | unit | store-purchase | yes | duplicate (part) |
| StoreRestoreRules | 17 | unit | store-purchase | yes | keep |
| StoreRowRestore | 4 | unit | store-purchase | yes | keep |
| StoreStory | 29 | content | book-content | yes | trim |
| StoreTag | 8 | unit | store-purchase | yes | keep |
| StoreUsage | 5 | unit+scanner (worker/events) | usage-analytics | yes | keep |
| StoreValidationStage | 13 | content | book-format | yes | keep |
| StoryBackup | 18 | integration | book-format | yes | keep |
| StoryDraft | 12 | unit | other | yes | keep |
| StoryEndingLine | 5 | unit | book-format | yes | keep |
| StoryLanguageSet | 10 | unit | languages-translation | yes | keep |
| StoryPackage | 15 | integration | book-format | yes | keep |
| StorySegmenter | 25 | unit | book-format | yes | keep |
| StoryTileShownKeyGuard | 6 | scanner (DinoReader.App, named files) | shelf | yes | unsure |
| StoryTranslation | 22 | unit | languages-translation | yes | keep |
| SubscriptionAccess | 40 | unit | store-purchase | yes | keep |
| SubscriptionCard | 20 | unit | store-purchase | yes | keep |
| TabletCardLayout | 7 | unit | other | yes | keep, minor not-needed |
| TabletPageLayout | 10 | unit | other | yes | keep, minor not-needed |
| TestCheckAsk | 5 | unit | other | yes | keep |
| TextDirection | 1 | unit | languages-translation | yes | keep |
| TextInPictures | 15 | content | book-format | yes | duplicate (part) |
| TileMenuRule | 1 | unit | shelf | yes | keep |
| TitleBarTone | 3 | unit | other | yes | keep |
| TitleEndingPieces | 14 | unit | book-format | yes | keep |
| TortoiseOwlLine | 2 | unit | other | yes | keep |
| TourGeometry | 6 | unit | other | yes | keep |
| TraitFallback | 3 | unit | voices | yes | keep |
| TranslatedStory | 13 | unit | languages-translation | yes | keep |
| TurkishLanguage | 7 | unit | languages-translation | yes | keep |
| UiBoldRules | 4 | unit | other | yes | keep |
| UiUsage | 20 | unit+scanner (worker/events) | usage-analytics | yes | keep |
| UnreadableStoryFallback | 12 | unit | book-format | yes | keep |
| UsageContext | 18 | unit+scanner (worker/events) | usage-analytics | yes | duplicate (part) |
| UsageEvent | 35 | unit+scanner (worker/events) | usage-analytics | yes (FromLegacy group: no app caller) | delete (part) |
| UsageFallbackPartD | 3 | unit+scanner (worker/events) | usage-analytics | yes | keep |
| UsageFallback | 8 | unit+scanner (worker/events) | usage-analytics | yes | duplicate (part) |
| UsagePlanState | 14 | unit | usage-analytics | yes | keep |
| UsagePlayback | 16 | unit+scanner (DinoReader.App recursive, worker) | usage-analytics | yes | keep |
| UsageQueueEdit | 7 | unit | usage-analytics | yes | keep |
| UsageQueueTrim | 5 | unit | usage-analytics | yes | keep |
| VoiceCountTiming | 5 | unit | reader-playback | yes | keep |
| WindowLayout | 4 | unit | other | yes | keep |
| WindowMinimum | 3 | unit | other | yes | keep |
| WindowPlacement | 21 | unit | other | yes | keep |
| WindowShape | 28 | unit | other | yes | trim |
| WorkerEventsSource | 0 | helper (reads worker/events) | usage-analytics | yes | keep |
| WrittenLines | 22 | content | book-format | yes | keep |

All paths below are under D:/ReadTheStupidText/tests/Dino/DinoReader.Tests unless stated.

#### Delete (outdated)
- UsageEventTests.cs:~237-277, three theories (An_intro_saved_with_four_steps..., An_intro_saved_with_six_steps..., A_saved_step_outside_the_list_is_clamped...), 3 methods / 21 cases. They test IntroSteps.FromLegacy, FromSixSteps and Clamp (src/Dino/DinoReader.Core/UsageEvent.cs:346-365). `git grep` finds no caller in src or worker outside those definitions (FromLegacy calls FromSixSteps calls Clamp). Dead production code with its tests; delete both together.
- No skipped tests (no `Skip =`).

#### Duplicates (8 methods)
1. StoreRecoveryTests.cs:41-50 An_HTTP_request_error_names_the_cause: its 4 rows are all in A_named_transport_error_maps... (254-269), which also checks retry. Delete the older one. 1
2. StoreEveryFieldFixtureTests.cs:35 A_listing_with_every_optional_field_set_is_read_whole overlaps StoreContractTests.cs:67 ThePaidBook_GivesEveryFieldItsFixtureValue. 1
3. StoreEveryFieldFixtureTests.cs:53 The_card_shows_at_most_two... same rule as StoreTagTests.cs:52 ACard_ShowsAtMostTwoBadges_InListOrder. 1
4. StoreListingBlurbThemeTests.cs:136 A_theme_name_or_wire_id_is_read repeats lines 27-35; only the " Bedtime " row is new (move it, delete the method). 1
5. UsageFallbackTests.cs:108 The_Worker_takes_exactly_the_areas_and_reasons... is identical to tests/Shared/Shared.Tests/UsageFallbackTests.cs:81. 1
6. UsageContextTests.cs:243-244 (READING_LANGUAGES line inside a larger test) repeats the stronger UsageEventTests.cs:302. Delete the line; comment says "fifteen codes", there are 20. 1 (partial)
7. TextInPicturesTests.cs:~103-111 Good_Enough_is_not_flagged_in_its_built_package repeats the Good Enough assertion at 94-101. 1
8. WindowShapeTests.cs:75 On_windows_the_existing_rules_see... and :88 The_window_rule_and_the_pages_rules... assert the same pair of equalities. 1
Partial, not counted: StoreRecoveryTests.cs:273 http status causes repeat rows of :41 (adds IsRetryable; fold into one); :374 wait schedule overlaps :184.
Not a test duplicate: WorkerEventsSource.cs is copied identically into Shared.Tests (helper, 0 tests). Dino and Shared TextDirectionTests test two different implementations.

#### Not needed
- StoreEveryFieldFixtureTests.cs:69 The_same_check_fails_on_the_pre_805_badge: tests the test's own helper against a hard-coded string. 1
- TabletCardLayoutTests.cs:8 and :31, TabletPageLayoutTests.cs:84: restate constants. 3
### Trim (heavy redundancy)
- StoreStoryTests.cs:151-290, ten theories *_GivesEachCharacterAVoiceOfTheirGender_InEveryLanguagesRoster over 20 languages = 200 cases. The helper (:301-308) uses `language` only in the failure message; commit cd6ac96d6 (Slice 663a) removed per-language casting. 190 cases redundant; names and comments are false. Make each a Fact (some also assert the same genders twice).
- WindowShapeTests.cs:11 Sizes() gives 143 rows used by 4 theories (:51, :59, :97, :110) = 572 cases.

#### Unsure
- StoryTileShownKeyGuardTests.cs: The_shown_key_is_the_expression_only_not_its_doc_text mostly checks the test's own helper. 1
- StoreListChangeGuardTests (8) and the source checks in StoreFreeFirstTests: fragile source-text assertions, but no behaviour test can replace them (MAUI types are not compiled here). Kept.
- UsagePlaybackTests.cs:170-198: crash-report tests filed under usage; the second also asserts RTST behaviour.

#### Slow or heavy
- Real timers below 500 ms, timing sensitive: StoreBodyReaderTests.cs:79-111 (50-300 ms), StorePriceCoordinatorTests.cs:96-260 (30-200 ms), StoreClientQuickSwitchWiringTests.cs:15-132 (40-120 ms; the 10 s delay is cancelled).
- StoreStoryTests rebuilds store books in most tests (200 times in the gender theories alone).
- Real zip/disk: StarterStory, StarterUpdate, StoryBackup, StoryPackage, TextInPictures (BuildAllAsync), StoreValidationStage.
- Big reads: StoreFilterTests.cs:159 (every book.json, recursive), UsagePlaybackTests.cs:161 (all DinoReader.App .cs, recursive).
- No sleep or real timer over 500 ms that actually elapses; no process starts seen.

---

## Report: shared-00

### Shared.Tests audit, list shared-00

61 files read, 56 test classes, 5 helper files, 550 [Fact]/[Theory] methods (InlineData rows not expanded).
Method names were read for all files; bodies only where a judgment needed them.

#### Table
| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| AsyncGuardScanner.cs | 0 | helper (no tests) | build-ci/other | yes | keep |
| AsyncGuardTests.cs | 8 | scanner (src/Dino, src/Shared, recursive; plus detector units) | build-ci | yes | keep |
| AudioChunkSweepTests.cs | 4 | unit | reader-playback | yes | keep |
| BackgroundWorkTests.cs | 11 | integration (short delays) | crash-reporting | yes | keep |
| CappedBodyReaderTests.cs | 3 | unit | other | yes | keep |
| Crashes/CallStackTreeCapTests.cs | 11 | unit | crash-reporting | yes | trim |
| Crashes/CrashConfigTests.cs | 2 | unit | crash-reporting | yes | keep |
| Crashes/CrashDedupeTests.cs | 12 | integration (disk) | crash-reporting | yes | keep |
| Crashes/CrashFactsTests.cs | 29 | integration (disk) | crash-reporting | yes | keep |
| Crashes/CrashReportJsonTests.cs | 8 | unit | crash-reporting | yes | keep |
| Crashes/CrashReviewFixTests.cs | 7 | integration (disk) | crash-reporting | yes | keep |
| Crashes/InstallChannelTests.cs | 10 | unit | crash-reporting | yes | keep |
| Crashes/LogUserTextTests.cs | 4 | integration (disk) | crash-reporting | yes | keep |
| Crashes/PendingCrashStoreTests.cs | 13 | integration (disk) | crash-reporting | yes | keep |
| Crashes/ReportCodeTests.cs | 11 | unit | crash-reporting | yes | keep |
| Crashes/RollingLogFileTests.cs | 4 | integration (disk) | crash-reporting | yes | keep |
| Crashes/TraceLinesTests.cs | 5 | unit | crash-reporting | yes | keep |
| Crashes/UncleanExitFactsTests.cs | 13 | integration (disk) | crash-reporting | yes | keep |
| Crashes/UncleanFollowUpTests.cs | 11 | integration (disk) | crash-reporting | yes | keep |
| CropRectTests.cs | 3 | unit | other | yes | keep |
| DocumentTextExtractorTests.cs | 5 | integration (disk) | other | yes | keep |
| DocxTextExtractorTests.cs | 4 | integration (disk) | other | yes | keep |
| EngineCacheTests.cs | 12 | integration (threads, sleep) | voices | yes | keep |
| EngineLanguageCodesTests.cs | 2 | unit | languages-translation | yes | keep |
| FallbackGuardScanner.cs | 0 | helper (no tests) | build-ci/other | yes | keep |
| FallbackGuardTests.cs | 24 | scanner (src/ recursive via git ls-files, starts git) + detector units | build-ci | yes | keep |
| FallbackPartCTests.cs | 8 | unit | usage-analytics | yes | keep |
| FallbackPartDTests.cs | 2 | unit | usage-analytics | yes | keep |
| FallbackSinkTests.cs | 13 | unit | usage-analytics | yes | keep |
| FarsiDropAcceptanceTests.cs | 1 | integration (needs model pack; no-op without it) | voices | yes | delete |
| FarsiEzafeTests.cs | 17 | unit | voices | yes | keep |
| FileSentenceStoreTests.cs | 7 | integration (disk) | reader-playback | yes | keep |
| FirstPieceCutTests.cs | 23 | unit | reader-playback | yes | keep |
| GenerationWindowPlanTests.cs | 6 | unit | reader-playback | yes | keep |
| HeadStartRunTests.cs | 7 | unit | reader-playback | yes | keep |
| HighlightCheckTextTests.cs | 5 | scanner (tools/phone/checks, .maestro/rtst; named files) | highlight | yes | delete |
| ImageTextReadingTests.cs | 11 | unit | reader-playback | yes | keep |
| IosOcrGeometryTests.cs | 2 | unit | other | yes | keep |
| JavaExceptionFakes.cs | 0 | helper (no tests) | build-ci/other | yes | keep |
| KokoroNanRescueTests.cs | 19 | unit (one marker file) | voices | yes | keep |
| KokoroStorytellerTests.cs | 26 | unit | voices | yes | trim |
| LineReflowTests.cs | 25 | unit | book-format | yes | keep |
| MainThreadStub.cs | 0 | helper (no tests) | build-ci/other | yes | keep |
| Net/HttpErrorClassifierTests.cs | 10 | unit | other | yes | keep |
| NordicLanguageTests.cs | 5 | scanner (packs workflow file) | languages-translation | yes | keep |
| NorwegianVoicesTests.cs | 9 | scanner (.github packs workflow) | voices | yes | duplicate |
| OcrLayoutTests.cs | 11 | unit | other | yes | duplicate |
| OcrLogicTests.cs | 46 | unit | other | yes | keep |
| OcrPackTests.cs | 8 | unit | packs-download | yes | keep |
| PackDownloadGateTests.cs | 3 | integration (timers) | packs-download | yes | keep |
| PackDownloadHostCollection.cs | 0 | helper (no tests) | build-ci/other | yes | keep |
| PackDownloadHostLabelTests.cs | 7 | unit | packs-download | yes | keep |
| PackDownloadLogGlobalSinkTests.cs | 1 | unit | packs-download | yes | keep |
| PackDownloadLogTests.cs | 6 | unit (fake stream) | packs-download | yes | keep |
| PackFailureDecisionTests.cs | 6 | unit | packs-download | yes | keep |
| PackKeepAlivePolicyTests.cs | 3 | unit | packs-download | yes | keep |
| PackResumeTests.cs | 19 | integration (short delays) | packs-download | yes | keep |
| PackStallWatchTests.cs | 8 | unit (fake clock) | packs-download | yes | keep |
| PackVersionFoldersTests.cs | 11 | integration (disk) | packs-download | yes | keep |
| PackVersionsTests.cs | 1 | unit | packs-download | yes | keep |
| PausedNoticePolicyTests.cs | 8 | unit | notifications | yes | keep |

#### Delete (outdated) - 6 tests
- tests/Shared/Shared.Tests/HighlightCheckTextTests.cs:8-85 (5 tests): guards the text typed by tools/phone/checks/highlight.ps1 (header line 1 `Apps=rtst`) and .maestro/rtst/sentence-highlight.yaml. Both are RTST checks; RTST is dropped. Line 52 test also only replays a historical device-log case (Slice 319).
- tests/Shared/Shared.Tests/FarsiDropAcceptanceTests.cs:50-54 (1 test): returns early (passes) unless RTST_FA_PACK_DIR is set; git grep finds the variable nowhere in .github, tools or scripts, so in automation it cannot fail. Needs the RTST piper-fa pack; no Dino speech engine.

#### Duplicates - 2 tests (plus partial overlap)
- tests/Shared/Shared.Tests/OcrLayoutTests.cs:100-109 `PackVersions_IsNewer_ComparesNumerically` = tests/Shared/Shared.Tests/PackVersionsTests.cs:7-17 (same method PackVersions.IsNewer; rows ("1","1.0",false), ("1","1",false) identical, the rest same branches). Delete the OcrLayout one (1 test).
- tests/Shared/Shared.Tests/NorwegianVoicesTests.cs:101-105 `SupertonicDoesNotServeNorwegian`: nb and sv are already asserted by :34-44, which loops every AppLanguage against the workflow list (1 test).
- Partial, trim only: tests/Shared/Shared.Tests/KokoroStorytellerTests.cs:46-53 and :89-97 both assert unique ids and speaker ids for the English voices (:46 adds the 0..27 range).
- Partial: FallbackPartCTests.cs:49 and FallbackPartDTests.cs:25 repeat the same `FallbackReason.All` distinct assertion.
- Not a code duplicate: Crashes/CrashConfigTests.cs:8-31 has the same 10 JSON cases as tests/Dino/DinoReader.Tests/AppConfigCrashReportsTests.cs:9-30, but on UsageConfig (RTST only, used by Mobile.Shared/Usage/RtstUsage.cs:29) versus Dino's AppConfig. So the Shared copy is redundant for Dino (2 tests).

#### Not needed - 1 test
- tests/Shared/Shared.Tests/Crashes/CallStackTreeCapTests.cs:105-112 `TheOldCapCutTheStoredTreeBeforeTheHeavyBranch`: slices the test's own fixture string (`pretty[..Cap]`) and calls no production code.

#### Unsure
Partial reach: Dino has no speech engine (src/Dino/DinoReader.App/CLAUDE.md:34, NoSpeechEngineTests; Android/iOS build NO_SPEECH_ENGINES) and no reference to document/OCR/translation services. These are RTST-only subjects, outside the delete count because the code still exists:
- AudioChunkSweepTests - RTST-only subject
- CrashConfigTests - RTST-only subject
- CropRectTests - RTST-only subject
- DocumentTextExtractorTests - RTST-only subject
- DocxTextExtractorTests - RTST-only subject
- EngineCacheTests - RTST-only subject
- EngineLanguageCodesTests - RTST-only subject
- FarsiEzafeTests - RTST-only subject
- FileSentenceStoreTests - RTST-only subject
- FirstPieceCutTests - RTST-only subject
- GenerationWindowPlanTests - RTST-only subject
- HeadStartRunTests - RTST-only subject
- ImageTextReadingTests - RTST-only subject
- IosOcrGeometryTests - RTST-only subject
- KokoroNanRescueTests - RTST-only subject
- KokoroStorytellerTests - RTST-only subject
- NordicLanguageTests - RTST-only subject (unsure for NaturallyReadableMatchesTheShippedPacks)
- NorwegianVoicesTests - RTST-only subject
- OcrLayoutTests - RTST-only subject
- OcrLogicTests - RTST-only subject
- OcrPackTests - RTST-only subject
- FallbackPartCTests scanner-wrapper tests - RTST-only subject
- FallbackSinkTests translation/silent-take tests - RTST-only subject
- PackDownload*/PackFailureDecision/PackStallWatch/PackVersionFolders/PausedNotice - unsure: Dino music uses PackDownloadHost and starts PackResumeWatcher, but the voice-pack download paths have no Dino caller that I found (not traced fully).

#### Slow or heavy
- AsyncGuardTests.cs:19 and FallbackGuardTests.cs:19 read every .cs file under src; FallbackGuardTests.cs:35 and its listing helper start git processes.
- EngineCacheTests.cs:230 Thread.Sleep(50) (:204 also a concurrency test).
- BackgroundWorkTests.cs:114,137; PackDownloadGateTests.cs:14; PackResumeTests.cs:72,216: short Task.Delay, all under 500 ms.
- FarsiDropAcceptanceTests: real neural synthesis, only when the env var is set.
- No sleep over 500 ms found.

---

## Report: shared-01

#### Table

| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| tests/Shared/Shared.Tests/PdfTextExtractorTests.cs | 4 | unit | other | yes | unsure |
| tests/Shared/Shared.Tests/PerReadFallbacksTests.cs | 5 | unit | usage-analytics | yes | keep |
| tests/Shared/Shared.Tests/PhraseSplitterTests.cs | 9 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/PiperTokenGuardTests.cs | 7 | integration | voices | yes | keep |
| tests/Shared/Shared.Tests/PiperTokensTests.cs | 21 | unit | voices | yes | keep |
| tests/Shared/Shared.Tests/PlaybackRateTests.cs | 6 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/PositionedOcrTests.cs | 9 | unit | other | yes | unsure |
| tests/Shared/Shared.Tests/PositionedTextTests.cs | 13 | unit | other | yes | unsure |
| tests/Shared/Shared.Tests/ReadChunkMatchTests.cs | 3 | unit | highlight | yes | unsure |
| tests/Shared/Shared.Tests/ReadOwnershipTests.cs | 5 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/ReadTimingTrackerTests.cs | 10 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/ReadWaitOwnerTests.cs | 6 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/ReadWaitStagesTests.cs | 2 | unit | reader-playback | yes | unsure |
| tests/Shared/Shared.Tests/ReaderSetTests.cs | 1 | integration | build-ci | yes | keep |
| tests/Shared/Shared.Tests/ScannedTextTests.cs | 9 | unit | other | yes | unsure |
| tests/Shared/Shared.Tests/ScriptDetectorTests.cs | 7 | unit | languages-translation | yes | keep |
| tests/Shared/Shared.Tests/SentenceAudioCacheTests.cs | 10 | integration | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SentenceAudioSourceTests.cs | 11 | integration | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SentenceCacheKeyTests.cs | 11 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SentenceCacheTestSupport.cs | 0 | support | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SentenceHighlightTests.cs | 20 | integration | highlight | yes | keep |
| tests/Shared/Shared.Tests/SentenceUnitsTests.cs | 7 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SerilogSystemLogTests.cs | 1 | integration | other | yes | keep |
| tests/Shared/Shared.Tests/SherpaVersionPinTests.cs | 3 | integration | build-ci | yes | trim |
| tests/Shared/Shared.Tests/SilentOutputGuardTests.cs | 45 | unit | voices | yes | keep |
| tests/Shared/Shared.Tests/SingleModelCallTests.cs | 3 | unit | languages-translation | yes | unsure |
| tests/Shared/Shared.Tests/SpeechChunkPlannerTests.cs | 13 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SpeechTextChunkerTests.cs | 31 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/StalePartialDeciderTests.cs | 8 | unit | packs-download | yes | keep |
| tests/Shared/Shared.Tests/StalePartialPolicyTests.cs | 12 | unit | packs-download | yes | keep |
| tests/Shared/Shared.Tests/StallGuardedReadTests.cs | 25 | integration | packs-download | yes | keep |
| tests/Shared/Shared.Tests/StallHookTests.cs | 11 | unit | reader-playback | yes | unsure |
| tests/Shared/Shared.Tests/StallReporterTests.cs | 8 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/StorytellerNetworkPolicyTests.cs | 1 | unit | packs-download | yes | keep |
| tests/Shared/Shared.Tests/SupertonicReadStateTests.cs | 16 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/SupertonicVoiceTableTests.cs | 7 | unit | voices | yes | trim |
| tests/Shared/Shared.Tests/TestFakes.cs | 0 | support | other | yes | keep |
| tests/Shared/Shared.Tests/TestHookCommandTests.cs | 9 | unit | device-harness | yes | keep |
| tests/Shared/Shared.Tests/TestHookLaunchKeysTests.cs | 4 | unit | device-harness | yes | keep |
| tests/Shared/Shared.Tests/TextDirectionTests.cs | 3 | unit | languages-translation | yes | unsure |
| tests/Shared/Shared.Tests/TextRegionsTests.cs | 6 | unit | other | yes | delete |
| tests/Shared/Shared.Tests/TranslationDownloadRetryTests.cs | 7 | unit | languages-translation | yes | unsure |
| tests/Shared/Shared.Tests/TranslationFakes.cs | 0 | support | languages-translation | yes | keep |
| tests/Shared/Shared.Tests/TranslationFlowTests.cs | 16 | unit | languages-translation | yes | unsure |
| tests/Shared/Shared.Tests/TranslationModelDownloadSessionTests.cs | 13 | integration | languages-translation | yes | unsure |
| tests/Shared/Shared.Tests/UpdateTests.cs | 19 | unit | updates | yes | unsure |
| tests/Shared/Shared.Tests/UsageChannelTests.cs | 8 | unit | usage-analytics | yes | keep |
| tests/Shared/Shared.Tests/UsageEligibilityTests.cs | 17 | unit | usage-analytics | yes | keep |
| tests/Shared/Shared.Tests/UsageFallbackTests.cs | 5 | scanner | usage-analytics | yes | duplicate |
| tests/Shared/Shared.Tests/UsageTests.cs | 30 | scanner | usage-analytics | yes | unsure |
| tests/Shared/Shared.Tests/VoiceAvailabilityTests.cs | 9 | unit | voices | yes | keep |
| tests/Shared/Shared.Tests/VoiceCancelHoldTests.cs | 5 | unit | packs-download | yes | unsure |
| tests/Shared/Shared.Tests/VoiceChoicesTests.cs | 7 | unit | voices | yes | keep |
| tests/Shared/Shared.Tests/VoicePackSetupTests.cs | 51 | integration | packs-download | yes | unsure |
| tests/Shared/Shared.Tests/VoicePackTests.cs | 17 | unit | packs-download | yes | keep |
| tests/Shared/Shared.Tests/VoiceSelectionTests.cs | 19 | unit | voices | yes | keep |
| tests/Shared/Shared.Tests/VoicedAudioTransformTests.cs | 5 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/WaitGateTests.cs | 9 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/WavFileTests.cs | 10 | unit | reader-playback | yes | keep |
| tests/Shared/Shared.Tests/WorkerEventsSource.cs | 0 | support | site-worker | yes | keep |
| tests/Shared/Shared.Windows.Tests/WindowsTargetTests.cs | 3 | integration | build-ci | yes | trim |

Files: 61 (57 with tests). Test methods: 632.

#### Delete (outdated)
- TextRegionsTests.cs (6 tests). Subject `src/Shared/Sirous.Reading.Application/Images/Ocr/TextRegions.cs` has no caller: `git grep TextRegions -- src` finds only its own file and a doc comment in `RegionClass.cs:3`. It was built for `StoryImport.WithText` (docs/plan/slices/79-background-text-filtering.md:62), which no longer calls it. Delete the tests with the dead code.

#### Duplicates
- Shared.Tests/UsageFallbackTests.cs:81-87 and tests/Dino/DinoReader.Tests/UsageFallbackTests.cs:108-114: same name, same two asserts on FALLBACK_AREAS / FALLBACK_REASONS against FallbackArea.All / FallbackReason.All (1 test).
- Shared.Tests/SherpaVersionPinTests.cs `EveryPinInTheRepo_EqualsTheVersionProps` runs `node .github/scripts/check-sherpa-pins.mjs`, which `.github/workflows/release-scripts.yml:61` also runs as a step. Slice 245 put it in the suite on purpose (1 test).
- Shared.Tests/VoiceSelectionTests.cs:121-130 `Supertonic_voices_keep_their_sid_whatever_the_language` and SupertonicVoiceTableTests.cs:21 onward `SpeakerIdFor_maps_known_ids_to_their_sid` both assert SpeakerIdFor(id)==sid (partial overlap, 1 test; the former also checks VoicesFor).

#### Not needed
- SupertonicVoiceTableTests.cs:16-19 `Default_speaker_id_is_five_the_first_male`: restates a constant (1).
- SherpaVersionPinTests.cs `VersionProps_DefinesBothVersions`: regex on the props file; the pin check in the same class already reads the expected versions from it (check-sherpa-pins.test.mjs:8 covers that reader) (1). Unsure whether a missing property fails the script with a clear message.
- tests/Shared/Shared.Windows.Tests/WindowsTargetTests.cs `WindowsTarget_HasTheWinRtAndWin32Types`: typeof() is the real guard (compile time); the assembly-name assert cannot fail once it compiles (1, trim; do not drop the compile reference without a replacement).

#### Unsure
RTST-only subject (no Dino code path found by git grep under src/Dino and src/Shared):
- PdfTextExtractorTests (4)
- PositionedTextTests (13)
- PositionedOcrTests (9; extractor is registered in Mobile.Shared, no Dino consumer)
- ReadChunkMatchTests (3; MatchesSource called only in src/Rtst)
- ReadWaitStagesTests (2; only caller TranslationDownloadWait, itself used only by RTST)
- ScannedTextTests: JoinPages/FailedPageNumbers/FormatPageNumbers cases (about 6 of 9; ToLocalPath is used by Shared)
- SentenceHighlightTests: the Spans_* cases for SentenceSpans (ReaderPage in RTST only)
- SingleModelCallTests (3)
- StallHookTests (11; armed only by RtstTestCommands)
- TextDirectionTests (3; tests Application/Reading/TextDirection, Dino uses its own DinoReader.Core one)
- TranslationDownloadRetryTests (7) and TranslationModelDownloadSessionTests (13)
- TranslationFlowTests: translate/split cases (Dino uses only ShouldTranslate, IsPairSupported, tags)
- UpdateTests (19; Dino has its own ForcedUpdateRules and DinoReader.Core/AppConfig.cs)
- UsageTests: RTST event and RTST_* Worker-list cases (Dino uses UsageBuckets and UsageEvents.Language)
- VoicePackSetupTests: VoicePackSetup cases (about 20; RTST Windows app only); the VoicePackInstaller cases (about 31) and VoiceCancelHoldTests (5): installer is registered in Mobile.Shared and resolved by TestHooks, no Dino consumer found
- Also WindowsTargetTests lists SpeechReader and ClipboardReader, RTST-only types.
Reachability is by type name, not a call graph; reflection/DI consumers could be missed.

#### Slow or heavy
- ReaderSetTests (1 node process), SherpaVersionPinTests (1 node process, repo-wide git ls-files scan).
- TranslationModelDownloadSessionTests: real delays 100-400 ms (lines 79, 115, 166, 187).
- VoicePackSetupTests: real delays 20-200 ms (367, 424, 660, 693).
- SentenceAudioSourceTests (50 ms waits), SingleModelCallTests:48 (100 ms).
- StallGuardedReadTests:463/564: blocking waits of 5 s / 30 s cap, released by the test (not slept in full).
- WindowsTargetTests loads the sherpa-onnx native DLL.
- UsageTests / UsageFallbackTests read worker/events*.ts. No test seen with a fixed sleep over 500 ms.

---

## Report: worker

### Test audit: Worker + tests/contracts

Read-only; no tests run. All test names read; bodies read only where a judgment needed them.

#### Table

| file | tests (test( lines) | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| tests/contracts/store/listing.json | 0 (fixture) | content fixture | shelf | yes (worker/stories-contract.test.mjs:11, tests/Dino/DinoReader.Tests/StoreContractTests.cs:9) | keep |
| tests/contracts/store/meta.json | 0 (fixture) | content fixture | shelf | yes (worker/stories-contract.test.mjs:11, tests/Dino/DinoReader.Tests/StoreContractTests.cs:9) | keep |
| worker/alexa.test.mjs | 122 | unit + some scans (alexa/skill-package, wrangler*.jsonc) | sonos-alexa | yes | trim (1) |
| worker/appconfig.test.mjs | 11 | unit | settings | yes | keep |
| worker/apple-jws.test.mjs | 15 | unit | store-purchase | yes | keep |
| worker/apply-d1-schema.test.mjs | 6 | unit (lists worker/schema) | build-ci | yes | keep |
| worker/book-links.test.mjs | 12 | unit + 1 source scan (worker/index.ts) | site-worker | yes | keep |
| worker/campaign-links.test.mjs | 26 | unit + 1 scan (wrangler.jsonc) | usage-analytics | yes | duplicate (1) |
| worker/catalogue.test.mjs | 15 | scanner/unit (site/dino/books.html) | site-worker | yes | duplicate (1) |
| worker/crashes.test.mjs | 30 | unit | crash-reporting | yes | keep |
| worker/downloads.test.mjs | 36 | unit + scans (wrangler*.jsonc, site/*.html) | site-worker | yes | trim |
| worker/entitlements.test.mjs | 55 | unit | store-purchase | yes | duplicate (1) |
| worker/events-ui.test.mjs | 13 | unit | usage-analytics | yes | keep |
| worker/events.test.mjs | 121 | unit | usage-analytics | yes | keep |
| worker/legacy-host-redirect.test.mjs | 7 | unit + source scans (worker/index.ts, wrangler*.jsonc) | site-worker | yes | trim (1) |
| worker/ninjalog-spans.test.mjs | 11 | unit | usage-analytics | yes | keep |
| worker/ninjalog.test.mjs | 13 | unit | usage-analytics | yes | keep |
| worker/proof-seal.test.mjs | 8 | unit | store-purchase | yes | keep |
| worker/sonos-art.test.mjs | 13 | unit (+reads site/dino/sonos-art) | sonos-alexa | yes | keep |
| worker/sonos-fault-usage.test.mjs | 9 | unit | usage-analytics | yes | keep |
| worker/sonos-link.test.mjs | 80 | integration (node:sqlite) + site scans | sonos-alexa | yes | unsure (7) |
| worker/sonos-reporting.test.mjs | 15 | unit + scan (wrangler*.jsonc) | sonos-alexa | yes | keep |
| worker/sonos-search.test.mjs | 14 | integration (node:sqlite) + site scans | sonos-alexa | yes | keep |
| worker/sonos-shelves.test.mjs | 12 | unit | sonos-alexa | yes | keep |
| worker/sonos.test.mjs | 48 | unit | sonos-alexa | yes | keep |
| worker/speaker-usage.test.mjs | 9 | unit | usage-analytics | yes | trim (1) |
| worker/stats.test.mjs | 46 | unit + scans (wrangler*.jsonc) | usage-analytics | yes | unsure (4) |
| worker/store-notifications-windows.test.mjs | 20 | unit | store-purchase | yes | keep |
| worker/store-notifications.test.mjs | 33 | unit + scans (wrangler*.jsonc) | store-purchase | yes | duplicate (1) |
| worker/store-tags.test.mjs | 15 | integration (node:sqlite) | shelf | yes | keep |
| worker/stories-audio.test.mjs | 11 | unit | packs-download | yes | keep |
| worker/stories-catalogue.test.mjs | 19 | unit | shelf | yes | keep |
| worker/stories-cdn.test.mjs | 9 | unit | packs-download | yes | keep |
| worker/stories-contract.test.mjs | 4 | unit | shelf | yes | keep |
| worker/stories-hd.test.mjs | 10 | unit | packs-download | yes | keep |
| worker/stories-listen.test.mjs | 10 | unit | sonos-alexa | yes | duplicate (1) |
| worker/stories-preview.test.mjs | 5 | unit | store-purchase | yes | keep |
| worker/stories-quick.test.mjs | 9 | unit | packs-download | yes | keep |
| worker/stories.test.mjs | 24 | unit | shelf | yes | keep |
| worker/user-report-tools.test.mjs | 8 | unit | crash-reporting | yes | keep |

Total: 924 test( lines. legacy-host-redirect.test.mjs generates 28 cases from 2 of its lines (:19-29).

#### Delete (outdated)
None proven. No skipped/only/todo tests; every imported subject is present.

#### Duplicates
- worker/campaign-links.test.mjs:265 = worker/check-configs.mjs:35-37 (go.elinsoft.co.uk custom domain; run by `npm run typecheck`). 1 test.
- worker/store-notifications.test.mjs:447 = :341 for the second wrangler config; check-configs.mjs:50 already fails when the two configs differ. 1 test.
- worker/entitlements.test.mjs:541 (cannot ask store = 503, empty body) = worker/stories.test.mjs:170 (CannotVerify to 503, empty) and :179. 1 test. (:541 does use the real gate.)
- worker/stories-listen.test.mjs:139 (zip route 200, application/zip) = worker/stories-audio.test.mjs:74. 1 test.
- worker/catalogue.test.mjs:138 (books.html is LF) = worker/check-site-eol.mjs (package.json:8, wrangler.jsonc:126, all of site/ at deploy). 1 test. It fails earlier than the deploy check, so weak case.
- Partial: worker/downloads.test.mjs:214 redundantPaths==[] assertion = check-configs.mjs:42-44; the /download/* presence asserts are its own. Trim only.

#### Not needed
- worker/legacy-host-redirect.test.mjs:46: builds Response.redirect itself (tests the platform); the target is covered at :20 and /privacy at :26.
- worker/alexa.test.mjs:1341: restates two string constants plus a trivial objectAt check.
- worker/speaker-usage.test.mjs:41: asserts the passed-in platform comes back; :36 already passes platform "alexa".

#### Unsure
- worker/stats.test.mjs:342,363,376,385 (4): re-roll of stale Sonos "estimated" rows (Slice 436). Migration-like, but the rollup code is still there and reads up to 89 days back; deletable only with that code, after checking D1 has no seconds_estimated rows.
- worker/sonos-link.test.mjs:243,796,844,917,925,1002,1181 (7): behaviour on a D1 table missing columns. Deletable with the fallback code if the live schema has them (not checked).
- RTST-only test files: none in this list. Individual RTST cases exist in events.test.mjs and appconfig.test.mjs:116 (not audited, per brief).

#### Slow or heavy
- RSA 2048 key generation: alexa.test.mjs:42 (per chain built), entitlements.test.mjs:25, store-notifications.test.mjs:198,203,249,400.
- node:sqlite in sonos-link, sonos-search, store-tags.
- Real timers are short (sonos-link.test.mjs:1275 20 ms; stories-catalogue.test.mjs:29,36); long timeouts are mocked (stories-cdn.test.mjs:125). No process starts.

---

## Report: scripts

### Audit: .github/scripts tests

#### Table
| file | tests | kind | area | subject exists | verdict |
|---|---|---|---|---|---|
| altool-verdict.test.mjs | 6 | integration (bash) | build-ci | yes | keep |
| asc-confirm-build.test.mjs | 7 | unit | build-ci | yes | keep (1 not needed) |
| asc-resubmit.test.mjs | 8 | unit + 1 source scan | build-ci | yes | keep |
| book-store-ready.test.mjs | 9 | unit | store-purchase | yes | keep |
| bootstrap-baseline-tags.test.mjs | 4 | integration (git, bash) | build-ci | yes | keep |
| check-audio-record.test.mjs | 9 | unit + integration (git) | book-content | yes | keep |
| check-called-workflow-permissions.test.mjs | 14 | unit + scanner (.github/workflows, flat) | build-ci | yes | keep |
| check-ios-firebase-plist.test.mjs | 6 | unit + reads repo plist | build-ci | yes | keep |
| check-ios-icon.test.mjs | 4 | unit/disk | build-ci | yes | keep |
| check-no-new-artifacts.test.mjs | 5 | unit + process + scans release-scripts.yml | build-ci | yes | keep |
| check-no-tracked-books.test.mjs | 6 | integration (git) | book-content | yes | keep |
| check-packs-defaults.test.mjs | 18 | unit + scanner (packs.yml) | packs-download | yes | trim (1) |
| check-reader-schema.test.mjs | 11 | unit + integration (git) | book-format | yes | keep |
| check-sherpa-pins.test.mjs | 7 | unit | voices | yes | keep |
| compare-live-store.test.mjs | 3 | unit/disk | book-content | yes | keep |
| content-lock-paths.test.mjs | 8 | unit + process | book-content | yes | keep |
| fetch-shelf-packages.test.mjs | 8 | unit | shelf | yes | keep |
| hide-book-text.test.mjs | 9 | unit + process | book-content | yes | keep |
| ios-review-cadence.test.mjs | 68 | unit (fake API) + reads repo notes | store-purchase | yes | keep |
| play-alpha-catch-up.test.mjs | 24 | unit (fake API) | updates | yes | keep |
| play-upload.test.mjs | 18 | unit + process + scanner (workflows) | updates | yes | trim (1) |
| pr-gate.test.mjs | 8 | unit | build-ci | yes | keep |
| publish-store-books.test.mjs | 132 | unit/disk + 1 source scan | book-content | yes | trim (2 lines) |
| r2-wrangler.test.mjs | 3 | unit | book-content | yes | keep |
| ship-targets.test.mjs | 86 | integration (git, node) + scanner (.github/workflows and scripts, flat; git ls-files) | build-ci | yes | trim |
| site-checks-needed.test.mjs | 4 | unit | site-worker | yes | keep |
| store-listings.test.mjs | 30 | unit + reads docs/store-listings | languages-translation | yes | keep (RTST ones unsure) |
| store-products.test.mjs | 127 | unit/disk/process (fake API) | store-purchase | yes | trim (1) |
| store-writes-list.test.mjs | 4 | scanner (.claude/store-writes.json, repo via external checker) | tooling | yes | keep |
| test-map-copy.test.mjs | 1 | scanner (2 files) | tooling | yes | keep |
| upload-worker-secrets.test.mjs | 27 | unit/disk | site-worker | yes | keep |

Total: 31 files, 674 test( calls (table-driven loops generate more cases).

#### Delete (outdated)
- ship-targets.test.mjs:1102 "the retired release.yml is gone": guard of a finished migration (Slice 369). 1 test.
- ship-targets.test.mjs CASES row "a former starter change with its rebuilt package ships the apps": uses src/Dino/DinoReader.App/Resources/Raw/starters/*.dino; `git ls-files *Raw/starters*` is empty. 1 generated case.
- (unsure) ship-targets.test.mjs:16-20: reads content/dino, which left the public repo (Slice 675); in CI only the FALLBACK_STEMS branch runs. Code to simplify, not a test.
- No whole file is outdated: every script has a caller (workflow, script, or doc rule; asc-resubmit.mjs is hand-run per .github/CLAUDE.md:239).

#### Duplicates
ship-targets.test.mjs, individual tests repeating a row of the CASES table (rows use deepEqual on all flags):
- :122 core-only vs row "Application core"; :127 Windows App vs "Windows app only"; :132 tests-only vs "unit tests build and ship nothing"; :198 iOS-only vs "iOS platform only"
- :202 DinoReader.Core vs "DinoReader only"; :207 store-only vs store-book rows; :219 Slice 302 vs "Application core"; :223 store book vs "store book text"
- :233 and :238 vs "Dino Reader app only"; :170 content.lock-only vs :212. (11 tests)
- :1056 "Dino-only PR starts only release-dino" is covered by :1021 (every CASES set) and :423 (RTST has no trigger). (1 test)
- ~14 CASES rows all exercise the one `content/dino/` include (store book text/data/titles/picture/new/deleted folder, former starter x2, audio clip, manifest, several, high-res x3): keep 2, drop ~12 generated cases.

Across files:
- tools/test-test-targets.ps1:57,64,65,66,67,86,93,94 assert the same file-to-group answers as ship-targets.test.mjs SUITE_CASES (:141-:154, content.lock, Core, shared, shared Windows, Dino tests, unknown, docs). Both run the same test-map.mjs on the same list; only the consumer differs (PowerShell printing vs CI job outputs). 8 cases; unsure which side to trim. The PowerShell-only cases (batching, pick failure, RTST never named, build/flow-lint lines) are not duplicated.
- publish-store-books.test.mjs:879-880 repeats publishedStateFrom assertions of r2-wrangler.test.mjs:22-41 (2 lines inside a test).
- play-upload.test.mjs:159 (workflow scan) overlaps ship-targets.test.mjs:791. Its title "only play-submit.yml runs play-upload.mjs" is now false: release-dino.yml play-test-dino runs it too. Keep the r0adkll and both-packages asserts, fold into :791. 1 test.
- TEST_TRACKS == [internal, alpha] asserted at play-upload.test.mjs:73 and in ship-targets.test.mjs:791. 1 line.
- check-reader-schema.test.mjs runs twice in CI: tools-selftests.yml:117 and release-scripts.yml:57.

#### Not needed
- check-packs-defaults.test.mjs:147 "real RETIRED_PACKS is clean": RETIRED_PACKS is [] (check-packs-defaults.mjs:31), so findStaleRetiredPacks can only return []; its second assert repeats :42. 1 test.
- store-products.test.mjs:1014 "manual steps no longer claim there is no API": one-off wording guard. 1 test.
- asc-confirm-build.test.mjs:7: restates a constant (WAIT_SECONDS >= 1800). 1 test.

#### Unsure
- publish-store-books.test.mjs:1155 and asc-resubmit.test.mjs:85 pin source text line by line; they are the only guard of "high-res never uploaded" / "store guard reads it as Apple". Keep unless a behaviour test replaces them.
- Text-pinning workflow tests (ship-targets.test.mjs:782, :791, :890, :950, :979; check-no-new-artifacts.test.mjs:58): break on reformatting, but guard real incidents. Keep.
- RTST-only: ship-targets.test.mjs RTST CASES rows, :423, :440-style RTST paths, RELEASE_CASES RTST rows, RTST half of :1083.
- RTST-only: store-listings.test.mjs RTST tests (:52, :59, :210, :221, :231, :240, :248, :256).
- RTST-only: ios-review-cadence.mjs RTST app entry cases.

#### Also noticed
- release-scripts.yml:18-25 path filter lacks .claude/test-map.json, and test-map.json:103 makes .claude/** run nothing: a list-only PR runs neither ship-targets.test.mjs (list/workflow coverage) nor test-test-targets.ps1 (already a small finding in Slice 699 part C).
- test-map-copy.test.mjs and store-writes-list.test.mjs:64 skip in CI by design (need ClaudeSkills); PC only.

#### Slow or heavy
- ship-targets.test.mjs: many git temp repos, node spawns, `git ls-files` of the whole repo plus pick, 3 times (:408 loop).
- bootstrap-baseline-tags, check-audio-record, check-no-tracked-books, check-reader-schema: temp git repos. altool-verdict: 6 bash spawns. store-products, hide-book-text, play-upload, upload-worker-secrets: process spawns/disk (store-products 1976 lines).

#### Coverage note
All 31 files: every test title read; bodies read only where a judgment needed them (not all of the large files).

---

## Report: tools

### Tool test audit (107 files listed, 105 are tests, 3447 test cases)

Counting: node = lines starting test(/it( (loops count once); Python = def test_; PowerShell = lines starting with an Assert* call (a looped assert counts once); test-quoting = 12 entries of $cases; test-detached-process = 1 pass/fail check; each desktop-VM check = 1. Kind and area are judged per file from name and subject.
No CI: 26 files, 658 test cases (desktop-VM checks excluded; they are manual by design).

#### Table
file | tests (count) | kind | area | subject exists (yes/no) | verdict
|---|---|---|---|---|---|
| .claude/skills/create-dino-story/illustrator-usage.test.mjs | 10 | unit | book-content | yes | keep; no CI runs it |
| .claude/skills/create-dino-story/picture-files.test.mjs | 23 | integration | book-content | yes | keep; no CI runs it |
| .claude/skills/create-dino-story/picture-log.test.mjs | 18 | integration | book-content | yes | keep; no CI runs it |
| .claude/skills/create-dino-story/save-guard-and-lineup.test.mjs | 36 | integration | book-content | yes | keep; no CI runs it |
| tests/skill-size.test.mjs | 3 | scanner | tooling | yes | keep; no CI runs it |
| tools/cloud/ensure-dotnet.test.mjs | 21 | integration | build-ci | yes | keep |
| tools/crashes/collect-symbols.test.mjs | 10 | unit | crash-reporting | yes | keep; no CI runs it |
| tools/crashes/pull-crashes.test.mjs | 18 | integration | crash-reporting | yes | keep; no CI runs it |
| tools/crashes/pull-store.test.mjs | 16 | unit | crash-reporting | yes | keep; no CI runs it |
| tools/crashes/report.test.mjs | 12 | integration | crash-reporting | yes | keep; no CI runs it |
| tools/crashes/stub-server.test.mjs | 4 | integration | crash-reporting | yes | keep; no CI runs it |
| tools/crashes/symbolicate.test.mjs | 15 | unit | crash-reporting | yes | keep; no CI runs it |
| tools/desktop-vm/checks/_lib.ps1 | 0 | integration | device-harness | yes | keep (helper/script, not a test) |
| tools/desktop-vm/checks/dino-desktop-polish.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-gate.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-keyboard.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-launch.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-lock-touch.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-onboarding-keys.ps1 | 1 | integration | other | yes | keep |
| tools/desktop-vm/checks/dino-onboarding-skip.ps1 | 1 | integration | other | yes | keep |
| tools/desktop-vm/checks/dino-onboarding.ps1 | 1 | integration | other | yes | keep |
| tools/desktop-vm/checks/dino-open-book.ps1 | 1 | integration | reader-playback | yes | keep |
| tools/desktop-vm/checks/dino-page-turn.ps1 | 1 | integration | reader-playback | yes | keep |
| tools/desktop-vm/checks/dino-playlists.ps1 | 1 | integration | playlists | yes | keep |
| tools/desktop-vm/checks/dino-record.ps1 | 1 | integration | recording | yes | keep |
| tools/desktop-vm/checks/dino-reorder.ps1 | 1 | integration | shelf | yes | keep |
| tools/desktop-vm/checks/dino-settings.ps1 | 1 | integration | settings | yes | keep |
| tools/desktop-vm/checks/dino-store-shots.ps1 | 1 | integration | store-purchase | yes | unsure |
| tools/desktop-vm/checks/dino-store.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/dino-window.ps1 | 1 | integration | device-harness | yes | keep |
| tools/desktop-vm/checks/rtst-hotkey-read.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-language-rows.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-launch.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-panel-screenshot.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-panel-speed.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-selection-hotkey.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-startup-task.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/checks/rtst-tray-icon.ps1 | 1 | integration | device-harness | yes | unsure |
| tools/desktop-vm/test-check-dryrun.ps1 | 35 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-crash-evidence.ps1 | 6 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-memory-guard.ps1 | 11 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-refresh-disk.ps1 | 91 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-refresh-memory.ps1 | 32 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-shrink-state.ps1 | 145 | unit | device-harness | yes | keep |
| tools/desktop-vm/test-update-poll.ps1 | 42 | unit | device-harness | yes | keep |
| tools/dino/alexa-book-names.test.mjs | 12 | content | sonos-alexa | yes | unsure |
| tools/dino/book-preview/build-preview.test.mjs | 18 | unit | book-content | yes | keep; no CI runs it |
| tools/dino/content/bucket-route.test.mjs | 28 | integration | book-content | yes | keep |
| tools/dino/content/content.test.mjs | 31 | integration | book-content | yes | unsure |
| tools/dino/content/part-d.test.mjs | 11 | integration | book-content | yes | keep |
| tools/dino/content/part-e.test.mjs | 24 | integration | book-content | yes | keep |
| tools/dino/content/pull-push.test.mjs | 42 | integration | book-content | yes | keep |
| tools/dino/content/supersede.test.mjs | 9 | integration | book-content | yes | keep |
| tools/dino/free-cdn/backfill.test.mjs | 16 | unit | tooling | yes | unsure; no CI runs it |
| tools/dino/free-cdn/setup.test.mjs | 7 | unit | tooling | yes | unsure; no CI runs it |
| tools/dino/music/music.test.mjs | 26 | unit | music | yes | keep; no CI runs it |
| tools/dino/new-books-push/send.test.mjs | 19 | unit | notifications | yes | keep; no CI runs it |
| tools/dino/ninjalog-dashboards.test.mjs | 11 | unit | usage-analytics | yes | keep |
| tools/dino/partner-center-read.test.mjs | 7 | unit | tooling | yes | keep |
| tools/dino/picture-lessons/collect.test.mjs | 24 | integration | book-content | yes | keep |
| tools/dino/premade-audio/test_compare_pack_hashes.py | 12 | unit | voices | yes | keep; no CI runs it |
| tools/dino/premade-audio/test_premade_audio.py | 205 | unit | voices | yes | keep; no CI runs it |
| tools/dino/promo/store/preview-locales.test.mjs | 11 | unit | tooling | yes | keep; no CI runs it |
| tools/dino/promo/store/store-media.test.mjs | 19 | unit | tooling | yes | keep; no CI runs it |
| tools/dino/public-name.test.mjs | 18 | unit | tooling | yes | keep |
| tools/dino/sonos-subscribe/test_subscribe_clips.py | 20 | unit | sonos-alexa | yes | keep; no CI runs it |
| tools/dino/sound-words-test/test_finglish_to_marks.py | 28 | unit | book-content | yes | keep; no CI runs it |
| tools/dino/store-notifications/apple-notifications.test.mjs | 17 | unit | store-purchase | yes | keep |
| tools/dino/store-notifications/windows-subscriptions.test.mjs | 8 | unit | store-purchase | yes | keep |
| tools/emulator/test-activity.ps1 | 88 | integration | device-harness | yes | keep |
| tools/emulator/test-auto-apps.ps1 | 11 | unit | device-harness | yes | keep |
| tools/emulator/test-build-key.ps1 | 23 | integration | device-harness | yes | keep |
| tools/emulator/test-build-prune.ps1 | 7 | unit | device-harness | yes | keep |
| tools/emulator/test-contact-sheet.ps1 | 14 | unit | device-harness | yes | keep |
| tools/emulator/test-dialog-guard.ps1 | 15 | unit | device-harness | yes | keep |
| tools/emulator/test-download-hold.ps1 | 17 | unit | device-harness | yes | keep; no CI runs it |
| tools/emulator/test-jdk-pick.ps1 | 32 | unit | device-harness | yes | keep |
| tools/emulator/test-layout-check.ps1 | 31 | unit | device-harness | yes | keep |
| tools/emulator/test-lease.ps1 | 27 | integration | device-harness | yes | keep |
| tools/emulator/test-lint-flows.ps1 | 90 | integration | device-harness | yes | keep |
| tools/emulator/test-log-marker.ps1 | 23 | unit | device-harness | yes | keep |
| tools/emulator/test-maestro-temp-apks.ps1 | 19 | unit | device-harness | yes | keep |
| tools/emulator/test-need-stubs.ps1 | 17 | integration | device-harness | yes | keep |
| tools/emulator/test-no-build.ps1 | 16 | integration | device-harness | yes | keep |
| tools/emulator/test-no-voice-skip.ps1 | 35 | unit | device-harness | yes | keep |
| tools/emulator/test-reset-dino-language.ps1 | 14 | unit | device-harness | yes | keep |
| tools/emulator/test-speed.ps1 | 153 | integration | device-harness | yes | keep |
| tools/emulator/test-store-captions.ps1 | 75 | integration | tooling | yes | trim; no CI runs it |
| tools/emulator/test-store-screenshots.ps1 | 70 | integration | tooling | yes | keep |
| tools/emulator/test-store-size-check.ps1 | 40 | integration | tooling | yes | keep |
| tools/emulator/test-worktree-mark.ps1 | 14 | unit | device-harness | yes | keep |
| tools/phone/check-flow-ids.test.mjs | 12 | unit | device-harness | yes | keep; no CI runs it |
| tools/phone/test-duplicate-functions.ps1 | 9 | unit | device-harness | yes | keep |
| tools/phone/test-phone-leftovers.ps1 | 330 | unit | device-harness | yes | keep |
| tools/phone/test-phone-lib.ps1 | 175 | unit | device-harness | yes | trim |
| tools/phone/test-quoting.ps1 | 12 | unit | device-harness | yes | duplicate (runs twice) |
| tools/phone/test-run-checks.ps1 | 501 | unit | device-harness | yes | keep |
| tools/phone/test-run-flows.ps1 | 148 | integration | device-harness | yes | keep |
| tools/phone/test-tap.ps1 | 81 | unit | device-harness | yes | keep |
| tools/phone/test-timing.ps1 | 16 | unit | device-harness | yes | duplicate (runs twice) |
| tools/test-detached-process.ps1 | 1 | integration | tooling | yes | keep |
| tools/test-recording-lock.ps1 | 49 | unit | tooling | yes | keep |
| tools/test-run-selftests-ci-form.ps1 | 26 | integration | build-ci | yes | keep |
| tools/test-switch-param-assign.ps1 | 11 | unit | tooling | yes | keep |
| tools/test-targets.ps1 | 0 | unit | build-ci | yes | keep (helper/script, not a test) |
| tools/test-test-targets.ps1 | 41 | unit | build-ci | yes | keep |
| tools/usage-sessions/usage-sessions.test.mjs | 8 | unit | usage-analytics | yes | keep; no CI runs it |

#### Delete (outdated)
- tools/phone/test-phone-lib.ps1:189 and :270: assert only that an already-removed guard / old function name stays gone (finished cleanups), checked against source text. 2 tests.
- No whole file has a removed subject; no moved-out tool (marketing, reels, youtube, picture drawing) left a self-test in this list.

#### Duplicates
- .github/workflows/tests.yml:192-194 and .github/workflows/tools-selftests.yml:343-347 both run tools/phone/test-quoting.ps1 and test-timing.ps1 (12 + 16 cases run twice on a PR that triggers both). Drop one of the two call sites, not the files.
- No duplicated test code was proven.

#### Not needed
- Source-text assertions (re-read a script and regex one line), brittle and low value: tools/phone/test-phone-lib.ps1:196,291,292; test-phone-leftovers.ps1:303,408; test-run-flows.ps1:199; tools/emulator/test-no-voice-skip.ps1:57. 7 examples, not an exhaustive sweep; verdict is judgement, not proof of no value.

#### Unsure
- Real bug (fix, do not delete): tools/emulator/test-store-captions.ps1:81-82 assigns $listingLangs twice; the second drops 'ro' and wins, so Romanian captions (present in docs/store-listings/screenshots/captions.json) are not rule/font/glyph checked (lines 83-87). 75 asserts, and no workflow runs the file.
- tools/emulator/test-download-hold.ps1: 17 asserts, subject in tools/emulator/common.ps1:478-531, run by no workflow (absent from tools-selftests.yml, so also from run-selftests-ci-form.ps1).
- Python (none in any workflow or test-map group): premade-audio/test_compare_pack_hashes.py (12), premade-audio/test_premade_audio.py (205), sonos-subscribe/test_subscribe_clips.py (20), sound-words-test/test_finglish_to_marks.py (28). 265 tests, all under tools/dino. sound-words-test is a spike folder whose finglish_to_marks.py farsi-review-book still uses.
- Node tests no workflow runs (only the local test-map tools-node group): 4 under .claude/skills/create-dino-story, tests/skill-size, 6 tools/crashes, phone/check-flow-ids, book-preview, free-cdn (2), music, new-books-push/send (the script runs in dino-new-books-push.yml:71 but its test does not), promo/store (2), usage-sessions.
- tools/dino/free-cdn/backfill.test.mjs (16), setup.test.mjs (7): test one-off Slice 570 backfill/setup scripts; delete with the scripts if the backfill has run (not checkable here).
- tools/dino/content/content.test.mjs:152-384: part of these cover the one-off import of the once-tracked content/dino tree (Slice 675 part A). The import command still exists and some helpers are reused by push, so not a delete yet.
- tools/dino/alexa-book-names.test.mjs:13: reads content/dino, git-ignored since Slice 675; result depends on a content pull.
- tools/desktop-vm/checks/dino-store-shots.ps1: store footage recorder, not a check.
- RTST-only desktop-VM checks (RTST dropped): rtst-hotkey-read, rtst-language-rows, rtst-launch, rtst-panel-screenshot, rtst-panel-speed, rtst-selection-hotkey, rtst-startup-task, rtst-tray-icon (.ps1 under tools/desktop-vm/checks).
- dino-onboarding-skip.ps1:3 and dino-store(-shots) / dino-desktop-polish: opt-in or order-dependent; Invoke-DesktopTest.ps1:69 default list omits onboarding-skip, store, store-shots.

#### Slow or heavy
- tools/emulator/test-activity.ps1 (120 s sleeper processes, polling), test-speed.ps1:138-149 (sleepers), test-lease.ps1 (child processes), test-need-stubs.ps1 (real node stub), test-lint-flows.ps1:176-186 (copies and lints all .maestro and src).
- test-build-key, test-no-build, test-store-size-check, test-run-flows: spawn child PowerShell. test-store-captions: real image renders.
- tools/phone/test-phone-leftovers.ps1:156 sleeper.
- tools/cloud/ensure-dotnet.test.mjs:242,280 hanging-installer timeouts; tools/crashes/report.test.mjs:83-105 spawns and kill timeouts; stub-server.test.mjs real HTTP server; content tests create real temp git repos.

---

## Report: maestro

### .maestro/dino audit (HEAD 8d74e0cb5)

253 files = 207 device acceptance flows (167 Android/shared + 40 iOS), 30 iOS store-shot flows, 2 Android store-shot flows (needs-file/), 7 reel recording flows, 6 helpers, 1 stub server (report-problem-stub.mjs).
Scripts run over every file: reference search, ids and texts against src/Dino+src/Shared, hook names, pairwise step similarity. Bodies were read only where a finding needed it; this is not a line-by-line reading of 253 files.

#### Table (per family)
What runs it: "emu/phone" = tools/emulator/run-flows.ps1 and tools/phone/run-flows.ps1, whole folder or -Flow (tools/emulator/common.ps1:202-210). No Android flow runs in CI (only lint-flows, tools-selftests.yml:249,279). iOS = manual dispatch of dinoreader-ios-sim.yml.

| family | count | area | run by | verdict |
|---|---|---|---|---|
| reading/playback/audio (incl. back-cover, language-change) | 31 | reader-playback | emu/phone | keep, few merges |
| onboarding / first-run | 19 | shelf | emu/phone | keep |
| store-* | 14 | store-purchase | emu/phone | keep |
| shelf / grown-up corner | 13 | shelf | emu/phone | keep (book-sheet-no-original: delete candidate) |
| dino-landscape-* | 12 | shelf/settings layout | emu/phone | keep, ar/fa trim |
| per-language (slice 664) | 10 | languages-translation | emu/phone | trim |
| downloads/updates (pack-*, high-res-*, stage, update) | 10 | packs-download | emu/phone | keep |
| usage-* | 9 | usage-analytics | emu/phone | keep |
| music/playlists | 7 | music/playlists | emu/phone | keep |
| settings, set-language | 6 | settings | emu/phone | keep |
| dino-fold-* | 6 | device layout | emu (fold AVD) | keep |
| dino-tablet-upright-* | 5 | device layout | emu tablet | keep |
| record* | 4 | recording | emu/phone | keep |
| dino-redesign-* | 3 | shelf | emu/phone | keep |
| other (subscription x2, paid-books, new-books x2, notify, rate-reminder x2, reports x3, sonos, spkfirst x3) | 18 | mixed | emu/phone | spkfirst: delete |
| ios-* | 40 | mixed (iOS) | dinoreader-ios-sim.yml (dispatch) | keep |
| store-shot-ios-* (7 duo) | 30 | tooling (screenshots) | store-screenshots.yml, duo: dinoreader-ios-sim.yml:325 | keep (not tests) |
| needs-file/store-shot-* | 2 | tooling | tools/emulator/store-screenshots.ps1:277 | keep |
| reel-* | 7 | tooling (marketing video) | tools/emulator/record-reel.ps1 | keep (not tests) |
| helpers/ | 6 | helpers | runFlow | keep |
| report-problem-stub.mjs | 1 | helper | need-stubs.ps1 | keep |

#### Delete (outdated)
- spkfirst-action-after, spkfirst-pages, spkfirst-play (3): headers say "Slice 491 device check (throw-away, to commit)" / "(kept in the repo)" for action-after (line 1 of each). Slice 491 built and merged (docs/plan/notes/slices-done.md:328; device checks still listed in unverified.md, check that first). screenshot-frames.json:76-79 lists their shots and needs the same edit.
- book-sheet-no-original (1): only asserts that the "Show original text" row removed by Slice 268 is absent (lines 34-36). Guard for a removed feature.
- store-credits-language (1): line 1 "POST-MERGE LIVE CHECK by design (Slice 192)", a one-off that depends on the live store. Unsure whether the owner wants it as a standing check.

#### Duplicates / trim
- leave-book-stops-read vs usage-playback-events: same walk; differ only by one `state` hook (lines 35-38) and `assertNotVisible: Pause` (line 48) plus expect-log lines. Mergeable (1 flow).
- language-change-fetches-audio vs language-change-back-key-fetches-audio: one step differs (GrownUpBack tap vs system back), 74 lines each (trim, not exact).
- it/pl/ro/tr/uk *-language-onboarding-read and *-read-book (10): same steps, only code and localised strings differ (similarity 0.90-0.93). One or two languages would cover the code path; the rest check strings.
- ar/fa twins: back-cover-ar/fa, dino-landscape-settings-ar/fa (only lang and screenshot name differ), dino-landscape-shelf-ar/fa (3 extra flows).
- pack-failure-corrupt/disk-full/network differ only by failure mode: intentional, keep.
- high-res-choice-phone/tablet/limited share steps but differ in network, device and expected log: keep.
- ios-* mirrors of Android flows: intentional per platform.

#### Not needed (assertions that cannot fail)
- `assertNotVisible` on ids that no source defines. SettingsPage uses the default id "GrownUpDone" (SettingsPage.cs:52, GrownUpHeader.cs:31,45), so GrownUpDoneSettingsPage / ReadingSpeedPage / AnimalSoundsPage never exist: settings-back-arrow.yaml:41,55; dino-landscape-settings.yaml:63; dino-redesign-store-settings.yaml:105; ios-store-settings-restore.yaml:109. Fix (use GrownUpDone), do not delete the flows.
- OnboardingBubble: zero hits in src/Dino and src/Shared: ios-onboarding-phone.yaml:71, onboarding-one-language.yaml:55, onboarding-phone.yaml:80, onboarding-two-languages.yaml:72.
- BookSheetEdit (removed in Slice 278), grown-ups-button.yaml:49: deliberate regression guard, same class.

#### Stale ids / hooks
- No positive assertion or tap on a removed id or text found. All `cmd:` hook names exist in source.
- `voice: "0"` is still passed to set-language although the argument was removed (set-language.yaml header, Slice 278): harmless.
- check-flow-ids.mjs: by default checks only flows changed against origin/main (:154), skips notVisible blocks (:54-57), searches all of src (incl. RTST). Its test (check-flow-ids.test.mjs) tests the checker, not the flows. `--all` reports 67 "missing" lines; those I checked are false positives (built ids FilterChip+name, PlaylistPlay+id, NewBooksCover-N; hook argument values; ReelHold sentinel not in SENTINEL_ID :34).

#### Unsure / what runs it
- Whole-folder run includes everything except store-shot-* (common.ps1:206). So `run-flows -App dino` also picks up 40 ios-* flows and 7 reel-* flows. 35 ios flows use openLink dino-test://, a scheme registered only in Platforms/iOS/Info.plist:37 (no Android intent filter: MainActivity.cs:15-17), so they cannot pass on Android (from code; not run). reel-jack/lion/music/playlist sort before reel-prep, which they depend on (reel-prep.yaml:2).
- Device-specific flows without `# needs:`: dino-tablet-upright-* (5), dino-landscape-*-tablet (2), onboarding-tablet, dino-fold-* (6), store-fold. Headers say tablet/fold only; a phone run includes them (only 4 flows declare `needs: tablet`).
- mid-book-translated-read: header calls itself "the measurement" for Slice 259; possibly one-off.
- Unreferenced anywhere except itself: dino-tablet-upright-cards-corner (still runs in whole-folder runs). About 100 other flows are referenced only by docs/plan, which is normal since the runner takes the folder. store-shot duo/video files are picked up by glob.

#### Slow or heavy
- 600 s timeouts: read-long-lock, needs-file/store-shot-phone and -tablet, store-shot-ios-1-picture, -duo-1-picture, -shelfprep. update-blocked-by-sound-reader 360 s. reel-prep, playlists-two-books and many ios-* 300 s (ceilings, not measured run times).
- Need the live store or network: high-res-*, store-credits-language, reel-prep, ios-read-audio.
