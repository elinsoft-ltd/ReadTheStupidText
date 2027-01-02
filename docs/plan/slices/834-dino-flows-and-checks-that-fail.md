### Slice 834: Dino: flows, a Windows check and a test group that fail or may fail
**Product:** Dino

*Built 2027-01-02 on PR #3086, not merged. Planned the same day from bugs the helpers of that run found and no slice held.*

**Untried:** none

**Analytics:** none: test scripts and test groups only

**Touches:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines; A2's log line), `src/Dino/DinoReader.App/Testing/TestStore.Books.cs` (under 20 lines; A2's fix), `.maestro/dino/dino-plus-page.yaml` (under 20 lines; A5). Open now in the same files: Slice 806 part D, Slice 826 part D and Slice 828 all regenerate .claude/test-map.json; merge it after theirs.

**A. The flows**
**Touches, part A:** `.maestro/dino/after-onboarding-shelf-store.yaml` (under 20 lines), `.maestro/dino/ios-shelf-new-books.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines), `.maestro/dino/high-res-choice-phone.yaml` (under 20 lines), `.maestro/dino/high-res-choice-tablet.yaml` (under 20 lines), `.maestro/dino/dino-plus-page.yaml` (under 20 lines)
**Waits for:** none

- [x] **A1.** `after-onboarding-shelf-store` (Android): likely the flow is wrong, as it marks its only shelf book paid and the shelf now holds only the family's books (Slice 805). No log of the failing step was read: run it, confirm, fix the flow or, if the app is wrong, write the bug here.
- [x] **A2.** `ios-shelf-new-books`: **cause not known.** Runs 53233331416 and 53183584381 saw neither test book on the child's shelf, while the Android twin passes. First find out, from a run's screenshots, whether the app or the flow is wrong; then fix that one.
- [x] **A3.** `ios-store-story-language`: the flow is behind the app. It asserts "Just arrived" right after the switch; do as the Android flow does (c31c7ce89: assert "Free books", then scroll). No failing log was read, so one run shows it.
- [x] **A4.** Both `high-res-choice` flows give a slow first start only 60 s for `StoryTile`; raise it to 180 s. (They do not always wait 60 s: the phone flow passed in 55 s in all.)
- [x] **A5.** Added while building (from Slice 829): `dino-plus-page` failed at the price-a-month line, which a person can scroll to; the flow now scrolls to it.

**B. The Windows setup check and the test group**
**Touches, part B:** `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [x] **B1.** `dino-onboarding-keys`, voice step: Slice 794 A2 passed 5 of 5 and closed it; it came back on 2027-01-02. The trace shows Enter taken on the voice page at 01:14:00, then nothing for 2 minutes and no crash (`D:/ReadTheStupidText-worktrees/_desktop-vm/s819-after/crash-evidence`), so the page stayed; why is not known. Add trace lines to the page's finish path, repeat the step until it fails, then fix app or check. Board card `readthestupidtext/bug-dino-onboarding-keys-voice-step`.
- [x] **B2.** `dino-tests-2` passes the picker's 600 s limit on this PC (median 299 s, over 600 three times). Move test classes into `dino-tests-3` (median 18 s) or a fourth group until each group's median is under 200 s.

**Built (2027-01-02, PR #3086):**
- A1: `after-onboarding-shelf-store` imports `good-enough` as the family's book; passed twice on the Android emulator.
- A2: passed twice on the iPhone simulator (runs 53303715620, 53307697533).
- A3: `ios-store-story-language` passed twice on the iPhone simulator (runs 53296830766, 53300922319).
- A4: both `high-res-choice` flows wait 180 s; each passed twice on the emulator.
- A5: the whole flow passed twice on the Android emulator.
- B1: `OnboardingVoicePage.cs` writes `Dino voice step:` lines to `window-trace.log`, and the check's failure message carries them. `dino-onboarding-keys` passed 10 times in a row on the Windows VM. The failure did not come back, so its cause is still unknown.
- B2: nine forced runs; medians: group 1 68 s (3441 cases), group 2 102 s (97), group 3 19 s (7357). GitHub's `suite` job passed (run 53297143908).

**Watch:** if `dino-onboarding-keys` fails at the voice step again, read the `Dino voice step:` lines in the failure message.

*Changed while building:*
- A2: the test hook was wrong, not the app. The test books carry live store ids, and a live list read before the launch arguments applied locked both (log: `total=2 onShelf=0`). `TestStore.Books.cs` now asks the fixture list first.
- A4: both `high-res-choice` flows also fetch `lang: en`. The app lists packs only for its own story languages, so the `fa` fetch failed.
- A5 was added (see above).
- B2: no split by class was enough, as `PremadeAudioTests` alone took 475 s one case after another. `dino-tests-2` is now that class alone with `--parallel all`, `dino-tests-3` every class the other two leave out.

*From review:* no important finding, so nothing was applied. The cloud review (PR #3086 comment, commit c778615db) had no findings; the second medium review, of the later fixes, had 4 small ones, none fixed.
- review read: D:/ReadTheStupidText-worktrees/reviews/s834-medium.md findings 4/4 "Read from code only, not run. Reach: test flow only, no user."
- Skipped #1 (`reviews/s834-medium.md`): "depends on the book it leaves pending" - small, and the review gate fixes only important findings
- Skipped #2 (`reviews/s834-medium.md`): "holds only until a live read still in flight lands" - small, and the review gate fixes only important findings
- Skipped #3 (`reviews/s834-medium.md`): "once per imported book" - small, and the review gate fixes only important findings
- Skipped #4 (`reviews/s834-medium.md`): "another group that picks the class" - small, and the review gate fixes only important findings

**Checks after the record above:** A2 passed its second iPhone run too (run 53307697533). A5: `dino-plus-page.yaml` itself passed twice on the Android emulator, its markers checked.

#### Not yet verified
- [phone] Nothing here ran on a real phone.
- [session] `high-res-limited-then-wifi.yaml` was not run.

#### Small review findings (not fixed)
- .maestro/dino/high-res-limited-then-wifi.yaml:36 still fetches the `fa` pack and likely fails the same way (read, not run) (reviews/s834-medium.md #1)
- src/Dino/DinoReader.App/Testing/TestStore.Books.cs:76 a late live read could still replace the fixtures (reviews/s834-medium.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.Books.cs:73 the list call also runs in `offline` and `liststall` modes, once per book (reviews/s834-medium.md #3)
- .claude/test-map.json:10 `dino-own` still runs `PremadeAudioTests` one case at a time (reviews/s834-medium.md #4)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:235 the Stop path and a dropped press write no trace line (reviews/s834-high.md #3)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:182 `StartAsync` is 35 lines; tools/test-test-targets.ps1:60 comment is stale (reviews/s834-high.md #5)


**Verification:** each flow passes twice; the Windows check passes 10 times in a row; three `test-map.mjs run` of the Dino groups end inside the limit, and GitHub's `suite` job still runs every test.
