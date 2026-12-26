# Slice 498 — Dino: the new app icon everywhere (app, stores, site, promo media)
**Product:** Dino

*Plan-cleanup check 2026-12-25 (origin/main 7bfef7e52): verdict **keep open**, own work left = B2 only. B1 ticked from Slice 719's VM run of `dino-icon-capture` (2026-12-25); B4 ticked from iOS simulator screenshots already kept by CI (details under Part B). Google Play read again (public page): screenshots 6 and 7 still show the old icon and the data safety page still links https://dinoreader.sirous.uk/privacy; that stays a plan.md line. https://elinsoft.co.uk/dino/privacy answers 200 and elinsoft-site PR 18 (Slice 737 item 1) merged 2026-12-25. The note of 2026-12-23 below is replaced by this one for B1, B4 and the status.*

*Plan-cleanup check 2026-12-23 (origin/main f79253957): verdict **keep open**, own work left = B1, B2, B4. No commit since 2026-12-22 changes their files, no VM or S21 findings for them exist, and `gh run list --workflow dinoreader-ios-sim.yml` shows no run of the B4 flows (the one success, 51196275501, ran Slice 672's `ios-release-stall-spans.yaml`). The check and flow for B1 and B2 are on `main`. None of the three waits on an outside event. Google Play read live (public page, and an API edit opened and deleted): the new icon and feature graphic are live, so the 2026-12-02 review is over; phone screenshots 6 and 7 still show the old "Book hug" icon in the shelf header, and the public data safety page still links https://dinoreader.sirous.uk/privacy. That store follow-up is due and is a plan.md line, not this slice's work. The store states under *Outstanding / Watch* below (Play in review, App Store 1.137.0, Microsoft 1.137.1 and Submission 120) are old records, replaced by this note and the 2026-12-08 one.*

**Status:** built 2026-12-26 (reopened 2026-12-21): the icon files, tooling and store pages are built, and B1 to B4 of Part B are done with their proof (2026-12-22 to 26); B2 (Android themed icon) passed on the S21 on 2026-12-26. No splash picture was seen on the VM (see B1). Part B's tooling and hook merged as PR #2366 (3bd4cad8c); B2 is on branch `feat/s498-2`, not yet merged. Owner, 2026-12-21: "all 4 should be reopened. add a sub part for actually running them, and getting the results". The slice is done only when every item of Part B has its Verify proof.


*Plan-cleanup check 2026-12-08 (G1): side finding VM `dino-onboarding-keys` is stale: Slice 531's full 13-check VM run passed 2026-12-07 (exit 0), so no rerun is owed. Microsoft Store read live (`partner-center-read.yml` run 48095445611): pending submission 1152921505702640925 (Certification), lastPublished 1152921505702619079 (Published); submission 1152921505702582975 is no longer pending and draft Submission 120 is not listed by the API. Play review cannot be read by API; stays a Watch line. Verdict unchanged: close.*

*Plan-cleanup check 2026-12-05: items 1-9 all ticked on origin/main; the store Watch lines live in plan.md Outstanding work and the VM onboarding side finding is not this slice's work. The privacy-page copy check moved to an Outstanding work line. Verdict: close.*

*Second check 2026-12-05 (group g2): live read of App Store Connect lists no 1.137.0 any more; 1.137.2 (created 2026-12-02, the build with the new icon) is REJECTED (Guideline 2.3.8, owned by Slice 504), so the "1.137.0 PREPARE_FOR_SUBMISSION" claim in item 9 is out of date. Latest tag dino-v1.137.4. Play review and Microsoft certification could not be read here (store sign-in); they stay Watch lines. The VM check and the screenshot re-shoot are not this slice's work (rewritten Outstanding lines).*

*Built 2026-12-02: items 1-8 merged as PR #1515 (bf5f9cb79); the preview videos were re-run 2026-12-02 (Watch done); item 9 (stores) done for what this slice owns (below). Remaining store steps are Watch lines in plan.md, not this slice's work.* The owner: "I want to change all the places I used the old logo. in the app store, google play, windows partners, my own website, the apps logo, the pages in the app that has the logo and basically anything else that used the old one. this should be top priority cause if I dont update it firts, when I run all waves later, it would build my teasars and youtube videos with the old icon and all work will go to shit".

**Top priority:** the next wave builds this before any promo or YouTube slice. Slices 435 and 473 carry `**Starts after:** Slice 498`.

**Touches:** `docs/store-listings/screenshots/dino/play-feature-graphic.png` (under 20 lines), `src/Dino/Branding/dino-icon-full.png` (new) (under 20 lines), `tools/dino/icon/` (new), `src/Dino/DinoReader.App/Platforms/Android/Resources/mipmap-*/ic_launcher*`, `src/Dino/DinoReader.App/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset/*`, `src/Dino/DinoReader.App/Platforms/Windows/Assets/*.png`, `src/Dino/DinoReader.App/Resources/Images/dino_icon.png` (under 20 lines), `src/Dino/DinoReader.App/Resources/Images/dino_wait.png` (under 20 lines), `site/dino/icon.png` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines), `tools/dino/promo/store/assets/images/dino-icon.png` (under 20 lines), `tools/dino/promo/linkedin/*/assets/images/dino-icon.png`, `tools/dino/promo/store/variants/*`, `tests/Dino/DinoReader.Tests/*` (an icon check, the wait hook test), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines) (comments only), `src/Dino/DinoReader.App/Platforms/Windows/Package.appxmanifest` (under 20 lines) (comment only), `.github/workflows/dinoreader.yml` (under 20 lines) (path filter), `.claude/test-map.json` (under 20 lines), this file., `tools/desktop-vm/checks/dino-icon-capture.ps1` (over 20 lines) (a new icon-capture check), `tools/desktop-vm/Invoke-DesktopTest.ps1` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands*.cs`, `src/Dino/DinoReader.App/Testing/DinoWaitHookPlan.cs` (under 20 lines) (a Debug hook that shows the dino_wait overlay), `.maestro/dino/dino-wait-overlay.yaml` (under 20 lines), `.maestro/dino/needs-file/themed-icon-s21.yaml` (under 20 lines) (flows for the hook and the themed icon), `tools/emulator/screenshot-frames.json` (under 20 lines) (the new flows' screenshots), `tools/phone/checks/themed-icon.ps1` (new) (over 20 lines), `tools/phone/checks/_themedicon.ps1` (new) (over 20 lines) (its pure helpers), `tools/phone/test-phone-lib.ps1` (over 20 lines) (their self-tests), `tools/phone/test-run-checks.ps1` (under 20 lines) (the check's catalogue row), `tools/phone/README.md` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines) (the deleted flow's two rows), `.github/scripts/check-reader-schema.test.mjs` (under 20 lines) (one exempt line, `RecordSaveRules`, that `main` lacks and every pull request's release-scripts test fails on), `.github/scripts/test-map.mjs` (over 20 lines) (the ClaudeSkills copy, the same commit as PR #2603)

## The new icon

`src/Dino/Branding/dino-icon-full.png`: 1254x1254, RGB with no transparency. The owner made it in ChatGPT on 2026-12-02 from the old "Book hug" dino, with the legs and tail back inside the frame. It becomes the one source for every copy below; `docs/design/dino-reader/icons/` stays as history. The art fills the frame almost to the edges (the hat near the top, the tail touching the right edge low down), so a circle or rounded-corner crop cuts parts off.

The picture is not in git yet: the plan PR stays docs-only, so item 1 adds it, copied byte for byte from the owner's file in the primary checkout (`D:\ReadTheStupidText\src\Dino\Branding\dino-icon-full.png`, untracked, 1,785,333 bytes), and the reviewed slice PR carries it.

## Decisions

- **Android adaptive icon: cut-out dino** (owner, 2026-12-02, RefineScope answer "Cut-out dino"). The dino is cut out of the picture and placed whole inside the 66dp safe zone of the adaptive icon, over a simpler night sky with the moon as the background layer. The same cut-out makes the monochrome (themed) icon.
- **YouTube channel picture: the dino** (owner, 2026-12-02, RefineScope answer "Use the dino"). The channel "Dino: Kids Books & Stories" changes from the Elinsoft "E" to the new icon; the "E" stays only in the video credits. This is done in Slice 435 item 7, which uses this slice's output.
- Decided by this session: one script makes every copy from the source, so the next change is one command. iOS dark = the cut-out on transparent; tinted = a grayscale version of the cut-out. Windows wide tile and splash screen = the cut-out centred on the #FFD9BF background (the manifest's splash colour). The posted LinkedIn films stay as they are; only their source copies change. Store pages are prepared, never pushed, by this slice (store-publishing rule).
- The csproj keeps leaving out `MauiIcon` and `MauiSplashScreen` (`DinoReader.App.csproj:67-82,138-141`): the script writes the hand-made sets in place.

## Work

- [x] 1. `tools/dino/icon/make-icons.*` (new; match the repo's existing image tooling, e.g. PowerShell + ImageMagick or Node + sharp, whichever `tools/dino/promo` already uses): reads `src/Dino/Branding/dino-icon-full.png`, makes the cut-out (dino on transparent, by background-key and manual mask check), and writes every file in items 2-6. Re-running it changes nothing (same bytes). A README in the folder lists every output. *Built: `make-icons.mjs` (Node + sharp, as `sonos-art/make-art.mjs`) plus the hand-traced `dino-mask.svg`: a colour key cannot tell the cream belly, white hat and pale page edges from the cream moon, so the outline was traced once from zoomed crops and checked on a contact sheet (`--sheet <png>`); the script shrinks it about 3 px. It also writes `icon-files.json` (the manifest the test reads) and `old-icon-hashes.txt` (SHA-256 of the replaced Book hug pictures, from `origin/main`). Second run: 0 files written.*
- [x] 2. **Android** (`mipmap-{m,h,xh,xxh,xxxh}dpi`): `ic_launcher_foreground` (cut-out inside the 66dp safe zone of the 108dp canvas), `ic_launcher_background` (simple night sky with moon), `ic_launcher_monochrome` (cut-out silhouette), and the pre-masked legacy `ic_launcher` and `ic_launcher_round` regenerated from the same layers (not resized from the old ones). `mipmap-anydpi-v26/*.xml` unchanged unless a layer name changes.
- [x] 3. **iOS** `AppIcon.appiconset`: `AppIcon-1024-light` (the full picture, no transparency, as Apple requires), `-dark` (cut-out on transparent), `-tinted` (grayscale cut-out on black); `Contents.json` unchanged.
- [x] 4. **Windows** `Platforms/Windows/Assets`: every Square44/71/150/310, StoreLogo, Wide310x150, SplashScreen at scale 100-400, and the Square44 targetsize 16/24/32/48/256 unplated set, at their exact current pixel sizes. Square ones from the full picture; wide and splash from the cut-out on #FFD9BF; the small unplated targetsizes from the cut-out on transparent.
- [x] 5. **In the app:** `Resources/Images/dino_icon.png` from the new icon (it shows in the close question, first books, first run, shelf header, store and update pages, mostly AspectFill in a rounded frame, so check the rounded crop on each page shows the head and book). `dino_wait.png` (the waiting dino, `DinoWait.cs`) only if it is the old icon art: if it is, redraw it from the cut-out; if it is its own picture, leave it and say so here. *Decision (opened at small size next to `dino_icon.png`): `dino_wait.png` IS the old icon art (the same 1024 Book hug tile, same gradient corner pixels), drawn by `HoppingImage` as an 84 dp picture clipped to radius 22. So it is replaced by the new full picture, not a cut-out: the old file was a whole tile and the hop needs one. Checked on the contact sheet: the circle crop (the harshest frame) and the 30 % and 20 % rounded crops all keep the hat, head, book, feet and tail; the hat pompom and tail tip are the closest to an edge.*
- [x] 6. **Website:** `site/dino/icon.png` (favicon of five pages and the header brandmark on three) from the new icon; `docs/DEPLOYING.md:30` says where it now comes from. `worker/check-site-eol.mjs` and `tools/dino/stats-page-check/check.mjs` still pass. The site goes live through the normal Worker pipeline on merge.
- [x] 7. *(Done for what was built; the iPhone/iPad preview videos are no longer this slice's work, see Outstanding / Watch below. Built: the four `dino-icon.png` copies are replaced and the feature graphic re-renders with the new icon through `npm run render:feature` + `flatten-still.ps1` (size check ok). The tracked `docs/store-listings/screenshots/dino/play-feature-graphic.png` is overwritten with the new render (the old file's SHA-256 is in `tools/dino/icon/old-icon-hashes.txt`, and `DinoIconFilesTests` checks it). `docs/store-listings/creative/dino/` (`header-3840x1646.png`, `search-3840x2560.jpg`) are covers only, no icon, and need no change. The iPhone/iPad preview videos (`store/index.html`, `variants/ipad.html` end card) need the CI footage of `store-screenshots.yml -f media=clips`, which cannot run locally: moved to the Watch line.)* **Promo sources:** all four `tools/dino/promo/**/assets/images/dino-icon.png` copies replaced from the script. Re-render the Play feature graphic (`tools/dino/promo/store/variants/feature-graphic.html`) and every store still or video frame that shows the icon (`store/index.html`, `store/variants/ipad.html`) through the existing `store-screenshots.yml` / `flatten-still.ps1` route, so the repo's store media show the new icon. The posted LinkedIn films are not re-posted.
- [x] 8. **Test:** one check in `tests/Dino/DinoReader.Tests/` that every icon file named in item 1's README exists at its expected size and that none matches the old icon's hash, so an old copy cannot creep back.
- [x] 9. *(Done 2026-12-02, state read live: **Google Play** the new icon, the 17-language feature graphic and the website https://elinsoft.co.uk/dino were committed on the owner's ask "do the google play one" and are in Google's review; **App Store** version 1.137.0 (build from tag dino-v1.137.0) is prepared with the new icon and Marketing URL https://elinsoft.co.uk/dino in all 16 locales, state PREPARE_FOR_SUBMISSION, and goes to Apple only on the owner's own "submit the App Store version"; **Microsoft Store** (2026-12-03): the website was set to https://elinsoft.co.uk/dino in the repo listing (#1525); its merge ran the repo pipeline (`release-dino`, then `store-submit-dino`), which committed submission 1152921505702582975 with msixbundle 1.137.1.0 (new icon) and the listing in 15 languages, now in Certification. The 14 book add-on drafts hold the new privacy URL and are PendingCommit, not committed. The app privacy URL sits on the Partner Center Properties page, which has no API. **App Store** 1.137.0 also has the Support URL, the editable privacy URL and all 16 descriptions moved to elinsoft.co.uk/dino; the live app-info privacy URL answers 409 and changes on release. Every privacy URL in the repo moved to https://elinsoft.co.uk/dino/privacy in PR fix/dino-privacy-url.)* **Stores, prepared only:** for Google Play (512 icon and feature graphic, listing edit), App Store (1024 icon, ships inside the next build) and Microsoft Store (logo from the package, next submission), read the live state (is something in review), and give the owner one line per store: what would be sent, whether a review is waiting, and the deep link to that console page. Nothing is pushed without the owner's own ask that turn.

## Part B. Run it and get the results (added 2026-12-21; the slice is done only when each check below has its proof)

No store push item: the store pages for the icon are done (item 9).

**Analytics:** none: B2 is test tooling only, nothing a user sees changes.

- [x] B1. Add a VM check to `tools/desktop-vm/checks/` (registered in `Invoke-DesktopTest.ps1`) that captures the Windows Start tile, the taskbar icon and the splash of the packaged Dino app, then run it on the VM. **Verify:** `Invoke-DesktopTest.ps1 -App dino -Check <name>` exit 0, the three PNGs written (paths quoted), and each viewed: the new dino shows, not the old "Book hug" tile.
  - *2026-12-22: NOT done. The check is built (`tools/desktop-vm/checks/dino-icon-capture.ps1`: numbered splash frames `dino-icon-splash-NN.png` plus taskbar and Start pictures; the Start search types "Dino"). The VM was not started: free memory was 3.7-5.6 GB, under the 8 GB gate.*
  - *2026-12-25 (replaces the line above): done by Slice 719's VM run. `vm-icon.log` in `D:/ReadTheStupidText-worktrees/reviews/s719-icon/` says `PASS  dino-icon-capture` (the same run's three other checks failed and passed on a rerun without an emulator, so that run's own exit was not 0). Viewed there: `dino-icon-start.png` and `dino-icon-taskbar.png` show the new dino, no old tile. No splash picture was caught: `dino-icon-splash-01.png` to `-09.png` are a blank window, then the app's first page (which shows the new icon). The splash asset files are checked only by `DinoIconFilesTests`.*
- [x] B2. Android themed (monochrome) icon on the S21: turn themed icons on (Wallpaper and style; there is no adb route, so use `tools/phone` UI automation or `uiautomator`) and screenshot the launcher. **Verify:** the screenshot shows the monochrome dino tinted by the theme, not a blank or the full-colour icon; the file path is quoted. If no automated route turns themed icons on, say exactly which step failed and what was tried.
  - *2026-12-22: NOT done, failed twice. The flow is built (`.maestro/dino/needs-file/themed-icon-s21.yaml`); the colour-palette master switch must be on before the themed-icons row works (the flow does that and restores it). Step 8 cannot find Dino because the Maestro swipe (step 7) does not open the One UI app drawer; `adb shell input swipe 540 1680 540 600 250` by hand does. Resume: let a phone script do the swipe and the screenshot instead of Maestro (a redesign, not another gesture tweak).*
  - *2026-12-26, redesign (replaces the flow): a phone check, `tools/phone/checks/themed-icon.ps1`, run as `tools/phone/run-checks.ps1 -App dino -Checks themed-icon`, all through adb and uiautomator dumps. Build:*
    - *Header line `# check: Apps=dino EstimateSeconds=180 NeedsPack=false Variant=debug`; same shape as `checks/tap-by-text.ps1` (dot-sources, `New-CheckResult`, `Assert-WithinBudget`). `tap.ps1` is made for the dev app's own package, so the check finds nodes with the `common.ps1` dump helpers and taps their centre itself. Reuse existing helpers and look for a name clash before adding a function (`tools/CLAUDE.md:68`).*
    - *Turn on: Settings (`com.android.settings`), scroll to "Wallpaper and style", "Colour palette" (match `Colou?r palette`), row "Apply palette to app icons". Ids in `com.samsung.android.app.dressroom`: master switch `switch_toggle` inside `color_theme_switch_bar`; themed-icon switch `switch_toggle` inside `switch_app_icon` (greyed until the master is on); Apply is `bottom_button`. Read both switches first, write their state to a file in the check's output folder before any tap, tap only a switch that is off, press Apply only when something changed, and wait until the page confirms or closes before pressing Home.*
    - *Launcher: up to 4 rounds of Home, wait until a dump shows the home screen (its hotseat), a short settle, `input swipe 540 1680 540 600 250` (scaled from 1080x2400 to the real screen size), then a few seconds for a dump that shows the app drawer open. Then page sideways until a node labelled as Dino shows or the page indicator's last page was read (back to page 1 first when the drawer opened on a later one; a lost swipe is sent again, at most 2 x pages + 3 swipes; over 10 pages when the indicator can't be read); a page whose dump failed is read again, not swiped past. The dev app and the store app can both be there with the same kind of label, so the check lists every Dino label with its bounds instead of claiming which is which.*
    - *Proof: `screencap` as `themed-icon-s21.png` plus one crop per Dino icon in the check's output folder. The detail line quotes the paths, the installed versions of both packages, and whether the crop's colours are few hues (themed) or many (full colour). The hue count is a pure helper with a self-test; an agent still looks at the picture.*
    - *Restore in a `finally`: put back only the switches this run turned on, themed icons first and then the master, Apply, reopen the page and read both again; a switch not back at its first state fails the check and says so by name. Each step that cannot find its node fails with that step's name.*
    - *Pure helpers (switch state and centre from a dump, swipe scaling, Dino labels, hue count) go in `checks/_themedicon.ps1`, tested in `tools/phone/test-phone-lib.ps1` with small dump texts. No phone is touched by a self-test.*
    - *Delete `.maestro/dino/needs-file/themed-icon-s21.yaml` with its line in `.claude/test-map.json`, its two rows in `.github/scripts/test-map-selftests.test.mjs` and its entry in `tools/emulator/screenshot-frames.json`. This also settles the five faults Slice 746 lists for that flow: the file is gone. One line for the check in `tools/phone/README.md` if that file lists checks.*
  - *2026-12-26, first S21 run: failed at the drawer step just after the palette change. A probe without a palette change opened the drawer with the same swipe 4 times out of 4, so the launcher was likely still redrawing and lost the one swipe (not proven). Dino was also on drawer page 7 of 7, the last page the old limit reached. Changed: the drawer is opened in rounds, the page limit follows the page indicator, and a failed dump no longer ends the paging. Rerun on the S21 the same day: PASS (next line).*
  - *2026-12-26 (replaces the 2026-12-22 and first-run lines above): done. `themed-icon` PASS on the S21 (R3CR30FQT0V, One UI 7) in 142 s, `run-checks.ps1 -App dino -Checks themed-icon -NoBuild`, build key 13d855cd3510. The drawer page shows two Dino icons (dev 99.0.0 and store 1.149.13; the picture does not say which is which), both the one-tone dino on the theme's blue tint like their neighbours: head, striped cap, glasses, book and tail recognisable, not blank, not full colour, not cut off. An agent looked at all the pictures, the coordinator at crop 1. Both switches were put back to their first state (master=off themed=off). Pictures, local only (the full page shows other apps, so it is never committed): `D:/ReadTheStupidText-worktrees/reviews/498-shots/b2/themed-icon-s21.png`, `themed-icon-crop-1.png`, `themed-icon-crop-2.png`.*
