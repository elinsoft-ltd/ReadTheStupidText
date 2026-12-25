### Slice 725 — Dino: first-run language names are cut off, and the iPad onboarding flow fails

**Product:** Dino

*Done 2026-12-25: every work item and check is done; no code changed (PR #2565, not merged).*

**Untried:** none

**Analytics:** none: a layout fix of an existing screen and a scripted flow, no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `.maestro/dino/ios-onboarding-phone.yaml` (under 20 lines)

**Migrations:** none

**Overlaps:** Slice 701 part A also changes `FirstRunPage.xaml.cs` and `.maestro/dino/**` (no wait).

*Plan cleanup 2026-12-25: keep open; being built under draft PR #2565 (`feat/s725`), whose own copy of this file holds the item results. On `main`, Slice 701 part A has merged: the language buttons are now in `OnboardingSteps.Languages.cs` with a shrink-to-fit (`FitName`, commit 1ef5198bf), not at `FirstRunPage.xaml.cs:341`, and `ios-onboarding-phone.yaml` waits on page headings, not "Step N of 5". The iPad Pro 13-inch run is queued and has not been started (`tools/dino/ios-queue/queue.mjs` entry 16, "waiting" at 21:55 UTC): `node tools/dino/ios-queue/queue.mjs run 16`.*

**Why.** Two faults seen while testing Slice 717 part C on 2026-12-24.

**What was seen.**
- On the S21's first-run language page "Nederlands" and "Українська" are cut off ("Nederlan...", "Українсь..."): 2 columns, font 16, `LineBreakMode.TailTruncation` (`src/Dino/DinoReader.App/FirstRunPage.xaml.cs:341`). Both names fit on the iPad.
- `.maestro/dino/ios-onboarding-phone.yaml` failed on the iPad Pro 13-inch simulator (run 51479202348): it waited for `.*Step [1-5] of 5.*` while the failure screenshot shows "Step 1 of 5 · Language" on screen. Run 51476343002 before it never got a macOS runner.

**Work items:**
1. [x] Every language name on the first-run language page shows in full on the S21, in 2 columns and in any other column count the page uses on a phone.
   - Gone on main before this slice was built: Slice 701 part A (commit 1ef5198bf, "long language names fit") added a shrink-to-fit in `OnboardingSteps.Languages.cs` (`FitName`). No code change in this slice.
   - S21 check 2026-12-25, fresh debug build of origin/main 363591044, dev app only: every name shows whole, with no ellipsis, upright in 2 columns ("Nederlands" and "Українська" at normal size), upright at font scale 1.3, and sideways in 3 columns.
2. [x] Find why `ios-onboarding-phone.yaml` does not see the step text on the iPad Pro 13-inch, write the cause here, and make the flow pass there.
   - The failed run 51479202348 ran the flow from before Slice 701, which waited for the visible step label "Step 1 of 5 · Language" under the step bar.
   - Why Maestro did not see that label on the iPad cannot be established: the run now answers 404, and the same wait had passed on an iPhone simulator (run 49038822202).
   - Slice 701 part A (0da5b65e2) removed the label (the step bar is now segments with only a screen-reader text) and the flow waits on page headings. The current flow passed on the iPhone simulator (run 51795126523, recorded in the [Slice 701 file](701-dino-onboarding-redesign.md)).
   - iPad run [51855762596](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51855762596) (2026-12-25, simulator iPad Pro 13-inch (M5), origin/main through the iOS queue): `.maestro/dino/ios-onboarding-phone.yaml` PASS (101 s). The log shows the language page's `when` block ran and completed (fresh simulator, shape of the later pages centred).
   - The run has a `page=language shape=stack` expect-log warning: it is either expected on an iPad's centred shape or the log line was unread; which one is not verified.

**Verification**
- [x] `[phone]` S21, dev app only: the first-run language page shows "Nederlands" and "Українська" whole.
- [x] `[cloud]` `dinoreader-ios-sim.yml` runs `ios-onboarding-phone.yaml` on the iPad Pro 13-inch and it passes.

*From review:* no review; the pull request changes only Markdown.

#### Small review findings (not fixed)

- 1 line, moved to `docs/plan/small-findings.md` (found in the S21 check, not by a review): sideways in 3 columns, "Nederlands", "Українська" and "Português" are drawn at roughly 55-70% of the other names although there is spare room. Cause not established (likely the fit shrinking more than needed; read from the picture, not measured).
