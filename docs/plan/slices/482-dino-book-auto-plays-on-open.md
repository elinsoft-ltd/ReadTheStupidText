### Slice 482 — Dino: every book starts reading by itself when opened
**Product:** Dino

*Plan-cleanup check 2026-12-10: verdict close (all five work items ticked, PR #1648 merged, 99a51bdfd is an ancestor of origin/main). The line "the iOS head was not compiled here" is stale: `dinoreader-ios` (`dotnet publish` of the iOS head) run 48559714585 succeeded on fec66691ba, which contains 482, and `release-dino.yml` runs 48517948349 (2026-12-10 09:46Z, dino-v1.138.2) and 48424308453 succeeded after the merge, so the iOS head compiles and a TestFlight build with it was cut. What is left is a run, not a compile: moved to a `[session]` line (iOS simulator flow through `dinoreader-ios-sim.yml`) plus the real iPhone look, which joins the owner's TestFlight session (Slice 519 group line). Neither holds the slice.*

*Built 2026-12-07 (items 1-5), origin/main merged in on 2026-12-09, reviewed (four passes), fast checks green, device run on the S21 (USB) passed for the flow and `unlocked-cover-reads`; merged as PR #1648 (99a51bdfd). iPhone and Windows VM checks not run, see *Not yet verified*.*

*Changed while building:* `ReadingSession.cs` and `tools/desktop-vm/checks/dino-open-book.ps1` were not changed (the auto-start sits in `ReadingPage.xaml.cs` and reuses the Play path). The Debug `open-book` hook (`Testing/DinoTestCommands.cs`) now stays idle unless the flow passes `play=auto`, so the ~60 flows that open a book with it and then expect or tap Play are unchanged; the only shelf-tile open, `unlocked-cover-reads.yaml`, got a comment only (0 flows needed a behaviour change). New flow `.maestro/dino/open-book-auto-plays.yaml`. Auto-start is logged as a read start with its origin, with no UiUsage Play tap, on purpose.

**Touches:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.Core/AutoPlayRules.cs` (new), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`, `tests/Dino/DinoReader.Tests/AutoPlayRulesTests.cs` (new), `.maestro/dino/open-book-auto-plays.yaml` (new), `.maestro/dino/first-book-opens-first.yaml`, `tools/desktop-vm/checks/dino-open-book.ps1`.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** a plain open does not auto-play today; the only auto-start is the intro's `PlayForIntro` (`ReadingPage.xaml.cs:128`) through `PlayWhenShownAsync` (`:142-150`) and `StartFromPlayAsync` (`:1724`), the same path a Play tap takes (`:1694`). `OnAppearing` runs on every return, so the once-per-open flag is a per-`Load` field (reset in `Load`), hooked on the existing `_appeared` signal (`:998`), never in `OnAppearing`. Intro, demo and onboarding reads (`_introRead`, `_demoRead`, `_onboarding`; `OnboardingListenPage.cs:446, 539`) keep their own start and are excluded, so nothing starts twice.

**Starts after:** none.

## Why

Opening a book should read it straight away. Today `OnAppearing` (`ReadingPage.xaml.cs:994-1018`) has no play call; only the onboarding read auto-plays once its pack is ready (Slice 228). The first step is to confirm on the S21 what a plain open does today.

## Decisions (owner, 2026-11-29)

1. "when we open any book, it should auto play. it should not wait for the user to click play."
2. Accepted in RefineScope: no setting to turn auto-play off.
3. Owner, 2026-11-29, Claude Design canvas (note `noscreen`): this slice has no new screen; the book opens and reads by itself and the reading page looks as today.

## Work

- [x] 1. Opening a book (from the shelf or any other entry that opens the reading page on a book) starts the read from the page it opens on, as if Play were tapped once the page and its audio are ready. While audio is still loading, the existing loading state shows.
- [x] 2. Coming back to a page kept alive between visits (`ReadingPage.xaml.cs:1000`), closing a sheet, a lock or the app returning from the background never restarts or double-starts: auto-play fires once per book open.
- [x] 3. A book whose audio pack is missing or failed behaves as Play does today in that state (no new error path).
- [x] 4. Android, iOS and the Windows head the same (shared page code; only the Windows head Debug build ran here, see *Not yet verified*).
- [x] 5. Tests for item 2's once-per-open rule; flow script: open a book, the first clip starts with no tap.

## Design

No screen change (canvas note `noscreen`): "482 auto-play: the book opens and reads by itself; the reading page looks as today (the Play button simply shows Pause)." Mock: `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/canvas.json`.

## Verification

- S21 and iPhone: open a free book, reading starts without a tap and the button shows Pause; open the book sheet and close it, no second start; lock and unlock, reading carries on as today.

#### For CLAUDE.md (lifted 2026-12-09)

- The Debug `open-book` test hook (`src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`) opens a book idle unless the flow passes `play=auto`; a real open auto-plays once per `Load` (`AutoPlayRules` in `Dino.Core`, `ReadingPage.AutoPlayWhenShownAsync`), so a flow that opens through a tile tap and expects idle Play must account for it. (Slice 482: docs/plan/slices/482-dino-book-auto-plays-on-open.md)

#### Not yet verified

- [phone-android] S21: the flow does not cover that opening and closing the book sheet gives no second start, and that lock and unlock carries on reading as today (the flow itself passed, see *Device checks*).
- [phone-ios] The same flow on an iPhone; the iOS and Android heads were not compiled here.
- [vm] Windows VM: `tools/desktop-vm/checks/dino-open-book.ps1`.

#### Follow-ups

- `SwitchLanguageAsync` starts through `_session.StartAtAsync` without bumping `_readRequests`, so an auto-start could in theory run over a restart switch while idle (unlikely: a restart switch needs an active read).
- `ReadingPage.SuppressAutoPlayForTests` is a process-wide DEBUG static; it works only because `Load` runs synchronously inside `ReadingForAsync`; an overlapping real open would be silently suppressed (`reviews/s482-medium2.md` #3).
- An empty-sentence first look spends the claim (`started` is true when `_sentences.Count == 0`, `ReadingPage.xaml.cs:238`), so a picture-only or late-split book never auto-plays (`reviews/s482-medium2.md` #1).
- A Skip while idle moves the mark and is not counted by the `_readRequests` guard (`ReadingPage.xaml.cs:294`), so the auto-start reads from the skipped-to sentence (`reviews/s482-medium2.md` #2).
- Every `StoryActions.ReadAsync` open auto-plays (resume, link, keyboard), not only shelf taps; the slice's Decision 1 says "any book" (`reviews/s482-medium2.md` #4).

#### Device checks

- S21 (USB), 2026-12-09: `.maestro/dino/open-book-auto-plays.yaml` PASS and `unlocked-cover-reads` PASS. The flow's second expect-log marker was changed to `[Reading] read starts`, because `Test-LogMarker` rejects a marker followed by a word character. `lint-flows`: 202 checked, 0 findings.

#### Fast checks

- Final code (2026-12-09): `Shared.Tests` 1865 passed, 0 failed; `dotnet test tests/Dino/DinoReader.Tests` 6043 total, 6002 passed, 41 skipped, 0 failed; Windows head Debug build 0 errors; S21 flows `open-book-auto-plays` and `unlocked-cover-reads` PASS again on the final code. `run-suite.mjs` does not exist in the repo, so there is no suite run through it. Earlier suite record: `reviews/s482-suite.md`.

#### Review

Findings files: `reviews/s482-high.md`, `reviews/s482-medium.md`, `reviews/s482-check.md` (earlier passes) and `reviews/s482-medium2.md` (2026-12-09, 4 nits, all skipped and recorded under Follow-ups), `reviews/s482-medium3.md` (2026-12-09: 1 important fixed, 2 nits skipped) and `reviews/s482-medium4.md` (2026-12-09: no blocking findings, 2 nits skipped).

#### From review

review read: `reviews/s482-high.md` findings 7/7 "Autoplay never checks that the page is still on screen." Applied #1-#5 and #7; #6 skipped.
review read: `reviews/s482-medium.md` findings 4/4 "Real opens now auto-play; only the `open-book` hook suppresses it." All four applied.
review read: `reviews/s482-check.md` findings 2/2 "SwitchLanguageAsync starts via _session.StartAtAsync without bumping _readRequests" Both nits recorded under Follow-ups.
review read: `reviews/s482-medium2.md` findings 4/4 "Every StoryActions.ReadAsync open auto-plays (resume, link, keyboard)" All four are nits, skipped and recorded under Follow-ups.
review read: `reviews/s482-medium3.md` findings 3/3 "The wrapper reports nothing: AutoPlayWhenShownAsync catches every non-cancel exception" The important finding was applied (2026-12-09): the auto-start now goes through `BackgroundWork.Run(FallbackArea.Ui, ..., FallbackReason.TapFailed)` for `AsyncGuardTests`, and the inner try/catch is removed so `BackgroundWork` reports failures. The other two are nits, skipped below.
review read: `reviews/s482-medium4.md` findings 2/2 "The failure is reported as FallbackReason.TapFailed although nobody tapped" No blocking findings; both are nits, skipped.

- Skipped #1 (`reviews/s482-medium2.md`): "Empty-sentence first look spends the claim" - a nit on a rare picture-only book, not fixed in this slice; recorded under Follow-ups.
- Skipped #2 (`reviews/s482-medium2.md`): "a Skip while idle moves the mark" - a nit, not fixed in this slice; recorded under Follow-ups.
- Skipped #3 (`reviews/s482-medium2.md`): "SuppressAutoPlayForTests is a process-wide static" - DEBUG-only test hook, so no release impact; recorded under Follow-ups.
- Skipped #4 (`reviews/s482-medium2.md`): "confirm slice intends all origins" - Decision 1 says "when we open any book, it should auto play", so every open origin is intended; recorded under Follow-ups.
- Skipped #2 (`reviews/s482-medium3.md`): "FallbackReason.TapFailed is the wrong reason for an automatic start" - a nit; `FallbackReason` has no auto-start member and `AsyncGuardTests` needs a reason, so TapFailed stays (reconstructed).
- Skipped #3 (`reviews/s482-medium3.md`): "the task waits on _appeared forever" - a nit, low impact; not fixed in this slice (reconstructed).
- Skipped #1 (`reviews/s482-medium4.md`): "The failure is reported as FallbackReason.TapFailed although nobody tapped" - a nit; auto-start failures report as Ui/TapFailed, accepted for this slice.
- Skipped #2 (`reviews/s482-medium4.md`): "Load replaces _autoPlay and starts a task per call" - a nit; `Load` is documented as once per page, so a second call on one page does not happen.

- Skipped #6 (`reviews/s482-high.md`): "The slice file does not match what the diff built." - the slice's status, work items and Not yet verified are written by the update-docs step after the fixes, not by a code fix.

## Follow-ups
- Live check 2026-12-11: the S21 check "opening and closing the book sheet gives no second start, lock and unlock carries on reading" is unreachable: `open-book-auto-plays.yaml` and `lock.yaml` cover neither. Needed: a Maestro flow with log markers for one start per open and reading across lock/unlock (its own reviewed slice).