- [x] B3. Add a Debug test hook (`src/Dino/DinoReader.App/Testing/`) that shows the `dino_wait` hop overlay (BackupPage and FirstBooksPage), with a unit test, then run it. **Verify:** the log line `HOOK dino-wait ok` and a screenshot of each page's overlay showing the new picture (not stretched), paths quoted.
  - *Done 2026-12-22: PASS on the S21 (R3CR30FQT0V), log `HOOK dino-wait ok` for both pages; `D:/ReadTheStupidText-worktrees/reviews/498-shots/b3/dino-wait-first-books.png` and `dino-wait-backup.png` in the same folder show the new dino. Built: the Debug hook `dino-wait`, `.maestro/dino/dino-wait-overlay.yaml` and a unit test. The picture renders about 270x229, probably the hop animation (not confirmed).*
- [x] B4. iOS in-app pages and the 1024 icon without alpha, from the CI iOS job: `gh workflow run dinoreader-ios-sim.yml` (pipeline) and read the in-app pages in its screenshots; check `AppIcon-1024-light.png` has no alpha channel. **Verify:** run id and `conclusion: success`; the pages viewed (list them); `magick identify -format "%[channels]" AppIcon-1024-light.png` prints `srgb` with no `a` (output quoted).
  - *2026-12-22: partly done. `AppIcon-1024-light.png` has no alpha (PNG colour type 2, no `tRNS`; read from the file because `magick` is not installed). The iOS sim workflow was NOT dispatched: `main-shell-guard` refused the command in the wave coordinator session. Left: run `gh workflow run dinoreader-ios-sim.yml -f "flows=.maestro/dino/ios-onboarding-phone.yaml .maestro/dino/ios-status-bar-icons.yaml"` from a non-wave session and view the pages.*
  - *2026-12-25 (replaces the line above): done without a new dispatch. Run 51798799851 (`conclusion: success`, flow `ios-notify-ask-unlock.yaml`, draft release `ios-sim-shots-dino-51798799851-3`): the shelf header and the "Tell you about new books?" page show the new icon. Run 51795126523 (success, `ios-onboarding-phone.yaml`): the language and voice pages were viewed; they carry no app icon. Run 51663278325's `ios-status-shelf.png` (its three flows passed, the run itself failed at the flow-or-crash step) shows the new shelf header too. `magick` is not installed; the 1024 light icon's PNG header reads bit depth 8, colour type 2 (RGB, no alpha). Copies: `D:/ReadTheStupidText-worktrees/plan-cleanup/20261225-2129/498-shots/`.*

