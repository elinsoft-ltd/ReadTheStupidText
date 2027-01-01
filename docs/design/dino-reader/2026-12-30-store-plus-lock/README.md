# Dino store, Plus and lock (C1) (claude.ai canvas)

**Source:** https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe (uuid `b25abbe4-09a2-45ba-b5ec-1ce58d64d009`, version `1798593614-931e`), copied on 2026-12-30, byte for byte, with the artifact tools. `Question.dc.html`, `Lock.dc.html` and `canvas.json` (these three boards only) were copied again on 2027-01-01 at version `1798820917-0020` for Slice 807. The whole canvas (every board and `canvas.json`) was copied again on 2027-01-01 at version `1798845170-25f1`: the earlier boards were unchanged byte for byte, and the last two rows (grown-up lock ways, Rate Dino, message to people who already have the app; 14 new boards) were added.

**Covers:** Slices 774, 775, 777, 778 and 807.

**How to read it:** open the files in a text editor; each board is one phone screen. Refresh: read each `project/` file again with the artifact file tool, copy it over this folder, then update the slices' Design sections.

**Rules (owner, 2026-12-30):** where the two canvases of this day differ, `2026-12-30-store-plus-lock` (C1) wins. The canvases win on layout and wording, the owner's text (quoted in the slices) wins on behaviour. Prices and book facts in the boards are examples: the app always shows the store's own local price.

**Not built:** `PlusVoice.dc.html` (Dino Plus option B); the owner picked option A, `PlusLibrary.dc.html`.

## Boards

| File (in `project/`) | Title | Size |
|---|---|---|
| `Main.dc.html` | 1. Shelf, locked | 390 x 844 |
| `Preview.dc.html` | 2. Free preview, last page | 390 x 844 |
| `PreviewEnd.dc.html` | 3. End of the preview | 390 x 844 |
| `Lock.dc.html` | 4a. Lock, hold for 1 second | 390 x 844 |
| `Question.dc.html` | 4b. Lock, the question | 390 x 844 |
| `Book.dc.html` | 5. Grown-up book page | 390 x 844 |
| `Purchase.dc.html` | 6. Purchase | 390 x 844 |
| `Thanks.dc.html` | 7. After buying | 390 x 844 |
| `ShelfAfter.dc.html` | 8. Back on the shelf, locked | 390 x 844 |
| `PlusLibrary.dc.html` | A. The growing library | 390 x 1170 |
| `PlusVoice.dc.html` | B. Bedtime in your own voice | 390 x 1262 |
| `OnbNotify.dc.html` | Setup step 5, notifications (your approved screen) | 412 x 915 |
| `OnbStore.dc.html` | Tour, Store (your approved stop) | 412 x 915 |
| `OnbMenu.dc.html` | Tour, book options (your approved stop) | 412 x 915 |
| `SetupLock.dc.html` | Setup, new step before notifications | 412 x 915 |
| `SetupFinger.dc.html` | The phone's own fingerprint box | 412 x 915 |
| `LockFace.dc.html` | Lock with Face ID | 390 x 844 |
| `LockFaceNo.dc.html` | Lock, Face ID didn't work | 390 x 844 |
| `Settings.dc.html` | Settings, 2 new rows | 390 x 960 |
| `LockSettings.dc.html` | Settings, Grown-up lock | 390 x 844 |
| `RateIphone.dc.html` | Rate Dino, iPhone | 390 x 844 |
| `RateAndroid.dc.html` | Rate Dino, Android | 390 x 844 |
| `NewsBooks.dc.html` | Has old free books | 390 x 844 |
| `NewsPlus.dc.html` | Has Dino Plus | 390 x 844 |
| `UpgradeLock.dc.html` | After the update, first unlock | 412 x 915 |
| `PassMake.dc.html` | Make a passcode | 412 x 915 |
| `PassEnter.dc.html` | Lock with the passcode | 390 x 844 |
| `PassForgot.dc.html` | Forgot the passcode | 390 x 844 |

## Canvas notes (last two rows)

- New step: choose which ways are allowed and which is the default. All on, face or fingerprint is the default. At least one stays on. With no face or finger saved on the phone, that card is left out. Notifications becomes step 6. Measure: intro_step, plus a new lock_method_set event.
- Drawn by the phone, not by us. Cancel goes back to the two choices.
- Face ID starts by itself. The black box is the phone's own. Measure: gate_passed with a new method detail. The two buttons show only the ways that are on.
- Also shown after Cancel. Only the ways that are on are offered. If Face ID is the only one, the phone's own code opens it, so nobody is locked out.
- New: Grown-up lock, and Rate Dino. The other rows are today's rows. Measure: a tap on each new row.
- The same control as in setup. Turning Face ID on asks for it once. Measure: lock_method_set.
- For people who already have the app. Shown once, right after their first hold and sum on the new version. Same control as setup and Settings. Left without Continue: the sum stays, and it asks again at the next unlock. Measure: lock_method_set, with where = update.
- After the phone's own box, if passcode is on. 4 numbers, typed twice. Skip turns passcode off. The same page is used after the update and for Change passcode, without the step bar. Works here: type 4 numbers twice.
- First if passcode is the default. The two buttons show only the other ways that are on. After 5 wrong tries, wait 30 seconds. Measure: gate_passed and gate_wrong_answer with the method. Never the numbers.
- The phone's own box asks for the phone's code, then the parent makes a new passcode. With no code on the phone, the hold and the sum is asked instead.
- The card you agreed on 4 December, same words. Only for a parent, right after unlocking, after 14 days and 10 opens. Rate Dino opens the App Store's review page. Not now waits again. Don't ask again stops it for good.
- Same card. Rate Dino opens Dino's page on Google Play. Windows keeps its own version of this card. The Rate Dino row in Settings opens the same store page.
- Shown once, at the unlock after the lock question, so a parent never gets two pages in a row. New users never see it. The covers are the family's own old free books. Measure: a new changes_message event: ok or backup.
- Same message for a Dino Plus member, with no prices.
