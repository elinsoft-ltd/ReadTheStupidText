# Slice 838 — Dino: small faults people see in the app
**Product:** Dino

*Built and merged as PR #3121 (c3e3b98ad, 2027-01-02, `[skip ci]`), not released yet; not yet seen on an iPhone. Planned 2027-01-02, owner: "cant you put anything to be implemented now?" These are faults found earlier that stood in `plan.md`, Outstanding work, with no slice.*

**Untried:** none

Part D rested on a cause read from code; its Windows VM check passed on 2027-01-02 (below). Part C (the two wide columns when a phone is turned on a language step) was tried and did not work on the emulator, so its code was taken out again; it is back in `plan.md`, Outstanding work.

**Analytics:** none: no new screen, button or choice. Words and a tooltip change; `book_update` `failed` (existing event) is now counted once per staged book and version.

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.{ar,pl,ru,uk,ro}.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/{Music,BookPage,Playlists,PaidShelf,StoreHome,StoreSearch}*.resx` (counted lines only), `src/Dino/DinoReader.App/Resources/Strings/Features/SonosPlus*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.SonosPlus.cs`, `src/Dino/DinoReader.App/CloseQuestionPage.cs`, `src/Dino/DinoReader.App/UiCulture.cs`, `src/Dino/DinoReader.App/SonosLinkPage.xaml`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `src/Dino/DinoReader.App/TransportRow.cs`, `src/Dino/DinoReader.App/DinoKeyTarget.cs`, `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs`, `src/Dino/DinoReader.App/StagedBookUpdates.cs`, `src/Dino/DinoReader.Core/ReportedFailures.cs` (new), `tests/Dino/DinoReader.Tests/` (new tests), `docs/analytics/events.md` (one row).

## Work items

- [x] **A. A counted number is never followed by a noun form that only fits some counts.** No screen in the app picks plural forms; most languages already write "Noun: {0}". Arabic does not (`Record_Lines` "{0} أسطر" for every count; also the recorded-lines and recorded-pages lines and other counts), and a few Polish, Russian and Romanian lines do not either. Give those lines the "Noun: {0}" form. A test holds the list. Android, iOS, Windows (words only).
- [x] **B. A Farsi or Arabic text that starts with a Latin name reads right to left.** "Close Dino?" in Farsi starts with the app's name, so the label takes left to right from the first letter. Direct it as the Sonos Connect page does (`LanguageCard.RtlIsolate`, rule in `src/Dino/DinoReader.App/CLAUDE.md`). A test lists every ar and fa value whose first letter is Latin.
- [x] **D. Windows: no button tooltip lies over the preview-end pop-up.** Recorded in Slice 775 as "Next sentence" tooltip; the app has no such words, likely the transport row's "Next page" tooltip. Take the transport row's tooltips away while the pop-up is open and put them back after.
- [x] **E. A staged book update that keeps failing counts `failed` once per book and version,** not at every apply (`StagedBookUpdates.ApplyOneAsync`, generic catch).
- [x] **F. The Sonos Connect page says before the press which Sonos is linked.** The page only gets a one-time code: Sonos sends no name for the home, so the app cannot name it. One sentence above Connect says to press it only for a connect the person started in their own Sonos app.

**Verification:** after the build, on the emulator: the Farsi close question reads in order (B); Arabic Record screen counts (A). Windows VM: preview end reached with the mouse on Next shows no tooltip (D). Sonos Connect page shows the new sentence (F).

## Built (cloud batch 1, code not compiled for the Android, iOS and Windows heads)

- A: Arabic lines (about 22 keys), pl `BookPage_Pages`, ru `Music_WholePlaylist`, ro `StoreSearch_BooksMany` and `SonosPlus_DaysLeft` now read "Noun: {0}"; Arabic minutes are "{0} د". `CountWordsTests` holds the fixed keys. Fixed counts (passcode digits, own-music limit `Music_OwnHelper`) stay.
- B: `UiFlow.Directed` / `UiFlow.ForAppLanguage` (moved from `SonosLinkPage`, which keeps a one-line `Directed` wrapper for its tests); `CloseQuestionPage.Question()` uses both. `LatinStartRightToLeftTests` lists every ar and fa value that starts with a Latin letter.
- D: `TransportRow.SetTipsHidden` clears the three tooltips with a null text (`DesktopTips.Clear`) while `PreviewEndSheet` is open (`OpenEndSheet`) and puts the last words back in `CloseEndSheet`, the only close path.
- E: `ReportedFailures` (Core) marker file `<package>.failed` beside the staged package, claimed in the generic catch of `StagedBookUpdates.ApplyOneAsync`, deleted in `DeleteEntry` before the empty-folder check; `events.md` row updated.
- F: `SonosPlus_OwnSonos` in all 22 `SonosPlus*.resx`, label above Connect, hidden with it on Windows, in `DirectTexts`.

## Not yet verified

- The iOS head is built only by GitHub; iPhone is unseen for A, B and F.
- Arabic, Farsi, Polish, Romanian and Japanese sentence of F are machine-written plain translations; a native read is not done.

## Review

Review 1 (`/root/reviews/s838-1-high.md`, findings posted on PR #3121): important #1 (the `.failed` marker outlived a package staged afresh) fixed in `StagedBookUpdates.Stage` (marker deleted before the move, and for the older packages it replaces; that also closed small #2) with a source test.

Review 2 (medium, the review-1 fix): no important finding.

Check pass (medium, the later commits): no important finding, 2 small. The `Analytics` line naming part C's layout timing is corrected; the Farsi `Gate_Failed` direction is a line in `plan.md`, Outstanding work.

Small findings:

- 8 lines, moved to docs/plan/small-findings.md.
- The null tooltip text on Windows (review 1, unconfirmed then): the Windows VM check below found no tooltip while the pop-up was open.

Findings files: `reviews/838-high.md`, `reviews/838-medium.md`, `reviews/838-check.md`.

## Checked on the emulator (2027-01-02, dev build of c4344eb3d plus the tooltip compile fix)

- A passed (Arabic Record intro: "الأسطر: 25"), B passed (Farsi close question reads right to left), F passed (sentence above Connect in English and Farsi). Screenshots in `reviews/838-emu/`.
- C failed: two very wide columns over the heading for about 0.25 to 0.35 s on two of three turns, and on the second language step (`reviews/838-emu/C-FAULT-turn-8916ms.png`). The dispatched new measure did not help, so both C changes were removed.

## Checked on the Windows VM (2027-01-02)

- D passed (`dino-store-tips`, `reviews/838-vm/run.log`): the "Next page" tooltip showed on hover before the pop-up, no tooltip with the pointer resting on or arriving at Next while the pop-up was open, and the page tooltips showed again after Esc. Screenshots in `reviews/838-vm/shots/`.
