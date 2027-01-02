### Slice 826 — Dino: the parent chooses how the grown-up lock opens (face or fingerprint, passcode, or hold and a sum)
**Product:** Dino

*In progress: part A merged as PR #3058 (017c826), part B as PR #3056 and part C as PR #3057 (e6f8fea) on 2027-01-02, not yet fully verified; part D built 2027-01-02 (PR #3080, not merged; not yet fully verified, see part D); part E built 2027-01-02 (not merged; not yet fully verified, see part E); parts F to H not built. Planned 2027-01-01; the owner saw the slices the same day. A planned slice is approved: the waves build it like any other.*

split-ok: the owner listed three things on 2027-01-01 and asked to "split the work into slices"; the Rate Dino row (Slice 827) and the message (Slice 828) are each useful without this lock.

**Priority:** 7 (owner, 2027-01-02: "these work are priority 7"); set in the night's `night-priorities.json`.

**Starts after:** part A: Slice 819. Part D: Slice 819. Part A's Windows Hello box takes the window's focus away, which is the crash Slice 819 fixes, and both change `tools/desktop-vm/checks/dino-gate.ps1`. Part D changes the gate page on top of Slice 818's Persian Enter key (merged, #3029), and keeps the hold-ring ids that Slice 825's scripts press (merged, #3036).

**Untried:** the phone's own box on each system, none of which the repo has run before: (1) Android BiometricPrompt on API 28 and 29, where Google's reference says "`DEVICE_CREDENTIAL` alone is unsupported prior to API 30, and `BIOMETRIC_STRONG | DEVICE_CREDENTIAL` is unsupported on API 28-29", so the phone's own code there needs the older `KeyguardManager.createConfirmDeviceCredentialIntent` screen (deprecated in API 29) or `BIOMETRIC_WEAK | DEVICE_CREDENTIAL` (not listed as unsupported, not confirmed); (2) whether each system's box (BiometricPrompt, the old Android screen-lock screen, Face ID, the iPhone code sheet, Windows Hello) raises the window events that lock Dino again (`LockVisit`); (3) telling "a face or finger was added or changed": Android Keystore key with `setInvalidatedByBiometricEnrollment` (needs a strong biometric), iOS `evaluatedPolicyDomainState` (deprecated in iOS 18) and `domainState`; (4) iOS `LAError` codes for cancel, lockout and no code set, and the simulator's Face ID menu (Apple's pages could not be read on 2027-01-01); (5) Windows `UserConsentVerifierInterop.RequestVerificationForWindowAsync` in the packaged app; (6) the iOS Keychain outliving an uninstall (Microsoft's SecureStorage page: "uninstalling an iOS app does not remove its Keychain entries").

**Analytics:** `lock_method_set` when the ways are saved (`ways` on, `default`, `where` = setup, update or settings): which ways families allow; `lock_ways_page` when the choose-your-ways page is shown and how it ended (`where`, `end` = shown, continue or left): how many finish it; `gate_passed` and `gate_wrong_answer` gain `method` (face, passcode, sum, phone_code): which way opens the lock and which fails; `gate_face_failed` when face or fingerprint fails or is cancelled (`next` = retry, passcode, sum, phone_code, left): what people do then; `passcode_set` (`how` = made, skipped, changed, reset; `where`): how many use a passcode; `passcode_forgot` (`end` = phone_code, sum, cancelled): how often it is forgotten; `passcode_wait` when the 30-second wait starts: how often 5 wrong tries happen; `settings_row` (`row` = grown_up_lock) on a tap of the new row; `intro_step` gains the step `lock`. Never the passcode or its digits.

**Touches:** `src/Dino/DinoReader.App/GrownUpGate.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (over 20 lines), `worker/events/dino.ts` (under 20 lines); the full list is on each part's own line.

## Decisions (the owner's order, 2027-01-01, word for word)

"Plan and build 3 things for Dino from this canvas: https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe
1. The parent chooses how the grown-up lock opens: face or fingerprint, passcode, or hold and a sum.
2. A "Rate Dino" row in Settings.
3. A one-time message for people who already have the app.

Use the last 2 rows of the canvas. First refresh the copy in docs/design/dino-reader/2026-12-30-store-plus-lock/. Split the work into slices in plan.md and show me the slices before building. The canvas wins on layout and wording, this text wins on behaviour.

MY PICKS
1. iPhone, first setup only: ask the hold and the sum once before Face ID is turned on. Apple's Kids rules ask for an "adult-level task" and never mention Face ID. This step has no board: reuse today's lock.
2. Current Dino Plus members: the message says nothing about their price.

A. CHOOSING THE WAYS (boards: Setup new step, Settings Grown-up lock, After the update)
- One shared control in all 3 places. Build it once.
- 3 ways: face or fingerprint, passcode, hold and a sum. Each has a switch, and one is the default.
- All are on at the start, with face or fingerprint as the default. Any way can be turned off, but the last one left on can't.
- Turning off the default moves it to the next way that is on, in the order above.
- No face or finger saved on the phone: leave that card out, and passcode is the default.
- Use the phone's own name: "Face ID" or "Touch ID" on Apple, "Face or fingerprint" on Android, "Windows Hello" on Windows.
- Turning on face or fingerprint asks for it once, in the phone's own box. Cancel leaves it off.
- Passcode counts as on only after a code is made. "Skip the passcode" turns it off. If that would leave no way on, the sum stays on.

B. WHERE IT IS ASKED
- New installs: a new setup step before notifications, which becomes step 6 of 6. Check how the setup step is saved, so someone in the middle of setup during an update continues in the right place.
- People who already have the app: they unlock once with the hold and the sum, then this page opens. It shows once. If they leave without Continue, the sum stays and it asks again at the next unlock.
- Put it first in the existing first-unlock queue (NewBooksPushRules.UnlockSteps, GalleryPage.NotifyAsk.cs). Never show two of our pages or cards after the same unlock: notifications, the message and the rating card wait for a later one. Keep the old-install tour as it is, but not right after this page.
- Settings: a "Grown-up lock" row in "This phone" that shows the default way. Its page also has "Change passcode", only when passcode is on.

C. THE LOCK (boards: Lock with Face ID, Face ID didn't work, Lock with the passcode, Forgot the passcode)
- It opens on the default way. Face or fingerprint starts by itself.
- Buttons offer only the other ways that are on. Add the same buttons to the hold screen (4a), which has none on its board. "Back to my books" is always there.
- Cancelled or failed face or fingerprint shows "Face ID didn't work".
- Passcode: 4 numbers, typed twice when made. After 5 wrong tries, wait 30 seconds, also after a restart.
- "Forgot the passcode?" asks for the phone's own code, then makes a new passcode. If the phone has no code, ask the hold and the sum instead.
- If face or fingerprint is the only way on and it fails or is removed from the phone, the phone's own code opens the lock. With no phone code, use the hold and the sum. Nobody may ever be locked out.
- If a face or finger is added or changed on the phone, ask one of the other ways once before trusting it again.
- Unchanged: one unlock per visit, when it locks again (Decision 182), and the sum of 50 or less (Slice 807). The phone's own boxes must not count as leaving the app.
- Use this lock everywhere the old one is asked (GrownUpGate.RequestAsync), Sonos and the new-books page included.

D. SAFETY
- Use only the phone's own system: LocalAuthentication on Apple, BiometricPrompt on Android, Windows Hello on Windows. Dino never sees or stores a face or a fingerprint.
- The lowest Android here is 28. Check in Google's docs what BiometricPrompt and the phone-code fallback support on 28 and 29, and tell me if something can't work there.
- Store the passcode salted and hashed in SecureStorage, never as plain text, and never in backups, logs or usage events. A reinstall starts clean, also on iPhone, where the Keychain can outlive the app.
- Add the Face ID reason text to Info.plist in every language. Check whether the privacy page and the store privacy answers need a line, and draft it.
- Update app-review-notes.md: what the lock asks, and how the reviewer gets in.

G. ALL OF IT
- Every app language, also right to left. A screen reader must be able to use the switches, the default, and the passcode without hearing the numbers said back.
- Tablet, foldable, Windows and bedtime are not drawn: reuse today's layouts and colours, and send me screenshots.
- Usage events: lock_method_set (which ways are on, the default, and where: setup, update or settings), a method on gate_passed and gate_wrong_answer, changes_message (ok or backup), and a tap on the Rate Dino row. Never the passcode.

TESTS (write them first)
- Every mix of ways on and off: the last one can't be turned off, and the default is always a way that is on.
- No face or finger saved, one removed later, one added later.
- Only passcode on and forgotten, only face on and failing, each with and without a phone code.
- 5 wrong tries, then a restart.
- Update from an old version: the sum once, the page once, leaving without Continue, and never 2 pages after one unlock.
- Setup interrupted by an update.
- The message: old free books, no old free books, Dino Plus, new install, price unknown.
- The passcode is not in a backup file, a log or an event.

CHECK ON DEVICE
Android phone with a real finger, iPhone simulator (it can fake Face ID), and Windows, in English and Persian. List what needs a real iPhone so I can try it.

STORES: don't send or change anything in a store until I say so."

(Sections E, Rate Dino, and F, the message, are quoted in Slices 827 and 828.)

**The owner's answers, 2027-01-01 (asked in chat, each the option taken):**
- Usage counts: "Add the extras": the choose-your-ways page shown and how it ended; passcode made, skipped or changed; "Forgot the passcode" used and how it ended; the 30-second wait reached; face or fingerprint failed and which other way was then used; the message shown, which version and how many covers; a tap on the Grown-up lock row.
- Windows: "Hello incl. PIN": the "Windows Hello" card shows whenever Hello is set up on the PC, the PIN counts too. "No face saved: leave the card out" and "face added: ask another way once" are skipped on Windows only, because Windows does not tell an app which was used.
- iPhone first setup: "At Continue": the parent taps Continue with Face ID still on: the hold and the sum, then Apple's Face ID box, then "Make a passcode". Face ID switched off: no sum. Android and Windows go straight to the phone's own box. This is the one place setup shows the lock (Slice 701 said no lock during setup; this answer is newer and is for iPhone only).
- Unlock order for people who already have the app: the choose-your-ways page first; at the next unlock the notifications question with the old-install tour, as today; at the one after, the message, if the new free list is live; then the rating card on its own timing. A message still waiting for the free list never holds back the rating card.

**Decided by this session (2027-01-01), from the code and the vendors' pages; not the owner's words:**
- **Before the ways are chosen, the lock is the hold and the sum, as today.** "All on at the start" is the state of the control the first time it is shown (setup or the after-update page). Nothing is stored for a family that has not passed one of those pages.
- **Where the phone's own box is asked in setup and after the update:** at Continue, as board note b7 says ("After the phone's own box, if passcode is on"): the phone's box if face or fingerprint is on (Cancel switches it off and stays on the page), then "Make a passcode" if passcode is on. In Settings, at the moment the switch is turned on.
- **Windows has no notifications step**, so its setup counts "Step 5 of 5" with the lock step last; phones count 6 of 6.
- **The setup step is saved as a new number, 7 (Lock)**, placed before 6 (Notifications) in the path; the saved numbers are names, not an order (`OnboardingDemo.cs`). A family saved at Notifications when the update arrives finishes setup without the lock step and gets the after-update page at the first unlock; a family saved earlier meets the lock step in setup and never sees the after-update page.
- **The after-update page shows when** setup is finished and no ways were ever saved. It needs no "old install" mark of its own.
- **The 30-second wait** blocks only the passcode keys; the other ways that are on and "Forgot the passcode?" stay usable.
- **Android, what cannot work (told to the owner):** on Android 9 and 10 (API 28, 29) the phone's own code cannot be asked through BiometricPrompt alone; the probe in part A picks the older screen-lock screen or the weak-plus-code mix. On Android 9 the library looks only at fingerprints ("On Android 9.0 (API 28) and prior versions, this will query `FingerprintManagerCompat`"), so face unlock is not offered there. "A face or finger was added" is detectable only for a strong biometric (a Keystore key); a phone with only a weak face unlock is trusted without that check, and the canvas's warning line ("Any face or finger saved on this phone opens the lock") covers it.
- **Apple guideline 2.5.13** ("must use an alternate authentication method for users under 13 years old") is met: the passcode and the sum are always offered, and the parent is the user of the lock.
- **Names:** `biometryType` picks "Face ID" or "Touch ID" (Optic ID uses Apple's name the same way); Android "Face or fingerprint"; Windows "Windows Hello".

#### Design

Canvas copy: `docs/design/dino-reader/2026-12-30-store-plus-lock/` (version `1798845170-25f1`, copied 2027-01-01). The canvas wins on layout and wording, the owner's text on behaviour.

| Screen | Board | Link |
| --- | --- | --- |
| Setup, new step before notifications | `project/SetupLock.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-SetupLock |
| The phone's own fingerprint box (drawn by the phone) | `project/SetupFinger.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-SetupFinger |
| Make a passcode (also after the update and for Change passcode, without the step bar) | `project/PassMake.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-PassMake |
| Lock with Face ID | `project/LockFace.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-LockFace |
| Lock, Face ID didn't work | `project/LockFaceNo.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-LockFaceNo |
| Lock with the passcode | `project/PassEnter.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-PassEnter |
| Forgot the passcode | `project/PassForgot.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-PassForgot |
| Settings, the "Grown-up lock" row | `project/Settings.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-Settings |
| Settings, Grown-up lock page | `project/LockSettings.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-LockSettings |
| After the update, first unlock | `project/UpgradeLock.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-UpgradeLock |
| Lock, hold for 1 second (gains the other-way buttons of LockFace; not on its board) | `project/Lock.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-Lock |

Words are taken from the boards, never retyped from this file. Not drawn (reuse today's layouts and colours of `GatePage`, the setup shell and the Settings sub-pages): tablet card, fold crease, Windows, bedtime colours; iPhone setup's hold and sum (today's lock). The layout never mirrors for Persian and Arabic (Decision 100); the digits follow Slice 803.

## Work

**A. The phone's own box on Android, iPhone and Windows**
*Built 2027-01-02, merged as PR #3058 (017c826); not yet fully verified (see below).*

**Touches, part A:** `src/Dino/DinoReader.Core/DeviceUnlock.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/FakeDeviceUnlock.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/DeviceUnlock/` (new) (whole folder: the new service and its three platform files) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/DeviceUnlock.ios.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Info.plist` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Resources/*.lproj/InfoPlist.strings` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/AndroidManifest.xml` (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/ExternalActivityGuard.cs` (under 20 lines), `src/Dino/DinoReader.App/MauiProgram.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.DeviceUnlock.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DeviceUnlockRulesTests.cs` (new), `.claude/test-map.json` (generated)
**Waits for:** none

- [x] **A1.** Probe, before any design is built (results written here): on an Android API 28 and an API 29 emulator and the S21, which call asks the phone's own code (`BIOMETRIC_WEAK | DEVICE_CREDENTIAL` or `KeyguardManager.createConfirmDeviceCredentialIntent`), what `canAuthenticate` answers with no finger saved, and whether a face is offered on 29; on the iPhone simulator, the `LAError` codes for cancel, a non-matching face, lockout and no phone code, and that the Face ID menu can enrol, match and not match; on the Windows VM, `UserConsentVerifierInterop.RequestVerificationForWindowAsync` and each availability value; on all three, whether the box raises the window events `LockVisit` reads. Query context7 for each API first.
- [x] **A2.** One service, no page: is face or fingerprint saved on this phone, its name for the card (Face ID, Touch ID, Face or fingerprint, Windows Hello), ask for face or fingerprint, ask for the phone's own code (and "the phone has no code"), and "a face or finger was added or changed since last trusted". Only LocalAuthentication, BiometricPrompt (`androidx.biometric`, direct, no plugin: none documents the phone-code fallback) and Windows Hello; Dino never sees a face or a finger. Windows: Hello with the PIN, no "saved" or "changed" answer (owner's answer).
- [x] **A3.** Every box runs inside the visit guard, so it never counts as leaving the app (one unlock per visit and Decision 182 unchanged), with a test on the guard rules.
- [x] **A4.** `NSFaceIDUsageDescription` in `Info.plist` and in every `InfoPlist.strings` (all 22 languages), worded from the boards ("Unlock Dino").
- [x] **A5.** A Debug hook that drives the service with a fake answer (matched, not matched, cancelled, none saved, changed, no phone code), for the scripted flows of the later parts. Nothing a user can reach changes in this part.

#### A1 probe results (2027-01-02; throwaway apps, nothing of Dino)

**Android** (API 28, 29 and 36 emulators; the S21 on API 35 with no screen code, read only; `androidx.biometric` 1.1.0.33):

- `canAuthenticate(BIOMETRIC_WEAK)`: no code 12 (28), 11 (29, S21); code with no finger -1 (28), 11 (29); code and finger -1 (28), 0 (29). So on 28 it never says whether a finger is saved.
- Prompt with `DEVICE_CREDENTIAL` alone throws on 28 and 29; on 36 it shows the PIN view and answers (success, Back = error 10).
- `BIOMETRIC_WEAK | DEVICE_CREDENTIAL` on 29: after "USE PIN", or 5 wrong fingers, the prompt sends error 5 and the right PIN then gives **no answer at all**. It cannot be used there.
- `createConfirmDeviceCredentialIntent` on 28 and 29 answered in every case run (-1 right PIN or finger, 0 Back), and is null with no code. With a finger saved it shows a fingerprint box first, and accepts any saved finger.
- Fingerprint-only prompt: Cancel 13, Back 10, wrong finger = failed (stays open), error 7 after 4-5; no `OnStop`.
- The PIN screens on 28 and 29 fire `OnStop` (MAUI `Window.Stopped`, which locks the app): the visit guard is required. The prompt on 36 fires none.
- A key with `setInvalidatedByBiometricEnrollment` was **not** invalidated by adding a second finger on the 28 and 29 emulators; it was by removing all fingers or the screen code. Creating it with no finger throws. Whether adding is detected needs a real phone.
- Not observable: a face on 29; a phone with no fingerprint reader; permanent lockout.

**iPhone** (iOS 27.2 simulator):

- Nothing enrolled: -7, `biometryType` Face ID. Match passes. A non-match gives no answer: the box offers "Try Face ID Again" and Cancel (-2). `invalidate()` -9; a box left alone -1003 after about 5 minutes; -1000 was seen once right after enrolling.
- The Face ID box raises `willResignActive` only, never `didEnterBackground`.
- `evaluatedPolicyDomainState` and `domainState.biometry.stateHash` hold the same value, and do not change on re-enrolment in the simulator.
- `notifyutil` enrols, matches and fails a face from a script.
- Not observable there: lockout, the passcode sheet, "no passcode set" (-5), a changed face.

**Windows** (test VM, plain desktop app, not the packaged one):

- No Hello set up: `DeviceNotPresent`, and asking returns it at once with no box. With a PIN: `Available`; right PIN `Verified`, Esc `Canceled`, a wrong PIN stays in the box.
- The box only deactivates the app window (never minimized or hidden). After it closed, the window did not get the focus back within 4 seconds.

**Design from the probe (decided by this session, not the owner's words):**

- Phone's own code on Android: API 28 and 29 the confirm-credential screen; API 30 and newer the prompt with `DEVICE_CREDENTIAL` alone. "No phone code" is `!KeyguardManager.IsDeviceSecure`.
- Face or finger on Android: prompt with `BIOMETRIC_WEAK` and a Cancel button. Saved: `FingerprintManager.HasEnrolledFingerprints` on 28, `canAuthenticate(BIOMETRIC_WEAK) == 0` from 29. Changed: the keystore key above (no key possible = no check).
- iPhone: face with `deviceOwnerAuthenticationWithBiometrics` and no fallback button. The phone's code with `EvaluateAccessControl` and a `DevicePasscode` access control, so a newly added face cannot stand in for the code. Changed: `domainState.biometry.stateHash` from iOS 18, else `evaluatedPolicyDomainState`.
- Windows: Hello `Available` means saved and "has a code"; both asks are the same Hello box; bring the app window back to the front after it.
- Every box runs in `ExternalActivityGuard.RunSheetAsync` (the visit guard).
- **What cannot work on Android 9 and 10:** the phone's code screen also accepts a saved finger, so "ask for the code only" does not exist there: a finger added later can pass it.

*Built:*
- One service, `DeviceUnlockService` behind `IDeviceUnlock` (`src/Dino/DinoReader.Core/DeviceUnlock.cs`, `src/Dino/DinoReader.App/DeviceUnlock/`, one file per platform). No page uses it yet.

*Changed while building:*
- Windows Hello goes through the SDK's `UserConsentVerifierInterop`: the hand-written interop opened no box.
- A box that throws is logged `[DeviceUnlock] box fault` (Windows: `window-trace.log`; elsewhere Debug builds only).
- The app window is brought back to the front after the Hello box.
- The Debug hook also has the modes `state`, `ask-face`, `ask-code`, `ask-changed` and `trust`, which call the real phone (Android: broadcast; Windows: `LocalState/device-unlock.request`).
- On Android 29 the phone's code screen still logs `app_backgrounded` (`App.xaml.cs`, `UiUsage.cs`), so a box counts as leaving in usage data. Later parts must wait for the ask and show a loading state.

*Checked 2027-01-02:*
- Android API 36 emulator: all checks passed (state, PIN box, finger Matched and Cancel, not available with no finger saved, no lock from the box, changed false after trust).
- Android API 29 emulator: the old confirm screen answered Matched and Cancelled.
- Windows VM: the PIN box answered Matched and Cancelled; with no Hello the ask gave NotAvailable; no crash.
- Not run: the API 28 ask, the S21.

#### From review
- review read: reviews/826a-high.md findings 11/11 "The Windows Hello box will probably fail on every ask"
- review read: reviews/826a-medium.md findings 2/2 "duplicates a helper the Windows SDK projection already ships"
- review read: reviews/826a-check-medium.md findings 2/2 "is now both a fake mode and a real mode"
- review read: reviews/826a-check-hello.md findings 1/1 "A Hello ask with no app window returns Error and writes nothing to window-trace.log."
- review read: reviews/826a-check-front.md findings 4/4 "so Dino can take the front from one."
- Applied #1, #2, #3 (`reviews/826a-high.md`): the Hello interop shape, the iOS lockout state and the Android prompt start (commit 91fb1e99f, checked by `reviews/826a-medium.md`).
- Applied #10 (`reviews/826a-high.md`): the window takes the front back only when it had it before the box and no other app holds it (commit 4e4efe0df, checked by `reviews/826a-check-front.md`).
- Applied #1 (`reviews/826a-medium.md`): the SDK's interop replaced the hand-written one (commit 5329a7890, checked by `reviews/826a-check-hello.md`).
- Applied #1, #2 (`reviews/826a-check-medium.md`): the hook starts its task through `BackgroundWork.Run`, and the real mode is now `ask-changed`.
- Skipped #6 (`reviews/826a-high.md`): "`PlatformAskPhoneCodeAsync` creates the `SecAccessControl` before the `CanEvaluatePolicy(DeviceOwnerAuthentication)` check that maps "no phone code" to `NotAvailable`." - small finding, not promoted to important (Slice 114)

#### Small review findings (not fixed)
- 13 lines, moved to docs/plan/small-findings.md

**B. The Dino passcode: stored safely, made and typed**

*Built 2027-01-02, merged as PR #3056; not yet fully verified (see below).*

**Touches, part B:** `src/Dino/DinoReader.Core/Passcode.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/PasscodeTries.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeStore.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodePad.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/LockWays*.resx` (new) (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PasscodeTests.cs` (new), `tests/Dino/DinoReader.Tests/PasscodeTriesTests.cs` (new), `tests/Dino/DinoReader.Tests/PasscodeNotLeakedTests.cs` (new), `src/Dino/DinoReader.Core/PasscodeUsage.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeUsageCounter.cs` (new) (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.LockWays.cs` (new) (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/PasscodeUsageTests.cs` (new), `docs/analytics/events/slice-826b.md` (new), `worker/events/dino.ts` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs` (under 20 lines), `.maestro/dino/passcode-make.yaml` (new), `tools/desktop-vm/checks/dino-passcode.ps1` (new), `tools/emulator/screenshot-frames.json` (under 20 lines), `.claude/test-map.json` (generated)
**Waits for:** none

- [x] **B1.** Tests first: 4 numbers typed twice, a mismatch starts again ("The two didn't match. Start again."); 5 wrong tries start a 30-second wait that is still running after a restart; the stored value is a salt and a slow hash, never the numbers; the passcode is in no backup file (the backup's allow-list), no log line and no usage event.
- [x] **B2.** The store: salted and hashed (PBKDF2 from .NET, no new library) in SecureStorage; the wrong-try count and the wait's end time saved so a restart keeps them.
- [x] **B3.** A reinstall starts clean: on the first run after an install, clear Dino's SecureStorage lock entries (the Keychain outlives an uninstall on iPhone); the first-run mark lives in Preferences, which an uninstall clears. Sonos's own entries keep their behaviour.
- [x] **B4.** The "Make a passcode" page and the number pad of the boards (PassMake), with "Skip the passcode" and no step bar outside setup. A screen reader hears "1 of 4 numbers typed", never the digit; every app language; digits and direction as Slice 803. *Reached only through the Debug hook `passcode-make [where=setup|update|settings] [how=made|changed|reset] [step=5 steps=6]` (`Testing/DinoTestCommands.Passcode.cs`).*
- [x] **B5.** `passcode_set` (made, skipped, changed, reset; where) and `passcode_wait`, each with its test. Nothing reaches these pages yet except the Debug hook. *The app side and its tests are done; the Worker's closed list (`worker/events/dino.ts`) now takes `passcode_shown`, `passcode_set` and `passcode_wait`, tested in `worker/events-ui.test.mjs`.*

*Built:*
- `Passcode`, `PasscodeTries` and `PasscodeUsage` in `src/Dino/DinoReader.Core/`; `PasscodeStore`, `PasscodeMakePage`, `PasscodePad` and `PasscodeUsageCounter` in `src/Dino/DinoReader.App/Lock/`; the `LockWays` strings.
- Events: `passcode_shown` (where), `passcode_set` (`made`, `skipped`, `changed`, `reset` or `left`, then `setup`, `update` or `settings`) and `passcode_wait`.
- Debug hook `passcode-make`, `passcode-state` and `passcode-clear`; the Windows Release test package takes them from a `passcode.request` file.
- Checks: `tools/desktop-vm/checks/dino-passcode.ps1` and `.maestro/dino/passcode-make.yaml` (runs on Android and the iPhone simulator).
- Nothing a user can reach opens the page before parts D and E.

*Changed while building:*
- The events go through `PasscodeUsageCounter` and the Debug hook is chained from `App.xaml.cs`, so `UiUsage.cs`, `UsageEvent.cs` and `MauiProgram.cs` were not needed.
- The Worker's closed list (`worker/events/dino.ts`) was held by PR 3040 in the first cloud batch and was added by this part in a later one.
- `passcode_shown` and the `left` word were added after the first review; the `**Analytics:**` line above names neither.
- The number keys are real buttons, and the page gives its bold text the SemiBold face after its content is built.
- Part H's H1 and H2 are unchanged by this part.

*Checked 2027-01-02:*
- Android S21, English and Persian: the flow, mismatch, save, skip, back, restart, a reinstall clears the passcode, the screen-reader text says counts only, no digit in the log.
- Windows VM, English and Persian: `dino-passcode` passed.
- iPhone simulator, English and Persian: run 53264594579 passed (before the bold-text fix, commit 843689c18).
- Pictures: `D:/ReadTheStupidText-worktrees/reviews/826-passcode-<android|windows|ios>-<en|fa>.png`.
- Added while building part D: the earlier iPhone simulator pass above never saved a passcode (the Debug simulator build had no Keychain entitlement). With the entitlement, `passcode-make` logged `passcode-state set` (run 53308790312).

*From review:* no important finding is left open; the small ones are listed under *Small review findings (not fixed)*.
- review read: reviews/s826b-high.md findings 9/9 "Continue and Skip can run twice"
- review read: reviews/s826b-medium.md findings 5/5 "A passcode made after a failed first-run clean-up is wiped at the next start."
- review read: reviews/s826b-medium-2.md findings 5/5 "The digit-leak scan matches"
- review read: reviews/s826b-high-2.md findings 4/4 "the Batch 3 note still says the two shot lines are held by PR 3040"
- review read: reviews/s826b-medium-3.md findings 4/4 "is unused now that"
- review read: reviews/s826b-medium-4.md findings 3/3 "Unlock-Shelf now taps ReadingBack, not in the stated goal"
- Applied #1 to #4 (`reviews/s826b-high.md`, fixer report: the CLOUD TRIAGE comments on PR #3056): the page is claimed once before any save, a failed write keeps the old passcode, an erase is read back, and the page counts shown and left.
- Applied #1 (`reviews/s826b-medium.md`, same fixer report): a passcode made after a failed first-run clean-up is no longer wiped at the next start (commit 768f6ec9a).
- The later passes (`reviews/s826b-medium-2.md`, `reviews/s826b-high-2.md`, `reviews/s826b-medium-3.md`, `reviews/s826b-medium-4.md`) found no important finding.

#### Small review findings (not fixed)
- `src/Dino/DinoReader.Core/Passcode.cs:188` `ClearAsync`, the try clear and `RecordRightAsync` drop the erase result; fix when part E builds reset (reviews/s826b-medium.md #2)
- `src/Dino/DinoReader.Core/Passcode.cs:174` `ExistsAsync` is true for damaged text; part D decides (reviews/s826b-high.md #5)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:77` no lock on the try count; part D, before a caller exists (reviews/s826b-high.md #7)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:103` the boot clock can stretch a wait up to 30 s after a restart (reviews/s826b-high.md #6)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs:3` unused `using` (reviews/s826b-medium-3.md #1)
- `tools/desktop-vm/checks/dino-passcode.ps1:271` the digit scan matches the 4 digits anywhere in the trace (reviews/s826b-medium-2.md #1)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs:62` a repeated key in a `passcode.request` throws; only a hand-written file can (reviews/s826b-medium-2.md #3)
- `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs:146` the foot buttons may sit higher than on the PassMake board (reviews/s826b-high.md #8)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs` a number key speaks its own digit to a screen reader when focused (reviews/s826b-high.md #9)
- `src/Dino/DinoReader.Core/PasscodeTries.cs:97` a right try writes, removes and reads back even with no tries saved (reviews/s826b-medium.md #3)
- `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs:100` Back counts `left` before the close is known to work (reviews/s826b-medium.md #4)
- `tests/Dino/DinoReader.Tests/PasscodeUsageTests.cs:66` the page test reads source text, not behaviour (reviews/s826b-medium.md #5)
- `tools/emulator/screenshot-frames.json:241` the `mock` text differs in form from neighbouring rows (reviews/s826b-high-2.md #2)
- `tools/emulator/screenshot-frames.json:242` the Farsi shot points at the English PassMake frame with the setup step bar (reviews/s826b-high-2.md #3)
- `tools/emulator/screenshot-frames.json:241` the shot names say `ios` though the flow also runs on Android (reviews/s826b-high-2.md #4)
- `tools/desktop-vm/checks/dino-passcode.ps1:274` a failed step does not clear the passcode or restore English (reviews/s826b-medium-2.md #2)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs:51` `passcode-clear` and `passcode-state` return before they finish (reviews/s826b-medium-2.md #4)
- `tests/Dino/DinoReader.Tests/PasscodeRequestSourceTests.cs` the tests only search source text (reviews/s826b-medium-2.md #5, reviews/s826b-medium-3.md #4)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs` the stock `Button` keys were not compared with the board at review time (reviews/s826b-medium-3.md #2)
- `tools/desktop-vm/checks/dino-passcode.ps1:92` an empty trace file counts as 1 line (reviews/s826b-medium-3.md #3)
- `tools/desktop-vm/checks/dino-passcode.ps1:157` `Unlock-Shelf` taps `ReadingBack` first (reviews/s826b-medium-4.md #1)
- `tools/desktop-vm/checks/dino-passcode.ps1:161` no screenshot when the retry fails (reviews/s826b-medium-4.md #2)
- `tests/Dino/DinoReader.Tests/PasscodeRequestSourceTests.cs:34` the subtitle check reads a fixed 200 characters (reviews/s826b-medium-4.md #3)

#### Not yet verified
- [owner] Part B: on a real iPhone, delete Dino and install it again: no passcode is left.
- [owner] Part B: VoiceOver and TalkBack on the number pad, by ear (a key speaks its own digit when focused).
- [phone] Part B: tablet, foldable and bedtime pictures of the Make a passcode page.
- [phone] Part B: a real backup file of a phone with a passcode, opened and searched (so far only a test of the allow-list).
- [phone] Part B: the 30-second wait on a device (no screen takes a passcode until part D).
- [session] Part B: the iPhone simulator has not run since the bold-text fix (commit 843689c18).
- [owner] Part B: a native read of the new Persian and English words.

#### For CLAUDE.md
- The passcode never leaves `PasscodeStore` (`src/Dino/DinoReader.App/Lock/PasscodeStore.cs`); the typed digits never go into a log, a usage event or a screen-reader text. (Slice 826: docs/plan/slices/826-dino-lock-ways.md)

**C. One of our pages per unlock**

*Built 2027-01-02, merged as PR #3057 (e6f8fea); not yet fully verified (see below).*

**Touches, part C:** `src/Dino/DinoReader.Core/NewBooksPush.cs` (over 20 lines), `src/Dino/DinoReader.Core/UnlockQueue.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/UnlockQueueHost.cs` (new) (under 20 lines), `src/Dino/DinoReader.App/GrownUpMode.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UnlockQueueWiringTests.cs` (new), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (over 20 lines), `src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateCardLifecycle.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs`, `tests/Dino/DinoReader.Tests/UnlockQueueTests.cs` (new), `tests/Dino/DinoReader.Tests/RateReminder/RateCardLifecycleTests.cs`, `.maestro/dino/ios-notify-ask-unlock.yaml` (under 20 lines), `.maestro/dino/notify-ask-unlock.yaml` (under 20 lines), `.maestro/dino/notify-ask-blocked-unlock.yaml` (under 20 lines), `.maestro/dino/lock-store.yaml` (under 20 lines), `.claude/test-map.json` (generated)
**Waits for:** none

- [x] **C1.** Tests first: after one unlock at most one of our pages or cards shows; the order is the choose-your-ways page, then at a later unlock the notifications question with the old-install tour as today (those two stay together), then the message, then the rating card; a step that is not ready (the message waiting for the free list, the rating card before its 14 days and 10 opens) is passed over and never holds back the ones after it.
- [x] **C2.** The queue in Core, with empty places for the choose-your-ways page (part G) and the message (Slice 828); `GalleryPage.NotifyAsk.cs` runs one step per unlock; the rating card (today outside the queue, on every unlock) joins it and keeps its own words and timing (Slice 503).
- [x] **C4.** The scripted flows that expect the notifications question (or the rating card) right after an unlock follow the new order: `ios-notify-ask-unlock`, `notify-ask-unlock`, `notify-ask-blocked-unlock`, `lock-store`.
- [x] **C3.** No new event: `notify_ask`, `tour_step` and the rating card's events still fire, with a test that they do.

*Built:*
- The queue is `UnlockQueue` in Core (`src/Dino/DinoReader.Core/UnlockQueue.cs`), in the order `ChooseWays` (empty place), `NotifyAsk` (with the old-install tour), `Message` (empty place), `RateCard`.
- `UnlockQueueHost` in the App holds the one queue. The later choose-your-ways page and message each add a step by returning its readiness in `IsReady` and calling `TryTake` from their host.
- `GrownUpMode.Enter` begins a new unlock.
- The notifications step is ready only while the gallery is the top page.
- C4: the four flows needed no step change (the question still comes first); each got a comment line only.

*Checked 2027-01-02:*
- Android emulator: `notify-ask-blocked-unlock` passed, `lock-store` passed.
- Android emulator: every step and marker of `notify-ask-unlock` passed, but its layout check failed (by inference from the runner). Answered by Slice 831 item 1: only the check was wrong; the flow is fixed and passed.
- Android emulator, temporary hook flows: the question only and no card on the same unlock; the card on the next unlock; the card when the question was already answered; the card on an unlock from the reading page's playlist lock.
- Dino Windows and Android Debug builds were OK.

*From review:* the one important finding was fixed; the small ones are listed under *Small review findings (not fixed)*.
- review read: reviews/s826c-high.md findings 6/6 "A due rate card is held back by a notifications step that will not start this unlock."
- review read: reviews/s826c-medium.md findings 3/3 "The first window is where the gallery lives"
- Applied #1 (`reviews/s826c-high.md`): a rate card that was due was held back by a notifications step that would not start from the reading page; the step now counts as ready only while the gallery is the top page (commit c7731f5e, checked by the medium pass, `reviews/s826c-medium.md`, 0 important findings).

#### Small review findings (not fixed)
- 8 lines, moved to docs/plan/small-findings.md

#### Not yet verified
- [session] Part C: `ios-notify-ask-unlock` on the iOS simulator (the iOS build and flows did not run).
- [phone] Part C: nothing was run on the S21.
- [session] Part C: nothing was run on the Windows VM.
- [owner] Part A: a real iPhone, by the "Needs a real iPhone" list under *Verification*.
- [session] Part A: the iOS code was never run through the Debug hook on a device or the iOS simulator.
- [phone] Part A: real fingers and faces, and whether an added finger is detected, on a real Android phone (the S21 was not run).
- [phone] Part A: the ask on an Android API 28 emulator.
- [owner] **You:** Once Dino on your Windows PC has the new lock screens, check its window is in front after the Windows Hello box | When a Dino build with the lock screens (Slice 826 parts D and E, not built yet) is on your PC: choose Windows Hello as the way to open the grown-up lock, open the lock, pass Hello, and say whether the Dino window is in front without clicking it. No Debug build is needed. Slice: https://github.com/elinsoft-ltd/ReadTheStupidText/blob/main/docs/plan/slices/826-dino-lock-ways.md

#### For CLAUDE.md (lifted 2027-01-02)
- Every one of our pages or cards that shows after an unlock takes its place through `UnlockQueueHost.TryTake` (`src/Dino/DinoReader.App/UnlockQueueHost.cs`). (Slice 826: docs/plan/slices/826-dino-lock-ways.md)

**D. The lock opens by the ways that are on**

*Built 2027-01-02, PR #3080, not merged; not yet fully verified (see below).*

**Touches, part D:** `src/Dino/DinoReader.Core/LockWays.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/LockFlow.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/LockWaysStore.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/GrownUpGate.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.Keys.cs` (under 20 lines), `src/Dino/DinoReader.App/GatePage.Ways.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeEnterView.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Gate*.resx` (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `src/Dino/DinoReader.App/Testing/GatePage.GateSolve.cs` (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate.yaml` (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (under 20 lines), `tests/Dino/DinoReader.Tests/LockWaysTests.cs` (new), `tests/Dino/DinoReader.Tests/LockFlowTests.cs` (new), `tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs`, `.claude/test-map.json` (generated); added while building: `src/Dino/DinoReader.Core/Passcode.cs`, `src/Dino/DinoReader.Core/PasscodeTries.cs`, `src/Dino/DinoReader.Core/PasscodeTyping.cs` (new), `src/Dino/DinoReader.Core/PasscodeUsage.cs`, `src/Dino/DinoReader.Core/GateOrigin.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/DeviceUnlock.cs`, `src/Dino/DinoReader.Core/FakeDeviceUnlock.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.Gate.cs`, `src/Dino/DinoReader.App/Lock/LockWayViews.cs` (new), `src/Dino/DinoReader.App/Lock/PasscodeStore.cs`, `src/Dino/DinoReader.App/Lock/PasscodeMakePage.cs`, `src/Dino/DinoReader.App/Lock/PasscodePad.cs`, `src/Dino/DinoReader.App/IconView.cs`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/DeviceUnlock/DeviceUnlockService.cs`, `src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs`, `src/Dino/DinoReader.App/Platforms/iOS/DeviceUnlock.ios.cs`, `src/Dino/DinoReader.App/Platforms/Windows/DeviceUnlock.windows.cs`, `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.LockWays.cs` (new), `src/Dino/DinoReader.App/Testing/DinoTestCommands.GateSolve.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.DeviceUnlock.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.Passcode.cs`, `tests/Dino/DinoReader.Tests/PasscodeTypingTests.cs` (new), `tests/Dino/DinoReader.Tests/DeviceUnlockRulesTests.cs`, `tests/Dino/DinoReader.Tests/UiUsageGateCountsTests.cs`, `tests/Dino/DinoReader.Tests/PasscodeTriesTests.cs`, `tests/Dino/DinoReader.Tests/PasscodeUsageTests.cs`, `tests/Dino/DinoReader.Tests/PasscodeNotLeakedTests.cs`, `worker/events-ui.test.mjs`, `docs/analytics/events/slice-826d.md` (new), `.maestro/dino/lock-ways.yaml` (new), `.maestro/dino/lock-ways-fa.yaml` (new), `.maestro/dino/helpers/set-lock-ways.yaml` (new), `.maestro/dino/helpers/open-lock.yaml` (new), `.maestro/dino/helpers/restart-locked.yaml` (new), `tools/desktop-vm/checks/dino-lock-ways.ps1` (new), `tools/emulator/screenshot-frames.json`, `docs/plan/slices/826-dino-lock-ways.md`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt`, `tests/Dino/DinoReader.Tests/GateQuestionTests.cs`, `src/Dino/DinoReader.Core/GateKeypad.cs`, `src/Dino/DinoReader.Core/PushedPage.cs` (new), `tests/Dino/DinoReader.Tests/GateKeypadTests.cs`, `tests/Dino/DinoReader.Tests/PushedPageTests.cs` (new), `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/iOS/Entitlements.Simulator.plist` (new), `tests/Dino/DinoReader.Tests/SimulatorKeychainSourceGuardTests.cs` (new), `tests/Dino/DinoReader.Tests/UiUsageGateMeasureWiringTests.cs` (new)
**Waits for:** A (asks the phone's own box through its service), B (uses its passcode store, pad and Make a passcode page)

- [x] **D1.** Tests first, on the rules in Core: every mix of the three ways on and off (the last one cannot be turned off; the default is always a way that is on; turning off the default moves it to the next one on, in the order face or fingerprint, passcode, sum); no face or finger saved (that card is out and passcode is the default); one removed later (the phone's own code opens the lock, or the sum when the phone has no code); one added or changed later (another way is asked once before it is trusted again; when it is the only way, the phone's own code, or the sum); only passcode on and forgotten, only face on and failing, each with and without a phone code; nobody is ever locked out.
- [x] **D2.** The saved ways (which are on, the default). Nothing saved means the hold and the sum, as today. Passcode counts as on only while a code exists.
- [x] **D3.** `GrownUpGate.RequestAsync` opens on the default way for every caller (shelf, arrivals, update page, new-books page, playlists, Sonos): face or fingerprint starts by itself (LockFace); cancelled or failed shows "Face ID didn't work" with "Try Face ID again" (LockFaceNo); the passcode screen (PassEnter) with "Not the right passcode. Try again." and the 30-second wait; the buttons offer only the other ways that are on, also on the hold screen; "Back to my books" is always there. Kept from the slices before it: the Enter key cap of Slice 818 on every new key layout, and the ids `GateHoldRing` and `GateCardHoldRing` that the hold helpers of Slice 825 press.
- [x] **D4.** "Forgot the passcode?" (PassForgot): the phone's own code, then Make a passcode; a phone with no code: the hold and the sum instead.
- [x] **D5.** Unchanged and tested as unchanged: one unlock per visit, when it locks again, the sum of 50 or less, the tablet card, fold and Windows key layouts, the Debug `gate-solve` hook (it gains the way to solve).
- [x] **D6.** Events: `method` on `gate_passed` and `gate_wrong_answer` (the Worker's closed list gains it), `gate_face_failed`, `passcode_forgot`; each with its test; none carries the passcode.
- [x] **D7.** A screen reader can use every lock screen; the passcode dots say how many numbers are typed, never which.

*Built:*
- The rules are `LockWays` and `LockFlow` in `src/Dino/DinoReader.Core/`; the lock's screens are `GatePage.Ways.cs`, `Lock/LockWayViews.cs` and `Lock/PasscodeEnterView.cs`; the saved ways are `Lock/LockWaysStore.cs`. Until part E only the Debug hook `lock-ways` saves ways, so a family still gets the hold and the sum.
- Events: `gate_passed` and `gate_wrong_answer` carry `<origin>:<method>`; `gate_face_failed` and `passcode_forgot` are new ([catalogue](../../analytics/events/slice-826d.md)).
- Checks: `tools/desktop-vm/checks/dino-lock-ways.ps1`, `.maestro/dino/lock-ways.yaml` and `lock-ways-fa.yaml`.

*Changed while building:*
- The passcode screen has no Enter key cap: the fourth number sends by itself.
- Built locally: the permission check refused the cloud dispatch.
- A Debug iPhone simulator build could not save a passcode (no Keychain entitlement), so the first simulator run showed the hold and the sum; part B's simulator run never logged a saved passcode for the same reason. `Platforms/iOS/Entitlements.Simulator.plist` is used by Debug simulator builds only (Touches: that file, `DinoReader.App.csproj`, `SimulatorKeychainSourceGuardTests.cs`). Fixed finding #D5.
- With that entitlement the simulator build asked for a signing certificate CI does not have. It is now signed ad hoc, and the keychain access group is the literal bundle id (`$(AppIdentifierPrefix)` needs a provisioning profile, which a simulator build has none of). Fixed finding #D7 (commit 3de8178ec).
- A layout bug seen on the iPhone only: the lock sheet kept the height it was measured at before a way's screen was filled, and drew the new parts on top of each other. Every switch between the lock's screens now measures again (`MeasureAgain` in `GatePage.Ways.cs`). Fixed finding #D8 (commit 86a4aa5eb).
- The builder's 5-second fallback for a phone box that never answers was removed after review.
- The Android title for face or fingerprint is "Unlock with your face or fingerprint".
- `passcode_shown` and `passcode_set` gain the place `lock` (the page opened from "Forgot the passcode?"); the `**Analytics:**` line above does not name it.
- Turning off the default moves it to the first way that is on in the card order (`src/Dino/DinoReader.Core/LockWays.cs`, pinned in `LockWaysTests.cs`), which is not always the one after it. Part E's control gets this rule.

*Found by the device run, fixed (commit 28dc7b9f2):*
- An instant face match left the lock's sheet open: the close now waits for the push to end (`PushedPage`).
- On Windows, Backspace did not delete on the passcode screen.
- The button icons stood far from their words.

*Checked 2027-01-02, on commit 86a4aa5eb unless a line says otherwise:*
- Android emulator: `lock-ways`, `lock-ways-fa` and `lock` passed.
- Windows VM: `dino-lock-ways` in English and Persian and `dino-gate` passed. A probe of an instant match passed on commit 28dc7b9f2.
- iPhone simulator, on the code of 86a4aa5eb: `lock-ways` (English) and `lock-ways-fa` passed (run 53324981322, Persian first). The English flow failed twice before that as the run's first flow (runs 53314864399 and 53318576668): the shelf was up, but in the second run Maestro's driver first read the app only after its 5-minute wait had ended; why it stalls is not known.
- iPhone simulator, on commit 3de8178ec (before the #D8 fix): `passcode-make` passed with the passcode saved (run 53308790312).
- iPhone simulator, earlier: the probe of the real phone box passed (run 53285469606).

#### From review
*From review:* the three important findings of the first pass were fixed and the second pass found no important one; the small ones are listed under *Small review findings (not fixed)*.
- review read: reviews/826d-high.md findings 5/5 "The 5-second silent-box fallback assumes the Hello box blocks presses (unconfirmed)."
- review read: reviews/826d-medium.md findings 5/5 "A box that never answers keeps the visit guard (the known remainder)."
- review read: reviews/826d-device.md findings 2/2 "Closing on leave now waits for the gate's push before popping grown-up pages."
- third review: the fixes from the device checks and GitHub runs changed code after the check pass (reviews/826d-device.md: no important finding).
- Applied #1, #2, #3 (`reviews/826d-high.md`, fixer report: its Outcome section; commit 13b0a60f4, checked by `reviews/826d-medium.md`): an interrupted or locked-out phone box no longer offers the sum, and the 5-second fallback is gone, which also ends the lost lock on leaving the app.

#### Small review findings (not fixed)
- `src/Dino/DinoReader.App/Lock/PasscodePad.cs:2` `using DinoReader.Core;` is there twice, a CS0105 warning on every build (reviews/826d-high.md #4)
- `src/Dino/DinoReader.App/Lock/PasscodeEnterView.cs:11` D3 asks for the Enter key cap and the passcode pad has none; recorded under *Changed while building* (reviews/826d-high.md #5)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:294` a phone box that never answers keeps the visit guard, so leaving the app would not lock it; only the pretend "waits" box produces it (reviews/826d-medium.md #1)
- `src/Dino/DinoReader.Core/LockFlow.cs:156` during a lockout on a phone with a code the lock gives no reason of its own (reviews/826d-medium.md #2)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:390` a locked-out or interrupted "Forgot the passcode?" box is counted `passcode_forgot` `cancelled`; the catalogue row now says so (reviews/826d-medium.md #3)
- `src/Dino/DinoReader.Core/DeviceUnlock.cs:180` Windows `DeviceBusy` counts as a box that cannot be shown, so the sum is offered (reviews/826d-medium.md #4)
- `src/Dino/DinoReader.App/Platforms/Android/DeviceUnlock.android.cs:102` an ask that starts after the activity saved its state answers Error, which on the phone-code screen offers the sum (reviews/826d-medium.md #5)
- `src/Dino/DinoReader.App/GatePage.Ways.cs:174` a rebuild of the way buttons (a window resize mid-entry) keeps `_focusWalked`, so Enter may press a button on Windows (reviews/826d-device.md #1)
- `src/Dino/DinoReader.App/App.xaml.cs:758` closing on leave waits for the lock's push before popping the grown-up pages; kids' mode is already left (reviews/826d-device.md #2)

#### Not yet verified
- [owner] Part D: the passcode's Keychain write on a real iPhone (the simulator uses a simulator-only entitlement).
- [phone] Part D: no picture of the sum screen in Farsi or on Android was taken.
- [phone] Part D: a real finger on the S21.
- [phone] Part D: the phone's code screen on Android 9 and 10.
- [owner] Part D: real Face ID, Touch ID and phone code on an iPhone.
- [session] Part D: a real Windows Hello PIN box on the lock.
- [phone] Part D: tablet, foldable and bedtime pictures of the lock screens.
- [owner] Part D: a native read of the new Persian and English words.
- [owner] Part D: TalkBack and VoiceOver on the lock screens, by ear (D7 was checked only through the automation names).
- [session] Part D, release order: the Worker with the new words (`worker/events/dino.ts`) must be deployed, through the release pipeline only, before an app that sends them is released: an older Worker drops `gate_passed` and `gate_wrong_answer` with a method, `gate_face_failed`, `passcode_forgot` and the passcode place `lock`.

#### For CLAUDE.md
- A phone box that was interrupted or locked out never opens an easier way on a phone with a code; only a box that failed or cannot be shown does (`LockFlow.cs`, `DeviceUnlock.cs` in `src/Dino/DinoReader.Core/`). (Slice 826: docs/plan/slices/826-dino-lock-ways.md)
- Never give up on a pending phone box by a time limit or a press: the abandoned ask keeps the visit guard held, so Dino no longer locks on leaving the app (`GatePage.Ways.cs`, `ExternalActivityGuard.cs`). (Slice 826: docs/plan/slices/826-dino-lock-ways.md)

**E. The shared choose-your-ways control, and Settings**
**Touches, part E:** `src/Dino/DinoReader.App/Lock/LockWaysControl.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/LockWaysSession.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Lock/GrownUpLockPage.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/LockWays*.resx` (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/LockWaysControlTests.cs` (new), `.claude/test-map.json` (generated); added while building: `src/Dino/DinoReader.Core/LockWaysPlan.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/Passcode.cs` (under 20 lines), `src/Dino/DinoReader.Core/PasscodeTries.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/Lock/PasscodeStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.LockWays.cs` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events-ui.test.mjs` (over 20 lines), `docs/analytics/events/slice-826e.md` (new), `.maestro/dino/lock-settings.yaml` (new) (over 20 lines), `.maestro/dino/lock-settings-fa.yaml` (new) (over 20 lines), `tools/desktop-vm/checks/dino-lock-settings.ps1` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** D (the lock must open by the saved ways before anyone can save them), A (asks the phone's box when the switch turns on), B (opens Make a passcode)

- [x] **E1.** The control of the boards, built once: three cards, each with a switch and "Make default"; the last switch left on is disabled; the face or fingerprint card is left out when none is saved; the phone's own name on the card; the warning line under the cards.
- [x] **E2.** Settings, "This phone": the "Grown-up lock" row first, showing the default way; its page (LockSettings) holds the control and "Change passcode", only when passcode is on. Turning face or fingerprint on asks for it once in the phone's own box, Cancel leaves it off; turning passcode on opens Make a passcode, "Skip the passcode" leaves it off.
- [x] **E3.** Switches and the default work with a screen reader (state said, "Make default" said as pressed or not); every app language; Persian and Arabic.
- [x] **E4.** Events: `lock_method_set` (`where` = settings), `lock_ways_page`, `settings_row` (`grown_up_lock`), each with its test.

*Built (cloud batch s826e-batch1, 2027-01-02; the app heads were not built there):*
- The decisions are pure, in `src/Dino/DinoReader.Core/LockWaysPlan.cs` (start state, cards, what a box answer or Make a passcode does, the counts' words); `Lock/LockWaysSession.cs` asks the phone's box once, opens Make a passcode (dismissed if the lock closes), saves at once in Settings or at `Save()` for parts F and G; `Lock/LockWaysControl.cs` is built once and only sets properties; `Lock/GrownUpLockPage.cs` is the page; the row is `GrownUpLockRow` in `SettingsPage.cs` (first row of "This phone" and "This computer"), its value from `LockWaysRow`.
- Nothing is saved because the page was opened. Nothing saved is the hold and the sum; `LockWaysSession(... firstShown: true ...)` gives parts F and G the all-on start and `saveAtOnce: false`.
- Part B's small finding is done: `PasscodeVault.ClearAsync` and `PasscodeTries.RecordRightAsync` return whether the erase read back, and a code that could not be erased opens nothing until a new one is made.
- Events and the new screen name `grown_up_lock` are in the app and `worker/events/dino.ts`, `worker/events/lists.ts` ([catalogue](../../analytics/events/slice-826e.md)). Strings: `LockWays_*` in all 22 files.
- Checks: `.maestro/dino/lock-settings.yaml`, `lock-settings-fa.yaml`, `tools/desktop-vm/checks/dino-lock-settings.ps1`, their shots in `tools/emulator/screenshot-frames.json` (written in the cloud session, run afterwards, below).
- Not built in the cloud session: the Android, iOS and Windows app heads (no MAUI workload there).

*Changed while building (after the cloud batch):*
- Found by the Android device run, fixed: the warning line under the cards now has the board's rounded box (commit 6adec3768).
- The Windows check was fixed: the switches stand for the cards, and the last switch is pressed and must stay On (commit f59d912b5).
- The iPhone flows were fixed: they sent `enter-grown-up` with `launchApp` `stopApp: false`, which a running iOS app does not read; the hook now goes as a link (commit 479bdef98).

*Checked 2027-01-02:*
- Android emulator: `lock-settings`, `lock-settings-fa`, `lock-ways`, `report-problem-reaches-stub`, `user-report-not-kept-usage-off` and `dino-wait-overlay` passed.
- Windows VM: `dino-lock-settings` (English and Persian) and `dino-lock-ways` passed, on a build that held commit 6adec3768, before `main` was merged in.
- iPhone simulator: the first run (53324415260) failed on the flows' `enter-grown-up` step; the flows are fixed and the rerun is pending (queued as #205 and #206).

#### From review
- review read: reviews/s826e-high.md findings 7/7 "The Settings row can show the wrong default after Make a passcode or after a passcode erase"
- review read: reviews/s826e-medium.md findings 2/2 "the new Windows-only line is never built or run here"
- review read: reviews/s826e-2-medium.md findings 0/0 "returned no findings."
- Applied #1, #3 (`reviews/s826e-high.md`; no fixer report file was given: commit 23a4204ec, checked by `reviews/s826e-medium.md`): the Settings row follows a passcode made or switched off, and the switches set only what changed, with on or off in the Windows switch's name.
- Skipped #2 (`reviews/s826e-high.md`): "the result is thrown away, so Skip changes nothing and the old code stays on" - on purpose, by the batch brief: Skip or Left at "Change passcode" keeps the old code and the way on.
- The check pass on the device fix (`reviews/s826e-2-medium.md`) found nothing.

#### Small review findings (not fixed)
- `src/Dino/DinoReader.App/Lock/LockWaysSession.cs:121` `LoadAsync`: an unreadable phone state or passcode store reads as "nothing", and a later save in Settings keeps only the reduced ways (reviews/s826e-high.md #4)
- `src/Dino/DinoReader.App/Lock/LockWaysSession.cs:176` `AskFaceAsync`: a failed or cancelled phone box gives no message and no count (reviews/s826e-high.md #5)
- `src/Dino/DinoReader.App/Lock/GrownUpLockPage.cs:42` if the Make a passcode modal raises `OnAppearing`/`OnDisappearing` on the Settings tab, one visit counts `lock_ways_page` `left` then `shown` again (reviews/s826e-high.md #6)
- `tests/Dino/DinoReader.Tests/LockWaysControlTests.cs:394` the page, row and event wiring are tested by source text, not behaviour (reviews/s826e-high.md #7)
- `src/Dino/DinoReader.App/Lock/LockWaysSession.cs:282` `Commit`: "the passcode way is on" stands for "a passcode exists"; it could drift if a later part lets the way be on with no stored code (reviews/s826e-medium.md #2)
- Persian Settings rows are not mirrored on Windows (all rows, likely older; the Windows Hello card title itself is fixed, see the follow-up below) (device run 2027-01-02)
- `src/Dino/DinoReader.App/SettingsPage.cs:61` on Android the Settings page turns Sand after returning from the passcode screen; this is the page's existing design, while the board shows cream (device run 2027-01-02)

#### Follow-up (feat/s826e2, PR #3127): three faults of the Windows check, fixed
- [x] **F1.** The face card's line under Windows Hello says "Quick, the way you sign in to this computer" (`LockWays_FaceSubComputer`, all 22 language files; `LockWaysPlan.FaceLineIsComputer`); the line is set in `Show`, so it follows the name once the phone has been asked. No other `LockWays_*` string shown on Windows says "phone" (the warnings that do are used only for Face ID, Touch ID and Face or fingerprint).
- [x] **F2.** A disabled switch on Windows: `ToggleSwitchHandler.windows.cs` gives the switch a panel whose UI Automation peer is a toggle button (on or off, enabled from the switch's own `IsEnabled`, Toggle turns it, never when disabled); registered for `ToggleSwitch` in `MauiProgram.cs`, so the Settings rows get it too. The "on or off" added to the switch's name on Windows is dropped. The MAUI source (`ContentPanel`, `BorderHandler`) was read from GitHub; context7 was not reachable in the cloud session, so the WinUI peer signatures are from memory and are the first thing the PC build proves.
- [x] **F3.** The card name is wrapped in a right-to-left isolate and takes the app language's direction (`LockWaysPlan.NameShown`), so "Windows Hello", "Face ID" and "Touch ID" read left to right but sit on the reading side of a Persian or Arabic page. The sub line, the pill words and the warning are unchanged (the warning is part G's).
- The Windows check `dino-lock-settings.ps1` asserts the last switch is disabled through UI Automation, that pressing it leaves it On (TogglePattern), the new Windows Hello line and the isolated title; `LastSwitchUiaEnabled` is gone. UI Automation gives both lines the same bounds, so the side of the title is a picture check. First run is the PC's.

- Review (`reviews/s826e2-1.md`, high): #1 fixed (the peer also raises the enabled change; check pass `reviews/s826e2-2.md` found nothing). Small, not fixed: the peer's `GetPatternCore` nullability (`object?`) against the WinAppSDK projection is unconfirmed until the Windows build; the peer classes are not `partial` (trimming is off); the check's Toggle press does not prove the disabled guard, which is source-tested; the peer test reads source text; the right-to-left isolate constants are a third copy (`LockWaysPlan`, `LanguageCard`, `SonosLinkPage`); the switch is not keyboard focusable (older).

#### Not yet verified
- [session] Follow-up F2/F3: the Windows Release build of `ToggleSwitchHandler.windows.cs` and `dino-lock-settings` on the VM (not compiled in the cloud session).
- [phone] Part E: `lock-settings` and `lock-settings-fa` on the S21 (passed on an Android emulator only).
- [session] Part E: `lock-settings` and `lock-settings-fa` on the iPhone simulator: rerun pending (#205 and #206).
- [session] Part E: the contact sheet of every platform against the boards LockSettings, Settings and PassMake is not recorded as done.
- [phone] Part E: the face or fingerprint card left out when no face or finger is saved, on Android.
- [session] Part E: the same card left out on Windows with no Windows Hello set up.
- [session] Part E: the usage log lines on Windows (a Release build writes none).
- [phone] Part E: a real finger match from the switch.
- [owner] Part E: a real Face ID match from the switch on an iPhone.
- [owner] Part E: TalkBack and VoiceOver on the switches and "Make default", by ear.
- [owner] Part E: a native read of the new Persian and English words.
- [session] Part E, release order: the Worker with the new words must be deployed, through the release pipeline only, before an app that sends them is released.

**F. New installs: the setup step**
**Touches, part F:** `src/Dino/DinoReader.Core/OnboardingDemo.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingLockPage.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/LockWays*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingDemoTests.cs`, `tests/Dino/DinoReader.Tests/OnboardingLockStepTests.cs` (new), `.maestro/dino/` (whole folder: the setup flows that count steps) (under 20 lines), `.claude/test-map.json` (generated)
**Waits for:** E (shows its control)

- [ ] **F1.** Tests first: the step sits before notifications; phones count 6 of 6, Windows 5 of 5; setup interrupted by an update at each saved step continues in the right place (saved at Notifications: no lock step, the after-update page later; saved earlier: the lock step, and no after-update page).
- [ ] **F2.** The step (SetupLock), saved as its own number in `Path`, `Saved`, `NameOf` and the Worker's step list. At Continue: the phone's own box if face or fingerprint is on (SetupFinger; Cancel switches it off and stays), then Make a passcode with the step bar if passcode is on.
- [ ] **F3.** iPhone only: at Continue with Face ID on, today's hold and sum first, then Apple's box. Face ID off: no sum.
- [ ] **F4.** `lock_method_set` (`where` = setup) and `intro_step` `lock`, each with its test.

**G. People who already have the app: the page after the first unlock**
**Touches, part G:** `src/Dino/DinoReader.App/Lock/LockWaysUpdatePage.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UnlockQueue.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/LockWays*.resx` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.SeedOldInstall.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/LockWaysUpdateTests.cs` (new), `.claude/test-map.json` (generated)
**Waits for:** E (shows its control), C (takes the first place in its queue)

- [ ] **G1.** Tests first: update from an old version: the hold and the sum once, then the page once; leaving without Continue keeps the sum and asks again at the next unlock; never two of our pages after one unlock; a new install never sees it.
- [ ] **G2.** The page (UpgradeLock), first in the queue, shown when setup is finished and no ways were ever saved; Continue runs the phone's box and Make a passcode as in setup, without the step bar, and no extra sum on iPhone (they just did it).
- [ ] **G3.** `lock_method_set` (`where` = update) and `lock_ways_page`, each with its test; a Debug hook that seeds "already had the app".

**H. What we tell the stores and the privacy page (drafts in the repo only)**
**Touches, part H:** `docs/store-listings/dino/app-review-notes.md` (over 20 lines), `site/dino/privacy.html` (under 20 lines), `docs/plan/notes/2026-10-27-store-privacy-declarations.md` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines)
**Waits for:** E (describes what a user can reach only from then on)

- [ ] **H1.** `app-review-notes.md`: what the lock asks (the three ways, the default), how the reviewer gets in (the hold and a sum always works on a fresh install; no passcode or face is needed), and the iPhone setup sum before Face ID. In the repo only.
- [ ] **H2.** The privacy page: one line, in the page's languages, that Dino uses the phone's own face or fingerprint check, never sees or stores a face or a fingerprint, and keeps the Dino passcode only on the device, scrambled. The stores' privacy answers: checked against the declarations note; the draft answer is "no change: no data is collected" unless the note's rules say otherwise, written there. No store form is changed.
- [ ] **H3.** The rule lines for `src/Dino/DinoReader.App/CLAUDE.md` (every lock caller goes through `GrownUpGate.RequestAsync`; every system box runs in the visit guard; the passcode never leaves the store class).

## Verification

- `node .github/scripts/test-map.mjs run` after each part; the Worker's tests for `worker/events/dino.ts`.
- Device, scripted flows, English and Persian, after the review of each part that changes a screen (D, E, F, G): the S21 with a real finger (fingerprint opens, a wrong finger shows the "didn't work" screen, Cancel, the phone's code as the last way); an Android API 28 and API 29 emulator for the phone-code route; the iPhone simulator with its Face ID menu (enrolled, matching, non-matching, not enrolled); the Windows VM with Hello's PIN.
- Screenshots for the owner of every new screen on: phone, tablet, a folded and an open foldable, Windows, and bedtime colours; English and Persian.
- The passcode: a backup made with a passcode set is opened and searched; the log of a full flow and the `analytics-event` lines are searched for the digits.
- **Needs a real iPhone (for the owner to try):** a real Face ID and Touch ID match and failure; Face ID lockout after repeated failures and the fall to the phone's code; adding a second face or finger in iOS Settings and meeting the "another way once" ask; delete Dino, install again, and find no passcode left; VoiceOver on the switches and the passcode pad.

## Lines elsewhere that go stale when a part merges (for that part's `update-docs` pass)

- Part C: the checks in `docs/plan/unverified.md` that name `ios-notify-ask-unlock`, `lock-store` and `notify-ask-blocked-unlock`, and the one that says "real hold-and-sum gate leading to the notification page at first unlock": one page per unlock, and the choose-your-ways page comes first (from part G).
- Part D: Slice 812's Lock A row ("the gate is a 1 second hold ... then an addition") and Decision 182's wording: the lock opens by the ways that are on.
- Part F: the checks in `docs/plan/unverified.md` that say "all five setup steps" and "Step 6 of 6": phones have 6 steps with the lock step fifth, Windows 5.
- Slice 773, "Changing the free list (C3)", already says (2027-01-02) that the change starts Slice 828's message.

## Not in this slice

- No store listing, screenshot, review note or privacy form is sent to any store; H writes drafts in the repo ("STORES: don't send or change anything in a store until I say so").
- The Rate Dino row (Slice 827) and the message (Slice 828).
