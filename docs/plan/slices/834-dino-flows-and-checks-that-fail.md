### Slice 834: Dino: flows, a Windows check and a test group that fail or may fail
**Product:** Dino

*Planned (2027-01-02), from bugs the helpers of the 2027-01-02 run found and no slice held. Not decided when it is built.*

**Untried:** none

**Analytics:** none: test scripts and test groups only

**Touches:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines; A2's log line), `src/Dino/DinoReader.App/Testing/TestStore.Books.cs` (under 20 lines; A2's fix). Open now in the same files: Slice 806 part D, Slice 826 part D and Slice 828 all regenerate .claude/test-map.json; merge it after theirs.

**A. The flows**
**Touches, part A:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines)
**Waits for:** none

- [ ] **A1.** `after-onboarding-shelf-store` (Android): likely the flow is wrong, as it marks its only shelf book paid and the shelf now holds only the family's books (Slice 805). No log of the failing step was read: run it, confirm, fix the flow or, if the app is wrong, write the bug here.
- [ ] **A2.** `ios-shelf-new-books`: **cause not known.** Runs 53233331416 and 53183584381 saw neither test book on the child's shelf, while the Android twin passes. First find out, from a run's screenshots, whether the app or the flow is wrong; then fix that one.
- [ ] **A3.** `ios-store-story-language`: the flow is behind the app. It asserts "Just arrived" right after the switch; do as the Android flow does (c31c7ce89: assert "Free books", then scroll). No failing log was read, so one run shows it.
- [x] **A4.** (built in the cloud batch 1: both waits are 180000; no run needed) Both `high-res-choice` flows give a slow first start only 60 s for `StoryTile`; raise it to 180 s. (They do not always wait 60 s: the phone flow passed in 55 s in all.)

**B. The Windows setup check and the test group**
**Touches, part B:** `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [ ] **B1.** `dino-onboarding-keys`, voice step: Slice 794 A2 passed 5 of 5 and closed it; it came back on 2027-01-02. The trace shows Enter taken on the voice page at 01:14:00, then nothing for 2 minutes and no crash (`D:/ReadTheStupidText-worktrees/_desktop-vm/s819-after/crash-evidence`), so the page stayed; why is not known. Add trace lines to the page's finish path, repeat the step until it fails, then fix app or check. Board card `readthestupidtext/bug-dino-onboarding-keys-voice-step`.
- [ ] **B2.** `dino-tests-2` passes the picker's 600 s limit on this PC (median 299 s, over 600 three times). Move test classes into `dino-tests-3` (median 18 s) or a fourth group until each group's median is under 200 s.

**Built in cloud batch 1 (code written, runs left to the PC; items stay unticked):**
- A1: the flow now imports `good-enough` (not `three-little-pigs`, which the pretend store sells) as the family's book; `expect-log` changed to `HOOK import-test-book ok good-enough`. The failing step was never read: the PC run confirms.
- A2: cause still open. Added `# expect-log: HOOK import-test-book ok good-enough` to `ios-shelf-new-books.yaml`; note `dinoreader-ios-sim.yml` drops the expect-log lines on the simulator, so the hook result must be read from `Library/test-hook.log`.
- A3: `ios-store-story-language.yaml` asserts "Free books" after the switch, scrolls to "Just arrived" (speed 60, 60 s) and asserts it; the later scroll UP got speed 60 and 60 s.
- B1: `OnboardingVoicePage.cs` writes `Dino voice step:` lines to `window-trace.log` (Windows only: start begin, start result kind, alert shown/closed, skip pressed, skip got the guard, leave, done returned or threw). `dino-onboarding-keys.ps1` now puts the script notes and the last 15 voice-step lines into its final failure message; the "ended by itself" note carries a time. Not built here: the Windows code and the 10-run repeat. Suspects not fixed yet (no evidence): `StartAsync` awaits the recorder start with no time limit while holding the busy guard; `SkipAsync` waits for that guard.
- B2 (re-done on the PC): the cloud batch's move of eight classes only moved the problem (group 3 then 450 s to over 600 s). One class holds the time, `PremadeAudioTests`: 475 s on its own with its cases one after another, 453 s of it the 64 cases of `EveryMidBookStart_OfAJapaneseOrChineseRead_FindsItsClipsByPlace` (the other seven moved classes about 5 s together), so no split by class could get under 200 s. `.claude/test-map.json` now has `dino-tests-2` = `PremadeAudioTests` alone with xunit's `--parallel all` (no test code changed), `dino-tests-1` = classes A to L (unchanged), `dino-tests-3` = every other class. One run each on a busy PC (2027-01-02, other slices testing): group 1 68 s, 3441 cases; group 2 99 s, 97 cases (105 s in an earlier run by hand); group 3 25 s, 7350 cases; 10888 in all, the same as before. One run each, so not yet a median of three. GitHub's `suite` job runs the whole project when any of the three is picked.

**Verification:** each flow passes twice; the Windows check passes 10 times in a row; three `test-map.mjs run` of the Dino groups end inside the limit, and GitHub's `suite` job still runs every test.