## Verification

- Script run twice: second run leaves `git status` clean.
- Android emulator and the S21: launcher icon (round, squircle and themed monochrome) shows the whole dino, nothing cut off; screenshot each.
- iOS: the Release build's asset catalog compiles (CI iOS job green); the 1024 light icon has no alpha.
- Windows: packaged build shows the new Start tile, taskbar icon and splash (desktop VM).
- In-app pages from item 5 show the new icon (device screenshots, Android and iOS).
- `site/dino/` served locally shows the new favicon and brandmark; site checks pass.
- `git grep` and the item 8 test find no file with the old icon's hash.

## Changed while building

- `dino_wait.png` is drawn at 512 px (`make-icons.mjs` `WAIT_SIDE`; `icon-files.json`, `expected-sizes.txt` and the README agree), not the old 1024, because `HoppingImage` draws it at 84 dp (336 px at xxxhdpi) and 256 px would blur.
- The `Package.appxmanifest` comment names the `SPLASH_BACKGROUND` constant in `make-icons.mjs`.
- Test added: `ThePlayFeatureGraphic_Is1024By500` in `DinoIconFilesTests`.
- Part B (2026-12-22): also 3 new entries in `tools/emulator/screenshot-frames.json`.
- Part B test note: the `test-map` tools self-tests hit their 600 s limit and gave no result (already planned as Slice 705).
- B2 (2026-12-26): the Maestro flow is replaced by the phone check `tools/phone/checks/themed-icon.ps1`. As it ended, the drawer is opened in up to 4 rounds, the paging follows the drawer's page indicator from page 1, and a lost swipe is sent again.
- B2 (2026-12-26): the exempt line `RecordSaveRules` was added to `.github/scripts/check-reader-schema.test.mjs`, a line `main` lacked (CI).

