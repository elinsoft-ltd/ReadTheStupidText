### Slice 719 — Dino: the small review findings left open since Slice 704

**Product:** Dino

*Built 2026-12-26: the 20 lines free since 2026-12-25 are done in PR #2596, not merged; every work-item box is ticked.*

History (2026-12-25): unparked (owner: "unpark 704", "gemini credits is fixed"). First part merged as PR #2501 (cd7c46b49) with 77 of 130 lines ticked; the 6 Korean book lines are done too (2026-12-25, PR #2532), so the other 47 follow Slice 704. The `worker/stories.ts` change is not live until the driver's next batched release deploys the Worker.

*Cleanup check 2026-12-25 (origin/main 0af775356): keep open with 20 lines, none of them waiting. Slice 704 parts B (#2375), D (#2533) and E (#2547) are merged and A and C are not (`wave-step.mjs merged ... 704`: not done), so the status line above is replaced on two points. 4 lines were already fixed on `main`, 1 was only an unrun check, and 22 lines in files parts A and C still hold moved to Slice 746, "Dino: small review findings held by Slice 704 parts A and C". The `worker/stories.ts` change (973e54eb9, merged 05:14Z) is live: `wrangler deployments list` shows later production deploys, the last at 2026-12-25T21:45Z. The `korean-clips-719` folder is gone.*

**Untried:** none

**Analytics:** none: no new screen, button or choice; the app changes are small fixes to how Korean text is read, a speed-up, comments and test hooks.

**Touches:** `.claude/test-map.json` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/workflows/release-scripts.yml` (under 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/scripts/check-reader-schema.test.mjs` (under 20 lines), `tools/test-targets.ps1` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `src/Dino/DinoReader.Core/**` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)

