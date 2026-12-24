### Slice 720 — Dino: the week's crashes and silent books (Windows store crash, Windows crash reports, reading before the voice is in)
**Product:** Dino

*In progress: part C built 2026-12-24 ([PR #2444](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2444)), not merged; parts A, B, D and E not built.*

**Untried:** the Windows crash on "Back to the store" after a free preview has been read from the event log only, never reproduced; and none of the "no audio pack" causes below has been reproduced on a device.

**Touches:** `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Preview.cs` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (over 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryVoicing.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.Core/PackExpectation.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfAudioPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportJson.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines)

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

- [ ] **A1.** Run the probe: on the test VM with a test book package, script grown-up gate, Store, a book page, preview, end sheet, "Back to the store" (`PreviewEndBack`), ten times; write here whether it crashes, how often, and the event-log stack.
- [ ] **A2.** Fix the close of the book page on that path (the row cards are released while the page is still leaving the reading page; the cause is written here once A1 shows it). Query context7 for the WinUI and MAUI calls first.
- [ ] **A3.** `dino-store.ps1` takes the "Back to the store" path and the Buy and Dino Plus exits of the preview end sheet, and fails on a dead app.

**B. Windows sends crash reports**
**Touches, part B:** `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (under 20 lines)
**Waits for:** none

- [ ] **B1.** The Windows app records an unhandled exception and an unclean exit and sends the report at its next start, as Android and iOS do, with platform `windows`. Production store builds only: never Debug, the VM, the `DinoReaderPcTest` package or a CI build.
- [ ] **B2.** The Worker accepts and stores the Windows report; a test covers it. A native access violation that kills the process is reported as an unclean exit with the last screen.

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

*Known behaviours (part C):*

- The percent stays 0 while the pack is queued.
- A long or hung download waits until Cancel.
- A reopen inside the 30 s repair throttle does not wake a napping run, so that read goes on without sound.
- A wake during a store listing, or between a failed listing and the nap, is lost.
- An every-book ask (text swap, network back) makes expected books wait until the follow-up has planned.
- A book the live run planned without waits behind the run's other books.
- A failed book reads at once, while the follow-up may retry it.

*Checks (part C):*

- The `test-map.mjs run` record is green on ea6ff62b0. The final run skipped all 27 groups as already passed with unchanged files; the run before it executed 10125 cases.
- Android Debug and Release builds and an iOS compile passed.
- S21, dev app: `first-run-voice` failed 1 of 2 runs before the last two fixes (the book was silent, its pack came 0.4 s later). After them 4 of 4 passed: each run waited 0.7 to 1.0 s and then played its premade clip (read from the log line, not checked by ear).

**D. Packs the app never asks for**
**Touches, part D:** `src/Dino/DinoReader.Core/PackExpectation.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfAudioPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)
**Waits for:** none

- [ ] **D1.** Probe: on the S21 dev app, reproduce causes 2, 4 and 5 one at a time (a staged update, an English book opened with no `en` pack, a cancelled download) and write which give `no_pack` and whether a reopen repairs it.
- [ ] **D2.** Opening a book fetches the pack of the book's own language too, and keeps it on the hourly retry.
- [ ] **D3.** A book whose text is behind holds back only the pack that needs the new text; a pack that matches the text on the phone is fetched and played. A `skipped_schema` update no longer holds the other languages.
- [ ] **D4.** A download that was cancelled by the app (not by a grown-up's Cancel) is retried at the next open of the book.
- [ ] **D5.** Tests for D2 to D4, each failing on today's code.

**E. Know why an app ended**
**Touches, part E:** `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportBuilder.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/CrashReportJson.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/**` (over 20 lines), `tools/phone/checks/**` (over 20 lines)
**Waits for:** none

- [ ] **E1.** The unclean-exit report carries the last screen, the minutes in use and whether a memory warning came, as fields the Worker stores, on Android, iOS and Windows.
- [ ] **E2.** Probe on the S21 dev app: read ten books in a row and open the picture gallery, recording memory after each; write the numbers here. A leak this shows becomes its own slice.
- [ ] **E3.** Tests for the new fields; the two counts of unclean exits (the Worker's reports and `app_crashes`) are compared for one day and the difference explained here.

**Device check**

- Only the dev app `uk.sirous.dinoreader.dbg` on the S21, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. Never clear or uninstall the store app `uk.sirous.dinoreader`.
- Windows through `tools/desktop-vm`, never the owner's installed Store app.

**Verification**

- `node .github/scripts/test-map.mjs run` is green.
- VM: `dino-store.ps1` with the "Back to the store" path passes ten times in a row on the fixed build, and crashed in A1 on the old one.
- A Windows production build that is ended by force shows one `windows` row in the crash reports at its next start; a Debug or VM build shows none.
- S21 and an iOS simulator build: a book opened right after a clean first run shows the waiting state, then plays with its voice.
- Ninjalog, the week after the release: `detail="premade_audio:no_pack"` outside `language=zh` has no rows from new sessions on the fixed version, and unclean-exit rows carry the last screen.

#### From review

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
- Applied: `reviews/720c-high.md` #1 to #6 (important) and #7 (small); `reviews/720c-check.md` #1 (important); `reviews/720c-check2.md` #1 (important).
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-high.md` findings 9/9 "A skip during the wait drops the pending read; nothing ever plays."
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check.md` findings 4/4 "is never moved to the front of the shelf run"
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check2.md` findings 4/4 "An ask outlives the book's handling, so a failed pack keeps the read waiting."
- review read: `D:/ReadTheStupidText-worktrees/reviews/720c-check3.md` findings 2/2 "A very narrow window where a read starts silent"

#### Small review findings (not fixed)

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

#### Not yet verified

- [owner] Part C: the wait on an iOS simulator or iPhone.
- [session] Part C: the wait on Windows, through `tools/desktop-vm`.
- [owner] Part C: opening a book with no network on a phone (the network is never cut there; unit tests cover the decision).
- [phone] Part C: Cancel of the wait on a phone (unit tests cover the decision).

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: a shelf run marks a book done with `run.Handled(id)`, never only `Pending.Remove`, or an ask that joined the run keeps a waiting read on screen until the follow-up run (`ShelfAudioPacks.cs`, `ShelfRunBook.cs`). (Slice 720: docs/plan/slices/720-dino-week-crashes-and-silent-books.md)

## Review

Part C findings files:

- `D:\ReadTheStupidText-worktrees\reviews\720c-high.md`: 6 important, all fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check.md`: 1 important, fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check2.md`: 1 important, fixed.
- `D:\ReadTheStupidText-worktrees\reviews\720c-check3.md`: 0 important.