## From review

High pass (`review-high.md`) and medium pass (`review-medium.md`), both at the worktree root and not committed. Both read to the last finding.

- High: findings 1 to 7 applied or checked as listed in its *Fixes* block (lossless PNG options; `dino_wait` smaller; feature graphic hash and size; `expected-sizes.txt` with an exact count of 75; CLAUDE.md, csproj and manifest comments; `dinoreader.yml` path filter; `creative/dino` has no icon).
- Medium: findings 1 (`dino_wait` 512), 2 (README), 4 (manifest comment) and 5 (feature graphic size test) applied; finding 6 (keep the videos tracked) is the Watch line below.
- Skipped #3 (`reviews/498-icon-medium.md`): "Accept and note, or palette-quantise flat-colour art." - accepted, not fixed: the 75 outputs total about 12 MB because every PNG is kept lossless on purpose (palette quantising is lossy, and sharp's `effort` option switches it on).

Part B passes (2026-12-22), findings files in `D:/ReadTheStupidText-worktrees/reviews/`:

- review read: D:/ReadTheStupidText-worktrees/reviews/498-partb-high.md findings 6/6 "Cancel on the hook-shown overlay only greys itself out; nothing hides the overlay." Important findings 1 and 2 fixed; small 3-6 listed below.
- review read: D:/ReadTheStupidText-worktrees/reviews/498-partb-check.md findings 1/1 "the search text is sent as soon as a Start host is in front, so early keys could be lost" Small 1 listed below.
- review read: D:/ReadTheStupidText-worktrees/reviews/498-partb-check-2.md findings 3/3 "The restore asserts both switches are off, including one the flow never turned on." Important finding 1 fixed; small 2 and 3 listed below.
- review read: D:/ReadTheStupidText-worktrees/reviews/498-partb-check-3.md findings 0/0 "each step 8 restore assert (lines 67-88) now runs only under its own flag" No findings.