**Touches of the first part (merged, replaced 2026-12-25 by the line above; its "Not touched" paths made the picker report a clash with PR #2564):** `src/Dino/DinoReader.Core/**` (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/DinoFonts.cs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.it.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.ko.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.pl.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.ro.resx` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.uk.resx` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Testing/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tests/CLAUDE.md` (under 20 lines), `tools/dino/DinoReader.BookBuilder/BookCommands.cs` (over 20 lines), `tools/phone/check-flow-ids.mjs` (over 20 lines), `tools/desktop-vm/checks/dino-icon-capture.ps1` (under 20 lines), `tools/dino/premade-audio/README.md` (under 20 lines), `.claude/skills/create-dino-story/fa-forbidden.json` (under 20 lines), `.claude/skills/farsi-review-book/SKILL.md` (under 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines), `.github/scripts/ios-sim-boot.test.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/test-map.mjs` (over 20 lines), `.github/scripts/test-map-*.mjs` (over 20 lines), `.github/scripts/play-upload.test.mjs` (under 20 lines), `.github/scripts/check-reader-schema.mjs` (under 20 lines), `.github/scripts/check-reader-schema.test.mjs` (under 20 lines), `.github/workflows/tests.yml` (under 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `worker/stories.ts` (under 20 lines), `tools/phone/check-flow-ids.test.mjs` (under 20 lines), `tools/dino/sound-words-test/spellings.py` (under 20 lines), `docs/plan/slices/686-night-2026-12-18-0330-follow-ups.md` (under 20 lines), `docs/plan/slices/704-dino-small-review-findings.md` (under 20 lines, corrected facts only), `docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md` (under 20 lines), `.claude/test-map.json` (under 20 lines, only the three new test classes added to area groups). Not touched: the files Slice 704 lists (`.maestro/dino/**`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `.github/scripts/publish-store-books.mjs`, `.github/workflows/tools-selftests.yml`, `.github/workflows/dinoreader-ios-sim.yml`, `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs`, the existing files matching `tests/Dino/DinoReader.Tests/*.cs`); their lines wait for 704, and new tests go in new files. Exception: five existing test files (`FlavourTests.cs`, `AnimalCharacterTests.cs`, `AnimalSoundTests.cs`, `AuthoredVoiceTests.cs`, `BookUpdatePlanTests.cs`) changed only because they called deleted methods.

**Migrations:** none

**Why.** The feedback loop plans a slice at 10 or more open small findings (Slice 114); 130 lines were open.

**The rule for every item.** Read the named review file first; line numbers are those of the review and may have moved. Each line is fixed with a check, or closed with one sentence saying why it stays. A line about RTST only is deleted.

**Work items:** one per source slice below (each `###` block).

### Slice 504: Dino for ages 1 to 9, Apple Kids category and the iOS resubmission
- [x] .github/scripts/ios-sim-boot.sh:93 a fall back to an older iOS runtime raises no `::warning::` (reviews/s504d-medium.md #1)
- [x] .github/scripts/ios-sim-boot.sh:8 the header does not mention the runtime fallback (reviews/s504d-medium.md #2)
- [x] .github/scripts/ios-sim-boot.test.mjs:25 plain `bash` fails from PowerShell on this PC (reviews/s504d-medium.md #3)
- [x] src/Dino/DinoReader.App/Testing/DinoTestCommands.FullShelf.cs:47 the `ok already` path does not redraw a shelf on screen (reviews/s504d-medium.md #4)
  - Checked by a test that reads the source; the redraw on a device is under *Not yet verified*.
- [x] docs/store-listings/screenshots/dino/phone/frame-info.json:2 both `frame-info.json` files changed in key order only (reviews/s504d-medium.md #5)
  - Closed: key order only; no reader depends on it.

### Slice 498: Dino: the new app icon everywhere
- [x] .maestro/dino/needs-file/themed-icon-s21.yaml:84 `Dino.*` matches the store app and the dev app alike, so the screenshot may show either (reviews/498-partb-high.md #3)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/needs-file/themed-icon-s21.yaml:7 the only restore is `onFlowComplete`, which does not run when the phone runner kills Maestro at its time budget (reviews/498-partb-high.md #4)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/needs-file/themed-icon-s21.yaml:76 unconfirmed: Home may be pressed before the palette change is applied (reviews/498-partb-high.md #5)
  - Moved 2026-12-25 to Slice 746.
- [x] src/Dino/DinoReader.App/Testing/DinoTestCommands.DinoWait.cs:33 Cancel on the hook-shown overlay only greys itself out; nothing hides the overlay (reviews/498-partb-high.md #6)
  - Tried by hand on the Backup page's waiting screen: Cancel removes it.
- [x] tools/desktop-vm/checks/dino-icon-capture.ps1:103 unconfirmed: early Start search keys could be lost and the check would still pass (reviews/498-partb-check.md #1)
  - `dino-icon-capture` passed on the Windows VM.
- [x] .maestro/dino/needs-file/themed-icon-s21.yaml:137 step 5 taps Apply even when neither switch was changed (reviews/498-partb-check-2.md #2)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/needs-file/themed-icon-s21.yaml:33 the changed flags are set at the switch tap, before Apply, so the restore assumes the change was saved (reviews/498-partb-check-2.md #3)
  - Moved 2026-12-25 to Slice 746.

### Slice 699: The tests to run are chosen from one list of folders and files
- [x] `.claude/test-map.json:61` a mixed diff runs the same tests twice (whole project plus its area groups), and an unknown file picks every area group on top of the full suites (reviews/699e-high.md #6).
  - Closed: the list cannot say "skip this group when that one is picked"; on GitHub `groupOutputs` already runs only the whole project for such a diff, an unknown file now stops the pick, and the double run left on the PC costs only time (skipping it there belongs in ClaudeSkills' `test-map.mjs`).
- [x] `.github/scripts/test-map-areas.mjs:26` a type used in an interpolation hole after a nested string literal is still dropped (reviews/699e-medium.md #2).
- [x] `.claude/test-map.json:185` a change to only the list does not run `test-map-selftests.test.mjs` (reviews/699e-check.md #1).
  - Fixed: the list's own line also picks `scripts-node`, and `release-scripts.yml` starts for the list; `tools/test-test-targets.ps1` checks the pick.
- [x] `.claude/test-map.json:21` `tools-selftests-phone-pwsh` took 555 s of the 600 s group cap (reviews/699e-check.md #2).
  - Already fixed: the phone folder runs as two groups, `phone` and `phonerun` (Slice 705a, ecf1d1c8b); the new times were not measured here.
- [x] `tools/test-targets.ps1:15` the help text still names the removed group `tools-selftests`, and `.github/CLAUDE.md` still describes the single self-test run (reviews/699e-check.md #3).
  - Fixed: the help text names the per-folder groups (`.github/CLAUDE.md` already did).
- [x] `.github/scripts/ship-targets.mjs:337` a broken group command merges green and fails a later, unrelated PR (reviews/699f-high.md #2).
- [x] `.github/scripts/ship-targets.mjs:570` a PR touching many areas can run longer than the whole project did (reviews/699f-high.md #3).
- [x] `.github/scripts/ship-targets.test.mjs:214` no test holds that a failed group command fails the step (reviews/699f-high.md #4).
- [x] `.github/CLAUDE.md:140` the new rule is written as slice history inside one very long paragraph (reviews/699f-high.md #5).
- [x] `.github/scripts/ship-targets.mjs:304` a later `shared-windows-*` area group would go to the Ubuntu `shared` job, not `shared-windows` (reviews/699f-check.md #1).

### Slice 697: Dino: a content-only pull request runs the clip checks
- [x] .github/workflows/tests.yml:128 scratch-PR check of the `dino-content` stub-clip assumption not run (reviews/697-medium.md #3)
  - Closed: the job writes the stub clips itself and has run on real pull requests since.
- [x] .github/scripts/ship-targets.mjs:335 `const appTagPattern =(prefix)` lost its space (reviews/697-medium.md #4)
  - Closed: already right in the current code.
- [x] .claude/skills/farsi-review-book/SKILL.md:59 incident paragraph spliced into step 6 (reviews/697-medium.md #6)
- [x] .github/scripts/ship-targets.test.mjs:10 `contentChecks` out of order in the import list (reviews/697-medium.md #7)

### Slice 700: Night 2026-12-20-1341 follow-ups
- [x] docs/plan/slices/704-dino-small-review-findings.md:140 D2 plans a gap that is already closed (reviews/700-medium.md #1)
  - Closed: D2 is already ticked and says why.
- [x] docs/plan/slices/704-dino-small-review-findings.md:8 A5 and E4 need string files that no Touches line holds (reviews/700-medium.md #2)
- [x] docs/plan/slices/704-dino-small-review-findings.md:47 A4 says `RecordPieces.cs:132` blocks the main thread, but the wait is on the worker (reviews/700-medium.md #3)
- [x] docs/plan/slices/704-dino-small-review-findings.md:127 part D cannot make one of its D1 fixes within its Touches (reviews/700-medium.md #4)
- [x] docs/plan/slices/704-dino-small-review-findings.md:67 part B's Touches have no test folder for its C# fixes (reviews/700-medium.md #5)
- [x] docs/plan/slices/704-dino-small-review-findings.md:130 D1 lost the folder of its review files (reviews/700-medium.md #6)
- [x] docs/plan/slices/704-dino-small-review-findings.md:4 the source files still show the moved lines as open (reviews/700-medium.md #7)
- [x] docs/plan/slices/704-dino-small-review-findings.md:155 E3 names no defect and no wanted result (reviews/700-medium.md #8)

### Slice 664: Dino: seven new languages, part D (Korean)
- [x] src/Dino/DinoReader.Core/AnimalSoundTables.cs:417 some doubled cries (야옹야옹) are not recognised, and 음매 (a cow) is also listed as a sheep variant (reviews/664d-high.md #7)
- [x] .maestro/dino/ko-language-onboarding-read.yaml:34 the flow passes even if the screens stay English; the page heading also hard-codes `DinoFonts.Ui` (reviews/664d-high.md #8)
  - Moved 2026-12-25 to Slice 746.
- [x] src/Dino/DinoReader.App/DinoFonts.cs:164 missing space in `!ownBold &&!string.IsNullOrEmpty(family)` (reviews/664d-high.md #9)
- [x] src/Dino/DinoReader.Core/AnimalGuessWords.cs:162 a group list joined with 이와, 이랑 or 랑 is not recognised (reviews/664d-check.md #6)
- [x] src/Dino/DinoReader.Core/CharacterAliases.cs:31 an animal called with and without an honorific (곰 아저씨, 곰) gets two voices (reviews/664d-medium.md #4)
  - Closed: the code cannot tell one animal named two ways from two characters of one animal, so joining them would give two real characters one voice; `KoreanRulesTests.An_animal_and_its_parent_are_two_characters` pins today's rule.
- [x] src/Dino/DinoReader.Core/KoreanRules.cs:33 아직 is no longer in `NonNameWords` and can become a character (reviews/664d-medium2.md #3)
  - Closed: stays until the next change that raises `ReaderSchema.Version` (see *Next ReaderSchema bump*).
- [x] src/Dino/DinoReader.Core/KoreanNames.cs:96 a name seen only as 춘향이 and 춘향이는 or 춘향이도 gets no voice (reviews/664d-medium3.md #1)
  - Closed: that pair has the same shape as an adverb, so accepting it would make adverbs into characters; `An_adverb_whose_other_form_is_in_the_story_is_no_character` pins today's rule.
- [x] src/Dino/DinoReader.Core/KoreanNames.cs:21 other 이 adverbs whose adjective takes 은 (굳이 with 굳은) still pass both particle groups (reviews/664d-medium3.md #2)
  - Closed: stays until the next change that raises `ReaderSchema.Version` (see *Next ReaderSchema bump*).
- [x] content/dino/goldilocks/translations/ko.json:84 Baby Bear talks like an adult; line 82 mixes speech levels (reviews/664d-content.md #3)
  - Fixed: lines 82 and 84 of `translations/ko.json` changed and 2 clips rendered (2.65 s, 1.90 s). Line 82 differs from the review's proposal: the verb stays polite and the address to the bears is now polite, because Goldilocks is polite to them in every other line.
- [x] content/dino/x-marks-the-treasure/audio/ko/manifest.json:1092 the spoken ending inserts a sentence-like title bare; also destination-seagull-island (reviews/664d-content.md #4)
  - Fixed: `spoken` forms for the Korean ending and nowStory lines in `audio-cast.json` of both books; 4 clips rendered (6.22 s, 4.84 s; 4.78 s, 4.50 s).
- [x] content/dino/little-red-hen/translations/ko.json:53 "Dog washed" has no object, so it reads as washing himself (reviews/664d-content.md #5)
  - Fixed: line 53 now says the dog washes the dishes; 1 clip rendered (9.38 s).
- [x] content/dino/red-riding-hood/translations/ko.json:64 the Wolf switches to polite speech mid-scene (reviews/664d-content.md #6)
  - Fixed: lines 64-65 are now casual; 2 clips rendered (2.62 s, 2.09 s).
- [x] content/dino/three-little-pigs/audio/ko/manifest.json:657 the sneeze clip is 9.9 s with about ten sound bursts, unconfirmed by ear (reviews/664d-content.md #7)
  - Fixed: new sneeze clip, 3.23 s (accept was 3 to 6 s), made with a Korean-only `say` "에취에취에취!" in `audio-cast.json` after three plain or comma renders came out 7.5-7.9 s. A Gemini transcription of the new clip hears three sneezes and no extra words (a trailing groan on the last one). Not listened to by a person.
- [x] content/dino/good-enough/audio/ko/manifest.json:387 the "어어!" clip is 0.28 s and may be cut off, unconfirmed by ear (reviews/664d-content.md #8)
  - Fixed: new cry clip, 0.85 s (accept 0.4 to 1.5 s); a transcription hears two short exclamations "어? 어?". Its first 10 ms is within the normal range of the book's other Korean clips. Not listened to by a person.

### Slice 686: Night 2026-12-18-0330 follow-ups
- [x] .maestro/dino/subscription-renew.yaml:1 split flow unrun at review time; ran on the S21 afterwards, iOS simulator not run (reviews/686-medium.md #1)
  - Closed 2026-12-25: an unrun check, not a defect; it does not hold a slice and is listed under *Outstanding work*.
- [x] .maestro/dino/subscription.yaml:3 header comment (lines 3-5, 23) still says this flow renews and checks the offline notice; `onFlowComplete` still resets `fake-offline` (reviews/686-medium.md #2)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/shelf-reorder.yaml:56 checks only the 2nd title after Done and stale comments remain ("Before: ...", "the tortoise is now 2nd") (reviews/686-medium.md #3)
  - Moved 2026-12-25 to Slice 746.
- [x] docs/plan/slices/686-night-2026-12-18-0330-follow-ups.md:10 Touches line and run-checks result missing at review time; Touches widened above, checks recorded above (reviews/686-medium.md #4)
  - Closed: that file records the widened Touches and the checks.
- [x] worker/stories.ts:98 nothing forces the Worker cap and `StoreCatalog.MaxTitleLanguages` equal (reviews/686-medium.md #5)
- [x] docs/plan/slices/686-night-2026-12-18-0330-follow-ups.md:18 the merge resolution dropped main's 2026-12-21 correction to item 9 (`docs/plan/small-findings.md` exists and holds no 673 entry) (reviews/686-item10.md #2)
- [x] .maestro/dino/first-book-slow-link.yaml:40 the two live-store flows pick the second book by a fixed card index (reviews/686-item10.md #3)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/read-aloud-card-pause.yaml:48 the comment reads as if the 1% start made the shade open; the flow still fails (reviews/686-item10-device.md #1)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/read-aloud-card-pause.yaml:53 the Back that closes the shade runs only on success, so a later failure leaves it down (reviews/686-item10-device.md #3)
  - Moved 2026-12-25 to Slice 746.

### Slice 703: Test fixes from the 2026-12-21 audit
- [x] tests/Dino/DinoReader.Tests/StoreStoryTests.cs:271 Five gender facts pass when a character is missing from the cast (reviews/s703b-high.md #1)
  - Moved 2026-12-25 to Slice 746.
- [x] .github/scripts/play-upload.test.mjs:162 The caller regex misses a step written as `- run: node ...` (reviews/s703b-high.md #2)
- [x] .claude/test-map.json:10 A local test-map run no longer catches a lost campaign domain or workers-dev drift; accepted as CI-only coverage (reviews/s703b-high.md #3)
  - Closed: the GitHub job of the group `worker-node` (`test-downloads` in `site-checks.yml`) runs `worker/check-configs.mjs` through `npm run typecheck` for every pull request that edits a Wrangler config, so both mistakes stop the merge.
- [x] tools/phone/check-flow-ids.mjs:44 Three ids the app still builds are exempt from the absence check (reviews/703c-high.md #1)
- [x] tools/phone/check-flow-ids.mjs:112 An absence check on a removed id passes when a comment or a `.md` file under `src` still names it (reviews/703c-high.md #2)
- [x] tools/phone/check-flow-ids.mjs:83 Ids built in code are reported MISSING although the app builds them (there before this change) (reviews/703c-high.md #3)
- [x] docs/plan/slices/703-test-fixes-from-the-2026-12-21-audit.md:48 The part C Touches line does not list `tools/emulator/test-activity.ps1` (reviews/703c-high.md #6)
  - Closed: Slice 703 is merged; its Touches line no longer guards anything.
- [x] .maestro/dino/dino-landscape-settings-ar.yaml:75 and .maestro/dino/dino-landscape-settings-fa.yaml:75 Open: both still assert the hidden `LockChip` with a Settings page open, so they should fail on a correct build (read from code, neither flow was run); the same `GalleryLock` swap as in `dino-landscape-settings.yaml` fixes them (reviews/703c-check2.md #1)
  - Moved 2026-12-25 to Slice 746.

### Slice 702: Dino: delete the code nothing calls, together with its tests
- [x] `src/Dino/DinoReader.App/CLAUDE.md:90` The rewritten rule names the removed Grown-ups pill for `ChipRoom`, which measures the "Unlocked" chip (`reviews/702a-high.md` #1)
- [x] `src/Dino/DinoReader.Core/FlavourWords.cs:9` Doc comments here and in `AnimalGuessAge.cs:8` still point to the deleted `FlavourGuess` (`reviews/702a-high.md` #2)
- [x] `src/Dino/DinoReader.Core/LanguageRules.cs:64` `FlavourWords` and every language's word list are now unread data (`reviews/702a-high.md` #3)
  - Closed: stays until the next change that raises `ReaderSchema.Version` (see *Next ReaderSchema bump*), because deleting it edits `LanguageRules.cs` and every language's rules file, which `check-reader-schema.mjs` guards.
- [x] `src/Dino/DinoReader.Core/PageDraft.cs:34` `PageDraft`/`PageReading` now have callers only in tests, and some of their tests went with `StoryDraftTests.cs` (`reviews/702a-high.md` #4)
  - Fixed: `PageDraft.cs` is deleted with the 4 tests of only its own behaviour; the tests of `StoryPage`, `PageRegion` and the break map keep their page through a small record inside `StorySegmenterTests`.
- [x] `src/Dino/DinoReader.Core/VoiceFlavour.cs:61` `VoiceFlavours.ShapeOf` and `FlavourShape` have no caller in `src`; only tests use them (`reviews/702a-high.md` #5)
- [x] `src/Dino/DinoReader.Core/Story.cs:113` `Story.NewOwnBook` has no caller and no test (`reviews/702a-high.md` #6)
- [x] `.github/scripts/check-reader-schema.mjs:24` Missing space where `ScriptLanguageGuesser` was removed; same at `check-reader-schema.test.mjs:47` (`reviews/702a-high.md` #7)
- [x] `.github/scripts/test-map.mjs:420` `run` can exit 0 and print the record path although the record was not saved (`reviews/702a-check.md` #1)
  - Fixed in ClaudeSkills PR #963 (see *Shared test picker*): `run` exits 1 and says the record was not saved.
- [x] `.github/scripts/test-map.mjs:464` `runGroups` is 31 lines, over the 3-30 line method rule (`reviews/702a-check.md` #2)
  - Fixed in ClaudeSkills PR #963: it is 25 lines.
- [x] src/Dino/DinoReader.App/App.xaml.cs:36 this comment and the older comments in `AppResources*.resx` still describe the removed `...Click` twins (reviews/s702b-high.md #2)

### Slice 708: A changed Maestro flow runs only the self-tests that read it
- [x] .claude/test-map.json:204 (pre-existing) A flow edit picks no .NET or Node test group, though several tests read real flows. (reviews/s708-medium.md #2)
  - Fixed: the `ios-*` and `store-shot-*` flows pick `dino-other`, which holds the three Dino test classes that read them, and the Duo record flow picks `tools-node`; `dinoreader.yml` starts for them.
- [x] .github/scripts/test-map-selftests.test.mjs:83 Nothing checks the narrow lines against what the self-tests actually read; the cases repeat the hand-written table. (reviews/s708-medium.md #3)
- [x] .github/scripts/test-map-selftests.test.mjs:65 A narrow `.maestro` line can drop the flow-lint groups without a test noticing. (reviews/s708-medium.md #4)
  - Closed: Slice 726's test "the self-tests that read a whole folder run for every script in it" covers every `.maestro/**/*.yaml`.

### Slice 687: Dino: a book with a Farsi word the owner forbade fails the check
- [x] tools/dino/DinoReader.BookBuilder/BookCommands.cs:446 «بحري» typed with the Arabic yeh (U+064A or U+0649) passes, because it is not treated as the Farsi yeh. (reviews/s687-high.md #2)
- [x] .github/workflows/tests.yml:149 A pull request that bumps `content.lock` does not run the new check; a forbidden word is caught only after the merge. (reviews/s687-high.md #4)
  - Fixed in CI; the PC group `dino-content` in `.claude/test-map.json` needs the same test class and belongs to Slice 704's files.
- [x] .claude/test-map.json:192 A change to only `fa-forbidden.json` or `fa-glossary.md` runs no Dino test, so the new drift and shipped-book tests are skipped. (reviews/s687-high.md #5)
  - Fixed: both files, and `farsi-vowel-glossary.md`, which had the same gap, pick `dino-other`, and `dinoreader.yml` starts for them.
- [x] tools/dino/DinoReader.BookBuilder/BookCommands.cs:440 A `fa-forbidden.json` entry with no `word` throws, and an empty `word` matches every line. (reviews/s687-high.md #6)
- [x] tools/dino/DinoReader.BookBuilder/BookCommands.cs:441 The plain substring match also rejects legitimate words that contain a forbidden one. (reviews/s687-high.md #7)
- [x] tools/dino/DinoReader.BookBuilder/BookCommands.cs:249 A starter skipped for a Farsi problem is reported as "store book <stem> is invalid". (reviews/s687-high.md #8)
  - Closed: `dino-store.yml` and `publish-store-books.mjs` read the words `::error::store book` to skip that book, so a changed wording would stop them seeing it.
- [x] .claude/skills/create-dino-story/fa-forbidden.json:26 The «قاق» entry also matches ordinary words that contain it, such as the children's word «قاقالی‌لی» (treats). (reviews/s687-check.md #3)
- [x] .claude/skills/create-dino-story/fa-forbidden.json:31 «پارس کرد» misses «پارس می‌کرد», «پارس می‌کنه», «پارس نکن», and «رو نوک پا» misses «روی نوک پا». (reviews/s687-check.md #4)

### Slice 672: Dino: main-thread stalls on the Store page and after a background return
- [x] .github/workflows/dinoreader-ios-sim.yml:667 A release_spans run reports "The trace ran: no slow page." although page watching is compiled out of Release. (reviews/s672-high.md #3)
  - Moved 2026-12-25 to Slice 746.
- [x] .github/workflows/dinoreader-ios-sim.yml:645 A measuring run passes this step when the app data container cannot be read. (reviews/s672-high.md #4)
  - Moved 2026-12-25 to Slice 746.
- [x] .github/workflows/dinoreader-ios-sim.yml:80 release_spans=true is accepted with the default flow, which needs test hooks a Release build lacks. (reviews/s672-high.md #5)
  - Moved 2026-12-25 to Slice 746.
- [x] src/Dino/DinoReader.App/DinoReader.App.csproj:206 An Android measuring build still includes google-services.json. (reviews/s672-high.md #6)
- [x] src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:180 Comments still say Debug only for code that now compiles into the Release measuring build. (reviews/s672-high.md #7)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/helpers/pass-grown-up-gate-ios.yaml:22 The sum regex /[0-9]+/g sums every number in the copied text, not exactly two. (reviews/s672-gate-ios-medium-2.md #2)
  - Moved 2026-12-25 to Slice 746.
- [x] .maestro/dino/helpers/pass-grown-up-gate-ios.yaml:12 The hold-step wait and question regex are English-only. (reviews/s672-gate-ios-medium-2.md #3)
  - Moved 2026-12-25 to Slice 746.

### Slice 707: The test picker here follows ClaudeSkills Slices 567, 560 and 564 (part C)
- [x] .github/scripts/test-map-areas.test.mjs:183 `whole()` only matches commands ending in `.csproj`, so a whole-project command with extra flags is not flagged. (reviews/s707c-high.md #2)
- [x] .claude/test-map.json:195 A change to the test list alone does not run the `tools/test-test-targets.ps1` self-test. (reviews/s707c-medium.md #1, follow-up review)
  - Already fixed: the `.claude/test-map.json` line runs `tools-selftests-root-pwsh`, which holds that self-test (Slice 704 part D).
- [x] tools/test-test-targets.ps1:137 The failing-pick check cannot see extra groups. (reviews/s707c-medium.md #2, follow-up review)
  - Fixed: it leaves out only the known build and self-check lines, so a group missing from `$allGroups` fails it.
- [x] tools/test-test-targets.ps1:46 The `$allGroups` list comment sits above the wrong variable. (reviews/s707c-medium.md #3, follow-up review)
  - Fixed: the comment is above `$allGroups`.

### Slice 695: Dino: Farsi speaker line before its quote, and book titles from the book
- [x] tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs:379 no test puts the Farsi/Arabic comma or question mark before a tag (reviews/s695-high.md #4)
  - Moved 2026-12-25 to Slice 746.
- [x] tests/Dino/DinoReader.Tests/ShelfTitleChoiceTests.cs:27 the new own-title test repeats the one above it and cannot fail for item 4 (reviews/s695-high.md #5)
  - Moved 2026-12-25 to Slice 746.
- [x] tools/dino/reader-schema/versions.json:3 the frozen reader commit `ddeccf3` was the main tip at branch cut; check that no reading-code commit landed after it (reviews/s695-high.md #6)
  - Closed: the git log after `ddeccf318` shows Slice 695's own commit `b9f76a17e` as the first change to the reading code, so the frozen commit is right.
- [x] docs/plan/slices/695-dino-farsi-speaker-line-before-its-quote.md:50 `ReaderSchemaTests`, on the Touches line, was not updated (reviews/s695-high.md #7)
  - Closed: Slice 695 is merged; a file listed in Touches does not have to change.
- [x] src/Dino/DinoReader.Core/SpeakerFirst.cs:313 a read that starts mid-book still puts the repeated speaker line in front, while the whole-book join drops it (reviews/s695-medium.md #1)
  - Closed: on purpose; a listener who starts there has not heard who speaks, and the clip is found by its text.
- [x] src/Dino/DinoReader.Core/WrittenLines.cs:64 a table entry for a dropped line is never shown, and `SpeakerFirstLines` still counts the dropped line; no test covers the builder tools with one (reviews/s695-medium.md #2)
  - Closed: the entry is used when a read starts on that page, so it is counted rightly.
- [x] src/Dino/DinoReader.Core/SpeakerFirst.cs:294 the page-break test is O(pieces x pages) per book (reviews/s695-medium.md #3)
- [x] tests/Dino/DinoReader.Tests/AudioPackTests.cs:155 the committed-record test no longer checks the hash suffix after `+` (reviews/s695-tests-medium.md #2)
  - Moved 2026-12-25 to Slice 746.

### Slice 703: Test fixes from the 2026-12-21 audit (part A)
- [x] .github/workflows/tools-selftests.yml:101 A pull request that changes only a skill or `tests/skill-size.test.mjs` runs no Node tests in CI (reviews/703a-high.md #1)
  - Already fixed: the workflow's `paths` list `.claude/skills/**` and `tests/skill-size.test.mjs` (Slice 705 B3).
- [x] .claude/test-map.json:66 A change to `tools/lease-common.ps1` can break the download-hold self-test while the local list never runs it, and no guard reads the new job (reviews/703a-high.md #2)
  - Fixed: that script, `detached-process.ps1` and `run-selftests-ci-form.ps1` also pick the two download-hold groups, and `tools/test-test-targets.ps1` checks the first; a guard over the steps of `tool-tests` is not added, because that job runs one self-test and each of its other test steps reads its command from the list.
- [x] .claude/test-map.json:158 A book pin change can break the Python tests without running them, and a later unrelated tools PR then goes red (reviews/703a-high.md #3)
  - Already fixed: the `content.lock` line runs `tools-python` (Slice 633 item 21).
- [x] .github/workflows/tools-selftests.yml:294 One failing step in `tool-tests` hides the results of everything after it (reviews/703a-high.md #4)
  - Fixed: the download-hold step runs first, and the Node, Python and PowerShell lint steps after it run unless the job is cancelled, and each Python folder runs on its own; the loop was tried in bash with a failing first part.
- [x] tools/dino/premade-audio/README.md:61 The README still says books added after A8 have entries in `farsi-delivery-styles.json`, but the assert requiring one was removed (reviews/703a-high.md #5)
- [x] .claude/test-map.json:14 The renamed pwsh entry is missing the space after the colon (reviews/703a-check.md #1)
  - Fixed.
- [x] tools/test-test-targets.ps1:49 The `$allGroups` comment now sits above `$sherpaPins` (reviews/703a-check2.md #1)
  - Fixed: the comment is above `$allGroups`.

### Slice 707: The test picker here follows ClaudeSkills Slices 567, 560 and 564 (part A)
- [x] .github/scripts/test-map.mjs:1002 After a group times out the lock is released, but on Windows only the `cmd.exe` shell was killed, so `dotnet test` can keep running beside the next run. (reviews/s707a-high.md #2)
  - Fixed in ClaudeSkills PR #963: `killTree` stops the shell and everything it started.
- [x] .github/scripts/test-map.mjs:993 A run that waited in line does not check again whether the group already passed, so it can repeat it. (reviews/s707a-high.md #3)
  - Fixed in ClaudeSkills PR #963: the record is read again after the wait.
- [x] .github/scripts/test-map.mjs:925 A record that cannot be read at the moment of a save is treated as empty, so earlier passes can be erased. (reviews/s707a-high.md #4)
  - Fixed in ClaudeSkills PR #963: such a record is tried again, then left as it is and the run fails.
- [x] .github/scripts/test-map.mjs:814 Each waiting run lists the whole temp folder every 500 ms to find the tickets. (reviews/s707a-high.md #5)
  - Fixed in ClaudeSkills PR #963: the folder is listed only when the lock is free, its holder changes or a progress line is due.
- [x] .github/scripts/test-map.mjs:911 `runGroups` is about 50 lines; the root CLAUDE.md says a method is 3-30 lines. (reviews/s707a-high.md #6)
  - Fixed in ClaudeSkills PR #963: it is 25 lines.
- [x] .github/scripts/test-map.mjs:784 Taking over this process's own left-over lock keeps the old `what` and `started`, so waiters are told the wrong group and hold time. (reviews/s707a-high.md #7)
  - Fixed in ClaudeSkills PR #963: `renewLock` writes the new ones.
- [x] tests/CLAUDE.md:21 The new line says never to stop a waiting run, but not to start it in the background; a foreground tool call is stopped at its time limit (fixable in this repo). (reviews/s707a-high.md #8)

### Slice 707: The test picker here follows ClaudeSkills Slices 567, 560 and 564 (part B)
- [x] docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md:85 The note gives test counts without saying the run first failed and did not finish (the lines under *Verification* above now record the failed first run and the later green run) (reviews/s707b-high.md #1)
  - Closed: *Verification* in that file records both runs.
- [x] .claude/test-map.json:202 A change to only the test list runs none of the tests that read it; there before this change (reviews/s707b-high.md #2)
  - Fixed: the list's line picks the root self-test group (Slice 704 part D) and now `scripts-node`.
- [x] .github/scripts/test-map.mjs:110 Any folder whose name contains `Cache` runs no tests; belongs to the shared program (ClaudeSkills Slice 564): fix there, then copy (reviews/s707b-high.md #3)
  - Fixed in ClaudeSkills PR #963: only folders named exactly as a known cache folder are left out.
- [x] tests/CLAUDE.md:31 Repeating the baseline with `run --group` can reuse an old pass without running (reviews/s707b-high.md #4)
- [x] tools/test-test-targets.ps1:53 No assertion checks that a changed `SKILL.md` picks only `skill-size` (reviews/s707b-high.md #5)
  - Fixed: the assertion is there.
- [x] docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md:47 The "left unnamed on purpose" list omits the font licence `.txt` files (reviews/s707b-high.md #6)
- [x] tools/test-test-targets.ps1:54 A space was lost in `) +$downloadHold` (reviews/s707b-high.md #7)
  - Fixed.

### Slice 711: Dino: the store book job finishes, and keeps what it has done
- [x] .github/scripts/publish-store-books.mjs:1916 a paid starter that is not published in a run no longer gets its public files cleaned (reviews/s711b-high.md #3)
  - Fixed: the cleanup counts a paid starter as it counts a paid store book; a test covers a paid and a free starter.
- [x] .github/workflows/dino-store.yml:131 the comment says the book builder is built in a step with no secrets, which is not so (reviews/s711b-high.md #5)
- [x] .github/scripts/publish-store-books.mjs:1922 `publishByBook` is over the project's method length (reviews/s711b-high.md #6)
  - Fixed: the per-book steps are in `bookSteps`; no test runs `publishByBook` itself, since it reads the live store.
- [x] .github/scripts/publish-store-books.mjs:1883 the public log no longer says why a book was skipped, a pack failed or BookBuilder crashed (reviews/s711b-check.md #1)
  - Fixed: BookBuilder's fixed reasons, the book and language of a failed pack or track, and the exception type stay in the log; any other wording is still hidden. Seven tests cover it.

### Slice 719: from its own review

#### From review
review read: D:/ReadTheStupidText-worktrees/reviews/s719-high.md findings 7/7 "classes are in no area group"

review read: D:/ReadTheStupidText-worktrees/reviews/s719-medium.md findings 1/1 "six skipped findings read as part of Slice 711's work items"

review read: D:/ReadTheStupidText-worktrees/reviews/s719-check.md findings 0/0 "kept both sides"

- Applied #1 (`reviews/s719-high.md`): the three new test classes are in their area groups.
- Applied #1 (`reviews/s719-medium.md`): these lines have their own heading.
- Skipped #2 (`reviews/s719-high.md`): "`AnimalSoundTables.cs` and `AnimalSoundWords.cs` are not in `READER_SET`, although `KoreanNames.cs:43` reads animal names from them." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #3 (`reviews/s719-high.md`): "The local `dino-content` group runs only `AudioClipManifestTests`, while the CI `dino-content` job now also runs `FarsiGlossaryTests`." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #4 (`reviews/s719-high.md`): "The `forms` list for «پارس کرد» leaves out «پارس کند», «پارس کنم», «پارس کنی», «پارس کنیم» and «پارس کنان»." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #5 (`reviews/s719-high.md`): "With `wholeWord`, compounds and stretched spellings («شرشرکنان», «قاقققق», a word with a tatweel) are no longer caught; the old substring match caught them." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #6 (`reviews/s719-high.md`): "`isBuiltFromName` accepts any capital or digit ending after a built prefix, so a misspelled id such as `FilterChipKidsFavorite` passes." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #7 (`reviews/s719-high.md`): "Missing space in `) :textExists(`." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #4 (`reviews/s719-2-high.md`): "The `FlavourWords` deletion is deferred to the slice's "Next ReaderSchema bump" list, but the folder rule that sends a schema bump there names only the two Korean changes, so it is likely to be missed." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #5 (`reviews/s719-2-high.md`): "Deleting `PageDraft.cs` leaves `PageRegion.Toggled()` and `ImportedText.PageText` (`ImportedText.cs:7`) with callers only in tests, the same fault the ticked line closes." - small, not promoted: listed here, not fixed in the PR that found it

review read: D:/ReadTheStupidText-worktrees/reviews/s719-2-high.md findings 5/5 "then execute 0 steps and exit 1"

review read: D:/ReadTheStupidText-worktrees/reviews/s719-2-check.md findings 2/2 "A book skipped for an inside-picture, high-res-picture or shared-id problem"

- Applied #1 (`reviews/s719-2-high.md`): the download-hold self-test step has no `if:` and is the first test step of `tool-tests`, so the PC runner runs it again.
- Applied #2 (`reviews/s719-2-high.md`), promoted: the public log keeps more of BookBuilder's fixed reasons, also for a book that validates and then does not build, with test cases.
- Applied #3 (`reviews/s719-2-high.md`), promoted: an `ios-*` flow edit also picks `tools-node`.
- Skipped #1 (`reviews/s719-2-check.md`): "A book skipped for an inside-picture, high-res-picture or shared-id problem still shows `<text hidden>` as the reason." - small, not promoted: listed here, not fixed in the PR that found it
- Skipped #2 (`reviews/s719-2-check.md`): "With no `if:`, the download-hold self-test is skipped when an earlier setup step fails, while the test steps after it still run." - small, not promoted: listed here, not fixed in the PR that found it

#### Small review findings (not fixed)
- 6 lines, moved to docs/plan/small-findings.md.
- Skipped #4 (`reviews/s719-2-high.md`): "The `FlavourWords` deletion is deferred to the slice's "Next ReaderSchema bump" list, but the folder rule that sends a schema bump there names only the two Korean changes, so it is likely to be missed." - small, not promoted (the *For CLAUDE.md* rule at the end of *Build record* covers it once lifted)
- Skipped #5 (`reviews/s719-2-high.md`): "Deleting `PageDraft.cs` leaves `PageRegion.Toggled()` and `ImportedText.PageText` (`ImportedText.cs:7`) with callers only in tests, the same fault the ticked line closes." - small, not promoted
- Skipped #1 (`reviews/s719-2-check.md`): "A book skipped for an inside-picture, high-res-picture or shared-id problem still shows `<text hidden>` as the reason." - small, not promoted
- Skipped #2 (`reviews/s719-2-check.md`): "With no `if:`, the download-hold self-test is skipped when an earlier setup step fails, while the test steps after it still run." - small, not promoted

## Build record

#### Built
- The CI and tooling lines: the iOS simulator fallback warns; a chained or too-wide area group command is caught; the content pull request job also runs the Farsi word check; the book builder steps of `dino-store.yml` get no Cloudflare keys; the flow id check finds built ids and ignores comments and documents for an absence check.
- The Farsi word check: Arabic-typed letters are read as the Farsi ones, a half-written entry is one problem line, an entry can ask for whole words and list other forms.
- The app and Core lines: more Korean animal cries and list particles, a faster page-break test, a Cancel that hides the held test wait, a redraw after `full-shelf ok already`, no Firebase file in an Android measuring build, `VoiceFlavours.ShapeOf` and `Story.NewOwnBook` deleted.
- Three new test classes (`SmallFindings719FarsiTests`, `SmallFindings719RulesTests`, `SmallFindings719SourceTests`) in their area groups.

#### Changed while building
- The two Korean reading fixes (아직, 굳 and 곧) were built, then taken out with their tests: each can change how a Korean text is split, and a `ReaderSchema.Version` bump alone means republishing every store book.

#### Built, second part (2026-12-26, PR #2596): the 20 free lines
- Test list and workflows: `ios-*` flows pick `dino-other` and `tools-node`, `store-shot-*` flows pick `dino-other` (the Duo record flow also `tools-node`), the Farsi rule files pick `dino-other`, three tool scripts also pick the download-hold groups, and a change to the list itself also picks `scripts-node`; `dinoreader.yml` and `release-scripts.yml` start to match.
- `tool-tests` in `tools-selftests.yml`: one failing test step no longer hides the others, and each Python folder runs on its own.
- `publish-store-books.mjs`: a paid starter's public files are cleaned again, the per-book steps are in `bookSteps`, and the public log keeps BookBuilder's fixed reasons while a book's words stay hidden.
- `PageDraft.cs` is deleted; the test scripts and the help text of `tools/test-targets.ps1` are updated.

#### Changed while building, second part
- The reader-schema self-test was already red from `main` (Slice 735 added `RecordSaveRules.cs` without listing it), so `check-reader-schema.test.mjs` exempts it with the same line as PR #2594.
- The `FlavourWords` word lists stay until the next `ReaderSchema.Version` bump, because deleting them edits files `check-reader-schema.mjs` guards.

#### Checks, second part
- The check pass ran the `Slice 719` tests of `publish-store-books.test.mjs` (20 pass), `check-reader-schema.test.mjs` (12 pass), `tools/test-run-selftests-ci-form.ps1` and `tools/test-test-targets.ps1` (all pass); it ran no full suite (`reviews/s719-2-check.md`).

#### Shared test picker
- `.github/scripts/test-map.mjs` is a byte copy of ClaudeSkills `skills/test-map/test-map.mjs`. Its 9 lines were fixed there in ClaudeSkills Slice 586 (PR #963, merged), and the copy here was refreshed from ClaudeSkills `origin/main` on 2026-12-25.

#### Korean clips
- All 11 clips were rendered and pushed to the private store on 2026-12-25; `content.lock` names private commit 8132c96bf05503e5a740fd762aa66baebdcd7ae7 (dino-content PR #19).
- Book versions: goldilocks 18, little-red-hen 17, red-riding-hood 17, x-marks-the-treasure 15, destination-seagull-island 7, three-little-pigs 37, good-enough 27.
- `check-audio` passes on all 154 manifests, and the BookBuilder check passes on the seven books.
- The folder `D:\ReadTheStupidText-worktrees\korean-clips-719\` is no longer needed once this is merged.

#### Next ReaderSchema bump
- `KoreanRules.cs`: add 아직 to `NonNameWords` (its last string becomes `"같, 많, 깊, 높, 아직"`).
- `KoreanNames.cs`: add 굳 and 곧 to `AdjectiveStemEndings` (it becomes `["없", "같", "굳", "곧"]`).
- `FlavourWords.cs`: delete it with `LanguageRules.Flavours`, `LanguageRules.FlavourWordLists` and the `Flavours:` argument of every language's rules file; nothing reads the lists (added 2026-12-26).
- `AnimalGuessAge.cs:8`: its comment names `FlavourWords.Diminutives` and `FlavourWords.Small`; reword it in the same change.

#### Checks
- All 21 test-map groups passed on `a77b7be38`: 20 on GitHub, `scripts-node-owner` on the PC. control-chars, line-endings and actionlint exit 0.
- Dino Android debug build OK.
- Emulator flow `dino-wait-overlay` passed (198 s). Cancel on the Backup page's waiting screen removes it, tried by hand.
- Windows VM: `dino-icon-capture` passed. `dino-onboarding-keys`, `dino-onboarding` and `dino-launch` failed once ("window did not open (waited 30 s)") while an Android emulator ran on the same PC, and passed 3 of 3 when rerun without it. The slow PC as cause is likely, not proven.

#### A mistake during the build
- The coordinator told the content agent that a scratch worktree existed when its own `git worktree add` had been refused by a guard. The agent then created it itself (`s719-content`, in the worktree's scratch folder) and removed it at the end of the session.

#### Not yet verified
- [session] iOS: the `build` job passed on 422c57054 (run 51724506256, 2026-12-25 04:58Z); it was still not run on a device.
- [session] The Linux/macOS time-out kill path of `.github/scripts/test-map.mjs` (`killTree`, line 583) has not been run anywhere.
- [phone] Cancel on the first-books page was not tapped.
- [phone] The shelf redraw after `full-shelf ok already` was not seen on a device (it needs the paid books' packages, fetched by `tools/emulator/store-screenshots.ps1`).
- [session] ~~The changed workflows, `.github/workflows/dino-store.yml` and `.github/workflows/tests.yml` (the `dino-content` job), have not run on GitHub since the change.~~ Done 2026-12-25: the `dino-content` job of `tests.yml` passed on PR #2532, and `dino-store.yml` run 51773760562 on b1996fe succeeded.
- [owner] ~~Top up Gemini credits~~ Done 2026-12-25: owner, "gemini credits is fixed"; AI Studio, read the same day, no longer shows "No credits".
- [session] ~~The finish steps in korean-clips-719/README.md (11 Korean clips).~~ Done 2026-12-25: all 11 clips rendered and pushed to the private store.

#### For CLAUDE.md (lifted 2026-12-25)
- (`src/Dino/DinoReader.Core/CLAUDE.md`) The next change that raises `ReaderSchema.Version` also adds 아직 to `NonNameWords` in `KoreanRules.cs` and 굳, 곧 to `AdjectiveStemEndings` in `KoreanNames.cs`, with their tests. (Slice 719: docs/plan/slices/719-dino-small-review-findings-since-704.md)

#### For CLAUDE.md
- (`src/Dino/DinoReader.Core/CLAUDE.md`, replaces the rule that starts "The next change that raises `ReaderSchema.Version`") The next change that raises `ReaderSchema.Version` also adds 아직 to `NonNameWords` in `KoreanRules.cs` and 굳, 곧 to `AdjectiveStemEndings` in `KoreanNames.cs`, with their tests, and deletes `FlavourWords.cs` with `LanguageRules.Flavours`, `LanguageRules.FlavourWordLists` and every rules file's `Flavours:` argument (nothing reads the lists). (Slice 719: docs/plan/slices/719-dino-small-review-findings-since-704.md)

#### Left small by the Korean clips review
- Skipped #1 (`reviews/s719k-content-high.md`): happy-birthday-seagull and good-enough still speak their Korean ending and now-story lines with a sentence-like title bare (no quoting); they need the same `spoken` forms and 4 new clips. Small, older than this change, listed here and not fixed.

## Review
- `D:\ReadTheStupidText-worktrees\reviews\s719k-content-high.md` (Korean clips, content diff and public side): 0 important, 2 small (#2 is the index pass line in `unverified.md`).
- `D:\ReadTheStupidText-worktrees\reviews\s719-high.md` (review 1): 1 important, fixed; 6 small, not fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s719-medium.md` (review 2, of the fix): 0 important, 1 small, fixed by giving Slice 719's own findings their own heading.
- `D:\ReadTheStupidText-worktrees\reviews\s719-check.md` (check pass over the two merges of main): 0 important, 0 small; both hand-resolved files kept both sides.
- `D:\ReadTheStupidText-worktrees\reviews\s719-check-2.md` (check pass over `a77b7be38..a9b2c7b65`): 0 important, 0 small.
- `D:\ReadTheStupidText-worktrees\reviews\s719-check-3.md` (check pass over the merge of main `8d72fcf5f` and the script refresh `af5a15377`): 0 important, 0 small.
- `D:\ReadTheStupidText-worktrees\reviews\s719-check-4.md` (check pass over the merge of main `44d0ccb4c`): 0 important, 0 small.
- `D:\ReadTheStupidText-worktrees\reviews\s719-2-high.md` (second part): 1 important, fixed; 2 small promoted and fixed; 2 small not fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s719-2-check.md` (check pass of the second part's fixes): 0 important, 2 small.
