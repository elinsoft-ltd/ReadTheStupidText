### Slice 629 — Dino: our own "Want to know when a new book is in?" page before the phone's notification prompt
**Product:** Dino

*Planned 2026-12-12 from the owner's brief (canvas "Dino Reader playlists", screens 13a and 13b, https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj#artboard-NotifyAsk), settled in RefineScope the same day; not started.*

resume: not started; nothing waits on the owner. Screens 13a and 13b are in the repo since commit d90d20611 (2026-12-13 14:50: `docs/design/dino-reader/2026-12-10-playlists/project/NotifyAsk.dc.html` and `NotifyAskUnlock.dc.html`). The earlier `/design-login` ask was wrong: the canvas is a claude.ai artifact, which DesignSync and that login cannot read (ClaudeSkills Slice 115). Claim PR #1957 is closed and branch `feat/s629` keeps the resume note. The builder reads the two files (item 1), then builds items 2-8.

*Plan-cleanup check 2026-12-13 14:48 (verdict: keep open, nothing built; supersedes the resume line above on the import route): origin/main 7679a3e71: `OnboardingNotifyPage` absent from `src`; `StorePage.PushOffer.cs` still there; 0 notify screens under `docs/design/dino-reader/2026-12-10-playlists/` (only 8 screens and `canvas.json`); PR #1957 CLOSED. Per plan.md line 108 (feedback loop, 14:35) the owner did run `/design-login`, but DesignSync cannot import the canvas (a claude.ai artifact), so item 1 is imported by an interactive main-thread session via the Claude Docs connector, or from images the owner exports; that is the builder's step, not a wait. user-says for "design-login", "13a", "notify ask": 0 messages. Own work left: items 1-8, all open.*

*Plan-cleanup check 2026-12-13 (verdict: keep open, nothing built): live reads on origin/main 94e4837d3: `OnboardingNotifyPage` is not in `src` (only this slice file mentions it); `NewBooks/StorePage.PushOffer.cs` still exists; no 13a/13b/notify screen under `docs/design/dino-reader/2026-12-10-playlists/` (0 matches); PR #1957 CLOSED; user-says for "design-login", "13a" finds no owner report. Own work left: items 1-8, all open.*

*Plan-cleanup check 2026-12-12 (verdict: keep open, nothing built, not an outside wait): live reads on origin/main 4da6ef538: `OnboardingNotifyPage` does not exist; `StorePage.PushOffer.cs` still there; screens 13a/13b are not in `docs/design/dino-reader/2026-12-10-playlists/project/` (only `canvas.json`, 1847 bytes, and 8 other screens); PR #1957 is CLOSED (2026-12-12T19:44Z); branch `feat/s629` exists (ea62c1e4). The "parked: outside" label is wrong under rule 4: `/design-login` is an owner login step, not a wait on an event, so it moved to Outstanding work (index block) and item 1 stays the first own-work item for the next builder. The owner's 2026-12-12T14:17 message (user-says) is about the question answers already in Decisions; no one has reported running `/design-login`.*