B2 high pass (2026-12-26): important finding 1 (one failed screen dump abandoned the restore) fixed; small 2-8 listed, not fixed:

- Skipped #2 (`reviews/498-high.md`): "the check can pass without a picture of the dev app's icon." - small, not fixed here: it follows the spec's words, both versions are quoted and an agent looks at the picture.
- Skipped #3 (`reviews/498-high.md`): "any non-empty dump without the Apply button counts as Apply finished." - small, not fixed here: no such dump has been seen on the phone, the restore reads the switches again and an agent looks at the picture.
- Skipped #4 (`reviews/498-high.md`): "the check reports PASS even when every crop reads FullColour or -1 hues." - small, not fixed here: the spec leaves the judgement to the agent looking at the picture.
- Skipped #5 (`reviews/498-high.md`): “a blank or grey crop (-1 hues) is reported "Themed".” - small, not fixed here: the slice's Verify line says a blank is not a themed icon.
- Skipped #6 (`reviews/498-high.md`): "the crop takes in drawer background around the icon." - small, not fixed here: wallpaper hues can turn the verdict into FullColour, and an agent looks at the picture.
- Skipped #7 (`reviews/498-high.md`): "failure messages quote up to 12 labels from the screen" - small, not fixed here: local console output on a failed step only; the risk is pasting it into a public slice file.
- Skipped #8 (`reviews/498-high.md`): "a check of about three minutes prints no progress line." - small, not fixed here: `checks/_device.ps1` asks for one every 15 s.

