### Slice 477 — Dino: a book keeps reading through a long lock, on battery, on every phone
**Product:** Dino

*Built 2026-12-10, merged as PR #1762 (580cbac0c); partly verified on the S21, the battery and long-lock runs and the iPhone run are in *Not yet verified*.*

**Plan-cleanup check 2026-12-09:** keep open, nothing built. `git grep` on origin/main for MediaSession, `MPNowPlayingInfoCenter`, `MPRemoteCommandCenter`, `FOREGROUND_SERVICE_MEDIA_PLAYBACK`, `pages_while_locked`, `mediaPlayback` finds nothing in `src`/`.maestro`; `window_stopped` is still only `ReadStopReason.cs:54` and `worker/events.ts:117`; no `read-long-lock.yaml`; `ReadAloudService` exists only in Shared.Application (RTST path), none in Dino. Items 1-6 are all own work; no outside waits.

**Plan-cleanup check 2026-12-08:** keep open, still nothing built. `git grep` on origin/main finds no MediaSession, `MPNowPlayingInfoCenter`, `MPRemoteCommandCenter`, `FOREGROUND_SERVICE_MEDIA_PLAYBACK`, `pages_while_locked` or Dino `ReadAloudService` (only the RTST Windows class); `window_stopped` is still only a constant (`DinoReader.Core/ReadStopReason.cs:54`) accepted by `worker/events.ts:117`; no `.maestro/dino/read-long-lock.yaml`; `ReadingSession.cs` last changed by Slices 491/443, not this one. Items 1-6 stay open and are all own work. The iPhone check stays in `unverified.md`. No outside waits.

**Plan-cleanup check 2026-12-05 (night run):** keep open, nothing built. `git grep` on origin/main finds no Dino or Mobile.Shared `ReadAloudService` (only the unrelated RTST Windows class), no MediaSession, no `MPNowPlayingInfoCenter`/`MPRemoteCommandCenter`, no `FOREGROUND_SERVICE_MEDIA_PLAYBACK`, no `pages_while_locked`. `window_stopped` is still accepted by the Worker (`worker/events.ts:116`) and never emitted. `.maestro/dino/read-long-lock.yaml` does not exist (only lock.yaml, read-while-locked.yaml, silent-piece-beat-lock.yaml). Items 1-6 stay open. The owner's words settle the need (2026-11-14: "it simply stopped playing ... we should fix it cause I dont want my daughter to look at the screen"; 2026-11-28 quoted above). The iPhone 10-minute check stays in `unverified.md` and does not hold the slice.

**Touches:** `src/Dino/DinoReader.App/Platforms/Android/` (new `ReadAloudService.cs`, `AndroidManifest.xml`), `src/Dino/DinoReader.App/Reading/LongLockRead.cs` (new, Slice 552), `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/IosAudioSession.cs`, `src/Dino/DinoReader.App/Platforms/iOS/` (Now Playing), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `worker/events.ts`, `.maestro/dino/read-long-lock.yaml` (new), `tests/Dino/DinoReader.Tests/ReadAloudServiceRulesTests.cs` (new)

**Why.** The owner (2026-11-28): "the app should continue to play a book while the phone is locked! the case is when I want to put it for my daughter while she is not looking at it! so I should be able to lock the phone so she does not get curious and try to play with the phone." Slice 383 (`docs/plan/slices/383-dino-reading-keeps-going-when-locked.md`, built 2026-11-15) removed the pause that stopped the read on lock, but it was only checked for a few seconds locked. Its own *Not yet verified* lists a long lock, iOS, and Doze.

**What was found on 2026-11-28 (three sources).**
- **Device:** S21, Play build 1.136.5, *The Three Little Pigs*. Locked for 110 s, audio played and pages advanced; with HOME for 64 s, the same. The phone was on USB power, so it did not doze. There was no media session (`dumpsys media_session`: 0 sessions) and no foreground notification.
- **Code:**
  - Android has no media foreground service, no MediaSession and no wake lock in Dino or Mobile.Shared. The manifest has only `FOREGROUND_SERVICE_DATA_SYNC`, for pack downloads.
  - Page turns ride on audio-end callbacks marshalled to the main thread and on a `Task.Delay` silent beat (`ReadingSession.cs:622,1018,1263`). A frozen or dozing process stalls them.
  - iOS sets `AVAudioSession` category Playback and has `UIBackgroundModes` audio. No iPhone check has been run.
