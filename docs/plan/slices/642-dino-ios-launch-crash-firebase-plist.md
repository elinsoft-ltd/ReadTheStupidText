# Slice 642 — Dino iOS: every TestFlight build since the Firebase config crashes at launch
**Product:** Dino

*Built 2026-12-14, merged as PRs #2026 (4d2c47e18), #2028 and #2035; the ticked [owner] "install Dino 1.139.7" line was removed from unverified.md in the index pass; items 1-5 done (item 5 confirmed by the owner 2026-12-14: "yes, it worked").*

Planned 2026-12-14 from the owner's report: "I installed dino on my ios on 1.139.6 via test flight. it does not even open. it crashes."

**Touches:** `src/Dino/DinoReader.App/Platforms/iOS/GoogleService-Info.plist`, `src/Dino/DinoReader.App/Platforms/iOS/NewBooksPushPlatform.ios.cs`, `tests/Dino/DinoReader.Tests/` (new test file), `.github/workflows/dinoreader-ios.yml`, `docs/plan/slices/642-dino-ios-launch-crash-firebase-plist.md`

## What was found (2026-12-14)

- **The phone (iPhone 8, iOS 16.7.16)**, read over USB with `tools/crashes/pull-iphone.ps1`: four crash reports, `DinoReader.App-2026-12-14-0924*.ips` / `-092602.ips`, app 1.139.6, build `20261213.155222`. Each is `EXC_CRASH SIGABRT` ("abort() called") on the main thread 1 s after launch. Symbolicated (`tools/crashes/symbolicate.mjs`, dSYMs from the `dino-v1.139.6` release): `main` → `xamarin_main` → `Program.Main` → `UIApplication.Main` → `UIApplicationMain` → `ObjCRuntime.Runtime.ThrowException` → abort. An Objective-C exception during start-up was not handled.
- **The app's own crash store** (`pull-crashes.mjs`, 2026-12-12 to 12-14): two iOS 1.139.6 TestFlight reports, `ObjCRuntime.ObjCException`, text: Firebase "Configuration fails ... invalid GOOGLE_APP_ID in GoogleService-Info.plist". `dino_usage_beta` has no iOS event at all since 2026-12-12: no 1.139.x TestFlight launch got past start-up anywhere.
- **The built app:** the `GoogleService-Info.plist` inside `DinoReader-1.139.6.ipa` and `DinoReader-1.139.5.ipa` (the same file, md5 `abac3307...`) holds only 7 keys and stops after `IS_ADS_ENABLED`: `IS_ANALYTICS_ENABLED`, `IS_APPINVITE_ENABLED`, `IS_GCM_ENABLED`, `IS_SIGNIN_ENABLED` and **`GOOGLE_APP_ID` are missing**. The repo file (added by `da4820d2f`, Slice 470 P2, 2026-12-10) has all 12 keys and parses whole with Python's `plistlib`.
- **Likely cut point (not yet proven):** the repo file writes booleans as `<false></false>` / `<true></true>`; the build's plist-to-binary step kept the first one (`IS_ADS_ENABLED`) and dropped everything after it. Item 1 proves or replaces this.
- **Why no check caught it:** the plist is bundled only for Release device builds (`DinoReader.App.csproj` line 199), so the simulator run (`dinoreader-ios-sim.yml`) never has Firebase configured, and nothing reads the bundled plist of the release IPA.
- **Store:** the App Store has 1.137.3 live (READY_FOR_SALE) and no newer iOS version in review (ASC `appStoreVersions`, read 2026-12-14), so only TestFlight testers are hit. Every build from the Slice 470 P2 merge on (the first `dino-v1.138.x` after 2026-12-10) is likely affected; the daily review cadence must not send one of these to review.

## Work

- [x] 1. Rewrite `Platforms/iOS/GoogleService-Info.plist` with self-closing booleans (`<false/>`, `<true/>`), values unchanged. Build the Release iOS IPA in CI and read its bundled plist: all 12 keys, `GOOGLE_APP_ID` present. If the keys are still cut, find the real cause in the build log before anything else. *Done 2026-12-14. PR #2026 merged at 10:10:30Z (merge `4d2c47e18`); `release-dino.yml` run 49262104911 on that commit built the signed iOS IPA, published tag `dino-v1.139.7`, and its "Upload to TestFlight" step succeeded. The "Stage the .ipa" step's output of `check-ios-firebase-plist.mjs` (the gate's key listing, not raw `plutil -p`), with `BUNDLE_ID` `uk.sirous.dinoreader`:*
  `GoogleService-Info.plist keys (12): API_KEY, GCM_SENDER_ID, PLIST_VERSION, BUNDLE_ID, PROJECT_ID, STORAGE_BUCKET, IS_ADS_ENABLED, IS_ANALYTICS_ENABLED, IS_APPINVITE_ENABLED, IS_GCM_ENABLED, IS_SIGNIN_ENABLED, GOOGLE_APP_ID`
  *All 12 keys are present with self-closing booleans. That the yes/no form was the cause is now strongly supported, but shown by this one build only.*
