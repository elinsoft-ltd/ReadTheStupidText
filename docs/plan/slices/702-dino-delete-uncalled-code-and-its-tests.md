### Slice 702 — Dino: delete the code nothing calls, together with its tests
**Product:** Dino

*In progress (new 2026-12-21; no outside waits): part A built 2026-12-22, part B planned.*

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/FlavourTransform.cs`, `src/Dino/DinoReader.Core/FlavourGuess.cs`, `src/Dino/DinoReader.Core/PitchShifter.cs`, `src/Dino/DinoReader.Core/StoryDraft.cs`, `src/Dino/DinoReader.Core/EditorLayout.cs`, `src/Dino/DinoReader.Core/GalleryLayout.cs`, `src/Dino/DinoReader.Core/WizardSteps.cs`, `src/Dino/DinoReader.Core/PageOrder.cs`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `src/Dino/DinoReader.Core/ScriptLanguageGuesser.cs`, `src/Dino/DinoReader.Core/AspectFit.cs`, `src/Dino/DinoReader.Core/ShelfTitleRules.cs`, `src/Dino/DinoReader.Core/ShelfOrder.cs`, `src/Dino/DinoReader.Core/ReorderPan.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/CLAUDE.md`, `src/Dino/DinoReader.App/CLAUDE.md`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Shared/Sirous.Reading.Application/Images/Ocr/TextRegions.cs`, `src/Shared/Sirous.Reading.Application/Images/Ocr/RegionClass.cs`, `.github/scripts/check-reader-schema.mjs`, `.github/scripts/check-reader-schema.test.mjs`, `tests/Dino/DinoReader.Tests/FlavourTests.cs`, `tests/Dino/DinoReader.Tests/PitchShifterTests.cs`, `tests/Dino/DinoReader.Tests/StoryDraftTests.cs`, `tests/Dino/DinoReader.Tests/EditorLayoutTests.cs`, `tests/Dino/DinoReader.Tests/GalleryTests.cs`, `tests/Dino/DinoReader.Tests/ReadingChoicesTests.cs`, `tests/Dino/DinoReader.Tests/PageOrderTests.cs`, `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs`, `tests/Dino/DinoReader.Tests/ScandinavianGuessTests.cs`, `tests/Dino/DinoReader.Tests/LanguageRulesTests.cs`, `tests/Dino/DinoReader.Tests/LanguageCastTests.cs`, `tests/Dino/DinoReader.Tests/AspectFitTests.cs`, `tests/Dino/DinoReader.Tests/ShelfTitleRulesTests.cs`, `tests/Dino/DinoReader.Tests/ShelfOrderTests.cs`, `tests/Dino/DinoReader.Tests/ReorderPanTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiClickTests.cs`, `tests/Dino/DinoReader.Tests/LeanSharedSwitchesTests.cs`, `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`, `tests/Shared/Shared.Tests/TextRegionsTests.cs`, `tests/Shared/Shared.Tests/HighlightCheckTextTests.cs`, `tests/Shared/Shared.Tests/FarsiDropAcceptanceTests.cs`, `tests/Dino/DinoReader.Tests/RomanianMatchingTests.cs`, `tests/Dino/DinoReader.Tests/AnimalSoundTests.cs`, `tests/Dino/DinoReader.Tests/ReadingModesTests.cs`, `src/Dino/DinoReader.Core/UkrainianRules.cs`, `.claude/test-map.json`, `.github/scripts/test-map.mjs`

split-ok: the 2026-12-21 test audit gave three pieces of work that are each useful alone and over half a day: this deletion, the test fixes (Slice 703) and the test-list split (Slice 699 parts E and F, in the slice that owns the list).

**Why.** The owner asked on 2026-12-21: "check all the tests that we have in this code base ... are they all needed? ... are there any tests that are outdated and should be deleted?" The audit (`docs/plan/notes/2026-12-21-test-audit.md`, ten reports, verbatim) found about 126 tests in `DinoReader.Tests` and `Shared.Tests` that test production code nothing calls, or that cannot fail. Most of the code was left behind when own books, scanning and the page editor were removed (Slice 278, 2026-11-06, commit `127116028`) and when Dino moved to pre-made audio (Slice 663). The tests run on every Dino change and guard nothing.

