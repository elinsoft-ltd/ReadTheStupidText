### Slice 720 — Dino: the week's crashes and silent books (Windows store crash, Windows crash reports, reading before the voice is in)
**Product:** Dino

*In progress (2026-12-24): parts A, B, C and D are built and merged (part A as PR #2441, 103488e21; part B as PR #2442, cc8f9b854, not yet verified on a Microsoft Store install; part C as PR #2444, 09ced8275; part D as PR #2450, 0c3ecae49); part E is built in PR #2447. Planned 2026-12-23, owner ask; no outside waits.*

**Untried:** The Windows crash on "Back to the store" after a free preview is reproduced (A1) and its fix proven on the test VM (A2). Part B's Windows crash reports have not been seen on a Microsoft Store install yet (see Not yet verified, part B). Of the "no audio pack" causes below, 2, 4 and 5 were tried on the S21 in part D (2 and 4 reproduced, 5 repairs itself: *Probe result (D1)*); the others have not been reproduced on a device.

**Touches:** `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (over 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryVoicing.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.Core/PackExpectation.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfAudioPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportJson.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines), `.claude/test-map.json` (under 20 lines)

**Migrations:** none

**Why.** Owner, 2026-12-23: "I noticed in teh past few days there were more of audio not being loaded. call the logs and figure out why. Also, I tried the windows app today. It crashed in the middle of the store. Go look at all the crashes and fall backs that I had in the past week, group them. tell me the reason for them and plan a slice for fixing them."

**What the checks found** (read 2026-12-23; logs are `dino_usage` and `app_crashes` without test builds, weighted, small samples; crash files are this PC's event log and the server's own reports)

*Windows*

- One crash on the owner's PC, 2026-12-23 19:21:58, store build 1.149.9.0: access violation 0xc0000005 in `coreclr.dll`. Managed stack: `UIElementCollection.Clear()` from `StorePage.CloseBookPage()` from `StorePage.PreviewChosenAsync` from `ReadingPage.LeaveThenChooseAsync`. That is leaving a free preview with "Back to the store" (`PreviewEndBack`), which closes the book page.
- Likely line, not proven: `ReleaseRowCards(BookAuthorRow)` or `(BookLikeRow)` in `StorePage.BookPage.cs:123-124`, whose `Clear()` is at `:407`; reached from the default branch of `PreviewChosenAsync` (`StorePage.Preview.cs:151-170`).
- `window-trace.log` on that PC stops at 19:21:58.1 and resumes at 19:22:15. `git diff dino-v1.149.9 origin/main` shows no change under the app's `Store` folder, so `main` and 1.149.11 still have this code.
- Not reproduced: the test VM was offline and had no test book package. `tools/desktop-vm/checks/dino-store.ps1` opens a preview but leaves it by the Books row, so it never takes this path.
- The Windows app sends no crash reports (`CrashReporter.cs:63-65`). The logs hold no Windows crash and no Windows fallback for 2026-12-16 to 2026-12-23; the week before had 11 `store:store_failed` and 4 `ui:layout_failed` on Windows.

*Books read with no voice (`premade_audio` fallbacks)*

- No overall rise: 32 in 2026-12-17 to 2026-12-23 (1.9% of reading starts), about 47 the week before (4.5%), about 60 in 2026-12-03 to 2026-12-09 (7.9%). By reason this week: `no_pack` 26, `text_mismatch` 4, `clip_missing` 2. All 9 on 2026-12-23 are Chinese on 1.140.4 and 1.148.0 (ReadTheStupidText Slice 717).
- Pack downloads that failed in 21 days: `failed:network` 8, `cancelled` 5, `failed:storage` 1. None `failed:missing`.
- `no_pack` in another language than Chinese, last 14 days: 4 sessions.
  - `24300cd1` (fa, Android 1.140.4, 2026-12-19): Good Enough and Little Red Hen, no pack download ever started in the session; other books' packs downloaded.
  - `7fcf13ea` (en, 1.136.0, 2026-12-22): Good Enough, no download started; read began the second the book opened.
  - `afb82819` (en, Android 1.140.5, 2026-12-22): Goldilocks, no download started; the same session downloaded fa packs of four other books.
  - `d7e7de90` (sv, 1.136.0, 2026-12-11): The Gingerbread Man, the read started the same second as the download, the fallback came before the download's `done`; a read 10 seconds later played.
- Ways the code reaches `no_pack` for a book that has a pack on the server (read at `dino-v1.140.4`, all still on `origin/main`; which one hit which session is not proven):
  1. The read starts before the pack is in. Autoplay waits for the language (`ReadingPage.xaml.cs:218, 257-275`), never for a pack. `audio_pack_download started` is logged only when the download begins, not while it queues (`AudioPackStore.cs:889, 698`).
  2. A book whose text is "behind" (an update staged or its text fetch failed) has all its packs held, in every language (`ShelfAudioPlan.cs:84`, `BookUpdater.cs:448`).
  3. Reader schema 2 (Slice 695, 2026-12-22): the `fa` and `ar` packs of books `af402c99`, `e2fb7f5d`, `1f0f0cb2` do not list version 1, so 1.140.x hides them (`StoreCatalog.cs:44`); a phone holding an older such pack marks the newer book version `skipped_schema` (`BookUpdater.cs:593`), which keeps the book behind and, by cause 2, holds every language's pack.
  4. The book's own language (`en` for an English book) is never "expected" (`PackExpectation.cs:28`): opening the book forces no retry and it is pruned from the hourly retry (`ShelfAudioPacks.cs:146`).
  5. A cancelled download leaves no failed flag (`AudioPackStore.cs:335`); a grown-up's Cancel is remembered and launch skips that language.

*Phones: "the app ended without closing" (`unclean_exit`), 14 reports since 2026-12-16*

- Android, 10: 1.140.5 on Android 15 eight times (five within 43 minutes on 2026-12-16), 1.139.1 once, 1.131.1 once. A "memory warning" line is in the log tail of 6 of them. Likely the system ending the app for memory, not proven. Slice 424 looked at the same kind of report on 1.136.
- iOS 1.140.4, 4: three had `GalleryPage` as the last screen in the log tail, one "window stopped".
- The reports carry no uptime, and the last screen and memory warning only as free text in the log tail. The `app_crashes` dataset counted 10 for the same days with slightly different versions; why the two counts differ was not found.
- Apple's own list: 15 readable TestFlight logs from 2026-10-28 to 2026-12-14, none in this week and none from a store build; App Store crash data came back empty. Five on 2026-12-14 (1.139.6) abort inside the .NET runtime with no app frame.

*Other fallbacks, this week against the week before*

- iOS 1.136.5 `config:config_cached` 26 (5), `store:store_unreachable` 25 (16); Android 1.140.4 `store:store_no_network` 14 (4), `store:billing_error` 10 (3 on 1.136.0). Down: iOS `premade_audio:text_mismatch` 4 (24), `store:prices_missing` out of the top list (46). The list was cut at 60 rows.

*Not read:* no iPhone answered over USB, the Android phone did not answer adb within 30 seconds, 2 TestFlight logs returned 404.

**Earlier rule on this behaviour.** Slice 572 item 3 closed `no_pack` as "a pack not yet downloaded; no code cause found", and its item 6 (2026-12-23) reopened it; that item moves here. Slice 360 built the open-book and hourly pack repair, without the own-language case.

**Decisions**

- Decided by this session: one slice for the owner's ask, in parts that merge on their own.
- Decided by this session: reading waits for a pack that is on its way and shows a waiting state (the repo's rule that any wait over 500 ms shows what it waits for, progress and Cancel), instead of reading silently.
- Decided by this session: nothing here needs a new store listing or a store push.

**Open points (not work items)**

- Cause 3 keeps `fa` and `ar` of three books silent on older apps until the phone updates. The owner's rule of 2026-12-13 is to raise the minimum app version, with no server fallback for old readers. Owner, 2026-12-24: "for the older apps and new reading formats, I agree." The first app that reads the new format is **1.149.11** (`ReaderSchema.Version` is 2 in tag `dino-v1.149.11`, 2026-12-23, and 1 in `dino-v1.149.10` and every tag back to `dino-v1.140.0`; read 2026-12-24). So the minimum to raise to is 1.149.11, and only once 1.149.11 or later is live in the stores: the App Store had 1.149.1 on sale (read 2026-12-23) and Play production 1.148.0 (Slice 717's read, not read again). The raise is the owner's own step.
- The billing and store fallbacks. An earlier line here said they "read as phones with no network" and planned no fix; that was written without a check and is withdrawn (owner, 2026-12-24: "I want to know more about billing fallbacks! they were potentiially paying users if they were about to pay! The ultimate goal is to get paid."). Read from the code 2026-12-24 (`Purchases/BookPurchases.cs:776-867`; at `dino-v1.140.4` `:678-744`):
  - `store:billing_error` is a failed price or store read while the phone has internet (Play refuses billing setup, or the price query fails, times out or throws), at app start, store open, a retry, Restore, or the re-read after a Buy. It is not a failed tap on Buy. The store's code is kept in the event (`StoreCodes.cs:21-26`).
  - At 1.140.4, while prices are missing, the paid rows say "can't be bought right now" in place of Buy (`Core/BookAccess.cs:226-234` at the tag), so that person cannot buy until a retry works. `main` also uses saved prices under 24 hours old and shows "Checking prices" with Try again.
  - A purchase that really fails is the `purchase` event `*.failed`. Its store code and message are thrown away: no event field, no trace line (`AndroidPurchases.cs:110-116, 458-476`; iOS `DinoStoreKit.swift:110-132`).
  - A late or unacknowledged purchase is picked up at the next store read (`AndroidPurchases.cs:325-381, 445-453`; iOS `AppDelegate.cs:18`, `IosPurchases.cs:63`); an acknowledge failure is only written to the Debug log (`:422-425`). Not run on a device.
  - Read from the logs 2026-12-24 (30 days): none of the 26 sessions with a billing error had tapped Buy or Subscribe first. The numbers and the purchases that started and never finished are in ReadTheStupidText Slice 721, which holds that fix. The missing prices on iPhone are on versions older than the fix of Slice 647 (from 1.141.5); its Watch line in `plan.md` reads whether it works, no earlier than 2026-12-28.
- Owner, 2026-12-24: "Ignore old test flight crashes." The 15 older TestFlight crashes are left out.

**Work items**

1. The probe comes first in each part that rests on something never run: A1 (the Windows path), D1 (the pack causes) and E2 (memory). Its result is written into this file before that part's fix is built.

**A. Windows: leaving a preview with "Back to the store" no longer kills the app**
**Touches, part A:** `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (over 20 lines)
**Waits for:** none

- [x] **A1.** Run the probe: on the test VM with a test book package, script grown-up gate, Store, a book page, preview, end sheet, "Back to the store" (`PreviewEndBack`), ten times; write here whether it crashes, how often, and the event-log stack.
  - **A1 result (2026-12-24, test VM, unfixed Release test package, `dino-store.ps1`):** it crashes. The first press of "Back to the store" that the probe made killed the app (round 1 of 10, opened from All books, cards in "If you like this one"), so rounds 2 to 10 and the route from the store home were not reached: 1 crash in 1 press. (A run before it stopped on a fault in the check script, before any press.)
  - Event log: 0xc0000005 in `coreclr.dll` 11.0.26.53018, offset 0x384f74. Stack, newest first, `System.*` frames left out: `LayoutHandler.Clear` ← `Layout.Clear` ← `StorePage.CloseBookPage` ← `StorePage.PreviewChosenAsync` ← `ReadingPage.LeaveThenChooseAsync` ← `ReadingPage.LeaveBookAsync` ← `BusyGuard.RunAsync` ← `NavigationPage.MauiNavigationImpl.OnPopAsync` ← `NavigationPage.SendHandlerUpdateAsync` ← `FrameworkElementExtensions.OnLoaded` ← `StackNavigationManager.OnNavigated` ← WinUI `RoutedEventHandler`. The owner's crash of 2026-12-23 has the same `CloseBookPage` ← `PreviewChosenAsync` ← `LeaveThenChooseAsync` path.
  - What the stack shows: MAUI ends the page pop inside WinUI's `Loaded` event of the page being returned to, and every `await` after the pop goes on in that same call. So `CloseBookPage` takes the row cards out of the page while WinUI is still raising `Loaded` on it. Likely cause: removing elements during that event. A2's ten rounds on the fixed build are the proof.
- [x] **A2.** Fix the close of the book page on that path (the row cards are released while the page is still leaving the reading page; the cause is written here once A1 shows it). Query context7 for the WinUI and MAUI calls first.
- [x] **A3.** `dino-store.ps1` takes the "Back to the store" path and the Buy and Dino Plus exits of the preview end sheet, and fails on a dead app.

*Built (part A, 2026-12-24):*

- A2: in `StorePage.Preview.cs`, what follows the end of the preview now waits for the UI thread's next turn (`PageReturnedAsync`, `Dispatcher.DispatchAsync`), at the start of `PreviewChosenAsync` (Buy, Dino Plus, Back to the store) and of `PreviewRailChosenAsync` (the rail's tabs and lock). Cause as in the A1 result. `StorePage.BookPage.cs` needed no change.
- A3: `tools/desktop-vm/checks/dino-store.ps1` runs ten "Back to the store" rounds (1-5 from All books, 6-10 from the store home), the Dino Plus exit and the Buy exit, and fails naming process, step and round when the app dies.
- Test VM run 1 (2026-12-24, fixed Release test package): rounds 1-4 passed, round 5 stopped with "no book in All books ..." while the app was alive. Likely cause (from the code, not proven): the script read the grid before all its cards were laid out. The script now waits for the number of cards the count line names, stays on one book, names what a page lacks and records seconds per round.
- Test VM run 2: PASS. 10 of 10 rounds in one process, 2 row cards each, 13.8 s for round 1, then 7.1 to 7.4 s (All books) and 6.3 to 6.8 s (home). Dino Plus exit, Buy exit, Esc, Books row, member sheet and the 1024 window passed. The VM's event log is not read on a pass.
- Checks: `test-map.mjs run` exit 0; Dino Windows and Android builds 0 errors; iOS compile 0 errors (before the script-only fixes).
- Known and left: no unit test holds A2 (only the VM check does); if the app is closing and the UI queue refuses the work, the choice does not run.
- Analytics: no new event, nothing a user sees is added.

