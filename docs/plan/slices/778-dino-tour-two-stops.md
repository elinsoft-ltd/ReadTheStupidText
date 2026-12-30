### Slice 778 — Dino: the tour after setup has two stops and ends on the locked shelf
**Product:** Dino

*Built 2026-12-30 on `feat/s778`. The Windows checks passed on the final app code, the phone and simulator flows before the last Store-scroll redesign; some checks are open, see *Not yet verified*.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the shorter tour is useful on its own.

**Untried:** none

**Analytics:** `tour_step` as today with only `free_book`, `book_menu` and `done` sent from now on: how many finish the shorter tour; `playlists`, `settings` and `lock` stay in the Worker's list for older apps. Reused: `store_download`, `recording_made`, `notify_ask`.

**Touches:** `src/Dino/DinoReader.Core/TourSteps.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourWideLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/CornerTabs.Stacked.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/TourCardRows.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourHost.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourLock.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.Wide.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourRail.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourSession.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/TourHook.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.TourWide.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Tour*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/TourStepsTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourSessionTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourWideLayoutTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourLayoutTests.cs` (over 20 lines), `.maestro/dino/onboarding-tour.yaml` (over 20 lines), `.maestro/dino/ios-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/dino-fold-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/dino-fold-old-install-tour.yaml` (over 20 lines), `.maestro/dino/ios-fold-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/helpers/tour-done.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding*.ps1` (over 20 lines), `src/Dino/DinoReader.Core/TourGeometry.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourLockHold.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourGeometryTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourLockHoldTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourFindingsTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourUsageAndRemovalTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourBookWaitTests.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `tools/desktop-vm/checks/dino-old-user-tour.ps1` (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)

## Why

Owner, 2026-12-30:

- "The 5 setup steps stay as they are. Then only 2 tour stops: Store ("Start with a free book") and ⋮ ("More on every book"). Then the locked shelf."
- "Remove the Playlists, Settings and Lock stops on every device size."
- "Don't renumber TourStep. A saved step 3, 4 or 5 counts as finished."

## Design

`docs/design/dino-reader/2026-12-30-store-plus-lock/project/`: `OnbNotify` (unchanged setup step 5), `OnbStore`, `OnbMenu` (<https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe>). The other device sizes keep their boards T1 and T2 of `docs/design/dino-reader/2026-12-21-onboarding-redesign/project/`; T3, T4 and T5 are no longer built.

## Decisions

Owner: the quotes above. They replace the 5-step tour of Slice 701.

Decided by this session:

- The tap on the ⋮ stop ends the tour: "done" is saved first, then the shelf locks. The options sheet does not open, so the next thing on screen is the child's shelf. The board's note: "The next tap ends onboarding on the locked shelf."
- The enum's values 3, 4 and 5 stay as named, retired values, so an old saved number is never read as something else.
- An older install that starts the tour at its first unlock (Slice 701 part F) gets the same two stops.
- With no internet the tour waits as today and never ends by itself.

## Work

- [x] 1. `TourSteps`: two steps; `After(BookMenu)` ends; a saved 3, 4 or 5 is finished, saved as done once, and sends no `done` count for a tour that did not end now. (`TourProgress.Settle`, `TourSteps.IsRetired`; the enum values 3, 4 and 5 stay, marked retired.)
- [x] 2. The end: done, then lock, then the shelf, on Android, iOS and Windows, on phones, foldables, tablets and Windows. (`TourSession.MenuPressed` stores done, takes the layer and hold down, counts `done`; `GalleryPage.OpenRequestedAsync` then locks through `ToggleLockAsync` and never opens the sheet.)
- [x] 3. Delete the three stops: their layers, rail and wide layouts, the 0:30 chip, their texts in 22 languages, and the unused `Tour_Loading` text (in `AppResources.Tour.cs` and its resx files, left over from Slice 596 item 10). (Kept on purpose: `TourWide_LanguagesTitle`, which `StorePage.xaml` still uses as the book page's languages title.)
- [x] 4. The free books at the first stop come from the live list, so the stop is right before and after Slice 773's change. (Nothing to change: `StorePage.Tour.cs` already counts the live rows; `TheFreeBooksStopHasNoBookTitleIdOrCountOfItsOwn_ItFollowsTheLiveList` pins it.)
- [x] 5. Tests and flows: the tour ends after the 2nd stop; from a saved 3, 4 and 5 it is finished and the app opens on the locked shelf; a kill between the two stops resumes at the 2nd; `tour_step` sends only the three values.

## Built (cloud batch 1)

Also touched, outside the first Touches line: `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines: `TabView` and `LockView` had no user left). `TourSheetHold`, `TourSurface.StepSurface`, `TourGeometry.ChipOver`, `TourSide.Beside` and `TourLayout.PointerY` are deleted with the stops that used them.