Owner, 2026-12-21, on whether this code needs a decision before it goes: "if the fucking code is waste, and you are updating the fucking plan, why the fuck woulnt you fix those?" So dead code is deleted, and plan lines that still plan work on it are fixed in the same pull request as this slice file (Slice 633 item 20, Slice 664).

**Checked by this session on 2026-12-21** (`git grep` over `src` and `tools` on `origin/main` 8d74e0cb5; decided by this session, not the owner): no call of the form `FlavourTransform.`, `FlavourGuess.`, `ScriptLanguageGuesser.`, `AspectFit.`, `EditorLayout.`, `Gallery.`, `WizardSteps.`, `ReorderPan.StartsDrag`, `IntroSteps.FromLegacy`, `IntroSteps.FromSixSteps` or `IntroSteps.Clamp`; `PillWidth` appears only at its definition; `ShelfOrder.MoveBefore` and `TextRegions` only in doc comments; nothing constructs `StoryDraft`; 14 of the 20 public members of `PictureTextBook.cs` have no caller (`FillEmptySlots`, `FirstInk`, `FitLines`, `HasSeparator`, `ImportPages`, `IsPictureText`, `LetterboxBelow`, `PanelMaxHeight`, `PlacePanel`, `SnapPanelHeight`, `SortNaturally`, `SplitPages`, `TopLineFor`, `VisibleLines`, `WithPicture`; the six in use stay: `IsPictureTextBook`, `CoverFromTop`, `ScrollTargetFor`, `CardHeightFor`, `UprightCardHeight`). `ScriptLanguageGuesser`'s last caller was removed by Slice 278 part A; its own header says it pre-filled the story language at import.

**The rule for every item.** Search `src` and `tools` again for a caller before deleting (the list above is from 8d74e0cb5). A member with a caller stays, with its tests. The build is the proof: a deleted member that something still uses fails to compile. Delete the production member and its tests in the same commit. RTST code is not built or checked (root `CLAUDE.md`).

**A. Dino code with no caller**
**Touches, part A:** `src/Dino/DinoReader.Core/FlavourTransform.cs`, `src/Dino/DinoReader.Core/FlavourGuess.cs`, `src/Dino/DinoReader.Core/PitchShifter.cs`, `src/Dino/DinoReader.Core/StoryDraft.cs`, `src/Dino/DinoReader.Core/EditorLayout.cs`, `src/Dino/DinoReader.Core/GalleryLayout.cs`, `src/Dino/DinoReader.Core/WizardSteps.cs`, `src/Dino/DinoReader.Core/PageOrder.cs`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `src/Dino/DinoReader.Core/ScriptLanguageGuesser.cs`, `src/Dino/DinoReader.Core/AspectFit.cs`, `src/Dino/DinoReader.Core/ShelfTitleRules.cs`, `src/Dino/DinoReader.Core/ShelfOrder.cs`, `src/Dino/DinoReader.Core/ReorderPan.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/CLAUDE.md`, `src/Dino/DinoReader.App/CLAUDE.md`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `.github/scripts/check-reader-schema.mjs`, `.github/scripts/check-reader-schema.test.mjs`, `tests/Dino/DinoReader.Tests/FlavourTests.cs`, `tests/Dino/DinoReader.Tests/PitchShifterTests.cs`, `tests/Dino/DinoReader.Tests/StoryDraftTests.cs`, `tests/Dino/DinoReader.Tests/EditorLayoutTests.cs`, `tests/Dino/DinoReader.Tests/GalleryTests.cs`, `tests/Dino/DinoReader.Tests/ReadingChoicesTests.cs`, `tests/Dino/DinoReader.Tests/PageOrderTests.cs`, `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs`, `tests/Dino/DinoReader.Tests/ScandinavianGuessTests.cs`, `tests/Dino/DinoReader.Tests/LanguageRulesTests.cs`, `tests/Dino/DinoReader.Tests/LanguageCastTests.cs`, `tests/Dino/DinoReader.Tests/AspectFitTests.cs`, `tests/Dino/DinoReader.Tests/ShelfTitleRulesTests.cs`, `tests/Dino/DinoReader.Tests/ShelfOrderTests.cs`, `tests/Dino/DinoReader.Tests/ReorderPanTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs`, `tests/Dino/DinoReader.Tests/RomanianMatchingTests.cs`, `tests/Dino/DinoReader.Tests/AnimalSoundTests.cs`, `tests/Dino/DinoReader.Tests/ReadingModesTests.cs`, `src/Dino/DinoReader.Core/UkrainianRules.cs`, `.claude/test-map.json`, `.github/scripts/test-map.mjs`
**Waits for:** none

