### Slice 786 — Dino: the books live in database tables, the list answers at once, and the server's times reach Ninjalog

**Product:** Dino

*Planned (2026-12-30; 3 parts). Database design approved by the owner 2026-12-30: "ok, the design looks good". A, then B, then C. Owner, 2026-12-30: "this is prioroty 8" and "Slice 786 is priority 8": the night run's priority, set to 8 of 10 in `night-priorities.json`, so its parts go before every slice at the default 5.*

Owner, 2026-12-30:

- "the lost of books and every details about them should be synced to database tables. I want a proper database design in 2nf form with proper indexes. books, authors, age range, price, tags, etc. they should all be in proper tables and they should be indexed based on needs. give the db design to me before you implement it. it is enough to update them every 1 hour if the books change."
- "I have only twenty-something books, so with description and everything, I'm still shocked that it might take more than a few milliseconds to build the list."
- On the logs: "if I have timeouts or anything else like this, it should show up there."

Follows [Slice 754](754-dino-shop-always-shows-books-prices-and-buy.md) part A, which ended the crashes and made a list under 5 minutes old instant.

**Untried:** how long one D1 read takes from far away (A6 measures it; the database has one home location); whether Google Play and Microsoft give every country's price to a script (A5); whether the Worker is told when a phone hangs up before the answer (B3 is the probe)

**Analytics:** none from the app. New Ninjalog index `api_requests`, written by the Worker, one row per answered request (part B): how fast is the server, where, and did it have the list ready

**Migrations:** `worker/schema/books.sql`, new tables only, applied to `dino-stats` before the Worker that reads them is deployed

**Overlaps:** Slice 775 part E plans a `paperbacks` table and part B an Apple price file; Slice 776 part A plans author names per language in a JSON file. All three get their table here, so those parts read and write these tables instead.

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
- The tables are for what the phone cannot know or we cannot see: an iPhone's normal price beside an offer (Slice 775 part B), the website, and checking that a book has a price in a country.
- Prices are not in the book files, so the hourly book sync cannot fill them. A5 does.

### Script