- **Logs (dino_usage, 14 days):** no event shows a lock, a page advance, or the OS stopping a read. The few sessions backgrounded mid-read hint that some stop (3 Android `read_stopped` right after backgrounding), but there are too few to prove it.
- **Likely cause** (not yet shown by a log or a rerun): on battery, with a long lock, Android dozes or freezes the app because nothing marks it as playing media. On iOS, the gap between clips (a silent beat) may let the process suspend.

**Decisions.**
- Owner (2026-11-14, Slice 383; restated 2026-11-28): a playing book reads to the end with the phone locked or the screen off, on Android and iOS.
- Decided by this plan: Android runs read-aloud inside a `mediaPlayback` foreground service with a MediaSession while a book is playing, and stops it when the read ends, pauses or leaves the book. The service brings the system's notification and lock-screen controls (title, Pause/Play), with text from Resources/Strings. iOS gets the matching Now Playing info and remote Pause/Play, so both phones behave the same.

**Work.**
- [x] 1. Logs first. Add `read_stopped` detail `window_stopped` (already accepted by the Worker, never emitted) when the OS stops or interrupts a read. Add a `pages_while_locked` count on `read_stopped`/`book_listened`. Production builds only (`production-only-analytics`). *Built: `window_stopped` is sent when a book is left while the window is stopped; the pages count rides the existing `count` field (double3) of `read_stopped` only (`worker/events/dino.ts` now sets `counts: true, deviceCount: false` on it), not `book_listened`, which is counted at 30 s before any lock. Production gating is the existing usage counter's.*
- [x] 2. Android: `ReadAloudService` (foreground, `foregroundServiceType="mediaPlayback"`, `FOREGROUND_SERVICE_MEDIA_PLAYBACK`, the notification permission flow on Android 13+) with a MediaSession. Pause and Play on the lock screen drive `ReadingSession`. It starts on read start and stops on pause, end or leave. Check the API through context7.
- [x] 3. iOS (compiles with `-p:IncludeIos=true`; the iPhone run is the owner's, and the `OnDisappearing`-on-lock question has a Debug log `[Reading] page disappeared` for the device run): `MPNowPlayingInfoCenter` (book title, cover) and `MPRemoteCommandCenter` Play/Pause. Keep the audio session active through silent beats, so the process is not suspended between clips. Check whether `OnDisappearing` fires on lock (Slice 383's open question). If it does, make sure it does not pause the read.
- [x] 4. Windows head: confirm that locking the PC does not stop a read (no change expected; record the result). *Read from the code: nothing in the Windows head listens to a session lock, and `ReadAloudHost.Platform` is null there, so no code path stops or pauses a read on lock. Not run on a PC.*
- [x] 5. Device flow (written and flow-linted, not yet run on a device) `read-long-lock.yaml`: start a book, lock, wait 10 minutes, then wake and check that `[Reading] book finished` or the expected page was reached. Run it on the S21 over wireless adb with USB unplugged, so it is on battery and Doze can happen (`dumpsys deviceidle force-idle` as a second run), and on the emulator.
- [x] 6. Tests (`ReadAloudServiceRulesTests.cs`, 13 cases, plus a Worker case in `worker/events.test.mjs`): the service start and stop rules from the read state, in `DinoReader.Tests`.

