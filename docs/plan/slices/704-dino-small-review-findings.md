### Slice 704 — Dino: the small review findings left open since Slice 664
**Product:** Dino

*Planned (new 2026-12-21, from Slice 700 items 3 and 4; no outside waits). The lines moved here from `docs/plan/small-findings.md` and from the slice files of 651, 664e, 665 and 690.*

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/LockClock.cs`, `src/Dino/DinoReader.Core/TurkishRules.cs`, `src/Dino/DinoReader.Core/ReorderPan.cs`, `src/Dino/DinoReader.App/GrownUpMode.cs`, `src/Dino/DinoReader.App/GrownUpTouch.cs`, `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs`, `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs`, `src/Dino/DinoReader.App/OnboardingNotifyPage.cs`, `src/Dino/DinoReader.App/Reading/**`, `src/Dino/DinoReader.App/RecordPieces.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/HeadingText.cs`, `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs`, `tests/Dino/DinoReader.Tests/**`, `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs`, `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs`, `tools/dino/premade-audio/test_premade_audio.py`, `tools/dino/prepare-story-pictures.ps1`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.github/workflows/tools-selftests.yml`, `.github/workflows/dinoreader-ios-sim.yml`, `site/dino/privacy.html`, `.maestro/dino/**`, `tools/phone/checks/reorder-drag.ps1`, `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `.claude/test-map.json`

**Migrations:** none

**Why.** The feedback loop plans a slice at 10 or more open small findings (Slice 114); on 2026-12-21 there were far more. Each line is either fixed with a check, or closed with one sentence saying why it stays.

**The rule for every item.** Read the named review file before changing anything; line numbers are those of the review and may have moved. A line that no longer applies is closed with the reason.

**A. App and core code**
**Touches, part A:** `src/Dino/DinoReader.Core/LockClock.cs`, `src/Dino/DinoReader.Core/ReorderPan.cs`, `src/Dino/DinoReader.App/GrownUpMode.cs`, `src/Dino/DinoReader.App/GrownUpTouch.cs`, `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs`, `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs`, `src/Dino/DinoReader.App/OnboardingNotifyPage.cs`, `src/Dino/DinoReader.App/Reading/**`, `src/Dino/DinoReader.App/RecordPieces.cs`, `src/Dino/DinoReader.App/ShelfReorderView.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs`, `tests/Dino/DinoReader.Tests/**`, `tools/phone/checks/reorder-drag.ps1`
**Waits for:** Slice 702 part A (it edits `ReorderPan.cs` and `ShelfReorderView.cs`)

- [ ] **A1.** Grown-up lock (Slice 691):
  - `LockClock.cs:254` a second finger or button overwrites the remembered time (reviews/s691-high.md #4)
  - `GrownUpMode.cs:104` `_previewOnTop` is cleared only through `ForgetPreviewPage`; Enter, Leave and Lock do not reset it (reviews/s691-high.md #5)
  - `GrownUpTouch.cs:47` the text-change mapper counts every `Text` mapping, not only typing (reviews/s691-high.md #6)
  - `SceneDelegate.cs:92` the iOS touch watcher fails on the first finger lifted and is attached once, at WillConnect (reviews/s691-high.md #7)
  - `GrownUpTouch.cs:28` `Log` builds its string in Release before the `#if DEBUG` drops it (reviews/s691-high.md #8)
  - `GrownUpMode.cs:107` a reading page shown before the old preview leaves would keep the Store's time on a story (reviews/s691-medium-2.md #1)
  - `LockClock.cs:232` coming back to the Store from UpdatePage or CloseQuestion keeps at most 30 s until the next touch (reviews/s691-medium-2.md #2)
  - `LockClock.cs:256` a finger-up that never arrives leaves `_fingerDown` set; worst outcome an early lock (reviews/s691-medium-2.md #3)
  - `LockClock.cs:229` `SetArea` clears the remembered touch even when the area is unchanged (reviews/s691-medium-2.md #4)
  - `DinoKeyboard.cs:82` `PointerCaptureLost` in the middle of a hold counts as an Up (reviews/s691-medium-2.md #5)
- [ ] **A2.** Free preview (Slice 693 part B):
  - `ReadingPage.Preview.cs:265` leaving the page during a switch does not cancel the sound download (reviews/s693b-high.md #3; the later `Interrupt` on leaving covered the cancel)
  - `ReadingPage.Preview.cs:288` every failed switch says "no internet", also for a failed pack, a 404 or an unsupported pack (reviews/s693b-high.md #4)
  - `ReadingPage.Preview.cs:214` the preview can open in a language that is not in its own language list (reviews/s693b-high.md #5)
  - `PreviewEndSheet.cs:109` a member's "Get for free" still counts as `preview_end_choice` "buy" (reviews/s693b-high.md #6)
  - `StoryLanguageChoice.cs:127` a preview switch still leaves the `UiUsage.Tap` and wait_shown / wait_cancelled counts (reviews/s693b-high.md #7)
  - `ReadingPage.Preview.cs:258` failure reasons are free strings and `SwitchPreviewLanguageAsync` is over 30 lines (reviews/s693b-high.md #8)
  - `ReadingPage.Preview.cs:262` the failure branch resumes a paused session without `MayStartPreviewRead` (reviews/s693b-medium-2.md #1)
  - `ReadingPage.Preview.cs:285` a non-cancel exception from `preview.OpenIn` leaves the read paused (reviews/s693b-medium-2.md #2)
  - `ReadingPage.Preview.cs:272` a sheet that opens during the page rebuild leaves the page in the new language, one during the download keeps the old (reviews/s693b-medium-2.md #3)
  - `tests/Dino/DinoReader.Tests/FreePreviewTests.cs:347` the page wiring has no unit test, only the gate's state machine (reviews/s693b-medium-2.md #4)
- [ ] **A3.** Notification question and flaky test (Slices 692, 693):
  - `NewBooksPushTests.cs:65` the guard scan for the notification permission has holes (four markers, only `src/Dino`, controller file skipped whole) (reviews/dino-no-play-notification-popup-high.md #3)
  - `OnboardingNotifyPage.cs:166` no test pins one `notify_ask` per answer and none for a closed page (same file, #4)
  - `StoreClientQuickSwitchWiringTests.TheGrownUpsOwnCancel_IsNotASwitch` is a 5 ms timing test that fails under load (seen 2026-12-19 and 2026-12-20; no findings file)
- [ ] **A4.** Record intro (Slice 651):
  - `RecordPieces.cs:132` blocks the main thread with `GetAwaiter().GetResult()` (reviews/651-p3-medium-2.md #1)
  - `RecordPieces.cs:118` a redundant Windows hop (same file, #2)
- [ ] **A5.** Shelf reorder (Slice 665):
  - `ShelfReorderView.cs:381` an arrow key during a pending Space hold moves the focus, then the timer lifts the newly focused cover (reviews/665-high.md #3)
  - `ShelfReorderView.cs:395` every completed Space hold also logs "keyboard hold stopped" (same file, #4)
  - `DinoKeyboard.cs:262` the reorder hint text lacks the half-second hold (same file, #2)
  - `ReorderPan.cs:4` doc comments and the `reorder-drag.ps1` header still say "no hold"; `StartsDrag` is only used by tests (same file, #5; Slice 702 A4 deletes `StartsDrag`)
  - `tools/phone/checks/reorder-drag.ps1:117` the quick-swipe target can land off screen and the swipe always goes down (same file, #6)
- [ ] **A6.** Layout trace and the Store's settled line (Slice 690):
  - `LayoutPassTrace.cs:108` `[Layout] source` can name the wrong element: counts are never reset between bursts (reviews/690-medium.md #1)
  - `GalleryPage.xaml.cs:2738` `[Layout] tab settled` can be written twice for one tab (same file, #2)
  - `LayoutPassTrace.cs:62` `Walk` subscribes handlers at each slow report and never removes them (same file, #3; 690-medium-2.md #3)
  - `LayoutSourceTallyTests.cs:7` indents with spaces, no test for the `ThenByDescending(Size)` tie-break (reviews/690-medium.md #4)
  - `GalleryPage.xaml.cs:2221` the cover-grid comment is stranded above the Debug `MeasureOverride` block (reviews/690-medium-2.md #1)
  - `LayoutPassTrace.cs:97` `NoteWhenSettled` re-posts every 400 ms with no retry cap (same file, #2)
  - `GalleryPage.xaml.cs:2737` the settled line can be written before the post-apply layout has started (reviews/690-high.md #2)
  - `GalleryPage.xaml.cs:2731` `_settledWatch` is never cleared, so a later visit writes no second settled line (same file, #3)
  - `LayoutPassTrace.cs:91` the settled check uses one static last-event time shared by all pages (same file, #4)

**B. Book builder, publishing scripts and the site**
**Touches, part B:** `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs`, `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs`, `tools/dino/premade-audio/test_premade_audio.py`, `tools/dino/prepare-story-pictures.ps1`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `.github/workflows/tools-selftests.yml`, `site/dino/privacy.html`, `tests/Dino/DinoReader.Tests/AudioAlignmentTests.cs`
**Waits for:** none

- [x] **B1.** Spoken-line spelling (Slice 688):
  - `AudioAlignment.cs:191` the cast path is rebuilt as `<audio folder>/../../audio-cast.json` (reviews/s688-high.md #2), with magic strings where constants exist (#4)
  - `AudioAlignment.cs:206` `SpokenSaysIn` throws on a non-string `say` (#3)
  - `test_premade_audio.py:289` the variants test does not test its name (#5)
  - `docs/plan/slices/688-dino-spoken-piece-reading-spelling.md:30` the "fail on main" line was unchecked, since confirmed on `origin/main` (#6; nothing to build)
  - `AudioCoverage.cs:102` an empty-string manifest `say` is reported stale (reviews/s688-medium.md #1)
  - Built (2026-12-22): #3, #4, #5 and the empty `say` are fixed. #2 stays: `ProblemsOf` builds that folder from the same `book.Dir` as `<book>/audio/<lang>`, so no production caller can get another cast file. #6 had nothing to build.
  - Tests for #3 and the empty `say` are in `AudioAlignmentTests.cs`; both failed with the fix reverted.
- [x] **B2.** Inside pictures (Slice 693):
  - `publish-store-books.mjs:279` `putMissingInside` never replaces an existing bucket picture, so a same-version book with a redrawn page 1-3 keeps the old one (reviews/s693-medium.md #1)
  - `prepare-story-pictures.ps1:75` the `continue` branch of `Save-InsideAvailable` is dead; every normal run re-encodes pages 1-3 (same file, #5)
  - `publish-store-books.mjs:311` a persistent 401/403/429/5xx from the live check counts as "present" with a warning only (reviews/s693-medium-2.md #1)
  - `publish-store-books.mjs:311` a Worker with no `heldInside` also answers 404, so every picture would be put again each run (#2)
  - `publish-store-books.mjs:285` `putMissingInside` stops at the first failed picture and names only that one (#3)
  - `publish-store-books.mjs:273` `insideExists` defaults to `packageExists`, so a caller passing none re-puts every picture (#4)
  - `publish-store-books.test.mjs:438` no test pins main's order (a dry run sends no HEAD request or put) (#5)
  - `tools-selftests.yml:91` `inside/` is missing from the picture-only exemption (reviews/dino-content-6-high.md #1)
  - Closed, s693-medium #1 stays: a redrawn page changes the book's content hash, so the book is built as a higher version and all three inside pictures are uploaded again.
  - Closed, s693-medium #5 stays: the `continue` is reached only by a book of fewer than 3 pages, and re-encoding on every run keeps the small copies current (the script's comments now say so).
  - Closed, s693-medium-2 #2 stays: the Worker on `main` has `heldInside` (Slice 648 A3), and a repeated put of the same bytes would be harmless.
  - Fixed: a live check where no request gets 200 or 404 now fails the run, every picture is tried and each failure named, `insideExists` defaults to "there", a test pins that a dry run makes no request, and `inside/` is exempt.
- [x] **B3.** `site/dino/privacy.html:89` "counted the same whatever the answer" followed by an answer-dependent count reads as a contradiction (reviews/dino-no-play-notification-popup-medium.md #1). Fixed: reworded.

**C. Scripted device checks**
**Touches, part C:** `.maestro/dino/**`, `.github/workflows/dinoreader-ios-sim.yml`
**Waits for:** none

- [ ] **C1.** `lock-store.yaml` and `helpers/locks-by-itself.yaml` (Slice 691, reviews/s691-medium-3.md #1-#7):
  - `lock-store.yaml:176` nothing proves the Part 4 tap loop lasts longer than the 20 s short time
  - `lock-store.yaml:97` the scroll loops are sized by guess against 20 s
  - `helpers/locks-by-itself.yaml:28` the helper cannot tell an early lock from an on-time one
  - `lock-store.yaml:10` the marker `HOOK lock-seconds` also matches the `real` line
  - `lock-store.yaml:213` a retry after a failure inside the reader fails with a misleading error
  - `lock-store.yaml:270` on iOS a missing `left=120` marker only warns
  - `lock-store.yaml:222` no wait or retry is bounded against the 20 s short time on a very slow device
- [ ] **C2.** `ios-notify-ask-unlock.yaml` (Slice 692, reviews/dino-no-play-notification-popup-flows-medium.md):
  - `:107` the "no system dialog" check cannot fail on iOS; `notify-ask-onboarding.yaml` on Android is the real guard
  - `:96` nothing shows that the second unlock reached the first-unlock code
  - `:57` nothing asserts the menu tip stays away while the page is up
  - `:24` no clean-up when the flow fails
  - `:100` the 8 s wait is not tied to the page's own retry loop
- [ ] **C3.** `ios-preview-language.yaml` (Slice 693 part B, reviews/s693b-medium-3 to -8.md):
  - `:131` the first language tap still races the 7 s read (-3 #2)
  - `:159` a comment says the switch starts the read again (-3 #3)
  - `:160` "Play" after the second switch proves no read started, not "still paused" (-4 #1)
  - `:146` the "No internet" check is almost redundant (-5 #1)
  - `:8` the LIMIT comment overstates what the failed-switch check adds (-5 #2)
  - `:157` the switch back has no "No internet" check (-5 #3)
  - `:141` the comment "stays paused" is wrong: the switch stops the read (-6 #1)
  - `:141` no step checks the sentence is the same after a switch (-6 #2)
  - `:112` the Pause tap can still race the end sheet (-6 #3)
  - `:8` no iPhone step covers a switch while playing (-6 #4)
  - `:103` the direct All books tap first had no settle wait (-7 #2; 300 ms added with the fix)
  - `:98` the short-home fix sits in one flow, not in `helpers/open-store-book.yaml` (-7 #3)
  - `:98` the All books guard is checked once with no wait (-7 #4)
  - `:112` the optional wait for All books is 10 s, was 30 s (-8 #1)
  - `:95` the two comments over the All books tap contradict each other (-8 #2)
- [ ] **C4.** Store sideways checks (Slice 690):
  - `dino-redesign-store-settings.yaml:18` the count guard only trips at the chosen limit (reviews/690-medium.md #5)
  - `dino-redesign-store-settings.yaml:109` `GalleryLock` proves the control exists, not the "Unlocked" chip (reviews/690-medium-3.md #4)
  - `dinoreader-ios-sim.yml:807` the marker step reads only `# expect-log:` lines, so the `passes=1280` guard is Android-only (reviews/690-high.md #5)

**D. The test list and its tooling (Slice 699)**
**Touches, part D:** `tools/test-targets.ps1`, `tools/test-test-targets.ps1`, `tools/CLAUDE.md`, `.claude/test-map.json`
**Waits for:** Slice 699 parts E and F (they own the list)

- [ ] **D1.** Reviews `s699a-high.md` and `s699b-high.md`:
  - `.claude/test-map.json:22` `tests/Shared/Shared.Windows.Tests/**` picks `shared-windows-tests` only; CI's `sharedtests` group also runs `Shared.Tests` (s699a skipped #6)
  - `.claude/test-map.json:42-45` `worker-node` is narrower than `site-checks.yml`'s `paths-ignore`, on purpose (s699a skipped #7)
  - `test-targets.ps1:130` a file name with a comma is split by `pick`; only widens the selection (s699b skipped #2)
  - `test-test-targets.ps1:25` the self-test hard-codes the list's commands and CI does not run it when the list changes (#3)
  - `test-targets.ps1:131` the pick-failure fallback has no self-test and is narrower than its note says (#4)
  - `test-targets.ps1:134` a picked group with no `command` prints an empty line; no such group today (#5)
  - `test-targets.ps1:122` Windows PowerShell 5.1 reads the list and node's JSON without UTF-8; all ASCII today (#6)
  - `tools/CLAUDE.md:28` the `-Checks` sentence became a run-on rule (#10)
  - `test-test-targets.ps1:61` a dropped self-test case, a `content/dino` book file (#11)
- [ ] **D2.** The `content/dino` gap (s699b and part D): `content/dino/**/book.json` matches no line in `.claude/test-map.json` because the folder is git-ignored, and `check` fails a line that matches no tracked file, so an edit there picks every group.
- [ ] **D3.** `test-test-targets.ps1:33` no self-test asserts the four new add lines (part D small finding 2).
- [ ] **D4.** `DinoReader.Tests` does not reference `DinoReader.App`, so a typo in an `AddTransient` line passes the text-reading tests; confirm whether `test-targets.ps1 -Checks` covers it with the Dino builds (part D small finding 3).

**E. Turkish (Slice 664 part E)**
**Touches, part E:** `src/Dino/DinoReader.Core/TurkishRules.cs`, `src/Dino/DinoReader.App/HeadingText.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `tests/Dino/DinoReader.Tests/**`
**Waits for:** none

