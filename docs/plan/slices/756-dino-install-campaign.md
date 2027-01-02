### Slice 756 — Dino: usage counts say which campaign an install came from
**Product:** Dino

*Plan cleanup 2027-01-02: close. Parts A and B are built and merged (#2637, #3039) and every work item is ticked. The App Privacy row is no longer owed: the public [App Store page](https://apps.apple.com/gb/app/id6825053435), read 2027-01-02, lists "Data Not Linked to You", Analytics, Usage Data: Product Interaction and Advertising Data. Tags `dino-v1.152.12` and `dino-ios-v1.152.12` hold #3039; the public App Store version is 1.150.6. The two `install_source` / `installCampaign` rows of `docs/analytics/events.md` now cover iPhone (#3038 is merged). Only the after-release checks in `unverified.md` are left, and they do not hold the slice.*

**Go to build part B:** owner, 2027-01-01: "756, build it".

third review: part B's tests and privacy texts changed after its check pass (two tests removed, the website copy's review found gaps), so the changed lines get their own passes

*Seen 2027-01-02, not part B's code:* `FirstBookSwitchTests.ABookWithNoQuickPackage_IsJudgedSlowAndGoesOn` and `StoreClientQuickSwitchWiringTests.TheWatchIsSizedByThePackageFetched_NotByTheRewrittenListedBytes` each failed once on the PC and passed on the second run with no change (likely timing).

*Plan cleanup 2026-12-27: keep open for part B only. Read: PR #2637 merged, release-dino run 52045640855 succeeded, elinsoft-site PR 23 merged and the live privacy page carries the install-campaign text; no iOS source code exists on `origin/main`; no answer to the part B question found in the decisions, ClaudeSkills or the owner's messages. Part A is built, so part B has no other slice or part ahead of it. The `Needs owner` line was added because the picker still offered part B (`756b`) despite the hold. The public Play page shows "Updated on Dec 21, 2026", so the two after-release checks in `unverified.md` cannot be run yet.*

*Plan cleanup 2026-12-31: keep open for part B only. Part A is now public on Google Play: the production track reads 1.150.18, `completed` (tracks read in an uncommitted edit, then deleted), the public page shows 1.150.18, "Updated on 30 Dec 2026", and tag `dino-v1.150.18` holds 4743dc6a3. This replaces "Play production not submitted" and "cannot be run yet": the two after-release checks in `unverified.md` can be run now (not run here). The part B question has no answer in the decisions, ClaudeSkills, the ads slice in `D:\DinoMarketing` (which still records it as unanswered, with "Recommended: yes", skip) or the owner's messages; Apple's Guideline 1.3 sentence quoted under part B still reads the same.*

*Built: part A merged as PR #2637 (4743dc6a3, 2026-12-27), released by the pipeline (release-dino run 52045640855, first in dino-v1.150.10) and public on Google Play in 1.150.18 (read 2026-12-31); part B (iOS) merged as PR #3039 (71bb46ced, 2027-01-02), in tags `dino-v1.152.12` and `dino-ios-v1.152.12` (read 2027-01-02; this replaces "no release yet"), not yet public on the App Store, and no token read on a real iPhone.*

**Untried:** the Play Install Referrer library in this app, and the exact text it returns for our own campaign link, a Google ad, a Facebook ad and an install with no campaign; for iOS, Apple's AdServices token in a children's app

**Analytics:** `install_source` (once per install, when the source is known; detail = the campaign name, `google-ads`, `apple-ads`, `organic`, `other` or `unavailable`): where do installs come from; field `installCampaign` on every later count (same values): do people from a campaign finish setup, finish a book, start a trial, buy

**First work item of each part:**

1. A probe (A1 for Android, B1 for iOS), its answer written here before the rest of the part is built.

## Why

Owner, 2026-12-26: "you are also missing a way to measure them. I have some dashboards and info in ninja analytics tools, but not a proper connection between the ads and downloads."

Today a tap on a `go.elinsoft.co.uk` link is counted by campaign (Slice 508) and the app counts first launches, readings and purchases, but nothing joins the two. The Ninjalog dashboard `visits-downloads-weekly` says so itself. Slice 508 left this out on 2026-12-05 because the stores' own reports were enough then; this request replaces that choice.

## Decisions

Decided by this planning session, from the owner's request and standing rules:

1. No ad-network SDK, pixel or events API, in the app or on the site (owner, 2026-12-18). Android uses Google Play's own Install Referrer; the advertising ID is never read.
2. Only a campaign name is kept and sent. The app takes `utm_campaign` when it matches the slug pattern of `worker/campaign-links.ts`; otherwise it reduces the text to one of the fixed words. The raw text, click ids (`gclid`, `gbraid`, `fbclid`) and the timestamps are never stored, logged or sent.
3. The usage-counts switch in Settings covers it: with counts off, nothing is sent.
4. The first `app_opened` can leave before the source is known, so `install_source` is its own count, sent once per install.
5. An install made before this release is read once too: Google keeps the value for 90 days.
6. All 20 Analytics Engine blobs are taken (`worker/events/batch.ts`), so the field goes to Ninjalog only.
7. Android and iOS both get a source. The iOS part here is Apple Ads. If Apple's rules for the Kids category (Slice 504) forbid it, part B stops and the owner decides.

**A. Android, Worker, privacy text and dashboard**
**Touches, part A:** `src/Dino/DinoReader.Core/InstallCampaign.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageLaunch.cs` (over 20 lines), `src/Dino/DinoReader.App/UsageLaunchStore.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Android/InstallReferrerSource.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `worker/events/dino.ts` (over 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/ninjalog.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `worker/ninjalog.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `docs/analytics/ninjalog-queries.md` (over 20 lines), `docs/analytics/ninjalog-dashboards/ads.json` (new) (over 20 lines), `site/dino/privacy.html` (under 20 lines), `tools/dino/ninjalog-dashboards.mjs` (under 20 lines), `STORE.md` (under 20 lines), `PRIVACY.md` (under 20 lines), `tests/Dino/DinoReader.Tests/UsageContextTests.cs` (over 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [x] **A1.** Probe: a Debug build with the `Xamarin.Google.Android.InstallReferrer` package reads the referrer on an emulator with Play and on the phone. Write the result code and the returned text into this slice. Check which permissions the package adds, and that none is the advertising ID.
  **Read on 2026-12-26** (Debug build with `Xamarin.Google.Android.InstallReferrer` 2.2.0.9, side-loaded by `tools/phone/run-checks.ps1` as `uk.sirous.dinoreader.dbg` on the S21, Android 15, Play Store 55.1.15): result code `0` (OK), text `utm_source=google-play&utm_medium=organic`. The same run logged one `install_source` with detail `organic` and `installCampaign=organic` on every count after it.
  - A side-loaded install reads as `organic`, not as a failure, so `organic` also holds installs that did not come through Play.
  - Not read: the emulator, because this PC has no Android image with Play (only `google_apis`) and installing one is a system install nobody asked for. Not readable before a public build: the text for our own campaign link, a Google ad and a Facebook ad.
  - The package adds one permission, `com.google.android.finsky.permission.BIND_GET_INSTALL_REFERRER_SERVICE`; the built APK has no advertising ID permission (`com.google.android.gms.permission.AD_ID`).
- [x] **A2.** `InstallCampaign` in Core turns the returned text into one allowed value (decision 2), with tests: our slug, an encoded slug, upper case, an over-long value, a click id only, organic, empty, rubbish.
- [x] **A3.** The app reads the source once in the background, saves only the value, sends `install_source`, and stamps `installCampaign` on every later count. A failed read is tried again at the next launch, three times at most, then `unavailable`. It never delays start-up. Tests: sent once, stamped, counts off, retry.
- [x] **A4.** The Worker accepts the count and the field, checks the value again (anything else becomes `other`) and forwards it to Ninjalog. Builds without the field keep working.
- [x] **A5.** The privacy page says the counts include the name of the ad or link an install came from, and that no ad company's code is in the app. Update `events.md`, the queries, and the `ads` dashboard: taps, installs, setup finished, book finished, trial and purchase per campaign, leaving out the owner's own phones as the `dino-marketing` dashboard does.
  **Checked on 2026-12-27, commit 63f5253fb:** GitHub ran the usage tests (1,579 passed) and the shared guards (1,888 passed). On the S21 (Android 15, fresh Debug install) the first start sent one `install_source` = `organic` and stamped every later count; the second start sent none and still stamped; every batch was held back as `DebugBuild`.
  **Not yet verified:** the text from a real campaign link, a Google ad and a Facebook ad. That needs the public Play version.
- [x] **Done 2026-12-27 (elinsoft-site PR 23, merged and live; the one sentence still missing there is Slice 739's, planned as Slice 758):** copy the changes of `site/dino/privacy.html` (the paragraph "On Android the counts also include the name of the ad or link ...", the Ninjalog sentences under the counts and the Install referrer sentence under Permissions) to `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site`; `privacy-in-step.yml` is red while the live page differs. (2026-12-31: Slice 758 is built, elinsoft-site PR 26, so that sentence is no longer missing.)

#### Review notes (part A)

*From review:* not fixed.

- Skipped #4 (`reviews/s756a-high.md`): "A test version of an ad link, such as `test-meta-parents-en-2701`, is reported as `other`." - small, not fixed in this PR
- Skipped #5 (`reviews/s756a-high.md`): "`install_source` is marked sent when queued, not delivered." - small, not fixed in this PR
- Skipped #6 (`reviews/s756a-high.md`): "With telemetry on and `sampleRate` 0, every launch counts as" - small, not fixed in this PR
- Skipped #7 (`reviews/s756a-high.md`): "The `purchases` column leaves out trials that later become paid." - small, not fixed in this PR
- Skipped #8 (`reviews/s756a-high.md`): "Existing installs count as" - small, not fixed in this PR

These five were also in `docs/plan/small-findings.md`; Slice 760 item 16 sorted them and dropped all five with reasons (commit 890797985, read 2027-01-02).

**B. iOS: installs from Apple Ads**

*Built (PR #3039, 2027-01-02): iPhone installs are read as `apple-ads` or `organic`. A token from a real iPhone is not read yet (real users' installs will answer it; `unverified.md`).*

**iPhone simulator check (2027-01-02, run 53273575108, `.maestro/dino/ios-install-source.yaml`, Debug build, PASS, 0 crash reports):** the simulator gave no token (`apple token none` at all three reads), so the reads failed 1, 2 and 3 of 3, then `install campaign unavailable`; one `install_source` (detail `unavailable`) and `installCampaign=unavailable` on every later `app_opened`. The counts of the first two launches carried no field and were not delayed (`app_opened` at 2 to 3 s). No token therefore gives `unavailable` after three launches, not `organic` (B3; `organic` needs Apple's answer). Apple documents no simulator behaviour for `attributionToken()`. A made-up token has no way into the app; its path to the answer is covered by `AppleAdsClientTests`. Nothing was counted as a user (Debug builds post nothing).
**Ninjalog, read 2027-01-02:** no iPhone `install_source` row at all; 285 iPhone rows of 1.152.x (1.152.3 and 1.152.5, both older than PR #3039), none with `installCampaign`; Android `install_source`: `organic` 5 (1.152.4, 1.150.18), `other` 2 (1.150.16, 1.150.18). TestFlight installs are not counted there (beta dataset), and one that already sent `install_source` from TestFlight does not send it again after updating from the store.
*From review of the check (`reviews/s756b-sim-medium.md`), small, not fixed:* the workflow's cold start is already a launch, so the reads land one launch earlier than the flow's header says; the job's `Install source lines` step keeps only the last 200 lines.

Fixed finding #1 (s756b-privacy-fix-medium.md): PRIVACY.md - the "no other server" sentence names the Apple ad check, as `site/dino/privacy.html` does
**Touches, part B:** `src/Dino/DinoReader.App/Platforms/iOS/AppleAdsSource.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/UsageLaunch.cs` (under 20 lines), `worker/apple-ads-source.ts` (new) (over 20 lines), `worker/apple-ads-source.test.mjs` (new) (over 20 lines), `worker/index.ts` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `src/Dino/DinoReader.Core/AppleAdsClient.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `wrangler.jsonc` (under 20 lines), `wrangler.workers-dev.jsonc` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Resources/PrivacyInfo.xcprivacy` (under 20 lines), `STORE.md` (under 20 lines), `PRIVACY.md` (under 20 lines), `docs/analytics/events/slice-756b.md` (new) (under 20 lines), `tests/Dino/DinoReader.Tests/AppleAdsClientTests.cs` (new) (over 20 lines)
**Waits for:** A (uses its field, its stored value and its Worker check)

The owner answered on 2027-01-01: "756, build it". Apple's rules, read 2026-12-27, are unclear. [App Review Guideline 1.3](https://developer.apple.com/app-store/review/guidelines/): "Kids Category apps may not send personally identifiable information or device information to third parties"; no page read says whether an attribution token counts. For it, [Apple Ads help](https://ads.apple.com/app-store/help/reporting/0028-apple-ads-attribution-api): "AdServices does not engage in tracking as defined under the App Tracking Transparency framework". Facts for a later build: the token lasts 24 hours, a 404 is retried every 5 seconds, three times at most, and ad groups with age or gender settings give no attribution. No token has been read on a device.

- [x] **B1.** Probe: read Apple's current Kids category and AdServices rules, and get a token on a real iPhone build without a tracking question. Write the answer here. If Apple forbids it, stop part B and ask the owner.
  **Read on 2027-01-01** (pages, by the PC):
  - [App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/) (last updated 16 October 2026). 1.3: "Kids Category apps may not send personally identifiable information or device information to third parties. Apps in the Kids Category should not include third-party analytics or third-party advertising." 5.1.4(a) says the same of third-party analytics and advertising. Neither page text read mentions AdServices, attribution or Apple Ads.
  - [AdServices `attributionToken()`](https://developer.apple.com/documentation/adservices/aaattribution/attributiontoken()): the token is Base64 and lives 24 hours; POST it as `text/plain` to `https://api-adservices.apple.com/api/v1/`; a 404 can mean "too early", retry every 5 seconds, three attempts at most; 400 is a bad token; 500 try later; 200 carries `attribution` true or false (false also for ad groups with age or gender settings). The page says nothing about children.
  - [Apple Ads help](https://ads.apple.com/app-store/help/reporting/0028-apple-ads-attribution-api): "AdServices does not engage in tracking as defined under the App Tracking Transparency framework"; the payload "does not provide information that identifies a user or device".
  - Conclusion: Apple does not clearly forbid it (the reply goes to Apple itself and to our own server: no third party, no ad company code), but no page says in words that a Kids app may use it. Unclear, so it is built, as the owner decided.
  - **Not yet verified:** the read of a token on a real iPhone (answered by real users' installs after the public release). The .NET iOS binding names (`AdServices.AAAttribution.GetAttributionToken(out NSError)`) could not be confirmed from docs in the cloud session; GitHub's `dinoreader-ios` compile check then passed on PR #3039 (run 53222424939, 2027-01-02), so they compile. Nothing ran on an iPhone or a simulator.
- [x] **B2.** The app gets the token once and sends it to the Worker; the Worker asks Apple and answers only `apple-ads` or `organic`. The token and Apple's reply are never stored or logged. Tests: both answers, a slow answer, a refusal.
  Review 1 fixes: the token is read only when `InstallCampaignRun.MayRead` says a held remote config has counts on and this launch was sampled in; the route has its own rate limit `APPLE_ADS_LIMITER` (6 per connection and minute, 429, no binding also 429; `wrangler.jsonc` and `wrangler.workers-dev.jsonc`).
  Built: `Platforms/iOS/AppleAdsSource.cs` (token off the main thread, iOS 14.3 guard, label header), `DinoReader.Core/AppleAdsClient.cs` (request, answer parsing, 25-second limit; tested in `AppleAdsClientTests`), `worker/apple-ads-source.ts` (POST only, 4 KB body limit, 5-second retry on 404, three attempts at most, 4-second call limit, `200 {"source": ...}` or 502/400/405/413; no storage, no log; the route gets no counted-event tee and no body in the timing row; tests in `worker/apple-ads-source.test.mjs`), the route in both `wrangler` configs and `worker/index.ts`, `UsageCounter.PlatformInstallSource()` (iOS), the privacy texts (`site/dino/privacy.html`, `PRIVACY.md`), `PrivacyInfo.xcprivacy` (Advertising Data, not linked, no tracking, analytics) and a `STORE.md` line. Counts switched off send nothing, the token included (`InstallCampaignRun` returns first; tested).
  **Not yet verified / owner:** the App Store Connect App Privacy answers need the row Usage Data > Advertising Data (not linked, not used for tracking, purpose Analytics); not saved there (no store write made). `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site` needs the same iPhone paragraph (`privacy-in-step.yml`). (2027-01-02 index pass: done, elinsoft-site PR 35; the live page read "in step: 56 paragraphs" on 2027-01-02.) (Plan cleanup 2027-01-02: the App Privacy row is done too, read on the public App Store page: Data Not Linked to You, Usage Data includes Advertising Data.)
- [x] **B3.** `install_source` and `installCampaign` work on iOS as in A3. Tested in `AppleAdsClientTests` (sent once, stamped on a later count with platform `ios`, counts off, retry then `unavailable`). Events in `docs/analytics/events/slice-756b.md`; the two Android-only rows in `docs/analytics/events.md` are updated after PR #3038 (which holds that file) merges. (2027-01-02: #3038 merged and both rows on `origin/main` now name iPhone.)

## Verification

- Core, app and Worker tests green; the usage flow on an Android emulator and an iOS simulator shows one `install_source` and the field on the next count.
- One install with no campaign shows `organic`.

After the Google Play release (goes to *Not yet verified*, it needs a public build): install once from `https://go.elinsoft.co.uk/play/test-install-en-2701` on a phone that has never had the app; Ninjalog shows that campaign on `install_source` and on a later `book_opened`. What a Google ad sends can only be read from a real ad, on the first day of the ad test in the private marketing repo.
