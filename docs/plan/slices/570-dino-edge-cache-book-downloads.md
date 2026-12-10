### Slice 570 — Dino: free books and their audio come through Cloudflare's CDN with regional copies
**Product:** Dino

*Planned 2026-12-09; rewritten 2026-12-10 after the owner chose option 2 ("do option 2."). The options they chose from: 1 a copy in each city's cache, 2 the CDN with regional copies for free books only (free plan), 3 the CDN for all books with signed links (Pro plan, $20-25 a month), 4 a second bucket outside Europe, 5 drop it. The design below (a separate public bucket, the Worker fetching through it) was decided by the planning session, not by the owner.*

*Plan-cleanup check 2026-12-09 (first version): nothing built. The Ninjalog read a week after the deploy is a Watch line in `plan.md`.*

**Touches:** `worker/stories.ts`, `worker/download-keys.mjs`, `worker/stories-cdn.test.mjs` (new), `worker/stories.test.mjs`, `worker/CLAUDE.md`, `tools/dino/upload-store-story.ps1`, `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `tools/dino/free-cdn/` (new)

## Why

Read 2026-12-09/10:
- Every book package, quick package, high-res package and audio pack is read from R2 (`readthestupidtext-downloads`, location **WEUR**, `wrangler r2 bucket info` 2026-12-10) by the Worker on every request. There is no cache (no `cf-cache-status` on the answers), so a phone in Japan or the US waits for a trip to Western Europe each time.
- Both zones (`elinsoft.co.uk`, `sirous.uk`) are on the Cloudflare **Free** plan. Smart Tiered Cache is `off` and `editable: true` on `elinsoft.co.uk` (API, 2026-12-10). With it on, one regional Cloudflare hub fetches a file from Europe once and the cities in that region get it from the hub.
- Cloudflare docs (via the `library-docs` agent, 2026-12-10): a Worker reading R2 through its binding never uses the CDN cache. A Worker `fetch()` of a URL on a zone with `cf: { cacheEverything: true, cacheTtl }` does, Tiered Cache included. An R2 bucket on a custom domain is public: anyone can read any key in it.
- The apps accept download URLs only on `https://dinoreader.sirous.uk/api/stories...` and never follow a redirect (`StoreClient.Resolve`, `StoreClient.cs:1090-1096`). So the app URLs must not change: the Worker stays in front and fetches through the CDN. That way installed apps (1.136.x) get the faster downloads with no app update.
- The Ninjalog baseline for the Watch: `wait_shown` with `getting_file:>20` from 2026-12-02 to 12-09 counted SE 7, SA 6, DE 3, NL 2 and MX 2.

## Decisions

- Owner, 2026-12-10: option 2, **free books only**. Paid books keep today's path exactly: purchase check, then R2 through the binding, no public copy anywhere.
- Decided by the planning session: free files go into a **separate public bucket** (`dino-free-files`, custom domain `files.elinsoft.co.uk`), never into a public view of the main bucket. Paid keys follow a guessable pattern (`dinoreader/stories/<id>/story-v<n>.dino`), so the main bucket must stay private.

## Work

- [ ] 1. Setup script `tools/dino/free-cdn/setup.mjs` (new), using the Cloudflare API with a token from `D:\secrets` (`manage-secrets`). It is idempotent and prints what it changed. It does four things:
  - creates the bucket `dino-free-files` with location hint WEUR;
  - binds the custom domain `files.elinsoft.co.uk` and keeps `r2.dev` off;
  - turns Smart Tiered Cache on for `elinsoft.co.uk`;
  - adds one Cache Rule: host `files.elinsoft.co.uk`, cache everything, edge TTL 30 days (every file name carries its version and is never overwritten).

  The build runs it once and writes the API's read-back here.
- [ ] 2. Copying: `upload-store-story.ps1` and `publish-store-books.mjs` copy every file of a **free** book (package, quick, high-res, every audio pack, cover) to `dino-free-files` under the same key, before `meta.json` goes up, as today. A book that turns paid or is delisted has its files deleted from the public bucket in the same run. Test the copy and delete rules in `publish-store-books.test.mjs`.
- [ ] 3. Backfill once: copy today's free books' current and one-behind versions (the one-behind rule, `worker/CLAUDE.md`) with the same script. Write the count here.
- [ ] 4. Worker: for a free book, after today's checks (the version, size and language rules, the 404s), `fetch("https://files.elinsoft.co.uk/<key>", { cf: { cacheEverything: true, cacheTtl: 2592000 } })` and pass the body on with today's headers.
  - If that fetch fails or answers non-200, fall back to the R2 binding, as today, and report the fallback (`FallbackArea`-style worker log, `worker/CLAUDE.md`).
  - Paid books never take this path.
  - Range and HEAD behave as today (write here how they are passed through).
- [ ] 5. Tests in `worker/stories-cdn.test.mjs`:
  - a free book uses the CDN fetch with the exact key;
  - a paid book never calls it, even when proof is missing or valid;
  - a CDN failure falls back to R2;
  - an unlisted version is still a 404 before any fetch.
- [ ] 6. `worker/CLAUDE.md`: the public bucket holds only free files. Every upload path copies to it and every paid switch or delisting deletes from it.
- [ ] 7. Before and after, from here: time the three-little-pigs `download` and `audio/en` (both free) twice each. The second answer from `files.elinsoft.co.uk` must show `cf-cache-status: HIT`. Write the numbers here.

The apps do not change (their URLs stay the same), so there is no Android or iOS task. Both platforms, and Windows, use the same Worker routes.

## Verification

- `npm test` in `worker/` and `node --test .github/scripts/publish-store-books.test.mjs`.
- After the deploy (through the pipeline, never from a shell):
  - `curl -sD - https://files.elinsoft.co.uk/<a free key>` answers `cf-cache-status: HIT` on the second call;
  - the same request for a paid book's key answers 404;
  - the app routes still download both a free book and a paid book (with proof) on the S21.
