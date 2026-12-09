### Slice 553 — Dino: one written contract for the store listing, checked by the builder, the Worker and the app
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `tests/contracts/store/**` (new), `worker/stories-contract.test.mjs` (new), `tests/Dino/DinoReader.Tests/StoreContractTests.cs` (new), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `worker/CLAUDE.md`

**Why.** The store listing passes through three hand-written copies of the same shape and nothing compares them: `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` (lines 102-145) writes `meta.json`, `worker/stories.ts` reads it (`parseMeta`, 385-416) and serves the listing (`ListItem`, 441-478; `listResponse`, 810), and `src/Dino/DinoReader.Core/StoreCatalog.cs` (`Parse` 77-93, `ItemDto` 229) reads the listing. There is no fixture file on any side; every test builds its JSON inline. Already drifted, read 2026-12-09: the Worker and the app read `access` and `productId` from `meta.json`, but `StoreBuilder` and `publish-store-books.mjs` were not found writing them; `contentHash` is written and read by neither; the app does not read `added`, `printProductId`, `listenUrl` or `listenSeconds`. A renamed field fails only on a device.

**Work.**
- [ ] 1. Two fixture files, a full `meta.json` and the `/api/stories` listing the Worker must serve from it (one free book, one paid book with audio in two languages, quick and high-res sizes), and a Worker test: `listResponse` of the fixture meta equals the fixture listing.
- [ ] 2. A C# test: `StoreCatalog.Parse` of the fixture listing gives every field its fixture value; a field in the fixture that `ItemDto` does not read must be on a short "not read on purpose" list in the test, so a new Worker field is a decision, not a surprise.
- [ ] 3. A C# test on the builder: the `meta.json` that `StoreBuilder` writes for a sample book has exactly the fixture's keys. First find where `access` and `productId` enter `meta.json` today (the publish script, R2 by hand, or nowhere) and write the answer here; if nothing writes them, that is a bug for its own slice, named in *Outstanding work*.
- [ ] 4. `worker/CLAUDE.md`: one line, a change to the listing shape changes the fixtures first.

**Verification.** `node --test worker/*.test.mjs`; `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; renaming one field in `worker/stories.ts` makes the Worker test fail, and renaming it in the fixture makes the C# test fail (tried once each, then undone).
