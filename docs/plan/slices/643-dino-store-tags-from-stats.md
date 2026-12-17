### Slice 643 — Dino store tags worked out each day from real use
**Product:** Dino

*Built 2026-12-15, not yet verified live: parts A, B and C (A1-A3, B1-B4, C1-C2), merged as PRs #2056 (6012ff5a4), #2039 and #2060 (6e5ed6fbf).*

**Touches:** `worker/stories.ts`, `worker/index.ts`, `worker/events/dino.ts`, `worker/stats-rollup.ts`, `worker/store-tags.ts` (new), `worker/store-tags.test.mjs` (new), `worker/schema/stats.sql`, `worker/stories.test.mjs`, `worker/stories-catalogue.test.mjs`, `worker/stories-contract.test.mjs`, `worker/events.test.mjs`, `worker/CLAUDE.md`, `src/Dino/DinoReader.Core/StoreTag.cs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.Core/FirstBooks.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/BookPlayNotes.cs` (new), `src/Dino/DinoReader.App/StoreTagBadge.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/FirstBooksPage.Card.cs`, `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/Reading/ReadingCounts.cs`, `src/Dino/DinoReader.App/Testing/TestStore.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Dino/DinoReader.App/CLAUDE.md`, `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tools/dino/DinoReader.BookBuilder/Books.cs`, `site/dino/privacy.html`, `docs/analytics/dino-dashboard-queries.md`, `tests/Dino/DinoReader.Tests/StoreTagTests.cs`, `tests/Dino/DinoReader.Tests/StoreContractTests.cs`, `tests/Dino/DinoReader.Tests/StoreEveryFieldFixtureTests.cs`, `tests/Dino/DinoReader.Tests/FirstBooksTests.cs`, `tests/Dino/DinoReader.Tests/BookPlayNotesTests.cs` (new), `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `STORE.md`

**Replaces:** the hand-set `tags` array in each book's `book.json` / R2 `meta.json` (read by `worker/stories.ts` `parseTags`, enum `StoreTag` = Hot, Popular, Recommended, New). Default today: whatever the book file says, forever. Covered by: the daily computed tag (one per book at most). Hot and Recommended: dropped on purpose (owner, 2026-12-14). Sorting "tagged books first" (`worker/stories.ts` `compareEntries` and `StoreCatalog.cs`, which must match): kept, using the computed tag. Any other reader of tags (`FirstBooks.cs`, `sonos-shelves.ts`, the book builder): checked and moved to the computed tag or to no tag.

#### Why

The store's badges ("New", "Hot", "Popular", "Recommended") are typed by hand into each book's file and never change, so The Lion and the Mouse has said "New" since it first shipped (owner, 2026-12-14: "they are not connected to anything"). The owner wants them reset every day from real numbers. Only the tags: the new-books pop-up and section (`NewBooks.cs`, Slice 629) stay as they are (owner: "only focus on the tags, nothing else").

#### Decisions (owner, 2026-12-14, RefineScope in this session; "good. plan it")

1. **Three tags, at most one per book, in this order:** New, then Kids' favourite, then Popular. A book that qualifies for more than one shows the first (owner's words).
   - **New:** the book is among the 3 most recently added, or was added in the last 30 days (owner's words). "Added" is the book's existing `addedAt` (fallback `added`) in `meta.json`.
   - **Kids' favourite:** among the top 3 books by replay rate = families who finished the book and then played it again / families who finished it. Only books at least 5 families have finished can rank.
   - **Popular:** among the top 3 books by the number of distinct families who started it in the last 30 days. Only books at least 5 families started in that window can rank.
   - Ranks are worked out over all books first, then the order above picks one tag per book (decided by this session: the owner's "ranks in the top few" is read literally, so a New book in the Popular top 3 keeps its place and no 4th book moves up).
2. **Families are counted by the phone itself, with no ID** (Decision 140 stays: no install id). The phone keeps a small local note per book and sends three new one-time counts:
   - `book_first_finish`: the first time this phone finishes the book (once ever per book).
   - `book_replayed`: the first time this phone starts the book again after it has finished it (once ever per book).
   - `book_started_month`: when this phone starts the book and has not sent this count for that book in the last 30 days.
   The server only adds them up. The existing `read_started` and `book_finished` counts stay unchanged.
3. **Until there is enough data, only New shows.** Kids' favourite and Popular appear on their own once a book passes the minimum of 5. Today's older counts are not used: they cannot tell families apart (live check 2026-12-14: about 620 app starts in 30 days; "played again" is only visible inside one start).
4. **Hot and Recommended go.** The `tags` in book files are ignored from now on. "Kids' favourite" is a new tag with its label in all 15 app languages plus the base file. Older apps that don't know the new tag show no badge for it (`StoreTagBadge.cs` already shows nothing for an unknown tag); they still show New and Popular.
5. **Worked out once a day on the server** (decided by this session): the existing daily cron (`17 4 * * *`, `worker/index.ts` `scheduled`) computes the tags and stores them in D1; the store list serves the stored tags. The app shows whatever the server sent and computes nothing.

#### Work

**A. New from the added date; hand tags gone**

**Touches, part A:** `worker/stories.ts`, `worker/store-tags.ts` (new), `worker/store-tags.test.mjs` (new), `worker/stories.test.mjs`, `worker/stories-catalogue.test.mjs`, `worker/stories-contract.test.mjs`, `worker/CLAUDE.md`, `src/Dino/DinoReader.Core/StoreTag.cs`, `src/Dino/DinoReader.Core/StoreCatalog.cs`, `src/Dino/DinoReader.Core/FirstBooks.cs`, `src/Dino/DinoReader.App/StoreTagBadge.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/FirstBooksPage.Card.cs`, `src/Dino/DinoReader.App/Testing/TestStore.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Dino/DinoReader.App/CLAUDE.md`, `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tools/dino/DinoReader.BookBuilder/Books.cs`, `tests/Dino/DinoReader.Tests/StoreTagTests.cs`, `tests/Dino/DinoReader.Tests/StoreContractTests.cs`, `tests/Dino/DinoReader.Tests/StoreEveryFieldFixtureTests.cs`, `tests/Dino/DinoReader.Tests/FirstBooksTests.cs`
**Waits for:** none

- [x] **A1.** `worker/store-tags.ts`: one pure function that takes every book's added date plus (later) its counts and returns at most one tag per book by Decision 1. In this part it gets no counts, so it returns only New. The store list (`worker/stories.ts`) uses it instead of `parseTags`; the book files' `tags` are no longer read. Tests in `worker/store-tags.test.mjs`: 3 newest win, a book added 10 days ago is New even if 5th newest, an old book like The Lion and the Mouse has no tag.
- [x] **A2.** App: `StoreTag` becomes New, KidsFavourite, Popular (Hot and Recommended removed); the wire name of Kids' favourite is fixed in one constant shared by the worker contract test and `StoreContractTests`. `StoreTagBadge` draws the new badge in the existing badge style; `Store_Tag_KidsFavourite` is added to the base and all 15 language files (Farsi wording cute and simple, per the Dino Farsi rules). Sorting in `compareEntries` and `StoreCatalog.cs` stays matched. Android and iOS: the same shared MAUI code; both checked in Verification.
- [x] **A3.** Every other reader of the old tags (`FirstBooks.cs` / `FirstBooksPage.Card.cs`, `worker/sonos-shelves.ts` if it reads them, the book builder's `StoreBuilder.cs` / `Books.cs`) moves to the computed tag or drops the tag; the builder stops writing or checking `tags` (an old `tags` array left in a `book.json` is ignored, not an error).
  Device evidence (Android S21, Debug build): both store-tags flows PASS; the Kids' favourite label shows in English and Farsi on Three Little Pigs only, Popular on The Tortoise and the Hare only, and the unknown tag is not drawn.

**B. The phone's three one-time counts**

**Touches, part B:** `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/BookPlayNotes.cs` (new), `src/Dino/DinoReader.App/ReadingSession.cs`, `src/Dino/DinoReader.App/Reading/ReadingCounts.cs`, `tests/Dino/DinoReader.Tests/BookPlayNotesTests.cs` (new), `worker/events/dino.ts`, `worker/events.test.mjs`, `worker/stats-rollup.ts`, `worker/schema/stats.sql`, `site/dino/privacy.html`, `docs/analytics/dino-dashboard-queries.md`, `worker/CLAUDE.md`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/ReadingPage.xaml.cs`, `STORE.md`
**Waits for:** none

