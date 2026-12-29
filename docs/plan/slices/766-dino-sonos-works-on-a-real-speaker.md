### Slice 766 — Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

**Product:** Dino

*In progress (2026-12-29, owner ask), high priority. Items 1 and 2 done: the server fix is live and Dino's shelves load on the real Sonos. Item 4 is needed and being built; items 3 and 5 open. No book has played yet.*

Owner, 2026-12-29, after four failed tries with his own Sonos: "I tried it. dino does not work on sonos. it shows something went wrong", "how come it passed the tests when it is clearly broken", and: give it to the night run, test it with the S21 on the real Sonos, not on our test servers.

**Done means:** a Dino book is heard or shown playing on the real speaker, started from the Sonos app on the S21. Worker tests, a clean log, a connected account or an opened Link screen do not close this slice. Until a book plays, its status is never "built".

**Untried:** items 2 to 5 below on the real Sonos. The causes are read from the logs, the code and the Sonos docs.

**Analytics:** the login refusal reasons of PR #2740 (`sonos_link` details `login_missing`, `login_partial`, `login_other_home`, `login_old_token`). Item 4 adds none of its own.

**Touches:** `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-soap.ts`, `worker/sonos-fault-usage.ts`, `worker/sonos-link.test.mjs` (all in PR #2740), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/SonosResult.android.cs` (over 20 lines, new), `src/Dino/DinoReader.App/App.xaml.cs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.Core/SonosLink.cs` (over 20 lines), `tools/emulator/sonos-caller/**` (over 20 lines, new), `tests/Dino/DinoReader.Tests/**` (under 20 lines, only if item 4 needs it), `docs/plan/slices/759-dino-sonos-answers-get-user-info.md`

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
- [ ] 3. **Try again on the real Sonos:** open Dino, browse a language, open a book, play it, and see the play position move for at least 30 seconds. If browsing is still refused, read the reason (`index=dino_usage platform=sonos detail=login_* | stats count by detail, country`), fix what it names and repeat items 2 and 3.
  - Run of 2026-12-29, 10:07 to 10:17 UTC, with the fix live and no relink: Dino opens on the real Sonos, and its shelves, the story languages, English and Free stories (four books) load with no error. The "access has expired" sheet is gone.
  - **Playing is not tried yet:** the owner's music was playing in the room the whole time, and the rules say not to interrupt it.
  - `dino_usage`, 10:06 to 10:30 UTC: no `Client.AuthTokenExpired:getMetadata` and no `login_*` row after the deploy at 10:06:51. The newest row was from 10:22:10, so later ones may not have arrived. Also four `Client.ItemNotFound:getExtendedMetadata` from IE at 10:08, not looked into.
- [ ] 4. **The message after Connect.** If Sonos still says Dino "wasn't added", read from logcat how Sonos starts Dino and what it waits for, then hand the result back the way the docs describe, on Android. Only if item 3's evidence shows it is needed; it ships with an app release.
  - Needed. Relinked 2026-12-29 10:20 to 10:24 UTC with the server fix live: Sonos still says "Dino: Kids Books & Stories wasn't added" / "Something went wrong. Please try again."; the account is listed all the same and the shelves load afterwards.
  - How Sonos starts Dino (`dumpsys activity activities` while the Link screen was open): for a result (`resultTo` is Sonos's main activity), with a VIEW of our https link, inside Sonos's own task. Dino opens the callback address instead of returning a result; Sonos then logs "No Deeplink registered that matches", "onAppLinkResult: app link failed; no fallback" and HTTP 400 on its own authorization call.
  - Evidence, local only: `run-all-waves/2026-12-28-1931/s766/item4/` in the worktrees folder.
  - **The contract** (https://docs.sonos.com/docs/add-app-authentication, *Constructing callback URL for Android app*): "On Android devices, instead of a callback URL, you use intents." Three required string extras, read by Sonos in `onActivityResult`: `com.sonos.MusicServicesWizard.extras.callbackPath`, `.code`, `.state`. A return code above 0 makes Sonos read `.errorMessage`. iOS keeps the callback URL.
  - **Design.** Android only, in `SonosLinkPage.OpenSonosAsync` after the grown-up gate: when the activity showing this page was started for a result by a Sonos app (`CallingActivity`'s package starts with `com.sonos.`), set `Result.Ok` with an intent holding the three extras, take the Link page off the stack, then finish that activity. In every other case (opened from a browser, no caller, iOS, Windows) open the callback URL as today.
    - The values come from the Worker's callback URL, split in `DinoReader.Core/SonosLink.cs` (pure, unit-tested): `code` is its `code` parameter; `state` is its `state` parameter decoded once, otherwise unchanged; `callbackPath` is the path of the URL (`/addAccount`). A callback missing one of them gives nothing, and the URL is opened as today.
    - The docs do not say outright whether `callbackPath` is the path or the whole base address. The path is chosen because the page says to extract it from the `redirect_uri`, and Sonos's own `state` carries `callbackPath=/addAccount`. Only the real Sonos can confirm it.
    - Finish the activity that hosts the page, not whichever is current: Sonos starts Dino inside its own task, so a second Dino activity can be alive in the same process. A refused gate keeps the retry as it is. Opening Dino from the launcher afterwards must work.
  - **How it is checked:** the split by unit tests; the hand-back on an emulator with a small caller app whose package starts with `com.sonos.`, which starts the link for a result and logs what comes back. The real Sonos can show it only once an app release holds the change (the rules allow only the released Dino on the S21), so this item stays open until then.
- [ ] 5. **Keep it proven.** Write the S21 steps down as a repeatable check, with its command or exact steps, so the next Sonos change runs it before a slice is closed.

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

*From review:*

- review read: reviews/s766-high.md findings 5/5 "A missing key no longer makes it null; only a missing or empty token or household does."

#### Small review findings (not fixed)

- worker/sonos.ts:72 a refused `refreshAuthToken` gets no `login_*` reason (reviews/s766-high.md #1)
- worker/sonos-link.ts:635 `login_other_home` also covers a home that was unlinked or purged, so read it as "no linked home for this household" (reviews/s766-high.md #3)
- worker/sonos.ts:46 a refused login costs one extra D1 read even when no row can be written (reviews/s766-high.md #4)
- worker/sonos-soap.ts:83 the comment on `SonosRequest.login` still says a missing part makes it null (reviews/s766-high.md #5)