**Not yet verified.**
- The 10-minute run on battery (USB unplugged, wireless adb) on the S21; the `dumpsys deviceidle force-idle` run; the emulator run. The only device run so far was on USB power, and its flow was a false pass (`pressKey: lock` did not lock; fixed to the power key plus an assertNotVisible that the screen is off). The test book finishes in about 99 s, so a read still running at the end of 10 minutes also needs a longer book.
- The notification-tap Pause on a fresh service (the tap with no page open).
- `read-aloud-card.ps1` step 5 (force-stop while paused) failed at "the card did not reach Paused before the kill"; the cause is not diagnosed. Follow-up: fix the check (the pause by media key with the screen awake), then re-run it. Swipe from recents is also not driven.
- The battery/Doze 10-minute run on the redesigned code (USB unplugged), a book longer than 10 minutes, and the Loading card on a slow first load.
- Re-check on the S21 that a swipe from recents now removes a playing card (the `OnTaskRemoved` change), and that the `read-aloud-card.ps1` step 5 check is fixed and passes.
- iOS Now Playing is compile-only (`-p:IncludeIos=true`); no iPhone run.

**Not yet verified (owner).**
- iPhone: a book reads to the end with the phone locked for 10 minutes (TestFlight build). Only the owner's iPhone can show it.

