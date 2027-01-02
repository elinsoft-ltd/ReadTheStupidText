### Slice 789 — Dino: the book list lives in a database on the phone, filled by a small books API

**Product:** Dino

*Planned (2026-12-31; 5 parts, refined with the owner the same day). Order: A and B, then C, then D; E waits for nothing.*

The owner, 2026-12-31:

- "I hate the random design you came up with to keep the book lists on the phone."
- "you are going to pass a big content as the data to the fucking app, and then you will keep the fucking shit thre in file and the do all sort of shit with that fucking file and the fucking index instead of a proper way"
- "why the fuck do we send the sound details?"

Replaces the saved list file and the shelf index of [Slice 775](775-dino-shelf-preview-book-page.md) part C (C1c to C1e). Reads the tables of [Slice 786](786-dino-books-in-database-tables.md).

**Starts after:** part E: none. Part A: Slice 776. Part B: Slice 776. Part C: Slice 776. Part D: Slice 776.

The owner put it after Slice 776 ("I dont havae 200 books yet. It can be prioritize after"). Part C also moves the search, author pages and filters that 776 builds onto the database.

**Untried:** SQLite (`sqlite-net-pcl`) in this app on Android, iPhone and Windows: the app has no database today (A1)

**Analytics:** `book_list_sync` when a read of the list ends: detail `first` or `changes` with `ok`, `failed` or `count_differs`, the number of books received and the whole seconds it took: does every phone get its list, how slow is it, how much is sent. The server's own time per request is already in the Ninjalog index `api_requests`; the new addresses get their own `route` names there (B6). Nothing else a user can see or tap changes

**Migrations:** `worker/schema/books.sql`, new tables only. The deploy never alters a table, so nothing is added to an existing one

**Touches:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/books-api.ts` (new) (over 20 lines); each part below has its own full line

**Replaces:** `store-listing.json` and `store-shelf.json`. Each thing they do today, and where it goes: the list offline and while the server does not answer (Slices 360, 754): the database (C2); an empty or unreadable answer never replaces a good list: one transaction per read (C3); which sound a book should have offline (Slice 360): the database (C2, D3); the shelf drawn before the full list is read (Slice 775 C1c to C1e): the shelf's own query (C2); "New" and the lock mark: worked out as today (C2); the Debug test store and the no-list hook win as today (C4); the shelf keeps its place while books arrive (Slice 775 C1e d): stays (C2)

## Found (2026-12-31)

**What the list weighs.** `GET /api/stories`, 23 books: 350,626 bytes, or 85,177 with gzip. Every call sends all of it: there is no paging, no filter and no "changed since", and the answer has no `ETag`.

| Field | Share of the list | Who needs it |
| --- | --- | --- |
| `audio`, 22 languages | 42% | only a download or update of that sound |
| `blurbs`, 22 languages | 25% | the book page, in the family's languages |
| `previewAudio` | 13% | only a preview being opened |
| `creditsByLanguage`, 22 languages | 8% | the book page, in the family's languages |
| `titles`, 22 languages | 4% | the family's languages |
| the rest | 7% | mostly the shelf, shop and filters |

The shape of B1, built from that live list with example dates: 23,091 bytes for one language, 30,723 for two; about 200 KB for 200 books in one language, before compression. Today's shape would be about 2.7 MB.

**Compression.** The server already compresses: the same call gives gzip and Brotli when asked, and so does `/api/app-config` with gzip. Who asks:

- iPhone: the system always asks and unpacks (`NSUrlSessionHandler.cs` in dotnet/macios).
- Android: the system asks and unpacks by itself unless the app sets the header (`AndroidMessageHandler.cs` in dotnet/android). `StoreClient` does not set it.
- **Windows: no.** `StoreClient`'s `HttpClientHandler` sets no `AutomaticDecompression`, and the default is `None`. A call with that default from the PC got 350,626 bytes, not compressed.

**Files.** There is one cover, one book file and one preview per book. The book file read (The Lion and the Mouse) holds English and 21 translations, and its cover has the English title painted in. Sound and preview sound are one file per language.

## Decisions

By the owner, 2026-12-31:

1. **A database on the phone** ("I like a as well"). The app opens from it, and both the first read and later reads write to it ("both update the localdb").
2. **REST with pages:** `/api/books?language=en,fa&limit=100&skip=0`, so "the client can read them all, even in parallel".
3. **Later reads ask only for changes,** with `modified-after` ("for clarity").
4. **No filters in the API:** "the local db should be sufficient".
5. **The phone never knows or sends a file's version.** The list gives the last change of the cover, book file, preview and sound; the phone keeps track of what it has, and `/api/books/{id}/cover` always gives the newest.
6. **Every time is UTC,** kept and sent.
7. **A grace period of 5 minutes** on times, for clock differences.
8. **Sound details are not in the list for languages the family does not use.**

Agreed with the owner, from the design they answered:

9. The phone uses the server's times, never its own clock.
10. Old apps keep `/api/stories` as it is.

**Changed with the owner, 2027-01-01 ([Slice 806](806-dino-book-copies-per-reader-schema.md)):** "newest" in decision 5 means the newest this app can read. The app sends its reader schema (`schema=4`) with the list and with every file address, and the server picks the copy. The phone still never knows or sends a file's version. When an app update changes the schema, the app reads the whole list once.

**Changed by [Slice 805](805-dino-shelf-only-the-familys-books.md) (Decision 183, owner 2027-01-01; plan check 2027-01-01):** the shelf holds only the family's books, so it shows no "New" badge and no lock mark, and part C builds neither there (they stay in the Store). Slice 805 removes `store-shelf.json` from the phones and deletes `ShelfListIndex`, `ShelfFirstPart` and their tests (read on its branch, draft PR #2977, not merged yet). Where the *Replaces* line, C2, C4 and the part C *Touches* line name those, part C takes only what is still on `main` when it starts.

By the planning session:

11. **No `/api/books/{id}`.** The list already holds the description and file dates in the family's languages, so the book page opens from the database, offline too. The owner was told this before the slice was written.
12. **What the phone sends.** Each answer carries `asOf`, the server's UTC time when that read began. After every page is written, the phone saves the `asOf` of the first page. The next read sends it minus 5 minutes. A book may come twice; writing it again changes nothing.
13. **Why the 5 minutes matter on our own server too:** the book update stamps a row with the time its read began and saves it later, and a near read copy can lag. Without the grace a phone could miss that book for good.
14. **File dates are compared for "different", not "newer".** The phone saves the date it read in the list before the download. If the file changed in between, the next list shows another date and it downloads again.
15. **One number stays: the reader format** (`Schema-version` and `Compatibility-Schema-Versions`, Slice 641). It is not the book's version. It keeps an app from downloading a file it cannot read.
16. **A removed book comes in the changes** as `{ "id": ..., "removed": true }`. A copy a family already has is treated as today.
17. **The order is fixed:** date added, then id. The first page gives `total`. When the count read differs from it, the phone reads again, once, and counts `count_differs`.
18. **"New" is worked out on the phone** from the date added, by the server's rule, because it ends by time and not by a change.
19. A language the family adds is read once in full. When a text is missing in a language, the server sends the original language's text and the English one, as the app falls back today.
20. **The package is `sqlite-net-pcl`,** the one Microsoft's MAUI guide uses (<https://learn.microsoft.com/en-us/dotnet/maui/data-cloud/database-sqlite>, read 2026-12-31). If A1 fails on one platform, `Microsoft.Data.Sqlite`, which that page names as the alternative, is tried before anything else.

## Work

**A. The database on the phone**
**Touches, part A:** `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/Books/BookDatabase.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/BookRow.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.BookDatabase.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/MauiProgram.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tools/desktop-vm/checks/dino-book-database.ps1` (new) (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [x] **A1.** Probe: a Debug hook that creates the database, writes 200 books in one transaction and reads the shelf's columns, in a release-like build on Android, iPhone (simulator, then a real one through TestFlight as a later check) and Windows. Write here whether it works on each, the times, and what the package adds to the app's size.
  - It works on Android, the iPhone simulator and Windows; the times and sizes are in "A1 results" under Built (part A) below. A real iPhone through TestFlight is the later check, listed under Not yet verified (part A).
- [x] **A2.** The tables: books; their texts by language; authors, themes and tags; their files, one row per kind and language, with the server's date and the date of the copy on the phone; and one row for the state of the list (`asOf`, the languages read). Indexes for the shelf's order and for each filter. It is a cache: a damaged or older one is deleted and read again, never a crash.
- [x] **A3.** Tests on a real SQLite: write and read back, a half-finished write leaves the old list, a damaged file, two readers during a write.

**B. The books API**
**Touches, part B:** `worker/books-api.ts` (new) (over 20 lines), `worker/books-api.test.mjs` (new) (over 20 lines), `worker/schema/books.sql` (over 20 lines), `worker/book-tables.ts` (over 20 lines), `worker/book-tables.test.mjs` (over 20 lines), `worker/book-sync.ts` (over 20 lines), `worker/book-sync.test.mjs` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/api-timing.ts` (under 20 lines), `worker/api-timing.test.mjs` (under 20 lines), `wrangler*.jsonc` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `worker/book-changes.ts` (new) (over 20 lines), `worker/book-dates.ts` (new) (over 20 lines), `worker/book-dates.test.mjs` (new) (over 20 lines), `worker/store-tags.ts` (over 20 lines), `worker/book-list-support.mjs` (under 20 lines), `worker/book-sync.test.mjs` (under 20 lines), `worker/book-tables.test.mjs` (under 20 lines), `worker/downloads.test.mjs` (under 20 lines), `tools/dino/authors/author-names.mjs` (under 20 lines), `tools/dino/authors/author-names.test.mjs` (under 20 lines), `tools/dino/paperbacks/paperbacks.mjs` (under 20 lines), `tools/dino/paperbacks/paperbacks.test.mjs` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [x] **B1.** `GET /api/books` with `schema` (Slice 806), `language`, `limit` (100 at most), `skip` and `modified-after`. The answer: `asOf`, `total` and the books. A book: id, original language, titles, descriptions and credits in the asked languages, authors and their names, ages, pages, minutes, themes, tags, free or paid, the product fields the app reads today, date added, the languages that have sound, and per file its date, size and reader format. A wrong value is a 400. Read every field of `StoreItem` first: each is in the new answer, or listed here as not needed, with why.
- [x] **B2.** The dates. A new table holds one row per file of a book (cover; book file in its three picture sizes; preview; sound and preview sound per language) and reader schema still allowed, with the UTC time it last changed for that schema (Slice 806), and one row per book and schema with the time anything the list shows last changed. Every writer sets it: the book update, the daily tags, the author names, a removal. One test per writer.
- [x] **B3.** `GET /api/books/{id}/cover`, `/file` (with `size`, as today), `/sound?language=`, `/preview`, `/preview-sound?language=` and the pictures from inside the book, each with `schema`: always the newest that schema can read (Slice 806), no version in the address. A book it cannot read at all is in the list with `needsNewerApp` and no files. They use today's code: the proof for a paid book, resuming a download, and the CDN for free files (Slice 570), by sending the phone on to the current file.
- [x] **B4.** No old copy on the way: the new file addresses answer so that no cache, ours or the phone's, gives an earlier file after a change, or another schema's file. Tested by changing a file and asking again, and by asking with two schemas in turn.
- [x] **B5.** Tests: pages asked at once give every book exactly once; a removed book is in the changes; a book saved by an update that began before `asOf` is found with the 5 minutes and missed without them; every time ends in `Z`; `/api/stories` gives exactly what it gave before.
- [x] **B6.** The routes get their own names in `api_requests`.

