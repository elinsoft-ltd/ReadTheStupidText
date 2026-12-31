### Slice 570 — Dino: free books and their audio come through Cloudflare's CDN with regional copies
**Product:** Dino

*Plan-cleanup check 2026-12-31 12:21 UTC (purge-path Watch line, stays): the logs of 24 completed `dino-store.yml` runs from 52134085615 (2026-12-27) to 52885498657 (2026-12-31 02:20Z) hold no "removed N file(s) of" and no "could not be deleted or purged". Unfired; `deletePaidPublicFiles` is still unproven.*

*Plan-cleanup check 2026-12-27 16:12 UTC: purge path still unfired. `dino-store.yml` runs 52045633065, 52087921257 and 52095804716 (all success, 2026-12-27) log no "removed N file(s) of" and no "could not be deleted or purged"; run 52134085615 was still in progress. The Watch line stays.*

*Built; merged as PR #1800 (d5421b615), PR #1819 (baad8f9f2) and docs PR #1866 (80b5695d1); live read-back 2026-12-11 done, the S21 download and the ETag compare are not yet verified (unverified.md). Code merged 2026-12-10 as PR #1800 (d5421b615); PR #1819 (baad8f9f2) later made the backfill script use CI's `book.json` access rule and skip stories with no `book.json`, and fixed the cache rule in `setup.mjs` (commit message and the night's index brief; not re-read in the code). Items 1, 3 and 7 are unticked on purpose and wait on the owner's go for the live Cloudflare setup (see Not yet verified). Planned 2026-12-09; rewritten 2026-12-10 after the owner chose option 2 ("do option 2."). The options they chose from: 1 a copy in each city's cache, 2 the CDN with regional copies for free books only (free plan), 3 the CDN for all books with signed links (Pro plan, $20-25 a month), 4 a second bucket outside Europe, 5 drop it. The design below (a separate public bucket, the Worker fetching through it) was decided by the planning session, not by the owner.*

*Plan-cleanup check 2026-12-10 22:40 (verdict: keeps open, items 1, 3, 7 only). The owner already gave the go: "Slice 570 do it in chrome" (2026-12-10 10:34, `user-says`), so "waits on the owner's go" above is stale. Live: bucket `dino-free-files` exists (`wrangler r2 bucket info`: created 2026-12-10T10:43Z, WEUR); `files.elinsoft.co.uk` answers from Cloudflare (404 for an unknown key, so the domain is bound). Not readable here: the cache rule, Tiered Cache, whether the backfill copied any file (no setup read-back or backfill count is written in this file). `dino-store.yml` failures were two different faults, both fixed: run 48517936234 (09:45Z) "listing dino-free-files answered 404" = bucket missing, gone since the bucket was created at 10:43Z; run 48592063085 (16:23Z) "zone elinsoft.co.uk not found (200)" = the upload token had no Zone Read/Cache Purge, fixed by 925b2dc16 (separate `CLOUDFLARE_PURGE_TOKEN`, `.github/workflows/dino-store.yml:45`). Run 48661465649 (22:21Z, sha 4e898485b) succeeded, but it uploaded nothing ("19 built: 0 uploaded, 19 up to date") and its log shows no public-bucket line, so the delete-and-purge path was not shown to pass in CI with a real purge; fixed by cause, not proved by that run. The "missing bucket is nothing to delete" change was never needed once the bucket exists.*

*Plan-cleanup check 2026-12-25 (purge-path Watch line, stays): the 6 `dino-store.yml` runs listed from 2026-12-24 20:00Z to 2026-12-25 (51657514852, 51710509321, 51770792083, 51773760562, 51821659012, 51841310564, all success) have no "removed N file(s) of" and no "could not be deleted or purged" line. `deletePaidPublicFiles` is still unproven.*

*Plan-cleanup check 2026-12-09 (first version): nothing built. The Ninjalog read a week after the deploy is a Watch line in `plan.md`.*

