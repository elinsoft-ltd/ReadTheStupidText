### Slice 630 — Dino: the Store Get pill is reachable on iOS, and the two store refusal flows come back
**Product:** Dino

*Planned 2026-12-12 (proposed by the plan-cleanup check of Slice 561; number given by the index pass). Not started.*

**Why.** Slice 561's batch 8 built `ios-store-server-errors` and `ios-store-payment-required` (mirrors of `store-server-errors.yaml` and `store-payment-required.yaml`; unverified lines 580/1096 and the 402/404 half) and deleted them: the Get pill (`Border` + `TapGestureRecognizer`, `StorePage.xaml` about lines 106-150) is not in the iOS accessibility tree, so no selector reaches it (maestro hierarchy in run 48928158663). Both runs failed at "Scrolling DOWN until Get is visible".

**Touches:** `src/Dino/DinoReader.App/**/StorePage.xaml`, `.maestro/dino/ios-store-*.yaml`

**Work.**
- [ ] 1. Make the pill an accessibility element (a Button, as the subscription card uses) or give it an `AutomationId`; check the Android flows `store-server-errors` and `store-payment-required` still pass.
- [ ] 2. Restore `ios-store-server-errors` and `ios-store-payment-required` and run them in one `dinoreader-ios-sim.yml` batch (`flows` input); report the run link.

**Verification.** Both iOS flows print `FLOW PASS` in one run; the Android flows still pass.