```sql
CREATE TABLE languages (
  language_code TEXT PRIMARY KEY,               -- 'en', 'fa'
  list_order    INTEGER NOT NULL UNIQUE         -- older apps read only the first 20
) WITHOUT ROWID;

CREATE TABLE age_ranges (
  age_range_id INTEGER PRIMARY KEY,
  age_min      INTEGER NOT NULL,
  age_max      INTEGER NOT NULL,
  UNIQUE (age_min, age_max),
  CHECK (age_min BETWEEN 0 AND 18 AND age_max BETWEEN age_min AND 18)
);

CREATE TABLE books (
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
  added_at          TEXT,                       -- ISO 8601, UTC (or a date for older books)
  has_cover         INTEGER NOT NULL DEFAULT 0 CHECK (has_cover IN (0, 1)),
  inside_pictures   INTEGER NOT NULL DEFAULT 0 CHECK (inside_pictures BETWEEN 0 AND 3),
  is_listed         INTEGER NOT NULL DEFAULT 1 CHECK (is_listed IN (0, 1)),
  source_hash       TEXT NOT NULL,              -- the sync writes a book only when this changes
  updated_at        TEXT NOT NULL
) WITHOUT ROWID;
CREATE INDEX ix_books_listed_added ON books (is_listed, added_at DESC);
CREATE INDEX ix_books_age_range    ON books (age_range_id);

CREATE TABLE book_texts (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  title         TEXT,
  blurb         TEXT,
  credit_line   TEXT,
  PRIMARY KEY (book_id, language_code)
) WITHOUT ROWID;

CREATE TABLE authors (
  author_id INTEGER PRIMARY KEY,
  name      TEXT NOT NULL UNIQUE COLLATE NOCASE
);
CREATE TABLE author_names (
  author_id     INTEGER NOT NULL REFERENCES authors ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  name          TEXT NOT NULL,
  PRIMARY KEY (author_id, language_code)
) WITHOUT ROWID;
CREATE TABLE book_authors (
  book_id   TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  author_id INTEGER NOT NULL REFERENCES authors,
  position  INTEGER NOT NULL,
  PRIMARY KEY (book_id, author_id)
) WITHOUT ROWID;
CREATE INDEX ix_book_authors_author ON book_authors (author_id, book_id);

CREATE TABLE themes (
  theme_code TEXT PRIMARY KEY                   -- 'bedtime', 'animals', 'funny', 'fairy-tales'
) WITHOUT ROWID;
CREATE TABLE book_themes (
  book_id    TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  theme_code TEXT NOT NULL REFERENCES themes,
  position   INTEGER NOT NULL,
  PRIMARY KEY (book_id, theme_code)
) WITHOUT ROWID;
CREATE INDEX ix_book_themes_theme ON book_themes (theme_code, book_id);

CREATE TABLE tags (
  tag_code TEXT PRIMARY KEY,                    -- 'New', 'KidsFavourite', 'Popular'
  priority INTEGER NOT NULL UNIQUE
) WITHOUT ROWID;
CREATE TABLE book_tags (
  book_id  TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  tag_code TEXT NOT NULL REFERENCES tags,
  PRIMARY KEY (book_id, tag_code)
) WITHOUT ROWID;
CREATE INDEX ix_book_tags_tag ON book_tags (tag_code, book_id);

CREATE TABLE book_sound_versions (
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
CREATE TABLE book_sound_older_readers (
  book_id        TEXT NOT NULL,
  language_code  TEXT NOT NULL,
  reader_version INTEGER NOT NULL,
  PRIMARY KEY (book_id, language_code, reader_version),
  FOREIGN KEY (book_id, language_code) REFERENCES book_sound_versions ON DELETE CASCADE
) WITHOUT ROWID;

CREATE TABLE products (
  product_id  TEXT PRIMARY KEY,                 -- the id in Apple, Google and Microsoft
  kind        TEXT NOT NULL CHECK (kind IN ('book', 'bundle', 'print', 'plan')),
  price_group TEXT                              -- 'standard'; null for a product with its own price
) WITHOUT ROWID;
CREATE TABLE product_books (
  product_id TEXT NOT NULL REFERENCES products ON DELETE CASCADE,
  book_id    TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  PRIMARY KEY (product_id, book_id)
) WITHOUT ROWID;
CREATE INDEX ix_product_books_book ON product_books (book_id, product_id);

CREATE TABLE store_countries (
  store_code    TEXT NOT NULL CHECK (store_code IN ('apple', 'google', 'microsoft')),
  country_code  TEXT NOT NULL,                  -- 'GB'
  currency_code TEXT NOT NULL,                  -- 'GBP'
  PRIMARY KEY (store_code, country_code)
) WITHOUT ROWID;
CREATE TABLE product_prices (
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
CREATE INDEX ix_product_prices_country ON product_prices (store_code, country_code, product_id);

CREATE TABLE paperbacks (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  language_code TEXT NOT NULL REFERENCES languages,
  url           TEXT NOT NULL,
  updated_at    TEXT NOT NULL,
  PRIMARY KEY (book_id, language_code)
) WITHOUT ROWID;
```

## Decisions (by the planning session, 2026-12-30)

1. The tables are the source for the list. The bucket stays the source of the files, and the publish job does not change.
2. The sync runs on the hourly cron that exists and writes a book only when its `source_hash` changed. Books that are gone get `is_listed = 0`; rows are kept.
3. A finished list is kept in each location and served at once for up to 1 hour, refreshed after the answer. Older or missing: one read of the tables, all queries in one batch, so one trip in place of about 11. A change can so take up to 2 hours to reach a phone.
4. Covers, downloads and paid checks keep reading the bucket fresh, as in Slice 754.
5. `book_tags` replaces reading `store_tags`. New depends on the date, so the hourly sync works it out again; the other two stay daily.

## Work items

