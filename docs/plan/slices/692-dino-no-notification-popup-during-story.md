### Slice 692 — Dino: no phone notification pop-up when a story starts; one answer, asked only of a grown-up
**Product:** Dino

*Built 2026-12-20 (PR #2286, not merged); checked on the Android emulators and the iPhone simulator, not on a physical phone.* (owner, 2026-12-20: "plan it and implement right away")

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

- [x] 1. Android: remove `AskNotificationPermissionOnce`, its call and its request code from `AndroidReadAloud.cs` (and the class comment about it). After this only "Yes, tell me" on the page and the Settings switch can raise the phone's pop-up. Guard test: no file under `src/Dino` except the new-books push platform code requests the notification permission.
- [x] 2. The old answer is final: the saved key `dino.readaloud.notification.asked` is only read from now on, never written. `NewBooksPushRules.OfferDue` and `UnlockSteps` take it as an input: true means the page is not due, and the first unlock goes straight to the ⋮ tip. With the key false and nothing answered, an updater gets the existing page on the first grown-up unlock (Android and iOS; iOS never has the key). The Settings switch works as before for everyone.
- [x] 3. Counts: a new event `notify_ask`, detail `<where>:<answer>`, where = `onboarding` or `unlock`, answer = `yes_allowed`, `yes_blocked` or `not_now`, one per answer, through `UsageCounter` (production only). `intro_step` stays as it is. The Worker accepts exactly these values; tests hold the app's and the Worker's lists equal. A page closed by the lock or background counts nothing.
- [x] 4. Tests and flows: unit tests for items 1-3; `notify-ask-onboarding.yaml` goes on after Not now: opens a book, plays, and asserts no system dialog, also after a restart; `notify-ask-unlock.yaml` covers an updater with the old key (no page, the ⋮ tip shows) and one without it (page on first unlock). The Debug hook can set and clear the old key.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; `node --test worker/events.test.mjs`.
- Android 13+ with the permission not granted: the owner's exact steps (new install, Not now, open a book, listen) show no pop-up; the same steps on a build of `main` from before the change show it.
- Android 13+, permission denied: reading with the phone locked goes on, and the media card with Pause/Play shows.
- iOS simulator: the page on the first unlock for an updater; no prompt at play.

## Built (2026-12-20)

*Changed while building:*
- The Debug hook sets and clears the old key through `INewBooksPushPrefs.OldPlayAsked`; production code only reads it (`NewBooksPushController.cs`).
- `OfferDue` and `UnlockSteps` in `NewBooksPush.cs` take the old mark as a third input; `OnboardingSteps.Route.cs` and `GalleryPage.NotifyAsk.cs` pass it.
- Added an iOS simulator flow `.maestro/dino/ios-notify-ask-unlock.yaml` (not in the plan's Touches).
- `notify_ask` counts one answer in `OnboardingNotifyPage.cs`; the app lists are `UsageDetail.Notify*`, the Worker lists `NOTIFY_ASK_WHERE` and `NOTIFY_ASK_ANSWERS` in `worker/events/lists.ts`; a test holds them equal.
- Privacy text follows the new event: `site/dino/privacy.html`, `PRIVACY.md`, `STORE.md` (existing App interactions / Product Interaction rows cover it).
- Known effect: families who tapped Allow on the old pop-up stay off new-book news until they turn it on in Settings (Decision above).

*Checks run 2026-12-20:*
- Dino tests 7006 pass, 0 fail, 1 skipped; Shared 1886 pass; Worker tests 950 pass, typecheck clean. Run before the review fixes, which changed only flows, docs and comments.
- Android emulator: `notify-ask-onboarding` passes with POST_NOTIFICATIONS denied; the same flow on the build before the change (3844c7ac5) fails on the phone's permission dialog. With the permission revoked and the tablet emulator (API 36) locked for 60 s, reading goes on and the media card with Pause shows on the lock screen.
- `notify-ask-unlock`: every step completed, but the end-of-flow layout check failed because the flow ended with the menu tip open over a tile; the flow now closes the tip.
  - Rerun on the same build: passes, layout check included (104 s).
- iPhone simulator run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/50611564071 passes `ios-notify-ask-unlock.yaml`: page at first unlock, Not now closes it, not back at a second unlock, story starts with no system dialog.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/dino-no-play-notification-popup-high.md findings 4/4 "cannot fail: the flow's first launch has"
- review read: D:/ReadTheStupidText-worktrees/reviews/dino-no-play-notification-popup-medium.md findings 1/1 "two clauses about the same step that read as a contradiction"
- High #1 (flow could not fail, permission already granted) applied: the flow now launches with notifications denied; the medium pass confirmed it.
- High #2 (privacy page said no count) applied: `site/dino/privacy.html`, `PRIVACY.md`, `STORE.md` and the test comment reworded.
- High #3 and #4 and medium #1 are small and not fixed (listed below). No finding skipped.

#### For CLAUDE.md

- Dino never asks the phone for the notification permission anywhere but the new-books page (`OnboardingNotifyPage.cs`) and the Settings switch (`NewBooksPushController.TurnOnAsync`); never at play time, and the old `dino.readaloud.notification.asked` key is read only, never written (Slice 692: docs/plan/slices/692-dino-no-notification-popup-during-story.md). A flow that checks for no pop-up must launch with notifications denied, or `permissions: all: allow` hides the bug.
- A new `notify_ask` style event needs its list in `worker/events/lists.ts` equal to the app's `UsageDetail` list, and a line in `site/dino/privacy.html`, `PRIVACY.md` and `STORE.md` (Slice 692).

#### Not yet verified

- [owner] iPhone (physical): the real hold-and-sum gate leading to the notification page at first unlock (the simulator flow uses the unlock hook).
- [owner] iPhone (physical): a real notification permission answer (the simulator used a push stand-in).

#### Small review findings (not fixed)

- tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:65 guard scan for the notification permission has holes (four markers, only `src/Dino`, controller file skipped whole) (reviews/dino-no-play-notification-popup-high.md #3)
- src/Dino/DinoReader.App/OnboardingNotifyPage.cs:166 no test pins one `notify_ask` per answer and none for a closed page (reviews/dino-no-play-notification-popup-high.md #4)
- site/dino/privacy.html:89 "counted the same whatever the answer" then an answer-dependent count reads as a contradiction (reviews/dino-no-play-notification-popup-medium.md #1)
- .maestro/dino/ios-notify-ask-unlock.yaml (reviews/dino-no-play-notification-popup-flows-medium.md, 0 important, 5 small):
  - :107 the "no system dialog" check can't fail on iOS, which never had the play-time pop-up; `notify-ask-onboarding.yaml` on Android is the real guard.
  - :96 nothing shows that the second unlock reached the first-unlock code, so "not back at a second unlock" is weak proof.
  - :57 the menu tip after Not now is optional, and nothing asserts it stays away while the page is up.
  - :24 no clean-up when the flow fails.
  - :100 the 8 s wait isn't tied to the page's own retry loop.
