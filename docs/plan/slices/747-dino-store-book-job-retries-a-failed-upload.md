### Slice 747 — Dino: the store book job retries a failed upload
**Product:** Dino

*Plan cleanup 2026-12-26: PR #2629 is merged (2026-12-26 20:13 UTC), all three work items are on `main` and the `release-scripts` run on `43f49f42f` passed (1150 tests, 0 fail). Verdict: close; the Watch line moved to plan.md's Outstanding work.*

*Built 2026-12-26, merged as PR #2629 (860d096f9); not released yet; not yet exercised live, see the Watch line below.*

*Plan cleanup 2026-12-27: "not released yet" above needs no release, since `dino-store.yml` runs the script from `main`: completed runs 52045633065, 52087921257 and 52095804716 had 860d096f9 and their logs hold no "failed on try" line. Not yet exercised; the Watch line stays.*

*Plan cleanup 2026-12-31: the logs of 24 more completed `dino-store.yml` runs (2026-12-27 15:59 to 2026-12-31 02:20 UTC) hold no "failed on try" line (one cancelled run has no log; runs 52955616570 and 52961664264 were still running or pending). Not yet exercised; the Watch line stays.*

*Plan cleanup 2027-01-02: the logs of 18 more completed `dino-store.yml` runs (52955616570 to 53276935604) hold no "failed on try" line (cancelled run 53208801719 has no log; run 53285914950 was still running). Not yet exercised; the Watch line stays.*

**Touches:** `.github/scripts/publish-store-books.mjs` (over 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines)

**Analytics:** none: a CI publish script, nothing a user sees changes.

**Why.** One Cloudflare R2 502 failed one book's upload in run 51393806015 (Slice 711), and that book waited for the next run. `putToBucket` and `putToFreeBucket` run wrangler once and throw on a non-zero status; `runUploads` catches per book and skips the rest of that book's files (read on `origin/main`, 2026-12-25).

**Work items**

1. [x] (probe) Check whether wrangler retries an R2 upload itself (context7 and the failed run's log). **Answer (read 2026-12-26, installed wrangler 4.177.0 after `npm ci`, `wrangler-dist/cli.js`):** it does not. `r2 object put --remote` calls `putRemoteObject` (line 210752), which calls `fetchR2Objects` (line 36669); that throws an `APIError` on any non-ok answer other than 404 and has no retry. `retryOnAPIFailure` exists but the R2 put never uses it. Context7 had nothing on it, and the log of run 51393806015 is gone (the API answers 404, 2026-12-26).
2. [x] Unless it already does, retry each upload and free-bucket copy a few times with a wait between tries, then fail as today. Keep the order (`meta.json` last).
3. [x] Tests: a put that fails once then succeeds publishes the book; a put that always fails still fails that book only.

**Built.** `putWithRetries` in `.github/scripts/publish-store-books.mjs` wraps both `putToBucket` and `putToFreeBucket`: 3 tries (`PUT_TRIES`), waits of 5 s then 15 s (`PUT_WAIT_SECONDS`), one log line per retry, then the last error is thrown unchanged, so the book fails as before and `meta.json` still goes last. Four "Slice 747" tests are in `publish-store-books.test.mjs`.

*Changed while building:* nothing beyond the Touches size (the script change is over 20 lines).

**Checks** (on `43f49f42f`): the `scripts-node` GitHub job passed (1150 tests, 1148 pass, 0 fail, 2 skipped) and `scripts-node-owner` passed. No device check applies (CI script).

*Watch* (moved to plan.md's Outstanding work, 2026-12-26): no real Cloudflare 502 has hit the new code; the first one shows in the store book job's log as "Upload of <key> failed on try 1 of 3".

#### From review

review read: D:/ReadTheStupidText-worktrees/reviews/s747-medium.md findings 1/1 "so the real `putToBucket` and `putToFreeBucket` wrapping is never run"

Cloud review, medium, on `43f49f42f`: 0 important, 1 small.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s747-medium.md`): "The tests build their own `put` from `putWithRetries`" - marked small and not promoted; only important findings are fixed.

review read: D:/ReadTheStupidText-worktrees/reviews/s747-high.md findings 3/3 "one 502 on a read can still fail a book"

High review on `2b0f42ef1` (the change is 105 code lines with its tests, over the limit for a medium review alone): 0 important, 3 small.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s747-high.md`): "Bucket reads made during an upload are not retried" - marked small; older than this slice and outside its work items.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s747-high.md`): "A put that keeps failing now costs 3 wrangler runs and 20 s" - marked small; a slower run, no wrong result.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s747-high.md`): "Test gap, already listed in the slice file" - marked small; the same finding as medium #1.

The medium reviewer's notes, not findings: a failure that can never succeed (missing file, bad credentials) now waits 20 s before failing; a wrangler killed by a signal still reports "status null".

#### Small review findings (not fixed)

- 3 lines, moved to docs/plan/small-findings.md.
