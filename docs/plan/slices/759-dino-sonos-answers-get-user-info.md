### Slice 759 — Dino Sonos: answer `getUserInfo`

**Product:** Dino

*Folded into Slice 766 item 6 (owner, 2026-12-29: "agree with them all" to answering `getUserInfo` in the Sonos link repair). Build it there; this file keeps the record.*

*Widened and built 2026-12-29 (owner ask, after another failed real-Sonos link), merged as PR #2726 (b5c6417b9, 2026-12-29); the Worker is deployed ("Workers Builds: readthestupidtext" succeeded on that commit). Not proven to fix the failed add until the owner links again.*

**Untried:** a link from the real Sonos app with this build, and how the Sonos app reacts to each missing answer (its side cannot be read)

**Touches:** `worker/sonos/account.ts` (new), `worker/sonos.ts`, `worker/sonos-link.ts`, `worker/sonos-soap.ts`, `worker/sonos-fault-usage.ts` (each under 40 lines), `worker/sonos-link.test.mjs` (over 40 lines), `worker/sonos.test.mjs`, `worker/sonos-fault-usage.test.mjs` (each under 20 lines)

**Analytics:** one new `sonos_link` step, `account_reported`: Sonos called `reportAccountAction`, which its docs describe as sent once the account has been added. Before this slice the call left a `sonos_fault` row, so the step keeps showing how far a link got. A failure is still a `sonos_fault`.

## Why

A real Sonos link still fails after the Dino app confirms it. Our side finishes every time; the calls Sonos makes next fail.

Read from `dino_usage`:

- 2026-12-27: 3 `sonos_fault` `Server.ServiceUnknownError:getUserInfo` rows (10:01:15, 10:02:04, 11:19:21 UTC, GB). Found by Slice 749 (its item 3).
- 2026-12-28 13:31 to 2026-12-29 00:46: 5 links reached `token_ok`, and each was followed within 8 seconds by `Server.ServiceUnknownError:reportAccountAction`. `getUserInfo` failed another 11 times in those two days.
- The owner's try on 2026-12-29, Dino 1.150.9: `app_link` 00:45:31, `confirm_ok` 00:45:36, `token_ok` 00:45:37, `reportAccountAction` fault 00:45:41, `getUserInfo` fault 00:46:03. Sonos then said it could not connect.

Read in the Sonos docs, 2026-12-29:

- `getUserInfo` returns `userIdHashCode` (an opaque id) and an optional `nickname`; a service that uses account matching must answer it.
- The `getDeviceAuthToken` answer carries the same details in a `userInfo` element. Ours did not.
- `reportAccountAction` is sent when an account has been added; the answer is an empty result.

So the missing user details are the stronger suspect: `reportAccountAction` comes after the add. Not proven: that the 16 earlier `unparsed` rows were the same calls.

## Work

1. [x] Answer `getUserInfo` for a linked home with `userIdHashCode`: a hash of the stored home hash, the same after a relink, naming no person or household. No nickname. No valid token gives `Client.AuthTokenExpired` like the other calls.
2. [x] The `getDeviceAuthToken` answer carries the same id in `userInfo`.
3. [x] Answer `reportAccountAction` for a linked home with an empty result.
4. [x] Both actions are part of `SonosAction` and out of the unanswered list; the tests use `rateItem` as the unanswered example.
5. [x] Worker tests: the answers' shape, one id across the token answer, `getUserInfo` and a relink, a different id per home, the unlinked fault, and the counted step.

Index-pass line for `worker/CLAUDE.md` (lifted 2026-12-29): `sonos_link` has one more detail, `account_reported` (Sonos called `reportAccountAction`).

## Verification

- Worker tests: 1002 of 1002, typecheck clean (2026-12-29). The three tests of the new answers fail without the change.
- After the deploy, read `dino_usage` rows newer than the deployment: no `sonos_fault` names `getUserInfo` or `reportAccountAction` with `Server.ServiceUnknownError`.

## Not yet verified

- **You**, on the Sonos: remove Dino Reader from the Sonos app, add it again, and a book plays. Expected rows: `app_link`, `confirm_ok`, `token_ok`, `account_reported`. If it still fails with those four rows and no fault, the cause is on the Sonos side of the setup (the integration's settings in the developer portal), not a missing answer.

*From review:* not recorded (review files not read): no review file for this slice was found under `D:/ReadTheStupidText-worktrees/reviews/`.

## Part 2: Sonos's cloud is treated as logged out (2026-12-29)

*Built 2026-12-29 after the owner's next try failed too; not proven on a real Sonos.*

The first part went live at 00:58 UTC. The owner's links at 06:54 and 07:05 UTC then ran `app_link`, `confirm_ok`, `token_ok`, `account_reported` with no fault, and Dino on Sonos still showed "something went wrong".

- **Live rows:** every recorded `Client.AuthTokenExpired:getMetadata` fault since 2026-12-28 13:30 came from IE (likely Sonos's cloud), also right after a fresh token: `token_ok` 13:32:25, fault 13:32:40. The 07:05:06 faults came 20 minutes after the 06:54 token. Answered calls leave no row.
- **Sonos docs, read 2026-12-29:** the private key is for refreshing a token and "shouldn't be expected" in every request (getdeviceauthtoken); the browse example has the token and household only (use-authentication-tokens).
- **Our code:** `loginTokenOf` in `worker/sonos-soap.ts` dropped a login with no key, so such a call was answered as logged out. Every worker test sent a key, so none could fail.

Work:

- [x] 6. A login needs the token and the household; the key only for `refreshAuthToken`, which is refused without it.
- [x] 7. A refused login is counted with its reason, as a `sonos_link` step beside the fault row: `login_missing`, `login_partial`, `login_other_home` (a household we never linked), `login_old_token`. No household or token in any row.
- [x] 8. Tests: a browse without a key opens the shelves (missing, empty and self-closed key); a refresh without one is refused; each refusal reason. Both fail on the old code.

Index-pass line for `worker/CLAUDE.md`: `sonos_link` has four more details, the login refusal reasons above.

**If it still fails after this deploy,** read the reason first: `index=dino_usage platform=sonos detail=login_* | stats count by detail, country`.

**Still open, app side:** on Android the Sonos docs want the partner app to finish with a result (`com.sonos.MusicServicesWizard.extras.callbackPath`, `.code`, `.state`); Dino opens the callback address instead on every platform (`SonosLinkPage.OpenSonosAsync`). Whether that causes the "wasn't added" message is not known. Check it on the S21 with logcat before changing it (Slice 479 C2).
