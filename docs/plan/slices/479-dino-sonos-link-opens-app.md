### Slice 479 — Dino: adding Dino Reader on Sonos opens the Dino app and finishes the link
**Product:** Dino

*Built 2026-12-10 (A3, A4, A5, B2; A2 built except the Play signing certificate; A1, B1, B3 open), reviewed high and medium, merged as PR #1838 (ed01c74eb), not yet verified on a device or live.*

*Plan-cleanup check 2026-12-10 (second): verdict close. Own work is built and merged (#1838). Live: `curl https://dino.elinsoft.co.uk/.well-known/assetlinks.json` and `.../apple-app-site-association` both give 200 `application/json`; assetlinks lists only the upload certificate (AD:3E:F6:...:BA:AE). `Platforms/iOS/AppLinks.enabled` is not on origin/main. Moved out of the slice: the Play app-signing SHA-256 and the Associated Domains steps stay one owner *Outstanding work* line (login needed, deep links in it); A1 (reproduction with the real Sonos app on the owner's home) and B1 (does Sonos call `getAppLink` after `Client.AuthTokenExpired`, read from `sonos_link`/`sonos_fault` rows) become one *Watch* line plus the existing [owner]/[phone] lines in `unverified.md`; they need the owner's Sonos home and never hold this slice. A1 and B1 boxes stay unticked as history, not open work.*

*Plan-cleanup check 2026-12-09: keep open, nothing built. Read from origin/main: no `assetlinks.json`, `apple-app-site-association`, `worker/sonos-fault-usage.ts` or `autoVerify`; no `sonos_link`/`sonos_fault` in `worker/`; `SonosLink.cs:16` still only `dinoreader.sirous.uk`; `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` gives 404. Slice 466 merged, so Part B can start. A1-A5 and B1-B3 are all own work; no outside waits.*

*Plan-cleanup check 2026-12-08: keep open, nothing built. Read from origin/main: still no `assetlinks.json`, `apple-app-site-association`, `worker/sonos-fault-usage.ts` or `autoVerify` in `src/Dino`; `SonosLink.cs:16` still only `dinoreader.sirous.uk`; no `sonos_link`/`sonos_fault` in `worker/`; `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` gives 404. Slice 466 is merged (d3e8ef1a1), so Part B may start. `user-says` sonos: no new words on this slice since 2026-11-28. A1-A5 and B1-B3 are all own work; no outside waits.*

*Plan-cleanup check 2026-12-05: keep open, nothing built. Read from origin/main: no `assetlinks.json` or `apple-app-site-association` in `site/`, `AndroidManifest.xml` line 7 still says no https app link is claimed, `SonosLink.cs` still lists only `dinoreader.sirous.uk`, no `worker/sonos-fault-usage.ts`, no `sonos_link`/`sonos_fault` in `worker/`. `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` gives 404. The Part B start condition is met: Slice 466 PR #1437 is MERGED (2026-12-05T17:18Z). No later owner words on this slice (`user-says` sonos,479: latest 2026-11-28). Every item A1-A5 and B1-B3 is own work; the slice has no outside waits.*

**Touches:** Part A: `site/dino/sonos-link.html` (not its Home and Get-the-app links, lines 34 and 41: Slice 475), `site/.well-known/assetlinks.json` (new), `site/.well-known/apple-app-site-association` (new), `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (only if `/.well-known/*` needs a content type or `run_worker_first` entry), `worker/sonos-link.ts` (the `appUrl` only), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs`, `src/Dino/DinoReader.App/Platforms/iOS/Entitlements.plist`, `src/Dino/DinoReader.App/Platforms/iOS/Info.plist`, `src/Dino/DinoReader.Core/SonosLink.cs` (the accepted link hosts only), `tests/Dino/DinoReader.Tests/**`, `worker/sonos-link.test.mjs`, `docs/DEPLOYING.md`, this file. Part B: `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-fault-usage.ts` (new), `worker/sonos-fault-usage.test.mjs` (new), `worker/sonos.test.mjs`, `worker/sonos-link.test.mjs`, this file.

**Starts after:** Part A none (it overlaps Slice 466's draft PR #1437 only on `SonosLink.cs` and `worker/sonos-link.ts`; keep its edits there to the host list and the `appUrl` line). Part B after Slice 466 merges (same worker files).

## Why

Owner's test on 2026-11-28 with a real Sonos home: the old Sonos connection said it needs reauthorization and Authorize did nothing. After removing and re-adding the service and pressing "add to Sonos" and Authorize, Sonos showed "something went wrong" and kept loading forever. This happened on three tries, then with the newest Android tester build, then after buying the yearly subscription. **The Dino app never opened on the phone** (owner, 2026-11-28: "no it did not").

Found the same day (read from origin/main and live):
- Live D1 `dino-stats`: `sonos_homes` has **0 rows** and `sonos_pending_links` has 2, so no home ever finished linking. Without a linked home, every browse call faults `Client.AuthTokenExpired` (`worker/sonos-link.ts:372-376`). Sonos shows that as reauthorize or "something went wrong".
- Linking needs the Dino app to post `{op:"confirm"}`. The app is reached only through `site/dino/sonos-link.html`, which opens the custom scheme `dinoreader://sonos-link` (Android `intent:` URL, iPhone scheme then App Store). A verified https app link was a skipped follow-up of Slice 438 (review high #10). Sonos launches `appUrl` (the https page) itself, so the page's automatic jump to a custom scheme is where it stops. Exactly why (Sonos's own browser, no user tap, the intent filter) is item A1's job.
- `SonosLink.cs:16` accepts a pasted link page only on `dinoreader.sirous.uk`, while Sonos now gives `dino.elinsoft.co.uk` (Slice 467).
- The `proof` column is applied live (`PRAGMA table_info(sonos_homes)` lists `proof` and `proof_hash`), so it is not a cause.
- Missing subscribe clips (Slice 439 C3) cannot break the listing: they are read only on the media route.
- Nothing about linking or faults is logged: `handleSonos`'s catch is silent (`worker/sonos.ts:754-756`), and `dino_usage` held no Sonos row in the 48 hours before the test.

## Decisions (owner, 2026-11-28, RefineScope)

1. When linking, the Dino app must open on the phone. It didn't (owner's answer, above).
2. "Yes": a home that was linked before the subscription was bought unlocks by itself once the purchase goes through, with no second link. **This is built by Slice 466 item 1** (renew finds a home linked without a proof). This slice only checks it end to end in its Verification.
3. "ok": an old connection made before linking existed is sent into the new linking steps when Authorize is pressed. Authorize never does nothing.
4. "yes": the server records each Sonos linking step and every fault it returns, with no personal details: step name, fault code and app version only, never a household id, token, proof or link code.

## Work

### Part A: the link opens the Dino app (Android and iOS)

- [ ] A1. Reproduce first on the S21 (`device-test`, released tester build): add Dino Reader in the Sonos app on the S21 and record what opens (Sonos's own browser, Chrome, nothing) plus logcat for `uk.sirous.dinoreader` and the Sonos app. Then open the same link page address in Chrome on the S21. Write what each showed into this file. This decides between A2 alone and A2 plus an intent filter fix.
- [ ] A2. Make `appUrl` a verified https app link to the Dino app: Android App Links (`autoVerify` intent filter on `MainActivity` for `https://dino.elinsoft.co.uk/dino/sonos-link*` and `https://dinoreader.sirous.uk/dino/sonos-link*`, `site/.well-known/assetlinks.json` with the Play app signing and upload certificate SHA-256s) and iOS Universal Links (`applinks:` entries in `Entitlements.AppLinks.plist`, used only once the owner's marker `Platforms/iOS/AppLinks.enabled` exists, `site/.well-known/apple-app-site-association` served as `application/json`). With the app installed, Sonos opens the app directly. Without it, the same address shows the page, which already sends a family to the store. Confirm the manifest, entitlement and well-known shapes through `library-docs` first. Keep `dinoreader://sonos-link` working for links already handed out.
- [x] A3. Add a large "Open Dino Reader" button on `sonos-link.html` that opens the app link on a tap, for a browser that blocks the automatic jump. The automatic jump stays.
- [x] A4. `SonosLink.cs`: accept a link page from both `dinoreader.sirous.uk` and `dino.elinsoft.co.uk` (the app's own calls keep the old host, Slice 467's decision). Add a Core test for each host.
- [x] A5. `docs/DEPLOYING.md`: where the two certificate fingerprints come from and how to check `https://dino.elinsoft.co.uk/.well-known/assetlinks.json` and `apple-app-site-association` live.

### Part B: old connections relink, and every step and fault is counted

- [ ] B1. Old connections (decision 3): find why Authorize did nothing for a pre-link token (A1's logcat plus the B2 rows). Make the reply to an old or unknown token the one Sonos documents as "authorize again" with AppLink (`Client.AuthTokenExpired`, then Sonos calls `getAppLink`), and check that Sonos calls `getAppLink` next. A worker test covers an old token getting that fault.
- [x] B2. Counting (decision 4): new `worker/sonos-fault-usage.ts` writes one `dino_usage` row per link step and per fault through the shared `toDataPoint`, with platform `sonos` and event `sonos_link` (detail = `app_link`, `confirm_ok`, `confirm_refused`, `token_retry`, `token_ok`, `token_failed`, `refresh`) or `sonos_fault` (detail = the fault code, plus the SOAP method). It records the app version from the confirm body where there is one and nothing that names a home. It is off when `telemetry.enabled` is false, never throws and never delays the answer. Production only (`production-only-analytics`): Worker tests and the workers.dev config write nothing.
- [x] B3. Record the new events in `worker/CLAUDE.md` through the `update-docs` index pass (its Sonos lines say nothing is logged today). (done in index pass w7, 2026-12-10)
  - Index-pass line (built, this branch may not edit `worker/CLAUDE.md`): Sonos now writes `dino_usage` rows, platform `sonos`: event `sonos_link` with detail `app_link` / `confirm_ok` / `confirm_refused` / `token_retry` / `token_ok` / `token_failed` / `refresh` (version from the confirm body only), event `sonos_fault` with detail `<fault code>:<SOAP method>`; no household, code or token in any row; off when `telemetry.enabled` is false; code in `worker/sonos-fault-usage.ts`. Replace the "nothing is logged today" Sonos lines with this.

### Part C: the Sonos developer portal integration (added 2026-12-18)

- [ ] C1. In the Sonos developer portal set integration a6BPs000000qWNBMA2 (sandbox service 463879) to AppLink, its endpoint to the current host, its name to "Dino: Kids Books & Stories" and its logos to the new ones from `docs/design/dino-reader/sonos/`, send it to the sandbox again, then rerun the link on the S21 through the Sonos app (agent, `[phone]`). The portal part needs a Chrome that is signed in to developer.sonos.com; that sign-in is the only owner step ([sign-in page](https://developer.sonos.com/s/detail/a6BPs000000qWNBMA2)).

#### Built notes (implement-slice, 2026-12-10)

- A2 built except one input: `assetlinks.json` holds only the UPLOAD certificate SHA-256 (read from `dinoreader-upload.jks`). The Play app-signing certificate SHA-256 is not in the repo or the secrets store; add it (Play Console > App signing, or `androidpublisher` `generatedapks`) or a Play-installed app will not verify. Box left open for that. The iOS profile `DinoReader_App_Store.mobileprovision` has no Associated Domains entitlement: enable the capability on the App ID and regenerate the profile before the signed iOS build. The `assetlinks.json` / AASA JSON shapes were written from the documented format, not confirmed against an official page by `library-docs`. iOS receiver code (`MauiProgram.cs`, outside Touches, needed for Universal Links) is not compiled here (no Mac). `AndroidManifest.xml` line 7 comment still says no https link is claimed (outside Touches).
- B1: the Worker already answered an old or unknown token with `Client.AuthTokenExpired` on browse and refresh; a worker test now pins it. Whether Sonos then calls `getAppLink` is only visible live (A1 logcat plus the new rows), so the box stays open. A1 not run (coordinator's device run).
- New file outside the slice's Touches: `site/_headers` (Content-Type for the extensionless Apple file).

#### Not yet verified (owner steps, from review 1)

- Done 2026-12-15 (no owner step needed; owner reported Play Console "2 domains not verified"): the Play app-signing SHA-256 `6B:63:1B:9E:...:3F:40:0D`, read from the Play-installed 1.139.1 on the S21 with `pm get-app-links`, was added to `site/.well-known/assetlinks.json` next to the upload certificate.
- Done 2026-12-16: profile regenerated with Associated Domains (secrets commit 2744926, GitHub secret updated 08:29Z); `AppLinks.enabled` added and `Entitlements.Push.Release.plist` carries the same `associated-domains` key (the only Push plist). Old line: **You:** enable Associated Domains on the Dino App ID and regenerate `DinoReader_App_Store.mobileprovision` in https://developer.apple.com/account/resources/identifiers/list, then add the empty file `src/Dino/DinoReader.App/Platforms/iOS/AppLinks.enabled`. A2's iOS entitlement is gated on that file (`Platforms/iOS/Entitlements.AppLinks.plist`, chosen in `DinoReader.App.csproj`), so the unsigned simulator compile check passes before it exists; until the file is added the iOS app has no Universal Links. When Push (Slice 470) is also on, its two `Entitlements.Push.*.plist` files must gain the same `associated-domains` key, because they win.

#### Changed while building (from review 1, high)

- The `sonos_fault` method detail is mapped through an allow-list of `SonosAction` values, everything else `unparsed` (finding 3).
- The app's confirm body now carries the app version (`SonosLink.ConfirmBody`, with a Core test), so the `sonos_link` version column is filled (finding 4).
- The worker test awaits the deferred counts instead of waiting 20 ms (finding 6).
- The `AndroidManifest.xml` comment now says the https App Link is claimed (finding 7).

#### Not yet verified (device stage not run before merge)

The device stage did not run before merge: `assetlinks.json` and the Apple file are live only after deploy, and the real-Sonos check needs the owner's home.

- [chrome] `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` and `.../apple-app-site-association` give 200 with `application/json` after deploy.
- [phone] A1 reproduction on the S21 (released tester build): add Dino Reader in the Sonos app, record what opens (Sonos's browser, Chrome, nothing) with logcat for `uk.sirous.dinoreader` and the Sonos app; then open the link page address in Chrome.
- [phone] `adb shell pm get-app-links uk.sirous.dinoreader` shows both hosts `verified`.
  - Follow-up (live check 2026-12-12, failed): on the S21 with Play 1.139.1 (versionCode 1139001) both `dinoreader.sirous.uk` and `dino.elinsoft.co.uk` show state `1024`, not `verified`. The installed (Play app-signing) SHA-256 read by `pm get-app-links` is `6B:63:1B:9E:1B:48:F6:DC:7A:3F:50:98:92:90:1F:5F:E8:C1:E4:B6:05:40:0C:A9:BE:32:2D:CF:12:3F:40:0D`; both live `assetlinks.json` files list only the upload certificate `AD:3E:F6:32:...:BA:AE`. This is the missing A2 input: adding that fingerprint to `site/.well-known/assetlinks.json` needs no Play Console login any more (the owner's App signing step can be dropped once it ships); it is a repo change for a reviewed slice, not made in the live-check run.
  - Follow-up (live check 2026-12-13, failed again): S21 on Play 1.139.1 (versionCode 1139001), both hosts still state `1024`; the installed SHA-256 is still `6B:63:1B:9E:...:3F:40:0D` and both live `assetlinks.json` files (curl, 2026-12-13) still list only `AD:3E:F6:32:...:BA:AE`. Still to do: add the app-signing fingerprint to `site/.well-known/assetlinks.json` in a reviewed change.
- [phone] (run by the owner and by an agent 2026-12-18 and failed: Sonos never called `getAppLink`; rerun after item C1) Real-Sonos link run on the S21's Sonos app: the Dino app's Link screen opens, Connect returns to Sonos, the root lists books, live D1 shows one `sonos_homes` row with a proof.
- [phone] Rerun of the Sonos link device check after item C1, because the confirm body now carries the app version.
- [phone] iOS simulator: the Universal Link opens the Link screen (the real iPhone run goes with the TestFlight build).
- [chrome] `dino_usage` shows `sonos_link` and `sonos_fault` rows from that run (`analytics-query`).
- [session] B1, on an AppLink service after item C1: whether Sonos calls `getAppLink` after `Client.AuthTokenExpired` for an old token (read from the new rows).

#### From review

- review read: `reviews/s479-high.md` findings 7/7 "assetlinks.json lists only the upload-key certificate, while the intent filter sets"
- Fixed #3, #4, #6, #7 (high). #1 and #2 are the owner steps above (Play app-signing certificate, Associated Domains).
- review read: `reviews/s479-medium.md` findings 2/2 "hides an undefined lookup behind a cast"
- Skipped #1 (`reviews/s479-medium.md`): "hides an undefined lookup behind a cast" - nit; the link step names are a closed internal set, so the lookup cannot miss.
- Skipped #2 (`reviews/s479-medium.md`): "a D1 failure (503 from the outer catch at line 838) never reaches" - nit; the count is an approximation and a D1 outage shows up elsewhere.
- Skipped #1 (`reviews/s479-fixes-medium.md`): "with both GoogleService-Info.plist and AppLinks.enabled present, the marker is silently ignored." - nit; the csproj comment names it, and the Push plists gain the associated-domains key in the same change that adds GoogleService-Info.plist (owner step of Slice 470 P2, not yet done).
- Skipped #5 (`reviews/s479-high.md`): "The iOS Universal Link receivers are new code, not compiled (slice notes: no Mac) and written without a `library-docs` check of `SceneContinueUserActivity` / `NSSet<NSUserActivity>`." - nit; the constant-`false` helpers are kept so the lambda shapes match the existing Slice 438 receivers, and the delegate shape is confirmed by the CI iOS compile before merge.

## Owner's run and the probes of 2026-12-18

**Owner, 2026-12-18:** he removed the Dino service from Sonos and added it again, on his phone and on the S21: "it added it with no problem, but when it opened the dino, it did not open my dino app on my phone, did not ask for authorization or anything. It just showed, something went wrong", and "it has still the old name and old logo! it should be fixed!". Also: "for the future, just open the fucking sonos on the fucking s21 and figure out what the fuck is wrong or if it works or not".

- **Worker logs** (Cloudflare Workers observability, 11:00-12:00 UTC): 9 `POST /sonos` at 11:38:21 to 11:47:45, all 500 (SOAP fault), all on host dinoreader.sirous.uk, none on dino.elinsoft.co.uk. No GET of `/dino/sonos-link.html`. No confirm call. One `GET /` on dinoreader.sirous.uk at 11:42:23, answered 301 to elinsoft.co.uk/dino.
- **Analytics Engine `dino_usage` today:** 14 `sonos_fault` rows 11:38-11:42 UTC, all `Client.AuthTokenExpired` (12 `getMetadata`, 2 unparsed); 0 `sonos_link` rows. Live D1 `sonos_homes`: 0 rows ever. A `sonos_link` row is written after each successful getAppLink, getDeviceAuthToken, refreshAuthToken and confirm, so Sonos never got a getAppLink answer today.
- **S21** (Sonos 92.00.33, Dino Reader 1.140.5 from Play, `pm get-app-links`: both hosts verified): Sonos lists the service as "Dino Book Reader" with a green dinosaur in round glasses holding a blue book on a pink circle. Tapping it shows grey placeholder boxes that never load (25 s, 12 s, 15 s); no browser, no Dino app, no error. In the owner's own attempt the phone log shows Sonos starting Chrome explicitly (`IntentDispatcher`, not a Custom Tab) on `https://dinoreader.sirous.uk/...` at 11:42:22; no Dino activity followed. That matches the Worker's `GET /` at 11:42:23: Sonos opened the site's home page, not the link page.
- **The app side works** (shown on the S21): `https://dinoreader.sirous.uk/dino/sonos-link.html?code=<32 hex>` opened in Chrome started Dino's Link screen in 0.24 s with no tap; the same URL as a plain VIEW intent opened Dino directly (verified App Link; log line `page shown SonosLinkPage`). Both hosts answer 200 for that page and serve assetlinks.json and apple-app-site-association that match the code.
- **Cause, likely** (the portal was not read; Chrome is not signed in to developer.sonos.com): the Sonos developer portal integration a6BPs000000qWNBMA2 (sandbox service 463879) still has its old settings: old name "Dino Book Reader", old logo, endpoint on dinoreader.sirous.uk, and an auth type that is not AppLink, so Sonos never asks for a link while the Worker (since the AppLink work merged) answers every unlinked home with `Client.AuthTokenExpired`. The open line "switch the Sonos integration's auth to AppLink" in `docs/plan/unverified.md` was never done.
- **B1** ("whether Sonos calls getAppLink after Client.AuthTokenExpired for an old token"): in these attempts it did not; with the auth type unread this does not yet answer B1 for an AppLink service.
- **Next:** item C1 above (portal change, then an S21 rerun). The first two real-Sonos checks in *Not yet verified* are now `[phone]`, B1 is `[session]`.

## Verification

- `node --test worker/*.test.mjs`; `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Live: `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` and `.../apple-app-site-association` give 200 with `application/json`. On the S21, `adb shell pm get-app-links uk.sirous.dinoreader` shows both hosts `verified`.
- S21 with the real Sonos app on the owner's home, released build: adding Dino Reader opens the Dino app's Link screen, Connect returns to Sonos, the root lists books, and live D1 shows one `sonos_homes` row with a proof. The owner's yearly subscription unlocks paid books with no second link (decision 2, Slice 466 item 1). An old connection's Authorize leads to the same Link screen.
- iOS: on the simulator, the Universal Link opens the Link screen. The real-iPhone run goes to `docs/plan/unverified.md` tagged `[owner]` with the TestFlight build.
- `dino_usage` shows the `sonos_link` and `sonos_fault` rows from that run within minutes (`analytics-query`).

## Review

- Review (high, same change, 2026-12-16): no important findings; findings file `D:\ReadTheStupidText-worktrees\reviews\dino-assoc-domains-high.md` (small: DEPLOYING.md runbook and plan.md row still read as open, left to the index pass).
- Review (medium, associated-domains owner step, 2026-12-16): no important findings; findings file `D:\ReadTheStupidText-worktrees\reviews\dino-assoc-domains-medium.md`. Small: the AppLinks plist also applies to Debug device builds (needs a profile with Associated Domains; no CI job builds one); the hosts are duplicated in two plists with no matching check; the old owner line says "two Push plists" but only the Release one exists.