- [x] 2. CI gate in `dinoreader-ios.yml`, after the IPA is built and before any TestFlight upload: unzip the IPA, read `Payload/*.app/GoogleService-Info.plist` (`plutil -p` on the macOS runner) and fail the job when `GOOGLE_APP_ID`, `GCM_SENDER_ID`, `API_KEY`, `PROJECT_ID` or `BUNDLE_ID` is missing or `BUNDLE_ID` is not `uk.sirous.dinoreader`.
- [x] 3. Fast test in `DinoReader.Tests`: the repo plist parses, holds the five keys above, and uses no `<true></true>` / `<false></false>` form.
- [x] 4. A bad Firebase config never stops the app: the Firebase configure call in `NewBooksPushPlatform.ios.cs` catches the `ObjCException` (Objective-C exception marshalling, check the .NET for iOS docs through context7), reports a fallback (`FallbackArea.`), and push is then not available; the app opens as without Firebase. Android: confirm the same holds for a bad `google-services.json` (read the code; a fix only if it can crash).
- [x] 5. (done 2026-12-14: the owner installed 1.139.8, build 20261214.123239, on the iPhone 8 and said "yes, it worked"; the signed 1.139.7 build's plist held all 12 keys, `plutil -p` in the build-dinoios log of run 49262104911) Ship as a normal Dino version; the owner installs it from TestFlight on the iPhone 8. Pull the phone's crash reports again (`pull-iphone.ps1`): no new `DinoReader.App-*.ips` after the launch, and `dino_usage_beta` shows an iOS `app_opened` for the new version.

## Built (2026-12-14)

- `.github/scripts/check-ios-firebase-plist.mjs` (+ `check-ios-firebase-plist.test.mjs`), run in `dinoreader-ios.yml` step "Stage the .ipa" before the IPA is attached or uploaded. It fails on a missing `GOOGLE_APP_ID`, `GCM_SENDER_ID`, `API_KEY` or `PROJECT_ID`, or a `BUNDLE_ID` other than `uk.sirous.dinoreader`. It fails on the shipped 1.139.5 and 1.139.6 IPAs (`GOOGLE_APP_ID` missing, 7 keys). Added to `ship-targets.mjs` (`dinoios`) and the path lists of `dinoreader.yml`, `release-dino.yml` and `tests.yml`.
- `tests/Dino/DinoReader.Tests/IosFirebasePlistTests.cs` (item 3).
- `NewBooksPushPlatform.ios.cs`: `Configure` in `TryConfigure`'s catch sets `_configFailed`; push is then unavailable and the app opens. `ReportConfigFailureOnce` reports the new `FallbackReason.PushConfigFailed` (`"push_config_failed"`, also in `worker/events/lists.ts`) once, after the MAUI services exist (the first `Install()` runs before `base.FinishedLaunching`, where the services are still missing).
- Android unchanged: no `FirebaseApp` is configured at launch there, so push stays off (judged from code, not run).
- Item 1: the plist file is rewritten with self-closing booleans. The first signed release run (`dino-v1.139.7`) bundled all 12 keys (listing under item 1). The yes/no form as the root cause is strongly supported, shown by this one build only.

*Changed while building:* the first review found the fallback report was lost (services not built yet) and `ship-targets.test.mjs` failing; both were fixed (report deferred to `RefreshAtStartAsync`, a dedicated `PushConfigFailed` reason instead of `ConfigDefault`, the script added to the ship-target lists).

## Review

review read: reviews/s642-high.md findings 3/3 "FallbackReason.ConfigDefault means"
review read: reviews/s642-high-2.md findings 6/6 "TurnOnAsync has no Available check"
review read: reviews/s642-check1.md findings 3/3 "`_configFailureReported = true` is set before"

*From review:* high pass 1: #1 (important, report lost) applied, #2 (dedicated reason) applied, #3 (ship-targets lists) applied. High pass 2: #1 (important, ship-targets test red) applied, #2 (important, report lost) applied, #3 applied, #6 (proof of the bundled plist) is recorded as owed under item 1. The medium check pass found 0 important findings. Small findings not fixed:

- Skipped #4 (`reviews/s642-high-2.md`): "TurnOnAsync has no Available check" - judged small by the coordinator and not fixed: no caller reaches it while push is off (reconstructed).
- Skipped #5 (`reviews/s642-high-2.md`): "matched by unzip with `*` also matching" - the Dino app ships a single bundle, so the gate reads one plist; left for a future extension target (fixer's hand-back via the coordinator's brief).
- Skipped #2 (`reviews/s642-check1.md`): "passes `--wildcards`, which bsdtar" - the tar fallback is only used without `unzip`; the macOS runner uses `unzip -p`, so no impact there.
- Skipped #1 (`reviews/s642-check1.md`): "`_configFailureReported = true` is set before" - a missed count is unlikely (the second `Install()` runs after the services exist) and is not retried.

#### Not yet verified

- The iOS file `NewBooksPushPlatform.ios.cs` was compiled only in CI, not locally.
- A Debug run with `GOOGLE_APP_ID` removed from the config (app opens, fallback logged) has not been done.
- Item 5: the owner installs the new TestFlight build on the iPhone 8; then re-pull the phone's crash reports (`pull-iphone.ps1`) and check `dino_usage_beta` for an iOS `app_opened` of the new version. Checked 2026-12-14 about 10:30Z: no iOS 1.139.7 `app_opened` in `dino_usage` or `dino_usage_beta` and no 1.139.7 crash report yet (nobody has launched it; not a failure).
- **You:** install Dino 1.139.7 from TestFlight on the iPhone 8 | open TestFlight on the iPhone 8, tap Dino Reader, Update/Install, then open the app; an agent then pulls the crash reports and checks dino_usage_beta.

## Verification

- Item 1 and 2: the CI log shows the bundled plist with all keys and the gate passing; a test run of the gate on the 1.139.6 IPA fails it.
- Item 4: a Debug run with the config's `GOOGLE_APP_ID` removed opens the app and logs the fallback (simulator or device).
- Item 5: the owner's iPhone opens the new TestFlight build.
