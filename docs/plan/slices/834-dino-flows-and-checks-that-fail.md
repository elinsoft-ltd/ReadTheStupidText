### Slice 834: Dino: flows, a Windows check and a test group that fail or may fail
**Product:** Dino

*Planned (2027-01-02), from bugs the helpers of the 2027-01-02 run found and no slice held. Not decided when it is built.*

**Untried:** none

**Analytics:** none: test scripts and test groups only

**Touches:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines). Open now in the same files: Slice 806 part D, Slice 826 part D and Slice 828 all regenerate .claude/test-map.json; merge it after theirs.

**A. The flows**
**Touches, part A:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines)
**Waits for:** none

- [ ] **A1.** `after-onboarding-shelf-store` (Android): likely the flow is wrong, as it marks its only shelf book paid and the shelf now holds only the family's books (Slice 805). No log of the failing step was read: run it, confirm, fix the flow or, if the app is wrong, write the bug here.
- [ ] **A2.** `ios-shelf-new-books`: **cause not known.** Runs 53233331416 and 53183584381 saw neither test book on the child's shelf, while the Android twin passes. First find out, from a run's screenshots, whether the app or the flow is wrong; then fix that one.
- [ ] **A3.** `ios-store-story-language`: the flow is behind the app. It asserts "Just arrived" right after the switch; do as the Android flow does (c31c7ce89: assert "Free books", then scroll). No failing log was read, so one run shows it.
- [ ] **A4.** Both `high-res-choice` flows give a slow first start only 60 s for `StoryTile`; raise it to 180 s. (They do not always wait 60 s: the phone flow passed in 55 s in all.)

**B. The Windows setup check and the test group**
**Touches, part B:** `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [ ] **B1.** `dino-onboarding-keys`, voice step: Slice 794 A2 passed 5 of 5 and closed it; it came back on 2027-01-02. The trace shows Enter taken on the voice page at 01:14:00, then nothing for 2 minutes and no crash (`D:/ReadTheStupidText-worktrees/_desktop-vm/s819-after/crash-evidence`), so the page stayed; why is not known. Add trace lines to the page's finish path, repeat the step until it fails, then fix app or check. Board card `readthestupidtext/bug-dino-onboarding-keys-voice-step`.
- [ ] **B2.** `dino-tests-2` passes the picker's 600 s limit on this PC (median 299 s, over 600 three times). Move test classes into `dino-tests-3` (median 18 s) or a fourth group until each group's median is under 200 s.

**Verification:** each flow passes twice; the Windows check passes 10 times in a row; three `test-map.mjs run` of the Dino groups end inside the limit, and GitHub's `suite` job still runs every test.
