### Slice 830: Dino: large system text and tall windows keep every word and button in view
**Product:** Dino

*In progress: part A built 2027-01-02 (PR #3087), part B not built. Planned 2027-01-02 from bugs the helpers of that day's run found and no slice held.*

**Untried:** none

split-ok: its own screens and about half a day, built beside the other app slices; only its gate part waits for Slice 826 part D

**Analytics:** none: layout only, no new screen, button or choice

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.Core/ShelfTitleRules.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: layout rule tests) (over 20 lines). Open now in the same files: Slice 826 part D (PR #3080) rewrites the gate page, so part B waits for it; Slice 806 part D (PR #3071) touches the shelf.

**Starts after:** part A: none. Part B: Slice 826 part D. It sizes the card that part rebuilds.

Decided here: the rule the side menu got in Slice 821 holds for the whole app's fixed places: a word is never cut with dots or pushed off screen at a large system text size; it wraps or gets smaller.

Evidence: Windows at 225% text size clips the grown-ups' gate on the right and cuts book titles ("The Thre...", "Good...") (Slice 821, *Found while checking*). In code the card's width is fixed in dp and does not grow with text (`GatePage.xaml.cs:251-254`, `OnboardingLayout.cs:439-451`), and titles are capped at 2 or 3 lines with a tail (`GalleryPage.xaml:35-55`, `ShelfTitleRules.cs:82,183`). On a tall window (portrait tablet, the Windows window) the gate card stretches almost to full height with a large empty area under "Back to my books" (Slice 818, seen also on a build without its changes); likely the card's scroll view takes the whole height (`GatePage.xaml:18,26`).

**A. Book titles and the side menu**
**Touches, part A:** `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfTitleRules.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (over 20 lines), `src/Dino/DinoReader.App/TitleProbeLabel.cs` (new, under 40 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (under 20 lines), `src/Dino/DinoReader.Core/LabelFit.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: title rule tests) (over 20 lines)
**Waits for:** none

- [x] **A1.** Book titles under the covers are whole at 225% on Windows and at the largest phone text size.
- [x] **A2.** A side-menu name that was made smaller returns to full size when the system text size is lowered while the app is open (`CornerTabs.cs:178`).
- [x] **A3.** (was B3) Android phone at font scale 2.0: the bottom bar's "Settings" and "Locked" do not touch (seen on the part A build, 2027-01-02). Every name keeps a gap of at least 6 to its neighbours; when one needs less than full size all names shrink by the same factor (`LabelFit.BarSize`, tested), never dots, never hidden. Built in batch 5; on the Android phone emulator at font scale 2.0 there is a visible gap between "Settings" and "Locked".

*Changed while building:*
- Batch 5 (review fixes): the lock tip's cut check runs after the rail arranges its foot and a cut is forgotten on lock or row-height change (`CornerLayout.CutAfter`); a text size change inside one line band sets the titles up again (`ShelfTitleRules.TextScaleMoved`); kana and Han titles are not shrunk for a "whole word" (`ShelfTitleRules.WordToKeepWhole`).
- A tile title gains lines at a large text size and is drawn smaller when a word would still not fit (`ShelfTitleRules.cs`, `FitTitleLabel` in `GalleryPage.xaml.cs`).
- A device run on 2027-01-02 (1cfbf555b) found long titles still ending in dots at 225% on Windows, "Tap to lock." cut off at the window's foot, and side-menu shortcut hints staying hidden after 225% was lowered to 100%. All three were fixed in this part.
- It also fixed an older Windows fault, on `origin/main` too (f3f15a3a6): at 100% long titles showed as one dotted line.

*Checked (2027-01-02):*
- Windows VM, Release MSIX: cold start at 225%, every shelf title whole in up to 4 lines (4 screens, 12 books); fresh start at 100%, long titles whole on two lines.
- Windows VM, Debug build: 225% lowered to 100% with the app open, all hints show and side-menu names are full size; unlocked at 225%, "Tap to lock." is whole.
- Android phone emulator, font scale 2.0: the app starts and the 4 shelf titles are whole.
- After batch 5, Windows VM, Release build: an unlocked window shortened and restored keeps "Unlocked. Tap to lock."; text 100% to 130% with the app open redraws the titles with no overlap; Japanese titles keep their normal size (none was long enough to wrap).
- After batch 5, Android phone emulator, font scale 2.0: a visible gap between "Settings" and "Locked".
- After batch 5, the Android and Windows Release builds compile.

