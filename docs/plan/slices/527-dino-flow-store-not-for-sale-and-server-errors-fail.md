### Slice 527 — Dino: `store-not-for-sale` and `store-server-errors` fail on the S21
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.maestro/dino/store-not-for-sale.yaml`, `.maestro/dino/store-server-errors.yaml`, `src/Dino/DinoReader.App/Testing/TestStore.cs`, `src/Dino/DinoReader.App/Testing/TestStore.Books.cs`, `src/Dino/DinoReader.App/Testing/FakePurchases.cs`, `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`

**Why.** Check: `store-not-for-sale` (Slice 358) and `store-server-errors` (Slice 357). Expected: a sold book with no price shows the `StoreRowNotForSale` strip; a refused Get (status429 test store) shows its reason. Seen, each twice at the same step (run4.log and run9.log): `Assert that id: StoreRowNotForSale is visible` FAILED; `Assert that "Get" is visible` FAILED. `paid-books`, `store-payment-required`, `store-restore` pass on the same build, so the test store itself works; likely a common cause in the paid-row rendering (not confirmed).

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Read both debug folders at the failing step.
2. Find the shared cause (row state when `fake-purchases` is on) and fix it, or fix the flows.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
