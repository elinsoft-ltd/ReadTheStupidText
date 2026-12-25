### Slice 747 — Dino: the store book job retries a failed upload
**Product:** Dino

*Planned (2026-12-25, moved out of Outstanding work by the plan cleanup; from Slice 711). No outside waits.*

**Untried:** whether wrangler already retries an R2 upload itself (item 1)

**Touches:** `.github/scripts/publish-store-books.mjs` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines)

**Analytics:** none: a CI publish script, nothing a user sees changes.

**Why.** One Cloudflare R2 502 failed one book's upload in run 51393806015 (Slice 711), and that book waited for the next run. `putToBucket` and `putToFreeBucket` run wrangler once and throw on a non-zero status; `runUploads` catches per book and skips the rest of that book's files (read on `origin/main`, 2026-12-25).

**Work items**

- [ ] 1. (probe) Check whether wrangler retries an R2 upload itself (context7 and the failed run's log). Write the answer here.
- [ ] 2. Unless it already does, retry each upload and free-bucket copy a few times with a wait between tries, then fail as today. Keep the order (`meta.json` last).
- [ ] 3. Tests: a put that fails once then succeeds publishes the book; a put that always fails still fails that book only.
