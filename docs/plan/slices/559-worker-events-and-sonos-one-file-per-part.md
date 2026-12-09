### Slice 559 — Worker: events and Sonos code, one file per part
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `worker/events.ts`, `worker/events/**` (new), `worker/sonos.ts`, `worker/sonos/**` (new), `worker/CLAUDE.md`

**Why.** `worker/events.ts` (902 lines, 53 commits since 2026-10-15) is in the Touches of open Slices 458 and 523; `worker/sonos.ts` (769 lines) in 415, 437, 439 and 504. The folder-per-feature shape already exists (`worker/entitlements/`, `worker/store-notifications/`). No behaviour changes; the tests are not edited.

**Work.**
- [ ] 1. `worker/events/`: `lists.ts` (constants and closed lists, lines 33-214), `device.ts` (`parseDevice`, `isRobotCount`), `dino.ts` (rules and `parseEvent`, 246-569), `batch.ts` (`toDataPoint`, `handleBatch`, `handleEvents`), `rtst.ts` (772-902). `worker/events.ts` stays as the file that re-exports them, so `worker/index.ts` and `worker/events.test.mjs` are untouched.
- [ ] 2. `worker/sonos/`: `catalogue.ts` (`trackOf`, `loadTracks`, `findTrack`), `views.ts` (folder and shelf views, search), `smapi.ts` (`getMetadata`, `getMediaUri`, `getLastUpdate`), `media.ts` (`serveMedia`, `answerMedia`), `subscribe-clip.ts`, `gate.ts` (`unlockPaid`, `isSubscribed`). `worker/sonos.ts` keeps `isSonosPath` and `handleSonos` and re-exports the rest.
- [ ] 3. `worker/CLAUDE.md`: one line, a new events rule or Sonos route goes in its part's file.

**Verification.** `npm run typecheck`; `node --test worker/*.test.mjs` with no test file edited; after the pipeline deploys, `https://dino.elinsoft.co.uk/api/stories` answers 200 with the same `schemaVersion`, and the Sonos and events routes answer as before (the same reads Slice 458's row uses).
