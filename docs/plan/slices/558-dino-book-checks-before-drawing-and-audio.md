### Slice 558 — Dino books: the store's checks run before drawing and before audio, not only at publish
**Product:** Dino

*Plan-cleanup check 2026-12-09: keep open. Read live: no `--stage` option in `tools/dino/DinoReader.BookBuilder` on origin/main, no `StoreValidationStageTests.cs`, no `--stage` in `.claude/` agents or skill; `StoreValidation.cs` last changed in Slice 375. All 3 items are own work, none waits on an outside event. Slice 477 is being built by another session (not touched).*

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `tools/dino/DinoReader.BookBuilder/StoreValidation.cs`, `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `tools/dino/DinoReader.BookBuilder/Program.cs`, `tests/Dino/DinoReader.Tests/StoreValidationStageTests.cs` (new), `.claude/agents/dino-story-writer.md`, `.claude/agents/dino-story-illustrator.md`, `.claude/skills/create-dino-story/SKILL.md`

**Why.** `StoreValidation` (ids, title/author/credit, age range, complete `titles.json`, `story.md`, the book builds, 8 to 18 pages, one picture per page, cast and voices, then audio alignment and the high-res gate) is called from one place, `BookCommands.cs:23`, which is `build --live`: the publish job in CI. The `check` command does not call it, and neither the writer nor the illustrator agent runs it. A book with 19 pages or a character on the default voice is found after its pictures and audio are made. Late finds so far: Slices 239, 272, 277, 375, 422.

**Work.**
- [ ] 1. `check <stem> --stage text`: the checks that need only text (id, title/author/credit, age range, `titles.json`, `story.md`, builds, 8 to 18 pages, every character in the cast, no shared or default voice), for one book, exit 1 with the same problem lines the publish job prints. Unit tests per check.
- [ ] 2. `check <stem> --stage pictures`: adds one picture per page and the high-res gate (aspect, JPEG). `--stage audio` is today's `check-audio`. `build --live` keeps running all of them; one list of checks, three entry points.
- [x] 3. The writer agent ends with `--stage text` and reports its output; the illustrator agent starts with `--stage text` (refuses to draw on a failure) and ends with `--stage pictures`; `SKILL.md` requires `--stage pictures` before any audio render and names the three stages next to the book states of `book-plan.md`.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `check <stem> --stage text` passes for every book under `content/dino/` that is live today, and fails with the page-count line for a copy of one book given a 19th page (scratchpad copy).

**Not yet verified.** The cloud session has no `dotnet`: items 1 and 2 (code and `StoreValidationStageTests.cs`) were written but never built or run, so they stay unticked. Still to run: `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `check <stem> --stage text` for every live book under `content/dino/`; the 19-page failure on a scratchpad copy.