## Built (batch 3)

- Found: the Windows check `dino-old-user-tour` showed no card because the Store home was still scrolled down and the Free books row was off screen; on the iPhone simulator the flows tapped Good Enough, which the live store sells, so the shelf locked it after the restart.
- Changed: the tour's first stop now closes All books and scrolls the Store home to the top (`StorePage.TourShowHomeTop`, once per prepare, also when the Store is in front), with a source test; the two iOS flows tap the 2nd Free books card (The Three Little Pigs, free on the live list) instead of the 1st. `TourShowHomeTop` stores one pending request. It is carried out when the Store page is really on screen (`StorePage._onScreen`), else on its next appearing.
- Two earlier fixes were wrong and the redesign replaced them. The first sent the scroll to a tab that was still hidden. The second tested `!IsVisible`, but `IsVisible` stays true on a hidden tab, so the test never held.
- `tools/desktop-vm/checks/dino-old-user-tour.ps1` leaves the Store scrolled down before stop 1, and its first wait takes any card on screen, not only the first one in the tree.
- Also touched: `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` and `src/Dino/DinoReader.App/StorePage.xaml.cs`.

## Not yet verified

- [phone] Foldable emulator: a picture of the two cards and the locked shelf (`dino-fold-onboarding-tour.yaml`), and the retired step 3 (only `onboarding-tour.yaml` sets it).
- [session] Windows VM: a saved step 3, 4 or 5 (no check does it; `dino-onboarding` does not).

## Verification

- `node .github/scripts/test-map.mjs run`; the tour flows on the S21, a foldable emulator, an iPhone and an iPad simulator, and the Windows VM.

Device result on the last Store-scroll redesign (the app code of c97a031b):

- Windows VM, `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-old-user-tour`: PASS. The Store, left scrolled down behind the Books tab, came to the front at the top of its home with the first card. No picture of that moment (the script takes none). The run before it stopped in the script's own setup: it waited for the first Store card only, which has no place on screen while the home is scrolled down; it now waits for any card (`Find-AnyStoreCard`).

Device results before that redesign:

- S21, `onboarding-tour`, at ebe158c6a and again at 28e16b103: PASS. Both cards match the boards in text and ring, the end is the locked shelf with no layer, a kill at stop 2 resumed there, and a saved step 3 counted as done.
- Foldable emulator, `dino-fold-onboarding-tour` and `dino-fold-old-install-tour`, at 28e16b103: PASS. No pictures were saved.
- iPhone simulator, `ios-onboarding-tour`, at 28e16b103 merged with `main`: [PASS](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52731687474). No screenshots.
- iPad simulator, `ios-fold-onboarding-tour`, same code: [PASS](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52735939190) on the second attempt. No screenshots.
- Windows VM, `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-old-user-tour`, at 28e16b103: PASS.

The phone and simulator flows were not rerun on the redesign. Read from the code, not tested: on a first run the Store page does not exist yet when stop 1 prepares, so the change does nothing there. The exception is a tour that was blocked at that moment and prepares later.

## Review

Findings files, all under `D:/ReadTheStupidText-worktrees/`:

- `reviews/s778-high.md`: 1 important (fixed), 5 small.
- `reviews/s778-medium.md`: check pass, no findings.
- `reviews/s778-medium-2.md`: 1 important (the first scroll fix was wrong), 5 small.
- `reviews/s778-medium-3.md`: 1 important (`IsVisible`, fixed by the redesign), 1 small.
- `reviews/s778-medium-4.md`: clean, 1 small.
- `reviews/s778-medium-5.md`: clean, 1 small (only the fix of the Windows check).

*From review:*

