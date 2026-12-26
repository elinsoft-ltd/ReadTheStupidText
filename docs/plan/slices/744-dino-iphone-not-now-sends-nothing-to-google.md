### Slice 744 — Dino: "Not now" on an iPhone sends nothing to Google
**Product:** Dino

*In progress (planned 2026-12-25, found while grounding Slice 737 item 7): items 1 and 2 built 2026-12-26, not merged and not yet verified on an iPhone; item 3 is open until elinsoft-site PR 20 is published.*

**Untried:** none

**Analytics:** none: the same screens and choices; only what the phone's push library is told changes.

**Touches:** `src/Dino/DinoReader.Core/NewBooksPush.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/NewBooksPushPlatform.ios.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/NewBooksPush*.cs` (over 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines)

## What is wrong (read from the code on 2026-12-25, not seen on a device)

- "Not now" (`OnboardingNotifyPage.NotNowAsync`) calls `NewBooksPushController.TurnOff`, which runs the clean-up even for a phone that never said yes (`NewBooksPushSync.TurnOffAsync`), and the clean-up calls `DeleteTokenAsync`.
- On iOS that is `Messaging.DeleteData`. In firebase-ios-sdk 12.19 `deleteAllTokensWithHandler` first asks for the installation id, and `FIRInstallationsIDController.createGetInstallationItemPromise` creates one when there is none and registers it with Google. So a "no" registers the phone with Google.
- After a yes and then a no, `deleteData` removes the tokens and the check-in but not the Firebase installation, while the policy says a no "removes the Firebase installation".
- Android is not affected: `FirebaseInstallations.delete` calls Google only for an installation already registered.

## Work items

- [x] 1. A "no" from a phone that never joined (no saved yes, no saved topic, no clean-up pending) calls nothing in the push library. Tested in `DinoReader.Tests` for "Not now" and for a later start.
  A no given to an older version is the one case that still calls it, once, to delete that registration (*Design*).
- [x] 2. On iOS, a no after a yes also deletes the Firebase installation, as the policy says and as Android does.
- [ ] 3. Then Slice 737 item 7: the policy correction, in the app repo's pages and on elinsoft.co.uk, effective date changed if it goes live on a later day.
  Done in this PR: `site/dino/privacy.html`, `PRIVACY.md` (effective 26 December 2026) and `docs/store-listings/dino/app-review-notes.md`. Open: elinsoft.co.uk, in elinsoft-ltd/elinsoft-site PR 20, a draft until the app PR merges.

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

- review read: `reviews/s744-high-2.md` findings 5/5 "The pages and notes say Google is contacted only after a yes; the leftover delete contacts it with no yes."
- review read: `reviews/s744-medium.md` findings 2/2 "The subscription proof also leaves the device with no paid book fetched."
- review read: `D:/elinsoft-site-worktrees/reviews/s744-high.md` findings 8/8 "a comma where a full stop belongs"
- Fixed, `reviews/s744-high-2.md` #1 to #3 (important, privacy claims): the one-time removal of an older registration is named as the exception to "only after a yes"; the children's privacy section allows for the purchase proof and the Sonos link; the app store is said to be asked for prices and the subscription at start.
- Fixed, `reviews/s744-medium.md` #1 (important, check pass on the fixes): the subscription end-date check and Android's test-purchase check are named where the pages list what leaves the device.
- Fixed, `D:/elinsoft-site-worktrees/reviews/s744-high.md` #1 and #2 (small, punctuation; the site's review found no important finding).
- Skipped #3 (`D:/elinsoft-site-worktrees/reviews/s744-high.md`): "This app downloads no such packs, so nothing starts that component" - small, listed and not fixed in this PR.
- Fixed after the owner's answer, `D:/elinsoft-site-worktrees/reviews/s744-high.md` #4 ("nothing else links out"), with the second site review below.
- review read: `D:/elinsoft-site-worktrees/reviews/s744-high-2.md` findings 5/5: 3 important (outside links, the subscription as a purchase, what the ungated tour opens) and #4 (the link page is Dino's own) fixed; #5 ("meant for a grown-up" is checked by nothing) reworded.
- review read: `D:/elinsoft-site-worktrees/reviews/s744-medium.md`, check pass: no important finding; 1 small listed (the pages do not say which outside links open without the check during setup and the tour).
- Skipped #5 (`D:/elinsoft-site-worktrees/reviews/s744-high.md`): "the network permission is also used for purchase and subscription checks" - small, listed and not fixed in this PR.
- Skipped #6 (`D:/elinsoft-site-worktrees/reviews/s744-high.md`): "the app language also goes to Google in the topic name" - small, listed and not fixed in this PR.
- Skipped #7 (`D:/elinsoft-site-worktrees/reviews/s744-high.md`): "an Android phone also sends a bought book's proof after the purchase" - small, listed and not fixed in this PR.
- Skipped #8 (`D:/elinsoft-site-worktrees/reviews/s744-high.md`): "leaves out the settings file fetched at every start" - small, listed and not fixed in this PR.
- Skipped #4 (`reviews/s744-high-2.md`): "A clean-up still pending from an older "not now" runs DeleteData first, which can register the phone before deleting it." - small, listed and not fixed in this PR; it needs an older clean-up that failed at every start so far and ends with no registration.
- Skipped #5 (`reviews/s744-high-2.md`): "If leaving the topic fails but the delete works, the topic stays saved and the next start tries to leave it again." - small, listed and not fixed in this PR; it ends deleted, happens only after a yes, and the retry order predates this slice.
- Skipped #2 (`reviews/s744-medium.md`): ""the single request" is not exact for an iPhone whose older "not now" left a clean-up pending." - small, listed and not fixed in this PR; the extra calls still only remove the registration.

