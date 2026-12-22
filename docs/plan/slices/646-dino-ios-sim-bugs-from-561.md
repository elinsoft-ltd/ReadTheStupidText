### Slice 646 — Dino iOS: seven simulator bugs found by Slice 561

**Product:** Dino

*Plan-cleanup check 2026-12-15: keep open, nothing built yet. Item 7 confirmed on origin/main: `git grep SystemTheme origin/main -- src` shows `SystemTheme.Raise` only in Platforms/Android/MainActivity.cs:105 and Platforms/Windows/App.xaml.cs:15, none under Platforms/iOS. Items 1-6 are simulator screenshots with no code change since; no waits, no outside events, all items are the slice's own work.*

*Plan-cleanup check 2026-12-16: keep open. Re-read origin/main: `git grep SystemTheme origin/main -- src` still shows `SystemTheme.Raise` only in Platforms/Android/MainActivity.cs:105 and Platforms/Windows/App.xaml.cs:15, none in Platforms/iOS, so item 7 is still open. Commits to src/Dino/DinoReader.App since 2026-12-15 (Slices 650, 655) touch other features, not these seven items. No waits; all seven are the slice's own work.*

*Plan-cleanup check 2026-12-18: keep open. `gh pr view 2140` is MERGED (2026-12-17T02:35Z); `git grep IosSystemTheme origin/main -- src` shows AppDelegate.cs:15, SceneDelegate.cs:21 and Platforms/iOS/IosSystemTheme.cs, so items 1-4 and 7 are on main. Items 5 and 6 are still unbuilt (no cause found); later commits to DinoReader.App (Slices 651, 656c, 656d) touch other features. Real remaining own work: items 5 and 6, each needing an iOS simulator screenshot to find its cause. The simulator screenshots for items 1-4 and 7 stay in unverified.md and do not hold the slice.*

*Plan-cleanup check 2026-12-21: keep open. `git log origin/main --since=2026-12-18` on the gallery, pages and `OnboardingVoicePage.cs` shows only Slice 648 parts D and F (store layout), nothing for items 5 or 6, so both are still unbuilt with no cause found. `.github/workflows/dinoreader-ios-sim.yml` exists, so a simulator screenshot run can be started to find the cause. No waits; items 5 and 6 are the slice's own work.*

*Status: built. Items 1, 2, 3, 4 and 7 built 2026-12-17; items 5 and 6 checked on the iOS simulator 2026-12-22 (iPhone 11 Pro Max, not reproduced; log lines added). The same portrait shelf shot showed no cream strips (item 4). From the 2026-12-14-1531 feedback loop; the bugs were seen in Slice 561's iOS simulator runs on the 2026-12-14 nights.*

Android and iOS are the same app: each fix checks Android shows the same screen right.

## Work items

- [x] 1. Night reading page shows a cream background on iOS. Verify: sim screenshot in night mode, dark page.
- [x] 2. Japanese back cover breaks the author name across lines. Verify: sim screenshot of a Japanese back cover, name on one line.
- [x] 3. Store tab title is cut ("Books yo"). Verify: sim screenshot, full title.
- [x] 4. Cream safe-area strips at top and bottom on iPhone 11 Pro Max. Verify: sim screenshot on that device, no strips.
- [x] 5. Locked shelf is missing its header and the Lock tab. Verify: sim screenshot of the locked shelf.
  - Checked 2026-12-22, CI run 50935116624 (iPhone 11 Pro Max, portrait and landscape): the locked shelf shows the header and the Locked tab. Not reproduced, no app behaviour changed; `[Shelf]` log lines stay for a repeat.
- [x] 6. First-run picker shows blank covers, and the voice-intro art spills past its frame. Verify: first-run flow screenshots.
  - Checked 2026-12-22, same run: the four picker covers in view are filled (`[FirstBooks] cover listed=yes file=yes` for four books) and the voice-intro art stays inside its frame. The `ios-onboarding-phone` flow now runs in `rich` mode so the covers are listed.
- [x] 7. No iOS caller of `SystemTheme.Raise`, so the app does not follow a system light/dark change. Verify: toggle appearance in the sim, app follows.

#### Changed while building

- Item 1 (night page cream on iOS): built through the system-theme change below (`Platforms/iOS/IosSystemTheme.cs`, `AppDelegate.cs`, `SceneDelegate.cs`); no code of its own beyond that, so it may still show cream until the simulator run.
- Item 2 (Japanese author name broken across lines): the credit line is built with U+2060 word joiners so a name stays on one line (`BackCoverText.cs`, `BackCoverPages.cs`, `DinoReader.Core/BackCoverCard.cs`, new `DinoReader.Core/CreditLineWrap.cs`, tests in `BackCoverTextTests.cs`).
- Item 3 (Store tab title cut): `StorePage.xaml`.
- Item 4 (cream safe-area strips): the gallery root runs edge to edge (`SafeAreaEdges="None"`) and the reorder layer and lock overlay get the safe area (`GalleryPage.xaml`, `GalleryPage.xaml.cs`, `LockBar.cs`).
- Item 7 (no iOS caller of `SystemTheme.Raise`): new `Platforms/iOS/IosSystemTheme.cs`, called from `AppDelegate.cs` and `SceneDelegate.cs`.
- Items 1, 2, 3, 4 and 7 are ticked as built; each still needs its simulator screenshot (see `docs/plan/unverified.md`, Slice 646 block).

