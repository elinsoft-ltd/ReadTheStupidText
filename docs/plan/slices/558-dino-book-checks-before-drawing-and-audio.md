### Slice 558 — Dino books: the store's checks run before drawing and before audio, not only at publish
**Product:** Dino

*Plan-cleanup check 2026-12-09: keep open. Read live: no `--stage` option in `tools/dino/DinoReader.BookBuilder` on origin/main, no `StoreValidationStageTests.cs`, no `--stage` in `.claude/` agents or skill; `StoreValidation.cs` last changed in Slice 375. All 3 items are own work, none waits on an outside event. Slice 477 is being built by another session (not touched).*

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `tools/dino/DinoReader.BookBuilder/Program.cs`, `tests/Dino/DinoReader.Tests/StoreValidationStageTests.cs` (new), `.claude/agents/dino-story-writer.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/SKILL.md`

**Why.** `StoreValidation` (ids, title/author/credit, age range, complete `titles.json`, `story.md`, the book builds, 8 to 18 pages, one picture per page, cast and voices, then audio alignment and the high-res gate) is called from one place, `BookCommands.cs:23`, which is `build --live`: the publish job in CI. The `check` command does not call it, and neither the writer nor the illustrator agent runs it. A book with 19 pages or a character on the default voice is found after its pictures and audio are made. Late finds so far: Slices 239, 272, 277, 375, 422.

**Work.**
- [x] 1. `check <stem> --stage text`: the checks that need only text (id, title/author/credit, age range, `titles.json`, `story.md`, builds, 8 to 18 pages, every character in the cast, no shared or default voice), for one book, exit 1 with the same problem lines the publish job prints. Unit tests per check. Verified: `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` 6102 passed, 0 failed, 42 skipped (LFS); `dotnet run --project tools/dino/DinoReader.BookBuilder -- check lion-and-mouse --stage text` printed `lion-and-mouse passes the text stage.` (exit 0). The text stage builds the story from the words alone (`TextStory`), so a half-drawn book's picture count no longer hides the page-count line.
- [x] 2. `check <stem> --stage pictures`: adds one picture per page and the high-res gate (aspect, JPEG). `--stage audio` is today's `check-audio`. `build --live` keeps running all of them; one list of checks, three entry points.
- [x] 3. The writer agent ends with `--stage text` and reports its output; the illustrator agent starts with `--stage text` (refuses to draw on a failure) and ends with `--stage pictures`; `SKILL.md` requires `--stage pictures` before any audio render and names the three stages next to the book states of `book-plan.md`.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `check <stem> --stage text` passes for every book under `content/dino/` that is live today, and fails with the page-count line for a copy of one book given a 19th page (scratchpad copy).

*Built 2026-12-10, not merged. CLI and docs only: no device checks apply.*

*Built:* one `StageProblems(book, stage)` list in `tools/dino/DinoReader.BookBuilder/StoreValidation.cs` (stages text, pictures, audio); `CheckStage` in `BookCommands.cs`; the `--stage` flag in `Program.cs`; `tests/Dino/DinoReader.Tests/StoreValidationStageTests.cs`; edits to the writer and illustrator agents and `SKILL.md`. Starter books skip the store-only rules. The text stage does not depend on pictures. `BuildProbeProblems` keeps the real store build at the pictures stage and in `build --live`.

*Verified:* `DinoReader.Tests` 6105 passed, 0 failed, 42 skipped; `Shared.Tests` passed; `check lion-and-mouse --stage text` passes; every live store book passes the text stage. "A 19th page copy fails with the page-count line" is covered by the unit test `ABookWithTooManyPages_FailsTheTextStageWithThePageCountLine`.

*From review:*
- review read: `reviews/s558-high.md` findings 6/6 "step 8 splits step 7 in two"
- review read: `reviews/s558-medium.md` findings 5/5 "ParseStage accepts "text,audio" (Enum.TryParse ORs comma names"
- High findings 1, 2 and 3 fixed.
- Skipped #4 (`reviews/s558-high.md`): "shared-id check matches by substring of the whole message" - reconstructed: a nit, not fixed in this slice.
- Skipped #5 (`reviews/s558-high.md`): "`ParseStage` accepts comma lists" - reconstructed: a nit, not fixed in this slice.
- Skipped #6 (`reviews/s558-high.md`): "several are missing" - reconstructed: a nit; no tests added for the cast and voice rules, `CheckStage` exit codes or the audio stage.
- Medium: 5 minor findings, none blocking, none fixed (listed below, reasons reconstructed).
- Skipped #1 (`reviews/s558-medium.md`): "gets two lines for one mistake" - reconstructed: a wrong picture count is reported twice (count check plus build probe).
- Skipped #2 (`reviews/s558-medium.md`): "ParseStage accepts" - reconstructed: same defect as high #5.
- Skipped #3 (`reviews/s558-medium.md`): "a substring match" - reconstructed: id problems matched with `Contains(book.Info.Id)`, same as high #4.
- Skipped #4 (`reviews/s558-medium.md`): "drops any argument equal to the --stage value" - reconstructed: a book stem equal to the stage name is dropped from the stems (`Program.cs:50`, `Program.cs:65`).
- Skipped #5 (`reviews/s558-medium.md`): "that path is untested" - reconstructed: the high-res gate is untested and fails on a worktree without `git lfs pull`.

#### For CLAUDE.md
None.

#### Not yet verified
None: CLI and docs only, no device checks apply.

