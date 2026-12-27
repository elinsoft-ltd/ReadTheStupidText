### Slice 704 — Dino: the small review findings left open since Slice 664
**Product:** Dino

*Cleanup check 2026-12-26 (second check, origin/main 307dd3b17): keep open; only part A (A1-A6) is left, with no branch or PR claiming it and no waits line. The picker holds it only because it shares `GalleryPage.xaml.cs` with open PR #2622. Part A's lines were not re-judged one by one. Since the check below: part C merged (#2616), iPhone run 51998951048 passed `ios-notify-ask-unlock` and failed `ios-preview-language` (see "Not yet verified (part C)"), and the publish run 52000218050 ran the part B inside-picture check. The Turkish tab label (E4) is fixed on `main`.*

*Cleanup check 2026-12-25 (origin/main 0af775356): keep open; only parts A and C are left, with no open PR claiming them. B (#2375), D (#2533) and E (#2547, from `feat/s704e-2`) are merged. The `feat/s704e` and draft PR #2380 mentioned below are history: #2380 is closed. The picker could not read part A's waits line, now fixed; it holds 704c only for its place in the order (behind 733g). The code and flows named by A and C are still on `main`, but the lines were not re-judged one by one; flows changed since the reviews (`lock-store.yaml` and `ios-preview-language.yaml` by 701a, `ios-notify-ask-unlock.yaml` by 701c, the Store settings flow by 703c), so line numbers have moved and some lines may no longer apply.*

*Cleanup check 2026-12-23 (origin/main f79253957): keep open, parked (the park stands). Both saved branches exist on origin (`feat/s704b` e2268408f, PR #2375 closed unmerged; `feat/s704e` 95bc2b757, draft PR #2380 open). `feat/s704b` now conflicts with `main` in `publish-store-books.mjs` and its test, so merge `main` into it before its test rerun; its ticks for B1-B3 are only on that branch. `feat/s704e` merges cleanly and also changes `CornerTabs.cs` (not in Touches). The waits of parts A and D are met; D2 is closed. No other open line was rechecked one by one.*

*In progress: parts B (PR #2375, 494f8f38d), D (PR #2533, 0aaad530b) and E (PR #2547, 8754a1cb3) merged 2026-12-25, part C merged as PR #2616 (2bf1dd746, 2026-12-26); part A built 2026-12-27 in PR #2658, not merged, with checks still open (see "Not yet verified (part A)"). Planned 2026-12-21 from Slice 700 items 3 and 4; no outside waits. The lines moved here from `docs/plan/small-findings.md` and from the slice files of 651, 664e, 665 and 690. Those slice files still show the lines as open; they are worked on here only, so never plan them again.*

**Unparked 2026-12-25, every part.** Owner: "unpark 704". Part B resumes from `feat/s704b` (merge `main` in first), part E from `feat/s704e` (draft PR #2380). The Slice 719 lines marked "Waits for Slice 704" follow once the part that holds their files has merged.

**History: parked 2026-12-22, every part.** Owner: "park 704", then "stop the agent from building rest of 704." Unfinished work is saved on its branch and not merged: part B on `feat/s704b` (draft PR #2375, closed on the owner's "yes" on 2026-12-22 because an open draft of a parked slice blocked 703 part A; the branch stays, reopen the PR when 704 goes on: built, first review done, final test run red on 2026-12-22 in `tools-node`, the 10-minute limit, and `tools/emulator/test-no-build.ps1` in Windows PowerShell); part E on `feat/s704e` (draft PR #2380: code partly built, not reviewed).

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/LockClock.cs` (over 20 lines), `src/Dino/DinoReader.Core/TurkishRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/ReorderPan.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpMode.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpTouch.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/**`, `src/Dino/DinoReader.App/RecordPieces.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/HeadingText.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 30 lines), `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**`, `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs` (under 20 lines), `tools/dino/premade-audio/test_premade_audio.py` (under 20 lines), `tools/dino/prepare-story-pictures.ps1` (under 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `.maestro/dino/**`, `tools/phone/checks/reorder-drag.ps1` (under 20 lines), `tools/test-targets.ps1` (over 20 lines), `tools/test-test-targets.ps1` (over 20 lines), `tools/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (under 20 lines)

**Migrations:** none

**Why.** The feedback loop plans a slice at 10 or more open small findings (Slice 114); on 2026-12-21 there were far more. Each line is either fixed with a check, or closed with one sentence saying why it stays.

**The rule for every item.** Read the named review file before changing anything; line numbers are those of the review and may have moved. A line that no longer applies is closed with the reason.

**A. App and core code**
**Touches, part A:** `src/Dino/DinoReader.App/Store/PreviewStore.cs` (1 comment line, A2), `src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs` (under 20 lines, A6), `src/Dino/DinoReader.App/Testing/LayoutPassTally.cs` (over 20 lines, A6), `src/Dino/DinoReader.App/ShelfReorderTiles.cs` (1 comment line, A5), `src/Dino/DinoReader.Core/FreePreview.cs` (under 40 lines, A2), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (1 line, A2), `src/Dino/DinoReader.Core/LockClock.cs` (over 20 lines), `src/Dino/DinoReader.Core/ReorderPan.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpMode.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpTouch.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/**`, `src/Dino/DinoReader.App/RecordPieces.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**` (A5's hint text), `tests/Dino/DinoReader.Tests/**`, `tools/phone/checks/reorder-drag.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-reorder.ps1` (1 line, A5's hint text)
**Waits for:** none
*2026-12-25: nothing holds part A. Slice 702 part A, which edited `ReorderPan.cs` and `ShelfReorderView.cs`, merged as #2390 on 2026-12-22. The note was moved off the line above because the picker could not read it and left 704a out.*

- [x] **A1.** Grown-up lock (Slice 691) (built 2026-12-27, tests in `LockClockAreaTests`):
  - `LockClock.cs:254` a second finger or button overwrites the remembered time (reviews/s691-high.md #4)
  - `GrownUpMode.cs:104` `_previewOnTop` is cleared only through `ForgetPreviewPage`; Enter, Leave and Lock do not reset it (reviews/s691-high.md #5)
  - `GrownUpTouch.cs:47` the text-change mapper counts every `Text` mapping, not only typing (reviews/s691-high.md #6)
  - `SceneDelegate.cs:92` the iOS touch watcher fails on the first finger lifted and is attached once, at WillConnect (reviews/s691-high.md #7)
  - `GrownUpTouch.cs:28` `Log` builds its string in Release before the `#if DEBUG` drops it (reviews/s691-high.md #8)
  - `GrownUpMode.cs:107` a reading page shown before the old preview leaves would keep the Store's time on a story (reviews/s691-medium-2.md #1)
    - *Closed, not fixed (2026-12-27):* `GrownUpMode.cs:106` cannot tell the preview's own reading page from a story page, and the one place that can (the page itself) is `Store/StorePage.Preview.cs:115`, outside part A's Touches. The order the finding fears cannot happen: a story opens only from the shelf, which is under the preview page, and the preview raises `PreviewLeft` when it leaves (`ReadingPage.xaml.cs:749`). Dropping the skip would send every preview exit through None and lose the Store's time (`LockClock.cs:239`).
  - `LockClock.cs:232` coming back to the Store from UpdatePage or CloseQuestion keeps at most 30 s until the next touch (reviews/s691-medium-2.md #2)
    - *Closed, not fixed (2026-12-27):* `LockClock.SetArea` only gets a `LockArea`, and a story, the update page and the close question all map to None (`LockTapRules.AreaOf`), so the clock cannot tell a story from a modal screen. Telling them apart needs a new area value in `UiScreen.ForLock` and the gate's rules. The cost is at most 30 s until the next touch, which gives the Store's full time again (`LockClock.Touch`).
  - `LockClock.cs:256` a finger-up that never arrives leaves `_fingerDown` set; worst outcome an early lock (reviews/s691-medium-2.md #3)
  - `LockClock.cs:229` `SetArea` clears the remembered touch even when the area is unchanged (reviews/s691-medium-2.md #4)
  - `DinoKeyboard.cs:82` `PointerCaptureLost` in the middle of a hold counts as an Up (reviews/s691-medium-2.md #5)
- [x] **A2.** Free preview (Slice 693 part B) (built 2026-12-27; `FreePreview.cs` in Core and `Store/StorePage.Preview.cs` were added to the part A Touches line for the opening language; tests in `FreePreviewTests`):
  - `ReadingPage.Preview.cs:265` leaving the page during a switch does not cancel the sound download (reviews/s693b-high.md #3; the later `Interrupt` on leaving covered the cancel)
    - *Closed, already covered (2026-12-27):* `RaisePreviewLeft` (`ReadingPage.Preview.cs:56`) calls `_previewSwitch.Interrupt()`, which cancels the linked token the download runs on; `The_switch…`/`Leaving_the_page_interrupts_a_running_switch…` in `FreePreviewTests` now pin it.
  - `ReadingPage.Preview.cs:288` every failed switch says "no internet", also for a failed pack, a 404 or an unsupported pack (reviews/s693b-high.md #4)
  - `ReadingPage.Preview.cs:214` the preview can open in a language that is not in its own language list (reviews/s693b-high.md #5)
  - `PreviewEndSheet.cs:109` a member's "Get for free" still counts as `preview_end_choice` "buy" (reviews/s693b-high.md #6)
    - *Closed, not fixed (2026-12-27):* a new choice value needs the app (`UsageDetail`/`StoreUsage`, Core) and the worker's accepted list (`worker/events/lists.ts:284` `PREVIEW_END_CHOICES = ["buy", "dino_plus", "back"]`) to change together, and the worker is not in this slice's Touches; changing only the app would make the worker drop the event. Owner can plan it as its own slice.
  - `StoryLanguageChoice.cs:127` a preview switch still leaves the `UiUsage.Tap` and wait_shown / wait_cancelled counts (reviews/s693b-high.md #7)
    - *Closed, on purpose (2026-12-27):* the tap is counted by the Slice 352 rule that every press goes through `UiUsage.Tap` (`ReadingPage.Preview.cs:227` says "counted as a press"; `SilentButtonGuardTests` fails an uncounted one), and the wait counts are the same ones the Store's own preview wait makes (`StorePage.Preview.cs:46`). Neither carries a book id.
  - `ReadingPage.Preview.cs:258` failure reasons are free strings and `SwitchPreviewLanguageAsync` is over 30 lines (reviews/s693b-high.md #8)
  - `ReadingPage.Preview.cs:262` the failure branch resumes a paused session without `MayStartPreviewRead` (reviews/s693b-medium-2.md #1)
  - `ReadingPage.Preview.cs:285` a non-cancel exception from `preview.OpenIn` leaves the read paused (reviews/s693b-medium-2.md #2)
  - `ReadingPage.Preview.cs:272` a sheet that opens during the page rebuild leaves the page in the new language, one during the download keeps the old (reviews/s693b-medium-2.md #3)
    - *Closed, accepted (2026-12-27):* a sheet that opens after the download already keeps the old language (`FetchPreviewSoundAsync` returns `EndSheetOpened` when `Interrupted`); one that opens during the rebuild (`SwitchLanguageAsync`, no network wait, well under a second) cannot be undone without a second rebuild, nothing is read behind the sheet either way, and the page is whole in the new language. Only the language after the sheet closes depends on the timing.
  - `tests/Dino/DinoReader.Tests/FreePreviewTests.cs:347` the page wiring has no unit test, only the gate's state machine (reviews/s693b-medium-2.md #4)
- [x] **A3.** Notification question and flaky test (Slices 692, 693) (built 2026-12-27, tests in `NewBooksPushTests` and `StoreClientQuickSwitchWiringTests`; the cancel test now waits on a signal and the check is five minutes away, so no timing is left):
  - `NewBooksPushTests.cs:65` the guard scan for the notification permission has holes (four markers, only `src/Dino`, controller file skipped whole) (reviews/dino-no-play-notification-popup-high.md #3)
  - `OnboardingNotifyPage.cs:166` no test pins one `notify_ask` per answer and none for a closed page (same file, #4)
  - `StoreClientQuickSwitchWiringTests.TheGrownUpsOwnCancel_IsNotASwitch` is a 5 ms timing test that fails under load (seen 2026-12-19 and 2026-12-20; no findings file)
- [x] **A4.** Record intro (Slice 651) (2026-12-27: the awaited call is not worth it, the Windows hop is gone; test in `RecordSplitTests`; no Windows build in the cloud session, built and run on the Windows VM later, see Not yet verified (part A)). *Decision on the awaited call:* the blocking call waits only on a worker: a caller already on the UI thread takes the `MainThread.IsMainThread` branch and builds in place (`RecordPieces.cs`, `MeasurerOnMainThread`), so nothing waits on itself; an awaited cut would change `Pieces` for every caller (`RecordIntroPage.cs:882`, `RecordBooks.cs:26`) with no change in behaviour:
  - `RecordPieces.cs:132` blocks the worker thread, not the main thread, with `GetAwaiter().GetResult()` while the font is built on the main thread: decide whether an awaited call is worth it (reviews/651-p3-medium-2.md #1)
  - `RecordPieces.cs:118` a redundant Windows hop (same file, #2)
- [x] **A5.** Shelf reorder (Slice 665) (built 2026-12-27, tests in `ReorderUsageHoldWiringTests`; `ShelfReorderTiles.cs` was added to the part A Touches line for one stale comment; the new hint text's device check is under Not yet verified (part A)):
  - `ShelfReorderView.cs:381` an arrow key during a pending Space hold moves the focus, then the timer lifts the newly focused cover (reviews/665-high.md #3)
  - `ShelfReorderView.cs:395` every completed Space hold also logs "keyboard hold stopped" (same file, #4)
  - `DinoKeyboard.cs:262` the reorder hint text (`Gallery_ReorderHint` in `src/Dino/DinoReader.App/Resources/Strings/`, every language) lacks the half-second hold (same file, #2)
  - `ReorderPan.cs:4` doc comments and the `reorder-drag.ps1` header still say "no hold"; `StartsDrag` is only used by tests (same file, #5; the `StartsDrag` half is done: Slice 702 deleted it, no match on `origin/main` 2026-12-23)
  - `tools/phone/checks/reorder-drag.ps1:117` the quick-swipe target can land off screen and the swipe always goes down (same file, #6)
- [x] **A6.** Layout trace and the Store's settled line (Slice 690) (built 2026-12-27: pure `SettledCheck` and `LayoutPassTally.Burst` in `LayoutPassTally.cs`, tests in `LayoutPassTallyTests`, `LayoutSourceTallyTests` (tabs now) and `UiUsageLayoutTraceWiringTests`; the handlers stay on the elements, but the tree is walked once per burst; the 400 ms re-posts stop after 50 checks with `[Layout] settled gave up`):
  - `LayoutPassTrace.cs:108` `[Layout] source` can name the wrong element: counts are never reset between bursts (reviews/690-medium.md #1)
  - `GalleryPage.xaml.cs:2738` `[Layout] tab settled` can be written twice for one tab (same file, #2)
  - `LayoutPassTrace.cs:62` `Walk` subscribes handlers at each slow report and never removes them (same file, #3; 690-medium-2.md #3)
  - `LayoutSourceTallyTests.cs:7` indents with spaces, no test for the `ThenByDescending(Size)` tie-break (reviews/690-medium.md #4)
  - `GalleryPage.xaml.cs:2221` the cover-grid comment is stranded above the Debug `MeasureOverride` block (reviews/690-medium-2.md #1)
  - `LayoutPassTrace.cs:97` `NoteWhenSettled` re-posts every 400 ms with no retry cap (same file, #2)
  - `GalleryPage.xaml.cs:2737` the settled line can be written before the post-apply layout has started (reviews/690-high.md #2)
  - `GalleryPage.xaml.cs:2731` `_settledWatch` is never cleared, so a later visit writes no second settled line (same file, #3)
  - `LayoutPassTrace.cs:91` the settled check uses one static last-event time shared by all pages (same file, #4)

#### Small review findings (part A, not fixed; reviews of 2026-12-27)

- `src/Dino/DinoReader.Core/LockClock.cs:380` `LockClock.FingerIsDown` drops a finger after 10 s without a touch event, so a still hold over 10 s counts as lifted (the doc comment of `UndoTouch` still says a long still hold is never aged). (reviews/s704a-high.md #2)
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:336` `PreviewPhoneOffline` reads `Connectivity` directly, not `NetworkProbe.IsOffline()` and the Debug fake-offline hook. (reviews/s704a-high.md #3)
- `src/Dino/DinoReader.App/GrownUpMode.cs:43` `GrownUpMode.Leave()` clears `_previewOnTop` although a preview page may still be up (the area then reads the story's None until the preview leaves). (reviews/s704a-high.md #4)
- `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:178` `LayoutPassTrace` walks the tree once per burst but never detaches its handlers (Debug trace only). (reviews/s704a-high.md #5)
- `tests/Dino/DinoReader.Tests/LockClockAreaTests.cs:535` `LockClockAreaTests` has no test for an Up then a Down within the grace window beyond the flick test added after the review; the iOS, Windows and Gallery fixes are pinned only by source-text tests. (reviews/s704a-high.md #6, #7)
- `src/Dino/DinoReader.Core/LockClock.cs:263` a Move with no finger down restarts the time but leaves an older remembered time (reviews/s704a-medium.md #1)
- `src/Dino/DinoReader.Core/LockClock.cs:271` a Down that comes before the last tap's press has run `UndoTouch` remembers the already-full time (reviews/s704a-medium.md #2)
- `src/Dino/DinoReader.Core/LockClock.cs:263` the inline comment is over 150 characters and the `Touch` doc comment does not say that a Down after an Up remembers anew (reviews/s704a-medium.md #3)
- `tests/Dino/DinoReader.Tests/LockClockAreaTests.cs:553` the flick test asserts `>= 20`, not an exact figure, and no test covers Down, Up, a quick second Down, then `UndoTouch` (reviews/s704a-medium.md #4)
- `tools/desktop-vm/checks/dino-reorder.ps1:137` the check still finds the reorder hint by its English wording (reviews/s704a-check2.md #1)
- `tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs:14` the guard now skips the whole lock wiring test file (reviews/s704a-check2.md #2)

## Review

`D:/ReadTheStupidText-worktrees/reviews/s704a-high.md` (level high): 1 important, fixed in 59b69bf00; 6 small, not fixed.

`D:/ReadTheStupidText-worktrees/reviews/s704a-medium.md` (level medium, on that fix): 0 important, 4 small, not fixed.

`D:/ReadTheStupidText-worktrees/reviews/s704a-check2.md` (level medium, on the commits after that): 0 important, 2 small, not fixed.

*From review (part A):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704a-high.md` findings 7/7 "flicks the shelf repeatedly"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704a-medium.md` findings 4/4 "A Move with no finger down restarts the time"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704a-check2.md` findings 2/2 "the check still finds the hint by its English wording"
- The important finding (high #1: a remembered time could run out under a grown-up who keeps flicking) is fixed. The small findings are listed above under *Small review findings (part A, not fixed; reviews of 2026-12-27)*.

#### Not yet verified (part A)

Cloud session 2026-12-27: the pure rules and the source-reading tests ran on Linux (see the PR's CLOUD CHECKS comment); no Android, iOS, Windows or PowerShell build was possible, so each line below was left for a device or the PC.

Checks of 2026-12-27 on the reviewed code are noted under their lines. Unit tests: GitHub run 52080753364 on 211e36e64 had 8621 passed, 1 failed (`WindowsOnlyTestsGuardTests`, fixed in faa67cc5b) and 8 skipped; test-windows 189 of 189. On faa67cc5b `test-map.mjs run` read every picked group as passed on GitHub, none failed.

- [ ] A1 iPhone: scroll with two fingers in Settings, lift one, keep the other moving: the lock chip stays at its full time and `[Lock] touch` lines go on until the last finger lifts; after the app is sent to the background and back, `[Lock] touch watcher: no window yet` is not logged.
  - No real iPhone was reachable (2026-12-27).
- [x] A1 Windows VM: in the Store drag the page with the mouse pressed and a ScrollViewer taking the pointer: the time keeps restarting until the button is released.
  - Windows VM: the Store page drag passed. No scrollbar thumb was tried; the `[Lock]` log lines are Debug only.
- [ ] A1 phone: press a cover with a second finger on an empty spot at the same moment, release, then the cover opens: the time is what it was before the first finger (`[Lock] touch area=GrownUp left=...`).
  - Android emulator: the check's premise does not occur (the cover does not open with two fingers down, so there is nothing to undo; the time stays reset). The one-finger control passes, and the rule is unit-tested in `LockClockAreaTests`. Not tried with real fingers.
- [x] A2 phone: in a free preview switch language offline (pill says no internet) and online with `force-pack-failure mode=missing` (pill says the sound failed, not no internet); open the end sheet during the switch: nothing reads behind it.
  - Android emulator: the switch pills and the end sheet during a switch passed.
- [x] A2 phone: with an app language that has no preview sound and two languages that do, the preview opens in the first of those and its language button lists it.
  - Android emulator: the opening language passed.
- [x] A5 Windows VM: hold Space 0.5 s on a cover (it lifts, the log has no `keyboard hold stopped`); hold Space and press an arrow within 0.5 s (nothing lifts, the log has `keyboard hold stopped`).
  - Windows VM: the Space hold passed, and an arrow key stops it (judged by the shelf order).
- [x] A5 phone and Windows: the reorder hint reads the half-second hold and fits its place in English, Farsi and Japanese at the largest text size.
  - Android emulator at font scale 2.0 and Windows VM at 225% text: passed in en, fa and ja. The `dino-reorder` check also passed all 8 stages after its hint text was updated.
- [ ] A5 phone: `run-checks.ps1 -App dino -Checks reorder-drag` (PowerShell was not available here to parse `reorder-drag.ps1`): the quick sideways swipe on a right-column book stays inside the view (it goes left) and the vertical one goes the way there is room.
  - Android emulator: 4 of 4 reorder drags passed (500 ms hold, target, drop; order read by the test hook, not across a restart), a sideways swipe does not lift a book, 0 FATAL lines. `reorder-drag.ps1` fails its vertical quick swipe (finding d below).
- [x] A4 and A1 PC: `Build-TestPackage.ps1 -App dino` (Windows Release build of `RecordPieces.cs` and `DinoKeyboard.cs`), and the Android and iOS builds of `SceneDelegate.cs`, `GrownUpTouch.cs` and `ReadingPage.Preview.cs`.
  - The app was built and run on all three: the Windows VM (test package built from this worktree; `dino-record` passed: intro, record page, S, R, Esc), the Android emulator, and iOS simulator run 52084505847 on 211e36e64.
- [ ] A6 emulator and iOS simulator: the flows that wait for `[Layout] tab settled tab=<tab> chrome=<bar|rail>` still pass; leave the shelf (open a book) and come back to the same tab: the line is written again; `[Layout] settled gave up` is not seen on a normal run.
  - Android emulator: A6 passed. iOS simulator run 52084505847 on 211e36e64: `ios-layout-walk` passed (tab settled written again on each tab change, 0 gave up).
- [x] A1 iOS simulator: `ios-corner-tabs` (the corner opens and its tabs show in English, Arabic and Farsi).
  - Failed once on 211e36e64 (run 52084505847: `LockChip` not visible within 30 s, though the screen dump printed later in that run shows it), then passed on faa67cc5b merged with `main` (run 52098073835, 2073 s). Between the two commits no app code changed, so the first failure was most likely a slow simulator; its cause was not proven.

#### Found during the checks (part A), not caused by it (it changes no layout); each needs a planned slice, none planned yet

- a) Windows at 225% text: two-line titles under the covers in reorder overlap, their tops hidden under covers (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-hint-en.png`, `run1/s704a-hint-fa.png`, `run3/ja/s704a-hint-ja.png`).
- b) Windows at 100% text: a cover lifted by keyboard is clipped at the top of the grid and its title is hidden (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-space-held-lifted.png`).
- c) Windows at 225% text: the story languages page's two explanation lines overlap and the first is clipped; likely the `LineHeight` at `StoryLanguagesPage.cs:253` (not proven).
- d) `tools/phone/checks/reorder-drag.ps1` fails its vertical quick swipe on the emulator: the shelf moved 487 px, the check wants one tile (547 px) from a 566 px swipe; likely the script's limit, not the app's.

**B. Book builder, publishing scripts and the site**
**Touches, part B:** `tests/Dino/DinoReader.Tests/**` (the tests of its C# fixes), `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs` (under 20 lines), `tools/dino/premade-audio/test_premade_audio.py` (under 20 lines), `tools/dino/prepare-story-pictures.ps1` (under 20 lines), `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `site/dino/privacy.html` (under 20 lines)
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
  - Rechecked 2026-12-25 after merging `main`: every line above still applies as written. The refused live check now sits in `uploadGated` (Slice 711 part B), so in a `--by-book` run it is reported per book: that book is named as failed and still goes up. The `inside/` exemption moved to the `moved.txt` line of Slice 734 part C.
- [x] **B3.** `site/dino/privacy.html:89` "counted the same whatever the answer" followed by an answer-dependent count reads as a contradiction (reviews/dino-no-play-notification-popup-medium.md #1). Fixed: reworded. Rechecked 2026-12-25 against the page of PR #2521 (Slice 737 item 6): that text and its date, 25 December 2026, are kept, and only this clause differs from it.

*Built (part B):* in PR #2375 (part B of 704), on `feat/s704b` with `main` merged in (c086061b7).

**Analytics:** none: no user-visible behaviour changes (a privacy-page sentence reworded).

## Review

`D:/ReadTheStupidText-worktrees/reviews/704b-high.md` (level high): 0 important, 5 small, none fixed.

`D:/ReadTheStupidText-worktrees/reviews/704b-check.md` (level medium, after the merge of `main`): 0 important, 1 small, not fixed.

*From review (part B):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/704b-high.md` findings 5/5 "A publish run still passes green when only some inside-picture requests are refused"
- review read: `D:/ReadTheStupidText-worktrees/reviews/704b-check.md` findings 1/1 "The new B3 test reads site/dino/privacy.html"

#### Small review findings (not fixed)
- `.github/scripts/publish-store-books.mjs:346` a publish run still passes when only some inside-picture requests are refused; the fix covers the all-refused case only (reviews/704b-high.md #1)
- `tools/dino/DinoReader.BookBuilder/BookHash.cs:34` `inside/` is not part of the content hash, so the reason given above for closing s693-medium #1 has a gap: a change to only `inside/` gets no new version (reviews/704b-high.md #2)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:217` `check-audio` now passes a cast whose `spoken` entry has a non-string `say`, `kind` or `lang` (reviews/704b-high.md #3)
- `.github/scripts/publish-store-books.test.mjs:567` the B3 test pins the privacy page wording, but a change under `site/` does not run it (reviews/704b-high.md #4)
- `site/dino/privacy.html:89` the reworded sentence says the answer count is "described next", but another item comes first (reviews/704b-high.md #5)
- `.github/scripts/publish-store-books.test.mjs:563` neither `test-map.json` nor `release-scripts.yml` runs the B3 test when `privacy.html` changes; the same gap as 704b-high.md #4 (reviews/704b-check.md #1)

#### Not yet verified
- [cloud] The publish script's inside-picture check has not run against the live store; it runs in the next store publishing run. Settled 2026-12-26: store publish run 52000218050 (`dino-store.yml`, main 4db4d79f0, which holds #2375) succeeded, with no inside-picture warning found in its log.
- [chrome] The privacy page wording is live only after the next site deploy. Settled 2026-12-25: `curl -sL https://elinsoft.co.uk/dino/privacy` shows the reworded sentence.

**C. Scripted device checks**
**Touches, part C:** `.maestro/dino/**`, `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines)
**Waits for:** none

- [x] **C1.** `lock-store.yaml` and `helpers/locks-by-itself.yaml` (Slice 691, reviews/s691-medium-3.md #1-#7):
  - `lock-store.yaml:176` nothing proves the Part 4 tap loop lasts longer than the 20 s short time. Fixed: each tap is followed by a 2 s wait for an id that never shows (12 rounds, at least 24 s by construction); the flow fails if free-preview taps stop restarting the time.
  - `lock-store.yaml:97` the scroll loops are sized by guess against 20 s. Fixed (Parts 1 and 3): 9 rounds of swipe up, swipe down and a 3 s never-shown wait, at least 27 s by construction, each gap between touches about 3 s plus a swipe. The first PC run failed in Part 1 (two swipes took 13.0 s and 18.8 s on a busy PC, so the app locked, as it should at 20 s); every loop swipe now has `waitToSettleTimeoutMs: 300`; the rerun's longest swipe was 2.6 s and its longest gap between touches 8.9 s.
  - `helpers/locks-by-itself.yaml:28` the helper cannot tell an early lock from an on-time one. Fixed: after the chip shows it waits 8 s (never-shown id) and asserts `LockChip` again before waiting for the toast, so a lock after 3 s fails every try.
  - `lock-store.yaml:10` the marker `HOOK lock-seconds` also matches the `real` line. Fixed: `# expect-log: HOOK lock-seconds 20` (the app logs `lock-seconds <n>`, `DinoTestCommands.LockSeconds`; the matcher ends the text at a word boundary).
  - `lock-store.yaml:213` a retry after a failure inside the reader fails with a misleading error. Fixed: every Part 5 attempt first taps `ReadingBack` when it is visible. The second half (an intermittent fault passing on one of three tries) is closed: the retry exists because the toast shows 3 s only, a steady fault fails all three tries, and removing it would make the flow flaky.
  - `lock-store.yaml:270` on iOS a missing `left=120` marker only warns. Fixed: the comment now says so, and `# expect-no-log: [Lock] touch area=Store left=30` fails on iOS too, because C4 makes the iOS marker step fail on a forbidden line.
  - `lock-store.yaml:222` no wait or retry is bounded against the 20 s short time on a very slow device. Closed: the review itself says no fix is needed (worst case a slow run or false red, no hidden defect; 20 s stays above the slowest gap of about 8 s and below the 26 s sleep).
- [x] **C2.** `ios-notify-ask-unlock.yaml` (Slice 692, reviews/dino-no-play-notification-popup-flows-medium.md):
  - `:107` the "no system dialog" check cannot fail on iOS; `notify-ask-onboarding.yaml` on Android is the real guard. Fixed: header and step comment say it is a smoke check and name the Android guard.
  - `:96` nothing shows that the second unlock reached the first-unlock code. Fixed differently from the review (the menu tip it used is gone from the app): after the hold the flow locks, forgets the saved answer (`new-books mode=push-allow`), unlocks a third time and requires the page, so a lock cycle that no longer reaches the ask code fails.
  - `:57` nothing asserts the menu tip stays away while the page is up. Closed: there is no menu tip in the app any more (no `ShelfMenuTipGotIt` in `src` or `.maestro`), and the flow has no tip step.
  - `:24` no clean-up when the flow fails. Fixed: `onFlowComplete` (like `ios-lock-gate-card.yaml`) taps Not now when the page is up, `ReadingBack` in the reader, and the lock when the chip shows.
  - `:100` the 8 s wait is not tied to the page's own retry loop. Fixed: the comment names `NotifyAskMaxTries` (12) x `NotifyAskRetryMilliseconds` (400 ms) = 4.8 s; the hold starts after the chip showed, so it ends past that.
- [x] **C3.** `ios-preview-language.yaml` (Slice 693 part B, reviews/s693b-medium-3 to -8.md). What the code does (`ReadingPage.Preview.cs` `OnPreviewSwitchPickedAsync` / `ApplyPreviewSwitchAsync`, `StoryLanguageChoice.cs` `PauseForLanguageSwitch` / `SwitchLanguageAsync`): a switch pauses a running read, fetches the sound, then on success stops the read (`Stop(LanguageChanged)`), shows the page in the new language and starts the read again only if it was playing before; a read paused before the switch is therefore stopped, not paused, after it. On a failed or cancelled switch a paused read stays as it was:
  - `:131` the first language tap still races the 7 s read (-3 #2). Closed: the flow now pauses the read before the first switch (the Pause wait and tap above it), so the tap no longer races the read.
  - `:159` a comment says the switch starts the read again (-3 #3). Fixed: the comment now says the read is not started again after a switch from pause, and `assertNotVisible: Pause` fails if it were.
  - `:160` "Play" after the second switch proves no read started, not "still paused" (-4 #1). Fixed: the comments say "no read started" and the code's real behaviour; both switches also assert `Pause` is not shown.
  - `:146` the "No internet" check is almost redundant (-5 #1). Closed: kept as a second guard and the comment says so; the changed page text is the real proof (the page changes only after the sound is on the phone).
  - `:8` the LIMIT comment overstates what the failed-switch check adds (-5 #2). Fixed: the LIMIT line names the page text change and "no read started" as the proof, the message check as a second guard.
  - `:157` the switch back has no "No internet" check (-5 #3). Fixed: the same `assertNotVisible` after the switch back.
  - `:141` the comment "stays paused" is wrong: the switch stops the read (-6 #1). Fixed: both comments rewritten from the code (see above).
  - `:141` no step checks the sentence is the same after a switch (-6 #2). Closed: Maestro cannot see the sentence number; page 1's opening text is asserted in each language, and a Play after the switch would start the 7 s read and race the end sheet.
  - `:112` the Pause tap can still race the end sheet (-6 #3). Closed: the flow taps Pause as soon as it shows; if the end sheet wins, the next steps (`Play`, the language button) fail, so the race can only make a false red, never a false pass.
  - `:8` no iPhone step covers a switch while playing (-6 #4). Closed: the LIMIT line states it (the S21 run covers it); a playing switch on the simulator would race the 7 s read.
  - `:103` the direct All books tap first had no settle wait (-7 #2; 300 ms added with the fix). Closed: `waitToSettleTimeoutMs: 300` is there (now in the helper).
  - `:98` the short-home fix sits in one flow, not in `helpers/open-store-book.yaml` (-7 #3). Fixed: moved into the helper (tap All books at once when it is on screen and the page is not open), removed from this flow.
  - `:98` the All books guard is checked once with no wait (-7 #4). Closed: a button that shows later falls to the helper's own scroll, the old behaviour; comment in the helper says so.
  - `:112` the optional wait for All books is 10 s, was 30 s (-8 #1). Fixed: 30 s in the helper (optional).
  - `:95` the two comments over the All books tap contradict each other (-8 #2). Fixed: the flow's one comment points at the helper, whose comment states the behaviour without a review id.
- [x] **C4.** Store sideways checks (Slice 690):
  - `dino-redesign-store-settings.yaml:18` the count guard only trips at the chosen limit (reviews/690-medium.md #5). Closed: the flow's comment now states the limit (`passes=1280`, the lowest report above the finite bursts of at most 640) and why.
  - `dino-redesign-store-settings.yaml:109` `GalleryLock` proves the control exists, not the "Unlocked" chip (reviews/690-medium-3.md #4). Closed: the flow no longer asserts `GalleryLock`; it asserts `LockChip` where the title row is shown, and the comment says a sub page beside a rail has none by design.
  - `dinoreader-ios-sim.yml:807` the marker step reads only `# expect-log:` lines, so the `passes=1280` guard is Android-only (reviews/690-high.md #5). Fixed: the step "Check the expect-log markers" also reads `# expect-no-log:` lines (same word-boundary rule) and fails when one is in the app log (15 changed workflow lines). It reads the whole run's log, so a forbidden line that another flow of the same list expects is not judged (printed instead).

*Built (part C):* merged as PR #2616 (2bf1dd746, 2026-12-26), part C of 704, branch `feat/s704c`, head 59e3087a0 with `main` merged in.

**Analytics:** none: only scripted device checks and a workflow step change, nothing a user sees.

## Review

`D:/ReadTheStupidText-worktrees/reviews/s704c-high.md` (level high): 1 important, fixed; 8 small, not fixed.

`D:/ReadTheStupidText-worktrees/reviews/s704c-medium.md` (level medium, on that fix): 0 important, 4 small, not fixed.

`D:/ReadTheStupidText-worktrees/reviews/s704c-medium-2.md` (level medium, on the lock-store timing fix): 0 important, 3 small, not fixed.

`D:/ReadTheStupidText-worktrees/reviews/s704c-medium-3.md` (level medium, on the merge of `main` into the branch): 0 important, 0 small.

*From review (part C):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704c-high.md` findings 9/9 "judged against one log for the whole run"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704c-medium.md` findings 4/4 "The skip compares whole lines"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704c-medium-2.md` findings 3/3 "the cap only limits the settle wait"
- The important finding (high #1) is fixed: a forbidden line that another flow of the list expects is not judged. Its second case is still open as a small finding (medium #1).

#### Small review findings (not fixed)
- 15 lines, moved to docs/plan/small-findings.md

Device results (2026-12-26, Android emulator): `lock-store` PASS (477 s, at bf27cf2e9), `dino-redesign-store-settings` PASS (305 s), `store-preview` PASS (239 s; the helper's new tap-at-once path on All books was skipped both times, so it was not exercised). `lint-flows`: 303 flows, 0 findings, 1 warning. The last two runs (`dino-redesign-store-settings`, `store-preview`) were at an earlier head of the branch, before `main` was merged in.

Device result, iPhone simulator (2026-12-26, run 51968354618, 59e3087a0): `lock-store` PASS (1078 s). In Part 3 the helper's early-lock check failed once and its retry passed: the unlock link took about 12 s there, the slow-simulator case of s704c-high #5. The marker step passed with 0 forbidden lines.

#### Not yet verified (part C)
- [cloud] iPhone simulator: the third unlock in `ios-notify-ask-unlock.yaml` and the `Pause` asserts in `ios-preview-language.yaml`. Two runs never reached these steps: 51954399819 (d81543a41) failed earlier in both flows, cause not proven; in 51968354618 (59e3087a0) the simulator's iOS runtime was gone before either flow ran a step. No app crash report in either run. Queued again as #60 and #61 (`node tools/dino/ios-queue/queue.mjs status` shows the answer; after the merge they run on `main`).
  - Checked 2026-12-26, run 51998951048 (main 4f015fd8d): #60 `ios-notify-ask-unlock` PASS (334 s), so the third unlock is verified. #61 `ios-preview-language` FAIL (334 s) in `helpers/open-store-book.yaml`: "Three Little Pigs" was not found in All books scrolling down or back up, so the `Pause` asserts have still not run. Cause not proven; no crash report. The flow fault is not part C's own work and moved to *Outstanding work*.
- [cloud] The iOS marker step failing on a forbidden line: the matcher was tried on made-up logs only (it finds `left=30`, not `left=300`); a red run on a real forbidden line has not been seen.
- [cloud] The helper's tap-at-once path on All books (`helpers/open-store-book.yaml`).

**D. The test list and its tooling (Slice 699)**
**Touches, part D:** `tools/test-targets.ps1` (over 20 lines), `tools/test-test-targets.ps1` (over 20 lines), `tools/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines, to run the self-test when the list changes), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines)
**Waits for:** none (Slice 699 parts A-F merged 2026-12-22; line numbers below predate the later test-list changes)

- [x] **D1.** Reviews `D:\ClaudeSkills-worktrees\reviews\s699a-high.md` and `D:\ClaudeSkills-worktrees\reviews\s699b-high.md`:
  - `.claude/test-map.json:22` `tests/Shared/Shared.Windows.Tests/**` picks `shared-windows-tests` only; CI's `sharedtests` group also runs `Shared.Tests` (s699a skipped #6)
    - Closed: Slice 615 decided it, its self-test case pins it, and no `Shared.Tests` class reads those files.
  - `.claude/test-map.json:42-45` `worker-node` is narrower than `site-checks.yml`'s `paths-ignore`, on purpose (s699a skipped #7)
    - Closed, no longer applies: Slice 734 part C gave `site-checks.yml` a paths list of what the Worker tests read.
  - `test-targets.ps1:130` a file name with a comma is split by `pick`; only widens the selection (s699b skipped #2)
    - Fixed: `pick` reads a UTF-8 file list (`--files-from`), with a self-test case. Not a pipe: PowerShell 5.1 ignores a function's `$OutputEncoding`.
  - `test-test-targets.ps1:25` the self-test hard-codes the list's commands and CI does not run it when the list changes (#3)
    - Fixed: a change to only `test-map.json` or `test-map.mjs` picks `tools-selftests-root-pwsh` and starts `tools-selftests.yml` (also the gap Slice 734 part C left); two node tests.
  - `test-targets.ps1:131` the pick-failure fallback has no self-test and is narrower than its note says (#4)
    - Closed: it has a self-test; a list that is not JSON stops the script with the parse error, which is visible.
  - `test-targets.ps1:134` a picked group with no `command` prints an empty line; no such group today (#5)
    - Closed, no longer applies: empty commands are filtered and no group has a picker.
  - `test-targets.ps1:122` Windows PowerShell 5.1 reads the list and node's JSON without UTF-8; all ASCII today (#6)
    - Fixed for the list: it is read as UTF-8, with a self-test case. That case was not shown failing on the old code on this PC (ANSI code page 65001); it fails when the read is forced to code page 1252. Left: 5.1's decoding of node's output, which only changes how a name is spelled in a note.
  - `tools/CLAUDE.md:28` the `-Checks` sentence became a run-on rule (#10)
    - Fixed: the sentence is split.
  - `test-test-targets.ps1:61` a dropped self-test case, a `content/dino` book file (#11)
    - Fixed: the `content/dino` self-test case is added.
- [x] **D2.** The `content/dino` gap (s699b and part D): `content/dino/**/book.json` matches no line in `.claude/test-map.json` because the folder is git-ignored, and `check` fails a line that matches no tracked file, so an edit there picks every group. Closed 2026-12-23: `.claude/test-map.json:165` on `origin/main` has `content/dino/**` with `none` and `optional`, so it no longer picks every group.
- [x] **D3.** `test-test-targets.ps1:33` no self-test asserts the four new add lines (part D small finding 2).
  - Done: four self-test cases; they fail with the list lines disabled.
- [x] **D4.** `DinoReader.Tests` does not reference `DinoReader.App`, so a typo in an `AddTransient` line passes the text-reading tests; confirm whether `test-targets.ps1 -Checks` covers it with the Dino builds (part D small finding 3).
  - Closed: `-Checks` prints both Dino builds for a Registration file (the Slice 699 E4 case asserts it), and a mistyped `AddTransient<>` type is a compile error in those builds.

context7 was not queried for part D (quota used up); `library-docs` read learn.microsoft.com `about_Preference_Variables`, `about_Character_Encoding` and `Get-Content`, and the docs.github.com workflow syntax page.

**E. Turkish (Slice 664 part E)**
**Touches, part E:** `.claude/test-map.json` (the two source-reading test classes, under 5 lines), `src/Dino/DinoReader.Core/TurkishRules.cs`, `src/Dino/DinoReader.App/HeadingText.cs`, `src/Dino/DinoReader.App/CornerTabs.cs` (E4, under 30 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Resources/Strings/**` (E4's label), `tests/Dino/DinoReader.Tests/**`
**Waits for:** none

- [x] **E1.** Speaker names in `TurkishRules.cs`:
  - `:60` a real speaker is rejected when a listener with an apostrophe follows, "dedi Pip Ayşe'ye" (reviews/664e-medium2.md #1)
  - `:60` the apostrophe branch blocks every apostrophe suffix, not only the dative, and the title branch rejects a name that ends in a title plus a/e (same file, #2)
  - `:50` `dedi Pip Ali'ye` (Pip said to Ali) gets no speaker (reviews/664e-check.md #2)
  - `:50` a speaker with a non-dative apostrophe ending is dropped (same file, #3)
  - the guard tests miss "Name Name'ye" and non-dative suffixes (reviews/664e-medium2.md #4; the heading half of #4 was fixed by Slice 700)
  - Note: the guard tests (a two-word listener, of/with/from, the Baya title ending) pass without the fix too: they pin behaviour.
- [x] **E2.** `HeadingText.cs:15` only `tr` gets the hand i/ı mapping; Azerbaijani and Crimean Tatar share the pairs (reviews/664e-medium2.md #3).
- [x] **E3.** `GalleryPage.xaml.cs` formats the subscription banner date with `CultureInfo.CurrentUICulture` (the night's audit, Slice 700 item 3). Defect: `UiCulture.Apply` never sets `CurrentUICulture` on the running thread, so after a language change in the app the date can keep the old language's order while the sentence around it is in the new one. Wanted: the date in the app's own chosen language, `AppResources.Culture`, with a test.
- [x] **E4.** A Turkish tab label is cut off (the night's audit, Slice 700 item 3; no review file or screenshot was found, so reproduce it first).
  - Reproduced on the Android emulator (unfixed `origin/main` e04fd0543, Turkish): at 360 dp the label reads "Çalma liste…"; at 411 dp it is whole.
  - Fixed: `CornerTabs.FitBarLabel` shrinks a bar label wider than its column.
  - Checked on `feat/s704e` 4cf9dcab8: whole at 360 dp (locked and unlocked, text visibly smaller) and at 411 dp (unlocked).
  - The test that fails without the fix is `CornerTabsLabelFitTests`, which reads the source; the real check was the emulator run.

context7 was not queried for part E: no new library API in this part.
Reader schema not raised: the change only alters which name a speech tag in Turkish-written text gives as speaker; no shipped book is written in Turkish, and `dump-sentences --lang tr` of all 23 books (746 pieces with a speaker) is identical with and without it.
The two source-reading test classes are in `dino-scanners` (`test-map-check` asked for it).

**Verification**
- Each fixed line has a test or a flow step that fails without the fix; each line left is closed with its reason here.
- The Dino tests pass with `content/dino` pulled.

*From review (part D):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704d-medium.md` findings 4/4 "A change to only the test list runs none of the node tests that read it"
- No important finding. Small findings #1 to #3 are listed under *Small review findings (not fixed)* below; #4 (D1, D3 and D4 unticked, no reasons written) is done by the notes under part D.

*From review (part E):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s704e-high.md` findings 6/6 "the shrink has no lower limit"
- No important finding. Small findings #1 to #6 are listed under *Small review findings (not fixed)* below.

#### Small review findings (not fixed)

Part D:
- .claude/test-map.json:216 a list-only change still runs no node test that reads the list (reviews/s704d-medium.md #1)
- tools/test-targets.ps1:139 a malformed list makes `-Checks` print no lines (reviews/s704d-medium.md #2)
- tools/test-targets.ps1:153 PowerShell 5.1 decodes node output as non-UTF-8 (reviews/s704d-medium.md #3)
- tools/test-targets.ps1:61 `Get-ShipRuns` still pipes names, so 5.1 hands a non-ASCII name to `ship-targets.mjs` as `?`; old behaviour, and no tracked file name is non-ASCII today (not a numbered finding in reviews/s704d-medium.md)

Part E:
- tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:12 the tests only check that the source text holds the call strings and the formula, so they cannot fail on wrong behaviour; a pure Core helper for the shrink size would give a real test (reviews/s704e-high.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:94 the shrink has no lower limit, so a long word in a narrow column can get very small (reviews/s704e-high.md #2)
- src/Dino/DinoReader.App/CornerTabs.cs:84 `FitBarLabel` reads and sets `FontSize` without the "Grid only while Handler is attached" guard the app `CLAUDE.md` asks of `CornerTabs`; harmless, it does nothing with no handler (reviews/s704e-high.md #3)
- tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:158 the E3 test only greps `GalleryPage.xaml.cs` for the call text, so it cannot fail on behaviour (reviews/s704e-high.md #4)
- tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:134 `new CultureInfo("crh")` is not a defined culture on every Windows version and can throw there (reviews/s704e-high.md #5)
- src/Dino/DinoReader.Core/TurkishRules.cs:70 a speaker followed by a listener that is not in the first-name list ("dedi Pip Zeki'ye") still gets no speaker, the same silent miss as before (reviews/s704e-high.md #6)

#### Not yet verified

Part E:
- [session] The label fit on iOS.
- [session] The label fit on the side rail.
- [session] The label fit in other languages.
- [session] The label fit at a large font scale.
- [session] The locked "Kilitli" label at 411 dp after the fix.
- [session] The offline subscription banner date on a device after a language change.
