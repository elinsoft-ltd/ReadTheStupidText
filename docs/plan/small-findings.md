# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. The lines open on 2026-12-30 are in Slice 780. A new section goes below, newest first.

The 359 lines open on 2026-12-31 are in [Slice 794](slices/794-dino-leftovers-of-night-1230.md), part B.

### Slice 791: Dino: the old Mac TestFlight upload job is removed

- .github/workflows/release-dino.yml:543 The upload step's comment counts against a job limit of 75; the limit is 85. Not fixed (small). (reviews/s791-b1-high.md #1)
- .github/workflows/release-dino.yml:71 The push path list and `RELEASE_FILES` still hold `testflight-upload.sh`, so a change to only that script starts a Dino release run. Not fixed (small). (reviews/s791-b1-high.md #4)
- .github/scripts/rerun-no-runner.test.mjs:15 `MAC_IN_CALLED_WORKFLOW` is hard-coded and would stay green if `release-dino` stopped calling a Mac workflow. Not fixed (small). (reviews/s791-b1-high.md #5)
- .github/scripts/asc-confirm-build.mjs:9 The `--check` mode has no caller left. Not fixed (small). (reviews/s791-b1-high.md #8)

### Slice 790: Dino: unreleased iOS builds and unstamped test builds stay out of the production usage counts

- worker/events/public-version.ts:108 a failed Apple lookup is not cached, so each iOS batch that needs it asks again, up to 2 s each time (reviews/s790-high.md #1)
- worker/events/public-version.ts:8 the lookup URL names no `country`, and Apple's lookup can lag a release, so real users of a just-released version count in beta until it catches up (accepted cost in decision 1) (reviews/s790-high.md #2)
- worker/events/batch.ts:205 an App Review or TestFlight install whose version is equal to or below the public one still counts in production (reviews/s790-high.md #3)

### Slice 786: Dino: the books live in database tables, the list answers at once, and the server's times reach Ninjalog

- worker/book-tables.ts:85 a duplicate in `Compatibility-Schema-Versions`, or two author names differing only in case (`worker/schema/books.sql:53`), rolls back the whole batch; no shipped meta has one (reviews/s786a-b1-high.md #3)
- worker/book-sync.ts:107 plan products are written only when some book changed or is gone (reviews/s786a-b1-high.md #5)
- worker/index.ts:271 the hourly book update shares the run's request budget with the rollup (reviews/s786a-b1-high.md #6)
- .github/scripts/publish-store-books.mjs:1692 `syncUrlOf` breaks on a trailing slash or an empty `STORE_API_URL` (reviews/s786a-b1-high.md #7)
- worker/book-sync.ts:96 an unreadable book stays listed for good and warns every hour (reviews/s786a-b1-medium.md #1)
- worker/book-sync.ts:96 "could not be read" is loose for a version that is not uploaded (reviews/s786a-b1-medium.md #2)
- worker/book-sync.ts:99 unreadable books do not count toward the more-than-half limit (reviews/s786a-b1-medium.md #3)
- worker/book-tables.ts:143 no test covers a product shared by two books (reviews/s786a-b1-medium.md #4)
- .github/workflows/dino-store.yml:181 `always()` also starts the verify step on a cancelled run (reviews/s786a-b1-medium.md #5)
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
- worker/index.ts:269 a wrong-key, no-key or GET call to `/api/stories/sync` still gets an `api_requests` row (route `sync`, 401 or 405); only the `book_sync` row is skipped (reviews/s786c-b1-high.md #2)
- worker/api-timing.ts:66 any path under `/api/` that matches no route is an `other` row sent whole, so a scanner's volume maps one to one onto Ninjalog rows (reviews/s786c-b1-high.md #3)
- worker/api-timing.ts:184 a signal already aborted when the listener is added never fires, so that request would be recorded `answered`; no shipped path reaches it (reviews/s786c-b1-high.md #4)
- worker/book-sync.ts:184 (the unguarded throw was there before this slice) `timedBookSync` has no guard around `runBookSync`, so a rejection in `keepList` or `writeMeta` sends no `book_sync` row (reviews/s786c-b1-high.md #5)
- site/dino/privacy.html:209 the new paragraph names the records about requests, not the `book_sync` rows, which hold nothing about a person (reviews/s786c-b1-medium.md #1)
- docs/plan/slices/786-dino-books-in-database-tables.md:376 that review could not check the twin page in elinsoft-site; the site review has since compared the two and found them matching (reviews/s786c-b1-medium.md #2)
- src/pages/dino/privacy.astro:208 (elinsoft-site) "(not web page visits)" can read as if a web page visit leaves no record, though the pages' own `/api/` requests get a row; the same wording is at `site/dino/privacy.html:209` (D:/elinsoft-site-worktrees/reviews/s786c-medium.md #1)
- .github/scripts/book-prices.mjs:356 no back-off between Microsoft catalogue tries, and one market failing twice fails that store's run (reviews/s786e-b1-high.md #4)
- .github/scripts/book-prices.mjs:80 two offers of one product with the same start day share one key (reviews/s786e-b1-high.md #5)
- .github/scripts/book-prices.mjs:295 a 404 of Google's offers list reads as no offers, which ends stored offers (reviews/s786e-b1-high.md #6)
- .github/scripts/book-prices.mjs:132 a skipped country keeps its old currency until a migration is built (reviews/s786e-b1-medium.md #1)
- .github/scripts/book-prices.mjs:422 the per-store summary count leaves out skipped countries (reviews/s786e-b1-medium.md #2)
- src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashSender.cs:42 the user-report label is a static set only by constructing a sender. Not fixed: small, and the review found the shipped path labelled (reviews/s786f-high.md #3)
- tests/Dino/DinoReader.Tests/ClientLabelTests.cs:85 the source scan finds a client only by the text `Http.SendAsync(` or `ClientFor().SendAsync(`. Not fixed: small, and all seven known clients are found and labelled today (reviews/s786f-high.md #4)
- src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageGate.cs:33 the label is added only to https requests to the exact own host, so Debug runs that post to a local http stub never carry it, and the public `ClientLabelSource` shares a file with `UsageGate`. Not fixed: small; F1 sends the label only to our own server and no shipped path is affected (reviews/s786f-high.md #5)
- worker/store-notifications/books.ts:22 the listing has no page ceiling, so many list pages and one `get` per book run in one webhook (reviews/s786g-medium.md #1)
- worker/store-notifications/books.ts:40 (older than this diff) any `get` or `json()` failure in `productOf`, a passing R2 error too, gives null instead of a 503 retry (reviews/s786g-medium.md #2)
- worker/store-notifications.test.mjs:394 the `pagingBucket` mock ignores `prefix`, and no test asserts the number of list calls or the `limit` (reviews/s786g-medium.md #3)
- worker/store-notifications/books.ts:28 a listing that returns a fresh cursor forever is not stopped, only an exact repeat is (reviews/s786g-medium.md #4)
- docs/plan/slices/786-dino-books-in-database-tables.md:358 G1 was ticked while part G's status line still read in progress; the line now reads Built (reviews/s786g-medium.md #5)
