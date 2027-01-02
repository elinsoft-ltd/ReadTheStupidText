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
**Touches, part B:** `worker/books-api.ts` (new) (over 20 lines), `worker/books-api.test.mjs` (new) (over 20 lines), `worker/schema/books.sql` (over 20 lines), `worker/book-tables.ts` (over 20 lines), `worker/book-tables.test.mjs` (over 20 lines), `worker/book-sync.ts` (over 20 lines), `worker/book-sync.test.mjs` (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/api-timing.ts` (under 20 lines), `worker/api-timing.test.mjs` (under 20 lines), `wrangler*.jsonc` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [ ] **B1.** `GET /api/books` with `schema` (Slice 806), `language`, `limit` (100 at most), `skip` and `modified-after`. The answer: `asOf`, `total` and the books. A book: id, original language, titles, descriptions and credits in the asked languages, authors and their names, ages, pages, minutes, themes, tags, free or paid, the product fields the app reads today, date added, the languages that have sound, and per file its date, size and reader format. A wrong value is a 400. Read every field of `StoreItem` first: each is in the new answer, or listed here as not needed, with why.
- [ ] **B2.** The dates. A new table holds one row per file of a book (cover; book file in its three picture sizes; preview; sound and preview sound per language) and reader schema still allowed, with the UTC time it last changed for that schema (Slice 806), and one row per book and schema with the time anything the list shows last changed. Every writer sets it: the book update, the daily tags, the author names, a removal. One test per writer.
- [ ] **B3.** `GET /api/books/{id}/cover`, `/file` (with `size`, as today), `/sound?language=`, `/preview`, `/preview-sound?language=` and the pictures from inside the book, each with `schema`: always the newest that schema can read (Slice 806), no version in the address. A book it cannot read at all is in the list with `needsNewerApp` and no files. They use today's code: the proof for a paid book, resuming a download, and the CDN for free files (Slice 570), by sending the phone on to the current file.
- [ ] **B4.** No old copy on the way: the new file addresses answer so that no cache, ours or the phone's, gives an earlier file after a change, or another schema's file. Tested by changing a file and asking again, and by asking with two schemas in turn.
- [ ] **B5.** Tests: pages asked at once give every book exactly once; a removed book is in the changes; a book saved by an update that began before `asOf` is found with the 5 minutes and missed without them; every time ends in `Z`; `/api/stories` gives exactly what it gave before.
- [ ] **B6.** The routes get their own names in `api_requests`.

**C. The app reads everything from the database**

*In progress (claimed).*
**Touches, part C:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfListIndex.cs` (over 20 lines), `src/Dino/DinoReader.Core/SavedListMemory.cs` (over 20 lines), `src/Dino/DinoReader.Core/KnownListing.cs` (over 20 lines), `src/Dino/DinoReader.Core/FirstLayoutGate.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.*.cs` (over 20 lines), `src/Dino/DinoReader.App/Books/BookDatabase.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (under 20 lines), `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/KnownListingTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SavedListMemoryTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfListIndexTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfIndexSourceTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/FirstLayoutGateTests.cs` (over 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/BookRow.cs` (over 20 lines), `src/Dino/DinoReader.Core/BookItemMap.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Books/BookList.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/StoreClient.ListStart.cs` (renamed from `StoreClient.ShelfIndex.cs`) (over 20 lines), `tests/Dino/DinoReader.Tests/BookDatabaseTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookListTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ShelfBooksTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreListRunTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookDoorWiringTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (under 20 lines), `tools/phone/checks/paid-shelf-kept-owned.ps1` (under 20 lines), `.maestro/dino/store-book-page.yaml` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
<!-- CLOUD TOUCHES (part C, batch 1): BookRow.cs, BookItemMap.cs, BookList.cs, StoreClient.ListStart.cs, BookDatabaseTests.cs, BookListTests.cs, ShelfBooksTests.cs, StoreListRunTests.cs, BookDoorWiringTests.cs, DinoReader.Tests.csproj, paid-shelf-kept-owned.ps1: all checked free with cloud-touches.mjs; they hold the database rows of every list field, the one owner of the list, and the tests and the phone check that read the old file -->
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
  - Not seen running: the app was not built for a device here. C5 measures it.
- [x] **C3.** One transaction per read. An empty, broken or half-received answer leaves the old list.
- [x] **C4.** `store-listing.json`, whatever Slice 805 left of `store-shelf.json`, and the code around them go (`ShelfListIndex`, `StoreClient.ShelfIndex`, `SavedListMemory`, and `FirstLayoutGate` where nothing else needs it). After an app update the old file is read once into the database, so a family that is offline that day still sees its shelf. Then both files are deleted. The Debug test store and the hooks work as before.
- [ ] **C5.** Measure on the S21 with the script of Slice 775 C1e, 23 and 200 books: the shelf is drawn no later than in that slice's last table (2311 and 2322 ms). (PC lock)

**D. The app uses the books API and file dates**
**Touches, part D:** `src/Dino/DinoReader.App/Books/BookListSync.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/BookListPlan.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/BookListPlanTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), `src/Dino/DinoReader.App/StagedBookUpdates.cs` (over 20 lines), `src/Dino/DinoReader.App/HighResUpgradeRunner.cs` (over 20 lines), `src/Dino/DinoReader.App/HighResUpgrades.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/PreviewStore.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/BackupPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** B (calls its addresses), C (writes to the database its screens read)

- [ ] **D1.** When the app opens, the shelf shows from the database and one read runs behind it. The first time it reads every page; after that it asks for changes, as in decision 12. The other places that ask for the list today share that one read. A first start with no list shows the loading state, with today's tries and Cancel (Slice 754).
- [ ] **D2.** Covers are fetched when their date differs.
- [ ] **D3.** The book file and sound are fetched when their dates differ, only for books on the phone and languages the family uses. Kept: text and sound are swapped so they always fit each other, a file with an unreadable format is not fetched, downloads resume, a failed sound is tried again each hour, and the picture sizes.
- [ ] **D4.** **No family downloads its books again after the app update.** Once, the app reads `/api/stories`, compares the versions of the books and sounds it holds, and marks the equal ones as up to date with the list's dates. The others download as an ordinary update. After that it never calls `/api/stories`.
- [ ] **D5.** `book_list_sync`, with a test that it fires with its fields.
- [ ] **D6.** Tests: the 5 minutes are taken off the server's time; a phone clock a day wrong changes nothing; the same book twice changes nothing; a removed book goes; a changed sound of a book that is not on the phone downloads nothing; an added language; D4 with equal, older and missing versions.

**E. Windows asks for the list compressed**

*In progress: part E built 2026-12-31, merged as PR #2923 (7c4e3f2e1), not yet verified by Windows VM `dino-store`, the two Android flows or the released app. Parts A to D are open.*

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
- **Phone check.** `tools/phone/checks/paid-shelf-kept-owned.ps1` read book ids from `files/store-listing.json`; it now copies `files/books.db` and its `-wal` file off the phone and finds `<id>en<title>` in the bytes. Not run here.
- Analytics: none new. Migrations: none.
- **Not built here** (the MAUI app, Windows, Android and iOS heads cannot be built in this session): `StoreClient.cs` and `StoreClient.ListStart.cs` (read line by line; everything else they use is unchanged), the phone check script. The pure parts (`BookList`, `BookDatabase`, `BookItemMap`) are built and tested.
- C2's per-screen column queries were built in batch 2 (see C2). C5 is a phone measurement and stays open.

#### From review (part C)

One high review (`reviews/s789c-high.md`): 1 important finding, fixed (`_liveListingRead` was set before the live list was in view: now after `ReplaceAsync`, with a source-order test). One medium check (`reviews/s789c-medium.md`): 0 important findings. Checks on Linux: all Dino and shared C# groups pass; the pwsh self-tests and `shared-windows-tests` fail here for host reasons (`Start-Process -WindowStyle`, no `ANDROID_HOME`, `EnableWindowsTargeting`), the same kind as the known Linux failures, not compared with the start head.

review read: `reviews/s789c-high.md` findings 6/6 "set before the live list was in view"
review read: `reviews/s789c-medium.md` findings 2/2 "overstates"

#### Small review findings (not fixed)

- (fixed in batch 2) `BookList.cs` when the database fails at the first load the old `store-listing.json` is not held in memory, so an offline phone with a failing database shows an empty shop (`reviews/s789c-high.md` #2)
- (fixed in batch 2) `BookList.cs` a failed first load is not remembered: every ask repeats it and counts `StoreFailed` again (#3)
- (fixed in batch 2) `BookList.cs` `ReplaceAsync` rewrites every row on each ask even when nothing changed, and the returned `ListChange` is not used by a screen yet (#4)
- `tools/phone/checks/paid-shelf-kept-owned.ps1` the byte search for a book id is fragile and the check was not run (#5)
- (fixed in batch 2) `BookList.cs` `WriteAndReadBack` is 34 lines, over the 3 to 30 rule (#6)
- (fixed in batch 2) `StoreClient.cs:508` the comment on the flag overstates: it is also set when the answer is refused as empty (`reviews/s789c-medium.md` #1)
- (fixed in batch 2) `BookListTests.cs` the order test matches the comment text and a variable name (`reviews/s789c-medium.md` #2)

## Verification

- The picked checks of each part, and device checks on the S21, the Android emulator, the iPhone simulator and the Windows VM.
- Offline start after an update from the last released version: the shelf, the shop and the books are all there.
- Update from the last released version with books on the phone: no book or sound that is already current downloads again (read from the server's requests).
- Change one test book: its cover, text or sound alone reaches a phone that has it, and the read sends one book.
- Live after the release: `/api/books` with one language is under 30 KB for today's books before compression, and `book_list_sync` shows real phones reading only changes.
