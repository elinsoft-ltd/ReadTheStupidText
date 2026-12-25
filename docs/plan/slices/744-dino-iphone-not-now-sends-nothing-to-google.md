### Slice 744 — Dino: "Not now" on an iPhone sends nothing to Google
**Product:** Dino

*Planned 2026-12-25 (found while grounding Slice 737 item 7; no outside waits).*

**Untried:** none

**Analytics:** none: the same screens and choices; only what the phone's push library is told changes.

**Touches:** `src/Dino/DinoReader.Core/NewBooksPush.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/NewBooksPushPlatform.ios.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/NewBooksPush*.cs` (over 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines)

## What is wrong (read from the code on 2026-12-25, not seen on a device)

- "Not now" (`OnboardingNotifyPage.NotNowAsync`) calls `NewBooksPushController.TurnOff`, which runs the clean-up even for a phone that never said yes (`NewBooksPushSync.TurnOffAsync`), and the clean-up calls `DeleteTokenAsync`.
- On iOS that is `Messaging.DeleteData`. In firebase-ios-sdk 12.19 `deleteAllTokensWithHandler` first asks for the installation id, and `FIRInstallationsIDController.createGetInstallationItemPromise` creates one when there is none and registers it with Google. So a "no" registers the phone with Google.
- After a yes and then a no, `deleteData` removes the tokens and the check-in but not the Firebase installation, while the policy says a no "removes the Firebase installation".
- Android is not affected: `FirebaseInstallations.delete` calls Google only for an installation already registered.

## Work items

- [ ] 1. A "no" from a phone that never joined (no saved yes, no saved topic, no clean-up pending) calls nothing in the push library. Tested in `DinoReader.Tests` for "Not now" and for a later start.
- [ ] 2. On iOS, a no after a yes also deletes the Firebase installation, as the policy says and as Android does.
- [ ] 3. Then Slice 737 item 7: the policy correction, in the app repo's pages and on elinsoft.co.uk, effective date changed if it goes live on a later day.

## Verification

On an iPhone build with Firebase, a fresh install that taps "Not now" shows no request to `firebaseinstallations.googleapis.com`.