**C. The app reads everything from the database**

*Built 2027-01-02, PR #3028.*
**Touches, part C:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfListIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/SavedListMemory.cs` (over 20 lines), `src/Dino/DinoReader.Core/KnownListing.cs` (over 20 lines), `src/Dino/DinoReader.Core/FirstLayoutGate.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.*.cs` (over 20 lines), `src/Dino/DinoReader.App/Books/BookDatabase.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (under 20 lines), `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KnownListingTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SavedListMemoryTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfListIndexTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfIndexSourceTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/FirstLayoutGateTests.cs` (over 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/BookRow.cs` (over 20 lines), `src/Dino/DinoReader.Core/BookItemMap.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Books/BookList.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ListStart.cs` (renamed from `StoreClient.ShelfIndex.cs`) (over 20 lines), `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookListTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreListRunTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookDoorWiringTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `tools/phone/checks/paid-shelf-kept-owned.ps1` (under 20 lines), `.maestro/dino/store-book-page.yaml` (under 20 lines), `.maestro/dino/dino-store-story-language.yaml` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (stores the list in its tables)

- [x] **C1.** The list still comes from `/api/stories` in this part, and is written to the database.
- [x] **C2.** The shelf, the shop, search, author pages, filters, the book page and the sound check read from the database, each only the columns it shows. A screen redraws only the books that changed.
  - Built (batch 2, 2027-01-02, cloud). The queries are named column sets in `BookDatabase.cs` (`Columns`), all read off the UI thread; layout number unchanged:
    - `ReadShop`, rows: what the shop's cards, home rows, All books and **filters** show or sort by (every filter column is one the home already needs, so the filters have no second query). Texts: what the **search**, the author picker and the **author pages** look in (titles, writers, writers' names, tag, date); the writer rules ("Traditional", letter case of every script) cannot be said in SQL, so Core's `StoreSearch` and `StoreAuthors` run on these columns. Both come from one read, so a key press asks nothing.
    - `ReadDetails(id)`: what the **book page** and the preview add to the card (pages, description, sound and preview sound), drawn when it arrives.
    - `ReadKnown`: the small view held in memory for the callers that cannot wait (`ListedItem`: the locked books' prices on the **shelf**, the dark covers, the **sound check**, the download queue, purchases): price and product fields, titles, files, sound. The shelf itself reads nothing of the list (Slice 805).
  - Redraw: `BookList.Changed` (forwarded as `StoreClient.ListChanged`) names the added, changed and removed books, whoever asked the server; the shop compares its rows with a fresh read and updates only those (`Store/StorePage.ListChange.cs`). The same answer writes nothing, raises nothing and draws nothing.
  - Repairs of the review's small findings: a database that fails at the first load holds the old `store-listing.json` in memory (the file stays); that failure is counted once and the next list from the server tries the database again; a write holds only the changed books; the methods are under 30 lines; the flag's comment says what the code does and its test reads code, not the comment.
  - `BookUpdater`, `HighResUpgradeRunner`, `NewBooksFlow`, `BackupPage` and `OnboardingNotifyPage` read no saved list: they use the answer the server just gave them (part D changes that).
  - Seen running on all four heads: see *Device checks (part C)*.
- [x] **C3.** One transaction per read. An empty, broken or half-received answer leaves the old list.
- [x] **C4.** `store-listing.json`, whatever Slice 805 left of `store-shelf.json`, and the code around them go (`ShelfListIndex`, `StoreClient.ShelfIndex`, `SavedListMemory`, and `FirstLayoutGate` where nothing else needs it). After an app update the old file is read once into the database, so a family that is offline that day still sees its shelf. Then both files are deleted. The Debug test store and the hooks work as before.
- [x] **C5.** Measure on the S21 with the script of Slice 775 C1e, 23 and 200 books: the shelf is drawn no later than in that slice's last table (2311 and 2322 ms). (PC lock)
  - Measured 2027-01-02 on the S21 under the PC lock, AOT Debug build d67a3564cfec (the code before the last merge of main), medians of 6 counted rounds, script kept in `reviews/s789c-probe/probe-db.mjs`, output in `reviews/s789c-probe/counted`:
    - 23 books: shelf drawn 2301 ms (2223-2444), limit 2311; first layout 1491; worst stall 552.
    - 200 books: shelf drawn 2318 ms (2303-2408), limit 2322; first layout 1471; worst stall 553.
  - Honest reading: met, by 10 and 4 ms, less than the spread between rounds, so read it as "no slower", not "faster". First layout (1420 and 1388 in the old table) and worst stall (512 and 506) are somewhat higher than in the old table. Not fully like for like: the shelf now shows only the family's own books (2 tiles on screen; the old run drew 8 tiles plus the shop's books), and the live list replaces the made-up one before the shelf is drawn.

**D. The app uses the books API and file dates**

*In progress (claimed).*
**Touches, part D:** `src/Dino/DinoReader.App/Books/BookListSync.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/BookListPlan.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookListPlanTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), `src/Dino/DinoReader.App/StagedBookUpdates.cs` (over 20 lines), `src/Dino/DinoReader.App/HighResUpgradeRunner.cs` (over 20 lines), `src/Dino/DinoReader.App/HighResUpgrades.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/PreviewStore.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.App/Books/BookList.cs` (over 20 lines), `src/Dino/DinoReader.App/Books/BookDatabase.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreFileProof.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.ListStart.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookListSyncTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `worker/book-list-sync-event.test.mjs` (new) (under 20 lines), `src/Dino/DinoReader.App/StoreClient.Redirect.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookListTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ListCompressionTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageWiringTests.cs` (under 20 lines), `src/Dino/DinoReader.Core/BookRow.cs` (under 20 lines), `src/Dino/DinoReader.App/StarterStories.cs` (under 20 lines)
**Waits for:** B (calls its addresses), C (writes to the database its screens read)

- [x] **D1.** When the app opens, the shelf shows from the database and one read runs behind it. The first time it reads every page; after that it asks for changes, as in decision 12. The other places that ask for the list today share that one read. A first start with no list shows the loading state, with today's tries and Cancel (Slice 754).
- [x] **D2.** Covers are fetched when their date differs.
- [x] **D3.** The book file and sound are fetched when their dates differ, only for books on the phone and languages the family uses. Kept: text and sound are swapped so they always fit each other, a file with an unreadable format is not fetched, downloads resume, a failed sound is tried again each hour, and the picture sizes.
- [x] **D4.** **No family downloads its books again after the app update.** Once, the app reads `/api/stories`, compares the versions of the books and sounds it holds, and marks the equal ones as up to date with the list's dates. The others download as an ordinary update. After that it never calls `/api/stories`.
- [x] **D5.** `book_list_sync`, with a test that it fires with its fields.
- [x] **D6.** Tests: the 5 minutes are taken off the server's time; a phone clock a day wrong changes nothing; the same book twice changes nothing; a removed book goes; a changed sound of a book that is not on the phone downloads nothing; an added language; D4 with equal, older and missing versions.

**E. Windows asks for the list compressed**

