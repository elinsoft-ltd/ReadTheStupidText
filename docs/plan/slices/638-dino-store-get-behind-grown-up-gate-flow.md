### Slice 638 — Dino: Store Get behind the grown-up gate: scripted flow
**Product:** Dino

*Planned 2026-12-13 (plan-cleanup, from Slice 627 item 17); not started.*

*Plan-cleanup check 2026-12-13: keep open (not started, no wait, nothing to move out). Read on origin/main: no gate-sum hook in `src/Dino/DinoReader.App` (only `enter-grown-up tab=` in `GalleryPage.xaml.cs`), and no Store-Get-through-the-gate flow in `.maestro/dino/` (only `store-payment-required.yaml`, `store-server-errors.yaml`, `lock.yaml`, `grown-ups-button.yaml`); no PR mentions Slice 638.*

**Why:** Slice 627 item 17 (feedback-loop entry 1862): the real gate is a 3 s hold plus a sum; no flow drives it (`lock.yaml`, `grown-ups-button.yaml` say so; every flow uses the `enter-grown-up` hook). A device check of Store Get used raw `input tap`.

**Work:** add a Debug-only test hook that exposes the sum (or solves it), then a Maestro flow that holds 3 s, solves the sum and taps Store Get, so `tap.ps1` need not touch the store package. Existing failure-path flows: `store-payment-required.yaml`, `store-server-errors.yaml`.

**Verify:** the flow runs on the S21.

**Touches:** `src/Dino/DinoReader.App/` (the Debug-only test hook), `.maestro/dino/` (the new flow beside `store-payment-required.yaml` and `store-server-errors.yaml`), `tools/emulator/tap.ps1`
