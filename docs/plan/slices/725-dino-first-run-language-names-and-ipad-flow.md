### Slice 725 — Dino: first-run language names are cut off, and the iPad onboarding flow fails

**Product:** Dino

*Planned (new 2026-12-24, found by Slice 717 part C's device runs; no outside waits).*

**Untried:** the cause of item 2 is not known.

**Analytics:** none: a layout fix of an existing screen and a scripted flow, no new screen, button or choice.

**Touches:** `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `.maestro/dino/ios-onboarding-phone.yaml` (under 20 lines)

**Migrations:** none

**Overlaps:** Slice 701 part A also changes `FirstRunPage.xaml.cs` and `.maestro/dino/**` (no wait).

**Why.** Two faults seen while testing Slice 717 part C on 2026-12-24.

**What was seen.**
- On the S21's first-run language page "Nederlands" and "Українська" are cut off ("Nederlan...", "Українсь..."): 2 columns, font 16, `LineBreakMode.TailTruncation` (`src/Dino/DinoReader.App/FirstRunPage.xaml.cs:341`). Both names fit on the iPad.
- `.maestro/dino/ios-onboarding-phone.yaml` failed on the iPad Pro 13-inch simulator (run 51479202348): it waited for `.*Step [1-5] of 5.*` while the failure screenshot shows "Step 1 of 5 · Language" on screen. Run 51476343002 before it never got a macOS runner.

**Work items:**
1. [ ] Every language name on the first-run language page shows in full on the S21, in 2 columns and in any other column count the page uses on a phone.
2. [ ] Find why `ios-onboarding-phone.yaml` does not see the step text on the iPad Pro 13-inch, write the cause here, and make the flow pass there.

**Verification**
- [ ] `[phone]` S21, dev app only: the first-run language page shows "Nederlands" and "Українська" whole.
- [ ] `[cloud]` `dinoreader-ios-sim.yml` runs `ios-onboarding-phone.yaml` on the iPad Pro 13-inch and it passes.