#### Small review findings (not fixed)

- src/Dino/DinoReader.Core/NewBooksPush.cs:272 A clean-up still pending from an older "not now" runs DeleteData first, which can register the phone before deleting it (reviews/s744-high-2.md #4)
- src/Dino/DinoReader.Core/NewBooksPush.cs:359 If leaving the topic fails but the delete works, the topic stays saved and the next start tries to leave it again (reviews/s744-high-2.md #5)
- site/dino/privacy.html:139 "the single request" is not exact for an iPhone whose older "not now" left a clean-up pending (reviews/s744-medium.md #2)
- elinsoft-site src/pages/dino/privacy.astro:215 "downloads no such packs, so nothing starts that component" is false on Android: the background music download starts the foreground download service (D:/elinsoft-site-worktrees/reviews/s744-high.md #3)
- elinsoft-site src/pages/dino/privacy.astro:65 The pages do not say which outside links open without the grown-ups gate during first setup and its tour (D:/elinsoft-site-worktrees/reviews/s744-medium.md #1)
- site/dino/index.html:139 The public site still says a new install starts by choosing books in the story store; that step is gone (code check, 2026-12-26)
- elinsoft-site src/pages/dino/privacy.astro:212 The network permission is said to be used only for downloads, counts, reports and the offline check, but purchases, Sonos, the notification and the settings fetch use it too (D:/elinsoft-site-worktrees/reviews/s744-high.md #5)
- elinsoft-site src/pages/dino/privacy.astro:61 Only the anonymous counts are said to carry settings off the device, but after a yes the app language goes to Google in the topic name (D:/elinsoft-site-worktrees/reviews/s744-high.md #6)
- elinsoft-site src/pages/dino/privacy.astro:75 "Buying books" leaves out that Android also sends a bought book's proof after the purchase to ask whether it was a test one (D:/elinsoft-site-worktrees/reviews/s744-high.md #7)
- elinsoft-site src/pages/dino/privacy.astro:44 The summary's exceptions leave out the settings file fetched at every start, `/api/app-config` (D:/elinsoft-site-worktrees/reviews/s744-high.md #8)

#### Found, not in this slice (listed only)

- From the code, not reproduced on a device: the end of first setup opens the Store for the tour without the grown-up gate (`src/Dino/DinoReader.App/OnboardingSteps.Route.cs:146`), and the tour layer is removed while a sheet or wait is up (`Tour/TourSession.cs:180`) or its target is off screen or not measured (`Tour/TourSession.cs:210`), so a purchase could be asked for without the gate (Apple's sheet still appears). Settled by the owner (2026-12-26, "fuck no!"): no grown-up check is added before Buy or Subscribe during first setup; the tour, the store and the buy code stay as they are, and the App Review notes state the exception. The notes (3,986 of 4,000 characters) and both privacy pages were checked against the released code and corrected the same day. Not proven from the code: that the production Worker's `APPLE_IAP_ALLOW_SANDBOX` value is "true" (set 2026-11-15, Slice 390; a secret cannot be read back), which a reviewer's sandbox purchase needs.

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`:

- New-book push: nothing is handed to Firebase that registers a phone without a saved yes. Setting the APNs token registers it even with auto-init off (`NewBooksPushRules.TakesPushToken`, `Platforms/iOS/NewBooksPushPlatform.ios.cs`), and a "no" with no yes or saved topic before it calls nothing (`DinoReader.Core/NewBooksPush.cs`). A clean-up turns auto-init off before the delete; on iOS `Messaging.DeleteData` keeps the installation (and makes one when there is none), so `Installations.Delete` follows it. (Slice 744: docs/plan/slices/744-dino-iphone-not-now-sends-nothing-to-google.md)

#### Simulator probe (2026-12-26)

Throwaway branches with Firebase in an unsigned Debug simulator build; "Not now", then a relaunch. Both flows passed: run 51885475406 (before, origin/main) and run 51885547071 (after, 2fb33ca78).

- Before: at "Not now" the app called Firebase Installations, got "com.firebase.installations 0", logged "[NewBooksPush] delete-token failed", and the same error came again after the relaunch.
- After: "[NewBooksPush] turn-off, nothing to clean up"; no Firebase error, no Installations line, no crash.
- Not shown: the request on the wire. firebaseinstallations.googleapis.com was captured in neither run while dinoreader.sirous.uk was captured in both, so the before run is no working control. Likely cause, not proven: the unsigned simulator build has no keychain access (OSStatus -34018).
- No push code changed between 2fb33ca78 and d893769a2: the only differences under src/ and tests/ are the book and store files from the merge of origin/main.

#### Not yet verified

- [session] That "Not now" makes no request to firebaseinstallations.googleapis.com on the wire: needs a signed build or a real iPhone.
- [session] On an iPhone or a simulator build with Firebase, a no after a yes and the one-time delete of an older version's registration: no run is recorded; the test of the iOS file only reads its source.
