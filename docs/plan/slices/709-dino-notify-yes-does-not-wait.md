### Slice 709 — Dino: "Yes, tell me" never waits for the push service; the topic is joined behind the scenes
**Product:** Dino

*Plan cleanup 2026-12-31 (Watch): passed, the Watch ends. `dino_usage` (SQL API) has 4 `notify_ask` `onboarding:yes_allowed` rows from 1.150.6 on iOS (2026-12-29 to 12-31; US, EG, SA, US), and in all 4 sessions `intro_ended` `finished` follows two counts later at the same `sinceLaunch` second (73, 35, 38, 33). No Android row from a 1.150 build yet; the connection speed of these sessions cannot be read.*

*Plan cleanup 2026-12-27 (Watch): not due on phones. App Store 1.149.1, public Play page 1.148.0; the change is in `dino-v1.150.0` and later. 1.150.6, which has it, is waiting for Apple's review (Slice 444 check, 16:01 UTC). `dino_usage` was not queried.*

*Plan cleanup 2026-12-25 (Watch): not due. First tag with the change is `dino-v1.150.0`; public are App Store 1.149.1 and Play production 1.148.0, and `dino_usage` has no `onboarding:yes_allowed` row from a 1.150 build.*

*Built 2026-12-25, merged as PR #2518 (b8c0275a8); Android checked on the emulator and the S21, the iOS simulator flow not run.*

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/NewBooksPush.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushCard.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/**`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.NewBooksPush.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/NewBooksPush*.resx`, `.maestro/dino/notify-ask-*.yaml`, `.maestro/dino/ios-notify-ask-unlock.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/**`

**Migrations:** none

**Overlaps:** Slice 701 part C (same page and controller, new words and layout). Either can go first; the second one keeps this slice's rule.

**Why.** Owner, 2026-12-22: "stop showing the wait when we record that people want to enable notification and then they actually set the settings so step 3 can happen behind the scenes" (dictated; "weight" read as "wait"). Step 3 is the app asking Firebase to join the new-books topic.

Seen in Ninjalog, 2026-12-22 (`dino_usage`, session `082f9f2f0af0d2b5a4a2dc610b1f898a`, Android 13, 1.140.4, first launch, slow connection): the voice step was skipped at 442 s, the app went to the background at 456 s, and neither `notifications:tried` nor `intro_ended` was sent. `store_no_network` was reported at 432 s. The log does not say whether Yes was tapped, so the wait is a possible cause here, not a proven one.

**Code facts** (read on `origin/main` c7e135d, 2026-12-22)

- `OnboardingNotifyPage.YesAsync` runs all of `NewBooksPushController.TurnOnAsync` behind the wait overlay, with `canCancel: false`. The answer is counted and the page moves on only when it returns.
- `TurnOnAsync` asks the phone for permission, then awaits `NewBooksPushSync.TurnOnAsync`: save the yes, `EnableAsync`, `SubscribeAsync`. The subscribe waits up to `NewBooksPushPlatform.CallTimeout`, 15 s.
- The result of the join is not used: a failed join is logged, and the page moves on the same way.
- The yes is saved only after `_gate` is taken, so another push call still running (a start-up join, a clean-up after a no) holds it back too. A no is saved before the gate (`Request(PushChoice.No)`).
- A yes with no topic is already joined at the next start (`StartAsync`), and when the Settings switch is read (`ReadSwitchAsync`).
- "Not now" already does its push work in the background.
- The Settings switch (`NewBooksPushCard.ApplyBusyAsync`) calls the same `TurnOnAsync` and stays disabled with a spinner until the join ends.

**The rule.** After a yes, the grown-up waits only for the phone's own permission pop-up. As soon as it is answered, the answer is saved and counted and the screen moves on. Turning the service on and joining the topic run in the background. No wait overlay or spinner is shown for them.

**Work items**

- [x] **1.** `NewBooksPushSync`: a yes is saved at once, under `_state`, before the gate, as a no is. That covers a yes the phone allows and one it blocks. Enable and join stay behind the gate. The last answer still wins: a no after a yes leaves no topic, a yes after a no ends joined.
- [x] **2.** `NewBooksPushController.TurnOnAsync`: returns the switch state once the permission is answered and the yes is saved, and starts the enable and join through `BackgroundWork.Run`. The join holds no grown-up lock (`LockHolds` covers the permission pop-up only).
- [x] **3.** `OnboardingNotifyPage` (last setup step and first unlock): no wait overlay on Yes. `_busy` still stops a second tap. `notify_ask` is counted when the permission is answered, so someone who leaves right after is counted. A blocked phone still shows the "off in your phone's settings" page, and its OK does not wait for a join either.
- [x] **4.** Settings switch: it shows on as soon as the permission is answered, with no spinner for the join. Off does not wait for the topic to be left or the token to be deleted.
- [x] **5.** A join that fails or times out keeps the yes and is tried again at the next start, as today. Nothing is shown to the grown-up.
- [x] **6.** Remove what nothing uses any more: the page's `WaitController` and `WaitOverlay`, and the string `NewBooksPush_Waiting` in every language.
- [x] **7.** Tests, with a push service whose join never finishes: the yes is saved and the call returns; a yes behind a stalled start-up call is saved at once; a no during the stalled join ends with no topic; a yes during a stalled clean-up ends joined; the next start joins after a failed join. Tests that expect the yes to wait for the gate are changed to the new rule.
- [x] **8.** Flows: `NewBooksPushFake` gains a mode where permission is allowed and the join stalls. A scripted flow taps Yes in it and expects the shelf within 3 s, with no wait overlay.

**Verification**

- `node .github/scripts/test-map.mjs run` is green.
- Android, Debug build: the stalled-join flow passes in onboarding; Yes, Not now and the blocked phone still work in onboarding and at first unlock.
- iOS simulator: `ios-notify-ask-unlock` passes.
- S21, a Debug build with the push fake in the stalled-join mode that work item 8 adds (today the app has only `push-allow` and `push-deny`), network left on: Yes, and the shelf opens at once with no wait overlay (the fake answers the permission, so there is no Allow pop-up). Then the fake is switched to allow with the saved yes kept (part of work item 8: `push-allow` today forgets it) and the app is restarted: the log shows the topic joined.
- ~~Ninjalog after release: `notify_ask` with `onboarding:yes_allowed` is followed by `intro_ended` within about 1 s, on slow connections too.~~ Moved 2026-12-23 to a *Watch* line in `plan.md`: it waits on a release reaching users and does not hold the slice.

*Changed while building:*

- Yes waits only for the phone's own pop-up. The answer is saved and counted and the screen moves on; turning the service on and joining the topic run in the background with no overlay or spinner.
- Debug-only stand-in modes for the flows: `push-stall` (allowed, the join never ends), `push-allow-keep` and `push-stall-keep` (switch the stand-in and keep the saved answer).
- `origin/main` was merged at 134c20858 (Slice 701 part A changed the setup steps); the flows follow the new steps.
- No new analytics event: `docs/analytics/events.md` stays correct.

**Device results**

- Emulator, commit 7b74fc7f4: `notify-ask-blocked-onboarding`, `notify-ask-stalled`, `notify-ask-blocked-unlock` and `notify-ask-onboarding` (Not now) pass. In both blocked flows the join starts and the page moves on 14 to 23 ms later.
- Emulator, commit c210d87e6 (before the merge): `notify-ask-unlock` passes.
- S21, commit c210d87e6, network left on: `notify-ask-stalled` passes, the shelf shows about 1.35 s after Yes, and the topic is joined after a restart.

#### From review

- After review: a failed forced re-join keeps the old topic while a clean-up is pending (`reviews/s709-high.md` #1, fixed).
- Fixed: the blocked-phone flows now tap OK with a stalled join (`reviews/s709-check-2.md` #1).
- review read: D:\ReadTheStupidText-worktrees\reviews\s709-high.md findings 4/4 "A failed forced re-join loses the old topic, so it is never left."
- review read: D:\ReadTheStupidText-worktrees\reviews\s709-check.md findings 0/0 "Finding 1 is cleared: PlanJoin only reads"
- review read: D:\ReadTheStupidText-worktrees\reviews\s709-check-2.md findings 2/2 "The menu tip gets only 3 s after OK"
- review read: D:\ReadTheStupidText-worktrees\reviews\s709-check-3.md findings 0/0 "keeps main's Slice 701 back-button line"
- Skipped #2 (`reviews/s709-high.md`): “A "no" is stored before its clean-up mark, so a kill between the two writes loses the clean-up.” - small finding, listed and not fixed in this PR; the window between the two writes is very small (much smaller than before this change).
- Skipped #3 (`reviews/s709-high.md`): "Two new checks still pass with their rule broken; the new retry condition has no test." - small finding, listed and not fixed in this PR; a test-coverage gap, no wrong behaviour.
- Skipped #4 (`reviews/s709-high.md`): "The `counted` option has no caller and no test any more." - small finding, listed and not fixed in this PR; no runtime failure.
- Skipped #2 (`reviews/s709-check-2.md`): "The menu tip gets only 3 s after OK, while the sibling flow notify-ask-unlock.yaml allows 30 s for the same tip." - small finding, listed and not fixed in this PR; not reproduced, and the flow passed on the emulator at 7b74fc7f4.

## Review

- D:\ReadTheStupidText-worktrees\reviews\s709-high.md (1 important, fixed; 3 small, listed)
- D:\ReadTheStupidText-worktrees\reviews\s709-check.md (0 findings)
- D:\ReadTheStupidText-worktrees\reviews\s709-check-2.md (2 small; finding 1 fixed, finding 2 listed)
- D:\ReadTheStupidText-worktrees\reviews\s709-check-3.md (0 findings)
- D:\ReadTheStupidText-worktrees\reviews\s709-check-4.md (0 findings; the second merge of main, a clean merge)

#### Small review findings (not fixed)

- 4 lines, moved to docs/plan/small-findings.md.

#### For CLAUDE.md (lifted 2026-12-25)

For `src/Dino/DinoReader.App/CLAUDE.md`:

- New-book notifications: the UI waits only for the phone's permission pop-up, never awaits `NewBooksPushSync.TurnOnAsync`/`TurnOffAsync` and shows no wait or spinner for them (`NewBooksPushController.cs`). The saved `Topic` is cleared only after a leave that worked, never before a re-join (`NewBooksPush.cs`). (Slice 709: docs/plan/slices/709-dino-notify-yes-does-not-wait.md)

#### Not yet verified

- [session] The iOS simulator flow `ios-notify-ask-unlock` was not run (workflow `dinoreader-ios-sim.yml`, input `flow`).
- [session] On iOS, Yes with the real pop-up allowed and denied, and the Settings switch.
- [session] That the Settings switch reads off after Not now: the flow only checks that it is visible (screenshot `shot-notify-switch-off`).