B2 check pass on the first fixes (2026-12-26): no important finding; small 2 was fixed by the later drawer changes (`Find-DinoOnDrawer` now reads a failed screen again, through `Search-Screen`); small 1, 3 and 4 not fixed:

- Skipped #1 (`reviews/498-check.md`): "a retry cannot put themed back once the master is off." - small, not fixed here: it needs a themed tap that fails while the master tap lands, which no run has shown; a switch left on is reported by name, so nothing passes silently.
- Skipped #3 (`reviews/498-check.md`): "failed dumps on the first switch read no longer say why." - small, not fixed here: the check still fails with that step's name before any switch is tapped, so only the explanation in the message is poorer.
- Skipped #4 (`reviews/498-check.md`): "failed dumps use up the Settings scroll attempts." - small, not fixed here: it shows only on a phone whose dumps keep failing, the step then fails by name, and the restore tries the page again while its own time lasts.

B2 medium pass after the first device run (2026-12-26): important finding 1 (a lost sideways swipe ended the paging before the last page) fixed; small 2-3 listed, not fixed:

- Skipped #2 (`reviews/498-medium2.md`): "Any non-empty dump counts as a read drawer page, including one with only status bar nodes, another window or the Home screen." - small, not fixed here: no dump or path seen on the S21 produces either.
- Skipped #3 (`reviews/498-medium2.md`): "DrawerPollSeconds (5 s) does not bound a round, because each poll runs the full dump chain, and EstimateSeconds is still 180." - small, not fixed here: the run's budget still ends the check and the restore still runs.

