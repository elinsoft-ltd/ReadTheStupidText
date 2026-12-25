### Slice 735 — Dino: a recording survives a failed save
**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** `record_save_failed`, detail `<where>:<outcome>` (where `first`, `next`, `back_swipe`, `leave`; outcome `shown`, `retry_saved`, `retry_failed`, `left_unsaved`), book source and language: how often saving a take fails, and whether the take is saved in the end.

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Record.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**` (over 20 lines), `src/Dino/DinoReader.Core/RecordSaveRules.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs` (new) (over 20 lines), `.maestro/dino/record-save-fails.yaml` (new) (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `STORE.md` (under 20 lines)

## What happens today (read on origin/main 4fff96e70, not run)

All in `src/Dino/DinoReader.App/RecordPage.cs`:

1. **Next (and Finish) lose the take.** `CommitTakeAsync` catches the failed save, shows "The recording didn't work" and keeps the take in `_take`, but returns normally. `NextAsync` moves on and `GoToAsync` sets `_take = null`.
2. **The swipe back in "Listen and change"** does the same (`SwipeBackAsync`: commit, then `GoToAsync`).
3. **Leaving** (`FinishUpCoreAsync`: Back, Done) commits the same way and then pops the page. The take file stays in the cache until the next opening deletes it (`DeleteStrayTakes`).
4. **A failed first take can overwrite a later good one.** `SaveFirstTakeAsync` keeps the failed take in `_take`; a second take that saves never clears it, so Next then saves the failed one over it. (Reported in `reviews/486-check-2.md`; confirmed here by reading `KeepTakeAsync`, `SaveTakeAsync` and `CommitAsync`: none clears `_take` on success.)

## Decisions (by the planning session, 2026-12-25)

1. A take that did not save is never dropped without the person choosing it. The page stays on that line, the take shows as the new take (it can be played), and a message says it was not saved, with **Try again** and **Not now**.
2. Leaving by Back, Done, Esc or the system back with an unsaved take asks **Try again** or **Leave without saving**. Only the second deletes it. The edge swipe is off while a take is unsaved, as it already is while recording.
3. A later take that saves replaces the failed one: the failed take and its file go.
4. An app that is closed or killed with an unsaved take is out of scope (the take is lost, as today).
5. No new screen; the system message box. Android, iOS and Windows share the page, so all three change together.

## Work items

- [x] 1. Next and Finish stay on the line when the save fails, with the message and Try again. The smallest end-to-end fix, with its test (the rule in `DinoReader.Core`, so a test runs it) and a Debug test hook that makes the next save fail.
- [x] 2. The swipe back and every way of leaving follow Decisions 1 and 2.
- [x] 3. A good later take clears the failed one (Decision 3), with a test that the good clip is the one saved.
- [x] 4. The new words in all 22 app languages.
- [x] 5. The `record_save_failed` event, its Worker rule, its test, and its lines in `events.md`, the privacy page and `STORE.md`. The Worker rule is live before an app version sends the event.

## Verification

`node .github/scripts/test-map.mjs run`; the new flow on the emulator and, through the queue (`tools/dino/ios-queue`), on the iPhone simulator: record, force a failed save, press Next, see the same line with the take, Try again, see it saved.

## Not yet verified

- The App code (`RecordPage.cs`) and the new Maestro flow `.maestro/dino/record-save-fails.yaml` were not built or run: the MAUI head and the device runs are not available in a cloud session.
- The Worker rule for `record_save_failed` must be deployed before an app version sends the event.
- The Debug hook is `record-state clips=fail-next-save` (no new command, so `DinoTestCommands.cs` is untouched).