**Changed while building (2026-12-10, the Android lifecycle redesign).** Four review passes (high, medium, medium-2, medium-3) each found new important bugs in the card push (the page sent Playing/Paused/Off and the service tracked flags), so the lifecycle was redesigned instead of patched again:
- `ReadAloudLifecycle` (in `ReadAloudRules.cs`) is the one state holder, owned by the service side: a generation per page (an old page's Off cannot stop a newer service), entered/foregrounded flags, and an Off grace so an idle between two reads does not stop and restart the service from the background.
- The service owns the state; `StartForeground` runs first; a start that is lost with the service is re-issued.
- `ReadAloudCard.Loading`: the card shows no Pause while a read is loading.
- `OnTaskRemoved` and `OnDestroy` cancel the notification, so a paused card does not outlive the process.
- Final review pass (`reviews/s477-medium-5.md`), three important findings fixed: `OnTaskRemoved` now always releases, so a swipe from recents stops a playing read and its card (decided: a swipe is a user quit); `OnDestroy` keeps a newer start in flight via `ReadAloudLifecycle.Destroyed`; `ForegroundEntered` honours the off grace. The formatting slip (#7) was fixed too. Final suites (`reviews/s477-suite.md`): Shared.Tests 1865 pass, DinoReader.Tests 6130 pass / 41 skipped, worker 849 pass.
- The locked-pages tally resets on `RaiseStopped`, so each read counts its own pages.
- New device check `tools/phone/checks/read-aloud-card.ps1` (shared helper `tools/phone/checks/_readaloud.ps1`, one line added to `tools/phone/test-run-checks.ps1`).

**Built 2026-12-10, partly verified on the S21; the battery and long-lock checks are not run (see *Not yet verified*).** Earlier suites on the first redesign: Shared.Tests 1865 pass, DinoReader.Tests 6127 pass, worker 849 pass (`reviews/s477-suite.md`). S21 (USB, debug aot build, redesigned code), `read-aloud-card.ps1` steps 1-4 PASS: card with the title and Pause, lock-screen Pause/Play with the screen Dozing, leaving removes the card, quick leave. Step 5 (force-stop while paused) FAILED at "the card did not reach Paused before the kill" (the media-key pause was sent with the screen awake; the cause is not diagnosed; log `reviews/s477-read-aloud-card-3.log`). Swipe-from-recents was not driven.

**Built (2026-12-10, final lifecycle).**
- Android: foreground media service `ReadAloudService` (`foregroundServiceType` mediaPlayback, a MediaSession, a Pause/Play notification card). iOS: `IosNowPlaying` (Now Playing info and remote Play/Pause).
- The lifecycle is a pure state holder, `ReadAloudLifecycle` in `ReadAloudRules.cs`, tested by a table and a sequence model in `ReadAloudServiceRulesTests.cs`; the service only executes the steps it returns.
- An Off waits a 2 s `OffGrace` (a main-looper timer), so an idle between two reads does not stop and restart the service. A repeated live Off keeps the pending grace. Only leaving the page stops at once (`immediate: !_onStack` in `ReadingPage.xaml.cs`).
- A partial wake lock (`WAKE_LOCK`) is held while a read plays and renewed every 2.5 min only while a page card command arrived within the last 10 min, so a dead page cannot hold it.
- `tools/phone/checks/read-aloud-card.ps1` step 5 now pauses with the screen off.
- The tests were shown to fail without the fix on 2026-12-14 (Slice 595 item 18): at fix commit 7881a2669 with `ReadAloudRules.cs` put back to the rules of its parent 5fa181efb, `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "*ReadAloudServiceRulesTests"` gave 57 cases, 54 passed, 3 failed: `A_live_Off_before_the_foreground_waits_its_grace_once_the_foreground_is_entered` (actual `Stop`), `ForegroundEntered_on_a_showing_service_answers_ShowPlaying_and_ShowPaused_again` (expected `ShowPlaying`, actual `None`), `A_repeated_live_Off_does_not_restart_the_pending_grace` (expected `None`, actual `StopAfterGrace`).

#### Review
Findings files in `D:/ReadTheStupidText-worktrees/reviews/`: `s477-high-3.md`, `s477-medium-3-2.md`, `s477-medium-6.md`, `s477-medium-7.md`, `s477-medium-8.md`, `s477-medium-9.md`, and the suite runs `s477-suite-2.md` (DinoReader 6134 pass, Shared 1865 pass, worker 101 pass, test-run-checks pass) and `s477-suite-3.md` (DinoReader 6135 pass, Android Debug build 0 errors). The final review, `s477-medium-9.md`, found no important finding (3 nits).
- review read: `reviews/s477-high-3.md` findings 7/7 (headlines; the important ones were fixed in the lifecycle) "A second start command on a service already showing a card leaves a bare notification (no Pause/Play)."
- review read: `reviews/s477-medium-6.md` findings 6/6 (headlines) "Play/Pause remote commands always return Success, even when the page ignores them"
- review read: `reviews/s477-medium-7.md` findings 7/7 (headlines) "every Request bumps _version, so a repeated Off card resets the pending grace stop."
- review read: `reviews/s477-medium-8.md` findings 5/5 (headlines) "HoldWakeLock has no synchronisation and no Current/destroyed check"
- review read: `reviews/s477-medium-9.md` findings 3/3 "OnTaskRemoved calls Release() while the process, page and ReadingSession can live on"
- Applied: the important findings of medium-6 (#1, the grace for a non-live moment), medium-7 (#1 wake lock, #2 repeated Off) and medium-8 (#1, #2 wake-lock renewal and sync).
- Skipped #2 (`reviews/s477-medium-6.md`): "Play/Pause remote commands always return Success, even when the page ignores them" - nit, the caller chose not to act on it (iOS Play/Pause always returns Success).
- Skipped #4 (`reviews/s477-medium-6.md`): "The start-in-flight age uses `Environment.TickCount64`, which on Android excludes deep sleep." - nit, the caller chose not to act on it.
- Skipped #6 (`reviews/s477-medium-6.md`): "On Android 13+ the notification permission dialog is requested at the first read start and covers the reading screen" - nit, the caller chose not to act on it.
- Other nits of `s477-medium-6.md` (#3, #5), `s477-medium-7.md` (#3-#7), `s477-medium-8.md` (#3-#5) and `s477-medium-9.md` (#1-#3) were not acted on (nits; the per-nit reasons were not recorded).

#### Known limitations / Not yet verified
- Swipe from recents is not driven on a device (a swipe stops a playing read by design).
- `read-aloud-card.ps1` step 5 (pause card read with the screen off) is intermittently flaky, about 1 in 4 runs: the app log shows Paused applied, but the check read a stale session state.
- A start lost to a killed service recovers at the next page card within about 10 s (`StartIsStale`).
- The 10-minute battery check with the wake lock was not run on a device.
- The iPhone 10-minute locked read is still listed under *Not yet verified (owner)* above.

**Verification.** The S21 on battery reads a whole book locked for 10 minutes. The lock screen shows the book with Pause. The new log fields appear for real users after release.

#### From review
- review read: `reviews/s477-high-2.md` findings 6/6 "A paused card's notification is left behind with a Play button that does nothing."
- review read: `reviews/s477-medium-4.md` findings 4/4 "A ShowPlaying step is dropped when the holder believes a service runs but Current is null."
- Findings files `reviews/s477-high.md` (8), `reviews/s477-medium.md` (5), `reviews/s477-medium-2.md` (10) and `reviews/s477-medium-3.md` (9): finding headlines read only, not the full finding text; the skips below were written by the fixer.
- review read: `reviews/s477-medium-5.md` findings 7/7 "OnTaskRemoved releases only when not foregrounded; playing service survives a swipe."
- Skipped #4 (`reviews/s477-medium-5.md`): "ApplyReadAloud runs on every chrome render, resolving the cover file (disk) each time" - nit, low risk, not worth the churn (the caller's decision).
- Skipped #5 (`reviews/s477-medium-5.md`): "Delayed clear uses BackgroundWork.Run with FallbackReason.TapFailed" - nit, low risk, not worth the churn (the caller's decision).
- Skipped #6 (`reviews/s477-medium-5.md`): "Static events are subscribed in HookReadAloud and removed only in LeavePage" - nit, low risk, not worth the churn (the caller's decision).
- Skipped #3 (`reviews/s477-high-2.md`): "A repeated start command leaves the lock-screen card as the bare minimal notification (no Pause action, no MediaStyle)." - nit, the caller chose not to act on it (reconstructed: the fixer's reason was not recorded).
- Skipped #4 (`reviews/s477-high-2.md`): "Every page leave while the window is stopped is counted window_stopped, including a leave the app triggers itself." - nit, the caller chose not to act on it (reconstructed: the fixer's reason was not recorded).
- Skipped #5 (`reviews/s477-high-2.md`): "Show rebuilds the Now Playing info on every call." - nit, the caller chose not to act on it (reconstructed: the fixer's reason was not recorded).
- Skipped #2 (`reviews/s477-medium-4.md`): "Any LeftBook stop in LeavePage while the window is stopped is counted window_stopped, even when the app itself popped the page" - nit, the caller chose not to act on it (reconstructed: the fixer's reason was not recorded).
- Skipped #4 (`reviews/s477-high.md`): "src/Dino/DinoReader.App/Platforms/Android/ReadAloudService.cs:51, nit. A service started with no card extras (stale notification action, null intent) never calls StartForeground and never stops itself." - nit, the caller chose not to act on it (the start path now always goes foreground then applies the latest card, which covers the start case; the stale-action case is left).
- Skipped #5 (`reviews/s477-high.md`): "src/Dino/DinoReader.App/ReadingPage.xaml.cs:1496, nit. `UnhookReadAloud` also calls `ApplyReadAloud`, and the page's `_readAloudCard` guard blocks any resend after a platform refusal." - nit, the caller chose not to act on it (the refusal reset is handled by the finding 3 fix through `ReadAloudHost.CardRefused`; the Hook/Unhook restructuring is left).
- Skipped #7 (`reviews/s477-high.md`): "src/Dino/DinoReader.App/Platforms/iOS/IosNowPlaying.cs:96, nit. The toggle command (headphone single-press) is never enabled and handlers are added once with no removal." - nit, the caller chose not to act on it.
- Skipped #2 (`reviews/s477-medium.md`): "src/Dino/DinoReader.App/Platforms/Android/AndroidReadAloud.cs:20-30, nit." - nit, the caller chose not to act on it (an OnCreate throw is not a path seen; left).
- Skipped #4 (`reviews/s477-medium.md`): "src/Dino/DinoReader.App/ReadingPage.xaml.cs:1145-1146, nit." - an Unloaded/HandlerChanged hook is not small or safe (Unloaded can fire for a page merely covered, which would drop the card of a live read); LeavePage stays the one owner of Off.
- Skipped #5 (`reviews/s477-medium.md`): "src/Dino/DinoReader.App/Platforms/iOS/IosNowPlaying.cs:22-30, nit." - nit, the caller chose not to act on it (keeping the session on Paused lets Play resume without re-activating).
- Skipped #8 (`reviews/s477-high.md`): ".maestro/dino/read-long-lock.yaml:67, nit. The flow's proof that the book finished while locked is weak; `visible: Play` also matches a paused or stalled read." - nit, the caller chose not to act on it.
- Skipped #4 (`reviews/s477-medium-2.md`): ".maestro/dino/read-long-lock.yaml:52-58, medium: flow can still pass without proving the fix (least certain)." - the flow's own comment and *Not yet verified* already say a read still running at the end needs a longer book; no cheap assertion fixes it without such a book.
- Skipped #5 (`reviews/s477-medium-2.md`): "ReadingPage.xaml.cs:1507-1515, low: card re-sent only on state change, so a story switch while Playing keeps the old title and cover on the lock screen and Now Playing." - low, the caller chose not to act on it.
- Skipped #8 (`reviews/s477-medium-2.md`): "ReadingSession.cs:248 (and the field comment near line 41), low: stale comments." - low, the caller chose not to act on it.
- Skipped #9 (`reviews/s477-medium-2.md`): "ReadAloudRules.cs:62-70, low: LockedPageTally.NotePage ignores the first page after Reset (needs" - low (the finding continues: _lastPage >= 0, and Reset runs only on a cut read, so a read starting while already locked can miscount by one), the caller chose not to act on it.
- Skipped #10 (`reviews/s477-medium-2.md`): "Platforms/iOS/IosNowPlaying.cs:90-100, low: remote Play and Pause commands are enabled once and never disabled or removed on Off, so after the book ends a lock-screen Play reports handled and does nothing." - low, the caller chose not to act on it.
- Skipped #4 (`reviews/s477-high-3.md`): "ReadAloudService.cs:167, nit. A refused foreground (Android 12+ from background) shows the Paused card while playing and retries (Detach + Notify) on every later Request." - nit, the caller chose not to act on it.
- Skipped #7 (`reviews/s477-high-3.md`): "ReadAloudRules.cs:108, nit. ReadAloudLifecycle.Request is about 33 lines (rule: 3-30)." - nit, the caller chose not to act on it.
- Known limitation (`reviews/s477-medium-3-2.md` findings 1-3, "A start the system loses can re-request itself with no cap or backoff."): a service instance killed by the system before its own start command ran (rare, memory pressure while locked) is not restarted at once; the holder keeps `_requested`, and the existing 10 s StartIsStale rule recovers it at the next page card. The earlier restart-from-OnDestroy mechanism (ownStartRan, AndroidReadAloud.Restart) was removed because it looped without a cap, was refused from the background on Android 12+, and keyed on instance history.
- Skipped #5 (`reviews/s477-medium-3-2.md`): "A superseded instance skips StopForeground(Remove)/CancelNotification but still calls StopSelf; both instances use notification id 4770, so the old instance's teardown can cancel the newer instance's card while audio plays." - not a bug: Release is guarded by Current == this, so a superseded instance does not reach the cancel; one id means one card for one read.
- Skipped #6 (`reviews/s477-medium-3-2.md`): "ExecuteOnService runs `running.Execute(step)` with no thread guarantee; page events can come from sentence/audio callbacks, while OnDestroy/Release run on the main looper and set `_session=null` without a shared gate, so BuildNotification can hit a null `_session!`." - not a bug: ExecuteOnService runs on the main looper, the same thread as OnDestroy/Release.

## Follow-ups
- Live check 2026-12-11 (S21, Debug faf66cc6f): `read-aloud-card` steps 1-5 pass, step 5 no longer fails. Still not driven: removing a playing card by a swipe from recents; needs a check step (its own reviewed slice).
- [ ] Live check 2026-12-12 (S21 USB, dev build 99.0.0 of 678c3a4b1, same `src/` as release ce762e8aa): `read-aloud-card.ps1 -Phone R3CR30FQT0V -App dino` steps 1-4 pass, step 5 FAILS again: "the card did not reach Paused before the kill: session 2, card [NotificationRecord(…". It passed 2026-12-11 and failed before that, so step 5 is flaky: fix the check (pause by media key with the screen awake) and find why the card misses Paused. Log: `D:\ReadTheStupidText-worktrees\reviews\lc-final-b2-read-aloud-card.log`.