## Review

- Reviews: `D:/ReadTheStupidText-worktrees/reviews/646-high.md` (high pass: 4 important findings, all fixed) and `D:/ReadTheStupidText-worktrees/reviews/646-medium.md` (medium check pass on the fixes: 1 important finding fixed, 4 small skipped, listed under From review).
- Items 5 and 6: `D:/ReadTheStupidText-worktrees/reviews/646-2-medium.md` (1 important finding fixed, finding 2 promoted and fixed, 3 small not fixed) and `D:/ReadTheStupidText-worktrees/reviews/646-2-check.md` (check pass: 0 important, 3 small).

resume: all work and reviews are done, PR #2360 is ready and its GitHub checks were green on 9d20dca71; only the merge is left. The merge gate wants a local `tools-selftests` pass for the head (`node D:/ClaudeSkills/skills/test-map/test-map.mjs run --base origin/main` in the worktree), which was cut at its 600 s cap each time while other sessions built: run it when no other session is building. Then add `D:/ReadTheStupidText-worktrees/reviews/646-2-check-testmap.md` (0 findings, the synced `test-map.mjs`) to the PR `## Review`, delete this note and merge.

**Touches:** `src/Dino/DinoReader.App/FirstBooksPage.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `.maestro/dino/ios-onboarding-phone.yaml`, `.maestro/dino/ios-insets-shelf-corner.yaml`, `.github/workflows/dinoreader-ios-sim.yml`, `.github/scripts/test-map.mjs`

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/646-high.md findings 8/8 "The root Grid now has SafeAreaEdges="None"." Important #1-#4 applied.
- review read: D:/ReadTheStupidText-worktrees/reviews/646-medium.md findings 5/5 "Units() drops blanks and WrappedLineCount() adds no width for them" Important #1 applied.
- Listed, not fixed (small, from `reviews/646-high.md`, no fixer reason recorded, reconstructed): #5 "The system style is read from the first connected UIWindowScene's TraitCollection."; #6 "The zoomed picture is clipped by a rectangular Grid inside the rounded Border."; #7 "The new test covers only precomposed katakana plus the no-colon and empty-name cases."; #8 "Items 1, 2, 3, 4 and 7 are ticked [x] although each says" (the ticks now mean built; the simulator evidence is in unverified.md).
- Skipped #2 (`reviews/646-medium.md`): "Units() drops blanks and WrappedLineCount() adds no width for them, so a line with spaces (Latin label, spaced names) is estimated shorter than it renders; the old estimate counted spaces." - small, listed not fixed.
- Skipped #3 (`reviews/646-medium.md`): "U+2060 word joiners go into the visible label text; not confirmed that the shipped font and each platform's text engine render U+2060 as zero width, and screen readers read the joiners." - small, listed not fixed; confirm on device.
- Skipped #4 (`reviews/646-medium.md`): "GalleryRoot is edge to edge now; only _reorder and the lock overlay got a safe area." - small, listed not fixed.
- Skipped #5 (`reviews/646-medium.md`): "LockOverlay uses a fixed SafeAreaEdges.Container while ContentHost beside it uses per-edge ContentSafeArea; in bar or rail mode the inset may be applied twice or not at all, and the hint margins (0,0,12,20) stack on it." - small, listed not fixed.
- review read: D:/ReadTheStupidText-worktrees/reviews/646-2-medium.md findings 5/5 "The new diagnostic lines cannot be read from the iOS simulator run they were added for." Important #1 and #2 applied.
- review read: D:/ReadTheStupidText-worktrees/reviews/646-2-check.md findings 3/3 "do not say which shelf page wrote them." No important finding.
- Listed, not fixed (small, from `reviews/646-2-medium.md` #3-#5 and `reviews/646-2-check.md` #1-#3, no fixer reason recorded): medium #3 `mode: rich` may make the first-run flow flaky; medium #4 the blank-cover marker logs nothing when loading a cover throws; medium #5 the marker does not catch partly blank picker cards; check #1 the `[Shelf]` lines do not name the page; check #2 `ApplyChromeAndTab` is 40 lines; check #3 `chrome-applied` is logged before the tabs are built.

#### Note

- `.github/scripts/test-map.mjs` was synced from the installed test-map skill (the drift test failed). The local `tools-selftests` did not finish (cut at 600 s while waiting for a quiet machine; `test-phone-lib` hit another session's emulator lease). `dino-tests`, `shared-tests`, `shared-windows-tests` and `scripts-node` passed.

#### Not yet verified

To lift into `docs/plan/unverified.md` (index pass):

- Remove the Slice 646 line that starts "[cloud] The locked portrait shelf header and Lock tab, the blank picker covers" (now checked on CI run 50935116624).
- Add under Slice 646: **You:** create one routine by hand on claude.ai (claude-b account) | open https://claude.ai/code/routines, New routine, Default environment, any name, save, never run it (cloud workers cannot be created from here until an environment exists)
