# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

The lines open on 2026-12-21 are planned in Slice 704 (`docs/plan/slices/704-dino-small-review-findings.md`).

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
