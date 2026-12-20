### Slice 691 — Dino: every touch keeps the grown-up lock open, and the Store gets 2 minutes
**Product:** Dino

*Built, merged 2026-12-20 in PR #2284 (1691789e2); three checks not yet verified, listed below.*

**Touches:** `src/Dino/DinoReader.Core/LockClock.cs`, `src/Dino/DinoReader.Core/ShelfLockRules.cs`, `src/Dino/DinoReader.App/GrownUpMode.cs`, `src/Dino/DinoReader.App/LockTimer.cs`, `src/Dino/DinoReader.App/UiUsage.cs`, `src/Dino/DinoReader.App/GrownUpTouch.cs` (new), `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/Store/StorePage.Preview.cs`, `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs`, `src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs`, `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs`, `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/lock.yaml`, `.maestro/dino/lock-store.yaml` (new), `tools/desktop-vm/checks/dino-lock-touch.ps1` (new), `src/Dino/DinoReader.App/Taps.cs`, `tools/desktop-vm/Invoke-DesktopTest.ps1`

**Owner's ask (2026-12-20).** "I noticed that when people are in the store the lock get expired very often. The intention of the lock is for when a parent forgets his phone or pass it to the kid. so any action should extend the lock. also, when in the store/book pages, the lock should be extended to 2 min so they can read a page."

**Likely cause, read in the code on 2026-12-20 (`1f2204a0c`); not measured on a device.**
- There is one time for the whole grown-up area: `LockClock.DefaultSeconds = 30`. At zero `DinoApp` closes every grown-up page and goes back to Books.
- Only counted presses, `NoteGrownUp` calls, setting changes and some keys restart it (`UiUsage.cs`). No call was found for scrolling the Store or touching an empty spot.
- The free preview is a `ReadingPage`, whose screen is `UiScreens.Reading`. That is not a grown-up screen, so presses in a preview do not restart the time.

## Decisions (owner, 2026-12-20: "agree with all of it")

These change Slice 418's decision 13 (docs/plan/slices/418-dino-one-shelf-with-a-lock.md), "Auto-lock after 30 seconds without a grown-up tap". Its other decisions stand.

1. Every touch in the grown-up area restarts the full time: taps, scrolls, swipes, typing and slider drags, even a tap on an empty spot.
2. Reading a story does not. Opening a story and turning its pages never extend the lock, as in decision 13.
3. The whole Store has 2 minutes: the store home, All books, a book's page, the free preview and the Dino Plus page. Page turns in the free preview count as an action. Settings and the other grown-up pages stay at 30 seconds, and leaving the Store goes back to 30 seconds.
4. When the time runs out, the same happens as today: the Store closes, the app goes back to Books, and the message gives the right time ("2 minutes" after the Store). Leaving the app or turning the screen off still locks at once. A purchase in progress still holds the clock.

**Decided by the planning session (2026-12-20), not by the owner:**
- The area is `None`, `GrownUp` (30 s) or `Store` (120 s). Store means the screen is `CornerStore`, its sheets included, or a free preview is on top (`StorePage.PreviewOnTop`).
- Moving into an area with a longer time gives its full time. Moving into one with a shorter time, or into a story, leaves at most 30 seconds and never adds any. So "Read now" from the Store leaves at most 30 seconds.
- On the unlocked Books list, scrolling and touching an empty spot count. A tap on a cover, the highlight's Play or the reading-language button still does not (decision 2 here, decision 13 there). In the Store and Settings every touch counts, the reading-language list included.
- The existing calls from presses, settings and keys stay: TalkBack, VoiceOver, Narrator and the keyboard can press a control with no touch at all.
- The countdown chip keeps its format ("Unlocked · 118s").
- The Debug hook `lock-seconds` overrides both times, so the flows that use it keep working.

## Work

