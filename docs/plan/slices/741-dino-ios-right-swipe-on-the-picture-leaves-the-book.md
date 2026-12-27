# Slice 741: Dino: on an iPhone a right swipe on the picture leaves the book

**Product:** Dino

*Plan cleanup 2026-12-26 kept this open for item 3's open book; that check has since passed (PR #2624). The `[owner]` real iPhone checks are listed under Not yet verified and do not hold the slice.*

*Built, the fix merged as PR #2551 (a92969d31, 2026-12-25); the open book is checked on the iPad simulator (PR #2624); a real iPhone is not checked.*

**Untried:** none

**Analytics:** none: fix of an existing gesture

**Touches:** `src/Dino/DinoReader.App/RecordSwipeBack.cs`, `src/Dino/DinoReader.App/Platforms/iOS/RecordSwipeBack.ios.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.Core/SwipeBackHolds.cs` (new), `tests/Dino/DinoReader.Tests/SwipeBackHoldsTests.cs` (new), `.maestro/dino/ios-picture-swipe-back.yaml` (new), `.maestro/dino/ios-open-book-swipe-back.yaml` (new), `.claude/test-map.json`, `tools/emulator/screenshot-frames.json`

context7: quota used up; Apple's page on `interactiveContentPopGestureRecognizer` (https://developer.apple.com/tutorials/data/documentation/uikit/uinavigationcontroller/interactivecontentpopgesturerecognizer.json) and MAUI's source (https://raw.githubusercontent.com/dotnet/maui/main/src/Controls/src/Core/Compatibility/Handlers/NavigationPage/iOS/NavigationRenderer.cs, which sets only the edge recogniser's delegate).

## What was seen

- iPhone simulator, 2026-12-25, The Gingerbread Man, page 6, upright: a right swipe on the picture left the book to "My stories". Reproduced on the first try on main's code ([run 51823500715](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51823500715)).
- **Slice 731 did not cause it.** A build from the commit before Slice 731 merged does the same: in three tries the right swipe left the book twice and turned back a page once ([run 51832219674](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51832219674)). One earlier single try on that build stayed on the page ([run 51826862306](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51826862306)).
- Android is unaffected unless found otherwise.

## Cause

iOS 26's swipe-back-anywhere gesture of the navigation stack (`InteractiveContentPopGestureRecognizer`): switching it off on the reading page stops the swipe leaving the book.

## Work items

- [x] 1. Reproduce it on the iPhone simulator, and record whether a build before Slice 731 does the same.
- [x] 2. A right swipe on the reading page turns back a page. The back button still leaves the book. A swipe that starts at the screen edge stays as the system does it; this slice decides nothing else about the edge swipe. (Merged in PR #2551; simulator runs under Verification.)
  - Keep the two existing callers working: recording and a locked playlist screen switch off both swipes, and leaving the reading page must not give back a gesture one of them still holds.
  - Evidence (simulator): the swipe turns back a page and the back button leaves ([run 51836567135](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51836567135), [run 51839390925](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51839390925), [run 52060388483](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52060388483)).
- [x] 3. Check it on all reading views: each reading mode (`ReadingMode`: Text, PictureOnly, PictureAndText), upright, stacked and sideways, and the open book.
  - Evidence (simulator): upright and sideways on an iPhone ([run 51836567135](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51836567135)) and a 13-inch iPad, stacked page included ([run 51839390925](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51839390925)); the open book, forced and upright, on an iPad Pro 13-inch ([run 52060388483](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52060388483)).
- [x] 4. A test of what can be decided without a device, and a flow that swipes right on the picture and checks the page number.

## Built

- The reading page holds only the swipe from anywhere while it is shown; the code does not touch the edge recogniser there. Recording and the locked playlist screen still hold both. Who holds what is `SwipeBackHolds` (DinoReader.Core).
- A reading page replaced as the root gives its hold back too, and the gestures follow the new navigation controller.
- A new flow for the open book, `.maestro/dino/ios-open-book-swipe-back.yaml`, passed on the iPad Pro 13-inch simulator on commit e305a7fd ([run 52060388483](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52060388483)), with entries for its screenshots in `tools/emulator/screenshot-frames.json`.

## Verification

- [x] `node .github/scripts/test-map.mjs run`: exit 0 at 679a746f0; no group needed the PC; the 7 groups on GitHub (dino-other, tools-node, two tools-download-hold, three tools-selftests-emulator) passed ([run 51978377906](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51978377906)).
  - `test-map.mjs run` also passed at e0728703 (all 7 picked groups on GitHub).
- [x] `[cloud]` iPhone simulator: a right swipe on the picture goes back one page and stays in the book, on each reading view; the back button leaves.
  - Passed for the three modes upright and sideways on an iPhone ([run 51836567135](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51836567135)) and on a 13-inch iPad, whose upright picture-and-text view is the stacked page ([run 51839390925](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51839390925)); the back button left the book in both.
  - Open book: `.maestro/dino/ios-open-book-swipe-back.yaml` passed on the iPad Pro 13-inch simulator on commit e305a7fd ([run 52060388483](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52060388483), 297 s, built as that commit merged with main); forcing the open book needed the second try. The log and pictures show the open book. Right swipes on the picture, on the words and in picture only turned page 6 to page 5. In words only, after the layout had settled, the swipe went from the second spread (it starts with the Horse) to the first (page index 1 to 0). The book stayed open each time, and all `expect-log` lines were found.
  - The first run failed ([run 52032204184](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52032204184)): the "Open in Dino?" question stayed up while the iPad was sideways, so the open book was never forced and no swipe ran. The flow was changed to stay upright.
  - [Run 52053027210](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52053027210) (commit 4b7fc0ef) failed at the open-book wait: the app logged the first `fold-state` hook more than 30 s after "Open" was tapped, so the book was still a single page. Why the link came late is not known; the hook step is now retried.
  - [Run 52058399324](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52058399324) gave no result: the simulator step "Cold-start the app without Maestro" timed out after 6 minutes before any flow (the same step stopped another branch's [run 52051092184](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52051092184)).
  - Limits: a forced open book on an iPad simulator is not a real fold-out phone; it was checked upright only.
- [ ] `[owner]` A real iPhone: the same, and a swipe from the screen edge behaves as before.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s741-high.md`: one important finding (a reading page replaced as the root kept its hold), fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s741-medium.md`: the check pass over that fix, no important finding.
- Small, left: the source-text tests in `SwipeBackHoldsTests` can pass with the call commented out, and nothing tests the iOS `Sync` itself beyond the shared helpers.
- `D:\ReadTheStupidText-worktrees\reviews\s741-2-medium.md` (open-book flow): one important finding (the second `launchApp` had no `# launchApp-restart:` reason, so the flow lint would fail), fixed. Small, left:
  - #2: the right swipe on the words can still leave the book if the iOS hold covers only the picture. Answered by the passing run: a right swipe on the words turned back a page and stayed in the book ([run 52046277107](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52046277107)).
  - #3: the `expect-log` markers match the whole run's log, so they pass if only one right swipe reached the surface.
  - #4: the *Not yet verified* line does not name the CI input or workflow that gives an iPad simulator.
- `D:\ReadTheStupidText-worktrees\reviews\s741-2-medium-2.md`: the check pass over that fix, no important finding.
- `D:\ReadTheStupidText-worktrees\reviews\s741-b3-medium.md` (the flow brings its own book): 0 important, 3 small. Small, left:
  - #1: the import guard can run before the Gingerbread Man tile is drawn and import without need.
  - #2: the conditional import has no `expect-log` line or `stopApp: false`, so a failing import shows only as a timeout.
  - #3: `ios-picture-swipe-back.yaml` has only a "run it alone" comment, not the guarded import.
- `D:\ReadTheStupidText-worktrees\reviews\s741-b3-medium-2.md`: check pass, 0 findings.
- `D:\ReadTheStupidText-worktrees\reviews\s741-b4-medium.md` (the flow stays upright): 0 important, 2 small.
  - #1: the "held sideways" wording in this file, corrected.
  - #2: the waits alone do not prove the open book appeared. Fixed after `s741-3-high.md` raised it to important (a missing `expect-log` line only warns on iOS).
- `D:\ReadTheStupidText-worktrees\reviews\s741-3-high.md` (whole PR, high): 2 important, 1 small, all fixed. The flow passed even if the open book never appeared, and even if the words-only swipe turned no page. It now waits for the single page's `StoryText` card to go; in words only it waits for the spread with "Horse" before the screenshot and swipe, then expects "Once upon a time" and no "Horse". The hook step also sits in a `retry` (at most 2 more tries), the D1 fix after run 52053027210.
- `D:\ReadTheStupidText-worktrees\reviews\s741-3-medium.md`: check pass over those fixes, 0 important, 2 small. #1 (the words-only claim here about run 52046277107 was wrong: that swipe hit the old 15-page renderer before the words-only layout had settled) is corrected. #2 is left (below).
- `D:\ReadTheStupidText-worktrees\reviews\s741-3-medium-2.md`: check pass over the retry, 0 findings.
- `D:\ReadTheStupidText-worktrees\reviews\s741-3-medium-3.md`: the same retry read again once committed (e305a7fd), 0 findings.

*From review:*

- Skipped #2 (`reviews/s741-2-medium.md`): "Not important: it is the thing the flow exists to find, and nothing shipped depends on it." - small, not fixed
- Skipped #3 (`reviews/s741-2-medium.md`): "Not important: the page asserts carry the check." - small, not fixed
- Skipped #4 (`reviews/s741-2-medium.md`): "Not important: it is a documentation gap; the bullet says to run it on the iPad simulator." - small, not fixed
- Skipped #3 (`reviews/s741-high.md`): "It passes if the call sits in dead code or a wrong branch" - small, not fixed
- Skipped #1 (`reviews/s741-medium.md`): "Not a user-facing bug." - small, not fixed
- Skipped #1 (`reviews/s741-b3-medium.md`): "an undrawn Gingerbread Man tile can trigger a needless import" - small, not fixed
- Skipped #2 (`reviews/s741-b3-medium.md`): "A failing import shows only as a 120 s timeout." - small, not fixed
- Skipped #3 (`reviews/s741-b3-medium.md`): "robust only while the queue honours the header" - small, not fixed
- Applied #2 (`reviews/s741-b4-medium.md`): fixed as finding 1 of `reviews/s741-3-high.md`.
- Skipped #2 (`reviews/s741-3-medium.md`): "It cannot pass falsely this way." - small, not fixed
- review read: `reviews/s741-2-medium.md` findings 4/4 "the page asserts carry the check"
- review read: `reviews/s741-2-medium-2.md` findings 0/0 "Check pass, medium, over commit 679a746f0"
- review read: `reviews/s741-high.md` findings 5/5 "It passes if the call sits in dead code or a wrong branch"
- review read: `reviews/s741-medium.md` findings 1/1 "Not a user-facing bug."
- review read: `reviews/s741-b3-medium.md` findings 3/3 "an undrawn Gingerbread Man tile can trigger a needless import"
- review read: `reviews/s741-b3-medium-2.md` findings 0/0 "The delta is one comment line"
- review read: `reviews/s741-b4-medium.md` findings 2/2 "the owed check still says the iPad is held sideways"
- review read: `reviews/s741-3-high.md` findings 3/3 "The open-book flow passes when the open book never appears."
- review read: `reviews/s741-3-medium.md` findings 2/2 "So no right swipe on the text spread has been observed yet."
- review read: `reviews/s741-3-medium-2.md` findings 0/0 "The retry resends the fold-state link"

## Not yet verified

- `[owner]` The open book on a real fold-out iPhone: a right swipe turns back a page and stays in the book; the simulator only forces the layout.
- `[owner]` A real iPhone: a right swipe on the picture turns back a page, and a swipe from the left screen edge still leaves the book. **The simulator differs here:** a swipe starting at the very edge left the book in 3 of 3 tries without this change ([run 51843639190](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51843639190)) and in 0 of 3 with it ([run 51850494753](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51850494753)). The change does not touch the edge recogniser; likely the simulator's swipe is not taken as an edge swipe and only the swipe from anywhere caught it, but that is not proven.

#### Small review findings (not fixed)

- .maestro/dino/ios-open-book-swipe-back.yaml:15 the `expect-log` markers match the whole run's log, so they pass if only one right swipe reached the surface (reviews/s741-2-medium.md #3)
- .maestro/dino/ios-open-book-swipe-back.yaml:36 the import guard can run before the Gingerbread Man tile is drawn and import without need (reviews/s741-b3-medium.md #1)
- .maestro/dino/ios-open-book-swipe-back.yaml:38 the conditional import has no `expect-log` line or `stopApp: false`, so a failing import shows only as a timeout (reviews/s741-b3-medium.md #2)
- .maestro/dino/ios-picture-swipe-back.yaml:4 the flow has only a "run it alone" comment, not the guarded import (reviews/s741-b3-medium.md #3)
- .maestro/dino/ios-open-book-swipe-back.yaml:199 the words-only asserts depend on the iPad's layout and the header names no device; a layout change could fail a correct app (reviews/s741-3-medium.md #2)
