### Slice 746 — Dino: small review findings held by Slice 704 parts A and C

**Product:** Dino

*Cleanup check 2026-12-27 (origin/main c7438ef5a): keep open, not started. 9 of the 26 lines stay closed, 17 are left (13 original, a to d). The file and code claims of the 13 were read again and hold; a to d were not rerun, their screenshots are still there, the named code is unchanged since part A and `reorder-drag.ps1` still swipes 30% of the view. The comment of the `LayoutPassTrace.cs:180` line now sits near line 238. No `Starts after`; the picker holds 746 only behind Slice 698c in the order.*

*Cleanup check 2026-12-26 (origin/main 307dd3b17): keep open, not started. 9 of the 22 lines are closed (ticked below), 13 are left and still true in the code. Part C of Slice 704 is merged (#2616), so the flow and workflow lines are free; part A, which then held `LayoutPassTrace.cs` and `tests/Dino/DinoReader.Tests/**`, merged on 2026-12-27 (#2658), so nothing holds this slice.*

*In progress (claimed 2026-12-29, PR #2738).* Planned (2026-12-25, moved out of Slice 719 by the plan cleanup). Four lines added 2026-12-27 from the checks of Slice 704 part A (lines a to d below).*

**Untried:** none

**Analytics:** none: comments, test flows, tests, CI checks and layout fixes; no new screen, button or choice.

**Touches:** `.maestro/dino/**` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 40 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines, only if the heading font of the Korean line is fixed), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 40 lines), `src/Dino/DinoReader.App/DinoKeyTarget.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfOrderGrid.cs` (under 20 lines), `.github/scripts/ios-sim-flows.mjs` (under 20 lines), `.github/scripts/ios-sim-flows.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/ShelfReorderTiles.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryLanguagesPage.cs` (under 20 lines), `tools/phone/checks/reorder-drag.ps1` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)

**Migrations:** none

**Why.** 22 small findings of Slice 719 are in files that Slice 704 parts A and C hold. Slice 719 closes without them.

**The rule for every item.** Read the named review file first; line numbers are those of the review and may have moved (several flows changed in Slice 701 part A). Each line is fixed with a check, or closed with one sentence saying why it stays.

**Work items** (full text of each line: `docs/plan/slices/719-dino-small-review-findings-since-704.md`, marked "Moved 2026-12-25"):

