### Slice 816 — Dino: the server-error alarm ignores Sonos's expected answers
**Product:** Dino

*Plan cleanup 2027-01-02: keep open, item 3 only. PR #3027 is merged, the Worker deploy from 0cbde956a succeeded (2027-01-02T01:10:16Z), and the live check recorded in `docs/plan/unverified.md` the same day saw `fault` on live rows and the saved alert still without `NOT fault=Client.*`. This cleanup could not read Ninjalog itself (no Ninjalog tool in its session). No wait is left.*

*Built 2027-01-02: items 1, 2 and 4 merged as PR #3027 (9a9436e75); item 3 (the alert saved in Ninjalog) done the same day. The alarm's open episode was not yet cleared.*

**Untried:** none left (the Ninjalog filter `NOT fault=Client.*` keeps rows that have no `fault` field: probed, item 1)

**Analytics:** none: no app screen or event changes; one field is added to the server's own request row, for the alarm.

**Touches:** `worker/api-timing.ts` (under 20 lines), `worker/api-timing.test.mjs` (over 20 lines), `worker/sonos.ts` (under 20 lines), `worker/sonos.test.mjs` (over 20 lines), `worker/index.ts` (under 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `worker/CLAUDE.md` (under 20 lines)

**Kind:** bug

#### Why

`api-server-5xx-24h` fired at 14:22Z on 2027-01-01 and stayed on with nothing broken: a false alarm. An alarm that is on for a normal Sonos connect hides a real server failure.

#### Evidence (read live 2027-01-01, about 23:08Z)

- Ninjalog `api_requests`, status 500 or above, last 7 days: 150 rows, all `route=sonos status=500 client=speaker build=unknown`. No other route.
- By 10 minutes: 14:10 1, 14:20 76, 14:30 72, 17:50 1.
- `sonos_fault` in the same buckets: 14:10 1 (`Client.AuthTokenExpired`), 14:20 76 (73 `Client.NOT_LINKED_RETRY:getDeviceAuthToken`, 3 `Client.AuthTokenExpired`), 14:30 72 (all retry), 17:50 1 (`AuthTokenExpired`). That is 145 retries and 5 expired logins, equal to the 500s in every bucket. No `Server.*` fault in those 24 hours. (`report_skipped:*` rows are answered normally and are not among the 500s.)
- Code: every SOAP fault is sent as HTTP 500 (`worker/sonos-soap.ts`); `NOT_LINKED_RETRY` is the normal answer while the grown-up has not yet confirmed in the app (`worker/sonos-link.ts`); the request row has no fault code (`worker/api-timing.ts`, `rowFields`), so the alert cannot tell them apart today.
- Seen on the way: between 13:00Z and 18:00Z there is 1 `app_link`, 145 `token_retry` and no `confirm_ok` or `token_ok`. That one attempt to connect a Sonos never finished. Why is not known (given up, or the confirm step failed).

#### Decisions (by the planning session)

1. The request row of a Sonos call that answered with a SOAP fault gets a field `fault`, the fault code from the closed list `FaultCode` (`worker/sonos-soap.ts`). No other text, no id.
2. The alert leaves out only the `Client.*` codes (`NOT_LINKED_RETRY`, `NOT_LINKED_FAILURE`, `AuthTokenExpired`, `ItemNotFound`): each is an answer the protocol expects.
3. These still fire: `Server.ServiceUnavailable` (database or catalogue down, and any unexpected error in the Sonos call), `Server.ServiceUnknownError`, and every 500 with no `fault` (media and other routes, a thrown error).
4. Not chosen: leaving out the whole `sonos` route (a real Sonos failure would be silent), or a higher limit (one connect attempt made 145).

#### Work

- [x] **1.** Probe: run the new trigger query with `test_alert` over the last 7 days (rows have no `fault` yet, so it must count all of them); then the same filter on a field that exists (for example `NOT client=speak*`) to see it leaves out matching rows and keeps rows without the field. Write the result here.
  Result (live, 2027-01-01 23:23Z, last 7 days): it works. The new trigger query counts all 150 rows, which have no `fault` (`test_alert`: 1 episode, peak 150). `NOT client=speak*` in its place counts 0 (no episode). On a field only some rows have: of 8226 `api_requests` rows 2026 have `source`; `source=data*` matches 462 and `NOT source=data*` keeps 7764, which is every other row, the 6200 without `source` included.
- [x] **2.** `worker/sonos.ts`, `worker/index.ts`, `worker/api-timing.ts`: the fault code reaches the request row. Tests: a retry row has `fault=Client.NOT_LINKED_RETRY`; an unexpected error has `fault=Server.ServiceUnavailable`; a good answer and another route have no `fault`.
- [x] **3.** After the Worker with item 2 is live (the merge must not carry `[skip ci]`), save `api-server-5xx-24h` as `index=api_requests build IN (release, unknown) status>=500 NOT fault=Client.* | stats count | where count > 2`, with the same filter in its display query (the whole definition is sent, as `save_alert` needs).
  Done (reported by the coordinating session): saved 2027-01-02 13:42 UTC with that query and the same filter in its display query, and read back with `list_alerts`. Live rows carry `fault` since the deploy (`Client.AuthTokenExpired` 22, `NOT_LINKED_RETRY` 16, `ItemNotFound` 6, `NOT_LINKED_FAILURE` 1). `test_alert` over 2 days: one episode still open, peak 153, from Sonos rows without `fault` older than the deploy (the last at epoch 1798847248) plus 2 `other` 502s, so it should clear by itself by about 2027-01-03 01:00 UTC once they leave the 24-hour window (a Watch line in `plan.md`).
- [x] **4.** `docs/analytics/ninjalog-queries.md` and `worker/CLAUDE.md`: the field, the query, what still fires.

**Built, items 2 and 4:** `handleSonos` takes an optional `reportFault` callback, called in its one catch with the fault code; `serveSonos` in `worker/index.ts` sets `timing.fault` through it, and `rowFields` adds `fault` only when set (`api-timing.ts`, `import type` of `FaultCodeName`, no runtime import cycle). Tests in `worker/api-timing.test.mjs` run `handleSonos` and `timeRequest` together (retry row, unexpected error, good answer, other route, thrown error) and pin the `index.ts` wiring by its source text. Docs: `ninjalog-queries.md` (the field and the alert query) and `worker/CLAUDE.md`. Item 3 was done after these, see its work item.

## Review

Review 1 (medium, `s816-medium.md`): Important findings 0. Small, not fixed:
- `worker/api-timing.test.mjs`: the `index.ts` wiring is also pinned by two source-text regexes, so a reformat of `serveSonos` fails the test with no behaviour change (the behaviour itself is proven through `handleSonos` and `timeRequest` together).
- The slice did not record the verification results: `npm run typecheck` passed, `worker/api-timing.test.mjs` (23), `worker/sonos.test.mjs` (49) and `worker/sonos-link.test.mjs` (109) passed, and `test-map.mjs run --linux` passed (`worker-node`). The live checks of the Verification line wait for the deploy.

*From review:* medium pass (`s816-medium.md`), 0 important findings, 2 small, no findings skipped: #1 (the source-text regexes) is noted above and left as it is, #2 (results not recorded) is fixed by the list above.

Check pass (medium, `s816-check.md`) over the merge with main, where `worker/api-timing.ts` was resolved by hand (`fault` beside main's `schema`, `book`, `language` and `copy`): 0 findings, both sides kept, no test lost. After it `npm run typecheck` passed and `worker/api-timing.test.mjs` passed (24).

*resume:* nothing open (2027-01-02): the Worker was deployed from 0cbde956a, which holds PR #3027 (Workers Builds success 2027-01-02T01:10:16Z), and the alert is saved (item 3). The open episode is a Watch line in `plan.md`.

**Verification:** `node --test worker/*.test.mjs` and `npm run typecheck`; after the deploy a live `api_requests` row of a Sonos fault shows `fault`; `test_alert` of the saved query over a window after the deploy counts no `Client.*` row and does count a row without `fault`.

#### Small review findings (not fixed)

- 1 line, moved to docs/plan/small-findings.md