**B. Windows sends crash reports**
**Touches, part B:** `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `worker/crashes.test.mjs` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashPlatform.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Windows/MobileSharedServices.Windows.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Windows/WindowsSystemLog.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoLog.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashLog.cs` (under 20 lines), `tools/desktop-vm/checks/dino-force-end.ps1` (over 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/AppTrace.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashTestHook.cs` (under 20 lines)
**Waits for:** none

- [x] **B1.** The Windows app records an unhandled exception and an unclean exit and sends the report at its next start, as Android and iOS do, with platform `windows`. Production store builds only: never Debug, the VM, the `DinoReaderPcTest` package or a CI build.
- [x] **B2.** The Worker accepts and stores the Windows report; a test covers it. A native access violation that kills the process is reported as an unclean exit with the last screen.

*From review (part B):*

- review read: `reviews/720b-high.md` findings 6/6 "Windows crash reports carry none of the app's error lines."
- review read: `reviews/720b-check.md` findings 5/5 "Windows AppTrace lines enter the crash report unscrubbed, with user paths."
- review read: `reviews/720b-check2.md` findings 1/1 "Guard test misses an unscrubbed writer built another way."
- Skipped #1 (`reviews/720b-check2.md`): "Guard test misses an unscrubbed writer built another way." - no such writer exists today, and every Windows writer was read in that pass.
- Fixed: 720b-high #1 and #3; 720b-check #1, #3 and #4.
- Skipped #2 (`reviews/720b-high.md`): "The list of what a crash report holds leaves out the app build number" - the same gap already existed for phones.
- Skipped #4 (`reviews/720b-high.md`): "has no check behind it on Windows" - unconfirmed whether Microsoft certification runs a Store-signed install.
- Skipped #5 (`reviews/720b-high.md`): "An in-app Store update may be reported as an unclean exit" - unconfirmed, needs a Store install.
- Skipped #6 (`reviews/720b-high.md`): "Two comments still say the Windows head has no crash reporting" - comments only.
- Skipped #2 (`reviews/720b-check.md`): "An unquoted or apostrophe path keeps part of a user name." - existing scrubber shared with phones.
- Skipped #5 (`reviews/720b-check.md`): "A failed run can leave two copies or none for later checks." - opt-in check, run last.

*Built (part B):*

- `CrashReporter` runs on Windows for a Store install only; the package signature decides (`WindowsUsage.IsStoreInstall`). A non-Store package keeps no report files and sends nothing.
- An unhandled exception gives one `managed` report, and an unclean end while the app is visible gives `unclean_exit` with the last page. Both are sent at the next start with platform `windows`.
- No report for closing, minimising, the app's own Close, sign-out, shutdown or a Store update (read from the code, not run). A second open copy reports nothing.
- Known gap: a native crash while the app is minimised is not reported, the same as on phones.
- `worker/crashes.ts` accepts and stores `windows`; test in `worker/crashes.test.mjs`.
- `site/dino/privacy.html` says Windows Store installs send crash reports; effective date 24 December 2026.
- New opt-in desktop check `tools/desktop-vm/checks/dino-force-end.ps1` (`Invoke-DesktopTest.ps1 -App dino -Check dino-force-end`).
- Analytics: no new analytics event; crash reports only.

*Changed while building (part B):*

- More files than first planned (the Touches line lists them): review found that Windows reports carried no app log lines, and then that some lines could carry the PC user's name.
- Windows log lines reach the report's log tail through `WindowsSystemLog`, scrubbed of quoted text and file paths (`RollingFileSystemLog.ToCurrentScrubbed`); the PC's own log file keeps full lines. A test fails if any file besides `AndroidSystemLog.cs` and `IosSystemLog.cs` writes to the rolling log unscrubbed.

*Verified (part B):*

- `test-map.mjs run` exit 0 on `d0a3d3416`, every PC group passed earlier with files unchanged; GitHub run 51503966597 success.
- `npm run typecheck` exit 0. Dino builds for Windows, Android and iOS compile with 0 errors.
- Desktop VM, 2026-12-24, package key `5f161a7734cb`: `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`, `dino-force-end` and `dino-window` all PASS. `dino-force-end`: shelf back 4 s after the forced end, nothing kept, second copy fine.
- Limit of that pass: `dino-force-end` has never been seen to fail on a broken build, and the harness also sets `READTHESTUPIDTEXT_NO_USAGE`, so a pass does not say which gate kept the folder empty.

**C. Reading waits for its voice**
**Touches, part C:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryVoicing.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs` (over 20 lines), `src/Dino/DinoReader.App/Reading/SoundPackStatus.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**` (over 20 lines), `src/Dino/DinoReader.Core/AudioPackUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/PackWait.cs` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines), `src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ScreenAwakeAndWindow.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfRunBook.cs` (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines)
**Waits for:** none
**Analytics:** `pack_wait` when a read that waited for its sound pack stops waiting (detail: installed, cancelled, left or gave_up; `count`: whole seconds waited): how many reads waited, how each wait ended and how long it took