- [x] `.maestro/dino/needs-file/themed-icon-s21.yaml`, 5 lines: :84 `Dino.*` matches store and dev app (498-partb-high #3); :7 restore is skipped when Maestro is killed (#4); :76 Home may be pressed too early (#5); :137 Apply tapped with nothing changed (498-partb-check-2 #2); :33 changed flags set before Apply (#3). Closed: the flow was deleted on 2026-12-26 (6dcb356bc) and replaced by `tools/phone/checks/themed-icon.ps1`, which restores in a `finally` and waits for Apply.
- [x] `.maestro/dino/ko-language-onboarding-read.yaml:34` passes with English screens; heading hard-codes `DinoFonts.Ui` (664d-high #8)
  - Built 2026-12-29: the heading part was already fixed (`OnboardingSteps.Languages.cs:286` `Heading` uses `DinoFonts.ForText(text, DinoFonts.Ui)`, and :48 and :306 the same). The flow now waits for the Korean title "이야기 언어" (`Onboarding_LanguagesTitle` in `AppResources.ko.resx:97`) and asserts the English "Stories in" is not shown, so English screens fail it.
  - Checked 2026-12-29 on the emulator (build ce7a20d118eb): passes in 45 s.
- [x] `.maestro/dino/subscription.yaml:3` stale header comment (686-medium #2)
  - Built 2026-12-29: the header now says the flow stops at the lapse and that the yearly buy, trial and grace flips, offline notice and renewal are in `subscription-renew.yaml`; the line-23 comment says the offline notice is checked there.
- [x] `.maestro/dino/shelf-reorder.yaml:56` checks only the 2nd title; stale comments (686-medium #3). Checked 2026-12-26: the two quoted comments ("Before: ...", "tortoise") are gone; after Done only the 2nd title is still checked.
  - Built 2026-12-29: the flow reads all four titles at the start and, after Cancel, after Done and after the restart, checks every place (first stays, old 4th, old 2nd, old 3rd).
  - Checked 2026-12-29 on the emulator (build ce7a20d118eb): passes in 192 s.
- [x] `.maestro/dino/first-book-slow-link.yaml:40` second book picked by a fixed card index (686-item10 #3). Closed: the flow was deleted with the first-book picker (0da5b65e2, Slice 701 part A).
- [x] `.maestro/dino/read-aloud-card-pause.yaml`, 2 lines: :48 misleading comment; :53 shade left down after a failure (686-item10-device #1, #3). Closed: the comment was rewritten (no 1% start claim), and `onFlowComplete` now presses Home after a pass or a failure.
- [ ] `.maestro/dino/dino-landscape-settings-ar.yaml:75` and `-fa.yaml:75` assert the hidden `LockChip` (703c-check2 #1)
  - Built 2026-12-29: both flows now assert `GalleryLock` (the rail's lock row) with the page open, as `dino-landscape-settings.yaml:66-68` does.
  - Not yet verified: `dino-landscape-settings-ar.yaml` and `-fa.yaml` on the emulator. Both failed on 2026-12-29 before that line, because Settings never opened: the app's own fault, line e.
- [ ] `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml`, 2 lines: :22 sums every number; :12 English-only (s672-gate-ios-medium-2 #2, #3)
  - Built 2026-12-29: the numbers are read into a list and the helper fails with a label unless there are exactly two, then adds those two. English-only stays, with the reason in the file: no AutomationId reaches the question or the hold line on iOS, and both callers (`ios-onboarding-tour.yaml`, `ios-release-stall-spans.yaml`) start on a fresh simulator whose first-run page they wait for in English.
  - Not yet verified: `ios-release-stall-spans.yaml` or `ios-onboarding-tour.yaml` on the iOS simulator (dinoreader-ios-sim.yml). Run 52462546374 stopped before the gate, line f.
- [ ] `.github/workflows/dinoreader-ios-sim.yml`, 3 lines: :667 false "no slow page"; :645 passes when the container cannot be read; :80 release_spans accepted with the default flow (s672-high #3-#5)
  - Built 2026-12-29: a release_spans run now says the trace ran with page watching not compiled in (not "no slow page"); a release_spans run fails when the data container cannot be read; `ios-sim-flows.mjs` (the "Check the flow input" step, `RELEASE_SPANS` env) refuses release_spans with any flow but `ios-release-stall-spans.yaml` alone. Two cases in `ios-sim-flows.test.mjs`.
  - Checked 2026-12-29 (release_spans run 52462546374): the input was accepted and the data container was read. The "page watching not compiled in" words are read again in the run of line f: that run's log still shows the old sentence "no page had a burst of 40 layout events or 500 ms" somewhere, so read which step prints it and correct it if it is a result line of a release_spans run.
- [x] `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:180` "Debug only" comments (s672-high #7)
  - Built 2026-12-29: the class comment (line 11) and the catch comment (near 238) now say page watching is Debug only while the file and `Note` also compile into the Release measuring build.
- [x] `tests/Dino/DinoReader.Tests/StoreStoryTests.cs:271` gender facts pass with a missing character (s703b-high #1)
  - Built 2026-12-29: `AssertEachIsStoredWithItsGender` first fails when an expected character is missing from the cast (and names it). The books are not here, so the test class was not run in this session; the helper change is compiled.
- [x] `tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs:379` no Farsi/Arabic punctuation test (s695-high #4). Checked 2026-12-26: one case ends the tag with «،» (the colon theory); no test uses «؟».
  - Built 2026-12-29: four cases in the colon theory: Arabic comma U+060C before a tag becomes the colon, Arabic question mark U+061F keeps its mark. All hold with the parser as it is (`SpeakerFirst.TagStops` has U+060C, `OpenEnded` U+061F); no reader change.
- [x] `tests/Dino/DinoReader.Tests/ShelfTitleChoiceTests.cs:27` duplicate test (s695-high #5). Closed, it stays: it passes a shipped title, so it is the only test that fails if the code table wins over the book's own; the test above it passes none.
- [x] `tests/Dino/DinoReader.Tests/AudioPackTests.cs:155` hash suffix no longer checked (s695-tests-medium #2)
  - Built 2026-12-29: the record test matches the hash against `^[0-9a-f]{64}(\+<version>-<older versions joined by .>)?$` (form from `AudioPacks.PackHash`). Needs the books, so run on the PC.

Added 2026-12-27, found during the checks of Slice 704 part A and not caused by it (it changes no layout); full text in `docs/plan/slices/704-dino-small-review-findings.md`, *Found during the checks (part A)*:

- [x] a) Windows at 225% text: two-line titles under the covers in reorder overlap, their tops hidden under covers (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-hint-en.png`, `run1/s704a-hint-fa.png`, `run3/ja/s704a-hint-ja.png`).
  - Built 2026-12-29: `DesktopTips.LineHeight(multiplier)` (multiplier times Windows' text size) is used by the reorder title label; `ShelfReorderView` reserves the title height times the text size (`ScaledTitleHeight`), which flows into `ShelfOrderGrid.Fit` and the label's `HeightRequest`. The cause is likely, not read in MAUI's source here (no network to it): a fixed `TextBlock.LineHeight` from the unscaled size. If MAUI already scales, the lines are spaced wider, not overlapped.
  - Checked 2026-12-29 on the Windows VM at 225%: the title is two separate lines, none cut or under a cover (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746/s746-hint-en.png`).
- [x] b) Windows at 100% text: a cover lifted by keyboard is clipped at the top of the grid and its title is hidden (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-space-held-lifted.png`).
  - Built 2026-12-29: `ShelfOrderGrid.Fit` keeps at least `LiftOverhang(cover)` (5% of the cover plus the 10 dp rise) above the first row, on every platform; the lifted look is unchanged (constants moved to Core, the tile view reads them). Slot maths and drop spot use the same `Top`. Three tests in `ShelfOrderTests.cs`. The title hidden under a lifted book is on purpose (`ShelfReorderTiles.cs` `ApplyLiftToChild`), so that half stays closed.
  - Checked 2026-12-29 on the Windows VM at 100%: the lifted cover is whole at its top edge (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746/s746-space-held-lifted.png`); `dino-reorder` passes, hint to grid 19 px (limit 24).
- [ ] c) Windows at 225% text: the story languages page's two explanation lines overlap and the first is clipped; likely the `LineHeight` at `StoryLanguagesPage.cs:253` (not proven).
  - Built 2026-12-29: `StoryLanguagesPage.cs` lines 252, 253 and 374 use `DesktopTips.LineHeight(1.2)`.
  - Checked 2026-12-29 on the Windows VM at 225%: the two explanation lines are apart and whole (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746/s746-story-languages-three.png`).
  - Not yet verified: the line under the list ("Three picked. Untick one to choose another.") at 225%, which got the same change.
- [x] d) `tools/phone/checks/reorder-drag.ps1` fails its vertical quick swipe on the emulator: the shelf moved 487 px, the check wants one tile (547 px) from a 566 px swipe; likely the script's limit, not the app's.
  - Built 2026-12-29: `reorder-drag.ps1` wants `Get-WantedScroll`: the swipe's own length times 0.8, at most one tile (566 px wants 452, the 487 seen passes; no scroll, or a picked-up book, still fails).
  - Checked 2026-12-29 on the emulator: passes, moved 882 px where 453 was wanted (567 px swipe).
- [ ] e) Phone on its side, every language: once the corner is unlocked, the rail's tip under the lock ("Tap to lock. Locks itself in 30s without a grown-up tap.", three lines) pushes the lock row up over the Settings tab, so a tap on Settings locks the shelf. Found by this slice's own check on 2026-12-29 (emulator, 411 dp high): `dino-landscape-settings-ar` and `-fa` never reached Settings; screenshots in `D:/ReadTheStupidText-worktrees/reviews/s746-emu/probe` (English: Settings 678 to 718, lock row 737 to 795; Arabic: Settings 677 to 718, lock row 698 to 755, drawn over it).
  - Cause: `CornerTabs.cs` `RebuildRail` and `RestyleLockLayout` show the tip without asking whether the rail has the height for four tabs, the lock row and the tip.
  - Fix: hide the rail's tip when it does not fit. A pure rule in `CornerLayout.cs` (rail height, the rail's sizes, the tip's measured height at the rail's width; no fixed screen size), asked again when the lock opens, the text or language changes and the rail's size changes. The tabs and the lock row never move or shrink. The seconds stay visible in the chip at the top of the page. Where the tip fits (tablet, Windows) it stays as it is.
  - Tests in `CornerLayoutTests.cs`: a phone on its side hides it, a tablet and a Windows window show it, a taller tip (large text) hides it where it no longer fits.
  - Check: emulator `dino-landscape-settings`, `-ar` and `-fa`; Windows VM: the tip still shows in the rail.
- [ ] f) `.maestro/dino/ios-release-stall-spans.yaml` stops on a fresh simulator: it expects the unlocked Store right after the languages page, but the first run now goes on with "Hear Dino read", "Read Pip's line" and the tour (run 52462546374: `id: LockChip` not visible after Continue).
  - Fix: walk those steps the way `ios-onboarding-tour.yaml` does (`OnboardingContinue`, then `OnboardingSkipStep`), then wait for the unlocked Store. A Release build has no test store, so the flow must not tap a book; it must hold with the tour's card on screen, also after each return from the background. Correct the header comment that says the first run is two pages.
  - Check: `dinoreader-ios-sim.yml` with `release_spans=true` and this flow alone.
- [ ] g) Windows at 225% text, seen once on 2026-12-29: after a cold start the locked shelf's rail had no lock row and no line above it for over 55 s, so a grown-up cannot unlock by mouse (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746b/s746-fail-c_story_languages_225.png`). An earlier start at 225% did show it. Cause not known; `CornerTabs.cs`, `ShelfHeader.cs` and `GalleryPage.xaml.cs` are the same on `main`. The coordinator probes it on the VM (the lock row's rectangle against the window) and writes the cause here before anyone changes code for it; it is not part of the cloud's fix batch.

**From review** (`D:/ReadTheStupidText-worktrees/reviews/s746-b1-high.md`, `s746-b1-medium.md`): one important finding, fixed in 5ac2dab6a. Small, not fixed: in reorder the tiles start 3 to 9 dp lower than the shelf's covers, and at 225% the reorder rows are further apart than the shelf's.
