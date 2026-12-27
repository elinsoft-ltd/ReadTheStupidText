### Slice 746 — Dino: small review findings held by Slice 704 parts A and C

**Product:** Dino

*Cleanup check 2026-12-27 (origin/main c7438ef5a): keep open, not started. 9 of the 26 lines stay closed, 17 are left (13 original, a to d). The file and code claims of the 13 were read again and hold; a to d were not rerun, their screenshots are still there, the named code is unchanged since part A and `reorder-drag.ps1` still swipes 30% of the view. The comment of the `LayoutPassTrace.cs:180` line now sits near line 238. No `Starts after`; the picker holds 746 only behind Slice 698c in the order.*

*Cleanup check 2026-12-26 (origin/main 307dd3b17): keep open, not started. 9 of the 22 lines are closed (ticked below), 13 are left and still true in the code. Part C of Slice 704 is merged (#2616), so the flow and workflow lines are free; part A, which then held `LayoutPassTrace.cs` and `tests/Dino/DinoReader.Tests/**`, merged on 2026-12-27 (#2658), so nothing holds this slice.*

*Planned (2026-12-25, moved out of Slice 719 by the plan cleanup). Four lines added 2026-12-27 from the checks of Slice 704 part A (lines a to d below).*

**Untried:** none

**Analytics:** none: comments, test flows, tests, CI checks and layout fixes; no new screen, button or choice.

**Touches:** `.maestro/dino/**` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines, only if the heading font of the Korean line is fixed), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 40 lines), `src/Dino/DinoReader.App/ShelfReorderTiles.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryLanguagesPage.cs` (under 20 lines), `tools/phone/checks/reorder-drag.ps1` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)

**Migrations:** none

**Why.** 22 small findings of Slice 719 are in files that Slice 704 parts A and C hold. Slice 719 closes without them.

**The rule for every item.** Read the named review file first; line numbers are those of the review and may have moved (several flows changed in Slice 701 part A). Each line is fixed with a check, or closed with one sentence saying why it stays.

**Work items** (full text of each line: `docs/plan/slices/719-dino-small-review-findings-since-704.md`, marked "Moved 2026-12-25"):

- [x] `.maestro/dino/needs-file/themed-icon-s21.yaml`, 5 lines: :84 `Dino.*` matches store and dev app (498-partb-high #3); :7 restore is skipped when Maestro is killed (#4); :76 Home may be pressed too early (#5); :137 Apply tapped with nothing changed (498-partb-check-2 #2); :33 changed flags set before Apply (#3). Closed: the flow was deleted on 2026-12-26 (6dcb356bc) and replaced by `tools/phone/checks/themed-icon.ps1`, which restores in a `finally` and waits for Apply.
- [ ] `.maestro/dino/ko-language-onboarding-read.yaml:34` passes with English screens; heading hard-codes `DinoFonts.Ui` (664d-high #8)
- [ ] `.maestro/dino/subscription.yaml:3` stale header comment (686-medium #2)
- [ ] `.maestro/dino/shelf-reorder.yaml:56` checks only the 2nd title; stale comments (686-medium #3). Checked 2026-12-26: the two quoted comments ("Before: ...", "tortoise") are gone; after Done only the 2nd title is still checked.
- [x] `.maestro/dino/first-book-slow-link.yaml:40` second book picked by a fixed card index (686-item10 #3). Closed: the flow was deleted with the first-book picker (0da5b65e2, Slice 701 part A).
- [x] `.maestro/dino/read-aloud-card-pause.yaml`, 2 lines: :48 misleading comment; :53 shade left down after a failure (686-item10-device #1, #3). Closed: the comment was rewritten (no 1% start claim), and `onFlowComplete` now presses Home after a pass or a failure.
- [ ] `.maestro/dino/dino-landscape-settings-ar.yaml:75` and `-fa.yaml:75` assert the hidden `LockChip` (703c-check2 #1)
- [ ] `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml`, 2 lines: :22 sums every number; :12 English-only (s672-gate-ios-medium-2 #2, #3)
- [ ] `.github/workflows/dinoreader-ios-sim.yml`, 3 lines: :667 false "no slow page"; :645 passes when the container cannot be read; :80 release_spans accepted with the default flow (s672-high #3-#5)
- [ ] `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:180` "Debug only" comments (s672-high #7)
- [ ] `tests/Dino/DinoReader.Tests/StoreStoryTests.cs:271` gender facts pass with a missing character (s703b-high #1)
- [ ] `tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs:379` no Farsi/Arabic punctuation test (s695-high #4). Checked 2026-12-26: one case ends the tag with «،» (the colon theory); no test uses «؟».
- [x] `tests/Dino/DinoReader.Tests/ShelfTitleChoiceTests.cs:27` duplicate test (s695-high #5). Closed, it stays: it passes a shipped title, so it is the only test that fails if the code table wins over the book's own; the test above it passes none.
- [ ] `tests/Dino/DinoReader.Tests/AudioPackTests.cs:155` hash suffix no longer checked (s695-tests-medium #2)

Added 2026-12-27, found during the checks of Slice 704 part A and not caused by it (it changes no layout); full text in `docs/plan/slices/704-dino-small-review-findings.md`, *Found during the checks (part A)*:

- [ ] a) Windows at 225% text: two-line titles under the covers in reorder overlap, their tops hidden under covers (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-hint-en.png`, `run1/s704a-hint-fa.png`, `run3/ja/s704a-hint-ja.png`).
- [ ] b) Windows at 100% text: a cover lifted by keyboard is clipped at the top of the grid and its title is hidden (`D:/ReadTheStupidText-worktrees/reviews/s704a-vm/run1/s704a-space-held-lifted.png`).
- [ ] c) Windows at 225% text: the story languages page's two explanation lines overlap and the first is clipped; likely the `LineHeight` at `StoryLanguagesPage.cs:253` (not proven).
- [ ] d) `tools/phone/checks/reorder-drag.ps1` fails its vertical quick swipe on the emulator: the shelf moved 487 px, the check wants one tile (547 px) from a 566 px swipe; likely the script's limit, not the app's.