- [x] **A1.** Voice flavour (the smallest whole piece): delete `FlavourTransform`, `PitchShifter` and `FlavourGuess` with `FlavourTests` (15) and `PitchShifterTests` (15). `FlavourWords`, `VoiceFlavour` and `CastMember.Flavour` stay if anything still reads them. `src/Dino/DinoReader.Core/CLAUDE.md` lines 19 and 20 lose the text about the deleted types.
  `FlavourTests.cs` remains as a file: it now holds the `VoiceFlavour` tests, which moved into it.
- [x] **A2.** Own-book editor leftovers: `StoryDraft` and `PageOrder` (used only by `StoryDraft`) with `StoryDraftTests`, `PageOrderTests` (4), `LanguageCastTests.cs:127` and `LanguageRulesTests.cs:204`; `EditorLayout` with `EditorLayoutTests` (6); the members of `GalleryLayout` nothing calls with their tests in `GalleryTests` (4; `GalleryLayout.Build` is used by `StoryTile.cs:143` and stays); `WizardSteps` with `ReadingChoicesTests` (2); the 14 uncalled members of `PictureTextBook` with their tests in `PictureTextBookTests` (22 named by the audit; the tests of the six members in use stay).
- [x] **A3.** `ScriptLanguageGuesser` with `ScandinavianGuessTests` (4) and the guesser cases in `LanguageRulesTests`. Take the file out of the reader file list in `.github/scripts/check-reader-schema.mjs` and its test; `ReaderSchema.Version` is not raised, because no book is read differently (the commit carries the `reader-schema-ok:` line the skill `reader-schema-bump` describes).
  The `reader-schema-ok:` line goes on the commit that ships part A, including its comment-only change to `UkrainianRules.cs`, which is in the reader set.
- [x] **A4.** Single members: `AspectFit` with `AspectFitTests` (4); `ShelfTitleRules.PillWidth` with its tests in `ShelfTitleRulesTests` (5); `ShelfOrder.MoveBefore` with `ShelfOrderTests` (3) and the doc comment in `ShelfReorderView.cs:11` that names it; `ReorderPan.StartsDrag` with `ReorderPanTests` (2); `IntroSteps.FromLegacy`, `FromSixSteps` and `Clamp` in `UsageEvent.cs` with their three theories in `UsageEventTests.cs` (about lines 237-277). `src/Dino/DinoReader.App/CLAUDE.md:90` loses the instruction to use `PillWidth`.

