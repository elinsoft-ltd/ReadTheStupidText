### Slice 766 — Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

**Product:** Dino

*In progress (2026-12-29, owner ask), high priority. Items 1, 2, 3 and 5 done: the server fix is live and a Dino book played on the real Sonos, started from the Sonos app on the S21. Item 4 (the "wasn't added" message after Connect) is built for Android; only an app release can show it on the real Sonos. Items 6 and 7 (owner decisions of 2026-12-29, at the end of this file) and the worker test of item 8 are merged as PR #2755 (495137b55); #2740 (aa114a07a) and #2748 (d68a9224b) are merged too. The Worker is live with #2755 (Cloudflare deployment 93b501a8 of main 089cc9801, 2026-12-29 15:32 UTC); no Dino release carries the app part yet. Open: items 4 and 8, on the real Sonos with that release.*

Owner, 2026-12-29, after four failed tries with his own Sonos: "I tried it. dino does not work on sonos. it shows something went wrong", "how come it passed the tests when it is clearly broken", and: give it to the night run, test it with the S21 on the real Sonos, not on our test servers.

**Done means:** a Dino book is heard or shown playing on the real speaker, started from the Sonos app on the S21. Worker tests, a clean log, a connected account or an opened Link screen do not close this slice. Until a book plays, its status is never "built".

**Untried:** items 2 to 5 below on the real Sonos. The causes are read from the logs, the code and the Sonos docs.

**Analytics:** the login refusal reasons of PR #2740 (`sonos_link` details `login_missing`, `login_partial`, `login_other_home`, `login_old_token`). Item 4 counts how the link ended in the app: `screen` with `sonos_link:result_returned`, `sonos_link:result_failed` or `sonos_link:callback_opened`. The Worker's allow list (`worker/events/lists.ts`) must be live before the app release, or these counts are dropped.