- [x] **1. The clock knows its area (Core, pure).** `LockClock` gets the area and its time by the rules above; `Unlock`, `GrownUpTap` and the end of a hold use the current area's time. Named constants for 30 and 120. `LockTapRules` gets the rule that says whether a touch counts on a given screen. The clock keeps its single lock, because holds start on background threads.
- [x] **2. The Store runs on 2 minutes, the free preview included.** `GrownUpMode` is told the area whenever the screen changes (`UiScreen.Show`) and when a preview opens or leaves. Page turns and taps in a preview count; in a normal story they do not.
- [x] **3. Every touch counts, on all three platforms.** One shared entry, `GrownUpTouch`, called by a passive watcher that never swallows or delays a touch, at most twice a second while a finger moves:
  - Android: the activity's `DispatchTouchEvent`. Dialog windows (MAUI modal pages, alerts) may not pass through the activity: check, and cover those that are grown-up pages, or show that their own hold or calls already do.
  - iOS: a window-level recogniser that cancels and delays nothing and recognises alongside all others.
  - Windows: pointer press, move while pressed, and wheel on the window's root with `handledEventsToo: true`, beside the one key hook in `DinoKeyboard.cs`.
  - The on-screen keyboard may have its own window, so a text change in a grown-up page's field counts too.
  - On Books, a cover, Play or language press must leave the time as it was before the finger went down.
  - Confirm each platform API through `library-docs` before writing it.
- [x] **4. The message says the right time.** A new text beside `Lock_LockedAgain`, "Locked again: no grown-up taps for 2 minutes.", in all 18 resource files, worded like each language's 30-second line. Which one shows is decided by the area at the moment of locking, taken before `GrownUpMode.Leave` resets the tab.
- [x] **5. Tests and checks**, as under *Verification*. (Unit tests run and green; `lock-store.yaml` and `dino-lock-touch.ps1` are written, lint/parse clean, and registered; their device results are recorded under *Device results*.)

## Verification

- `LockClockTests`: 120 s in the Store; 30 s elsewhere; Store to Settings and Store to a story leave at most 30 s; a story with 12 s left stays at 12 s; Settings to Store gives 120 s; a hold ending in the Store gives 120 s; `lock-seconds` overrides both. `ShelfLockRulesTests`: each area's message.
- `.maestro/dino/lock-store.yaml`, Android and the iOS simulator: scroll only in the Store for longer than the time and it stays unlocked; leave it alone and it locks with the 2-minute message; turn a page in a free preview and the time restarts; scroll in Settings and the time restarts; read a normal story and the lock closes by itself. Use `lock-seconds` to keep the flow short, plus one run at the real 120 s.
- `tools/desktop-vm/checks/dino-lock-touch.ps1` in the VM: mouse wheel, a click on an empty spot and typing each restart the time.
- The existing flows `lock.yaml`, `store-preview.yaml`, `store-get-gate.yaml`, `playlists-reading-lock.yaml` and `unlocked-cover-reads.yaml` still pass.
- Scrolling the Store feels the same: no new `[Layout] slow` lines and no dropped taps during the flow.

## Device results (2026-12-20)

- **Real phone (S21):** `lock-store` PASS in one run (432 s): every marker found, the touches in the Store logged `left=120` at the real times. Left alone at the real time, the Store locked 120.4 s after the last touch and the app went back to Books.
- **Android emulator:** `lock`, `store-preview`, `store-get-gate`, `playlists-reading-lock`, `unlocked-cover-reads` PASS. A cover tap adds no time; arranging books (hold, drag, Done) restarts it. `lock-store` passed 3 of 8 runs while the flow was being written. The failures: three where the app locked on its timer before the flow's next step (likely the short test time, 8 s in the first version, now 20 s); one that missed the lock message, which shows for 3 seconds (the flow now retries, `helpers/locks-by-itself.yaml`); one where Android dropped every swipe before the app (`InputDispatcher: Not sending touch gesture ... NO_INPUT_CHANNEL`, black screen). The last was not repeated on the emulator; the S21 run had none of those lines.
- **iPhone simulator:** `store-preview` PASS (run 50614823963), `lock-store` PASS (run 50620912611). Its two earlier failures were in the flow's setup and in reading the chip's seconds, which iOS does not expose on purpose.
- **Windows VM:** `dino-lock-touch`, `dino-gate` and `dino-settings` PASS (`dino-settings` failed once on its test setup, now `# after: dino-launch`).

