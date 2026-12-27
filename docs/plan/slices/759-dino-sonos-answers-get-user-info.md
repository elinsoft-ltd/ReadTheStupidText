### Slice 759 — Dino Sonos: answer `getUserInfo`

**Product:** Dino

**Untried:** none

**Touches:** `worker/sonos/smapi.ts`, `worker/sonos/views.ts` or a new small file `worker/sonos/*.ts`, `worker/sonos.test.mjs`, `worker/sonos-fault-usage.ts`, `worker/sonos-fault-usage.test.mjs` (each under 40 lines)

**Analytics:** none: a background call of the Sonos system with nothing the user sees or chooses; a failure is still counted as `sonos_fault`.

## Why

A linked Sonos home calls `getUserInfo` and gets `Server.ServiceUnknownError`. Read 2026-12-27: `dino_usage` holds 3 `sonos_fault` `Server.ServiceUnknownError:getUserInfo` rows (10:01:15, 10:02:04, 11:19:21 UTC, GB), and `answer` in `worker/sonos/smapi.ts` has no case for it. Found by Slice 749 (its item 3). Not proven: that the 16 earlier `unparsed` rows were the same call.

## Work

1. Answer `getUserInfo` for a linked home as the current Sonos docs require (read them first). Slice 749 read that it needs `userIdHashCode`; use a stable value that names no person or household in the clear. A request without a valid token gets the same fault as the other calls.
2. Take `getUserInfo` out of the unanswered-action list in `worker/sonos-fault-usage.ts` if it is then part of `SonosAction`, and update the tests that use it as the unanswered example.
3. Worker tests: the answer's shape, and the unlinked fault.

## Verification

Worker tests. After the deploy, read `dino_usage` for `sonos_fault` rows newer than the deployment: none names `getUserInfo`.
