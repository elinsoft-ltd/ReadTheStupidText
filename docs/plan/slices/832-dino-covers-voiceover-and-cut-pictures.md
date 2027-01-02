### Slice 832: Dino: covers, "Try again" reachable by VoiceOver, no shifted title, no cut back cover
**Product:** Dino

*Planned (2027-01-02), from bugs the helpers of the 2027-01-02 run found and no slice held. Not decided when it is built.*

**Untried:** how iOS exposes a button that sits inside a view with its own spoken description (Apple's rule is that VoiceOver then does not reach it; not run here)

**Analytics:** none: the "Try again" tap is already counted by `book_closed`

split-ok: cover pictures only, useful alone and about half a day with its simulator probes, built beside the other app slices

**Touches:** `src/Dino/DinoReader.App/ArrivingCover.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/BackCoverPages.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Motion.cs` (under 20 lines), `.maestro/dino/closed-book-failed.yaml` (under 20 lines), `src/Dino/DinoReader.Core/BackCoverCard.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BackCoverCardTests.cs` (under 20 lines). Open now in the same files: Slice 806 part D (PR #3071) edits ArrivingCover.cs.

Evidence: a cover carries its own description and "Try again" is its child (`ArrivingCover.cs`, `SemanticProperties.SetDescription(this, ...)`), which by Microsoft's MAUI docs hides the child from the iOS screen reader. On some iOS closed covers the dark part reaches about 18 pt below the picture and pushes the title down (Slice 801, *Found, not fixed*; no cause visible in code). A wide back cover is drawn `AspectFill` (`BackCoverPages.cs:165`), so its sides are cut (noted by Slice 814; not seen on a device here).

- [ ] **1.** Probe VoiceOver: on the iOS simulator, a Debug log line says for a failed closed cover whether the cover and its "Try again" are each their own accessibility element. A cover that is one and holds the button proves the fault. The iOS flows read the element tree, so a passing flow proves nothing here. Write the result here.
- [ ] **2.** With VoiceOver and TalkBack a failed cover offers "Try again" (its own element, or a named action of the cover); a cover that is only downloading does not.
- [ ] **3.** Find why the dark part is taller than the picture on those covers (The Three Little Pigs, The Gingerbread Man) on the iOS simulator, then make dark part and title sit as on other covers.
- [ ] **4.** List the shipped books whose back cover is wider than the screen and screenshot one; draw it so that no text or face is cut. *List (read on the PC, 2027-01-02): all 33 shipped books' `back-cover.jpg` are 896 x 1200 (0.747 wide over high), so every one is cut at the sides on any stage narrower than 0.747 (a phone held upright). Fix: `BackCoverPicture.Frame` shows the whole width when the picture is wider than the stage. Built in batch 2 (the frame and its unit tests in `BackCoverCardTests.cs`): a stage narrower than the picture shows the whole width, centred vertically over the sand fill; a wider stage still fills it with 40% of the cut from the top. The screenshot on a phone held upright is left for the PC (*Not yet verified*), so this item stays unticked.*

**Verification:** iOS simulator screenshots and the item 1 log line; Android emulator with TalkBack's element dump. Hearing it on a real iPhone is the owner's check already listed under Slice 801 in `docs/plan/unverified.md`.
