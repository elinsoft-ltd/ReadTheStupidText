### Slice 557 — Dino: the family-recording logic out of the pages, tested without a device
**Product:** Dino

split-ok: see Slice 555 (three different sets of files, each useful alone and more than half a day).

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordIntroPage.cs`, `src/Dino/DinoReader.Core/Record*.cs`, `tests/Dino/DinoReader.Tests/Record*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `RecordPage.cs` (1441 lines) and `RecordIntroPage.cs` (1018 lines) hold the rules for takes and for what a family is asked to record, with two test files naming them; `RecordPage` has 11 discarded tasks. Slice 486 (families record the title and the ending) will add to both.

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` with unit tests (next to `RecordStepRules`, already there); the page keeps only the call. No behaviour changes.
- [ ] 1. Take commit, removal and undo (`RecordPage.cs`, about lines 959-1050 and 1289): the first one end to end, with the record flow passing unchanged.
- [ ] 2. Record-row state (`Shown` 614, `NextAsync` 644) and the timer start/cancel rules (771-960) against a fake recorder.
- [ ] 3. `RecordIntroPage`: the book cut and its cache (170, 871), the per-language card content (469-570, returned as data, the page picks the strings) and the count label (743).
- [ ] 4. The pages' discarded tasks go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino record flows (record a page, undo, listen, leave and come back) on the Android emulator and the iOS simulator pass unchanged.
