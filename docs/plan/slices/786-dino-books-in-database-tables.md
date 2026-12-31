### Slice 786 — Dino: the books live in database tables, the list answers at once, and the server's times reach Ninjalog

**Product:** Dino

*Checked 2026-12-31 about 12:10 UTC (plan cleanup): keep open for part D only (D1, D2). Items read: A1-A5, B1-B5, C1-C5, D1, D2, E1-E5, F1, F2, G1; the Not yet verified lines of parts A, B, C and E and the known fault of part E. Not re-read live: the ticked code of A1-A5, B1-B4, C1-C5, E1-E5, F1, F2, G1 (their merged PRs stand), and the Not yet verified lines of parts F and G. A, B, C, E, F, G are merged, and the Worker holding B, C and E is deployed (Workers Builds of `main` succeeded at 925cc01ae, 08:23 UTC). Part D has no branch, PR, merge or worktree; the Ninjalog dashboard could not be read, so whether the stopped run changed anything on it is not known. Seen live: the four free books list their `productId`; `dinoreader/book-list/list-v1.json` exists (308,707 bytes); the tables list 23 books, last update 12:07 UTC, result `done`; `dino-store.yml` run 52885498657 made the keyed update call with success; `product_prices` holds 0 rows and `dino-book-prices.yml` has never run (a run is due).*

*Planned (2026-12-30; 7 parts, refined with the owner the same day). Database design approved by the owner 2026-12-30: "ok, the design looks good". Order: A, B, C, D; E after A; F and G wait for nothing. Owner, 2026-12-30: "this is prioroty 8" and "Slice 786 is priority 8": the night run's priority, set to 8 of 10 in `night-priorities.json`, so its parts go before every slice at the default 5.*

Owner, 2026-12-30:

- "the lost of books and every details about them should be synced to database tables. I want a proper database design in 2nf form with proper indexes. books, authors, age range, price, tags, etc. they should all be in proper tables and they should be indexed based on needs. give the db design to me before you implement it. it is enough to update them every 1 hour if the books change."
- "I have only twenty-something books, so with description and everything, I'm still shocked that it might take more than a few milliseconds to build the list."
- On the logs: "if I have timeouts or anything else like this, it should show up there."

Follows [Slice 754](754-dino-shop-always-shows-books-prices-and-buy.md) part A, which ended the crashes and made a list under 5 minutes old instant.

**Untried:** how long one D1 read takes from far away, and whether a batch of reads in a D1 session is answered by a near read copy (A1); whether the build's Cloudflare key in GitHub may write to D1 (E1); what Google Play and Microsoft give per country (E1), and whether Apple keeps the normal price while an offer runs (E1); whether the Worker is told when a phone hangs up before the answer (C3)

**Analytics:** no new app event. New Ninjalog index `api_requests`, written by the Worker, one row per answered request (part C): how fast is the server, where, did it have the list ready, did it fail, did the phone hang up. New Ninjalog index `book_sync`, one row per run of the book update (part C): did it run, what did it change. Agreed with the owner 2026-12-30 ("4- agree"): only real customers count; a new app version says whether it is a test build (part F), an older one is `unknown`, shown apart, and never sets off a speed alert

**Migrations:** `worker/schema/books.sql`, new tables only, in `dino-stats`. The deploy applies every file of `worker/schema/` before the Worker, on each deploy (`D1_SCHEMA_GATE` read live 2026-12-30: 1), so the file must run any number of times. It never alters a table: a column added later needs its own step by hand first (docs/DEPLOYING.md)

**Overlaps:** Slice 775 part B reads the prices of part E here, and its part E the `paperbacks` table; Slice 776 part A reads `author_names`. Those slices say so and wait for the part they need.

## Found (2026-12-30)

**The list is not in a database, so there is no index to miss.** It is worked out from file names in the R2 bucket each time (`worker/stories.ts`, `readEntries`). One build for 23 books:

| Step | Work | One after another |
| --- | --- | --- |
| List every file under `dinoreader/stories/` | 6,329 names, 1,000 a page | 7 calls: each page needs the cursor of the page before |
| Read each book's `meta.json` | 23 files, 282 KB in all | about 4 rounds |
| Read the store tags (D1) | 1 small query | beside the two above |

