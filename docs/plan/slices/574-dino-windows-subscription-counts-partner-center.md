# Slice 574 — Dino: Windows subscription sales counts from the Partner Center analytics API
**Product:** Dino

*Planned 2026-12-09 by the plan cleanup (from Slice 458 item 6).*

**Touches:** `tools/dino/store-notifications/`, `.github/workflows/partner-center-read.yml` (read only), `docs/plan/slices/458-dino-store-server-notifications.md` (reference only).

## Why

Slice 458 item 6 (Partner Center research, merged #1551) found no push notification for Microsoft Store add-on subscriptions, only daily aggregates by polling. Its question "does Dino on Windows sell a subscription add-on?" is answered by the record: both add-ons exist and are in the Store (`uk.sirous.dinoreader.sub.monthly` 9NQSJT497RH8, `.sub.yearly` 9MT0B184J9N3; Slice 454 line 48, certification read back 2026-12-05), so Windows subscription events have no server feed today.

## Work

- [x] 1. Read the Partner Center analytics API (read-only) for add-on acquisitions and subscription counts of product 9N9VHRLCZXN5; record which fields and the delay come back.
  - Read live 2026-12-10 with the Worker's Entra app keys (`MS_STORE_*` in `D:\secrets\dinoreader`): token OK, `GET /v1.0/my/analytics/subscriptions?applicationId=9N9VHRLCZXN5` answers HTTP 200 `{"Value":[],"@nextLink":null,"TotalCount":0}` for 2025-11-05..2026-12-09 (day and month grouping): the account may call it, and no add-on acquisition has been recorded for Dino yet. So the delay (how many days late a row appears) could not be measured; the docs name none.
  - Fields (docs, read 2026-12-10): `date`, `subscriptionProductName`, `skuId`, `market`, `deviceType`, `newCount` (trials included, no trial-only count), `renewCount`, `totalActiveCount`, the four active-state counts, `totalChurnCount` and its six parts, `grossSalesBeforeTax`.
  - Live quirks found: `skip` and `top` are refused (HTTP 400 "Query option ... is not allowed"), so paging follows `@nextLink`; a burst of calls gets HTTP 429 ("try again in 3 seconds").
- [ ] 2. Add a daily poll that writes the same kind of event the Apple and Google notifications write, so Dino's subscription counts include Windows.
  - Done in this slice's Touches: `tools/dino/store-notifications/windows-subscriptions.mjs` (read side: token, paged GET, mapping of a day row to `windows.<kind>.paid` counts with source `sub_monthly`/`sub_yearly` and country; 7 mocked tests in `windows-subscriptions.test.mjs`; run as `node tools/dino/store-notifications/windows-subscriptions.mjs [days]`).
  - **Resume note (blocked on files outside Touches):** the write side cannot be built here. A `store` row can only be written by the Worker (Analytics Engine has no outside write), and `worker/events/lists.ts` `STORE_PLATFORMS` holds only `android` and `ios`. Needs a widened Touches: `worker/events/lists.ts` (add `windows`), `worker/events/dino.ts`/`worker/events.test.mjs`, `worker/index.ts` and `wrangler.jsonc` + `wrangler.workers-dev.jsonc` (a daily `scheduled` trigger that calls `readSubscriptionRows`, or a secret-guarded `POST /api/store/windows` that a scheduled GitHub workflow feeds), plus a dedup key per day/add-on/market/kind so a re-poll never double counts, and the `MS_STORE_*` secrets are already Worker secrets. Counts are daily aggregates, so one row per count unit would write `count` rows or one weighted row (`sampleRate`); decide that when widening.
- [ ] 3. Prove it against live data after the first poll. Not yet verified: no poll writes yet (item 2), and the live API holds no rows to write.
