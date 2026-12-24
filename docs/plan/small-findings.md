# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

The lines open on 2026-12-21 are planned in Slice 704 (`docs/plan/slices/704-dino-small-review-findings.md`); those added after it, up to 2026-12-23, in Slice 719 (`docs/plan/slices/719-dino-small-review-findings-since-704.md`).

### Slice 717: Dino: Chinese books play with no voice on every app older than 1.149.9

- `StoreCatalogLanguageLimitTests.cs:1`: no test asserts `languagesCut` above 0 (the cut branches at `StoreCatalog.cs:251` and `:330`).
- `StoreClient.cs:417`: the B4 trace leaves out one edge: a failed try with no recorded listed version is retried at the hourly tick or at once on opening the book.
- `StoreCatalog.cs:114` and `:117`: the comments still name `MAX_TITLE_LANGUAGES` and `MAX_AUDIO_LANGUAGES`, now `MAX_LANGUAGES_PER_MAP`.
- `.claude/test-map.json:151`: a change to only `worker/stories.ts` does not pick `StoreCatalogLanguageLimitTests`, which compares the app limit with the Worker limit.
- worker/catalogue.test.mjs:10 The test's own copy of the 21 codes still lists `ko` after `uk` (compared after `.sort()`, so it still passes), and the comment above it says 15 languages (reviews/s717c-medium.md #1)
- site/dino/books.html:215 The comment above `LANGUAGE_ORDER` says fifteen languages by total speakers; there are 21 and Korean is last by the Slice 717 part C rule (reviews/s717c-high.md #1)
