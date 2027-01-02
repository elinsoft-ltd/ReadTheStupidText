### Slice 830: Dino: large system text and tall windows keep every word and button in view
**Product:** Dino

*Planned (2027-01-02), from bugs the helpers of the 2027-01-02 run found and no slice held. Not decided when it is built.*

**Untried:** none

split-ok: its own screens and about half a day, built beside the other app slices; only its gate part waits for Slice 826 part D

**Analytics:** none: layout only, no new screen, button or choice

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.Core/ShelfTitleRules.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: layout rule tests) (over 20 lines). Open now in the same files: Slice 826 part D (PR #3080) rewrites the gate page, so part B waits for it; Slice 806 part D (PR #3071) touches the shelf.

**Starts after:** part A: none. Part B: Slice 826 part D. It sizes the card that part rebuilds.

Decided here: the rule the side menu got in Slice 821 holds for the whole app's fixed places: a word is never cut with dots or pushed off screen at a large system text size; it wraps or gets smaller.

Evidence: Windows at 225% text size clips the grown-ups' gate on the right and cuts book titles ("The Thre...", "Good...") (Slice 821, *Found while checking*). In code the card's width is fixed in dp and does not grow with text (`GatePage.xaml.cs:251-254`, `OnboardingLayout.cs:439-451`), and titles are capped at 2 or 3 lines with a tail (`GalleryPage.xaml:35-55`, `ShelfTitleRules.cs:82,183`). On a tall window (portrait tablet, the Windows window) the gate card stretches almost to full height with a large empty area under "Back to my books" (Slice 818, seen also on a build without its changes); likely the card's scroll view takes the whole height (`GatePage.xaml:18,26`).

**A. Book titles and the side menu**
**Touches, part A:** `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.Core/ShelfTitleRules.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/TitleProbeLabel.cs` (new, under 40 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: title rule tests) (over 20 lines)
**Waits for:** none

- [ ] **A1.** Book titles under the covers are whole at 225% on Windows and at the largest phone text size.
- [ ] **A2.** A side-menu name that was made smaller returns to full size when the system text size is lowered while the app is open (`CornerTabs.cs:178`).

resume: part A stopped on 2027-01-02 after three cloud fix batches (PR #3087, head c6fe0ef, not merged). Device run at 1cfbf555b: long titles still end in dots at 225% on Windows (cut after three lines), the "Tap to lock." line is cut off at the window's foot, and the shortcut hints Ctrl+2, Ctrl+4 and Ctrl+L stay hidden after 225% is lowered to 100% with the app open. Passed: names return to full size, Android tablet and phone titles at font scale 2.0, app start on both. No cause is proven; next step is a logged Windows run before any further fix.

**Open, older than this slice:** at 100% text size the Windows shelf shows long titles as one dotted line ("Jack and the..."), also on `origin/main` (f3f15a3a6, 2027-01-02). Covered by batch 4 D1 (the title probe's line height is applied again after its size changes, and the box has a floor of lines x size x 1.25); to be confirmed on the device run.

**B. The grown-ups' gate**
**Touches, part B:** `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: gate layout tests) (over 20 lines)
**Waits for:** none

- [ ] **B1.** At 225% text size on Windows the gate, with every way to unlock that Slice 826 part D shows, is whole: nothing clipped, what does not fit scrolls.
- [ ] **B2.** On a tall window the gate card is only as tall as its content.
- [ ] **B3.** Android phone at font scale 2.0: the bottom bar's "Settings" and "Locked" do not touch (seen on the part A build, 2027-01-02); it does not hold part A's merge.

**Verification:** Windows VM at 225% and 100% (shelf, gate); Android tablet emulator upright, and a phone at the largest text size.