**A. The tables, the sync and the list**
**Touches, part A:** `worker/schema/books.sql` (new) (over 20 lines), `worker/book-tables.ts` (new) and its test (over 20 lines), `worker/book-sync.ts` (new) and its test (over 20 lines), `worker/stories.ts` (over 20 lines), `worker/store-tags.ts` (over 20 lines), `worker/index.ts` (under 20 lines), `worker/alexa.ts` (under 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines), `docs/DEPLOYING.md` (under 20 lines)

**Waits for:** none

- [ ] **A1.** `worker/schema/books.sql` as above, applied by the schema step of the deploy or by hand first.
- [ ] **A2.** The sync: read the bucket as today's build does, compare hashes, write the changed books in one transaction. It writes nothing when a read fails, when it finds no book, or when more than half of the listed books are gone; each logs one line. The time and result of the last run go in the existing `meta` table.
- [ ] **A3.** The list, Sonos and Alexa read the tables. No customer request lists the bucket any more. If D1 cannot be read, the last kept list is served, whatever its age.
- [ ] **A4.** Before the switch, compare the list built from the bucket with the one from the tables for every live book: same books, order and fields. Any difference stops the switch.
- [ ] **A5.** Prices: probe what each store's API gives a read-only script per country, write it here, then a daily job fills `store_countries` and `product_prices`. Slice 775 part B's job writes these in place of its file. A failed read leaves the old rows.
- [ ] **A6.** Tests: an unchanged book writes no row; a changed title changes one book's rows; a removed book leaves the list; a half-read bucket changes nothing; two writers keep their order; the sync and the hourly rollup both run when one fails. Before and after the deploy, read the Cloudflare numbers of *Found* and write both here.

**Done when**, over 3 days of customer requests outside GB: none read the bucket for the list, the median is under 100 ms and 95 in 100 are under 500 ms.

**B. The server's times and errors in Ninjalog**
**Touches, part B:** `worker/api-timing.ts` (new) and its test (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories.ts` (under 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `worker/CLAUDE.md` (under 20 lines)

**Waits for:** A

- [ ] **B1.** One row per answered request to index `api_requests`: `route` (a closed list: `stories`, `app_config`, `cover`, `inside`, `download`, `audio`, `preview`), `status`, `ms` (from the request's start to the answer's headers, never the work after it), `source` for the list (`isolate`, `location`, `database`, `none`), `country`, `colo`, `client` (`ios`, `android`, `windows`, `speaker`, `test`, `other`; curl, node and emulators are `test`).
- [ ] **B2.** Sent after the answer through `postDocumentToIndex` with its 3 s limit and the same on/off switch as today. A failure never changes an answer. No IP, no user agent text, no book id, no session.
- [ ] **B3.** Probe: does the Worker learn that the phone hung up (`request.signal`)? If yes, such a request is a row with `outcome` = `client_gone` and its `ms`; if no, write that here and read hang-ups from Cloudflare only.
- [ ] **B4.** Tests: the closed lists, a row for a 503, a thrown error is a row with status 500, nothing sent with the switch off, no field beyond the list above. Check whether the privacy page needs a line for server timings.

**C. Dashboard and alerts**
**Touches, part C:** no code; the Ninjalog dashboard `api-health` and its alerts

**Waits for:** B

Start condition: part B has been live for a day, so C2 has rows to test against. A session that starts earlier ends with a `no-try` line.

- [ ] **C1.** On the Ninjalog dashboard `api-health` (built 2026-12-30 from what phones report): median and 95th percentile of `ms` by route and by country, share of lists by `source`, 5xx by route, hang-ups. All without `client=test`.
- [ ] **C2.** Alerts over 24 hours, beside `api-timeouts-24h` and `api-errors-24h`: more than 2 answers of 500 or above; the list's 95th percentile over 1 s; no successful book sync for 3 hours. Backtest each on the first day's rows and adjust the numbers before saving.

## Verification

- `node .github/scripts/test-map.mjs run` is green for each part.
- After A: change a book and see it in the tables after the next hourly run, and in the list within 2 hours.
- After B: a request made by hand shows in `api_requests` with the right route, status and `client=test`.