**Touches:** `worker/stories.ts`, `worker/download-keys.mjs`, `worker/stories-cdn.test.mjs` (new), `worker/stories.test.mjs`, `worker/CLAUDE.md`, `tools/dino/upload-store-story.ps1`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tools/dino/free-cdn/` (new)

## Why

Read 2026-12-09/10:
- Every book package, quick package, high-res package and audio pack is read from R2 (`readthestupidtext-downloads`, location **WEUR**, `wrangler r2 bucket info` 2026-12-10) by the Worker on every request. There is no cache (no `cf-cache-status` on the answers), so a phone in Japan or the US waits for a trip to Western Europe each time.
- Both zones (`elinsoft.co.uk`, `sirous.uk`) are on the Cloudflare **Free** plan. Smart Tiered Cache is `off` and `editable: true` on `elinsoft.co.uk` (API, 2026-12-10). With it on, one regional Cloudflare hub fetches a file from Europe once and the cities in that region get it from the hub.
- Cloudflare docs (via the `library-docs` agent, 2026-12-10): a Worker reading R2 through its binding never uses the CDN cache. A Worker `fetch()` of a URL on a zone with `cf: { cacheEverything: true, cacheTtl }` does, Tiered Cache included. An R2 bucket on a custom domain is public: anyone can read any key in it.
- The apps accept download URLs only on `https://dinoreader.sirous.uk/api/stories...` and never follow a redirect (`StoreClient.Resolve`, `StoreClient.cs:1090-1096`). So the app URLs must not change: the Worker stays in front and fetches through the CDN. That way installed apps (1.136.x) get the faster downloads with no app update.
- The Ninjalog baseline for the Watch: `wait_shown` with `getting_file:>20` from 2026-12-02 to 12-09 counted SE 7, SA 6, DE 3, NL 2 and MX 2.
- **Result read 2026-12-21 (Analytics Engine SQL, `dino_usage` blob1='wait_shown', blob9='getting_file:>20', blob10 = country, from 2026-12-11):** DE 2, RU 2, MY 2, SE 2, then JP, AU, IN, ZA 1 each (top 8 rows); SA, NL and MX have none above 1. Against the 8-day baseline (SE 7, SA 6, DE 3, NL 2, MX 2) the former worst countries dropped (SE 7 to 2, SA 6 to at most 1). Watch closed.

## Decisions

- Owner, 2026-12-10: option 2, **free books only**. Paid books keep today's path exactly: purchase check, then R2 through the binding, no public copy anywhere.
- Decided by the planning session: free files go into a **separate public bucket** (`dino-free-files`, custom domain `files.elinsoft.co.uk`), never into a public view of the main bucket. Paid keys follow a guessable pattern (`dinoreader/stories/<id>/story-v<n>.dino`), so the main bucket must stay private.

## Work

