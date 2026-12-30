### Slice 786 — Dino: the book list answers at once everywhere, and the server's times and errors reach Ninjalog

**Product:** Dino

*Planned (2026-12-30; 3 parts, no outside waits). A, then B, then C.*

Owner, 2026-12-30: "This API for the prices should be instant." and "I have only twenty-something books, so with description and everything, I'm still shocked that it might take more than a few milliseconds to build the list." On the logs: "if I have timeouts or anything else like this, it should show up there."

Follows [Slice 754](754-dino-shop-always-shows-books-prices-and-buy.md) part A, which ended the crashes and made a list under 5 minutes old instant. The list holds no prices: each phone asks Apple, Google or Microsoft for those, so this slice does not bring back a missing price.

**Untried:** how long a first Workers KV read takes far from Europe with this little traffic (A5 measures it); whether the Worker is told when a phone hangs up before the answer (B3 is the probe)

**Analytics:** none from the app. New Ninjalog index `api_requests`, written by the Worker, one row per answered request (part B): how fast is the server, where, and did it have the list ready

**Touches, part A:** `worker/stories.ts` (over 20 lines), `worker/index.ts` (over 20 lines), `worker/alexa.ts` (under 20 lines), `worker/stories-catalogue.test.mjs` (over 20 lines), `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (under 20 lines each), `docs/DEPLOYING.md` (under 20 lines)

**Touches, part B:** `worker/api-timing.ts` (new) and its test (over 20 lines), `worker/index.ts` (under 20 lines), `worker/stories.ts` (under 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `worker/CLAUDE.md` (under 20 lines)

**Touches, part C:** no code; the Ninjalog dashboard `api-health` and its alerts

**Migrations:** none (one new KV namespace)

## Found (2026-12-30)

**There is no database query and no missing index.** The list is worked out from file names in the R2 bucket each time (`worker/stories.ts`, `readEntries`). One build for 23 books:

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

## Decisions (by the planning session, 2026-12-30)

1. No customer request builds the list while a ready one exists, however old it is. A cron builds it and stores one copy that every location reads.
2. The copy lives in Workers KV: one key, read near the reader once a location has it. A slow first read is still one wait in place of about 11.
3. Only the list. Covers, downloads and paid checks keep reading the bucket fresh, as in Slice 754.
4. Old file versions are not deleted here: which ones installed apps still ask for has not been checked. With A done they no longer slow a customer, only the cron.

## Work items

**A. One ready list**
**Waits for:** none

- [ ] **A1.** A new KV namespace, bound as `CATALOGUE` in both wrangler configs. One key per `SHARED_SCHEMA_VERSION` holding what the shared copy holds today (`v`, `at`, `entries`).
- [ ] **A2.** A cron every 5 minutes builds the list and writes the key when the entries differ from the stored ones, or when the stored copy is over 1 hour old (so its age shows the cron is alive). A failed build keeps the old copy and logs one line. It must not start the hourly rollup: `scheduled` treats every cron that is not `WINDOWS_CRON` as the rollup today.
- [ ] **A3.** The apps' and Sonos's list: this isolate's copy or the location's shared copy when under 5 minutes old, as today; otherwise the KV copy, whatever its age. A build inside a request only when KV has no copy of this schema version or cannot be read; its result is stored in KV after the answer.
- [ ] **A4.** Alexa reads through the same path, so it stops answering 503 when its own build fails (left open in Slice 754).
- [ ] **A5.** Tests: an old KV copy is served and no R2 call is made; an empty KV builds once and stores; a copy of another schema version is ignored; a failing KV falls back to a build; a failed cron build keeps the old copy; a new, changed or removed book shows within 10 minutes; the new cron does not run the rollup. Before and after the deploy, read the same Cloudflare numbers as under *Found* and write both here.

**Done when**, over 3 days of customer requests outside GB: none built the list, the median is under 100 ms and 95 in 100 are under 500 ms. If first KV reads miss that, serve the location's shared copy for longer and refresh it after the answer.

**B. The server's times and errors in Ninjalog**
**Waits for:** A

- [ ] **B1.** One row per answered request to index `api_requests`: `route` (a closed list: `stories`, `app_config`, `cover`, `inside`, `download`, `audio`, `preview`), `status`, `ms` (from the request's start to the answer's headers, never the work after it), `source` for the list (`isolate`, `location`, `kv`, `build`, `none`), `country`, `colo`, `client` (`ios`, `android`, `windows`, `speaker`, `test`, `other`; curl, node and emulators are `test`).
- [ ] **B2.** Sent after the answer through `postDocumentToIndex` with its 3 s limit and the same on/off switch as today. A failure never changes an answer. No IP, no user agent text, no book id, no session.
- [ ] **B3.** Probe: does the Worker learn that the phone hung up (`request.signal`)? If yes, such a request is a row with `outcome` = `client_gone` and its `ms`; if no, write that here and read hang-ups from Cloudflare only.
- [ ] **B4.** Tests: the closed lists, a row for a 503, a thrown error is a row with status 500, nothing sent with the switch off, no field beyond the list above. Check whether the privacy page needs a line for server timings.

**C. Dashboard and alerts**
**Waits for:** B, live for a day

- [ ] **C1.** On the Ninjalog dashboard `api-health` (built 2026-12-30 from what phones report): median and 95th percentile of `ms` by route and by country, share of lists by `source`, 5xx by route, hang-ups. All without `client=test`.
- [ ] **C2.** Alerts over 24 hours, beside `api-timeouts-24h` and `api-errors-24h`: more than 2 answers of 500 or above; the list's 95th percentile over 1 s; any list with `source=build`. Backtest each on the first day's rows and adjust the numbers before saving.

## Verification

- `node .github/scripts/test-map.mjs run` is green for each part.
- After A: `/api/stories` answers the same books, order and fields as before the deploy (compare the two answers).
- After A: publish or change a book and see it in the list within 10 minutes.
- After B: a request made by hand shows in `api_requests` with the right route, status and `client=test`.
