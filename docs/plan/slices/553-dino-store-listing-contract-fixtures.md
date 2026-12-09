### Slice 553 — Dino: one written contract for the store listing, checked by the builder, the Worker and the app
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Built 2026-12-09, merged as PR #1747 (acce9fbe3). Planned 2026-12-09, priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `tests/contracts/store/**` (new), `worker/stories-contract.test.mjs` (new), `tests/Dino/DinoReader.Tests/StoreContractTests.cs` (new), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `worker/CLAUDE.md`

**Why.** The store listing passes through three hand-written copies of the same shape and nothing compares them: `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs` (lines 102-145) writes `meta.json`, `worker/stories.ts` reads it (`parseMeta`, 385-416) and serves the listing (`ListItem`, 441-478; `listResponse`, 810), and `src/Dino/DinoReader.Core/StoreCatalog.cs` (`Parse` 77-93, `ItemDto` 229) reads the listing. There is no fixture file on any side; every test builds its JSON inline. Already drifted, read 2026-12-09: the Worker and the app read `access` and `productId` from `meta.json`, but `StoreBuilder` and `publish-store-books.mjs` were not found writing them; `contentHash` is written and read by neither; the app does not read `added`, `printProductId`, `listenUrl` or `listenSeconds`. A renamed field fails only on a device.

**Work.**
- [x] 1. Two fixture files, a full `meta.json` and the `/api/stories` listing the Worker must serve from it (one free book, one paid book with audio in two languages, quick and high-res sizes), and a Worker test: `listResponse` of the fixture meta equals the fixture listing.
- [x] 2. A C# test: `StoreCatalog.Parse` of the fixture listing gives every field its fixture value; a field in the fixture that `ItemDto` does not read must be on a short "not read on purpose" list in the test, so a new Worker field is a decision, not a surprise.
- [x] 3. A C# test on the builder: the `meta.json` that `StoreBuilder` writes for a sample book has exactly the fixture's keys. First find where `access` and `productId` enter `meta.json` today (the publish script, R2 by hand, or nowhere) and write the answer here; if nothing writes them, that is a bug for its own slice, named in *Outstanding work*.
- [x] 4. `worker/CLAUDE.md`: one line, a change to the listing shape changes the fixtures first.

**Verification.** `node --test worker/*.test.mjs`; `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; renaming one field in `worker/stories.ts` makes the Worker test fail, and renaming it in the fixture makes the C# test fail (tried once each, then undone).

**Where `access` and `productId` enter `meta.json` (read 2026-12-09):** `StoreBuilder.MetaOf` writes neither; `.github/scripts/publish-store-books.mjs` does, after the build: `accessOf` (from `book.json`, default paid, product id `uk.sirous.dinoreader.book.<stem>`), `withAccess` and `applyAccessToBuiltMetas` rewrite the built `meta.json` (line numbers about 405-450). So the builder's own output lacks them by design and the C# builder test lists `access` and `productId` as "added by the publish script". Not a bug. Still open (no owner): `contentHash` is written by the builder and read by neither the Worker nor the app (publish-store compares it with the live store's, Slice 239), so it sits in the fixture meta only; `printProductId`, `added`, audio `listenUrl`/`listenSeconds` are on the app's "not read on purpose" list.

**Built 2026-12-09.** Items 1, 2 and 4 built as `tests/contracts/store/meta.json` + `listing.json`, `worker/stories-contract.test.mjs`, `StoreContractTests.cs` and the `worker/CLAUDE.md` line. Fixture `meta.json` is a map story id to meta (free book, paid book); the Worker test derives the held files (cover, packages, audio zips) from each meta. Worker 830 tests pass; DinoReader.Tests 5856 passed, 41 skipped (the 5 new tests included). Verification renames tried once each: `added` to `addedOn` in `toListItem` failed `stories-contract.test.mjs`; `hdBytes` to `hdSize` in `listing.json` failed two `StoreContractTests`; both undone.

**Path filters (review fix, 2026-12-09).** `tests/contracts/**` is now in the `pull_request.paths` of `dinoreader.yml` and `release-dino.yml` and in the `dinoreader` include list of `ship-targets.mjs`, so a fixture-only PR runs `StoreContractTests`. The builder test now builds a made-up book (and a made-up `audio-cast.json` in a temp folder), so it no longer depends on which real store books have audio.

#### From review
- Skipped #3 (`reviews/s553-high.md`): "The builder test compares only the top-level key names of `meta.json`." - nit, left as is by the caller's triage; the made-up-book rewrite of #2 does also compare each audio language's pack key set with the fixture's.
- Skipped #4 (`reviews/s553-high.md`): "`PackKeysRead` is a hard-coded list not tied to `StoreCatalog.PackOf`." - nit; the value assertions of `ThePaidBook_...` already cover what the app reads.
- Skipped #5 (`reviews/s553-high.md`): "This feature branch edits `worker/CLAUDE.md`." - the slice's own item 4 asks for exactly that line, so the exception is recorded here; no move to the index pass.
- Applied #1 (`reviews/s553-high.md`, important): `tests/contracts/**` added to the path filters (see *Path filters* above). Applied #2: the builder test builds a made-up book. Applied #6: items 1, 2 and 4 ticked in place and the combined line removed (this docs pass).
- review read: reviews/s553-high.md findings 6/6 "The C# half of the contract does not run when only the fixtures change."
- review read: reviews/s553-medium.md findings 5/5 "Builder keys compared only with the paid fixture meta; free book's key set is never compared."
- Medium #5 (checkboxes) applied with high #6. Skipped #1 (`reviews/s553-medium.md`): "free book's key set is never compared" - nit, none needing a fix by the caller's triage; the paid book's key set is compared and the free book's values are asserted by the app test.
- Skipped #2 (`reviews/s553-medium.md`): "PackKeysRead is hard-coded, not tied to what StoreCatalog.PackOf reads." - nit, same as high #4: the paid-book value assertions cover it.
- Skipped #3 (`reviews/s553-medium.md`): "Private nested type found by name with a null-forgiving" - nit, none needing a fix by the caller's triage.
- Skipped #4 (`reviews/s553-medium.md`): "heldKeys copies the Worker's file-name patterns" - nit, none needing a fix by the caller's triage.

## Review
Findings files: `D:\ReadTheStupidText-worktrees\reviews\s553-high.md` (1 important fixed: CI path filters; 1 nit fixed; 4 nits skipped), `D:\ReadTheStupidText-worktrees\reviews\s553-medium.md` (5 nits, none needing a fix; skipped as recorded above), `D:\ReadTheStupidText-worktrees\reviews\s553-suite.md` (suite: run-suite.mjs is absent in this repo, repo commands used; worker 830 pass, ship-targets 186 pass, DinoReader.Tests 5856 passed, 0 failed, 41 skipped for LFS).

#### Not yet verified
- None: no runtime change; tests and CI path filters only.