**Touches:** `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-soap.ts`, `worker/sonos-fault-usage.ts`, `worker/sonos-link.test.mjs` (all in PR #2740), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/SonosResult.android.cs` (over 20 lines, new), `src/Dino/DinoReader.App/App.xaml.cs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.Core/SonosLink.cs` (over 20 lines), `tools/emulator/sonos-caller/**` (over 20 lines, new), `tests/Dino/DinoReader.Tests/**` (under 20 lines, only if item 4 needs it), `docs/plan/slices/759-dino-sonos-answers-get-user-info.md`, `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `docs/analytics/events.md` (under 20 lines). Items 6 to 8: `worker/sonos-link.ts` (over 20 lines), `worker/sonos.ts` (under 20 lines), `worker/sonos-fault-usage.ts` (over 20 lines), `worker/sonos-link.test.mjs` (over 20 lines), `worker/sonos.test.mjs` (under 20 lines), `worker/sonos-fault-usage.test.mjs` (over 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `site/dino/sonos-link.html` (under 20 lines, only if needed), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/SonosLink.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines)

#### What is known

- **Linking finishes on our side.** 2026-12-29 at 06:54 and 07:05 UTC: `app_link`, `confirm_ok`, `token_ok`, `account_reported`, no fault. Sonos still showed "something went wrong", and Dino did not work on it.
- **Browsing is refused.** Every recorded `Client.AuthTokenExpired:getMetadata` fault since 2026-12-28 13:30 UTC came from IE (likely Sonos's cloud), also 15 seconds after a fresh token (`token_ok` 13:32:25, fault 13:32:40). Answered calls leave no row.
- **Likely cause 1, server (PR #2740):** our code drops a login with no private key. The Sonos docs say the key is for refreshing and is not to be expected in every request; their browse example has the token and the household only. Not proven: what the refused requests held.
- **Possible cause 2, Android app:** the Sonos docs want the partner app to finish with a result (extras `com.sonos.MusicServicesWizard.extras.callbackPath`, `.code`, `.state`). Dino opens the callback address on every platform (`SonosLinkPage.OpenSonosAsync`). See Slice 479 item C2.
- **Why the tests passed:** every worker test sent the private key, the app flows stop at the Link screen, and the real S21 checks were written down as failed or not run while the slices were closed as built.

#### Work

- [x] 1. **Reproduce, before any change is live.** S21, the installed Sonos app (`com.sonos.acr2`), the owner's Sonos. Open Dino in the Sonos app, then remove it, add it again and Connect. Save screenshots, logcat for Sonos and `uk.sirous.dinoreader`, and the `dino_usage` rows of the same minutes. Write here what each step showed.
  - Run of 2026-12-29 (times UTC): S21, Sonos 92.01.7, released Dino 1.150.9.
  - 09:40:46, opened the existing Dino in Sonos: the shelves never load, "Your Dino: Kids Books & Stories account access has expired" / "Reauthorize your account to access this service." Server: two `sonos_fault Client.AuthTokenExpired:getMetadata` from IE at 09:40:47.
  - 09:42 to 09:45, removed Dino, added it, and Authorise opened Dino's Link screen (09:43:20); Connect, grown-up gate, OK at 09:45:09. Server: `app_link` 09:43:11, `confirm_ok` 09:43:55 (sent before the gate), `token_ok` 09:43:59, `account_reported` 09:44:03, plus the normal waiting rows (`token_retry`).
  - 09:45:10, Sonos showed "Dino: Kids Books & Stories wasn't added" / "Something went wrong. Please try again."; after Done, Dino was nevertheless listed with one connected account.
  - 09:46:52, opened the newly added Dino: the same "access has expired" sheet. Server: two more `Client.AuthTokenExpired:getMetadata` from IE at 09:46:53. Nothing was browsed or played.
  - Phone log: Sonos starts Dino with a VIEW of `https://dino.elinsoft.co.uk/...`; whether for a result is not visible. Dino goes back by opening `sonos-2://x-callback-url/addAccount?state=..&code=..`. Sonos then logs "Deeplink failure. No Deeplink registered that matches", "onAppLinkResult: app link failed; no fallback", "Failed to set the AppLink result:", and HTTP 400 on its own `.../integrations/uk.sirous.dinoreader/authorization` call.
  - Reading of it: two separate failures. Browsing is refused by our server although the link finished (likely cause 1, item 2). For the message after Connect, `onAppLinkResult` points to Sonos waiting for an activity result, which supports possible cause 2 (likely, not proven; item 4).
  - Evidence, local only: `run-all-waves/2026-12-28-1931/s766/item1/` in the worktrees folder.
- [x] 2. **Put the server fix live.** The real Sonos talks only to the live Worker, so the fix cannot be tried on it before it is deployed. Review and merge PR #2740 through the usual gate, then check that Workers Builds deployed that commit: a skip-CI merge does not deploy by itself.
  - PR #2740 merged 2026-12-29 10:03:46 UTC (aa114a07a). A Workers Builds run of `main`, started through the repo's deploy hook at 10:06:07 UTC, ended with success at 10:06:51. The build answer names the branch, not the commit; aa114a07a was the head of `main` then, so that it built that commit is inferred.
- [x] 3. **Try again on the real Sonos:** open Dino, browse a language, open a book, play it, and see the play position move for at least 30 seconds. If browsing is still refused, read the reason (`index=dino_usage platform=sonos detail=login_* | stats count by detail, country`), fix what it names and repeat items 2 and 3.
  - Run of 2026-12-29, 10:07 to 10:17 UTC, with the fix live and no relink: Dino opens on the real Sonos, and its shelves, the story languages, English and Free stories (four books) load with no error. The "access has expired" sheet is gone.
  - **Playing, three tries the same day (UTC),** all "The Lion and the Mouse", English, Play now from the row menu, with nothing else playing:
    - 10:54:20, volume 9: played from 10:54:27, went to paused at 14 s (10:54:39.6).
    - 11:06:52, volume 7: played from 11:06:54, went to paused at 23 s (11:07:17.1).
    - 11:14:58, volume 1, the speaker's own state read about once a second: **played from 11:15:02 to 11:16:34, position 0:00 to 1:32 of 4:54, status OK on every reading,** and stopped only because the run paused it. This is the 30 seconds the item asks for.
  - **Why the first two stopped is not known.** No tap by the run, no error text, no playback fault in the phone log, and the audio file is sound (served with ranges, no decode error, no long silence). Someone at home pausing it fits, and so does a stop we did not see: the speaker itself was not recorded in those two runs, and the server's request logs could not be read (the read-only token is refused there). If it happens again, record the speaker as item 5 says.
  - `dino_usage`, asked 11:21 UTC: since the deploy no `Client.AuthTokenExpired:getMetadata`, also not after the new link of 10:22. No row of any kind from the play and none newer than 11:07:30, so a late `book_listened` row is still possible; it is not proven that the speaker reports what was listened to.
  - Evidence, local only: `run-all-waves/2026-12-28-1931/s766/item3-play/`, `item3-play2/`, `item3-play3/` in the worktrees folder.
  - `dino_usage`, 10:06 to 10:30 UTC: no `Client.AuthTokenExpired:getMetadata` and no `login_*` row after the deploy at 10:06:51. The newest row was from 10:22:10, so later ones may not have arrived. Also four `Client.ItemNotFound:getExtendedMetadata` from IE at 10:08, not looked into.
- [x] 4. **The message after Connect.** If Sonos still says Dino "wasn't added", read from logcat how Sonos starts Dino and what it waits for, then hand the result back the way the docs describe, on Android. Only if item 3's evidence shows it is needed; it ships with an app release.
  - Needed. Relinked 2026-12-29 10:20 to 10:24 UTC with the server fix live: Sonos still says "Dino: Kids Books & Stories wasn't added" / "Something went wrong. Please try again."; the account is listed all the same and the shelves load afterwards.
  - How Sonos starts Dino (`dumpsys activity activities` while the Link screen was open): for a result (`resultTo` is Sonos's main activity), with a VIEW of our https link, inside Sonos's own task. Dino opens the callback address instead of returning a result; Sonos then logs "No Deeplink registered that matches", "onAppLinkResult: app link failed; no fallback" and HTTP 400 on its own authorization call.
  - Evidence, local only: `run-all-waves/2026-12-28-1931/s766/item4/` in the worktrees folder.
  - **The contract** (https://docs.sonos.com/docs/add-app-authentication, *Constructing callback URL for Android app*): "On Android devices, instead of a callback URL, you use intents." Three required string extras, read by Sonos in `onActivityResult`: `com.sonos.MusicServicesWizard.extras.callbackPath`, `.code`, `.state`. A return code above 0 makes Sonos read `.errorMessage`. iOS keeps the callback URL.
  - **Design.** Android only, in `SonosLinkPage.OpenSonosAsync` after the grown-up gate: when the activity showing this page was started for a result by a Sonos app (`CallingActivity`'s package starts with `com.sonos.`), set `Result.Ok` with an intent holding the three extras, take the Link page off the stack, then finish that activity. In every other case (opened from a browser, no caller, iOS, Windows) open the callback URL as today.
    - The values come from the Worker's callback URL, split in `DinoReader.Core/SonosLink.cs` (pure, unit-tested): `code` is its `code` parameter; `state` is its `state` parameter decoded once, otherwise unchanged; `callbackPath` is the path of the URL (`/addAccount`). A callback missing one of them gives nothing, and the URL is opened as today.
    - The docs do not say outright whether `callbackPath` is the path or the whole base address. The path is chosen because the page says to extract it from the `redirect_uri`, and Sonos's own `state` carries `callbackPath=/addAccount`. Only the real Sonos can confirm it.
    - Finish the activity that hosts the page, not whichever is current: Sonos starts Dino inside its own task, so a second Dino activity can be alive in the same process. A refused gate keeps the retry as it is. Opening Dino from the launcher afterwards must work.
  - **How it is checked:** the split by unit tests; the hand-back on an emulator with a small caller app whose package starts with `com.sonos.`, which starts the link for a result and logs what comes back. The real Sonos can show it only once an app release holds the change (the rules allow only the released Dino on the S21), so this item stays open until then.
  - **Built** (PR #2748). Emulator run of 2026-12-29, 11:47 to 11:54 UTC, Debug build of e228a417b with the caller app `tools/emulator/sonos-caller`: the Link screen shows at once and all three extras come back (`result code=-1 extras=3`), with Dino closed and with Dino already open; afterwards the launcher shows the ordinary shelf and the grown-up lock holds; a rotation keeps one Link screen; a link with no Sonos caller still opens the callback address. No crash. Back does not leave the shelf, as Decision 169 wants, so leaving without connecting brings Sonos no result until Dino is closed.
  - **Left:** step 10 of the repeatable check, on the real Sonos with the first released Dino that holds this change. It also shows whether `callbackPath` is meant as the path.
  - **Done on the real Sonos, 2026-12-30** (S21, Dino 1.150.16 from Play): the hand-back with the path as `callbackPath` is accepted; Sonos showed "Setup complete - You're all set" (see item 8).
- [x] 5. **Keep it proven.** Write the S21 steps down as a repeatable check, with its command or exact steps, so the next Sonos change runs it before a slice is closed.
  - The steps are under *Repeatable check on the real Sonos* below, written from the 11:14 run. That run read the speaker with a small local script, which is not in the repo; the steps name the two questions it asked.

#### Repeatable check on the real Sonos

Run it before closing any slice that changes `worker/sonos*` or the app's Sonos link. S21 with its lease (`tools/phone/lease.ps1`), released Dino, *Rules for the runs* below. Coordinates are for the S21 (1080 wide) and Sonos 92.01.7: read the screen first if either changed.

1. **Two ways to read the play state.** On the phone, with the Sonos app open: `adb -s <serial> shell dumpsys media_session`, the Sonos entry's `state` and `position`. On the speaker itself (better, it also shows a stop the app did not cause): the read-only UPnP questions `GetTransportInfo` and `GetPositionInfo` to `http://<speaker>:1400/MediaRenderer/AVTransport/Control`. Never write the speaker's address in this repo, and send the speaker nothing else. Read for a minute: paused or stopped, and the position unchanged. Otherwise something is playing: wait.
2. Note the volume, the track position and the number of tracks in the queue.
3. Record the state once a second to a file for 300 seconds, and logcat to another.
4. Open Sonos (`com.sonos.acr2`, wait 4 s), then the mini player (321,1867), and set the volume to 1 or 2 with the slider (y=2093). Go back to the home screen.
5. Open Dino, English; swipe 540,1400 to 540,500; tap "Free stories" (wait 5 s). Shelves that do not load, or "access has expired", are a fail.
6. On a book's row tap "More menu" (996,800), then "Play now" (330,780). Tap the mini player once and touch nothing more. Screenshots at 10, 25, 40 and 90 seconds.
7. **Pass:** the record shows playing, the screenshots show the Dino book, and the position grows for at least 30 seconds. If it stops by itself, do not press play; go on recording for 20 seconds and keep the lines.
8. Put it back: pause, swipe only the Dino row out of the queue (700,1411 to 250,1411), move the owner's track to its old position, and the volume last. The last reading must match step 2.
9. Ask `dino_usage` for the same minutes (`platform` `sonos`): no `Client.AuthTokenExpired:getMetadata`.
10. **Only when the link changed:** remove Dino in Sonos, add it again, Connect, pass the grown-up gate. Pass: Sonos says it was added. Do it twice: with Dino closed, and with Dino already open in the background.

#### Rules for the runs

- The live server and the owner's own Sonos, never a stand-in, a mock or the workers.dev address.
- Take the phone with its lease, use the released Dino, and never clear its data.
- Change nothing in the Sonos app but the Dino service: no other service, room, queue or speaker setting.
- Before playing, see that nothing else is playing. If something is, wait: do not interrupt it. Play at a low volume, stop the book after the check and put the volume back.
- Send nothing to a store and change nothing in the Sonos developer portal; write a needed portal change down as an owner step.
- If the S21 or the Sonos cannot be reached, say so at once with the exact error, leave this slice in progress and close nothing.

#### Verification

- Item 3's screenshots of the book playing on the speaker, with the time, and the `dino_usage` rows of the same minutes: no `Client.AuthTokenExpired:getMetadata` after the new link, and a `book_listened` row from the speaker if the reporting address is active.
- `node --test "worker/*.test.mjs"` and `npm run typecheck`.

#### Review

- Review 1 (high), `reviews/s766-high.md`: 0 important, 5 small. #2 (the four `login_*` details were missing from the event catalogue) is fixed in `docs/analytics/events.md`; the other four are listed below, not fixed.
- Checks: `npm run typecheck` passed locally; the Worker tests passed in GitHub's `test-downloads` job on 379ca06b4.
- Second pull request (#2748), review 1 (high), `reviews/s766-result-high.md`: 2 important, 6 small. Both important ones fixed: with Dino already open, the Sonos link opened in the hidden first window (now handed over once the new window is ready, `MainActivity.OnPostCreate`); and how the link ended sent no event (three added).
- Second pull request, review 2 (medium, the fixes only), `reviews/s766-result-medium.md`: 0 important, 2 small.
- Second pull request, checks: 13 of 14 test groups passed on GitHub for e228a417b. The 14th (`scripts-node`) failed on a line number cited in `.github/scripts/test-map-selftests.test.mjs`, which is wrong on `main` too; corrected here (283 to 285), and that file's 39 tests pass.
- Second pull request, check pass on that line and the caller app's README, `reviews/s766-result-check2.md`: 0 important, 2 small (one is this file's merge with `main`, done with the merge).
- Third pull request (#2755, items 6 to 8), cloud review, `reviews/s766-applink-high.md`: not complete (the review skill was not available there), 4 small, judged again on the PC.
- Third pull request, review 1 (high), `reviews/s766-applink-pc-high.md`: 2 important, 4 small. Both important ones fixed: a passed grown-up gate was remembered, so a child could retry later; and an opening the phone answered with false closed the page with no retry. The return address now has the documented order (`code`, then `state`).
- Third pull request, review 2 (medium, the fixes only), `reviews/s766-applink-pc-medium.md`: 0 important, 5 small. #3 (a contradiction in this file) corrected; the others are listed below.

*For the index pass (lifted 2026-12-29):* `worker/CLAUDE.md`: a slice that changes `worker/sonos*` or the app's Sonos link is not closed before the *Repeatable check on the real Sonos* of Slice 766 has passed.

*From review:*

- review read: reviews/s766-high.md findings 5/5 "A missing key no longer makes it null; only a missing or empty token or household does."

#### Built (items 6 to 8, batch 1, 2026-12-29)

**Docs re-read 2026-12-29** (add-app-authentication, getapplink, getdeviceauthtoken on `docs.sonos.com`; the cloud session could not reach them, the PC could):
- `appUrl`: all five of `scope`, `client_id`, `response_type=code`, `state`, `redirect_uri` are required, 2048 characters at most; `state` and `redirect_uri` pass unchanged through the whole process.
- iOS return: `sonos-2://x-callback-url/addAccount?code=<code>&state=<state>` (optional `nickname`, `errorCode`, `errorMessage`).
- Android return: no callback address but an activity result with the extras `callbackPath`, `code` and `state`; every example's `callbackPath` is `/addAccount`, the path of `redirect_uri`, as item 4 built it. A result code above 0 is an error; ours is Android's `Result.Ok` (-1).
- Next route if the real add still fails on Android: the docs' examples use an explicit-intent `appUrl` (`x-sonos-android-app://<package>?S5ActivityName=<activity>&version=sonos-v1&S5AppMinVersion=<n>&...`); ours is an https link, which already opens Dino on the S21.
- Portal precondition, not checked: OAuth selected for the integration and Application Link authentication enabled in the version manager.

**Not documented (or not proven), never to be read as facts:**
- the values of `scope` and `client_id` for this service (the pages show examples only): `mcs` and `uk.sirous.dinoreader` are what the Sonos app logged on the S21 (item 1);
- what the `code` of the callback must equal (we hand back our own link code, the one `getDeviceAuthToken` is asked with);
- how Sonos treats the not-yet answer (`NOT_LINKED_RETRY`): how often it asks again and for how long. The Worker still gives it until the confirm.
- any encoding rule for the parameters, and what the Android manifest or link verification must hold.

**Worker** (`worker/sonos-link.ts`, `sonos-fault-usage.ts`, `sonos.ts`):
- `appUrl` is the link page with `code`, `scope=mcs`, `client_id`, `response_type=code`, `state` and `redirect_uri`, each percent-encoded once and then XML-escaped once. `state` is the callback's `state` decoded once (a plus stays a plus); `redirect_uri` is the callback without query or fragment. The `deviceLink` `regUrl` keeps the old address with only `code`. The page (`site/dino/sonos-link.html`) and the app read `code` and ignore the rest, so the site file did not change.
- `getAppLink` refuses a callback with no readable state (none, empty, broken percent sequence) like a bad callback.
- The confirm's hand-back is `redirect_uri?code=<code>&state=<state, encoded once>` (the documented order). A pending row whose callback has no readable state (a link started before this deploy) keeps the old shape. The Worker's order is unchanged (token waits for the confirm), so a released app that confirms before the gate still works. No database change.
- Refusal rows: `sonos_link` detail `refused:<call>:<reason>`, closed list in `REFUSAL_REASONS` (`app_link`: `no_household`, `bad_callback`, `no_state`, `unavailable`; `confirm`: `bad_request`, `not_subscription`, `subscription_inactive`, `unknown_link`, `rate_limited`, `unavailable`; `token`: `bad_request`, `not_linked`, `unavailable`). They are written beside `confirm_refused` and `token_failed`, production only (the same `recordLinkStep` rules: no dataset, telemetry off or a 99.0.0 build writes nothing), and hold no address, code, state or household.
- `getUserInfo` is already built and live (PR #2726, `worker/sonos/account.ts`). Checked by its tests in `worker/sonos-link.test.mjs` ("getUserInfo names the linked home by one opaque id ...", "getUserInfo and reportAccountAction with no login ..."); not rebuilt.

**App** (`SonosLinkPage.xaml.cs`; builds for Windows on the PC): Connect takes the Sonos host (`SonosResult.WaitingHostOf`) first, then asks the grown-up gate on every press (a passed gate is not remembered, so a child cannot retry after the grown-up leaves), then sends the confirm inside the loading wait, then hands back. A gate that is left or failed sends no confirm and leaves the page usable. An opening that fails, or that the phone answers with false, is a failed hand-back: the page stays, offers Try again, and keeps the callback, so the next press asks the gate and retries without a second confirm. `_done` is set only when it worked. `handback` (`screen` `sonos_link:handback`) is counted once per link when the return starts, on the Android result route and the opened-address route (iOS and Android alike).

**Tests run here:** `worker/sonos-link.test.mjs` 94 of 94, `worker/sonos-fault-usage.test.mjs`, `worker/events-ui.test.mjs`, `worker/sonos.test.mjs` all pass, `npm run typecheck` passes; the Dino classes `SonosLink*` and `UiUsage*` (128 tests) pass. New tests: an iOS, an Android and an encoded-separator callback through `getAppLink` and the confirm (fields, order, state byte for byte, hand-back address = `redirect_uri` plus `state` and `code`), a callback with no state, the old-shape fallback, the compatibility of a confirm-before-token order, every refusal reason, and the `handback` event on both sides (Worker list test, `SonosLinkWiringTests` for the app's order: gate, confirm, hand-back, one `handback`).

**Emulator check, 2026-12-29, 14:05 to 14:10 UTC** (Debug build of the fixed code, caller app `tools/emulator/sonos-caller`), 14 of 14, no crash: Connect shows the grown-up gate before anything is handed back; a refused gate keeps the page with Try again and the retry asks again; after the gate the caller gets `result code=-1 extras=3`; with no Sonos caller the opening fails (`ActivityNotFoundException`), the page stays with its error line and Try again, and once the lock is back the retry asks the gate again. The iOS head was not run.

**Finished adds per day (an estimate).** No id joins the app's `handback` row to the Worker's `token_ok` row, on purpose, and the app's rows carry the batch's send time, so the count is approximate. `dino_usage` columns (read from `toDataPoint`, `worker/events/batch.ts`): `blob1` event, `blob7` platform, `blob9` detail, `blob10` country, `double1` weight (use `SUM(double1)`), `timestamp`. Workers rows have `blob7 = 'sonos'`; the app's `handback` rows have `blob1 = 'screen'`, `blob9 = 'sonos_link:handback'` and platform `android` or `ios`. Analytics Engine SQL has no join, so run two queries and pair them as below:

```
-- A: finished token calls per 10 minutes and country
SELECT intDiv(toUInt32(timestamp), 600) * 600 AS slot, blob10 AS country, SUM(double1) AS token_ok
FROM dino_usage WHERE blob1 = 'sonos_link' AND blob7 = 'sonos' AND blob9 = 'token_ok' AND blob6 <> '99.0.0' AND timestamp > NOW() - INTERVAL '7' DAY
GROUP BY slot, country ORDER BY slot

-- B: handbacks from the app per 10 minutes and country
SELECT intDiv(toUInt32(timestamp), 600) * 600 AS slot, blob10 AS country, SUM(double1) AS handback
FROM dino_usage WHERE blob1 = 'screen' AND blob9 = 'sonos_link:handback' AND blob6 <> '99.0.0' AND timestamp > NOW() - INTERVAL '7' DAY
GROUP BY slot, country ORDER BY slot
```

Pair on slot and country: a `token_ok` counts as a finished add when B has a `handback` row for the same country in its slot, the one before or the one after (the app's row carries its batch's send time, so it can land later than the token). Each `handback` pairs once. For the count per day, sum the paired `token_ok` by `intDiv(slot, 86400)` (UTC day). A rough day count without pairing is `min(sum token_ok, sum handback)` per day and country. Both are estimates: a released app from before this change sends no `handback`, a phone that goes offline sends its batch late, and two homes in one country at once are not told apart. Not run yet: no app that sends `handback` is released.

#### Small review findings (not fixed)

- worker/sonos.ts:72 a refused `refreshAuthToken` gets no `login_*` reason (reviews/s766-high.md #1)
- worker/sonos-link.ts:635 `login_other_home` also covers a home that was unlinked or purged, so read it as "no linked home for this household" (reviews/s766-high.md #3)
- worker/sonos.ts:46 a refused login costs one extra D1 read even when no row can be written (reviews/s766-high.md #4)
- worker/sonos-soap.ts:83 the comment on `SonosRequest.login` still says a missing part makes it null (reviews/s766-high.md #5)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:284 a page pop that threw after the result was set would skip closing the screen; no path found (reviews/s766-result-high.md #3)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:250 if the Sonos-started screen ends while the grown-up gate is open, the callback address is opened as before (reviews/s766-result-high.md #4)
- src/Dino/DinoReader.App/App.xaml.cs:520 a language change, first run or forced update inside the Sonos-started window acts on the first window (reviews/s766-result-high.md #5)
- src/Dino/DinoReader.App/App.xaml.cs:115 a late stop of an ending Sonos window pauses background work and counts one `app_backgrounded` too many (reviews/s766-result-high.md #6)
- src/Dino/DinoReader.Core/SonosLink.cs:54 a space in Sonos's `state` would come back as `+`; none seen (reviews/s766-result-high.md #8)
- src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs:72 a link from a browser can open in the hidden window while a Sonos-started screen is left open; a second tap works (reviews/s766-result-medium.md #1)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:258 a callback address that fails to open is not counted (reviews/s766-result-medium.md #2)
- tools/emulator/sonos-caller/README.md:51 no step says how to close Dino before the "closed" run (reviews/s766-result-check2.md #1)
- worker/sonos-link.ts:703 `getAppLink` refuses a callback with no readable state (`refused:app_link:no_state`); real Sonos callbacks carry one (items 6 to 8 batch 1, review 1 #1; that review's skill fork was not run, see the PR comment)
- worker/sonos-link.ts:936 a confirm that throws writes `refused:confirm:unavailable` but not `confirm_refused` (batch 1 review #3; reviews/s766-applink-pc-high.md #5)
- worker/sonos-link.ts `refused:confirm:*` also counts a first refused call of a link that then succeeds, so read it as refused calls, not failed adds (reviews/s766-applink-pc-high.md #3)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs `OpenSonosAsync` and `OnConnectClicked` are over 30 lines (reviews/s766-applink-pc-high.md #6)
- src/Dino/DinoReader.App/Testing/CLAUDE.md:26 on Android without a Sonos caller the test address opens nothing, so it is a failed hand-back, not "stays in front" (reviews/s766-applink-pc-medium.md #1)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs:5 the hook comment still describes the old order and address (reviews/s766-applink-pc-medium.md #2)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:308 an opening answered with false writes no failure event, only the log (reviews/s766-applink-pc-medium.md #4)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:321 when Sonos cannot be opened, the error line blames the internet ("Dino could not reach its server ..."); it reuses `SonosLink_Failed` (emulator check, 2026-12-29)
- worker/sonos-link.test.mjs:181 a lost space in `done =await` (reviews/s766-applink-pc-medium.md #5)

#### Owner decisions, 2026-12-29 (planning session on the "wasn't added" failure)

Owner, 2026-12-28: "sonos is still failing to authorize. figure out why and fix it ... you can retry it on s21". Asked three questions with suggested answers; owner, 2026-12-29: "agree with them all". These add to the work above; the slice file wins over any brief.

What that session found (2026-12-28, S21 with Dino 1.149.13 at 14:23-14:24 UTC, and the owner's Pixel with 1.150.9 at 13:31-13:33 UTC): in every try `token_ok` came 1 to 5 seconds after `confirm_ok`, before the grown-up gate was passed; the hand-back then got HTTP 400 from Sonos's own `.../integrations/uk.sirous.dinoreader/authorization` ("Failed to set the AppLink result"). Sonos's docs (https://docs.sonos.com/docs/add-app-authentication, https://docs.sonos.com/docs/getapplink) say:

- the `appUrl` must carry `scope`, `client_id`, `response_type`, `state` and `redirect_uri` ("For a Sonos appUrl all of these parameters are required"), `state` taken from the `callbackPath` input and `redirect_uri` from its base URL; ours is `https://<origin>/dino/sonos-link.html?code=<code>` only (`worker/sonos-link.ts:654` on `origin/main`, 2026-12-29);
- the partner app builds the callback from that `redirect_uri` with `code` and `state` (required; `nickname`, `errorCode`, `errorMessage` optional), "the same value returned in the appUrl";
- the app returns to Sonos first, then Sonos calls `getDeviceAuthToken`; ours lets the token out at Connect, before the gate;
- `getUserInfo` and `reportAccountAction` are not listed as needed to add an account.

- [x] 6. **Follow Sonos's documented app-link shape exactly** (decision 1): the `appUrl` with all five fields; the hand-back built from its `redirect_uri` with `code` and `state` (on Android also the activity result of item 4 if the docs and logcat call for it); Sonos gets its token only after the grown-up gate is passed (confirm moves after the gate, or the token waits for a "handed back" mark). Android and iOS both. Answer `getUserInfo` in this work too (Slice 759's items, folded in here).
- [x] 7. **Analytics** (decision 3), each with a test that it fires: `sonos_link` `handback` when the gate is passed and Dino opens the return to Sonos (platform, app version); a `sonos_link` refusal row with its reason for every link the flow refuses; a daily count of finished adds (a `token_ok` that follows a `handback`), with its query written into this file.
- [x] 8. **Proof** (decision 2): an add on the S21 shows Dino as added in the Sonos app, on the newest Dino build (update the S21 from 1.149.13 first), with screenshots and the `dino_usage` rows of the same minutes; plus an automatic worker test that checks the `appUrl` and the hand-back address against the documented fields. Item 3 (a book plays) still closes the slice.
  - The automatic worker test is built (batch 1, see *Built (items 6 to 8, batch 1)* below). The S21 proof stays open: it needs a released app and the real speaker.
  - **S21 proof, 2026-12-30 (UTC), PASS.** Dino updated from Play 1.150.9 to 1.150.16 (00:03). Removed Dino in the Sonos app (00:04:38-00:04:54), Add to Sonos 00:05:34, Authorise 00:05:58 (Dino opened inside the Sonos task), Connect 00:06:08. Gate: "For grown-ups - Press and hold for 1 second." then the sum "What is 19 + 14 =". Hand-back 00:06:31, then Sonos "Authorising...", nickname, "Setup complete - You're all set" (Done 00:07:05). Browsing at 00:07:19 showed Story language: English, Bedtime, New stories, Ages 1-5, Ages 6-9; New stories listed books with covers. Nothing was played.
  - `dino_usage` of the same minutes (Worker rows): `sonos_link` `app_link` 00:05:38; `token_retry` x10 with `sonos_fault` `Client.NOT_LINKED_RETRY:getDeviceAuthToken` x10 (00:05:43-00:06:31, Sonos polling while the gate was open); `confirm_ok` 00:06:31 (1.150.16); `token_ok` 00:06:34; `account_reported` 00:06:38; no refusal rows. So the token went out only after the gate, as decision 1 wants.
  - Not shown: the app's own `screen` `sonos_link:handback` row. No Android app row of any version reached `dino_usage` between 00:00 and 00:12 UTC; the app queues rows and sends them in batches (window stopped or destroyed, next launch, a full batch of 40), so it may arrive later, or the S21's launch was not sampled. Recorded in `docs/plan/unverified.md`. Screenshots and logcat are local only (the session's scratch folder).
  - Not run: a second add with Dino already open in the background (10-minute device cap).

**How items 6 to 8 are built (coordinator, 2026-12-29).** Read from the code and the Sonos docs pages above; nothing here is proven on the real Sonos yet.

- **`appUrl`:** `linkPageUrl` keeps `code` and adds `scope`, `client_id`, `response_type=code`, `state` and `redirect_uri`, each percent-encoded. `redirect_uri` is the `callbackPath` input without its query; `state` is that input's `state` parameter, unchanged after decoding once. The site page and the app keep reading `code` and ignore the rest. The `deviceLink` `regUrl` stays as it is unless the docs say otherwise.
- **Hand-back address:** `redirect_uri` with exactly `code` and the unchanged `state`. A `callbackPath` with no `state` or no usable base address is refused as today's bad callback is.
- **Token after the gate:** the app asks for the grown-up gate first and sends the confirm only when it is passed, then hands back at once. A gate left or failed sends no confirm, so Sonos keeps getting its "not yet" answer. No database change. The Worker must keep working for released apps, which confirm before the gate, and for links started before the deploy.
- **The Sonos caller** (`SonosResult.WaitingHostOf`) is still taken before the gate, and a hand-back that failed can be tried again without a second confirm.
- **`getUserInfo`** is already built and live (PR #2726, `worker/sonos/account.ts`): check it and write that down, do not rebuild it.
- **`handback` count:** sent by the app after the gate is passed, when it starts the return to Sonos (both the Android result and the opened address), as `screen` `sonos_link:handback`, so it carries the real platform and app version. The three ending details of item 4 stay.
- **Refusal rows:** one `sonos_link` row per refused link with a closed list of reasons (never an address, a code or a household), for `getAppLink`, the confirm and the token call. `confirm_refused` and `token_failed` keep being written, so older numbers still compare.
- **Finished adds per day:** no id joins the app's row to the Worker's (on purpose), so the query counts `token_ok` rows that have a `handback` row from the same country in the 10 minutes before. Say in the note that this is an estimate.