**Touches:** `docs/design/dino-reader/2026-12-10-playlists/` (screens 13a/13b copied in), `src/Dino/DinoReader.App/Onboarding*.cs`, `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (new), `src/Dino/DinoReader.App/NewBooks/**`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/ShelfMenuTip.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/Platforms/Android/**`, `src/Dino/DinoReader.App/Platforms/iOS/**`, `src/Dino/DinoReader.App/Testing/**`, `src/Dino/DinoReader.App/Resources/Strings/**`, `src/Dino/DinoReader.Core/NewBooksPush.cs`, `src/Dino/DinoReader.Core/OnboardingDemo.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `worker/events.ts`, `tests/Dino/DinoReader.Tests/**`, `.maestro/dino/**`

**Replaces:** the one-time Store offer of Slice 470 item P5 (`src/Dino/DinoReader.App/NewBooks/StorePage.PushOffer.cs`):
- Shown once, the first time a grown-up opens the Store, when `NewBooksPushRules.OfferDue(Choice)` (Choice is `Unasked`): now this page, in onboarding or on the first unlock; the Store no longer asks (owner, answer to question 2).
- Only behind the grown-up area, so a child never sees the phone's pop-up (Slice 470 owner decision): onboarding is the grown-up's set-up, and 13b shows only after the grown-up lock opens.
- "No" is final, saved as `PushChoice.No` through `TurnOffAsync`: kept ("Not now" saves the same).
- "Yes" runs `TurnOnAsync` behind the wait overlay (`Wait_Saving`, only after 500 ms): kept.
- Phone refuses gives `BlockedByPhone` and the denied explanation: kept, now with the "Open phone settings" button (item 6).
- Hidden where push is not available (`NewBooksPushController.Available` false: Windows, no Firebase config, emulator, simulator, test installs): kept.

## Why

Owner: today the phone's notification prompt is the first thing a family sees about new-book notifications (and only if they open the Store). A short page of our own, with an example of the notification, explains it first and asks the phone only after a yes.

## Code facts (read from origin/main b2e847063, 2026-12-12)

- The ask today is only the Store offer (`NewBooks/StorePage.PushOffer.cs:12-45`) and the Settings switch "New book alerts" (`NewBooks/NewBooksPushCard.cs`, added at `SettingsPage.cs:294`); both call `NewBooksPushController.TurnOnAsync` (`NewBooksPushController.cs:103-105`).
- Delivery is Firebase topics (remote push), Android and iOS; not built on Windows (`NewBooksPushCard.cs:12`, `NewBooksPushController.cs:81`).
- iOS asks `Alert | Sound` (`Platforms/iOS/NewBooksPushPlatform.ios.cs:41`); `PhoneAllowsAsync` counts only `Authorized`.
- `PushChoice` (`Unasked`/`Yes`/`No`) is the saved decision (`DinoReader.Core/NewBooksPush.cs:6-28, 68`).
- Onboarding is 5 steps today ("Step {0} of {1} · {2}", `AppResources.resx:120`); Your voice is last; Slice 620 (planned) adds Music and makes it 6. Saved step: `dino.onboarding.step.v1` (`OnboardingSteps.cs:16-33`); finish via `OnboardingRoute.Finish` (`OnboardingSteps.Route.cs:213`).
- No migration flag for "came from the old app": an install with a language set never runs first run (`FirstRunPage.xaml.cs:11-15`).
- Unlock: `GalleryPage.xaml.cs:640-647` arms the ⋮ tip (`ArmMenuTip`, retries `TryShowMenuTip` every 400 ms up to 12, lines 652-700); shown flag `ShelfMenuTipRule.ShownKey` (`ShelfMenuTip.cs:287`). No queue of first-unlock tips exists.
- No "open the app's notification settings" helper exists; only `AppInfo.Current.ShowSettingsUI()` for the microphone (`OnboardingVoicePage.cs:307-311`).
- `POST_NOTIFICATIONS` is declared (`Platforms/Android/AndroidManifest.xml:22`); minimum Android 9 (API 28), iOS 15.5.

## Platform rules used (read 2026-12-12)

- Android 13+: notifications are off until the person allows `POST_NOTIFICATIONS`; the app picks the moment; after a second "no" the system stops showing the dialog; Google suggests asking in context after an explanation. https://developer.android.com/develop/ui/compose/notifications/notification-permission, https://developer.android.com/training/permissions/requesting
- Android 12 and older: notifications are on by default, no system dialog. Same first URL.
- Android settings: `Settings.ACTION_APP_NOTIFICATION_SETTINGS` with `EXTRA_APP_PACKAGE` opens one app's notification settings. https://developer.android.com/reference/android/provider/Settings#ACTION_APP_NOTIFICATION_SETTINGS
- iOS: the system prompt shows once per install; ask in a context that explains why. Provisional authorization delivers quietly to Notification Center without a prompt (not used, decision 6). https://developer.apple.com/documentation/usernotifications/asking-permission-to-use-notifications
- iOS settings: `UIApplication.openNotificationSettingsURLString` opens the app's notification settings, iOS 16+; on 15.x fall back to `openSettingsURLString`. https://developer.apple.com/documentation/uikit/uiapplication/opennotificationsettingsurlstring
- Apple HIG Privacy: a custom screen before the system alert is allowed; it advises one button only (decision 2 keeps two, on the owner's answer). https://developer.apple.com/design/human-interface-guidelines/privacy
- App Store Review Guideline 4.5.4: push must not be required, promotional push needs opt-in consent wording in the app and an opt-out. https://developer.apple.com/app-store/review/guidelines/
- Google Play Families and Ads policies: no opt-in rule for promotional notifications found; the only notification rule is that ads must not imitate a system notification. https://support.google.com/googleplay/android-developer/answer/9893335, https://support.google.com/googleplay/android-developer/answer/9857753

## Decisions

1. Owner brief: page title "Want to know when a new book is in?", text "We'll show a notification on your phone when a new book arrives. You can turn it off any time in Settings.", an example notification card (Dino logo, "New book: <title> is in the Store.", the cover), buttons "Yes, tell me" and "Not now". Yes, then the phone's permission request; Not now closes the page and never calls the phone's prompt.
2. Owner (question 1, "agree"): keep both buttons as in the design, against the HIG's one-button advice; the yes/no page is the opt-in consent 4.5.4 asks for.
3. Owner (question 2, "agree"): the Store offer is removed; this page replaces it.
4. Owner (question 3, "agree"): 13b shows to an install that has finished or skipped onboarding and whose `PushChoice` is still `Unasked`. Anyone who already answered the Store offer or turned the switch on has decided and never sees it.
5. Owner brief: new users see it as the last onboarding step after Your voice ("Step 7 of 7 · Notifications" once Slice 620's Music step exists). Decided by this session: the counter counts the real steps, so before Slice 620 it reads "Step 6 of 6"; where push is not available (decision 9) the step is left out and not counted.
6. Owner (question 4): "for all android and IOS we always show the reason for permision, if they agreed, we add the permision." The page shows on every Android version and on iOS; no iOS provisional authorization. On Android 12 and older (no system dialog) "Yes" subscribes and "Not now" does not.
7. Owner brief: 13b is the same page without the progress bar, shown the first time a grown-up unlocks the lock. If the ⋮ menu tip (Slice 618) is due on that unlock, this page shows first and the tip after it closes.
8. Owner brief: the decision (yes or not now) is saved in both places and the page never shows again. A page closed by the app going to the background or locking, with no button pressed, is not a decision: it shows again at the next unlock (decided by this session, same as the ⋮ tip).
9. Decided by this session: where `NewBooksPushController.Available` is false (Windows, no Firebase config, emulator, simulator, test installs) neither 13a nor 13b shows.
10. Owner brief: Settings switch named "New book notifications" (was "New book alerts"). When the phone's permission is denied, the switch says notifications are off in the phone's settings and offers a button that opens them.
11. Decided by this session: "Yes" when the phone no longer shows its dialog (Android after two "no"s, iOS after one) gives `BlockedByPhone`; the page then shows the same "off in your phone's settings" message with the open-settings button, and the choice is saved as asked.

## Work

- [ ] 1. Screens 13a and 13b of the canvas are copied (commit d90d20611, 2026-12-13: `docs/design/dino-reader/2026-12-10-playlists/project/NotifyAsk.dc.html`, `NotifyAskUnlock.dc.html`); read their sizes, colours and words before building; the mock wins over this file on layout and words.
- [ ] 2. The page, end to end on Android: `OnboardingNotifyPage` with title, text, example notification card (Dino logo, "New book: <title> is in the Store.", the cover of the newest Store book; a fixed sample book if the catalog is not loaded), "Yes, tell me" and "Not now". Yes runs `TurnOnAsync` behind the wait overlay; Not now runs `TurnOffAsync` (saves `No`, no phone prompt). Strings in the NewBooksPush resx files, all 15 languages.
- [ ] 3. Onboarding 13a: add the step after Your voice in `OnboardingSteps`/`OnboardingRoute` with the progress bar, saved step value for resume, step counter from the real list (decision 5); the `intro_step` usage event names the new step (`UsageEvent.cs`, `OnboardingDemo.cs`, `worker/events.ts`).
- [ ] 4. First unlock 13b: on the locked-to-unlocked change in `GalleryPage`, when push is available and `OfferDue(Choice)`, show the page without the progress bar; arm the ⋮ tip only after it closes (decision 7). Closed by locking or background with no button pressed: not saved (decision 8).
- [ ] 5. Remove the Store offer (`StorePage.PushOffer.cs` and its call), per the Replaces list.
- [ ] 6. Settings: rename the switch to "New book notifications"; when the phone blocks it, show inline that notifications are off in the phone's settings and an "Open phone settings" button. Android: `ACTION_APP_NOTIFICATION_SETTINGS` + `EXTRA_APP_PACKAGE`. iOS: `openNotificationSettingsURLString` on 16+, `openSettingsURLString` on 15.x. The page uses the same message and button for decision 11.
- [ ] 7. iOS: the same page, onboarding step, first-unlock order and settings button; `RequestAuthorization(Alert | Sound)` only after Yes, no provisional.
- [ ] 8. Tests: unit tests for when 13a/13b are due (new install, finished install with `Unasked`, `Yes`, `No`, not available), the step count with and without push, the tip order on unlock, and Not now never calling the phone. Debug hooks and scripted flows under `.maestro/dino/`: `notify-ask-onboarding` (13a, Not now, then Settings switch off) and `notify-ask-unlock` (13b before the ⋮ tip, Yes).

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `tests/Shared/Shared.Tests` green.
- S21 (Android 13+): `notify-ask-onboarding` and `notify-ask-unlock` pass; the system dialog appears only after "Yes, tell me"; after "Not now" no dialog and the page never returns across restarts and unlocks.
- Android 12 or older emulator: the page shows; Yes subscribes (subscribe log marker), Not now does not.
- iOS simulator: the page shows in onboarding and on first unlock; the switch's open-settings button opens the app's notification settings (push itself is off on the simulator, so the page check uses the Debug availability hook).
- Settings: deny the permission, the switch shows the "off in your phone's settings" text and the button opens the app's notification settings page on Android and iOS.
