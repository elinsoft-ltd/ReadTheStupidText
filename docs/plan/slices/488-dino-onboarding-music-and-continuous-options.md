### Slice 488 — Dino: the onboarding's listening page offers the music and non-stop reading options
**Product:** Dino

*Replaced by Slice 598 (docs/plan/slices/598-dino-playlists.md), 2026-12-10; decided by the planning session, not by the owner, and flagged to them the same day. Why: Slice 598 removes the app-wide music switch this page would write (music is on or off per playlist) and the non-stop reading setting the yellow card points to ("Turn it on any time in Settings"). Nothing of this slice was built; do not start it. If the owner wants a first-run card for playlists, it is a new slice. Slice 596's lines about this slice (its "Follows up" line and its row note) no longer apply. The text below is history.*

*Plan-cleanup check 2026-12-10 (22:39): close as replaced by Slice 598. Read live: Slice 598 file is on origin/main (PR #1825 merged 2026-12-10T12:32Z) and its "Replaces" table lists 488's onboarding switch and card as "decided by this session, flagged to the owner". `user-says.mjs` finds no message from the owner that names 488 or confirms dropping it (only the 2026-12-10T12:24 pasted lock-screen brief for the playlists mock), so the replacement is the planning session's call, not the owner's own words. Slice 484 is built (#1821) but `OnboardingListenPage.cs` has no music code; items 1-6 are unbuilt and now moot. No work left in this slice; the open point is the owner's confirmation (Outstanding work line in the index block). Items 1-6 stay unticked as history.*

*Plan-cleanup check 2026-12-09 (22:12): keep open, not started, NOT ready. Start condition is Slice 484 BUILT; on origin/main its row is `planned (... no code built, no PR)` and `gh pr list --state all --head feat/s488` finds no PR, so the condition is not met (484's own start condition, 483, is met, which is not the same). The night driver picked 488 wrongly. Worktree `s488` (branch `feat/s488`, commit 716e966f8) is an ancestor of origin/main with a clean tree: no work in it, no PR, no remote branch. Items 1-6 unbuilt (`git grep -il music origin/main -- src/Dino` finds nothing). Do not start before 484 merges.*

*Plan-cleanup check 2026-12-09: keep open, not started. Slice 484 is now `planned (ready: start condition 483 met 2026-12-08; no code built)` on origin/main, so this slice can start only after 484 is built; `git grep -il music origin/main -- src/Dino` finds nothing, so items 1-6 are unbuilt. Slice 487 is still a planned row (starts after 482, 484), as the 2026-12-08 note says. No outside waits, no side items.*

*Plan-cleanup check 2026-12-08: keep open, not started. Slice 484 is still `planned (starts after 483)` on origin/main; `git grep -il music origin/main -- src/Dino` finds nothing, so items 1-6 are unbuilt. Slice 487 is still a `planned` row (starts after 482, 484) although this file calls it dropped. No outside waits, no side items.*

*Plan-cleanup check 2026-12-05: keep open, not started. Slice 484 (the start condition) is still `planned (starts after 483)` on origin/main, and `git grep -i music` finds nothing in `src/Dino`, so nothing in items 1-6 is built. Slice 487 is still a `planned` row in plan.md although this file calls it dropped; the row's "starts after 484, 487" should read "starts after 484". No outside waits, no side items to move out.*

*Planned 2026-11-29 from the owner's addition in RefineScope; not started. Reworked 2026-11-29 to the owner's Claude Design mock (ON1): the page offers the music switch and tells about non-stop reading; non-stop reading is not a choice here.*

**Touches:** `src/Dino/DinoReader.App/OnboardingListenPage.cs`, `src/Dino/DinoReader.App/OnboardingSteps.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `tests/Dino/DinoReader.Tests/OnboardingShapeTests.cs`, `.maestro/dino/first-run.yaml`.

**Starts after:** Slice 484 (music settings). (Slice 487 is not a start condition: the card only points to Settings and writes no non-stop setting. Slice 487 itself stays planned: the owner's mocks MU1, MU3 and MU4 show the non-stop setting in Settings, and this card's "Turn it on any time in Settings" needs it; recorded by the feedback loop 2026-12-08-1903.)

## Why

New parents should find the music and non-stop reading during setup.

## Decisions (owner, 2026-11-29)

1. "we need to add them in the on boarding! the loop and music should be options we show on the 1 page we read from the books." (Changed by decision 2: only the music is an option.)
2. Owner, 2026-11-29, Claude Design canvas (ON1): the onboarding Listen page shows only the music switch as a choice (heard at once under the page). Non-stop reading is not a choice in onboarding.
3. Owner, 2026-11-29, Claude Design canvas (ON1): a bright yellow card under the switch tells about non-stop reading ("Dino can keep reading: book after book, or the same one again, with the music never stopping. Turn it on any time in Settings."), with a slowly turning, glowing loop badge and a soft light sweep, both off under reduce motion.

## Work

- [ ] 1. On the onboarding page where Dino reads a book page (`OnboardingListenKind.Listen`, step 4), show the music switch ("Soft music while Dino reads", default on), writing the same setting as Slice 484's music page (MU2). Under it show the non-stop info card (no switch, no choice; it points to Settings). ~~The non-stop reading option (Off / Same book / Next book)~~ (the mock supersedes this: it is a card, not a choice, so this page writes no `dino.continuous.*` setting).
- [ ] 2. Turning music on there plays it under that page's read at the owner's loudness, so the parent hears it at once; turning it off stops it.
- [ ] 3. The info card's loop badge turns slowly and glows and a soft light sweeps across the card; both stop when the device's reduce-motion setting is on (the card then shows still).
- [ ] 4. The demo read is still not counted (`DemoReadCounting`). Continue still wakes when the page ends.
- [ ] 5. Android, iOS and the Windows head the same.
- [ ] 6. The onboarding flow script covers the music switch (on by default, off stops it, the pick shows in Settings afterwards) and that the info card shows.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section), board ON1 (`Onboarding.dc.html`, interactive: the switch works). Visual values (colours, sizes, the animation timings, copy) are read from that file, not repeated here. The canvas note `onb` ("the two options ... What is picked here") predates the owner's change and is superseded by ON1's caption.

- ON1 (1 frame): step 4 as today ("Step 4 of 5 · Listen", "Listen to Dino read", "Every character has its own voice, and Dino reads with feeling.", the demo page text) with one small block above Continue: the music switch row "Soft music while Dino reads" (on by default) and under it the bright yellow card "Dino can keep reading" / "Book after book, or the same one again, with the music never stopping. Turn it on any time in Settings." with the coral loop badge (slow turn and glow) and the light sweep. "Continue" stays where it was.
- The demo page text and the picture are stand-ins for the real demo page.

New strings (all languages; language rule, `src/Dino/DinoReader.App/CLAUDE.md`; layout never mirrors): "Soft music while Dino reads", "Dino can keep reading", "Book after book, or the same one again, with the music never stopping. Turn it on any time in Settings."

**Plan changed to match the mock (2026-11-29):**
- Item 1 no longer offers the non-stop option (Off / Same book / Next book); it shows the info card. Mock line: "It is not a choice here, since the demo is one page and no book ends; it points to Settings".
- Starts after: Slice 487 is dropped, 484 is kept (the card writes no non-stop setting).
- Old Design line ("follows the mock exactly") is replaced by the section above.

## Verification

- S21 and iPhone: fresh install, onboarding step 4 shows the music switch (on, music heard under the page) and the info card; turning the switch off stops the music and shows Off in Settings afterwards; with reduce motion on, the card is still.

#### Not yet verified

#### Follow-ups