- [x] **C1.** When a book opens and the pack of its reading language is queued or downloading, the page shows a waiting state (what it waits for, progress, Cancel) and starts reading when the pack is in; under 500 ms it shows nothing. Cancel or no network reads the book as today and reports the fallback. Android, iOS and Windows.
  Built: a pack wait under the reading page's wait overlay (`PackWait.cs`, `ReadWaitOverlay.cs`); iOS and Windows are built from the same shared code but not checked on a device (see *Not yet verified*).
- [x] **C2.** `audio_pack_download` logs `queued` when a download waits behind another, so a session shows whether the app ever asked.
  Built: `AudioPackStore.cs` reports `queued` when a download has to wait behind another one, and the Worker accepts it.
- [x] **C3.** Tests: a read opened during a download waits and then plays premade; a read with no network does not wait. A scripted phone flow opens a book right after a clean first run.
  Built: `AudioPackWaitTests.cs`, `ShelfRunBookTests.cs` and the phone check `tools/phone/checks/first-run-voice.ps1`.

**Built (part C), 2026-12-24.** `ShelfRunBook.IsOnItsWay` answers, under `ShelfAudioPacks`' one lock, whether a run brings a book's pack. A live run keeps the asks that join it until its follow-up run has planned. A handled book (installed, no pack, given up) stops counting at once.