- [ ] **E1.** Speaker names in `TurkishRules.cs`:
  - `:60` a real speaker is rejected when a listener with an apostrophe follows, "dedi Pip Ayşe'ye" (reviews/664e-medium2.md #1)
  - `:60` the apostrophe branch blocks every apostrophe suffix, not only the dative, and the title branch rejects a name that ends in a title plus a/e (same file, #2)
  - `:50` `dedi Pip Ali'ye` (Pip said to Ali) gets no speaker (reviews/664e-check.md #2)
  - `:50` a speaker with a non-dative apostrophe ending is dropped (same file, #3)
  - the guard tests miss "Name Name'ye" and non-dative suffixes (reviews/664e-medium2.md #4; the heading half of #4 was fixed by Slice 700)
- [ ] **E2.** `HeadingText.cs:15` only `tr` gets the hand i/ı mapping; Azerbaijani and Crimean Tatar share the pairs (reviews/664e-medium2.md #3).
- [ ] **E3.** `GalleryPage.xaml.cs` formats the subscription banner date with `CultureInfo.CurrentUICulture` (the night's audit, Slice 700 item 3).
- [ ] **E4.** A Turkish tab label is cut off (the night's audit, Slice 700 item 3; no review file or screenshot was found, so reproduce it first).

**Verification**
- Each fixed line has a test or a flow step that fails without the fix; each line left is closed with its reason here.
- The Dino tests pass with `content/dino` pulled.

resume: 2026-12-22T14:31:01.750Z work saved after exit code 1: 10 uncommitted file(s) committed and pushed to feat/s704b; read the diff against origin/main and continue from the ledger stage.

resume: 2026-12-22 session slice-704b exited with code 1 after the owner parked Slice 704. Part B is built and reviewed; the last test run was red (tools-node 10-minute limit; tools/emulator/test-no-build.ps1 in Windows PowerShell). Do not start until the owner says Slice 704 goes on.
