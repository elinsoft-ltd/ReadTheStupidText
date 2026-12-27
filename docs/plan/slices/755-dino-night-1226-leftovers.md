### Slice 755: Dino: leftovers from night 2026-12-26-0118

**Product:** Dino

*Plan-cleanup check 2026-12-26: keep open, not started. Items 1 and 3-7 and 9 are left, and item 2 is smaller (a clean picture already exists). Item 8 is moved to Slice 750. The wait on PR #2602 in item 1 is moved out to a `plan.md` Watch line.*

*Planned by the feedback loop, 2026-12-26. Entry numbers are in [the note](../notes/2026-12-26-0118-feedback-loop.md).*

**Untried:** none

**Analytics:** none: fixes to checks, records and layout; no new screen, button or choice

**Migrations:** none

**Touches:** `.github/scripts/check-elinsoft-privacy.mjs`, `site/dino/privacy.html`, `tools/desktop-vm/checks/_lib.ps1`, `tools/desktop-vm/checks/dino-keyboard.ps1`, `tools/desktop-vm/checks/dino-settings.ps1`, `tools/phone/README.md`, `docs/plan/unverified.md`, `src/Dino/DinoReader.App/TileOverlay.xaml`

*Touches corrected 2026-12-26: `StorePage.xaml` replaced by `TileOverlay.xaml` (item 3 is the shelf's three-dot button, not the store page); `tools/desktop-vm/CLAUDE.md` replaced by the three check scripts (item 4); `small-findings.md` dropped with item 8.*

## Work

- [ ] 1. Make the night's end rerun `privacy-in-step.yml`, since `[skip ci]` merges never run it. Verify: a night's end shows a run of it on `main`. The workflow runs on a push that touches the page or its check, weekly and by hand; the night's end is `run-all-waves` in ClaudeSkills (no mention of this check in ClaudeSkills Slice 605, read 2026-12-26).
  - State 2026-12-26: still failing. The newest run on `main`, 51935638865 (10:36Z), failed, like 51865801663, 51922510765 and 51925997910; `check-elinsoft-privacy.mjs` run by hand says paragraph 16 differs from the live page.
  - *Moved 2026-12-26 to a `plan.md` Watch line:* "confirm it passes once PR #2602 is merged" (a wait on Slice 596; PR #2602 is an open draft with conflicts).
- [ ] 2. The Microsoft Store picture `store-02-reading.png` shows the "This part has no sound" chip and a stray back arrow. No new recording is needed: Slice 480 items 2e and 2f fixed both, and its run 11 saved a clean shot, `D:\ReadTheStupidText-worktrees\_clips-s480-run11\store-02-reading.png` (1920 x 1080, no chip, no arrow; viewed 2026-12-26). Put it over `D:\DinoMarketing\store-listings\screenshots\dino\windows\store-02-reading.png` (viewed 2026-12-26: still the old one with chip and arrow) through a PR in the marketing repo; if the clips folder is gone, rerun `dino-store-shots`. No store write without the owner's ask.
- [ ] 3. Shelf with six ages unlocked: the three-dot buttons cover the ends of cover titles (Slice 444 session). Reproduce, then fix. Verify: screenshot.
- [ ] 4. Three comments in the VM check scripts still say the parent ring is held 3 seconds; the app says 2 (`Gate_HoldBody`): `tools/desktop-vm/checks/_lib.ps1:396`, `dino-keyboard.ps1:177`, `dino-settings.ps1:2`. Fix the comments. Checked 2026-12-26: `tools/desktop-vm/CLAUDE.md` already says "Press and hold for 2 seconds" and the scripts look for that name, so neither needs a change (the longer `$HoldMs` values are on purpose).
- [ ] 5. Add to `docs/plan/unverified.md` (Slice 498 block) the missing line for the splash picture not seen on the VM. *Done already, read 2026-12-26:* `unverified.md` holds no themed icon line any more and `tools/phone/README.md` says "Passed on the S21 2026-12-26".
- [ ] 6. Two iPhone simulator passes of the final live checks ran on `b4fc7d534` (main plus two unmerged branches): `ios-notify-ask-unlock` (222 s) and `ios-landscape-gate` (145 s), run 51847574008. Commit 947178bc1 removed their `unverified.md` lines (under Slice 709 and Slice 650) and neither is back on `main` (read 2026-12-26). Restore them and rerun both on `main` or a release tag; `unverified.md` has newer lines about the changed `ios-notify-ask-unlock` flow, so merge rather than duplicate.
- [ ] 7. The final live checks ran no Dino phone flow: no debug build existed and the build hit the 10-minute limit. Run the flows with the build done first.
- [x] 8. *Moved 2026-12-26 to Slice 750 item 5, which already asked for the same lines on `origin/main`.* Its branch has sorted them into its lettered parts, the 744, 742 and 740 blocks included (draft PR #2633, not merged). Old text: "`docs/plan/small-findings.md` holds more than 10 lines added after 2026-12-23 that Slices 704 and 719 do not cover (744, 742, 740 and later blocks). Move them into this slice and fix them."
- [ ] 9. Page turn: the new page picture was blank for 3 frames (0.1 s) in the Slice 480 recording and was accepted as app behaviour. Check on a device; fix or record why it is right.