**B. The grown-ups' gate**
**Touches, part B:** `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.Ways.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.Keys.cs` (under 20 lines), `src/Dino/DinoReader.App/Lock/LockWayViews.cs` (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeEnterView.cs` (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodePad.cs` (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: gate layout tests) (over 20 lines), `.claude/test-map.json` (10 lines: the new source test joins `dino-scanners`; also claimed by PR #3114)
**Waits for:** none

Built together with Slice 836 on top of Slice 826 part D's branch (2027-01-02), merged after PR #3080.

- [ ] **B1.** At 225% text size on Windows the gate, with every way to unlock that Slice 826 part D shows, is whole: nothing clipped, what does not fit scrolls.
- [ ] **B2.** On a tall window the gate card is only as tall as its content.
- *Built in cloud batch s830b-batch1 (not run on a device, so B1 and B2 stay open):* the card grows with the system text size (`OnboardingLayout.GrowthFor`, up to 1.6 times, capped by the window); the card has a height bound (`GateLayout.CardMaxHeight`) and its scroll view `VerticalOptions="Start"`, so it is only as tall as its content and scrolls when taller; pad keys no longer have a fixed `HeightRequest` (`PasscodePad`), the passcode-make pad scrolls and its Skip wraps. Tests: `GateLargeTextLayoutTests`.
- *Built in cloud batch s830b-batch2 (not run on a device):* on the short card (a phone held sideways) the words, the other ways and "Back to my books" stand in a column beside the ring or the pad; the foot has its own scroll bound (`GateLayout.ShortFootRoom`, `ShortFootRoomFor`, from the measured heading and field), moved between parents only after the layout pass; pad keys and Back are `TightButton`s (Android's 48 dp minimum height removed); the passcode page held sideways has two columns, its left column in its own scroll and 44 dp keys. Tests: `GateLargeTextLayoutTests`, `GateSidewaysSourceTests`. Reviews: `reviews/s830b-3-medium.md` (4 important, fixed) and `reviews/s830b-4-medium.md` (0 important).
- B3 moved to part A (item A3; it does not touch the gate files).

**Verification:** Windows VM at 225% and 100% (shelf, gate); Android tablet emulator upright, and a phone at the largest text size.

*From review:*
No findings skipped: no important finding is open, and the small ones are listed further down.
- Fixed: the fit wrote `Text` on the bound title label (`reviews/s830a-medium-2.md` #1); `reviews/s830a-medium-3.md` reads it as resolved.
- Fixed: a title could be fitted before the word probe could measure (`reviews/s830a-medium-3.md` #1); `Fit()` now waits for the probe.
- Fixed: a missing space made `GalleryPage.xaml` invalid XML (`reviews/s830a-medium-5.md` #1); checked by `reviews/s830a-medium-6.md`.
- review read: reviews/s830a-medium.md findings 5/5 "the Slice 704e comment now sits above RefitLabels"
- review read: reviews/s830a-medium-2.md findings 8/8 "the fit search runs on the UI thread for every title"
- review read: reviews/s830a-medium-3.md findings 5/5 "returns 0 when the probe is null or has no handler yet"
- review read: reviews/s830a-medium-4.md findings 2/2 "test reads only the body of ConfigureTitles"
- review read: reviews/s830a-medium-5.md findings 3/3 "so the XAML is not well-formed XML"
- review read: reviews/s830a-medium-6.md findings 0/0 "GalleryPage.xaml parses as well-formed XML"
- review read: reviews/s830a-fix-medium.md findings 1/1 "new item B3 (bottom bar labels) sits under part B, the gate part"
- Fixed in 84421ded, with tests: a shorter window hid the lock tip for good (`reviews/s830a-high.md` #1); the cut check now runs after the rail arranges its foot.
- Fixed in 84421ded, with tests: a text size change inside one line band left the titles on the old scale (`reviews/s830a-high.md` #2). It is the same point as `reviews/s830a-medium.md` #3, which had found no wrong result.
- Fixed in 84421ded, with tests: Japanese and Chinese titles were shrunk to fit one line (`reviews/s830a-high.md` #3).
- `reviews/s830a-high.md` #6 (part A's Touches line missed `GalleryPage.xaml.cs`): the line lists it now.
- The check pass over 84421ded, `reviews/s830a-medium-7.md`, found no important finding and 5 small ones, listed further down.
- review read: reviews/s830a-high.md findings 6/6 "A shorter window hides the lock tip for good, although it fits."
- review read: reviews/s830a-medium-7.md findings 5/5 "mixed-script title loses whole-word keep"

#### For CLAUDE.md
- (`src/Dino/DinoReader.App/CLAUDE.md`) A Debug-only method that uses the `Testing` namespace keeps its body under `#if DEBUG`: `[Conditional("DEBUG")]` drops only the calls, the body still compiles, and Release removes that namespace. (Slice 830: docs/plan/slices/830-dino-large-text-and-tall-windows.md)

#### Not yet verified
- Part A: Android tablet upright after the last changes (it passed before the last title change and was not rerun).
- Part A: a Japanese or Chinese title long enough to wrap.
- Part A: the S21.
- Part A: iOS.
- Part A: the reorder view after the last change.
- Part A: long titles at the largest text size on Android (that shelf had only 4 books).

#### Small review findings (not fixed)
- src/Dino/DinoReader.App/CornerTabs.cs:123 the Slice 704e comment sits above `RefitLabels`, not the method it describes (reviews/s830a-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1095 Resumed and Activated both fire, so two quick events queue two passes (reviews/s830a-medium.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1062 `SystemTextScale()` duplicates the gate page's text scale helper (reviews/s830a-medium.md #4)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:89 a narrow phone tile can reach 5 title lines; not checked on a device (reviews/s830a-medium.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3136 the fit search measures many times per title on the UI thread (reviews/s830a-medium-2.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3141 on Windows the box is scaled even when the title is drawn unscaled, leaving spare space (reviews/s830a-medium-2.md #3)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3072 the title setup is process-wide and reorder titles do not use `FitTitleLabel` (reviews/s830a-medium-2.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3116 `Fit()` is about 30 lines doing several things (reviews/s830a-medium-2.md #6)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:121 at text scale 1 or less the first unscaled guess is measured twice (reviews/s830a-medium-2.md #8)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3198 `WordProbe` is a process-wide static that each shelf page replaces (reviews/s830a-medium-3.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3193 the probe does not copy character spacing or text transform (reviews/s830a-medium-3.md #3)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3193 each fit check writes five probe properties, so the page grid measures again (reviews/s830a-medium-3.md #4)
- tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:288 the "never changes the page's children" test reads only `ConfigureTitles` (reviews/s830a-medium-4.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:236 the hint probe has no `NoWrap` (reviews/s830a-medium-5.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:3104 the static `SetupChanged` event holds each title label until its handler is set to null (reviews/s830a-high.md #4)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:137 only the word with the most characters is measured, not the widest (reviews/s830a-high.md #5)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:142 a title mixing a Latin word with kana or Han keeps no word whole (reviews/s830a-medium-7.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:99 a width-only root size change also forgets the cut tip, which may blink once (reviews/s830a-medium-7.md #2)
- src/Dino/DinoReader.Core/LabelFit.cs:112 a bar column 6 dp wide or less gets the full size, not the floor (reviews/s830a-medium-7.md #3)
- src/Dino/DinoReader.App/CornerTabs.cs:130 `FitAllBarLabels` fits all the bar names once per name (reviews/s830a-medium-7.md #4)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1189 no test covers the same-key branch calling `ApplyTileSizes`, and the reorder titles on it were not checked (reviews/s830a-medium-7.md #5)