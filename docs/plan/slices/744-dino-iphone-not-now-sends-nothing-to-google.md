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

## Design (2026-12-26, read from the firebase-ios-sdk 12.19.0 source)

- Nothing contacts Google when Firebase is only configured at launch (the Installations token prefetch is off, auto-init is off in `Info.plist`).
- A no sets the clean-up pending only for a saved yes or a saved topic; `TurnOffAsync` cleans up only when a clean-up is pending or a topic is saved, the same rule as a start.
- The clean-up turns auto-init off *before* the delete: with it on, `Messaging.deleteData` asks for a new token straight away, which registers the phone again.
- On iOS the delete is `deleteData` and then `Installations.delete`.
- `setAPNSToken` with no cached token creates and registers an installation whatever auto-init says, so the APNs token reaches Firebase only while the saved answer is yes (a yes then a no while offline gets the token late).
- **Leftover registration of an older version (decided 2026-12-26): deleted.** An iPhone that answered no on an older version can hold a registration at Google, against what the policy says. The first start of this version deletes that installation once (`Installations.delete`, which creates none; "no installation" counts as done) and saves that it did; offline, it is tried again at the next start. A "Not now" given by this version marks it as not needed, so it calls nothing. Android never registered on a no (no-op there).

## Verification

On an iPhone build with Firebase, a fresh install that taps "Not now" shows no request to `firebaseinstallations.googleapis.com`.

## Owner's approval (2026-12-26)

Asked whether to fix this first or submit 1.150.2 to Apple now, the owner answered "fix then submit that version". The fix, the release that carries it and Apple's review of that version are approved. The App Store submission itself is done by the coordinating session, not by the slice's build.

The correction of the "contacts no other server" sentence on elinsoft.co.uk was approved on 2026-12-25 (Slice 737, *Owner's approval*).

#### From review

- Skipped #4 (`reviews/s744-high-2.md`): "A clean-up still pending from an older "not now" runs DeleteData first, which can register the phone before deleting it." - small, listed and not fixed in this PR; it needs an older clean-up that failed at every start so far and ends with no registration.
- Skipped #5 (`reviews/s744-high-2.md`): "If leaving the topic fails but the delete works, the topic stays saved and the next start tries to leave it again." - small, listed and not fixed in this PR; it ends deleted, happens only after a yes, and the retry order predates this slice.
- Skipped #2 (`reviews/s744-medium.md`): ""the single request" is not exact for an iPhone whose older "not now" left a clean-up pending." - small, listed and not fixed in this PR; the extra calls still only remove the registration.
