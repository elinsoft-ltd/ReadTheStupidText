# Slice 626 — Dino: put the landed-quick check back and test the quick-package wiring
**Product:** Dino

*Planned 2026-12-12 by the plan-cleanup index pass, from the Quick packages follow-up of Slice 532 / Slice 463 item 2 that no open slice owned.*

**Touches:** `.maestro/dino/first-book-slow-link.yaml`, `tests/Dino/DinoReader.Tests` (new StoreClient quick-switch wiring test), `src/Shared` (`StoreClient.cs`, read only unless the test finds a bug)

**Why.** Slice 532 / Slice 463 item 2 removed `# expect-log: [FirstBooks] landed-quick` from the slow-link flow because the live store listed no quick package. Live `curl https://dinoreader.sirous.uk/api/stories` on 2026-12-12 lists 4 books with `quickDownloadUrl`, so the put-back is due.

**Work.**
- [ ] 1. Put `# expect-log: [FirstBooks] landed-quick` back in `.maestro/dino/first-book-slow-link.yaml` and fix the line 4 comment.
- [ ] 2. Add a test of the `StoreClient` HasQuick + SlowLinkWatch wiring (around `StoreClient.cs:579`); today only HasQuick property tests exist (`FirstBookSwitchTests.cs`, `StoreContractTests.cs`).
- [ ] 3. Rerun the flow on the tablet emulator with a first book that has a quick package.
