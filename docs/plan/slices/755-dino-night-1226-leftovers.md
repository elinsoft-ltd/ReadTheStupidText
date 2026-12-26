### Slice 755: Dino: leftovers from night 2026-12-26-0118

**Product:** Dino

*Planned by the feedback loop, 2026-12-26. Entry numbers are in [the note](../notes/2026-12-26-0118-feedback-loop.md).*

**Untried:** none

**Analytics:** none: fixes to checks, records and layout; no new screen, button or choice

**Migrations:** none

**Touches:** `.github/scripts/check-elinsoft-privacy.mjs`, `site/dino/privacy.html`, `tools/desktop-vm/CLAUDE.md`, `tools/phone/README.md`, `docs/plan/unverified.md`, `docs/plan/small-findings.md`, `src/Dino/DinoReader.App/StorePage.xaml`

## Work

- [ ] 1. The privacy check failed on `main` (runs 51865801663, 51922510765, 51925997910): the live elinsoft.co.uk text and `site/dino/privacy.html` change in different merges. Confirm it passes once PR #2602 is merged (run `privacy-in-step.yml`), and make the night's end rerun it, since `[skip ci]` merges never do. Verify: a green run on `main`.
- [ ] 2. The Microsoft Store picture `store-02-reading.png` shows the "This part has no sound" chip and a stray back arrow. Look at the picture first, then retake it. No store write without the owner's ask.
- [ ] 3. Shelf with six ages unlocked: the three-dot buttons cover the ends of cover titles (Slice 444 session). Reproduce, then fix. Verify: screenshot.
- [ ] 4. `tools/desktop-vm/CLAUDE.md` says the parent ring is held 3 seconds; the app says 2. Fix the doc and any check script that looks for "3 seconds".
- [ ] 5. Stale records after Slice 498 B2 merged: the S21 themed icon lines in `docs/plan/unverified.md` and `tools/phone/README.md`. Add the missing line for the splash picture not seen on the VM.
- [ ] 6. Two iPhone simulator passes of the final live checks ran on `b4fc7d534` (main plus two unmerged branches). Restore any `unverified.md` line removed on those passes and rerun it on a released build.
- [ ] 7. The final live checks ran no Dino phone flow: no debug build existed and the build hit the 10-minute limit. Run the flows with the build done first.
- [ ] 8. `docs/plan/small-findings.md` holds more than 10 lines added after 2026-12-23 that Slices 704 and 719 do not cover (744, 742, 740 and later blocks). Move them into this slice and fix them.
- [ ] 9. Page turn: the new page picture was blank for 3 frames in the Slice 480 recording and was accepted as app behaviour. Check on a device; fix or record why it is right.
