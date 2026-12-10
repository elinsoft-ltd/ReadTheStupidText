### Slice 601 — Dino: the app freezes and is killed right after a subscription is bought (iOS), and dies again after a cancel
**Product:** Dino

*Planned.*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Purchases/StoreKit2Bridge.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/Crashes/IosCrashHooks.cs`, `src/Shared/Sirous.Reading.Application/Crashes/CrashReport.cs`, `worker/crashes.ts`, `tools/crashes/pull-crashes.mjs`, `.maestro/dino/subscription.yaml`, `.maestro/dino/ios-subscription-flip.yaml` (new), `.github/workflows/dinoreader-ios-sim.yml`, `tests/Dino/DinoReader.Tests/**`, `tests/Shared/Shared.Tests/**`

**Why.** Owner, 2026-12-10, after testing the iOS TestFlight build: "there is a really bad bug. after purchasing the yearly package the app died. I subimted the report. I also canceled the subscription and it dies again."

**What the records show** (read 2026-12-10, about 20:10-20:20 UTC; Dino 1.138.3, build 20261210.163807, TestFlight, iPhone on iOS 16; `pull-crashes.mjs --app dino --from 2026-12-10 --to 2026-12-11 --channel testflight --tail 400`):

- The purchase itself worked. App log, last lines of session `fda3d8e012458a7f92c2b045f8391dcf`:
  `20:04:20.589 [Purchases] storekit2 update product=uk.sirous.dinoreader.sub.yearly`,
  `20:04:20.769 subscription Active ends=2026-12-11 grants=True changed=True`,
  `20:04:21.216 app foreground`,
  `20:04:21.554 [Purchases] subscription from the Worker Active ends=2026-12-11 grants=True`. Then nothing.
- A `hang` record in the same minute: MXHangDiagnostic, 9.793768 s. Its main-thread stack is inside a UIKit layout pass with `-[Microsoft_Maui_Platform_WrapperView layoutSubviews]` on the path. The stored stack is cut at 16384 characters, before the part that holds 189 of the 190 samples, so the view that was stuck is not named.
- An `unclean_exit` record at 20:05Z for that session: "The run marker was left behind; last page NavigationPage".
- A second session (`323bee73f0b94cc30a6d2cae16ff15c4`) started 20:05:58 and went quiet at 20:06:15; the server logged the cancel at 20:07:55. No record of the second death existed yet (the app sends it at its next launch).
- Apple holds no TestFlight crash submission for Dino newer than 2026-11-06 (`pull-apple.py --app dino --builds 10`, twice). The iPhone was not reachable from the PC (no cable, no libimobiledevice).
- Before the purchase the state was `subscription Expired ends=2026-11-16 grants=False`.

**Likely cause (read from code on `origin/main`, not yet shown by a run).** When the subscription flips, `BookPurchases.Changed` fires; `GalleryPage.OnPurchasesChanged` (`GalleryPage.xaml.cs:517`) asks for a shelf rebuild; `ApplyBuiltShelf` (`:767-803`) clears the bound collection and adds every tile back on the main thread while the book list is hidden behind the Store tab (the buy starts there), each tile's template changes (the lapsed veil, the lock badge, two buttons, opacity), then `ApplyShelfBanners` changes the list's margin. `Changed` fires a second time on the Worker's answer, so a second full rebuild follows the first. `SettingsPage` (`SettingsPage.cs:245`) and `StorePage` (`StorePage.xaml.cs:447`) listen too. The purchase code itself has no blocking call. A third rebuild is possible if the purchase sheet stops the window (`App.xaml.cs:550-562`, `GrownUpMode.Leave`).

Not the same stack as Slice 400's watchdog kill (that one names `Microsoft_Maui_Platform_ContentView layoutSubviews`), and Slice 400 item 3d (the first iOS layout walk on the simulator) has not run. A search of the dotnet/maui tracker on 2026-12-10 (14 searches: WrapperView/ContentView layoutSubviews, layout hang or loop, watchdog, CollectionView changed while hidden, Border/Shadow cycles) found no matching hang report and no workaround; closest are #31048 (a crash in `WrapperView.LayoutSubviews`, closed without a repro) and #41479 (an open iOS layout-cost umbrella).

The cancel: a cancelled plan stays active until its end date, so the code read expects no shelf rebuild for it. Why the app died the second time is not known.

**Decisions.**
- Decided by this plan: reproduce first, on the iOS simulator, with the Debug hook that flips the subscription without a purchase (`fake-subscription state=active`, `Testing/DinoTestCommands.Purchases.cs`); fix what the run shows; never ship a guess as the fix.
- Decided by this plan: the fix must hold on Android as well; the same shelf code runs there, so the same flow runs on both.
- Decided by this plan: a freeze report must name where the app was stuck, so the stack cut is fixed in this slice.

**Work.**
- [ ] 1. Reproduce on the iOS simulator: new flow `.maestro/dino/ios-subscription-flip.yaml` (open the corner, pass the gate, open the Store tab, flip the subscription to active with the Debug hook while the Store tab is on top, go back to the shelf, flip it to expired, then to active with a later end date as a cancel stand-in), run through `dinoreader-ios-sim.yml` on an iOS 16 and a current simulator, with the Slice 400 layout tally (`[Layout] slow page=...`) and a `[Subscription] shelf total= shown=` line printed before and after each rebuild. Record the main-thread time of each rebuild and the number of layout passes. If the hook cannot raise the same events as a real StoreKit update (the `storekit2 update` line, `Changed` twice, the app-foreground event), extend it until the log shows the same sequence as the owner's log above.
- [ ] 2. Make a freeze report readable: in `IosCrashHooks.cs` keep the heaviest path of the MetricKit call-stack tree first (walk by sample count) so the 16 KB cap (`IosCrashHooks.cs:14`, `CrashReport.cs:65`, `worker/crashes.ts:41`) cuts the light branches, not the stuck one; unit-test it with the stored hang payload from this slice's record; `pull-crashes.mjs` prints that path symbolicated.
- [ ] 3. Fix the freeze the run in item 1 shows. Expected shape, to be confirmed by the run: one rebuild per subscription change (the Worker's answer raises `Changed` only when it differs from what the store already said); tiles whose lock state changed are updated in place instead of the whole collection being cleared and refilled; nothing is rebuilt while the book list is hidden (the rebuild waits until the Books tab is shown); Settings does not rebuild while hidden. If the run shows a different cause (a layout loop, the window stop path), fix that instead and write what it was here.
- [ ] 4. Any wait over 500 ms that remains after the fix shows a loading state on the shelf, per the app's rule.
- [ ] 5. The cancel: reproduce a cancel in the flow from item 1 (auto-renew off, same end date, the manage sheet closing) and read the crash store once more for the second death's record (`pull-crashes.mjs --app dino --from 2026-12-10 --channel testflight --tail 400`, session `323bee73f0b94cc30a6d2cae16ff15c4`). Fix what they show in this slice if it is the same freeze; if it is a different bug, write its own slice. If the record has not arrived by then, the Watch line in `plan.md` carries it.
- [ ] 6. `StoreKit2Bridge.OnAnswer` (`StoreKit2Bridge.cs:187-190`) swallows every exception without a trace: report it as a fallback (`FallbackArea`) so a lost store answer leaves a line.
- [ ] 7. Android: run `.maestro/dino/subscription.yaml` with the same flips and timings on the S21 dev build; the same limits apply.

**Verification.**
- Before the fix, item 1's run shows the freeze (or a rebuild time and layout-pass count far over the limit) on the iOS simulator; after the fix the same flow, same command, shows each rebuild under 500 ms on the main thread, no `hang` record and no `[Layout] slow` line, on both simulators.
- Android: the same numbers from the S21 run of `subscription.yaml`.
- Unit tests: one `Changed` per real state change; the heaviest-path cut on the stored hang payload.
- `dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj` and `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` green.

**Not yet verified** (cannot be reached by a tool): a real purchase and a real cancel on the owner's iPhone with the fixed TestFlight build; the simulator cannot buy.
