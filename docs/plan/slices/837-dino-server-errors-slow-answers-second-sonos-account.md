# Slice 837 — Dino: server errors, slow answers and the second Sonos account
**Product:** Dino

*Planned and built 2027-01-02: faults found earlier that stood in `plan.md`, Outstanding work, with no slice.*

**Untried:** a D1 batch that fails on a missing table, on the real database (tests use a stand-in)

**Analytics:** none: no screen or choice changes; a second Sonos login counts through the existing `sonos_link` steps

**Touches:** `worker/sonos-link.ts`, `worker/sonos-link.test.mjs`, `worker/sonos*.test.mjs` (stand-ins, as needed), `worker/schema/sonos-homes.sql`, `worker/apple-ads-source.ts`, `worker/apple-ads-source.test.mjs`, `worker/stories.ts` (the top route comment), `.github/scripts/publish-store-books.mjs`, `.github/scripts/publish-store-books.test.mjs`, `docs/DEPLOYING.md`

## Read live, 2027-01-02 17:00 UTC (Ninjalog, `ashkan-sirous/dino-book-reader`)

- **`api-timeouts-24h` (firing since 2027-01-01 19:01 UTC): not our server.** 7 rows (`detail=store:store_timeout`), 4 sessions, all iPhone/iPad: IR 2 (1.149.1), SA 1 (1.150.6), US 1 (1.150.6). `api_requests` for IR and SA in the same days: every answered request under 1.7 s, one `client_gone` at 358 ms. One IR session also has `store_no_network`, a failed audio download and recovered prices. Likely a slow or filtered family network (not proven: these versions send no call site or time). No `store_timeout` from 1.150.18 or 1.152.x in 3 days. No code change.
- **`api-errors-24h`: not firing.** Its rows of the last 3 days are `store:update_check_failed` (7 sessions, 5 countries, 1.140.4 to 1.150.6), the same old versions. No code change.
- **Server 5xx on the app's routes:** 2 rows `route=other status=502`, iPhone, US, 13.6 s (10:36 and 12:28 UTC). The only route there that answers 502 is `/api/apple-ads-source`: Apple said "no record yet" (404) three times, 5 s apart. That is Apple's answer, not a server fault, and it counts toward `api-server-5xx-24h` (likely: the row carries no path). Item 1.
- The Sonos 500 rows of the last 24 h all carry a `Client.*` fault (Slice 816 leaves them out).

## Work items

### A. The Apple Ads question is not a server error
- [ ] 1. `worker/apple-ads-source.ts`: when Apple's last answer is 404, answer 404; every other failure stays 502. The app treats any non-200 as "ask again later", so nothing changes there. Test.

### B. One slow answer does not stop a book upload
- [ ] 2. `.github/scripts/publish-store-books.mjs` `fetchLiveBody` (run 53173501977): several tries with a pause, like the remote config read in the same file; after the last, fail as today. Test.

### C. A second Sonos account of one household keeps working
Seen once, 2027-01-02: "Reauthorize account" on the second account, then the first showed "account access has expired". From the code: `sonos_homes` is keyed on the household alone and holds one token pair; Sonos sends no account id, so each link overwrites the other account's tokens. `sonos_link` rows of that day include `login_old_token` (2).
- [ ] 3. A test that shows it first (link, link again for the same household, the first login is refused).
- [ ] 4. Keep the replaced logins working: a new table of extra logins (`CREATE TABLE IF NOT EXISTS`, applied by the deploy, `D1_SCHEMA_GATE=1`), at most a few per home; browse, play and refresh take them; deleting a home deletes them; without the table everything behaves as today. The story language and the subscription proof stay one per home.

### D. A stale comment
- [ ] 5. The route comment at the top of `worker/stories.ts` names `listen-<lang>-v<n>.m4a` without the take.

## Alert change proposed (not applied: a live setting)
`api-timeouts-24h` counts rows, so one phone on a bad network fires it (5 rows from 2 sessions in Iran). Proposed query: `index=dino_usage name=fallback version!=99.0.0 version!=1.199.0 detail=store:store_timeout | stats dc(session) as phones | where phones > 4`, name "Dino API: timeouts on more than 4 phones in 24 hours". Backtest over 7 days (`test_alert`): 1 episode instead of 4.

## Not yet verified
- On real Sonos, both accounts of one household browse after one is reauthorized.