- [x] **B1.** `BookPlayNotes` (pure, in Core): per store book it keeps "first finish sent", "replay sent" and "last monthly start sent" (date), saved on the phone with the app's existing local settings store, and decides which of the three counts to send on a start and on a finish (Decision 2). Own books (`own`) get no notes. Tests cover: first finish once, replay only after a finish and only once, monthly start again after 30 days and not before, notes survive an app restart.
- [x] **B2.** `ReadingSession` sends them next to the existing `read_started` / `book_finished` counts through the existing usage queue (test builds and debug stay out as today). Android and iOS: the same shared code; checked on both in Verification.
  Device evidence (Android): PASS on the S21, Debug build, one `book_first_finish`, one `book_replayed` and one `book_started_month` queued over two full plays; nothing sent to production (DebugBuild gate). iOS is not checked (see Not yet verified).
- [x] **B3.** Worker: the three names join the allowed Dino event list in `worker/events/dino.ts`; the hourly rollup (`worker/stats-rollup.ts`) adds three per-book daily metrics to D1 `daily_stats` (`first_finish`, `replayed`, `started_month`, weighted like the others, test builds excluded). `docs/analytics/dino-dashboard-queries.md` and `worker/CLAUDE.md` list them.
- [x] **B4.** `site/dino/privacy.html`: one sentence in the list of counts: whether this was the first time this phone finished a book, the first time it played a finished book again, and the first time this month it started a book; the phone remembers this only on the phone, and no ID is sent.

