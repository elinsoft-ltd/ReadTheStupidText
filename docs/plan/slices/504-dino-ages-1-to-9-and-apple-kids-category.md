# Slice 504 — Dino: for ages 1 to 9, in Apple's Kids category, and the iOS resubmission
**Product:** Dino

*Plan-cleanup check 2027-01-02: verdict **close**. Every own work item is done; B6 is ticked on a read-only App Store Connect read-back (below). 1.152.13 is still `WAITING_FOR_REVIEW` (submission `4b5434a8`), and the public App Store page still serves 1.150.6, so Apple's review and release are a *Watch* line and no longer hold the slice. The public Play page says "1 TO 9". The `[owner]` lines under *Not yet verified* are history (see the 2026-12-23 note there). Items re-read this run: B6, the Status and resume lines, Not yet verified and Watch; items 1-8 and B1-B5 were not re-read.*

*Plan-cleanup check 2026-12-31: verdict **keep open**, own work left = the App Store half of B6 only. **Google Play is done and read back** (read-only edit, deleted): 24 locales, each with 7 phone, 7 seven-inch and 7 ten-inch screenshots; the en-GB hashes equal dino-marketing `phone-captioned/en` (7 of 7) and `tablet-framed` (7 of 7); phone shot 6 viewed: "For ages 1 to 9. No ads.", no countdown; review state not read (no API). App Store public lookup: live is **1.150.6** (2026-12-29 05:52Z), 7 iPhone and 7 iPad shots, and shot 6 (both viewed) **still says "For ages 3 to 9. No ads." with the "Unlocked" countdown**. The send tool of Slice 732 pins dino-marketing f92ffbd, which contains the redrawn sets (e448227a). The owner's "504: yes!" covered that turn only; the App Store send needs a new yes (`home/rules/store-publishing.md`). The earlier "Needs owner" line (say when and to which stores) is answered and replaced. Items re-read this run: B6, the Status and resume lines, Not yet verified and Watch; items 1-8 and B1-B5 were not re-read.*

*Note 2026-12-29 (feedback loop): row moved from parked to planned. It was parked because B6 waits for the owner's ask to push the store pictures; that still holds.*

*Plan-cleanup check 2026-12-27 16:00: verdict **keep open**, own work left = redraw the captions and merge dino-marketing PR 8, then B6. Live reads: PR 8 OPEN; `git merge-tree` still conflicts on the 12 `en` captioned iPad 13 and iPhone 6.9 PNGs. **New:** the redraw is bigger than those 12. PR 8's `iphone-6.9-captioned/de` shot 4 also says "15 Sprachen" (opened; `ipad-13-captioned/de` says 22), and `captions.json` has 22 languages while PR 8 holds 20 (no `ko`, `hi`). ClaudeSkills Slice 605 item 3 is still unticked. App Store public lookup: 1.149.1, 7 iPhone and 7 iPad shots; Slice 444 records 1.150.6 WAITING_FOR_REVIEW (read 2026-12-27 14:00 UTC, not re-read here). The owner's 2026-12-27 "part of the slice" answer in Slice 444 covers the Duo push only, so B6 still needs the owner's ask. In PR 8's raw iPad shot `4-language-ja` the clipped last line and the resize corner are still there. Play tracks not read.* *Replaced later on 2026-12-27, here and in the older checks below: dino-marketing PR 8 is merged (e448227a) and the captions are redrawn; only B6 is left.*

*Plan-cleanup check 2026-12-26 (21:34 run): verdict **keep open**, own work left = merging dino-marketing PR 8 and B6. Live reads: PR 8 OPEN and **CONFLICTING** with marketing `main` (`git merge-tree`: 12 `en` captioned PNGs of iPad 13 and iPhone 6.9, re-captioned there by Slice 736; replaces "clean against `main`" in the resume line). ClaudeSkills Slice 605 item 3 (merge gate) is unticked. Part B is released: `dino-v1.150.9` contains 46edf4b04 (release run 52000223661). **Item 8c is done:** that run's `store-submit-dino / submit` succeeded and the public Microsoft listing now says 1 to 9 (displaycatalog en-US, de-DE, fr-FR, ja-JP, last modified 2026-12-26T20:43Z). App Store public lookup: 1.149.1, 7 iPhone and 7 iPad shots. Play tracks not read.*