### Not yet verified

- [ ] Windows: holding the mouse on a cover leaves the time as it was.
- [ ] While arranging books: Cancel restarts the time, and the time running out ends arranging cleanly. (Tried on the S21: its dev app had no owned book to arrange; the check needs a shelf with two.)
- [ ] `[Layout] slow` lines in the Store compared with `main`: the runs logged some (GalleryPage up to 620 ms, ReadingPage 546 ms), with no baseline to compare.

## Rule lifted into `src/Dino/DinoReader.App/CLAUDE.md` (2026-12-20)

In the *One shelf with a lock* line: 30 seconds in the grown-up area, 120 in the Store (the free preview included); every touch there restarts it through `GrownUpTouch`; stories never do. A new grown-up page needs no call of its own, but its screen must be in `LockTapRules.GrownUpScreens`.

## Overlaps

Slice 648 part F (PR #2280, open on 2026-12-20) works on the Store, and Slices 665, 672, 689 and 690 share files with this one. `parallel-check` decides the order when this starts.

## Review

Small findings (not fixed): 17 lines, moved to docs/plan/small-findings.md (the list below is kept as the record).

Findings file: `D:\ReadTheStupidText-worktrees\reviews\s691-high.md` (findings 1-3 fixed; 4-8 are small, listed and not fixed).

- #4 small: a second finger or button overwrites the remembered time (every Down replaces `_beforeTouch`).
- #5 small: `_previewOnTop` is cleared only through `ForgetPreviewPage`; Enter, Leave and Lock do not reset it.
- #6 small: the text-change mapper counts every `Text` mapping, not only typing (fix: count only when the field is focused).
- #7 small: the iOS touch watcher fails on the first finger lifted and is attached once to the window found at WillConnect.
- #8 small: `GrownUpTouch.Log` builds its string in Release before the `#if DEBUG` inside it drops it.

Check pass on the fixes: `D:\ReadTheStupidText-worktrees\reviews\s691-medium-2.md` (0 important; 5 small, listed and not fixed).

- #1 small: `GrownUpMode.cs:107`, a reading page shown before the old preview leaves would keep the Store's time on a story; no flow reaches it.
- #2 small: `LockClock.cs:232`, coming back to the Store from UpdatePage or CloseQuestion keeps at most 30 s until the next touch; no real flow found.
- #3 small: `LockClock.cs:256`, a finger-up that never arrives leaves `_fingerDown` set; the worst outcome is an early lock.
- #4 small: `LockClock.cs:229`, `SetArea` clears the remembered touch even when the area is unchanged.
- #5 small: `DinoKeyboard.cs:82`, `PointerCaptureLost` in the middle of a hold counts as an Up.

Check pass on the test files changed after that: `D:\ReadTheStupidText-worktrees\reviews\s691-medium-3.md` (0 important; small ones listed and not fixed).

- #1, #2 small: `lock-store.yaml:176` and `:97`, nothing in the flow proves its scroll and tap loops last longer than the 20 s short time. In the S21 run they did: 64 s and 84 s of scrolling and over 30 s of taps, with no lock in between (`[Lock]` lines in the log).
- #3 small: `helpers/locks-by-itself.yaml:28`, the helper cannot tell an early lock from an on-time one.
- #4 small: `lock-store.yaml:10`, the marker `HOOK lock-seconds` also matches the `real` line.
- #5 small: `lock-store.yaml:213`, a retry after a failure inside the reader fails with a misleading error.
- #6 small: `lock-store.yaml:270`, on iOS a missing `left=120` marker only warns. The passing run's log does hold it.
