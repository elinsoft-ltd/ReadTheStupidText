# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. The lines open on 2026-12-30 are in Slice 780. A new section goes below, newest first.

The 359 lines open on 2026-12-31 are in [Slice 794](slices/794-dino-leftovers-of-night-1230.md), part B.

### Slice 838: Dino: small faults people see in the app
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:342 the new Sonos sentence also shows above "See plans" and "Try again", not only above Connect (reviews/838-high.md #3)
- src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus.ro.resx:10 `SonosPlus_DaysLeft` has two colons (reviews/838-high.md #6)
- src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus.pl.resx:18 the Polish and Japanese `SonosPlus_OwnSonos` sentences are clumsy (reviews/838-high.md #6)
- src/Dino/DinoReader.App/StagedBookUpdates.cs:80 a held-open `.failed` marker makes the bare delete throw out of `Stage` (reviews/838-medium.md #1)
- tests/Dino/DinoReader.Tests/LocalizedUiCountWordsTests.cs:32 the named `FeatureSets` list skips a new feature set, and `File.Exists` hides a misspelled name (reviews/838-medium.md #2)
- tests/Dino/DinoReader.Tests/SmallFaultsSourceTests.cs:76 the Sonos sentence test lists the 21 language codes itself, so a new language is not caught (reviews/838-medium.md #3)
- tests/Dino/DinoReader.Tests/SmallFaultsSourceTests.cs:45 the `Stage` source slice is cut at a literal comment, so rewording it fails the test unclearly (reviews/838-medium.md #4)
- tests/Dino/DinoReader.Tests/LocalizedUiLatinStartTests.cs:14 the test that nothing reads the unused `Language_Subtitle` was dropped for a hand check (reviews/838-medium.md #5)

### Slice 830: Dino: large system text and tall windows keep every word and button in view
- src/Dino/DinoReader.App/CornerTabs.cs:123 the Slice 704e comment sits above `RefitLabels`, not the method it describes (reviews/s830a-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1095 Resumed and Activated both fire, so two quick events queue two passes (reviews/s830a-medium.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1062 `SystemTextScale()` duplicates the gate page's text scale helper (reviews/s830a-medium.md #4)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:89 a narrow phone tile can reach 5 title lines; not checked on a device (reviews/s830a-medium.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3136 the fit search measures many times per title on the UI thread (reviews/s830a-medium-2.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3141 on Windows the box is scaled even when the title is drawn unscaled, leaving spare space (reviews/s830a-medium-2.md #3)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3072 the title setup is process-wide and reorder titles do not use `FitTitleLabel` (reviews/s830a-medium-2.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3116 `Fit()` is about 30 lines doing several things (reviews/s830a-medium-2.md #6)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:121 at text scale 1 or less the first unscaled guess is measured twice (reviews/s830a-medium-2.md #8)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3198 `WordProbe` is a process-wide static that each shelf page replaces (reviews/s830a-medium-3.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3193 the probe does not copy character spacing or text transform (reviews/s830a-medium-3.md #3)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3193 each fit check writes five probe properties, so the page grid measures again (reviews/s830a-medium-3.md #4)
- tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:288 the "never changes the page's children" test reads only `ConfigureTitles` (reviews/s830a-medium-4.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:236 the hint probe has no `NoWrap` (reviews/s830a-medium-5.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3104 the static `SetupChanged` event holds each title label until its handler is set to null (reviews/s830a-high.md #4)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:137 only the word with the most characters is measured, not the widest (reviews/s830a-high.md #5)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:142 a title mixing a Latin word with kana or Han keeps no word whole (reviews/s830a-medium-7.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:99 a width-only root size change also forgets the cut tip, which may blink once (reviews/s830a-medium-7.md #2)
- src/Dino/DinoReader.Core/LabelFit.cs:112 a bar column 6 dp wide or less gets the full size, not the floor (reviews/s830a-medium-7.md #3)
- src/Dino/DinoReader.App/CornerTabs.cs:130 `FitAllBarLabels` fits all the bar names once per name (reviews/s830a-medium-7.md #4)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1189 no test covers the same-key branch calling `ApplyTileSizes`, and the reorder titles on it were not checked (reviews/s830a-medium-7.md #5)

### Slice 834: Dino: flows, a Windows check and a test group that fail or may fail
- src/Dino/DinoReader.App/Testing/TestStore.Books.cs:76 a late live read could still replace the fixtures (reviews/s834-medium.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.Books.cs:73 the list call also runs in `offline` and `liststall` modes, once per book (reviews/s834-medium.md #3)
- .claude/test-map.json:10 `dino-own` still runs `PremadeAudioTests` one case at a time (reviews/s834-medium.md #4)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:235 the Stop path and a dropped press write no trace line (reviews/s834-high.md #3)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:182 `StartAsync` is 35 lines; tools/test-test-targets.ps1:60 comment is stale (reviews/s834-high.md #5)
- src/Dino/DinoReader.App/Testing/TestStore.Books.cs:76 in `offline` mode a held live list is not replaced by the fixtures (reviews/s834-high.md #4)

### Slice 832: Dino: covers, "Try again" reachable by VoiceOver, no shifted title, no cut back cover
- `src/Dino/DinoReader.App/ArrivingCover.cs:154` the height-0 `MeasureOverride` was a guess at review time, its comment states a cause as fact (reviews/s832-medium.md #2)
- `src/Dino/DinoReader.App/ArrivingCover.cs:133` with the description on an input-transparent face, a double tap on a downloading cover may not reach the shake; not checked with VoiceOver or TalkBack (reviews/s832-medium.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:135` each percent tick queues two delayed Debug log lines and `failed` is captured at queue time (reviews/s832-medium.md #4)
- `docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md:12` Touches and item 4 wording as of batch 1: "wider than the screen" does not match the portrait covers found (reviews/s832-medium.md #5)
- `src/Dino/DinoReader.App/BackCoverPages.cs:155` comment still says the picture fills the stage at every size (reviews/s832-medium-3.md #1)
- `src/Dino/DinoReader.Core/BackCoverCard.cs:143` the card is fitted to the stage height, not the picture's, so a tall card could reach onto the sand (reviews/s832-medium-3.md #2)
- `tests/Dino/DinoReader.Tests/BackCoverCardTests.cs:67` no named test for the boundary or a 0x0 stage of `Frame` (reviews/s832-medium-3.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:326` the `FaceView` comment stated the iOS cause before the simulator showed equal heights (reviews/s832-high.md #1)
- `src/Dino/DinoReader.App/ArrivingCover.cs:153` the `ArrivingCover.MeasureOverride` is probably redundant beside `FaceView` (reviews/s832-high.md #2)
- `tests/Dino/DinoReader.Tests/ShelfArrivalWiringTests.cs:74` the new test only scans source text and does not assert the kept `base.MeasureOverride` call (reviews/s832-high.md #3)
- `src/Dino/DinoReader.App/ArrivingCover.cs:218` the zero-size face applies on Android and Windows too, with no screenshot of a dark cover after batch 3 (reviews/s832-high.md #4)
- `docs/plan/slices/832-dino-covers-voiceover-and-cut-pictures.md:14` the Evidence paragraph's "no cause visible in code" was stale; reworded in the docs pass (reviews/s832-high.md #5)
- Not from a review: pink slivers at the back cover stage corners, seen on the iOS simulator and not compared with main.
- Not from a review: the back cover card covers part of the wolf's face and the pigs' heads, and the Farsi author name wraps over two lines.
- src/Dino/DinoReader.App/Books/BookList.cs:192 `_current` and `_readLanguages` are set one after the other, so one redraw can judge a new list against the old languages (reviews/s832b-high.md #2)
- src/Dino/DinoReader.App/Books/BookList.cs:267 `ReadState()` sits in the `try` of `LoadOnce`, so an unreadable state table alone would drop good rows (reviews/s832b-high.md #3)
- src/Dino/DinoReader.App/Books/BookList.cs:152 the legacy `ReplaceAsync` clears the languages in memory only, so a restart reads the old `list_state` again (reviews/s832b-high.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:384 no test holds the `listRead` wiring beyond a source check in `BookListTests` (reviews/s832b-high.md #5, reviews/s832b-medium.md #3)
- src/Dino/DinoReader.App/StoreClient.cs:541 a failed extra read reports the whole listing Offline although the first read succeeded (reviews/s832b-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:539 the extra read is a full sync run with its own `book_list_sync` report, so one screen load counts two reads (reviews/s832b-medium.md #2)

### Slice 831: Dino: the Store price notice and the author and book pages behave
- `src/Dino/DinoReader.App/Store/KeyboardTap.cs:26` `Make` can wire the same native element twice (reviews/s831-high.md #3)
- `src/Dino/DinoReader.App/Store/KeyboardTap.cs:50` `Ring` puts back a hard-coded resting look (reviews/s831-high.md #4)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:159` the kept place is a list index, so a changed list can land on another book (reviews/s831-high.md #6)
- `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs:133` stray blank line at the end of `RedrawSearchPages` (reviews/s831-high.md #7)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:115` the author-list retry runs all 10 tries when the list never reports the asked index (reviews/s831-medium.md #1)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:97` `_authorFirstIndex` is 0 until a Scrolled event arrives after a restore (reviews/s831-medium.md #2)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:107` the retry chains have no generation token (reviews/s831-medium.md #3)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:74` the book-page restore scrolls even if the user has scrolled meanwhile (reviews/s831-medium.md #4)
- `src/Dino/DinoReader.App/Store/StorePage.Author.cs:66` no fallback signal when a restore gives up after 10 tries (reviews/s831-medium.md #5)
- `tests/Dino/DinoReader.Tests/BookPageNewerAppTests.cs:17` the new test covers only one of the Plus-offering states (reviews/s831-high-2.md #1)
- `tests/Dino/DinoReader.Tests/AuthorPagesPlaceTests.cs:1` no test that `Back` and `Open` keep the place of the page under (reviews/s831-high-2.md #2)

### Slice 829: Dino: Dino Plus, the trial reminder and "Rate Dino" say and do the right thing
- src/Dino/DinoReader.App/StorePage.xaml.cs:853 The comment says an Ended card shows no trial and the sheet starts none, which A1 made untrue for a trial-eligible answer; the `FakePurchases.cs:127` comment needs the same rewording, and a buy from an Ended record has not been confirmed on a device to start the promised trial (reviews/s829-high.md #2)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:485 The date row's caption is found as the first `Label` child, so it depends on the XAML child order (a named caption label would be safer); the next line has a spacing typo, `Text =sheet` (reviews/s829-high.md #3)
- tests/Dino/DinoReader.Tests/TrialReminderTests.cs:238 The B1, B2, B4 and C1 tests match source text and regexes, not behaviour (reviews/s829-high.md #4)
- src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs:226 After a failed schedule the saved set is dropped whenever nothing is pending, also for a first-time set or a reminder that already fired, not only for a move (reviews/s829-high.md #5)
- src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder.resx:8 The trial notice says to cancel before the payment date, while the Dino Plus page terms (`DinoPlus.resx`) say at least 24 hours before the trial ends (device run 2027-01-02)
- tests/Dino/DinoReader.Tests/PurchasesHookPlanTrialAnswerTests.cs:13 The test checks source text, not behaviour: it would pass if the method set `TrialAvailable` to true (reviews/s829d-medium.md #1)
- src/Dino/DinoReader.App/Purchases/BookPurchases.cs:78 `ForgetTrialAnswerForTest` writes `_snapshot` outside the read gate, so a read still running from the earlier store could re-apply the old answer; Debug test hook only (reviews/s829d-medium.md #2)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs:92 The trial answer is also cleared when the hook switches the pretend store off, so the real store's answer is gone until its next read; Debug flows only (reviews/s829d-medium.md #3)

### Slice 814: Dino: a book opens on its cover, the buttons turn whole pages, and it ends on its back cover
- src/Dino/DinoReader.App/Reading/ReadingPage.Covers.cs:306 Next on the last page while playing counts the book as finished; the owner's call (reviews/s814-high.md #1)
- src/Dino/DinoReader.App/Reading/ReadingSession.Lines.cs:165 an ending-only or silent-beat read counts as a new `read_started` (reviews/s814-high.md #2)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Motion.cs:41 missing space before `$` in the turn-page test hook's log call (reviews/s814-high.md #3)

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part A)

- src/Dino/DinoReader.Core/DeviceUnlock.cs:133 Android errors 5 (cancelled by the system) and 3 (timeout) map to `Error`, while Apple's system cancel maps to `Cancelled` (reviews/826a-high.md #4)
- src/Dino/DinoReader.App/Platforms/iOS/DeviceUnlock.ios.cs:67 the change stamps from iOS 18 and before are compared as plain text, so an upgrade may give one false "changed" (reviews/826a-high.md #5)
- src/Dino/DinoReader.App/Platforms/iOS/DeviceUnlock.ios.cs:47 the access control is created before the no-phone-code check (reviews/826a-high.md #6)
- src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs:60 the texts of the phone's own boxes are hard-coded English on all three systems; a later part that shows them must pass resx text in (reviews/826a-high.md #7)
- src/Dino/DinoReader.App/Platforms/iOS/Info.plist:121 the Face ID key sits between the microphone comment and its key (reviews/826a-high.md #8)
- src/Dino/DinoReader.Core/FakeDeviceUnlock.cs:71 the fake in mode `changed` keeps answering "changed" after trust (reviews/826a-high.md #9)
- tests/Dino/DinoReader.Tests/DeviceUnlockRulesTests.cs:177 A3 is tested with a guard written in the test, not on the service; the Info.plist test finds the repo by six `..` steps (reviews/826a-high.md #11)
- src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs:108 `StartPrompt` catches only `Java.Lang.Exception` (reviews/826a-medium.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs:28 a Hello ask with no app window returns `Error` and writes no trace line (reviews/826a-check-hello.md #1)
- src/Dino/DinoReader.Core/DeviceUnlock.cs:196 any explorer window except a folder window counts as the desktop, so Dino can take the front from one (reviews/826a-check-front.md #1)
- src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs:107 a front window destroyed during the check reads as another app, so the refocus gives up with no trace line (reviews/826a-check-front.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs:41 the answer is held until the refocus loop ends, up to about 2 s with nothing shown (reviews/826a-check-front.md #3)
- src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs:47 `BringBackToFrontAsync` is 33 lines, over the 30 limit (reviews/826a-check-front.md #4)

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part B)

- `src/Dino/DinoReader.Core/Passcode.cs:188` `ClearAsync`, the try clear and `RecordRightAsync` drop the erase result; fix when part E builds reset (reviews/s826b-medium.md #2)
- `src/Dino/DinoReader.Core/Passcode.cs:174` `ExistsAsync` is true for damaged text; part D decides (reviews/s826b-high.md #5)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:77` no lock on the try count; part D, before a caller exists (reviews/s826b-high.md #7)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:103` the boot clock can stretch a wait up to 30 s after a restart (reviews/s826b-high.md #6)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs:3` unused `using` (reviews/s826b-medium-3.md #1)
- `tools/desktop-vm/checks/dino-passcode.ps1:271` the digit scan matches the 4 digits anywhere in the trace (reviews/s826b-medium-2.md #1)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs:62` a repeated key in a `passcode.request` throws; only a hand-written file can (reviews/s826b-medium-2.md #3)
- `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs:146` the foot buttons may sit higher than on the PassMake board (reviews/s826b-high.md #8)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs` a number key speaks its own digit to a screen reader when focused (reviews/s826b-high.md #9)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:97` a right try writes, removes and reads back even with no tries saved (reviews/s826b-medium.md #3)
- `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs:100` Back counts `left` before the close is known to work (reviews/s826b-medium.md #4)
- `tests/Dino/DinoReader.Tests/PasscodeUsageTests.cs:66` the page test reads source text, not behaviour (reviews/s826b-medium.md #5)
- `tools/emulator/screenshot-frames.json:241` the `mock` text differs in form from neighbouring rows (reviews/s826b-high-2.md #2)
- `tools/emulator/screenshot-frames.json:242` the Farsi shot points at the English PassMake frame with the setup step bar (reviews/s826b-high-2.md #3)
- `tools/emulator/screenshot-frames.json:241` the shot names say `ios` though the flow also runs on Android (reviews/s826b-high-2.md #4)
- `tools/desktop-vm/checks/dino-passcode.ps1:274` a failed step does not clear the passcode or restore English (reviews/s826b-medium-2.md #2)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs:51` `passcode-clear` and `passcode-state` return before they finish (reviews/s826b-medium-2.md #4)
- `tests/Dino/DinoReader.Tests/PasscodeRequestSourceTests.cs` the tests only search source text (reviews/s826b-medium-2.md #5, reviews/s826b-medium-3.md #4)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs` the stock `Button` keys were not compared with the board at review time (reviews/s826b-medium-3.md #2)
- `tools/desktop-vm/checks/dino-passcode.ps1:92` an empty trace file counts as 1 line (reviews/s826b-medium-3.md #3)
- `tools/desktop-vm/checks/dino-passcode.ps1:157` `Unlock-Shelf` taps `ReadingBack` first (reviews/s826b-medium-4.md #1)
- `tools/desktop-vm/checks/dino-passcode.ps1:161` no screenshot when the retry fails (reviews/s826b-medium-4.md #2)
- `tests/Dino/DinoReader.Tests/PasscodeRequestSourceTests.cs:34` the subtitle check reads a fixed 200 characters (reviews/s826b-medium-4.md #3)

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part C)

- src/Dino/DinoReader.App/GrownUpMode.cs:31 `Enter()` begins a new unlock even when the visit was already open (reviews/s826c-high.md #2)
- src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:22 `TryTake(NotifyAsk)` takes the unlock's place before `RunUnlockStepsAsync` checks `_notifyAskOpen` or waits for a free shelf, so a rapid lock and unlock can show nothing until the next unlock (reviews/s826c-high.md #3)
- tests/Dino/DinoReader.Tests/UnlockQueueWiringTests.cs:12 item C3 is checked only by matching source text (reviews/s826c-high.md #4)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:154 `IsScheduleDue()` copies the `_forced` and `Schedule.ShouldShow` rule from `IsDue()` (reviews/s826c-high.md #5)
- .maestro/dino/notify-ask-unlock.yaml:2 C4 is ticked but the four flows only got a comment line, no step changed (reviews/s826c-high.md #6)
- src/Dino/DinoReader.App/UnlockQueueHost.cs:26 `GalleryShowing` reads the first window, not the window the gallery is in (reviews/s826c-medium.md #1)
- tests/Dino/DinoReader.Tests/UnlockQueueWiringTests.cs:36 the new test only matches two source strings and runs no behaviour (reviews/s826c-medium.md #2)
- src/Dino/DinoReader.App/UnlockQueueHost.cs:25 `GalleryShowing` is public with no caller outside `NotifyAskReady` (reviews/s826c-medium.md #3)

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part D)

- `src/Dino/DinoReader.App/Lock/PasscodePad.cs:2` `using DinoReader.Core;` is there twice, a CS0105 warning on every build (reviews/826d-high.md #4)
- `src/Dino/DinoReader.App/Lock/PasscodeEnterView.cs:11` D3 asks for the Enter key cap and the passcode pad has none; recorded under *Changed while building* (reviews/826d-high.md #5)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:294` a phone box that never answers keeps the visit guard, so leaving the app would not lock it; only the pretend "waits" box produces it (reviews/826d-medium.md #1)
- `src/Dino/DinoReader.Core/LockFlow.cs:156` during a lockout on a phone with a code the lock gives no reason of its own (reviews/826d-medium.md #2)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:390` a locked-out or interrupted "Forgot the passcode?" box is counted `passcode_forgot` `cancelled`; the catalogue row now says so (reviews/826d-medium.md #3)
- `src/Dino/DinoReader.Core/DeviceUnlock.cs:180` Windows `DeviceBusy` counts as a box that cannot be shown, so the sum is offered (reviews/826d-medium.md #4)
- `src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs:102` an ask that starts after the activity saved its state answers Error, which on the phone-code screen offers the sum (reviews/826d-medium.md #5)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:174` a rebuild of the way buttons (a window resize mid-entry) keeps `_focusWalked`, so Enter may press a button on Windows (reviews/826d-device.md #1)
- `src/Dino/DinoReader.App/App.xaml.cs:758` closing on leave waits for the lock's push before popping the grown-up pages; kids' mode is already left (reviews/826d-device.md #2)

### Slice 825: Dino: four test scripts that fail, or cannot run, with nothing wrong in the app

- `tools/emulator/start-warm.ps1:75` a healthy but slow resume loses the saved state after one 20 s wait; the comment on line 66 is stale (`reviews/s825-high.md` #3)
- `.github/scripts/ios-sim-flows.mjs:15` an `# android-only:` marker with no reason takes the next line as its reason; `RUN_ALONE` has the same flaw (`reviews/s825-high.md` #4)
- `.maestro/dino/helpers/hold-grown-up-gate.yaml:15` nothing waits for either ring id before the presses (`reviews/s825-high.md` #6)
- `.github/workflows/tools-selftests.yml:760` `tools/desktop-vm/test-check-groups.ps1` has no workflow step (`reviews/s825-medium.md` #1)
- `tools/desktop-vm/Invoke-DesktopTest.ps1:126` the group loop builds the package before the free-memory check (`reviews/s825-medium.md` #2)
- `tools/desktop-vm/_groups.ps1:54` an empty or drive-root `-CopyOut` gives a root-relative sub-folder (`reviews/s825-medium.md` #3)
- `tools/desktop-vm/checks/dino-record.ps1:200` `back-to-shelf` passes when the sheet reopens later than 5 s (`reviews/s825-medium2.md` #2)
- `tools/desktop-vm/checks/dino-gate.ps1:7`, `dino-keyboard.ps1:9` header comments describe the old check order (`reviews/s825-medium2.md` #3)
- `tools/desktop-vm/checks/dino-onboarding-keys.ps1:134` focus lost in the 300 ms settle fails with no retry (`reviews/s825-medium3.md` #1)
- `tools/desktop-vm/checks/dino-onboarding-keys.ps1:132` a `SetFocus` that throws ends the wait with the raw .NET message (`reviews/s825-medium3.md` #2)
- `tools/desktop-vm/checks/dino-onboarding-keys.ps1:162` and line 94 still set the focus without checking it (`reviews/s825-medium3.md` #3)
- `tools/desktop-vm/checks/dino-desktop-polish.ps1:254` the wait after Back can pass before the pop settles, so the lock tap may be dropped (`reviews/s825-medium4.md` #1)
- `tools/desktop-vm/checks/dino-desktop-polish.ps1:240` the failure message is untrue when the shelf locks just after the 10 s (`reviews/s825-medium4.md` #2)

### Slice 823: Dino: Back on the Sonos link screen does not go back to the Sonos app

- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:589 `SonosLinkPage.Load` never clears `_tripHost` when a later link finds no Plus trip; reaching it needs a second link while the page reopened after a Plus trip is still open, so Back could answer an old Sonos activity. Fix: clear `_tripHost` in `Load` when `SonosPlusTrip.Take` returns null. (reviews/s823-high.md #1)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:603 If `SetCancelled` or `Finish` throws, the catch only leaves the page and counts nothing, so Sonos keeps waiting. A live, not finishing activity does not normally throw. Option: retry `Finish` there or count `ResultFailed`. (reviews/s823-high.md #2)
- tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs:360 The new tests read the source (order of calls), like the Slice 766 ones; the emulator run with `sonos-caller` is the real check and is done (see Verified in the slice file). (reviews/s823-high.md #3)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:623 Back while a connect runs (`_connecting`) keeps today's behaviour on purpose. (reviews/s823-high.md #4)

### Slice 818: Dino: on Windows the grown-up gate draws the Enter key empty in Persian

- src/Dino/DinoReader.App/CaptionHint.cs:89 The screen-reader name is a `SemanticProperties.Description` on a plain `ContentView` with all children out of the tree; the VM's UIA lookup finds the sentence, Narrator is not checked (reviews/s818-high.md #4)
- src/Dino/DinoReader.App/CaptionHint.cs:33 `FontSize` and `TextColor` have no change handler; XAML sets them before the first caption (reviews/s818-high.md #5)
- src/Dino/DinoReader.App/CaptionHint.cs:129 The key cap's Label is rebuilt after `DinoFonts.ApplyBoldTree` ran once in the `GatePage` constructor, so it may miss the app's bold face (reviews/s818-high.md #6)
- src/Dino/DinoReader.App/CaptionHint.cs:67 `Rebuild` rebuilds its children on each call, also from the `LineHeight` setter before any caption is set (reviews/s818-high.md #7)
- src/Dino/DinoReader.App/CaptionHint.cs:95 A run with one touching piece loses its gap on both sides, so a real space before the key is halved; shows only in Korean (reviews/s818-medium.md #1)
- src/Dino/DinoReader.Core/GateKeypad.cs:86 Hangul counts as unspaced though Korean uses spaces, so a particle can wrap alone after the key (reviews/s818-medium.md #2)
- tests/Dino/DinoReader.Tests/GateKeypadTests.cs:106 No test for a space on one side of the key and a touching letter on the other, a Korean particle, or the right-to-left piece order inside a run (reviews/s818-medium.md #3)
- src/Dino/DinoReader.Core/GateKeypad.cs:86 The Han/kana range misses halfwidth katakana and the supplementary planes; no shipped string reaches it (reviews/s818-medium.md #4)
- tools/desktop-vm/checks/dino-gate-languages.ps1:274 A failing run leaves the app in Persian or Arabic (reviews/s818-vmcheck-high.md #1)

### Slice 827: Dino: a "Rate Dino" row in Settings

- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 the card is stopped before the lock is checked, so a tap as the lock closes stops it without the store opening (reviews/s827-medium.md #3)
- tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs:13 tests check source text order, not behaviour (reviews/s827-medium.md #4)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 `UiUsage.Tap`, `Schedule.OnRate()` and `GetService` run outside the try/catch (reviews/s827-medium-2.md #3)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 the tap is counted and the card stopped before the grown-up mode is checked (reviews/s827-medium-2.md #4)
- tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs:42 no test runs the Cancel or timeout path (reviews/s827-medium-2.md #5)
- src/Dino/DinoReader.Core/UiUsage.cs:169 `RateDino` splits the three rate-popup constants, and the `All` list repeats the order (reviews/s827-medium-2.md #6)
- .maestro/dino/ios-settings-rate-row-fa.yaml:7 with both rate-row flows in one batch, the English flow's log lines satisfy the Persian markers (reviews/s827-medium-3.md #1)
- .maestro/dino/ios-settings-rate-row.yaml:2 the header still says "Built, not yet run." although both flows passed on the simulator; same in ios-settings-rate-row-fa.yaml (reviews/s827-medium-3.md #2)
- tools/emulator/screenshot-frames.json:240 the array's closing `]` was moved onto the last `preview-chip-uk` row (reviews/s827-medium-3.md #3)

### Slice 821: Dino: the side menu's words are cut

- `src/Dino/DinoReader.Core/LabelFit.cs:50` Hiding the hint is counted as freeing the column gap too, so the first pass can size for a room one gap too wide (`reviews/s821-high-3.md` #3, `reviews/s821-high-2.md` #6, `reviews/s821-medium-3.md` #3)
- `src/Dino/DinoReader.App/CornerTabs.cs:230` The `IsCurrent(i, _roots[i])` guard is always true, so a replaced build's label or hint is not dropped (`reviews/s821-high-3.md` #5, `reviews/s821-medium-2.md` #2)
- `tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:13` The wiring tests only check that a string is in the source file (`reviews/s821-high.md` #6, `reviews/s821-medium-3.md` #4, `reviews/s821-high-2.md` #7)
- `src/Dino/DinoReader.Core/LabelFit.cs:60` A name with no spaces (Japanese, Chinese) counts as one word, so it shrinks instead of wrapping (`reviews/s821-medium-2.md` #1, `reviews/s821-high-2.md` #3)
- `src/Dino/DinoReader.Core/FoldLayout.cs:169` The summary says the tour takes the menu's width from this rule; the tour uses its own (`reviews/s821-medium.md` #4)
- `src/Dino/DinoReader.App/CornerTabs.cs:206` A hidden hint keeps its remembered width until the menu is rebuilt (`reviews/s821-high-2.md` #5)
- `src/Dino/DinoReader.App/CornerTabs.cs:178` A fit with a size not yet known puts a shrunk label back to full size (`reviews/s821-high-2.md` #2)
- `src/Dino/DinoReader.App/CornerTabs.cs:147` The fit runs on every root size change, with a measure and two font writes per row (`reviews/s821-high-2.md` #8)
- `src/Dino/DinoReader.App/CornerTabs.cs:220` With the hint drawn, the row's tooltip only repeats its visible word (`reviews/s821-medium-4.md` #2)

### Slice 824: Dino: on a two-screen phone the "prices did not load" message lies across the fold

- `StorePaneRulesTests.cs:564`: the test matches source text and its `"} #endif"` assertion proves little; it is the repo's usual source-scan style, a test-quality nit only.
- The test writes its expected text as `"#" + "if DEBUG ..."` because `WindowsOnlyTestsGuardTests` treats a test file holding the literal marker as having a Debug-only case; this file has none.

### Slice 822: Dino: the page is empty for a moment when switching to picture only

- `src/Dino/DinoReader.App/ReadingSurface.cs:426` The mode-change mark stays set when the new layout's compose fails, so the next rotation before any successful layout may hold its old page for at most 300 ms; the fix would be `_pageSwap.ModeChangeDrawn()` in the `else` branch of `LayoutOnceAsync` (`reviews/s822-high.md` #2, `reviews/s822-medium.md` #1)
- `src/Dino/DinoReader.Core/PageSwap.cs:77` The `Begin` summary does not describe the new `oldOnScreen` parameter (default true) (`reviews/s822-medium.md` #2)
- Seen on the S21: on 2 of 3 returns to Picture + text the text card first draws 10 to 18 px low and moves up after 25 to 34 ms. Not compared with the old build, so it is not known whether it was there before (device check, 2027-01-02)
- Seen on the S21: on a quick double tap the first tap's view showed for about 42 ms with the other button already highlighted (device check, 2027-01-02)

### Slice 820: Dino: the free preview label breaks into two lines on a phone

- The phone flow can fail at random when its Pause tap misses and the silent preview ends just before the chip check: the end sheet then covers the chip (not seen happening).
- The duo (two-pane) preview still subtracts the back button's width, which has moved out of the header: the chip may shrink a little early, never clipped.
- The size floor (6) still clips if nothing fits; an exact fit has no margin beyond the 2% kept in `PreviewChipFit`.
- The words are measured per page text, so the size can differ between pages; a change of only the system font scale is not re-measured until the text is rendered again.
- Five anonymous size handlers are not removed when the page goes (they live as long as the page).
- A change of only `Header.Margin` or `Transport.Margin` fires no SizeChanged, so the fit does not rerun (no path changes only a margin).
- A fill header may read a stale `Header.Width` for one pass when the layout goes from floating to fill; it corrects itself.

### Slice 819: Dino: on Windows the app can crash with "Window was already deactivated"

- `App.xaml.cs:707`: a deferred Resumed subscriber could run after a Stopped that came in between (no path reaches it); `window.Handler is not null` stays true after Stopped.
- `App.xaml.cs:150`: the subscribers of `CrashReporter`, `AppTrace`, `ScreenAwakeAndWindow`, `OnboardingListenPage` and `NewBooksPushCard` still run inside the activation; the reviewer read each and found no path to the network check, so the VM run (item 1) shows whether the crash is gone.
- `App.xaml.cs:707`: the return value of `Dispatcher.Dispatch` is dropped (false only when the window is closing).
- `AfterActivationTests.cs`: no test that every `window.Resumed +=` in `App.xaml.cs` goes through `ResumedWork`.
- The slice 819 file: item 2 is reworded and the VM run is done; the Touches line still lists `DinoKeyboard.cs`, `Platforms/Windows/App.xaml.cs` and `dino-gate.ps1`, none of which changed.
- `dino-gate-focus.ps1:178`: no crash check after `Close-Gate`, and nothing at the end proves Dino still answers.
- `dino-gate-focus.ps1:176`: nothing looks for the gate question after the rounds.
- `dino-gate-focus.ps1:182`: Narrator is checked once at its start, not again.
- `dino-gate-focus.ps1:147`: a fast round counts from what `SetForegroundWindow` returns; the window in front is not read.
- `dino-gate-focus.ps1:179`: `Stop-Narrator` runs after `Close-Gate`, so a blocked app can leave Narrator on with `-KeepRunning`.
- `dino-gate-focus.ps1:174`: `Save-Shot` can throw and hide the real failure message.
- `dino-gate-focus.ps1:53` and `:151`: the fixed waits have no `# fixed-wait:` marker.

### Slice 816: Dino: the server-error alarm ignores Sonos's expected answers

- `worker/api-timing.test.mjs:381` the `index.ts` wiring is also pinned by two source-text regexes, so a reformat of `serveSonos` fails the test with no behaviour change (`reviews/s816-medium.md` #1)

### Slice 813: Dino: an alarm when people get no sound, a fallback or a crash

- `worker/crashes.test.mjs:404` no test for `unclean_followup`, a throwing `waitUntil`, or a send that never answers (`reviews/s813-high.md` #6)

### Slice 810: Dino: sideways, the free preview's buttons never cover the first line

- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:260` the chip's position used for the overlap test is approximate (padding counted on the right, header top padding and playlist row left out at the bottom) (`reviews/s810-high.md` #4)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:249` each rotation or first layout lays the pages out twice, which may flash (`reviews/s810-high.md` #5)
- `tests/Dino/DinoReader.Tests/ReadingLayoutCardRoomTests.cs:109` three tests assert nothing about the rule, and `ButtonRoom`'s own logic is untested (`reviews/s810-high.md` #6)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:162` the "Text only" inset uses the fixed 44 dp height, never the control's measured one (`reviews/s810-medium.md` #1)
- `src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:254` in "Text only" the chip's real bottom is not measured; only the fixed 40 dp top inset clears it (`reviews/s810-medium.md` #2)
- `.maestro/dino/ios-preview-sideways.yaml:74` the Farsi screenshot does not wait for the language switch to finish (`reviews/s810-flow.md` #1)
- `.maestro/dino/ios-preview-sideways.yaml:10` leaves Farsi state on the simulator for later flows in the same batch, with no run-alone mark (`reviews/s810-flow.md` #2)

### Slice 806: Dino: every app version you still allow keeps the newest books, sounds and previews it can read

- `worker/stories.ts:1394` `serveAudio` answers 404 for a language the newest `meta.json` dropped, even if an older edition holds it (`reviews/s806a-high.md` #4)
- `worker/stories.ts:1206` `sameFiles` compares versions only (`reviews/s806a-high.md` #7)
- `worker/stories.ts:852` every book update re-reads all edition files (`reviews/s806a-high.md` #8)
- `worker/api-timing.ts:162` `api_requests` rows now carry the book id, while `docs/analytics/ninjalog-queries.md` and the header comment of `worker/api-timing.ts` still say no book id; `worker/CLAUDE.md` already names the `book` field (`reviews/s806a-high.md` #9)
- `.github/scripts/compare-live-store.mjs:60` the slice comment is placed before the statement's `;` (`reviews/s806a-medium-2.md` #1)
- `.github/scripts/check-hidden-packs.mjs:214` a book with editions is relaxed even when no edition covers today's `meta.json` (reviews/s806a-fill-high.md #2)
- `.github/scripts/older-editions.mjs:158` an older state's package version comes from `book.json`, so it could pair that package with sounds of another build (reviews/s806a-fill-high.md #3)
- `.github/scripts/older-editions.mjs:187` `sameFiles` compares the whole audio records, so today's own commit can stay as a candidate (reviews/s806a-fill-high.md #4)
- `.github/scripts/older-editions.mjs:81` the bucket listing never reads `is_truncated` and its `fetch` has no timeout (reviews/s806a-fill-high.md #5)
- `.github/scripts/check-hidden-packs.mjs:237` one wrangler process per edition file, one after another (reviews/s806a-fill-high.md #6)
- `.github/scripts/fill-editions.mjs:69` `paid` is `access === 'paid'`, while the publisher's rule is "anything but free" (reviews/s806a-fill-high.md #7)
- `.github/scripts/older-editions.mjs:103` readers added by the reader verdict are not in the committed record, so a gap can be reported where a working copy exists (reviews/s806a-fill-high.md #8)
- `.github/scripts/older-editions.mjs:207` a book with one edition file from a normal publish never gets its older editions (reviews/s806a-fill-medium.md #3)
- `.github/scripts/older-editions.test.mjs:143` the integration test of an older id below an existing edition is now a direct `olderIds` assertion; the early-return and order cases the finding also named were added in `395b0438f` (reviews/s806a-fill-medium.md #4)
- src/Dino/DinoReader.Core/BookPagePlan.cs:104 Buy is held still for a lapsed or unbought book already on the shelf (reviews/s806d-high.md #2)
- src/Dino/DinoReader.Core/BookPagePlan.cs:133 The Dino Plus button stays live on a book only a newer app reads, asked under Waiting on the user (reviews/s806d-high.md #3)
- src/Dino/DinoReader.App/Store/StorePage.Search.cs:317 A Store search result shows the cover with no update words (reviews/s806d-high.md #5)
- src/Dino/DinoReader.App/Store/StoreCardView.cs:82 A card counts as shown when loaded, not when scrolled into view (reviews/s806d-high.md #6)
- src/Dino/DinoReader.App/StoreClient.ReaderSchema.cs:83 Only the first caller after an update drops what it planned from the old list (reviews/s806d-high.md #8)
- src/Dino/DinoReader.App/StorePage.xaml.cs:2049 Restore purchases can end with no message when the only book to fetch needs a newer app (reviews/s806d-high.md #9)
- src/Dino/DinoReader.App/Store/StorePage.NeedsUpdate.cs:156 The tappable words are a Label with a gesture, not a button (reviews/s806d-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.Preview.cs:152 A preview opened from the kept copy fetches no sound until it is closed (reviews/s806d-medium.md #1)
- src/Dino/DinoReader.App/Store/StorePage.Preview.cs:58 A kept preview can open silent offline although another language's sound is kept (reviews/s806d-medium.md #2)
- site/dino/privacy.html:87 A space is lost: "from fixed lists);whether" (reviews/s806d-privacy-medium.md #1)

### Slice 805: Dino: the shelf holds only the books the family got, every other book lives in the Store

- src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs:28 dead code `ListIsHiddenOrTest`, also `ShelfTileSync.Append`/`ReplaceAt` and `SavedListMemory.RunIfCurrent` (PR #2977 cloud review #4)
- src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs:261 stale comments here (`JustBoughtBooks`), in `StoreClient.cs:129` (sweep) and in `SavedListMemory.cs:88` (PR #2977 cloud review #5)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:13 the preference `dino.shelf.ever` is never removed from phones that ran 1.152.x (PR #2977 cloud review #6)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:957 the child's shelf shows one copy of a store id (PR #2977 cloud review #7)
- tests/Dino/DinoReader.Tests/ShelfBooksTests.cs no new test for a dark cover with the new shelf list (PR #2977 cloud review #6)
- .maestro/dino/shelf-new-books.yaml:57 the shelf assertion accepts either title, so it never proves a locked sold book stays hidden; the iOS twin too (PR #2977 cloud review #8)
- src/Dino/DinoReader.App/NewBooks/NewBooksHandOff.cs:36 `BookPageHandOff` is dead: `Set` has no caller (reviews/805-medium.md #1)
- tests/Dino/DinoReader.Tests/ShelfBooksTests.cs:78 the guard would miss a new store-list read in `GalleryPage.xaml.cs` (reviews/805-medium.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:870 the `ShelfFreeForSwap(bool)` overload is unused beyond the parameterless one and its comment is stale (reviews/805-medium.md #3)
- src/Dino/DinoReader.App/Resources/Strings/AppResources.Preview.cs:16 `Preview_Unavailable` is no longer shown (reviews/805-medium.md #4)
- tests/Dino/DinoReader.Tests/FirstBookSwitchTests.cs:233 `SlowLinkWatch_LeavesAFastDownloadAlone` failed once and passed on the unchanged rerun; its 40 ms watch with 250 ms real time is probably load-sensitive (inferred)

### Slice 809: Dino: a sound word the voice gets wrong comes from a kept recording, never from the voice

- tools/dino/premade-audio/kept_words.py:224 the loudness reference for a line that is only the word depends on what the folder holds at build time, and the plan tag does not include it, so a later render never rebuilds the clip (reviews/s809-high.md #2)
- tools/dino/premade-audio/kept_words.py:121 a one-letter piece (a lone «و») is sent to Gemini as its own clip; if it comes back silent the line cannot be built (reviews/s809-high.md #3)
- tools/dino/premade-audio/kept_words.py:106 a ZWNJ suffix on a recorded word is cut off and voiced as a separate clip, with a hard seam (reviews/s809-high.md #4)
- tools/dino/premade-audio/batch.py:420 piece clips in no manifest are counted in `summary.rendered` and `summary.cached`, so `unit.changed` can read true when nothing was recorded (reviews/s809-high.md #5)
- tools/dino/premade-audio/kept_words.py:250 `report` names the wrong sound source for a sung line whose song clip is present (reviews/s809-high.md #6)
- tools/dino/premade-audio/kept_words.py:184 a cast `say` that keeps one recorded word and hides a second in a third spelling does not stop the run (reviews/s809-high.md #7)
- tools/dino/premade-audio/README.md:74 the list entry is still described without `recordings`; the Touches line undercounts `kept_words.py` and lists the unchanged `run_common.py` (reviews/s809-high.md #8)
- tools/dino/premade-audio/kept_words.py:193 under `--format wav` an accepted clip never matches, so the line is rendered again and its old clip dropped (reviews/s809-high.md #9)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:137 a kept clip skips the say check also for listed words with no kept recording in its voice (reviews/s809-medium.md #1)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:137 both checks trust the `-kept-` mark of the variant alone, so a wrongly labelled voice take would pass (reviews/s809-medium.md #2)
- tests/Dino/DinoReader.Tests/SayWordsTests.cs:123 the new theory covers only the allow path (reviews/s809-medium.md #3)
- tools/dino/DinoReader.BookBuilder/SayWords.cs:77 the `Problems` summary does not say that kept clips are not judged (reviews/s809-medium.md #4)

### Slice 800: Dino: rewording a shared spoken line uploads only the sound packs whose clips changed

- `.github/scripts/check-schema-packs.mjs:74` the retry also repeats failures that cannot heal (reviews/s800b-high.md #1)
- `.github/workflows/release-dino.yml:363` worst case 61 minutes against a 40 minute job limit when the list endpoint hangs (reviews/s800b-high.md #2)
- `.github/scripts/publish-store-books.mjs:1934` the merged older-reader list is not capped at 10 and its order can flip (reviews/s800b-high.md #3)
- `.github/scripts/publish-store-books.mjs:2028` `audio-cast.json` is parsed once per pack (reviews/s800b-high.md #4)

### Slice 808: Dino: a free preview always has its pictures

- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs:348` no test runs `PictureNeeds`, the builder's list the publish pull rests on (reviews/s808-high.md #2)
- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs:350` for Good Enough the list is worked out differently from the build; harmless for the shipped book (reviews/s808-high.md #3)
- `tools/dino/DinoReader.BookBuilder/PreviewPack.cs:270` two comments still say only clips are printed and pulled, also at `publish-store-books.mjs:2324-2325` (reviews/s808-high.md #4)

### Slice 802: Dino: on an iPad the Japanese text card cuts its last line, with room left in the card

- `src/Dino/DinoReader.App/ReadingSurface.cs:909` the Android boundary shift makes the measured line pitch of the Duo preview short by 2/(n-1) dp (reviews/802-high.md #2)
- `src/Dino/DinoReader.Core/TextLines.cs:55` equal spreading assumes the copy has the label's line count and all lines are equally tall (reviews/802-high.md #3)
- `src/Dino/DinoReader.Core/TextLines.cs:83` no test takes the Hindi fix through the card height or scroll rules or the Android reader (reviews/802-high.md #4)
- `.maestro/dino/ios-text-card-sideways.yaml:110` the app language is reset to English as a last step, not in `onFlowComplete` (reviews/802-high.md #6)
- `src/Dino/DinoReader.App/AndroidTextLineSource.cs:62` the `moved=2` proof is read from line 0 only (reviews/802-check-2.md #1)
- `src/Dino/DinoReader.Core/TextLines.cs:91` line 0's top font padding counts as line-spacing blank (reviews/802-check-2.md #2)
- `src/Dino/DinoReader.Core/TextLines.cs:86` every blank is measured against the last line (reviews/802-check-2.md #3)
- `.github/scripts/test-map-selftests.test.mjs:245` the cited reader line `test-contact-sheet.ps1:50` is wrong (line 45 reads `helpers/`), also in `.claude/test-map.json:284` (reviews/802-check-3.md #1)
- `tools/emulator/screenshot-frames.json:51` the four `${LANG_CODE}` rows always show NO SHOT on the contact sheet (reviews/802-check-3.md #2)
- `tools/emulator/screenshot-frames.json:55` the `ios-back-cover-en` row lost the space after its first comma (reviews/802-check-3.md #3)

### Slice 807: Dino: the grown-up lock asks a simpler sum, with an answer of 50 at most

- `tools/desktop-vm/checks/_lib.ps1:458` comments still use "27 + 48" as the gate's example, a sum the lock can no longer ask; also `tools/desktop-vm/checks/dino-gate.ps1:3`, both `hold-grown-up-gate` helpers (line 2), `AppResources.Gate.cs:16` and `:19`, `src/Dino/DinoReader.App/Testing/CLAUDE.md:28` (reviews/s807-medium.md #1)

### Slice 804: Dino: a free preview never loses its sound when a book gets new sound

- tools/dino/upload-store-story.ps1:142 the "nothing was sent" message is wrong once preview files went up (reviews/s804a-medium.md #1)
- .github/scripts/check-hidden-packs.mjs:204 the read-back passes when the list holds no paid book or its entries carry no `access` field; no shipped input does this (reviews/s804b-high.md #2)
- .github/scripts/publish-store-books.mjs:2355 every preview file is asked of the bucket twice per paid book per run (`ensurePreview`, then `assertPreviewInBucket`); costs run time, not correctness (reviews/s804b-high.md #3)
- .github/scripts/check-hidden-packs.test.mjs:309 the B1 wiring test and the B2 workflow test match source text, so neither runs the order of steps (reviews/s804b-high.md #4)
- src/Dino/DinoReader.App/Reading/SoundPackStatus.cs: if a book had no complete text table for the app language, a silent preview would be counted as `failed` under the book's own language, whose sound was never asked for; no shipped case is known (reviews/804c-high.md #2)
- src/Dino/DinoReader.App/Store/PreviewStore.cs: an installed preview sound that is damaged on the phone reads as having sound, so its silence is not counted; no shipped path to it is known (reviews/804c-check.md #1)

### Slice 777: Dino Plus: "The growing library" page, with real savings and a day-5 reminder

- `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:219` Windows plan prices carry no amount, so the badge, the per-month line and the comparison never show there (reviews/s777a-high.md #5)
- `.maestro/dino/dino-plus-page.yaml:122` the total check accepts either platform's total on both, and the book count check accepts any count (reviews/s777a-high.md #6)
- `.maestro/dino/subscription-renew.yaml:265` the check that no trial words show sees only what is on screen (reviews/s777a-high.md #8)
- `src/Dino/DinoReader.Core/PlusOffer.cs:170` a price with no decimals gets "." as the decimal mark unless it groups with "." (reviews/s777a-medium.md #1)
- `src/Dino/DinoReader.Core/PlusOffer.cs:184` with more than 8 books the tiles can show other books than the first 8 in shop order (reviews/s777a-medium-3.md #1)
- `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs:246` a tap during a refresh can lose the `opened` mark, so a later tap counts again (reviews/s777b-high.md #6)
- `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs:131` the exported boot receiver lets another app force a refresh, which only works the reminder out again (reviews/s777b-high.md #8)
- `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs:113` a reschedule that lands while the alarm's receiver starts is cancelled by `ClearFired`; the next app start sets it again (reviews/s777b-medium.md #1)
- `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs:242` the calm "could not be set" line is marked as told before it shows, so it can be lost when the Store page is not there yet (reviews/s777b-full-high.md #3)
- `tests/Dino/DinoReader.Tests/TrialReminderTests.cs:498` the test for the order of the pretend Worker answer cannot fail (reviews/s777b-full-high.md #5)
- `tests/Dino/DinoReader.Tests/TrialReminderTests.cs:96` the clock-change test never has the change between the trial's start and day 5 (reviews/s777b-full-high.md #6)
- `tests/Dino/DinoReader.Tests/TrialReminderTests.cs:291` the tests cover the once-per-trial rule of each `trial_reminder` detail, not the sending itself (reviews/s777b-full-high.md #7)
- `tests/Dino/DinoReader.Tests/TrialReminderTests.cs:107` the "due time not before the first payment" test never reaches that branch (reviews/s777b-full-high.md #8)
- `tests/Dino/DinoReader.Tests/TrialReminderTests.cs:359` the "no English left" check looks only at the body's opening words (reviews/s777b-full-high.md #9)
- `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs:148` with only the reminder's own channel switched off, the post is saved and later counted as `shown` though no notice appeared (reviews/s777b-full-fix-medium.md #2)
- `tools/phone/checks/trial-reminder-tap-closed.ps1:73` the "another start" step passes on an empty log; possible fix: wait for that start's plan line first (reviews/s777b-zone-fix-medium.md #2)
- `tools/phone/checks/_trial-reminder.ps1:186` a phone check out of its time budget cannot run its clean-up (reviews/s777b-device-high.md #1)
- `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs:123` the set-ahead hold is DEBUG only, so a VM check on the Release test package can fail falsely (reviews/s777b-device-high.md #2)
- `tools/desktop-vm/checks/_trial-reminder.ps1:137` the VM checks pass when the reminder shows before its time (reviews/s777b-device-high.md #3)
- `tools/desktop-vm/checks/_trial-reminder.ps1:32` trace lines are compared by time of day, so a run across midnight fails (reviews/s777b-device-high.md #4)
- `tools/desktop-vm/checks/_trial-reminder.ps1:216` the Plus page check may pass with a line out of view (reviews/s777b-device-fix-medium.md #1)
- `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs:40` with only the reminder's own notification channel switched off on Android, the alarm is still set and no notice appears (reviews/s777b-privacy-medium.md #2)
- `tools/phone/checks/trial-reminder-reboot-trial.ps1:42` the check passes on the plan's log line, before the alarm is set or removed; the alarm itself was read by hand in the last run and was right (reviews/s777b-trial-fix-medium.md #2)
- `tools/phone/test-phone-lib.ps1:787` a fixed 4 s wait in the set-phase log test can fail on a busy PC (reviews/s777b-trial-fix-medium.md #3)

### Slice 801: Dino: the audio pack language always matches the language the book opens in (parts A, B and C)

- `tools/dino/DinoReader.BookBuilder/CheckSchema.cs:76` a book that reader 1 cannot load would stop the whole publish job, and the PR check does not probe reader 1 (reviews/s801-high.md #1)
- `.github/scripts/publish-store-books.mjs:1972` a stale committed pack record would list older readers on a live zip that is never opened (reviews/s801-high.md #2)
- `.github/scripts/publish-store-books.mjs:1995` the refresh writes back the whole `meta.json` it read before the zip downloads (reviews/s801-high.md #3)
- `.github/scripts/publish-store-books.mjs:2031` `--refresh-readers` writes `meta.json` without the audio verdict (reviews/s801-high.md #4)
- `tools/dino/DinoReader.BookBuilder/CheckSchema.cs:65` the public CI log prints missed spoken lines, for reader 1 too (reviews/s801-high.md #7)
- `src/Dino/DinoReader.Core/BookDoorRecorded.cs:63` a store book wholly recorded in lines is drawn closed for a moment on the first ask of each launch and counted as arrived (reviews/s801-high-2.md #9)
- `src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs:230` the `book_closed` tap from a language change is not gated by `DemoReadCounting` (reviews/s801-high-2.md #10)
- `src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs:184` missing space in `Playlist draft =playlist ?? ...` (reviews/s801-medium-2.md #2)
- `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs:172` each whole percent of one pack redraws every dark cover and runs the whole door rule on the main thread (reviews/s801-medium-4.md #2)
- `src/Dino/DinoReader.App/ShelfAudioPacks.cs:588` a book asked for while a run is busy is not redrawn at the ask, so a tap on the cover body leaves the badge showing (reviews/s801-medium-5.md #1)
- `src/Dino/DinoReader.Core/BookDoor.cs:112` a failed book nobody asked for is drawn as coming while any run of its language reads the store list (reviews/s801-medium-5.md #2)
- `src/Dino/DinoReader.App/ShelfAudioPacks.cs:753` a retry can be dropped without a try (reviews/s801-medium-5.md #3)
- `.maestro/dino/reading-sound-failed-404.yaml:168` an iOS pass does not prove the hourly retry happened (reviews/s801-medium-6.md #1)
- `.maestro/dino/silent-piece-beat.yaml:90` an iOS pass does not prove the book was silent (reviews/s801-medium-6.md #2)
- `.maestro/dino/reading-sound-retry-on-open.yaml:186` the third open can itself start the retry the flow is testing (reviews/s801-medium-6.md #3)
- `.github/workflows/dinoreader-ios-sim.yml:1032` the 600-line tail now also takes every `[AudioPack]` and fallback line (reviews/s801-medium-6.md #4)
- `tools/desktop-vm/checks/dino-store-shots.ps1:684` `Save-LanguageShots` opens the book in `es` and `ja` and meets a closed door without those packs (Slice 801, *Found, not fixed*)
- .github/scripts/check-hidden-packs.mjs:23 only three-part `minVersion` values are read; the Worker accepts 2 to 4, so such a value stops the run (reviews/s801c-high.md #2)
- .github/scripts/check-hidden-packs.mjs:184 an empty book list or empty live list is not refused, so the check can pass with nothing checked (reviews/s801c-high.md #3)
- .github/scripts/check-hidden-packs.test.mjs:120 the "cannot be read" test stops at the verdict and never reaches the fetch (reviews/s801c-high.md #4)
- .github/scripts/check-hidden-packs.mjs:140 in `dino-store.yml` the new listing is worked out from the verdict, not read from the built `meta.json` (unconfirmed) (reviews/s801c-high.md #5)
- .github/scripts/check-hidden-packs.mjs:109 stale exceptions are not reported and `books` entries are not validated (reviews/s801c-high.md #6)
- .github/scripts/check-hidden-packs.mjs:94 the error's app version range can be wider than Windows's own minimum (reviews/s801c-high.md #7)
- .github/workflows/tools-selftests.yml:39 `check-schema-packs.mjs` is in no workflow `paths` for this guard (reviews/s801c-high.md #8)
- .github/scripts/ship-targets.test.mjs:1410 the `hidden-packs` job is in none of the job-name tests' lists (reviews/s801c-high.md #9)
- tools/dino/upload-store-story.ps1:52 `-CheckOnly` exits 0 when there is no built folder and the guard did not run (reviews/s801g-high.md #2)
- .github/scripts/check-hidden-packs.mjs:191 `--meta` rewrites `meta.json` before judging it, so a failed check leaves the file changed (reviews/s801g-high.md #3)
- .github/scripts/check-hidden-packs.test.mjs:209 the ordering test reads the script as text and runs no PowerShell (reviews/s801g-high.md #4)

### Slice 799: The book content cache stays in this repo, whatever folder a pull is started from

- tools/dino/content/pull.mjs:368 a pull run with GIT_DIR set still caches in that other repo (reviews/s799-medium.md #1)

### Slice 797: Dino on Windows: the shelf's list of installed audio never outgrows one 8 KB setting

- src/Dino/DinoReader.Core/InstalledShelfAudioFile.cs:136 The list file is written, moved and retried inside `_gate`, which the UI thread also takes (`ShelfLanguages`, `HasPack`, `OffersBook`, `StateOf`), on every scan. A file held by another program makes the scan thread sleep (2 x 10 ms) and retry while holding the lock, so a shelf rebuild can wait for it. The wait is tens of milliseconds, not a user-visible stall. Possible fix: set `_current` under the lock and save outside it (the scan is single-flight). The copied comment at line 18 ("A save may run on the UI thread") does not describe this caller. (reviews/797-high.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:231 A failed save now reaches a catch whose log says "installed audio scan failed" and whose comment says "the last good snapshot stays". On the save path both are wrong: the new snapshot was taken and the pages were told. `throw saveFailure;` (InstalledShelfAudioFile.cs:151) also resets the stack trace; `ExceptionDispatchInfo.Capture(saveFailure).Throw()` keeps it. Only the log text and debugging are affected; the fallback is still reported once. (reviews/797-high.md #2)
- tools/desktop-vm/checks/dino-installed-audio.ps1:219 Stage 3 cannot tell whether the app read the list file; say so. (reviews/797-check.md #1)
- tools/desktop-vm/checks/dino-installed-audio.ps1:254 A clean-up that failed still ends in PASS. (reviews/797-check.md #2)
- tools/desktop-vm/checks/dino-installed-audio.ps1:237 The app can be left stopped, against the function's own comment. (reviews/797-check.md #3)
- tools/desktop-vm/checks/dino-installed-audio.ps1:9 "Left behind" omits that the reading pick stays Spanish. (reviews/797-check.md #4)

### Slice 776: Dino store: search in every story language, author pages, new rows and filters

- src/Dino/DinoReader.Core/StoreSearchCounter.cs:12 `store_search` is counted once per typing pause, not once per search, and an author tapped within 500 ms of the last letter leaves that search uncounted (reviews/776a-high.md #9)
- src/Dino/DinoReader.Core/SearchText.cs:65 folding drops marks that change the letter in Hindi, Japanese and Russian; only extra results (reviews/776a-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.Search.cs:56 Windows keyboard users cannot Tab to Clear; as with WinUI's own text box, select all and Delete empties the field (reviews/776a-device-check-3.md #1)
- tools/desktop-vm/checks/dino-store-search.ps1:311 the VM check presses Clear only through UI Automation, never by mouse (also line 322) (reviews/776a-device-check-3.md #2)
- src/Dino/DinoReader.App/Store/StorePage.Author.cs:140 A right-to-left name aligns `AuthorName` to the right while `AuthorOriginal` and the count stay at the left (reviews/776b-high.md #7)
- src/Dino/DinoReader.App/Resources/Strings/AppResources.BookPage.cs:19 `BookPage_Author` has no user left (reviews/776b-device-check.md #1)
- src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs:123 On an open foldable the author list spans the fold and is not in `ApplyBottomSafeArea` (reviews/776c-high.md #7)
- src/Dino/DinoReader.App/Store/StorePage.HomeTopRows.cs:175 In two panes both columns share one scroll, so keeping one column still moves the other (reviews/776c-high.md #8)
- src/Dino/DinoReader.App/Store/StorePage.Home.cs:38 The two-pane right page's first book ignores the On offer and Paperbacks rows (reviews/776c-high.md #9)
- src/Dino/DinoReader.App/Store/StorePage.AuthorPick.cs:149 The author list's title, and "Any author" when nothing is found, never get the SemiBold face (reviews/776c-high.md #10)
- src/Dino/DinoReader.App/Store/StorePage.HomeTopRows.cs:114 A top row replaced before its first layout gets no scroll shift (reviews/776c-check.md #1)
- src/Dino/DinoReader.App/Store/StoreCardView.cs:309 On Windows, if the Microsoft Store writes a price with right-to-left letters, the bar could cross out the price the buyer pays; not confirmed, give each price its own view or isolate it (U+2066/U+2069) (reviews/776c-device-check.md #1)
- tools/desktop-vm/checks/dino-store-rows-filters.ps1:314 A space is missing in `-and$row` (reviews/776c-device-check.md #2)

### Slice 798: Test runs leave no folders in the temp folder

- .github/scripts/ios-sim-replace.test.mjs:54 macOS `mktemp` may ignore TMPDIR, so the script's temp files would not be removed (unconfirmed; CI runs this test on ubuntu) (reviews/s798-medium.md #1)
- .claude/skills/create-dino-story/save-guard-and-lineup.test.mjs:24 one locked folder would stop the clean-up of the remaining ones, same loop in all seven files (reviews/s798-medium.md #2)

### Slice 788: Dino on Windows: a book moved in reorder mode never disappears

- tests/Dino/DinoReader.Tests/ReorderCoverGuardTests.cs:12 the "without the guard" test exercises a toy class written in the test file (reviews/788-high.md #6)
- src/Dino/DinoReader.App/ShelfReorderView.cs:704 a next lift after a lost drag keeps the half-moved order (reviews/788-high.md #7)
- tools/desktop-vm/checks/dino-reorder.ps1:461 the ordinary 788 stages can pass although no system drag started (reviews/788-check.md #1)
- tools/desktop-vm/checks/dino-reorder.ps1:429 `788-lost-end-second-lift` does not prove the second lift came before the 1.5 s cover watch (reviews/788-check.md #2)
- src/Dino/DinoReader.App/ShelfReorderView.cs:1045 not confirmed: a touch or pen drag on Windows may read as no button held (reviews/788-check.md #3)
- tools/desktop-vm/checks/dino-reorder.ps1:444 the focus-loss stage does not prove a drag was still live when focus moved (reviews/788-check2.md #1)
- tools/desktop-vm/checks/dino-reorder.ps1:445 Dino Reader is not required to be in front before the focus is moved (reviews/788-check2.md #2)
- tools/desktop-vm/checks/dino-reorder.ps1:435 `Restore-DinoFocus` does not check that Dino Reader came back to the front (reviews/788-check2.md #3)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:379 closing the app before a failed post-send save is retried resends the batch (reviews/788-queue-check.md #1)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:164 a count made while the file cannot be read before the first read is dropped (reviews/788-queue-check.md #2)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs:237 a file locked at the first read, during a flush, delays sending by 5 minutes (reviews/788-queue-check.md #3)

### Slice 795: Dino: the Russian and Ukrainian "the story of" lines

- .claude/skills/create-dino-story/SKILL.md:204 The new rule does not say that changing `StoryEndingLine.cs` is a code change with its own slice, a `ReaderSchema.Version` raise and re-recorded clips (reviews/s795-medium.md #1)
- content/dino/x-marks-the-treasure/audio/ru/manifest.json:1092 A title ending in "!" gets "!." in the line, also in this book's `uk`, `ro`, `fi` and `happy-birthday-seagull`'s `ro` (reviews/s795-content-high.md #1)
- content/dino/destination-seagull-island/audio/ro/manifest.json:1472 The title has its own colon, so both Romanian lines of this book have two colons (reviews/s795-content-high.md #2)

### Slice 794: Dino: leftovers of night 2026-12-30-0443 (second part)

- tools/phone/checks/kept-free-books.ps1:165 "it switches the app's language, not the packs on the phone" (reviews/s794-2-b1-high.md #2)
- .github/scripts/mac-preflight.mjs:74 "no longer exercises the path CI runs" (reviews/s794-2-b1-high.md #4)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:273 "a download line of its own would need 15 translations" (reviews/s794-2-b1-high.md #5)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:270 "a book downloaded from the shelf is not counted as a store download" (reviews/s794-2-b1-high.md #6)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:296 "a landed download opens even if the child read another book meanwhile" (reviews/s794-2-b2-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:271 "download-failed toast can show to a grown-up who unlocked meanwhile" (reviews/s794-2-b2-medium.md #2)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:128 "the window insets are re-read only when the sheet reshapes" (reviews/s794-2-b3-medium.md #2)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:236 "is set before the read and never cleared" (reviews/s794-2-b3-medium.md #3)
- site/dino/privacy.html:64 does not name the paperback link, "which opens the browser with no gate of its own" (reviews/s794-2-el-medium.md #2)
- site/dino/privacy.html:111 "but no caller sends those three" (reviews/s794-2-el-medium-3.md #1)
- sirous.uk src/data/products.ts:372 "the card never says the other books need the subscription" (reviews/s794-2-uk-medium.md #1)
- .claude/test-map.json has no line that picks its own test when only `tools/desktop-vm/checks/dino-force-end.ps1` changes (Slice 794, under *From review*)
- Love from Seagull Island `files.json`: the three older Korean listening tracks left it; nothing reads them and nothing is deleted from a bucket (`reviews/s794-ko-content-high.md` #1)

### Slice 796: Dino: the free preview of The Ant and the Grasshopper is made

- tools/dino/DinoReader.BookBuilder/PreviewPack.cs:90 A later sentence left on its own in a cut page is not refused (reviews/s796-medium.md #1)
- tools/dino/DinoReader.BookBuilder/PreviewPack.cs:92 Per-language cast names are not scanned (reviews/s796-medium.md #2)
- tools/dino/DinoReader.BookBuilder/PreviewPack.cs:107 A later piece found only inside a longer word still refuses the preview (reviews/s796-medium.md #3)

### Slice 793: Dino: new books are sold only through Dino Plus

- .github/workflows/dino-new-books-push.yml:68 the weekly push still passes `--require-sale-products` and the store keys, with `tools/dino/new-books-push/send.mjs:247` (reviews/s793a-high.md #1)
- .github/scripts/book-store-ready.mjs:159 a mistyped book name passes the readiness check and exits 0 (reviews/s793a-high.md #2)
- .github/scripts/book-prices.mjs:6 the comment here and in `.github/workflows/dino-book-prices.yml:6` still names the deleted `dino-book-store-products.yml` (reviews/s793a-high.md #3)
- docs/store-listings/dino/draft-793-some-books.md:13 part C: the draft, `play.md:42` and `appstore.md:48` still say nothing about the buyer or purchase is stored, untrue for a subscriber who links Sonos (reviews/s793c-2-medium.md #3)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2172 part B: with two or more locked books that are all only in Dino Plus, the banner body still ends "Some books can also be bought to keep"; nothing shipped reaches it (reviews/s793b-high.md #1)
- src/Dino/DinoReader.App/Purchases/OpenPurchases.cs:10 part B: the `OpenPurchase` doc comment still says `BookId` is null for a plan (reviews/s793b-high.md #3)

### Slice 789: Dino: the book list lives in a database on the phone (part C)

- `src/Dino/DinoReader.App/Books/BookList.cs:98` a failed shop query falls back to the small in-memory view, which lacks the shop's columns, and reports the fault on every ask (`reviews/s789c-high-2.md` #2)
- `src/Dino/DinoReader.App/StoreClient.cs:113` a non-empty answer that `ReplaceAsync` refused is drawn from the old database list, not from the answer (`reviews/s789c-high-2.md` #3)
- `src/Dino/DinoReader.App/StorePage.xaml.cs:92` a row that is downloading keeps its old entry until a later list change (`reviews/s789c-high-2.md` #4)
- `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs:45` the redraw lock is held while waiting for All books to close (`reviews/s789c-high-2.md` #5)
- `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs:96` changed writers' names do not refresh the filter's author row (`reviews/s789c-high-2.md` #6)
- `src/Dino/DinoReader.App/Store/StorePage.ListChange.cs:60` the search words are ordered with a later read of `SoldHere` than the rows (`reviews/s789c-medium-2.md` #1)
- `tests/Dino/DinoReader.Tests/BookListTests.cs:593` the search order test checks source text only; no test runs the ordering (`reviews/s789c-medium-2.md` #2)
- `src/Dino/DinoReader.App/StorePage.xaml.cs:1333` the ordering sits in the page's code-behind, out of the tests' reach (`reviews/s789c-medium-2.md` #3)
- `tools/phone/checks/paid-shelf-kept-owned.ps1:75` the lookup hides why node failed (`reviews/s789c-medium-3.md` #1)
- `tools/phone/checks/paid-shelf-kept-owned.ps1:75` no check of the Node version `node:sqlite` needs (`reviews/s789c-medium-3.md` #2)
- `tools/phone/checks/paid-shelf-kept-owned.ps1:83` `books.db` and its `-wal` are copied by two separate reads while the app runs, so the copy can be stale (`reviews/s789c-medium-3.md` #3)
- `tools/phone/checks/paid-shelf-kept-owned.ps1:74` `Get-ListedId` reads `$copyFolder` from the caller's scope, and the comment calls `book.title` the English title (`reviews/s789c-medium-3.md` #4)
- `src/Dino/DinoReader.App/Testing/CLAUDE.md:17` and `Testing/TestStore.cs:402` still say "From the same author" where the app's heading is "More by" (`reviews/s789c-medium-3.md` #5)
- `.maestro/dino/ios-store-story-language.yaml:82` the iOS flow still asserts "Just arrived" on the first screen, so it is likely to stop there (not run) (`reviews/s789c-medium-4.md` #1)

### Slice 789: Dino: the book list lives in a database on the phone (part E)

- src/Dino/DinoReader.App/StoreListClient.cs:18 E1 says "every platform" but only Windows asks; nothing checks the phones' handlers on a phone (reviews/s789e-high.md #1)
- tests/Dino/DinoReader.Tests/ListCompressionTests.cs:193 a read or write error in the loopback server is rethrown on dispose, and its head read has no cancel token (reviews/s789e-high.md #2)
- tests/Dino/DinoReader.Tests/ListCompressionTests.cs:153 the list-client test counts the name `ListHttp`, so a comment naming it breaks the test (reviews/s789e-high.md #3)
- tests/Dino/DinoReader.Tests/ListCompressionTests.cs:131 the list read has no time limit, so a dead test server hangs the run (reviews/s789e-high.md #4)
- src/Dino/DinoReader.App/StoreListClient.cs:1 indented with 4 spaces, where `StoreClient.cs` and `OwnMusicStore.cs` use tabs (reviews/s789e-high.md #5)

### Slice 789: Dino: the book list lives in a database on the phone (part A)

- `src/Dino/DinoReader.App/Books/BookDatabase.cs:86` `Reset()` deletes the files with no check for other live connections and no catch of `IOException`, which Windows throws while another connection is open (`reviews/s789a-high.md` #5)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:145` creating the tables is a check-then-create race between two instances on a fresh path (`reviews/s789a-high.md` #6)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:193` table names, PRAGMA texts and the language codes are repeated magic strings (`reviews/s789a-high.md` #7)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.BookDatabase.cs:47` a failed probe leaves its database file on the device, because `Reset()` runs only on success (`reviews/s789a-high.md` #8)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:202` a changes-only write into a list with no state is dropped with no signal; settle before part C (`reviews/s789a-medium.md` #2)
- `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs:182` no test that `Open()` disposes the connection when the WAL pragma fails, and none that drives the damage retry into the no-state guard; the third gap of that finding, a whole write over held copies, now has a test (`reviews/s789a-medium.md` #3)
- `.github/workflows/dinoreader-ios-sim.yml:1306` `book_database_probe` without `release_spans` builds Debug, where the probe is compiled out, yet the step still runs and fails the run (`reviews/s789a-tooling-medium.md` #1)
- `.github/workflows/dinoreader-ios-sim.yml:1305` the probe step runs after the crash-report collection, so a native crash during the probe's launch loses its report (`reviews/s789a-tooling-medium.md` #2)

### Slice 789: Dino: the book list lives in a database on the phone (part B)

- `worker/books-api.ts:150` a reader schema the minimums no longer allow has no file dates, so each file of such a request falls back to the book's own date (only apps below the minimum ask) (`reviews/s789b-high.md` #2)
- `worker/store-tags.ts:112` the tag save and its date stamp are two steps: if the isolate stops between them the tag change is never dated (`reviews/s789b-high.md` #3)
- `tools/dino/authors/author-names.mjs:88` the data write and its stamp are two statements in one `wrangler d1 execute --command`, also in `tools/dino/paperbacks/paperbacks.mjs` (`reviews/s789b-high.md` #4)
- `worker/book-dates.ts:52` inside pictures and the preview are dated by the book version only, though the story routes' comments say they may be replaced at the same version (the address now carries their marker, the date does not) (`reviews/s789b-high.md` #5)
- `worker/books-api.ts:254` every list page re-reads all tables, the reader plan from R2 and all date rows (`reviews/s789b-high.md` #6)
- `worker/books-api.ts:84` `modified-after=2027-02-30T00:00:00Z` is accepted and moved to 2 March instead of a 400 (`reviews/s789b-high.md` #7)
- `worker/books-api.ts:229` the order uses `localeCompare`, and "New" is a magic string (`reviews/s789b-high.md` #8)
- `worker/books-api.test.mjs:249` the "review finding 1" test proves only the size branch and the cover and inside keys; the etag branch, the preview key, a throwing `head` and the stripping are untested, because the fake `head` returns `{ size }` only (`reviews/s789b-medium.md` #1)
- `worker/books-api.ts:329` `??` keeps an empty etag, so no marker is added (R2 never gives one) (`reviews/s789b-medium.md` #2)
- `worker/books-api.ts:329` each cover, inside or preview redirect now costs one extra `head`, and a failed `head` is silent; the answer is never wrong (`reviews/s789b-medium.md` #3)

### Slice 789: Dino: the book list lives in a database on the phone (part D)

- `BookFileRow.NeedsDownload`, `BookDatabase.MarkFileHeld` and `FilesToFetchSql` (part A/B) have no caller in the app, only tests (second run); removing them touches the merged part A schema tests, so it is left to a later part.
- From the D3 reviews (`D:/ReadTheStupidText-worktrees/reviews/s789d-high-2.md`, `D:/ReadTheStupidText-worktrees/reviews/s789d-medium-2.md`): a number can go to two different files when the server goes back to the copy's date and then to a third, earlier date (three moves of one file); a `PreviewSound` row is bridged against the full sound's installed number; every list read scans the library and pack folders for the copies (`HeldFromBeforeAsync`) and a failed scan fails the read; one D3 test reads source text for the recorded number; `Bridged`'s `date is not null` check is now always true after the no-date early return; the no-files test's last `Fetches` compares a number with itself; a book that loses its book file and gets it back at the same date is fetched once more.
- A book re-listed or a row lost, whose copy has no recorded number that equals the number of its date, is fetched once (the date of the copy is not known).
- `StoreClient.AlignPartAsync` costs one extra request per try of a books download (a first download too).
- A crash between the write of a read and the marks of D4 leaves the rows with date versions and no marks until the next read (a re-read compares the phone's records again, so it is repaired then).
- `WithNew` uses the phone's clock for the 30-day rule, as the slice says "worked out on the phone by the server's rule"; a phone with a wrong clock shows "New" on other books. The read itself never uses the clock.

### Slice 773: Dino: people who already have the free books keep them (item A6)

- .maestro/dino/reel-lion.yaml:29 the comment says the paid books answer 402 during shelf-audio, but they are never requested (reviews/s773a-2-medium.md #1)

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part E)

- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:493 on a page without the cards, the paperback row sits between the buttons and the blurb (reviews/s775e-high.md #6)
- worker/compare-book-lists.mjs:27 the bucket-versus-tables comparison will report every book with a link as different (reviews/s775e-high.md #7)
- src/Dino/DinoReader.Core/PaperbackLink.cs:51 the list of Amazon shops is typed again in this pattern, a third copy is in `tools/dino/paperbacks/paperbacks.mjs` (reviews/s775e-high.md #8)

### Slice 791: Dino: the old Mac TestFlight upload job is removed

- .github/workflows/release-dino.yml:543 The upload step's comment counts against a job limit of 75; the limit is 85. Not fixed (small). (reviews/s791-b1-high.md #1)
- .github/workflows/release-dino.yml:71 The push path list and `RELEASE_FILES` still hold `testflight-upload.sh`, so a change to only that script starts a Dino release run. Not fixed (small). (reviews/s791-b1-high.md #4)
- .github/scripts/rerun-no-runner.test.mjs:15 `MAC_IN_CALLED_WORKFLOW` is hard-coded and would stay green if `release-dino` stopped calling a Mac workflow. Not fixed (small). (reviews/s791-b1-high.md #5)
- .github/scripts/asc-confirm-build.mjs:9 The `--check` mode has no caller left. Not fixed (small). (reviews/s791-b1-high.md #8)

### Slice 790: Dino: unreleased iOS builds and unstamped test builds stay out of the production usage counts

- worker/events/public-version.ts:108 a failed Apple lookup is not cached, so each iOS batch that needs it asks again, up to 2 s each time (reviews/s790-high.md #1)
- worker/events/public-version.ts:8 the lookup URL names no `country`, and Apple's lookup can lag a release, so real users of a just-released version count in beta until it catches up (accepted cost in decision 1) (reviews/s790-high.md #2)
- worker/events/batch.ts:205 an App Review or TestFlight install whose version is equal to or below the public one still counts in production (reviews/s790-high.md #3)

### Slice 786: Dino: the books live in database tables, the list answers at once, and the server's times reach Ninjalog

- worker/book-tables.ts:85 a duplicate in `Compatibility-Schema-Versions`, or two author names differing only in case (`worker/schema/books.sql:53`), rolls back the whole batch; no shipped meta has one (reviews/s786a-b1-high.md #3)
- worker/book-sync.ts:107 plan products are written only when some book changed or is gone (reviews/s786a-b1-high.md #5)
- worker/index.ts:271 the hourly book update shares the run's request budget with the rollup (reviews/s786a-b1-high.md #6)
- .github/scripts/publish-store-books.mjs:1692 `syncUrlOf` breaks on a trailing slash or an empty `STORE_API_URL` (reviews/s786a-b1-high.md #7)
- worker/book-sync.ts:96 an unreadable book stays listed for good and warns every hour (reviews/s786a-b1-medium.md #1)
- worker/book-sync.ts:96 "could not be read" is loose for a version that is not uploaded (reviews/s786a-b1-medium.md #2)
- worker/book-sync.ts:99 unreadable books do not count toward the more-than-half limit (reviews/s786a-b1-medium.md #3)
- worker/book-tables.ts:143 no test covers a product shared by two books (reviews/s786a-b1-medium.md #4)
- .github/workflows/dino-store.yml:181 `always()` also starts the verify step on a cancelled run (reviews/s786a-b1-medium.md #5)
- worker/book-tables.ts:58 an own-language title or credit line inside `titles`/`creditsByLanguage` would change the table list; the builder's `TitlesProblem` stops it, so no shipped input reaches it (reviews/s786b-b1-high.md #4)
- worker/store-notifications/books.ts:13 a book switched paid to free lost its old product row on the next change; the free-book fix keeps its own product row, so only a bundle or print product of that book is lost (reviews/s786b-b1-high.md #5)
- worker/book-list.ts:62 the older reader versions come back sorted, not in meta order (reviews/s786b-b1-high.md #6)
- worker/stories.ts:1075 `freshEntry` lists one book's own folder per cover or download request (decision 9); the wording "no customer request lists the bucket" means the whole bucket for the list (reviews/s786b-b1-high.md #7)
- worker/book-list.ts:181 the kept file has no older-write guard and its tags are frozen at the write (reviews/s786b-b1-high.md #8)
- worker/compare-book-lists.mjs:138 a `JSON.parse` error from wrangler's output can quote it, and both sides take the tables' saved tags so the tag rules are not compared (reviews/s786b-b1-high.md #9)
- worker/sonos.ts:70 the edited signatures miss a space after `}` in six files (reviews/s786b-b1-high.md #10)
- worker/book-list.ts:19 every rebuild runs all ten reads (reviews/s786b-b1-high.md #11)
- worker/book-list.test.mjs:176 the kept-file test checks the read constraints per call path, not that the file's content comes only from the primary read (reviews/s786b-b1-medium.md #2)
- worker/book-sync.test.mjs:141 no table-level test has a free book with its own product id; `worker/book-list.test.mjs` proves it on the list side (reviews/s786b-b1-medium.md #3)
- worker/index.ts:269 a wrong-key, no-key or GET call to `/api/stories/sync` still gets an `api_requests` row (route `sync`, 401 or 405); only the `book_sync` row is skipped (reviews/s786c-b1-high.md #2)
- worker/api-timing.ts:66 any path under `/api/` that matches no route is an `other` row sent whole, so a scanner's volume maps one to one onto Ninjalog rows (reviews/s786c-b1-high.md #3)
- worker/api-timing.ts:184 a signal already aborted when the listener is added never fires, so that request would be recorded `answered`; no shipped path reaches it (reviews/s786c-b1-high.md #4)
- worker/book-sync.ts:184 (the unguarded throw was there before this slice) `timedBookSync` has no guard around `runBookSync`, so a rejection in `keepList` or `writeMeta` sends no `book_sync` row (reviews/s786c-b1-high.md #5)
- site/dino/privacy.html:209 the new paragraph names the records about requests, not the `book_sync` rows, which hold nothing about a person (reviews/s786c-b1-medium.md #1)
- docs/plan/slices/786-dino-books-in-database-tables.md:376 that review could not check the twin page in elinsoft-site; the site review has since compared the two and found them matching (reviews/s786c-b1-medium.md #2)
- src/pages/dino/privacy.astro:208 (elinsoft-site) "(not web page visits)" can read as if a web page visit leaves no record, though the pages' own `/api/` requests get a row; the same wording is at `site/dino/privacy.html:209` (D:/elinsoft-site-worktrees/reviews/s786c-medium.md #1)
- .github/scripts/book-prices.mjs:356 no back-off between Microsoft catalogue tries, and one market failing twice fails that store's run (reviews/s786e-b1-high.md #4)
- .github/scripts/book-prices.mjs:80 two offers of one product with the same start day share one key (reviews/s786e-b1-high.md #5)
- .github/scripts/book-prices.mjs:295 a 404 of Google's offers list reads as no offers, which ends stored offers (reviews/s786e-b1-high.md #6)
- .github/scripts/book-prices.mjs:132 a skipped country keeps its old currency until a migration is built (reviews/s786e-b1-medium.md #1)
- .github/scripts/book-prices.mjs:422 the per-store summary count leaves out skipped countries (reviews/s786e-b1-medium.md #2)
- src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashSender.cs:42 the user-report label is a static set only by constructing a sender. Not fixed: small, and the review found the shipped path labelled (reviews/s786f-high.md #3)
- tests/Dino/DinoReader.Tests/ClientLabelTests.cs:85 the source scan finds a client only by the text `Http.SendAsync(` or `ClientFor().SendAsync(`. Not fixed: small, and all seven known clients are found and labelled today (reviews/s786f-high.md #4)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs:33 the label is added only to https requests to the exact own host, so Debug runs that post to a local http stub never carry it, and the public `ClientLabelSource` shares a file with `UsageGate`. Not fixed: small; F1 sends the label only to our own server and no shipped path is affected (reviews/s786f-high.md #5)
- worker/store-notifications/books.ts:22 the listing has no page ceiling, so many list pages and one `get` per book run in one webhook (reviews/s786g-medium.md #1)
- worker/store-notifications/books.ts:40 (older than this diff) any `get` or `json()` failure in `productOf`, a passing R2 error too, gives null instead of a 503 retry (reviews/s786g-medium.md #2)
- worker/store-notifications.test.mjs:394 the `pagingBucket` mock ignores `prefix`, and no test asserts the number of list calls or the `limit` (reviews/s786g-medium.md #3)
- worker/store-notifications/books.ts:28 a listing that returns a fresh cursor forever is not stopped, only an exact repeat is (reviews/s786g-medium.md #4)
- docs/plan/slices/786-dino-books-in-database-tables.md:358 G1 was ticked while part G's status line still read in progress; the line now reads Built (reviews/s786g-medium.md #5)

### Slice 828: Dino: a message for people who already have the app

- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:77 OtherBooks drops the 4 old free ids even when they are not kept, so such a shelf counts as "no books" (reviews/828-high.md #2)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:70 The message needs a store list read in this run but never asks for one (reviews/828-high.md #3)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessageHost.cs:196 `ShowChangesMessageAsync` is 50 lines and does several things (reviews/828-high.md #4)
- src/Dino/DinoReader.App/UiUsage.cs:81 `ChangesMessagePage` has no screen name in `ScreenOf`, so counts recorded while it is up are stamped as the shelf (reviews/828-high.md #5)
- src/Dino/DinoReader.App/SettingsPage.cs:465 "Make a backup" does nothing, but counts `backup`, when a Settings sub-page is already open (reviews/828-high.md #6)
- src/Dino/DinoReader.Core/ChangesMessage.cs:55 Missing space after a comma (`bool FreeListLive,bool IsPlus`) (reviews/828-medium.md #1)
- src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:142 The setup pages set the `Heading` size later without mapping the line height again (reviews/828-medium-2.md #2)
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs:327 At 225% Windows text size the line spacing is much looser than at 100% (`DesktopTips.LineHeight` grows faster than Windows grows large letters); cosmetic, seen on the VM
- src/Dino/DinoReader.App/ChangesMessage/ChangesMessagePage.cs:292 In Persian the price reads with the pound sign after the digits ("1.99£"), seen on the Android emulator; cause not checked
