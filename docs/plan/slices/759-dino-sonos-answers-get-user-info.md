### Slice 759 — Dino Sonos: answer `getUserInfo`

**Product:** Dino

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
