# Slice 741: Dino: on an iPhone a right swipe on the picture leaves the book

**Product:** Dino

*Built, merged as PR #2551 (a92969d31, 2026-12-25); the open book and a real iPhone are not checked.*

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
- [ ] 2. A right swipe on the reading page turns back a page. The back button still leaves the book. A swipe that starts at the screen edge stays as the system does it; this slice decides nothing else about the edge swipe.
  - Keep the two existing callers working: recording and a locked playlist screen switch off both swipes, and leaving the reading page must not give back a gesture one of them still holds.
- [ ] 3. Check it on all reading views: each reading mode (`ReadingMode`: Text, PictureOnly, PictureAndText), upright, stacked and sideways, and the open book.
- [x] 4. A test of what can be decided without a device, and a flow that swipes right on the picture and checks the page number.

## Built

- The reading page holds only the swipe from anywhere while it is shown; the code does not touch the edge recogniser there. Recording and the locked playlist screen still hold both. Who holds what is `SwipeBackHolds` (DinoReader.Core).
- A reading page replaced as the root gives its hold back too, and the gestures follow the new navigation controller.

## Verification

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] `[cloud]` iPhone simulator: a right swipe on the picture goes back one page and stays in the book, on each reading view; the back button leaves.
  - Passed for the three modes upright and sideways on an iPhone ([run 51836567135](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51836567135)) and on a 13-inch iPad, whose upright picture-and-text view is the stacked page ([run 51839390925](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51839390925)); the back button left the book in both. The open book was not run.
- [ ] `[owner]` A real iPhone: the same, and a swipe from the screen edge behaves as before.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s741-high.md`: one important finding (a reading page replaced as the root kept its hold), fixed.
- `D:\ReadTheStupidText-worktrees\reviews\s741-medium.md`: the check pass over that fix, no important finding.
- Small, left: the source-text tests in `SwipeBackHoldsTests` can pass with the call commented out, and nothing tests the iOS `Sync` itself beyond the shared helpers.

## Not yet verified

- `[tool]` The open book: the new flow `.maestro/dino/ios-open-book-swipe-back.yaml` is written but not run (no simulator in the cloud batch). It forces the open book on an iPad simulator, held sideways, with the `fold-state` hook (`duo-inner`). It checks a right swipe in each mode: picture and words (once on the picture, once on the words), picture only, words only. The first two read the page from the screen, page 6 to page 5. Words only is a spread of two pages, so it only checks that the book stays open. At the end the back button leaves. It fails when the open book did not appear (`[Fold] reading book=open`). It is not a real fold-out phone: the hinge is owed to a device. Run it on the iPad simulator and read the screenshots `s741-9-*` to `s741-11-*`.
- `[owner]` A real iPhone: a right swipe on the picture turns back a page, and a swipe from the left screen edge still leaves the book. **The simulator differs here:** a swipe starting at the very edge left the book in 3 of 3 tries without this change ([run 51843639190](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51843639190)) and in 0 of 3 with it ([run 51850494753](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51850494753)). The change does not touch the edge recogniser; likely the simulator's swipe is not taken as an edge swipe and only the swipe from anywhere caught it, but that is not proven.
