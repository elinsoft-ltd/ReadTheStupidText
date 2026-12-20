### Slice 692 — Dino: no phone notification pop-up when a story starts; one answer, asked only of a grown-up
**Product:** Dino

*Planned.* (owner, 2026-12-20: "plan it and implement right away")

**Touches:** `src/Dino/DinoReader.App/Platforms/Android/AndroidReadAloud.cs`, `src/Dino/DinoReader.Core/NewBooksPush.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs`, `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs`, `src/Dino/DinoReader.App/OnboardingNotifyPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.Route.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.NewBooks.cs`, `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs`, `tests/Dino/DinoReader.Tests/UsageEventTests.cs`, `worker/events/lists.ts`, `worker/events/dino.ts`, `worker/events.test.mjs`, `.maestro/dino/notify-ask-onboarding.yaml`, `.maestro/dino/notify-ask-unlock.yaml`

## Why

Owner, 2026-12-20: on a new install they said no to new-book news in onboarding, then opened a book to listen and the phone's notification pop-up came. "1- the kids should never see that! 2- I already declined. It should record my decision and not repeat it. 3- for people coming from the old version never seeing the setting, it should show it on the first unlock, with the page telling them why as we have for unboarding. not a random permission and not a random page they open specially listening to stories!"

**Cause (read in the code, in dino-v1.140.5 and dino-v1.145.0):** `AndroidReadAloud.StartService()` calls `AskNotificationPermissionOnce()`, which on Android 13+ asks the phone for the notification permission at the first read. It never looks at the saved answer (`PushChoice`) and has no grown-up lock. Slice 477 item 2 added it for the lock-screen Play/Pause card; its review flagged the dialog and it was skipped as a nit. Slice 629 built the page and missed this second ask. iOS has no such pop-up at play time. Not reproduced on a device: the released APK is arm64-only and crashed on the x86_64 emulator.

**The card should not need it:** Android's docs say "Notifications related to media sessions are exempt from this behavior change" and that a foreground service can start without `POST_NOTIFICATIONS` (developer.android.com, notification-permission). `ReadAloudService` already uses `MediaStyle` with the session token. The verification checks it with the permission denied.

## Decisions

- Owner, 2026-12-20: "if they already answered, their decision is final! dont bother people!" So a family that only ever answered the old play-time pop-up never sees the page either.
- Owner, 2026-12-20: "I only mentioned about the notifications! that is for the new book releases!" The iPhone "Download paused" notice (`IosPackNotification.cs`) is not touched.
- Owner, 2026-12-20: yes to counting the answer (Yes or Not now, and whether the phone allowed it) in the anonymous counts.
- Decided by this session: the old pop-up never mentioned new-book news, so an Allow there does not turn the news on. It stays off until a grown-up uses the Settings switch.
- Decided by this session: the old ask saved its "asked" mark just before the dialog showed, so a dialog swiped away counts as answered.

## Work

- [ ] 1. Android: remove `AskNotificationPermissionOnce`, its call and its request code from `AndroidReadAloud.cs` (and the class comment about it). After this only "Yes, tell me" on the page and the Settings switch can raise the phone's pop-up. Guard test: no file under `src/Dino` except the new-books push platform code requests the notification permission.
- [ ] 2. The old answer is final: the saved key `dino.readaloud.notification.asked` is only read from now on, never written. `NewBooksPushRules.OfferDue` and `UnlockSteps` take it as an input: true means the page is not due, and the first unlock goes straight to the ⋮ tip. With the key false and nothing answered, an updater gets the existing page on the first grown-up unlock (Android and iOS; iOS never has the key). The Settings switch works as before for everyone.
- [ ] 3. Counts: a new event `notify_ask`, detail `<where>:<answer>`, where = `onboarding` or `unlock`, answer = `yes_allowed`, `yes_blocked` or `not_now`, one per answer, through `UsageCounter` (production only). `intro_step` stays as it is. The Worker accepts exactly these values; tests hold the app's and the Worker's lists equal. A page closed by the lock or background counts nothing.
- [ ] 4. Tests and flows: unit tests for items 1-3; `notify-ask-onboarding.yaml` goes on after Not now: opens a book, plays, and asserts no system dialog, also after a restart; `notify-ask-unlock.yaml` covers an updater with the old key (no page, the ⋮ tip shows) and one without it (page on first unlock). The Debug hook can set and clear the old key.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `node --test worker/events.test.mjs`.
- Android 13+ with the permission not granted: the owner's exact steps (new install, Not now, open a book, listen) show no pop-up; the same steps on a build of `main` from before the change show it.
- Android 13+, permission denied: reading with the phone locked goes on, and the media card with Pause/Play shows.
- iOS simulator: the page on the first unlock for an updater; no prompt at play.
