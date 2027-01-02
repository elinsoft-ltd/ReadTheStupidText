-- Slice 786 part A: the Dino books as tables (design approved by the owner, 2026-12-30). New tables only, so the deploy may run it any number of times.
-- The book update (worker/book-sync.ts) fills them; nothing reads them yet. Never alter a table here: a new column needs its own step first (docs/DEPLOYING.md).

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

-- Slice 806 part A: the editions of a book (worker/book-editions.ts). New table only. The book update stores each good `edition-<time>.json` of a book's folder here as it is checked
-- (never deleted); the list reads it on its own, so a Worker deployed before this table exists lists every book exactly as before.
CREATE TABLE IF NOT EXISTS book_editions (
  book_id    TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  edition_id TEXT NOT NULL,                     -- '20270101T211330Z', the time in the file's name
  body       TEXT NOT NULL,                     -- the checked edition as JSON
  PRIMARY KEY (book_id, edition_id)
) WITHOUT ROWID;

-- Slice 789 part B: when things last changed, for the books API (worker/books-api.ts, worker/book-dates.ts). New tables only.
-- `reader_schema` 0 means every reader (a change all readers see: the book's own rows, its tags, a writer's names, a removal); 1 and up is one reader schema (Slice 806: the
-- edition that schema gets). A book's last change for a request is the newest of its rows for 0 and for the request's schema, and of books.updated_at, so a book that has no row yet still has a date.
CREATE TABLE IF NOT EXISTS book_changes (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  reader_schema INTEGER NOT NULL CHECK (reader_schema >= 0),
  changed_at    TEXT NOT NULL,                  -- ISO 8601, UTC, ends in Z
  PRIMARY KEY (book_id, reader_schema)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS ix_book_changes_time ON book_changes (changed_at);

-- One row per file of a book and reader schema still allowed: cover, book file in its three picture sizes, preview, inside pictures, and sound and preview sound per language.
-- `signature` says which file it is (`v<version>`, or the cover's own marker); `changed_at` moves only when the signature, size or format differs.
CREATE TABLE IF NOT EXISTS book_file_dates (
  book_id       TEXT NOT NULL REFERENCES books ON DELETE CASCADE,
  reader_schema INTEGER NOT NULL CHECK (reader_schema >= 1),
  kind          TEXT NOT NULL,                  -- 'cover', 'book', 'book_hd', 'book_quick', 'preview', 'inside_1'..'inside_3', 'sound', 'preview_sound'
  language_code TEXT NOT NULL DEFAULT '',       -- '' for a file with no language
  signature     TEXT NOT NULL,
  bytes         INTEGER,
  format        INTEGER,                        -- the reader format of a sound or book file
  changed_at    TEXT NOT NULL,
  PRIMARY KEY (book_id, reader_schema, kind, language_code)
) WITHOUT ROWID;

-- The closed lists, filled "insert or ignore" on every run. worker/book-tables.test.mjs compares them with the lists in the code.
-- Languages: the 20 older apps read first (OLDER_APP_LANGUAGES), then the newer ones (NEWER_APP_LANGUAGES), in that order.
INSERT OR IGNORE INTO languages (language_code, list_order) VALUES
  ('en', 1), ('ar', 2), ('da', 3), ('de', 4), ('es', 5), ('fa', 6), ('fi', 7), ('fr', 8), ('it', 9), ('ja', 10),
  ('nb', 11), ('nl', 12), ('pl', 13), ('pt', 14), ('ro', 15), ('ru', 16), ('sv', 17), ('tr', 18), ('uk', 19), ('zh', 20),
  ('ko', 21), ('hi', 22);
INSERT OR IGNORE INTO themes (theme_code) VALUES ('bedtime'), ('animals'), ('funny'), ('fairy-tales');
INSERT OR IGNORE INTO tags (tag_code, priority) VALUES ('New', 1), ('KidsFavourite', 2), ('Popular', 3);
