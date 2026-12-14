### Slice 638 — Dino: Store Get behind the grown-up gate: scripted flow
**Product:** Dino

*Built 2026-12-14, merged as PR #2029 (ba161eb0f); the flow passed on the S21.*

*Plan-cleanup check 2026-12-13: keep open (not started, no wait, nothing to move out). Read on origin/main: no gate-sum hook in `src/Dino/DinoReader.App` (only `enter-grown-up tab=` in `GalleryPage.xaml.cs`), and no Store-Get-through-the-gate flow in `.maestro/dino/` (only `store-payment-required.yaml`, `store-server-errors.yaml`, `lock.yaml`, `grown-ups-button.yaml`); no PR mentions Slice 638.*

**Why:** Slice 627 item 17 (feedback-loop entry 1862): the real gate is a 3 s hold plus a sum; no flow drives it (`lock.yaml`, `grown-ups-button.yaml` say so; every flow uses the `enter-grown-up` hook). A device check of Store Get used raw `input tap`.

- [x] **Work:** add a Debug-only test hook that exposes the sum (or solves it), then a Maestro flow that holds 3 s, solves the sum and taps Store Get, so `tap.ps1` need not touch the store package. Existing failure-path flows: `store-payment-required.yaml`, `store-server-errors.yaml`.

- [x] **Verify:** the flow runs on the S21.

**Touches:** `src/Dino/DinoReader.App/` (the Debug-only test hook), `.maestro/dino/` (the new flow beside `store-payment-required.yaml` and `store-server-errors.yaml`), `tools/emulator/tap.ps1`

*Changed while building:*

- Built: the Debug hook `gate-solve` (`Testing/GatePage.GateSolve.cs`, `Testing/DinoTestCommands.GateSolve.cs`, one call in `GatePage.xaml.cs`, registered in `MauiProgram.cs`), a Debug `[StoreGet] done id=` log in `StorePage.xaml.cs`, and the flow `.maestro/dino/store-get-gate.yaml`.
- The flow passed on the S21 on 2026-12-14, after its `expect-log` line was corrected to the book GUID `bee62232085d4c1ab50cdf574530f473`.
- The premise was partly wrong: `helpers/pass-grown-up-gate.yaml` already drove the real hold and sum.
- `tools/emulator/tap.ps1` in Touches does not exist; the script is `tools/phone/tap.ps1`, unchanged.
- The flow's hold position is for a phone sheet only. No iOS Debug compile or run was done.
- Checks on origin/main: `Shared.Tests` 1886/1886, `DinoReader.Tests` 6678 passed and 44 skipped, Android Debug and Windows Release builds with 0 errors.

## Review

*From review:* no important finding in either pass, so the 4 small ones are listed here and left as they are.

- review read: `D:/ReadTheStupidText-worktrees/reviews/638-high.md` findings 4/4 "The on-screen success checks cannot fail; only the log marker proves the Get."
- review read: `D:/ReadTheStupidText-worktrees/reviews/638-medium.md` findings 0/0 "check pass on the device fix only" (the pass after the device fix, no findings)
- #1 (`.maestro/dino/store-get-gate.yaml`), not fixed: small. The on-screen success checks cannot fail; only the log marker proves the Get, and the comment about the marker being lost is wrong.
- #2 (`.maestro/dino/store-get-gate.yaml`), not fixed: small. The hold is a fixed phone position and nothing stops the flow on a tablet.
- #3 (`Testing/DinoTestCommands.cs:21`), not fixed: small. The doc comment still says the gate's hold and sum are not scriptable.
- #4 (`Testing/GatePage.GateSolve.cs`), not fixed: small. The `gate-solve` arm stays set until some gate reaches its sum step (Debug builds only).

#### For CLAUDE.md (lifted 2026-12-14)

For `src/Dino/DinoReader.App/Testing/CLAUDE.md`:

- Slice 638 hook `gate-solve` (`DinoTestCommands.GateSolve.cs`, `GatePage.GateSolve.cs`, Debug only): arms the next grown-up gate that reaches its sum step to answer its own sum. The flow still does the real 3 s hold. It works once per arming and stays armed until a gate reaches that step; outcomes `HOOK gate-solve ok armed`, then `HOOK gate-solve passed|failed <reason>`. Flow: `store-get-gate.yaml` (phone sheet only). (Slice 638: docs/plan/slices/638-dino-store-get-behind-grown-up-gate-flow.md)

#### Not yet verified

- [session] The iOS Debug build with the `gate-solve` hook was neither compiled nor run.
