### Slice 570 — Dino: keep copies of book and audio downloads at the nearest Cloudflare server
**Product:** Dino

*Planned 2026-12-09. The owner asked "why the dowloads are this slow? do we have cdn? where do they get our files? is it slower because it comes from a resouces in europe for example when they are in japan or us?" The fix below was decided by the planning session, not by the owner.*

*Plan-cleanup check 2026-12-09: verdict keep open. Nothing built: `git grep "caches.default|cache.match|cache.put" origin/main -- worker` shows no cache use in the download paths of `worker/stories.ts` (only the catalogue `shared: caches.default` at line 605, Sonos art and stats); no commit mentions Slice 570 except its plan PRs. Item 6's "read Ninjalog a week after the deploy" is a wait on an event: moved to a Watch line (index block); the London before/after timing stays here.*

**Touches:** `worker/stories.ts`, `worker/index.ts`, `worker/stories*.test.mjs`, `worker/CLAUDE.md`

## Why

Read 2026-12-09:
- Book packages, quick packages, high-res packages and audio packs come from R2 (`readthestupidtext-downloads`) through the Worker (`serveDownload`, `serveQuickDownload`, `serveHdDownload` and `serveAudio` in `worker/stories.ts`). Only the story list uses the Cache API (`caches.default`, Slice 283 F2). The answers carry `Cache-Control: public, max-age=86400` but no `cf-cache-status`, so every download reads R2 again, from wherever the bucket lives.
- The bucket's location could not be read: the Cloudflare API answered 403 to `GET /r2/buckets/readthestupidtext-downloads`.
- From London, three-little-pigs `download?v=22` (3.9 MB) took 0.44-0.76 s and `audio/en?v=2` (1.5 MB) 0.38-0.47 s.
- Users still wait: Ninjalog `dino_spans`, `wait_shown` with `getting_file:>20` (2026-12-02 to 12-09) counted SE 7, SA 6, DE 3, NL 2 and MX 2. Distance to the bucket is not the main cause (the Europe rows). This slice removes the part distance does add; the slow-connection part is Slice 463's quick package.

## Work

- [ ] 1. Item 1 records the bucket's location (dashboard or `wrangler r2 bucket info`).
- [ ] 2. Free files (starter and free store books, their audio packs and quick packages): the Worker answers from `caches.default` first. On a miss it reads R2, answers and puts a copy in the cache, keyed by the exact R2 object key. A versioned key never changes (never overwrite a version, `worker/CLAUDE.md`), so the copy needs no expiry beyond the day.
- [ ] 3. Paid files (gated by `PaidGate`): the entitlement check still runs on every request. Only after a pass does the body come from the cache. A cached copy is never served before the gate, and the cache key is never a public URL that skips it.
- [ ] 4. Range requests and HEAD keep working (cache `match` with a Range header, or skip the cache for ranges). Write which one here.
- [ ] 5. Tests in `worker/stories*.test.mjs`: hit and miss for a free file; a paid file without proof is still 403 when a copy is cached; a different version is a separate entry.
- [ ] 6. Measure before and after: time the same two downloads from London before and after, and write both here. (The Ninjalog `wait_shown getting_file` read a week after the deploy moved out of this slice to a Watch line, 2026-12-09.)

The apps do not change, so there is no Android or iOS task; both use the same URLs.

## Verification

- `npm test` in `worker/`.
- After the deploy (through the pipeline, never from a shell): a second download of the same file answers with `cf-cache-status: HIT` (curl `-D -`).
