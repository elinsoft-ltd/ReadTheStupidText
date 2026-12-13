### Slice 630 — Dino: the Store Get pill is reachable on iOS, and the two store refusal flows come back
**Product:** Dino

*Built 2026-12-13, not merged. Each iOS flow passes alone on a fresh simulator; running both in one batch does not hold yet, and the Android flows are unchecked (see Not yet verified and Outstanding work).*

*Changed while building:*
- `StorePage.xaml`: the Get, Buy and Try again pills carry `AutomationId` `StoreRowGet`, `StoreRowBuy`, `StoreRowTryAgain` and `AutomationProperties.IsInAccessibleTree`.
- `.maestro/dino/ios-store-server-errors.yaml` and `ios-store-payment-required.yaml` are restored (from `cf26a00b4^`), with `fake-purchases` passed in the first launch's arguments before `skip-first-run`. The first-run page is awaited by its "Continue" text (an optional wait); `skip-first-run` runs only when "Continue" is still showing.
- Real cause, found by device run 49065798730 (iOS hierarchy dump): the old iOS order ran `skip-first-run` before `fake-purchases`, so the sold book already said "On the shelf" and no Get pill existed. Slice 561's "pill not in the accessibility tree" diagnosis may have been this ordering. The accessibility change is kept as specified but is not shown to be needed.
- Device results (iOS simulator, ref `feat/s630`): batch run 49069087802: `ios-store-server-errors` FLOW PASS; `ios-store-payment-required` FLOW FAIL at the Get scroll, because the first flow's `skip-first-run` had put all four Debug test books on the same simulator's shelf (iOS has no `clearState`). Run 49071588712: `ios-store-payment-required` alone on a fresh simulator FLOW PASS.
- Android: `store-server-errors` and `store-payment-required` fail at `scrollUntilVisible "Get .*<title>.*"` both with this change and with `StorePage.xaml` reverted to `origin/main` (same failure; Slice 578 already notes `store-payment-required` fails the same step on unchanged main). Not caused by this slice.

**Why.** Slice 561's batch 8 built `ios-store-server-errors` and `ios-store-payment-required` (mirrors of `store-server-errors.yaml` and `store-payment-required.yaml`; unverified lines 580/1096 and the 402/404 half) and deleted them: the Get pill (`Border` + `TapGestureRecognizer`, `StorePage.xaml` about lines 106-150) is not in the iOS accessibility tree, so no selector reaches it (maestro hierarchy in run 48928158663). Both runs failed at "Scrolling DOWN until Get is visible".

**Touches:** `src/Dino/DinoReader.App/**/StorePage.xaml`, `.maestro/dino/ios-store-*.yaml`

**Work.**
- [x] 1. Make the pill an accessibility element (a Button, as the subscription card uses) or give it an `AutomationId`; check the Android flows `store-server-errors` and `store-payment-required` still pass. (Done with `AutomationId` plus `IsInAccessibleTree`. The Android check ran and both flows fail on unchanged main too; it is in *Not yet verified*.)
- [x] 2a. Restore `ios-store-server-errors` and `ios-store-payment-required`.
- [ ] 2b. Run them in one `dinoreader-ios-sim.yml` batch (`flows` input) and report the run link. Not done: batch run 49069087802 passed the first flow and failed the second, because iOS has no `clearState` and the first flow leaves all four Debug test books on the shelf. Each flow passes alone on a fresh simulator (run 49071588712 for payment-required). See Outstanding work.

**Verification.** Both iOS flows print `FLOW PASS` in one run; the Android flows still pass. Met so far: each iOS flow passes alone on a fresh simulator. Not met: one batch, and the Android flows.

**Outstanding work.** A test hook that clears shelf and first-run state between iOS flows, or running the two flows as two separate `dinoreader-ios-sim.yml` dispatches. Kept in this slice, no new slice.

**Not yet verified.**
- [phone] The Android flows `store-server-errors` and `store-payment-required` still pass: they fail at `scrollUntilVisible "Get .*<title>.*"` with this change and with `StorePage.xaml` reverted to `origin/main`, so they fail on unchanged main (Slice 578 already notes it for `store-payment-required`). Re-run once that failure is fixed.
- [session] Both iOS flows in one `dinoreader-ios-sim.yml` batch: not met, needs the shelf-reset hook or two dispatches (Outstanding work).

#### From review
- The iOS store flows have no `clearState` and run once per fresh simulator install, as every sibling iOS flow in `.maestro/dino` (the launch passes arguments, no clearState); a rerun on a reused simulator would find the gingerbread-man book already on the shelf (review finding 4, recorded in each flow's header).
- review read: D:/ReadTheStupidText-worktrees/reviews/s630-high.md findings 5/5 "Missing space before HeightRequest makes the XAML malformed."
- review read: D:/ReadTheStupidText-worktrees/reviews/s630-medium.md findings 6/6 "Try again pill reuses GetHint as its description."
- review read: D:/ReadTheStupidText-worktrees/reviews/s630-suite.md findings 0/0 (suite results, no numbered findings) "tools/emulator/lint-flows.ps1: exit 0, 230 flows, 0 findings"
- High: #1 (malformed XAML), #3 and #4 applied by the fixer.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s630-high.md`): "Android effect of IsInAccessibleTree and AutomationId is unverified" - needs the Android emulator run; recorded in *Not yet verified* (the run later failed the same way on unchanged main).
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s630-high.md`): "The slice file records no verification yet" - a docs item, done in this update-docs pass.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "Border pill may still be invisible to iOS accessibility; fix unproven" - speculation about an unproven fix; the iOS simulator run is the proof, and a Button overlay would need a handler signature change outside Touches. The run showed the real cause was the flow order, not the pill.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "Try again pill reuses GetHint as its description." - screen-reader wording nit outside this slice.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "Flow selects the pill by text regex, not the new StoreRowGet id." - the label regex mirrors the Android flow; the id switch is the fallback if CI cannot find the pill (it did find it).
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "No clearState; a rerun on a reused simulator finds the book owned and times out" - same as high #4, matches the sibling iOS flows. Run 49069087802 later showed the same shelf problem across two flows in one batch (Outstanding work).
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "expect-log lines are dropped on iOS" - the log verification stays unread; those log checks belong to the two older store slices, which stay open there; this slice only makes the pill reachable.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`): "Items 1 and 2 unticked though XAML and both flows are restored" - a docs item, done in this update-docs pass.

## Review
Findings files:
- `D:/ReadTheStupidText-worktrees/reviews/s630-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s630-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s630-suite.md`
