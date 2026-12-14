### Slice 646 — Dino iOS: seven simulator bugs found by Slice 561

**Product:** Dino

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