- review read: reviews/s778-high.md findings 6/6 "The manifest was not updated for the new two-stop flows."
- review read: reviews/s778-medium.md findings 0/0 "is valid JSON (196 rows, no duplicate shot names)"
- review read: reviews/s778-medium-2.md findings 6/6 "the scroll is sent before the Store tab is shown and is never retried"
- review read: reviews/s778-medium-3.md findings 2/2 "is always false, so a hidden Store never scrolls again"
- review read: reviews/s778-medium-4.md findings 1/1 "the new hidden-Store step has no run without the fix"
- review read: reviews/s778-medium-5.md findings 1/1 "a home left scrolled past every StoreCard would still fail here"
- Applied #1 of `reviews/s778-high.md` (important: the screenshot manifest): commit 2c412c936, confirmed by `reviews/s778-medium.md`; no separate fixer report file.
- Applied #5 of `reviews/s778-high.md` (small: the `tour_step` events row): commit 2c412c936, confirmed by `reviews/s778-medium.md`; no separate fixer report file.
- Applied #1 of `reviews/s778-medium-2.md` and #1 of `reviews/s778-medium-3.md` (important: the Store scroll): commit adaa893c2, confirmed from the code by `reviews/s778-medium-4.md`; no separate fixer report file.
- Skipped #2 (`reviews/s778-high.md`): "the tour is over, the options sheet did not open, the shelf stays unlocked with no layer" - rare; the next start repairs it.
- Skipped #3 (`reviews/s778-high.md`): "the mock decides; record in the slice that the wording stays" - the stop-2 title and body match the board; the hint wording was not compared.
- Skipped #4 (`reviews/s778-high.md`): "Leftovers of the deleted stops" - unused helpers and comment text only, nothing behaves differently.
- Skipped #6 (`reviews/s778-high.md`): "only checks that the next 260 characters after the first" - a weak test, but it still catches the removal it is for.
- Skipped #2 (`reviews/s778-medium-2.md`): "The pick rests on tree order" - right with today's live free list; Slice 773 changes that list, so that slice must look at the two iOS flows.
- Skipped #3 (`reviews/s778-medium-2.md`): "this flow never restarts the app" - comment wording only, nothing behaves differently.
- Skipped #4 (`reviews/s778-medium-2.md`): "an open book page or the Dino Plus page stays over the home" - no shipped path leads there.
- Skipped #5 (`reviews/s778-medium-2.md`): "only the lost All books filter is new" - intended: the first stop closes All books to show the home.
- Skipped #6 (`reviews/s778-medium-2.md`): "the new test only scans source text" - it still catches the removal it is for.
- Skipped #2 (`reviews/s778-medium-3.md`): "does not mean the Store tab is in front" - older than this slice (Slice 701d), not changed here.
- Skipped #1 (`reviews/s778-medium-4.md`): "it is not shown that it can fail" - reason: proving it costs a second Windows build without the fix and another VM run; the source test in `TourSessionTests` does fail without the fix.
- Skipped #1 (`reviews/s778-medium-5.md`): "a home left scrolled past every StoreCard would still fail here" - reason: the check then fails, it never passes wrongly.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2860 a throwing `ToggleLockAsync` after "done" leaves the shelf unlocked until the next start (reviews/s778-high.md #2)
- src/Dino/DinoReader.App/Resources/Strings/Features/TourWide.resx:10 the stop-2 hint "Tap ⋮ to try it." was not compared with the board (reviews/s778-high.md #3)
- tools/desktop-vm/checks/_lib.ps1:243 an unused variable and helper of the deleted stops, and comments that still say "five-step tour" (reviews/s778-high.md #4)
- tests/Dino/DinoReader.Tests/TourSessionTests.cs:223 the "no done count" test reads only a 260-character window (reviews/s778-high.md #6)
- .maestro/dino/ios-onboarding-tour.yaml:63 both iOS flows pick the free card by position with no title check (reviews/s778-medium-2.md #2)
- .maestro/dino/ios-fold-onboarding-tour.yaml:53 the comment speaks of a restart this flow never does (reviews/s778-medium-2.md #3)
- src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:23 `TourShowHomeTop` does not close an open book page or the Dino Plus page (reviews/s778-medium-2.md #4)
- src/Dino/DinoReader.App/Tour/TourSession.cs:96 a second prepare after a lock clears the All books filter (reviews/s778-medium-2.md #5)
- tests/Dino/DinoReader.Tests/TourSessionTests.cs:297 the scroll test only scans source text (reviews/s778-medium-2.md #6)
- src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:19 `TourFreeShelf` and `TourFreeRow` read `IsVisible`, which does not mean the Store is in front (reviews/s778-medium-3.md #2)
- tools/desktop-vm/checks/dino-old-user-tour.ps1:141 the hidden-Store step was not shown to fail without the fix (reviews/s778-medium-4.md #1)
- tools/desktop-vm/checks/dino-old-user-tour.ps1:121 a home scrolled past every card still fails the wait (reviews/s778-medium-5.md #1)

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: A corner tab's page is in front when its `_onScreen` is true; `IsVisible` stays true on a hidden tab, because the tab's host is what is hidden (`Tour/StorePage.Tour.cs`). (Slice 778: docs/plan/slices/778-dino-tour-two-stops.md)