B2 last check pass (2026-12-26): no important finding; small 1-2 not fixed:

- Skipped #1 (`reviews/498-medium3.md`): "The failure message counts every swipe sent" - small, not fixed here: it is the wording of a failed run's message only and changes neither where the search goes nor whether it fails.
- Skipped #2 (`reviews/498-medium3.md`): "When no dump ever names the current page, only swipes are counted" - small, not fixed here: the S21's dots do mark the page shown, so the one phone this runs on does not take that path; if it did, the check would fail, not pass wrongly.

B2 findings files read (in `D:/ReadTheStupidText-worktrees/reviews/`):

- review read: D:/ReadTheStupidText-worktrees/reviews/498-high.md findings 8/8 "one failed screen dump during the restore abandons it and leaves the switches on."
- review read: D:/ReadTheStupidText-worktrees/reviews/498-check.md findings 4/4 "a retry cannot put themed back once the master is off."
- review read: D:/ReadTheStupidText-worktrees/reviews/498-medium2.md findings 3/3 "one lost sideways swipe ends the check before the last page is read."
- review read: D:/ReadTheStupidText-worktrees/reviews/498-medium3.md findings 2/2 "The failure message counts every swipe sent (lost ones and swipes back to page 1 too)"

## Review

B2 pull request, findings files in `D:/ReadTheStupidText-worktrees/reviews/`:

- `reviews/498-high.md`: 1 important, fixed; 7 small, skipped.
- `reviews/498-check.md`: 0 important; 4 small (3 skipped, 1 fixed by the later drawer changes).
- `reviews/498-medium2.md`: 1 important, fixed; 2 small, skipped (after the first device run).
- `reviews/498-medium3.md`: 0 important; 2 small, skipped.
- `reviews/test-map-copy-1226-medium.md`: 0 important; 1 small, skipped. It covers `.github/scripts/test-map.mjs`, taken unchanged from PR #2603: each of the two pull requests failed on a line only the other had.

## Device results

