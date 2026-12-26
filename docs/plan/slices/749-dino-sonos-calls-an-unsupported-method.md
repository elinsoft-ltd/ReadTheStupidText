### Slice 749 — Dino Sonos: Sonos calls a method the service does not support

**Product:** Dino

*In progress. Item 2 built 2026-12-26 (PR #2632); items 1 and 3 wait for the first `sonos_fault` row after the deploy that names the action.*

**Watch:** items 1 and 3. After the deploy, read the `dino_usage` `sonos_fault` detail of the next row; then build item 3 for the action it names.

**Live state:** the merge carries [skip ci], so the Worker is not live until a Workers Builds run of `main` succeeds.

**Untried:** that the faults come from the linked home calling a method we lack (the action name has not been seen)

**Touches:** `worker/sonos.ts` (under 20 lines), `worker/sonos/smapi.ts` (under 20 lines), `worker/sonos-fault-usage.ts` (under 20 lines), `worker/sonos-soap.ts` (under 20 lines), `worker/sonos-fault-usage.test.mjs` (under 20 lines), `worker/sonos.test.mjs` (under 20 lines)

**Analytics:** the `sonos_fault` detail names the unsupported SOAP action from a closed list (any other name stays `unparsed`); no new event.

## Why

A linked Sonos home gets `Server.ServiceUnknownError` again and again, and the row cannot say which call it was.

Read 2026-12-25:

- `dino_usage`: 13 `sonos_fault` `Server.ServiceUnknownError:unparsed` rows from 2026-12-22 01:18:03 to 2026-12-25 10:47:20.
- D1 `dino-stats` `sonos_homes`: 1 home, `last_seen` 2026-12-24 12:07:09; a fault is at 12:07:10. An earlier read had `last_seen` 2026-12-23 08:29; a fault is at 08:29:18.
- Code: an unsupported action passes `requireHome` (which notes the use) and then throws in `answer` (`worker/sonos/smapi.ts`, `default`). `faultEvent` writes any action outside `SonosAction` as `unparsed`.

So the linked home likely calls a method we lack. Not proven: a too-large or non-SOAP body gives the same row (but would not note a use).

## Work

1. [ ] (probe) Find the action name. Workers observability is on (`wrangler.jsonc`); read the invocation logs' `SOAPAction` header for a fault time if a tool can reach them. Otherwise ship item 2 and read the next row.
   - Probe run on the PC 2026-12-26: not found. The Workers Observability query API answered 403 to the stored read-only analytics token. `dino_usage` holds 16 `Server.ServiceUnknownError:unparsed` rows from 2026-12-22 01:18:03 to 2026-12-26 09:16:10 UTC (15 GB, 1 US). Items 1 and 3 stay open until the next row after the deploy names the action; no action is guessed.
2. [x] Count the action name in the fault row from a closed list of Sonos SMAPI action names (current Sonos docs); never free text from the request body. Built: `faultEvent` accepts the 29 actions of portType SonosSoap in the Sonos WSDL 1.19.6 (read 2026-12-26: the answered ones from `SonosAction`, the other 20 in `UNANSWERED_SMAPI_ACTIONS` in `worker/sonos-fault-usage.ts`); exact case; anything else and no name stay `unparsed`. Tests in `sonos-fault-usage.test.mjs` and `sonos.test.mjs`.
3. [ ] For the action Sonos really calls, answer it as the Sonos docs require, with a worker test.
   - Already read in the Sonos docs: there is no "method not implemented" fault, `Server.ServiceUnknownError` is the default; empty results are valid for `reportAccountAction`, `reportPlayStatus` and `setPlayedSeconds`; `reportPlaySeconds` returns `<interval>`; `getUserInfo` needs `userIdHashCode`.

## Verification

Worker tests; after the deploy, `dino_usage` shows no new `unparsed` fault from the linked home, and any remaining fault names its action.

## Review

One medium review, `D:/ReadTheStupidText-worktrees/reviews/s749-medium.md`: 0 important, 2 small, not fixed.

#### From review

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s749-medium.md`): "hand-copied from the Sonos WSDL and cannot be checked here" - checked afterwards against the live WSDL on 2026-12-26: 29 names there and 29 in the code, the same.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s749-medium.md`): "so it checks the list against itself" - the repeat is on purpose, as an independent copy.
- review read: D:/ReadTheStupidText-worktrees/reviews/s749-medium.md findings 2/2 "The 20 unanswered action names are hand-copied from the Sonos WSDL"

#### Small review findings (not fixed)

- worker/sonos-fault-usage.ts:34 the 20 unanswered action names are copied by hand from the Sonos WSDL (reviews/s749-medium.md #1)
- worker/sonos-fault-usage.test.mjs:60 the test's name list duplicates the production list (reviews/s749-medium.md #2)

#### Not yet verified

- [session] After a Workers Builds run of `main` succeeds, the next `dino_usage` `sonos_fault` row from the linked home names its action instead of `unparsed`.