- Joined with part D: `MayRun` is the one answer for starting a run and its follow-up (a family language, or quietly the own language of an opened book); a save of the story languages stops and restarts such a run in one step, so a waiting read never finds its language without a run; a pack that does not fit the phone's text ends the wait at once (`gave_up`).

*Known behaviours (part C):*

- The percent stays 0 while the pack is queued.
- A long or hung download waits until Cancel.
- A reopen inside the 30 s repair throttle does not wake a napping run, so that read goes on without sound.
- A wake during a store listing, or between a failed listing and the nap, is lost.
- An every-book ask (text swap, network back) makes expected books wait until the follow-up has planned.
- A book the live run planned without waits behind the run's other books.
- A failed book reads at once, while the follow-up may retry it.

*Checks (part C):*

- Joined code (cb59b245e, with part D and Slice 721 part a): the whole `DinoReader.Tests` project on GitHub ran 7102 cases, 7094 passed, 0 failed, 8 skipped (run 51581844137); Worker events tests 123 of 123.
- Joined code, S21, dev app (build key 88e0d9f6ef72): `first-run-voice` passed 3 of 3 (waited 0.8, 0.8 and 0.5 s, then played its clip; read from the log line, not checked by ear) and `pack-no-ask` 1 of 1.
- Before the joins: the `test-map.mjs run` record was green on ea6ff62b0 (the run before the final one executed 10125 cases), Android Debug and Release builds and an iOS compile passed, and on the S21 `first-run-voice` failed 1 of 2 runs before the last two fixes (silent book, its pack came 0.4 s later) and passed 4 of 4 after them.

