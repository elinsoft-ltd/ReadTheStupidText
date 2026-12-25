# Slice 741: Dino: on an iPhone a right swipe on the picture leaves the book

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: fix of an existing gesture

**Touches:** `src/Dino/DinoReader.App/RecordSwipeBack.cs`, `src/Dino/DinoReader.App/Platforms/iOS/RecordSwipeBack.ios.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `src/Dino/DinoReader.Core/SwipeBackHolds.cs` (new), `tests/Dino/DinoReader.Tests/SwipeBackHoldsTests.cs` (new), `src/Dino/DinoReader.App/Reading/PlaylistScreen.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LifecycleSubscriptionTests.cs` (under 20 lines), `.maestro/dino/ios-picture-swipe-back.yaml` (new)

## What was seen

- iPhone simulator, iOS 27.2, 2026-12-25, The Gingerbread Man, page 6, upright: a right swipe on the picture left the book to "My stories" instead of going back a page. [Run 51804350929](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51804350929), branch `chore/ios-caption-swipe`, flow `.maestro/dino/ios-text-card-swipe.yaml` (not merged).
- In the same run the same swipe on the caption card stayed in the book.
- Seen once. Not checked on a real iPhone or on a build before Slice 731. From reading its diff, Slice 731 did not change the picture's recognisers.
- Android is unaffected unless found otherwise.

## Likely cause, not checked

iOS 26's swipe-back-anywhere gesture of the navigation stack (`InteractiveContentPopGestureRecognizer`). In the code (read, not run): `Platforms/iOS/RecordSwipeBack.ios.cs` already switches it off, together with the edge swipe, and its callers are the record page (`RecordPage.cs`) and a locked playlist reading screen (`Reading/PlaylistScreen.cs`), not an ordinary reading page.

## Work items

- [ ] 1. Reproduce it on the iPhone simulator, and record whether a build before Slice 731 does the same.
- [x] 2. A right swipe on the reading page turns back a page. The back button still leaves the book. A swipe that starts at the screen edge stays as the system does it; this slice decides nothing else about the edge swipe.
  - Keep the two existing callers working: recording and a locked playlist screen switch off both swipes, and leaving the reading page must not give back a gesture one of them still holds.
- [ ] 3. Check it on all reading views: each reading mode (`ReadingMode`: Text, PictureOnly, PictureAndText), upright, stacked and sideways, and the open book.
- [x] 4. A test of what can be decided without a device, and a flow that swipes right on the picture and checks the page number.

## Verification

- [ ] `node .github/scripts/test-map.mjs run`.
- [ ] `[cloud]` iPhone simulator: a right swipe on the picture goes back one page and stays in the book, on each reading view; the back button leaves.
- [ ] `[owner]` A real iPhone: the same, and a swipe from the screen edge behaves as before.

## Not yet verified

- Items 1 and 3 and the simulator and real-iPhone checks were not run.
- Not run on a device: that `FindNavigationController` returns the controller the reading page is on when it appears.