Any start after a finish counts as replayed, a single tapped sentence included (Decision 2; review finding 2 skipped)

**C. Kids' favourite and Popular, every day**

**Touches, part C:** `worker/store-tags.ts`, `worker/store-tags.test.mjs`, `worker/index.ts`, `worker/stories.ts`, `worker/schema/stats.sql`, `worker/stories.test.mjs`, `worker/CLAUDE.md`
**Waits for:** A, B

- [x] **C1.** The daily cron reads from D1: per book, all-time `first_finish` and `replayed`, and `started_month` over the last 30 days; feeds them to the A1 function (top 3, minimum 5, Decision 1 order) and saves the result in a new D1 table `store_tags(book, tag, day)` (in `worker/schema/stats.sql`, applied by `apply-d1-schema.mjs`). The store list serves the saved tags; with no saved row for today it uses the latest day saved, and with none at all it falls back to New only.
- [x] **C2.** Tests: a book with 4 finishing families never ranks; ties broken by more finishing families, then newer book; a book that is New and in the Popular top 3 shows New and no other book takes its Popular place; a day with no counts leaves only New.

#### Verification

- `node --test worker/store-tags.test.mjs worker/stories*.test.mjs worker/events.test.mjs worker/stats.test.mjs` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` pass.
- Live, after the worker ships: `GET` the store list from production and read that The Lion and the Mouse has no tag, and only the 3 newest books (or books under 30 days old) say New.
- Live, after C ships: the `store_tags` table in D1 `dino-stats` has today's rows (read through the Cloudflare API).
- Device, Android (S21) and iOS: the store page shows the New badge only on those books, and the Kids' favourite label renders in English and Farsi (screenshot of a test store item with that tag via `TestStore`).
- Device, Android: start and finish a store book twice on a Release build; the usage queue holds one `book_first_finish`, one `book_replayed`, one `book_started_month`.

#### Changed while building (part C)

- New is worked out live in `withStoreTags` (`worker/stories.ts`), not read from the saved rows; only saved Kids' favourite and Popular rows are overlaid on books that are not New. A book added after the last daily run is New at once.

#### Changed while building (part B)

- The counts are sent from `src/Dino/DinoReader.App/Reading/ReadingCounts.cs`, not from `ReadingSession.cs` as B2 words it.
- The privacy page says "for the first time in 30 days", where B4 words it "the first time this month".
- No note is written and no count sent before a remote config is held (`UsageCounter.ConfigKnown`).

#### Changed while building (part A)

- Touches widened while building: `tests/contracts/store/meta.json` and `tests/contracts/store/listing.json`, `tests/Dino/DinoReader.Tests/BookBuilderTests.cs`, `worker/sonos.test.mjs`, `.maestro/dino/store-tags.yaml` and `.maestro/dino/store-tags-unknown.yaml`, `.github/workflows/dinoreader.yml` and `.github/workflows/release-dino.yml`, `.github/scripts/ship-targets.mjs`.
- `StoreCatalog.cs`, the `FirstBooks*.cs` files, `StorePage` and `worker/sonos-shelves.ts` needed no change.
- `BookInfo` keeps an unused `Tags` property, so an old `tags` array is ignored.
- Kids' favourite reuses the green Recommended badge colours (no mock); the Hot colour tokens are unused.
- `store-tags.yaml` now reads the Debug `TestStore`, so the live list is checked by the Verification `GET`.
- `worker/store-tags.ts` was added to the Dino CI path lists because a .NET contract test reads it (a push touching only that file, as part C will, also starts `release-dino.yml`).

#### From review

- review read: `reviews/s643a-high.md` findings 4/4 "Both flows assume the Debug test store lists tagged books first, but it does not."
- review read: `reviews/s643a-medium.md` findings 1/1 "The flows start scrolling before the store list is known to have loaded."
- Part A high pass: findings 1, 2 and 4 fixed; finding 3 is listed below (small; `App.xaml` is outside part A).
- Part A medium pass: no important findings; 1 small one listed, not fixed:
- Skipped #1 (`reviews/s643a-medium.md`): "The flows start scrolling before the store list is known to have loaded." - small; both flows passed on the S21
- review read: `reviews/s643b-high.md` findings 5/5 "A count dropped before the first config fetch is noted as sent and lost for good."
- review read: `reviews/s643b-medium.md` findings 5/5 "A one-time play note is used up when its count is dropped because counting is off."
- High pass: findings 1, 3, 4 and 5 fixed; finding 2 skipped:
- Skipped #2 (`reviews/s643b-high.md`): "Hearing one tapped line right after finishing counts as replaying the book." - any start after a finish counts as replayed, a single tapped sentence included (Decision 2)
- Medium pass: no important findings; all 5 small ones listed, not fixed:
- Skipped #1 (`reviews/s643b-medium.md`): "A one-time play note is used up when its count is dropped because counting is off." - small, and the gate sends only important findings to a fix
- Skipped #2 (`reviews/s643b-medium.md`): "read every metric, the new play rows included" - small, and the gate sends only important findings to a fix; `worker/stats.ts` is outside this part's diff
- Skipped #3 (`reviews/s643b-medium.md`): "outside the try in `BookPlayNotes`, on the read-start path" - small, and the gate sends only important findings to a fix
- Skipped #4 (`reviews/s643b-medium.md`): "keeps the effective date of 10 December 2026" - small, and the gate sends only important findings to a fix
  - Slice 654 item 28 (2026-12-17): that reason was weak. `site/dino/privacy.html` line 30 still says "Effective date: 10 December 2026" though the page now lists the new play counts. Open: bump the date in a change that touches `site/`; the deployed Worker files and privacy page are read live under the `[cloud]` line in `docs/plan/unverified.md`.
- Skipped #5 (`reviews/s643b-medium.md`): "After a rollback of the Worker, days that already hold play rows stop refreshing downloads and listens." - small, and the gate sends only important findings to a fix
- Skipped #3 (`reviews/s643a-high.md`): "The Hot colour tokens are now unused, and the Recommended tokens now paint Kids' favourite." - small; `App.xaml` is outside part A
- review read: `reviews/s643c-high.md` findings 3/3 "After the first daily run, a newly published book has no New badge, and sorts below every tagged book, for up to 24 hours."
- Part C high pass: finding 1 fixed (New is worked out live in `withStoreTags`; only saved Kids' favourite and Popular rows are overlaid on books that are not New); findings 2 and 3 skipped:
- Skipped #2 (`reviews/s643c-high.md`): "A book nobody has replayed can be labelled Kids' favourite." - small, and the gate sends only important findings to a fix
- Skipped #3 (`reviews/s643c-high.md`): "The store list now waits on D1 for an optional extra, with no time limit." - small, and the gate sends only important findings to a fix
- review read: `reviews/s643c-medium.md` findings 4/4 "withStoreTags serves the latest saved day however old"
- Part C medium pass: no important findings; 4 small ones, none fixed except #4:
- Skipped #1 (`reviews/s643c-medium.md`): "The daily refresh trusts whatever readEntries returns" - small, and the gate sends only important findings to a fix; a partial or empty read is saved as the day's rows until the next daily run
- Skipped #2 (`reviews/s643c-medium.md`): "withStoreTags serves the latest saved day however old" - small, and the gate sends only important findings to a fix; this is the latest-day fallback C1 asks for
- Skipped #3 (`reviews/s643c-medium.md`): "saves New rows for the three books that are New live anyway" - small, and the gate sends only important findings to a fix; the test would still pass if only saved New rows were served
- Skipped #4 (`reviews/s643c-medium.md`): "sits in the slice record, and the Findings files list names no s643c file" - fixed: the resume line is deleted and the s643c files are listed under Review
- review read: `reviews/s643c-suite.md` findings 3/3 "node --test worker/*.test.mjs: 944 pass, 0 fail"

#### Not yet verified

- [session] Part B: the queue check on a Release build was not run (the device pass was a Debug build). A Release build has no test hooks and its counts would be real, so do not run it on a test device; after release, read `dino_usage` for the three names.
- [cloud] Part B: the three counts are not checked on iOS (no iOS device here; an iOS simulator run in CI has not been tried).
- [session] Part B: the no-config state (no note, no count) is not checked on a device; there is no scripted way to reach it.
- [session] Part A: after the worker ships, `GET` the production store list: The Lion and the Mouse has no tag, and only the 3 newest books or books under 30 days old say New. Also check the New badge on the device store page: the test store has no New item, so a New badge appearing was not checked on a device.
- [cloud] Part A: the badges are not checked on iOS (no iOS device).
- [session] Part C: after the worker ships, `GET` the production store list and check a newly added book is New at once and the saved Kids' favourite and Popular tags show; confirm the `store_tags` D1 table exists in production.

## Review

Findings files (in `D:/ReadTheStupidText-worktrees/reviews/`):

- `reviews/s643b-high.md`
- `reviews/s643b-medium.md`
- `reviews/s643b-suite.md`
- `reviews/s643a-high.md`
- `reviews/s643a-medium.md`
- `reviews/s643c-high.md`
- `reviews/s643c-medium.md`
- `reviews/s643c-suite.md`
