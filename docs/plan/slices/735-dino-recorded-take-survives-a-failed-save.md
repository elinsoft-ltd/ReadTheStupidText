### Slice 735 — Dino: a recording survives a failed save
**Product:** Dino

*Built, merged as PR #2553 (d0beb0d55, 2026-12-25); the Worker deploy is still to confirm (see Release order and Not yet verified).*

**Untried:** none

**Analytics:** `record_save_failed`, detail `<where>:<outcome>` (where `first`, `next`, `back_swipe`, `leave`; outcome `shown`, `retry_saved`, `retry_failed`, `left_unsaved`), book source and language: how often saving a take fails, and whether the take is saved in the end.

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Record.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**` (over 20 lines), `src/Dino/DinoReader.Core/RecordSaveRules.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs` (new) (over 20 lines), `.maestro/dino/record-save-fails.yaml` (new) (over 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `STORE.md` (under 20 lines), `src/Dino/DinoReader.App/RecordViews.cs` (under 20 lines), `PRIVACY.md` (under 20 lines)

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

## Built

Built as the slice says, in PR #2553.

- The rule lives in `DinoReader.Core/RecordSaveRules.cs` (new), so a test runs it; `RecordPage.cs` follows it: Next and Finish stay on the line when the save fails, with the message, **Try again** and **Not now**; the swipe back and every way of leaving follow Decisions 1 and 2; a good later take clears the failed one and its file. One rule for the waiting take: over a kept or overlapping clip a new take is always held as the New take (also over a failed one, which goes with its file) and replaces the old clip only by a commit; only a piece with no clip saves at once. "Old take" and "Keep the old one" show only over a clip. The iOS edge swipe is off while any take waits.
- The new words are in all 22 app languages.
- The `record_save_failed` event: `UsageEvent.cs`, the Worker rule (`worker/events/dino.ts`, `lists.ts`), its test (`worker/events.test.mjs`), and its row in `docs/analytics/events.md` (checked: it matches the catalogue style and the slice's Analytics line), the privacy page and `STORE.md`.
- The Debug hook is `record-state clips=fail-next-save` (no new command). The Maestro flow is `.maestro/dino/record-save-fails.yaml`.
- Device runs: Android emulator flow `record-save-fails` PASS on the final code (2026-12-25, head `80f6ae579`, the expect-log lines seen). The iPhone simulator gave no verdict: run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51826557543 never booted the simulator, and run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51847574008 stopped at first-run setup (the flow passes launch arguments to a running app, which did not arrive on iOS).

Fixed finding #1 (s735-check-local.md): src/Dino/DinoReader.App/RecordPage.cs, src/Dino/DinoReader.Core/RecordSaveRules.cs - tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs

Fixed finding #2 (s735-check-local.md): src/Dino/DinoReader.App/RecordPage.cs, src/Dino/DinoReader.App/RecordViews.cs, src/Dino/DinoReader.Core/RecordSaveRules.cs - tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs

Fixed finding #3 (s735-check-local.md): src/Dino/DinoReader.App/RecordPage.cs, src/Dino/DinoReader.Core/RecordSaveRules.cs - tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs

## Review

third review: redesign of the waiting take (RecordPage.cs, RecordViews.cs, RecordSaveRules.cs), replaces s735-check-local.md

Cloud review, high, on PR #2553: 1 important finding (a dismissed leaving dialog deleted the take) and one small finding promoted (the "Keep the old one" and Dino's voice buttons were dead while a take was unsaved). Both fixed; the check pass was clean. A later one-line flow fix (a wrong book id) had its own clean check pass.

#### Small review findings (not fixed)

1. `RecordPage.cs`: with an unsaved take on a page that is not visible, only `shown` is counted, no outcome.
2. `RecordPage.cs`: "Record again" over an unsaved take drops it with no `left_unsaved` count.
3. `RecordSaveRulesTests.cs`: the "Keep the old one" test covers only the slot's Drop, not the page's count and file delete.
4. `RecordPage.cs`: Undo of "Use Dino's voice" drops a held new take on another line and leaves its temp file (older than this slice; needs record, stop and Undo within 4 seconds).
5. `RecordPage.cs`: the edge swipe can turn on again if the page redraws while a save is in flight. The other redesign-review notes are in `s735-check-redesign.md`.
6. `RecordSplitTests.cs`: the source check of the saving rule would still pass if the condition were inverted.
7. `RecordPage.cs`: during a save from Next or Finish the recorder state stays idle and the wait overlay only shows after 500 ms, so Skip and Record again stay live for that time (`SkipAsync` and `StartRecordingAsync` do not look at `_busy`). Read in the code, not run.
8. `RecordPage.cs`: when a first take does not save, the dialog opens while the state is still `Stopping`, so the recording layout is what shows behind it. Read in the code, not run.

#### For CLAUDE.md

A two-choice system dialog returns false when dismissed (Esc, the system back), so the choice that deletes something must be the accept button, never the cancel one.

#### For README.md

None.

## Not yet verified

- [phone] iPhone: a failed save keeps the take with Try again, and leaving asks first. The simulator run was not repeated: the repo's iOS flows (`ios-landscape-record.yaml`, `ios-onboarding-phone.yaml`) say the simulator has no microphone, so it cannot record a take; this was not tried in this slice.
- [phone] iPhone edge swipe: with a new take waiting (saved or not), the swipe from the left edge does nothing, so the take is kept. One of the three data-loss faults; only an iPhone shows it.
- [session] The flow `record-save-fails.yaml` says in its header that it runs on the iOS simulator; it does not (launch arguments to a running app, and no microphone).
- [phone] The Windows head: Esc on the leaving dialog was not run.
- [session] The Leave without saving and Not now paths are covered by unit tests only, not by a flow.
- [cloud] The Worker rule for `record_save_failed` goes live with the Worker release; it must be live before an app version sends the event.

## Release order (read 2026-12-25, not run)

- PR #2553 merged with the skip-CI marker: no `release-dino.yml`, `dino-store.yml`, `privacy-in-step.yml`, `public-name.yml` run, and its Workers Builds check is `skipped`.
- A Worker without the rule drops `record_save_failed` and nothing else: `parseEvent` returns null (`worker/events/dino.ts:360`), the batch's other counts are written and the answer is 204 (`worker/events/batch.ts:139-141`), so the app removes the batch (`UsageQueueSender.cs:255`) and those counts are lost for good.
- The batch release does not deploy the Worker first: ClaudeSkills `skills/run-wave/batch-release.mjs` dispatches the workflows (line 693), then calls the Workers Builds deploy hook (line 719), and nothing waits for the deployment or stops the release when the hook fails. `release-dino.yml` dispatched by hand calls no hook.
- A merge to `main` without the marker also deploys the Worker through Workers Builds (seen on the docs merge `2a323f820`).