**B. Shared code with no caller, and tests that cannot fail**
**Touches, part B:** `src/Shared/Sirous.Reading.Application/Images/Ocr/TextRegions.cs`, `src/Shared/Sirous.Reading.Application/Images/Ocr/RegionClass.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `tests/Shared/Shared.Tests/TextRegionsTests.cs`, `tests/Shared/Shared.Tests/HighlightCheckTextTests.cs`, `tests/Shared/Shared.Tests/FarsiDropAcceptanceTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiClickTests.cs`, `tests/Dino/DinoReader.Tests/LeanSharedSwitchesTests.cs`, `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`
**Waits for:** none

- [x] **B1.** `TextRegions` with `TextRegionsTests` (6); `RegionClass` goes too if only `TextRegions` uses it.
- [x] **B2.** `LocalizedUiClickTests` (3): its key list is empty (`LocalizedUiClickTests.cs:9`) and so is `ClickWorded` (`AppResources.cs:62`). Delete the tests, the empty set and the branch at `AppResources.cs:45` that reads it.
- [x] **B3.** `FarsiDropAcceptanceTests` (1): it returns at once unless `RTST_FA_PACK_DIR` is set (lines 50-54) and nothing sets it. Delete. `HighlightCheckTextTests` (5): it guards the text of a phone check that exists only for RTST. Delete. `LeanSharedSwitchesTests.cs:31` and `:52` (2 methods, 8 rows): they guard only the RTST phone project. Delete those two methods.
- [x] **B4.** `AudioClipManifestTests.cs:79` (`ABookInTheStillToCleanList_StillHasAnOrphan_SoTheListOnlyShrinks`): read `BooksStillWithOrphans`; if it is empty, delete this test and the list, and make `EveryClipFile_HasAManifestEntry` check every book.

*Changed while building (part B):*
- Deleted `TextRegions.cs`, `RegionClass.cs` (only `TextRegions` used it), `TextRegionsTests`, `LocalizedUiClickTests`, `FarsiDropAcceptanceTests` and `HighlightCheckTextTests`.
- `AppResources.cs` lost `ClickWorded`, `ClickSuffix` and the branch that read them.
- `LeanSharedSwitchesTests` lost the two RTST methods and their helper.
- `BooksStillWithOrphans` was empty: `AudioClipManifestTests` lost the list and its test, and the remaining test is renamed `EveryClipFile_HasAManifestEntry`.
- Test method counts (`git grep -c -E '^\s*\[(Fact|Theory)\b' -- tests/<project>`, summed): `DinoReader.Tests` 3896 before, 3890 after; `Shared.Tests` 1176 before, 1164 after.
- `ReadTheStupidText.slnx` builds with 0 errors; the `test-map.mjs run` exit was 0 (record `D:/ReadTheStupidText-worktrees/reviews/s702b-tests.json`).
- No device check: removing an empty-set branch changes nothing a user sees.

## Review

`D:/ReadTheStupidText-worktrees/reviews/s702b-high.md`: Important findings: 0.

`D:/ReadTheStupidText-worktrees/reviews/s702b-check.md` (level medium): 0 important, 2 small, none fixed.

*From review (part B):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s702b-high.md` findings 2/2 "this change deletes that test class"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s702b-high.md`): "The folder rule still says `LocalizedUiClickTests` covers every feature string set" - `src/Dino/DinoReader.App/CLAUDE.md` is in part A's Touches, and small findings are not fixed in the PR that found them.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s702b-high.md`): "Comments still describe the removed `...Click` twins" - outside part B's Touches, and small findings are not fixed in the PR that found them.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s702b-check.md` findings 2/2 "which this branch deletes"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s702b-check.md`): "The folder rule still names `LocalizedUiClickTests`" - rated small, not fixed here.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s702b-check.md`): "still describe the removed `...Click` twins" - rated small, not fixed here.

