# Slice 626 — Dino: put the landed-quick check back and test the quick-package wiring
**Product:** Dino

*Planned 2026-12-12 by the plan-cleanup index pass, from the Quick packages follow-up of Slice 532 / Slice 463 item 2 that no open slice owned. Built 2026-12-12, merged as PR #1939 (e590e7dad, 2026-12-12T10:34Z; [skip ci] batch merge, not yet in a released build).*

**Touches:** `.maestro/dino/first-book-slow-link.yaml`, `tests/Dino/DinoReader.Tests` (new StoreClient quick-switch wiring test), `src/Shared` (`StoreClient.cs`, read only unless the test finds a bug)

**Why.** Slice 532 / Slice 463 item 2 removed `# expect-log: [FirstBooks] landed-quick` from the slow-link flow because the live store listed no quick package. Live `curl https://dinoreader.sirous.uk/api/stories` on 2026-12-12 lists 4 books with `quickDownloadUrl`, so the put-back is due.

**Work.**
- [x] 1. Put `# expect-log: [FirstBooks] landed-quick` back in `.maestro/dino/first-book-slow-link.yaml` and fix the line 4 comment.
- [x] 2. Add a test of the `StoreClient` HasQuick + SlowLinkWatch wiring (around `StoreClient.cs:579`); today only HasQuick property tests exist (`FirstBookSwitchTests.cs`, `StoreContractTests.cs`). Built as `StoreClientQuickSwitchWiringTests.cs`: `StoreClient` is in the MAUI app project and not reachable from `DinoReader.Tests`, so the method's decisions (gate, watch size, watch token, catch filter) moved into `DinoReader.Core/FirstBookQuickRun.cs`, which `StoreClient` and the test both call.
- [x] 3. Rerun the flow on the tablet emulator with a first book that has a quick package. Passed 2026-12-12 on the tablet emulator (`emulator-5558`): `run-flows.ps1 -App dino -Instance tablet -Flow first-book-slow-link`, exit 0, both `[FirstBooks] landed` and `[FirstBooks] landed-quick` seen. The build compiled `StoreClient.cs` and the new `DinoReader.Core/FirstBookQuickRun.cs` with 0 errors. Condition (review #3): the flow cannot pick a book by id (it taps `FirstBookCard-1`, and card ids are list indexes), so `landed-quick` relies on the first-picked book having a `quickDownloadUrl` in the live list at that time (`GET https://dinoreader.sirous.uk/api/stories`, `FirstBooks.Order` order); on this run it did. A `landed-quick` failure with a non-quick card 1 is the flow's assumption, not an app fault.

*Changed while building:* the `StoreClient` quick-switch decision (gate, watch size, watch token, catch filter) moved out of `StoreClient.FetchBookPackageWithSwitchAsync` into the pure `FirstBookQuickRun` in `src/Dino/DinoReader.Core/FirstBookQuickRun.cs`, behaviour unchanged, because `StoreClient` lives in the MAUI app project and `DinoReader.Tests` cannot reach it. New `tests/Dino/DinoReader.Tests/StoreClientQuickSwitchWiringTests.cs` calls it. The `FirstBooksPage.cs` comment that said the flow does not expect `landed-quick` was corrected. Tests: Dino 6522 passed, 0 failed, 44 skipped; Shared 1887 passed.

## Review

Findings files: `reviews/626-high.md` (pass 1) and `reviews/626-medium.md` (pass 2).

#### From review

- review read: `reviews/626-high.md` findings 6/6 "The test never calls StoreClient."
- review read: `reviews/626-medium.md` findings 3/3 "Public Core API has a `checkAfter` parameter used only by tests."
- Pass 1 (high): the 3 important findings and findings 5 and 6 were fixed; finding 3 by commenting the condition in the yaml and recording the rerun check in item 3. Finding 4 is the one left open, below.
- Pass 2 (medium): no blocking findings; the 3 small findings are left open, below.

- Skipped #4 (`reviews/626-high.md`): "The mirror stops at "a switch was judged"." - the follow-on quick fetch (FetchQuickInsteadAsync, 404 fallback, High-size Restart) stays in StoreClient because it needs the HTTP/file/progress parts of the app project; the test covers the gate, watch size, token and catch filter only.
- Skipped #1 (`reviews/626-medium.md`): "Tests call FirstBookQuickRun, not the StoreClient glue" - the two StoreClient glue lines (the `MayGoQuick` call and the `(watch, token)` lambda) are plain forwarding; the device rerun of item 3 exercised them end to end (`landed-quick` seen), so a source-text guard was not added.
- Skipped #2 (`reviews/626-medium.md`): "has a `checkAfter` parameter used only by tests" - kept as an optional parameter that defaults to the tuned check time; no production caller sets it.
- Skipped #3 (`reviews/626-medium.md`): "uses real timers (40 ms check), verdict depends on wall-clock" - injecting a clock into `SlowLinkWatch` is wider than this slice; the margins were set by the pass-1 fix and the tests passed (Dino 6522 passed).
