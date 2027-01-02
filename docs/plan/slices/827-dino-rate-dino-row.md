### Slice 827 — Dino: a "Rate Dino" row at the end of Settings
**Product:** Dino

*In progress (wave 2027-01-02), draft PR.*

split-ok: the owner listed three things on 2027-01-01 and asked to "split the work into slices"; this row is useful without the lock (Slice 826) and the message (Slice 828).

**Priority:** 7 (owner, 2027-01-02: "these work are priority 7"); set in the night's `night-priorities.json`.

**Untried:** none

**Analytics:** `settings_row` on a tap of the row (`row` = rate_dino): how many people go to rate from Settings; the store page opening or failing is counted by the rating card's own events, reused.

**Touches:** `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateReminderSchedule.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/RateReminder*.resx` (over 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `tests/Dino/DinoReader.Tests/RateReminder/RateReminderScheduleTests.cs`, `tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs` (new), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.RateReminder.cs` (under 20 lines), `.maestro/dino/ios-settings-rate-row*.yaml` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)

## Decisions (the owner's order, 2027-01-01, word for word)

"2. A "Rate Dino" row in Settings."

"E. RATE DINO
- Keep today's card, words and timing (Slice 503). Nothing changes there.
- Add a "Rate Dino" row at the end of Settings. It opens the same place as the card's button. Tapping it also stops the card for good."

"Usage events: ... a tap on the Rate Dino row."

"STORES: don't send or change anything in a store until I say so."

**Decided by this session (2027-01-01); not the owner's words:**
- The row is the very last row of Settings, under "Report a problem" as the board draws it (on phones also under the new-books alerts card, which the board does not draw).
- The line under the title names the store of that device, as the board does for iPhone ("Opens the App Store"): "Opens Google Play" on Android, "Opens the Microsoft Store" on Windows.
- It opens the store through the card's own opener (`RateOpener.OpenAsync`: Dino's page on Google Play, the App Store's write-a-review page, the Microsoft Store's review box), inside the visit guard, so leaving for the store does not count as leaving the lock.
- "Stops the card for good" is the card's own stop mark (`dino.rate.stopped`), set at the tap, also when the store fails to open.

#### Design

Canvas copy: `docs/design/dino-reader/2026-12-30-store-plus-lock/` (version `1798845170-25f1`).

| Screen | Board | Link |
| --- | --- | --- |
| Settings, the "Rate Dino" row | `project/Settings.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-Settings |
| The rating card, unchanged (iPhone) | `project/RateIphone.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-RateIphone |
| The rating card, unchanged (Android) | `project/RateAndroid.dc.html` | https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe#artboard-RateAndroid |

## Work

- [x] **1.** Tests first: the row is last in Settings on Android, iPhone and Windows; a tap opens the same place as the card's "Rate Dino" button; after a tap the card never shows again; the card's words and timing (14 days, 10 opens, Slice 503) are unchanged.
- [x] **2.** The row, with the store's name under it, in every app language (Persian and Arabic included), usable with a screen reader.
- [x] **3.** `settings_row` with `row` = rate_dino (the Worker's closed list gains it), with its test.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Device, scripted, English and Persian: Android (the Play page opens), the iPhone simulator (the App Store link is asked for), the Windows VM (the Store's review box is asked for); after the tap, the Debug rate hook shows the card stopped.
- Screenshots of Settings with the row: phone, tablet, Windows, bedtime colours.

## Not in this slice

- The card itself (Slice 503) and any store listing.