**D. Packs the app never asks for**
**Touches, part D:** `src/Dino/DinoReader.Core/PackExpectation.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfAudioPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.Core/PackFit.cs` (over 20 lines), `src/Dino/DinoReader.Core/OpenedBookAudio.cs` (over 20 lines), `src/Dino/DinoReader.Core/AudioPackUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/PackFitCheck.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.PackNoAsk.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/dino-voice-queries.md` (under 20 lines), `tools/phone/test-run-checks.ps1` (over 20 lines), `tools/phone/checks/pack-no-ask.ps1` (over 20 lines), `tools/phone/checks/_packnoask.ps1` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [x] **D1.** Probe: on the S21 dev app, reproduce causes 2, 4 and 5 one at a time (a staged update, an English book opened with no `en` pack, a cancelled download) and write which give `no_pack` and whether a reopen repairs it.
- [x] **D2.** Opening a book fetches the pack of the book's own language too, and keeps it on the hourly retry.
- [x] **D3.** A book whose text is behind holds back only the pack that needs the new text; a pack that matches the text on the phone is fetched and played. A `skipped_schema` update no longer holds the other languages.
- [x] **D4.** A download that was cancelled by the app (not by a grown-up's Cancel) is retried at the next open of the book.
- [x] **D5.** Tests for D2 to D4, each failing on today's code.

*Probe result (D1), S21 dev app, unfixed app code, 2026-12-24 06:54 to 06:58 UTC, check `tools/phone/checks/pack-no-ask.ps1`:*

| Cause | First open | Reopened after 30 s |
|---|---|---|
| 4: English book, no `en` pack on the phone | `no_pack`, no pack asked for, silent | the same: not repaired |
| 2: text behind the store (made by a refused `skipped_schema` update), `sv` pack missing | `no_pack`, no pack asked for, silent | the same: not repaired |
| 5: `sv` download cancelled by the app (its language left the list), language chosen again | pack asked for, installed, voice | voice |

- Causes 2 and 4 are real and a reopen does not repair them. Cause 5 repairs itself at the next open on today's code. By the code, the open-book retry skips a cancelled pack only in the book's own language (D2) or when the text is behind (D3).
- Not probed: a book behind because a normal update is staged or its text fetch failed; the code holds its packs at the same line (`ShelfAudioPlan.cs:84`).

*How it is built (part D), decided from the probe and the code, 2026-12-24:*

- D2: the own language counts as expected only when a known listing has a pack in it that this reader can read; with no listing, or none listed, it stays "not expected", so no false "getting the voice" or "failed" message.
- D3: the listing does not say which text a pack is made for; only the downloaded manifest does (its text hashes). So for a book whose text is behind and that has no pack in the language, the pack is fetched and its manifest is checked against the text on the phone before it is installed. It fits: installed and played. It does not fit: thrown away, and not fetched again until the pack version or the phone's text changes. A pack already installed is kept and not replaced while the text is behind.
- D4: no code change unless a failing case is found; a test pins that a download cancelled by the app is asked for again at the next open, and a grown-up's Cancel is not. This test cannot fail on today's code for a family language (D5's "each failing" does not hold for it).

*From review (part D):*

- review read: `reviews/720d-high.md` findings 6/6 "A removed book keeps asking for its own-language run."
- review read: `reviews/720d-check.md` findings 5/5 "Two saves in a row can leave two runs for one language running at once."
- review read: `reviews/720d-check2.md` findings 2/2 "The stopped run's joined scope is applied twice."
- Fixed: 720d-high #1, in commit 484ddf7eb; the second check pass ran after that commit.
- Skipped #2 (`reviews/720d-high.md`): "After a text swap a family language with no pack installed is not planned again." - the filter predates part D and the next book open or app return fetches the pack.
- Skipped #3 (`reviews/720d-high.md`): "The rejected record and `MustFit` apply only while the book is in" - small and not promoted; same behaviour as before part D on that failure path.
- Skipped #4 (`reviews/720d-high.md`): "A pack is downloaded in full when the phone's texts are already known to be null." - only when a book is removed mid-run or has no whole table; it costs one download and nothing wrong is installed.
- Skipped #5 (`reviews/720d-high.md`): "A removed book keeps asking for its own-language run." - nothing is downloaded.
- Skipped #6 (`reviews/720d-high.md`): "The log line still says a behind book's packs wait." - log and comment wording only.
- Skipped #1 (`reviews/720d-check.md`): "Untick then re-tick shows a card for the opened books only, a gap, then a second card." - the card with Cancel does come back, after a short gap only.
- Skipped #2 (`reviews/720d-check.md`): "Every later save restarts a live own-language run that was never a family language." - before the fix the download was stopped for good, so this is not worse.
- Skipped #3 (`reviews/720d-check.md`): "The stopped run's joined scope is applied twice." - the cost is one extra retry.
- Skipped #4 (`reviews/720d-check.md`): "snapshot, but `Stop` retires whatever run is live later." - very narrow race, and the next pass fetches the pack.
- Skipped #5 (`reviews/720d-check.md`): "Two saves in a row can leave two runs for one language running at once." - installs are serialised in `AudioPackStore`, no harm found.
- Skipped #1 (`reviews/720d-check2.md`): "A save restarts a live own-language run even when that language was never in the family." - repeats finding 2 of the first check pass: before the fix the download was stopped for good, so this is not worse.
- Skipped #2 (`reviews/720d-check2.md`): "The stopped run's joined scope is applied twice." - repeats finding 3 of the first check pass: the cost is one extra retry.

*Built (part D):*

- D2: opening a book fetches the pack of its own language too, for that book only, and keeps it on the hourly retry until the pack is in (`OpenedBookAudio`).
- D3: for a book whose text is behind, with no pack installed in the language, the pack is fetched and its manifest is checked against the text on the phone before install (`PackFit`). One that does not fit is thrown away and not fetched again until the pack version or the text changes. An installed pack is kept and not replaced while the text is behind.
- D4: no code change; a test pins it.
- Analytics: `audio_pack_download` has the new outcome `not_fitting` (`worker/events/lists.ts`, test in `worker/events.test.mjs`, described in `docs/analytics/dino-voice-queries.md`).
- New phone check `tools/phone/checks/pack-no-ask.ps1`.

*Changed while building (part D):*

- More files than first planned (the Touches line lists them).
- Review 1 found that saving the story languages stopped an opened book's own voice download for good; now it is restarted quietly (`OpenedBookAudio.DroppedBy`).
- The test map (`.claude/test-map.json`) now lists the three new test classes (`OpenedBookAudioTests`, `PackFitTests`, `PackRejectionsTests`); CI's `test-map-check` failed without them.

*Verified (part D):*

- `test-map.mjs run` exit 0 on `484ddf7eb`: no group ran then, all 30 were skipped as passed earlier with files unchanged or as run by GitHub.
- Android, Windows and iOS (`-p:IncludeIos=true`, compile only) builds 0 errors; Worker typecheck exit 0.
- S21 over USB, dev app, 2026-12-24, check `pack-no-ask` on `484ddf7eb`: causes 2, 4 and 5 all PASS (pack asked for, installed, one download, voice, no `no_pack`). On the unfixed code causes 2 and 4 failed.

**E. Know why an app ended**
**Touches, part E:** `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportJson.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashFacts.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/LaunchFacts.cs` (over 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (over 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashPlatform.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Android/Crashes/AndroidLifecycleTrace.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/Crashes/IosLifecycleTrace.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/Windows/**` (under 20 lines), `worker/crashes.ts` (under 20 lines), `worker/crashes.test.mjs` (over 20 lines), `tools/crashes/**` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [x] **E1.** The unclean-exit report carries the last screen, the minutes in use and whether a memory warning came, as fields the Worker stores, on Android, iOS and Windows.
- [x] **E2.** Probe on the S21 dev app: read ten books in a row and open the picture gallery, recording memory after each; write the numbers here. A leak this shows becomes its own slice.
- [x] **E3.** Tests for the new fields; the two counts of unclean exits (the Worker's reports and `app_crashes`) are compared for one day and the difference explained here.

*Probe result (E2), S21, Debug dev app, build key `a42890dbef4e`, 2026-12-24 11:59 to 12:05 UTC, check `tools/phone/checks/memory-read.ps1`, up to 30 s of each book at 2x, four test books read in turn, MB:*

| When | TotalPssMb | GraphicsMb | NativeMb | DalvikMb |
|---|---|---|---|---|
| start | 566.90 | 34.10 | 148.30 | 36.30 |
| book 1 three-little-pigs | 596.90 | 92.40 | 192.80 | 18.80 |
| book 2 tortoise-and-hare | 592.80 | 104.40 | 205.40 | 22.20 |
| book 3 gingerbread-man | 602.40 | 117.50 | 211.00 | 22.50 |
| book 4 good-enough | 556.60 | 93.50 | 188.80 | 21.80 |
| book 5 three-little-pigs | 596.70 | 112.40 | 206.90 | 20.30 |
| book 6 tortoise-and-hare | 595.90 | 112.30 | 204.50 | 21.20 |
| book 7 gingerbread-man | 608.90 | 119.10 | 209.80 | 22.10 |
| book 8 good-enough | 613.00 | 119.00 | 212.90 | 22.90 |
| book 9 three-little-pigs | 606.90 | 113.40 | 212.30 | 20.50 |
| book 10 tortoise-and-hare | 611.00 | 116.50 | 210.90 | 22.40 |
| gallery | 563.80 | 101.00 | 180.50 | 19.90 |

- No leak seen. Total PSS stayed between 556.6 and 613.0 (start 566.9, gallery 563.8). From its first to its last read a book rose by 6.5 to 18.2 MB, but `good-enough` by 56.4 between its two reads (book 4 was the lowest reading). Memory came down in the gallery. No leak slice is needed.
- Limit: these were short reads of small test books, not whole store books.
- Three earlier runs the same day stopped at the second book or before: the fixture pack named reader version 1, a book was looked up by a name not in its title, and two test books were locked as sold. All are fixed in the check (the first also on `main` by part D).

*Counts compared (E3), the reports the Worker keeps in R2 against `app_crashes`, read 2026-12-24:*

- Dino unclean exits on 2026-12-16: 6 and 6, all matched (Android 1.139.1 once, 1.140.5 five times).
- 2026-12-16 to 2026-12-23: 16 and 16 (Android 12, iOS 4), all matched by received day, platform, version and kind.
- The earlier 14 against 10 could not be reproduced and its cause was not found.
- Both sides count by the day the report arrived, not the day of the exit. Two reports came in with much older exits (1.136.0 from 12-07, 1.129.0 from 11-19), so counting by exit time gives 14 for the same week (inferred, not proven to be the old number).

*From review (part E):*

- review read: `reviews/720e-high.md` findings 4/4 "when memory ran short just before the app died"
- review read: `reviews/720e-check.md` findings 0/0 "A sampled look can now only turn the answer to true"
- review read: `reviews/720e-medium2.md` findings 1/1 "The new test pins the whole construction line of the Debug hook as source text."
- review read: `reviews/720e-medium3.md` findings 2/2 "does not change an already stored language"
- review read: `reviews/720e-medium4.md` findings 2/2 "it only stops the open-book missing-pack trigger"
- review read: `reviews/720e-medium5.md` findings 0/0 "Scope: how the branch's code sits on the merged main."
- review read: `reviews/720e-medium6.md` findings 0/0 "Part C's app diff has no call into the crash code this branch changed"
- Fixed: 720e-high #1, in commit b0c88f434.
- 720e-medium2 #1 no longer applies after the merge of `main`: the test now matches `Schema = ThisReader` only.
- The other small findings are listed under *Small review findings (not fixed) (part E)*.

*Built (part E):*

- E1: an unclean-exit report carries `lastScreen`, `minutesInUse` and `memoryWarning` on Android, iOS and Windows, each left out when unknown.
- The Worker stores them in `app_crashes` as blob13, blob14 and double4 (double4 -1 = unknown; rows older than this change have 0 with both blobs empty).
- A memory warning is "no" only where the system would have told the app (iOS, Android below API 34). Windows and Android 14 and later say yes or unknown.
- The privacy page (`site/dino/privacy.html`) names the fields.
- A crash report of the still running launch does not carry them. A Windows install not from the Store writes nothing.
- E2: new phone check `tools/phone/checks/memory-read.ps1`.
- E3 tests: `tests/Shared/Shared.Tests/Crashes/LaunchUseTests.cs`, new cases in `worker/crashes.test.mjs`, `tools/crashes/pull-crashes.test.mjs` and `tools/crashes/report.test.mjs`. For the check: `InstallAudioPackHook_NamesThisAppsReader` (`ReaderSchemaTests.cs`) and the package id assertions in `tools/phone/test-run-checks.ps1`.
- Analytics: no new usage event.

*Changed while building (part E):*

- More files than first planned (the Touches line lists them).
- Review found that a report could say "no memory warning" when memory ran short just before the app died; now only a system that notifies the app can say "no".
- `.claude/test-map.json`: `ReaderSchemaTests` added to the `dino-scanners` and `dino-other` groups (`test-map-areas.mjs --write`), since its new test reads app source and `test-map-check` failed without it.

*Watch:* once a release holds this, unclean-exit rows in `app_crashes` carry the last screen. It holds nothing open.

**Device check**

- Only the dev app `uk.sirous.dinoreader.dbg` on the S21, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. Never clear or uninstall the store app `uk.sirous.dinoreader`.
- Windows through `tools/desktop-vm`, never the owner's installed Store app.

**Verification**

- `node .github/scripts/test-map.mjs run` is green.
- VM: `dino-store.ps1` with the "Back to the store" path passes ten times in a row on the fixed build, and crashed in A1 on the old one.
- A Windows production build that is ended by force shows one `windows` row in the crash reports at its next start; a Debug or VM build shows none.
- S21 and an iOS simulator build: a book opened right after a clean first run shows the waiting state, then plays with its voice.
- Ninjalog, the week after the release: `detail="premade_audio:no_pack"` outside `language=zh` has no rows from new sessions on the fixed version, and unclean-exit rows carry the last screen.

#### From review (part C)

- Skipped #8 (`reviews/720c-high.md`): "The first-run listen step now holds Continue dim while the demo pack downloads." - small, listed here, not fixed in the part C PR
- Skipped #9 (`reviews/720c-high.md`): "A disk error from the new version lookup escapes `InstallAsync`." - small, listed here, not fixed in the part C PR
- Skipped #2 (`reviews/720c-check.md`): "`pack_wait` is also sent for the onboarding demo read, which the other reading counts leave out." - small, listed here, not fixed in the part C PR
- Skipped #3 (`reviews/720c-check.md`): "The reported seconds include the time the read was held after the download ended." - small, listed here, not fixed in the part C PR
- Skipped #4 (`reviews/720c-check.md`): "A pack already in when the book opens still fails the check on a working build." - small, listed here, not fixed in the part C PR
- Skipped #2 (`reviews/720c-check2.md`): "A book the live run planned without is fetched only after all the others." - small, listed here, not fixed in the part C PR
- Skipped #3 (`reviews/720c-check2.md`): "A wake that arrives while the listing request is in flight is lost." - small, listed here, not fixed in the part C PR
- Skipped #4 (`reviews/720c-check2.md`): "`MayRun` now runs before the run is retired." - small, listed here, not fixed in the part C PR
- Skipped #1 (`reviews/720c-check3.md`): "A very narrow window where a read starts silent although its pack is retried at once." - small, listed here, not fixed in the part C PR
- Skipped #2 (`reviews/720c-check3.md`): "The new call to `Handled` in `FetchAllAsync` has no test of its own" - small, listed here, not fixed in the part C PR
- Skipped #2 (`reviews/720c-check5.md`): "every save of the story languages cancels and restarts a live run of an opened book's own language" - small, listed here, not fixed in the part C PR
- Skipped #1 (`reviews/720c-check6.md`): "the catalogue has no `purchase` or `store:acknowledge_failed` row from Slice 721." - small, listed here, not fixed in the part C PR
- Skipped #2 (`reviews/720c-check6.md`): "the summary sentence says a `fallback` row has no `double4`" - small, listed here, not fixed in the part C PR
- Applied: `reviews/720c-high.md` #1 to #6 (important) and #7 (small); `reviews/720c-check.md` #1 (important); `reviews/720c-check2.md` #1 (important); `reviews/720c-check5.md` #1 (small, `not_fitting` added to `docs/analytics/events.md` in cb59b245e).
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-high.md` findings 9/9 "A skip during the wait drops the pending read; nothing ever plays."
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check.md` findings 4/4 "is never moved to the front of the shelf run"
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check2.md` findings 4/4 "An ask outlives the book's handling, so a failed pack keeps the read waiting."
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check3.md` findings 2/2 "A very narrow window where a read starts silent"
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check5.md` findings 2/2 "the `audio_pack_download` row lists part C's details but not part D's `not_fitting`."
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check6.md` findings 2/2 "the catalogue has no `purchase` or `store:acknowledge_failed` row from Slice 721."

#### Small review findings (not fixed) (part C)

- src/Dino/DinoReader.App/OnboardingListenPage.cs:464 The first-run listen step now holds Continue dim while the demo pack downloads (reviews/720c-high.md #8)
- src/Dino/DinoReader.App/AudioPackStore.cs:706 A disk error from the new version lookup escapes `InstallAsync` (reviews/720c-high.md #9)
- src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:104 `pack_wait` is also sent for the onboarding demo read, which the other reading counts leave out (reviews/720c-check.md #2)
- src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:82 The reported seconds include the time the read was held after the download ended (reviews/720c-check.md #3)
- tools/phone/checks/first-run-voice.ps1:43 A pack already in when the book opens still fails the check on a working build (reviews/720c-check.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:536 A book the live run planned without is fetched only after all the others (reviews/720c-check2.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:606 A wake that arrives while the listing request is in flight is lost (reviews/720c-check2.md #3)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:534 `MayRun` now runs before the run is retired (reviews/720c-check2.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 A very narrow window where a read starts silent although its pack is retried at once (reviews/720c-check3.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 The new call to `Handled` in `FetchAllAsync` has no test of its own (reviews/720c-check3.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:452 Saving the story languages restarts an opened book's own-language download; came with part D (reviews/720c-check5.md #2)
- docs/analytics/events.md:5 No `purchase` or `store:acknowledge_failed` row, from Slice 721 part a (reviews/720c-check6.md #1)
- docs/analytics/dino-voice-queries.md:10 Says `fallback` has no `double4` while line 8 differs (reviews/720c-check6.md #2)

#### Not yet verified (part C)

- [owner] Part C: the wait on an iOS simulator or iPhone.
- [session] Part C: the wait on Windows, through `tools/desktop-vm`.
- [owner] Part C: opening a book with no network on a phone (the network is never cut there; unit tests cover the decision).
- [phone] Part C: Cancel of the wait on a phone (unit tests cover the decision).

#### For CLAUDE.md (part C)

- `src/Dino/DinoReader.App/CLAUDE.md`: a shelf run marks a book done with `run.Handled(id)`, never only `Pending.Remove`, or an ask that joined the run keeps a waiting read on screen until the follow-up run (`ShelfAudioPacks.cs`, `ShelfRunBook.cs`). (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

## Review

Part A.

- `D:/ReadTheStupidText-worktrees/reviews/s720a-high.md` (level high): 1 important, fixed (`Select-CardOf` threw on an empty row); 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s720a-check.md`: 0 important; 1 small, fixed in the device-fix round (`Wait-LikeCards` read any UI Automation error as an empty row).
- `D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md` (level medium, the device-check fixes): 0 important, 4 small, none fixed.

Part E.

- `D:/ReadTheStupidText-worktrees/reviews/720e-high.md` (level high): 1 important, fixed; 3 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/720e-check.md` (level medium, the fix): 0 important, no findings.
- `D:/ReadTheStupidText-worktrees/reviews/720e-medium2.md` (level medium, the device fix): 0 important, 1 small, no longer applies.
- `D:/ReadTheStupidText-worktrees/reviews/720e-medium3.md` (level medium, the memory check): 0 important, 2 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/720e-medium4.md` (level medium, the memory check): 0 important, 2 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/720e-medium5.md` (level medium, after the merge of `main`): 0 important, no findings.
- `D:/ReadTheStupidText-worktrees/reviews/720e-medium6.md` (level medium, after the merge of part C): 0 important, no findings.

*From review (part A):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s720a-high.md` findings 2/2 "Whether it triggers depends on the home card order"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s720a-check.md` findings 1/1 "so a passing UI Automation error reads as an empty row"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md` findings 4/4 "Seconds are recorded only for rounds that finish"
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s720a-high.md`): "It passes only because the condition and the call are on different lines" - rated small; `Find-LikeCards` writes its own `FindAll` by name because it needs tree order.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md`): "A one-off UI Automation error while a page is being drawn now fails the check" - rated small, in the check script only, and VM run 2 passed.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md`): "The grid failure message reads the grid again after the 10 s wait" - rated small, in the check script only, and VM run 2 passed.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md`): "Later All books rounds do not confirm the opened page is the chosen book" - rated small, in the check script only, and VM run 2 passed.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s720a-check-2.md`): "Seconds are recorded only for rounds that finish" - rated small, in the check script only, and VM run 2 passed.

Part C findings files (part C, from the part C PR):

- `D:\ReadTheStupidText-worktrees\reviews\720c-high.md`: 6 important, all fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check.md`: 1 important, fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check2.md`: 1 important, fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check3.md`: 0 important.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check4.md`: merge of parts A and B, 0 important.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check5.md`: merge of part D, 0 important, 2 small.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check6.md`: merge with Slice 721 part a, 0 important, 2 small.

#### Small review findings (not fixed) (part A)

- 5 lines, moved to docs/plan/small-findings.md

#### For CLAUDE.md (part A, lifted 2026-12-24)

- `src/Dino/DinoReader.App/CLAUDE.md`: on Windows a page pop ends inside WinUI's `Loaded` event of the page returned to, and every `await` after the pop goes on in that same call; taking views out there kills the app. Wait for the UI thread's next turn first (`PageReturnedAsync`, `Store/StorePage.Preview.cs`). (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

#### For CLAUDE.md (part B, lifted 2026-12-24)

For `src/Shared/Sirous.Reading.Mobile.Shared/CLAUDE.md`:

- Any code that can run on Windows writes to the crash report's rolling log with `RollingFileSystemLog.ToCurrentScrubbed()`, never `ToCurrent()`: Windows paths hold the user's name. (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

#### Not yet verified (part B)

- [session] A real Microsoft Store install ended by force shows one `windows` row in the crash reports at its next start. Needs a Store release with this code and the Worker live; it cannot be run on the VM's side-loaded package.
- [session] On a Store install, a native access violation gives an `unclean_exit` row with the last screen. Only a forced end was run (on the VM, where nothing may be kept).
- [session] On a Store install, sign-out, shutdown and an in-app Store update give no false unclean exit.
- [session] The registration of `WindowsSystemLog` in `MobileSharedServices.Windows.cs` has no unit test; it was only compiled and started on the VM.
- Met 2026-12-24: part B's Worker change and privacy page are live. The Worker is deployed from 77f1e200b and https://dino.elinsoft.co.uk/privacy shows 24 December 2026 and "Crash reports (Android, iPhone and Windows)".

#### Small review findings (not fixed) (part B)

- 7 lines, moved to docs/plan/small-findings.md

#### For CLAUDE.md (part D, lifted 2026-12-24)

For `src/Dino/DinoReader.App/CLAUDE.md`, replacing the bullet that starts "Audio packs follow only the family's languages" (it says "never the book's written language", which is now wrong):

- Audio packs follow the family's languages (Slice 267: docs/plan/slices/267-dino-old-voice-and-wizard-buttons.md): main plus story languages (`AudioPackDue`, `StoreClient.WantedPacks`, so a book's download never adds its written language); `ShelfAudioPacks.Resume` runs for each on every cold start. An opened book also gets its own language's pack, for that book only (`OpenedBookAudio`). A book whose text is behind the store's gets a pack only when none is installed in that language, and keeps it only if `PackFit` says its manifest fits the text on the phone. (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

#### Not yet verified (part D)

- [phone] iOS: compiled only; the `pack-no-ask` behaviour on an iPhone or simulator is untried.
- [phone] Saving the story languages during an opened book's own-language download on a device: only `OpenedBookAudio.DroppedBy` has a unit test, the wiring in `ShelfAudioPacks` has none.
- [phone] A book behind because a normal update is staged or its text fetch failed: the device run made it behind through a refused `skipped_schema` update only.
- [session] `src/Dino/DinoReader.App/Testing/TestStore.cs` `FixtureListing` lists the fixture pack without a reader schema (only the `store-pack-schema` and `list-audio-pack` hooks set one), so other Debug flows that expect a test-store pack are probably broken since reader schema 2. Not checked.
- [session] The Worker's `not_fitting` outcome is not live from this merge (skip marker): it waits for the next Workers Builds run of `main`.

#### Small review findings (not fixed) (part D)

- 9 lines, moved to docs/plan/small-findings.md
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:467 two saves in a row can leave two runs for one language running at once (reviews/720d-check.md #5)

#### For CLAUDE.md (part E)

For `worker/CLAUDE.md`, in the bullet that starts "Crash and error reports from the phone apps" (line 53):

- An unclean-exit report also carries `lastScreen`, `minutesInUse` and `memoryWarning`, left out when unknown; `app_crashes` stores them as blob13, blob14 ("true"/"false") and double4. In a query always drop double4 = -1 (unknown); a 0 is real only where blob13 or blob14 is non-empty (older rows have 0 with both blobs empty). The app state on an unclean exit is read from the launch that ended, not only from a running one. (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

For the check lists in `tools/phone/README.md` and `tools/CLAUDE.md`:

- `memory-read` (Dino, Debug): ten book reads in a row (four test books in turn), then the picture gallery, with the app's memory after each. (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

For `STORE.md` line 895, the list of what a crash report holds: add `lastScreen`, `minutesInUse` and `memoryWarning` (unclean exits, when known).

#### Not yet verified (part E)

- [phone] The new fields in a real unclean-exit report from an Android device: the Debug build's reporter is off without the crash stub.
- [phone] The new fields on iOS: compiled only, before the merge of `main`.
- [session] The new fields on a Windows Store install: the test VM's side-loaded package keeps nothing.

#### Small review findings (not fixed) (part E)

- worker/crashes.ts:10 the documented query rule for double4 keeps the -1 unknown rows and drops a real 0 whose memory answer is unknown; it should say always drop -1, and 0 counts only where blob13 or blob14 is non-empty (reviews/720e-high.md #2)
- STORE.md:895 and worker/CLAUDE.md:53 the lists of what a crash report holds lack the three new fields (reviews/720e-high.md #3)
- src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs:373 minutes in use may stop counting after a return that raises only Resumed; unconfirmed (reviews/720e-high.md #4)
- tools/phone/test-run-checks.ps1:688 a change to the test books only does not run the package id check (reviews/720e-medium3.md #2)
- tools/phone/checks/memory-read.ps1:74 `skip-first-run` does not change a stored language other than `fa` (reviews/720e-medium3.md #1)
- tools/phone/checks/memory-read.ps1:13 the comment says hiding the listing keeps the fixture packs in place; it only stops the open-book trigger (reviews/720e-medium4.md #1)
- tools/phone/checks/memory-read.ps1:12 the comment says no record is written, but the import before it records the books (reviews/720e-medium4.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.cs:450 `FixtureListing` sets no reader schema; also in *Not yet verified (part D)* (noted in reviews/720e-medium2.md, not a numbered finding)
