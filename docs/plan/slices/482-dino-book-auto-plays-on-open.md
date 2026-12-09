### Slice 482 — Dino: every book starts reading by itself when opened
**Product:** Dino

- resume: (feedback loop 2026-12-08-0824) worktree `D:\ReadTheStupidText-worktrees\s482` held 7 uncommitted changed files from 2026-12-07 (ReadingPage.xaml.cs, DinoTestCommands.cs, AutoPlayRules.cs and tests, new `.maestro/dino/open-book-auto-plays.yaml`); the claim session died before committing. They are saved, unreviewed, as local commit f19faefff on `feat/s482` (not pushed) and the worktree is locked. The next session continues from that commit, then the full gate.

*Plan-cleanup check 2026-12-09: keep open. Re-read live: `git grep -il AutoPlayRules origin/main -- src tests .maestro` finds nothing; `gh pr view 1648` is still an OPEN draft; commit f19faefff still exists only locally on `feat/s482` (`git branch -r --contains f19faefff` is empty, so not pushed). All five items are own work and open; no outside wait, no unverified line. Next: continue from f19faefff, then the full gate.*

*Plan-cleanup check 2026-12-08: keep open. Re-read live: `git grep -il AutoPlayRules origin/main -- src tests .maestro` finds nothing; no work item is done on main. Draft claim PR #1648 (`feat/s482`, one claim commit) is OPEN; the 2026-12-07 WIP is only in local commit f19faefff (not pushed, unreviewed). All five items are own work; no outside wait, no unverified line. Next: continue from f19faefff, then the full gate.*

*Plan-cleanup check 2026-12-05: keep open. `git grep -i autoplay|AutoPlayRules` on origin/main finds nothing in src/Dino, tests/Dino or .maestro; no commit to ReadingPage auto-plays a plain open. All five work items are open and are this slice's own work; no outside wait, no unverified line to move. Not started, no blocker.*

*In progress (wave 2026-12-07), draft PR. Built 2026-12-07 (items 1-5), reviewed, fast checks green; device checks not run yet.*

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

#### For CLAUDE.md

- The Debug `open-book` test hook (`src/Dino/DinoReader.App/Testing/DinoTestCommands.cs`) opens a book idle unless the flow passes `play=auto`; a real open auto-plays once per `Load` (`AutoPlayRules` in `Dino.Core`, `ReadingPage.AutoPlayWhenShownAsync`), so a flow that opens through a tile tap and expects idle Play must account for it. (Slice 482: docs/plan/slices/482-dino-book-auto-plays-on-open.md)

#### Not yet verified

- [phone-android] S21: `.maestro/dino/open-book-auto-plays.yaml` (reading starts without a tap and Pause shows; opening and closing the book sheet gives no second start; lock and unlock carries on).
- [phone-ios] The same flow on an iPhone; the iOS and Android heads were not compiled here.
- [vm] Windows VM: `tools/desktop-vm/checks/dino-open-book.ps1`.

#### Follow-ups

- `SwitchLanguageAsync` starts through `_session.StartAtAsync` without bumping `_readRequests`, so an auto-start could in theory run over a restart switch while idle (unlikely: a restart switch needs an active read).
- `ReadingPage.SuppressAutoPlayForTests` is a process-wide DEBUG static; it works only because `Load` runs synchronously inside `ReadingForAsync`.

#### Fast checks

- `dotnet build` and `dotnet test tests/Dino/DinoReader.Tests --no-build`: 5841 total, 5802 passed, 39 skipped, 0 failed. Windows head Debug build 0 errors. `lint-flows`: 187 checked, 0 findings. Line endings and control characters exit 0. Suite record: `reviews/s482-suite.md`.

#### From review

review read: `reviews/s482-high.md` findings 7/7 "Autoplay never checks that the page is still on screen." Applied #1-#5 and #7; #6 skipped.
review read: `reviews/s482-medium.md` findings 4/4 "Real opens now auto-play; only the `open-book` hook suppresses it." All four applied.
review read: `reviews/s482-check.md` findings 2/2 "SwitchLanguageAsync starts via _session.StartAtAsync without bumping _readRequests" Both nits recorded under Follow-ups.

- Skipped #6 (`reviews/s482-high.md`): "The slice file does not match what the diff built." - the slice's status, work items and Not yet verified are written by the update-docs step after the fixes, not by a code fix.
