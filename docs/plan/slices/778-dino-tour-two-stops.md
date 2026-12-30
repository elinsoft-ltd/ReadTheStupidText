### Slice 778 — Dino: the tour after setup has two stops and ends on the locked shelf
**Product:** Dino

*In progress (claimed).*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the shorter tour is useful on its own.

**Untried:** none

**Analytics:** `tour_step` as today with only `free_book`, `book_menu` and `done` sent from now on: how many finish the shorter tour; `playlists`, `settings` and `lock` stay in the Worker's list for older apps. Reused: `store_download`, `recording_made`, `notify_ask`.

**Touches:** `src/Dino/DinoReader.Core/TourSteps.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourWideLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/CornerTabs.Stacked.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/TourCardRows.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourHost.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourLock.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.Wide.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourRail.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourSession.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/TourHook.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.TourWide.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Tour*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/TourStepsTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourSessionTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourWideLayoutTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourLayoutTests.cs` (over 20 lines), `.maestro/dino/onboarding-tour.yaml` (over 20 lines), `.maestro/dino/ios-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/dino-fold-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/dino-fold-old-install-tour.yaml` (over 20 lines), `.maestro/dino/ios-fold-onboarding-tour.yaml` (over 20 lines), `.maestro/dino/helpers/tour-done.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding*.ps1` (over 20 lines), `src/Dino/DinoReader.Core/TourGeometry.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourLockHold.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourGeometryTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourLockHoldTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourFindingsTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourUsageAndRemovalTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourBookWaitTests.cs` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines)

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
- Changed: the tour's first stop now closes All books and scrolls the Store home to the top (`StorePage.TourShowHomeTop`, once per prepare, also when the Store is in front), with a source test; the two iOS flows tap the 2nd Free books card (The Three Little Pigs, free on the live list) instead of the 1st. A Store tab not in front when asked gets no scroll then and is scrolled once when it appears; in front means `StorePage._onScreen`, not `IsVisible`, which stays true on a hidden tab (finding 1 of `reviews/s778-medium-3.md`). Also touched: `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` and `src/Dino/DinoReader.App/StorePage.xaml.cs` (each under 20 lines).

## Not yet verified

- Android phone and foldable emulator: `onboarding-tour.yaml` and `dino-fold-onboarding-tour.yaml`: both stops show, the ⋮ locks the shelf with no options sheet, the retired step 3 opens on the locked shelf with no layer.
- iPhone and iPad simulators: `ios-onboarding-tour.yaml`, `ios-fold-onboarding-tour.yaml`: same, and no layer over the shelf after the lock.
- Windows VM: `dino-onboarding` (dots button locks, Esc does nothing at stop 2) and `dino-old-user-tour` (now with the Store left scrolled down behind the Books tab before stop 1; that step has not run yet).

## Verification

- `node .github/scripts/test-map.mjs run`; the tour flows on the S21, a foldable emulator, an iPhone and an iPad simulator, and the Windows VM.
