# Slice 574 — Dino: Windows subscription sales counts from the Partner Center analytics API
**Product:** Dino

*Planned 2026-12-09 by the plan cleanup (from Slice 458 item 6).*

**Touches:** `tools/dino/store-notifications/`, `.github/workflows/partner-center-read.yml` (read only), `docs/plan/slices/458-dino-store-server-notifications.md` (reference only).

## Why

Slice 458 item 6 (Partner Center research, merged #1551) found no push notification for Microsoft Store add-on subscriptions, only daily aggregates by polling. Its question "does Dino on Windows sell a subscription add-on?" is answered by the record: both add-ons exist and are in the Store (`uk.sirous.dinoreader.sub.monthly` 9NQSJT497RH8, `.sub.yearly` 9MT0B184J9N3; Slice 454 line 48, certification read back 2026-12-05), so Windows subscription events have no server feed today.

## Work

- [ ] 1. Read the Partner Center analytics API (read-only) for add-on acquisitions and subscription counts of product 9N9VHRLCZXN5; record which fields and the delay come back.
- [ ] 2. Add a daily poll that writes the same kind of event the Apple and Google notifications write, so Dino's subscription counts include Windows.
- [ ] 3. Prove it against live data after the first poll.
