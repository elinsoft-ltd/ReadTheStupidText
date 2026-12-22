# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

The lines open on 2026-12-21 are planned in Slice 704 (`docs/plan/slices/704-dino-small-review-findings.md`).

### Slice 504: Dino for ages 1 to 9, Apple Kids category and the iOS resubmission
- .github/scripts/ios-sim-boot.sh:93 a fall back to an older iOS runtime raises no `::warning::` (reviews/s504d-medium.md #1)
- .github/scripts/ios-sim-boot.sh:8 the header does not mention the runtime fallback (reviews/s504d-medium.md #2)
- .github/scripts/ios-sim-boot.test.mjs:25 plain `bash` fails from PowerShell on this PC (reviews/s504d-medium.md #3)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.FullShelf.cs:47 the `ok already` path does not redraw a shelf on screen (reviews/s504d-medium.md #4)
- docs/store-listings/screenshots/dino/phone/frame-info.json:2 both `frame-info.json` files changed in key order only (reviews/s504d-medium.md #5)

### Slice 498: Dino: the new app icon everywhere
- .maestro/dino/needs-file/themed-icon-s21.yaml:84 `Dino.*` matches the store app and the dev app alike, so the screenshot may show either (reviews/498-partb-high.md #3)
- .maestro/dino/needs-file/themed-icon-s21.yaml:7 the only restore is `onFlowComplete`, which does not run when the phone runner kills Maestro at its time budget (reviews/498-partb-high.md #4)
- .maestro/dino/needs-file/themed-icon-s21.yaml:76 unconfirmed: Home may be pressed before the palette change is applied (reviews/498-partb-high.md #5)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.DinoWait.cs:33 Cancel on the hook-shown overlay only greys itself out; nothing hides the overlay (reviews/498-partb-high.md #6)
- tools/desktop-vm/checks/dino-icon-capture.ps1:103 unconfirmed: early Start search keys could be lost and the check would still pass (reviews/498-partb-check.md #1)
- .maestro/dino/needs-file/themed-icon-s21.yaml:137 step 5 taps Apply even when neither switch was changed (reviews/498-partb-check-2.md #2)
- .maestro/dino/needs-file/themed-icon-s21.yaml:33 the changed flags are set at the switch tap, before Apply, so the restore assumes the change was saved (reviews/498-partb-check-2.md #3)

### Slice 699: The tests to run are chosen from one list of folders and files
- `.claude/test-map.json:61` a mixed diff runs the same tests twice (whole project plus its area groups), and an unknown file picks every area group on top of the full suites (reviews/699e-high.md #6).
- `.github/scripts/test-map-areas.mjs:26` a type used in an interpolation hole after a nested string literal is still dropped (reviews/699e-medium.md #2).
- `.claude/test-map.json:185` a change to only the list does not run `test-map-selftests.test.mjs` (reviews/699e-check.md #1).
- `.claude/test-map.json:21` `tools-selftests-phone-pwsh` took 555 s of the 600 s group cap (reviews/699e-check.md #2).
- `tools/test-targets.ps1:15` the help text still names the removed group `tools-selftests`, and `.github/CLAUDE.md` still describes the single self-test run (reviews/699e-check.md #3).
- `.github/scripts/ship-targets.mjs:337` a broken group command merges green and fails a later, unrelated PR (reviews/699f-high.md #2).
- `.github/scripts/ship-targets.mjs:570` a PR touching many areas can run longer than the whole project did (reviews/699f-high.md #3).
- `.github/scripts/ship-targets.test.mjs:214` no test holds that a failed group command fails the step (reviews/699f-high.md #4).
- `.github/CLAUDE.md:140` the new rule is written as slice history inside one very long paragraph (reviews/699f-high.md #5).
- `.github/scripts/ship-targets.mjs:304` a later `shared-windows-*` area group would go to the Ubuntu `shared` job, not `shared-windows` (reviews/699f-check.md #1).

### Slice 697: Dino: a content-only pull request runs the clip checks
- .github/workflows/tests.yml:128 scratch-PR check of the `dino-content` stub-clip assumption not run (reviews/697-medium.md #3)
- .github/scripts/ship-targets.mjs:335 `const appTagPattern =(prefix)` lost its space (reviews/697-medium.md #4)
- .claude/skills/farsi-review-book/SKILL.md:59 incident paragraph spliced into step 6 (reviews/697-medium.md #6)
- .github/scripts/ship-targets.test.mjs:10 `contentChecks` out of order in the import list (reviews/697-medium.md #7)

### Slice 700: Night 2026-12-20-1341 follow-ups
- docs/plan/slices/704-dino-small-review-findings.md:140 D2 plans a gap that is already closed (reviews/700-medium.md #1)
- docs/plan/slices/704-dino-small-review-findings.md:8 A5 and E4 need string files that no Touches line holds (reviews/700-medium.md #2)
- docs/plan/slices/704-dino-small-review-findings.md:47 A4 says `RecordPieces.cs:132` blocks the main thread, but the wait is on the worker (reviews/700-medium.md #3)
- docs/plan/slices/704-dino-small-review-findings.md:127 part D cannot make one of its D1 fixes within its Touches (reviews/700-medium.md #4)
- docs/plan/slices/704-dino-small-review-findings.md:67 part B's Touches have no test folder for its C# fixes (reviews/700-medium.md #5)
- docs/plan/slices/704-dino-small-review-findings.md:130 D1 lost the folder of its review files (reviews/700-medium.md #6)
- docs/plan/slices/704-dino-small-review-findings.md:4 the source files still show the moved lines as open (reviews/700-medium.md #7)
- docs/plan/slices/704-dino-small-review-findings.md:155 E3 names no defect and no wanted result (reviews/700-medium.md #8)