#### Small review findings (not fixed)
- src/Dino/DinoReader.App/CLAUDE.md:118 the folder rule still names `LocalizedUiClickTests`, which part B deleted (reviews/s702b-high.md #1)
- src/Dino/DinoReader.App/App.xaml.cs:36 this comment and the older comments in `AppResources*.resx` still describe the removed `...Click` twins (reviews/s702b-high.md #2)

**Not in this slice.**
- The test classes of shared code that only RTST reaches (about 165 tests by the audit's estimate: updates, voice pack setup, OCR, documents, speech): the RTST code stays in the repo (root `CLAUDE.md`), so its tests stay. Slice 699 part E stops them running for Dino changes.
- Duplicate and repeated tests: Slice 703.

**Verification.**
- `node .github/scripts/test-map.mjs run` passes in the slice worktree for each part.
- `dotnet build` of `ReadTheStupidText.slnx` passes (a deleted member with a caller would fail it).
- The slice file records the test method counts of `DinoReader.Tests` and `Shared.Tests` before and after (3,875 and 1,179 on 8d74e0cb5), counted with the same `git grep` both times.
- `git grep -nE 'FlavourTransform|ScriptLanguageGuesser|StoryDraft|PillWidth' -- src tests '*CLAUDE.md'` prints nothing after part A.

**Part A build record.** Test method counts, `git grep -E '\[(Fact|Theory)' <ref> -- "<project>/*.cs" | wc -l`: `DinoReader.Tests` 3,901 before (8c2084e08) and 3,804 after; `Shared.Tests` 1,179 before and 1,179 after.

Kept: `PictureTextBook.SortNaturally` has a caller (`tools/dino/DinoReader.BookBuilder/StarterBuilder.cs`). `FlavourWords`, `PageDraft` and `VoiceFlavours` stay (referenced outside the part A files). The `PillWidth` term of the Verification `git grep` still matches `CornerLayout.TabPillWidth`, an unrelated member.

*Changed while building (part A):*
- Of the `PictureTextBook` names listed as uncalled, `FillEmptySlots`, `HasSeparator`, `ImportPages`, `LetterboxBelow`, `PanelMaxHeight`, `PlacePanel`, `SnapPanelHeight`, `SplitPages` and `WithPicture` are deleted. `VisibleLines`, `FitLines`, `TopLineFor`, `FirstInk` and `IsPictureText(StoryPage)` stay because members in use in the same file call them; `SortNaturally` stays for the book builder.
- `.github/scripts/test-map.mjs` was synced to the owner's original: ClaudeSkills Slice 567a changed the original on 2026-12-22 and the copy test failed.

**Verification run (part A).**
- `node .github/scripts/test-map.mjs run` exit 0 (suite run; record `D:/ReadTheStupidText-worktrees/reviews/s702a-tests.json`).
- `dotnet build ReadTheStupidText.slnx`, run earlier in the build: 0 errors.
- The Verification `git grep` has no hit for the deleted types; its only hits are for the unrelated `TabPillWidth`.
- No device check: only code with no caller was deleted, so no screen or behaviour changes.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/702a-high.md` (level high): 0 important, 7 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/702a-check.md` (level medium, the `test-map.mjs` copy only): 0 important, 2 small, none fixed.

*From review:*
- review read: `D:/ReadTheStupidText-worktrees/reviews/702a-high.md` findings 7/7 "The rewritten rule names the removed Grown-ups pill"
- review read: `D:/ReadTheStupidText-worktrees/reviews/702a-check.md` findings 2/2 "now 31 lines, over the repo's 3-30 line method rule"
- Skipped #1 (`reviews/702a-high.md`): "The rewritten rule names the removed Grown-ups pill" - rated small, and the gate for this slice sends only important findings to a fixer, so the wording stays for now.
- Skipped #2 (`reviews/702a-high.md`): "still point to the deleted `FlavourGuess`" - rated small; these are stale comments with no effect at run time, and only important findings are fixed here.
- Skipped #3 (`reviews/702a-high.md`): "every language's word list are now unread data" - rated small, not important, so it is recorded for later and no fixer was sent.
- Skipped #4 (`reviews/702a-high.md`): "now have callers only in tests" - rated small, not important; removing or re-testing those types is left to a later decision.
- Skipped #5 (`reviews/702a-high.md`): "have no caller in src now; only tests use them" - rated small, not important, so the table and its tests were left as they are in this part.
- Skipped #6 (`reviews/702a-high.md`): "now has no caller at all" - rated small, not important, and recorded here as a leftover for a later cleanup.
- Skipped #7 (`reviews/702a-high.md`): "Missing space left where `ScriptLanguageGuesser` was removed" - rated small: style only, so no further pass was spent on it.
- Skipped #1 (`reviews/702a-check.md`): "although the record was not saved" - rated small; a change belongs in the ClaudeSkills original first, because the copy test requires the two files to be equal.
- Skipped #2 (`reviews/702a-check.md`): "over the repo's 3-30 line method rule" - rated small with no runtime effect; the split would have to be made in the ClaudeSkills original first and copied here.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/CLAUDE.md:90` The rewritten rule names the removed Grown-ups pill for `ChipRoom`, which measures the "Unlocked" chip (`reviews/702a-high.md` #1)
- `src/Dino/DinoReader.Core/FlavourWords.cs:9` Doc comments here and in `AnimalGuessAge.cs:8` still point to the deleted `FlavourGuess` (`reviews/702a-high.md` #2)
- `src/Dino/DinoReader.Core/LanguageRules.cs:64` `FlavourWords` and every language's word list are now unread data (`reviews/702a-high.md` #3)
- `src/Dino/DinoReader.Core/PageDraft.cs:34` `PageDraft`/`PageReading` now have callers only in tests, and some of their tests went with `StoryDraftTests.cs` (`reviews/702a-high.md` #4)
- `src/Dino/DinoReader.Core/VoiceFlavour.cs:61` `VoiceFlavours.ShapeOf` and `FlavourShape` have no caller in `src`; only tests use them (`reviews/702a-high.md` #5)
- `src/Dino/DinoReader.Core/Story.cs:113` `Story.NewOwnBook` has no caller and no test (`reviews/702a-high.md` #6)
- `.github/scripts/check-reader-schema.mjs:24` Missing space where `ScriptLanguageGuesser` was removed; same at `check-reader-schema.test.mjs:47` (`reviews/702a-high.md` #7)
- `.github/scripts/test-map.mjs:420` `run` can exit 0 and print the record path although the record was not saved (`reviews/702a-check.md` #1)
- `.github/scripts/test-map.mjs:464` `runGroups` is 31 lines, over the 3-30 line method rule (`reviews/702a-check.md` #2)
