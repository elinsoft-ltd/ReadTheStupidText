# Slice 578 — Dino: steady the store-server-errors and store-payment-required emulator flows
**Product:** Dino

*Planned 2026-12-09 by the plan cleanup (follow-up of Slice 555).*

**Claimed** 2026-12-10 (draft PR on `feat/s578`).

From Slice 555: `store-server-errors` has four `scrollUntilVisible` steps using `centerElement` with a 30 s timeout on cards at the list end and sometimes exceeds it (failed twice, passed 2 of 3 reruns); `store-payment-required` fails the same step on unchanged `origin/main`. Lengthen or replace those scrolls and rerun each three times on the Android emulator.

**Touches:** `.maestro/dino/store-server-errors.yaml`, `.maestro/dino/store-payment-required.yaml`
