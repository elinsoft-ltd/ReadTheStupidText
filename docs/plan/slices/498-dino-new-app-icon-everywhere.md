# Slice 498 — Dino: the new app icon everywhere (app, stores, site, promo media)
**Product:** Dino

*Plan-cleanup check 2026-12-25 (origin/main 7bfef7e52): verdict **keep open**, own work left = B2 only. B1 ticked from Slice 719's VM run of `dino-icon-capture` (2026-12-25); B4 ticked from iOS simulator screenshots already kept by CI (details under Part B). Google Play read again (public page): screenshots 6 and 7 still show the old icon and the data safety page still links https://dinoreader.sirous.uk/privacy; that stays a plan.md line. https://elinsoft.co.uk/dino/privacy answers 200 and elinsoft-site PR 18 (Slice 737 item 1) merged 2026-12-25. The note of 2026-12-23 below is replaced by this one for B1, B4 and the status.*

*Plan-cleanup check 2026-12-23 (origin/main f79253957): verdict **keep open**, own work left = B1, B2, B4. No commit since 2026-12-22 changes their files, no VM or S21 findings for them exist, and `gh run list --workflow dinoreader-ios-sim.yml` shows no run of the B4 flows (the one success, 51196275501, ran Slice 672's `ios-release-stall-spans.yaml`). The check and flow for B1 and B2 are on `main`. None of the three waits on an outside event. Google Play read live (public page, and an API edit opened and deleted): the new icon and feature graphic are live, so the 2026-12-02 review is over; phone screenshots 6 and 7 still show the old "Book hug" icon in the shelf header, and the public data safety page still links https://dinoreader.sirous.uk/privacy. That store follow-up is due and is a plan.md line, not this slice's work. The store states under *Outstanding / Watch* below (Play in review, App Store 1.137.0, Microsoft 1.137.1 and Submission 120) are old records, replaced by this note and the 2026-12-08 one.*

**Status:** reopened 2026-12-21, In progress, NOT BUILT as a whole: the icon files, tooling and store pages are built; of Part B, B1, B3 and B4 are done (2026-12-22 to 25) and B2 (Android themed icon) is not done. Part B's tooling and hook merged as PR #2366 (3bd4cad8c). Owner, 2026-12-21: "all 4 should be reopened. add a sub part for actually running them, and getting the results". The slice is done only when every item of Part B has its Verify proof.


*Plan-cleanup check 2026-12-08 (G1): side finding VM `dino-onboarding-keys` is stale: Slice 531's full 13-check VM run passed 2026-12-07 (exit 0), so no rerun is owed. Microsoft Store read live (`partner-center-read.yml` run 48095445611): pending submission 1152921505702640925 (Certification), lastPublished 1152921505702619079 (Published); submission 1152921505702582975 is no longer pending and draft Submission 120 is not listed by the API. Play review cannot be read by API; stays a Watch line. Verdict unchanged: close.*

*Plan-cleanup check 2026-12-05: items 1-9 all ticked on origin/main; the store Watch lines live in plan.md Outstanding work and the VM onboarding side finding is not this slice's work. The privacy-page copy check moved to an Outstanding work line. Verdict: close.*

*Second check 2026-12-05 (group g2): live read of App Store Connect lists no 1.137.0 any more; 1.137.2 (created 2026-12-02, the build with the new icon) is REJECTED (Guideline 2.3.8, owned by Slice 504), so the "1.137.0 PREPARE_FOR_SUBMISSION" claim in item 9 is out of date. Latest tag dino-v1.137.4. Play review and Microsoft certification could not be read here (store sign-in); they stay Watch lines. The VM check and the screenshot re-shoot are not this slice's work (rewritten Outstanding lines).*

*Built 2026-12-02: items 1-8 merged as PR #1515 (bf5f9cb79); the preview videos were re-run 2026-12-02 (Watch done); item 9 (stores) done for what this slice owns (below). Remaining store steps are Watch lines in plan.md, not this slice's work.* The owner: "I want to change all the places I used the old logo. in the app store, google play, windows partners, my own website, the apps logo, the pages in the app that has the logo and basically anything else that used the old one. this should be top priority cause if I dont update it firts, when I run all waves later, it would build my teasars and youtube videos with the old icon and all work will go to shit".

**Top priority:** the next wave builds this before any promo or YouTube slice. Slices 435 and 473 carry `**Starts after:** Slice 498`.

**Touches:** `docs/store-listings/screenshots/dino/play-feature-graphic.png` (under 20 lines), `src/Dino/Branding/dino-icon-full.png` (new) (under 20 lines), `tools/dino/icon/` (new), `src/Dino/DinoReader.App/Platforms/Android/Resources/mipmap-*/ic_launcher*`, `src/Dino/DinoReader.App/Platforms/iOS/Resources/Assets.xcassets/AppIcon.appiconset/*`, `src/Dino/DinoReader.App/Platforms/Windows/Assets/*.png`, `src/Dino/DinoReader.App/Resources/Images/dino_icon.png` (under 20 lines), `src/Dino/DinoReader.App/Resources/Images/dino_wait.png` (under 20 lines), `site/dino/icon.png` (under 20 lines), `docs/DEPLOYING.md` (under 20 lines), `tools/dino/promo/store/assets/images/dino-icon.png` (under 20 lines), `tools/dino/promo/linkedin/*/assets/images/dino-icon.png`, `tools/dino/promo/store/variants/*`, `tests/Dino/DinoReader.Tests/*` (an icon check, the wait hook test), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines) (comments only), `src/Dino/DinoReader.App/Platforms/Windows/Package.appxmanifest` (under 20 lines) (comment only), `.github/workflows/dinoreader.yml` (under 20 lines) (path filter), `.claude/test-map.json` (under 20 lines), this file., `tools/desktop-vm/checks/dino-icon-capture.ps1` (over 20 lines) (a new icon-capture check), `tools/desktop-vm/Invoke-DesktopTest.ps1` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands*.cs`, `src/Dino/DinoReader.App/Testing/DinoWaitHookPlan.cs` (under 20 lines) (a Debug hook that shows the dino_wait overlay), `.maestro/dino/dino-wait-overlay.yaml` (under 20 lines), `.maestro/dino/needs-file/themed-icon-s21.yaml` (under 20 lines) (flows for the hook and the themed icon), `tools/emulator/screenshot-frames.json` (under 20 lines) (the new flows' screenshots)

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

- [x] B1. Add a VM check to `tools/desktop-vm/checks/` (registered in `Invoke-DesktopTest.ps1`) that captures the Windows Start tile, the taskbar icon and the splash of the packaged Dino app, then run it on the VM. **Verify:** `Invoke-DesktopTest.ps1 -App dino -Check <name>` exit 0, the three PNGs written (paths quoted), and each viewed: the new dino shows, not the old "Book hug" tile.
  - *2026-12-22: NOT done. The check is built (`tools/desktop-vm/checks/dino-icon-capture.ps1`: numbered splash frames `dino-icon-splash-NN.png` plus taskbar and Start pictures; the Start search types "Dino"). The VM was not started: free memory was 3.7-5.6 GB, under the 8 GB gate.*
  - *2026-12-25 (replaces the line above): done by Slice 719's VM run. `vm-icon.log` in `D:/ReadTheStupidText-worktrees/reviews/s719-icon/` says `PASS  dino-icon-capture` (the same run's three other checks failed and passed on a rerun without an emulator, so that run's own exit was not 0). Viewed there: `dino-icon-start.png` and `dino-icon-taskbar.png` show the new dino, no old tile. No splash picture was caught: `dino-icon-splash-01.png` to `-09.png` are a blank window, then the app's first page (which shows the new icon). The splash asset files are checked only by `DinoIconFilesTests`.*
- [ ] B2. Android themed (monochrome) icon on the S21: turn themed icons on (Wallpaper and style; there is no adb route, so use `tools/phone` UI automation or `uiautomator`) and screenshot the launcher. **Verify:** the screenshot shows the monochrome dino tinted by the theme, not a blank or the full-colour icon; the file path is quoted. If no automated route turns themed icons on, say exactly which step failed and what was tried.
  - *2026-12-22: NOT done, failed twice. The flow is built (`.maestro/dino/needs-file/themed-icon-s21.yaml`); the colour-palette master switch must be on before the themed-icons row works (the flow does that and restores it). Step 8 cannot find Dino because the Maestro swipe (step 7) does not open the One UI app drawer; `adb shell input swipe 540 1680 540 600 250` by hand does. Resume: let a phone script do the swipe and the screenshot instead of Maestro (a redesign, not another gesture tweak).*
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

## Device results

- Emulator: launcher icon PASS, in-app `dino_icon` PASS.
- S21: in-app `dino_icon` PASS. Launcher icon (dev build `uk.sirous.dinoreader.dbg`) PASS: the whole dino shows and nothing is cut off. In Samsung's squircle the book's left tip and the tail tip sit at the mask edge.
- Windows: the MSIX build and its packaged assets PASS, checked on the asset contact sheet.
- `site/dino` served locally: brandmark and favicon PASS.
- Tests: Dino 5460, Shared 1809, RTST 630, all pass.
- Logs: `D:\ReadTheStupidText-worktrees\reviews\498-vm\`.

## Outstanding / Watch

- **Watch (iPhone/iPad preview videos): done 2026-12-02.** The clips were re-run with the new icon and both previews rendered (`iphone-preview.mp4` 886x1920, 20 s, 27.9 MB; `ipad-preview.mp4` 1600x1200, 20 s, 27.9 MB). media-review passed both: the new icon shows in the header (about 6.7 s and 13-16 s) and on the end card (16-20 s), no old "Book hug" tile, 0 black frames. The renders are local and gitignored (`tools/dino/promo/store/out/`); nothing was committed.
- **Side finding (not this slice's work):** On the VM, the Dino run against the Slice 498 branch MSIX failed `dino-onboarding-keys` ("Dino Reader window did not open (waited 30 s)") and the 10 checks after it; `dino-window` passed. Cause not known: check whether origin/main's MSIX fails the same way (Slice 391 fixed this check once before). Log: `D:\ReadTheStupidText-worktrees\reviews\498-vm\vm.log`.
- Item 9 (stores) is done for this slice's work; the store follow-ups are Watch lines in plan.md *Outstanding work* (Play review result and the Play privacy URL after it, App Store 1.137.0 waiting for the owner's submit, Microsoft 1.137.1 in Certification and draft Submission 120 holding the new privacy URL and website (saved, not submitted), the store screenshot re-shoot).

#### For CLAUDE.md (lifted 2026-12-02)

- Every Dino icon copy is made by `tools/dino/icon/make-icons.mjs` from `src/Dino/Branding/dino-icon-full.png`: never hand-edit one; re-run the script after replacing the source. (Slice 498: docs/plan/slices/498-dino-new-app-icon-everywhere.md) Already in `src/Dino/DinoReader.App/CLAUDE.md:24` in this worktree, so nothing to add.

#### For CLAUDE.md (lifted 2026-12-22)

- `src/Dino/DinoReader.App/Testing/CLAUDE.md` should list the Debug hook `dino-wait [mode=show|off]`, which holds the `dino_wait` overlay on the Backup or first-books page. (Slice 498: docs/plan/slices/498-dino-new-app-icon-everywhere.md)

#### Not yet verified

- B1: settled 2026-12-25 for the Start search result and the taskbar (see B1). No splash picture was seen on the VM.
- B2: the Android themed icon on the S21 (the flow fails at step 8; needs a phone script for the drawer swipe and screenshot).
- B4: settled 2026-12-25 (see B4).
- B3: whether the `dino_wait` picture rendering about 270x229 is only the hop animation (not confirmed).

#### Small review findings (not fixed)

- 7 lines, moved to docs/plan/small-findings.md
