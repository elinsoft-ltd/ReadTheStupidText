### Slice 646 — Dino iOS: seven simulator bugs found by Slice 561

**Product:** Dino

*Plan-cleanup check 2026-12-15: keep open, nothing built yet. Item 7 confirmed on origin/main: `git grep SystemTheme origin/main -- src` shows `SystemTheme.Raise` only in Platforms/Android/MainActivity.cs:105 and Platforms/Windows/App.xaml.cs:15, none under Platforms/iOS. Items 1-6 are simulator screenshots with no code change since; no waits, no outside events, all items are the slice's own work.*

*Plan-cleanup check 2026-12-16: keep open. Re-read origin/main: `git grep SystemTheme origin/main -- src` still shows `SystemTheme.Raise` only in Platforms/Android/MainActivity.cs:105 and Platforms/Windows/App.xaml.cs:15, none in Platforms/iOS, so item 7 is still open. Commits to src/Dino/DinoReader.App since 2026-12-15 (Slices 650, 655) touch other features, not these seven items. No waits; all seven are the slice's own work.*

*Status: planned (from the 2026-12-14-1531 feedback loop; the bugs were seen in Slice 561's iOS simulator runs on the 2026-12-14 nights and had no slice).*

Android and iOS are the same app: each fix checks Android shows the same screen right.

## Work items

- [ ] 1. Night reading page shows a cream background on iOS. Verify: sim screenshot in night mode, dark page.
- [ ] 2. Japanese back cover breaks the author name across lines. Verify: sim screenshot of a Japanese back cover, name on one line.
- [ ] 3. Store tab title is cut ("Books yo"). Verify: sim screenshot, full title.
- [ ] 4. Cream safe-area strips at top and bottom on iPhone 11 Pro Max. Verify: sim screenshot on that device, no strips.
- [ ] 5. Locked shelf is missing its header and the Lock tab. Verify: sim screenshot of the locked shelf.
- [ ] 6. First-run picker shows blank covers, and the voice-intro art spills past its frame. Verify: first-run flow screenshots.
- [ ] 7. No iOS caller of `SystemTheme.Raise`, so the app does not follow a system light/dark change. Verify: toggle appearance in the sim, app follows.

**Touches:** `src/Dino/DinoReader.App/` (pages, Platforms/iOS), `src/Shared/Sirous.Reading.Mobile.Shared/` (SystemTheme)
