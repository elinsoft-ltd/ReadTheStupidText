### Slice 747 — Dino: the store book job retries a failed upload
**Product:** Dino

*In progress (claimed).*

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines)

**Analytics:** none: a CI publish script, nothing a user sees changes.

**Why.** One Cloudflare R2 502 failed one book's upload in run 51393806015 (Slice 711), and that book waited for the next run. `putToBucket` and `putToFreeBucket` run wrangler once and throw on a non-zero status; `runUploads` catches per book and skips the rest of that book's files (read on `origin/main`, 2026-12-25).

**Work items**

1. [x] (probe) Check whether wrangler retries an R2 upload itself (context7 and the failed run's log). **Answer (read 2026-12-26, installed wrangler 4.177.0 after `npm ci`, `wrangler-dist/cli.js`):** it does not. `r2 object put --remote` calls `putRemoteObject` (line 210752), which calls `fetchR2Objects` (line 36669); that throws an `APIError` on any non-ok answer other than 404 and has no retry. `retryOnAPIFailure` exists but the R2 put never uses it. Context7 had nothing on it, and the log of run 51393806015 is gone (the API answers 404, 2026-12-26).
2. [x] Unless it already does, retry each upload and free-bucket copy a few times with a wait between tries, then fail as today. Keep the order (`meta.json` last).
3. [x] Tests: a put that fails once then succeeds publishes the book; a put that always fails still fails that book only.