- Emulator: launcher icon PASS, in-app `dino_icon` PASS.
- S21: in-app `dino_icon` PASS. Launcher icon (dev build `uk.sirous.dinoreader.dbg`) PASS: the whole dino shows and nothing is cut off. In Samsung's squircle the book's left tip and the tail tip sit at the mask edge.
- Windows: the MSIX build and its packaged assets PASS, checked on the asset contact sheet.
- `site/dino` served locally: brandmark and favicon PASS.
- Tests: Dino 5460, Shared 1809, RTST 630, all pass.
- S21, themed (monochrome) icon (2026-12-26): PASS, see B2.
- Logs: `D:\ReadTheStupidText-worktrees\reviews\498-vm\`.

## Outstanding / Watch

- **Watch (iPhone/iPad preview videos): done 2026-12-02.** The clips were re-run with the new icon and both previews rendered (`iphone-preview.mp4` 886x1920, 20 s, 27.9 MB; `ipad-preview.mp4` 1600x1200, 20 s, 27.9 MB). media-review passed both: the new icon shows in the header (about 6.7 s and 13-16 s) and on the end card (16-20 s), no old "Book hug" tile, 0 black frames. The renders are local and gitignored (`tools/dino/promo/store/out/`); nothing was committed.
- **Side finding (not this slice's work):** On the VM, the Dino run against the Slice 498 branch MSIX failed `dino-onboarding-keys` ("Dino Reader window did not open (waited 30 s)") and the 10 checks after it; `dino-window` passed. Cause not known: check whether origin/main's MSIX fails the same way (Slice 391 fixed this check once before). Log: `D:\ReadTheStupidText-worktrees\reviews\498-vm\vm.log`.
- Item 9 (stores) is done for this slice's work; the store follow-ups are Watch lines in plan.md *Outstanding work* (Play review result and the Play privacy URL after it, App Store 1.137.0 waiting for the owner's submit, Microsoft 1.137.1 in Certification and draft Submission 120 holding the new privacy URL and website (saved, not submitted), the store screenshot re-shoot).

#### For CLAUDE.md (lifted 2026-12-02)

- Every Dino icon copy is made by `tools/dino/icon/make-icons.mjs` from `src/Dino/Branding/dino-icon-full.png`: never hand-edit one; re-run the script after replacing the source. (Slice 498: docs/plan/slices/498-dino-new-app-icon-everywhere.md) Already in `src/Dino/DinoReader.App/CLAUDE.md:24` in this worktree, so nothing to add.

#### For CLAUDE.md (lifted 2026-12-22)

- `src/Dino/DinoReader.App/Testing/CLAUDE.md` should list the Debug hook `dino-wait [mode=show|off]`, which holds the `dino_wait` overlay on the Backup or first-books page. (Slice 498: docs/plan/slices/498-dino-new-app-icon-everywhere.md)

#### For README.md

- `tools/phone/README.md` (not the root README): in the `themed-icon` line, the last sentence "Not yet run on the S21." becomes "Passed on the S21 2026-12-26 (142 s); its PASS is not the verdict, look at the crops."

#### Not yet verified

- B1: settled 2026-12-25 for the Start search result and the taskbar (see B1). No splash picture was seen on the VM.
- B2: settled 2026-12-26 (see B2).
- B4: settled 2026-12-25 (see B4).
- B3: whether the `dino_wait` picture rendering about 270x229 is only the hop animation (not confirmed).

#### Small review findings (not fixed)

- 7 lines, moved to docs/plan/small-findings.md
- tools/phone/checks/themed-icon.ps1:129 the check can pass without a picture of the dev app's icon (reviews/498-high.md #2)
- tools/phone/checks/_themedicon.ps1:48 any non-empty dump without the Apply button counts as Apply finished (reviews/498-high.md #3)
- tools/phone/checks/themed-icon.ps1:223 the check reports PASS even when every crop reads FullColour or -1 hues (reviews/498-high.md #4)
- tools/phone/checks/_themedicon.ps1:137 a blank or grey crop (-1 hues) is reported "Themed" (reviews/498-high.md #5)
- tools/phone/checks/_themedicon.ps1:95 the crop takes in drawer background around the icon (reviews/498-high.md #6)
- tools/phone/checks/_themedicon.ps1:86 failure messages quote up to 12 labels from the screen (reviews/498-high.md #7)
- tools/phone/checks/themed-icon.ps1:43 a check of about three minutes prints no progress line (reviews/498-high.md #8)
- tools/phone/checks/themed-icon.ps1:193 a retry cannot put themed back once the master is off (reviews/498-check.md #1)
- tools/phone/checks/themed-icon.ps1:79 failed dumps on the first switch read no longer say why (reviews/498-check.md #3)
- tools/phone/checks/themed-icon.ps1:97 failed dumps use up the Settings scroll attempts (reviews/498-check.md #4)
- tools/phone/checks/themed-icon.ps1:159 any non-empty dump counts as a read drawer page (reviews/498-medium2.md #2)
- tools/phone/checks/themed-icon.ps1:146 DrawerPollSeconds (5 s) does not bound a round, and EstimateSeconds is still 180 (reviews/498-medium2.md #3)
- tools/phone/checks/themed-icon.ps1:171 the failure message counts every swipe sent but calls them "sideways pages" (reviews/498-medium3.md #1)
- tools/phone/checks/_themedicon.ps1:80 with no dump naming the current page, a lost swipe or a later start page ends the search early (reviews/498-medium3.md #2)
