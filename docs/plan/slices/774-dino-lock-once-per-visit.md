### Slice 774 — Dino: the lock asks once per visit, with a multiplication in words
**Product:** Dino

*In progress: part A merged as PR #2837 (442a9de53), released first in dino-v1.152.1 (2026-12-31); part B built, PR #2881, not yet in a release. A1 (the real buying sheets on devices) is a check under Not yet verified.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the lock is useful without the new shop.

**Untried:** whether the buying sheets of Google Play, the App Store and the Microsoft Store make the app report that it went to the background (the docs do not say)

**Analytics:** `gate_passed` detail where the lock was opened from (`lock`, `store_tab`, `settings_tab`, `playlists_tab`, `preview_end`, `other`): how many grown-ups get in, and from where; `gate_wrong_answer` with the same detail: is the question too hard, never the answer typed; `gate_left` with the same detail when "Back to my books" is pressed: who gives up; `lock_closed` detail `tap`, `after_buying`, `background`, `story`: what ends a visit. Reused: `screen` `gate`.

**Touches:** `src/Dino/DinoReader.Core/LockClock.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (over 20 lines); each part below has its own full line

**Starts after:** Slice 769. Its part B (draft PR 2785) edits the same gate and shelf files.

## Why

Owner, 2026-12-30:

- "The app always opens locked, on the child's shelf. First-run onboarding comes before that."
- "Hold 1 second (already shipped, Slice 767), then a multiplication in words ("What is fourteen times six?") with a number pad. This replaces the sum with 6 answer buttons. A wrong answer clears the field and gives a new question: "Not quite. Try this one." "Back to my books" is always there. With a screen reader or switch control, the hold is a normal button."
- "One unlock covers the whole visit: remove the 30-second and 2-minute timers. Lock again when the parent taps Lock, picks "Back to the shelf" after buying, or the app goes to the background. The store's own buying sheet must not count as background."
- "No second check anywhere behind the lock, Amazon included."
- On opening a story: asked with the exception for a parent's own preview, the owner answered "yes".

## Design

`docs/design/dino-reader/2026-12-30-store-plus-lock/project/`: `Lock.dc.html` (4a), `Question.dc.html` (4b), `Main.dc.html` ("Locked" in the bar). Canvas: <https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe>. The open state's word "Unlocked" is on every C2 board, `docs/design/dino-reader/2026-12-30-shop-search-authors/project/Main.dc.html`.

- One card: "For grown-ups", a two-part progress bar, "Press and hold for 1 second" with the ring ("Keep holding…" while held); then "What is fourteen times six?", the message line, the answer field, a 1-9 and 0 pad with Delete and OK, and "Back to my books" at the foot of both steps. OK is grey until a digit is typed.
- Tablet, bedtime, German and Arabic layouts are not designed: today's centred card and colours stay around the new content.

## What is known (read 2026-12-30)

- `LockClock` holds the 30 seconds and the Store's 120; `LockTimer` ticks it; `LockHolds` and `TourLockHold` pause it. `DinoApp.OnStopped` already locks at once when the window stops, unless `ExternalActivityGuard` is active.
- Purchases hold the clock but not the guard. So if a buying sheet does stop the window, the app locks today.
- `AwayTracker` (2 minutes, for a picker the app opened) is a separate rule.
- `GateChallenge` adds two numbers from 6 to 19. `GateKeypad` and a keyboard path exist. The screen reader already gets a "Continue" button in place of the hold.

## Decisions

Owner: the quotes above. They replace decisions 13, 15 and 16 of Slice 418 and the 2 minutes of Slice 691 (recorded as Decision 182).

Decided by this session, shown in the plan the owner answered with "plan it":

- **What counts as background:** Home, another app, the screen turning off, and any website Dino opens in the browser or another app (Amazon, Terms, Privacy). **What does not:** the store's own sheets inside the app (buying, redeem a code, manage a subscription where it opens as a sheet), the camera, the file picker and the phone's permission questions. For those, today's 2-minute limit stays for the picker and camera only; a buying sheet has no limit.
- **On Windows** the background is the window being minimised or closed, as today. Switching to another window does not lock.
- Opening a story to read locks. A preview a grown-up starts from the book page does not, and returns to that page. Recording does not lock.
- The countdown chip and "Locked again: no grown-up taps for 30 seconds" go. The message after any lock is "Locked.".
- **The numbers:** the first is 12 to 19, the second 3 to 9, never the same question twice in a row. So only 15 number words are needed per language.
- **How the number words are made right, in all 22 languages:** a fixed list in the app's texts, not made at run time (.NET has nothing for it). The expected words come from the Unicode project's number-word data (ICU), saved as a file beside the test, and a test compares the two. Where the sentence needs another form than the plain counting word, the file says which and why, and a second, separate language check by another agent confirms it. The owner checks only Farsi and English.

## Work

**A. One unlock lasts the visit**

*Built 2026-12-30 (PR 2837). A1 (the real buying sheets on real devices) is not done.*
**Touches, part A:** `src/Dino/DinoReader.Core/LockClock.cs` (over 20 lines), `src/Dino/DinoReader.Core/AwayTracker.cs` (under 20 lines), `src/Dino/DinoReader.Core/TourLockHold.cs` (over 20 lines), `src/Dino/DinoReader.App/LockTimer.cs` (over 20 lines), `src/Dino/DinoReader.App/GrownUpMode.cs` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/ExternalActivityGuard.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/LockBar.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfHeader.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourLock.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LockClockTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockClockAreaTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/LockVisitTests.cs` (new) (over 20 lines), `.maestro/dino/lock.yaml` (over 20 lines), `.maestro/dino/lock-store.yaml` (over 20 lines), `.maestro/dino/helpers/locks-by-itself.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/ShelfLockRules.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpTouch.cs` (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (over 20 lines), `src/Dino/DinoReader.App/GrownUpGate.cs` (under 20 lines), `src/Dino/DinoReader.App/UpdatePage.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushCard.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushSettings.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/PlaylistScreen.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OwnMusicPicker.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordingAudio.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordIntroPage.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Registration/ReadingRegistration.cs` (under 20 lines), `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryActions.cs` (under 20 lines), `src/Dino/DinoReader.App/Taps.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/TourSession.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Record.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.NewBooks.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/LibraryHardeningTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShelfLockRulesTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourLockHoldTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourSessionTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiUsageLockWiringTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/UiUsageTests.cs` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.maestro/dino/store-get-gate.yaml` (under 20 lines), `tools/phone/flows-lib.ps1` (under 20 lines), `tools/phone/run-checks.ps1` (under 20 lines), `tools/phone/run-flows.ps1` (under 20 lines), `tools/phone/test-run-flows.ps1` (under 20 lines), `src/Dino/DinoReader.Core/LockVisit.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/TourSteps.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/AndroidCardScroll.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourBookWaitTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourUsageAndRemovalTests.cs` (under 20 lines), `.maestro/dino/corner-read-now.yaml` (under 20 lines), `.maestro/dino/playlists-reading-lock.yaml` (under 20 lines), `.maestro/dino/helpers/shelf-columns-setup.yaml` (under 20 lines), `.maestro/dino/ios-lock-gate-card.yaml` (under 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (under 20 lines), `.maestro/dino/ios-reorder-big-shelf.yaml` (under 20 lines)
**Waits for:** none

- [x] **A1.** (moved to Not yet verified, 2026-12-31: A3 was built to hold whatever it finds, and part B does not use it) Probe: open the real buying sheet on the S21, on an iPhone and on Windows with the released app, and write here which lifecycle events the app gets (stopped, only paused, none), also when the sheet stays open for 3 minutes and when the buyer is sent to a password or bank screen.
- [x] **A2.** The visit rule (Core, pure): locked at every start; opened by the gate; closed by Lock, "Back to the shelf" after buying, background, or a story opened to read. The 30 and 120 seconds, the countdown chip, the touch rules and the holds that only served them are deleted, not switched off.
- [x] **A3.** The store's own sheets are inside the guard, on all three platforms, whatever A1 found. Websites are outside it, so opening Terms, Privacy or Amazon locks.
- [x] **A4.** No second check behind the lock: read every caller of `GrownUpGate` (`GalleryPage`, `UpdatePage`, `SonosLinkPage`, `NewBooksFlow`, `PlaylistScreen`) and skip the gate while unlocked.
- [x] **A5.** `lock_closed` in the app and the Worker's lists, with a test per detail.
- [x] **A6.** Tests: one unlock lasts 30 minutes across Store, Settings, Playlists, a preview and a recording; each of the four cases locks; the buying sheet does not, also after 3 minutes; the camera and file picker do not; a cold start is locked.

**Built (part A, batch 1):**

- The visit rule is `LockVisit` (Core, `LockVisit.cs`, pure, no clock): locked at start, opened by the gate, closed by a tap on the lock, "Back to the shelf" after buying, a story opened to read, or the app going to the background. Every real change from open to locked is reported once, with its detail, to `UiUsage.LockClosed` (`lock_closed`: `tap`, `after_buying`, `background`, `story`; Worker list and `docs/analytics/events.md` match; a lock already closed counts nothing). `GrownUpMode` only feeds it.
- Deleted, with their tests, texts (all language files) and flow steps: `LockClock`, `LockTapRules`, `LockTimer`, `LockHolds`, `GrownUpTouch` and the Android, iOS and Windows touch watchers, `TourLockHold` and `TourLock`, the countdown chip's seconds (the chip says "Unlocked"; the rail's tip says "Unlocked. Tap to lock."), the "Locked again" messages (the one message is "Locked."), the Debug hook `lock-seconds` and the `seconds=` of `unlock`, the recording hold and every "alert" hold.
- Store sheets are inside the visit guard on all three platforms: the buying sheet (`BookPurchases`), redeem a code and manage a subscription (`ExternalActivityGuard.RunSheetAsync`), the rate review sheet, and the phone's permission question for notifications. No time limit. A guard ends on every path (done, failed, cancelled, thrown), two in a row or nested each count, and a close ends every open guard so a late end from before is ignored. Terms and Privacy open without the guard, so they lock. The camera, file picker and share sheet keep today's 2-minute rule (`ExternalActivityGuard.RunAsync`, `AwayTracker`).
- What the code does when the buyer goes Home during an open sheet: nothing, the visit stays open as long as the sheet's own call has not returned (Home during a sheet cannot be told apart from the sheet sending the buyer to a password or bank screen). A sheet that ends while the window is stopped is judged at the window's next resume (batch 3 below). Known limit, kept on purpose: a sheet whose call never returns leaves the visit open. On Android and Windows, redeem and manage hand the store's page to the launcher and return at once, so leaving for it locks.
- Open choices the slice left: (1) "Locked." shows after a tap, after buying and after a story, not after the app went to the background (as before: leaving the app told nothing). (2) The "Back to the shelf" button of the new shop does not exist in this code yet: `GrownUpMode.Lock(LockCloseDetail.AfterBuying)` is ready and tested at the rule, and the shop slice calls it. (3) The Android notification-settings screen (`NewBooksPushSettings`) stays on the 2-minute rule. (4) A story opened from a playlist locks like any story. (5) `GrownUpGate` takes the mode and returns true at once while unlocked, so every caller (shelf, update page, Sonos link, new-books takeover, playlist screen) skips the gate; there is no Amazon code in the app.
- Written in the cloud, where the MAUI heads do not build. Android and Windows were built and run on the PC afterwards, with `dino-lock-touch.ps1`, `lock.yaml` and `lock-store.yaml` (Device checks below). The iOS code compiles on this PC (2026-12-30, simulator build, merged with main) only with CA1422 left out of the errors for that run: with the repo's own settings the build stops on `Platforms/iOS/IosSystemTheme.cs:25` (`UIScreen.MainScreen`, marked obsolete from iOS 26.0), a line this slice did not change. The iOS release jobs on main passed that morning on the iOS SDK 27.2; this PC has 27.3. The iOS compile on GitHub then passed with the repo's own settings at e21fb782d (run 52825589148, attempt 3, Xcode 27.2, unsigned simulator build): the CA1422 stop is only on this PC's iOS SDK 27.3. The lock flows did not run on iOS. A1 (the probe on real devices) is not done.

**Fixed after the device checks (part A, batch 3):** written in the cloud; the PC ran the device checks afterwards (Device checks below).

- **"Locked." after Back from a story.** The story's lock happened about 70 ms before the reading page covered the shelf, so the message ran out behind the page and was used up. `ShelfLockRules.TellsNow(detail)` (Core) is false only for `Story`: the shelf's `OnLocked` then leaves the message pending and `OnAppearing` shows it after the shelf refresh. Every other detail tells at once as before. If opening the reading page fails after the lock, the shelf never disappears and the message waits for the shelf's next appearing (the next return from any page); this is accepted on purpose: that failure already shows its own error and the shelf is locked either way. `lock-store.yaml` part 5 still asserts `LockToast` and `Locked.` after Back.
- **A sheet that ended while the window was stopped left the shelf open.** `LockVisit` now remembers that the window stopped while a sheet was open (`StoppedWhileGuarded`) and when the last sheet ended after that (`EndGuard(token, now)`). On the window's real `Resumed` event only (`DinoApp.OnWindowResumed`; the sheet's own end also calls `OnResumed` and must not touch the marks): a sheet still open or one that ended 5 seconds ago or less (`LockVisit.ResumeGrace`) keeps the visit open; an older end locks with `background` through `CloseGrownUpPagesAsync`, so the grown-up pages close too. Open, close and the real resume clear the marks. All times are passed in; no timer. The stop and the resume count only for the live window, so a late stop of an ending window (Slices 766, 780) never marks the live one.
- `OnStopped` now also cancels the cap timer and clears the away time before its early return for a guarded visit: otherwise a timer or time left by an earlier picker stop could still reset the grown-up pages under an open sheet (they are cleared, never needed there).
- **Still true, on purpose:** a sheet whose call never returns keeps the visit open (the slice says a purchase sheet has no time limit).
- **The VM check `dino-lock-touch.ps1`** waited for `LockChip` on the Store tab, where the Windows corner hides the chip while unlocked (`GalleryPage.ShowChip`); it now waits for the rail's own unlocked lock name (`Test-UnlockedCornerShown`, which tells the two states apart on every tab). The Settings-tab chip check stays. The other `dino-*.ps1` checks read the chip on the Books or Settings tab (after the gate from the shelf, after Back, or on Settings), so none has the same mistake (read; the runs are under Device checks).
- The old countdown wording in `LockBar.cs`'s summary comment is corrected.
- Small review findings of batch 3, not fixed: (1) an Android activity recreated under an open sheet raises no `Resumed`, so the late-sheet check is not run (rare, unconfirmed); (2) the story's "Locked." is told at the end of `OnAppearingAsync`, so a throwing shelf refresh skips it until a later appearing (old call site); (3) the 5 second `ResumeGrace` is a guess on wall-clock time: confirm it on the real store sheets in the device pass (A1).

**Device checks (2026-12-30, head 37c56146e):**

- Phone S21, Debug build d67db7fbc400: `lock` (200.7 s), `lock-store` (253.9 s; 3 minutes in the Store untouched and still open, Home locks, "Locked." after Back from a story; failed before the batch 3 fix), `store-get-gate` (88.3 s), `dino-shelf-columns`, `dino-shelf-columns-sideways`: PASS.
- Same phone on the earlier build a5c9ea6a1, not run again: `playlists-reading-lock`, `corner-read-now`, `store-locked-shelf-buy`: PASS.
- Windows VM, Release build 6d046961dd90: `dino-lock-touch` (open after 130 s untouched, Settings with no question, minimise and restore locks), `dino-lock-chip-repeat` (20 of 20), `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`: PASS. On the earlier build a5c9ea6a1, not run again: `dino-playlists`, `dino-gate`, `dino-keyboard`: PASS.
- `dino-onboarding-keys` failed once at line 215 on the earlier build and passed in two runs on this build; the cause was not looked into.
- Logs: `../reviews/s774a-device-phone/`, `../reviews/s774a-device-1733/`, `../reviews/774a-dino-lock-touch-20261230-1737.log`, `../reviews/774a-dino-lock-chip-repeat.log`.

*From review (part A):* no fixer report file; the fixes below were checked in the code.

- review read: `reviews/s774a-high.md` findings 9/9 "the reorder mode has no clock to keep open now"
- review read: `reviews/s774a-medium.md` findings 6/6 "the fix commit does not touch it, so it is reported here unchanged"
- review read: `reviews/s774a-b3-medium.md` findings 3/3 "a clock set back during the sheet gives a negative gap"
- Fixed, `reviews/s774a-high.md` #1 (important): no `_reorder.Activity` subscription is left in the app; Android and Windows build.
- Fixed, `reviews/s774a-high.md` #2 (important): the rate card's guard starts only after the card's answer, so Home while the card waits locks.
- Fixed in part, `reviews/s774a-high.md` #3 and `reviews/s774a-medium.md` #1 (important, one defect): a sheet that ends while the window is stopped now locks on the window's real `Resumed`, unless it ended 5 seconds ago or less (batch 3; unit tests, no run with a real sheet). The rest is the next two lines.
- Skipped #3 (`reviews/s774a-high.md`): "The guard also has no upper bound" - kept: the Decisions above say a buying sheet has no limit, decided by the planning session in the plan the owner answered "plan it".
- Skipped #1 (`reviews/s774a-medium.md`): "also makes every later Home press a no-op" - kept for the same reason: no timeout ends a purchase sheet; a lock tap or a story still ends it.
- Fixed, `reviews/s774a-medium.md` #2: the guarded stop now cancels the cap timer and clears the away time.
- Skipped #4 (`reviews/s774a-high.md`): "A grown-up who unlocked on the playlist reading screen" - small: the builder's open choice 4 above stands, and the owner has not ruled on skipping inside a playlist.
- Skipped #5 (`reviews/s774a-high.md`): "is counted as the app going to the background" - small: only the count's label is off; only important findings are fixed.
- Skipped #6 (`reviews/s774a-high.md`): "so the rule is written twice" - small: no behaviour change for a user today; only important findings are fixed.
- Skipped #7 (`reviews/s774a-high.md`): "Stale comments in code too" - small: comments wait; the folder rules it also names are under For CLAUDE.md for the index pass.
- Skipped #8 (`reviews/s774a-high.md`): "neither file is in the diff" - small: not promoted; `site/dino/privacy.html` and `STORE.md` still have no `lock_closed` line. B7 writes it with the three gate counts, so the public page (and its copy in elinsoft-site) changes once.
- Skipped #9 (`reviews/s774a-high.md`): "missing a space" - small: style only, only important findings are fixed.
- Skipped #3 (`reviews/s774a-medium.md`): "where it guards nothing" - small: no lasting effect, only important findings are fixed.
- Skipped #4 (`reviews/s774a-medium.md`): "are raw substrings over every" - small: no false match today, only important findings are fixed.
- Skipped #5 (`reviews/s774a-medium.md`): "The folder rules still describe the deleted design" - not a code fix: the wording is under For CLAUDE.md for the index pass.
- Skipped #6 (`reviews/s774a-medium.md`): "There is no lock hold or lock timer any more" - small: comments only, left for a later change in those files.
- Skipped #1 (`reviews/s774a-b3-medium.md`): "so the marks of the old window are never judged" - small: rare and not seen on a device; kept in the batch 3 list above.
- Skipped #2 (`reviews/s774a-b3-medium.md`): "the message waits for a later appearing" - small: needs a failing shelf refresh; kept in the batch 3 list above.
- Skipped #3 (`reviews/s774a-b3-medium.md`): "the number is a guess no device has confirmed" - small: A1 confirms the 5 seconds on the real store sheets.

**B. The question in words**

*Built (PR #2881), not yet in a release.*
**Touches, part B:** `src/Dino/DinoReader.Core/GateChallenge.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateKeypad.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateWords.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GrownUpGate.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/GatePage.GateSolve.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Gate*.resx` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/GateWordsTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/GateKeypadTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/GateNumberWords.json` (new) (over 20 lines), `.maestro/dino/helpers/pass-grown-up-gate.yaml` (over 20 lines), `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml` (over 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Gate.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.GateSolve.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/UpdatePage.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/PlaylistScreen.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/GalleryTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/UiUsageLockWiringTests.cs` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `.maestro/dino/helpers/hold-grown-up-gate.yaml` (over 20 lines), `.maestro/dino/helpers/hold-grown-up-gate-ios.yaml` (over 20 lines), `tools/desktop-vm/checks/_lib.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-keyboard.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-settings.ps1` (under 20 lines), `STORE.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LockedScreenTests.cs` (under 20 lines), `src/Dino/DinoReader.App/ScreenReader.cs` (under 20 lines), `src/Dino/DinoReader.Core/GateOrigin.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/UiUsageGateCountsTests.cs` (new) (over 20 lines), `.maestro/dino/new-books-banner.yaml` (over 20 lines), `.maestro/dino/lock.yaml` (under 20 lines), `.maestro/dino/dino-landscape-gate.yaml` (under 20 lines), `.maestro/dino/dino-tablet-upright-cards-gate.yaml` (under 20 lines), `.maestro/dino/ios-landscape-gate.yaml` (under 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (under 20 lines), `.maestro/dino/rate-reminder-card.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines), `src/Dino/DinoReader.App/GatePage.Keys.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/HoldRingDrawable.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (under 20 lines), `src/Dino/DinoReader.App/BackCoverText.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.Core/GateLayout.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/NativeDigits.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/DinoKeyMap.cs` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/GateLayoutTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/NativeDigitsTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/DinoKeyMapTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingLayoutTests.cs` (under 20 lines), `.maestro/dino/ios-lock-gate-card.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs` (under 20 lines), `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (under 20 lines)
**Waits for:** A (its flows and event lists are the same files)

- [x] **B1.** The question, the number pad and the messages as drawn. A wrong answer clears the field, shows "Not quite. Try this one." and asks a new question. A physical keyboard types, deletes and confirms on Windows and tablets. The 6 answer buttons and their code go.
- [x] **B2.** The 15 words and the sentence in 22 languages, by the method above, with the comparing test. The digits on the pad are the app language's own, as other numbers in the app are.
- [x] **B3.** With a screen reader or switch control on, the hold is a normal button on Android, iOS and Windows. The question is read out in full.
- [x] **B4.** `gate_passed`, `gate_wrong_answer` and `gate_left`, each with a test that it fires once with its detail and never carries what was typed.
- [x] **B5.** The Debug hook that solves the gate, both flow helpers and the VM check answer the new question.
- [x] **B7.** The four counts of this slice (`lock_closed` from part A, `gate_passed`, `gate_wrong_answer`, `gate_left`) get their line in `STORE.md` and `site/dino/privacy.html`, and the same words in `src/pages/dino/privacy.astro` of elinsoft-site (`src/Dino/DinoReader.App/CLAUDE.md`, Usage counts; `worker/CLAUDE.md`).
  - `STORE.md`, `PRIVACY.md` and `site/dino/privacy.html` hold the line on this branch; elinsoft-site PR 28 is merged (aeb2f2b56) and <https://elinsoft.co.uk/dino/privacy> says 31 December 2026 with the new paragraph (read live 2026-12-31).
- [x] **B6.** Tests: every question's answer is right; the ranges hold; no repeat; every language has all 15 words; text fits at 360 wide in the longest language and at 225% text size on Windows.

**Built (part B, cloud batch 1, question and words):** the question is a multiplication in words (12 to 19 times 3 to 9, never the same pair twice in a row, answers up to 171, so `GateKeypad.MaxAnswerDigits` is 3, not 2); the 6 answer buttons are gone; the card, pad ("Delete", OK grey until a digit), the message "Not quite. Try this one." and "Back to my books" follow the mock. The 15 words and the sentence are in `Features/Gate*.resx` (22 languages); `GateNumberWords.json` holds ICU 74.2's words (PHP intl) plus 6 listed exceptions (ar 12, ro 6/7/16/17) and `GateWordsTests` compares them. A second agent that did not write the words checked every sentence: 0 wrong. The pad and answer field show the app language's own digits (`NativeDigits`, Core); a keyboard accepts Latin and native digits. Hold step becomes a button for TalkBack, Google Switch Access, VoiceOver, Switch Control, Narrator, NVDA and JAWS, and the question is read out in full. The question and message take their direction from their own text. Samsung's Universal Switch is also counted, by its whole component read on an SM-G991B (`com.samsung.accessibility/.universalswitch.UniversalSwitchService`, short and full form; the package's Assistant menu does not count); Universal Switch on a real phone is not verified; Voice Access is not detected because it is not switch control. Written in the cloud, where the MAUI app was only type-checked against reference packages, not built; the device runs are under Checked 2026-12-31.

**Built (part B, counts, flows and privacy text):**

- **The counts (B4):** `GateOrigin`, `GateOrigins` and `GateCounts` in `DinoReader.Core/GateOrigin.cs`; `UiUsage.GateCountsFor(origin)` gives a gate page its counter. One showing of the gate counts every wrong answer and at most one end. The detail is only where the gate was opened from; nothing asked or typed can reach a count.
- **What counts as `gate_left` (decided by the building session):** "Back to my books", the system's Back and Esc on Windows count the same, because all three leave the gate unanswered. A gate the app closes by itself (the app went to the background) counts nothing.
- `gate_key` (the count of a press on the pad) stays: it says that a key was pressed, never which.
- **The flows (B5):** the Android helpers arm the Debug hook `gate-solve` and never read the question, in any language. The iOS helpers read the English words and press the pad by id, because `ios-release-stall-spans.yaml` runs them on a Release build, which has no hook. The Windows VM checks read the English words too (`Get-GateAnswerOf`, `Send-GateAnswer` in `_lib.ps1`): the VM runs a Release build, and Slice 188 forbids a way round the gate there. Every VM check that opened the gate now answers through these two. `UiUsageGateCountsTests` proves the hook is only in Debug code.
- **The page (B1):** the sheet (under 600 wide) is the mock's; the card and the short card keep their place and colours around the same question, field, pad and "Back to my books". The pad runs 1 to 9, then 0, Delete, OK, as drawn; on an open foldable it has two keys on each side of the crease. The Gallery's and a playlist's lock pass `lock`, the preview's end `preview_end`, the update page, the Sonos link and the new-books pop-up `other`; no gate opens from a faded tab today, so `store_tab`, `settings_tab` and `playlists_tab` are never sent.
- **Digits:** `NativeDigits` (Core) is the one place a number becomes the language's own digits; the back cover uses it too. The answer is kept in 0-9.
- **Keyboards:** `GatePage.Keys.cs` reads a tablet's keyboard on Android and iPad and sends it through `DinoKeyMap`; `DinoKeyboard` also takes a digit that came without a digit key (the Windows on-screen keyboard).
- **B3:** `ScreenReader.IsOn` already covered TalkBack, Google's Switch Access, VoiceOver, Switch Control, Narrator, NVDA and JAWS; new is that the whole question is read out when it appears and after a wrong answer. Samsung's Universal Switch is recognised by its whole component (not verified on a real phone); Voice Access is not switch control and is left out.
- **Fit (B6):** `GateLayout` makes a text smaller before a word would break; `GateLayoutTests` holds it to the app's own font files in all 22 languages.
- **The privacy text (B7)** is in `STORE.md`, `PRIVACY.md`, `site/dino/privacy.html` and elinsoft-site (PR 28).

**Checked 2026-12-31:**

- Windows VM, build 0ac95b03cf76: `dino-gate`, `dino-keyboard`, `dino-lock-touch` (still unlocked after 130 s untouched; minimise and restore locked it), `dino-settings`, `dino-store`, `dino-left-back`, `dino-playlists`: PASS.
- Phone S21, Android Debug build e559cdfd0b38: `tap-by-text`, `grown-ups-button`, `lock-store`, `lock` (the 130 s wait with no touch stayed unlocked, Home locked it, a tap on the lock locked it), `new-books-banner`, `rate-reminder-card`: PASS.
- No failure, so no fix batch after the devices.

*From review (part B):* no fixer report file; the fixes below were checked in the code.

- review read: `reviews/s774b-high.md` findings 7/7 "and that full stop lands at the wrong end"
- review read: `reviews/s774b-medium.md` findings 4/4 "the explicit set gives the same value"
- review read: `reviews/s774b-medium-2.md` findings 3/3 "both read from one SM-G991B"
- review read: `reviews/s774b-check.md` findings 2/2 "does not say the effective date must change too"
- Fixed, `reviews/s774b-high.md` #1 (important): the question and the message take their direction from their own text (34a4a5004).
- Fixed, `reviews/s774b-high.md` #2 (important): Samsung's Universal Switch counts as switch control (3974a10e8); Voice Access is not detected.
- Skipped #3 (`reviews/s774b-high.md`): "no limit on wrong answers" - small: only important findings are fixed.
- Skipped #4 (`reviews/s774b-high.md`): "but no caller sends them" - small: only important findings are fixed.
- Skipped #5 (`reviews/s774b-high.md`): "uses a normal space before" - small: only important findings are fixed.
- Skipped #6 (`reviews/s774b-high.md`): "the keys are narrower than they need to be" - small: only important findings are fixed.
- Skipped #7 (`reviews/s774b-high.md`): "without looking at Ctrl or Alt" - small: only important findings are fixed.
- Skipped #1 (`reviews/s774b-medium.md`): "the explicit set gives the same value" - small: only important findings are fixed.
- Skipped #2 (`reviews/s774b-medium.md`): "would leave a stale direction" - small: only important findings are fixed.
- Skipped #3 (`reviews/s774b-medium.md`): "May be the intended look" - small: only important findings are fixed.
- Skipped #4 (`reviews/s774b-medium.md`): "Test gap only; no wrong behaviour" - small: only important findings are fixed.
- Skipped #1 (`reviews/s774b-medium-2.md`): "Only two exact Samsung ids" - small: only important findings are fixed.
- Skipped #2 (`reviews/s774b-medium-2.md`): "The new asserts check source text, not behaviour" - small: only important findings are fixed.
- Fixed, `reviews/s774b-medium-2.md` #3: the blank line is back and the real-phone Universal Switch check is under Not yet verified; B3 stays ticked.
- Fixed, `reviews/s774b-check.md` #1: elinsoft-site PR 28 carries the date and the paragraph.
- Fixed, `reviews/s774b-check.md` #2: `PRIVACY.md` lists the four counts, dated 31 December 2026.

## Verification

- `node .github/scripts/test-map.mjs run`; `lock.yaml`, `lock-store.yaml` and the gate flow on the S21, the same on an iPhone build, `dino-gate.ps1` on the Windows VM.
- Device: unlock, wait 3 minutes in the Store untouched, then open Settings: still open. Press Home and return: locked.
- The owner reads the Farsi and English question once.

#### For CLAUDE.md (lifted 2026-12-30)
In `src/Dino/DinoReader.App/CLAUDE.md` (the old wording describes deleted types):

- Replace the "One shelf with a lock" bullet (line 87) with: "**One shelf with a lock (Slice 418; visit rule Slice 774):** the shelf is locked at every start (`GrownUpMode`, never persisted). One unlock lasts the visit: no timer, no countdown, no touch rule. The rule is `LockVisit` (`DinoReader.Core/LockVisit.cs`); `GrownUpMode` only feeds it. It closes on a tap on the lock, "Back to the shelf" after buying, a story opened to read, or the app going to the background; each close counts `lock_closed`. A store's own sheet goes inside `VisitGuard` or `ExternalActivityGuard.RunSheetAsync`, so Home during it does not lock; websites stay outside, so they lock; camera, file picker and share use `RunAsync` (2 minutes away). A sheet that ended while the window was stopped locks on the window's real `Resumed` (`ResumeGrace`), never on the sheet's own end. No second check while unlocked (`GrownUpGate` returns true). Esc on Windows goes through `GalleryPage.OnBackButtonPressed`, like Android Back. The Windows rail is 270 wide (mock WL1). (Slice 774: docs/plan/slices/774-dino-lock-once-per-visit.md)"
- Line 68, replace "`DinoApp` alone resets it (...) ... `AwayTracker.DefaultThreshold` away." with: "`DinoApp` closes it for the app's own reasons: `CloseGrownUpPagesAsync` (calls `GrownUpMode.Leave()`) on a window stop (not while a store sheet is open), after a late sheet end and after too long away; `GrownUpMode.Background()` on a new window (a store sheet blocks it); `Leave()` for the update page."
- In the tour bullet (line 89), drop `TourLockHold`, `TourLock` and the whole "The grown-up lock is never left open" hold text; write: "The tour holds nothing on the lock: a lock takes the layer down (`TourSession.OnLocked`), the saved step stays and the tour resumes at the next unlock. `TourBookWait` only stops the back-off while T2's book downloads. `tour_step` is counted when the step's layer shows, never before."
- Delete the `UiScreen.ForLock` bullet (line 148): `ForLock` no longer exists and the lock reads no screen.

#### For CLAUDE.md (part B)
- `src/Dino/DinoReader.App/Testing/CLAUDE.md`, the Slice 638 `gate-solve` bullet: write "question" for "sum", and "Used by `store-get-gate.yaml`, `sonos-link-screen.yaml`, `dino-fold-old-install-tour.yaml` and the Android helper `helpers/hold-grown-up-gate.yaml`; the question is in words, so no Android flow reads it".
- `tools/desktop-vm/CLAUDE.md`, the `Invoke-GateHold` bullet: add "and answers with `Send-GateAnswer`; both read the English question through `Get-GateAnswerOf`, whose words must equal `Gate.resx`".

#### For README.md (lifted 2026-12-30)
- Nothing: no README line names the countdown (read 2026-12-30).

#### Not yet verified
- [phone] A1 on the S21: the real buying sheet (which lifecycle events, open 3 minutes, password or bank screen), with a real store account and a test-track or released build; also confirms the 5 second `ResumeGrace`.
- [owner] **You:** wait for the first iPhone build newer than 1.152.0 (dino-v1.152.0 does not hold PR 2837), install it from [TestFlight](https://testflight.apple.com/v1/app/6825053435), unlock the shelf, press Buy on a paid book, enter your password if asked, leave Apple's sheet open 3 minutes, then cancel it and say whether the shelf is still unlocked. After that an agent writes the result into Slice 774 A1. (read 2026-12-30: no iPhone attached to this PC and no tool drives its screen)
- [session] After the first Microsoft Store release newer than 1.152.0 is installed on this PC (read 2026-12-30: installed Store app 1.150.16.0, and dino-v1.152.0 does not hold PR 2837), an agent unlocks the shelf, opens the buying sheet of a paid book, leaves it 3 minutes, cancels without buying and records whether the shelf is still unlocked: https://apps.microsoft.com/detail/9N9VHRLCZXN5 . A password or bank screen is the owner's to do if the sheet asks for one.
- [session] The lock and gate flows on an iPhone build: part A's code compiles (see Built), nothing ran on iOS.
- [phone] Part B: the exact 3 minute wait in the Store with no touch (130 s was tested).
- [phone] Part B: the look of the hold card and the question on the Android layouts (only the Windows ones were looked at).
- [phone] Part B: a physical keyboard on the gate on an Android tablet and on an iPad (the iPad part needs an iPad or an iOS simulator run).
- [phone] Part B: what TalkBack, VoiceOver and Narrator actually say on the gate, and Samsung's Universal Switch on a real phone.
- [session] Part B: the gate at 225% text size on Windows.
- [phone] Part B: the number pad on a foldable.
- [session] Part B: VM checks not run: `dino-lock-chip-repeat`, `dino-record`, `dino-reorder`, `dino-old-user-tour`, `dino-store-cancel`, `dino-animal-sound`, `dino-desktop-polish`, `dino-store-shots`.
- [phone] Part B: Android flows not run: `dino-landscape-gate`, `dino-tablet-upright-cards-gate`.
- [owner] **You:** once a release holds PR 2881, open the lock in the app ([TestFlight](https://testflight.apple.com/v1/app/6825053435) or [Microsoft Store](https://apps.microsoft.com/detail/9N9VHRLCZXN5)), read the question once in Farsi and once in English, and say if a word is wrong.
- The CA1422 build stop on `Platforms/iOS/IosSystemTheme.cs` is gone: Slice 729 (PR #2747) removed `UIScreen.MainScreen` from that file (read on origin/main 2026-12-30).

#### Small review findings (not fixed)
- 11 lines, moved to docs/plan/small-findings.md
- src/Dino/DinoReader.App/ScreenReader.cs:31 only two exact Samsung accessibility service ids are known (reviews/s774b-medium-2.md #1)
- src/Dino/DinoReader.App/GatePage.xaml.cs:824 wrong tries are unlimited (reviews/s774b-high.md #3)
- src/Dino/DinoReader.Core/GateOrigin.cs:13 `store_tab`, `settings_tab` and `playlists_tab` are in the policy, but no code sends them (reviews/s774b-high.md #4)
- src/Dino/DinoReader.Core/LockVisit.cs:10 the `lock_closed` detail `after_buying` is listed, but no app code sends it yet (not in a review file; see part A's open choice 2)
- src/Dino/DinoReader.App/Resources/Strings/Features/Gate.fr.resx:7 the French question has a normal space before "?" (reviews/s774b-high.md #5)
- src/Dino/DinoReader.App/GatePage.xaml.cs:209 on an open foldable every gap between the pad's columns is as wide as the crease gap (reviews/s774b-high.md #6)
- src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:243 a digit character typed with Ctrl or AltGr held goes into the answer (reviews/s774b-high.md #7)
- src/Dino/DinoReader.App/GatePage.xaml.cs:472 `gate_left` also counts leaving at the hold step (not in a review file)
- src/Dino/DinoReader.App/App.xaml.cs:104 "went to the background" in the privacy text also covers a new window and the update page (not in a review file; the update page is also in part A's small findings)
- src/Dino/DinoReader.App/GatePage.xaml.cs:821 the direction set repeats what `TextFlowHandlers` already does (reviews/s774b-medium.md #1)
- src/Dino/DinoReader.App/GatePage.xaml.cs:821 a page-set direction could go stale after a later direct text write; none exists today (reviews/s774b-medium.md #2)
- src/Dino/DinoReader.App/GatePage.xaml.cs:281 on the short card a right-to-left question aligns right while the English title stays left (reviews/s774b-medium.md #3)
- tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:138 the direction test only matches source text (reviews/s774b-medium.md #4)
- tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:105 the switch-control asserts check source text, not behaviour (reviews/s774b-medium-2.md #2)

## Review
- `reviews/s774a-high.md` (high; 3 important)
- `reviews/s774a-medium.md` (medium; 1 important, the same defect as high #3)
- `reviews/s774a-b3-medium.md` (medium, batch 3; 0 important)
- `reviews/s774a-merge-medium.md` (medium, the merge of main on 2026-12-30; 0 findings). The device checks above ran before that merge. `dino-launch`, `dino-onboarding-keys`, `dino-onboarding` and `dino-lock-touch` were then repeated on the Windows VM at e21fb782d and passed (`reviews/s774a-device-merged/`); the phone checks were not repeated.
- `reviews/s774b-high.md` (high, part B; 2 important, both fixed)
- `reviews/s774b-medium.md` (medium; 0 important)
- `reviews/s774b-medium-2.md` (medium; 0 important)
- `reviews/s774b-check.md` (medium, check pass; 0 important; covers the privacy page date)
