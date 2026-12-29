### Slice 766 — Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

**Product:** Dino

*In progress (2026-12-29, owner ask), high priority. Item 1 done; the server fix goes live with PR #2740; items 2 to 5 open. No book has played yet.*

Owner, 2026-12-29, after four failed tries with his own Sonos: "I tried it. dino does not work on sonos. it shows something went wrong", "how come it passed the tests when it is clearly broken", and: give it to the night run, test it with the S21 on the real Sonos, not on our test servers.

**Done means:** a Dino book is heard or shown playing on the real speaker, started from the Sonos app on the S21. Worker tests, a clean log, a connected account or an opened Link screen do not close this slice. Until a book plays, its status is never "built".

**Untried:** items 2 to 5 below on the real Sonos. The causes are read from the logs, the code and the Sonos docs.

**Analytics:** the login refusal reasons of PR #2740 (`sonos_link` details `login_missing`, `login_partial`, `login_other_home`, `login_old_token`). Item 4 adds none of its own.

**Touches:** `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-soap.ts`, `worker/sonos-fault-usage.ts`, `worker/sonos-link.test.mjs` (all in PR #2740), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (over 20 lines, only if item 4 needs it), `tests/Dino/DinoReader.Tests/**` (under 20 lines, only if item 4 needs it), `docs/plan/slices/759-dino-sonos-answers-get-user-info.md`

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
- [ ] 2. **Put the server fix live.** The real Sonos talks only to the live Worker, so the fix cannot be tried on it before it is deployed. Review and merge PR #2740 through the usual gate, then check that Workers Builds deployed that commit: a skip-CI merge does not deploy by itself.
- [ ] 3. **Try again on the real Sonos:** open Dino, browse a language, open a book, play it, and see the play position move for at least 30 seconds. If browsing is still refused, read the reason (`index=dino_usage platform=sonos detail=login_* | stats count by detail, country`), fix what it names and repeat items 2 and 3.
- [ ] 4. **The message after Connect.** If Sonos still says Dino "wasn't added", read from logcat how Sonos starts Dino and what it waits for, then hand the result back the way the docs describe, on Android. Only if item 3's evidence shows it is needed; it ships with an app release.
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

#### Owner decisions, 2026-12-29 (planning session on the "wasn't added" failure)

Owner, 2026-12-28: "sonos is still failing to authorize. figure out why and fix it ... you can retry it on s21". Asked three questions with suggested answers; owner, 2026-12-29: "agree with them all". These add to the work above; the slice file wins over any brief.

What that session found (2026-12-28, S21 with Dino 1.149.13 at 14:23-14:24 UTC, and the owner's Pixel with 1.150.9 at 13:31-13:33 UTC): in every try `token_ok` came 1 to 5 seconds after `confirm_ok`, before the grown-up gate was passed; the hand-back then got HTTP 400 from Sonos's own `.../integrations/uk.sirous.dinoreader/authorization` ("Failed to set the AppLink result"). Sonos's docs (https://docs.sonos.com/docs/add-app-authentication, https://docs.sonos.com/docs/getapplink) say:

- the `appUrl` must carry `scope`, `client_id`, `response_type`, `state` and `redirect_uri` ("For a Sonos appUrl all of these parameters are required"), `state` taken from the `callbackPath` input and `redirect_uri` from its base URL; ours is `https://<origin>/dino/sonos-link.html?code=<code>` only (`worker/sonos-link.ts:654` on `origin/main`, 2026-12-29);
- the partner app builds the callback from that `redirect_uri` with `code` and `state` (required; `nickname`, `errorCode`, `errorMessage` optional), "the same value returned in the appUrl";
- the app returns to Sonos first, then Sonos calls `getDeviceAuthToken`; ours lets the token out at Connect, before the gate;
- `getUserInfo` and `reportAccountAction` are not listed as needed to add an account.

- [ ] 6. **Follow Sonos's documented app-link shape exactly** (decision 1): the `appUrl` with all five fields; the hand-back built from its `redirect_uri` with `code` and `state` (on Android also the activity result of item 4 if the docs and logcat call for it); Sonos gets its token only after the grown-up gate is passed (confirm moves after the gate, or the token waits for a "handed back" mark). Android and iOS both. Answer `getUserInfo` in this work too (Slice 759's items, folded in here).
- [ ] 7. **Analytics** (decision 3), each with a test that it fires: `sonos_link` `handback` when the gate is passed and Dino opens the return to Sonos (platform, app version); a `sonos_link` refusal row with its reason for every link the flow refuses; a daily count of finished adds (a `token_ok` that follows a `handback`), with its query written into this file.
- [ ] 8. **Proof** (decision 2): an add on the S21 shows Dino as added in the Sonos app, on the newest Dino build (update the S21 from 1.149.13 first), with screenshots and the `dino_usage` rows of the same minutes; plus an automatic worker test that checks the `appUrl` and the hand-back address against the documented fields. Item 3 (a book plays) still closes the slice.
