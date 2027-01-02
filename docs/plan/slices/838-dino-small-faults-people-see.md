# Slice 838 — Dino: small faults people see in the app
**Product:** Dino

*Planned 2027-01-02. Owner: "cant you put anything to be implemented now?" These are faults found earlier that stood in `plan.md`, Outstanding work, with no slice.*

**Untried:** none

Parts C and D rest on a cause read from code, not proven (likely). C is seen on the emulator after the build; D needs a mouse on the Windows VM.

**Analytics:** none: no new screen, button or choice. Words, a layout timing and a tooltip change; `book_update` `failed` (existing event) is now counted once per staged book and version.

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.{ar,pl,ru,uk,ro}.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/{Music,BookPage,Playlists,PaidShelf,StoreHome,StoreSearch}*.resx` (counted lines only), `src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.SonosPlus.cs`, `src/Dino/DinoReader.App/CloseQuestionPage.cs`, `src/Dino/DinoReader.App/UiCulture.cs`, `src/Dino/DinoReader.App/SonosLinkPage.xaml`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs`, `src/Dino/DinoReader.App/OnboardingShell.cs`, `src/Dino/DinoReader.App/TransportRow.cs`, `src/Dino/DinoReader.App/DinoKeyTarget.cs`, `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `src/Dino/DinoReader.Core/ReportedFailures.cs` (new), `tests/Dino/DinoReader.Tests/` (new tests), `docs/analytics/events.md` (one row).

## Work items

- [ ] **A. A counted number is never followed by a noun form that only fits some counts.** No screen in the app picks plural forms; most languages already write "Noun: {0}". Arabic does not (`Record_Lines` "{0} أسطر" for every count; also the recorded-lines and recorded-pages lines and other counts), and a few Polish, Russian and Romanian lines do not either. Give those lines the "Noun: {0}" form. A test holds the list. Android, iOS, Windows (words only).
- [ ] **B. A Farsi or Arabic text that starts with a Latin name reads right to left.** "Close Dino?" in Farsi starts with the app's name, so the label takes left to right from the first letter. Direct it as the Sonos Connect page does (`LanguageCard.RtlIsolate`, rule in `src/Dino/DinoReader.App/CLAUDE.md`). A test lists every ar and fa value whose first letter is Latin.
- [ ] **C. Turning a phone sideways on a language step shows no broken frame.** Recorded 2026-12-29 (Slice 750 part P, `reviews/s750p-emu-columns/turn-transient-69.141s.png`): for 0.1 to 0.3 s the list lies over the heading in two wide columns. Likely cause: the shell's new columns and rows are set while a layout pass runs and are not measured until something else asks for a layout; and right after a turn the button grid has no room width yet, so it takes two columns. Ask for a new measure after the pass, and take the room from the window while the shell is still upright.
- [ ] **D. Windows: no button tooltip lies over the preview-end pop-up.** Recorded in Slice 775 as "Next sentence" tooltip; the app has no such words, likely the transport row's "Next page" tooltip. Take the transport row's tooltips away while the pop-up is open and put them back after.
- [ ] **E. A staged book update that keeps failing counts `failed` once per book and version,** not at every apply (`StagedBookUpdates.ApplyOneAsync`, generic catch).
- [ ] **F. The Sonos Connect page says before the press which Sonos is linked.** The page only gets a one-time code: Sonos sends no name for the home, so the app cannot name it. One sentence above Connect says to press it only for a connect the person started in their own Sonos app.

**Verification:** after the build, on the emulator: a sideways turn on the language step, recorded, shows no frame with the list over the heading (C); the Farsi close question reads in order (B); Arabic Record screen counts (A). Windows VM: preview end reached with the mouse on Next shows no tooltip (D). Sonos Connect page shows the new sentence (F).

## Not yet verified

## Review