- [x] 1. (**Live read-back 2026-12-11, dry run with the read token:** `bucket dino-free-files: exists`, `custom domain files.elinsoft.co.uk: bound`, `r2.dev public URL: off`, `smart tiered cache: on`, `cache rule: present`; the owner's go was "Slice 570 do it in chrome", 2026-12-10, and the setup was applied that day.) Setup script `tools/dino/free-cdn/setup.mjs` (new), using the Cloudflare API with a token from `D:\secrets` (`manage-secrets`). It is idempotent and prints what it changed. It does four things:
  - creates the bucket `dino-free-files` with location hint WEUR;
  - binds the custom domain `files.elinsoft.co.uk` and keeps `r2.dev` off;
  - turns Smart Tiered Cache on for `elinsoft.co.uk`;
  - adds one Cache Rule: host `files.elinsoft.co.uk`, cache everything, edge TTL 30 days (every file name carries its version and is never overwritten).

  The build runs it once and writes the API's read-back here.
- [x] 2. Copying: `upload-store-story.ps1` and `publish-store-books.mjs` copy every file of a **free** book (package, quick, high-res, every audio pack, cover) to `dino-free-files` under the same key, before `meta.json` goes up, as today. A book that turns paid or is delisted has its files deleted from the public bucket in the same run. Test the copy and delete rules in `publish-store-books.test.mjs`.
- [x] 3. Backfill once: copy today's free books' current and one-behind versions (the one-behind rule, `worker/CLAUDE.md`) with the same script. Write the count here. **Read 2026-12-11 (dry run, read token):** `node tools/dino/free-cdn/backfill.mjs` printed `copied 0, skipped 105, failed 0, missing 4, books 4`: nothing is left to copy (the 4 free books' files are already in `dino-free-files`; the 4 "missing" are known one-behind keys with no private object).
- [x] 4. Worker: for a free book, after today's checks (the version, size and language rules, the 404s), `fetch("https://files.elinsoft.co.uk/<key>", { cf: { cacheEverything: true, cacheTtl: 2592000 } })` and pass the body on with today's headers.
  - If that fetch fails or answers non-200, fall back to the R2 binding, as today, and report the fallback (`FallbackArea`-style worker log, `worker/CLAUDE.md`).
  - Paid books never take this path.
  - Range and HEAD behave as today (write here how they are passed through). **Built:** `Range`, `If-Range` and `If-None-Match` are copied onto the CDN request and the request method is kept, so a HEAD is a HEAD to the CDN and the answer has no body; 200, 206 and 304 pass through (ETag, Content-Length, Content-Range from the CDN; Content-Type, Content-Disposition, Cache-Control, Accept-Ranges as today); `Accept-Encoding: identity` is sent so the bytes are not recompressed; any other status or a throw falls back to the R2 path.
- [x] 5. Tests in `worker/stories-cdn.test.mjs`:
  - a free book uses the CDN fetch with the exact key;
  - a paid book never calls it, even when proof is missing or valid;
  - a CDN failure falls back to R2;
  - an unlisted version is still a 404 before any fetch.
- [x] 6. `worker/CLAUDE.md`: the public bucket holds only free files. Every upload path copies to it and every paid switch or delisting deletes from it.
- [x] 7. After timing and cache HIT only (no "before" timing exists; Slice 636 item 53g): time the three-little-pigs `download` and `audio/en` (both free) twice each. The second answer from `files.elinsoft.co.uk` must show `cf-cache-status: HIT`. Write the numbers here. **Read 2026-12-11 (curl from this PC, UK):** app route `download?v=23` (3.9 MB) 0.58 s and 0.56 s, `audio/en` (1.5 MB) 0.32 s and 0.55 s; `files.elinsoft.co.uk/.../story-v23.dino` GET three times: `cf-cache-status: HIT`, `Age: 98175` (cached since the day before), 0.30, 0.13, 0.17 s. No "before" timing exists (the CDN route was already live when this was read), so the gain is not measured; the HIT and age show the cache works.

The apps do not change (their URLs stay the same), so there is no Android or iOS task. Both platforms, and Windows, use the same Worker routes.

## Verification

- `npm test` in `worker/` and `node --test .github/scripts/publish-store-books.test.mjs`.
- After the deploy (through the pipeline, never from a shell):
  - `curl -sD - https://files.elinsoft.co.uk/<a free key>` answers `cf-cache-status: HIT` on the second call;
  - the same request for a paid book's key answers 404;
  - the app routes still download both a free book and a paid book (with proof) on the S21.

## Built (headless night run, no live Cloudflare change)

Items 2, 4, 5, 6 built; item 1 code only. Tests: `worker/*.test.mjs` 876 pass (7 new in `stories-cdn.test.mjs`), `publish-store-books.test.mjs` 98 pass (8 new), `tools/dino/free-cdn/setup.test.mjs` 6 pass; `tsc` clean.

Deviations and findings:
- The `FREE_FILES_ORIGIN` and TTL constants live in `worker/stories.ts`, not `download-keys.mjs`, because `download-keys.d.mts` is outside Touches.
- The public copy includes the cover (item 2 lists it) but the Worker still serves the cover and listen tracks from R2; only `download` and `audio` use the CDN.
- A failed public copy in CI is a warning, not a failed run (the Worker falls back to R2). A paid->free flip copies only the files built in that run; older files are served through the fallback until the backfill (item 3).
- Cache risk (review fix): the cache rule uses `bypass_by_default` with `status_code_ttl` for 200 and 206 only, and the Worker's CDN fetch uses `cacheTtlByStatus` (`200-299` 30 days, `300-599` -1 = never cached), so a 404 or 5xx is never stored. The rule shape (`bypass_by_default` + `status_code_ttl`) is from memory of the Rulesets API and not seen live: check it in the dry run before `--apply`.
- Deleting a book's public files needs `CLOUDFLARE_API_TOKEN` to carry R2 edit and Cache Purge. Review fix: every paid built book is cleaned (list, delete, purge) BEFORE any upload of the run, on every run; a list error (a 404 too), a delete error or a purge error fails the run and drops that book's uploads, so its paid meta.json never goes up while a public copy may exist. `upload-store-story.ps1` does the same through the API, also under `-MetaOnly`. The public bucket must therefore exist (run setup first). The R2 REST list and delete object shapes were taken from the docs, not seen live. Cleanup now runs idempotently on every run and always purges the known keys (`deletePublicBook` `knownKeys`, `planPaidCleanup`), so a purge that fails after the delete succeeded is retried by the next run. The only residual: the purge covers only the known keys (current and one-behind versions), so keys of older versions deleted earlier may stay cached up to 30 days; the failed run is the signal.
- The CDN read waits at most 5 s for the response headers (`FREE_FILES_TIMEOUT_MS`, `fetchUntilHeaders` in `worker/stories.ts`) and then falls back to R2; the timer is cleared once headers arrive, so a long body is never cut (review fix: a plain `AbortSignal.timeout` would have cut big downloads at 5 s).
- Review fixes also made: the free-bucket API client is built lazily (`freeBucketApi` in `publish-store-books.mjs`), so a run that needs no cleanup does not need the Cloudflare account variables; `builtMetaOf` is exported with an injectable reader and treats a missing book-folder `meta.json` as "unknown, no public copy" (medium #3).

#### From review

- review read: `reviews/s570-high.md` findings 8/8 "A Range request is forwarded to the CDN as is." The high findings the Outcome section marks Fixed are applied; the two it leaves out are skipped below.
- review read: `reviews/s570-medium.md` findings 6/6 "AbortSignal.timeout(5000) stays armed while the body streams" The medium findings the Outcome section marks Fixed are applied; the three it leaves out are skipped below.
- The suite file `reviews/s570-suite.md` was not read by this pass (named in the brief only as the suite result).

- Skipped #6 (`reviews/s570-high.md`): "Public copies are made only when a file is actually uploaded to the private bucket." - not fixed in this round: a missed copy still serves correctly through the R2 fallback (a logged Worker line), and the backfill (item 3) repairs it; the caller decided not to widen this slice.
- Skipped #4 (`reviews/s570-medium.md`): "isPublicCopy copies cover.jpg to the public bucket but the Worker's isCdnFile never reads the cover via the CDN; the objects are unused and can go stale." - nit, not fixed: item 2 of this slice lists the cover as a public copy, a stale unused cover is harmless, and dropping it would change the .ps1 sync too.
- Skipped #5 (`reviews/s570-medium.md`): "A public copy is made only when a file is actually uploaded to the private bucket; a failed copy is a warning and skipped uploads are never retried." - nit, same as skipped #6 of the high review: the R2 fallback serves it and the backfill (item 3) repairs it.
- Skipped #6 (`reviews/s570-medium.md`): "Range requests are forwarded as is; a cold-cache 206 is generally not stored whole, so resumable downloads may never warm the cache." - nit, same as skipped #7 of the high review: one miss, then R2; the live run (item 7) checks the ETag and HIT.
- Skipped #7 (`reviews/s570-high.md`): "A Range request is forwarded to the CDN as is." - not fixed in this round: a cold Range request only misses once and goes to R2; the first non-range request warms the cache. The ETag match is checked in the live run (item 7).
- review read: `reviews/s570-check.md` findings 5/5 "A delisted book's public files are deleted only after the run and never retried." Findings 1 and 2 are fixed (`deleteBeforeDelisting` before the removal; `paidBookIds` skips an unreadable meta.json with a warning); 3 to 5 are skipped below.
- Skipped #3 (`reviews/s570-check.md`): "The CDN keeps 200/206 for 30 days on the assumption that file names are never overwritten, but a rebuild without a version bump can re-put the same `story-v<n>.dino`; only deletes are purged." - nit, not fixed: every content change bumps the version (the file name carries it); a same-version re-put is a build mistake the version rule already forbids.
- Skipped #4 (`reviews/s570-check.md`): "`ensureCacheRule` matches only the rule description, so a rule edited in the dashboard (different expression or TTL, or disabled) is reported "present" and never repaired." - nit, not fixed: the rule is created only by this script; repairing a hand-edited rule is out of this slice, and the dry-run read-back shows it.
- Skipped #5 (`reviews/s570-check.md`): "The paid cleanup runs on every non-dry run before `checkDeletionLimit` and the audio checks; if the token or account id is missing (local run) and a paid book exists, cleanup fails for it, the book is blocked and the run goes red though nothing changed." - nit, not fixed: failing closed is intended (a paid book must never go up while a public copy may exist); the run is CI, which always has both secrets. (The check now runs before the cleanup as a side effect of fix 1.)

- review read: `reviews/s570-final.md` findings 5/5 "A failed CDN purge is never retried: files are deleted before the purge, so the next run lists nothing and skips the purge." Findings 1 to 4 are fixed as one design: the public-bucket cleanup is idempotent on every run (`planPaidCleanup`: every built folder's meta.json plus every store book that book.json makes paid and that is not built; `deletePublicBook` always purges the deleted keys plus the known keys of `knownPublicKeys`, even when the list is empty; an unparsable meta.json is warned and skipped, or blocked with an error when the book is being published, and never aborts the run); 5 is skipped below.
- Skipped #5 (`reviews/s570-final.md`): ".github/scripts/publish-store-books.mjs:1293, nit. Public files are deleted before the private meta.json removal; if runDeletions then fails, the book stays live and free but its public copies are gone and not re-created, so downloads silently bypass the CDN until a version bump." - nit, not fixed: the order is needed so a failed delete never leaves files behind a delisted book (a failure keeps the book live and retried), and the R2 fallback serves the files correctly in the meantime; the backfill (item 3) re-copies.
- review read: `reviews/s570-final2.md` findings 5/5 "A failed CDN purge is only half retried: the next run purges just `knownPublicKeys`" (0 important, 5 nits, all skipped below).
- Skipped #1 (`reviews/s570-final2.md`): "A failed CDN purge is only half retried: the next run purges just `knownPublicKeys`" - nit, not fixed: older-version keys were already public as a free book, and the failed run is the visible signal; recorded as the residual in the Built section.
- Skipped #2 (`reviews/s570-final2.md`): "`purge` looks up the zone id on every call, so each paid book costs an extra API call per run" - nit, not fixed: one extra cheap API call per paid book in CI, no correctness effect.
- Skipped #3 (`reviews/s570-final2.md`): "When a delete fails and the purge then also throws, the purge error replaces the delete error" - nit, not fixed: the run fails either way, and both errors are logged by the failing step.
- Skipped #4 (`reviews/s570-final2.md`): "`paidByContent` uses `accessOf(content.info, content.stem)` with the default (not store-safe) options" - nit, not fixed: wasted calls only, and `applyAccessToBuiltMetas` treats the same book as paid.
- Skipped #5 (`reviews/s570-final2.md`): "`builtMetaOf` re-reads and parses meta.json for each uploaded file of a book" - nit, not fixed: wasted work only, reading from disk each time is intended.
- Review files (for the PR's `## Review` section), all under `D:\ReadTheStupidText-worktrees\reviews\`: `s570-high.md`, `s570-medium.md`, `s570-check.md`, `s570-final.md`, `s570-final2.md`, and the suite file `s570-suite.md`.

## Not yet verified (owner or after-deploy steps, unticked on purpose)

The live Cloudflare changes (bucket, custom domain, Tiered Cache, cache rule, the backfill copies) are production writes and run only on the owner's go in their own message; this build made none of them.

- [owner] Item 1 live run: `node tools/dino/free-cdn/setup.mjs` (dry run, also check the cache-rule shape and the R2 list/delete routes that were not seen live), then `--apply` on the owner's go, then write the read-back here.
- [owner] Item 3 backfill: after item 1, copy the free books' current and one-behind files (the upload scripts, on the owner's go); write the count here.
- [chrome] Item 7 timings, after the deploy through the pipeline and item 1: before/after for three-little-pigs `download` and `audio/en`, second answer `cf-cache-status: HIT`; also compare the ETag of a CDN answer with the R2 path's. Passed 2026-12-12 (curl, UK): `files.elinsoft.co.uk/.../966400017c494fb5b045786f53852c9e/story-v26.dino` HIT twice (0.20 s, 0.19 s, Age 29284), app route `download?v=26` 0.33 s with the same ETag `0fa4d0f779e06937bb3ea704616f7433`; no "before" exists (the CDN route was live first).
- [chrome] The Verification curl checks after the deploy: `files.elinsoft.co.uk/<free key>` HIT on the second call, a paid book's key 404. Passed 2026-12-12: free key HIT, paid Ali Baba `story-v1.dino` 404.
- [phone] The S21 download of a free book and a paid book (with proof) through the app routes, after the deploy.