- The code asks for 24 `meta.json` at a time (`META_READ_CONCURRENCY`), but Cloudflare lets one request wait for 6 answers at once, R2 `get` and `list` included (<https://developers.cloudflare.com/workers/platform/limits/>, read 2026-12-30).
- So about 11 waits in a row on a bucket in Western Europe (`WEUR`). The processor is busy about 0.14 s of it (two requests read). The rest is waiting on R2. The split between the 7 pages and the 4 rounds is worked out from the code, not timed.
- **It grows with files, not books.** 5,358 of the files carry a version, and 3,870 of those (72%) are versions older than the newest of their kind. Each language and each republished book adds more.

**Cloudflare Workers Logs**, `GET /api/stories`, 26 Dec 03:38 to 30 Dec 22:10 UTC, without GB, emulators, build machines and data centres (small numbers; the logs cannot tell every tester from a customer):

- 325 good answers. 198 (61%) found no list finished in that Cloudflare location in the 5 minutes before. In the 3 days before Slice 754 it was 107 of 167 (64%): traffic is too thin for a 5 minute copy per location.
- Time of those 198 at the median: FR 1.8 s, DE 1.6 s, DK 1.3 s, US 4.6 s, PK 6.1 s, AU 7.3 s, SG 7.5 s. Slowest 11.8 s.
- 24 requests in 6 visits ended with the phone gone before the answer, after up to 6.3 s. Gave up or closed the app: not known.
- No 5xx since the deploy. No answer took near the app's 45 s limit, so the `store:store_timeout` rows are not explained by this.
- `wallTimeMs` also counts work done after the answer, so it overstates requests that were served from a copy. Only the 61% that waited for a build are quoted above.

**Second check, against the code and the live list (2026-12-30, origin/main f98db61b7):**

- **The publish job proves a book is live within about 2 minutes** (`publish-store-books.mjs --verify`, 7 tries, 20 s apart), and `--preview-behind` and `--live-state` decide from the live list too. A list up to 2 hours behind would fail every publish.
- **A single book's sale is not counted today.** `worker/store-notifications/books.ts` reads at most 5 pages of 1,000 file names and then throws; the folder holds 6,329. The store gets a 503 and tries again. The buyer is not affected. Not seen yet: the only two sale rows of the last 40 days are Dino Plus, which needs no book (part G).
- **What the list sends that the first design had no place for:** `added`, which is another day than `addedAt` for 5 of the 23 books (now `books.added_on`).
- **Rules of today's list:** `titles` and `creditsByLanguage` never hold the original language, `blurbs` does; `title` and `credits` are the original language's row. `authors` is null for all 23 books, so "Elham Shafiei Gol & Ashkan Sirous" is one string. "Traditional" (10 books) is not a writer.
- **The product rules are code,** not data (`worker/products.ts`: the plans, the print products, no bundle yet).
- **Replacing a book's row deletes its paperback links** (`INSERT OR REPLACE` sets off `ON DELETE CASCADE`; run in SQLite 2026-12-30: 1 row, then 0). An update in place keeps them.
- **Read copies near the reader** cost nothing extra but must be switched on for the database, and only a query sent through a D1 session uses them (<https://developers.cloudflare.com/d1/best-practices/read-replication/>).
- **The copy kept in a location lasts 30 minutes** and Cloudflare may drop it sooner, so it cannot be the answer when the database is down.
- `request.signal` needs the flag `enable_request_signal`: our compatibility date is 2026-10-01, and it is on by itself only from 2026-11-17 (<https://developers.cloudflare.com/workers/configuration/compatibility-flags/>).
- The app's requests carry no version and no sign of a test build. The app itself knows (`UsageGate`).

## Database design (approved by the owner, 2026-12-30)

18 tables in the existing D1 database `dino-stats`, beside the play counts the tags are worked out from. Every table is in second normal form, and third: a column depends on the whole key and on nothing but the key.

| Table | One row is | Key |
| --- | --- | --- |
| `books` | a book: access, version, pages, minutes, date added, download sizes | `book_id` |
| `book_texts` | a book's title, blurb and credit in one language | book, language |
| `languages` | a language, with its place in the list | `language_code` |
| `age_ranges` | an age range, such as 1 to 5 | `age_range_id` |
| `authors` | a writer | `author_id` |
| `author_names` | a writer's name in one language | author, language |
| `book_authors` | a writer of a book, in order | book, author |
| `themes`, `book_themes` | a theme; a book's theme | code; book, theme |
| `tags`, `book_tags` | New, Kids' favourite, Popular; a book's tag now | code; book, tag |
| `book_sound_versions` | facts about a book's sound in one language: version, size, length (the sound file stays in the bucket) | book, language |
| `book_sound_older_readers` | an older app reader that can play that sound | book, language, reader |
| `products` | something sold in the stores | `product_id` |
| `product_books` | a book a product unlocks | product, book |
| `store_countries` | a store in a country, with its currency | store, country |
| `product_prices` | a normal or offer price, with its dates | product, store, country, type, first day |
| `paperbacks` | a book's Amazon link in one language | book, language |

Where 2NF decided the shape:

- Currency depends on the store and country only, which is part of the price's key. So it is in `store_countries`, not on every price.
- An author's name in a language depends on the author, not the book. So it is in `author_names`, not beside `book_authors`.
- Titles and blurbs depend on book and language together, so they leave `books`.

Changed with the owner before the yes: a book's downloads are columns of `books` (they depend on the book alone), the sound tables say in their name that they hold no sound, and there is no index for "books with sound in a language", because the phone filters by itself.

Added in the second check: `books.added_on` (the plain date older apps show), and "if not there yet" on every table and index. Nothing the owner approved was removed.

Two tables hold facts that exist nowhere else: `author_names` and `paperbacks`. The book update never writes, empties or cascades into them.

One column is kept as published although it repeats data: `books.author_line`, the combined line older apps show ("Traditional" and credits do not always follow from the authors).

### Indexes, each for a named need

Each primary key already serves "everything of this book". On top of those:

| Index | Need |
| --- | --- |
| `books (is_listed, added_at DESC)` | the store list, newest first |
| `books (age_range_id)` | books for an age |
| `book_authors (author_id, book_id)` | an author's books |
| `book_themes (theme_code, book_id)` | a theme's books |
| `book_tags (tag_code, book_id)` | New, Popular |
| `product_books (book_id, product_id)` | which products unlock this book (the paid check) |
| `product_prices (store_code, country_code, product_id)` | one country's prices |

Checked 2026-12-30 in SQLite (D1's engine) with 23 made-up books in 22 languages (prices left out of the last run): the script runs, every query of the list and all 6 needs above use an index or a primary key, and the whole list (8 queries, 1,633 rows) reads in about 1 ms. That is the engine alone, without the network to D1. With 23 books a full scan would be as fast; the indexes are for growth and for Slice 776.

### Prices

- A phone keeps showing the price Apple, Google or Microsoft gives it, because that is what the buyer pays. The tables never replace it.
- **An offer (1.99 becoming 0.99)**, asked by the owner 2026-12-30: "what about showing offers,1.99 becoming 0.99". The offer is set in the stores, never here. The buyer sees ~~1.99~~ 0.99:
  - Android and Windows: the store gives the phone both prices; nothing here is needed (Slice 775 part A, built; part D draws it).
  - iPhone: Apple gives the phone only 0.99. The 1.99, its country and its dates come from `product_prices` (part E here, then Slice 775 part B). So part E is not left for last: it starts as soon as A is merged, beside B.
  - The job runs once a day, and by hand right after an offer is set. A missing or late price shows plain 0.99, never a wrong crossed-out price.
- The tables are for what the phone cannot know or we cannot see: an iPhone's normal price beside an offer (Slice 775 part B), the website, and checking that a book has a price in a country.
- Prices are not in the book files, so the hourly book sync cannot fill them. Part E does.

### Script

```sql
CREATE TABLE IF NOT EXISTS languages (
  language_code TEXT PRIMARY KEY,               -- 'en', 'fa'
  list_order    INTEGER NOT NULL UNIQUE         -- older apps read only the first 20
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS age_ranges (
  age_range_id INTEGER PRIMARY KEY,
  age_min      INTEGER NOT NULL,
  age_max      INTEGER NOT NULL,
  UNIQUE (age_min, age_max),
  CHECK (age_min BETWEEN 0 AND 18 AND age_max BETWEEN age_min AND 18)
);

CREATE TABLE IF NOT EXISTS books (
  book_id           TEXT PRIMARY KEY,           -- the store id, 32 hex characters
  original_language TEXT NOT NULL REFERENCES languages,
  age_range_id      INTEGER REFERENCES age_ranges,
  access            TEXT NOT NULL CHECK (access IN ('free', 'paid')),
  author_line       TEXT,                       -- the one line older apps show, as published
  version           INTEGER NOT NULL,           -- the package version on offer
  format_version    INTEGER NOT NULL,           -- the .dino format
  page_count        INTEGER,
  minutes           INTEGER,
  standard_bytes    INTEGER,                    -- download sizes; null hd or quick: not offered
  hd_bytes          INTEGER,
  quick_bytes       INTEGER,
  has_preview       INTEGER NOT NULL DEFAULT 0 CHECK (has_preview IN (0, 1)),
  added_at          TEXT,                       -- ISO 8601, UTC
  added_on          TEXT,                       -- the plain date older apps show; can be another day than added_at
  has_cover         INTEGER NOT NULL DEFAULT 0 CHECK (has_cover IN (0, 1)),
  inside_pictures   INTEGER NOT NULL DEFAULT 0 CHECK (inside_pictures BETWEEN 0 AND 3),
  is_listed         INTEGER NOT NULL DEFAULT 1 CHECK (is_listed IN (0, 1)),
  source_hash       TEXT NOT NULL,              -- the sync writes a book only when this changes
  updated_at        TEXT NOT NULL
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_books_listed_added ON books (is_listed, added_at DESC);
CREATE INDEX IF NOT EXISTS ix_books_age_range    ON books (age_range_id);

CREATE TABLE IF NOT EXISTS book_texts (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  title         TEXT,
  blurb         TEXT,
  credit_line   TEXT,
  PRIMARY KEY (book_id, language_code)
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS authors (
  author_id INTEGER PRIMARY KEY,
  name      TEXT NOT NULL UNIQUE COLLATE NOCASE
);
CREATE TABLE IF NOT EXISTS author_names (
  author_id     INTEGER NOT NULL REFERENCES authors ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  name          TEXT NOT NULL,
  PRIMARY KEY (author_id, language_code)
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS book_authors (
  book_id   TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  author_id INTEGER NOT NULL REFERENCES authors,
  position  INTEGER NOT NULL,
  PRIMARY KEY (book_id, author_id)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_book_authors_author ON book_authors (author_id, book_id);

CREATE TABLE IF NOT EXISTS themes (
  theme_code TEXT PRIMARY KEY                   -- 'bedtime', 'animals', 'funny', 'fairy-tales'
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS book_themes (
  book_id    TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  theme_code TEXT NOT NULL REFERENCES themes,
  position   INTEGER NOT NULL,
  PRIMARY KEY (book_id, theme_code)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_book_themes_theme ON book_themes (theme_code, book_id);

CREATE TABLE IF NOT EXISTS tags (
  tag_code TEXT PRIMARY KEY,                    -- 'New', 'KidsFavourite', 'Popular'
  priority INTEGER NOT NULL UNIQUE
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS book_tags (
  book_id  TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  tag_code TEXT NOT NULL REFERENCES tags,
  PRIMARY KEY (book_id, tag_code)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_book_tags_tag ON book_tags (tag_code, book_id);

CREATE TABLE IF NOT EXISTS book_sound_versions (
  book_id        TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  language_code  TEXT NOT NULL REFERENCES languages,
  version        INTEGER NOT NULL,
  bytes          INTEGER,
  reader_version INTEGER,
  listen_seconds INTEGER,
  listen_take    INTEGER,
  has_preview    INTEGER NOT NULL DEFAULT 0 CHECK (has_preview IN (0, 1)),
  PRIMARY KEY (book_id, language_code)
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS book_sound_older_readers (
  book_id        TEXT NOT NULL,
  language_code  TEXT NOT NULL,
  reader_version INTEGER NOT NULL,
  PRIMARY KEY (book_id, language_code, reader_version),
  FOREIGN KEY (book_id, language_code) REFERENCES book_sound_versions ON DELETE CASCADE
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS products (
  product_id  TEXT PRIMARY KEY,                 -- the id in Apple, Google and Microsoft
  kind        TEXT NOT NULL CHECK (kind IN ('book', 'bundle', 'print', 'plan')),
  price_group TEXT                              -- 'standard'; null for a product with its own price
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS product_books (
  product_id TEXT NOT NULL REFERENCES products ON DELETE CASCADE,
  book_id    TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  PRIMARY KEY (product_id, book_id)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_product_books_book ON product_books (book_id, product_id);

CREATE TABLE IF NOT EXISTS store_countries (
  store_code    TEXT NOT NULL CHECK (store_code IN ('apple', 'google', 'microsoft')),
  country_code  TEXT NOT NULL,                  -- 'GB'
  currency_code TEXT NOT NULL,                  -- 'GBP'
  PRIMARY KEY (store_code, country_code)
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS product_prices (
  product_id    TEXT NOT NULL REFERENCES products ON DELETE CASCADE,
  store_code    TEXT NOT NULL,
  country_code  TEXT NOT NULL,
  price_type    TEXT NOT NULL CHECK (price_type IN ('normal', 'offer')),
  valid_from    TEXT NOT NULL,
  valid_to      TEXT,                           -- null: no end date
  amount_micros INTEGER NOT NULL CHECK (amount_micros >= 0),
  PRIMARY KEY (product_id, store_code, country_code, price_type, valid_from),
  FOREIGN KEY (store_code, country_code) REFERENCES store_countries
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_product_prices_country ON product_prices (store_code, country_code, product_id);

CREATE TABLE IF NOT EXISTS paperbacks (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  url           TEXT NOT NULL,
  updated_at    TEXT NOT NULL,
  PRIMARY KEY (book_id, language_code)
) WITHOUT ROWID;
```

## Decisions

Answered by the owner, 2026-12-30 ("1- ok, 2- agreed 3- ok, but what about showing offers,1.99 becoming 0.99 4- agree"):

1. **A new or changed book shows within about 5 minutes,** as today. The publish job tells the server to update at once; the hourly update stays as the safety net.
2. **Author names and paperback links live only in the database** and are changed by asking a session (a skill in Slice 776 part A and Slice 775 part E). Slices 775 and 776 wait for the tables.
3. **Prices get their own part** and never hold up the list. A daily GitHub job fills them, so the Apple key stays off the server. A price Microsoft does not give stays empty.
4. **Only real customers count** in the server times. New app versions say whether they are a test build; older ones are `unknown`, shown apart, and never set off a speed alert.

By the planning session:

5. The tables are the source for the list. The bucket stays the source of the files.
6. The update writes a book only when its `source_hash` changed, always in place (`ON CONFLICT DO UPDATE`, never `INSERT OR REPLACE`). Books that are gone get `is_listed = 0`; rows are kept.
7. A location serves its finished list for 5 minutes, as today. Older or missing: one read of the tables, all queries in one batch, in a D1 session so that a near read copy answers.
8. Each update that changed something also writes the finished list as one file to the bucket. If the database cannot be read, that file is served, whatever its age.
9. Covers, downloads, sound and paid checks keep reading the bucket fresh, as in Slice 754, so free or paid and a withdrawn book take effect there at once.
10. `book_tags` replaces reading `store_tags`. New is still worked out when the list is built, so a new book is New at once; the daily job writes the other two.
11. `authors` is filled for every book with a writer; "A & B" is two writers; "Traditional" is none. This is the one allowed difference in B4.
12. The product rules stay in `worker/products.ts`; the update copies them into `products` and `product_books`. A plan unlocks every paid book, so it gets no row per book.

## Work items

**A. The tables and the book update**

*Part A built, reviewed and merged (PR #2866), live since the deploy of 2026-12-31: `POST /api/stories/sync` without the key answers 401. A1's far read times are a check on real requests, under Not yet verified.*
**Touches, part A:** `worker/schema/books.sql` (new) (over 20 lines), `worker/book-tables.ts` (new) (over 20 lines), `worker/book-tables.test.mjs` (new) (over 20 lines), `worker/book-sync.ts` (new) (over 20 lines), `worker/book-sync.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories.ts` (under 20 lines), `.github/scripts/publish-store-books.mjs` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (under 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.github/scripts/test-map.mjs` (under 20 lines)
**Waits for:** none

Nothing reads the tables yet, so this part cannot change what a customer sees.

- [x] **A1.** (UK times measured, B2's form decided; the far times moved to Not yet verified, 2026-12-31) Probe: switch read copies on for `dino-stats`, then time one batch of the list's 8 reads through a D1 session from Europe, the US, Asia and Australia, with and without the session. Write here the times and which copy answered. If a far batch takes over 300 ms, B2 serves the kept list first and refreshes it after the answer.
  - Partly done, measured 2026-12-31. Read copies are switched on for `dino-stats` (read back: mode `auto`; the primary is in Western Europe). Only queries through `withSession()` use a copy.
  - Timed from the UK (LHR) only, one batch of 8 reads, on existing small tables as stand-ins because the book tables were not live yet. Copies off: 16-19 ms without a session, 15-19 ms with. Copies on: 16-24 ms without, 15-22 ms with, plus two at 58-59 ms. The primary (WEUR, AMS) answered every one; the SQL itself took about 0.5-1.6 ms.
  - Not measured: the US, Asia, Australia. `wrangler dev --remote` ignores `placement.region`, and a Worker placed there needs a deploy, which is never done from a shell. So whether a far batch passes 300 ms is unknown.
  - Decision until it is measured: B2 is built in the safe form (serve the kept list first, refresh it after the answer).
  - The rest needs part C live, so it is a check, not work of this part: see *Not yet verified*.
- [x] **A2.** `worker/schema/books.sql` as above, run by the deploy. The same file fills `languages` (order as in `OLDER_APP_LANGUAGES`, then the newer), `themes` and `tags` with "insert or ignore"; the update adds an age range or a writer the first time a book needs it. A theme the table does not know is logged and skipped, never a failed book. A test runs the file twice and compares languages, themes and tags with the lists in the code.
- [x] **A3.** The update: read the bucket as today's build does, compare hashes, write the changed books in one transaction. It writes nothing when a read fails, when it finds no book, or when more than half of the listed books are gone; each logs one line. Time and result of the last run go in the `meta` table. It runs on the hourly cron beside the rollup, each on its own, so one failing does not stop the other. Two updates at once: the older read never overwrites the newer.
- [x] **A4.** The publish job asks for the update after its upload and after a delisting, before `--verify`: `POST /api/stories/sync`, refused without the key `BOOK_SYNC_TOKEN` (made with `manage-secrets`; set in GitHub and on the Worker by the session, not the owner). A failed call fails the publish step with a clear line.
- [x] **A5.** Tests: an unchanged book writes no row; a changed title changes one book's rows; a changed book keeps its paperback links and its writer's names; a removed book is no longer listed; a half-read bucket changes nothing; two writers keep their order; no key or a wrong key is refused.

*Changed while building (part A):*

- Built: `worker/schema/books.sql`, `worker/book-tables.ts`, `worker/book-sync.ts` and their tests; `POST /api/stories/sync`; `publish-store-books.mjs --sync-tables` and its step in `dino-store.yml`.
- From the review (commit `7ecadfe98`): a book whose `meta.json` or package can't be read stays listed and is logged; a book's product is written only by the run whose stamp holds the book's row; the verify step still runs after a failed table update.
- `.github/scripts/test-map.mjs` was synced with its ClaudeSkills original, because `test-map-copy.test.mjs` failed (the original changed on 2026-12-30).
- Checked against Cloudflare's docs 2026-12-31: a D1 `batch()` is one transaction, all or nothing; limits are 2,000,000 bytes per value or row, 100 KB per SQL statement, 100 bound parameters per query and 30 s per query. The update sends about 17 statements, each reading its rows from one JSON parameter; the whole live list is 297,215 bytes for 23 books, so far below. The Worker's plan (request budget per run) was not checked.
- `BOOK_SYNC_TOKEN` is made and set: GitHub Actions secret, Worker secret on `readthestupidtext`, and the secrets store. It has not been tried by a real call yet.
- Checks: the worker, publish-script and reader tests passed in the cloud (Linux); on the PC the copy test passed after the sync, typecheck and actionlint were clean. `scripts-node` and `tools-selftests-root-pwsh` run on GitHub after the push.

**B. The list is read from the tables**

*Built 2026-12-31 (PR #2877); the live checks are under Not yet verified (part B).*
**Touches, part B:** `worker/stories.ts` (over 20 lines), `worker/store-tags.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/alexa.ts` (under 20 lines), `worker/alexa-purchase.ts` (under 20 lines), `worker/sonos/catalogue.ts` (under 20 lines), `worker/sonos/views.ts` (under 20 lines), `worker/sonos-reporting.ts` (under 20 lines), `worker/store-notifications/books.ts` (over 20 lines), `worker/store-notifications/handler.ts` (under 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines), `worker/stories-contract.test.mjs` (under 20 lines), `worker/stories.test.mjs` (under 20 lines), `worker/store-tags.test.mjs` (under 20 lines), `worker/sonos.test.mjs` (under 20 lines), `worker/alexa.test.mjs` (under 20 lines), `worker/store-notifications.test.mjs` (over 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `worker/book-list.ts` (new) (over 20 lines), `worker/book-list.test.mjs` (new) (over 20 lines), `worker/book-list-support.mjs` (new) (over 20 lines), `worker/compare-book-lists.mjs` (new) (over 20 lines), `worker/compare-book-lists.test.mjs` (new) (over 20 lines), `worker/book-sync.ts` (under 20 lines), `worker/book-sync.test.mjs` (under 20 lines), `worker/alexa.test.mjs` (under 20 lines), `worker/sonos.ts` (under 20 lines), `worker/sonos/media.ts` (under 20 lines), `worker/book-tables.ts` (under 20 lines), `.github/workflows/dino-store.yml` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (under 20 lines)
**Waits for:** A (reads its tables)

- [x] **B1.** Sonos, Alexa, Sonos play reports and Alexa purchases get the database (they are handed only the bucket today).
- [x] **B2.** The list, Sonos, Alexa, the daily tags and the sale notices read the tables. No customer request lists the bucket any more. The shared copy's version number goes up.
  - From A1 (2026-12-31): far read times are not measured, so build the safe form, serving the kept list first and refreshing it after the answer (see A1).
- [x] **B3.** The fallback file of decision 8, with a test where the database throws and the list still answers.
- [x] **B4.** Before the switch, compare the list built from the bucket with the one from the tables for every live book: same books, order and fields, for the app, Sonos and Alexa. Any difference but `authors` (decision 11) stops the switch. Write the result here.
  - Result, 2026-12-31, read-only: the live `/api/stories` of dino.elinsoft.co.uk (still built from the bucket) against the list built by the part B code from the live tables. 23 books on each side, same order, plus 506 Sonos tracks and 23 Alexa tracks.
  - First run about 02:59Z: 22 differences. Three books lacked all `previewAudio` and one lacked part of it, because previews were uploaded during and after the 02:07Z table update; gone after the 03:07Z update. The other 4 were a missing `productId` on the four free books (gingerbread_man, three_little_pigs, lion_and_mouse, x_marks_the_treasure): a real bug, fixed in `39e6ef34c`.
  - After the 03:07Z update: only those 4 `productId` differences, as the live tables were still filled by part A's code.
  - Proof of the fix, about 03:12Z: the 23 live books, with the product ids the bucket's list serves, went through the fixed update into a local SQLite and were read back: 0 differences. `authors` differs on 13 books, which decision 11 allows. Nothing was written to the live database.
  - The fix changes the stored hash of exactly those four free books, so the first table update after the deploy rewrites them. Until that update (at most an hour) the live list shows `productId` null for those four.
- [x] **B5.** Tests: the worker tests' pretend database is a real SQLite (as in `store-tags.test.mjs`) with this schema. A book published now is in the list within 5 minutes; `--verify`, `--preview-behind` and `check-schema-packs.mjs` pass against it. Before and after the deploy, read the Cloudflare numbers of *Found* and write both here.
  - The tests are built. The after numbers and the live publish checks are under Not yet verified (part B).
  - Before, Cloudflare Workers Logs, `GET /api/stories`, 26 Dec 03:38 to 31 Dec 02:27 UTC, read 2026-12-31 02:48Z. Left out: GB, emulators, node, curl or no user agent, build `App/99`, and the networks of Microsoft, Google, Amazon, Datacamp, Hetzner and Apple. The time includes work after the answer.
  - 308 good answers: median 1,827 ms, 95 in 100 under 6,633 ms. 195 (63%) had no list finished in that location in the 5 minutes before: median 2,025 ms, 95th 7,419 ms, slowest 11,759 ms. 23 cancelled, no other failures.
  - Median ms of those that waited (requests): US 4,585 (39), AE 1,679 (35), IR 2,160 (22), DK 1,296 (19), SE 1,734 (10), CA 4,348 (10), FR 1,729 (8), NO 2,101 (7), PK 6,116 (7), EG 1,659 (6).
  - The same filters on the window of *Found* give 302 good and 189 waited, against Found's 325 and 198, so these filters are slightly stricter.

*Built so far (part B, cloud batch 1):*

- `worker/book-list.ts` reads the tables (10 reads, one batch, one `withSession("first-unconstrained")`) into the same `StoryEntry` values; `stories.ts` builds the list from them (`entriesFromTables`) and keeps the old safe form: the isolate holds a list 60 s, a location 5 minutes and refreshes it after the answer. `SHARED_SCHEMA_VERSION` is 6.
- Kept list: `dinoreader/book-list/list-v1.json`, written after a book update that changed something, when missing, and after the daily tags; served whatever its age when the database throws, is empty or lacks the tables; no file and no database is a 503. With no `STATS` binding at all (a bare bucket in a test) the old bucket read stays; every deployed config binds `STATS`.
- Tags: the daily job writes `book_tags` (Kids' favourite, Popular; only books in `books`) and `meta` `book_tags_day` in the same transaction as `store_tags`; until that mark exists the list reads the latest `store_tags` day, so the first deploy loses nothing; a day with no tag empties `book_tags`.
- Sale notices read `product_books` + `products` (kind book), delisted books included.
- B4: `worker/compare-book-lists.mjs` (read-only; how the PC runs it is in its header). Not run in that cloud batch; run on the PC on 2026-12-31, result under B4. B5's tests are built (`worker/book-list.test.mjs`, `worker/compare-book-lists.test.mjs`, real SQLite through `worker/book-list-support.mjs`); its before numbers are under B5.
- Not read here: Cloudflare's D1 pages (`developers.cloudflare.com` is blocked in this cloud session). `withSession` and its two constraints come from the installed typings; "a batch on a session is one transaction" and the limits are from part A's reading (below).
- From the high review (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`, 3 important, fixed): a free book keeps its own product id in `product_books` (`productsOf` in `book-tables.ts`; the four free books are rewritten once at the next update, and the kept product row also keeps a paid-to-free book's sale countable); the kept file is written from a `withSession("first-primary")` read; `dino-store.yml` asks for a second table update after the preview upload. `tools/dino/upload-store-story.ps1` (the manual fallback) still never asks for an update: its books show at the next hourly run.
- `--verify`, `--preview-behind` and `check-schema-packs.mjs` only fetch the live `/api/stories`; the update call comes before `--verify` (A4) and the list is refreshed after the first answer, so the wait they already have (7 tries, 20 s apart) holds. Not run here (live).

**Done when**, over 3 days of customer requests outside GB: none read the bucket for the list, the median is under 200 ms and 95 in 100 are under 500 ms. (The first plan said a median under 100 ms, with a copy served for an hour; with 5 minutes more requests read the tables. A1's numbers correct this line.)

**C. The server's times and errors in Ninjalog**

*Part C built 2026-12-31 (PR #2886), not run live.*
**Touches, part C:** `worker/api-timing.ts` (new) (over 20 lines), `worker/api-timing.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories.ts` (under 20 lines), `worker/book-sync.ts` (under 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `worker/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `worker/stories-catalogue.test.mjs` (10 lines), `site/dino/privacy.html` (under 20 lines)
**Waits for:** B (reports where its list came from)

- [x] **C1.** One row per answered request to index `api_requests`: `route` (a closed list with every `/api/stories` route: `stories`, `cover`, `inside`, `download`, `audio`, `listen`, `preview`, `preview_audio`, `print_access`, `subscription`, `windows_ticket`, `purchase_test`, `sync`; and `app_config`, `sonos`, `alexa`, `other`), `status`, `ms` (from the request's start to the answer's headers, never the work after it), `source` for the list (`isolate`, `location`, `database`, `file`, `none`), `country`, `colo`, `client` (`ios`, `android`, `windows`, `speaker`, `other`), `build` (`release`, `test`, `unknown`; curl, node, emulators and the publish job are `test`).
- [x] **C2.** Sent after the answer through `postDocumentToIndex` with its 3 s limit and the switch `NINJALOG_ENABLED`. A failure never changes an answer. No IP, no user agent text, no book id, no session. Count a day's rows against the Ninjalog plan's limit first; if covers alone would pass it, send 1 in 10 good covers with that rate on the row, and every failure.
- [x] **C3.** Probe: with `enable_request_signal` in both wrangler files, does the Worker learn that the phone hung up? If yes, such a request is a row with `outcome` = `client_gone` and its `ms`; if no, write that here and read hang-ups from Cloudflare only.
- [x] **C4.** One row per book update to index `book_sync`: `trigger` (`hourly`, `publish`), `result` (`ok`, `unchanged`, `refused`, `failed`), `changed`, `listed`, `ms`.
- [x] **C5.** Tests: the closed lists, a row for a 503, a thrown error is a row with status 500, nothing sent with the switch off, no field beyond the lists above, no label is `unknown`, never `release`. Check whether the privacy page needs a line for server timings.

*Built (part C, cloud batch 1):*

- `worker/api-timing.ts` (routes, label, build, row, timer), wired in `worker/index.ts` (`fetch` wraps `serveAsset`; a request gets a row only on the Dino site and only for `/api/*`, `/sonos*`, `/alexa*`; pages, assets, campaign links and the RTST site get none). `source` comes from the request's own `CatalogueRuntime.reportSource` (`stories.ts`), no module variable. `book-sync.ts` has `timedBookSync` (hourly cron awaits its post inside its `waitUntil`; the publish call defers it) and the row's `listed` (one count of the tables after the run, read only when Ninjalog is on; absent when it cannot be read). Both wrangler files carry `"compatibility_flags": ["enable_request_signal"]`. Tests: `worker/api-timing.test.mjs` (19). Queries: `docs/analytics/ninjalog-queries.md`. Rule line: `worker/CLAUDE.md`.
- Every `/api/` request is a row, `/api/events` and `/api/crash` included (route `other`): the apps' event batches add about 1,800 rows a day.
- A label with a platform the app never sends (`toaster/1.0/release`) is `unknown`, not `release` (found by the test).
- A wrong-key sync call is no update and has no `book_sync` row; it still gets an `api_requests` row (route `sync`, 401).
- **C2, the count.** The whole Worker answered 26,560 requests in the last 7 days (about 3,800 a day, busiest day 6,841, all paths, read on the PC 2026-12-31); `dino_usage` already sends about 1,800 rows a day to Ninjalog. The split by route could not be read. The Ninjalog plan's limit was not found: `ninjalog.dev` is blocked in the cloud session (HTTP 403 from the session's network), and the repo names none. Choice: limit not found, so a good cover is sent 1 in 10 with `sampleRate` 10 on the row, and every failure, hang-up and every other route is sent whole. Whoever can open ninjalog.dev pricing may remove the sampling (`COVER_SAMPLE_EVERY` = 1) if one row per request stays under the limit.
- **C3, what the probe saw (workerd 2026-12-17, 2026-12-31, the real `api-timing.ts`, a route that answers after 3 s, a raw socket reset at 800 ms).** With `enable_request_signal`: one row, `outcome` `client_gone`, status 499, `ms` 802, and the post ran: the promise given to `waitUntil` at the start of the request was settled by the abort. Without the flag: the abort never fires and the row is `answered`, `ms` 3002. A reset after the answer's headers: one `answered` row, no second row. `wrangler dev` (its Node proxy in front of workerd) showed no abort in either form, so it is no proof of the live behaviour either way. `waitUntil` called inside the abort listener was not tested: it is not needed.
- **C5, the privacy page** (cloud review finding 1 on PR 2886): the new rows are about the server's own answers, not counts, and are sent whatever the grown-up's usage switch says, so both pages now say so: `site/dino/privacy.html` and `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site` (branch `fix/s786c`). A paragraph under "Server request log" lists what a row holds and does not hold (Ninjalog, European Union, 90 days, made with the switch on or off); "when it is off, nothing is sent" is now "no counts are sent"; the "keeps only the short request log" and Sonos "keeps nothing else about the request" sentences name these records too; the retention list has their 90 days; effective date 31 December 2026.

#### Not yet verified (part C)

- [session] The deployed Worker behaves as the probe did: a hang-up on a slow request (a download over a weak connection) gives a `client_gone` row. Read `index=api_requests outcome=client_gone` once part C is live.
- [session] The first live rows reach Ninjalog (right index, fields, `timestamp` read as the event time): read `index=api_requests` and `index=book_sync` after the deploy and the next hourly run.
- [session] The day's row count against the Ninjalog plan limit once real numbers exist, and whether the cover sampling can go.
- [session] The merge is batched, so part C is live only after a Workers Builds run of `main`: confirm that run before reading the first rows.

#### Small review findings (not fixed), part C

- worker/index.ts:269 a wrong-key, no-key or GET call to `/api/stories/sync` still gets an `api_requests` row (route `sync`, 401 or 405); only the `book_sync` row is skipped (reviews/s786c-b1-high.md #2)
- worker/api-timing.ts:66 any path under `/api/` that matches no route is an `other` row sent whole, so a scanner's volume maps one to one onto Ninjalog rows (reviews/s786c-b1-high.md #3)
- worker/api-timing.ts:184 a signal already aborted when the listener is added never fires, so that request would be recorded `answered`; no shipped path reaches it (reviews/s786c-b1-high.md #4)
- worker/book-sync.ts:184 (the unguarded throw was there before this slice) `timedBookSync` has no guard around `runBookSync`, so a rejection in `keepList` or `writeMeta` sends no `book_sync` row (reviews/s786c-b1-high.md #5)
- site/dino/privacy.html:209 the new paragraph names the records about requests, not the `book_sync` rows, which hold nothing about a person (reviews/s786c-b1-medium.md #1)
- docs/plan/slices/786-dino-books-in-database-tables.md:376 that review could not check the twin page in elinsoft-site; the site review has since compared the two and found them matching (reviews/s786c-b1-medium.md #2)
- src/pages/dino/privacy.astro:208 (elinsoft-site) "(not web page visits)" can read as if a web page visit leaves no record, though the pages' own `/api/` requests get a row; the same wording is at `site/dino/privacy.html:209` (D:/elinsoft-site-worktrees/reviews/s786c-medium.md #1)

**D. Dashboard and alerts**

*Part D built 2026-12-31 (PR #2910): dashboard and alerts are live in Ninjalog.*
**Touches, part D:** `docs/analytics/ninjalog-queries.md` (under 20 lines); the rest is the Ninjalog dashboard `api-health` and its alerts
**Waits for:** C (shows its rows)

*Replaced 2026-12-31 (plan cleanup): the start condition "part C has been live for a day; a session that starts earlier ends with a `no-try` line" is dropped, since no work item waits on a date. Part C's Worker has been deployed since 2026-12-31 08:23 UTC. Build D1 and D2 now and backtest D2 on the rows there are; checking the alert numbers again on a full day of rows is a Watch line in plan.md.*

- [x] **D1.** On the Ninjalog dashboard `api-health` (built 2026-12-30 from what phones report): median and 95th percentile of `ms` by route and by country, share of lists by `source`, 5xx by route, hang-ups, the last book updates. `release` and `unknown` are shown apart; `test` is never shown.
- [x] **D2.** Alerts beside `api-timeouts-24h` and `api-errors-24h`: more than 2 answers of 500 or above in 24 hours, `release` and `unknown`; the list's 95th percentile over 1 s in 24 hours, `release` only and from 20 answers up; no `ok` or `unchanged` book update for 3 hours. Backtest each on the first day's rows and adjust the numbers before saving.

*Built (part D):*

- D1: 11 widgets added to `api-health` from row 54 down, over 7 days; the 30 widgets already there were sent back unchanged. Time by route, time by country, lists by source, 5xx by route and hang-ups by route each exist twice, `release` and `unknown`; the last book updates once. Read back live at 14:30 UTC: the `unknown` widgets and the book updates show rows; every `release` widget is empty because no `release` row has arrived yet; both 5xx widgets are empty because there was no 5xx.
- D2: `api-server-5xx-24h`, `api-list-p95-24h` and `book-sync-quiet-3h` saved and enabled, none firing. Backtest on the rows since 09:00 UTC: none would have fired while rows were arriving. Controls showed the rules can fire: the list rule on `unknown` at 500 ms opened (p95 779 ms), with a minimum of 1000 answers it did not; the book update rule was open before the first row and closed at 09:06 UTC. Numbers kept as planned (3 answers, 1000 ms from 20 answers, 3 hours).
- Changed from the plan: the book update alert also reads `api_requests` and `dino_usage`, because Ninjalog's help says a window with no rows never matches; hang-ups (499) are left out of the times and of the list alert.
- Not verified: the list alert on `release` rows (none yet). The Watch line "Slice 786 D2 alert numbers" in plan.md already covers the recheck on a full day.

**E. Prices per country, and the normal price beside an offer**

*Part E built 2026-12-31 (PR #2879), not run live.*
**Touches, part E:** `.github/scripts/book-prices.mjs` (new) (over 20 lines), `.github/scripts/book-prices.test.mjs` (new) (over 20 lines), `.github/workflows/dino-book-prices.yml` (new) (over 20 lines), `worker/book-prices.ts` (new) (over 20 lines), `worker/book-prices.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `.github/scripts/book-prices-countries.mjs` (new) (over 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines)
**Waits for:** A (fills its tables)

- [x] **E1.** Probe, read only, for 2 live books on each store; write here what comes back per country. Apple: `GET /v1/inAppPurchasePriceSchedules/{id}/manualPrices` and `/automaticPrices` (does the normal price stay while an offer runs?). Google: `oneTimeProducts` and their offers, price per region. Microsoft: the add-on's submission; its reference says accounts with per-market prices may get an unknown price step. Also: may the GitHub job's Cloudflare key write to D1? If not, the session gives it that right with the stored key, or the job posts to the Worker with the key of A4.
- [x] **E2.** The job, once a day and by hand: reads every paid book's prices and offers with their dates and fills `store_countries` and `product_prices`. It only reads from the stores. A failed store leaves that store's old rows, and the run says which store failed.
- [x] **E3.** If Apple does not give the normal price while an offer runs, the job keeps the last normal price it read itself; an offer never overwrites a normal row.
- [x] **E4.** The job warns when an offer breaks the EU rule (Directive 98/6/EC, article 6a): the crossed-out price must be the lowest of the 30 days before it.
- [x] **E5.** Tests: an offer with dates becomes one offer row beside the normal one; an offer that ended is no longer current; two currencies never mix; Apple's three-letter countries are stored as two letters; a failed store changes nothing.

*Built (E2 to E5), not run live:* `worker/book-prices.ts` (route `/api/stories/prices`), `.github/scripts/book-prices.mjs` (the job), `dino-book-prices.yml`, with tests. **Not yet verified:** a live run. The Worker is not live after the batched `[skip ci]` merge until a Workers Builds run of `main` succeeds; until then the daily run ends red, which is expected. Then run `dino-book-prices.yml` once (it also runs daily at 05:41 UTC) and read D1 `dino-stats`: `product_prices` must hold a normal price of every paid book for Apple and Google in GB. The shapes of a dated Apple row, a Google offer (state, start and end time, `relativeDiscount` as a fraction, `absoluteDiscount` as the amount taken off) and Microsoft's `Conditions` dates are read defensively and were never seen live (no offer ran on 2026-12-31); the Google docs host was not reachable from the build session.

**E1, what came back** (2026-12-31 about 02:43Z, read only; books `goldilocks` and `happy_birthday_seagull`; no offer was running on either)

- **Apple.** `GET /v1/apps/6825053435/inAppPurchasesV2?limit=200`: 25 products, one page. The price schedule's id is the in-app purchase's id (`GET /v2/inAppPurchases/{id}/iapPriceSchedule?include=baseTerritory`; base USA). `manualPrices` with `include=inAppPurchasePricePoint,territory&limit=200`: 1 row (USA 0.99 USD). `automaticPrices`, same query: 174 rows on one page (GBR 0.99 GBP, DEU 0.99 EUR, JPN 150 JPY). `startDate` and `endDate` were null on every row looked at. The country is a three-letter territory id, the currency is on the included `territories`, the price is `customerPrice` (text) on the included `inAppPurchasePricePoints`. Whether the normal price stays while an offer runs was **not seen**; E3 covers both cases.
- **Google.** `oneTimeProducts/{id}`: one buy option `buy`, ACTIVE, 174 regions with a price each (GB 0.89 GBP, DE 1.09 EUR, JP 170 JPY, US 0.99 USD): `price {currencyCode, units, nanos}`, `units` is text and absent below 1. `oneTimeProducts?pageSize=100` gives all 25 on one page. `oneTimeProducts/-/purchaseOptions/-/offers?pageSize=1000` answered **204 with an empty body**, read here as "no offers" (not confirmed by the documentation).
- **Microsoft.** The add-on list is refused (400 `NotAllowed`); the ids come from the variable `MICROSOFT_ADDON_IDS`. The submission names only a price step (`Base`, `Tier1012`), no amount per country. The public catalogue gives the amount without a key, one call per market and several products per call: `displaycatalog.mp.microsoft.com/v7.0/products?bigIds=<id>,<id>&market=GB&languages=en-GB` (GB 0.99 and 0.79 GBP, DE 0.99 EUR, JP 120 JPY; `ListPrice`, `MSRP` and `Conditions` start and end dates on the availability whose `Actions` hold `Purchase`; year 1753 and 9998 mean open).
- **The Cloudflare key.** GitHub's `CLOUDFLARE_API_TOKEN` is written down as "Workers R2 Storage: Edit" only (`docs/DEPLOYING.md`); it was not tried on D1, and the session could not read its rights. So the job **posts to the Worker with the key of A4**, which E1 allows and which gives GitHub no new right.
- The tables hold 19 products of kind `book` and no price row yet (read 2026-12-31).

**How E2 to E4 are built**

- **Worker, `/api/stories/prices`** (`worker/book-prices.ts`), answered beside the sync route, before the list's GET-only rule; same key header and `keyMatches`; 401 without the key, 405 for another method. `GET ?store=apple`: the `product_id` of every `kind = 'book'` product and that store's stored price rows. `POST`: one store and one product with its rows; checks every field and answers 400 writing nothing when one is wrong; one D1 `batch()` of `ON CONFLICT DO UPDATE` with the rows as one JSON parameter; never deletes a row.
- **The job holds the rules** (`book-prices.mjs`): reads the products and the stored rows from the Worker, reads one store completely, and only then posts that store. One failed read posts nothing for that store, the other stores go on, and the run ends red naming the store. If a post fails part way, the products already posted keep their new rows. A country whose stored currency differs from what the store reports is skipped with a warning, and the store's other countries still post. It only sends GET to the stores (sign-in posts aside). The workflow's sparse checkout also needs `tools/dino/music` (the import chain of `store-products.mjs`).
- **Normal rows.** Start date from the store, else the day the job first read it. The same amount and currency keeps its row; a changed one ends the old row (`valid_to`) and starts a new one, so the 30 days of E4 can be read back.
- **Offer rows.** Apple: a row with a start and an end date that is cheaper than the normal price. Google: an active offer's dates with its price per region worked out from the normal one (`relativeDiscount`, `absoluteDiscount`; a `noOverride` region and a free offer make no row). Microsoft: `ListPrice` below `MSRP`, with the dates of `Conditions`; no end date means no offer row. An offer never changes a normal row (E3), with one known fault: a Microsoft discount with no end date is stored as the normal price (see *Known fault, part E*). An offer that is gone from the store before its end is ended on that day.
- **E4** compares, for EU countries, the normal price with the lowest price the tables hold for the 30 days before the offer starts; with less than 30 days of history it says so instead of passing.

**F. The app says whether it is a test build**

*Built 2026-12-31 (PR #2869).*
**Touches, part F:** `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SonosLinkedProof.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionEndClient.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/MauiProgram.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Usage/RemoteConfigClient.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashSender.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.App/AppConfigClient.cs` (under 20 lines), `src/Dino/DinoReader.Core/ClientLabel.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/ClientLabelTests.cs` (new) (over 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `.github/scripts/dino-own-tests.mjs` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** none

- [x] **F1.** Each request to our server carries one short label: platform, app version, `release` or `test`. It is `test` exactly when the app would not send usage counts as a real customer (`UsageGate`: Debug, emulator, test lab, test install, TestFlight), so there is one rule. Nothing about the person or the device is in it. Android, iPhone and Windows in the same change. (Premise check 2026-12-31: `StoreClient` is only one of the clients that call `StoreClient.BaseAddress`; the Sonos link, subscription end, Windows ticket, app config, usage and crash senders each have their own `HttpClient`, so they are in Touches. The label goes only to our own server, never to a pack or music host.)
- [x] **F2.** Tests: each kind of test install gives `test`, a store build gives `release`, an unreadable install gives `test`; the label holds the three parts and nothing else.
Built (part F), for part C to read on the server:
- **Header name:** `X-Dino-Client`. **Value:** exactly three parts joined by `/`: `<platform>/<version>/<kind>`, for example `android/1.4.2/release`.
- `platform` is `ios`, `android` or `windows` (else `unknown`). `version` is the app's version, letters, digits, `.`, `+` and `-`, at most 32 characters (anything else, or unreadable, is `unknown`). `kind` is `release` when the usage gate says the build counts as a real customer, else `test` (Debug, emulator, test lab, test install, TestFlight or other non-store install, unreadable). A request with no header comes from an older app: the server shows it as `unknown`.
- Nothing about the person or device is in it. The rule is `ClientLabel` (Core); `UsageGate.Reason` stays the only list of test signs.
- Every request to our own server carries it: the store client (list, covers, books, packs, previews), Sonos link (page and proof), subscription end and purchase test, the Windows ticket, app config, usage counts and crash and user reports. The shared senders get it through an optional `ClientLabelSource` in their options (null for RTST: no header). It is added only when the request goes to our own https host, and no client follows a redirect. The value is read at the first request, then cached.
- Tests: `ClientLabelTests` (every `UsageSkipReason`, the three parts, odd version and platform) and a source scan that each client of our server applies the label.

Checked (part F) on 2026-12-31:

- Builds: Windows x64 Release and Android Debug and Release build; iOS compiles (no link).
- Windows VM: `dino-onboarding-keys`, `dino-onboarding` and `dino-launch` pass (test store, no network).
- Emulator: `high-res-choice-phone` passes with a live-store download.
- The live server answers `/api/stories` the same (200, 348490 bytes) with and without the header.

#### From review (part F)

One high review (1 important, 4 small) and two medium passes over fixes (0 important, no findings); no findings skipped.

- #1 fixed: `ClientLabelSource` was not imported in `StoreClient.cs`, so the Dino app did not compile; the type is now written in full (`D:/ReadTheStupidText-worktrees/reviews/s786f-high.md`).
- #2 (small) fixed: the version pattern in `ClientLabel.cs` ends in `\z`, with a test for a trailing newline (`D:/ReadTheStupidText-worktrees/reviews/s786f-high.md`).
- CS8602 compile fix, checked by the second medium pass: `LabelValue` is declared before `Label` in `StoreClient.cs`.
- review read: D:/ReadTheStupidText-worktrees/reviews/s786f-high.md findings 5/5 "the user-report label is a static set only by constructing a sender"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786f-medium.md findings 0/0 "escapes the braces correctly"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786f-medium-2.md findings 0/0 "the value is still read lazily"

#### Small review findings (not fixed), part F

- src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashSender.cs:42 the user-report label is a static set only by constructing a sender. Not fixed: small, and the review found the shipped path labelled (reviews/s786f-high.md #3)
- tests/Dino/DinoReader.Tests/ClientLabelTests.cs:85 the source scan finds a client only by the text `Http.SendAsync(` or `ClientFor().SendAsync(`. Not fixed: small, and all seven known clients are found and labelled today (reviews/s786f-high.md #4)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs:33 the label is added only to https requests to the exact own host, so Debug runs that post to a local http stub never carry it, and the public `ClientLabelSource` shares a file with `UsageGate`. Not fixed: small; F1 sends the label only to our own server and no shipped path is affected (reviews/s786f-high.md #5)

#### Not yet verified (part F)

- [session] The header's value as the server receives it, from a store build (`release`) and a test install (`test`) on Android, iPhone and Windows: read by a tool from the `api_requests` rows once part C is live, no owner step.
- [phone] `dino-store-story-language` was cut by the time budget after the live store home, book page and preview had shown; it is a scripted flow, rerun with the next emulator batch.

**G. A single book's sale is counted**

*Built 2026-12-31 (PR #2865).*
**Touches, part G:** `worker/store-notifications/books.ts` (under 20 lines), `worker/store-notifications.test.mjs` (over 20 lines)
**Waits for:** none

- [x] **G1.** `worker/store-notifications/books.ts` reads the whole folder (page after page until the end, no limit of 5,000 files), so the first sale of a single book is counted before the tables arrive. B2 then replaces the read. Test: a folder of 7 pages with the book on the last one resolves it.

Built in part G:

- `metaKeys` in `worker/store-notifications/books.ts` reads page after page until the listing ends; `MAX_PAGES = 5` is gone (the live folder held 6,329 files, so every single-book lookup threw and the store got a 503).
- A truncated page with no cursor or a repeated cursor throws, so a part of the folder is never taken for all of it and the store redelivers. The 10 minute cache is unchanged.
- Tests: two in `worker/store-notifications.test.mjs` (7 pages with the book on the last one; no cursor or a repeated cursor rejects). The [GitHub job](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52870028972/job/163673085835) passed on head `1b02dffe1`: 1087 of 1087 worker tests plus typecheck; locally `store-notifications.test.mjs` 34 of 34.

#### From review (part G)

One medium review: 0 important findings, 5 small, not fixed; no findings skipped. Findings file: `D:/ReadTheStupidText-worktrees/reviews/s786g-medium.md`.

- review read: D:/ReadTheStupidText-worktrees/reviews/s786g-medium.md findings 5/5 "a listing that returns a fresh cursor forever is not stopped"

#### Small review findings (not fixed), part G

- worker/store-notifications/books.ts:22 the listing has no page ceiling, so many list pages and one `get` per book run in one webhook (reviews/s786g-medium.md #1)
- worker/store-notifications/books.ts:40 (older than this diff) any `get` or `json()` failure in `productOf`, a passing R2 error too, gives null instead of a 503 retry (reviews/s786g-medium.md #2)
- worker/store-notifications.test.mjs:394 the `pagingBucket` mock ignores `prefix`, and no test asserts the number of list calls or the `limit` (reviews/s786g-medium.md #3)
- worker/store-notifications/books.ts:28 a listing that returns a fresh cursor forever is not stopped, only an exact repeat is (reviews/s786g-medium.md #4)
- docs/plan/slices/786-dino-books-in-database-tables.md:358 G1 was ticked while part G's status line still read in progress; the line now reads Built (reviews/s786g-medium.md #5)

#### Not yet verified (part G)

- [session] The next single-book sale shows as a `store` row in the analytics; only a live sale after the Worker is deployed can show it.

#### Small review findings (not fixed), part B

- worker/book-tables.ts:58 an own-language title or credit line inside `titles`/`creditsByLanguage` would change the table list; the builder's `TitlesProblem` stops it, so no shipped input reaches it (reviews/s786b-b1-high.md #4)
- worker/store-notifications/books.ts:13 a book switched paid to free lost its old product row on the next change; the free-book fix keeps its own product row, so only a bundle or print product of that book is lost (reviews/s786b-b1-high.md #5)
- worker/book-list.ts:62 the older reader versions come back sorted, not in meta order (reviews/s786b-b1-high.md #6)
- worker/stories.ts:1075 `freshEntry` lists one book's own folder per cover or download request (decision 9); the wording "no customer request lists the bucket" means the whole bucket for the list (reviews/s786b-b1-high.md #7)
- worker/book-list.ts:181 the kept file has no older-write guard and its tags are frozen at the write (reviews/s786b-b1-high.md #8)
- worker/compare-book-lists.mjs:138 a `JSON.parse` error from wrangler's output can quote it, and both sides take the tables' saved tags so the tag rules are not compared (reviews/s786b-b1-high.md #9)
- worker/sonos.ts:70 the edited signatures miss a space after `}` in six files (reviews/s786b-b1-high.md #10)
- worker/book-list.ts:19 every rebuild runs all ten reads (reviews/s786b-b1-high.md #11)
- worker/book-list.test.mjs:176 the kept-file test checks the read constraints per call path, not that the file's content comes only from the primary read (reviews/s786b-b1-medium.md #2)
- worker/book-sync.test.mjs:141 no table-level test has a free book with its own product id; `worker/book-list.test.mjs` proves it on the list side (reviews/s786b-b1-medium.md #3)

#### Not yet verified (part B)

- [session] With the merged Worker live: the after numbers of `GET /api/stories` with the same filters as the before ones, written beside them under B5.
- [session] With the merged Worker live: the Done-when check over 3 days of customer requests outside GB (none read the bucket for the list, median under 200 ms, 95 in 100 under 500 ms).
- [session] With the merged Worker live: a book published now is in the live list within 5 minutes, and `--verify`, `--preview-behind` and `check-schema-packs.mjs` pass live.
- [session] With the merged Worker live: after the first table update, the four free books have their `productId` again in the live list.
- [session] With the merged Worker live: `dinoreader/book-list/list-v1.json` exists in the bucket.

## Review

Findings files, part F:

- `D:/ReadTheStupidText-worktrees/reviews/s786f-high.md`: 1 important (`ClientLabelSource` not imported, the app did not compile), fixed; 4 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786f-medium.md` (check pass over the fixes): 0 important.
- `D:/ReadTheStupidText-worktrees/reviews/s786f-medium-2.md` (the CS8602 compile fix: `LabelValue` is declared before `Label`): 0 important.

## Verification

- `node .github/scripts/test-map.mjs run` is green for each part.
- After A: publish a changed book and see it in the tables at once; change one without the publish call and see it after the next hourly run.
- After B: a published book is in the live list within 5 minutes.
- After C: a request made by hand shows in `api_requests` with the right route, status and `build=test`, and each hourly update shows in `book_sync`.
- After E: `product_prices` holds a normal price of every paid book for Apple and Google in GB. A real offer is checked when the owner first runs one.
- After G: the Worker tests; the next single-book sale shows as a `store` row.

## Review

Part A (PR #2866). Findings files:

- `D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md`: high on `90f85bde0`, 3 important, all fixed in `7ecadfe98`; 4 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`: medium on the fixes, 0 important, 5 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786a-b2-medium.md`: medium on the `test-map.mjs` sync, 0 findings.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md findings 7/7 "no shipped meta holds a duplicate"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md findings 5/5 "the warning fires on every hourly run"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786a-b2-medium.md findings 0/0 "A missing lock file, the normal case in CI, still reads as free"
- Applied #1 of `D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md` (important, an unreadable book was delisted): fixed in `7ecadfe98`, confirmed by the check pass `s786a-b1-medium.md` (no separate fixer report file was given).
- Applied #2 of `D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md` (important, an older read could overwrite a product): fixed in `7ecadfe98`, confirmed by the same check pass (no separate fixer report file was given).
- Applied #4 of `D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md` (important, a failed table update switched off the verify step): fixed in `7ecadfe98`, confirmed by the same check pass (no separate fixer report file was given).
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md`): "no shipped meta holds a duplicate" - rated small, so the coordinator had it listed only; the reader versions are still taken as published at `worker/book-tables.ts:85`.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md`): "plan products are written only when some book changed" - rated small, so the coordinator had it listed only; nothing reads the table in part A, and the batch is still conditional at `worker/book-sync.ts:107`.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md`): "both draw on one subrequest budget" - rated small, so the coordinator had it listed only; the Worker's plan was not checked, and both still start at `worker/index.ts:270-271`.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-high.md`): "does not strip trailing slashes" - rated small, so the coordinator had it listed only; the function is unchanged at `.github/scripts/publish-store-books.mjs:1691-1693`.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`): "the warning fires on every hourly run" - rated small, so the coordinator had it listed only; nothing reads the listed flag in part A (`worker/book-sync.ts:96`).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`): "Wording only; no wrong data" - rated small, so the coordinator had it listed only; the log line is unchanged at `worker/book-sync.ts:96`.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`): "the outcome is only less loud" - rated small, so the coordinator had it listed only; the limit is counted at `worker/book-sync.ts:99-101`.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`): "No test covers two books sharing a product" - rated small, so the coordinator had it listed only; `BUNDLES` is empty at `worker/products.ts:27`.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s786a-b1-medium.md`): "costs a spurious red check at most" - rated small, so the coordinator had it listed only; the condition is unchanged at `.github/workflows/dino-store.yml:181`.

Part B (PR #2877). Findings files:

- `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`: high on `86355204a`, 3 important, all fixed in `39e6ef34c`; 8 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-medium.md`: medium on the fixes, 0 important, 3 small.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md findings 11/11 "No shipped input reaches this"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786b-b1-medium.md findings 3/3 "the new test would also pass"
- Applied #1 of `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md` (important, a free book listed no `productId`): fixed in `39e6ef34c`, confirmed by the check pass `s786b-b1-medium.md` (no separate fixer report file was given).
- Applied #2 of `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md` (important, a new preview waited for the next update): fixed in `39e6ef34c`, confirmed by the same check pass (no separate fixer report file was given).
- Applied #3 of `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md` (important, the kept file could come from a lagging read copy): fixed in `39e6ef34c`, confirmed by the same check pass (no separate fixer report file was given).
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "No shipped input reaches this" - rated small, so it was listed only under Small review findings.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "a count is lost, nobody is charged wrongly" - rated small, so it was listed only under Small review findings; the fix for #1 already keeps the book's own product row.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "Only differs when a pack lists its versions out of order" - rated small, so it was listed only under Small review findings.
- Skipped #7 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "This is decision 9" - rated small, so it was listed only under Small review findings.
- Skipped #8 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "Only matters during a database outage" - rated small, so it was listed only under Small review findings.
- Skipped #9 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "the tag rules are not compared" - rated small, so it was listed only under Small review findings.
- Skipped #10 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "No behaviour change" - rated small, so it was listed only under Small review findings.
- Skipped #11 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-high.md`): "no wrong answer" - rated small, so it was listed only under Small review findings.
- Applied #1 of `D:/ReadTheStupidText-worktrees/reviews/s786b-b1-medium.md` (small, an unfinished entry in the not-fixed list): fixed in `2481e7d89` (no separate fixer report file was given).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-medium.md`): "a test gap, no wrong behaviour" - rated small, so it was listed only under Small review findings.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s786b-b1-medium.md`): "behaviour is proved on the list side" - rated small, so it was listed only under Small review findings.

#### Small review findings (not fixed)

- worker/book-tables.ts:85 a duplicate in `Compatibility-Schema-Versions`, or two author names differing only in case (`worker/schema/books.sql:53`), rolls back the whole batch; no shipped meta has one (reviews/s786a-b1-high.md #3)
- worker/book-sync.ts:107 plan products are written only when some book changed or is gone (reviews/s786a-b1-high.md #5)
- worker/index.ts:271 the hourly book update shares the run's request budget with the rollup (reviews/s786a-b1-high.md #6)
- .github/scripts/publish-store-books.mjs:1692 `syncUrlOf` breaks on a trailing slash or an empty `STORE_API_URL` (reviews/s786a-b1-high.md #7)
- worker/book-sync.ts:96 an unreadable book stays listed for good and warns every hour (reviews/s786a-b1-medium.md #1)
- worker/book-sync.ts:96 "could not be read" is loose for a version that is not uploaded (reviews/s786a-b1-medium.md #2)
- worker/book-sync.ts:99 unreadable books do not count toward the more-than-half limit (reviews/s786a-b1-medium.md #3)
- worker/book-tables.ts:143 no test covers a product shared by two books (reviews/s786a-b1-medium.md #4)
- .github/workflows/dino-store.yml:181 `always()` also starts the verify step on a cancelled run (reviews/s786a-b1-medium.md #5)

#### Not yet verified

Part A, all three need the merged Worker deployed:

- [session] A real `POST /api/stories/sync` with the key succeeds, and one without it is refused.
- [session] A changed book that is published is in the tables at once.
- [session] A book changed without the publish call is in the tables after the next hourly run.
- [session] A1: how long the list's database reads take from the US, Asia and Australia. Read it from part C's `ms` and `colo` per request once part C is live, and write the times under A1. Until then B2 keeps the safe form.

Part E (PR #2879). Findings files:

- `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md`: high on `6cedc7427`, 3 important, all fixed in `09ab4ba0b` (a folder missing from the sparse checkout, the store-writes list, one currency change blocking a whole store); 4 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-medium.md`: medium on `2d4cc7edf`, the fixes only, 0 important, 2 small.

Checks: `test-map.mjs run` on `963e68a84`: `scripts-node-owner` passed on the PC (10 cases); `scripts-node`, `worker-node` and `dino-no-test-books` passed on GitHub.

#### From review (part E)

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md findings 7/7 "the run is red with no store named"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786e-b1-medium.md findings 2/2 "nothing later moves its stored currency"
- Applied #1 of `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md` (important, sparse checkout): fixed in `09ab4ba0b`, confirmed by the check pass `s786e-b1-medium.md` (no separate fixer report file was given).
- Applied #2 of `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md` (important, store-writes list): fixed in `09ab4ba0b`, confirmed by the same check pass (no separate fixer report file was given).
- Applied #3 of `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md` (important, currency change): fixed in `09ab4ba0b`, confirmed by the same check pass (no separate fixer report file was given).
- Applied #7 of `D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md` (small, paragraph order and trailing slash): the paragraph moved in `2d4cc7edf`, the slash is dropped at `.github/scripts/book-prices.mjs:395`, confirmed by the same check pass (no separate fixer report file was given).
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md`): "no shipped input gives a wrong id today" - rated small, so listed only; the note for a product read in no country was added (`.github/scripts/book-prices.mjs:416`), the back-off was not.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md`): "needs two simultaneous offers of one product with one start day" - rated small, so listed only; the key is unchanged at `.github/scripts/book-prices.mjs:80`.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s786e-b1-high.md`): "would silently end all stored offers" - rated small, so listed only; `playGet` is unchanged at `.github/scripts/book-prices.mjs:295`.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s786e-b1-medium.md`): "a currency migration (end old rows, start new ones) is not built" - rated small, so listed only.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s786e-b1-medium.md`): "No wrong data results" - rated small, so listed only; the count is unchanged at `.github/scripts/book-prices.mjs:422`.

#### Small review findings (not fixed), part E

- .github/scripts/book-prices.mjs:356 no back-off between Microsoft catalogue tries, and one market failing twice fails that store's run (reviews/s786e-b1-high.md #4)
- .github/scripts/book-prices.mjs:80 two offers of one product with the same start day share one key (reviews/s786e-b1-high.md #5)
- .github/scripts/book-prices.mjs:295 a 404 of Google's offers list reads as no offers, which ends stored offers (reviews/s786e-b1-high.md #6)
- .github/scripts/book-prices.mjs:132 a skipped country keeps its old currency until a migration is built (reviews/s786e-b1-medium.md #1)
- .github/scripts/book-prices.mjs:422 the per-store summary count leaves out skipped countries (reviews/s786e-b1-medium.md #2)

#### Known fault, part E (not fixed)

*Moved 2026-12-31 (plan cleanup) to an Outstanding work line in plan.md; it does not keep this slice open.*

- .github/scripts/book-prices.mjs, `microsoftMarket`: when `ListPrice` is below `MSRP` and the availability has no end date, the discounted amount is stored as the normal price, against E3. Neither review named it; it was found after the check pass, so it is recorded here and not fixed in this PR. The public catalogue read on 2026-12-31 (GB, DE, US, JP, TR, IN, 22 ids) had no price below `MSRP`, so no price is stored wrong today. Fix: take `MSRP` as the normal price whenever it is the higher one, still with no offer row without an end date, and change the test in `book-prices.test.mjs` that expects 790000 to 990000. Do this before a Microsoft sale is run without an end date.

#### Not yet verified (part E)

- [session] After a Workers Builds run of `main` succeeds, one run of `dino-book-prices.yml` is green and D1 `dino-stats` `product_prices` holds a normal price of every paid book for Apple and Google in GB.

#### From review (part C)

Part C (PR #2886). Findings files:

- `D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md`: high on `02d7187a`, 1 important, fixed in `f0d7388c` (the privacy page did not mention the new rows; fixed in both repos, site PR https://github.com/elinsoft-ltd/elinsoft-site/pull/29); 4 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786c-b1-medium.md`: medium on `f0d7388c`, 0 important, 2 small.
- `D:/elinsoft-site-worktrees/reviews/s786c-medium.md`: medium on the site PR, 0 important, 1 small.
- `D:/ReadTheStupidText-worktrees/reviews/s786c-check.md`: medium on the PR head after the docs commit; its result is in the PR body.

Third review: the merge gate could not match the check pass to the fix, because the fixed file `site/dino/privacy.html` was not in the PR at review 1 and this slice file changed again after the check pass.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md findings 5/5 "only a hostile or buggy client does"
- review read: D:/ReadTheStupidText-worktrees/reviews/s786c-b1-medium.md findings 2/2 "this is a completeness point only"
- review read: D:/elinsoft-site-worktrees/reviews/s786c-medium.md findings 1/1 "visiting our web pages leaves no record"
- Applied #1 of `D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md` (important, privacy page): fixed in `f0d7388c`, confirmed by the check pass `s786c-b1-medium.md` (no separate fixer report file was given).
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md`): "one row per answered request" - rated small, so listed only.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md`): "only a hostile or buggy client does" - rated small, so listed only.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md`): "no shipped path reaches the gap" - rated small, so listed only.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-high.md`): "This is existing behaviour of" - rated small, so listed only.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-medium.md`): "this is a completeness point only" - rated small, so listed only.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s786c-b1-medium.md`): "it could not be checked here" - rated small, so listed only.
- Skipped #1 (`D:/elinsoft-site-worktrees/reviews/s786c-medium.md`): "does cover those requests, hence small" - rated small, so listed only.
