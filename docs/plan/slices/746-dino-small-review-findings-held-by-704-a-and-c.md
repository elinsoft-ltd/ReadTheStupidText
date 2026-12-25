### Slice 746 — Dino: small review findings held by Slice 704 parts A and C

**Product:** Dino

*Planned (2026-12-25, moved out of Slice 719 by the plan cleanup). Starts after Slice 704.*

**Starts after:** Slice 704

**Untried:** none

**Analytics:** none: comments, test flows, tests and CI checks; nothing a user sees changes.

**Touches:** `.maestro/dino/**` (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)

**Migrations:** none

**Why.** 22 small findings of Slice 719 are in files that Slice 704 parts A and C hold. Slice 719 closes without them.

**The rule for every item.** Read the named review file first; line numbers are those of the review and may have moved (several flows changed in Slice 701 part A). Each line is fixed with a check, or closed with one sentence saying why it stays.

**Work items** (full text of each line: `docs/plan/slices/719-dino-small-review-findings-since-704.md`, marked "Moved 2026-12-25"):

- [ ] `.maestro/dino/needs-file/themed-icon-s21.yaml`, 5 lines: :84 `Dino.*` matches store and dev app (498-partb-high #3); :7 restore is skipped when Maestro is killed (#4); :76 Home may be pressed too early (#5); :137 Apply tapped with nothing changed (498-partb-check-2 #2); :33 changed flags set before Apply (#3)
- [ ] `.maestro/dino/ko-language-onboarding-read.yaml:34` passes with English screens; heading hard-codes `DinoFonts.Ui` (664d-high #8)
- [ ] `.maestro/dino/subscription.yaml:3` stale header comment (686-medium #2)
- [ ] `.maestro/dino/shelf-reorder.yaml:56` checks only the 2nd title; stale comments (686-medium #3)
- [ ] `.maestro/dino/first-book-slow-link.yaml:40` second book picked by a fixed card index (686-item10 #3)
- [ ] `.maestro/dino/read-aloud-card-pause.yaml`, 2 lines: :48 misleading comment; :53 shade left down after a failure (686-item10-device #1, #3)
- [ ] `.maestro/dino/dino-landscape-settings-ar.yaml:75` and `-fa.yaml:75` assert the hidden `LockChip` (703c-check2 #1)
- [ ] `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml`, 2 lines: :22 sums every number; :12 English-only (s672-gate-ios-medium-2 #2, #3)
- [ ] `.github/workflows/dinoreader-ios-sim.yml`, 3 lines: :667 false "no slow page"; :645 passes when the container cannot be read; :80 release_spans accepted with the default flow (s672-high #3-#5)
- [ ] `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:180` "Debug only" comments (s672-high #7)
- [ ] `tests/Dino/DinoReader.Tests/StoreStoryTests.cs:271` gender facts pass with a missing character (s703b-high #1)
- [ ] `tests/Dino/DinoReader.Tests/SpeakerFirstTests.cs:379` no Farsi/Arabic punctuation test (s695-high #4)
- [ ] `tests/Dino/DinoReader.Tests/ShelfTitleChoiceTests.cs:27` duplicate test (s695-high #5)
- [ ] `tests/Dino/DinoReader.Tests/AudioPackTests.cs:155` hash suffix no longer checked (s695-tests-medium #2)
