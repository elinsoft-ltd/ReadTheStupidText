### Slice 630 — Dino: the Store Get pill is reachable on iOS, and the two store refusal flows come back
**Product:** Dino

*In progress (claimed).*

**Why.** Slice 561's batch 8 built `ios-store-server-errors` and `ios-store-payment-required` (mirrors of `store-server-errors.yaml` and `store-payment-required.yaml`; unverified lines 580/1096 and the 402/404 half) and deleted them: the Get pill (`Border` + `TapGestureRecognizer`, `StorePage.xaml` about lines 106-150) is not in the iOS accessibility tree, so no selector reaches it (maestro hierarchy in run 48928158663). Both runs failed at "Scrolling DOWN until Get is visible".

**Touches:** `src/Dino/DinoReader.App/**/StorePage.xaml`, `.maestro/dino/ios-store-*.yaml`

**Work.**
- [ ] 1. Make the pill an accessibility element (a Button, as the subscription card uses) or give it an `AutomationId`; check the Android flows `store-server-errors` and `store-payment-required` still pass.
- [ ] 2. Restore `ios-store-server-errors` and `ios-store-payment-required` and run them in one `dinoreader-ios-sim.yml` batch (`flows` input); report the run link.

**Verification.** Both iOS flows print `FLOW PASS` in one run; the Android flows still pass.

**Not yet verified.**
- The Android flows `store-server-errors` and `store-payment-required` after the pill got `IsInAccessibleTree` and an `AutomationId` (review finding 2): pending, run on the emulator after the push.
- Both iOS flows in one `dinoreader-ios-sim.yml` batch: pending.

#### From review
- The iOS store flows have no `clearState` and run once per fresh simulator install, as every sibling iOS flow in `.maestro/dino` (the launch passes arguments, no clearState); a rerun on a reused simulator would find the gingerbread-man book already on the shelf (review finding 4, recorded in each flow's header).