*Plan-cleanup check 2026-12-25: verdict **keep open**, own work left = B1, B2, B3 (iPad 13 shot 6 and captions), B4 (iOS simulator), B6, and merging dino-marketing PR 8. Live reads: PR 8 OPEN and now **conflicts with `main`** (`git merge-tree`: 140 `phone-captioned` files from PR 12 and 6 `iphone-duo-outer` files from PR 11; keep `main`'s copy of both). App Store Connect GET: newest version 1.149.1 READY_FOR_DISTRIBUTION, no editable version, all 10 review submissions COMPLETE (supersedes "live is 1.140.4" under B6); public lookup: 1.149.1, 7 iPhone and 7 iPad shots, text says 1 to 9. Microsoft public listing still says 3 to 9. The iPad 13 files in dino-marketing date from 2026-12-20. No commit since 2026-12-22 touched `sonos-link-screen.yaml` or `SonosLinkPage.xaml.cs`. The Duo set, its shot 6 and its video are Slice 444's work, so this slice carries no Duo run. Play tracks not read.*

*Plan-cleanup check 2026-12-23 21:10: verdict **keep open**, own work left = B1 (iPad 13; Duo hook line), B2 (iPad 13), B3 (iPad 13), B4 (iOS simulator), B6, and merging dino-marketing PR 8 (still OPEN). Live reads: App Store Connect GET: 1.149.1 READY_FOR_SALE (1.137.3 and 1.140.4 too), every review submission COMPLETE, no editable version, `kidsAgeBand` FIVE_AND_UNDER. **The live en-US shot 6 of 1.149.1 still says "For ages 3 to 9. No ads." and shows the "Unlocked" countdown, on iPhone 6.9 and iPad 13** (both images viewed). The public Microsoft listing still says "3 to 9" (displaycatalog, 2026-12-23); the public Play text says "1 TO 9". The owner's read of the store text is not a step: `CLAUDE.md:49` says listing text is "never shown to the user for a yes, 2026-11-15". The store-screenshots run ids below can no longer be read (`gh run view 50968862158` gives HTTP 404). Play tracks not read.*

**Status:** built and done (2027-01-02); B6's Google Play half is done, and the App Store pictures went with Slice 732's send and were submitted for review on 2027-01-02 ("submit it to the App Store" (owner, 2027-01-02, twice)); reading the public page once 1.152.13 is released is a *Watch* line. Reopened 2026-12-21; owner that day: "all 4 should be reopened. add a sub part for actually running them, and getting the results".

resume: nothing is left to build or send. The public App Store read after release is a *Watch* line.

*Built: items 1-6 and 8a-8b 2026-12-05, merged as PR #1536 (b637acfc); item 7b (the Debug hook hiding the grown-ups countdown) 2026-12-10, merged as PR #1809 (adb48839c). Part B (B1-B5) merged as PR #2607 (46edf4b04, 2026-12-26), released by the pipeline that day (batched release at 4db4d79f0); dino-marketing PR 8 merged 2026-12-27 (e448227a); left: B6, the screenshot push on the owner's ask. Earlier text of this line: reviewed high + medium, suite passed (Dino 5460/5462, Shared 1809, worker 739; `reviews/s504-suite.md`), not yet verified on a device or in any store. **Priority: first** (owner, 2026-12-05: "plan it as priority but dont do it"). Take it before every other planned Dino slice.*

*Plan-cleanup check 2026-12-05 (night end): verdict **keep open**, own work left = item 7b only. Live reads: PR #1536 MERGED 2026-12-05T15:30Z; App Store Connect API: 1.137.2 REJECTED, review submission 2026-12-03 UNRESOLVED_ISSUES, nothing in review, `kidsAgeBand` still null on both app infos (Made for Kids not set); `git grep LockChip origin/main -- src/Dino` finds only the `UnlockChip` class, no Debug hook to hide the countdown (7b not built). Item 8 (store writes, resubmit) moved to *Outstanding work* as an owner-ask step, and the three follow-up nits moved to a proposed new slice "Dino: Slice 504 review nits"; neither holds this slice.*

*Plan-cleanup check 2026-12-08: verdict **keep open**, own work left = item 7b only (shot 6 without the countdown). Live reads: App Store Connect GET: 1.137.3 WAITING_FOR_REVIEW, review submission b4e2d2c3 WAITING_FOR_REVIEW since 2026-12-05T22:00Z, 86dc1e04 COMPLETE (supersedes the 2026-12-05 line above: "1.137.2 REJECTED, nothing in review" is now item 8a); `git grep LockChip origin/main -- src/Dino` finds only `UnlockChip` (`LockBar.cs:61`), no hook hiding the countdown (7b not built). Items 8c (Microsoft certification) and 8d (owner steps) are an outside wait and owner steps: moved out 2026-12-08 to a Watch line and Outstanding work lines, they no longer hold the slice.*

*Plan-cleanup check 2026-12-09: verdict **keep open**, own work left = item 7b only. Live reads (App Store Connect GET 2026-12-09 08:24Z): version 1.137.3 is **REJECTED** and review submission b4e2d2c3 is UNRESOLVED_ISSUES (submitted 2026-12-05T22:00Z; supersedes the 2026-12-08 "WAITING_FOR_REVIEW" line and the "iOS resubmitted, WAITING_FOR_REVIEW" open line below); production is still 1.136.5 READY_FOR_SALE. The rejection reason is in the Resolution Center only (no API field), so it is not read here. Following up on it is not this slice's work: moved out to the proposed new slice "Dino: Apple rejected 1.137.3, read why and fix". `git grep` for a LockChip-hiding hook in `src/Dino` finds only the `AutomationId = "LockChip"` at `LockBar.cs:61` (7b not built). Item 8c Microsoft stays a Watch line (no tool reads Partner Center certification). Owner steps 8d: `user-says` finds no report of either, they stay in Outstanding work.*

*Plan-cleanup check 2026-12-09 (22:12 run): verdict **keep open**, own work left = item 7b only. Live reads: `git grep LockChip origin/main -- src/Dino` still finds only the `LockBar.cs` id (no hook hiding the countdown), so 7b is not built; Slice 549 exists on `origin/main` for the 1.137.3 rejection (planned); plan.md shows Microsoft certification 1152921505702640925 Published (read 2026-12-09) and the open draft is not API-readable, so 8c stays an owner-ask line; `user-says` finds no owner report of the 8d steps or the privacy line; `site/dino/privacy.html` has no Kids-category sentence yet. The *Screenshots* Outstanding line is this slice's own 7b.*

**Touches:** `src/Dino/DinoReader.Core/StoreFilter.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreFilterTests.cs` (under 20 lines), `worker/sonos.ts` (under 20 lines), `worker/sonos-labels.ts` (under 20 lines), `worker/sonos.test.mjs` (under 20 lines), `worker/sonos-shelves.test.mjs` (under 20 lines), `worker/catalogue.test.mjs` (under 20 lines), `worker/entitlements.test.mjs` (under 20 lines), `site/dino/index.html` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `docs/store-listings/dino/` (whole folder: the listing text of every language), `docs/store-listings/screenshots/captions.json` (under 20 lines), `docs/store-listings/screenshots/dino/` (whole folder: the retaken screenshots), `tools/emulator/test-store-captions.ps1` (under 20 lines), `.maestro/dino/needs-file/store-shot-phone.yaml` (under 20 lines), `.claude/agents/dino-story-writer.md` (under 20 lines), `.claude/agents/dino-story-reviewer.md` (under 20 lines), `.claude/skills/create-dino-story/SKILL.md` (under 20 lines), `.claude/skills/create-dino-story/prompts.md` (under 20 lines), `.claude/skills/dino-storytelling/SKILL.md` (under 20 lines), `.claude/skills/store-listing/SKILL.md` (under 20 lines), `tools/dino/promo/linkedin/b-bedtime/POST.md` (under 20 lines), `docs/plan/slices/283-dino-sonos-music-service.md` (under 20 lines), `docs/plan/slices/437-dino-sonos-browse-shelves.md` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs` (under 20 lines), `.maestro/dino/store-age-chips.yaml` (under 20 lines), `.maestro/dino/store-age-chips-all-taps.yaml` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines) (widened by the coordinator after the 2026-12-05 premise check: chip keys Store_AgeUpTo5/Store_Age6To8 change text, Store_Age9To12 is dropped in the 15 resx and `AppResources.cs` (under 20 lines); `worker/sonos-labels.ts` (under 20 lines) Shelf.Ages35 and ages(3, 5) are renamed), `.maestro/dino/store-shot-phone.yaml` (under 20 lines), `.maestro/dino/store-shot-tablet.yaml` (under 20 lines), `.maestro/dino/store-shot-ios-6-ages.yaml` (under 20 lines), `.maestro/dino/store-shot-ios-duo-6-ages.yaml` (under 20 lines), `tools/emulator/store-screenshots.ps1` (under 20 lines), `tools/emulator/store-size-check.ps1` (under 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `docs/store-listings/screenshots/dino/` (whole folder: the retaken screenshots) (Part B retakes), `src/Shared/Sirous.Reading.Mobile.Shared/Testing/TestHooks.Dino.plist` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (under 20 lines), `tests/Dino/DinoReader.Tests/IosTestHookSchemeTests.cs` (new) (over 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (new) (over 20 lines), `.claude/test-map.json` (under 20 lines) (Part B4, 2026-12-26), `.github/scripts/ios-sim-store-shots.sh` (under 20 lines), `.github/scripts/ios-sim-store-shots-landscape.test.mjs` (new) (over 20 lines) (iPad 13 shot turning, 2026-12-26), `.github/scripts/test-map.mjs` (over 20 lines) (copy of the owner's newer original, 2026-12-26)

## Why

Apple rejected Dino iOS 1.137.2 on 2026-12-04 (submission `86dc1e04-fbc5-4db2-b774-89ba0823f880`, reviewed on an iPad Air 11-inch M3) under **Guideline 2.3.8 Accurate Metadata**: the App Store name "Dino: Kids Books & Stories" says "Kids", but the app was not in the Kids category. Apple's fix: remove such terms from the name, subtitle, icon and screenshots, or select "Made for Kids". The same name was already live and approved with 1.136.0 and 1.136.5 (App Store Connect API read 2026-12-05: the READY_FOR_SALE app info has en-US name "Dino: Kids Books & Stories"), so a new reviewer applied the rule this time; 1.137.2 only changed the icon (owner, 2026-12-05).

The owner then decided Dino is for children aged **1 to 9** (was 3 to 9) and agreed to every recommended answer (owner, 2026-12-05, "agree to all"):

## Decisions (owner, 2026-12-05)

1. **Apple Kids category ON** ("Made for Kids"), age band **"5 and under"** (Apple offers one band only: 5 and under, 6-8, 9-11). The name "Dino: Kids Books & Stories" stays. This replaces the 2026-11-09 "Kids Category: off for now" (Slice 291, `docs/store-listings/dino/appstore.md:70`). Apple's guideline 1.3: the rules keep applying "in subsequent updates, even if you decide to deselect the category"; no links out or purchases outside a parental gate; no personal or device data to third parties; no third-party analytics or ads.
2. **Book shelves become "1-5" and "6-9"** (were 3-5 and 6-8). Every book stays on the shelf it is on now; book ranges in `book.json` are not changed. Sonos shows the same shelves.
3. **Story-writing rules unchanged.** Only the named age becomes 1 to 9 (writer, reviewer, storytelling and create-dino-story files, and the picture prompt). No board-book style.
4. **Store text and screenshots say 1 to 9** in every language on Google Play, the App Store and the Microsoft Store, and the screenshot caption "For ages 3 to 9" changes. iOS goes back to review together with the App Store changes. Before each store write, read whether something is already in review there and say if the write would replace it. The store writes themselves still go only on the owner's own message in that turn (`home/rules/store-publishing.md`): the slice prepares everything and stops at the push with the console links.

## Facts checked on origin/main (2026-12-05, ground-in-code)

- No in-app string states 3-9; the store shows each book's own range (`StorePage.xaml.cs:301`, `AgesOf`). Bands are `StoreAgeBand` `UpTo5`, `From6To8`, `From9To12` (`src/Dino/DinoReader.Core/StoreFilter.cs:4-10`); `EveryBookJsonRange_FitsExactlyOneBand` enforces 3-5 / 6-8 (`src/Dino/DinoReader.App/CLAUDE.md:122`).
- Sonos builds "Ages 3–5" from the per-book range (`worker/sonos.ts:264`, `worker/sonos-labels.ts:110`).
- Third-party SDKs: only Play App Update and Play Billing (`DinoReader.App.csproj:173,175`); crash reports and usage counts are our own Worker. Purchases sit behind `GrownUpGate` (Slice 346). Not traced call by call: the Launcher calls in `AndroidPurchases.cs:114,116`, `IosPurchases.cs:122,203`, `WindowsPurchases.cs:79,223`, `StorePage.xaml.cs:599,602`, and `SonosLinkPage.xaml.cs:165` (opened from a Sonos link code, `App.xaml.cs:110-116`).
- Places that say 3-9: 8 lines in `.claude` agents and skills, the Dino store listing files (App Store, Play, Microsoft, subscriptions, about 11 language files in digits; `ja` and `ar` need a by-hand read), `captions.json:89` (screenshot 6, asserted by `tools/emulator/test-store-captions.ps1:70`), `site/dino/index.html:8,119,121`, `site/dino/privacy.html:32`, Sonos service text (Slice 283:211) and shelves (Slice 437), the LinkedIn post draft.
- Google Play target audience (read in Play Console 2026-12-21): "5 and under", "6-8" and "9-12" selected; managed publishing off; Closed testing Alpha 1.149.0 in review.

## Work

- [x] 1. **Kids-category gate audit (Android and iOS).** Trace every outbound link, purchase and store-review call a child can reach to a `GrownUpGate` check, on both platforms; the Sonos link page and the Launcher calls above first. Anything not gated gets gated in this slice (Android and iOS together). Record the list, call by call, here.
  Audit, read from the code 2026-12-05 (the gate model: `GrownUpGate` hold + sum puts `GrownUpMode` on; Store and Settings are corner tabs / `IGrownUpPage` sub-pages that exist only in grown-up mode, `GalleryPage` `ShownTab`):
  - `AndroidPurchases.cs:114,116`, `IosPurchases.cs:122,203`, `WindowsPurchases.cs:79,223` (redeem code, manage subscription): reached only through `BookPurchases.RedeemCodeAsync` / `ManageSubscriptionAsync`, called from `SettingsPage.cs:329,355` and `StorePage.xaml.cs:611,1321`: grown-up mode only. Already gated. `BuyAsync` is called from `StorePage` only.
  - `StorePage.xaml.cs:598,601` (terms, privacy links): in the Store tab, grown-up mode only. Already gated.
  - `StoreUpdater` (`Platforms/*/StoreUpdater.*.cs`, Android `StartActivity` at `:112`, iOS `:15`, Windows `:25`): reached from `UpdatePage.cs:74` behind its own `_gate.RequestAsync`, and from the Settings row `UpdatePage.cs:170` (grown-up mode). Already gated.
  - `BackupPage.xaml.cs:316` and `StoryActions.cs:74` (share sheet): grown-up only (`IGrownUpPage`; `StoryActions` needs `_mode.IsGrownUp`). Already gated.
  - `SonosLinkPage.xaml.cs` `Launcher.Default.OpenAsync(callback)` (opened from a Sonos link code, `App.xaml.cs:110-116`, over whatever shows, so a child can reach it): NOT gated before. Now `OpenSonosAsync` (called from `HandBackAsync`) asks `GrownUpGate` unless `GrownUpMode.IsGrownUp`; a refused gate leaves the app open (the home stays linked) with Debug log `sonos not opened: grown-up gate not passed`, keeps the callback and sets the button to "Try again": the next Connect press re-runs only the gate and the opening, never the used-up link code. `Connect` itself is not gated (it only sends the code and language to our Worker; `.maestro/dino/sonos-link-screen.yaml`, outside Touches, taps Connect from kids' mode and still reaches its 404 line before the hand-back). iOS and Android share this page.
  - No other `Launcher`, `Browser`, `Email` or `mailto:` call exists in `src/Dino/DinoReader.App` outside `Testing/`.
- [x] 2. **Shelves 1-5 and 6-9 (Android, iOS and Windows share `DinoReader.Core`).** `StoreAgeBand` becomes up-to-5 (chip "1–5") and 6-to-9 (chip "6–9"); drop `From9To12` (no book uses it). `EveryBookJsonRange_FitsExactlyOneBand` and `StoreFilterTests` follow; the `src/Dino/DinoReader.App/CLAUDE.md:122` rule says `1-5` or `6-9`. Chip label strings in all languages.
- [x] 3. **Sonos shelves** "Ages 1–5" and "Ages 6–9" in `worker/sonos.ts` / `sonos-labels.ts` and their tests; Slice 437's and 283's text updated; the Sonos service description says 1 to 9 (a portal edit goes to *Outstanding work* with its link if no API).
- [x] 4. **Writing guidance and picture prompt**: 3-9 becomes 1-9 in the 8 `.claude` lines listed above; rules unchanged.
- [x] 5. **Site**: `site/dino/index.html` (meta and the "For ages" line) and `site/dino/privacy.html:32`, plus a short Kids-category line in the privacy page if Apple's rules need one (no third-party data; check the wording against 5.1.4).
- [x] 6. (built in the repo as a draft; no store write) **Store text in the repo** through the `store-listing` agent (draft mode): every Dino listing file and language, subscriptions included, 3 to 9 becomes 1 to 9; `appstore.md` declarations: Kids Category ON, band 5 and under, `isOrEverWasMadeForKids` true. The `store-listing` skill's lines 66 and 128 follow.
- [x] 7. **Screenshots**: caption 6 "For ages 1 to 9. No ads." in `captions.json` (all languages) and `test-store-captions.ps1`; re-render the captioned sets by the existing scripted flow and check them (media check). Re-rendered 2026-12-05 (phone, iphone-6.9, ipad-13; 15 languages; store-size-check 45/45 and test-store-captions passed); only en is tracked in the repo, the other languages regenerate with tools/emulator/store-captions.ps1. Raw shot 6 shows the grown-ups corner's "Unlocked · NNNs" countdown chip: see 7b.
- [x] 7b (hook and flows built 2026-12-10; the retake below is still open and is item 7c). Built: Debug hook `lock-countdown mode=hide|show` (`Testing/CountdownHidePlan.cs`, `DinoTestCommands.cs`, read by `UnlockChip.SetSeconds` in `LockBar.cs` under `#if DEBUG`; the chip keeps its icon and id `LockChip` and shows no words; log `HOOK lock-countdown ok hide`; unit tests `CountdownHidePlanTests`); `store-shot-phone.yaml`, `store-shot-tablet.yaml`, `store-shot-ios-6-ages.yaml` and `store-shot-ios-duo-6-ages.yaml` call it before `enter-grown-up`. Original text: Shot 6 without the "Unlocked · NNNs" countdown (phone, iphone-6.9, ipad-13), before item 8 uploads them. The chip is the real grown-ups corner UI (`LockBar.cs`, id `LockChip`; the flows wait for it) and no Debug hook hides it; the seconds also differ per file (592/556/562). Decided (coordinator, 2026-12-05: a live countdown in a store picture looks like a glitch and differs per device): add a Debug-only test hook that hides the `LockChip` countdown text for store shots (Android and iOS alike), point the shot 6 flows at it, and retake with `tools/emulator/store-screenshots.ps1` (phone, tablet; the iOS shots need the CI/Mac path, `store-shot-ios-6-ages.yaml`) and `store-captions.ps1`.
- 7c. (moved to *Not yet verified*; no checkbox, does not hold this slice) The retake of shot 6 with the hook.
- [x] 8. (own work done 2026-12-05: 8a and 8b pushed and read back; 8c and 8d moved out 2026-12-08) **Prepare the store writes and stop**: read live state (App Store version 1.137.2 REJECTED and anything in review; Play's pending edit or review; Microsoft submission in certification), then tell the owner in one line per store what would be sent and what it would replace, with the deep links: App Store age rating with "Made for Kids" / "5 and under", App Store text in 16 locales, Play text and target audience, Microsoft text, screenshots. On the owner's go that turn: push through the `store-listing` agent, read back, then resubmit 1.137.2 for App Review (new `reviewSubmissions`, add the version, `submitted: true`) and reply on the rejection thread that the app is now in the Kids category. If 1.137.2's screenshots are locked, the new screenshots go with the next version (*Outstanding work* line).
  - [x] 8a. App Store, done on the owner's "go" (2026-12-05 ~21:30Z): age rating `kidsAgeBand` FIVE_AND_UNDER (Made for Kids); the 1-to-9 promo text and description in all 16 locales, read back equal; version 1.137.2 renamed 1.137.3 with build 20261205.204816 attached; review submission b4e2d2c3-c545-48c5-850a-01fbf1143bf5 submitted 22:00:42Z, version WAITING_FOR_REVIEW; the old rejected submission 86dc1e04 is now COMPLETE.
  - [x] 8b. Google Play, done on the same go: edit committed with ERROR_IF_IN_REVIEW (nothing was in review; production is 1.136.0), full description pushed to all 17 locales, read back 17/17 equal. The 11 repo listing files under `docs/store-listings/dino/` still said "3 TO 9"; fixed in this branch (`fix/s504-listing-ages`).
  - moved out: 8c. (MOVED OUT 2026-12-08 to a Watch line; does not hold this slice) Microsoft: not written. Draft 1152921505702585470 is in Certification and a write would replace it. *Watch:* once that certification ends, push the 1-to-9 text to Partner Center (only on the owner's own message that turn).
  - moved out: 8d. (MOVED OUT 2026-12-08 to Outstanding work; does not hold this slice) Owner steps (below, *Not yet verified*): the reply on the rejection thread and the Play target audience; the API has no endpoint for either. Play target audience done: read in Play Console 2026-12-21, "5 and under", "6-8" and "9-12" were already selected; nothing changed, saved or sent.
  - Screenshots were not pushed; they await the shot 6 retake (item 7c, in *Not yet verified*).
  - Note: `docs/store-listings/dino/de.md`'s App Store description says "Dino Book Reader" while the live listing says "Dino"; not pushed, follow-up. All non-English store text is machine-written, no native read.

## Part B. Run it and get the results (added 2026-12-21; the slice is done only when the retaken screenshots are checked and pushed)

Items 8c (Microsoft text, a Watch line) and 8d (the rejection-thread reply, owner step; the Play target audience is done, 2026-12-21) stay as they are in plan.md.

- [x] B1. Run the four flows that call `lock-countdown mode=hide`: `store-shot-phone` and `store-shot-tablet` through `tools/emulator/store-screenshots.ps1` (Android emulator or the S21), `store-shot-ios-6-ages` and `store-shot-ios-duo-6-ages` on macOS CI (`gh workflow run dinoreader-ios-sim.yml` for the iPhone 6.9" and iPad 13" shot 6, and `-f duo_store_shots=true` for Duo). **Verify:** each run's id and conclusion, the four shot 6 PNGs listed with sizes, and the log line `HOOK lock-countdown ok hide` quoted from each run.
- [x] B2. Retake shot 6 for phone, tablet, iphone-6.9 and ipad-13 and look at each PNG. **Verify:** every file viewed; no "Unlocked" seconds anywhere in it (one line per file in this slice).
- [x] B3. Re-render the captioned sets with the caption "For ages 1 to 9. No ads.": `store-captions.ps1` for phone, iphone-6.9 and ipad-13 in all 15 languages, then the media check. **Verify:** `store-size-check.ps1` and `test-store-captions.ps1` print their pass counts (quote them) with 0 failures, and a contact sheet of shot 6 in 3 languages was viewed.
- [x] B4. Sonos link page gate on the S21 and the iOS simulator flow: refused gate, then "Try again", then the passing case. **Verify:** the device-test table with pass/fail per case and the logcat or flow log lines.
- [x] B5. (superseded by Slice 648 part D, commit 7502945f3; counts 13 + 9 + 1 = 23 equal the catalogue, see *Part B results*; 2026-12-23) Store tab chips "1-5" and "6-9" with every book on its shelf. **Verify:** a screenshot of each chip's shelf, the book counts per chip written here (their sum equals the store book count read from the catalogue).
- [x] B6. Push the retaken screenshots to the stores. Prepare fully and **stop before the write**: tell the owner in one line what would be sent, to which store and track (App Store iPhone 6.9" and iPad 13" sets, Google Play phone and tablet), what is already in review there, with the App Store Connect and Play Console deep links; the push through the `store-listing` agent happens only when the owner's own message that turn asks for it (`home/rules/store-publishing.md`). **Verify:** after the go, a read-back per store lists the new files' names and counts, written here.
  - 2026-12-31, **Google Play done** (sent 02:26Z, Slice 732; read back by the 2026-12-31 plan cleanup): 24 locales x 7 phone, 7 seven-inch, 7 ten-inch; phone files per language `store-dino-phone-{1-picture,2-voices,3-record,4-language,4-language-ja,5-shelf,6-ages}.png`, both tablet slots `store-dino-tablet-*` (the same seven names, `tablet-framed`). **App Store:** sent with Slice 732.
  - 2027-01-02: App Store pictures sent by Slice 732 item 4 and 1.152.13 submitted for review on the owner's ask, "submit it to the App Store" (owner, 2027-01-02, twice): run [53283840081](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53283840081) (10:20 UTC); read back at 10:21 `WAITING_FOR_REVIEW`, release after approval on. Not ticked until the public page is read.
  - 2027-01-02 plan cleanup, **App Store read-back** (GET only, replaces "not ticked until the public page is read"): version 1.152.13 has 23 locales, each with 7 `APP_IPHONE_67` and 7 `APP_IPAD_PRO_3GEN_129` screenshots (some also hold 10 Duo, Slice 444's). en-US names: `store-dino-iphone-6.9-{1-picture,2-voices,3-record,4-language,4-language-ja,5-shelf,6-ages}.png` and the same seven as `store-dino-ipad-13-*`; both `6-ages` checksums equal dino-marketing f92ffbd `captioned/en` (682453f5, 83bf582d). Ticked.

### Part B results (2026-12-22)

*Changed while building (commit efe1eb264):* the full-shelf test hook now records the shelf books as bought (Slice 666 hides unbought books, so the shot showed 4); `.github/scripts/ios-sim-boot.sh` falls back to other iOS runtimes for iPhone Duo (test `.github/scripts/ios-sim-boot.test.mjs`). `node .github/scripts/test-map.mjs run` exit 0 at 1934ba90a.

**B1 and B2, shot 6 (not met: iPad 13 not retaken).**

- Phone (S21, `store-shot-phone`): PASS, log `HOOK lock-countdown ok hide`; 1080x1823, 1972581 B, no "Unlocked" seconds.
- Tablet (S21, `store-shot-tablet`): PASS, log `HOOK lock-countdown ok hide`; 1440x2672, 3413908 B, no "Unlocked" seconds.
- iPhone 6.9 (`store-screenshots.yml` run 50968855397): success, 7 shots, the HOOK line; shot 6 1320x2868, 3676047 B, viewed: no "Unlocked" seconds.
- iPad 13 (run 50968862158): failed twice with 5 of 7 shots, the first time because shots 3 and 6 came out portrait ("not turned"). Rerun attempt 4: `StoryTile` not visible after 60 s in `store-shot-ios-shelfprep.yaml`, then the iOS driver not ready (likely a slow runner). Shot 6 NOT retaken; the old one still shows the countdown. Log: `D:/ReadTheStupidText-worktrees/reviews/s504-ipad13-run50968862158-attempt4.log`.
- iPhone Duo (run 50968868672): 6 shots OK (outer shot 6 1398x2034, 2077732 B); the video step failed with `RECORDING_FAILED exit_code=22`; the Duo log prints no hook lines.
- The screenshots are in the private repo `elinsoft-ltd/dino-marketing`, https://github.com/elinsoft-ltd/dino-marketing/pull/8 (not merged on 2026-12-22: its merge gate needed closing lines for a review finding about the missing iPad shot; merged 2026-12-27).

**B3, captions (not met: iPad 13 not redone).** Phone and iPhone 6.9 captions 20 of 20 languages; `store-size-check.ps1` 140 files ok, 20 folders, 0 failed each; `test-store-captions.ps1` all passed (it prints no count); en, de and fa sheets viewed. `tablet-framed` re-rendered.

**B4, Sonos link gate (not met: the iOS flow failed).**

| Case | Where | Result |
|---|---|---|
| Link screen | S21 | PASS (`sonos-link-screen`, 32.0 s; `[SonosLink] expired`) |
| Refused gate | S21, store app 1.147.0 (not Debug) | PASS (`page shown SonosLinkPage`) |
| "Try again", then pass | S21, same app | PASS (`page popped SonosLinkPage`) |
| Link screen | iOS simulator, run 50943218129 | not run, no runner |
| Link screen | iOS simulator, run 50994219695 | FAIL: `openLink dinoreader://sonos-link` gave `LSApplicationWorkspaceErrorDomain` 115, the link screen was never reached |

The iOS flow has no refused or "Try again" steps. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s504-b4b5/`. Side effects: Dino is now linked to the owner's Sonos household; the gate test used the store app, which could count in production usage; answer (read from `dino_usage` 2026-12-24, Slice 718): for the test window 2026-12-22 01:09-01:20Z no Android 1.147.0 screen, tap or read row arrived; one `sonos_link confirm_ok` row (01:17:49Z) and 24 Sonos rows without a version (`sonos_link`, `sonos_fault`, 01:16:44-01:18:58Z) did and are likely the test's, though the owner's own tap cannot be ruled out because the rows carry no phone model; the phone scripts already refuse the store package (`Assert-DevPackage`), Debug builds never report, and the `no-usage` marker file silences a Release build, so the rule is: device checks drive only `uk.sirous.dinoreader.dbg`, and a check that can only run on the store app writes the `no-usage` marker for that package first; one blind retry tap landed where "Remove from Sonos" sits (still connected); the agent force-stopped the Sonos app once.

**B5 (superseded, not ticked as written).** The "1-5" and "6-9" chips no longer exist: Slice 648 part D (commit 7502945f3) made the AGE filter 2-5, 3-5, 6-8, 6-9, 8-10. Counts: 2-5 and 3-5 together 13, 6-8 and 6-9 together 9, 8-10 1 (Ali Baba, outside the 1 to 9 claim); total 23, equal to `catalogue.json`. Screenshots and lists are in `D:/ReadTheStupidText-worktrees/reviews/s504-b4b5/`.

**B6 (nothing pushed).** App Store live is 1.140.4 (2026-12-17) with 7 iPhone and 7 iPad shots (public lookup). The review or draft state and the Play tracks were NOT read (the store guard denied it). Would be sent: the iPhone 6.9 captioned set (the live version's screenshots are locked, so it goes with the next version unless an editable one exists) and Play `phone-captioned` and `tablet-framed`/`tablet` (a Play commit also sends every pending change to review). iPad 13 is not ready.

**Open items found in the run**

- [x] iOS: fix the Sonos link flow (error 115 on `openLink`): the Debug plist now declares `dinoreader` too (`IosTestHookSchemeTests`); `ios-sonos-gate.yaml` passed on the iOS simulator 2026-12-26.
- Moved out 2026-12-23 to *Outstanding work* (Sonos linking is Slice 479's subject): after the first gate pass Sonos said Dino "wasn't added. Something went wrong" while the service page showed connected (cause unknown).
- Moved out 2026-12-23 to *Outstanding work*: a Debug sideload's Store showed "Prices couldn't load" (not traced).
  - 2026-12-25, plan cleanup: dropped from *Outstanding work* as likely expected, not a bug. Debug installs on the S21 use the package `uk.sirous.dinoreader.dbg` (`tools/phone/common.ps1` line 272), which has no store products, and the Store then shows Slice 647's "Prices couldn't load" message (also noted in Slice 698's review: "shows on the dev app (no store products; not checked)"). No logcat was read for the 2026-12-22 sideload.
- Moved out 2026-12-23 to Slice 714 (store-shot layout defects): Duo shots, titles truncated and menu dots overlapping the covers.
- Moved out 2026-12-23 to Slice 714: captioned phone shot 6, the top of the Dino icon is clipped by the caption band.
- Moved out 2026-12-23 to Slice 444 (its B-part already tracks it): the Duo video step `RECORDING_FAILED exit_code=22`.

### Part B results (2026-12-26)

The Duo set, its shot 6 and its video are Slice 444's work, so B1 and B2 cover phone, tablet, iPhone 6.9 and iPad 13 here.

**B1 (met).** Phone and tablet `store-shot` flows (S21) and iPhone 6.9 run 50968855397 as recorded on 2026-12-22. iPad 13: run 51917167564 (`store-screenshots.yml`, branch feat/s504-4) success, "RESULT ipad-13: OK, all 7 shots", log `HOOK lock-countdown ok hide`; shot 6 2752x2064, 7013442 B. The run before it (51912201837, main) failed 5 of 7: since Slice 648 F2 the grown-ups' corner of a tablet has the bottom bar (`layout=grid`), which `app_laid_out_landscape` did not take for landscape; fixed in `ios-sim-store-shots.sh` with `ios-sim-store-shots-landscape.test.mjs` (4 pass, 0 fail).

**B2 (met).** Shot 6, one line per file:
- `phone` 1080x1823: viewed, no "Unlocked" seconds (2026-12-22).
- `tablet` 1440x2672: viewed, no "Unlocked" seconds (2026-12-22).
- `iphone-6.9` 1320x2868: viewed, no "Unlocked" seconds (2026-12-22).
- `ipad-13` 2752x2064: viewed, upright landscape, no countdown (the tab label "Unlocked" only) (2026-12-26). The other 6 iPad shots viewed too.

**B3 (met).** `store-captions.ps1` iPad 13: 20 of 20 languages (phone and iPhone 6.9: 20 of 20 on 2026-12-22). `store-size-check.ps1 -Target appstore-ipad-13` on the 20 folders: 0 failed (phone and iPhone 6.9 on 2026-12-22: "140 files ok, 20 folders, 0 failed each"); `test-store-captions.ps1`: "all passed" (it prints no count). Contact sheets en, de, fa viewed. Pictures: https://github.com/elinsoft-ltd/dino-marketing/pull/8.

**B4 (met).**

| Case | S21 (2026-12-22) | iOS simulator (2026-12-26, run 51918193936) | Log line (iOS) |
|---|---|---|---|
| Link screen | PASS | PASS (`sonos-link-screen`, 275 s) | `[SonosLink]` |
| Refused gate | PASS | PASS (`ios-sonos-gate`, 124 s) | `sonos not opened: grown-up gate not passed` |
| "Try again" | PASS | PASS | `sonos not opened: grown-up gate not passed`, then the second Connect |
| Pass | PASS | PASS (gate passed by the unlock hook; the 3 s hold is not driven) | `test hand-back`, `sonos opened` |

The same link-screen flow on `main` before the fix failed (105 s). On iOS the hand-back is the Debug hook `sonos-hand-back` (no real Sonos link); Android has no handler for its callback and no flow uses it there.

**B6 (nothing pushed).** Would be sent: the iPhone 6.9 and iPad 13 captioned sets to App Store Connect and `phone-captioned` and `tablet-framed` to Google Play. App Store read 2026-12-26 (public lookup): 1.149.1 live with 7 iPhone and 7 iPad shots; the 2026-12-25 read showed no editable version and every review submission COMPLETE, so screenshots go with a next version. A Play commit also sends every pending change to review; what is in review there was not read (the Console page did not render, 2026-12-26).

Findings seen, not fixed (moved out 2026-12-26 to *Outstanding work*, not this slice's work): the Japanese text card in iPad shot `4-language-ja` cuts off its last line; all 7 iPad shots show the iPadOS window resize corner bottom right.

### Part B results (2026-12-27)

**dino-marketing PR 8 merged:** https://github.com/elinsoft-ltd/dino-marketing/pull/8, merge commit e448227a, branch commit e7584517. The merge gate did not refuse this time (on 2026-12-26 it had refused the old pictures; ClaudeSkills Slice 605 item 3).

**Captions redrawn:** marketing `main` was merged in (exactly 12 conflicts, all `en` captioned pictures), then the iPhone 6.9 and iPad 13 captioned pictures were drawn again in all 22 languages from the raws with the current `store-captions.ps1`: 154 + 154 pictures. `store-size-check` 44 folders, 0 failed; both self-tests passed. Captions were looked at in all 22 languages in both forms: shot 4 says 22, shot 6 says ages 1 to 9, no countdown. `phone-captioned` and the `iphone-duo` folders were left as on `main`.

The tracked contact sheets folder `sheets/` in dino-marketing was not regenerated, so its iPhone and iPad sheets do not show the redrawn pictures.

Nothing was sent to any store; B6 is not done. No analytics events (nothing a user sees in the app changes).

## Built notes (2026-12-05)

- Decision (coordinator): the Sonos shelf id `age-3-5` and the constant `Shelf.Ages35` stay (saved Sonos favourites); only the shelf title is "Ages 1–5" (`worker/sonos-labels.ts`). Book subtitles still show each book's own range.
- Not yet verified [owner]: a Kids-category sentence on `site/dino/privacy.html` (the slice says "if Apple's rules need one", 5.1.4 not checked); the Sonos portal service description (1 to 9, no API found); the `ja`, `ar` and `fa` store text read; the gate on the Sonos hand-back on a device; item 8 store writes.

## Verification

- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` (StoreFilter and band tests), `node --test worker/` Sonos tests.
- Device: Store tab on Android (S21) and iOS (CI simulator flow) shows chips "1–5" and "6–9" and every book on its shelf; the gate audit's links each ask for the grown-up gate.
- Live read-back after the owner's go: App Store Connect age rating declaration shows Made for Kids, band 5 and under; listing text 1 to 9 in every locale on all three stores; the review submission is WAITING_FOR_REVIEW. Apple's answer is a *Watch* line, not part of this slice.
- `git grep -n -E "3 to 9|3-9|3–9" origin/main -- .claude site docs/store-listings worker src` finds only history.

*Changed while building:* the Sonos hand-back gate (item 1) keeps the callback in `_pendingCallback` after a refused gate and shows "Try again", instead of dropping it (review finding 1); `appstore.md` age-rating evidence names both gated link-outs, the update page and the Sonos hand-back (finding 3); items 1-6 ticked above.

#### From review

- Part A reviews (merged earlier): `reviews/s504-high.md` (6 findings) and `reviews/s504-medium.md` (3 findings) were read then. Both files are no longer on disk (checked 2026-12-22), so their quotes cannot be re-checked.
- High outcome: 1, 3, 5, 6 fixed; 2 and 4 are left as the lines below say.
- Medium (all nits, not fixed here, see *Follow-ups*): #1 the `Store_Age6To8` key name (same as high #4), #2 a stale Sonos callback during the gate, #3 Maestro `assertNotVisible`.

- Skipped #2 (`reviews/s504-high.md`): "The new gate on the Sonos hand-back has no automated check: .maestro/dino/sonos-link-screen.yaml stops at the 404 line, before HandBackAsync; the slice lists the gate as not yet verified." - the flow file is outside the slice's Touches and the hand-back needs a real Worker link; no test added, the gate stays under Not yet verified (device).
- Skipped #4 (`reviews/s504-high.md`): "The resource key Store_Age6To8 now holds "6–9" in all 15 resx files and maps to StoreAgeBand.From6To9; the enum member was renamed but the key was not." - caller's call: the key is internal, renaming touches 15 resx files and AppResources.cs for no user-visible gain, and the slice's Decisions keep the key.

##### Item 7b review (2026-12-10)

- High, `reviews/s504b-high.md`: #1 (CornerTabs rail tip) and #3 (volatile flag) fixed; #2, #4, #5 are nits, skipped.
- Medium, `reviews/s504b-medium.md`: #1 (flag leaking across flows) fixed by a `mode=show` step at the end of the four flows; #4 skipped because Maestro cannot read the HOOK log; #2, #3, #5 are nits, skipped.
- Suite, `reviews/s504b-suite.md`: Dino 6167 passed, 0 failed, 42 skipped; Shared 1876 passed; Android Debug build and `Build-TestPackage -App dino` ok.
- The two new `.cs` files (`CountdownHidePlan.cs`, `CountdownHidePlanTests.cs`) have LF endings while the repo's `.cs` files are CRLF; checks pass.

##### Part B review (2026-12-22)

- review read: `D:/ReadTheStupidText-worktrees/reviews/s504c-medium.md` findings 3/3 "A run can fall back to an older iOS runtime with no"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md` findings 5/5 "The header does not mention the runtime fallback"
- Suite run (`D:/ReadTheStupidText-worktrees/reviews/s504c-suite.md`): exit 0 at 1934ba90a.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s504c-medium.md`): "A run can fall back to an older iOS runtime with no" - small, not important, so listed and not fixed.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s504c-medium.md`): "nothing there redraws a shelf already on screen" - small, not important, so listed and not fixed.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s504c-medium.md`): "files (phone and tablet) are rewritten with only the keys reordered" - small, not important, so listed and not fixed.
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md`): "A run can fall back to an older iOS runtime with no" - small, not important, so listed and not fixed.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md`): "The header does not mention the runtime fallback" - small, not important, so listed and not fixed.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md`): "which from PowerShell on this PC is the WSL launcher" - small, not important, so listed and not fixed.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md`): "nothing there redraws a shelf already on screen" - small, not important, so listed and not fixed.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md`): "differ only in key order, no value changed" - small, not important, so listed and not fixed.

##### Part B review (2026-12-26)

- review read: `D:/ReadTheStupidText-worktrees/reviews/s504e-high-2.md` findings 3/3 "On Android the `sonos-hand-back` hook's callback has no handler"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s504g-medium.md` findings 1/1 "The new pattern also matches a phone held upright"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s504e-high-2.md`): "On Android the `sonos-hand-back` hook's callback has no handler" - small, not important, so listed and not fixed.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s504e-high-2.md`): "The new `sonos opened` log ignores the bool" - small, not important, so listed and not fixed.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s504e-high-2.md`): "The iOS error 115 fix is ticked done while the same line" - small; the flow has passed since (run 51918193936).
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s504g-medium.md`): "The new pattern also matches a phone held upright" - small, not reachable: `LANDSCAPE=yes` is set only for Dino on `ipad-13`.

##### Redrawn pictures review (2026-12-27)

- review read: `D:/ReadTheStupidText-worktrees/reviews/s504-dm-redraw-medium.md` findings 2/2 "the round three-dot menu buttons cover letters of book titles"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s504-dm-redraw-medium.md`): "the round three-dot menu buttons cover letters of book titles" - small, not important: an older layout, not fixed in PR 8.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s504-dm-redraw-medium.md`): "has 21 language folders and no `hi`" - small, not important: Duo is not in this change.

#### Small review findings (not fixed)

- 5 lines, moved to docs/plan/small-findings.md
- 2 lines (redrawn pictures, 2026-12-27), moved to docs/plan/small-findings.md

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s504c-medium.md` (0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s504d-medium.md` (0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s504e-high-2.md` (0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s504g-medium.md` (0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s504h-medium.md` (0 important; check pass after `main` was merged in)
- `D:/ReadTheStupidText-worktrees/reviews/s504i-medium.md` (check pass on the synced `.github/scripts/test-map.mjs`, a byte copy of the ClaudeSkills original that `test-map-copy.test.mjs` asks for)
- `D:/ReadTheStupidText-worktrees/reviews/s504-dm-redraw-medium.md` (medium, 0 important; dino-marketing PR 8, redrawn pictures; 2 small findings not fixed)
- Suite record: `D:/ReadTheStupidText-worktrees/reviews/s504c-suite.md`

#### Follow-ups (medium nits; MOVED OUT 2026-12-05 to the proposed new slice "Dino: Slice 504 review nits", no longer hold this slice)

- Rename resource key `Store_Age6To8` to `Store_Age6To9` in `AppResources.cs`, the 15 resx files and `StorePage.xaml.cs:312` (it holds "6–9" and invites a revert to 6-8; `reviews/s504-medium.md` #1).
- `SonosLinkPage.xaml.cs:52,180`: a new link code arriving while the gate is open clears `_pendingCallback` and sets `_done` false, so the old gate can open a stale callback against the new `_code`. Unlikely; keep the callback in a local until the gate result is known (`reviews/s504-medium.md` #2).
- `.maestro/dino/store-age-chips.yaml:37-38`: `assertNotVisible` "9–12" and "5 & under" can never fail now those labels exist nowhere; drop them, the `bands=2` expect-log covers it (`reviews/s504-medium.md` #3).

#### Open lines

- Store pushes: App Store text and Play text done 2026-12-05 (item 8a, 8b). Not done: Microsoft text (8c, Watch below) and screenshots. Play target audience done: read in Play Console 2026-12-21, "5 and under", "6-8" and "9-12" were already selected; nothing changed, saved or sent.
- Apple "Made for Kids" and band "5 and under": set (8a). The reply on the rejection thread is an owner step (below).
- iOS resubmitted as 1.137.3 (8a); Apple REJECTED it (read 2026-12-09, submission b4e2d2c3 UNRESOLVED_ISSUES); follow-up moved to a proposed new slice, see the 2026-12-09 note.
- Screenshots with the new caption "For ages 1 to 9. No ads.": re-rendered for phone, iPhone 6.9 and iPad 13 (2026-12-26), iPhone 6.9 and iPad 13 redrawn again in 22 languages (2026-12-27); not pushed (B6).
- Sonos link page gate: passed on the S21 and on the iOS simulator (B4).

#### Not yet verified

*2026-12-23: the lines below that are settled or moved: (a) the rejection-thread reply is obsolete (1.137.3 and later versions are READY_FOR_SALE, submission 86dc1e04 and b4e2d2c3 COMPLETE); the privacy Kids-category sentence was built by Slice 573 item 1; the `ja`, `ar`, `fa` hand read is not an owner step (`CLAUDE.md:49`); "Microsoft not written" still holds (public listing says 3 to 9); "WAITING_FOR_REVIEW" is history; the Duo video step is Slice 444's.*

- The shot 6 retake, the four flows, the caption re-render, the Sonos gate and the Store chips moved into Part B (2026-12-21), items B1-B6.

- (obsolete 2026-12-31: Play was sent) [chrome] What is in review on the Play tracks before the screenshot push: https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/publishing
- (answered 2026-12-31, "504: yes!"; the App Store send was Slice 732's, submitted 2027-01-02) [owner] **You:** Say when to push the Dino screenshots to the stores (dino-marketing PR 8 merged 2026-12-27) | https://appstoreconnect.apple.com/apps/6825053435/distribution and https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/publishing
- (obsolete 2026-12-31: Slice 766 removed and re-added Dino in that household on purpose, 2026-12-30) [owner] **You:** check or remove the Dino link in your Sonos household (Sonos app on the phone).
- [owner] Kids-category sentence on `site/dino/privacy.html` (5.1.4 wording not checked); `ja`, `ar`, `fa` store text read by hand.
- [owner] Store writes and live read-back (item 8): App Store and Google Play text read back equal (8a, 8b); Apple's review answer is open (WAITING_FOR_REVIEW); Microsoft not written (8c).
- [owner] (a) Reply on the rejection thread https://appstoreconnect.apple.com/apps/6825053435/distribution/reviewsubmissions/details/86dc1e04-fbc5-4db2-b774-89ba0823f880 saying: Kids category, age band 5 and under, and 1.137.3 adds the parental gates (the API has no endpoint). Goes to `docs/plan/unverified.md` as a `**You:**` line in the index pass.
- (b) Play Console App content > Target audience (no Publisher API endpoint), done: read in Play Console 2026-12-21, "5 and under", "6-8" and "9-12" were already selected; nothing changed, saved or sent (Claude in the owner's Chrome, at the owner's request).
- [owner] `de.md` App Store description says "Dino Book Reader", live says "Dino"; all non-English store text is machine-written with no native read.

- Done 2026-12-06: the Sonos portal Service Summary (en-US, Localization Resources of the sandbox integration "Dino Book Reader") now reads "Gentle picture-book stories for children aged 1 to 9, read aloud with a voice for every character." and saved; the Service Description and Promo name no ages (Claude in the owner's Chrome).

#### Watch

- Microsoft draft 1152921505702585470 is in Certification: once it ends, push the 1-to-9 text to Partner Center (item 8c). *Replaced 2026-12-23: the public listing was read and still says "3 to 9"; the push is now an *Outstanding work* owner line (only on the owner's ask).* *Done, read 2026-12-26: the public listing says 1 to 9; nothing left to push.*
- When 1.152.13 is public on the App Store, read the public page (22 languages, the age text, the pictures) for [Slice 732](732-dino-stores-22-languages.md). *2027-01-02: no longer holds this slice; B6 is ticked on the App Store Connect read-back.*

**Owner's answer, 2026-12-31:** "504: yes!": push the Dino screenshots to the App Store and Google Play.
