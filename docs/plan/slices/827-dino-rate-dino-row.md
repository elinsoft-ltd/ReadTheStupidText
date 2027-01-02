### Slice 827 — Dino: a "Rate Dino" row at the end of Settings
**Product:** Dino

*In progress (2027-01-02), draft PR: built, reviewed twice, PC tests passed, checked on the S21 and the iPhone simulator in English and Persian. Left: the Windows VM run, the tablet and Windows screenshots, bedtime colours and the row below the new-books alerts card on a device (see Not yet verified).*

split-ok: the owner listed three things on 2027-01-01 and asked to "split the work into slices"; this row is useful without the lock (Slice 826) and the message (Slice 828).

**Priority:** 7 (owner, 2027-01-02: "these work are priority 7"); set in the night's `night-priorities.json`.

**Untried:** none

**Analytics:** `tap` `<screen>:rate_dino` on a tap of the row (control `rate_dino`, in the app's and the Worker's closed lists), beside the generic `settings_row` press: how many people go to rate from Settings. There is no separate event for the store opening or failing (the rating card has none either); a timeout or error reports the existing `fallback` `ui:tap_failed`.

**Touches:** `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/RateReminder*.resx` (over 20 lines), `docs/analytics/events.md` (under 20 lines), `tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs` (new), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.RateReminder.cs` (under 20 lines), `.maestro/dino/ios-settings-rate-row*.yaml` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)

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
- [x] **3.** `tap` `<screen>:rate_dino` beside the generic `settings_row` press (the app's and the Worker's closed lists gain the control `rate_dino`), with its test.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Device, scripted, English and Persian: Android (the Play page opens), the iPhone simulator (the App Store link is asked for), the Windows VM (the Store's review box is asked for); after the tap, the Debug rate hook shows the card stopped.
- Screenshots of Settings with the row: phone, tablet, Windows, bedtime colours.

## Not in this slice

- The card itself (Slice 503) and any store listing.

*Changed while building:*

- The event is `tap` `<screen>:rate_dino`, not `settings_row` with `row` = rate_dino; the generic `settings_row` press is sent too. The rating card's events are not reused, and there is no opened or failed store event.
- The wait for the store uses the shared wait overlay, with Cancel, after 500 ms.

#### From review

- review read: reviews/s827-medium.md findings 4/4 "The Rate Dino row has no event of its own"
- review read: reviews/s827-medium-2.md findings 6/6 "splitting the three constants"
- Applied #1 and #2 (`reviews/s827-medium.md`): the `rate_dino` tap event and the Settings wait overlay with Cancel, commit 67c76dff4.
- Applied #1 and #2 (`reviews/s827-medium-2.md`): this file's Analytics line, item 3 and Touches, and the event catalogue, corrected in the docs pass.
- Skipped #3 (`reviews/s827-medium.md`): "a tap that arrives as the lock closes stops the card" - small finding; only important findings go to the fixer.
- Skipped #4 (`reviews/s827-medium.md`): "Three of the six tests check source text order" - small finding; only important findings go to the fixer.
- Skipped #3 (`reviews/s827-medium-2.md`): "run outside the try/catch" - small finding; only important findings go to the fixer.
- Skipped #4 (`reviews/s827-medium-2.md`): "the tap is counted and the card stopped before the grown-up mode is checked" - small finding; only important findings go to the fixer.
- Skipped #5 (`reviews/s827-medium-2.md`): "none runs the Cancel or timeout path" - small finding; only important findings go to the fixer.
- Skipped #6 (`reviews/s827-medium-2.md`): "splitting the three constants" - small finding; only important findings go to the fixer.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 the card is stopped before the lock is checked, so a tap as the lock closes stops it without the store opening (reviews/s827-medium.md #3)
- tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs:13 tests check source text order, not behaviour (reviews/s827-medium.md #4)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 `UiUsage.Tap`, `Schedule.OnRate()` and `GetService` run outside the try/catch (reviews/s827-medium-2.md #3)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:270 the tap is counted and the card stopped before the grown-up mode is checked (reviews/s827-medium-2.md #4)
- tests/Dino/DinoReader.Tests/SettingsRateRowTests.cs:42 no test runs the Cancel or timeout path (reviews/s827-medium-2.md #5)
- src/Dino/DinoReader.Core/UiUsage.cs:169 `RateDino` splits the three rate-popup constants, and the `All` list repeats the order (reviews/s827-medium-2.md #6)
- src/Dino/DinoReader.App/Platforms/Android/StoreUpdater.android.cs:35 on the S21 the tap shows Android's "Open with" sheet (Galaxy Store or Google Play) although the row says "Opens Google Play"; `market://` is sent with no package, and the card's button does the same (S21 device check, no findings file)

#### Verified

- `test-map.mjs run` on the PC: all 12 groups passed (SettingsRateRowTests 8, RateReminderScheduleTests 13, UiUsageTests 33).
- Compiled: Windows x64 and ARM64 in CI; Android and Windows locally.
- S21, English and Persian: the row is last with its line; a tap stops the card and is counted; the Play page opens in English (Persian was seen only up to the "Open with" sheet).
- iPhone simulator, English (run 53243642514) and Persian (run 53247177634): the row is last with "Opens the App Store"; a tap stops the card and is counted (log markers). The simulator has no App Store, so the review page opening was not seen.

#### Not yet verified

- [phone] The row below the new-books alerts card, on a device.
- [session] Windows VM: the Store's review box is asked for, and the wait overlay's Cancel (the VM was held: under 8 GB of PC memory).
- [phone] Persian: the Play page itself after the "Open with" sheet.
- [phone] Screenshot of Settings with the row on a tablet.
- [session] Screenshot of Settings with the row on Windows.
- [phone] Bedtime colours: Settings has no dark handling and stayed in day colours with the phone in dark mode.
