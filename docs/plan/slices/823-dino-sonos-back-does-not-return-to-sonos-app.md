### Slice 823 — Dino: Back on the Sonos link screen does not go back to the Sonos app
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** `screen` `sonos_link:result_cancelled` (new action beside `result_returned`): the person left the link screen and went back to the Sonos app without connecting. With a test that it fires, and its line in the event catalogue.

**Touches:** `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/SonosResult.android.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/SonosLinkWiringTests.cs` (over 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 766, Android emulator x86_64, e228a417b, 2026-12-29, twice. Board card `readthestupidtext/slice-766/bug-back-twice-no-result`.

#### Evidence

- `D:/ReadTheStupidText-worktrees/run-all-waves/2026-12-28-1931/s766/item4-emulator/` (`D2.log`, `D2-back1.png`, `D2-back2.png`): after Back, Dino stays open and the calling app gets no answer that the person cancelled.
- Likely cause (read from the code): `SonosLinkPage.xaml.cs` returns an answer (`ReturnResultAsync`) only after a finished Connect.

#### How to see it

Start the link with the test caller in `tools/emulator/sonos-caller` and press Back on Dino's Sonos screen.

#### Work

- [x] **1.** When a Sonos app opened Dino for an answer, Back on the Sonos link screen answers "cancelled" and closes that window, so the person is in the Sonos app again. Dino opened from its own icon is unchanged: Back never closes it by surprise (Decision 169).
  *Built:* `SonosLinkPage.OnBackButtonPressed` (all platforms) calls `TryCancelToSonos` on Android only. It acts when a Sonos app waits (`WaitingSonosHost()`: `SonosResult.WaitingHostOf(this) ?? _tripHost`, not finishing or destroyed) and no connect runs (`_connecting`) and the link is not finished (`_done`); it then runs `CancelToSonosAsync` through `BackgroundWork.Run`: `SonosResult.SetCancelled` (`Result.Canceled`, no extras, in `SonosResult.android.cs`), `LeaveBeforeFinishAsync`, `host.Finish()`, then counts `sonos_link:result_cancelled` once. A second Back while `_cancelling` is swallowed. If setting the result or finishing throws, the catch (`// no-fallback:` line) still leaves the page, as a plain Back does. Every other case returns `base.OnBackButtonPressed()`. `GoToPlusAsync`, `LeavePageAsync` and `ReturnResultAsync` are untouched, and nothing hooks `OnDisappearing`. Event: `ResultCancelled` in `UiUsage.cs` (and `All`), `SCREEN_ACTIONS` in `worker/events/lists.ts`, `worker/events-ui.test.mjs`, the `sonos_link` row of `docs/analytics/events.md`; tests in `SonosLinkWiringTests.cs`.
  *Back arrow (read, not run on a device):* the navigation bar's arrow also goes through `OnBackButtonPressed`. In dotnet/maui `main`, `ToolbarHandler.Android.cs` `BackClick()` calls `Window.BackButtonClicked()`, which calls `Page.SendBackButtonPressed()` then `OnBackButtonPressed()`; `NavigationPage.OnFrameworkBackButtonPressed` pops only when the page returns false. The system Back key and gesture end in the same `Window.BackButtonClicked()` (`MauiAppCompatActivity.Lifecycle.cs`); with predictive back the callback is enabled because the page has an override (`Window.CanConsumeBackNavigation`). Read on `main`, not on the .NET 11 tag: not seen on a device.
- [x] **2.** iPhone: read what Back (or the close button) on the same screen does when Sonos opened it, and make it go back to Sonos the same way, or write here why the system already does it.
  *Decision: no change on iOS.* Sonos opens Dino by a link, not for a result, so there is no result to set (no iOS counterpart of an activity result). After an app is opened from another app's link, iOS itself shows a "back to <previous app>" control in the status bar, which returns to the app that opened Dino (read: the Apple Developer Forums threads "How to switch back to previous app on iOS?" (developer.apple.com/forums/thread/44037) and "Hide/Remove 'Back to previous app' button" (thread 11444), and the iMore explainer "Deep and back linking in iOS 9"; I found no Apple API that returns to the calling app by itself). The app knows the Sonos address (`SonosLink.CallbackOf`) only from the Worker's answer to a confirm, which is sent after a finished Connect; before that there is no address Dino may open, and no Sonos address is invented. So Back on iOS keeps what it does today. Not seen on a device or the simulator (no iPhone here).

## Review

Review 1 (high, `s823-high.md`, sha 8b8b21d7): Important findings: 0. Small findings, not fixed:

- `SonosLinkPage.Load` never clears `_tripHost` when a later link finds no Plus trip; reaching it needs a second link while the page reopened after a Plus trip is still open, so Back could answer an old Sonos activity. Fix: clear `_tripHost` in `Load` when `SonosPlusTrip.Take` returns null.
- If `SetCancelled` or `Finish` throws, the catch only leaves the page and counts nothing, so Sonos keeps waiting. A live, not finishing activity does not normally throw. Option: retry `Finish` there or count `ResultFailed`.
- The new tests read the source (order of calls), like the Slice 766 ones; the emulator run with `sonos-caller` is the real check (in Verification, open).
- Back while a connect runs (`_connecting`) keeps today's behaviour on purpose.

**Verification:** on the emulator with `tools/emulator/sonos-caller`, one Back gives the caller a cancelled answer; a finished Connect still gives its normal answer; Dino opened from its icon keeps its Back behaviour. iPhone: the simulator or the line goes on `docs/plan/unverified.md`.
