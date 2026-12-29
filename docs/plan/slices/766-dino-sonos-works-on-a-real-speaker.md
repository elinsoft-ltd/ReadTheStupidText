### Slice 766 — Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

**Product:** Dino

*Planned (new 2026-12-29, owner ask), high priority. The server fix is written and waits in draft PR #2740; this slice owns it. No outside waits.*

Owner, 2026-12-29, after four failed tries with his own Sonos: "I tried it. dino does not work on sonos. it shows something went wrong", "how come it passed the tests when it is clearly broken", and: give it to the night run, test it with the S21 on the real Sonos, not on our test servers.

**Done means:** a Dino book is heard or shown playing on the real speaker, started from the Sonos app on the S21. Worker tests, a clean log, a connected account or an opened Link screen do not close this slice. Until a book plays, its status is never "built".

**Untried:** everything below on the real Sonos. The causes are read from the logs, the code and the Sonos docs.

**Analytics:** the login refusal reasons of PR #2740 (`sonos_link` details `login_missing`, `login_partial`, `login_other_home`, `login_old_token`). Item 4 adds none of its own.

**Touches:** `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-soap.ts`, `worker/sonos-fault-usage.ts`, `worker/sonos-link.test.mjs` (all in PR #2740), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (over 20 lines, only if item 4 needs it), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (over 20 lines, only if item 4 needs it), `tests/Dino/DinoReader.Tests/**` (under 20 lines, only if item 4 needs it), `docs/plan/slices/759-dino-sonos-answers-get-user-info.md`

#### What is known

- **Linking finishes on our side.** 2026-12-29 at 06:54 and 07:05 UTC: `app_link`, `confirm_ok`, `token_ok`, `account_reported`, no fault. Sonos still showed "something went wrong", and Dino did not work on it.
- **Browsing is refused.** Every recorded `Client.AuthTokenExpired:getMetadata` fault since 2026-12-28 13:30 UTC came from IE (likely Sonos's cloud), also 15 seconds after a fresh token (`token_ok` 13:32:25, fault 13:32:40). Answered calls leave no row.
- **Likely cause 1, server (PR #2740):** our code drops a login with no private key. The Sonos docs say the key is for refreshing and is not to be expected in every request; their browse example has the token and the household only. Not proven: what the refused requests held.
- **Possible cause 2, Android app:** the Sonos docs want the partner app to finish with a result (extras `com.sonos.MusicServicesWizard.extras.callbackPath`, `.code`, `.state`). Dino opens the callback address on every platform (`SonosLinkPage.OpenSonosAsync`). See Slice 479 item C2.
- **Why the tests passed:** every worker test sent the private key, the app flows stop at the Link screen, and the real S21 checks were written down as failed or not run while the slices were closed as built.

#### Work

- [ ] 1. **Reproduce, before any change is live.** S21, the installed Sonos app (`com.sonos.acr2`), the owner's Sonos. Open Dino in the Sonos app, then remove it, add it again and Connect. Save screenshots, logcat for Sonos and `uk.sirous.dinoreader`, and the `dino_usage` rows of the same minutes. Write here what each step showed.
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