*In progress: parts E (PR #2923), A (PR #3006), B (PR #3043) and C (PR #3028) are merged, with the unverified checks under each part; part D is being built (draft PR #3062).*

## Built (part D, batch 1, 2027-01-02, cloud)

D1 to D6 are ticked. The App code of D1, D2 and D4 (`StoreClient.cs`, `StoreClient.Redirect.cs`) was compiled by the PC for Android, iPhone and Windows at 9184beeec (no errors). Batch 1, second run: D3 is built and the two points of the second run are done (see "D3: which way" and "The baseline"). The small edits of D3 to `StoreClient.cs`, `StarterStories.cs` and `StoreClient.Redirect.cs` are built too: Windows, Android arm64 and iPhone all compile at 8071ffbbc. What the devices showed is under "Device checks (part D)", what is still open under "Not yet verified (part D)".

- **Pure rules:** `DinoReader.Core/BookListPlan.cs` holds them all: the ask (whole for no state, a state with no server time, another reader schema or an added language; otherwise the changes since the saved `asOf` minus 5 minutes), the page addresses, the count check, the state, composing the write (a whole read replaces the list; a changes read puts the changed books in, drops the removed ones and gives every book its place by date added then id), the version bridge, "New" by the server's rule (three newest or added within 30 days), the files to fetch, the resume choice, the cover key and the D4 comparison. `BooksApiReader` reads an answer of `/api/books` into the rows of the database.
- **The one read:** `Books/BookListSync.cs` (plain .NET, linked into the tests). One read at a time, shared by every caller; a caller's token ends only its own wait. First read: every page (pages after the first in parallel, 4 at a time); later: changes. `asOf` is the FIRST page's, saved in the same transaction as the books (`BookList.ApplyAsync`), so only after every page is written. The phone's clock is used nowhere in the read (a test reads the source for it). An empty whole answer, an unreadable body, a half answer (a page that fails) and a database that fails leave the list; a whole read whose database failed is held in memory (as the old list was). **`total`** in a changes answer is the number of changed plus removed books of that read (`pageOf` in `worker/books-api.ts`: `all = [...live, ...removed]`, `total = all.length`), so it is compared with the entries received (books and removed ones), never with the number of books the phone holds. A count that differs: the whole list again, once, counted `count_differs`; a second mismatch fails the read.
- **Where the state keeps the reader schema:** the one `list_state` row has `asOf` and the languages only. The schema is saved in the same text as one extra entry `#schema=4` (`BookListPlan.StateOf`, `SchemaOf`), so the layout of the database does not change.
- **The version bridge:** the books API has no version, and the rest of the app (updates, staging, sound packs) decides "behind" with whole numbers (`StarterUpdate.NeedsUpdate` is `<`, a pack is installed when its number differs). A file's first number is the whole seconds since 2020-01-01 of its date (`BookListPlan.VersionOf`); after that `BookListPlan.Compose` gives every file a number by `BridgeVersions`, see "D3: which way".
- **D2:** a cover's address carries its date (`&d=`), and a cover is kept under that (`CoverPathOf`), so one with another date is fetched and one with the same is never fetched twice; the old name `-v<version>` is still pruned.
- **Files through the books API:** every file address of a book is `/api/books/<id>/...?schema=<n>` (`BooksApiReader`); `StoreClient.Resolve` accepts them (same host, https). A books request carries the label and no proof.
- **Redirect: what was found (read 2027-01-02 from the sources on `main` of each repository):**
  - Windows, `SocketsHttpHandler` `RedirectHandler.cs` (dotnet/runtime): clears `Authorization` and `ProxyAuthorization` only and reuses the same request, so `X-Purchase-Proof`, `Range` and `If-Range` are not removed in code. It follows to any host `Location` names (no host check); it refuses only secure to non-secure. https://raw.githubusercontent.com/dotnet/runtime/main/src/libraries/System.Net.Http/src/System/Net/Http/SocketsHttpHandler/RedirectHandler.cs
  - Android, `AndroidMessageHandler.cs` (dotnet/android): re-applies `AddHeaders (httpConnection, request.Headers)` on each hop and nulls only `Authorization`; no host comparison, any host is followed; https to http is handed back to the caller. https://raw.githubusercontent.com/dotnet/android/main/src/Mono.Android/Xamarin.Android.Net/AndroidMessageHandler.cs
  - iPhone, `NSUrlSessionHandler.cs` (dotnet/macios): `WillPerformHttpRedirection` calls `completionHandler (newRequest)` with the request NSURLSession supplies, so which headers the redirected request carries is NOT stated in the source; Apple's page for `willPerformHTTPRedirection` gave only its title when read. https://raw.githubusercontent.com/dotnet/macios/main/src/Foundation/NSUrlSessionHandler.cs
  - The Microsoft Learn page of `HttpClientHandler.AllowAutoRedirect` did not load from the cloud session (DNS), so it was not read.
  - So two handlers would follow to any host and the third is not certain about the headers: the existing host check would not cover the address a platform handler sends the request on to. Decision: the redirect is followed in OUR code on all three platforms (`StoreClient.Redirect.cs`): `AllowAutoRedirect` stays false; on a 307 of a books address, `Location` is made absolute and goes through `Resolve` (our own https host, a story route, never another books address), the proof and the kept-free header are worked out for THAT address (`RequestFor`), and only the other headers (`Range`, `If-Range`) are copied. The proof therefore goes only to our own store host, never to another host, and never with the books address. Tested by reading the source in `BookListSyncTests.TheStoreClientKeepsTheRulesOfTheRedirect`; a run against a real 307 on a phone is listed below.
- **D3, resume:** before every try of a resumable download of a books address, one request (no body) finds the address the file is at now; the address its first bytes came from is kept beside the part (`<part>.src`); a part of another address is deleted, so two halves of two files are never joined (`BookListPlan.ResumeOf`, tested; `StoreClient.AlignPartAsync`).
- **D4:** `LegacyStep` in `BookListSync` (the App side is in `StoreClient.Redirect.cs`): once per phone, in the read that gives the books their dates, and BEFORE anything is written: `/api/stories` is read once, and every book whose recorded version equals the old list's version, and every sound whose installed version equals it, gets the list's date as the date of its copy and keeps that version (`BookDatabase.MarkHeldAs`, inside the write, before the view changes). If the old list cannot be read, the whole read fails and the list the phone holds stays in view, so nothing downloads because of a missing date; the next read tries again. A phone that holds no book never reads the old list (so a new install never calls `/api/stories`); after the step the flag `dino.books.legacy.done` is set and nothing in the app asks for `/api/stories` again (a test counts the asks in the source). **Books with no date:** a book inside the app package or one from a backup has no recorded version (`RecordedVersion` null), so it is never marked and is an ordinary update, as before this part (it counts as version 1 and the store's is higher). Tested in `LegacyMarks_...` (equal, older and missing versions).
- **D5:** `book_list_sync` (detail `<first|changes>:<ok|failed|count_differs>`, `count` the books received, `seconds` the whole seconds, language `und`, no book) in `UsageEvent.cs`, `worker/events/dino.ts` + `lists.ts`, `docs/analytics/events.md`; sent by `UsageCounter.RecordGeneral`, the one path of every count (real production users only). Tests: `BookListSyncTests.EveryReadReportsItsKindResultBooksAndSeconds`, `TheEventsListsEqualTheWorkersLists`, `worker/book-list-sync-event.test.mjs`. `worker/events.test.mjs` is claimed by another pull request, so the Worker test is its own file.
- **D6:** one test for each case: the 5 minutes, a phone clock (the read uses none), the same book twice, a removed book, a changed sound of a book not on the phone, an added language, D4 with equal, older and missing versions; also the count that differs, a half and an empty answer, one read shared by eight callers, a schema change, dates compared for different, a book that needs a newer app, and the "New" rule.
- **Tests:** `BookListSyncTests` (on a fake server that answers as `books-api.ts` does, on real SQLite files). `BookListTests`, `ListCompressionTests` and `StoreUsageWiringTests` changed in the lines that read `StoreClient.cs` or count `ReadAll()`.
- **Flows and scripts that fake or read the store, checked:** `.maestro/dino/premade-audio-starter.yaml` only names `/api/stories/<id>/audio/fa` (a story route, kept). `tools/dino/new-books-push/send.mjs`, `tools/dino/stats-page-check/check.mjs`, `tools/dino/paperbacks/paperbacks.mjs` and `LiveAudioCheck.cs` call `/api/stories` themselves (the server's list, which stays for old apps). `tools/phone/checks/paid-shelf-kept-owned.ps1` reads `books.db`, which still holds the ids and titles. The Debug test store (`DINO_TEST_BOOKS`) and the no-list hook win as before (`BookList.Hold`, the fixture branch in `AskListAsync` is unchanged). No flow needed a change.

#### From review (part D)

Review 1 (high, `D:/ReadTheStupidText-worktrees/reviews/s789d-high.md`, at 5654eae25): 3 important, 6 small. The three important ones were fixed; each has a test.

- #1 the one-time step was marked done when the list was only held in memory or the marks did not reach the database: the marks are now part of the write's one transaction (`BookListWrite.Marks`, `BookDatabase.WriteRows`), a read that carries marks is never held in memory, and the step finishes only when `BookList.ApplyAsync` says the rows were stored. Tests: `ADatabaseThatFails_...`, `TheMarksGoInTheSameTransactionAsTheRows`.
- #2 a database exception (full, locked, read-only) escaped `AskListAsync`: `SQLite.SQLiteException` is a list failure in `IsNetworkFailure` (the list the phone holds stays in view; counted as the load's one store failure). Test: `ADatabaseErrorOfARead_IsAListFailureTheListSurvives` (reads the source; the MAUI head is not built here).
- #3 a changes read kept dropped languages in the state while the server answers sound for the asked languages only: the state now holds the asked languages of every read, so a language the family adds back is a whole read. Test: `ALanguageTheFamilyDroppedAndAddsBack_IsReadInFullAgain` (the fake server now gives sound for the asked languages only, as `books-api.ts` does).
- Review 2 (medium, the fixes, `D:/ReadTheStupidText-worktrees/reviews/s789d-medium.md`, at e9af645ac): 1 important, fixed: with a failing database a read that carried marks was rethrown, so the list never arrived; it is now held in memory with the marks on its items (`BookListPlan.WithMarks`) and the step stays due (test `AListHeldInMemory_CarriesTheMarksOnItsItems` and the second half of `ADatabaseThatFails_...`). Small, not fixed: `SQLiteException` in the shared `IsNetworkFailure` also gates the other store fallbacks; two of the new tests read source text; `LanguagesAfter` ignores its `state` and `first` parameters.
- Small, not fixed: one malformed book entry fails the whole read (the server always sends both fields); the one-time `/api/stories` read is a hard dependency of every read on a phone that holds books until it succeeds; the phone clock drives "New" (display only); a read joined in flight may lack a language added a moment before; the `.src` sidecar stays after a refusal or a Cancel; `book_list_sync` has no line yet in `site/dino/privacy.html`, `PRIVACY.md` and `STORE.md` (it carries no book, id or text: a count of books and seconds).

Review 3 (high, D3, `D:/ReadTheStupidText-worktrees/reviews/s789d-high-2.md`, at b4587a976): 1 important, fixed in 527a871b6; 4 small, not fixed.

- #1 (important), fixed in 527a871b6: a book listed with no files that the phone holds got number copy+1 on every read; with no date it now keeps the number the list gave, with a test.
- #2 (small), not fixed: a number can go to two different files when the server goes back to the copy's date and then to a third, earlier date.
- #3 (small), not fixed: a `PreviewSound` row is bridged against the full sound's installed number.
- #4 (small), not fixed: every list read scans the library and pack folders, and a failed scan fails the read.
- #5 (small), not fixed: the test of the recorded number reads source text.

Review 4 (medium, the fix, `D:/ReadTheStupidText-worktrees/reviews/s789d-medium-2.md`, at 527a871b6): 0 important, 3 small, not fixed.

- #1 (small), not fixed: `Bridged`'s `date is not null` check is now always true.
- #2 (small), not fixed: one assert of the new test compares a number with itself; no test covers a book with sound and no book file, or a book file that goes and comes back.
- #3 (small), not fixed: a book that loses its book file and gets it back at the same date can be fetched once more.

review read: `D:/ReadTheStupidText-worktrees/reviews/s789d-high.md` findings 9/9 "A database failure during a list read escapes"
review read: `D:/ReadTheStupidText-worktrees/reviews/s789d-medium.md` findings 4/4 "with a failing database the list never arrives"
review read: `D:/ReadTheStupidText-worktrees/reviews/s789d-high-2.md` findings 5/5 "so it counts as behind with nothing to download"
review read: `D:/ReadTheStupidText-worktrees/reviews/s789d-medium-2.md` findings 3/3 "dead condition that misleads a reader"

### D3: which way (second run, 2027-01-02)

The callers (`BookUpdater`, `StagedBookUpdates`, `AudioPackStore`, `ShelfAudioPacks`, `HighResUpgradeRunner`, `HighResUpgrades`, `PreviewStore`) are not rewritten: the bridge makes "newer" mean "different" for them. `BookListPlan.BridgeVersions` (inside `Compose`, so in the one transaction of a read) gives each book file and each sound:
- the row's own number when the row already holds this very date (an equal date fetches nothing; a D4 mark keeps its number);
- else the number of the phone's copy when the date of that copy is this date (the server went back to the file the phone holds: nothing to fetch); the date of the copy is the row's date when the copy's recorded number is the row's number, else the date saved with the row in `phone_modified` (`BookFileRow.PhoneModified`, which Compose now writes);
- else a number higher than both the row's and the copy's (`max + 1`, or the number of the date when that is higher already): an earlier date is a higher number, so it is fetched.

The phone's recorded numbers come from `BookListSync`'s new `copies` delegate (`StoreClient.HeldFromBeforeAsync`: the recorded version of each book on the shelf and the installed number of each sound of the family's languages). The number a copy is recorded with is the one the list gave BEFORE the download began: `StoreClient.ImportPackageAsync` passes `item.Version` (the item the download started with) to `StarterStories.RecordStoreInstallAsync`, a swap records `entry.Version` (staged from that same item) and a sound pack is installed in the folder of the number it was listed with; a file that changes during the download is higher next time and is fetched again. A book that is not on the phone or a language the family does not use has no copy and is never asked for by the callers (shelf books, `AudioPackDue.For` the family's languages); a `needsNewerApp` book has no files; the reader format is judged by the callers as before (`SkippedSchema`, `pack.Schema`).

How it gives a to e: (a) a date that differs from the copy's is a higher number than the copy's, an earlier one too, and the callers fetch a copy whose number is lower; equal fetches nothing. (b) the recorded number is the list's at the start of the download. (c) only shelf books and family languages are asked by the callers, which are not changed. (d) text and sound swap, resume, hourly retry, give-up for one version (a new number is a new version) and the picture sizes are code that is not touched. (e) D4 marks keep their numbers (a same-date row keeps the row's number), a copy from the app package or a backup has no recorded number and is an ordinary update as before, two reads of an unchanged list give the same numbers.

The six cases (`BookListSyncTests.TheBridgeHoldsInTheSixCases_...`): a whole read after a change keeps the rows' numbers; a book removed and listed again with the same file is not fetched; a list row lost while the copy stays (a new database, the copy's number equals the number of the date) is not fetched; a change during a download is higher; the cover address carries the cover's own date (`&d=`), never the bridge number, so a cover whose date differs is fetched whatever the number; a part file of another number is deleted by `PartFiles.JudgeBookPart` and starts again from byte 0 (the `.src` sidecar stops two halves joining), and a pack part is kept only while it is above the installed pack. Limit: a copy that is not the row's date and was never recorded (no recorded number, a lost row and a number that is not the number of the date) is fetched once, as an ordinary update.

Dead code removed: `BookListPlan.FilesToFetch`, `FileToFetch` and `Readable` with their tests. Part A's `phone_modified` column, `BookFileRow.NeedsDownload`, `BookDatabase.MarkFileHeld` and `FilesToFetchSql` stay (merged parts; `phone_modified` is written by the bridge and by D4, read by the bridge; the other three are read by `BookDatabaseTests` only): see the small findings.

### The baseline (second run)

`BookUpdater.RecordBaselineAsync` fetches the package the phone holds (`/api/stories/<id>/download?v=<recorded>`) to record the hash of its text, so that a later update can tell whether the family's copy was edited (an edited copy is never replaced). Without the hash the plan answers `NeedsBaseline` and, when the fetch fails, the book is skipped as not in the store (no update). It asks the story route, not the list. A book installed by this version records its text hash with its number at install (`RecordStoreInstallAsync`) and every swap records both (`RecordSwapped`), so it never needs a baseline; only a book installed before hashes existed has none, and its recorded number is then the story route's own (a D4 mark keeps the old-list number). So the fix is the number recorded at install (`listedVersion`), with a test that the plan asks no baseline for a book with a hash and a bridge number (`TheBaselineIsAskedOnlyForACopyWithNoRecordedText_...`). The server does not have to change.

#### Small findings (not fixed)

- `BookFileRow.NeedsDownload`, `BookDatabase.MarkFileHeld` and `FilesToFetchSql` (part A/B) have no caller in the app, only tests (second run); removing them touches the merged part A schema tests, so it is left to a later part.
- From the D3 reviews (`D:/ReadTheStupidText-worktrees/reviews/s789d-high-2.md`, `D:/ReadTheStupidText-worktrees/reviews/s789d-medium-2.md`): a number can go to two different files when the server goes back to the copy's date and then to a third, earlier date (three moves of one file); a `PreviewSound` row is bridged against the full sound's installed number; every list read scans the library and pack folders for the copies (`HeldFromBeforeAsync`) and a failed scan fails the read; one D3 test reads source text for the recorded number; `Bridged`'s `date is not null` check is now always true after the no-date early return; the no-files test's last `Fetches` compares a number with itself; a book that loses its book file and gets it back at the same date is fetched once more.
- A book re-listed or a row lost, whose copy has no recorded number that equals the number of its date, is fetched once (the date of the copy is not known).

- `StoreClient.AlignPartAsync` costs one extra request per try of a books download (a first download too).
- A crash between the write of a read and the marks of D4 leaves the rows with date versions and no marks until the next read (a re-read compares the phone's records again, so it is repaired then).
- `WithNew` uses the phone's clock for the 30-day rule, as the slice says "worked out on the phone by the server's rule"; a phone with a wrong clock shows "New" on other books. The read itself never uses the clock.

#### Device checks (part D), 2027-01-02, at 8071ffbbc

- Live server, read 06:39Z to 06:58Z: `GET /api/books?schema=4&language=en&limit=100&skip=0` 200, 33 books (4 free, 29 paid), 50,336 bytes uncompressed (6,665 with Brotli), above the 30 KB uncompressed this slice aimed for; `modified-after=2026-12-31T00:00Z` 33 books, `2027-01-02T06:00Z` 3 books. Free book `/file?schema=4`: 307 to `/api/stories/<id>/download?v=27`, then 206 for two byte ranges, and 200 with the whole file (2,545,472 bytes) for a wrong `If-Range`. Paid book without proof: 307, then 402 on every request.
- S21 over USB, all PASS:
  - Update from the build before part D with books and sounds on the phone: all books, 144 sound files, music and covers kept size and time, nothing downloaded again, `book_list_sync` `first:ok` count 33, `dino.books.legacy.done` true.
  - Second start: `changes:ok` count 0, nothing fetched.
  - `book-update` (staged v41, applied in 514 ms).
  - New install: `first:ok` count 33.
  - `paid-shelf-kept-owned`, `kept-free-books`, `language-change-fetches-audio` (67.3 s), `store-cancel-download` (162.1 s, no file left behind).
- Server log of those runs (Ninjalog `api_requests`, build test, Android, 06:41Z to 07:00Z): after the update one `books` read (06:43:12) and one `stories` read (06:43:13), and no `stories` read after that, so none on the new install. In all: `books` 21 x 200, `books_file` 307 x 11, `download` 200 x 10 and one 499 (the cancelled one), `books_sound` 307 x 18, `audio` 200 x 11.
- Windows VM: `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`, `dino-store-search`, `dino-book-page`, `dino-installed-audio` PASS. `dino-start-time` PASS: 4 processors cold 11.4 s, warm median 1.73 s; 2 processors cold 13.1 s, warm 4.7, 3.6 and 1.65 s (median 3.6 s, PC load 9 to 54%). The recorded 2-processor line (Slice 764) is 18.0 s cold and 3.0 s warm median, on a different build at 100% load, so this neither shows nor rules out a slower start.
- iPhone simulator, [run 53261527186](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53261527186): `ios-language-change-fetches-audio` PASS (337 s), `ios-shelf-audio-on-start` PASS (358 s), `ios-store-search` PASS (334 s).
- iPhone simulator, `ios-store-cancel-download`: PASS (325 s), [run 53265151858](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53265151858).

#### Not yet verified (part D)

- [phone] **An earlier date (Android, iPhone, Windows; D3):** with a book and its English sound on the phone, move the server's book file of one book to an EARLIER date (`files.book.date` in `/api/books/<id>`) and the sound's the same way; on each head start the app, wait for the list read and the background update: the server's `api_requests` must show one `books_file` request and the story route's 200 for that book and one `books_sound` for the sound, the book shows its new text and plays its new sound; a second start shows none. Then put the server's dates back to the ones the phone holds before it has fetched anything: no request. A book that is not on the phone and a language the family does not use: no request.

- [phone] **A paid book arrives whole (Android, iPhone, Windows):** on each head, with an account that holds a real purchase or subscription, download a paid book in the app and open it: the server's `api_requests` shows `books_file` 307, then the story route's `download` 200 (the proof went to that address), and the book opens whole. The refusal without proof is verified on the server (402).
- [phone] **A download that resumes (Android, iPhone, Windows):** start a book download in the app, stop the app part-way (not with Cancel, and never by cutting the device's network), start it again and let it finish: `api_requests` shows `download` 206 and the book opens. In the app only the server's side was read so far.
- [phone] **A file that changed during a stopped download (Android, iPhone, Windows):** stop a book download part-way the same way, change that book's file on the server, start the app again: the download starts from byte 0 (200, not 206), one `.src` file is beside the part, and the book opens with the new text.
- [phone] **Update from the last released build (iPhone, Windows):** install the last released build, download books and sounds, install this build over it and start it: no file downloads again (sizes and times unchanged), `book_list_sync` is `first:ok`, `dino.books.legacy.done` is true, and `api_requests` shows one `books` read, one `stories` read and no `download` or `audio` request. Passed on the S21, from the build before part D.
- [phone] **The update when the first read fails (Android, iPhone, Windows):** needs a test hook or a fake server that fails the first `/api/books` read after the update, never a cut network on a device. Expected: the shelf and shop are as before and nothing downloads; with the read working again the step completes and nothing downloads again.
- [phone] **A new install (iPhone, Windows):** install fresh, start it and wait for the shelf: `api_requests` shows no `stories` request from that device. Android is verified.
- [phone] **Start time on the S21:** run the script of Slice 775 C1e under the PC lock, 23 and 200 books (part C: `reviews/s789c-probe/probe-db.mjs`): the shelf is drawn no later than 2311 and 2322 ms. Not run for part D.
- [session] **Start time on Windows, like for like:** run `dino-start-time` in the same VM on the build before part D and on this build, with the same processor count (2, then 4) and a similar PC load, and compare the cold start and the warm median: this build is not slower.
- [session] **`book_list_sync` from real phones:** only after a release, query the Ninjalog index `dino_usage` for `book_list_sync` rows from a production build: `first` and `changes` results with their counts and seconds.

## Built (part E, batch 1, 2026-12-31)

- Built: `StoreListClient.cs` (new, pure .NET, linked into the test project) holds the list client's settings (`CreateCompressed`: same cookie, redirect and timeout values as `Http`, plus gzip and Brotli unpacking), the platform choice (`For`) and the capped read (`ReadCappedTextAsync`); `StoreClient.cs` uses them, nothing is copied. In `StoreClient.cs` the second client `ListHttp` is used by the list call alone, on Windows only; on iPhone and Android `ListHttp` is `Http` itself. `SendResendingAsync` takes an optional client (the resend, stall guard, headers and list timeout are unchanged); every other call passes none and keeps `Http`. After unpacking the length is absent, so `ThrowIfOverCap` passes it and the body read counts the unpacked bytes against `MaxListBytes`. No `Accept-Encoding` is set by hand anywhere.
- Sources read: dotnet/macios `NSUrlSessionHandler.cs` (decompression is automatic, the `AutomaticDecompression` setter does nothing, "no way to turn it off"); dotnet/android `AndroidMessageHandler.cs` (Java unpacks by itself unless the app sets the header or `AutomaticDecompression`, which makes the handler unpack itself). Hence nothing is done there.
- Tests: `ListCompressionTests` runs the real `StoreListClient` (Windows settings, on any host) against a local server on a loopback port: the request carries gzip and br, a gzip answer and a Brotli answer come back as the list text, a plain answer works, a small answer that unpacks above the cap is refused, and the download client sends no Accept-Encoding. Source checks stay: download client has no decompression, settings in one place, no hand-set header, only the list call uses the list client. They pass, with the other tests that read `StoreClient.cs`.
- Review (high): no important finding; five small findings, not fixed (E1 wording says every platform while only Windows asks, three test-robustness notes, one indent style).
- Received size, read once 2026-12-31 about 16:20Z on the Windows PC against the live server, with the same handler settings (GZip and Brotli): status 200, 98,848 bytes received with Brotli, 437,906 plain, 437,906 unpacked. E1 names the Windows VM for this read; the VM has no network adapter by design (`New-TestVm.ps1` removes it). It was a read with the same settings, not by the app itself.
- Checks: the test suites passed at a54a0f3e7 (suite run, `reviews/s789e-suite.md`: PASS); the Windows package build and the Android build ended exit 0.
- Windows VM, 2026-12-31 17:30Z: `dino-onboarding-keys`, `dino-onboarding` and `dino-launch` PASS. `dino-store` FAIL, "no result within 240 s", so it has not passed (`reviews/s789e-device-dino-store-20261231.log`). The screen at the stop was a normal book page and no app error was logged. The branch of Slice 793 part b, without this change, hit the same 240 s limit at 17:15Z the same day, so the limit is the likely cause (not proven).
- Found while checking, not fixed: `tools/desktop-vm/Invoke-DesktopTest.ps1:408` stops `dino-store` at 240 s, while the header of `tools/desktop-vm/checks/dino-store.ps1` says it is designed to finish inside 10 minutes.
- Analytics: none, nothing a user sees changes. Migrations: none.

**Touches, part E:** `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreListClient.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ListCompressionTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [x] **E1.** The call for the list asks for gzip and Brotli on every platform. Only that call: a resumed download needs the plain bytes and their length. The size cap counts the unpacked text, as today. A test against a local server checks the header and the unpacked list; on the Windows VM the received size is read once.
  - How it was met: Windows gets its own client that asks for gzip and Brotli. Android and iPhone keep the download client, whose handlers ask and unpack by themselves (from their source; not checked on a phone). Only the list call uses the list client. The received size was read on the Windows PC in place of the VM (see Built above).

*Changed while building (part E):* a client of its own on Windows only, not one setting for every platform; the received size read on the Windows PC, not the VM.

#### From review (part E)

One high review, 0 important findings and 5 small ones (`reviews/s789e-high.md`). The small ones are listed below, not fixed. No fix round, no second review.

review read: `reviews/s789e-high.md` findings 5/5 "phones rely on their handlers"

#### Not yet verified (part E)

- [session] Windows VM `dino-store` to its end (likely to stop at the same 240 s limit until that changes): `pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-store -Package <msix>`
- [phone] Android emulator flows `dino-landscape-store` and `dino-store-story-language`, NOT RUN in two tries because another job held the PC lock: `pwsh -NoProfile -File tools/emulator/run-flows.ps1 -App dino -Install -Budget 10 -Flow dino-landscape-store,dino-store-story-language`
- [session] The released Windows app itself receiving the compressed list.

#### Small review findings (not fixed)

- 5 lines, moved to docs/plan/small-findings.md

## Built (part A, batch 1, 2027-01-01, cloud)

- **Package:** `sqlite-net-pcl` 1.11.285 (newest stable on nuget.org), in `DinoReader.App.csproj`. Licences read from the packages' own nuspec: sqlite-net MIT (`LICENSE.txt`), SQLitePCLRaw.core and providers Apache-2.0, `SourceGear.sqlite3` 3.53.3 (the native SQLite build the package brings) "SQLite is Public Domain"; nothing GPL or LGPL. Vulnerability check: `dotnet list package --vulnerable --include-transitive` on the test project (which had the package for the test run) printed "no vulnerable packages". 16 KB pages: `readelf -lW` on `runtimes/android-arm64` and `android-x64` `libe_sqlite3.so` of `SourceGear.sqlite3` 3.53.3 shows every LOAD segment aligned `0x4000` (16 KB); no newer native package was needed. iOS uses the system SQLite (`SQLitePCLRaw.provider.sqlite3`), so it has no native file of its own.
- **Built:** `Books/BookDatabase.cs` (no MAUI type; the caller gives the file path; namespace `DinoReader.BookStorage`, because `DinoReader.Books` is a test helper's name), pure rows in `DinoReader.Core/BookRow.cs`. Tables `book`, `book_text`, `book_link` (author, theme, tag, unlocking product), `book_file` (kind, language, server date, size, reader format, date of the copy on the phone), `list_state` (one row: `asOf`, languages). Times are UTC ticks; the shelf order is `added_at, id`; "New" is not stored. Indexes for the shelf order and for sale, original language, age, link filters and the files still to fetch. Layout number 1 in `PRAGMA user_version`. WAL mode, one short connection per call, 5 s busy wait. A file that is not a database (`NonDBFile`), corrupt, or holding another layout is deleted with `-wal` and `-shm` and made again; a busy or full database is thrown as it is. One write is one transaction.
- **Probe (A1's code):** `Testing/DinoTestCommands.BookDatabase.cs` (`BookDatabaseProbe`). The Debug hook `book-database` has its dispatcher line in `DinoTestCommands.cs`. A Release build runs it once, 5 s after start, off the main thread, when built with `-p:DinoBookDatabaseProbe=true` (csproj property, off by default, defines `DINO_BOOK_DATABASE_PROBE`; `dinoreader-ios-sim.yml` sets it only when its input `book_database_probe` is on, and no release workflow does; a normal Release build holds none of the probe's code). Line: `HOOK book-database ok books=200 create=<ms> write=<ms> read=<ms> bytes=<size>` or `HOOK book-database failed <reason>`. Build and where to read it:
  - Android: `dotnet build src/Dino/DinoReader.App -f net11.0-android -c Release -p:DinoBookDatabaseProbe=true`, install, then `adb logcat -s DinoProbe:I`.
  - iPhone simulator: `dotnet build src/Dino/DinoReader.App -f net11.0-ios -c Release -p:RuntimeIdentifier=iossimulator-arm64 -p:DinoBookDatabaseProbe=true`, then `xcrun simctl spawn booted log stream --predicate 'eventMessage contains "HOOK book-database"'` (the line is written with `Console.WriteLine`, as `TestHookLog.iOS` does).
  - Windows: `dotnet publish src/Dino/DinoReader.App -f net11.0-windows10.0.19041.0 -c Release -p:IncludeAndroid=false -p:Platform=x64 -p:DinoBookDatabaseProbe=true`; the line is in `window-trace.log` in the app data folder.
- **Tests (A3):** `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs`, twelve tests on a real SQLite file, each in its own temporary folder: write and read back, a change, a half-finished write leaves the old list, a damaged file, an older layout, two readers during a write, equal dates ordered by id, `EXPLAIN QUERY PLAN` of the shelf query and each filter, file dates, writing a book again keeps the copies the phone holds, a whole write keeps them too, a changes-only write into a list with no state writes nothing. 12 of 12 passed. `test-map.mjs run` on the PC ended exit 0 at 63cd5c730 (the Dino test groups were read from GitHub jobs that passed on that commit). The tests project references `sqlite-net-pcl` 1.11.285 and links `Books/BookDatabase.cs`; the `book-database` hook is one line in `DinoTestCommands.cs`; `MauiProgram.cs` has one start line under `#if DINO_BOOK_DATABASE_PROBE && !DEBUG`. `DinoReader.Tests.csproj` and `DinoTestCommands.cs` were also changed by PR #2962 (merged), both sides by under 20 lines on other lines.
- Analytics: none (nothing a user sees changes; `book_list_sync` is part D). The cloud build did not build the MAUI app; Android, the iPhone simulator and Windows were built and run afterwards (below).

**A1 results.** All ok, 200 books written in one transaction, file 212,992 bytes (the main file only, not `-wal`). Times in ms.

| Where | Start | Create | Write | Read |
| --- | --- | --- | --- | --- |
| Android, Galaxy S21 (Android 15, arm64), Release with the dev id | first | 52 | 77 | 5 |
| | second | 48 | 57 | 4 |
| [iPhone simulator](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53205251756), Release | one | 96 | 69 | 8 |
| Windows, Release package in the Hyper-V VM (check `dino-book-database`) | first | 2462 | 373 | 19 |
| | second | 291 | 377 | 19 |

- The first create on Windows was slow on the cold VM; the cause was not looked into. Part B must not open the database on the UI thread at start.
- So `sqlite-net-pcl` stays, and the fallback of Decision 20 is not needed.

**What the package adds** (the sizes of its files in the built package; no before and after build was compared):

- Android arm64 APK (27,211,184 bytes): `libe_sqlite3.so` 1,771,632 (891,446 compressed); managed parts after trimming 135,168 (compressed size not measured).
- Windows MSIX (134,947,214 bytes): `e_sqlite3.dll` 1,978,880 (1,088,929 compressed), `SQLite-net.dll` 278,528 (125,613), `SQLitePCLRaw.core.dll` 110,592 (44,246), `SQLitePCLRaw.provider.e_sqlite3.dll` 90,112 (31,537).
- iPhone: uses the system SQLite, so no native file; the managed size was not measured.

**How to run the probe again:**

- iPhone simulator: run `dinoreader-ios-sim.yml` with the inputs `book_database_probe` and `release_spans` together.
- Windows VM: build the package with `$env:DinoBookDatabaseProbe='true'`, run the check `tools/desktop-vm/checks/dino-book-database.ps1`, then rebuild the normal package (the cache key is the same for both).
- A phone that has the Play app: build with `-p:ApplicationId=uk.sirous.dinoreader.dbg`.

#### From review (part A)

Four review files. The important findings, all fixed:

- `reviews/s789a-high.md` #1: the fetch query missed every file the phone held no copy of. Fixed in c8bb608b7.
- `reviews/s789a-high.md` #2: writing a book again erased which files the phone already holds. Fixed in c8bb608b7.
- `reviews/s789a-high.md` #3: a failed open left its connection open, so a damaged file could not be deleted on Windows. Fixed in c8bb608b7.
- `reviews/s789a-high.md` #4: the damage retry replayed a changes-only write into an emptied database. Fixed in c8bb608b7.
- `reviews/s789a-medium.md` #1: a whole write still forgot which files the phone holds. Fixed in 0dda1b278.
- `reviews/s789a-tooling-medium.md`: 0 important findings.
- `reviews/s789a-comment-medium.md`: 0 findings.

The small findings are listed below and left unfixed.

review read: `reviews/s789a-high.md` findings 8/8 "replays a delta write into a freshly emptied database"
review read: `reviews/s789a-medium.md` findings 3/3 "still throws away which files the phone holds"
review read: `reviews/s789a-tooling-medium.md` findings 2/2 "yet the step still runs"
review read: `reviews/s789a-comment-medium.md` findings 0/0 "the YAML parses and"

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/Books/BookDatabase.cs:86` `Reset()` deletes the files with no check for other live connections and no catch of `IOException`, which Windows throws while another connection is open (`reviews/s789a-high.md` #5)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:145` creating the tables is a check-then-create race between two instances on a fresh path (`reviews/s789a-high.md` #6)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:193` table names, PRAGMA texts and the language codes are repeated magic strings (`reviews/s789a-high.md` #7)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.BookDatabase.cs:47` a failed probe leaves its database file on the device, because `Reset()` runs only on success (`reviews/s789a-high.md` #8)
- `src/Dino/DinoReader.App/Books/BookDatabase.cs:202` a changes-only write into a list with no state is dropped with no signal; settle before part C (`reviews/s789a-medium.md` #2)
- `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs:182` no test that `Open()` disposes the connection when the WAL pragma fails, and none that drives the damage retry into the no-state guard; the third gap of that finding, a whole write over held copies, now has a test (`reviews/s789a-medium.md` #3)
- `.github/workflows/dinoreader-ios-sim.yml:1306` `book_database_probe` without `release_spans` builds Debug, where the probe is compiled out, yet the step still runs and fails the run (`reviews/s789a-tooling-medium.md` #1)
- `.github/workflows/dinoreader-ios-sim.yml:1305` the probe step runs after the crash-report collection, so a native crash during the probe's launch loses its report (`reviews/s789a-tooling-medium.md` #2)

#### Not yet verified (part A)

- [phone] The database on a real iPhone, in the TestFlight build of the first part that uses the database in the app (the probe is in no TestFlight build).

## Built (part C, batch 1, 2027-01-01, cloud)

- **Design.** `Books/BookList.cs` (pure .NET, linked into the tests) is the one owner of the list on the phone. `StoreClient` holds one (`_books`); `_listed`, `_savedList` (`SavedListMemory`), `SavedNow`, the file save and `KnownListing.Pick` are gone. `ListedItem`, `HasKnownListing`, `ListReadyNow` and `ListStillToRead` keep their signatures and answer from the rows the owner has already read off the UI thread (never a query, never a wait: before the first load ends `ListedItem` is null and `ListReadyNow` false, as the shelf already expects since Slice 801). The view is replaced only by what the database gives back right after a write, so memory and file cannot disagree.
- **C1.** Layout number 2 in `BookDatabase.cs`: every `StoreItem` field has its own column or row (`Core/BookItemMap.cs` maps both ways; `BookRow` got trailing optional members so part A's tests still compile): the book's title, credits, author, format, version and list place in `book`; title, description, credits and paperback link per language in `book_text`; authors, themes, tags and unlocking products in `book_link` (with their order); each writer's name per language in `book_author_name`; cover, book, high-res, quick, preview, and sound and preview sound per language in `book_file` (address, size, version, reader format and the older formats it also reads). Date columns are kept; a file read from `/api/stories` carries `BookFileRow.NoDate` (the epoch) and the list state `asOf` is the epoch (no server time exists yet: part D). No text blob of the answer or of a book. `BookListTests.Full()` sets every `StoreItem` field (a test fails while one is unset) and the round trip compares them all.
- **C3.** One `Write` (whole list replaced) in one transaction, read back and counted; an empty or over-the-cap answer returns `ListChange.None` and leaves the old list in the file and in view; a book the server no longer lists leaves the database (the family's own copy on the phone is untouched). A write that fails keeps the old rows in the file, counts one store fallback and holds the answer of the server in memory for the shop.
- **C4.** `StoreClient.ShelfIndex.cs` is now `StoreClient.ListStart.cs` (the wait for the first layout and the start of the load; `FirstLayoutGate` stays, the sweep and the start price read still wait on it). `SavedListMemory` and its tests are deleted. At the first load `BookList` moves `store-listing.json` into the database once (write in one transaction, check the count, only then delete), never over a list the database already holds; an unreadable file is deleted and counted as before (`SavedListFailed`); `store-shelf.json` is deleted. A screen that asks during the move waits for it (`GetAsync` is one shared task). The Debug test store (`DINO_TEST_BOOKS`) goes through `BookList.Hold` and never reaches the database; `HideListing` is unchanged.
- **Where each thing on the Replaces line went.** The list offline and while the server does not answer: the database (`ListedItem`, `SavedListAsync`). An empty or unreadable answer never replaces a good list: `ReplaceAsync` (C3). Which sound a book should have offline: the `Sound` rows of `book_file`, read back as `StoreItem.Audio`. The shelf drawn before the full list is read and "New" / the lock mark: already gone with Slice 805 (nothing brought back). The Debug test store and the no-list hook: as before (C4). The shelf keeps its place while books arrive: untouched code (`GalleryPage`); no screen code changed.
- **Three open findings of part A.** A changes-only write into a list with no state: `Write` now returns false and a test asserts it. `Reset` with live connections: a read-write lock in a state shared by every instance on the path makes `Reset` wait for the calls in flight, and a file the system will not delete is not thrown (`Reset` returns false; a database that still cannot be made throws `IOException`, which `BookList` counts and survives). The check-then-create race: the lock and the "ready" flag are shared by path, not by instance. A broken, locked or full database is caught in `BookList` (counted as a store fallback, the server's list is held in memory), never thrown into the app.
- **Tests** (`BookListTests`, 24, on real SQLite files; `BookDatabaseTests` changed in two places): every field survives a write and a read in a new owner; the list keeps its own order; empty, over-cap, half-finished (stopped before commit) and unmakable database; changed, removed and moved books reported; the same id twice; one read for eight callers; two readers during a write; 200 books and an identical second read changes nothing; search, filters, author names and the language fallback give the same results from the rows as from the parsed list; the fixture is never written; the one-time move (good file with order, callers during the move, three unreadable files, no file, crash between write and delete, a list already there, a live read during the move, a damaged file of another layout). Deleted with their code: `SavedListMemoryTests` (what they guarded: one read for many callers, a save wins over a load begun earlier, a failed load is told and not kept, the later entry of one id keeps the earlier place: all in `BookListTests`), the three `KnownListing.Pick` tests (the database is the only source now). `ShelfBooksTests`, `FirstLayoutGateTests` and `BookDoorWiringTests` read the new file and member names.
- **Log lines** (Debug, `TestHookLog`): `[BookDatabase] first open ms=<n> first read ms=<n> books=<n>`, `[BookDatabase] write rows=<n> changed=<n> removed=<n> ms=<n>`, `[StoreList] source=database|moved file|live|live held books=<n>`. The StartupMarks `SavedList.LoadBegin` (at the start of the load) and `SavedList.LoadEnd` (when the first open line is written) stay; `SavedList.MainThreadWaited` is gone, as nothing waits on the main thread now. No script in this repo reads these marks by name.
- **Phone check.** `tools/phone/checks/paid-shelf-kept-owned.ps1` read book ids from `files/store-listing.json`; it now copies `files/books.db` and `files/books.db-wal` off the phone and reads the id from the copies with `node:sqlite`. It passed on the S21.
- Analytics: none new. Migrations: none.
- **Builds.** Batch 1 could not build the MAUI app in the cloud (`StoreClient.cs` and `StoreClient.ListStart.cs` were read line by line); the PC later built and ran the Windows, Android and iOS heads. The pure parts (`BookList`, `BookDatabase`, `BookItemMap`) are built and tested.
- **Batch 2** built C2's per-screen column queries and the redraw of changed books (see C2).
- **Batch 3** repaired stale checks and flows: the book id lookup in `paid-shelf-kept-owned.ps1` and the "More by" heading in `store-book-page.yaml`. After it, `dino-store-story-language.yaml` was repaired to scroll to the "Just arrived" row.

#### Device checks (part C)

- S21: `kept-free-books` PASS, `book-update` measured (cold-start apply 347 ms), `paid-shelf-kept-owned` PASS (13 s, after the check's own repair).
- Android emulator: PASS `store-search`, `store-rows-filters`, `closed-book-offline`, `store-locked-shelf-buy`, `shelf-new-books`, `store-tags`, `store-preview`; after repairing two stale flows also `store-book-page` (114.6 s) and `dino-store-story-language` (229.8 s), on build 96597fe713b0.
- Offline start after an update: PASS, old Debug build 8c0e1f7a64de updated in place with no network, log `source=moved file books=33`, shelf, shop and books there. The old build was a recent Debug build of main, not the released 1.152.10.
- iPhone simulator: PASS `ios-store-locked-shelf-buy` (run 53230132599), `ios-store-search` (run 53233349819).
- Windows VM: PASS `dino-launch`, `dino-onboarding-keys`, `dino-onboarding`, `dino-store-search`, `dino-book-page`, `dino-store-rows-filters`; on build 96597fe713b0 also `dino-store-author`, `dino-open-book`, `dino-reorder`, `dino-store`.
- Failing before this slice too, not caused by it: `after-onboarding-shelf-store` (Android; same failure on the build without this part; its flow marks its only shelf book as paid) and `ios-shelf-new-books` (run 53233331416; it has not passed in any of its 10 runs on any branch).

#### From review (part C)

One high review (`reviews/s789c-high.md`): 1 important finding, fixed (`_liveListingRead` was set before the live list was in view: now after `ReplaceAsync`, with a source-order test). One medium check (`reviews/s789c-medium.md`): 0 important findings. Checks on Linux: all Dino and shared C# groups pass; the pwsh self-tests and `shared-windows-tests` fail here for host reasons (`Start-Process -WindowStyle`, no `ANDROID_HOME`, `EnableWindowsTargeting`), the same kind as the known Linux failures, not compared with the start head.

Later reviews: a second high review over batch 2 (`reviews/s789c-high-2.md`): 1 important finding (search and author pages lost the shop's free-first order), fixed, and the fix checked by a medium pass (`reviews/s789c-medium-2.md`): 0 important. A medium pass over batch 3 (`reviews/s789c-medium-3.md`): 0 important. A medium pass over the flow fix and the merge of main (`reviews/s789c-medium-4.md`): 0 important, 1 small. The small findings of all four are listed below, not fixed.

review read: `reviews/s789c-high.md` findings 6/6 "filled its list first and set the flag after"
review read: `reviews/s789c-medium.md` findings 2/2 "overstates"
review read: `reviews/s789c-high-2.md` findings 6/6 "Search, author picker and author pages lose the shop's free-first order"
review read: `reviews/s789c-medium-2.md` findings 3/3 "TextsInShopOrder orders a second time with a SoldHere read"
review read: `reviews/s789c-medium-3.md` findings 5/5 "The lookup hides why node failed"
review read: `reviews/s789c-medium-4.md` findings 1/1 "the iOS twin still asserts"

#### Small review findings (not fixed)

- (fixed in batch 2) `BookList.cs` when the database fails at the first load the old `store-listing.json` is not held in memory, so an offline phone with a failing database shows an empty shop (`reviews/s789c-high.md` #2)
- (fixed in batch 2) `BookList.cs` a failed first load is not remembered: every ask repeats it and counts `StoreFailed` again (#3)
- (fixed in batch 2) `BookList.cs` `ReplaceAsync` rewrites every row on each ask even when nothing changed, and the returned `ListChange` is not used by a screen yet (#4)
- (fixed in batch 3) `tools/phone/checks/paid-shelf-kept-owned.ps1` the byte search for a book id is fragile and the check was not run (`reviews/s789c-high.md` #5)
- (fixed in batch 2) `BookList.cs` `WriteAndReadBack` is 34 lines, over the 3 to 30 rule (#6)
- (fixed in batch 2) `StoreClient.cs:508` the comment on the flag overstates: it is also set when the answer is refused as empty (`reviews/s789c-medium.md` #1)
- (fixed in batch 2) `BookListTests.cs` the order test matches the comment text and a variable name (`reviews/s789c-medium.md` #2)
- 14 open lines, moved to docs/plan/small-findings.md

#### Not yet verified (part C)

- [phone] The update from the released build itself (1.152.10) to this one on a real phone, offline.
- [session] `dino-book-database` in the Windows VM (needs a probe build).
- [phone] The S21 and iPhone simulator checks ran before the last merge of main, whose app changes are in other screens.

## Built (part B, batch 1, 2027-01-02, cloud)

- **Built:** `worker/books-api.ts` (routes, parameters, the list, the file addresses), `worker/book-dates.ts` (the file dates per reader schema), `worker/book-changes.ts` (the date of a change for every reader, used by each writer), the tables `book_changes` and `book_file_dates` in `worker/schema/books.sql` (new tables only), `entryForReaders`, `entryReadBy`, `listForReader` and `readersPlanFor` exported from `worker/stories.ts` (no change to what `/api/stories` answers), the route names in `worker/api-timing.ts`, the wiring in `worker/index.ts` and both wrangler configs (`/api/books`, `/api/books/*` and their `/dino` twins), the paragraph in `worker/CLAUDE.md`.
- **Answer shape.** `{ asOf, total, books: [...] }`. A book: `id`, `originalLanguage`, `titles`, `descriptions`, `credits` (only the asked languages, the original and English), `authorLine`, `authors` (`name`, and `names` in the same languages), `ageMin`, `ageMax`, `pages`, `minutes`, `themes`, `tags` (no `New`), `access`, `productId`, `unlockedBy`, `printProductId`, `priceGroup`, `priceProductId`, `addedAt`, `addedOn`, `format`, `paperbacks`, `soundLanguages` (which languages have sound), and `files`: `cover`, `book`, `bookHd`, `bookQuick`, `preview` (each `date`, `size` and `format` where known), `inside` (a date each), `sound` and `previewSound` per asked language. A removed book in the changes is `{ id, removed: true }`. No file has a version.
- **Every field of `StoreItem` (B1).** In the answer: `Id`, `Title` and `Titles` (`titles`), `Language` (`originalLanguage`), `SchemaVersion` (`format`), `PageCount`, `Minutes`, `Credits` and `CreditsByLanguage` (`credits`), `AgeMin`, `AgeMax`, `Author` (`authorLine`), `Authors` and `AuthorTranslations` (`authors`), `Audio` (`files.sound`: date, size, format), `Tags`, `Sale` (`access`), `ProductId`, `UnlockedBy`, `PriceGroup`, `PriceProductId`, `AddedAt`, `Blurbs` (`descriptions`), `Themes`, `PreviewUrl` and `PreviewAudio` (`files.preview`, `files.previewSound`), `Paperbacks`, `Bytes`, `HdBytes`, `QuickBytes` (`files.book.size`, `bookHd.size`, `bookQuick.size`), `CoverUrl` (`files.cover`), `HdDownloadUrl`, `QuickDownloadUrl`, `DownloadUrl` (addresses the app builds from the id and `schema`: `/api/books/<id>/file`, and `?size=hd|quick`). **Not needed, and why:** `Version` (decision 5: the phone never knows a file's version; a date says when a file is different), `ListedBytes` (set by the app itself, Slice 474 item 1, not read from the list), `InsideUrls` (made from the id on the phone, Decision 9 of Slice 648; `files.inside` gives their dates), the list's `printProductId` (kept in the answer for the print app; `StoreItem` has no field), `listenUrl` and `listenSeconds` (smart speakers only), and the top-level `writerNames` (no code in the app reads it). The list's `added` is sent as `addedOn`; it is what dates an old book with no `addedAt`.
- **Dates (B2).** `book_changes` (book, reader schema, time; schema 0 = every reader) and `book_file_dates` (book, reader schema, file kind, language, signature, size, format, time; the time moves only when the signature, size or format differs). The cover's own marker is its etag (else upload time, else size) read with one `head` per cover in each hourly update. A book's last change for a request is the newest of its row in `books`, its row for every reader and its row for the request's schema, so a book with no row is still dated and listed. Writers: the book update and a removal (`reconcileChanges` from `books.updated_at`, the time the bucket read began; `deriveDates` for the files of every schema the minimums still allow), the daily tags (`saveStoreTags` dates the books whose saved tag changed), the author names (`tools/dino/authors/author-names.mjs`) and the paperbacks (`tools/dino/paperbacks/paperbacks.mjs`, a writer of the list the slice line did not name). One test per writer in `worker/book-dates.test.mjs`, `tools/dino/authors/author-names.test.mjs` and `tools/dino/paperbacks/paperbacks.test.mjs`. **Other writers of the book tables, searched in `worker/`, `tools/`, `.github/` (every `INSERT`, `UPDATE`, `DELETE` of `books`, `book_*`, `authors`, `author_names`, `paperbacks`, `products`, `product_books`):** only the ones above, `worker/book-tables.ts` (the book update) and `worker/book-sync.ts` (editions); the search found no statement that writes these tables in `.github/` or any other script. Writers outside the Touches line that were changed: `worker/store-tags.ts` (added to the line), `tools/dino/authors/author-names.mjs` and `tools/dino/paperbacks/paperbacks.mjs` (both added). A date write never fails a book write: it is a separate step and a missing table is one log line.
- **Files (B3, B4).** Each file address answers `307` to the versioned address of the file the schema can read, with `Cache-Control: no-store` and `X-Dino-Copy`; `/api/stories/...` does the paid proof, resuming and the CDN as before. The cover, inside-picture and preview addresses also carry the file's own marker (`&m=`, from the review). No book is named by `/api/books/<id>` alone (404). A book the schema cannot read is `404`.
- **Tests:** `worker/books-api.test.mjs` (17 tests: every wrong parameter, the page shape, order, asked languages, parallel pages, the changes, a removed book, the 5 minutes with and without, books that predate the date tables, 503, HEAD, needsNewerApp, each file address, 404 and 400, B4 with a changed file and two schemas in turn, the paid proof and the CDN through the story routes, `/api/stories` unchanged, the replaced cover of the review), `worker/book-dates.test.mjs` (10), plus the changed `book-sync`, `book-tables`, `api-timing`, `downloads` tests and the two tools' tests. All these passed on the cloud; `npm run typecheck` passed. The cloud also reported 25 `tools-node` failures in 4 files this change does not touch, and blamed its machine (no `content/dino` folder, run as root); the same group passed on the PC on the same commit.
- **Test results on the PC, at fb04f6db6:** `test-map.mjs run` passed `dino-file-readers`, `dino-tests-1`, `dino-tests-3`, `tools-node` and `worker-node`; typecheck passed. `dino-tests-2` has **no pass**: it reached the 600 s limit twice, with no failing test shown in the log. GitHub's `suite` job of `dinoreader.yml` runs that group after the push; its result is not known yet. The same group took 556 s on the PC on another branch the same night (`reviews/dino-songs-tests.json`), so it is close to the limit there without this change too; the cause of the slowness was not looked into.
- **Device checks:** none run for part B. It changes no app file and no app code calls the new addresses yet; part D is the first caller.
- Analytics: none in this part (`book_list_sync` is part D). B6: the routes are named in `api_requests` (`books`, `books_cover`, `books_file`, `books_sound`, `books_preview`, `books_preview_sound`, `books_inside`), and a file's row carries `schema`, `book`, `language` and `copy`.
- Nothing in C# was changed. `worker/store-tags.ts` is also read by C# tests (`dino-tests-*` groups), which the cloud cannot run; see the PC results above.

*Changed while building (part B):* B1 asks for each file's date, size and reader format; the answer gives size and format only where the listing holds them. The cover has a date alone, as has each inside picture; the preview and the preview sounds have no size.

#### From review (part B)

One high review (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`, code at a359592f7, 8 findings): 1 important, fixed in 3ef8e16d5; 7 small, not fixed.

- Fixed important #1 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): the cover, inside and preview addresses now carry the file's own marker (`&m=<etag or size>`), so a file replaced at the same version is another address and the story routes' one-hour cache cannot give the old bytes under the new date (`worker/books-api.ts` `replaceableMarker`; test "review finding 1" in `worker/books-api.test.mjs`).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "no allowed app asks for it (an app below the minimum is forced to update)". Small, and the review triage rule sends only important findings to the fixer.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "needs the isolate to stop in the gap; no wrong data otherwise". Small, so the triage rule leaves it for the small-findings list.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "The slice lists this as not yet verified." Small; the run on the real D1 stays an open check below.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "so nothing shipped reaches it". Small, so the triage rule leaves it for the small-findings list.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "A first sync of 300 books is 3 such reads". Marked small: a matter of server cost, which the triage rule does not send to the fixer.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "so no shipped caller sends such a value". Small, so the triage rule leaves it for the small-findings list.
- Skipped #8 (`D:/ReadTheStupidText-worktrees/reviews/s789b-high.md`): "so the order is the same today". Small, so the triage rule leaves it for the small-findings list.

Second review (medium, the fix only, `D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md`, at 3ef8e16d5): 0 important, 3 small, not fixed.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md`): "so nothing is wrong now; no shipped caller reaches a failure". A gap in the tests alone, marked small, so no second fix round was opened for it.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md`): "so no real bucket reaches it". Small, so the triage rule leaves it for the small-findings list.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md`): "so the cost is small". Accepted as the price of the fix to the first review's important finding.

review read: `D:/ReadTheStupidText-worktrees/reviews/s789b-high.md` findings 8/8 "a cache may answer with an earlier file"
review read: `D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md` findings 3/3 "The new test proves only the size branch"

#### Small review findings (not fixed)

- `worker/books-api.ts:150` a reader schema the minimums no longer allow has no file dates, so each file of such a request falls back to the book's own date (only apps below the minimum ask) (`reviews/s789b-high.md` #2)
- `worker/store-tags.ts:112` the tag save and its date stamp are two steps: if the isolate stops between them the tag change is never dated (`reviews/s789b-high.md` #3)
- `tools/dino/authors/author-names.mjs:88` the data write and its stamp are two statements in one `wrangler d1 execute --command`, also in `tools/dino/paperbacks/paperbacks.mjs` (`reviews/s789b-high.md` #4)
- `worker/book-dates.ts:52` inside pictures and the preview are dated by the book version only, though the story routes' comments say they may be replaced at the same version (the address now carries their marker, the date does not) (`reviews/s789b-high.md` #5)
- `worker/books-api.ts:254` every list page re-reads all tables, the reader plan from R2 and all date rows (`reviews/s789b-high.md` #6)
- `worker/books-api.ts:84` `modified-after=2027-02-30T00:00:00Z` is accepted and moved to 2 March instead of a 400 (`reviews/s789b-high.md` #7)
- `worker/books-api.ts:229` the order uses `localeCompare`, and "New" is a magic string (`reviews/s789b-high.md` #8)
- `worker/books-api.test.mjs:249` the "review finding 1" test proves only the size branch and the cover and inside keys; the etag branch, the preview key, a throwing `head` and the stripping are untested, because the fake `head` returns `{ size }` only (`reviews/s789b-medium.md` #1)
- `worker/books-api.ts:329` `??` keeps an empty etag, so no marker is added (R2 never gives one) (`reviews/s789b-medium.md` #2)
- `worker/books-api.ts:329` each cover, inside or preview redirect now costs one extra `head`, and a failed `head` is silent; the answer is never wrong (`reviews/s789b-medium.md` #3)

#### Not yet verified (part B)

- [session] The live server: `/api/books?schema=4&language=en` answers, under 30 KB for today's books before compression, and the date tables exist after the deploy (the deploy applies `worker/schema/books.sql` only when the build variable `D1_SCHEMA_GATE=1` is set, `docs/DEPLOYING.md`).
- [session] One real Workers D1 run of the date statements (`json_each` with `ON CONFLICT` in `worker/book-dates.ts`): tested on SQLite only. After the first hourly update the log line `book sync: ... file dates written` shows a number and `book_file_dates` holds rows for schemas 1 to 4.
- [phone] A paid book's download keeps the `X-Purchase-Proof` header across the 307 on each platform's HTTP stack (Android, iPhone, Windows): proven on the server side only. It is checked in part D, which is the first code to call the addresses.
- [session] `wrangler d1 execute --command "a; b"` with two statements (`tools/dino/authors/author-names.mjs`, `tools/dino/paperbacks/paperbacks.mjs`): each tool's SQL is now two statements in one call, tested on SQLite only.
- [session] The test group `dino-tests-2` has no pass on fb04f6db6 (600 s limit reached twice on the PC): read the result of GitHub's `suite` job of `dinoreader.yml` after the push.

## Review (part B)

- `D:/ReadTheStupidText-worktrees/reviews/s789b-high.md` (code at a359592f7): 1 important, fixed in 3ef8e16d5; 7 small, listed and not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/s789b-medium.md` (the fix, at 3ef8e16d5): 0 important; 3 small, listed and not fixed.

## Verification

- The picked checks of each part, and device checks on the S21, the Android emulator, the iPhone simulator and the Windows VM.
- Offline start after an update from the last released version: the shelf, the shop and the books are all there.
- Update from the last released version with books on the phone: no book or sound that is already current downloads again (read from the server's requests).
- Change one test book: its cover, text or sound alone reaches a phone that has it, and the read sends one book.
- Live after the release: `/api/books` with one language is under 30 KB for today's books before compression, and `book_list_sync` shows real phones reading only changes.
