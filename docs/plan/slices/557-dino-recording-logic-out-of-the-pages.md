### Slice 557 — Dino: the family-recording logic out of the pages, tested without a device
**Product:** Dino

split-ok: see Slice 555 (three different sets of files, each useful alone and more than half a day).

*Built 2026-12-09 (items 1-4), merged as PR #1756 (ffb4a6d57); undo, listen back and leave-and-come-back not yet checked on a device. Planned 2026-12-09 as priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordIntroPage.cs`, `src/Dino/DinoReader.Core/Record*.cs`, `tests/Dino/DinoReader.Tests/Record*Tests.cs`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (new, made by Slice 554), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt`

**Why.** `RecordPage.cs` (1441 lines) and `RecordIntroPage.cs` (1018 lines) hold the rules for takes and for what a family is asked to record, with two test files naming them; `RecordPage` has 11 discarded tasks. Slice 486 (families record the title and the ending) will add to both.

**Work.** Each item moves one cluster into a pure class in `DinoReader.Core` with unit tests (next to `RecordStepRules`, already there); the page keeps only the call. No behaviour changes.
- [x] 1. Take commit, removal and undo (`RecordPage.cs`, about lines 959-1050 and 1289): the first one end to end, with the record flow passing unchanged.
- [x] 2. Record-row state (`Shown` 614, `NextAsync` 644) and the timer start/cancel rules (771-960) against a fake recorder.
- [x] 3. `RecordIntroPage`: the book cut and its cache (170, 871), the per-language card content (469-570, returned as data, the page picks the strings) and the count label (743).
- [x] 4. The pages' discarded tasks go through `BackgroundWork.Run` (Slice 554); lower the baseline lines. If 554 is not merged yet, leave this item for whoever merges second and say so in the PR.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; the Dino record flows (record a page, undo, listen, leave and come back) on the Android emulator and the iOS simulator pass unchanged.

*Changed while building:* new Core files `RecordTakeCommit.cs`, `RecordRecorderRun.cs`, `RecordIntroRules.cs` and additions to `RecordStepRules.cs`. Item 2 deviates from the plan: the timer start/cancel rules are covered by a decision-level Core class (`RecordRecorderRun`), not the whole recorder state machine. Item 4 is done through a page-local `InBackground` helper over `BackgroundWork.Run` (Slice 554) in `RecordPage` and `RecordIntroPage`; both pages left `AsyncGuardBaseline.txt` (lowered).

*Tests:* `DinoReader.Tests` 5991 total, 5950 passed, 0 failed, 41 skipped; `Shared.Tests` 1865 passed. Device (S21 over USB, dbg build): Maestro flows `record-page-shows-words`, `record-only-the-words`, `record-per-character`, `record-per-language` pass; no exceptions in logcat.

## Review

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s557-high.md findings 5/5 "every discarded task is reported as FallbackReason.TapFailed"
- review read: D:/ReadTheStupidText-worktrees/reviews/s557-medium.md findings 5/5 "Language card computes progress for every language even when nothing is recorded"
- Nothing blocking in either pass; all ten findings are nits and none was fixed. Skips, grouped by theme:
- Skipped #1 (`reviews/s557-high.md`): "every discarded task is reported as FallbackReason.TapFailed" - nit, no behaviour change; the old code reported the same reason. Same as medium #2 (`reviews/s557-medium.md`): "many tasks are not taps".
- Skipped #2 (`reviews/s557-high.md`): "evaluated before the recorded==0 short-circuit" - nit, only a little extra work on the intro card. Same as medium #1 (`reviews/s557-medium.md`): "computes progress for every language even when nothing is recorded".
- Skipped #3 (`reviews/s557-high.md`): "never exercises it" - test gap on the failure branch of the take commit, nit; not fixed in this slice. Same theme as medium #5 (`reviews/s557-medium.md`): "text search of RecordPage.cs".
- Skipped #4 (`reviews/s557-high.md`): "copy-pasted into both pages" - nit, two one-line helpers kept page-local.
- Skipped #5 (`reviews/s557-high.md`): "pass-through to stop().WaitAsync(timeout)" - nit, thin wrapper kept as the seam the fake recorder tests use. Same as medium #4 (`reviews/s557-medium.md`): "little real logic moved".
- Skipped #3 (`reviews/s557-medium.md`): "failures become quiet fallbacks" - nit, a failure is reported once through `BackgroundWork.Run`, as Slice 554 intends.
- The reasons above were written when the docs were made, from the brief ("5 nits, none fixed"), not from a fixer report: reconstructed.

#### For CLAUDE.md

None; no new rule beyond Slice 554's `BackgroundWork.Run`.

#### Not yet verified

- [phone] Undo of a take, listen back, and leaving the record page and coming back on the S21 (no Maestro flow covers them).
- [phone] Android and iOS head builds of the changed pages (not run); iOS simulator record flows (not run).
